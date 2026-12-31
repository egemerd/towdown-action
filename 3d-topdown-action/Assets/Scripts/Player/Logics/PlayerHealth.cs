using System;
using UnityEngine;

/// <summary>
/// Player'ın canını yönetir. IDamageable implement ederek Enemy attack'lerinden
/// gelen HitInfo mesajlarını alır. Invulnerability kontrolü yapar, event'ler fırlatır.
/// UI, feedback, death gibi sistemler bu component'in event'lerine subscribe olur —
/// PlayerHealth onlar hakkında hiçbir şey bilmez (loose coupling).
/// </summary>
[RequireComponent(typeof(PlayerInvulnerability), typeof(CharacterStats), typeof(CharacterStateController))]
public class PlayerHealth : MonoBehaviour, IDamageable, IHealthSource
{
    [Header("Config")]
    [SerializeField] private PlayerHealthConfigSO config;

    // Runtime state
    private HealthPool pool;
    private PlayerInvulnerability invulnerability;
    private CharacterStats stats;
    private CharacterStateController state;

    // Public read-only accessors — UI ve diğer sistemler HP'yi okuyabilsin
    public float CurrentHealth => pool != null ? pool.Current : 0f;
    public float MaxHealth => pool != null ? pool.Max : 0f;
    public float HealthPercent => MaxHealth > 0f ? CurrentHealth / MaxHealth : 0f;
    public bool IsAlive => pool != null && pool.IsAlive;

    // IDamageable event'leri
    public event Action<HitInfo> OnDamageTaken;
    public event Action OnDied;

    // Ekstra event — HP her değiştiğinde fırlar, UI için kullanışlı
    public event Action<float, float> OnHealthChanged; // (current, max)

    private void Awake()
    {
        invulnerability = GetComponent<PlayerInvulnerability>();
        stats = GetComponent<CharacterStats>();
        state = GetComponent<CharacterStateController>();

        if (config == null)
        {
            Debug.LogError("PlayerHealthConfigSO atanmamış!", this);
            return;
        }

        pool = new HealthPool(stats.Evaluate(StatType.MaxHealth, config.maxHealth));
    }

    private void OnEnable() => stats.OnStatChanged += HandleStatChanged;
    private void OnDisable() => stats.OnStatChanged -= HandleStatChanged;

    private void HandleStatChanged(StatType stat)
    {
        if (stat != StatType.MaxHealth || pool == null) return;
        pool.SetMax(stats.Evaluate(StatType.MaxHealth, config.maxHealth));
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    public void TakeDamage(HitInfo info)
    {
        if (!IsAlive) return;

        // Invulnerability aktifse hasarı sessizce reddet
        // Event fırlatmıyoruz çünkü "hasar aldı" mesajı yanlış olur
        if (invulnerability.IsActive) return;

        info.damage *= stats.Evaluate(StatType.DamageTaken, 1f);
        pool.Damage(info.damage);

        OnDamageTaken?.Invoke(info);
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

        invulnerability.AddSource("damage", config.invulnerabilityDuration);

        if (!IsAlive)
        {
            state.TryEnter(CharacterState.Dead);
            OnDied?.Invoke();
        }
    }

    public void Heal(float amount)
    {
        if (!IsAlive || amount <= 0f) return;

        pool.Heal(amount);
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }
}
