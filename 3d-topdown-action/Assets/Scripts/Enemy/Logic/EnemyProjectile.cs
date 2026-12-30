using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private float damage = 10f;
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private FlipbookVfxSO impactVfx;

    private Vector3 direction;
    private float finalDamage;

    /// <summary>Hasar, atıldığı andaki enemy statlarıyla belirlenir. Enemy ölse de mermi değişmez.</summary>
    public void Launch(Vector3 targetPosition, CharacterStats ownerStats)
    {
        direction = (targetPosition - transform.position).normalized;
        transform.rotation = Quaternion.LookRotation(direction);
        finalDamage = ownerStats != null ? ownerStats.Evaluate(StatType.AttackDamage, damage) : damage;

        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        transform.position += direction * speed * Time.deltaTime;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (((1 << other.gameObject.layer) & playerLayer) == 0) return;

        if (other.TryGetComponent<IDamageable>(out var damageable))
        {
            HitInfo info = HitInfo.FromAttack(
                source: transform.position - direction,
                target: other.ClosestPoint(transform.position),
                damage: finalDamage,
                knockback: 0f,
                knockbackConfig: null,
                chainIndex: 0,
                isKnockedAttack: false
            );
            damageable.TakeDamage(info);
        }

        VfxPlayer.Play(impactVfx, transform.position, direction);
        Destroy(gameObject);
    }
}
