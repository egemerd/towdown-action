using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Visual root'u kısa süreliğine squash & stretch ile deforme eder. Player ve enemy ortak kullanır.
/// Logic root'un scale'ini ETKİLEMEZ — collider ve fizik intakt kalır.
/// </summary>
public abstract class SquashDeformer : MonoBehaviour
{
    [Header("Config")]
    [Tooltip("Default squash preset'i. TriggerSquash'a config verilmezse bu kullanılır.")]
    [SerializeField] private EnemySquashConfigSO defaultConfig;

    [Header("Target")]
    [Tooltip("Ölçeklenecek transform. Bu transform'un altında visual mesh yer alır, " +
             "collider'lar burada OLMAMALIDIR.")]
    [SerializeField] private Transform squashRoot;

    // Cached original state — restore için
    private Vector3 originalLocalScale;
    private Quaternion originalLocalRotation;

    private Coroutine squashRoutine;

    public bool IsSquashing => squashRoutine != null;

    public event Action OnSquashStarted;
    public event Action OnSquashEnded;

    private void Awake()
    {
        if (squashRoot == null)
        {
            Debug.LogError($"[{GetType().Name}] squashRoot atanmamış! {name}", this);
            enabled = false;
            return;
        }

        // Asset ölçekleri farklı olabilir, (1,1,1) hardcode etmek yanlış
        originalLocalScale = squashRoot.localScale;
        originalLocalRotation = squashRoot.localRotation;
    }

    /// <summary>
    /// Squash tetikler. direction world-space. configOverride null ise defaultConfig kullanılır.
    /// duration 0'dan büyükse config'teki sürenin yerine geçer.
    /// </summary>
    public void TriggerSquash(Vector3 direction, EnemySquashConfigSO configOverride = null, float duration = 0f)
    {
        var activeConfig = configOverride != null ? configOverride : defaultConfig;
        if (activeConfig == null || squashRoot == null) return;

        // Devam eden squash varsa iptal et, yeni hit tazeleyecek
        if (squashRoutine != null)
        {
            StopCoroutine(squashRoutine);
            // Scale'i reset ETMİYORUZ, yeni coroutine ilk frame'de zaten yazar.
            // Rotation reset lazım çünkü yeni hit farklı yönden gelebilir.
            squashRoot.localRotation = originalLocalRotation;
        }

        squashRoutine = StartCoroutine(SquashRoutine(direction, activeConfig, duration > 0f ? duration : activeConfig.duration));
    }

    private IEnumerator SquashRoutine(Vector3 direction, EnemySquashConfigSO cfg, float duration)
    {
        OnSquashStarted?.Invoke();

        // Yönü XZ düzlemine izdüşür (top-down)
        Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
        if (flatDir.sqrMagnitude < 0.0001f) flatDir = squashRoot.forward; // fallback
        flatDir.Normalize();

        // Alignment: pivot'u impact yönüne çevir
        // Böylece pivot'un LOCAL Z ekseni = hit ekseni, LOCAL X = perpendicular
        if (cfg.alignToHitDirection)
        {
            Transform parent = squashRoot.parent;
            Vector3 localDir = parent != null ? parent.InverseTransformDirection(flatDir) : flatDir;
            squashRoot.localRotation = Quaternion.LookRotation(localDir, Vector3.up);
        }

        Vector3 squashedScale = new Vector3(
            originalLocalScale.x * cfg.stretchAxisScale,
            originalLocalScale.y * cfg.verticalScale,
            originalLocalScale.z * cfg.squashAxisScale
        );

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float amount = cfg.squashCurve.Evaluate(Mathf.Clamp01(elapsed / duration));

            // LerpUnclamped — curve overshoot ederse (negatif veya >1) scale de overshoot etsin
            squashRoot.localScale = Vector3.LerpUnclamped(originalLocalScale, squashedScale, amount);
            yield return null;
        }

        // Kesin restore — floating point sürüklenmesi olmasın
        squashRoot.localScale = originalLocalScale;
        squashRoot.localRotation = originalLocalRotation;

        squashRoutine = null;
        OnSquashEnded?.Invoke();
    }

    /// <summary>
    /// Squash'ı zorla durdur ve original state'e döndür.
    /// Death, disable veya scene reset senaryolarında çağırılır.
    /// </summary>
    public void StopSquash()
    {
        if (squashRoutine == null) return;

        StopCoroutine(squashRoutine);
        squashRoutine = null;
        squashRoot.localScale = originalLocalScale;
        squashRoot.localRotation = originalLocalRotation;
        OnSquashEnded?.Invoke();
    }

    private void OnDisable() => StopSquash();
}
