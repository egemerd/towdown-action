using System.Collections.Generic;
using UnityEngine;

/// <summary>Oda sonu ödülü gibi yerlerde oyuncuya sunulacak upgrade'lerin havuzu.</summary>
[CreateAssetMenu(fileName = "UpgradePool", menuName = "Roguelite/Upgrade Pool", order = 1)]
public class UpgradePoolSO : ScriptableObject
{
    public List<UpgradeSO> upgrades = new List<UpgradeSO>();

    [Header("Çıkma ağırlıkları")]
    [Min(0f)] public float commonWeight = 60f;
    [Min(0f)] public float rareWeight = 30f;
    [Min(0f)] public float epicWeight = 10f;

    /// <summary>
    /// Player'ın şu an alabileceği upgrade'lerden, birbirinden farklı en fazla count tanesini seçer.
    /// Aynı rng tohumu ve aynı build aynı sonucu verir.
    /// </summary>
    public List<UpgradeSO> Roll(System.Random rng, int count, PlayerUpgrades player)
    {
        var candidates = new List<UpgradeSO>();
        foreach (UpgradeSO upgrade in upgrades)
        {
            if (upgrade == null || candidates.Contains(upgrade)) continue;
            if (player.CanAdd(upgrade) && GetWeight(upgrade.rarity) > 0f) candidates.Add(upgrade);
        }

        var result = new List<UpgradeSO>();
        while (result.Count < count && candidates.Count > 0)
        {
            int index = PickIndex(rng, candidates);
            result.Add(candidates[index]);
            candidates.RemoveAt(index);
        }
        return result;
    }

    private int PickIndex(System.Random rng, List<UpgradeSO> candidates)
    {
        float total = 0f;
        foreach (UpgradeSO upgrade in candidates) total += GetWeight(upgrade.rarity);

        float roll = (float)rng.NextDouble() * total;
        for (int i = 0; i < candidates.Count; i++)
        {
            roll -= GetWeight(candidates[i].rarity);
            if (roll < 0f) return i;
        }
        return candidates.Count - 1;
    }

    private float GetWeight(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Rare: return rareWeight;
            case UpgradeRarity.Epic: return epicWeight;
            default: return commonWeight;
        }
    }
}
