using UnityEngine;

/// <summary>Çarpan düşmanın üstüne bir durum etkisi bırakır (kanama, kırılganlık).</summary>
[CreateAssetMenu(fileName = "WallStatus", menuName = "Roguelite/Wall Effects/Status")]
public class WallStatusEffectSO : WallEffectSO
{
    public StatusEffectSO status;
    [Min(1)] public int stacks = 1;

    public override void Apply(in WallHitContext hit, EnemyHealth enemy, float power)
    {
        if (status != null)
            StatusEffects.On(enemy.gameObject).Add(status, Mathf.RoundToInt(stacks * power), PlayerCombat);
    }
}
