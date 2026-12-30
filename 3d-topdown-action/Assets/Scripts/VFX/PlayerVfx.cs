using UnityEngine;

/// <summary>
/// Player event'lerini dinleyip PlayerVfxConfigSO'daki efektleri oynatır.
/// Saldırı, dash ve can sistemleri bu component'i bilmez.
/// </summary>
[RequireComponent(typeof(PlayerCore))]
public class PlayerVfx : MonoBehaviour
{
    [SerializeField] private PlayerVfxConfigSO config;

    private PlayerCore player;
    private AttackChainTracker chainTracker;
    private bool mirrorSlash;
    private VfxPlayer.Handle slashVfx;
    private float distanceSincePuff;
    private Vector3 lastPosition;

    private void Awake()
    {
        player = GetComponent<PlayerCore>();
        chainTracker = GetComponent<AttackChainTracker>();
        if (config == null) Debug.LogWarning("[PlayerVfx] Config atanmamış, player efektleri oynamayacak.", this);
    }

    // Abonelik Start'ta: PlayerCore referanslarını Awake'te dolduruyor
    private void Start()
    {
        if (config == null)
        {
            enabled = false;
            return;
        }

        lastPosition = transform.position;
        player.Attack.OnWindupStarted += HandleSwing;
        player.Attack.OnAttackCancelled += HandleSwingCancelled;
        player.Dash.OnDashStarted += HandleDashStarted;
        player.Dash.OnDashEnded += HandleDashEnded;
        player.Health.OnDamageTaken += HandleDamageTaken;
        player.Health.OnDied += HandleDied;
    }

    private void OnDestroy()
    {
        if (config == null) return;
        player.Attack.OnWindupStarted -= HandleSwing;
        player.Attack.OnAttackCancelled -= HandleSwingCancelled;
        player.Dash.OnDashStarted -= HandleDashStarted;
        player.Dash.OnDashEnded -= HandleDashEnded;
        player.Health.OnDamageTaken -= HandleDamageTaken;
        player.Health.OnDied -= HandleDied;
    }

    private void Update()
    {
        Vector3 moved = transform.position - lastPosition;
        lastPosition = transform.position;
        moved.y = 0f;

        bool running = player.State.Current != CharacterState.Dashing && player.Movement.MoveInput.sqrMagnitude > 0.1f;
        if (!running)
        {
            distanceSincePuff = 0f;
            return;
        }

        distanceSincePuff += moved.magnitude;
        if (distanceSincePuff < config.runPuffSpacing) return;

        distanceSincePuff = 0f;
        VfxPlayer.Play(config.runPuff, transform.position - moved.normalized * 0.4f, -moved);
    }

    private void HandleSwing(PlayerAttackConfigSO _)
    {
        bool finisher = chainTracker != null && chainTracker.IsNextFinisher;
        FlipbookVfxSO vfx = finisher && config.finisherSlash != null ? config.finisherSlash : config.slash;

        // Art arda savuruşlar soldan sağa, sağdan sola gider
        slashVfx = VfxPlayer.Play(vfx, transform.position, transform.forward, transform,
                                  player.Stats.Evaluate(StatType.AttackRange, 1f), mirror: mirrorSlash);
        mirrorSlash = !mirrorSlash;
    }

    private void HandleSwingCancelled() => slashVfx.Stop();

    private void HandleDashStarted(Vector3 direction) =>
        VfxPlayer.Play(config.dash, transform.position, direction);

    private void HandleDashEnded() =>
        VfxPlayer.Play(config.dashEnd, transform.position);

    private void HandleDamageTaken(HitInfo info) =>
        VfxPlayer.Play(config.hurt, info.hitPosition, info.hitDirection);

    private void HandleDied()
    {
        if (config.death == null) return;

        VfxPlayer.Play(config.death, transform.position);
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
    }
}
