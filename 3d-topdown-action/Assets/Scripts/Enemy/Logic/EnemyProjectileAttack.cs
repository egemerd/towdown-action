using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterStats), typeof(CharacterStateController))]
public class EnemyProjectileAttack : MonoBehaviour
{
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private float attackInterval = 2f;
    [Tooltip("Boş bırakılırsa sahnedeki player hedef alınır.")]
    [SerializeField] private Transform playerTransform;

    private IDamageable damageable;
    private CharacterStats stats;
    private CharacterStateController state;
    private Coroutine attackRoutine;

    public event Action<Vector3, Vector3> OnFired; // (konum, yön)

    private void Awake()
    {
        damageable = GetComponent<IDamageable>();
        stats = GetComponent<CharacterStats>();
        state = GetComponent<CharacterStateController>();
    }

    private void OnEnable()
    {
        attackRoutine = StartCoroutine(ProjectileAttackLoop());
        damageable.OnDamageTaken += OnDamageTaken;
    }

    private void OnDisable()
    {
        if (attackRoutine != null) StopCoroutine(attackRoutine);
        damageable.OnDamageTaken -= OnDamageTaken;
    }

    private void OnDamageTaken(HitInfo info)
    {
        // Hasar alındığında saldırı döngüsünü sıfırla
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = StartCoroutine(ProjectileAttackLoop());
        }
    }

    private IEnumerator ProjectileAttackLoop()
    {
        // Ateş süresi, düşman sahneye çıktıktan sonra saymaya başlar
        yield return null;
        while (state.Current == CharacterState.Spawning) yield return null;

        while (true)
        {
            float attackSpeed = Mathf.Max(0.1f, stats.Evaluate(StatType.AttackSpeed, 1f));
            yield return new WaitForSeconds(attackInterval / attackSpeed);

            Transform target = EnemyTarget.Resolve(playerTransform);
            if (projectilePrefab == null || target == null || !state.CanAct) continue;

            FireProjectile(target);
        }
    }

    private void FireProjectile(Transform target)
    {
        GameObject projectileObj = Instantiate(projectilePrefab, transform.position, Quaternion.identity);

        if (projectileObj.TryGetComponent<EnemyProjectile>(out var projectile))
        {
            projectile.Launch(target.position, stats);
            OnFired?.Invoke(transform.position, target.position - transform.position);
        }
        else
        {
            Debug.LogError("Projectile prefab'ında EnemyProjectile component'i yok!", projectileObj);
        }
    }
}
