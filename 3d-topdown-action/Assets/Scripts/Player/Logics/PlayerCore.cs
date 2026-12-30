using UnityEngine;

/// <summary>
/// Player'ın giriş noktası. Upgrade'ler, skill'ler ve run sistemi player'a buradan ulaşır;
/// enemy'ler hedefi sahne referansı olmadan PlayerCore.Current ile bulur.
/// </summary>
[RequireComponent(typeof(CharacterStats), typeof(CharacterStateController), typeof(CombatEvents))]
public class PlayerCore : MonoBehaviour
{
    public static PlayerCore Current { get; private set; }

    public CharacterStats Stats { get; private set; }
    public CharacterStateController State { get; private set; }
    public CombatEvents Combat { get; private set; }
    public PlayerHealth Health { get; private set; }
    public PlayerMovement Movement { get; private set; }
    public PlayerAttack Attack { get; private set; }
    public PlayerDash Dash { get; private set; }
    public PlayerFacing Facing { get; private set; }
    public PlayerSkills Skills { get; private set; }
    public PlayerUpgrades Upgrades { get; private set; }
    public IAimSource Aim { get; private set; }

    private void Awake()
    {
        Stats = GetComponent<CharacterStats>();
        State = GetComponent<CharacterStateController>();
        Combat = GetComponent<CombatEvents>();
        Health = GetComponent<PlayerHealth>();
        Movement = GetComponent<PlayerMovement>();
        Attack = GetComponent<PlayerAttack>();
        Dash = GetComponent<PlayerDash>();
        Facing = GetComponent<PlayerFacing>();
        Skills = GetComponent<PlayerSkills>();
        Upgrades = GetComponent<PlayerUpgrades>();
        Aim = GetComponent<IAimSource>();
    }

    private void OnEnable()
    {
        Current = this;
        Health.OnDamageTaken += HandleDamageTaken;
    }

    private void OnDisable()
    {
        if (Current == this) Current = null;
        Health.OnDamageTaken -= HandleDamageTaken;
    }

    private void HandleDamageTaken(HitInfo info)
    {
        Debug.Log($"Player took {info.damage} damage from {info.sourcePosition}. Current HP: {Health.CurrentHealth}/{Health.MaxHealth}");
        if (GameFeelController.Instance != null)
            GameFeelController.Instance.TriggerTimeStop(0.1f, 0.1f);
    }
}
