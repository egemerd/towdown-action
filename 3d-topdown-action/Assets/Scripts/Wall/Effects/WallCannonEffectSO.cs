using UnityEngine;

/// <summary>
/// Çarpan düşmanı gülleye çevirir: bu savrulma bitene kadar yoluna çıkan herkese (boss dahil) çarpar, hasar
/// verir, onları savurur ve üstündeki durum etkilerini bulaştırır. Böylece diğer duvarların bıraktığı etkiler
/// boss'a da taşınabilir.
/// </summary>
[CreateAssetMenu(fileName = "WallCannon", menuName = "Roguelite/Wall Effects/Cannon")]
public class WallCannonEffectSO : WallEffectSO
{
    [Min(0f)] public float damage = 10f;
    [Tooltip("Güllenin çarpma yarıçapı.")]
    [Min(0.1f)] public float radius = 1.1f;
    [Tooltip("Bu hızın altında kimseye çarpmaz (unit/saniye).")]
    [Min(0f)] public float minSpeed = 6f;
    [Tooltip("Güllenin üstündeki Kanama ve Kırılganlık çarptığına da geçsin.")]
    public bool copyStatuses = true;
    public LayerMask targetLayers;

    [Header("Çarptığını savurması")]
    [Min(0f)] public float knockbackForce = 3f;
    public EnemyKnockbackConfigSO knockbackConfig;

    public override void Apply(in WallHitContext hit, EnemyHealth enemy, float power) =>
        EnemyCannonball.Begin(enemy, this, power);

    /// <summary>Güllenin birine çarpması.</summary>
    public void Strike(EnemyHealth ball, IDamageable target, float power, Vector3 point, Vector3 direction)
    {
        if (copyStatuses && target is EnemyHealth enemy)
            StatusEffects.On(ball.gameObject).CopyTo(StatusEffects.On(enemy.gameObject));

        Damage(target, damage * power, point, direction, knockbackForce, knockbackConfig);
    }
}
