using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum AttackState
{
    Idle,
    Windup,
    Active,
    Recovery
}

[RequireComponent(typeof(CharacterStats), typeof(CharacterStateController), typeof(CombatEvents))]
public class PlayerAttack : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] private PlayerAttackConfigSO attackData;
    [SerializeField] private GameObject attackVisual;

    [Header("Input")]
    [SerializeField] private InputBuffer attackBuffer = new InputBuffer();

    [Header("Facing (Aim)")]
    [SerializeField] private PlayerFacing playerFacing;
    [SerializeField] private MonoBehaviour aimSourceComponent;   // MonoBehaviour ki inspector'da atansın
    private IAimSource aimSource;

    // Cached references
    private InputAction attackAction;
    private PlayerMovement playerMovement;
    private AttackChainTracker chainTracker;
    private CharacterStats stats;
    private CharacterStateController state;
    private CombatEvents combatEvents;

    // State
    public AttackState CurrentState { get; private set; } = AttackState.Idle;
    private Coroutine attackRoutine;

    // Bir attack içinde aynı düşmana birden fazla vurmamak için
    private readonly HashSet<IDamageable> alreadyHitThisAttack = new HashSet<IDamageable>();
    private readonly Collider[] hitBuffer = new Collider[32];

    // Chain savuruş başına bir kez ilerler, kaç düşmana değdiği önemli değil
    private bool chainAdvancedThisAttack;

    // Events — dış sistemler subscribe olur
    public event Action<PlayerAttackConfigSO> OnAttackStarted;
    public event Action<PlayerAttackConfigSO> OnWindupStarted;
    public event Action<PlayerAttackConfigSO> OnActiveStarted;
    public event Action<PlayerAttackConfigSO> OnRecoveryStarted;
    public event Action<IDamageable, HitInfo> OnHitLanded; // her hit için ayrı
    public event Action OnAttackCompleted;
    public event Action OnAttackCancelled;

    public bool IsAttacking => CurrentState != AttackState.Idle;

    /// <summary>Statlar uygulanmış crit değerleri. Skill'ler de bunları kullanır.</summary>
    public float CritChance => stats.Evaluate(StatType.CritChance, attackData.critChance);
    public float CritMultiplier => stats.Evaluate(StatType.CritDamage, attackData.critMultiplier);

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        chainTracker = GetComponent<AttackChainTracker>();
        stats = GetComponent<CharacterStats>();
        state = GetComponent<CharacterStateController>();
        combatEvents = GetComponent<CombatEvents>();

        aimSource = aimSourceComponent as IAimSource;
        if (aimSource == null && aimSourceComponent != null)
            Debug.LogError($"{aimSourceComponent.GetType().Name} IAimSource implement etmiyor!", this);

        if (playerFacing == null) playerFacing = GetComponent<PlayerFacing>();

        PlayerInput playerInput = GetComponent<PlayerInput>();
        if (playerInput != null)
            attackAction = playerInput.actions["BasicAttack"];

        if (attackData == null)
            Debug.LogError("AttackDataSO atanmamış!", this);

        if (attackVisual != null)
            attackVisual.SetActive(false);
    }

    private void OnEnable() => state.OnStateChanged += HandleStateChanged;

    private void OnDisable()
    {
        state.OnStateChanged -= HandleStateChanged;
        if (IsAttacking)
        {
            AbortAttack();
            state.Exit(CharacterState.Attacking);
        }
    }

    private void Update()
    {
        // Input kaydı — oyuncu bastıysa buffer'a yaz
        if (attackAction != null && attackAction.triggered)
            attackBuffer.RegisterInput();

        // Buffer'da input var ve karakter müsait mi? — başlat
        if (attackBuffer.HasBufferedInput && attackData != null && state.TryEnter(CharacterState.Attacking))
        {
            attackBuffer.ConsumeInput();
            attackRoutine = StartCoroutine(AttackSequence(attackData));
        }
    }

    /// <summary>Dash, skill, stun veya ölüm saldırıyı kestiyse arkasını topla.</summary>
    private void HandleStateChanged(CharacterState previous, CharacterState next)
    {
        if (previous == CharacterState.Attacking && next != CharacterState.Free)
            AbortAttack();

        if (next == CharacterState.Dead)
            attackBuffer.Clear();
    }

    private IEnumerator AttackSequence(PlayerAttackConfigSO data)
    {
        OnAttackStarted?.Invoke(data);

        // Saldırı hızı tüm fazları birlikte kısaltır. Savuruş ortasında değişmesin diye baştan okunur.
        float speed = Mathf.Max(0.1f, stats.Evaluate(StatType.AttackSpeed, 1f));
        float windup = data.windupDuration / speed;
        float active = data.activeDuration / speed;
        float recovery = data.recoveryDuration / speed;
        float cancelStart = data.cancelWindowStart / speed;

        Vector3 aimDir = GetAimDirection();
        if (aimDir.sqrMagnitude > 0.01f)
        {
            playerFacing.SnapToDirection(aimDir);
            playerFacing.SetOverrideDirection(aimDir);
        }

        // ─── WINDUP ───
        CurrentState = AttackState.Windup;
        state.IsInterruptible = true;
        OnWindupStarted?.Invoke(data);
        if (attackVisual != null) attackVisual.SetActive(true);
        yield return new WaitForSeconds(windup);

        // ─── ACTIVE ───
        CurrentState = AttackState.Active;
        state.IsInterruptible = false;
        OnActiveStarted?.Invoke(data);
        alreadyHitThisAttack.Clear();
        chainAdvancedThisAttack = false;

        // Active fazı boyunca her frame hit detection yap.
        // Bu sayede fast-moving enemy active pencereye girerse yakalanır.
        float activeElapsed = 0f;
        while (activeElapsed < active)
        {
            PerformHitDetection(data);
            activeElapsed += Time.deltaTime;
            yield return null;
        }

        // ─── RECOVERY ───
        CurrentState = AttackState.Recovery;
        OnRecoveryStarted?.Invoke(data);
        if (attackVisual != null) attackVisual.SetActive(false);

        float recoveryElapsed = 0f;
        while (recoveryElapsed < recovery)
        {
            // Cancel window — süre geçtiyse dash/skill saldırıyı kesebilir
            state.IsInterruptible = recoveryElapsed >= cancelStart;

            recoveryElapsed += Time.deltaTime;
            yield return null;
        }

        // ─── DONE ───
        Vector3 moveDir = playerMovement != null ? playerMovement.CurrentVelocity : Vector3.zero;
        moveDir.y = 0f;
        if (moveDir.sqrMagnitude > 0.01f)
            playerFacing.SnapToDirection(moveDir);

        CurrentState = AttackState.Idle;
        attackRoutine = null;
        playerFacing.ClearOverride();
        state.Exit(CharacterState.Attacking);
        OnAttackCompleted?.Invoke();
    }

    private Vector3 GetAimDirection()
    {
        if (aimSource == null) return transform.forward;
        Vector3 dir = aimSource.GetAimDirection(transform.position);
        return dir.sqrMagnitude > 0.01f ? dir : transform.forward;
    }

    private void PerformHitDetection(PlayerAttackConfigSO data)
    {
        float rangeMultiplier = stats.Evaluate(StatType.AttackRange, 1f);
        Vector3 attackCenter = GetAttackCenter(data, rangeMultiplier);

        int count = Physics.OverlapSphereNonAlloc(
            attackCenter, data.radius * rangeMultiplier, hitBuffer, data.targetLayer);

        for (int i = 0; i < count; i++)
        {
            Collider col = hitBuffer[i];
            if (!col.TryGetComponent<IDamageable>(out var damageable)) continue;
            if (!damageable.IsAlive) continue;
            if (!alreadyHitThisAttack.Add(damageable)) continue;

            // HitInfo oluşturulmadan ÖNCE chain'i ilerlet ki bu hit güncel adımın değerlerini kullansın
            if (!chainAdvancedThisAttack)
            {
                chainAdvancedThisAttack = true;
                if (chainTracker != null) chainTracker.AdvanceChain();
            }

            HitInfo info = BuildHit(data, col);
            damageable.TakeDamage(info);
            OnHitLanded?.Invoke(damageable, info);
        }
    }

    /// <summary>Hit her hedef için ayrı kurulur: counter durumu ve yön hedefe göre değişir.</summary>
    private HitInfo BuildHit(PlayerAttackConfigSO data, Collider target)
    {
        bool countered = target.TryGetComponent<ICounterable>(out var counterable) && counterable.IsCounterable;

        int chainIndex = 0;
        float chainDamage = 1f;
        bool heavy = countered;
        EnemyKnockbackConfigSO knockbackConfig = null;

        if (chainTracker != null)
        {
            chainIndex = chainTracker.CurrentChainIndex;
            chainDamage = chainTracker.GetCurrentDamageMultiplier();
            heavy |= chainTracker.IsCurrentAttackHeavyKnockback();
            knockbackConfig = heavy
                ? chainTracker.GetHeavyKnockbackConfig()
                : chainTracker.GetCurrentKnockbackConfig();
        }

        bool critical = UnityEngine.Random.value < CritChance;
        float damage = stats.Evaluate(StatType.AttackDamage, data.damage) * chainDamage;
        if (critical) damage *= CritMultiplier;

        HitInfo info = HitInfo.FromAttack(
            source: transform.position,
            target: target.ClosestPoint(transform.position),
            damage: damage,
            knockback: stats.Evaluate(StatType.KnockbackForce, data.knockbackForce),
            knockbackConfig: knockbackConfig,
            chainIndex: chainIndex,
            isKnockedAttack: heavy
        );
        info.isCritical = critical;
        if (chainTracker != null) info.hitStopMultiplier = chainTracker.GetCurrentHitStopMultiplier();
        info.instigator = combatEvents;
        return info;
    }

    private Vector3 GetAttackCenter(PlayerAttackConfigSO data, float rangeMultiplier) =>
        transform.position
        + transform.forward * (data.range * rangeMultiplier)
        + transform.rotation * data.offset;

    private void AbortAttack()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        CurrentState = AttackState.Idle;
        alreadyHitThisAttack.Clear();
        playerFacing.ClearOverride();
        if (attackVisual != null) attackVisual.SetActive(false);

        OnAttackCancelled?.Invoke();
    }

    private void OnDrawGizmos()
    {
        if (attackData == null) return;

        float rangeMultiplier = stats != null ? stats.Evaluate(StatType.AttackRange, 1f) : 1f;
        Gizmos.color = CurrentState == AttackState.Active ? Color.red : Color.yellow;
        Gizmos.DrawWireSphere(GetAttackCenter(attackData, rangeMultiplier), attackData.radius * rangeMultiplier);
    }
}
