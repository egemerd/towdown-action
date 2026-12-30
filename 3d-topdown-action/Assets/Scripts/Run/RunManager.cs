using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tek bir roguelite run'ı: tohum, upgrade teklifleri ve ölünce yeniden başlama.
/// Oda sistemi veya upgrade seçim ekranı RollUpgrades + PlayerUpgrades.Add ile bağlanır.
/// </summary>
public class RunManager : MonoBehaviour
{
    [Tooltip("Boş bırakılırsa sahnedeki player kullanılır.")]
    [SerializeField] private PlayerCore player;

    [Header("Upgrades")]
    [SerializeField] private UpgradePoolSO upgradePool;
    [Tooltip("0 = her run'da rastgele. Başka bir değer aynı teklif sırasını tekrar üretir.")]
    [SerializeField] private int seed = 0;

    [Header("Death")]
    [SerializeField] private bool restartOnDeath = true;
    [Tooltip("Ölümden sonra sahnenin yeniden yüklenmesine kadar geçen süre (gerçek saniye).")]
    [SerializeField, Min(0f)] private float restartDelay = 1.5f;

    private System.Random rng;

    public int Seed { get; private set; }

    /// <summary>Player öldü, run bitti. Sonuç ekranı buraya bağlanabilir.</summary>
    public event Action OnRunEnded;

    private void Start()
    {
        Seed = seed != 0 ? seed : Environment.TickCount;
        rng = new System.Random(Seed);

        if (player == null) player = PlayerCore.Current;
        if (player == null)
        {
            Debug.LogError("[RunManager] Sahnede player bulunamadı!", this);
            return;
        }
        player.Health.OnDied += HandlePlayerDied;
    }

    private void OnDestroy()
    {
        if (player != null) player.Health.OnDied -= HandlePlayerDied;
    }

    /// <summary>Oyuncuya sunulacak seçenekler. Seçilen, player.Upgrades.Add ile verilir.</summary>
    public List<UpgradeSO> RollUpgrades(int count)
    {
        if (upgradePool == null || player == null) return new List<UpgradeSO>();
        return upgradePool.Roll(rng, count, player.Upgrades);
    }

    private void HandlePlayerDied()
    {
        OnRunEnded?.Invoke();
        if (restartOnDeath) StartCoroutine(RestartRoutine());
    }

    private IEnumerator RestartRoutine()
    {
        yield return new WaitForSecondsRealtime(restartDelay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Seçim ekranı gelene kadar build denemek için: Play modunda component'in sağ üst menüsünden
    [ContextMenu("Havuzdan rastgele upgrade ver")]
    private void GiveRandomUpgrade()
    {
        if (!Application.isPlaying) return;

        List<UpgradeSO> roll = RollUpgrades(1);
        if (roll.Count == 0)
        {
            Debug.Log("[RunManager] Havuzda alınabilecek upgrade kalmadı.");
            return;
        }

        player.Upgrades.Add(roll[0]);
        Debug.Log($"[RunManager] {roll[0].displayName} verildi ({player.Upgrades.GetStacks(roll[0])}/{roll[0].maxStacks}).");
    }
}
