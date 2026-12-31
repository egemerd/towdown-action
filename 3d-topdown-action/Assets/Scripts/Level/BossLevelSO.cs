using System.Collections.Generic;
using UnityEngine;

/// <summary>Bir boss levelinin verisi: hangi dalgalar, hangi sırayla. Yeni level = yeni asset.</summary>
[CreateAssetMenu(fileName = "BossLevel", menuName = "Level/Boss Level", order = 0)]
public class BossLevelSO : ScriptableObject
{
    [Tooltip("Sırayla gelen dalgalar. Sayısı oyuncuya gösterilmez.")]
    public List<WaveSO> waves = new List<WaveSO>();

    [Tooltip("Level açıldıktan kaç saniye sonra ilk dalga başlar.")]
    [Min(0f)] public float firstWaveDelay = 2f;

    [Tooltip("Düşmanların yerin altından çıkışı. Boşsa düşman yerinde bir anda belirir.")]
    public EnemyEmergenceSO emergence;
}
