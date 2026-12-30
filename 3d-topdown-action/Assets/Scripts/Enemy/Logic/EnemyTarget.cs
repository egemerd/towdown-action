using UnityEngine;

/// <summary>
/// Enemy'lerin hedefi. Inspector'dan özel bir hedef verilmediyse player'dır; bu sayede enemy
/// prefab'ları sahne bağlantısı olmadan runtime'da spawn edilebilir.
/// </summary>
public static class EnemyTarget
{
    public static Transform Resolve(Transform overrideTarget)
    {
        if (overrideTarget != null) return overrideTarget;
        return PlayerCore.Current != null ? PlayerCore.Current.transform : null;
    }
}
