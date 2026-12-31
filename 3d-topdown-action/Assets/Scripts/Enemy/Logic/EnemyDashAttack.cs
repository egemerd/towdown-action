using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Düz bir şerit boyunca atılır. Nişan alırken player'ın gittiği yönü de hesaba katar; kilitlendikten sonra
/// yön değiştiremez, yana çekilen kurtulur. Dash sırasında vurulursa ağır savrulur (ICounterable).
/// </summary>
[RequireComponent(typeof(EnemyMotor))]
public class EnemyDashAttack : EnemyAttack, ICounterable
{
    [Header("Dash Attack Config")]
    [SerializeField] private EnemyDashAttackConfigSO config;
    [Tooltip("Hazırlıkta titreyen ve geriye yaslanan görsel kök.")]
    [SerializeField] private Transform shakeRoot;

    private EnemyMotor motor;
    private Vector3 originalScale;
    private float lead;
    private float travel;
    private WallContact wallAhead;

    /// <summary>Dash sırasında vurulursa ağır knockback yer.</summary>
    public bool IsCounterable => IsDashing;
    public bool IsDashing { get; private set; }

    public event Action<Vector3> OnDashStarted; // parametre: dash yönü

    protected override AttackTiming Timing => config.timing;

    protected override void Awake()
    {
        base.Awake();
        motor = GetComponent<EnemyMotor>();
        originalScale = transform.localScale;

        if (config == null)
        {
            Debug.LogError("[EnemyDashAttack] Config atanmamış!", this);
            enabled = false;
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        KillTweens();
    }

    protected override bool InRange(float distanceToPlayer) => distanceToPlayer <= config.detectionRadius;

    /// <summary>
    /// Player'ın olduğu yer değil, dash ona vardığında olacağı yer. Bu yüzden düz yürüyerek kaçılamaz.
    /// </summary>
    protected override Vector3 GetAimPoint(PlayerCore player) => Predict(player, config.dashSpeed, lead);

    protected override AttackArea GetArea(Vector3 direction, float distanceToAim)
    {
        float wanted = Mathf.Clamp(distanceToAim + config.overshoot, config.minDistance, config.maxDistance);
        travel = motor.ClearDistance(direction, wanted, out wallAhead);
        return AttackArea.Strip(travel + config.frontReach, config.hitWidth);
    }

    protected override void HandlePrepareStarted(Vector3 direction, float duration)
    {
        lead = UnityEngine.Random.Range(config.leadRange.x, config.leadRange.y);

        shakeRoot.DOShakeScale(duration, config.shakeStrength, config.shakeVibrato, config.shakeRandomness);
        transform.DOScale(config.prepareScale, duration).SetEase(Ease.OutQuad);
    }

    // Titreme kesilir, gövde yay gibi geriye çekilir: atılmadan önceki son uyarı
    protected override void HandleLocked(Vector3 direction, float duration)
    {
        shakeRoot.DOKill(complete: true);
        shakeRoot.DOLocalMoveZ(-config.pullBack, duration).SetEase(Ease.OutCubic);
    }

    protected override IEnumerator Strike(AttackArea area, Vector3 direction)
    {
        IsDashing = true;
        OnDashStarted?.Invoke(direction);

        KillTweens();
        transform.DOScale(originalScale, config.resetDuration).SetEase(Ease.OutBack);
        shakeRoot.localScale = config.dashStretch;

        float duration = Mathf.Max(0.01f, travel / config.dashSpeed);
        float travelled = 0f;
        bool hasHit = false;

        for (float elapsed = Time.deltaTime; travelled < travel; elapsed += Time.deltaTime)
        {
            float next = travel * Mathf.Clamp01(config.dashCurve.Evaluate(Mathf.Clamp01(elapsed / duration)));
            if (elapsed >= duration) next = travel;

            // Bu karede süpürdüğü yer: hızlı giderken player'ın üstünden atlamasın
            var swept = AttackArea.Strip(next - travelled + config.frontReach, area.width);
            if (!hasHit) hasHit = TryHit(swept, direction, config.dashDamage);

            motor.Move(direction * (next - travelled), out _);
            travelled = next;
            Telegraph.Cut = travelled;
            yield return null;
        }

        IsDashing = false;
        shakeRoot.DOScale(Vector3.one, config.resetDuration).SetEase(Ease.OutBack);

        if (config.wallsHurt && wallAhead.collider != null && wallAhead.collider.TryGetComponent<WallUpgradeSlot>(out var slot))
            slot.HitWithoutBounce(new WallHitContext(wallAhead.point, wallAhead.normal, direction * config.dashSpeed, gameObject));
    }

    protected override void HandleInterrupted()
    {
        IsDashing = false;
        KillTweens();

        // Sahne kapanırken yeni tween başlatılmaz
        if (isActiveAndEnabled) transform.DOScale(originalScale, 0.4f).SetEase(Ease.OutBack);
        else transform.localScale = originalScale;
    }

    private void KillTweens()
    {
        transform.DOKill();
        if (shakeRoot == null) return;

        shakeRoot.DOKill();
        shakeRoot.localScale = Vector3.one;
        shakeRoot.localPosition = Vector3.zero;
    }

    private void OnDrawGizmosSelected()
    {
        if (config == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, config.detectionRadius);
    }
}
