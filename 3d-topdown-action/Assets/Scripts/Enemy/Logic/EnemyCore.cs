using UnityEngine;

public class EnemyCore : MonoBehaviour
{
    [Header("Feedback")]
    [Tooltip("Default hit feedback profile. Attack'in kendi profile'ı override edebilir.")]
    [SerializeField] private HitFeedbackProfileSO defaultHitFeedback;

    private EnemyHealth enemyHealth;
    private EnemyKnockback enemyKnockback;
    private EnemyHitFlash hitFlash;
    private EnemySquash enemySquash;
    private CharacterStats stats;

    // Duvara çarpma, enemy'yi savuran son vuruşun sahibine yazılır
    private CombatEvents lastInstigator;

    private void Awake()
    {
        enemyHealth = GetComponent<EnemyHealth>();
        enemyKnockback = GetComponent<EnemyKnockback>();
        hitFlash = GetComponent<EnemyHitFlash>();
        enemySquash = GetComponent<EnemySquash>();
        stats = GetComponent<CharacterStats>();
    }

    private void OnEnable()
    {
        enemyHealth.OnDied += HandleDeath;
        enemyHealth.OnDamageTaken += HandleDamageTaken; 
        if (enemyKnockback != null) enemyKnockback.OnWallHit += HandleWallHit;
    }

    private void OnDisable()
    {
        enemyHealth.OnDied -= HandleDeath;  
        enemyHealth.OnDamageTaken -= HandleDamageTaken;
        if (enemyKnockback != null) enemyKnockback.OnWallHit -= HandleWallHit;
    }

    private void HandleDamageTaken(HitInfo info)
    {
        if (info.instigator != null) lastInstigator = info.instigator;
        if (info.isTick) return; // kanama her tikinde oyunu dondurmasın

        // 1. Knockback uygula
        float knockbackForce = info.knockbackForce * stats.Evaluate(StatType.KnockbackTaken, 1f);
        if (enemyKnockback != null && knockbackForce > 0f)
        {
            Vector3 force = info.hitDirection * knockbackForce;
            force.y = 0f; // top-down: sadece XZ
            enemyKnockback.ApplyForce(force, info.knockbackConfig);
        }

        // 2. Hit flash tetikle
        if (hitFlash != null)
            hitFlash.Flash(defaultHitFeedback);

        if(enemySquash != null)
            enemySquash.TriggerSquash(info.hitDirection);
        
        // 3. Global feel efektleri (timestop + shake)
        if (GameFeelController.Instance != null && defaultHitFeedback != null)
            GameFeelController.Instance.TriggerHitFeedback(defaultHitFeedback, info.hitStopMultiplier > 0f ? info.hitStopMultiplier : 1f);
    }

    private void HandleWallHit(WallHitContext context)
    {
        if (lastInstigator != null)
            lastInstigator.RaiseWallSlam(new WallSlamInfo(enemyHealth, context));
    }

    private void HandleDeath()
    {
        Destroy(gameObject, 0.5f);
    }
}
