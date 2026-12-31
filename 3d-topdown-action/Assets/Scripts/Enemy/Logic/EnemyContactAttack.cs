using System.Collections;
using UnityEngine;

/// <summary>
/// Yakın dövüş saldırısı: player'ın dibine gelince kısa bir uyarı verir, sonra vurur.
/// Uyarı sırasında vurulursa saldırı iptal olur.
/// </summary>
[RequireComponent(typeof(CharacterStats), typeof(CharacterStateController))]
public class EnemyContactAttack : MonoBehaviour
{
    [SerializeField] private EnemyContactAttackConfigSO config;

    private CharacterStats stats;
    private CharacterStateController state;
    private EnemySquash squash; // opsiyonel
    private Coroutine attackRoutine;
    private float readyTime;

    private void Awake()
    {
        stats = GetComponent<CharacterStats>();
        state = GetComponent<CharacterStateController>();
        squash = GetComponent<EnemySquash>();

        if (config == null)
        {
            Debug.LogError("[EnemyContactAttack] Config atanmamış!", this);
            enabled = false;
        }
    }

    private void OnEnable() => state.OnStateChanged += HandleStateChanged;

    private void OnDisable()
    {
        state.OnStateChanged -= HandleStateChanged;
        if (attackRoutine == null) return;

        Abort();
        state.Exit(CharacterState.Attacking);
    }

    private void Update()
    {
        if (attackRoutine != null || Time.time < readyTime || !PlayerWithin(config.range)) return;
        if (!state.TryEnter(CharacterState.Attacking)) return;

        attackRoutine = StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        float speed = Mathf.Max(0.1f, stats.Evaluate(StatType.AttackSpeed, 1f));

        if (squash != null && config.windupSquash != null)
            squash.TriggerSquash(PlayerCore.Current.transform.position - transform.position, config.windupSquash);

        yield return new WaitForSeconds(config.windupDuration / speed);

        if (PlayerWithin(config.hitRange)) Hit();

        readyTime = Time.time + config.cooldown / speed;
        attackRoutine = null;
        state.Exit(CharacterState.Attacking);
    }

    private void Hit()
    {
        PlayerCore player = PlayerCore.Current;

        player.Health.TakeDamage(HitInfo.FromAttack(
            source: transform.position,
            target: player.GetComponent<Collider>().ClosestPoint(transform.position),
            damage: stats.Evaluate(StatType.AttackDamage, config.damage),
            knockback: 0f,
            knockbackConfig: null,
            chainIndex: 0,
            isKnockedAttack: false));
    }

    private static bool Alive => PlayerCore.Current != null && PlayerCore.Current.Health.IsAlive;

    private bool PlayerWithin(float distance)
    {
        if (!Alive) return false;

        Vector3 offset = PlayerCore.Current.transform.position - transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= distance * distance;
    }

    // Vuruş, stun veya ölüm eylemi elinden aldı
    private void HandleStateChanged(CharacterState previous, CharacterState next)
    {
        if (previous == CharacterState.Attacking && attackRoutine != null && next != CharacterState.Free) Abort();
    }

    private void Abort()
    {
        StopCoroutine(attackRoutine);
        attackRoutine = null;
        readyTime = Time.time + config.cooldown;
    }

    private void OnDrawGizmosSelected()
    {
        if (config == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, config.range);
    }
}
