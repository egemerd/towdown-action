using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Leveli baştan sona yönetir: dalgaları sırayla başlatır, boss ölünce leveli bitirir.
/// Dalgalar bitse de boss yaşıyorsa level sürer.
/// </summary>
[RequireComponent(typeof(WaveSpawner))]
public class BossLevelDirector : MonoBehaviour
{
    [SerializeField] private BossLevelSO level;
    [SerializeField] private BossCore boss;

    [Header("Debug (runtime)")]
    [Tooltip("Sadece test için. Oyuncuya gösterilmez.")]
    [SerializeField] private int currentWave;

    private WaveSpawner spawner;
    private Coroutine wavesRoutine;

    public BossCore Boss => boss;
    public bool IsCompleted { get; private set; }

    /// <summary>Parametre: dalganın sırası (0'dan başlar).</summary>
    public event Action<int> OnWaveStarted;
    public event Action OnWavesFinished;
    /// <summary>Boss öldü, level bitti.</summary>
    public event Action OnLevelCompleted;

    private void Awake() => spawner = GetComponent<WaveSpawner>();

    // Player ve boss Awake'te hazırlanır
    private void Start()
    {
        if (level == null || boss == null)
        {
            Debug.LogError("[BossLevelDirector] Level verisi veya boss atanmamış!", this);
            return;
        }

        boss.Health.OnDied += HandleBossDied;
        if (PlayerCore.Current != null) PlayerCore.Current.Health.OnDied += StopWaves;

        wavesRoutine = StartCoroutine(WavesRoutine());
    }

    private void OnDestroy()
    {
        if (boss != null && boss.Health != null) boss.Health.OnDied -= HandleBossDied;
        if (PlayerCore.Current != null) PlayerCore.Current.Health.OnDied -= StopWaves;
    }

    private IEnumerator WavesRoutine()
    {
        yield return new WaitForSeconds(level.firstWaveDelay);

        for (int i = 0; i < level.waves.Count; i++)
        {
            WaveSO wave = level.waves[i];
            if (wave == null) continue;

            currentWave = i + 1;
            OnWaveStarted?.Invoke(i);

            yield return spawner.Run(wave, level.emergence);
            yield return new WaitForSeconds(wave.restAfter);
        }

        wavesRoutine = null;
        OnWavesFinished?.Invoke();
    }

    private void StopWaves()
    {
        if (wavesRoutine != null) StopCoroutine(wavesRoutine);
        wavesRoutine = null;
        spawner.Stop();
    }

    private void HandleBossDied()
    {
        if (IsCompleted) return;
        IsCompleted = true;

        StopWaves();
        spawner.KillAll();
        OnLevelCompleted?.Invoke();
    }
}
