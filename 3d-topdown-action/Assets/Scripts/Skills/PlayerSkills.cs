using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Player'ın skill slotları: input, cooldown ve cast akışı. Skill'in ne yaptığı SkillSO'dadır.
/// </summary>
[RequireComponent(typeof(PlayerCore), typeof(CharacterStats), typeof(CharacterStateController))]
public class PlayerSkills : MonoBehaviour
{
    [Serializable]
    private class Slot
    {
        [Tooltip("Player.inputactions içindeki action adı.")]
        public string inputAction;
        [Tooltip("Run'a bu skill ile başlanır. Boş bırakılabilir.")]
        public SkillSO skill;
        public InputBuffer buffer = new InputBuffer();

        [NonSerialized] public InputAction action;
        [NonSerialized] public float readyTime;
    }

    [SerializeField] private List<Slot> slots = new List<Slot>
    {
        new Slot { inputAction = "Skill1" },
        new Slot { inputAction = "Skill2" },
    };

    private PlayerCore player;
    private CharacterStats stats;
    private CharacterStateController state;
    private Coroutine castRoutine;

    public event Action<int, SkillSO> OnSkillChanged;   // (slot, skill veya null)
    public event Action<int, SkillSO> OnSkillUsed;

    public int SlotCount => slots.Count;
    public SkillSO GetSkill(int slot) => slots[slot].skill;
    public float GetCooldownRemaining(int slot) => Mathf.Max(0f, slots[slot].readyTime - Time.time);

    private void Awake()
    {
        player = GetComponent<PlayerCore>();
        stats = GetComponent<CharacterStats>();
        state = GetComponent<CharacterStateController>();

        PlayerInput playerInput = GetComponent<PlayerInput>();
        foreach (Slot slot in slots)
        {
            slot.action = playerInput != null ? playerInput.actions.FindAction(slot.inputAction) : null;
            if (slot.action == null)
                Debug.LogWarning($"[PlayerSkills] '{slot.inputAction}' input action'ı bulunamadı.", this);
        }
    }

    private void OnEnable() => state.OnStateChanged += HandleStateChanged;

    private void OnDisable()
    {
        state.OnStateChanged -= HandleStateChanged;
        if (castRoutine != null)
        {
            AbortCast();
            state.Exit(CharacterState.UsingSkill);
        }
    }

    private void Update()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            Slot slot = slots[i];
            if (slot.action != null && slot.action.triggered) slot.buffer.RegisterInput();
            if (slot.buffer.HasBufferedInput && TryUse(i)) slot.buffer.ConsumeInput();
        }
    }

    public bool TryUse(int index)
    {
        Slot slot = slots[index];
        if (slot.skill == null || Time.time < slot.readyTime) return false;
        if (!state.TryEnter(CharacterState.UsingSkill)) return false;

        castRoutine = StartCoroutine(CastRoutine(index, slot.skill));
        return true;
    }

    /// <summary>İlk boş slota yerleştirir. Boş slot yoksa false döner.</summary>
    public bool Equip(SkillSO skill)
    {
        int empty = slots.FindIndex(s => s.skill == null);
        if (skill == null || empty < 0) return false;

        Equip(skill, empty);
        return true;
    }

    /// <summary>Belirli bir slota yerleştirir, varsa eskisinin yerine geçer.</summary>
    public void Equip(SkillSO skill, int slot)
    {
        slots[slot].skill = skill;
        slots[slot].readyTime = 0f;
        OnSkillChanged?.Invoke(slot, skill);
    }

    public void Unequip(SkillSO skill)
    {
        int slot = skill != null ? slots.FindIndex(s => s.skill == skill) : -1;
        if (slot >= 0) Equip(null, slot);
    }

    private IEnumerator CastRoutine(int index, SkillSO skill)
    {
        state.IsInterruptible = true;

        Vector3 aim = player.Aim != null ? player.Aim.GetAimDirection(transform.position) : Vector3.zero;
        if (aim.sqrMagnitude < 0.01f) aim = transform.forward;
        player.Facing.SnapToDirection(aim);
        player.Facing.SetOverrideDirection(aim);

        yield return new WaitForSeconds(skill.castTime);

        // Cooldown etki çıkınca başlar: cast'i dash ile kesen oyuncu skill'i kaybetmez
        slots[index].readyTime = Time.time + skill.cooldown * stats.Evaluate(StatType.SkillCooldown, 1f);
        skill.Activate(player);
        OnSkillUsed?.Invoke(index, skill);

        yield return new WaitForSeconds(skill.recoveryTime);

        castRoutine = null;
        player.Facing.ClearOverride();
        state.Exit(CharacterState.UsingSkill);
    }

    private void HandleStateChanged(CharacterState previous, CharacterState next)
    {
        if (previous == CharacterState.UsingSkill && next != CharacterState.Free) AbortCast();
    }

    private void AbortCast()
    {
        if (castRoutine != null)
        {
            StopCoroutine(castRoutine);
            castRoutine = null;
        }
        player.Facing.ClearOverride();
    }
}
