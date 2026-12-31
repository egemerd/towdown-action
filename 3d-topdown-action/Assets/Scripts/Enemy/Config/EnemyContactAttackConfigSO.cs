using UnityEngine;

[CreateAssetMenu(fileName = "EnemyContactAttackConfig", menuName = "Enemy/Contact Attack Config")]
public class EnemyContactAttackConfigSO : ScriptableObject
{
    [Min(0f)] public float damage = 10f;

    [Tooltip("Player bu mesafeye girince saldırı başlar.")]
    [Min(0.1f)] public float range = 1.5f;
    [Tooltip("Saldırı anında player bu mesafedeyse hasar alır. range'den biraz büyük olmalı.")]
    [Min(0.1f)] public float hitRange = 1.8f;

    [Tooltip("Vurmadan önceki uyarı süresi (saniye). Bu sırada düşmana vurursan saldırı iptal olur.")]
    [Min(0f)] public float windupDuration = 0.4f;
    [Tooltip("İki saldırı arası süre (saniye).")]
    [Min(0f)] public float cooldown = 1f;

    [Tooltip("Uyarı sırasında oynayan deformasyon. Süresi windupDuration ile aynı olmalı.")]
    public EnemySquashConfigSO windupSquash;
}
