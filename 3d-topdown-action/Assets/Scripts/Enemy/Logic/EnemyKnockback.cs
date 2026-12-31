using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Impulse + Drag tabanlı knockback.
/// ApplyForce() anlık velocity impulse'u uygular; her frame velocity 
/// exponential decay ile söner. Curve yok — pure physics-inspired tuning.
/// 
/// CurrentVelocity public — VFX trail veya diğer sistemler bunu okuyup 
/// intensity scale edebilir (knockback trail'i hıza göre uzasın gibi).
/// </summary>
[RequireComponent(typeof(EnemyMotor), typeof(CharacterStateController))]
public class EnemyKnockback : MonoBehaviour, IKnockable
{
    [Header("Config")]
    [SerializeField] private EnemyKnockbackConfigSO config;
    [SerializeField] private EnemyKnockbackConfigSO resumeKnockbackConfig;

    [Header("Combo (bilardo hazırlığı)")]
    [SerializeField] private int knockbackThreshold = 3;

    private EnemyMotor motor;
    private CharacterStateController state;

    // Runtime state
    private Coroutine knockbackRoutine;
    private Vector3 currentVelocity;
    private bool pendingResume;
    private int wallsHit; // bu savrulmada

    // Public state
    /// <summary>Duvardaki kısa impact pause dahil, savrulma bitene kadar true.</summary>
    public bool IsKnockedBack { get; private set; }
    public Vector3 CurrentVelocity => currentVelocity;  // VFX/Trail sistemleri için
    public float CurrentSpeed => currentVelocity.magnitude;
    public int HitCount { get; private set; }
    public EnemyKnockbackConfigSO Config => config;

    // Events
    public event Action<Vector3> OnKnockbackApplied;
    public event Action OnKnockbackEnded;
    public event Action OnThresholdReached;
    public event Action<WallHitContext> OnWallHit;

    private void Awake()
    {
        motor = GetComponent<EnemyMotor>();
        state = GetComponent<CharacterStateController>();

        if (config == null)
            Debug.LogError($"EnemyKnockback: Config atanmamış! {gameObject.name}", this);
    }

    private void OnDisable() => StopKnockback();

    /// <summary>
    /// IKnockable implementation.
    /// force.magnitude = INITIAL SPEED (units/sec), NOT distance.
    /// force direction = knockback yönü.
    /// configOverride null ise inspector'daki default config kullanılır.
    /// </summary>
    public void ApplyForce(Vector3 force, EnemyKnockbackConfigSO configOverride)
    {
        var activeConfig = configOverride != null ? configOverride : config;
        if (activeConfig == null) return;

        // Direction + speed'i ayrıştır, speed'i profile ile scale et
        Vector3 direction = force.sqrMagnitude > 0.0001f
            ? force.normalized
            : transform.forward;
        float initialSpeed = force.magnitude * activeConfig.speedMultiplier;

        // Anlık velocity impulse
        currentVelocity = direction * initialSpeed;
        pendingResume = false;
        wallsHit = 0;
        IsKnockedBack = true;
        state.TryEnter(CharacterState.KnockedBack);

        HitCount++;

        // Event coroutine'den ÖNCE: StartCoroutine ilk adımı hemen çalıştırır ve o adımda duvara
        // çarpabilir. Dinleyenler (bounce sayacı) o ana kadar sıfırlanmış olmalı.
        OnKnockbackApplied?.Invoke(currentVelocity);

        StartRoutine(activeConfig);

        if (HitCount >= knockbackThreshold)
            OnThresholdReached?.Invoke();
    }

    /// <summary>
    /// Duvar çarpması sırasında çağrılır: "ben devralıyorum, knockback bitti sayma".
    /// Çağıran, sonrasında ResumeKnockback'i çağırmak zorundadır.
    /// </summary>
    public void MarkForResume() => pendingResume = true;

    public void ResumeKnockback(Vector3 velocity, EnemyKnockbackConfigSO configOverride = null)
    {
        // Priority: parametre > resumeKnockbackConfig field > default config
        var activeConfig = configOverride != null
            ? configOverride
            : (resumeKnockbackConfig != null ? resumeKnockbackConfig : config);

        pendingResume = false;  // claim tamamlandı, flag temizle

        if (activeConfig == null)
        {
            EndKnockback();
            return;
        }

        currentVelocity = velocity;
        IsKnockedBack = true;
        StartRoutine(activeConfig);
    }

    // Bittiğini IsKnockedBack'ten takip ediyoruz, coroutine referansından değil: ilk adımda biten bir
    // coroutine'in referansı StartCoroutine döndükten sonra atanır ve null'a dönmez.
    private void StartRoutine(EnemyKnockbackConfigSO activeConfig)
    {
        if (knockbackRoutine != null) StopCoroutine(knockbackRoutine);
        knockbackRoutine = StartCoroutine(KnockbackRoutine(activeConfig));
    }

    private IEnumerator KnockbackRoutine(EnemyKnockbackConfigSO activeConfig)
    {
        float totalElapsed = 0f;
        float burstElapsed = 0f;
        float minSpeedSqr = activeConfig.minSpeed * activeConfig.minSpeed;

        while (true)
        {
            float dt = Time.deltaTime;
            totalElapsed += dt;

            // Safety cap
            if (totalElapsed >= activeConfig.maxDuration) break;

            // Burst phase'de drag azaltılır — punchy kick hissi
            float effectiveDrag;
            if (burstElapsed < activeConfig.burstDuration)
            {
                effectiveDrag = activeConfig.drag * activeConfig.burstDragMultiplier;
                burstElapsed += dt;
            }
            else
            {
                effectiveDrag = activeConfig.drag;
            }

            // Framerate-independent exponential decay: v(t+dt) = v(t) * exp(-drag * dt)
            currentVelocity *= Mathf.Exp(-effectiveDrag * dt);

            if (motor.Move(currentVelocity * dt, out WallContact contact))
            {
                HandleWallContact(contact);
                yield break;
            }

            // End condition: hız çok düşükse dur.
            if (currentVelocity.sqrMagnitude < minSpeedSqr) break;

            yield return null;
        }

        EndKnockback();
    }

    private void HandleWallContact(WallContact contact)
    {
        pendingResume = false; // temiz slate — duvarın bounce claim etmesini bekliyoruz

        contact.collider.TryGetComponent<Wall>(out var wall);
        var context = new WallHitContext(contact.point, contact.normal, currentVelocity, gameObject, wall, wallsHit++);
        OnWallHit?.Invoke(context);

        if (wall != null) wall.HandleImpact(context);

        // Claim edildiyse enemy, ResumeKnockback gelene kadar duvarda bekler (impact pause).
        if (!pendingResume) EndKnockback();
    }

    private void EndKnockback()
    {
        if (!IsKnockedBack) return;

        IsKnockedBack = false;
        pendingResume = false;
        currentVelocity = Vector3.zero;
        state.Exit(CharacterState.KnockedBack);
        OnKnockbackEnded?.Invoke();
    }

    public void ResetHitCount() => HitCount = 0;

    public void StopKnockback()
    {
        if (knockbackRoutine != null)
        {
            StopCoroutine(knockbackRoutine);
            knockbackRoutine = null;
        }
        EndKnockback();
    }
}
