using UnityEngine;

/// <summary>
/// Chain step'lerine göre attack modifier'larını tanımlayan profile.
/// Her array'in index'i chain step'ine karşılık gelir:
///   - Index 0 = 1. hit
///   - Index 1 = 2. hit
///   - Index 2 = 3. hit (finisher, eğer maxChainIndex = 3 ise)
///
/// Array uzunluğu maxChainIndex kadar olmalı. Kısa kalırsa son değer kullanılır.
/// </summary>
[CreateAssetMenu(fileName = "ChainMultiplierProfile", menuName = "Combat/Chain Multiplier Profile", order = 8)]
public class ChainMultiplierProfileSO : ScriptableObject
{
    [Header("— Knockback —")]
    [Tooltip("Her chain step'in knockback profili. Son eleman ağır (finisher) knockback'tir. " +
             "Gücü profilin speedMultiplier'ı belirler.")]
    public EnemyKnockbackConfigSO[] knockbackConfigs;

    [Header("— Damage —")]
    [Tooltip("Chain step'e göre damage çarpanı.")]
    public float[] damageMultipliers = new float[] { 1f, 1f, 1.5f };

    [Header("— Hit Feel (ileride) —")]
    [Tooltip("Chain step'e göre hitstop süresi çarpanı. Şimdi kullanılmıyor.")]
    public float[] hitStopMultipliers = new float[] { 1f, 1f, 2f };

    [Tooltip("Chain step'e göre shake şiddeti çarpanı. Şimdi kullanılmıyor.")]
    public float[] shakeMagnitudeMultipliers = new float[] { 1f, 1f, 1.5f };

    private bool HasKnockbackConfigs => knockbackConfigs != null && knockbackConfigs.Length > 0;

    // Chain index 1 tabanlıdır (ilk hit = 1). Array dışına çıkarsa en yakın eleman döner.

    public EnemyKnockbackConfigSO GetKnockbackConfig(int chainIndex)
    {
        if (!HasKnockbackConfigs) return null;
        return knockbackConfigs[Mathf.Clamp(chainIndex - 1, 0, knockbackConfigs.Length - 1)];
    }

    public EnemyKnockbackConfigSO GetHeavyKnockbackConfig() =>
        HasKnockbackConfigs ? knockbackConfigs[knockbackConfigs.Length - 1] : null;

    public bool IsHeavyKnockback(int chainIndex) =>
        HasKnockbackConfigs && chainIndex == knockbackConfigs.Length;

    public float GetDamageMultiplier(int chainIndex) => GetMultiplierAt(damageMultipliers, chainIndex);

    public float GetHitStopMultiplier(int chainIndex) => GetMultiplierAt(hitStopMultipliers, chainIndex);

    public float GetShakeMagnitudeMultiplier(int chainIndex) => GetMultiplierAt(shakeMagnitudeMultipliers, chainIndex);

    private static float GetMultiplierAt(float[] array, int chainIndex)
    {
        if (array == null || array.Length == 0) return 1f;
        return array[Mathf.Clamp(chainIndex - 1, 0, array.Length - 1)];
    }
}
