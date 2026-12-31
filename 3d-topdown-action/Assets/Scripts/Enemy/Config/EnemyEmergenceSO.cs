using UnityEngine;

/// <summary>
/// Düşmanın yerin altındaki boşluktan çıkışı. Sırası: delik açılır, düşman fırlar, altındaki delik kapanır, yere konar.
/// Hangi düşman olursa olsun çalışır, deliğin genişliğini düşmanın boyundan hesaplar.
/// </summary>
[CreateAssetMenu(fileName = "EnemyEmergence", menuName = "Enemy/Emergence", order = 10)]
public class EnemyEmergenceSO : ScriptableObject
{
    [Header("Delik")]
    public GroundHoleSO hole;
    [Tooltip("Düşmanın etrafında kalan boşluk (unit).")]
    [Min(0f)] public float holePadding = 0.22f;

    [Header("Çıkış")]
    [Tooltip("Delik açılmaya başladıktan kaç saniye sonra düşman yükselmeye başlar. Oyuncunun kaçma payı.")]
    [Min(0f)] public float riseDelay = 0.6f;
    [Tooltip("Zeminin kaç birim altından gelir. Kamera delikten içeri baktığında düşmanı ilk karede görmeyecek kadar derin olmalı.")]
    [Min(0f)] public float riseFrom = 3f;
    [Min(0.02f)] public float riseDuration = 0.4f;
    [Tooltip("Zeminin ne kadar üstüne zıplar. 0 = zıplamadan yerine oturur.")]
    [Min(0f)] public float hopHeight = 0.9f;
    [Tooltip("Zıpladığı yerden yere inme süresi.")]
    [Min(0f)] public float fallDuration = 0.24f;
    [Tooltip("Yere konunca oynayan ezilme. Boş bırakılabilir.")]
    public EnemySquashConfigSO landSquash;
}
