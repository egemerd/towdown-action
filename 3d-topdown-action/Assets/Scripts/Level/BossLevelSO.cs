using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir boss levelinin bütün verisi: fazlar, dalgalar, boss saldırıları. Yeni level = yeni asset.
/// Oyun çalışırken de değiştirilebilir; değişiklik o fazı yeniden başlatınca (BossLevelDirector'daki butonlar)
/// tam olarak görünür.
/// </summary>
[CreateAssetMenu(fileName = "BossLevel", menuName = "Level/Boss Level", order = 0)]
public class BossLevelSO : ScriptableObject
{
    [Tooltip("Sırayla yaşanan fazlar. Sayısı oyuncuya gösterilmez.")]
    public List<BossPhase> phases = new List<BossPhase>();

    public PhaseTransition transition = new PhaseTransition();

    [Tooltip("Dövüş başladıktan kaç saniye sonra ilk dalga gelir.")]
    [Min(0f)] public float firstWaveDelay = 2f;

    [Tooltip("Düşmanların yerin altından çıkışı. Boşsa düşman yerinde bir anda belirir.")]
    public EnemyEmergenceSO emergence;
}
