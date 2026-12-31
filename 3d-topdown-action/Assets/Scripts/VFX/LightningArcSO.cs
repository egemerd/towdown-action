using UnityEngine;

/// <summary>İki nokta arasında çakan yıldırım çizgisinin görünüşü.</summary>
[CreateAssetMenu(fileName = "LightningArc", menuName = "VFX/Lightning Arc", order = 5)]
public class LightningArcSO : ScriptableObject
{
    [Tooltip("Vertex rengini kullanan, ışıksız bir materyal.")]
    public Material material;
    public Color color = Color.white;
    public Color outlineColor = Color.black;
    [Min(0.01f)] public float width = 0.14f;
    [Min(0f)] public float outlineWidth = 0.06f;
    [Min(0.02f)] public float duration = 0.2f;
    [Tooltip("Çizginin kırılma miktarı (unit).")]
    [Min(0f)] public float jitter = 0.4f;
    [Tooltip("Kırıkların yeniden dağılma aralığı (saniye).")]
    [Min(0.01f)] public float rejitterInterval = 0.05f;

    public void Play(Vector3 from, Vector3 to)
    {
        if (material != null) new GameObject("LightningArc").AddComponent<LightningArc>().Begin(this, from, to);
    }
}
