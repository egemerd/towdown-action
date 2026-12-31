using System.Collections;
using UnityEngine;

/// <summary>
/// Boss saldırılarının tabanı. Asset yalnızca veridir, state BossAttacks'ta durur. Çoğu saldırı için
/// BossStrikeAttackSO yeterlidir; bambaşka bir davranış gerekirse bundan türet.
/// </summary>
public abstract class BossAttackSO : ScriptableObject
{
    [Tooltip("Son vuruştan sonra boss'un yorgun kaldığı süre (saniye). Oyuncunun boss'a vurma fırsatı.")]
    [Min(0f)] public float recovery = 0.5f;

    /// <summary>Saldırı bitene kadar sürer.</summary>
    public abstract IEnumerator Run(BossAttacks boss);
}
