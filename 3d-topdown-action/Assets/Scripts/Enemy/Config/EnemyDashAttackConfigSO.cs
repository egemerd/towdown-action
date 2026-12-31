using UnityEngine;

[CreateAssetMenu(fileName = "EnemyDashAttackConfig", menuName = "Enemy/EnemyDashAttackConfig")]
public class EnemyDashAttackConfigSO : ScriptableObject
{
    [Header("Detection")]
    [Tooltip("Player bu mesafeye girince nişan almaya başlar.")]
    public float detectionRadius = 9f;

    [Header("Nişan ve kilit")]
    public AttackTiming timing = new AttackTiming();
    [Tooltip("Player'ın hareketini ne kadar tahmin edeceği (en az, en çok). 0 = durduğu yere atılır, 1 = koşmaya devam " +
             "ederse varacağı yere atılır. Her saldırıda bu aralıktan bir değer seçilir.")]
    public Vector2 leadRange = new Vector2(0.5f, 1f);

    [Header("Dash Movement")]
    [Tooltip("Ortalama hız (unit/saniye).")]
    [Min(1f)] public float dashSpeed = 20f;
    [Tooltip("Player'ı ne kadar geçip duracağı. Geriye kaçarak kurtulmayı engeller.")]
    [Min(0f)] public float overshoot = 2.5f;
    [Min(0.5f)] public float minDistance = 5f;
    [Min(0.5f)] public float maxDistance = 12f;
    [Tooltip("Yolun zamana dağılımı. Dik başlarsa yerinden fırlar.")]
    public AnimationCurve dashCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Dash Attack")]
    public float dashDamage = 20f;
    [Tooltip("Vurduğu şeridin genişliği. Yerdeki işaret de bu genişliktedir.")]
    [Min(0.1f)] public float hitWidth = 1.3f;
    [Tooltip("Düşmanın merkezinden ne kadar önüne vurduğu.")]
    [Min(0f)] public float frontReach = 0.8f;
    [Tooltip("Dash'i yükseltilmiş bir duvarda biterse o duvarın etkisini yer.")]
    public bool wallsHurt = true;

    [Header("Gövde")]
    public Vector3 prepareScale = new Vector3(0.7f, 0.7f, 0.7f); // charge sırasında hedef scale
    public Vector3 shakeStrength = new Vector3(0.15f, 0.15f, 0f);
    public int shakeVibrato = 20;
    public float shakeRandomness = 90f;
    [Tooltip("Kilitlenince geriye yaslanma mesafesi.")]
    [Min(0f)] public float pullBack = 0.8f;
    [Tooltip("Dash boyunca gövdenin uzaması (z = gidiş yönü).")]
    public Vector3 dashStretch = new Vector3(0.8f, 0.9f, 1.4f);
    [Tooltip("Gövdenin normal boyuna dönme süresi.")]
    public float resetDuration = 0.2f;
}
