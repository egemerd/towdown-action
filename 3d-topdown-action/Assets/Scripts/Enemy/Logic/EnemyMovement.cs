using UnityEngine;

[RequireComponent(typeof(EnemyMotor), typeof(CharacterStats), typeof(CharacterStateController))]
public class EnemyMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2f;
    [Tooltip("Boş bırakılırsa sahnedeki player hedef alınır.")]
    [SerializeField] private Transform target;

    private EnemyMotor motor;
    private CharacterStats stats;
    private CharacterStateController state;

    private void Awake()
    {
        motor = GetComponent<EnemyMotor>();
        stats = GetComponent<CharacterStats>();
        state = GetComponent<CharacterStateController>();
    }

    private void Update()
    {
        // Knockback, dash, stun veya ölüm sırasında yürüme
        if (!state.CanAct) return;

        Transform currentTarget = EnemyTarget.Resolve(target);
        if (currentTarget == null) return;

        Vector3 toTarget = currentTarget.position - transform.position;
        toTarget.y = 0f;

        float step = stats.Evaluate(StatType.MoveSpeed, moveSpeed) * Time.deltaTime;
        motor.Move(Vector3.ClampMagnitude(toTarget, step), out _);
    }
}
