using System;
using UnityEngine;

/// <summary>Vurulan düşmanın bir duvara çarpması.</summary>
public readonly struct WallSlamInfo
{
    public readonly IDamageable target;
    public readonly WallHitContext wallHit;

    public WallSlamInfo(IDamageable target, WallHitContext wallHit)
    {
        this.target = target;
        this.wallHit = wallHit;
    }
}

/// <summary>
/// Bir saldırganın dövüş olaylarını tek yerde toplar. HitInfo.instigator ile taşınır; hasar normal
/// saldırıdan, skill'den ya da bir upgrade'den gelse de aynı event'ler fırlar.
/// Upgrade efektleri ("öldürünce can kazan" gibi) buraya abone olur.
/// </summary>
[DisallowMultipleComponent]
public class CombatEvents : MonoBehaviour
{
    /// <summary>Her vuruşta. HitInfo.isProc olan hasarlarda FIRLAMAZ, yoksa efektler sonsuz döngüye girer.</summary>
    public event Action<IDamageable, HitInfo> OnHit;
    public event Action<IDamageable, HitInfo> OnKill;
    public event Action<WallSlamInfo> OnWallSlam;

    public void RaiseHit(IDamageable target, HitInfo info)
    {
        if (!info.isProc) OnHit?.Invoke(target, info);
    }

    public void RaiseKill(IDamageable target, HitInfo info) => OnKill?.Invoke(target, info);

    public void RaiseWallSlam(WallSlamInfo info) => OnWallSlam?.Invoke(info);
}
