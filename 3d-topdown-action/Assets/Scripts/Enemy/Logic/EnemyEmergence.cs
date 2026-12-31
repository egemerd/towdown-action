using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>
/// Düşmanı yerin altından çıkarır ve işi bitince kendini siler. Prefab'a eklenmez, WaveSpawner doğurduğu
/// düşmana takar; bu yüzden yeni düşman prefab'larında ayrıca bir ayar gerekmez.
///
/// Çıkış boyunca düşman Spawning durumundadır (hareket ve saldırı yok) ve collider'ları kapalıdır (vurulamaz).
/// </summary>
[RequireComponent(typeof(CharacterStateController))]
public class EnemyEmergence : MonoBehaviour
{
    private CharacterStateController state;
    private GroundHoles.Hole hole;

    /// <param name="ground">Düşmanın altındaki zemin noktası.</param>
    public static void Begin(EnemyCore enemy, EnemyEmergenceSO config, Vector3 ground) =>
        enemy.gameObject.AddComponent<EnemyEmergence>().Play(config, ground);

    private void Awake()
    {
        state = GetComponent<CharacterStateController>();
        state.OnStateChanged += HandleStateChanged;
    }

    private void OnDestroy()
    {
        state.OnStateChanged -= HandleStateChanged;
        hole?.Close();
    }

    private void Play(EnemyEmergenceSO config, Vector3 ground)
    {
        state.TryEnter(CharacterState.Spawning);
        StartCoroutine(EmergeRoutine(config, ground));
    }

    private IEnumerator EmergeRoutine(EnemyEmergenceSO config, Vector3 ground)
    {
        Vector3 stand = transform.position;
        Renderer[] renderers = GetComponentsInChildren<Renderer>().Where(IsBody).ToArray();
        Bounds body = BoundsOf(renderers);
        float feet = body.min.y - stand.y;
        float head = body.max.y - stand.y;
        float bottom = ground.y - config.riseFrom - head;
        float top = stand.y + config.hopHeight;

        Collider[] colliders = GetComponentsInChildren<Collider>().Where(c => c.enabled).ToArray();
        SetEnabled(colliders, false);
        foreach (Renderer r in renderers) r.enabled = false; // beklerken başka bir delikten görünmesin
        SetHeight(stand, bottom);

        float radius = new Vector2(body.extents.x, body.extents.z).magnitude + config.holePadding;
        hole = GroundHoles.Open(config.hole, ground, radius);

        yield return new WaitForSeconds(config.riseDelay);

        foreach (Renderer r in renderers) r.enabled = true;

        // Yükseliş: hızlı fırlar, tepede yavaşlar. Ayakları zemini geçince altındaki delik kapanmaya başlar.
        for (float t = 0f; t < 1f;)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / config.riseDuration);
            float height = Mathf.Lerp(bottom, top, 1f - (1f - t) * (1f - t));
            SetHeight(stand, height);
            if (height + feet >= ground.y) hole.Close();
            yield return null;
        }

        // İniş: yer çekimi gibi hızlanarak
        for (float t = 0f; t < 1f && config.fallDuration > 0f;)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / config.fallDuration);
            SetHeight(stand, Mathf.Lerp(top, stand.y, t * t));
            yield return null;
        }

        SetHeight(stand, stand.y);
        SetEnabled(colliders, true);
        state.Exit(CharacterState.Spawning);

        if (config.landSquash != null && TryGetComponent<EnemySquash>(out var squash))
            squash.TriggerSquash(transform.forward, config.landSquash);

        Destroy(this);
    }

    // Çıkarken öldürüldüyse (boss öldü, level bitti) olduğu yerde kalır, OnDestroy deliği kapatır
    private void HandleStateChanged(CharacterState previous, CharacterState next)
    {
        if (next != CharacterState.Dead) return;

        StopAllCoroutines();
        hole?.Close();
    }

    private void SetHeight(Vector3 stand, float height) =>
        transform.position = new Vector3(stand.x, height, stand.z);

    private static void SetEnabled(Collider[] colliders, bool value)
    {
        foreach (Collider c in colliders)
            if (c != null) c.enabled = value;
    }

    // Trail ve particle'lar gövde sayılmaz
    private static bool IsBody(Renderer r) => r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer);

    private Bounds BoundsOf(Renderer[] renderers)
    {
        var body = new Bounds(transform.position, Vector3.zero);
        foreach (Renderer r in renderers) body.Encapsulate(r.bounds);
        return body;
    }
}
