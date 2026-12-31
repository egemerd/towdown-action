using UnityEngine;

/// <summary>
/// Boss'un kimliği. Veriyi (BossStatsSO) ortak karakter sistemlerine uygular: can EnemyHealth'te,
/// statlar CharacterStats'ta yaşar, vuruş tepkisi EnemyCore'dadır, saldırıları BossAttacks çalıştırır.
///
/// Statları geçici olarak düşürmek için: boss.Stats.AddModifiers(kaynak, liste), geri almak için
/// boss.Stats.RemoveModifiersFrom(kaynak).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyHealth), typeof(CharacterStats), typeof(BossAttacks))]
public class BossCore : MonoBehaviour
{
    [SerializeField] private BossStatsSO baseStats;

    public EnemyHealth Health { get; private set; }
    public CharacterStats Stats { get; private set; }
    public BossAttacks Attacks { get; private set; }

    private void Awake()
    {
        Health = GetComponent<EnemyHealth>();
        Stats = GetComponent<CharacterStats>();
        Attacks = GetComponent<BossAttacks>();

        if (baseStats == null)
        {
            Debug.LogError("[BossCore] Boss statları atanmamış!", this);
            return;
        }

        Stats.AddModifiers(baseStats, baseStats.modifiers);
        Health.SetBaseMaxHealth(baseStats.maxHealth);
    }
}
