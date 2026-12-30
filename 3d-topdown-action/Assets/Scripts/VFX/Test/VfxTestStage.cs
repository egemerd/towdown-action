using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// VFX test sahnesi. Alt nesnelerdeki VfxTestItem'ları hiyerarşi sırasıyla oynatır.
/// Space: hepsini sırayla. Oklar: tek tek gez. Play modunda hiyerarşiden bir efekt seçilirse ona gider ve döngüye alır.
/// </summary>
public class VfxTestStage : MonoBehaviour
{
    [SerializeField] private Camera cam;
    [Tooltip("Sıralı oynatmada iki efekt arasındaki bekleme (saniye).")]
    [SerializeField, Min(0f)] private float pause = 0.45f;
    [Tooltip("Ağır çekimde sürenin çarpanı.")]
    [SerializeField, Min(1f)] private float slowdown = 5f;
    [SerializeField, Range(0.2f, 2f)] private float zoom = 0.45f;

    [Header("Ekran yazıları")]
    [SerializeField] private Text title;
    [SerializeField] private Text info;

    private VfxTestItem[] items;
    private Vector3 cameraOffset;
    private int index;
    private float waited;
    private bool sequence;
    private bool loop;
    private bool slow;
#if UNITY_EDITOR
    private GameObject lastSelected;
#endif

    private void Start()
    {
        items = GetComponentsInChildren<VfxTestItem>();
        if (cam == null || items.Length == 0)
        {
            Debug.LogWarning("[VfxTestStage] Kamera atanmamış ya da altında VfxTestItem yok.", this);
            enabled = false;
            return;
        }

        cameraOffset = cam.transform.position - items[0].transform.position;
        waited = pause; // ilk Space beklemeden başlasın
    }

    private void Update()
    {
        ReadKeys();
        FollowSelection();

        if (items[index].IsPlaying)
        {
            waited = 0f;
        }
        else if (sequence || loop)
        {
            waited += Time.unscaledDeltaTime;
            if (waited >= pause) Advance();
        }
    }

    private void LateUpdate()
    {
        cam.transform.position = items[index].transform.position + cameraOffset * zoom;
        UpdateLabels();
    }

    private void ReadKeys()
    {
        Keyboard keys = Keyboard.current;
        if (keys == null) return;

        if (keys.spaceKey.wasPressedThisFrame)
        {
            loop = false;
            sequence = true;
            Show(0);
        }
        else if (keys.rightArrowKey.wasPressedThisFrame) Step(1);
        else if (keys.leftArrowKey.wasPressedThisFrame) Step(-1);
        else if (keys.rKey.wasPressedThisFrame) Step(0);

        if (keys.lKey.wasPressedThisFrame)
        {
            sequence = false;
            loop = !loop;
        }
        if (keys.sKey.wasPressedThisFrame) slow = !slow;

        float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
        if (wheel != 0f) zoom = Mathf.Clamp(zoom - Mathf.Sign(wheel) * 0.05f, 0.2f, 2f);
    }

    private void Step(int direction)
    {
        sequence = false;
        Show((index + direction + items.Length) % items.Length);
    }

    private void Advance()
    {
        if (!sequence) Show(index); // döngü
        else if (index < items.Length - 1) Show(index + 1);
        else sequence = false;
    }

    private void Show(int next)
    {
        items[index].Stop();
        index = next;
        waited = 0f;
        items[index].Play(slow ? slowdown : 1f);
    }

    /// <summary>Hiyerarşiden seçilen efekte gider ve döngüye alır: ayar yaparken sonucu sürekli görmek için.</summary>
    private void FollowSelection()
    {
#if UNITY_EDITOR
        GameObject selected = UnityEditor.Selection.activeGameObject;
        if (selected == lastSelected) return;
        lastSelected = selected;

        VfxTestItem item = selected != null ? selected.GetComponentInParent<VfxTestItem>() : null;
        int found = item != null ? System.Array.IndexOf(items, item) : -1;
        if (found < 0) return;

        sequence = false;
        loop = true;
        Show(found);
#endif
    }

    private void UpdateLabels()
    {
        VfxTestItem item = items[index];
        string mode = (sequence ? "   |   sırayla" : loop ? "   |   döngü" : "") + (slow ? "   |   ağır çekim" : "");
        if (title != null) title.text = item.name;
        if (info != null) info.text = $"{index + 1} / {items.Length}   {item.note}{mode}";
    }
}
