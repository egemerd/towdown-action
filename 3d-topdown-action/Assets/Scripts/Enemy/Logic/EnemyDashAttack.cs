using DG.Tweening;
using System.Collections;
using UnityEngine;
public enum EnemyDashState
{
    Idle,
    Preparing,
    Dashing,
    Cooldown,
    KnockedBack, //bu knockback cancel knockbacki 
}
[RequireComponent(typeof(EnemyMotor), typeof(CharacterStats), typeof(CharacterStateController))]
public class EnemyDashAttack : MonoBehaviour, ICounterable
{
    [Header("Dash Attack Config")]
    [SerializeField] private EnemyDashAttackConfigSO config;
    [SerializeField] private Renderer enemyRenderer; // rengi değiştireceğimiz renderer (Inspector'dan ata)

    [SerializeField] private Transform shakeRoot;
    EnemyHealth enemyHealth;
    bool isDashing = false;
    Coroutine dashCoroutine;
    Vector3 target;
    Vector3 enemyDirection;
    EnemyDashState currentState;

    // Reset için orijinal değerleri saklıyoruz
    Vector3 originalScale;
    Color originalColor;
    MaterialPropertyBlock mpb;
    static readonly int MainColor = Shader.PropertyToID("_MainColor");
    EnemyKnockback enemyKnockback;
    EnemyMotor motor;
    CharacterStats stats;
    CharacterStateController state;

    /// <summary>Dash sırasında vurulursa ağır knockback yer.</summary>
    public bool IsCounterable => currentState == EnemyDashState.Dashing;
    public bool IsDashing => isDashing;

    public event System.Action<float> OnPrepareStarted;   // parametre: hazırlık süresi
    public event System.Action OnPrepareCancelled;
    public event System.Action<Vector3> OnDashStarted;    // parametre: dash yönü


    private void Awake()
    {
        enemyHealth = GetComponent<EnemyHealth>();
        enemyKnockback = GetComponent<EnemyKnockback>();
        motor = GetComponent<EnemyMotor>();
        stats = GetComponent<CharacterStats>();
        state = GetComponent<CharacterStateController>();
        mpb = new MaterialPropertyBlock();
    }
    private void Start()
    {
        currentState = EnemyDashState.Idle;
        originalScale = transform.localScale;
    }

    private void OnEnable()
    {
        enemyHealth.OnDamageTaken += CancelDash;
        enemyKnockback.OnKnockbackEnded += HandleKnockbackEnd;
        state.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        enemyHealth.OnDamageTaken -= CancelDash;
        enemyKnockback.OnKnockbackEnded -= HandleKnockbackEnd;
        state.OnStateChanged -= HandleStateChanged;
        KillTweens();
    }
    private void Update()
    {
        if (currentState != EnemyDashState.Idle)
            return;
        if (DetectPlayer())
        {
            StartDash();
        }
    }

    void StartDash()
    {
        if (isDashing || !state.TryEnter(CharacterState.Attacking))
        {
            return;
        }
        dashCoroutine = StartCoroutine(DashCoroutine());    
    }

    void HandleKnockbackEnd()
    {
        if (currentState == EnemyDashState.KnockedBack)
        {
            currentState = EnemyDashState.Idle;
        }
    }
    private IEnumerator DashCoroutine()
    {   
        isDashing = true;
        // === PREPARING: shake + scale down + grileş ===
        currentState = EnemyDashState.Preparing;
        OnPrepareStarted?.Invoke(config.prepareDuration);

        // Shake ve scale down aynı anda başlasın
        
        shakeRoot.DOShakeScale(config.prepareDuration, config.shakeStrength, config.shakeVibrato, config.shakeRandomness);
        transform.DOScale(config.prepareScale, config.prepareDuration).SetEase(Ease.OutQuad);

        // Renk grileşme
        //SetColor(config.prepareColor, config.prepareDuration);
        

        yield return new WaitForSeconds(config.prepareDuration);

        // === DASHING: hedef yönünü bir kere hesapla, smooth curve ile git ===
        currentState = EnemyDashState.Dashing;

        

        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f; // top-down: sadece XZ
        float targetDistance = toTarget.magnitude;
        Vector3 dashDirection = targetDistance > 0.001f ? toTarget / targetDistance : transform.forward;
        enemyDirection = dashDirection; // diğer sistemler için yönü sakla
        OnDashStarted?.Invoke(dashDirection);
        float dashSlowSpeed = (targetDistance + config.dashSlowOffset) / config.dashDuration;
        float dashSpeed = targetDistance < config.dashDetectionRadius ? dashSlowSpeed : config.dashSpeed;
        float dashDistance = dashSpeed * config.dashDuration;

        

        transform.DOScale(originalScale, config.resetDuration).SetEase(Ease.OutBack);

        bool hasHitTarget = false;
        float elapsedTime = 0f;
        float travelled = 0f;
        while (elapsedTime < config.dashDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / config.dashDuration);
            float targetTravel = dashDistance * config.dashCurve.Evaluate(t); // AnimationCurve ile smooth kontrol
            bool hitWall = motor.Move(dashDirection * (targetTravel - travelled), out _);
            travelled = targetTravel;

            if (!hasHitTarget && TryDashAttackHit())
                hasHitTarget = true;
            if (hitWall) break; // duvarda dash biter
            yield return null;
        }

