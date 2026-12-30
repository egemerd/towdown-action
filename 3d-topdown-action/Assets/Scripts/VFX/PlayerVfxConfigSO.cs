using UnityEngine;

/// <summary>Player'ın efekt seti. Boş bırakılan alan oynatılmaz.</summary>
[CreateAssetMenu(fileName = "PlayerVfxConfig", menuName = "VFX/Player VFX Config", order = 1)]
public class PlayerVfxConfigSO : ScriptableObject
{
    [Header("— Saldırı —")]
    public FlipbookVfxSO slash;
    [Tooltip("Chain'in son vuruşunda slash yerine oynar.")]
    public FlipbookVfxSO finisherSlash;

    [Header("— Hareket —")]
    public FlipbookVfxSO dash;
    public FlipbookVfxSO dashEnd;
    public FlipbookVfxSO runPuff;
    [Tooltip("Koşarken kaç unit'te bir toz çıkar.")]
    [Min(0.2f)] public float runPuffSpacing = 1.6f;

    [Header("— Hasar —")]
    public FlipbookVfxSO hurt;
    public FlipbookVfxSO death;
}
