using UnityEngine;

/// <summary>
/// VFX test sahnesinde tek bir efekt durağı. Efektin ayarları oyunun da kullandığı FlipbookVfxSO asset'inde;
/// burada yapılan değişiklik oyuna da yansır. Buradaki alanlar yalnızca oyundaki çağrıyı taklit eder.
/// </summary>
public class VfxTestItem : MonoBehaviour
{
    public FlipbookVfxSO vfx;
    [Tooltip("Ekranda görünen açıklama: oyunda ne zaman oynuyor.")]
    public string note;

    [Header("Oyundaki çağrı")]
    [Tooltip("Oyunda verilen boyut çarpanı (ör. skill yarıçapı).")]
    [Min(0.01f)] public float scale = 1f;
    [Tooltip("0'dan büyükse asset'teki sürenin yerine geçer (ör. dash hazırlık süresi).")]
    [Min(0f)] public float duration = 0f;
    [Tooltip("Efektin çıkacağı nokta. Boşsa bu nesnenin konumu. Yönü mavi ok (forward) belirler.")]
    public Transform origin;
    [Tooltip("Her oynatışta sırayla aynalansın (art arda savuruşlar gibi).")]
    public bool alternateMirror;
    [Tooltip("Efekt oynarken gizlenecek gövde (ölüm efektleri).")]
    public GameObject hideWhilePlaying;

    private VfxPlayer.Handle handle;
    private bool mirror;

    public Transform Origin => origin != null ? origin : transform;
    public bool IsPlaying => handle.IsPlaying;

    /// <param name="slowdown">1 = normal hız, 4 = dört kat yavaş.</param>
    public void Play(float slowdown)
    {
        if (vfx == null) return;

        handle.Stop();
        float seconds = (duration > 0f ? duration : vfx.duration) * slowdown;
        handle = VfxPlayer.Play(vfx, Origin.position, Origin.forward, scale: scale, duration: seconds,
                                mirror: alternateMirror ? mirror : (bool?)null);
        mirror = !mirror;
    }

    public void Stop() => handle.Stop();

    private void LateUpdate()
    {
        if (hideWhilePlaying != null) hideWhilePlaying.SetActive(!IsPlaying);
    }
}
