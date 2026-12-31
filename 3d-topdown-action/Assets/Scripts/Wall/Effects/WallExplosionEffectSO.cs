using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Çarpma noktasında patlar ve çevredeki herkese hasar verir. Çarpan düşmanda belirtilen durum etkisi
/// birikmişse onu harcar, her stack patlamayı büyütür.
/// </summary>
[CreateAssetMenu(fileName = "WallExplosion", menuName = "Roguelite/Wall Effects/Explosion")]
public class WallExplosionEffectSO : WallEffectSO
{
    [Min(0f)] public float damage = 14f;
    [Min(0.1f)] public float radius = 3f;
    [SerializeField] private LayerMask targetLayers;

    [Header("Fünye")]
    [Tooltip("Patlamada harcanacak durum etkisi. Boş bırakılabilir.")]
    public StatusEffectSO consumes;
    [Tooltip("Harcanan her stack'in patlamaya eklediği hasar.")]
    [Min(0f)] public float damagePerStack = 5f;

    [Header("Savurma (çarpan düşman hariç, onu duvar sektirir)")]
    [Min(0f)] public float knockbackForce = 3f;
    public EnemyKnockbackConfigSO knockbackConfig;

    [Header("Efekt")]
    public FlipbookVfxSO burst;
    [Tooltip("Patlama halkası. Boyutu yarıçapa göre ayarlanır.")]
    public FlipbookVfxSO ring;
    public CameraShakeProfileSO shake;

    private static readonly Collider[] buffer = new Collider[32];

    public override void Apply(in WallHitContext hit, EnemyHealth enemy, float power)
    {
        int stacks = consumes != null ? StatusEffects.On(enemy.gameObject).Take(consumes) : 0;
        float total = (damage + damagePerStack * stacks) * power;
        Vector3 center = hit.hitPoint;

        VfxPlayer.Play(burst, center, scale: 1f + stacks * 0.05f);
        if (ring != null) VfxPlayer.Play(ring, center, scale: radius * 2f / ring.size);
        if (shake != null && CameraShaker.Current != null)
            CameraShaker.Current.Shake(shake, hit.hitNormal.x >= 0f ? 1f : -1f);

        // Hasar yeni sekmeler başlatabilir, listeyi önce topla
        var targets = new List<Collider>();
        int count = Physics.OverlapSphereNonAlloc(center, radius, buffer, targetLayers);
        for (int i = 0; i < count; i++) targets.Add(buffer[i]);

        foreach (Collider target in targets)
        {
            if (target == null || !target.TryGetComponent<IDamageable>(out var body) || !body.IsAlive) continue;

            Vector3 away = target.transform.position - center;
            away.y = 0f;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : hit.hitNormal;

            bool isHitter = target.gameObject == enemy.gameObject;
            Damage(body, total, target.ClosestPoint(center), away, isHitter ? 0f : knockbackForce, knockbackConfig);
        }
    }
}
