using UnityEngine;

/// <summary>
/// Zeminde açılan deliğin görünüşü ve temposu. Yarıçapı deliği açan verir, böylece aynı asset küçük
/// ve büyük delikler için kullanılabilir. Açmak için: GroundHoles.Open(asset, nokta, yarıçap).
/// </summary>
[CreateAssetMenu(fileName = "GroundHole", menuName = "VFX/Ground Hole", order = 3)]
public class GroundHoleSO : ScriptableObject
{
    [Header("Görünüş")]
    [Tooltip("Deliğin duvarının materyali. Kenar çizgisi ve duvar renkleri buradadır.")]
    public Material material;
    [Tooltip("Zeminin delikten görünen kalınlığı (unit). Altı boşluktur, arka plan görünür.")]
    [Min(0.01f)] public float wallDepth = 0.35f;
    [Tooltip("Zemindeki kenar çizgisinin kalınlığı (unit).")]
    [Min(0f)] public float rimWidth = 0.07f;

    [Header("Açılma")]
    [Min(0.02f)] public float openDuration = 0.45f;
    [Tooltip("0 = kapalı, 1 = tam açık. 1'i biraz geçip dönerse delik esneyerek açılır.")]
    public AnimationCurve openCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.72f, 1.06f, 0f, 0f), new Keyframe(1f, 1f, 0f, 0f));

    [Header("Kapanma")]
    [Min(0.02f)] public float closeDuration = 0.35f;
    [Tooltip("1 = kapanmaya başladığı andaki boy, 0 = kapalı.")]
    public AnimationCurve closeCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
}
