using UnityEngine;

/// <summary>
/// Chain adımını oyuncunun kafasının üstünde Romen rakamıyla gösterir (I, II, III...).
/// Finisher'ın kendi rakamı yoktur, sayacı harcar: son rakam bir kez daha büyür ve kaybolur.
/// Yalnızca AttackChainTracker'ı dinler; saldırı sistemi bu component'i bilmez.
/// </summary>
[RequireComponent(typeof(AttackChainTracker))]
public class PlayerChainNumeral : MonoBehaviour
{
    [SerializeField] private Material material;

    [Header("Görünüm")]
    [SerializeField] private Color color = Color.white;
    [Tooltip("Rakamın dünya birimiyle yüksekliği.")]
    [SerializeField, Min(0.05f)] private float size = 0.585f;
    [Tooltip("Çizgi kalınlığı (yüksekliğe oranla).")]
    [SerializeField, Range(0.05f, 0.35f)] private float thickness = 0.19f;
    [Tooltip("Beyaz duvar ve düşmanların önünde de okunması için ince kenar. 0 = kenar yok.")]
    [SerializeField, Range(0f, 0.2f)] private float outline = 0.07f;
    [SerializeField] private Color outlineColor = Color.black;

    [Header("Yer")]
    [Tooltip("Oyuncunun merkezinden kafasının tepesine olan yükseklik.")]
    [SerializeField] private float headHeight = 0.8f;
    [Tooltip("Kafayla rakamın altı arasındaki boşluk (ekranda yukarı doğru).")]
    [SerializeField] private float gap = 0.25f;

    [Header("Hareket")]
    [Tooltip("Rakam bu kat büyük belirip normal boyuna iner.")]
    [SerializeField, Min(1f)] private float popScale = 1.7f;
    [SerializeField, Min(0f)] private float popDuration = 0.14f;
    [Tooltip("Finisher vurunca rakamın boyut çarpanı.")]
    [SerializeField, Min(0.1f)] private float finisherScale = 1.35f;
    [Tooltip("Finisher'daki büyümeden sonra rakamın kaybolmadan beklediği süre.")]
    [SerializeField, Min(0f)] private float finisherHold = 0.12f;
    [Tooltip("Chain bitince yassılıp kaybolma süresi.")]
    [SerializeField, Min(0f)] private float hideDuration = 0.1f;

    private AttackChainTracker chainTracker;
    private PlayerHealth health;
    private MeshRenderer numeral;
    private Mesh mesh;
    private Camera cam;

    private int number; // 0 = gizli
    private float stepScale;
    private bool spent;  // finisher sayacı harcadı
    private bool hiding;
    private float elapsed;

    private void Awake()
    {
        chainTracker = GetComponent<AttackChainTracker>();
        health = GetComponent<PlayerHealth>();
        if (material == null) Debug.LogWarning("[PlayerChainNumeral] Material atanmamış, chain rakamı görünmeyecek.", this);

        // Oyuncunun altına konmaz: dönüşünden ve ölçeğinden etkilenmesin
        mesh = new Mesh { name = "ChainNumeral" };
        var go = new GameObject("ChainNumeral");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        numeral = go.AddComponent<MeshRenderer>();
        numeral.sharedMaterial = material;
        numeral.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        numeral.receiveShadows = false;
        numeral.enabled = false;
    }

    private void OnEnable()
    {
        chainTracker.OnChainIndexChanged += Show;
        chainTracker.OnChainReset += Hide;
        if (health != null) health.OnDied += HideNow;
    }

    private void OnDisable()
    {
        chainTracker.OnChainIndexChanged -= Show;
        chainTracker.OnChainReset -= Hide;
        if (health != null) health.OnDied -= HideNow;
        HideNow();
    }

    private void OnDestroy()
    {
        if (numeral != null) Destroy(numeral.gameObject);
        Destroy(mesh);
    }

    private void Show(int chainIndex)
    {
        if (material == null) return;

        spent = chainTracker.IsFinisher;
        number = spent ? chainIndex - 1 : chainIndex;
        stepScale = spent ? finisherScale : 1f;
        hiding = false;
        elapsed = 0f;
        RebuildMesh();
        Place();
        numeral.enabled = true;
    }

    private void Hide()
    {
        if (number == 0 || hiding) return;
        hiding = true;
        elapsed = 0f;
    }

    private void HideNow()
    {
        number = 0;
        if (numeral != null) numeral.enabled = false;
    }

    // LateUpdate: oyuncu ve kamera o kare için yerini almış olsun
    private void LateUpdate()
    {
        if (number == 0) return;

        elapsed += Time.unscaledDeltaTime; // hitstop sırasında da oynasın
        if (spent && elapsed >= popDuration + finisherHold) Hide();

        if (hiding && elapsed >= hideDuration)
            HideNow();
        else
            Place();
    }

    private void Place()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Transform view = cam.transform;
        float scale = size * stepScale;
        numeral.transform.SetPositionAndRotation(
            transform.position + Vector3.up * headHeight + view.up * (gap + scale * 0.5f),
            view.rotation);

        if (hiding)
        {
            float k = hideDuration > 0f ? elapsed / hideDuration : 1f;
            numeral.transform.localScale = new Vector3(scale * (1f + k * 0.3f), scale * (1f - k), 1f);
        }
        else
        {
            float left = popDuration > 0f ? 1f - Mathf.Clamp01(elapsed / popDuration) : 0f;
            numeral.transform.localScale = Vector3.one * (scale * Mathf.Lerp(1f, popScale, left * left * left));
        }
    }

    private void RebuildMesh() =>
        RomanNumeralMesh.Build(mesh, number, thickness, outline, color, outlineColor);

#if UNITY_EDITOR
    // Play modunda Inspector'dan ayarlarken rakam hemen güncellensin
    private void OnValidate()
    {
        if (Application.isPlaying && mesh != null && number > 0) RebuildMesh();
    }
#endif
}
