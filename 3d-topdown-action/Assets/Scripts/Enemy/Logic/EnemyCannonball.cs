using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Savrulan düşmanı gülleye çevirir ve savrulma bitince kendini siler. Prefab'a eklenmez, yaylı duvar takar
/// (WallCannonEffectSO). Her düşmana bir savrulmada bir kez çarpar.
/// </summary>
[RequireComponent(typeof(EnemyKnockback))]
public class EnemyCannonball : MonoBehaviour
{
    private static readonly Collider[] buffer = new Collider[16];

    private readonly HashSet<IDamageable> struck = new HashSet<IDamageable>();
    private EnemyKnockback knockback;
    private EnemyHealth health;
    private WallCannonEffectSO config;
    private float power;

    public static void Begin(EnemyHealth enemy, WallCannonEffectSO config, float power)
    {
        // Aynı savrulmada tekrar çarptıysa taze başlar, herkese yeniden çarpabilir
        if (!enemy.TryGetComponent<EnemyCannonball>(out var ball)) ball = enemy.gameObject.AddComponent<EnemyCannonball>();
        ball.config = config;
        ball.power = power;
        ball.struck.Clear();
        ball.struck.Add(enemy);
    }

    private void Awake()
    {
        knockback = GetComponent<EnemyKnockback>();
        health = GetComponent<EnemyHealth>();
    }

    private void Update()
    {
        if (!knockback.IsKnockedBack || !health.IsAlive)
        {
            Destroy(this);
            return;
        }

        Vector3 velocity = knockback.CurrentVelocity;
        if (velocity.magnitude < config.minSpeed) return;

        // Bir karede kat ettiği yolu tarar: hızlı giderken kimsenin üstünden atlamasın
        Vector3 step = velocity * Time.deltaTime;
        int count = Physics.OverlapCapsuleNonAlloc(transform.position, transform.position + step, config.radius,
            buffer, config.targetLayers);

        for (int i = 0; i < count; i++)
        {
            Collider other = buffer[i];
            if (!other.TryGetComponent<IDamageable>(out var target) || !target.IsAlive || !struck.Add(target)) continue;

            Vector3 direction = other.transform.position - transform.position;
            direction.y = 0f;
            config.Strike(health, target, power, other.ClosestPoint(transform.position), (direction.normalized + velocity.normalized).normalized);
        }
    }
}
