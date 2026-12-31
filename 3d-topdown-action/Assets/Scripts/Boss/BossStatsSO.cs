using System.Collections.Generic;
using UnityEngine;

/// <summary>Bir boss'un taban statları. Her boss'un kendi asset'i olur.</summary>
[CreateAssetMenu(fileName = "BossStats", menuName = "Boss/Boss Stats", order = 0)]
public class BossStatsSO : ScriptableObject
{
    [Min(1f)] public float maxHealth = 1500f;

    [Tooltip("Boss'un diğer statları. Örnek: DamageTaken / Multiply / 0.8 = %20 daha az hasar alır.")]
    public List<StatModifier> modifiers = new List<StatModifier>();
}
