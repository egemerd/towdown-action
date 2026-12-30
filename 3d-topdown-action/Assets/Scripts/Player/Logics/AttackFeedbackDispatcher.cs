using UnityEngine;

/// <summary>
/// Dövüş olaylarını kamera shake'ine çevirir: vuruş (chain adımına göre şiddetlenir),
/// player'ın hasar alması ve savrulan enemy'nin duvara çarpması.
/// </summary>
public class AttackFeedbackDispatcher : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerAttack playerAttack;
    [SerializeField] private AttackChainTracker chainTracker;
    [SerializeField] private CameraShaker cameraShaker;

    [Header("Shake Profile")]
    [Tooltip("Attack hit landığında kullanılacak shake profile. Şiddeti ChainMultiplierProfile'daki shake çarpanıyla büyür.")]
    [SerializeField] private CameraShakeProfileSO hitShakeProfile;
    [Tooltip("Player hasar alınca. Boş bırakılabilir.")]
    [SerializeField] private CameraShakeProfileSO hurtShakeProfile;
    [Tooltip("Savrulan enemy duvara çarpınca. Boş bırakılabilir.")]
    [SerializeField] private CameraShakeProfileSO wallSlamShakeProfile;
    [Tooltip("Bu hızın altındaki duvar çarpmaları kamerayı sallamaz.")]
    [SerializeField, Min(0f)] private float wallSlamMinSpeed = 6f;

    [Header("Direction Alternation")]
    [Tooltip("Her vuruşta sırayla sola ve sağa shake. " +
             "İstemiyorsan false yap — her hit aynı yön.")]
    [SerializeField] private bool alternateDirection = true;

    private PlayerHealth playerHealth;
    private CombatEvents combatEvents;
    private bool nextShakeIsRight; // chain'in ilk vuruşu sola

    private void Awake()
    {
        if (playerAttack == null) playerAttack = GetComponent<PlayerAttack>();
        if (chainTracker == null) chainTracker = GetComponent<AttackChainTracker>();
        playerHealth = GetComponent<PlayerHealth>();
        combatEvents = GetComponent<CombatEvents>();
        // CameraShaker sahnede farklı bir GameObject'te — inspector'dan bağla

        if (cameraShaker == null)
            Debug.LogError("AttackFeedbackDispatcher: CameraShaker bağlanmamış!", this);
    }

    private void OnEnable()
    {
        if (chainTracker != null)
        {
            chainTracker.OnChainIndexChanged += HandleHitLanded;
            chainTracker.OnChainReset += HandleChainReset;
        }
        if (playerHealth != null) playerHealth.OnDamageTaken += HandlePlayerHurt;
        if (combatEvents != null) combatEvents.OnWallSlam += HandleWallSlam;
    }

    private void OnDisable()
    {
        if (chainTracker != null)
        {
            chainTracker.OnChainIndexChanged -= HandleHitLanded;
            chainTracker.OnChainReset -= HandleChainReset;
        }
        if (playerHealth != null) playerHealth.OnDamageTaken -= HandlePlayerHurt;
        if (combatEvents != null) combatEvents.OnWallSlam -= HandleWallSlam;
    }

    private void HandleChainReset() => nextShakeIsRight = false;

    private void HandleHitLanded(int chainIndex)
    {
        // Yönü chain index'ten çıkarmıyoruz: chain 3 adım olduğu için finisher ve
        // ardından gelen ilk vuruş aynı yöne denk gelirdi.
        float direction = !alternateDirection || nextShakeIsRight ? 1f : -1f;
        nextShakeIsRight = !nextShakeIsRight;

        Shake(hitShakeProfile, direction, chainTracker.GetCurrentShakeMultiplier());
    }

    private void HandlePlayerHurt(HitInfo info) =>
        Shake(hurtShakeProfile, info.hitDirection.x >= 0f ? 1f : -1f);

    private void HandleWallSlam(WallSlamInfo slam)
    {
        Vector3 velocity = slam.wallHit.incomingVelocity;
        if (velocity.magnitude < wallSlamMinSpeed) return;
        Shake(wallSlamShakeProfile, velocity.x >= 0f ? 1f : -1f);
    }

    private void Shake(CameraShakeProfileSO profile, float direction, float intensity = 1f)
    {
        if (profile == null || cameraShaker == null) return;
        cameraShaker.Shake(profile, direction, intensity);
    }
}
