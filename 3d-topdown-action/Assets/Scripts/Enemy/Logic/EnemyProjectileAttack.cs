using System;
using System.Collections;
using UnityEngine;

/// <summary>Uzaktan atış. Nişan çizgisi merminin gideceği yolu gösterir, mermi kilitlenen çizgiden sapmaz.</summary>
public class EnemyProjectileAttack : EnemyAttack
{
    [SerializeField] private EnemyProjectileAttackConfigSO config;

    private EnemySquash squash; // opsiyonel
    private float lead;

    public event Action<Vector3, Vector3> OnFired; // (konum, yön)

    protected override AttackTiming Timing => config.timing;

    protected override void Awake()
    {
        base.Awake();
        squash = GetComponent<EnemySquash>();

        if (config == null || config.projectile == null)
        {
            Debug.LogError("[EnemyProjectileAttack] Config veya mermi prefab'ı atanmamış!", this);
            enabled = false;
        }
    }

    protected override bool InRange(float distanceToPlayer) => distanceToPlayer <= config.range;

    protected override Vector3 GetAimPoint(PlayerCore player) => Predict(player, config.projectile.Speed, lead);

    protected override AttackArea GetArea(Vector3 direction, float distanceToAim) =>
        AttackArea.Strip(config.projectile.ClearDistance(transform.position, direction, config.range), config.lineWidth);

    protected override void HandlePrepareStarted(Vector3 direction, float duration)
    {
        lead = UnityEngine.Random.Range(config.leadRange.x, config.leadRange.y);

        if (squash != null && config.windupSquash != null)
            squash.TriggerSquash(direction, config.windupSquash, duration);
    }

    protected override IEnumerator Strike(AttackArea area, Vector3 direction)
    {
        Telegraph.Strike();
        if (squash != null) squash.TriggerSquash(-direction); // geri tepme

        EnemyProjectile projectile = Instantiate(config.projectile, transform.position, Quaternion.identity);
        projectile.Launch(direction, Stats);
        OnFired?.Invoke(transform.position, direction);
        yield break;
    }
}
