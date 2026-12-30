using System.Collections.Generic;
using UnityEngine;

public enum UpgradeRarity
{
    Common = 0,
    Rare = 1,
    Epic = 2,
}

/// <summary>
/// Run sırasında kazanılan tek bir güçlendirme. İki parçadan oluşur:
///   - modifiers: sayısal stat değişiklikleri (kod gerekmez)
///   - effects:   davranış ekleyen efektler ("öldürünce can kazan", "yeni skill ver" gibi)
/// Asset'in kendisi runtime'da değişmez; stack sayısını PlayerUpgrades tutar.
/// </summary>
[CreateAssetMenu(fileName = "Upgrade", menuName = "Roguelite/Upgrade", order = 0)]
public class UpgradeSO : ScriptableObject
{
    [Header("Tanıtım")]
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    public UpgradeRarity rarity = UpgradeRarity.Common;

    [Header("Kurallar")]
    [Tooltip("Bir run'da en fazla kaç kez alınabilir.")]
    [Min(1)] public int maxStacks = 1;
    [Tooltip("Bunlar alınmadan havuzda çıkmaz. Build dalları kurmak için.")]
    public List<UpgradeSO> prerequisites = new List<UpgradeSO>();

    [Header("İçerik")]
    [Tooltip("Her stack için bir kez uygulanır.")]
    public List<StatModifier> modifiers = new List<StatModifier>();
    public List<UpgradeEffectSO> effects = new List<UpgradeEffectSO>();
}
