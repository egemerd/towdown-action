using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir karakterin üstünde bir süre kalan etki. İki türü de aynı veriyle kurulur:
///   Zamanla hasar (kanama): her tikte stack kadar hasar verir ve bir stack kaybeder. Stack'ler üst üste
///   binince toplam hasar katlanır: 3 stack = 3+2+1 = 6, 6 stack = 21.
///   Zayıflatma (kırılganlık): süresi boyunca stat değiştirir, tekrar gelirse süresi tazelenir.
/// </summary>
[CreateAssetMenu(fileName = "Status", menuName = "Combat/Status Effect", order = 8)]
public class StatusEffectSO : ScriptableObject
{
    public string displayName;
    [TextArea] public string description;
    [Min(1)] public int maxStacks = 20;

    [Header("Zamanla hasar")]
    [Tooltip("İki tik arası süre (saniye). 0 = zamanla hasar vermez.")]
    [Min(0f)] public float tickInterval = 0f;
    [Tooltip("Tikte stack başına hasar.")]
    [Min(0f)] public float damagePerStack = 1f;

    [Header("Zayıflatma")]
    [Tooltip("Kaç saniye süreceği. Zamanla hasar verenlerde kullanılmaz, onlar stack bitince biter.")]
    [Min(0f)] public float duration = 5f;
    [Tooltip("Etki sürerken geçerli stat değişiklikleri. Örnek: DamageTaken / Multiply / 1.5 = %50 fazla hasar alır.")]
    public List<StatModifier> modifiers = new List<StatModifier>();

    [Header("Görünüş")]
    [Tooltip("Karakterin üstünde görünen simge. Stack arttıkça büyür.")]
    public Sprite icon;
    public Color iconColor = Color.white;
    [Tooltip("Tek stack'teki ve en az 10 stack'teki boyu (unit).")]
    public Vector2 iconSize = new Vector2(0.35f, 0.75f);

    public bool TicksDown => tickInterval > 0f;
}
