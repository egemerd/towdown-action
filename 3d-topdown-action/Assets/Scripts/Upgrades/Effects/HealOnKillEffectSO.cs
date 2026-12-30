using UnityEngine;

/// <summary>Enemy öldürünce can kazandırır.</summary>
[CreateAssetMenu(fileName = "HealOnKill", menuName = "Roguelite/Effects/Heal On Kill")]
public class HealOnKillEffectSO : UpgradeEffectSO
{
    [Tooltip("Stack başına kazanılan can.")]
    public float healPerStack = 5f;

    public override UpgradeEffect CreateRuntime() => new Runtime(this);

    private class Runtime : UpgradeEffect
    {
        private readonly HealOnKillEffectSO data;
        public Runtime(HealOnKillEffectSO data) => this.data = data;

        protected override void OnEquip() => Player.Combat.OnKill += HandleKill;
        protected override void OnUnequip() => Player.Combat.OnKill -= HandleKill;

        private void HandleKill(IDamageable target, HitInfo info) =>
            Player.Health.Heal(data.healPerStack * Stacks);
    }
}
