using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kaybedilen canı gövdeyi dolduran kan olarak gösterir. Enemy shader'ını kullanan her karaktere takılır:
/// can tamken boş, ölürken tepeye kadar doludur. Vuruşta kan çalkalanır.
/// Kan karakterin kendi yukarı yönünde yükselir; mesh'in ekseni ve gövdenin kaç parça olduğu fark etmez.
/// </summary>
public class BloodFill : MonoBehaviour
{
    [Tooltip("Enemy shader'lı renderer. Boşsa child'lardaki uygun tüm mesh'ler tek gövde gibi dolar.")]
    [SerializeField] private Renderer target;

    [Tooltip("Modelin altında zemine gömülü kalan pay (0-1). Kan bunun üstünden başlar, " +
             "yoksa ilk hasarlar görünmez.")]
    [SerializeField, Range(0f, 0.9f)] private float hiddenBottom = 0f;

    [Tooltip("Kanın yeni seviyesine çıkma süresi (saniye).")]
    [SerializeField, Min(0f)] private float riseTime = 0.25f;

    [Header("Çalkalanma")]
    [Tooltip("Vuruşta dalganın kaç katına çıkacağı. 1 = çalkalanma yok.")]
    [SerializeField, Min(1f)] private float sloshMultiplier = 2.5f;
    [Tooltip("Çalkalanmanın durulma süresi (saniye).")]
    [SerializeField, Min(0.01f)] private float sloshDuration = 0.6f;

    private static readonly int FillAmountID = Shader.PropertyToID("_FillAmount");
    private static readonly int WaveAmplitudeID = Shader.PropertyToID("_WaveAmplitude");
    private static readonly int FillAxisID = Shader.PropertyToID("_FillAxis");
    private static readonly int WaveAxisID = Shader.PropertyToID("_WaveAxis");
    private static readonly int BoundsMinID = Shader.PropertyToID("_BoundsMinY");
    private static readonly int BoundsMaxID = Shader.PropertyToID("_BoundsMaxY");

    private readonly List<Renderer> body = new List<Renderer>();

    private IHealthSource health;
    private MaterialPropertyBlock block;
    private float baseAmplitude;
    private float level;         // ekrandaki seviye, 0-1
    private float levelVelocity;
    private float lastHealth;
    private float slosh;         // 1 = yeni vuruldu, 0 = durgun

    private void Awake()
    {
        health = GetComponent<IHealthSource>();

        if (target != null) AddToBody(target);
        else foreach (Renderer r in GetComponentsInChildren<Renderer>()) AddToBody(r);

        if (health == null || body.Count == 0)
        {
            Debug.LogError("[BloodFill] Can kaynağı veya _FillAmount kullanan renderer bulunamadı!", this);
            enabled = false;
            return;
        }

        block = new MaterialPropertyBlock();
        baseAmplitude = body[0].sharedMaterial.GetFloat(WaveAmplitudeID);
        MeasureBody();
    }

    private void AddToBody(Renderer r)
    {
        if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(FillAmountID)) body.Add(r);
    }

    /// <summary>Gövdenin altını ve üstünü bulur, her parçaya kendi mesh ekseninde anlatır.</summary>
    private void MeasureBody()
    {
        float bottom = float.PositiveInfinity;
        float top = float.NegativeInfinity;

        foreach (Renderer r in body)
        {
            Matrix4x4 toRoot = ToRoot(r);
            Vector3 up = toRoot.GetRow(1);
            Bounds bounds = r.localBounds;
            float center = toRoot.MultiplyPoint3x4(bounds.center).y;
            float extent = Mathf.Abs(up.x) * bounds.extents.x + Mathf.Abs(up.y) * bounds.extents.y +
                           Mathf.Abs(up.z) * bounds.extents.z;
            bottom = Mathf.Min(bottom, center - extent);
            top = Mathf.Max(top, center + extent);
        }

        // Dalga sıklığı materyalde mesh'in kendi biriminde ayarlıdır
        float unit = ((Vector3)ToRoot(body[0]).GetRow(1)).magnitude;

        foreach (Renderer r in body)
        {
            Matrix4x4 toRoot = ToRoot(r);
            r.GetPropertyBlock(block);
            block.SetVector(FillAxisID, (Vector3)toRoot.GetRow(1));
            block.SetVector(WaveAxisID, (Vector3)(toRoot.GetRow(0) - toRoot.GetRow(2)) / unit);
            block.SetFloat(BoundsMinID, bottom - toRoot.m13);
            block.SetFloat(BoundsMaxID, top - toRoot.m13);
            r.SetPropertyBlock(block);
        }
    }

    private Matrix4x4 ToRoot(Renderer r) => transform.worldToLocalMatrix * r.transform.localToWorldMatrix;

    private void Start()
    {
        lastHealth = health.CurrentHealth;
        level = LostHealth;
        Apply();
    }

    private float LostHealth => health.MaxHealth > 0f ? 1f - health.CurrentHealth / health.MaxHealth : 0f;

    private void Update()
    {
        if (health.CurrentHealth < lastHealth) slosh = 1f;
        lastHealth = health.CurrentHealth;

        float lost = LostHealth;
        if (slosh <= 0f && level == lost) return; // kan durgun, dalgayı shader kendi yürütür

        slosh = Mathf.MoveTowards(slosh, 0f, Time.deltaTime / sloshDuration);
        if (level != lost)
        {
            level = Mathf.SmoothDamp(level, lost, ref levelVelocity, riseTime);
            if (Mathf.Abs(level - lost) < 0.0005f) level = lost;
        }

        Apply();
    }

    private void Apply()
    {
        float amplitude = baseAmplitude * Mathf.Lerp(1f, sloshMultiplier, slosh * slosh);

        // Dalga payı: seviye 0'da dalga gövdeye taşmasın, 1'de çukurları boş kalmasın.
        // Vuruştaki ek dalga, neredeyse boş veya dolu gövdede taşmaması için uçlarda kısılır.
        amplitude = Mathf.Min(amplitude, baseAmplitude + Mathf.Min(level, 1f - level));
        float fill = Mathf.Lerp(hiddenBottom - baseAmplitude, 1f + baseAmplitude, level);

        foreach (Renderer r in body)
        {
            // Hit flash aynı block'a renk yazar, üstüne ekliyoruz
            r.GetPropertyBlock(block);
            block.SetFloat(FillAmountID, fill);
            block.SetFloat(WaveAmplitudeID, amplitude);
            r.SetPropertyBlock(block);
        }
    }
}
