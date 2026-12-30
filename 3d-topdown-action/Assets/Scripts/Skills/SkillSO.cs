using UnityEngine;

/// <summary>
/// Aktif skill'in verisi ve etkisi. Yeni skill: bu sınıftan türet, Activate'i yaz, asset oluştur.
/// Asset paylaşılan veridir; cooldown gibi state'leri PlayerSkills tutar.
/// </summary>
public abstract class SkillSO : ScriptableObject
{
    [Header("Tanıtım")]
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;

    [Header("Timing")]
    [Tooltip("SkillCooldown statı ile çarpılır.")]
    [Min(0f)] public float cooldown = 5f;
    [Tooltip("Tuşa basınca etkinin çıkmasına kadar geçen süre. Bu sırada dash ile kesilebilir.")]
    [Min(0f)] public float castTime = 0.1f;
    [Tooltip("Etkiden sonra karakterin kilitli kaldığı süre. Dash ile kesilebilir.")]
    [Min(0f)] public float recoveryTime = 0.15f;

    [Header("Etki")]
    public float damage = 20f;
    public float knockbackForce = 5f;
    [Tooltip("Boşsa enemy'nin kendi knockback profili kullanılır.")]
    public EnemyKnockbackConfigSO knockbackConfig;
    [Tooltip("True ise dash atan enemy'lerde ağır vuruş sayılır.")]
    public bool heavyKnockback = true;
    public LayerMask targetLayer;

    [Header("VFX (opsiyonel)")]
    [Tooltip("Etki alanına göre ölçeklenir: asset'teki boyut, 1 unit yarıçap içindir.")]
    public FlipbookVfxSO vfx;
    public GameObject vfxPrefab;
    [Min(0f)] public float vfxLifetime = 1f;

    /// <summary>Etki anı. player.transform.forward nişan yönüdür.</summary>
    public abstract void Activate(PlayerCore player);

    /// <summary>
    /// Küre içindeki canlı hedeflere bir kez vurur. Statlar, crit ve combat event'leri burada işlenir,
    /// yani tüm upgrade'ler skill'lerle de çalışır.
    /// </summary>
    protected void HitSphere(PlayerCore player, Vector3 center, float radius)
    {
        SpawnVfx(center, player.transform.rotation, radius);

        Vector3 origin = player.transform.position;
        foreach (Collider col in Physics.OverlapSphere(center, radius, targetLayer))
        {
            if (!col.TryGetComponent<IDamageable>(out var target) || !target.IsAlive) continue;

            bool critical = Random.value < player.Attack.CritChance;
            float finalDamage = player.Stats.Evaluate(StatType.SkillDamage, damage);
            if (critical) finalDamage *= player.Attack.CritMultiplier;

            HitInfo info = HitInfo.FromAttack(
                source: origin,
                target: col.ClosestPoint(origin),
                damage: finalDamage,
                knockback: player.Stats.Evaluate(StatType.KnockbackForce, knockbackForce),
                knockbackConfig: knockbackConfig,
                chainIndex: 0,
                isKnockedAttack: heavyKnockback
            );
            info.isCritical = critical;
            info.instigator = player.Combat;
            target.TakeDamage(info);
        }
    }

    private void SpawnVfx(Vector3 position, Quaternion rotation, float radius)
    {
        VfxPlayer.Play(vfx, position, rotation * Vector3.forward, scale: radius);
        if (vfxPrefab == null) return;
        Destroy(Instantiate(vfxPrefab, position, rotation), vfxLifetime);
    }
}
