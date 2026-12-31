using UnityEngine;

public readonly struct WallHitContext
{
    public readonly Vector3 hitPoint;
    public readonly Vector3 hitNormal; // duvardan arenaya doğru
    public readonly Vector3 incomingVelocity;
    public readonly GameObject hitter;
    /// <summary>Çarpılan duvar. Çarpılan yüzeyde Wall yoksa null.</summary>
    public readonly Wall wall;
    /// <summary>Aynı savrulmada bundan önce kaç duvara çarptı. 0 = ilk duvar.</summary>
    public readonly int wallsHitBefore;

    public float Speed => incomingVelocity.magnitude;

    public WallHitContext(Vector3 hitPoint, Vector3 hitNormal,
                          Vector3 incomingVelocity, GameObject hitter,
                          Wall wall = null, int wallsHitBefore = 0)
    {
        this.hitPoint = hitPoint;
        this.hitNormal = hitNormal;
        this.incomingVelocity = incomingVelocity;
        this.hitter = hitter;
        this.wall = wall;
        this.wallsHitBefore = wallsHitBefore;
    }
}