        // === COOLDOWN: scale ve renk normale dönsün ===
        currentState = EnemyDashState.Cooldown;
        state.Exit(CharacterState.Attacking);

        
        //SetColor(originalColor, config.resetDuration);

        yield return new WaitForSeconds(config.dashCooldown);

        currentState = EnemyDashState.Idle;
        isDashing = false;
    }

    // Renk değişimini MaterialPropertyBlock üzerinden DOTween ile lerp'liyoruz
    // (senin GPU instancing / MaterialPropertyBlock felsefene uygun)
    void SetColor(Color targetColor, float duration)
    {
        if (enemyRenderer == null) return;

        Color startColor = enemyRenderer.sharedMaterial.GetColor(MainColor);
        enemyRenderer.GetPropertyBlock(mpb);
        Color currentColor = mpb.GetColor(MainColor);
        if (currentColor == default) currentColor = startColor;

        DOTween.To(
            () => currentColor,
            c =>
            {
                currentColor = c;
                enemyRenderer.GetPropertyBlock(mpb);
                mpb.SetColor(MainColor, c);
                enemyRenderer.SetPropertyBlock(mpb);
            },
            targetColor,
            duration
        ).SetId(this); // CancelDash'te DOKill(this) ile durdurulabilsin
    }

    bool DetectPlayer()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, config.dashDetectionRadius, config.playerLayerMask);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player"))
            {
                target = hit.transform.position;
                return true;
            }
        }
        return false;
    }

    bool TryDashAttackHit()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position + enemyDirection * config.dashRangeOffset, config.dashRange, config.playerLayerMask);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player"))
            {
                if (hit.TryGetComponent<IDamageable>(out var damageable))
                {
                    HitInfo info = HitInfo.FromAttack(
                        source: transform.position,
                        target: hit.ClosestPoint(transform.position),
                        damage: stats.Evaluate(StatType.AttackDamage, config.dashDamage),
                        knockback: 0f,
                        knockbackConfig: null,
                        chainIndex: 0,
                        isKnockedAttack: false
                    );
                    damageable.TakeDamage(info);
                    return true;
                }
            }
        }
        return false;
    }

    public void CancelDash(HitInfo hitInfo)
    {
        if (dashCoroutine != null)
        {
            
            StopCoroutine(dashCoroutine);
            if (currentState == EnemyDashState.Preparing) OnPrepareCancelled?.Invoke();
            KillTweens();

            // State'leri temizle, görsel olarak normale döndür
            transform.DOScale(originalScale, 0.4f).SetEase(Ease.OutBack);
            //if (enemyRenderer != null)
            //{
            //    enemyRenderer.GetPropertyBlock(mpb);
            //    mpb.SetColor(MainColor, originalColor);
            //    enemyRenderer.SetPropertyBlock(mpb);
            //}

            isDashing = false;
            state.Exit(CharacterState.Attacking); // knockback devraldıysa etkisiz

            if (hitInfo.isKnockedAttack && enemyKnockback.IsKnockedBack)
            {
                currentState = EnemyDashState.KnockedBack;
                // Knockback bittiğinde OnKnockbackEnded event'i state'i Idle yapacak
            }
            else
            {
                // Kısa bir cancel cooldown ver, yoksa Update anında yeni dash başlatır
                StartCoroutine(CancelCooldownCoroutine());
            }

            dashCoroutine = null;
        }
    }

    /// <summary>Hasarsız kesilmeler: stun veya ölüm. Vuruşla kesilmeyi OnDamageTaken halleder.</summary>
    void HandleStateChanged(CharacterState previous, CharacterState next)
    {
        if (next == CharacterState.Stunned || next == CharacterState.Dead)
            CancelDash(default);
    }

    void KillTweens()
    {
        transform.DOKill();
        if (shakeRoot != null) shakeRoot.DOKill(complete: true); // shake, scale'i başlangıç değerine döndürerek bitsin
        DOTween.Kill(this); // renk tween'ini de kes
    }

    private IEnumerator CancelCooldownCoroutine()
    {
        currentState = EnemyDashState.Cooldown;
        yield return new WaitForSeconds(config.dashCooldown);
        currentState = EnemyDashState.Idle;
    }

    private void OnDrawGizmos()
    {
        if (config == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, config.dashDetectionRadius);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + enemyDirection * config.dashRangeOffset, config.dashRange);
    }
}
