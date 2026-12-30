using System;
using UnityEngine;

public enum ModifierOp
{
    /// <summary>Tabana eklenir. +25 can.</summary>
    Flat = 0,
    /// <summary>Yüzdeler kendi aralarında toplanır. 0.2 = +%20.</summary>
    PercentAdd = 1,
    /// <summary>Sonucu çarpar, diğer çarpanlarla üst üste biner. 1.5 = x1.5.</summary>
    Multiply = 2,
}

/// <summary>Tek bir stat değişikliği. Upgrade'ler bunların listesinden oluşur.</summary>
[Serializable]
public struct StatModifier
{
    public StatType stat;
    public ModifierOp op;
    [Tooltip("Flat: eklenecek miktar. PercentAdd: 0.2 = +%20. Multiply: 1.5 = x1.5.")]
    public float value;

    public StatModifier(StatType stat, ModifierOp op, float value)
    {
        this.stat = stat;
        this.op = op;
        this.value = value;
    }
}
