using System;
using UnityEngine;

public class AttackChainTracker : MonoBehaviour
{
    [Header("Config")]
    [Tooltip("Chain'in reset olması için gereken süre (son hit'ten itibaren).")]
    [SerializeField] private float chainResetTime = 2f;
    [SerializeField] private ChainMultiplierProfileSO multiplierProfile;

    [Tooltip("Chain'in son adımı (finisher). 4 = sayaç III'e kadar çıkar, III iken gelen isabet finisher olur. " +
             "Bundan sonraki hit 1. adımdan başlar. ChainMultiplierProfile'daki eleman sayısıyla aynı olmalı.")]
    [SerializeField] private int maxChainIndex = 4;

    [Header("Debug (runtime)")]
    [SerializeField] private int currentChainIndex = 0;
    [SerializeField] private float chainIndexTimer = 0f;
    [SerializeField] private bool chainActive = false;

    // Public API
    /// <summary>1 tabanlı: ilk hit = 1, finisher = maxChainIndex. Chain yokken 0.</summary>
    public int CurrentChainIndex => currentChainIndex;
    public bool IsInChain => chainActive;

    /// <summary>Şu anki adım chain'in son adımı mı?</summary>
    public bool IsFinisher => chainActive && currentChainIndex == maxChainIndex;

    /// <summary>Sıradaki isabet chain'in son adımı mı? Savuruş efekti vuruştan önce seçildiği için gerekli.</summary>
    public bool IsNextFinisher => currentChainIndex == maxChainIndex - 1;

    // Events
    public event Action<int> OnChainIndexChanged;
    public event Action OnChainReset;

    private void Update()
    {
        if (!chainActive) return;

        chainIndexTimer += Time.deltaTime;
        if (chainIndexTimer > chainResetTime)
            ResetChain();
    }

    public void ResetChain()
    {
        if (!chainActive) return;

        currentChainIndex = 0;
        chainIndexTimer = 0f;
        chainActive = false;
        OnChainReset?.Invoke();
    }

    /// <summary>
    /// İsabet eden her saldırıda bir kez çağrılır. Finisher'dan sonra doğrudan 1. adıma döner.
    /// </summary>
    public void AdvanceChain()
    {
        currentChainIndex = currentChainIndex >= maxChainIndex ? 1 : currentChainIndex + 1;
        chainIndexTimer = 0f;
        chainActive = true;

        OnChainIndexChanged?.Invoke(currentChainIndex);
    }

    public float GetCurrentHitStopMultiplier() =>
        multiplierProfile != null ? multiplierProfile.GetHitStopMultiplier(currentChainIndex) : 1f;

    public float GetCurrentShakeMultiplier() =>
        multiplierProfile != null ? multiplierProfile.GetShakeMagnitudeMultiplier(currentChainIndex) : 1f;

    public float GetCurrentDamageMultiplier() =>
        multiplierProfile != null ? multiplierProfile.GetDamageMultiplier(currentChainIndex) : 1f;

    public bool IsCurrentAttackHeavyKnockback() =>
        multiplierProfile != null && multiplierProfile.IsHeavyKnockback(currentChainIndex);

    public EnemyKnockbackConfigSO GetCurrentKnockbackConfig() =>
        multiplierProfile != null ? multiplierProfile.GetKnockbackConfig(currentChainIndex) : null;

    /// <summary>
    /// Hedef counter'lanabilir durumdaysa (ör. dash atan enemy) chain adımından bağımsız kullanılır.
    /// </summary>
    public EnemyKnockbackConfigSO GetHeavyKnockbackConfig() =>
        multiplierProfile != null ? multiplierProfile.GetHeavyKnockbackConfig() : null;
}
