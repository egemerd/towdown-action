using UnityEngine;

public class EnemyLook : MonoBehaviour
{
    [Tooltip("Boş bırakılırsa sahnedeki player hedef alınır.")]
    [SerializeField] private Transform target;

    private CharacterStateController state;
    private Vector3? held;

    private void Awake() => state = GetComponent<CharacterStateController>();

    /// <summary>Player'ı izlemeyi bırakıp bu yöne bakar. Saldırırken gövde ile yerdeki işaret aynı yönü göstersin.</summary>
    public void Hold(Vector3 direction) => held = direction;

    /// <summary>Tekrar player'ı izler.</summary>
    public void Release() => held = null;

    private void Update()
    {
        if (held.HasValue)
        {
            transform.rotation = Quaternion.LookRotation(held.Value);
            return;
        }

        Transform currentTarget = EnemyTarget.Resolve(target);
        if (currentTarget == null) return;

        Vector3 point = currentTarget.position;
        // Yerin altından çıkarken yukarı bakıp yan yatmasın
        if (state != null && state.Current == CharacterState.Spawning) point.y = transform.position.y;
        transform.LookAt(point);
    }
}
