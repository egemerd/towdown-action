using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zeminde açılıp kapanan delikler. İçinden ne çıktığını bilmez, sadece görüntüdür: zeminin collider'ı
/// yerinde kalır. İlk kullanımda sahnede kendini oluşturur.
///
/// Her delik iki parçadan oluşur: zemin shader'ı yuvarlağın içini çizmez (GroundHoles.hlsl), kesiğin kenarına da
/// zemine kalınlık veren bir duvar halkası konur. Halkanın dibi yoktur, içinden gerçekten arkadaki boşluk görünür.
/// </summary>
public class GroundHoles : MonoBehaviour
{
    public const int MaxCount = 32; // GroundHoles.hlsl'deki MAX_GROUND_HOLES ile aynı olmalı

    /// <summary>Açık bir delik. Kapanması için Close çağrılmalıdır.</summary>
    public class Hole
    {
        internal GroundHoleSO look;
        internal MeshRenderer wall;
        internal Vector3 center;
        internal float fullRadius;
        internal float elapsed;
        internal float closeFrom;
        internal bool closing;

        public float Radius { get; internal set; }
        public bool IsClosed { get; internal set; }

        /// <summary>Kapanmaya başlar. Birden fazla çağrılabilir.</summary>
        public void Close()
        {
            if (closing) return;

            closing = true;
            closeFrom = Radius;
            elapsed = 0f;
        }
    }

    private const int Segments = 48;
    private const float WallPadding = 0.01f; // duvar, zemindeki kesiğin arkasında kalsın

    private static readonly int HolesID = Shader.PropertyToID("_GroundHoles");
    private static readonly int RimColorsID = Shader.PropertyToID("_GroundHoleRimColors");
    private static readonly int CountID = Shader.PropertyToID("_GroundHoleCount");
    private static readonly int RimColorID = Shader.PropertyToID("_RimColor");

    private static GroundHoles current;

    private readonly List<Hole> open = new List<Hole>();
    private readonly Stack<MeshRenderer> pool = new Stack<MeshRenderer>();
    private readonly Vector4[] shapes = new Vector4[MaxCount];
    private readonly Vector4[] rimColors = new Vector4[MaxCount];
    private Mesh wallMesh;

    public int OpenCount => open.Count;

    /// <param name="center">Zeminin üstündeki nokta.</param>
    public static Hole Open(GroundHoleSO look, Vector3 center, float radius)
    {
        if (current == null) current = new GameObject("GroundHoles").AddComponent<GroundHoles>();
        return current.OpenInternal(look, center, radius);
    }

    private void Awake() => wallMesh = CreateWallMesh();

    private void OnDestroy()
    {
        if (current == this) current = null;
        Shader.SetGlobalFloat(CountID, 0f);
        Destroy(wallMesh);
    }

    private Hole OpenInternal(GroundHoleSO look, Vector3 center, float radius)
    {
        var hole = new Hole
        {
            look = look,
            wall = pool.Count > 0 ? pool.Pop() : CreateWall(),
            center = center,
            fullRadius = radius,
        };

        hole.wall.sharedMaterial = look.material;
        hole.wall.transform.position = center;
        open.Add(hole);
        enabled = true;
        return hole;
    }

    // LateUpdate: bu karede açılan ve kapanan delikler aynı karede çizilsin
    private void LateUpdate()
    {
        for (int i = open.Count - 1; i >= 0; i--)
        {
            Hole hole = open[i];
            Animate(hole, Time.deltaTime);
            if (!hole.IsClosed) continue;

            hole.wall.enabled = false;
            pool.Push(hole.wall);
            open.RemoveAt(i);
        }

        Upload();
        if (open.Count == 0) enabled = false; // açık delik yokken hiçbir şey çalışmaz
    }

    private static void Animate(Hole hole, float deltaTime)
    {
        GroundHoleSO look = hole.look;
        hole.elapsed += deltaTime;

        if (hole.closing)
        {
            float t = hole.elapsed / look.closeDuration;
            hole.Radius = hole.closeFrom * Mathf.Max(0f, look.closeCurve.Evaluate(t));
            hole.IsClosed = t >= 1f;
        }
        else
        {
            hole.Radius = hole.fullRadius * Mathf.Max(0f, look.openCurve.Evaluate(hole.elapsed / look.openDuration));
        }

        float width = hole.Radius + WallPadding;
        hole.wall.transform.localScale = new Vector3(width, look.wallDepth, width);
        hole.wall.enabled = hole.Radius > 0.001f;
    }

    private void Upload()
    {
        int count = Mathf.Min(open.Count, MaxCount);
        for (int i = 0; i < count; i++)
        {
            Hole hole = open[i];
            float rim = Mathf.Min(hole.look.rimWidth, hole.Radius); // kapanırken çizgi de incelsin
            shapes[i] = new Vector4(hole.center.x, hole.center.z, hole.Radius, rim);
            rimColors[i] = hole.look.material.GetColor(RimColorID).linear;
        }

        Shader.SetGlobalVectorArray(HolesID, shapes);
        Shader.SetGlobalVectorArray(RimColorsID, rimColors);
        Shader.SetGlobalFloat(CountID, count);
    }

    private MeshRenderer CreateWall()
    {
        var go = new GameObject("Hole");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = wallMesh;

        MeshRenderer wall = go.AddComponent<MeshRenderer>();
        wall.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        wall.receiveShadows = false;
        wall.enabled = false;
        return wall;
    }

    /// <summary>Yarıçapı ve derinliği 1 olan, üstü ve altı açık silindir. Yüzleri içeri bakar.</summary>
    private static Mesh CreateWallMesh()
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();

        for (int i = 0; i <= Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            vertices.Add(side);
            vertices.Add(side + Vector3.down);
            normals.Add(-side);
            normals.Add(-side);
            if (i == Segments) break;

            int v = i * 2;
            triangles.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 });
        }

        var mesh = new Mesh { name = "GroundHoleWall" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
