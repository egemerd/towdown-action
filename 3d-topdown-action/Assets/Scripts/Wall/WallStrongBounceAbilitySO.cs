using UnityEngine;

/// <summary>Çarpan karakteri bounceConfig'e göre sektirir. Default ve güçlü duvar farklı config kullanır.</summary>
[CreateAssetMenu(fileName = "WallStrongBounceAbilitySO", menuName = "WallAbilities/StrongBounceAbility")]
public class WallStrongBounceAbilitySO : WallAbilitySO
{
    [SerializeField] private EnemyBounceConfigSO bounceConfig;

    public override void Apply(WallHitContext ctx)
    {
        if (bounceConfig == null)
        {
            Debug.LogWarning($"[{name}] Bounce config atanmamış, sekme atlandı.", this);
            return;
        }

        if (ctx.hitter.TryGetComponent<IBounceable>(out var bounceable))
            bounceable.Bounce(ctx, bounceConfig);
    }
}
