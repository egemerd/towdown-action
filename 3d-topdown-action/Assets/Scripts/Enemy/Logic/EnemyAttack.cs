using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Düşman saldırılarının ortak iskeleti. Her saldırı aynı adımlardan geçer, böylece oyuncu bir düşmanda
/// öğrendiğini hepsinde kullanır:
///   Nişan:      yerdeki işaret vuracağı alanı gösterir ve player'ı izler.
///   Kilit:      işaret çakar ve donar, düşman o yöne mahkûmdur. Kaçış anı.
///   Vuruş:      hasar tam olarak işaretli alana iner.
///   Toparlanma: düşman kısa süre savunmasız kalır.
/// Savrulma, stun veya ölüm saldırıyı keserse işaret de kaybolur.
///
/// Yeni bir düşman saldırısı için bundan türet; menzili, alanı ve vuruşu yazmak yeterlidir.
/// </summary>
[RequireComponent(typeof(CharacterStats), typeof(CharacterStateController))]
public abstract class EnemyAttack : MonoBehaviour
{
    private EnemyLook look; // opsiyonel
    private Coroutine routine;
    private float readyTime;

    protected CharacterStats Stats { get; private set; }
    protected CharacterStateController State { get; private set; }
    protected Telegraph Telegraph { get; private set; }

    /// <summary>Nişan alıyor veya kilitlendi, henüz vurmadı.</summary>
    public bool IsPreparing { get; private set; }

    public event Action<float> OnPrepareStarted; // parametre: vuruşa kadar geçecek süre
    public event Action OnPrepareCancelled;

    protected abstract AttackTiming Timing { get; }
    protected abstract bool InRange(float distanceToPlayer);

    /// <summary>Vuracağı alan. Nişan boyunca her kare sorulur, kilitlenince donar.</summary>
    protected abstract AttackArea GetArea(Vector3 direction, float distanceToAim);

    protected abstract IEnumerator Strike(AttackArea area, Vector3 direction);

    protected virtual Vector3 GetAimPoint(PlayerCore player) => player.transform.position;
    protected virtual void HandlePrepareStarted(Vector3 direction, float duration) { }
    protected virtual void HandleLocked(Vector3 direction, float duration) { }
    protected virtual void HandleInterrupted() { }

    protected virtual void Awake()
    {
        Stats = GetComponent<CharacterStats>();
        State = GetComponent<CharacterStateController>();
        look = GetComponent<EnemyLook>();
    }

    protected virtual void OnEnable() => State.OnStateChanged += HandleStateChanged;

    protected virtual void OnDisable()
    {
        State.OnStateChanged -= HandleStateChanged;
        if (routine == null) return;

        Interrupt();
        State.Exit(CharacterState.Attacking);
    }

    private void Update()
    {
        if (routine != null || Time.time < readyTime || !State.CanAct) return;

        PlayerCore player = PlayerCore.Current;
        if (player == null || !player.Health.IsAlive) return;
        if (!InRange(Flat(player.transform.position - transform.position).magnitude)) return;
        if (!AttackTickets.TryTake(this)) return;

        State.TryEnter(CharacterState.Attacking);
        routine = StartCoroutine(AttackRoutine(player));
    }

    private IEnumerator AttackRoutine(PlayerCore player)
    {
        AttackTiming timing = Timing;
        float speed = Mathf.Max(0.1f, Stats.Evaluate(StatType.AttackSpeed, 1f));
        float aimDuration = timing.aimDuration / speed;
        float duration = aimDuration + timing.lockDuration;

        Vector3 toAim = Flat(GetAimPoint(player) - transform.position);
        Vector3 direction = toAim.sqrMagnitude > 0.0001f ? toAim.normalized : Flat(transform.forward).normalized;
        AttackArea area = GetArea(direction, toAim.magnitude);

        IsPreparing = true;
        Telegraph = GroundTelegraphs.Show(timing.telegraph, area, transform.position, direction);
        HandlePrepareStarted(direction, duration);
        OnPrepareStarted?.Invoke(duration);

        float elapsed = 0f;
        do
        {
            if (elapsed < aimDuration)
            {
                toAim = Flat(GetAimPoint(player) - transform.position);
                direction = Turn(direction, toAim, timing.turnSpeed);
                area = GetArea(direction, toAim.magnitude);
            }
            else if (!Telegraph.IsLocked)
            {
                Telegraph.Lock();
                HandleLocked(direction, timing.lockDuration);
            }

            if (look != null) look.Hold(direction);
            Telegraph.Place(area, transform.position, direction);
            Telegraph.Progress = elapsed / duration;

            yield return null;
            elapsed += Time.deltaTime;
        }
        while (elapsed < duration);

        IsPreparing = false;
        Telegraph.Progress = 1f;

        // Elle ilerletiyoruz: saldırı kesilirse iç coroutine de onunla birlikte dursun
        IEnumerator strike = Strike(area, direction);
        while (strike.MoveNext()) yield return strike.Current;

        Telegraph.Strike();
        AttackTickets.Return(this);
        if (timing.recovery > 0f) yield return new WaitForSeconds(timing.recovery);

        routine = null;
        readyTime = Time.time + timing.cooldown / speed;
        if (look != null) look.Release();
        State.Exit(CharacterState.Attacking);
    }

    /// <summary>Bulunduğu yerden verilen alana vurur.</summary>
    protected bool TryHit(in AttackArea area, Vector3 direction, float damage) =>
        AttackHit.Try(area, transform.position, direction, transform.position, Stats.Evaluate(StatType.AttackDamage, damage));

    /// <summary>Player böyle koşmaya devam ederse, verilen hızdaki vuruş ona ulaştığında olacağı yer.</summary>
    /// <param name="lead">Tahminin ne kadarına güveneceği. 0 = şu anki yeri, 1 = tam tahmin.</param>
    protected Vector3 Predict(PlayerCore player, float strikeSpeed, float lead)
    {
        Vector3 position = player.transform.position;
        Vector3 velocity = player.Movement.CurrentVelocity;

        // Vuruş yoldayken player da ilerler ve mesafe değişir; sonuç birkaç turda oturur
        float arrival = Timing.lockDuration;
        for (int i = 0; i < 6; i++)
            arrival = Timing.lockDuration + Flat(position + velocity * arrival - transform.position).magnitude / strikeSpeed;

        return position + velocity * (arrival * lead);
    }

    protected static Vector3 Flat(Vector3 vector)
    {
        vector.y = 0f;
        return vector;
    }

    private static Vector3 Turn(Vector3 from, Vector3 to, float degreesPerSecond)
    {
        if (to.sqrMagnitude < 0.0001f) return from;
        if (degreesPerSecond <= 0f) return to.normalized;
        return Vector3.RotateTowards(from, to.normalized, degreesPerSecond * Mathf.Deg2Rad * Time.deltaTime, 0f);
    }

    // Savrulma, stun veya ölüm eylemi elinden aldı
    private void HandleStateChanged(CharacterState previous, CharacterState next)
    {
        if (previous == CharacterState.Attacking && next != CharacterState.Free && routine != null) Interrupt();
    }

    private void Interrupt()
    {
        StopCoroutine(routine);
        routine = null;
        readyTime = Time.time + Timing.cooldown;

        AttackTickets.Return(this);
        Telegraph.Cancel();
        if (look != null) look.Release();

        bool wasPreparing = IsPreparing;
        IsPreparing = false;
        HandleInterrupted();
        if (wasPreparing) OnPrepareCancelled?.Invoke();
    }
}
