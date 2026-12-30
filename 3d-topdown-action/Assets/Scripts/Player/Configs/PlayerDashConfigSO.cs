using UnityEngine;

/// <summary>
/// Dash preset'i. Curve asset'i yok: başlangıç hızından endSpeed'e power ease-out ile iner,
/// kat edilen yol her zaman "distance" kadardır.
/// </summary>
[CreateAssetMenu(fileName = "DashConfig", menuName = "Player/Dash Config", order = 10)]
public class PlayerDashConfigSO : ScriptableObject
{
    [Header("— Distance —")]
    [Tooltip("Dash sırasında katedilecek maksimum mesafe (unit). " +
             "Duvara denk gelirse erken sonlanır. Tipik: 4-8.")]
    [Range(1f, 20f)]
    public float distance = 6f;

    [Header("— Timing —")]
    [Tooltip("Dash süresi (saniye) — İSTENEN minimum süre. " +
             "maxSpeed cap'i aşılırsa süre otomatik uzatılır (bkz. maxSpeed).")]
    [Range(0.05f, 1f)]
    public float duration = 0.22f;

    [Tooltip("Dash sırasında ulaşılabilecek maksimum hız (unit/saniye). " +
             "distance/duration oranı bu değeri aşarsa, duration otomatik uzatılır — " +
             "yani karakter asla bu hızdan daha 'hızlı fırlamış' hissi vermez. " +
             "0 = sınırsız (sadece distance/duration'a göre hesaplanır).")]
    [Range(0f, 60f)]
    public float maxSpeed = 28f;

    [Header("— Ease Shape —")]
    [Tooltip("Bitiş yavaşlamasının yumuşaklığı. Başlangıç HER ZAMAN anlık/güçlüdür " +
         "(input response için) — bu parametre sadece dash'in NASIL durduğunu kontrol eder. " +
         "1 = tamamen linear (sabit hız, sonda snap — SNAP OLUR, önerilmez). " +
         "2 = orta glide (önerilen default). " +
         "3-4 = daha uzun/yumuşak iniş (ağır, kayıcı his).")]
    [Range(1.2f, 4f)]
    public float easePower = 2.2f;

    [Tooltip("Dash sırasında invulnerability süresi (saniye).")]
    [Range(0f, 1.5f)]
    public float iframeDuration = 0.16f;

    [Tooltip("Harcanan bir dash hakkının dolma süresi (saniye). Tek hakta: dash bitince bu kadar beklenir.")]
    [Range(0f, 5f)]
    public float cooldown = 0.4f;

    [Tooltip("Üst üste atılabilecek dash sayısı. Upgrade'ler artırabilir.")]
    [Range(1, 5)]
    public int charges = 1;

    [Header("— Handoff —")]
    [Tooltip("Dash bittiğinde PlayerMovement'a devredilecek hız (unit/saniye). " +
         "0 = tam durur (SNAP olur, önerilmez). " +
         "moveSpeed'e yakın değerler doğal geçiş verir. " +
         "moveSpeed'in altında: karakter dash sonrası biraz yavaşlar sonra tekrar hızlanır. " +
         "moveSpeed'e eşit: dash biter bitmez normal koşuya devam eder.")]
    [Range(0f, 20f)]
    public float endSpeed = 6f;

    [Header("— Visuals —")]
    public GameObject trailPrefab;
    [Range(0.1f, 5f)]
    public float trailLifetime = 0.8f;
    public Vector3 trailSpawnOffset = Vector3.zero;

    [Header("— Squash —")]
    public EnemySquashConfigSO squashProfile;

    [Header("— Wall Detection —")]
    public LayerMask wallLayer;
    [Range(0.1f, 1f)]
    public float wallCastRadius = 0.4f;

    // Hız eğrisi: v(u) = endSpeed + (initialSpeed - endSpeed) * (1 - u)^easePower, u = 0..1
    // Bunun ortalaması:  endSpeed + (initialSpeed - endSpeed) / (easePower + 1)

    /// <summary>
    /// Verilen mesafeyi TAM olarak kat edecek başlangıç hızını ve süreyi hesaplar.
    /// Hız maxSpeed'i aşacaksa hız sınırda tutulur, süre uzar.
    /// </summary>
    public void ResolveProfile(float targetDistance, out float initialSpeed, out float effectiveDuration)
    {
        effectiveDuration = duration;
        initialSpeed = endSpeed + (targetDistance / duration - endSpeed) * (easePower + 1f);

        // Kısa mesafede formül endSpeed'in altına inebilir: sabit hızla git, süre kısalsın
        float cap = maxSpeed > 0f ? Mathf.Max(maxSpeed, endSpeed) : float.PositiveInfinity;
        float clamped = Mathf.Clamp(initialSpeed, endSpeed, cap);
        if (Mathf.Approximately(clamped, initialSpeed)) return;

        initialSpeed = clamped;
        float averageSpeed = endSpeed + (initialSpeed - endSpeed) / (easePower + 1f);
        effectiveDuration = targetDistance / Mathf.Max(0.01f, averageSpeed);
    }

    /// <summary>
    /// Dash'in u (0..1) anına kadar kat ettiği yol. Hızın analitik integrali olduğu için
    /// toplam mesafe framerate'e bağlı değildir.
    /// </summary>
    public float EvaluateTravel(float u, float initialSpeed, float effectiveDuration)
    {
        float eased = (1f - Mathf.Pow(1f - Mathf.Clamp01(u), easePower + 1f)) / (easePower + 1f);
        return effectiveDuration * (endSpeed * Mathf.Clamp01(u) + (initialSpeed - endSpeed) * eased);
    }
}
