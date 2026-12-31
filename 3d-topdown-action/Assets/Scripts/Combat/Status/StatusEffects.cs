using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Karakterin üstündeki durum etkilerini çalıştırır ve simgelerini gösterir. İlk etki geldiğinde karaktere
/// kendiliğinden takılır, prefab'a eklemek gerekmez.
/// </summary>
[DisallowMultipleComponent]
public class StatusEffects : MonoBehaviour
{
    private class Active
    {
        public StatusEffectSO effect;
        public int stacks;
        public float timer; // sonraki tike veya bitişe kalan süre
        public CombatEvents instigator;
        public SpriteRenderer icon;
        public float pop; // yeni stack gelince simge bir an büyür
    }

    private const float IconHeight = 1.15f;
    private const float IconGap = 0.1f;
    private const int FullSizeStacks = 10;
    private const float PopDuration = 0.18f;

    private readonly List<Active> active = new List<Active>();
    private IDamageable body;
    private CharacterStats stats;
    private Camera cam;

    /// <summary>(etki, yeni stack sayısı). Bitince 0.</summary>
    public event Action<StatusEffectSO, int> OnChanged;

    public static StatusEffects On(GameObject target) =>
        target.TryGetComponent<StatusEffects>(out var effects) ? effects : target.AddComponent<StatusEffects>();

    private void Awake()
    {
        body = GetComponent<IDamageable>();
        stats = GetComponent<CharacterStats>();
    }

    private void OnDestroy()
    {
        foreach (Active a in active)
            if (a.icon != null) Destroy(a.icon.gameObject);
    }

    public int GetStacks(StatusEffectSO effect)
    {
        Active found = Find(effect);
        return found != null ? found.stacks : 0;
    }

    /// <param name="instigator">Etkinin verdiği hasar ve öldürmeler kime yazılacak.</param>
    public void Add(StatusEffectSO effect, int stacks, CombatEvents instigator)
    {
        if (effect == null || stacks <= 0 || !body.IsAlive) return;

        Active entry = Find(effect);
        if (entry == null)
        {
            entry = new Active { effect = effect, timer = effect.tickInterval };
            active.Add(entry);
            if (stats != null) stats.AddModifiers(entry, effect.modifiers);
        }

        entry.stacks = Mathf.Min(entry.stacks + stacks, effect.maxStacks);
        entry.instigator = instigator;
        entry.pop = 1f;
        if (!effect.TicksDown) entry.timer = effect.duration;
        OnChanged?.Invoke(effect, entry.stacks);
    }

    /// <summary>Etkiyi harcar: kaldırır ve kaç stack olduğunu döner.</summary>
    public int Take(StatusEffectSO effect)
    {
        Active entry = Find(effect);
        if (entry == null) return 0;

        int stacks = entry.stacks;
        Remove(entry);
        return stacks;
    }

    /// <summary>Üstündeki bütün etkileri başka bir karaktere de uygular, kendinden eksilmez.</summary>
    public void CopyTo(StatusEffects other)
    {
        foreach (Active a in active) other.Add(a.effect, a.stacks, a.instigator);
    }

    private Active Find(StatusEffectSO effect)
    {
        foreach (Active a in active)
            if (a.effect == effect) return a;
        return null;
    }

    private void Remove(Active entry)
    {
        active.Remove(entry);
        if (stats != null) stats.RemoveModifiersFrom(entry);
        if (entry.icon != null) Destroy(entry.icon.gameObject);
        OnChanged?.Invoke(entry.effect, 0);
    }

    private void Update()
    {
        // Tik öldürebilir veya etkiyi bitirebilir, sondan başa yürüyoruz
        for (int i = active.Count - 1; i >= 0 && i < active.Count; i--)
        {
            Active entry = active[i];
            entry.timer -= Time.deltaTime;
            if (entry.timer > 0f) continue;

            if (!entry.effect.TicksDown || !body.IsAlive)
            {
                Remove(entry);
                continue;
            }

            entry.timer += entry.effect.tickInterval;
            int stacks = entry.stacks--;
            if (entry.stacks <= 0) Remove(entry);
            else OnChanged?.Invoke(entry.effect, entry.stacks);

            body.TakeDamage(new HitInfo
            {
                damage = stacks * entry.effect.damagePerStack,
                sourcePosition = transform.position,
                hitPosition = transform.position,
                instigator = entry.instigator,
                isProc = true,
                isTick = true,
            });
        }
    }

    // LateUpdate: karakter ve kamera o kare için yerini almış olsun
    private void LateUpdate()
    {
        if (active.Count == 0) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        float total = -IconGap;
        foreach (Active a in active) total += IconSize(a) + IconGap;

        Transform view = cam.transform;
        Vector3 cursor = transform.position + Vector3.up * IconHeight - view.right * (total * 0.5f);
        foreach (Active a in active)
        {
            if (a.effect.icon == null) continue;
            if (a.icon == null) a.icon = CreateIcon(a.effect);

            float size = IconSize(a);
            a.pop = Mathf.MoveTowards(a.pop, 0f, Time.deltaTime / PopDuration);
            a.icon.enabled = body.IsAlive;
            a.icon.transform.SetPositionAndRotation(cursor + view.right * (size * 0.5f), view.rotation);
            a.icon.transform.localScale = Vector3.one * (size * (1f + 0.6f * a.pop * a.pop) / a.effect.icon.bounds.size.y);
            cursor += view.right * (size + IconGap);
        }
    }

    private static float IconSize(Active a) =>
        Mathf.Lerp(a.effect.iconSize.x, a.effect.iconSize.y, (a.stacks - 1f) / (FullSizeStacks - 1f));

    private static SpriteRenderer CreateIcon(StatusEffectSO effect)
    {
        var icon = new GameObject($"Status {effect.name}").AddComponent<SpriteRenderer>();
        icon.sprite = effect.icon;
        icon.color = effect.iconColor;
        icon.sortingOrder = 10;
        return icon;
    }
}
