using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Dash direction'ın nereden geleceğini belirler. 
/// Flag olarak inspector'da veya runtime'da değiştirilebilir.
/// </summary>
public enum DashDirectionSource
{
    /// <summary>Movement input (WASD) yönüne. Yön yoksa facing.</summary>
    MovementInput,
    /// <summary>Mouse/aim yönüne. Ranged/aimed dash hissi.</summary>
    AimDirection,
    /// <summary>Player'ın şu anki forward'u (facing). Yön hiçbir input istemez.</summary>
    Facing
}

/// <summary>
/// Player dash. Saldırıyı veya skill'i kesip kesemeyeceğine CharacterStateController karar verir;
/// kesilen sistem kendini oradan gelen event ile toplar.
///
/// Mesafe, cooldown, dash hakkı ve iframe süresi stat üzerinden okunur.
/// </summary>
[RequireComponent(typeof(CharacterStats), typeof(CharacterStateController))]
public class PlayerDash : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] private PlayerDashConfigSO config;

    [Header("Direction")]
    [Tooltip("Dash yönü nereden alınacak. Runtime'da API ile de değiştirilebilir.")]
    [SerializeField] private DashDirectionSource directionSource = DashDirectionSource.MovementInput;

    [Header("Input")]
    [SerializeField] private InputBuffer dashBuffer = new InputBuffer();

    [Header("References")]
    [SerializeField] private MonoBehaviour aimSourceComponent;
    private IAimSource aimSource;

    // Cached components
    private InputAction dashAction;
    private CharacterController characterController;
    private PlayerMovement playerMovement;
    private PlayerFacing playerFacing;
    private PlayerInvulnerability playerInvuln;
    private CharacterStats stats;
    private CharacterStateController state;

    // State
    private Coroutine dashRoutine;
    private int charges;
    private float rechargeTimer;

    // Invulnerability source key
    private const string INVULN_SOURCE = "dash";

    // Events
    public event Action<Vector3> OnDashStarted;   // parametre: dash direction
    public event Action OnDashEnded;
    public event Action OnDashCancelledByWall;

    // Queryable state
    public bool IsDashing => state.Current == CharacterState.Dashing;
    public int Charges => charges;
    public int MaxCharges => Mathf.Max(1, stats.EvaluateInt(StatType.DashCharges, config.charges));

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerMovement = GetComponent<PlayerMovement>();
        playerFacing = GetComponent<PlayerFacing>();
        playerInvuln = GetComponent<PlayerInvulnerability>();
        stats = GetComponent<CharacterStats>();
        state = GetComponent<CharacterStateController>();

        aimSource = aimSourceComponent as IAimSource;
        if (aimSource == null && aimSourceComponent != null)
            Debug.LogError($"{aimSourceComponent.GetType().Name} IAimSource implement etmiyor!", this);

        PlayerInput playerInput = GetComponent<PlayerInput>();
        if (playerInput != null)
            dashAction = playerInput.actions["Dash"];  // Input Action asset'inde "Dash" olmalı

        if (config == null)
        {
            Debug.LogError("[PlayerDash] Config atanmamış!", this);
            enabled = false;
            return;
        }

        charges = MaxCharges;
    }

    private void OnEnable() => state.OnStateChanged += HandleStateChanged;

    private void OnDisable()
    {
        state.OnStateChanged -= HandleStateChanged;
        if (dashRoutine != null)
        {
            AbortDash();
            state.Exit(CharacterState.Dashing);
        }
    }

    private void Update()
    {
        // Buffer'a input yaz
        if (dashAction != null && dashAction.triggered)
            dashBuffer.RegisterInput();

        Recharge();

        // Buffer'da input var ve dash başlatılabilir mi?
        if (dashBuffer.HasBufferedInput && charges > 0 && state.CanEnter(CharacterState.Dashing))
        {
            dashBuffer.ConsumeInput();
            StartDash();
        }
    }

    private void Recharge()
    {
        int max = MaxCharges;
        if (charges >= max)
        {
            charges = max; // hak veren upgrade kaldırılmış olabilir
            rechargeTimer = 0f;
            return;
        }

        if (IsDashing) return; // süre dash bitince işlemeye başlar

        rechargeTimer += Time.deltaTime;
        if (rechargeTimer < stats.Evaluate(StatType.DashCooldown, config.cooldown)) return;

        rechargeTimer = 0f;
        charges++;
    }

    private void StartDash()
    {
        Vector3 direction = ResolveDashDirection();
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;

        // Aktif saldırı veya skill varsa bu satırda kesilir
        if (!state.TryEnter(CharacterState.Dashing)) return;

        charges--;
        dashRoutine = StartCoroutine(DashRoutine(direction.normalized));
    }

    private Vector3 ResolveDashDirection()
    {
        switch (directionSource)
        {
            case DashDirectionSource.MovementInput:
                {
                    Vector3 moveDir = playerMovement != null
                        ? playerMovement.CurrentVelocity
                        : Vector3.zero;
                    moveDir.y = 0f;
                    return moveDir.sqrMagnitude > 0.01f ? moveDir : transform.forward;
                }

            case DashDirectionSource.AimDirection:
                {
                    if (aimSource == null) return transform.forward;
                    Vector3 aimDir = aimSource.GetAimDirection(transform.position);
                    aimDir.y = 0f;
                    return aimDir.sqrMagnitude > 0.01f ? aimDir : transform.forward;
                }

            default:
                return transform.forward;
        }
    }

    /// <summary>
    /// Direction source'u runtime'da değiştir. Powerup, mode toggle vs. için.
    /// </summary>
    public void SetDirectionSource(DashDirectionSource source)
    {
        directionSource = source;
    }

    private IEnumerator DashRoutine(Vector3 direction)
    {
        OnDashStarted?.Invoke(direction);

        if (playerFacing != null)
        {
            playerFacing.SnapToDirection(direction);
            playerFacing.SetOverrideDirection(direction);
        }

        if (playerInvuln != null)
            playerInvuln.AddSource(INVULN_SOURCE, stats.Evaluate(StatType.DashInvulnerability, config.iframeDuration));

        SpawnTrail();

        float distance = stats.Evaluate(StatType.DashDistance, config.distance);
        float reachable = ResolveDashDistance(transform.position, direction, distance);
        bool hitWall = reachable < distance - 0.01f;

        config.ResolveProfile(distance, out float initialSpeed, out float effectiveDuration);

        float elapsed = 0f;
        float travelled = 0f;
        while (elapsed < effectiveDuration && travelled < reachable)
        {
            elapsed += Time.deltaTime;

            // Hızı frame frame toplamak yerine eğrinin kesin konumunu kullan
            float target = Mathf.Min(reachable,
                config.EvaluateTravel(elapsed / effectiveDuration, initialSpeed, effectiveDuration));
            Vector3 delta = direction * (target - travelled);
            travelled = target;

            if (characterController != null && characterController.enabled)
                characterController.Move(delta);
            else
                transform.position += delta;

            yield return null;
        }

        // === HANDOFF — kritik satır ===
        // PlayerMovement kontrolü geri almadan ÖNCE velocity'i set et.
        // Bu sayede dash yönünde endSpeed'den input target'ına doğru smooth lerp başlar. Snap yok.
        if (playerMovement != null)
            playerMovement.SetVelocity(direction * config.endSpeed);

        if (playerFacing != null) playerFacing.ClearOverride();

        dashRoutine = null;
        state.Exit(CharacterState.Dashing);

        if (hitWall) OnDashCancelledByWall?.Invoke();
        OnDashEnded?.Invoke();
    }

    /// <summary>
    /// Dash target'ına doğru wall check yapıp gerçek erişilebilir mesafeyi döndürür.
    /// Duvar varsa erken sonlanır (hit noktasında dur).
    /// </summary>
    private float ResolveDashDistance(Vector3 origin, Vector3 direction, float distance)
    {
        if (config.wallLayer == 0) return distance;

        // Player yüksekliği için origin'i biraz yukarı offset et — 
        // ground kenarlarını duvar sanma ihtimaline karşı
        Vector3 castOrigin = origin + Vector3.up * 0.5f;

        if (Physics.SphereCast(castOrigin, config.wallCastRadius, direction,
            out RaycastHit hit, distance, config.wallLayer))
        {
            // Duvar önünde küçük bir buffer bırak — content içine girme
            return Mathf.Max(0f, hit.distance - config.wallCastRadius);
        }

        return distance;
    }

    private void SpawnTrail()
    {
        if (config.trailPrefab == null) return;

        Vector3 spawnPos = transform.position + transform.rotation * config.trailSpawnOffset;
        GameObject trail = Instantiate(config.trailPrefab, spawnPos, transform.rotation);
        trail.transform.parent = transform;
        Destroy(trail, config.trailLifetime);
    }

    /// <summary>Stun veya ölüm dash'i kestiyse arkasını topla.</summary>
    private void HandleStateChanged(CharacterState previous, CharacterState next)
    {
        if (previous == CharacterState.Dashing && next != CharacterState.Free)
            AbortDash();

        if (next == CharacterState.Dead)
            dashBuffer.Clear();
    }

    private void AbortDash()
    {
        if (dashRoutine != null)
        {
            StopCoroutine(dashRoutine);
            dashRoutine = null;
        }

        if (playerInvuln != null) playerInvuln.RemoveSource(INVULN_SOURCE);
        if (playerFacing != null) playerFacing.ClearOverride();
        OnDashEnded?.Invoke();
    }
}
