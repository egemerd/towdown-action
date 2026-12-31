using UnityEngine;

/// <summary>
/// Yerdeki saldırı işaretlerinin görünüşü. Şekli ve süreyi saldırı verir; aynı asset'i kullanan tüm
/// saldırılar aynı dili konuşur, oyuncu bir kez öğrenir.
/// </summary>
[CreateAssetMenu(fileName = "TelegraphStyle", menuName = "VFX/Telegraph Style", order = 4)]
public class TelegraphStyleSO : ScriptableObject
{
    public Material material;
    [Tooltip("İşaretin çizileceği zeminin layer'ı.")]
    public LayerMask groundLayers = 1;

    [Header("Renkler")]
    [Tooltip("Tehlikeli alanın sınırı.")]
    public Color outlineColor = new Color(1f, 0f, 0f, 1f);
    [Tooltip("Tehlikeli alanın içi.")]
    public Color areaColor = new Color(1f, 0f, 0f, 0.22f);
    [Tooltip("Vuruşa kalan süreyi gösteren dolgu. Sınıra değdiği an saldırı gelir.")]
    public Color fillColor = new Color(1f, 0f, 0f, 0.6f);
    [Tooltip("Nişan kilitlenince ve vuruş anında çakan renk.")]
    public Color flashColor = Color.white;

    [Header("Çizgiler (unit)")]
    [Min(0f)] public float outlineWidth = 0.07f;
    [Tooltip("Şeritte yön gösteren oklar arasındaki mesafe. 0 = ok yok.")]
    [Min(0f)] public float chevronSpacing = 1.1f;
    [Tooltip("Okların nişan sırasında akma hızı. Kilitlenince dururlar.")]
    [Min(0f)] public float chevronSpeed = 4f;

    [Header("Tempo (saniye)")]
    [Min(0.01f)] public float appearDuration = 0.1f;
    [Min(0.01f)] public float lockFlashDuration = 0.14f;
    [Min(0.01f)] public float strikeFlashDuration = 0.16f;
    [Min(0.01f)] public float cancelDuration = 0.1f;
}
