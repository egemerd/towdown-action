using UnityEngine;

/// <summary>Eşit aralıklı çember: player'ı kuşatmak veya boss'un etrafını sarmak için.</summary>
[CreateAssetMenu(fileName = "CircleSpawn", menuName = "Level/Spawn Pattern/Circle", order = 11)]
public class CircleSpawnPatternSO : SpawnPatternSO
{
    public enum Center { Player, Arena }

    [SerializeField] private Center center = Center.Player;
    [SerializeField, Min(0.5f)] private float radius = 5f;

    public override Vector3 GetPoint(in SpawnRequest request)
    {
        Vector3 origin = center == Center.Player ? request.playerPosition : request.arena.transform.position;
        float angle = request.groupAngle + 360f * request.index / request.count;
        return origin + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
    }
}
