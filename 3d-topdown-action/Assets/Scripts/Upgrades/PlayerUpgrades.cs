using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Player'ın bu run'daki build'i: hangi upgrade'den kaç stack var. Stat değişikliklerini
/// CharacterStats'a işler, efektleri çalıştırır, kaldırılınca ikisini de geri alır.
/// </summary>
[RequireComponent(typeof(PlayerCore), typeof(CharacterStats))]
public class PlayerUpgrades : MonoBehaviour
{
    [Tooltip("Run'a bunlarla başlanır. Karakter seçimi veya build denemek için kullan.")]
    [SerializeField] private List<UpgradeSO> startingUpgrades = new List<UpgradeSO>();

    private class Owned
    {
        public int stacks;
        public readonly List<UpgradeEffect> effects = new List<UpgradeEffect>();
    }

    private readonly Dictionary<UpgradeSO, Owned> owned = new Dictionary<UpgradeSO, Owned>();
    private PlayerCore player;
    private CharacterStats stats;

    /// <summary>(upgrade, yeni stack sayısı). Kaldırılınca 0.</summary>
    public event Action<UpgradeSO, int> OnUpgradeChanged;

    public IEnumerable<UpgradeSO> OwnedUpgrades => owned.Keys;

    private void Awake()
    {
        player = GetComponent<PlayerCore>();
        stats = GetComponent<CharacterStats>();
    }

    private void Start()
    {
        foreach (UpgradeSO upgrade in startingUpgrades)
            Add(upgrade);
    }

    private void OnDestroy() => Clear();

    public int GetStacks(UpgradeSO upgrade) =>
        upgrade != null && owned.TryGetValue(upgrade, out Owned entry) ? entry.stacks : 0;

    public bool CanAdd(UpgradeSO upgrade)
    {
        if (upgrade == null || GetStacks(upgrade) >= upgrade.maxStacks) return false;

        foreach (UpgradeSO required in upgrade.prerequisites)
            if (required != null && GetStacks(required) == 0) return false;

        return true;
    }

    public bool Add(UpgradeSO upgrade)
    {
        if (!CanAdd(upgrade)) return false;

        if (!owned.TryGetValue(upgrade, out Owned entry))
        {
            entry = new Owned();
            owned.Add(upgrade, entry);
        }

        entry.stacks++;
        stats.AddModifiers(upgrade, upgrade.modifiers);

        if (entry.stacks == 1)
        {
            foreach (UpgradeEffectSO effectAsset in upgrade.effects)
            {
                if (effectAsset == null) continue;
                UpgradeEffect effect = effectAsset.CreateRuntime();
                entry.effects.Add(effect);
                effect.Equip(player, entry.stacks);
            }
        }
        else
        {
            foreach (UpgradeEffect effect in entry.effects)
                effect.SetStacks(entry.stacks);
        }

        OnUpgradeChanged?.Invoke(upgrade, entry.stacks);
        return true;
    }

    /// <summary>Upgrade'i tüm stack'leriyle kaldırır.</summary>
    public bool Remove(UpgradeSO upgrade)
    {
        if (upgrade == null || !owned.TryGetValue(upgrade, out Owned entry)) return false;

        owned.Remove(upgrade);
        foreach (UpgradeEffect effect in entry.effects) effect.Unequip();
        stats.RemoveModifiersFrom(upgrade);

        OnUpgradeChanged?.Invoke(upgrade, 0);
        return true;
    }

    public void Clear()
    {
        foreach (UpgradeSO upgrade in new List<UpgradeSO>(owned.Keys))
            Remove(upgrade);
    }
}
