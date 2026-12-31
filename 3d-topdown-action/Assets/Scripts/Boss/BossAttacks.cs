using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public enum BossWindup
{
    /// <summary>Havaya kalkıp yere çakılır. Alan vuruşları.</summary>
    Jump = 0,
    /// <summary>Geriye yaslanıp öne savrulur. Şeritler.</summary>
    Lean = 1,
    /// <summary>Olduğu yerde titrer. Mermiler.</summary>
    Tremble = 2,
}

/// <summary>
/// Boss'un saldırılarını çalıştırır: fazın verdiği saldırılardan ağırlığına göre birini seçer, bitince dinlenir.
/// Saldırıların kendisi veridir (BossAttackSO), hangi fazda hangilerinin geleceği Level asset'indedir.
/// </summary>
[RequireComponent(typeof(CharacterStats))]
public class BossAttacks : MonoBehaviour
{
    [Tooltip("Hazırlıkta hareket eden görsel. Squash'ın kullandığı kök değil, onun altındaki model olmalı.")]
    [SerializeField] private Transform body;
    [SerializeField] private TelegraphStyleSO telegraphStyle;

    [Header("Gövde")]
    [SerializeField, Min(0f)] private float jumpHeight = 1.2f;
    [SerializeField, Range(0f, 45f)] private float leanAngle = 20f;
    [SerializeField, Min(0f)] private float trembleAmount = 0.12f;
    [Tooltip("Yere inince oynayan deformasyon.")]
    [SerializeField] private EnemySquashConfigSO landSquash;

    private const float LandDuration = 0.07f;
    private const float SettleDuration = 0.25f;

    private readonly List<Telegraph> telegraphs = new List<Telegraph>();
    private EnemySquash squash; // opsiyonel
    private Vector3 restPosition;
    private Quaternion restRotation;

    public CharacterStats Stats { get; private set; }

    /// <summary>Saldırı hızı çarpanı. Nişanı ve dinlenmeyi kısaltır, kaçış payına dokunmaz.</summary>
    public float Speed => Mathf.Max(0.1f, Stats.Evaluate(StatType.AttackSpeed, 1f));

    /// <summary>Son kilitlenen vuruşun yönü.</summary>
    public Vector3 AimDirection { get; set; } = Vector3.forward;

    private void Awake()
    {
        Stats = GetComponent<CharacterStats>();
        squash = GetComponent<EnemySquash>();
        restPosition = body.localPosition;
        restRotation = body.localRotation;
    }

    private void OnDisable() => Stop();

    /// <summary>Fazın saldırılarını başlatır, Stop çağrılana kadar sürer.</summary>
    public void Begin(BossPhase phase)
    {
        Stop();
        StartCoroutine(AttackLoop(phase));
    }

    /// <summary>Saldırıyı yarıda keser: işaretler söner, gövde yerine döner.</summary>
    public void Stop()
    {
        StopAllCoroutines();
        AttackTickets.Return(this);

        foreach (Telegraph telegraph in telegraphs) telegraph.Cancel();
        telegraphs.Clear();

        body.DOKill();
        body.localPosition = restPosition;
        body.localRotation = restRotation;
    }

    private IEnumerator AttackLoop(BossPhase phase)
    {
        yield return new WaitForSeconds(phase.firstAttackDelay);

        BossAttackSO last = null;
        while (true)
        {
            BossAttackSO attack = Pick(phase.attacks, last);
            if (attack == null) yield break;

            AttackTickets.Take(this);
            yield return attack.Run(this);
            AttackTickets.Return(this);
            telegraphs.Clear();
            last = attack;

            yield return new WaitForSeconds(attack.recovery + Random.Range(phase.rest.x, phase.rest.y) / Speed);
        }
    }

    /// <summary>Ağırlığa göre seçer. Seçenek varken aynı saldırıyı üst üste yapmaz.</summary>
    private static BossAttackSO Pick(List<BossAttackChoice> choices, BossAttackSO last)
    {
        float total = 0f;
        foreach (BossAttackChoice choice in choices)
            if (choice.attack != last) total += choice.Weight;
        if (total <= 0f) return choices.Exists(c => c.attack == last && c.Weight > 0f) ? last : null;

        float roll = Random.value * total;
        BossAttackSO picked = null;
        foreach (BossAttackChoice choice in choices)
        {
            if (choice.attack == last || choice.Weight <= 0f) continue;
            picked = choice.attack;
            roll -= choice.Weight;
            if (roll <= 0f) break;
        }

        return picked;
    }

    public Telegraph Show(in AttackArea area, Vector3 origin, Vector3 direction)
    {
        Telegraph telegraph = GroundTelegraphs.Show(telegraphStyle, area, origin, direction);
        telegraphs.Add(telegraph);
        return telegraph;
    }

    public Vector3 DirectionToPlayer(Vector3 from)
    {
        PlayerCore player = PlayerCore.Current;
        if (player == null) return AimDirection;

        Vector3 direction = player.transform.position - from;
        direction.y = 0f;
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : AimDirection;
    }

    /// <summary>Hazırlık hareketi, vuruşun ineceği ana kadar sürer.</summary>
    public void WindUp(BossWindup windup, float duration)
    {
        body.DOKill();
        switch (windup)
        {
            case BossWindup.Jump:
                body.DOLocalMoveY(restPosition.y + jumpHeight, duration).SetEase(Ease.OutCubic);
                break;
            case BossWindup.Lean:
                body.DOLocalRotateQuaternion(Tilt(-leanAngle), duration).SetEase(Ease.OutCubic);
                break;
            case BossWindup.Tremble:
                body.DOShakePosition(duration, new Vector3(trembleAmount, 0f, trembleAmount), 30, 90f, false, false);
                break;
        }
    }

    /// <summary>Vuruşun indiği an: gövde yerine çakılır.</summary>
    public void Land(BossWindup windup)
    {
        body.DOKill();
        if (windup == BossWindup.Lean)
        {
            body.localRotation = Tilt(leanAngle);
            body.DOLocalRotateQuaternion(restRotation, SettleDuration).SetEase(Ease.OutBack);
        }
        else
        {
            body.DOLocalMove(restPosition, LandDuration).SetEase(Ease.InQuad);
        }

        if (squash != null) squash.TriggerSquash(Vector3.forward, landSquash);
    }

    // Player'a doğru (artı) veya ondan uzağa (eksi) eğilme
    private Quaternion Tilt(float angle)
    {
        Vector3 axis = Vector3.Cross(Vector3.up, DirectionToPlayer(transform.position));
        Quaternion world = Quaternion.AngleAxis(angle, axis);
        Quaternion parent = body.parent.rotation;
        return Quaternion.Inverse(parent) * world * parent * restRotation;
    }
}
