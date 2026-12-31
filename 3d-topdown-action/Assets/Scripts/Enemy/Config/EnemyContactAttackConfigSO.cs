using UnityEngine;

[CreateAssetMenu(fileName = "EnemyContactAttackConfig", menuName = "Enemy/Contact Attack Config")]
public class EnemyContactAttackConfigSO : ScriptableObject
{
    [Min(0f)] public float damage = 10f;

    [Tooltip("Player bu mesafeye girince saldırı başlar.")]
    [Min(0.1f)] public float range = 1.5f;
    [Tooltip("Vurduğu koninin uzunluğu. range'den biraz büyük olmalı.")]
    [Min(0.1f)] public float hitRange = 2f;
    [Tooltip("Vurduğu koninin açıklığı (derece).")]
    [Range(10f, 360f)] public float hitAngle = 110f;

    [Header("Nişan ve kilit")]
    public AttackTiming timing = new AttackTiming();
    [Tooltip("Hazırlık boyunca oynayan deformasyon. Süresi hazırlığa göre uzar veya kısalır.")]
    public EnemySquashConfigSO windupSquash;
}
