using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Dalganın içindeki tek tip düşman grubu.</summary>
[Serializable]
public class SpawnGroup
{
    public EnemyCore prefab;
    [Min(1)] public int count = 3;

    [Tooltip("Düşmanların nereye doğacağı. Boşsa arenada rastgele bir yer.")]
    public SpawnPatternSO pattern;

    [Tooltip("Dalga başladıktan kaç saniye sonra bu grup doğmaya başlar.")]
    [Min(0f)] public float startDelay = 0f;
    [Tooltip("Gruptaki düşmanlar arası süre. 0 = hepsi aynı anda.")]
    [Min(0f)] public float interval = 0.4f;
}

/// <summary>Tek bir dalganın verisi. Aynı dalga birden fazla levelde kullanılabilir.</summary>
[CreateAssetMenu(fileName = "Wave", menuName = "Level/Wave", order = 1)]
public class WaveSO : ScriptableObject
{
    public List<SpawnGroup> groups = new List<SpawnGroup>();

    [Tooltip("Bu dalgadaki tüm düşmanlara eklenen stat değişiklikleri. Örnek: MaxHealth / Multiply / 0.5 = yarı can.")]
    public List<StatModifier> enemyModifiers = new List<StatModifier>();

    [Header("Sonraki dalgaya geçiş")]
    [Tooltip("Sahnede bu kadar düşman kalınca dalga biter. 0 = hepsi ölmeli.")]
    [Min(0)] public int endWhenRemaining = 0;
    [Tooltip("Bu süre dolunca düşmanlar ölmese de dalga biter (saniye). 0 = süre sınırı yok.")]
    [Min(0f)] public float maxDuration = 0f;
    [Tooltip("Dalga bittikten sonra sonraki dalgaya kadar nefes payı (saniye).")]
    [Min(0f)] public float restAfter = 2f;
}
