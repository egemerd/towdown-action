using UnityEngine;

/// <summary>Nişan yönündeki dar bir alana tek ve ağır vuruş. Enemy'yi istediğin duvara yollamak için.</summary>
[CreateAssetMenu(fileName = "PowerStrikeSkill", menuName = "Roguelite/Skills/Power Strike")]
public class PowerStrikeSkillSO : SkillSO
{
    [Header("Power Strike")]
    [Min(0f)] public float range = 1.6f;
    [Min(0.1f)] public float radius = 1.3f;

    public override void Activate(PlayerCore player) =>
        HitSphere(player, player.transform.position + player.transform.forward * range, radius);
}
