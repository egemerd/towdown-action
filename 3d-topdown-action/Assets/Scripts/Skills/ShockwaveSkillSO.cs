using UnityEngine;

/// <summary>Player'ın etrafındaki herkesi dışarı savurur.</summary>
[CreateAssetMenu(fileName = "ShockwaveSkill", menuName = "Roguelite/Skills/Shockwave")]
public class ShockwaveSkillSO : SkillSO
{
    [Header("Shockwave")]
    [Min(0.1f)] public float radius = 3f;

    public override void Activate(PlayerCore player) =>
        HitSphere(player, player.transform.position, radius);
}
