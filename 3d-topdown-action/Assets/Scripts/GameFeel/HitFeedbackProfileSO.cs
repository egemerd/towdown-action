using UnityEngine;

/// <summary>
/// Bir hit landığında tetiklenecek feel efektlerinin tümü.
/// Farklı attack türleri için farklı profile asset'leri yaratılabilir:
/// LightHitProfile, HeavyHitProfile, CriticalHitProfile vs.
/// </summary>
[CreateAssetMenu(fileName = "HitFeedbackProfile", menuName = "Combat/Hit Feedback Profile", order = 4)]
public class HitFeedbackProfileSO : ScriptableObject
{
    [Header("Time Stop")]
    [Tooltip("Time.timeScale bu değere düşer. 0 = tam duruş, 0.05 = neredeyse duruş.")]
    [Range(0f, 0.5f)]
    public float timeStopScale = 0.05f;

    [Tooltip("Time stop süresi (unscaled saniye).")]
    [Range(0f, 0.3f)]
    public float timeStopDuration = 0.06f;

    [Header("Screen Shake")]
    [Tooltip("Shake şiddeti. 0 = yok, 0.5 = orta, 1+ = güçlü.")]
    public float shakeMagnitude = 0.3f;
    [Range(0f, 0.5f)]
    public float shakeDuration = 0.15f;

    [Header("Enemy Hit Flash")]
    public Color flashColor = Color.white;
    [Tooltip("Flash zirve süresi (renk tam parlak).")]
    [Range(0f, 0.2f)]
    public float flashHoldDuration = 0.05f;
    [Tooltip("Flash geri sönme süresi.")]
    [Range(0f, 0.3f)]
    public float flashFadeDuration = 0.1f;
}