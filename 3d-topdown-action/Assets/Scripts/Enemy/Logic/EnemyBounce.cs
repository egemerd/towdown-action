using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Sekme davranışı. Ne zaman ve hangi config ile sekeceğine çarptığı duvar karar verir (WallAbilitySO).
/// </summary>
[RequireComponent(typeof(EnemyKnockback))]
public class EnemyBounce : MonoBehaviour, IBounceable
{
    // Bedava sektiren duvarlar karşı karşıya gelirse düşman sonsuza kadar sekmesin
    private const int TotalLimit = 12;

    private EnemyKnockback knockback;
    private int bounceCount;
    private int totalBounces;
    private Coroutine bounceRoutine;

    public event Action<Vector3, Vector3> OnBounced; // (hitPoint, yeni velocity)
    public event Action OnBounceLimitReached;

    private void Awake()
    {
        knockback = GetComponent<EnemyKnockback>();
    }

    private void OnEnable()
    {
        knockback.OnKnockbackApplied += HandleNewKnockback;
    }

    private void OnDisable()
    {
        knockback.OnKnockbackApplied -= HandleNewKnockback;

        // Bekleyen bounce varsa knockback'i yarım bırakma
        if (bounceRoutine != null)
        {
            CancelPendingBounce();
            knockback.StopKnockback();
        }
    }

    private void HandleNewKnockback(Vector3 _)
    {
        bounceCount = 0;
        totalBounces = 0;
        CancelPendingBounce(); // yeni vuruş, bekleyen sekmeyi geçersiz kılar
    }

    private void CancelPendingBounce()
    {
        if (bounceRoutine == null) return;
        StopCoroutine(bounceRoutine);
        bounceRoutine = null;
    }

    public void Bounce(WallHitContext hit, EnemyBounceConfigSO config)
    {
        if (!isActiveAndEnabled) return;

        // Limit checks — bunlar için CLAIM YAPMIYORUZ, knockback normal şekilde bitmesine izin veriyoruz
        bool outOfBounces = totalBounces >= TotalLimit || (!config.freeBounce && bounceCount >= config.maxBounces);
        if (outOfBounces || hit.Speed < config.minVelocityToBounce)
        {
            OnBounceLimitReached?.Invoke();
            return;
        }

        // === Bu noktadan sonra bounce olacak — CLAIM ET ===
        // Knockback'e "ben devralıyorum, OnKnockbackEnded fire etme" sinyali ver.
        // Bu SENKRON olmak zorunda — event dönüşünden önce set edilmeli.
        knockback.MarkForResume();

        // === Reflection matematiği ===
        // Yalnızca yön için incoming'i kullanıyoruz, magnitude bilinçli olarak atılıyor.
        Vector3 pureReflection = Vector3.Reflect(hit.incomingVelocity, hit.hitNormal);
        Vector3 slideDirection = Vector3.ProjectOnPlane(hit.incomingVelocity, hit.hitNormal);
        Vector3 blendedDirection = Vector3.Lerp(slideDirection, pureReflection, config.angleBlend);
        blendedDirection.y = 0f;

        // === Sabit bounce speed + kümülatif decay ===
        // Örnek: bounceSpeed=15, energyRetention=0.85
        // Bounce 1 (count 0 → 1): 15 * 0.85^0 = 15
        // Bounce 2 (count 1 → 2): 15 * 0.85^1 = 12.75
        // Bounce 3 (count 2 → 3): 15 * 0.85^2 = 10.83
        float finalSpeed = config.bounceSpeed * Mathf.Pow(config.energyRetention, bounceCount);
        Vector3 finalVelocity = blendedDirection.normalized * finalSpeed;

        if (!config.freeBounce) bounceCount++;
        totalBounces++;

        // Impact pause + resume
        CancelPendingBounce();
        bounceRoutine = StartCoroutine(BounceWithPause(finalVelocity, hit.hitPoint, config.impactPauseDuration));
    }

    private IEnumerator BounceWithPause(Vector3 finalVelocity, Vector3 hitPoint, float duration)
    {
        yield return new WaitForSeconds(duration); // 0 olsa da en az bir frame bekler

        bounceRoutine = null;
        OnBounced?.Invoke(hitPoint, finalVelocity);
        knockback.ResumeKnockback(finalVelocity);
    }
}
