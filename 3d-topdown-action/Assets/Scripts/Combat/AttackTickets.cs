using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Aynı anda kaç düşmanın saldırabileceğini sınırlar. Kalabalıkta işaretler üst üste binip okunmaz hale
/// gelmesin diye saldıracak düşman buradan bilet alır, vuruşu bitince geri verir. Biletsiz kalan bekler.
/// Sınırı bölümün o anki fazı belirler (BossPhase.maxAttackers).
/// </summary>
public static class AttackTickets
{
    // İki düşman aynı karede başlarsa vuruşlar da aynı ana denk gelir ve ikisinden birden kaçılamaz
    private const float MinGap = 0.25f;

    private static readonly HashSet<object> holders = new HashSet<object>();
    private static float nextTime;

    public static int Limit { get; set; } = int.MaxValue;
    public static int InUse => holders.Count;

    public static bool TryTake(object owner)
    {
        if (holders.Count >= Limit || Time.time < nextTime) return false;

        nextTime = Time.time + MinGap;
        return holders.Add(owner);
    }

    /// <summary>
    /// Sınıra bakmadan alır. Boss böyle saldırır: vuruşu sürerken bir düşmanın yerini doldurur, üstüne düşman
    /// saldırısı binmez.
    /// </summary>
    public static void Take(object owner)
    {
        nextTime = Time.time + MinGap;
        holders.Add(owner);
    }

    public static void Return(object owner) => holders.Remove(owner);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        holders.Clear();
        Limit = int.MaxValue;
        nextTime = 0f;
    }
}
