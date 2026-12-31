using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Fazın boss'a verdiği bir saldırı.</summary>
[Serializable]
public class BossAttackChoice
{
    [EditButton] public BossAttackSO attack;
    [Tooltip("Diğer saldırılara göre ne sıklıkta seçileceği. 2, 1'in iki katı sık gelir. 0 = hiç gelmez.")]
    [Range(0f, 5f)] public float weight = 1f;

    public float Weight => attack != null ? weight : 0f;
}

/// <summary>Bir fazın karakteri ne kadar güçlendirdiği. 1 = kendi değeri.</summary>
[Serializable]
public class DifficultyScale
{
    [Range(0.1f, 3f)] public float health = 1f;
    [Range(0.1f, 3f)] public float damage = 1f;
    [Range(0.1f, 3f)] public float moveSpeed = 1f;
    [Tooltip("Nişan alma ve bekleme süresini kısaltır. Kilitlendikten sonraki kaçış payına dokunmaz.")]
    [Range(0.1f, 3f)] public float attackSpeed = 1f;

    public List<StatModifier> ToModifiers() => new List<StatModifier>
    {
        new StatModifier(StatType.MaxHealth, ModifierOp.Multiply, health),
        new StatModifier(StatType.AttackDamage, ModifierOp.Multiply, damage),
        new StatModifier(StatType.MoveSpeed, ModifierOp.Multiply, moveSpeed),
        new StatModifier(StatType.AttackSpeed, ModifierOp.Multiply, attackSpeed),
    };
}

/// <summary>Boss dövüşünün tek bir fazı. Fazlar Level asset'inin içinde durur, hepsi tek yerden ayarlanır.</summary>
[Serializable]
public class BossPhase
{
    [Tooltip("Sadece senin için, oyuncuya gösterilmez.")]
    public string name = "Yeni faz";
    [Tooltip("Boss'un canı bu yüzdeye inince sonraki faza geçilir. Son faz boss ölene kadar sürer.")]
    [Range(0, 99)] public int endsAtHealth = 0;

    [Header("Düşmanlar")]
    [EditButton] public List<WaveSO> waves = new List<WaveSO>();
    [Tooltip("Dalgalar bitince baştan başlar. Kapalıysa oyuncu boss'la baş başa kalır.")]
    public bool repeatWaves;
    [Tooltip("Aynı anda en fazla kaç saldırı sürebilir. Boss saldırırken bunlardan birini o kullanır.")]
    [Range(1, 10)] public int maxAttackers = 2;
    public DifficultyScale enemies = new DifficultyScale();

    [Header("Boss")]
    public List<BossAttackChoice> attacks = new List<BossAttackChoice>();
    [Tooltip("Faz başladıktan kaç saniye sonra ilk saldırısını yapar.")]
    [Min(0f)] public float firstAttackDelay = 2f;
    [Tooltip("İki saldırı arasındaki dinlenme (saniye, en az ve en çok).")]
    public Vector2 rest = new Vector2(2.5f, 3.5f);
    [Range(0.1f, 3f)] public float bossDamage = 1f;
    [Tooltip("Nişan alma ve dinlenme süresini kısaltır. Kaçış payına dokunmaz.")]
    [Range(0.1f, 3f)] public float bossAttackSpeed = 1f;

    public List<StatModifier> BossModifiers() => new List<StatModifier>
    {
        new StatModifier(StatType.AttackDamage, ModifierOp.Multiply, bossDamage),
        new StatModifier(StatType.AttackSpeed, ModifierOp.Multiply, bossAttackSpeed),
    };
}

/// <summary>İki faz arasındaki geçiş: boss dokunulmaz olur, yere çakılıp herkesi duvarlara savurur.</summary>
[Serializable]
public class PhaseTransition
{
    [Tooltip("Boss'un havada kaldığı süre (saniye). Kimse saldırmaz.")]
    [Min(0.1f)] public float riseDuration = 1.1f;
    [Tooltip("Çakıldıktan sonra yeni faza kadar nefes payı (saniye).")]
    [Min(0f)] public float rest = 1f;
    [Tooltip("Geçişte player'ın kazandığı can.")]
    [Min(0f)] public float playerHeal = 20f;

    [Header("Düşmanları savurma")]
    [Min(0f)] public float pushForce = 5f;
    public EnemyKnockbackConfigSO pushConfig;

    [Header("Efekt")]
    public FlipbookVfxSO burst;
    [Min(0.1f)] public float burstRadius = 7f;
    public CameraShakeProfileSO shake;
}
