using UnityEngine;

/// <summary>
/// Boss'un kimliği. Veriyi (BossStatsSO) ortak karakter sistemlerine uygular: can EnemyHealth'te,
/// statlar CharacterStats'ta yaşar, vuruş tepkisi EnemyCore'dadır. Boss şimdilik saldırmaz.
///
/// Statları geçici olarak düşürmek için: boss.Stats.AddModifiers(kaynak, liste), geri almak için
/// boss.Stats.RemoveModifiersFrom(kaynak).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyHealth), typeof(CharacterStats))]
public class BossCore : MonoBehaviour
{
    [SerializeField] private BossStatsSO baseStats;

    public EnemyHealth Health { get; private set; }
    public CharacterStats Stats { get; private set; }

    private void Awake()
    {
        Health = GetComponent<EnemyHealth>();
        Stats = GetComponent<CharacterStats>();

        if (baseStats == null)
        {
            Debug.LogError("[BossCore] Boss statları atanmamış!", this);
            return;
        }

        Stats.AddModifiers(baseStats, baseStats.modifiers);
        Health.SetBaseMaxHealth(baseStats.maxHealth);
    }
}
