using UnityEngine;

/// <summary>
/// Duvarın, kendisine çarpan karaktere ne yapacağı. Yeni bir duvar türü (dikenli, yapışkan, patlayan)
/// için bu sınıftan türet; enemy koduna dokunmak gerekmez.
/// </summary>
public abstract class WallAbilitySO : ScriptableObject
{
    public abstract void Apply(WallHitContext ctx);
}
