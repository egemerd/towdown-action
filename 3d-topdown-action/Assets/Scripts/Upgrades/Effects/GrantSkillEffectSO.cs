using UnityEngine;

/// <summary>Boş bir skill slotuna yeni skill verir. Böylece skill'ler de upgrade havuzundan çıkar.</summary>
[CreateAssetMenu(fileName = "GrantSkill", menuName = "Roguelite/Effects/Grant Skill")]
public class GrantSkillEffectSO : UpgradeEffectSO
{
    public SkillSO skill;

    public override UpgradeEffect CreateRuntime() => new Runtime(this);

    private class Runtime : UpgradeEffect
    {
        private readonly GrantSkillEffectSO data;
        public Runtime(GrantSkillEffectSO data) => this.data = data;

        protected override void OnEquip()
        {
            if (!Player.Skills.Equip(data.skill))
                Debug.LogWarning($"[{data.name}] Boş skill slotu yok.");
        }

        protected override void OnUnequip() => Player.Skills.Unequip(data.skill);
    }
}
