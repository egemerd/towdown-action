using UnityEngine;

public class EnemyLook : MonoBehaviour
{
    [Tooltip("Boş bırakılırsa sahnedeki player hedef alınır.")]
    [SerializeField] private Transform target;

    private void Update()
    {
        Transform currentTarget = EnemyTarget.Resolve(target);
        if (currentTarget != null) transform.LookAt(currentTarget);
    }
}
