using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Dövüş alanı. Düşmanların nereye doğabileceğini bilir. Doğma yüksekliği bu objenin yüksekliğidir.
/// </summary>
public class Arena : MonoBehaviour
{
    [Tooltip("Alanın boyutu (X ve Z), iplerin içi.")]
    [SerializeField] private Vector2 size = new Vector2(17.2f, 17.2f);
    [Tooltip("Düşmanların doğarken kenardan uzak durduğu mesafe.")]
    [SerializeField, Min(0f)] private float spawnMargin = 1.5f;

    [Header("Doğma yeri kontrolü")]
    [Tooltip("Doğan düşmanın çevresinde boş olması gereken yarıçap.")]
    [SerializeField, Min(0.1f)] private float clearance = 0.9f;
    [Tooltip("Üstüne düşman doğmaması gereken layer'lar.")]
    [SerializeField] private LayerMask blockedLayers;
    [Tooltip("Zeminin layer'ı. Düşmanın çıkacağı delik bu yüzeyde açılır.")]
    [SerializeField] private LayerMask groundLayers = 1;

    private const int Attempts = 24;
    private const float GroundSearchDistance = 10f;

    public Vector3 RandomPoint()
    {
        Vector2 half = SpawnHalfSize;
        return transform.position + new Vector3(Random.Range(-half.x, half.x), 0f, Random.Range(-half.y, half.y));
    }

    /// <summary>İstenen noktaya en yakın boş yer: arenanın içine çeker, doluysa çevresinde arar.</summary>
    /// <param name="isTaken">Fiziğin göremediği doluluklar için ek kontrol (ör. henüz yerin altındaki düşman).</param>
    public Vector3 FindFreePoint(Vector3 wanted, Predicate<Vector3> isTaken = null)
    {
        Vector3 origin = Clamp(wanted);
        Vector3 point = origin;

        for (int i = 1; i <= Attempts; i++)
        {
            if (IsFree(point) && (isTaken == null || !isTaken(point))) return point;

            Vector2 offset = Random.insideUnitCircle.normalized * (clearance * i * 0.4f);
            point = Clamp(origin + new Vector3(offset.x, 0f, offset.y));
        }

        return point;
    }

    /// <summary>Noktanın altındaki zemin yüzeyi.</summary>
    public Vector3 GroundBelow(Vector3 point) =>
        Physics.Raycast(point, Vector3.down, out RaycastHit hit, GroundSearchDistance, groundLayers, QueryTriggerInteraction.Ignore)
            ? hit.point
            : point;

    private bool IsFree(Vector3 point) =>
        !Physics.CheckSphere(point, clearance, blockedLayers, QueryTriggerInteraction.Ignore);

    private Vector3 Clamp(Vector3 point)
    {
        Vector2 half = SpawnHalfSize;
        Vector3 local = point - transform.position;
        return transform.position + new Vector3(
            Mathf.Clamp(local.x, -half.x, half.x), 0f, Mathf.Clamp(local.z, -half.y, half.y));
    }

    private Vector2 SpawnHalfSize => Vector2.Max(Vector2.zero, size * 0.5f - Vector2.one * spawnMargin);

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position, new Vector3(size.x, 0f, size.y));
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, new Vector3(SpawnHalfSize.x * 2f, 0f, SpawnHalfSize.y * 2f));
    }
}
