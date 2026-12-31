using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir dalgayı oynatır: düşmanların yerini seçer, doğurur ve yaşayanları takip eder. Hangi dalganın ne zaman
/// geleceğini bilmez, onu BossLevelDirector yönetir.
/// </summary>
public class WaveSpawner : MonoBehaviour
{
    [SerializeField] private Arena arena;
    [Tooltip("Doğan düşmanın diğer düşmanlara en az mesafesi. İki delik iç içe açılmasın diye.")]
    [SerializeField, Min(0f)] private float enemySpacing = 2.5f;

    private readonly List<EnemyHealth> alive = new List<EnemyHealth>();
    private int pending; // sırada, henüz doğmamış

    /// <summary>Doğurduğu düşmanlar. Aralarında ölmüş olanlar bulunabilir.</summary>
    public IReadOnlyList<EnemyHealth> Enemies => alive;

    /// <summary>Yaşayan ve sırada bekleyen düşmanlar.</summary>
    public int Remaining
    {
        get
        {
            alive.RemoveAll(enemy => enemy == null || !enemy.IsAlive);
            return alive.Count + pending;
        }
    }

    /// <summary>Dalga bitene kadar sürer. Bitiş kuralı WaveSO'dadır.</summary>
    /// <param name="modifiers">Dalganın kendi ayarlarına eklenen stat değişiklikleri (fazın zorluğu).</param>
    public IEnumerator Run(WaveSO wave, IReadOnlyList<StatModifier> modifiers, EnemyEmergenceSO emergence)
    {
        foreach (SpawnGroup group in wave.groups)
        {
            if (group.prefab == null)
            {
                Debug.LogError($"[WaveSpawner] {wave.name} içinde prefab'ı boş bir grup var, atlandı.", wave);
                continue;
            }

            pending += group.count;
            StartCoroutine(SpawnGroupRoutine(wave, group, modifiers, emergence));
        }

        float elapsed = 0f;
        while (Remaining > wave.endWhenRemaining && (wave.maxDuration <= 0f || elapsed < wave.maxDuration))
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator SpawnGroupRoutine(WaveSO wave, SpawnGroup group, IReadOnlyList<StatModifier> modifiers, EnemyEmergenceSO emergence)
    {
        if (group.startDelay > 0f) yield return new WaitForSeconds(group.startDelay);

        float groupAngle = Random.Range(0f, 360f);

        for (int i = 0; i < group.count; i++)
        {
            Spawn(wave, group, modifiers, PickPoint(group, i, groupAngle), emergence);
            if (group.interval > 0f && i < group.count - 1) yield return new WaitForSeconds(group.interval);
        }
    }

    private void Spawn(WaveSO wave, SpawnGroup group, IReadOnlyList<StatModifier> modifiers, Vector3 point, EnemyEmergenceSO emergence)
    {
        EnemyCore enemy = Instantiate(group.prefab, point, Quaternion.identity);
        if (enemy.TryGetComponent<CharacterStats>(out var stats))
        {
            stats.AddModifiers(wave, wave.enemyModifiers);
            stats.AddModifiers(wave, modifiers);
        }

        pending--;
        if (enemy.TryGetComponent<EnemyHealth>(out var health)) alive.Add(health);

        if (emergence != null) EnemyEmergence.Begin(enemy, emergence, arena.GroundBelow(point));
    }

    private Vector3 PickPoint(SpawnGroup group, int index, float groupAngle)
    {
        if (group.pattern == null) return arena.FindFreePoint(arena.RandomPoint(), IsNearEnemy);

        Vector3 player = PlayerCore.Current != null ? PlayerCore.Current.transform.position : arena.transform.position;

        return arena.FindFreePoint(group.pattern.GetPoint(new SpawnRequest
        {
            arena = arena,
            playerPosition = player,
            index = index,
            count = group.count,
            groupAngle = groupAngle,
        }), IsNearEnemy);
    }

    // Yerin altındaki düşmanın collider'ı kapalıdır, fizik onu görmez
    private bool IsNearEnemy(Vector3 point)
    {
        foreach (EnemyHealth enemy in alive)
        {
            if (enemy == null || !enemy.IsAlive) continue;

            Vector3 offset = enemy.transform.position - point;
            offset.y = 0f;
            if (offset.sqrMagnitude < enemySpacing * enemySpacing) return true;
        }

        return false;
    }

    /// <summary>Sıradaki doğmaları iptal eder.</summary>
    public void Stop()
    {
        StopAllCoroutines();
        pending = 0;
    }

    /// <summary>Doğmaları iptal eder ve yaşayan herkesi öldürür.</summary>
    public void KillAll()
    {
        Stop();

        foreach (EnemyHealth enemy in alive.ToArray())
        {
            if (enemy != null) enemy.Kill();
        }

        alive.Clear();
    }
}
