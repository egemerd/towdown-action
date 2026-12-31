using System;
using UnityEngine;

public class Wall : MonoBehaviour
{
    public WallAbilitySO wallAbility;

    private WallBounceEffect bounceEffect; // opsiyonel

    /// <summary>Duvara her çarpmada, yeteneği çalışmadan önce.</summary>
    public event Action<WallHitContext> OnImpact;

    private void Awake() => bounceEffect = GetComponent<WallBounceEffect>();

    /// <summary>Bir karakter savrulurken bu duvara çarptığında çağrılır.</summary>
    public void HandleImpact(WallHitContext ctx)
    {
        PlayImpact(ctx);
        if (wallAbility != null) wallAbility.Apply(ctx);
    }

    /// <summary>Duvarın sadece sarsılması: yeteneği çalışmaz.</summary>
    public void PlayImpact(WallHitContext ctx)
    {
        if (bounceEffect != null) bounceEffect.BounceEffect();
        OnImpact?.Invoke(ctx);
    }
}
