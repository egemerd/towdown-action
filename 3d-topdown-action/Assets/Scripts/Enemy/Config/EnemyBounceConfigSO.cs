using UnityEngine;

[CreateAssetMenu(fileName = "BounceConfig", menuName = "Combat/Bounce Config", order = 7)]
public class EnemyBounceConfigSO : ScriptableObject
{
    [Header("— Speed —")]
    [Tooltip("Bounce sonrası SABİT hız (unit/saniye). " +
             "Enemy'nin duvara ne hızla geldiği önemli değil — bu değer uygulanır. " +
             "energyRetention < 1 ise her sonraki bounce'ta kümülatif olarak azalır.")]
    [Range(1f, 50f)]
    public float bounceSpeed = 15f;

    [Tooltip("Bounce'lar arası enerji kaybı. Her bounce'ta bounceSpeed bununla çarpılır (kümülatif). " +
             "1.0 = enerji kaybı yok (saf bilardo), " +
             "0.85 = her sekmede %15 azalma (doğal arcade decay), " +
             "0.6 = hızlı sönme.")]
    [Range(0.3f, 1f)]
    public float energyRetention = 0.85f;

    [Header("— Angle —")]
    [Tooltip("Gerçek reflection (1) ile yüzey-parallel slide (0) arasında blend. " +
             "0.7-1.0 arasında tut — düşük değerlerde enemy duvara yapışıp kayar.")]
    [Range(0f, 1f)]
    public float angleBlend = 0.9f;

    [Header("— Limits —")]
    [Tooltip("Bir knockback zincirinde maksimum kaç kere sekebilir.")]
    [Range(0, 10)]
    public int maxBounces = 3;

    [Tooltip("Bu sekme yukarıdaki haktan düşmez: düşman arenada daha uzun süre seker.")]
    public bool freeBounce;

    [Tooltip("Bu incoming hızın altında bounce yerine direkt durur. " +
             "Yavaş çarpışmalarda tam bounceSpeed uygulamak awkward hisseder.")]
    [Range(0f, 5f)]
    public float minVelocityToBounce = 1.5f;

    [Header("— Timing —")]
    [Tooltip("Duvara çarpma ile bounce başlangıcı arasındaki pause. " +
             "0.05-0.1 = juicy impact hissi (squash bu sırada oynar).")]
    [Range(0f, 0.3f)]
    public float impactPauseDuration = 0.06f;
}