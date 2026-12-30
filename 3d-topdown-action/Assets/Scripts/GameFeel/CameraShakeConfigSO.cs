using UnityEngine;

/// <summary>
/// Bir kamera shake'in tüm parametrelerini içeren preset.
/// Farklı shake türleri için farklı asset'ler yaratılır:
/// AttackHitShake, HeavyImpactShake, DeathShake vs.
/// </summary>
[CreateAssetMenu(fileName = "CameraShakeProfile", menuName = "Combat/Camera Shake Profile", order = 7)]
public class CameraShakeProfileSO : ScriptableObject
{
    [Header("Base Shake")]
    [Tooltip("Random position offset şiddeti.")]
    [Range(0f, 2f)]
    public float positionMagnitude = 0.3f;

    [Tooltip("Shake'in toplam süresi (saniye).")]
    [Range(0.05f, 1f)]
    public float duration = 0.25f;

    [Header("Tilt (rotation shake)")]
    [Tooltip("Kameranın Z ekseninde tilt açısı (derece). Pozitif = sağa, negatif = sola. " +
             "Direction multiplier ile ters çevirebilirsin.")]
    [Range(-15f, 15f)]
    public float tiltAngle = 4f;

    [Header("Zoom (FOV / orthographic size)")]
    [Tooltip("Zoom in miktarı. Perspective camera'da FOV azalır, ortho'da size azalır.")]
    [Range(0f, 10f)]
    public float zoomAmount = 2f;

    [Header("Spring")]
    [Tooltip("Spring stiffness. Yüksek = daha hızlı hedefe döner, düşük = yavaş salınım.")]
    [Range(1f, 200f)]
    public float springStiffness = 80f;

    [Tooltip("Spring damping. Yüksek = az salınım (kritik damping), düşük = daha fazla salınım.")]
    [Range(0.1f, 20f)]
    public float springDamping = 8f;

    [Header("Falloff")]
    [Tooltip("Shake şiddeti zamanla nasıl azalır. 1'den 0'a inen bir curve olmalı.")]
    public AnimationCurve intensityFalloff = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
}