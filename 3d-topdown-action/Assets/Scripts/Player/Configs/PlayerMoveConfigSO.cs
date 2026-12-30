using UnityEngine;

[CreateAssetMenu(fileName = "PlayerMoveConfig", menuName = "Player/Move Config")]
public class PlayerMoveConfigSO : ScriptableObject
{
    [Header("— Speed —")]
    public float moveSpeed = 6f;

    [Tooltip("Sıfırdan max speed'e ulaşma süresi (saniye). Küçük = snappy start.")]
    public float accelerationTime = 0.08f;

    [Tooltip("Max speed'den sıfıra düşme süresi. Küçük = anında dur, biraz büyük = arcade slide.")]
    public float decelerationTime = 0.12f;

    [Header("— Lean / Tilt —")]
    [Tooltip("Karakter hareket yönüne doğru kaç derece eğilsin.")]
    public float maxLeanAngle = 10f;
    [Tooltip("Lean'in hedef değere ulaşma smoothness'ı.")]
    public float leanSmoothing = 12f;

    [Header("— Attack —")]
    [Tooltip("Saldırı (windup + active) ve skill sırasında hareket hızı çarpanı. 1 = yavaşlama yok, 0.6 = %60 hız.")]
    [Range(0f, 1f)]
    public float attackMoveSpeedMultiplier = 0.63f;

    //[Header("— Squash & Stretch —")]
    //[Tooltip("Hareket başlarken uygulanacak stretch scale (x/y/z). Kısa süreli pulse.")]
    //public Vector3 startStretch = new Vector3(0.9f, 1.15f, 0.9f);
    //public float startStretchDuration = 0.18f;
    //public AnimationCurve startStretchCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    //[Tooltip("Durunca uygulanacak squash scale.")]
    //public Vector3 stopSquash = new Vector3(1.15f, 0.85f, 1.15f);
    //public float stopSquashDuration = 0.15f;
    //public AnimationCurve stopSquashCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("— Gravity —")]
    public float gravity = -20f;
}