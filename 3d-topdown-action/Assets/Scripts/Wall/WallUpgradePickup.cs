using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Yerde duran duvar yükseltmesi. Player vurunca düşman gibi savrulur; köşe direklerinden ve boss'tan seker,
/// değdiği ilk yükseltilebilir duvarı kendi yükseltmesine çevirir.
/// </summary>
[RequireComponent(typeof(EnemyKnockback), typeof(EnemyBounce))]
public class WallUpgradePickup : MonoBehaviour, IDamageable
{
    [Tooltip("Yükseltmenin 3D objesi bunun altına konur.")]
    [SerializeField] private Transform modelRoot;

    [Header("Savrulma")]
    [Tooltip("Vurulunca çıktığı hız. Her vuruş aynı güçtedir, finisher beklemek gerekmez.")]
    [SerializeField, Min(1f)] private float launchSpeed = 24f;
    [SerializeField] private EnemyKnockbackConfigSO launchConfig;

    [Header("Görünüş")]
    [Tooltip("Dururken dönme hızı (derece/saniye).")]
    [SerializeField] private float idleSpin = 60f;
    [Tooltip("Uçarken yuvarlanma hızı (unit başına derece).")]
    [SerializeField] private float rollPerUnit = 90f;
    [SerializeField] private HitFeedbackProfileSO hitFeedback;

    private EnemyKnockback knockback;
    private bool used;

    public WallUpgradeSO Upgrade { get; private set; }
    public bool IsAlive => !used;

    public event Action<HitInfo> OnDamageTaken;
    /// <summary>Bir duvara dönüştü.</summary>
    public event Action OnDied;

    private void Awake() => knockback = GetComponent<EnemyKnockback>();
    private void OnEnable() => knockback.OnWallHit += HandleWallHit;
    private void OnDisable() => knockback.OnWallHit -= HandleWallHit;

    public void Setup(WallUpgradeSO upgrade)
    {
        Upgrade = upgrade;
        name = $"Pickup {upgrade.displayName}";
        if (upgrade.pickupModel != null) Instantiate(upgrade.pickupModel, modelRoot);

        modelRoot.localScale = Vector3.zero;
        modelRoot.DOScale(1f, 0.35f).SetEase(Ease.OutBack);
    }

    public void TakeDamage(HitInfo info)
    {
        // Patlama gibi dolaylı hasarlar onu istemediğin bir duvara uçurmasın
        if (used || info.isProc) return;

        knockback.ApplyForce(info.hitDirection * launchSpeed, launchConfig);
        OnDamageTaken?.Invoke(info);

        if (GameFeelController.Instance != null && hitFeedback != null)
            GameFeelController.Instance.TriggerHitFeedback(hitFeedback, info.hitStopMultiplier > 0f ? info.hitStopMultiplier : 1f);
    }

    private void Update()
    {
        if (!knockback.IsKnockedBack)
        {
            modelRoot.rotation = Quaternion.Slerp(modelRoot.rotation, Upright(), 1f - Mathf.Exp(-8f * Time.deltaTime));
            modelRoot.Rotate(Vector3.up, idleSpin * Time.deltaTime, Space.World);
            return;
        }

        Vector3 velocity = knockback.CurrentVelocity;
        modelRoot.Rotate(Vector3.Cross(Vector3.up, velocity.normalized), velocity.magnitude * rollPerUnit * Time.deltaTime, Space.World);
    }

    private Quaternion Upright() => Quaternion.FromToRotation(modelRoot.up, Vector3.up) * modelRoot.rotation;

    private void HandleWallHit(WallHitContext hit)
    {
        if (used || hit.wall == null || !hit.wall.TryGetComponent<WallUpgradeSlot>(out var slot)) return;

        used = true;
        slot.Install(Upgrade, hit.hitPoint);
        OnDied?.Invoke();
        modelRoot.DOKill();
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (modelRoot != null) modelRoot.DOKill();
    }
}
