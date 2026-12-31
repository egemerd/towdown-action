using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Level başında duvar yükseltmelerini arenaya bırakır. Şimdilik hepsi baştan gelir; ileride seçim ekranı veya
/// boss ödülü gelince aynı objeyi Drop ile bırakması yeterli, bu component kapatılabilir.
/// </summary>
public class WallUpgradeDrops : MonoBehaviour
{
    [SerializeField] private WallUpgradePickup pickupPrefab;
    [SerializeField] private Arena arena;
    [Tooltip("Level başında arenaya bırakılacak yükseltmeler.")]
    [SerializeField] private List<WallUpgradeSO> startingUpgrades = new List<WallUpgradeSO>();
    [Tooltip("Arenanın ortasından ne kadar uzağa dizilecekleri (unit).")]
    [SerializeField, Min(0f)] private float ringRadius = 5f;

    [Header("Hazırlık")]
    [Tooltip("Dövüş, bütün duvarlar yükseltilene kadar en fazla bu kadar bekler (saniye). 0 = hiç beklemez.")]
    [SerializeField, Min(0f)] private float maxWait = 40f;

    private readonly List<WallUpgradePickup> dropped = new List<WallUpgradePickup>();
    private WallUpgradeSlot[] slots;
    private float startTime;

    /// <summary>Dövüş başlayabilir: duvarlar doldu, yerde obje kalmadı veya süre doldu.</summary>
    public bool IsReady =>
        Time.time - startTime >= maxWait ||
        dropped.All(pickup => pickup == null) ||
        slots.All(slot => slot.Upgrade != null);

    // Level yöneticisi Start'ta sormaya başlar, o ana kadar objeler yerinde olmalı
    private void Awake()
    {
        startTime = Time.time;
        slots = FindObjectsByType<WallUpgradeSlot>(FindObjectsSortMode.None);

        for (int i = 0; i < startingUpgrades.Count; i++)
        {
            float angle = 360f * i / startingUpgrades.Count;
            Drop(startingUpgrades[i], arena.transform.position + Quaternion.Euler(0f, angle, 0f) * Vector3.back * ringRadius);
        }
    }

    /// <summary>Yükseltmeyi arenaya bırakır. Nokta doluysa en yakın boş yere konur.</summary>
    public WallUpgradePickup Drop(WallUpgradeSO upgrade, Vector3 point)
    {
        if (upgrade == null) return null;

        WallUpgradePickup pickup = Instantiate(pickupPrefab, arena.FindFreePoint(point), Quaternion.identity);
        pickup.Setup(upgrade);
        dropped.Add(pickup);
        return pickup;
    }
}
