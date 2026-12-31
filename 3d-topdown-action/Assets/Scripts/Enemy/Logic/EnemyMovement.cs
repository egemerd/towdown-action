using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hedefe yürür. Önüne duvar veya boss çıkarsa etrafından dolanır, diğer yürüyenlerle üst üste binmez.
/// </summary>
[RequireComponent(typeof(EnemyMotor), typeof(CharacterStats), typeof(CharacterStateController))]
public class EnemyMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2f;
    [Tooltip("Boş bırakılırsa sahnedeki player hedef alınır.")]
    [SerializeField] private Transform target;

    [Tooltip("Hedefe bu mesafede durur.")]
    [SerializeField, Min(0f)] private float stoppingDistance = 1.2f;
    [Tooltip("Diğer yürüyen düşmanlarla korunan mesafe. 0 = üst üste binebilirler.")]
    [SerializeField, Min(0f)] private float separationDistance = 1.3f;

    // Engelden ayrıldıktan sonra dolanma yönünü bu süre hatırlar, yoksa köşede ileri geri titrer
    private const float SideMemory = 0.25f;
    private const float MinHeading = 0.15f;
    private const float SeparationWeight = 2f;

    private static readonly List<EnemyMovement> walkers = new List<EnemyMovement>();

    private EnemyMotor motor;
    private CharacterStats stats;
    private CharacterStateController state;
    private float side = 1f;
    private float sideExpiry;

    private void Awake()
    {
        motor = GetComponent<EnemyMotor>();
        stats = GetComponent<CharacterStats>();
        state = GetComponent<CharacterStateController>();
    }

    private void OnEnable() => walkers.Add(this);
    private void OnDisable() => walkers.Remove(this);

    private void Update()
    {
        // Knockback, dash, stun veya ölüm sırasında yürüme
        if (!state.CanAct) return;

        Transform currentTarget = EnemyTarget.Resolve(target);
        if (currentTarget == null) return;

        Vector3 toTarget = currentTarget.position - transform.position;
        toTarget.y = 0f;
        float remaining = toTarget.magnitude - stoppingDistance;

        Vector3 forward = toTarget.normalized;

        Vector3 heading = Separation() * SeparationWeight;
        if (remaining > 0f) heading += forward;
        else heading -= forward * Mathf.Max(0f, Vector3.Dot(heading, forward)); // itilirken hedefin içine girme
        heading = Vector3.ClampMagnitude(heading, 1f);
        if (heading.magnitude < MinHeading) return;

        float step = stats.Evaluate(StatType.MoveSpeed, moveSpeed) * Time.deltaTime;
        if (motor.Move(heading * step, out WallContact contact))
            WalkAround(contact, heading, step);
    }

    private void WalkAround(WallContact contact, Vector3 heading, float step)
    {
        Vector3 along = Vector3.Cross(Vector3.up, contact.normal);

        if (Time.time >= sideExpiry) side = Vector3.Dot(heading, along) >= 0f ? 1f : -1f;
        sideExpiry = Time.time + SideMemory;

        // Bu taraf da kapalıysa (iç köşe) diğer taraftan dene
        if (motor.Move(along * (side * step), out _)) side = -side;
    }

    /// <summary>Çok yaklaşan diğer yürüyenlerden uzağa iten yön.</summary>
    private Vector3 Separation()
    {
        Vector3 push = Vector3.zero;
        if (separationDistance <= 0f) return push;

        foreach (EnemyMovement other in walkers)
        {
            if (other == this) continue;

            Vector3 away = transform.position - other.transform.position;
            away.y = 0f;
            float distance = away.magnitude;
            if (distance >= separationDistance) continue;

            // Tam üst üsteyse yön yok, her biri kendi yönüne ayrılır
            Vector3 direction = distance > 0.001f ? away / distance : transform.right;
            push += direction * (1f - distance / separationDistance);
        }

        return push;
    }
}
