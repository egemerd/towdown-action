using UnityEngine;

/// <summary>Player'ın can çubuğu. Can beyaz, yeni kaybedilen kısım arkada kısa süre kırmızı kalır.</summary>
public class HealthBar : MonoBehaviour
{
    [SerializeField] private RectTransform fill;
    [SerializeField] private RectTransform lostFill;

    [Tooltip("Kaybedilen kısım erimeye başlamadan önceki bekleme (saniye).")]
    [SerializeField, Min(0f)] private float lostDelay = 0.35f;
    [Tooltip("Kaybedilen kısmın erime hızı (çubuk/saniye).")]
    [SerializeField, Min(0.01f)] private float lostSpeed = 0.8f;

    private float shown = 1f;
    private float lost = 1f;
    private float lostTimer;

    private void Update()
    {
        // Player öldükten sonra Current null olmaz ama sahne kapanırken olabilir
        if (PlayerCore.Current == null) return;

        IHealthSource health = PlayerCore.Current.Health;
        float current = health.MaxHealth > 0f ? health.CurrentHealth / health.MaxHealth : 0f;

        if (current < shown) lostTimer = lostDelay;
        shown = current;

        lostTimer -= Time.unscaledDeltaTime;
        if (lostTimer <= 0f) lost = Mathf.MoveTowards(lost, shown, lostSpeed * Time.unscaledDeltaTime);
        lost = Mathf.Max(lost, shown);

        SetWidth(fill, shown);
        SetWidth(lostFill, lost);
    }

    private static void SetWidth(RectTransform bar, float amount) =>
        bar.anchorMax = new Vector2(amount, bar.anchorMax.y);
}
