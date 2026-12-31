using UnityEngine;

[CreateAssetMenu(fileName = "EnemyProjectileAttackConfig", menuName = "Enemy/Projectile Attack Config")]
public class EnemyProjectileAttackConfigSO : ScriptableObject
{
    [Tooltip("Hızı ve hasarı kendi prefab'ındadır.")]
    public EnemyProjectile projectile;
    [Tooltip("Player bu mesafedeyse nişan alır.")]
    [Min(1f)] public float range = 20f;

    [Header("Nişan ve kilit")]
    public AttackTiming timing = new AttackTiming();
    [Tooltip("Player'ın hareketini ne kadar tahmin edeceği (en az, en çok). 0 = durduğu yere atar, 1 = koşmaya devam " +
             "ederse varacağı yere atar. Her atışta bu aralıktan bir değer seçilir.")]
    public Vector2 leadRange = new Vector2(0.5f, 1.1f);
    [Tooltip("Yerdeki nişan çizgisinin genişliği. Merminin genişliği kadar olmalı.")]
    [Min(0.05f)] public float lineWidth = 0.6f;
    [Tooltip("Hazırlık boyunca oynayan deformasyon. Boş bırakılabilir.")]
    public EnemySquashConfigSO windupSquash;
}
