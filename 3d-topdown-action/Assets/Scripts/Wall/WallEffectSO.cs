using UnityEngine;

/// <summary>
/// Yükseltilmiş bir duvarın tek bir etkisi. Asset yalnızca veridir, state tutmaz; aynı asset'i birden fazla
/// yükseltme kullanabilir.
/// </summary>
public abstract class WallEffectSO : ScriptableObject
{
    /// <param name="enemy">Duvara çarpan düşman, bu noktada hayattadır.</param>
    /// <param name="power">1 = normal. Aynı savrulmada daha önce çarpılan duvarlarla büyür.</param>
    public abstract void Apply(in WallHitContext hit, EnemyHealth enemy, float power);

    /// <summary>
    /// Duvardan gelen hasar. Vuruş player'a yazılır (öldürünce can kazanma gibi upgrade'ler çalışsın) ama
    /// isProc'tur, kendisi yeni on-hit efekti başlatmaz.
    /// </summary>
    protected static void Damage(IDamageable target, float damage, Vector3 point, Vector3 direction,
                                 float knockbackForce = 0f, EnemyKnockbackConfigSO knockbackConfig = null)
    {
        target.TakeDamage(new HitInfo
        {
            damage = damage,
            sourcePosition = point,
            hitPosition = point,
            hitDirection = direction,
            knockbackForce = knockbackForce,
            knockbackConfig = knockbackConfig,
            instigator = PlayerCombat,
            isProc = true,
        });
    }

    protected static CombatEvents PlayerCombat => PlayerCore.Current != null ? PlayerCore.Current.Combat : null;
}
