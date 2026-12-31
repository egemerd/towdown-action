using System;
using UnityEngine;

/// <summary>
/// Sıra önemlidir: sağdaki durum soldakini kesebilir (kurallar için CanEnter'a bak).
/// </summary>
public enum CharacterState
{
    Free = 0,

    // Karakterin kendi isteğiyle girdiği durumlar
    Attacking = 1,
    UsingSkill = 2,
    Dashing = 3,

    // Dışarıdan zorlanan durumlar
    Spawning = 4, // sahneye giriyor, henüz oyunda değil
    KnockedBack = 5,
    Stunned = 6,
    Dead = 7,
}

/// <summary>
/// Karakterin "şu an ne yapıyor" sorusunun tek cevabı. Player ve enemy ortak kullanır.
///
/// Sistemler birbirini tek tek kontrol etmek yerine buradan izin ister (TryEnter) ve bitince
/// bırakır (Exit). Durumu elinden alınan sistem OnStateChanged ile haber alıp kendini temizler.
/// </summary>
[DisallowMultipleComponent]
public class CharacterStateController : MonoBehaviour
{
    [Header("Debug (runtime)")]
    [SerializeField] private CharacterState current = CharacterState.Free;

    public CharacterState Current => current;
    public bool CanAct => current == CharacterState.Free;
    public bool IsDead => current == CharacterState.Dead;

    /// <summary>
    /// Aktif eylem daha öncelikli bir eylemle kesilebilir mi (cancel window). Eylemin sahibi
    /// yönetir, her durum değişiminde false'a döner.
    /// </summary>
    public bool IsInterruptible { get; set; }

    /// <summary>(önceki, yeni)</summary>
    public event Action<CharacterState, CharacterState> OnStateChanged;

    public bool CanEnter(CharacterState next)
    {
        if (current == CharacterState.Dead || next == CharacterState.Free) return false;

        // Stun ve ölüm gibi zorlanan durumlar izin beklemez, sadece daha güçlüsünü ezemez.
        if (IsForced(next)) return next >= current;

        if (current == CharacterState.Free) return true;
        return !IsForced(current) && IsInterruptible && next > current;
    }

    public bool TryEnter(CharacterState next)
    {
        if (!CanEnter(next)) return false;
        Change(next);
        return true;
    }

    /// <summary>Durumu bırakır. Durum bu arada başkasına geçtiyse hiçbir şey yapmaz.</summary>
    public void Exit(CharacterState state)
    {
        if (current != state || state == CharacterState.Dead) return;
        Change(CharacterState.Free);
    }

    private void Change(CharacterState next)
    {
        if (current == next) return;

        CharacterState previous = current;
        current = next;
        IsInterruptible = false;
        OnStateChanged?.Invoke(previous, next);
    }

    private static bool IsForced(CharacterState state) => state >= CharacterState.Spawning;
}
