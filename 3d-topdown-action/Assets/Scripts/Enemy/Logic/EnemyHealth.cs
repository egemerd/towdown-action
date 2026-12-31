using System;
using UnityEngine;

[RequireComponent(typeof(CharacterStats), typeof(CharacterStateController))]
public class EnemyHealth : MonoBehaviour, IDamageable, IHealthSource
{
    [Tooltip("Taban can. Elite için CharacterStats'a MaxHealth modifier'ı ekle.")]
    [SerializeField] private float maxHealth = 100f;

    private HealthPool pool;
    private CharacterStats stats;
    private CharacterStateController state;
    private bool deathHandled;

    public float CurrentHealth => pool != null ? pool.Current : 0f;
    public float MaxHealth => pool != null ? pool.Max : 0f;
    public bool IsAlive => pool != null && pool.IsAlive;

    /// <summary>Hasar bu sınırın altına indiremez. Boss'un fazları tek vuruşla atlanmasın diye. 0 = sınır yok.</summary>
    public float HealthFloor { get; set; }

    /// <summary>True iken hasar almaz.</summary>
    public bool IsInvulnerable { get; set; }

    public event Action<HitInfo> OnDamageTaken;
    public event Action OnDied;

    private void Awake()
    {
        stats = GetComponent<CharacterStats>();
        state = GetComponent<CharacterStateController>();
        pool = new HealthPool(stats.Evaluate(StatType.MaxHealth, maxHealth));
    }

    private void OnEnable() => stats.OnStatChanged += HandleStatChanged;
    private void OnDisable() => stats.OnStatChanged -= HandleStatChanged;

    private void HandleStatChanged(StatType stat)
    {
        if (stat == StatType.MaxHealth) pool.SetMax(stats.Evaluate(StatType.MaxHealth, maxHealth));
    }

    /// <summary>Taban canı dışarıdan verir ve canı doldurur. Canı bir veri asset'inden gelenler için (boss).</summary>
    public void SetBaseMaxHealth(float value)
    {
        maxHealth = value;
        if (pool != null) pool = new HealthPool(stats.Evaluate(StatType.MaxHealth, maxHealth)); // null ise Awake kuracak
    }

    /// <summary>Canı hasar veya iyileşme sayılmadan ayarlar. Boss'u istenen fazdan başlatmak için.</summary>
    public void SetCurrentHealth(float value)
    {
        pool.Damage(pool.Current - value);
        pool.Heal(value - pool.Current);
    }

    /// <summary>Statlara bakmadan öldürür. Level bittiğinde kalan düşmanlar için.</summary>
    public void Kill()
    {
        if (!IsAlive || deathHandled) return;

        pool.Damage(pool.Current);
        Die();
    }

    public void TakeDamage(HitInfo info)
    {
        if (!IsAlive || IsInvulnerable) return;

        info.damage *= stats.Evaluate(StatType.DamageTaken, 1f);
        pool.Damage(Mathf.Min(info.damage, pool.Current - HealthFloor));

        OnDamageTaken?.Invoke(info);  // HitInfo'yu event ile forward et
        if (info.instigator != null) info.instigator.RaiseHit(this, info);

        // Yukarıdaki event'ler bu enemy'ye tekrar hasar vermiş olabilir (duvar hasarı, on-hit efekti).
        // Ölüm yine de bir kez işlenir.
        if (IsAlive || deathHandled) return;
        Die();
        if (info.instigator != null) info.instigator.RaiseKill(this, info);
    }

    private void Die()
    {
        deathHandled = true;
        state.TryEnter(CharacterState.Dead);
        OnDied?.Invoke();
    }
}
