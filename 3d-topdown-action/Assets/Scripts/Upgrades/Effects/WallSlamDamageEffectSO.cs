using UnityEngine;

/// <summary>Savurduğun enemy duvara çarpınca hasar alır. Her sekme ayrı sayılır.</summary>
[CreateAssetMenu(fileName = "WallSlamDamage", menuName = "Roguelite/Effects/Wall Slam Damage")]
public class WallSlamDamageEffectSO : UpgradeEffectSO
{
    [Tooltip("Stack başına çarpma hasarı.")]
    public float damagePerStack = 10f;
    [Tooltip("Bu hızın altındaki çarpmalar hasar vermez.")]
    public float minImpactSpeed = 5f;

    public override UpgradeEffect CreateRuntime() => new Runtime(this);

    private class Runtime : UpgradeEffect
    {
        private readonly WallSlamDamageEffectSO data;
        public Runtime(WallSlamDamageEffectSO data) => this.data = data;

        protected override void OnEquip() => Player.Combat.OnWallSlam += HandleWallSlam;
        protected override void OnUnequip() => Player.Combat.OnWallSlam -= HandleWallSlam;

        private void HandleWallSlam(WallSlamInfo slam)
        {
            if (slam.wallHit.incomingVelocity.magnitude < data.minImpactSpeed) return;

            // Knockback vermiyoruz, savrulmayı duvar yönetiyor
            slam.target.TakeDamage(new HitInfo
            {
                damage = data.damagePerStack * Stacks,
                sourcePosition = slam.wallHit.hitPoint,
                hitPosition = slam.wallHit.hitPoint,
                hitDirection = slam.wallHit.hitNormal,
                instigator = Player.Combat,
                isProc = true
            });
        }
    }
}
