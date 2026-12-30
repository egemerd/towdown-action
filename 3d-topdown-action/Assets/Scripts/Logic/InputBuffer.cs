using UnityEngine;

/// <summary>
/// Belirli bir input'un son ne zaman verildiğini takip eder.
/// Sistem input'u anında tüketemediğinde (attack recovery'de vs.) input kaybolmasın
/// diye kısa bir "hafıza" penceresi tutar.
///
/// Kullanım:
///   1. Buffer.RegisterInput() — oyuncu input verdiğinde çağır
///   2. Buffer.HasBufferedInput — sonra kontrol et
///   3. Buffer.ConsumeInput() — input'u işlediğinde tüket, tekrar tetiklenmesin
/// </summary>
[System.Serializable]
public class InputBuffer
{
    [Tooltip("Input'un buffer'da ne kadar süre kalacağı (saniye)")]
    [SerializeField] private float bufferDuration = 0.15f;

    private float bufferedUntil = -1f;

    /// <summary>
    /// Şu an buffer'da geçerli bir input var mı?
    /// Time.time buffer'ın expire süresinden küçükse evet.
    /// </summary>
    public bool HasBufferedInput => Time.time <= bufferedUntil;

    /// <summary>
    /// Kaç saniye önce input verildi. Debug/log için kullanışlı.
    /// </summary>
    public float TimeSinceInput => bufferedUntil - Time.time - bufferDuration + (Time.time);

    /// <summary>
    /// Yeni bir input'u buffer'a kaydet. Süre başlar.
    /// </summary>
    public void RegisterInput()
    {
        bufferedUntil = Time.time + bufferDuration;
    }

    /// <summary>
    /// Buffered input'u tüket. Aynı input tekrar tekrar tetiklenmesin diye.
    /// </summary>
    public void ConsumeInput()
    {
        bufferedUntil = -1f;
    }

    /// <summary>
    /// Buffer'ı temizle (ölüm, cutscene vs.)
    /// </summary>
    public void Clear()
    {
        bufferedUntil = -1f;
    }
}