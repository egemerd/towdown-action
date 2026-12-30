using UnityEngine;

/// <summary>Player ve enemy'nin ortak can hesabı.</summary>
public class HealthPool
{
    public float Current { get; private set; }
    public float Max { get; private set; }
    public bool IsAlive => Current > 0f;

    public HealthPool(float max)
    {
        Max = Mathf.Max(1f, max);
        Current = Max;
    }

    public void Damage(float amount) => Current = Mathf.Max(0f, Current - Mathf.Max(0f, amount));

    public void Heal(float amount)
    {
        if (IsAlive) Current = Mathf.Min(Max, Current + Mathf.Max(0f, amount));
    }

    /// <summary>
    /// Maksimum canı değiştirir. Artış mevcut cana da eklenir, azalma mevcut canı yeni sınıra çeker.
    /// </summary>
    public void SetMax(float max)
    {
        max = Mathf.Max(1f, max);
        float gained = Mathf.Max(0f, max - Max);
        Max = max;
        if (IsAlive) Current = Mathf.Min(Max, Current + gained);
    }
}
