using System.Collections.Generic;
using UnityEngine;

/// <summary>Yerdeki tek bir saldırı işareti. Saldıran her kare yerini ve doluluğunu günceller.</summary>
public class Telegraph
{
    internal enum Phase { Aiming, Locked, Struck, Cancelled }

    internal TelegraphStyleSO style;
    internal MeshRenderer renderer;
    internal AttackArea area;
    internal Vector3 origin;
    internal Vector3 direction;
    internal Phase phase;
    internal float age;
    internal float phaseAge;
    internal float height;

    /// <summary>0 = hazırlık başladı, 1 = vuruş anı.</summary>
    public float Progress { get; set; }

    /// <summary>Şeridin baştan bu kadarı silinir. Dash geçtikçe arkasında kalan yer artık tehlikeli değildir.</summary>
    public float Cut { get; set; }

    public bool IsLocked => phase == Phase.Locked;
    internal bool IsOver => phase == Phase.Struck || phase == Phase.Cancelled;

    public void Place(in AttackArea area, Vector3 origin, Vector3 direction)
    {
        this.area = area;
        this.origin = origin;
        this.direction = direction;
    }

    /// <summary>Nişan dondu: işaret bir kez beyaz çakar.</summary>
    public void Lock()
    {
        if (phase == Phase.Aiming) Enter(Phase.Locked);
    }

    /// <summary>Saldırı indi: alan beyaz parlar ve kaybolur.</summary>
    public void Strike()
    {
        if (!IsOver) Enter(Phase.Struck);
    }

    /// <summary>Saldırı yarıda kesildi: işaret sönüp gider.</summary>
    public void Cancel()
    {
        if (!IsOver) Enter(Phase.Cancelled);
    }

    private void Enter(Phase next)
    {
        phase = next;
        phaseAge = 0f;
    }
}

/// <summary>
/// Saldırı işaretlerini zemine çizer. Neyin ne zaman gösterileceğine saldıranlar karar verir, bu sınıf
/// saldırıyı bilmez. İlk kullanımda sahnede kendini oluşturur, biten işaretler tekrar kullanılır.
/// </summary>
public class GroundTelegraphs : MonoBehaviour
{
    private const float Lift = 0.02f;   // zeminle aynı yükseklikte titremesin
    private const float Margin = 0.1f;  // kenar yumuşatması kesilmesin
    private const float GroundSearchDistance = 10f;

    private static readonly int ShapeID = Shader.PropertyToID("_Shape");
    private static readonly int StateID = Shader.PropertyToID("_State");
    private static readonly int LineID = Shader.PropertyToID("_Line");
    private static readonly int OutlineColorID = Shader.PropertyToID("_OutlineColor");
    private static readonly int AreaColorID = Shader.PropertyToID("_AreaColor");
    private static readonly int FillColorID = Shader.PropertyToID("_FillColor");
    private static readonly int FlashColorID = Shader.PropertyToID("_FlashColor");

    private static GroundTelegraphs current;

    private readonly List<Telegraph> active = new List<Telegraph>();
    private readonly Stack<MeshRenderer> pool = new Stack<MeshRenderer>();
    private MaterialPropertyBlock block;
    private Mesh quad;

    public int ActiveCount => active.Count;

