using UnityEngine;

public class Wall : MonoBehaviour
{
    public WallAbilitySO wallAbility;

    private WallBounceEffect bounceEffect; // opsiyonel

    private void Awake() => bounceEffect = GetComponent<WallBounceEffect>();

    /// <summary>Bir karakter savrulurken bu duvara çarptığında çağrılır.</summary>
    public void HandleImpact(WallHitContext ctx)
    {
        if (bounceEffect != null) bounceEffect.BounceEffect();
        if (wallAbility != null) wallAbility.Apply(ctx);
    }
}
