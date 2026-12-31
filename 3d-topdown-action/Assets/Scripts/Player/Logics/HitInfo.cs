using UnityEngine;
public struct HitInfo
{
    public float damage;
    public EnemyKnockbackConfigSO knockbackConfig;
    public Vector3 sourcePosition;
    public Vector3 hitPosition;
    public Vector3 hitDirection;
    public float knockbackForce;
    public int chainIndex;
    public bool isKnockedAttack;
    public bool isCritical;

    /// <summary>Hitstop süresinin çarpanı. 0 (atanmamış) = 1.</summary>
    public float hitStopMultiplier;

    /// <summary>Vuruşu yapanın event'leri. Enemy saldırılarında null.</summary>
    public CombatEvents instigator;

    /// <summary>Hasarı bir upgrade efekti mi verdi? True ise OnHit tekrar tetiklenmez.</summary>
    public bool isProc;

    /// <summary>
    /// Kanama gibi zamana yayılan hasar mı? True ise hitstop, squash ve vuruş efekti oynamaz.
    /// </summary>
    public bool isTick;

    public static HitInfo FromAttack(Vector3 source, Vector3 target, float damage, float knockback, EnemyKnockbackConfigSO knockbackConfig, int chainIndex ,bool isKnockedAttack)
    {
        Vector3 dir = target - source;
        dir.y = 0;
        dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;

        return new HitInfo
        {
            damage = damage,
            sourcePosition = source,
            hitPosition = target,
            hitDirection = dir,
            knockbackForce = knockback,
            knockbackConfig = knockbackConfig,
            chainIndex = chainIndex,
            isKnockedAttack = isKnockedAttack
        };
    }
}
