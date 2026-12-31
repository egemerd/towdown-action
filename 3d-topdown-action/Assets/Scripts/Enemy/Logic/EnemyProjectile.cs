using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private float damage = 10f;
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private LayerMask playerLayer;
    [Tooltip("Merminin çarpıp yok olduğu layer'lar.")]
    [SerializeField] private LayerMask obstacleLayers;
    [SerializeField] private FlipbookVfxSO impactVfx;

    private Vector3 direction;
    private float finalDamage;

    public float Speed => speed;

    /// <summary>Hasar, atıldığı andaki statlarla belirlenir. Atan ölse de mermi değişmez.</summary>
    public void Launch(Vector3 direction, CharacterStats ownerStats)
    {
        this.direction = direction.normalized;
        transform.rotation = Quaternion.LookRotation(this.direction);
        finalDamage = ownerStats != null ? ownerStats.Evaluate(StatType.AttackDamage, damage) : damage;

        Destroy(gameObject, lifetime);
    }

    /// <summary>
    /// Bu yönde engele çarpmadan ne kadar gider. Nişan çizgisi bununla çizilir ki merminin gerçek yolunu göstersin.
    /// </summary>
    public float ClearDistance(Vector3 from, Vector3 direction, float maxDistance) =>
        HitsObstacle(from, direction, maxDistance, out RaycastHit hit) ? hit.distance : maxDistance;

    private bool HitsObstacle(Vector3 from, Vector3 direction, float distance, out RaycastHit hit) =>
        Physics.Raycast(from, direction, out hit, distance, obstacleLayers, QueryTriggerInteraction.Ignore);

    private void Update()
    {
        float step = speed * Time.deltaTime;

        if (HitsObstacle(transform.position, direction, step, out RaycastHit hit))
        {
            Burst(hit.point);
            return;
        }

        transform.position += direction * step;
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

        Burst(transform.position);
    }

    private void Burst(Vector3 position)
    {
        VfxPlayer.Play(impactVfx, position, direction);
        Destroy(gameObject);
    }
}
