using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Yükseltilmiş duvarın şekli: aynı parçanın duvar boyunca dizilmesi. Parçalar çarpma noktasından iki yana
/// dalga gibi çıkar, düşman çarptığında yakındakiler esner. Duvarın kendi scale'i uzun ve ince olduğundan
/// onun altına konmaz, yanında ayrı bir objede durur.
/// </summary>
public class WallPieces : MonoBehaviour
{
    private const float EndMargin = 0.45f;      // köşe direklerine girmesin
    private const float GrowDuration = 0.28f;
    private const float WaveSpeed = 26f;        // unit/saniye
    private const float ShrinkDuration = 0.15f;
    private const float PunchReach = 2.2f;
    private const float PunchAmount = 0.7f;
    private const float PunchDuration = 0.35f;

    private readonly List<Transform> pieces = new List<Transform>();

    public static WallPieces Grow(Transform wall, WallUpgradeSO upgrade, Vector3 point)
    {
        var root = new GameObject($"{upgrade.name} Pieces").AddComponent<WallPieces>();
        root.transform.SetParent(wall.parent, true);

        // Parçaların yüzü arenaya baksın: arenanın ortası, duvardan bakınca hangi taraftaysa
        Vector3 inward = wall.forward;
        Vector3 toCenter = ArenaCenter(wall) - wall.position;
        if (Vector3.Dot(inward, toCenter) < 0f) inward = -inward;
        root.transform.SetPositionAndRotation(wall.position, Quaternion.LookRotation(inward, Vector3.up));

        root.Build(upgrade, wall.lossyScale.x, point);
        return root;
    }

    /// <summary>Çarpma noktasına yakın parçalar esneyip geri döner.</summary>
    public void Punch(Vector3 point)
    {
        foreach (Transform piece in pieces)
        {
            float near = 1f - Vector3.Distance(piece.position, point) / PunchReach;
            if (near <= 0f) continue;

            piece.DOKill(complete: true);
            piece.DOPunchScale(Vector3.one * (PunchAmount * near), PunchDuration, 6, 0.6f);
        }
    }

    /// <summary>Parçalar içeri çekilir ve silinir.</summary>
    public void Shrink()
    {
        foreach (Transform piece in pieces)
        {
            piece.DOKill();
            piece.DOScale(0f, ShrinkDuration).SetEase(Ease.InBack);
        }

        Destroy(gameObject, ShrinkDuration + 0.05f);
    }

    private void OnDestroy()
    {
        foreach (Transform piece in pieces)
            if (piece != null) piece.DOKill();
    }

    private void Build(WallUpgradeSO upgrade, float length, Vector3 point)
    {
        if (upgrade.piece == null) return;

        float usable = length - EndMargin * 2f;
        int count = Mathf.Max(1, Mathf.FloorToInt(usable / upgrade.pieceSpacing));
        float first = -(count - 1) * 0.5f * upgrade.pieceSpacing;

        for (int i = 0; i < count; i++)
        {
            Transform piece = Instantiate(upgrade.piece, transform).transform;
            piece.localPosition = new Vector3(first + i * upgrade.pieceSpacing, 0f, 0f);
            Vector3 scale = piece.localScale;
            piece.localScale = Vector3.zero;
            piece.DOScale(scale, GrowDuration).SetEase(Ease.OutBack).SetDelay(Vector3.Distance(piece.position, point) / WaveSpeed);
            pieces.Add(piece);
        }
    }

    private static Vector3 ArenaCenter(Transform wall)
    {
        Arena arena = FindFirstObjectByType<Arena>();
        return arena != null ? arena.transform.position : wall.position + wall.forward;
    }
}
