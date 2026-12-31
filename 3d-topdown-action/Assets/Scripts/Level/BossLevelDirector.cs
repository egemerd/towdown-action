using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Leveli baştan sona yönetir: fazları sırayla oynatır, boss'un canı fazın sınırına inince sonrakine geçer,
/// boss ölünce leveli bitirir. Fazların içeriği BossLevelSO'dadır.
/// </summary>
[RequireComponent(typeof(WaveSpawner))]
public class BossLevelDirector : MonoBehaviour
{
    [SerializeField] private BossLevelSO level;
    [SerializeField] private BossCore boss;
    [Tooltip("Level başında arenaya bırakılan duvar yükseltmeleri. Doluysa dövüş onlar yerleşince başlar. Boş bırakılabilir.")]
    [SerializeField] private WallUpgradeDrops drops;

    [Header("Test")]
    [Tooltip("Leveli bu fazdan başlatır. 1 = baştan.")]
    [SerializeField, Min(1)] private int startPhase = 1;

    [Header("Debug (runtime)")]
    [Tooltip("Sadece test için. Oyuncuya gösterilmez.")]
    [SerializeField] private int currentPhase;
    [SerializeField] private int currentWave;

    private WaveSpawner spawner;
    private Coroutine fight;
    private Coroutine waves;

    public BossCore Boss => boss;
    public BossLevelSO Level => level;
    public bool IsCompleted { get; private set; }

    /// <summary>Parametre: fazın sırası (0'dan başlar).</summary>
    public event Action<int> OnPhaseStarted;
    /// <summary>Boss öldü, level bitti.</summary>
    public event Action OnLevelCompleted;

    private void Awake() => spawner = GetComponent<WaveSpawner>();

    // Player ve boss Awake'te hazırlanır
    private void Start()
    {
        if (level == null || boss == null || level.phases.Count == 0)
        {
            Debug.LogError("[BossLevelDirector] Level verisi, fazları veya boss eksik!", this);
            return;
        }

        boss.Health.OnDied += HandleBossDied;
        if (PlayerCore.Current != null) PlayerCore.Current.Health.OnDied += StopFight;

        fight = StartCoroutine(FightRoutine(startPhase - 1, waitForDrops: drops != null));
    }

    private void OnDestroy()
    {
        if (boss != null && boss.Health != null) boss.Health.OnDied -= HandleBossDied;
        if (PlayerCore.Current != null) PlayerCore.Current.Health.OnDied -= StopFight;
        AttackTickets.Limit = int.MaxValue;
    }

    /// <summary>
    /// Dövüşü verilen fazın başına alır (0'dan başlar): düşmanlar ölür, boss'un canı o fazın başındaki değere gelir.
    /// </summary>
    public void RestartFromPhase(int index)
    {
        if (fight == null || IsCompleted) return;

        StopFight();
        spawner.KillAll();
        fight = StartCoroutine(FightRoutine(index, waitForDrops: false));
    }

    private IEnumerator FightRoutine(int first, bool waitForDrops)
    {
        first = Mathf.Clamp(first, 0, level.phases.Count - 1);
        float startHealth = first == 0 ? boss.Health.MaxHealth : HealthAtEnd(first - 1);
        boss.Health.IsInvulnerable = false;
        boss.Health.SetCurrentHealth(startHealth);
        boss.Health.HealthFloor = HealthAtEnd(first);

        // Hazırlık bitmeden boss'a vuran da dövüşü başlatır
        if (waitForDrops) yield return new WaitUntil(() => drops.IsReady || boss.Health.CurrentHealth < startHealth);
        yield return new WaitForSeconds(level.firstWaveDelay);

        for (int i = first; i < level.phases.Count; i++)
        {
            if (i > first) yield return TransitionRoutine(level.transition);
            yield return PhaseRoutine(i);
        }
    }

    private IEnumerator PhaseRoutine(int index)
    {
        BossPhase phase = level.phases[index];
        float end = HealthAtEnd(index);

        currentPhase = index + 1;
        boss.Health.HealthFloor = end;
        boss.Stats.RemoveModifiersFrom(this);
        boss.Stats.AddModifiers(this, phase.BossModifiers());
        AttackTickets.Limit = phase.maxAttackers;

        boss.Attacks.Begin(phase);
        waves = StartCoroutine(WavesRoutine(phase));
        OnPhaseStarted?.Invoke(index);

        // Son fazda sınır 0'dır; boss ölünce HandleBossDied dövüşü durdurur
        yield return new WaitUntil(() => boss.Health.CurrentHealth <= end + 0.01f);
        StopPhase();
    }

    private IEnumerator WavesRoutine(BossPhase phase)
    {
        do
        {
            for (int i = 0; i < phase.waves.Count; i++)
            {
                WaveSO wave = phase.waves[i];
                if (wave == null) continue;

                currentWave = i + 1;
                yield return spawner.Run(wave, phase.enemies.ToModifiers(), level.emergence);
                yield return new WaitForSeconds(wave.restAfter);
            }

            yield return null; // liste boşsa döngü oyunu dondurmasın
        }
        while (phase.repeatWaves);
    }

    private IEnumerator TransitionRoutine(PhaseTransition transition)
    {
        boss.Health.IsInvulnerable = true;
        AttackTickets.Limit = 0;

        boss.Attacks.WindUp(BossWindup.Jump, transition.riseDuration);
        yield return new WaitForSeconds(transition.riseDuration);

        boss.Attacks.Land(BossWindup.Jump);
        PushEnemies(transition);
        if (transition.burst != null)
            VfxPlayer.Play(transition.burst, boss.transform.position, scale: transition.burstRadius * 2f / transition.burst.size);
        if (transition.shake != null && CameraShaker.Current != null) CameraShaker.Current.Shake(transition.shake, 1f);
        if (PlayerCore.Current != null) PlayerCore.Current.Health.Heal(transition.playerHeal);

        yield return new WaitForSeconds(transition.rest);
        boss.Health.IsInvulnerable = false;
    }

    private void PushEnemies(PhaseTransition transition)
    {
        foreach (EnemyHealth enemy in spawner.Enemies)
        {
            if (enemy == null || !enemy.IsAlive || !enemy.TryGetComponent<EnemyKnockback>(out var knockback)) continue;
            // Henüz yerin altında olan çıkmaya devam etsin
            if (enemy.GetComponent<CharacterStateController>().Current == CharacterState.Spawning) continue;

            Vector3 away = enemy.transform.position - boss.transform.position;
            away.y = 0f;
            knockback.ApplyForce(away.normalized * transition.pushForce, transition.pushConfig);
        }
    }

    private float HealthAtEnd(int index) => index >= level.phases.Count - 1
        ? 0f
        : boss.Health.MaxHealth * level.phases[index].endsAtHealth * 0.01f;

    private void StopPhase()
    {
        if (waves != null) StopCoroutine(waves);
        waves = null;
        spawner.Stop();
        boss.Attacks.Stop();
    }

    private void StopFight()
    {
        if (fight != null) StopCoroutine(fight);
        StopPhase();
    }

    private void HandleBossDied()
    {
        if (IsCompleted) return;
        IsCompleted = true;

        StopFight();
        spawner.KillAll();
        OnLevelCompleted?.Invoke();
    }
}
