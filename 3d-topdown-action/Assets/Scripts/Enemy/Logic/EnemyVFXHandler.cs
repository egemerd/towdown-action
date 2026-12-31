using UnityEngine;

/// <summary>
/// Enemy'nin VFX olaylarını yönetir. EnemyHealth, EnemyKnockback ve saldırı event'lerine
/// subscribe olur, VFXConfig'deki efektleri oynatır.
///
/// Profile enemy başına Inspector'dan atanır. Aynı profile birden fazla enemy
/// tarafından paylaşılabilir (SO instance shared).
/// </summary>
public class EnemyVFXHandler : MonoBehaviour
{
    [Header("config")]
    [Tooltip("Bu enemy'nin VFX preset'i. Boşsa VFX spawn edilmez.")]
    [SerializeField] private VFXConfigSO config;

    private IDamageable health;
    private EnemyKnockback knockback;
    private EnemyDashAttack dashAttack;             // opsiyonel
    private EnemyProjectileAttack projectileAttack; // opsiyonel

    [Header("Idle VFX (opsiyonel)")]
    [Tooltip("Idle VFX'in enemy'ye attach olacağı transform. Boşsa enemy transform'u kullanılır.")]
    [SerializeField] private Transform idleVFXAnchor;

    // Runtime state
    private GameObject idleVFXInstance;
    private GameObject knockbackTrailInstance;
    private VfxPlayer.Handle chargeVfx;
    private Vector3 lastPuffPosition;

    private void Awake()
    {
        health = GetComponent<IDamageable>();
        knockback = GetComponent<EnemyKnockback>();
        dashAttack = GetComponent<EnemyDashAttack>();
        projectileAttack = GetComponent<EnemyProjectileAttack>();
        if (idleVFXAnchor == null) idleVFXAnchor = transform;
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.OnDamageTaken += HandleDamageTaken;
            health.OnDied += HandleDied;
        }

        if (knockback != null)
        {
            knockback.OnKnockbackApplied += HandleKnockbackStart;
            knockback.OnKnockbackEnded += HandleKnockbackEnd;
            knockback.OnWallHit += HandleWallHit;
        }

        if (dashAttack != null)
        {
            dashAttack.OnPrepareStarted += HandleDashPrepare;
            dashAttack.OnDashStarted += HandleDashStarted;
            dashAttack.OnPrepareCancelled += HandleDashCancelled;
        }

        if (projectileAttack != null) projectileAttack.OnFired += HandleFired;

