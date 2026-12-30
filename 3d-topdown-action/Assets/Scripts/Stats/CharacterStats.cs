using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir karakterin (player veya enemy) aktif stat değişikliklerini tutar.
///
/// Taban değerler burada DEĞİL, mevcut config SO'larında durur. Sistemler tabanı verip
/// son değeri sorar:
///     stats.Evaluate(StatType.MoveSpeed, config.moveSpeed)
///
/// Formül: (taban + Flat toplamı) * (1 + PercentAdd toplamı) * Multiply çarpımı. Sonuç 0'ın altına inmez.
/// </summary>
[DisallowMultipleComponent]
public class CharacterStats : MonoBehaviour
{
    [Tooltip("Bu karaktere baştan uygulanan değişiklikler. Elite düşman veya zorluk ayarı için kullan. " +
             "Play modunda değiştirirsen anında etki eder.")]
    [SerializeField] private List<StatModifier> startingModifiers = new List<StatModifier>();

    private struct Entry
    {
        public object source;
        public StatModifier modifier;
    }

    private struct Aggregate
    {
        public float flat;
        public float percent;
        public float multiplier;
    }

    private readonly List<Entry> entries = new List<Entry>();
    private readonly Dictionary<StatType, Aggregate> aggregates = new Dictionary<StatType, Aggregate>();
    private bool initialized;

    /// <summary>Bir statın değişiklikleri eklendiğinde veya kaldırıldığında fırlar.</summary>
    public event Action<StatType> OnStatChanged;

    private void Awake() => EnsureInitialized();

    /// <summary>Taban değere aktif tüm değişiklikleri uygular.</summary>
    public float Evaluate(StatType stat, float baseValue)
    {
        EnsureInitialized();

        if (!aggregates.TryGetValue(stat, out Aggregate a)) return baseValue;
        return Mathf.Max(0f, (baseValue + a.flat) * (1f + a.percent) * a.multiplier);
    }

    /// <summary>Tam sayı statlar için (dash hakkı gibi).</summary>
    public int EvaluateInt(StatType stat, int baseValue) =>
        Mathf.RoundToInt(Evaluate(stat, baseValue));

    /// <summary>
    /// Değişiklikleri ekler. source, sonra RemoveModifiersFrom ile geri almak için kullanılır.
    /// </summary>
    public void AddModifiers(object source, IReadOnlyList<StatModifier> modifiers)
    {
        EnsureInitialized();
        if (modifiers == null || modifiers.Count == 0) return;

        var changed = new HashSet<StatType>();
        for (int i = 0; i < modifiers.Count; i++)
        {
            entries.Add(new Entry { source = source, modifier = modifiers[i] });
            changed.Add(modifiers[i].stat);
        }

        Rebuild(changed);
    }

    /// <summary>Bir kaynağın eklediği tüm değişiklikleri kaldırır.</summary>
    public void RemoveModifiersFrom(object source)
    {
        var changed = new HashSet<StatType>();
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            if (!ReferenceEquals(entries[i].source, source)) continue;
            changed.Add(entries[i].modifier.stat);
            entries.RemoveAt(i);
        }

        Rebuild(changed);
    }

    // Diğer component'lerin Awake'i bizden önce Evaluate çağırabilir, o yüzden lazy init.
    private void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;
        AddModifiers(this, startingModifiers);
    }

    private void Rebuild(HashSet<StatType> changed)
    {
        // Önce hepsini hesapla, sonra haber ver: dinleyen kişi yarım kalmış bir stat görmesin.
        foreach (StatType stat in changed)
        {
            var a = new Aggregate { multiplier = 1f };
            bool any = false;

            foreach (Entry e in entries)
            {
                if (e.modifier.stat != stat) continue;
                any = true;
                switch (e.modifier.op)
                {
                    case ModifierOp.Flat: a.flat += e.modifier.value; break;
                    case ModifierOp.PercentAdd: a.percent += e.modifier.value; break;
                    case ModifierOp.Multiply: a.multiplier *= e.modifier.value; break;
                }
            }

            if (any) aggregates[stat] = a;
            else aggregates.Remove(stat);
        }

        foreach (StatType stat in changed)
            OnStatChanged?.Invoke(stat);
    }

    private void OnValidate()
    {
        if (!Application.isPlaying || !initialized) return;
        RemoveModifiersFrom(this);
        AddModifiers(this, startingModifiers);
    }
}
