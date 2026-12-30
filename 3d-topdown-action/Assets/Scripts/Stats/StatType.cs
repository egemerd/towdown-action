/// <summary>
/// Upgrade'lerin, item'ların ve zorluk ayarlarının değiştirebildiği tüm statlar.
/// Sayılar asset'lere kaydedilir: var olan bir değerin numarasını DEĞİŞTİRME, yeni statı
/// kendi grubunun sonuna ekle.
/// </summary>
public enum StatType
{
    // Genel (player + enemy)
    MaxHealth = 0,
    MoveSpeed = 1,
    /// <summary>Alınan hasar çarpanı. Taban 1. 0.8 = %20 daha az hasar.</summary>
    DamageTaken = 2,
    /// <summary>Alınan knockback çarpanı. Taban 1. 0.5 = ağır düşman.</summary>
    KnockbackTaken = 3,

    // Saldırı
    AttackDamage = 10,
    /// <summary>Saldırı hızı çarpanı. Taban 1. 1.2 = %20 daha hızlı.</summary>
    AttackSpeed = 11,
    /// <summary>Menzil + yarıçap çarpanı. Taban 1.</summary>
    AttackRange = 12,
    KnockbackForce = 13,
    /// <summary>0-1 arası. Flat 0.1 = +%10 şans.</summary>
    CritChance = 14,
    /// <summary>Crit hasar çarpanı. Flat 0.5 = +%50 crit hasarı.</summary>
    CritDamage = 15,

    // Dash
    DashDistance = 20,
    DashCooldown = 21,
    DashCharges = 22,
    DashInvulnerability = 23,

    // Skill
    SkillDamage = 30,
    /// <summary>Skill cooldown çarpanı. Taban 1. PercentAdd -0.2 = %20 kısa cooldown.</summary>
    SkillCooldown = 31,
}
