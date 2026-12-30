using UnityEngine;

/// <summary>
/// PlayerAttack.OnHitLanded event'ini dinler ve chain index'e göre
/// uygun kamera shake'i tetikler. Chain-based feedback logic'ini merkezileştirir.
///
/// İleride VFX variation, ses variasyonu, screen flash gibi diğer
/// chain-based feedback'ler de buraya eklenir.
/// </summary>
public class AttackFeedbackDispatcher : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerAttack playerAttack;
    [SerializeField] private AttackChainTracker chainTracker;
    [SerializeField] private CameraShaker cameraShaker;

    [Header("Shake Profile")]
    [Tooltip("Attack hit landığında kullanılacak shake profile.")]
    [SerializeField] private CameraShakeProfileSO hitShakeProfile;

    [Header("Direction Alternation")]
    [Tooltip("Her vuruşta sırayla sola ve sağa shake. " +
             "İstemiyorsan false yap — her hit aynı yön.")]
    [SerializeField] private bool alternateDirection = true;

    private void Awake()
    {
        if (playerAttack == null) playerAttack = GetComponent<PlayerAttack>();
        if (chainTracker == null) chainTracker = GetComponent<AttackChainTracker>();
        // CameraShaker sahnede farklı bir GameObject'te — inspector'dan bağla

        if (cameraShaker == null)
            Debug.LogError("AttackFeedbackDispatcher: CameraShaker bağlanmamış!", this);
    }

    private bool nextShakeIsRight; // chain'in ilk vuruşu sola

    private void OnEnable()
    {
        if (chainTracker == null) return;
        chainTracker.OnChainIndexChanged += HandleHitLanded;
        chainTracker.OnChainReset += HandleChainReset;
    }

    private void OnDisable()
    {
        if (chainTracker == null) return;
        chainTracker.OnChainIndexChanged -= HandleHitLanded;
        chainTracker.OnChainReset -= HandleChainReset;
    }

    private void HandleChainReset() => nextShakeIsRight = false;

    private void HandleHitLanded(int chainIndex)
    {
        if (hitShakeProfile == null || cameraShaker == null) return;

        // Yönü chain index'ten çıkarmıyoruz: chain 3 adım olduğu için finisher ve
        // ardından gelen ilk vuruş aynı yöne denk gelirdi.
        float direction = !alternateDirection || nextShakeIsRight ? 1f : -1f;
        nextShakeIsRight = !nextShakeIsRight;

        cameraShaker.Shake(hitShakeProfile, direction);
    }
}
