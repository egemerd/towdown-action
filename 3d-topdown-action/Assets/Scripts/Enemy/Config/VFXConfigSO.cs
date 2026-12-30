using UnityEngine;

/// <summary>
/// Bir enemy türünün VFX preset'i. Hit, death, knockback trail gibi
/// farklı olaylar için ayrı particle prefab'ları tutar.
///
/// Aynı profile birden fazla enemy türü tarafından paylaşılabilir.
/// Örnek: 5 ateş enemy'si tümü FireVFXConfig.asset kullanır.
/// </summary>
[CreateAssetMenu(fileName = "VFXConfig", menuName = "Combat/VFX Config", order = 6)]
public class VFXConfigSO : ScriptableObject
{
    [Header("— Hit Effects —")]
    [Tooltip("Hit landığında spawn olacak particle prefab. Hit position'da instantiate edilir.")]
    public GameObject hitVFXPrefab;

    [Tooltip("Hit VFX'in ömrü (saniye). Bu süre sonunda destroy edilir.")]
    [Range(0.1f, 5f)]
    public float hitVFXLifetime = 1f;

    [Tooltip("Hit VFX'i hit direction'a döndürsün mü? Kıvılcım gibi yön-önemli VFX'ler için.")]
    public bool alignHitVFXToDirection = true;

    [Header("— Death Effects —")]
    [Tooltip("Enemy öldüğünde spawn olacak particle. Genelde daha büyük ve dramatic.")]
    public GameObject deathVFXPrefab;

    [Range(0.1f, 5f)]
    public float deathVFXLifetime = 2f;

    [Header("— Knockback Trail (opsiyonel) —")]
    [Tooltip("Knockback sırasında enemy'nin arkasında bırakılan iz. TrailRenderer içermeli.")]
    public GameObject knockbackTrailPrefab;

    [Header("— Idle Effect (opsiyonel) —")]
    [Tooltip("Enemy sürekli aktifken görünen ambient particle (örn: ateş enemy'nin alevi).")]
    public GameObject idleVFXPrefab;

    [Header("— Flipbook efektleri (boş bırakılan oynatılmaz) —")]
    public FlipbookVfxSO hit;
    [Tooltip("Ağır vuruş: finisher, counter veya crit.")]
    public FlipbookVfxSO heavyHit;
    [Tooltip("Ağır vuruşta zeminde açılan halka.")]
    public FlipbookVfxSO heavyHitGround;
    public FlipbookVfxSO death;
    public FlipbookVfxSO deathGround;
    public FlipbookVfxSO wallSlam;
    [Tooltip("Bu hızın altındaki duvar çarpmalarında efekt çıkmaz.")]
    [Min(0f)] public float wallSlamMinSpeed = 3f;

    [Tooltip("Savrulurken arkada bırakılan toz.")]
    public FlipbookVfxSO knockbackPuff;
    [Min(0.1f)] public float knockbackPuffSpacing = 0.9f;

    [Tooltip("Dash saldırısı hazırlığı. Süresi hazırlık süresine uyar.")]
    public FlipbookVfxSO dashCharge;
    public FlipbookVfxSO dashStart;
    [Tooltip("Mermi atarken namlu parlaması.")]
    public FlipbookVfxSO muzzle;
}