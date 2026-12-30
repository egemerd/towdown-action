/// <summary>Duvardan sekebilen karakterler.</summary>
public interface IBounceable 
{
    void Bounce(WallHitContext hit, EnemyBounceConfigSO config);
}
