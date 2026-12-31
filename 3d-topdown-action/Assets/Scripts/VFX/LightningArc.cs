using UnityEngine;

/// <summary>Kırık çizgiyi çizer, incelterek kaybeder ve kendini siler. LightningArcSO.Play ile oluşturulur.</summary>
public class LightningArc : MonoBehaviour
{
    private const float SegmentLength = 0.8f;

    private LightningArcSO look;
    private LineRenderer outline;
    private LineRenderer line;
    private Vector3[] points;
    private Vector3 from;
    private Vector3 to;
    private float elapsed;
    private float nextJitter;

    public void Begin(LightningArcSO look, Vector3 from, Vector3 to)
    {
        this.look = look;
        this.from = from;
        this.to = to;
        points = new Vector3[Mathf.Max(3, Mathf.CeilToInt(Vector3.Distance(from, to) / SegmentLength) + 1)];

        outline = CreateLine("Outline", look.outlineColor, 0);
        line = CreateLine("Line", look.color, 1);
        Jitter();
        Draw(1f);
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime; // hitstop sırasında da oynasın
        if (elapsed >= look.duration)
        {
            Destroy(gameObject);
            return;
        }

        if (elapsed >= nextJitter) Jitter();
        Draw(1f - elapsed / look.duration);
    }

    private void Jitter()
    {
        nextJitter = elapsed + look.rejitterInterval;
        for (int i = 0; i < points.Length; i++)
        {
            bool isEnd = i == 0 || i == points.Length - 1;
            Vector3 offset = isEnd ? Vector3.zero : Random.insideUnitSphere * look.jitter;
            points[i] = Vector3.Lerp(from, to, i / (points.Length - 1f)) + offset;
        }

        outline.SetPositions(points);
        line.SetPositions(points);
    }

    private void Draw(float thickness)
    {
        line.widthMultiplier = look.width * thickness;
        outline.widthMultiplier = (look.width + look.outlineWidth * 2f) * thickness;
    }

    private LineRenderer CreateLine(string childName, Color color, int order)
    {
        var child = new GameObject(childName);
        child.transform.SetParent(transform, false);

        LineRenderer r = child.AddComponent<LineRenderer>();
        r.sharedMaterial = look.material;
        r.positionCount = points.Length;
        r.startColor = r.endColor = color;
        r.sortingOrder = order;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return r;
    }
}
