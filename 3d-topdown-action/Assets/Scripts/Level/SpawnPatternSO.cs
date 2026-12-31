using UnityEngine;

/// <summary>Bir düşmanın yerini seçerken pattern'in bildikleri.</summary>
public struct SpawnRequest
{
    public Arena arena;
    public Vector3 playerPosition;
    /// <summary>Gruptaki kaçıncı düşman (0'dan başlar).</summary>
    public int index;
    public int count;
    /// <summary>Grup başına bir kez seçilen rastgele açı (derece). Aynı dizilim hep aynı yöne bakmasın diye.</summary>
    public float groupAngle;
}

/// <summary>
/// Düşmanların nereye doğacağını seçer. Yeni dizilim için bundan türet; duvar, boss ve arena dışı
/// kontrolünü Arena yapar.
/// </summary>
public abstract class SpawnPatternSO : ScriptableObject
{
    public abstract Vector3 GetPoint(in SpawnRequest request);
}
