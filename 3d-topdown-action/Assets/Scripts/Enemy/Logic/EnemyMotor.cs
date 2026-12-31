using UnityEngine;

/// <summary>Motor'un çarptığı duvar.</summary>
public readonly struct WallContact
{
    public readonly Vector3 point;
    public readonly Vector3 normal; // XZ düzleminde
    public readonly Collider collider;

    public WallContact(Vector3 point, Vector3 normal, Collider collider)
    {
        this.point = point;
        this.normal = normal;
        this.collider = collider;
    }
}

/// <summary>
/// Enemy'yi hareket ettiren TEK yer. Yürüme, dash ve knockback buradan geçer, böylece hiçbiri
/// duvarın içine giremez. Hareket XZ düzlemindedir, yükseklik değişmez.
/// </summary>
[DisallowMultipleComponent]
public class EnemyMotor : MonoBehaviour
{
    [Header("Wall Detection")]
    [SerializeField] private LayerMask wallLayer;
    [Tooltip("Enemy'nin duvara karşı yarıçapı.")]
    [SerializeField] private float radius = 0.62f;

    // Duvarla arada bırakılan pay. Sıfır olursa SphereCast duvarın içinde başlar ve duvarı görmez.
    private const float Skin = 0.02f;

    private static readonly Collider[] overlapBuffer = new Collider[8];

    /// <summary>
    /// delta kadar ilerler. Yolda duvar varsa önünde durur ve true döner.
    /// </summary>
    public bool Move(Vector3 delta, out WallContact contact)
    {
        contact = default;
        delta.y = 0f;

        Vector3 position = PushOutOfWalls(transform.position);
        float distance = delta.magnitude;

        if (distance > 0.00001f && wallLayer != 0)
        {
            Vector3 direction = delta / distance;

            if (Physics.SphereCast(position, radius, direction, out RaycastHit hit,
                    distance + Skin, wallLayer, QueryTriggerInteraction.Ignore))
            {
                Vector3 normal = Flatten(hit.normal, -direction);

                // Duvardan uzaklaşıyorsa çarpma sayılmaz
                if (Vector3.Dot(direction, normal) < -0.0001f)
                {
                    transform.position = position + direction * Mathf.Clamp(hit.distance - Skin, 0f, distance);
                    contact = new WallContact(hit.point, normal, hit.collider);
                    return true;
                }
            }
        }

        transform.position = position + delta;
        return false;
    }

    /// <summary>
    /// Bu yönde duvara çarpmadan ne kadar gidebileceği, en fazla maxDistance. Yolda duvar varsa contact dolu gelir.
    /// Move ile aynı ölçüyü kullanır, bu yüzden önceden çizilen yol gerçekten gidilen yoldur.
    /// </summary>
    public float ClearDistance(Vector3 direction, float maxDistance, out WallContact contact)
    {
        contact = default;
        direction.y = 0f;
        direction.Normalize();

        if (!Physics.SphereCast(transform.position, radius, direction, out RaycastHit hit,
                maxDistance + Skin, wallLayer, QueryTriggerInteraction.Ignore))
            return maxDistance;

        contact = new WallContact(hit.point, Flatten(hit.normal, -direction), hit.collider);
        return Mathf.Clamp(hit.distance - Skin, 0f, maxDistance);
    }

    /// <summary>Spawn, duvar animasyonu vb. yüzünden duvarla iç içe kaldıysa dışarı iter.</summary>
    private Vector3 PushOutOfWalls(Vector3 position)
    {
        if (wallLayer == 0) return position;

        int count = Physics.OverlapSphereNonAlloc(
            position, radius + Skin * 0.5f, overlapBuffer, wallLayer, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Vector3 away = position - overlapBuffer[i].ClosestPoint(position);
            float height = away.y;
            away.y = 0f;

            float gap = away.magnitude;
            if (gap < 0.0001f) continue; // merkez duvarın içinde, güvenli bir yön yok

            float required = Mathf.Sqrt(Mathf.Max(0f, (radius + Skin) * (radius + Skin) - height * height));
            if (gap < required) position += away / gap * (required - gap);
        }

        return position;
    }

    private static Vector3 Flatten(Vector3 vector, Vector3 fallback)
    {
        vector.y = 0f;
        return vector.sqrMagnitude > 0.0001f ? vector.normalized : fallback;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
