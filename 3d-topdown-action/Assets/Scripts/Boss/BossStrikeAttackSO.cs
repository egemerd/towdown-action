using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zaman çizelgesine dizilmiş vuruşlardan oluşan saldırı. Yeni saldırı = yeni asset: daire, halka, şerit, koni
/// ve mermi vuruşlarını istediğin sırayla ve üst üste binerek diz, kod gerekmez.
/// </summary>
[CreateAssetMenu(fileName = "BossAttack", menuName = "Boss/Strike Attack", order = 1)]
public class BossStrikeAttackSO : BossAttackSO
{
    // Birbirine bu kadar yakın inen vuruşlar gövdenin tek hareketidir
    private const float SameBeat = 0.1f;

    [Tooltip("Boss'un hazırlık hareketi. Oyuncu hangi saldırının geldiğini gövdeden de okuyabilsin diye.")]
    public BossWindup windup;
    public List<BossStrike> strikes = new List<BossStrike>();

    [Header("İniş")]
    [Tooltip("Daire ve halka vuruşlarının indiği yerde oynar, boyu alana göre ayarlanır.")]
    public FlipbookVfxSO landVfx;
    public CameraShakeProfileSO landShake;

    public override IEnumerator Run(BossAttacks boss)
    {
        float speed = boss.Speed;
        foreach (BossStrike strike in strikes)
            for (int copy = 0; copy < strike.count; copy++)
                boss.StartCoroutine(StrikeRoutine(boss, strike, copy, speed));

        // Gövde vuruşların temposunda kalkıp iner
        float now = 0f;
        foreach (float beat in Beats(speed))
        {
            boss.WindUp(windup, beat - now);
            yield return new WaitForSeconds(beat - now);

            boss.Land(windup);
            if (landShake != null && CameraShaker.Current != null) CameraShaker.Current.Shake(landShake, 1f);
            now = beat;
        }
    }

    private IEnumerator StrikeRoutine(BossAttacks boss, BossStrike strike, int copy, float speed)
    {
        yield return new WaitForSeconds(StartOf(strike, copy, speed));

        Vector2 offset = Random.insideUnitCircle * strike.scatter;
        Quaternion turn = Quaternion.Euler(0f, strike.AngleOf(copy), 0f);
        float aimDuration = strike.aimDuration / speed;
        float duration = aimDuration + strike.lockDuration;

        Vector3 origin = Origin(boss, strike, offset);
        Vector3 aim = strike.keepAim ? boss.AimDirection : boss.DirectionToPlayer(boss.transform.position);
        AttackArea area = AreaOf(strike, origin, turn * aim);
        Telegraph telegraph = boss.Show(area, origin, turn * aim);

        float elapsed = 0f;
        do
        {
            if (elapsed < aimDuration)
            {
                origin = Origin(boss, strike, offset);
                if (!strike.keepAim) aim = boss.DirectionToPlayer(boss.transform.position);
                area = AreaOf(strike, origin, turn * aim);
            }
            else if (!telegraph.IsLocked)
            {
                telegraph.Lock();
                boss.AimDirection = aim;
            }

            telegraph.Place(area, origin, turn * aim);
            telegraph.Progress = elapsed / duration;
            yield return null;
            elapsed += Time.deltaTime;
        }
        while (elapsed < duration);

        telegraph.Strike();
        if (strike.projectile != null)
        {
            Instantiate(strike.projectile, origin, Quaternion.identity).Launch(turn * aim, boss.Stats);
            yield break;
        }

        AttackHit.Try(area, origin, turn * aim, boss.transform.position,
            boss.Stats.Evaluate(StatType.AttackDamage, strike.damage));

        bool round = area.shape == AttackShape.Circle || area.shape == AttackShape.Ring;
        if (round && landVfx != null) VfxPlayer.Play(landVfx, origin, scale: area.size * 2f / landVfx.size);
    }

    private static Vector3 Origin(BossAttacks boss, BossStrike strike, Vector2 offset)
    {
        Vector3 center = boss.transform.position;
        PlayerCore player = PlayerCore.Current;
        if (strike.anchor == StrikeAnchor.Player && player != null)
            center = new Vector3(player.transform.position.x, center.y, player.transform.position.z);
        return center + new Vector3(offset.x, 0f, offset.y);
    }

    // Mermi çizgisi, merminin önüne çıkan duvarda biter
    private static AttackArea AreaOf(BossStrike strike, Vector3 origin, Vector3 direction)
    {
        AttackArea area = strike.area;
        if (strike.projectile != null) area.size = strike.projectile.ClearDistance(origin, direction, area.size);
        return area;
    }

    private static float StartOf(BossStrike strike, int copy, float speed) =>
        (strike.startTime + copy * strike.interval) / speed;

    /// <summary>Vuruşların indiği anlar, sırayla.</summary>
    private List<float> Beats(float speed)
    {
        var beats = new List<float>();
        foreach (BossStrike strike in strikes)
            for (int copy = 0; copy < strike.count; copy++)
                beats.Add(StartOf(strike, copy, speed) + strike.aimDuration / speed + strike.lockDuration);

        beats.Sort();
        for (int i = beats.Count - 1; i > 0; i--)
            if (beats[i] - beats[i - 1] < SameBeat) beats.RemoveAt(i);
        return beats;
    }
}
