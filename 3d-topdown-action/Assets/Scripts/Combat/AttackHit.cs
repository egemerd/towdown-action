using UnityEngine;

/// <summary>Düşman ve boss saldırılarının player'a vuruşu.</summary>
public static class AttackHit
{
    /// <summary>
    /// Player işaretli alanın içindeyse vurur. Dokunulmazlık hasarı yutsa da true döner: saldırı harcandı.
    /// </summary>
    /// <param name="source">Hasarın geldiği yer, vuruş yönü buradan hesaplanır.</param>
    public static bool Try(in AttackArea area, Vector3 origin, Vector3 direction, Vector3 source, float damage)
    {
        PlayerCore player = PlayerCore.Current;
        if (player == null || !player.Health.IsAlive) return false;
        if (!area.Contains(origin, direction, player.transform.position)) return false;

        player.Health.TakeDamage(HitInfo.FromAttack(
            source: source,
            target: player.GetComponent<Collider>().ClosestPoint(source),
            damage: damage,
            knockback: 0f,
            knockbackConfig: null,
            chainIndex: 0,
            isKnockedAttack: false));
        return true;
    }
}
