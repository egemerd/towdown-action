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
}