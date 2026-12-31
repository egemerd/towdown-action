using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Çarpan düşmandan en yakındaki düşmanlara sıçrar. Sıçradığı herkese hasar verir ve çarpan düşmanın
/// üstündeki durum etkilerini kopyalar: bir düşmana yapılan hazırlık bütün gruba yayılır.
/// </summary>
[CreateAssetMenu(fileName = "WallChain", menuName = "Roguelite/Wall Effects/Chain")]
public class WallChainEffectSO : WallEffectSO
{
    [Min(0f)] public float damage = 8f;
    [Tooltip("Sıçrayabileceği en uzak mesafe (unit).")]
    [Min(0.1f)] public float range = 7f;
    [Tooltip("En fazla kaç düşmana sıçrar (çarpan düşman hariç).")]
    [Min(1)] public int targets = 3;
    [Tooltip("Çarpan düşmanın durum etkileri de kopyalansın.")]
    public bool copyStatuses = true;
    [SerializeField] private LayerMask targetLayers;

    [Header("Efekt")]
    public LightningArcSO arc;

    private static readonly Collider[] buffer = new Collider[32];

    public override void Apply(in WallHitContext hit, EnemyHealth enemy, float power)
    {
        Vector3 from = enemy.transform.position;
        StatusEffects source = StatusEffects.On(enemy.gameObject);

        foreach (EnemyHealth target in FindNearest(from, enemy))
        {
            if (arc != null) arc.Play(from, target.transform.position);
            if (copyStatuses) source.CopyTo(StatusEffects.On(target.gameObject));
            Damage(target, damage * power, target.transform.position, (target.transform.position - from).normalized);
        }

        if (arc != null) arc.Play(hit.hitPoint + Vector3.up, from);
        Damage(enemy, damage * power, hit.hitPoint, hit.hitNormal);
    }

    // Boss da hedeftir. Yerdeki yükseltmelerin canı yoktur, onlara sıçramaz
    private List<EnemyHealth> FindNearest(Vector3 from, EnemyHealth except)
    {
        var found = new List<EnemyHealth>();
        int count = Physics.OverlapSphereNonAlloc(from, range, buffer, targetLayers);
        for (int i = 0; i < count; i++)
        {
            if (buffer[i].TryGetComponent<EnemyHealth>(out var other) && other != except && other.IsAlive) found.Add(other);
        }

        found.Sort((a, b) => (a.transform.position - from).sqrMagnitude.CompareTo((b.transform.position - from).sqrMagnitude));
        if (found.Count > targets) found.RemoveRange(targets, found.Count - targets);
        return found;
    }
}