    public static Telegraph Show(TelegraphStyleSO style, in AttackArea area, Vector3 origin, Vector3 direction)
    {
        var telegraph = new Telegraph { style = style };
        telegraph.Place(area, origin, direction);

        // Görünüş atanmamışsa saldırı yine çalışsın, sadece çizilmesin
        if (style == null || style.material == null) return telegraph;

        if (current == null) current = new GameObject("GroundTelegraphs").AddComponent<GroundTelegraphs>();
        current.Add(telegraph);
        return telegraph;
    }

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        quad = CreateQuad();
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
        Destroy(quad);
    }

    private void Add(Telegraph telegraph)
    {
        telegraph.height = Physics.Raycast(telegraph.origin + Vector3.up, Vector3.down, out RaycastHit hit,
            GroundSearchDistance, telegraph.style.groundLayers, QueryTriggerInteraction.Ignore)
            ? hit.point.y
            : telegraph.origin.y;

        telegraph.renderer = pool.Count > 0 ? pool.Pop() : CreateRenderer();
        telegraph.renderer.sharedMaterial = telegraph.style.material;
        active.Add(telegraph);
        Draw(telegraph);
        telegraph.renderer.enabled = true;
    }

    // LateUpdate: saldıranlar o kare için yerini ve doluluğunu yazmış olsun
    private void LateUpdate()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Telegraph telegraph = active[i];
            telegraph.age += Time.deltaTime;
            telegraph.phaseAge += Time.deltaTime;

            if (telegraph.IsOver && telegraph.phaseAge >= ExitDuration(telegraph))
            {
                telegraph.renderer.enabled = false;
                pool.Push(telegraph.renderer);
                active.RemoveAt(i);
                continue;
            }

            Draw(telegraph);
        }
    }

    private static float ExitDuration(Telegraph telegraph) => telegraph.phase == Telegraph.Phase.Struck
        ? telegraph.style.strikeFlashDuration
        : telegraph.style.cancelDuration;

    private void Draw(Telegraph telegraph)
    {
        TelegraphStyleSO style = telegraph.style;
        AttackArea area = telegraph.area;
        bool strip = area.shape == AttackShape.Strip;

        Vector3 direction = Vector3.ProjectOnPlane(telegraph.direction, Vector3.up);
        if (direction.sqrMagnitude < 0.0001f) direction = Vector3.forward;
        direction.Normalize();

        Vector3 position = telegraph.origin;
        position.y = telegraph.height + Lift;
        if (strip) position += direction * (area.size * 0.5f);

        Transform t = telegraph.renderer.transform;
        t.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.up));
        t.localScale = strip
            ? new Vector3(area.width + Margin * 2f, 1f, area.size + Margin * 2f)
            : new Vector3((area.size + Margin) * 2f, 1f, (area.size + Margin) * 2f);

        float inner = area.shape == AttackShape.Ring ? area.innerSize : 0f;
        float halfAngle = area.shape == AttackShape.Cone ? area.angle * 0.5f * Mathf.Deg2Rad : Mathf.PI;

        float open = Mathf.Clamp01(telegraph.age / style.appearDuration);
        float flash = 0f;
        float alpha = 1f;
        switch (telegraph.phase)
        {
            case Telegraph.Phase.Locked:
                flash = 1f - Mathf.Clamp01(telegraph.phaseAge / style.lockFlashDuration);
                break;
            case Telegraph.Phase.Struck:
                flash = 1f;
                alpha = 1f - Mathf.Pow(telegraph.phaseAge / style.strikeFlashDuration, 2f);
                break;
            case Telegraph.Phase.Cancelled:
                alpha = 1f - telegraph.phaseAge / style.cancelDuration;
                break;
        }

        float flow = telegraph.phase == Telegraph.Phase.Aiming ? telegraph.age : telegraph.age - telegraph.phaseAge;

        block.SetVector(ShapeID, new Vector4(strip ? 1f : 0f, area.size, strip ? area.width * 0.5f : inner, halfAngle));
        block.SetVector(StateID, new Vector4(telegraph.Progress, telegraph.Cut, flash, alpha));
        block.SetVector(LineID, new Vector4(style.outlineWidth, style.chevronSpacing, flow * style.chevronSpeed, open));
        block.SetColor(OutlineColorID, style.outlineColor);
        block.SetColor(AreaColorID, style.areaColor);
        block.SetColor(FillColorID, style.fillColor);
        block.SetColor(FlashColorID, style.flashColor);
        telegraph.renderer.SetPropertyBlock(block);
    }

    private MeshRenderer CreateRenderer()
    {
        var go = new GameObject("Telegraph");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = quad;

        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.enabled = false;
        return r;
    }

    /// <summary>Zemine yatık, kenarı 1 birim olan kare.</summary>
    private static Mesh CreateQuad()
    {
        var mesh = new Mesh { name = "TelegraphQuad" };
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f),
            new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f),
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
        return mesh;
    }
}
