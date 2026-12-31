using System;
using UnityEngine;

public enum StrikeAnchor
{
    Boss = 0,
    Player = 1,
}

/// <summary>
/// Boss saldırısının tek vuruşu: nereye, hangi şekille, ne zaman. Bir saldırı bunların listesidir.
/// Vuruş önce player'ı izleyen bir işaret çıkarır, işaret kilitlenir, sonra tam o alana iner.
/// </summary>
[Serializable]
public class BossStrike
{
    [Tooltip("Sadece senin için, listede okunsun diye.")]
    public string name = "Vuruş";
    [Tooltip("Saldırı başladıktan kaç saniye sonra işareti çıkar. Vuruşları üst üste bindirmek için.")]
    [Min(0f)] public float startTime;

    [Header("Alan")]
    public AttackArea area = AttackArea.Circle(3f);
    [Tooltip("Alan nereden çıkar.")]
    public StrikeAnchor anchor;
    [Tooltip("Bu yerden rastgele sapma (unit).")]
    [Min(0f)] public float scatter;

    [Header("Kopyalar")]
    [Min(1)] public int count = 1;
    [Tooltip("Kopyalar arası süre (saniye). 0 = hepsi aynı anda.")]
    [Min(0f)] public float interval;
    [Tooltip("Şerit ve koni kopyalarının yayıldığı açı. 360 = etrafa eşit dağılır.")]
    [Range(0f, 360f)] public float spread = 360f;

    [Header("Nişan")]
    [Tooltip("Player yönüne eklenen açı (derece).")]
    [Range(-180f, 180f)] public float angle;
    [Tooltip("Yeniden nişan almaz, önceki vuruşun kilitlendiği yönü kullanır. angle ile birlikte önceki vuruşun boşluklarını kapatır.")]
    public bool keepAim;
    [Tooltip("İşaretin player'ı izlediği süre (saniye). Boss'un saldırı hızı bunu kısaltır.")]
    [Min(0f)] public float aimDuration = 0.8f;
    [Tooltip("İşaret donduktan vuruşa kadar geçen süre (saniye): oyuncunun kaçış payı. Saldırı hızı bunu kısaltmaz.")]
    [Min(0f)] public float lockDuration = 0.4f;

    [Header("Vuruş")]
    [Min(0f)] public float damage = 15f;
    [Tooltip("Doluysa alan hasar vermez; her kopya kendi yönüne bu mermiyi atar. Mermi hasarı kendi prefab'ındadır.")]
    public EnemyProjectile projectile;

    /// <summary>Kopyanın nişan yönünden kaç derece saptığı.</summary>
    public float AngleOf(int copy)
    {
        if (count <= 1) return angle;
        if (spread >= 360f) return angle + 360f * copy / count;
        return angle + Mathf.Lerp(-spread * 0.5f, spread * 0.5f, copy / (count - 1f));
    }
}
