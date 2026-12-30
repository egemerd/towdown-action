using UnityEngine;

public enum VfxOrientation
{
    /// <summary>Kameraya dönük durur (patlama, kıvılcım).</summary>
    FaceCamera = 0,
    /// <summary>Zemine yatık durur (savuruş, halka, toz).</summary>
    Ground = 1,
}

/// <summary>
/// Tek bir flipbook efektinin tüm ayarları. Yeni efekt: spritesheet'i Sheet'e koy, bu asset'i oluştur
/// ve kullanılacağı config'e sürükle. Oynatmak için: VfxPlayer.Play(vfx, konum, yön).
/// </summary>
[CreateAssetMenu(fileName = "FlipbookVfx", menuName = "VFX/Flipbook VFX", order = 0)]
public class FlipbookVfxSO : ScriptableObject
{
    [Header("Sheet")]
    public Texture2D sheet;
    public Material material;
    [Min(1)] public int columns = 6;
    [Min(1)] public int rows = 6;

    [Header("Oynatma")]
    [Tooltip("Tüm karelerin oynama süresi (saniye).")]
    [Min(0.02f)] public float duration = 0.3f;
    [Tooltip("Açıksa hitstop sırasında da oynar. Vuruş anı efektleri için açık olmalı.")]
    public bool ignoreTimeScale = true;

    [Header("Boyut")]
    [Tooltip("Bir karenin dünya boyutu (unit).")]
    [Min(0.01f)] public float size = 2f;
    [Tooltip("Her oynatışta boyuta eklenen rastgele oran. 0.1 = ±%10.")]
    [Range(0f, 0.5f)] public float sizeVariation = 0.1f;

    [Header("Yön")]
    public VfxOrientation orientation = VfxOrientation.FaceCamera;
    [Tooltip("Sheet'in +X ekseni verilen yöne bakar. Kapalıysa yön yok sayılır.")]
    public bool alignToDirection = true;
    [Tooltip("Yöne eklenen rastgele açı (±derece). 180 = tamamen rastgele.")]
    [Range(0f, 180f)] public float angleVariation = 0f;
    [Tooltip("Tekrar hissini kırmak için rastgele aynalar.")]
    public bool randomMirror = true;

    [Header("Konum")]
    public float heightOffset = 0f;
    [Tooltip("Derinlikte kameraya yaklaştırır, böylece efekt karakterin gövdesinin arkasında kalmaz.")]
    [Min(0f)] public float depthBias = 1.5f;

    [Header("Renk")]
    [ColorUsage(true, true)] public Color color = Color.white;
    [Tooltip("Beyaz nesnelerin üstünde de okunması için kontur.")]
    public Color outlineColor = Color.black;
    [Range(0f, 0.45f)] public float outlineWidth = 0.2f;

    public int FrameCount => columns * rows;
}
