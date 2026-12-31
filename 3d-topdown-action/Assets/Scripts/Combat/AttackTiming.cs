using System;
using UnityEngine;

/// <summary>
/// Bir saldırının temposu. Hazırlık iki parçadır:
///   Nişan: işaret yerde belirir ve player'ı izler.
///   Kilit: işaret beyaz çakar ve donar. Oyuncunun kaçmak için süresi budur.
/// </summary>
[Serializable]
public class AttackTiming
{
    [Tooltip("İşaretin player'ı izlediği süre (saniye). Saldırı hızı statı bunu kısaltır.")]
    [Min(0f)] public float aimDuration = 0.6f;

    [Tooltip("Nişan donduktan vuruşa kadar geçen süre (saniye): oyuncunun kaçış payı. Saldırı hızı bunu KISALTMAZ, " +
             "böylece zorluk artsa da saldırıdan kaçılabilir. 0.25'in altı insan tepkisine sığmaz.")]
    [Min(0f)] public float lockDuration = 0.3f;

    [Tooltip("Nişan alırken dönme hızı (derece/saniye). Düşükse oyuncu etrafında koşarak nişandan kaçar. 0 = anında döner.")]
    [Min(0f)] public float turnSpeed = 360f;

    [Tooltip("Vuruştan sonra savunmasız beklediği süre (saniye). Oyuncunun cevap verme fırsatı.")]
    [Min(0f)] public float recovery = 0.2f;

    [Tooltip("Sonraki saldırıya kadar geçen süre (saniye). Saldırı hızı statı bunu kısaltır.")]
    [Min(0f)] public float cooldown = 1f;

    [Tooltip("Yerdeki işaretin görünüşü.")]
    public TelegraphStyleSO telegraph;
}
