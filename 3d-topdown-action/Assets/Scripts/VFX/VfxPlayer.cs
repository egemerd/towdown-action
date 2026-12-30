using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Flipbook efektlerini oynatır. İlk kullanımda sahnede kendini oluşturur; biten efektler silinmez,
/// havuza dönüp tekrar kullanılır.
/// </summary>
public class VfxPlayer : MonoBehaviour
{
    /// <summary>Oynayan bir efekti erken durdurmak için. Efekt zaten bittiyse Stop etkisizdir.</summary>
    public readonly struct Handle
    {
        private readonly Instance instance;
        private readonly int playId;

        internal Handle(Instance instance)
        {
            this.instance = instance;
            playId = instance.playId;
        }

        public bool IsPlaying => instance != null && instance.playId == playId && instance.vfx != null;

        public void Stop()
        {
            if (IsPlaying) instance.stopped = true;
        }
    }

    internal class Instance
    {
        public Transform transform;
        public MeshRenderer renderer;
        public FlipbookVfxSO vfx; // havuzdayken null
        public Transform follow;
        public bool hasFollow;
        public Vector3 offset;
        public Vector3 direction;
        public float angle;
        public float elapsed;
        public float duration;
        public int playId;
        public bool stopped;
    }

    private static readonly int MainTexID = Shader.PropertyToID("_MainTex");
    private static readonly int GridID = Shader.PropertyToID("_Grid");
    private static readonly int FrameID = Shader.PropertyToID("_Frame");
    private static readonly int ColorID = Shader.PropertyToID("_Color");
    private static readonly int OutlineColorID = Shader.PropertyToID("_OutlineColor");
    private static readonly int OutlineWidthID = Shader.PropertyToID("_OutlineWidth");
    private static readonly int DepthBiasID = Shader.PropertyToID("_DepthBias");

    private static VfxPlayer current;

    private readonly List<Instance> active = new List<Instance>();
    private readonly Stack<Instance> pool = new Stack<Instance>();
    private MaterialPropertyBlock block;
    private Mesh quad;
    private Camera cam;

    public int ActiveCount => active.Count;
    public int PooledCount => pool.Count;

    /// <summary>
    /// Efekti oynatır. vfx boşsa hiçbir şey yapmaz, bu yüzden config alanları boş bırakılabilir.
    /// </summary>
    /// <param name="direction">Sheet'in +X ekseninin bakacağı dünya yönü.</param>
    /// <param name="follow">Verilirse efekt bu transform'u takip eder.</param>
    /// <param name="scale">Asset'teki boyutun çarpanı (ör. saldırı menzili statı).</param>
    /// <param name="duration">0'dan büyükse asset'teki sürenin yerine geçer.</param>
    /// <param name="mirror">Verilirse rastgele aynalama yerine bu kullanılır.</param>
    public static Handle Play(FlipbookVfxSO vfx, Vector3 position, Vector3 direction = default,
                              Transform follow = null, float scale = 1f, float duration = 0f, bool? mirror = null)
    {
        if (vfx == null || vfx.sheet == null || vfx.material == null) return default;

        if (current == null) current = new GameObject("VfxPlayer").AddComponent<VfxPlayer>();
        return current.PlayInternal(vfx, position, direction, follow, scale, duration, mirror);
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

    private Handle PlayInternal(FlipbookVfxSO vfx, Vector3 position, Vector3 direction,
                                Transform follow, float scale, float duration, bool? mirror)
    {
        Instance item = pool.Count > 0 ? pool.Pop() : CreateInstance();

        item.vfx = vfx;
        item.playId++;
        item.stopped = false;
        item.elapsed = 0f;
        item.duration = duration > 0f ? duration : vfx.duration;
        item.follow = follow;
        item.hasFollow = follow != null;
        item.offset = position + Vector3.up * vfx.heightOffset - (item.hasFollow ? follow.position : Vector3.zero);
        item.direction = vfx.alignToDirection ? direction : Vector3.zero;
        item.angle = Random.Range(-vfx.angleVariation, vfx.angleVariation);

        float size = vfx.size * scale * (1f + Random.Range(-vfx.sizeVariation, vfx.sizeVariation));
        bool flip = mirror ?? (vfx.randomMirror && Random.value < 0.5f);
        item.transform.localScale = new Vector3(size, flip ? -size : size, size);

        item.renderer.sharedMaterial = vfx.material;
        active.Add(item);
        Place(item);
        Draw(item);
        item.renderer.enabled = true;
        return new Handle(item);
    }

    // LateUpdate: takip edilen karakter ve kamera o kare için yerini almış olsun
    private void LateUpdate()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Instance item = active[i];
            item.elapsed += item.vfx.ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;

            if (item.stopped || item.elapsed >= item.duration)
            {
                item.renderer.enabled = false;
                item.vfx = null;
                item.follow = null;
                active.RemoveAt(i);
                pool.Push(item);
                continue;
            }

            Place(item);
            Draw(item);
        }
    }

    private void Place(Instance item)
    {
        if (item.follow != null)
            item.transform.position = item.follow.position + item.offset;
        else if (!item.hasFollow)
            item.transform.position = item.offset;
        // Takip edilen yok olduysa son yerinde kalır

        item.transform.rotation = item.vfx.orientation == VfxOrientation.Ground
            ? GroundRotation(item)
            : BillboardRotation(item);
    }

    private static Quaternion GroundRotation(Instance item)
    {
        Vector3 dir = Vector3.ProjectOnPlane(item.direction, Vector3.up);
        if (dir.sqrMagnitude < 0.0001f) dir = Vector3.right;
        dir = Quaternion.AngleAxis(item.angle, Vector3.up) * dir.normalized;
        return Quaternion.LookRotation(Vector3.down, Vector3.Cross(Vector3.down, dir));
    }

    private Quaternion BillboardRotation(Instance item)
    {
        if (cam == null) cam = Camera.main;
        Quaternion facing = cam != null ? cam.transform.rotation : Quaternion.identity;

        float angle = item.angle;
        Vector3 local = Quaternion.Inverse(facing) * item.direction;
        if (local.x * local.x + local.y * local.y > 0.0001f)
            angle += Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;

        return facing * Quaternion.Euler(0f, 0f, angle);
    }

    private void Draw(Instance item)
    {
        FlipbookVfxSO vfx = item.vfx;
        block.SetTexture(MainTexID, vfx.sheet);
        block.SetVector(GridID, new Vector4(vfx.columns, vfx.rows, 0f, 0f));
        block.SetFloat(FrameID, item.elapsed / item.duration * vfx.FrameCount);
        block.SetColor(ColorID, vfx.color);
        block.SetColor(OutlineColorID, vfx.outlineColor);
        block.SetFloat(OutlineWidthID, vfx.outlineWidth);
        block.SetFloat(DepthBiasID, vfx.depthBias);
        item.renderer.SetPropertyBlock(block);
    }

    private Instance CreateInstance()
    {
        var go = new GameObject("Vfx");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = quad;

        MeshRenderer meshRenderer = go.AddComponent<MeshRenderer>();
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        return new Instance { transform = go.transform, renderer = meshRenderer };
    }

    private static Mesh CreateQuad()
    {
        var mesh = new Mesh { name = "VfxQuad" };
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f)
        };
        mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        mesh.RecalculateBounds();
        return mesh;
    }
}
