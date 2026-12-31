using UnityEngine;

public class EnemyLook : MonoBehaviour
{
    [Tooltip("Boş bırakılırsa sahnedeki player hedef alınır.")]
    [SerializeField] private Transform target;

    private CharacterStateController state;

    private void Awake() => state = GetComponent<CharacterStateController>();

    private void Update()
    {
        Transform currentTarget = EnemyTarget.Resolve(target);
        if (currentTarget == null) return;

        Vector3 point = currentTarget.position;
        // Yerin altından çıkarken yukarı bakıp yan yatmasın
        if (state != null && state.Current == CharacterState.Spawning) point.y = transform.position.y;
        transform.LookAt(point);
    }
}
