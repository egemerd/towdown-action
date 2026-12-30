using UnityEngine;

/// <summary>
/// Stat ile anlatılamayan upgrade davranışının ayarları. Asset paylaşılan veridir, state tutmaz;
/// çalışan kopya CreateRuntime ile üretilir.
///
/// Yeni efekt eklemek: bu sınıftan ve UpgradeEffect'ten türet (örnek: HealOnKillEffectSO).
/// </summary>
public abstract class UpgradeEffectSO : ScriptableObject
{
    public abstract UpgradeEffect CreateRuntime();
}

/// <summary>Player üzerinde çalışan efekt. OnEquip'te açılan her abonelik OnUnequip'te kapatılmalı.</summary>
public abstract class UpgradeEffect
{
    protected PlayerCore Player { get; private set; }

    /// <summary>Upgrade'in güncel stack sayısı.</summary>
    protected int Stacks { get; private set; }

    public void Equip(PlayerCore player, int stacks)
    {
        Player = player;
        Stacks = stacks;
        OnEquip();
    }

    public void SetStacks(int stacks) => Stacks = stacks;

    public void Unequip() => OnUnequip();

    protected abstract void OnEquip();
    protected abstract void OnUnequip();
}
