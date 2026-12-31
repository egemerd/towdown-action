using System.Collections;
using UnityEngine;

/// <summary>Yakın dövüş: player'ın dibine gelince önündeki koniye vurur. Yandan veya geriye çekilen kurtulur.</summary>
public class EnemyContactAttack : EnemyAttack
{
    [SerializeField] private EnemyContactAttackConfigSO config;

    private EnemySquash squash; // opsiyonel

    protected override AttackTiming Timing => config.timing;

    protected override void Awake()
    {
        base.Awake();
        squash = GetComponent<EnemySquash>();

        if (config == null)
        {
            Debug.LogError("[EnemyContactAttack] Config atanmamış!", this);
            enabled = false;
        }
    }

    protected override bool InRange(float distanceToPlayer) => distanceToPlayer <= config.range;

    protected override AttackArea GetArea(Vector3 direction, float distanceToAim) =>
        AttackArea.Cone(config.hitRange, config.hitAngle);

    protected override void HandlePrepareStarted(Vector3 direction, float duration)
    {
        if (squash != null && config.windupSquash != null)
            squash.TriggerSquash(direction, config.windupSquash, duration);
    }

    protected override IEnumerator Strike(AttackArea area, Vector3 direction)
    {
        Telegraph.Strike();
        TryHit(area, direction, config.damage);
        yield break;
    }

    private void OnDrawGizmosSelected()
    {
        if (config == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, config.range);
    }
}
