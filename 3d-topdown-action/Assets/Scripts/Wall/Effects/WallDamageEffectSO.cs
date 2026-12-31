using UnityEngine;

/// <summary>Çarpan düşmana hasar verir.</summary>
[CreateAssetMenu(fileName = "WallDamage", menuName = "Roguelite/Wall Effects/Damage")]
public class WallDamageEffectSO : WallEffectSO
{
    [Min(0f)] public float damage = 8f;

    public override void Apply(in WallHitContext hit, EnemyHealth enemy, float power) =>
        Damage(enemy, damage * power, hit.hitPoint, hit.hitNormal);
}
