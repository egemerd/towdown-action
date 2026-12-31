using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Enemy hit alınca material rengini kısa süre flash ettirir. EnemyCore tetikler.
/// Component kapatılırsa flash olmaz (düşmanlarda kapalı, hasarı BloodFill gösterir).
/// Projedeki toon shader'lar rengi _MainColor'da, URP shader'ları _BaseColor'da tutar; ikisi de desteklenir.
/// </summary>
public class EnemyHitFlash : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Flash uygulanacak renderer. Boşsa child'lardaki tüm mesh'lere uygulanır.")]
    [SerializeField] private Renderer targetRenderer;

    [Header("Config")]
    [Tooltip("Default flash profili. Attack profile verilmezse bu kullanılır.")]
    [SerializeField] private HitFeedbackProfileSO defaultProfile;

    private struct FlashTarget
    {
        public Renderer renderer;
        public int colorProperty;
        public Color originalColor;
    }

    private static readonly int MainColorID = Shader.PropertyToID("_MainColor");
    private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");

    private readonly List<FlashTarget> targets = new List<FlashTarget>();

    // MaterialPropertyBlock — shared material'ı bozmaz
    private MaterialPropertyBlock mpb;
    private Coroutine flashRoutine;

    private void Awake()
    {
        mpb = new MaterialPropertyBlock();

        if (targetRenderer != null)
        {
            AddTarget(targetRenderer);
        }
        else
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                if (r is MeshRenderer || r is SkinnedMeshRenderer) AddTarget(r);
        }

        if (targets.Count == 0)
            Debug.LogError("EnemyHitFlash: _MainColor veya _BaseColor kullanan renderer bulunamadı!", this);
    }

    private void OnDisable()
    {
        if (flashRoutine == null) return;

        StopCoroutine(flashRoutine);
        flashRoutine = null;
        SetBlend(Color.white, 1f); // flash ortasında kapandıysa renk takılı kalmasın
    }

    private void AddTarget(Renderer r)
    {
        Material material = r.sharedMaterial;
        if (material == null) return;

        int property;
        if (material.HasProperty(MainColorID)) property = MainColorID;
        else if (material.HasProperty(BaseColorID)) property = BaseColorID;
        else return;

        targets.Add(new FlashTarget
        {
            renderer = r,
            colorProperty = property,
            originalColor = material.GetColor(property)
        });
    }

    /// <summary>
    /// Flash tetikle. Profile verilmezse defaultProfile kullanılır.
    /// </summary>
    public void Flash(HitFeedbackProfileSO profile = null)
    {
        if (!isActiveAndEnabled) return;

        HitFeedbackProfileSO p = profile != null ? profile : defaultProfile;
        if (p == null) return;

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(p));
    }

    private IEnumerator FlashRoutine(HitFeedbackProfileSO profile)
    {
        // Peak — anlık flash rengi
        SetBlend(profile.flashColor, 0f);
        yield return new WaitForSecondsRealtime(profile.flashHoldDuration);

        // Fade back — smooth geri dönüş
        float elapsed = 0f;
        while (elapsed < profile.flashFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            SetBlend(profile.flashColor, elapsed / profile.flashFadeDuration);
            yield return null;
        }

        SetBlend(profile.flashColor, 1f);
        flashRoutine = null;
    }

    /// <summary>t = 0 flash rengi, t = 1 orijinal renk.</summary>
    private void SetBlend(Color flashColor, float t)
    {
        foreach (FlashTarget target in targets)
        {
            if (target.renderer == null) continue;

            target.renderer.GetPropertyBlock(mpb);
            mpb.SetColor(target.colorProperty, Color.Lerp(flashColor, target.originalColor, t));
            target.renderer.SetPropertyBlock(mpb);
        }
    }
}