        SpawnIdleVFX();
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.OnDamageTaken -= HandleDamageTaken;
            health.OnDied -= HandleDied;
        }

        if (knockback != null)
        {
            knockback.OnKnockbackApplied -= HandleKnockbackStart;
            knockback.OnKnockbackEnded -= HandleKnockbackEnd;
            knockback.OnWallHit -= HandleWallHit;
        }

        if (dashAttack != null)
        {
            dashAttack.OnPrepareStarted -= HandleDashPrepare;
            dashAttack.OnDashStarted -= HandleDashStarted;
            dashAttack.OnPrepareCancelled -= HandleDashCancelled;
        }

        if (projectileAttack != null) projectileAttack.OnFired -= HandleFired;

        chargeVfx.Stop();
        CleanupIdleVFX();
    }

    private void Update()
    {
        if (config == null || config.knockbackPuff == null) return;
        if (knockback == null || !knockback.IsKnockedBack || !health.IsAlive) return;

        Vector3 moved = transform.position - lastPuffPosition;
        if (moved.sqrMagnitude < config.knockbackPuffSpacing * config.knockbackPuffSpacing) return;

        VfxPlayer.Play(config.knockbackPuff, lastPuffPosition, -moved);
        lastPuffPosition = transform.position;
    }

    // ─── HIT VFX ───
    private void HandleDamageTaken(HitInfo info)
    {
        if (config == null || info.isTick) return;

        // Yönsüz hasarlarda da çalışsın
        Vector3 direction = info.hitDirection.sqrMagnitude > 0.001f ? info.hitDirection : transform.forward;

        if (config.hitVFXPrefab != null)
            SpawnHitPrefab(info.hitPosition, direction);

        bool heavy = info.isKnockedAttack || info.isCritical;
        VfxPlayer.Play(heavy && config.heavyHit != null ? config.heavyHit : config.hit, info.hitPosition, direction);
        if (heavy) VfxPlayer.Play(config.heavyHitGround, transform.position);
    }

    private void SpawnHitPrefab(Vector3 position, Vector3 direction)
    {
        Quaternion rotation = config.alignHitVFXToDirection
            ? Quaternion.LookRotation(direction, Vector3.up)
            : Quaternion.identity;

        Destroy(Instantiate(config.hitVFXPrefab, position, rotation), config.hitVFXLifetime);
    }

    // ─── DEATH VFX ───
    private void HandleDied()
    {
        chargeVfx.Stop();
        if (config == null) return;

        if (config.deathVFXPrefab != null)
            Destroy(Instantiate(config.deathVFXPrefab, transform.position, Quaternion.identity), config.deathVFXLifetime);

        CleanupIdleVFX();

        if (config.death == null) return;

        // Patlamanın ilk kareleri gövdeyi örter, gövde o anda yok olur
        VfxPlayer.Play(config.death, transform.position);
        VfxPlayer.Play(config.deathGround, transform.position);
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
    }

    // ─── WALL SLAM ───
    private void HandleWallHit(WallHitContext hit)
    {
        if (config == null || !health.IsAlive || hit.incomingVelocity.magnitude < config.wallSlamMinSpeed) return;
        VfxPlayer.Play(config.wallSlam, hit.hitPoint, hit.hitNormal);
    }

    // ─── SALDIRI ───
    private void HandleDashPrepare(float prepareDuration)
    {
        if (config == null) return;
        chargeVfx = VfxPlayer.Play(config.dashCharge, transform.position, follow: transform, duration: prepareDuration);
    }

    private void HandleDashStarted(Vector3 direction)
    {
        if (config != null) VfxPlayer.Play(config.dashStart, transform.position, direction);
    }

    private void HandleDashCancelled() => chargeVfx.Stop();

    private void HandleFired(Vector3 position, Vector3 direction)
    {
        if (config != null) VfxPlayer.Play(config.muzzle, position, direction);
    }

    // ─── KNOCKBACK TRAIL ───
    private void HandleKnockbackStart(Vector3 force)
    {
        lastPuffPosition = transform.position;
        if (config == null || config.knockbackTrailPrefab == null) return;

        HandleKnockbackEnd(); // önceki savrulma bitmeden yeni vuruş geldiyse eski trail'i bırak

        // Trail enemy'ye attach edilir — pozisyonu takip etsin
        knockbackTrailInstance = Instantiate(config.knockbackTrailPrefab, transform.position,
                                              Quaternion.identity, transform);
        knockbackTrailInstance.transform.localPosition = Vector3.zero;
    }

    private void HandleKnockbackEnd()
    {
        if (knockbackTrailInstance != null)
        {
            // Trail'in kendi fade'i olabilir — parent'tan detach edip sahnede bırak,
            // TrailRenderer kendi ömrünü tamamlar
            knockbackTrailInstance.transform.SetParent(null);
            Destroy(knockbackTrailInstance, 1f);
            knockbackTrailInstance = null;
        }
    }

    // ─── IDLE VFX ───
    private void SpawnIdleVFX()
    {
        if (config == null || config.idleVFXPrefab == null) return;

        idleVFXInstance = Instantiate(config.idleVFXPrefab, idleVFXAnchor.position,
                                       idleVFXAnchor.rotation, idleVFXAnchor);
    }

    private void CleanupIdleVFX()
    {
        if (idleVFXInstance != null)
        {
            Destroy(idleVFXInstance);
            idleVFXInstance = null;
        }
    }
}
