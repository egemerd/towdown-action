using UnityEngine;

/// <summary>Arenada rastgele bir yer, player'a belli bir mesafeden yakın olmamak şartıyla.</summary>
[CreateAssetMenu(fileName = "RandomSpawn", menuName = "Level/Spawn Pattern/Random", order = 10)]
public class RandomSpawnPatternSO : SpawnPatternSO
{
    [SerializeField, Min(0f)] private float minPlayerDistance = 5f;

    private const int Attempts = 12;

    public override Vector3 GetPoint(in SpawnRequest request)
    {
        Vector3 best = request.arena.RandomPoint();

        for (int i = 0; i < Attempts && Distance(best, request) < minPlayerDistance; i++)
        {
            Vector3 candidate = request.arena.RandomPoint();
            if (Distance(candidate, request) > Distance(best, request)) best = candidate;
        }

        return best;
    }

    private static float Distance(Vector3 point, in SpawnRequest request)
    {
        Vector3 offset = point - request.playerPosition;
        offset.y = 0f;
        return offset.magnitude;
    }
}
