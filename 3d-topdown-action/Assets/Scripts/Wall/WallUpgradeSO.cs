using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir duvar yükseltmesi. Takıldığı duvarın kendi yeteneğinin yerine geçer: çarpan düşmana etkilerini
/// sırayla uygular, sonra onu sektirir.
///
/// Yeni yükseltme eklemek kod gerektirmez: var olan etkilerden bir liste kur, şeklini ata.
/// Yeni bir davranış gerekiyorsa WallEffectSO'dan türet.
/// </summary>
[CreateAssetMenu(fileName = "WallUpgrade", menuName = "Roguelite/Wall Upgrade", order = 2)]
public class WallUpgradeSO : WallAbilitySO
{
    [Header("Tanıtım")]
    public string displayName;
    [TextArea] public string description;

    [Header("Sekme")]
    [Tooltip("Düşmanın bu duvardan nasıl sekeceği. Boşsa duvarda durur.")]
    [EditButton] public EnemyBounceConfigSO bounce;

    [Header("Etkiler")]
    [Tooltip("Çarpan düşmana yukarıdan aşağıya sırayla uygulanır.")]
    [EditButton] public List<WallEffectSO> effects = new List<WallEffectSO>();
    [Tooltip("Bu hızın altındaki çarpmalar etkileri çalıştırmaz (unit/saniye).")]
    [Min(0f)] public float minImpactSpeed = 3f;
    [Tooltip("Düşman aynı savrulmada daha önce başka duvarlara çarptıysa her biri için etkilerin güçlenmesi. " +
             "0.25 = duvar başına +%25. Yüksekse bu duvarı zincirin sonuna saklamak kârlıdır.")]
    [Min(0f)] public float comboBonus = 0.25f;

    [Header("Görünüş")]
    [Tooltip("Duvar boyunca yan yana dizilen parça. +Z yüzü arenaya bakar.")]
    public GameObject piece;
    [Tooltip("Parçalar arası mesafe (unit).")]
    [Min(0.1f)] public float pieceSpacing = 0.7f;
    [Tooltip("Yükseltilince ipin kendisi görünmesin.")]
    public bool hideRope;
    [Tooltip("Yerdeyken görünen 3D obje.")]
    public GameObject pickupModel;

    public override void Apply(WallHitContext ctx)
    {
        ApplyEffects(ctx);

        if (bounce == null || !ctx.hitter.TryGetComponent<IBounceable>(out var bounceable)) return;
        if (ctx.hitter.TryGetComponent<IDamageable>(out var body) && !body.IsAlive) return; // duvar öldürdü
        bounceable.Bounce(ctx, bounce);
    }

    /// <summary>Sektirmeden yalnızca etkileri uygular.</summary>
    public void ApplyEffects(WallHitContext ctx)
    {
        if (ctx.Speed < minImpactSpeed) return;

        float power = 1f + comboBonus * ctx.wallsHitBefore;
        foreach (WallEffectSO effect in effects)
        {
            // Bir önceki etki öldürmüş olabilir
            if (!ctx.hitter.TryGetComponent<EnemyHealth>(out var enemy) || !enemy.IsAlive) return;
            if (effect != null) effect.Apply(ctx, enemy, power);
        }
    }
}
