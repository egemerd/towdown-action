using System;
using UnityEngine;

/// <summary>
/// Yükseltme takılabilen duvar. Bu component'i olmayan duvarlar (köşe direkleri, boss) yükseltilemez.
/// Takılan yükseltme duvarın yeteneğinin yerine geçer ve şeklini değiştirir; yenisi gelirse eskisi çıkar.
/// </summary>
[RequireComponent(typeof(Wall))]
public class WallUpgradeSlot : MonoBehaviour
{
    [Tooltip("Boş bırakılırsa duvar normal başlar. Denemek için buraya bir yükseltme koyabilirsin.")]
    [SerializeField] private WallUpgradeSO startingUpgrade;

    private Wall wall;
    private WallAbilitySO originalAbility;
    private Renderer rope;
    private WallPieces pieces;

    public WallUpgradeSO Upgrade { get; private set; }

    /// <summary>Takılan yükseltme. Çıkarılınca null.</summary>
    public event Action<WallUpgradeSO> OnUpgradeChanged;

    private void Awake()
    {
        wall = GetComponent<Wall>();
        rope = GetComponent<Renderer>();
        originalAbility = wall.wallAbility;
    }

    private void OnEnable() => wall.OnImpact += HandleImpact;
    private void OnDisable() => wall.OnImpact -= HandleImpact;

    private void Start()
    {
        if (startingUpgrade != null && Upgrade == null) Install(startingUpgrade, transform.position);
    }

    /// <param name="point">Dönüşümün başladığı nokta, parçalar buradan iki yana doğru çıkar.</param>
    public void Install(WallUpgradeSO upgrade, Vector3 point)
    {
        if (upgrade == null) return;
        ClearVisual();

        Upgrade = upgrade;
        wall.wallAbility = upgrade;
        pieces = WallPieces.Grow(transform, upgrade, point);
        if (rope != null) rope.enabled = !upgrade.hideRope;
        OnUpgradeChanged?.Invoke(upgrade);
    }

    /// <summary>Duvarı ilk haline döndürür.</summary>
    public void Remove()
    {
        if (Upgrade == null) return;
        ClearVisual();

        Upgrade = null;
        wall.wallAbility = originalAbility;
        OnUpgradeChanged?.Invoke(null);
    }

    /// <summary>Savrulmayan bir çarpma (düşmanın dash'i duvarda bitti): etkiler çalışır ama düşman sekmez.</summary>
    public void HitWithoutBounce(WallHitContext hit)
    {
        if (Upgrade == null) return;
        wall.PlayImpact(hit);
        Upgrade.ApplyEffects(hit);
    }

    private void HandleImpact(WallHitContext hit)
    {
        if (pieces != null) pieces.Punch(hit.hitPoint);
    }

    private void ClearVisual()
    {
        if (pieces != null) pieces.Shrink();
        pieces = null;
        if (rope != null) rope.enabled = true;
    }
}
