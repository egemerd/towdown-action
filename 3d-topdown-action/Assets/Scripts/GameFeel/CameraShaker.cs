using System.Collections;
using UnityEngine;

/// <summary>
/// Kameraya spring-based shake uygular. Position offset, tilt (Z rotation)
/// ve zoom (FOV veya orthographic size) parametrelerini smooth şekilde animate eder.
///
/// Direction parametresi ile shake'in yönü kontrol edilebilir (sağ/sol).
/// </summary>
public class CameraShaker : MonoBehaviour
{
    [Header("Target Camera")]
    [SerializeField] private Camera targetCamera;
    [Tooltip("Shake uygulanacak transform. Boşsa targetCamera'nın transform'u kullanılır.")]
    [SerializeField] private Transform shakeTransform;

    /// <summary>Sahnedeki kamera. Duvar patlaması ve boss vuruşu gibi, kameraya referansı olmayanlar için.</summary>
    public static CameraShaker Current { get; private set; }

    // Cached original values
    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;
    private float originalFOV;
    private float originalOrthoSize;
    private bool isOrthographic;

    // Runtime — spring state
    private Vector3 currentPositionOffset;
    private Vector3 positionVelocity;
    private float currentTiltAngle;
    private float tiltVelocity;
    private float currentZoomOffset;
    private float zoomVelocity;

    // Active shake
    private Coroutine activeShakeRoutine;
    private CameraShakeProfileSO activeProfile;
    private float directionMultiplier = 1f;
    private float shakeIntensity = 1f;

    private void OnEnable() => Current = this;

    private void OnDisable()
    {
        if (Current == this) Current = null;
    }

    private void Awake()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (shakeTransform == null && targetCamera != null) shakeTransform = targetCamera.transform;

        if (shakeTransform != null)
        {
            originalLocalPosition = shakeTransform.localPosition;
            originalLocalRotation = shakeTransform.localRotation;
        }

        if (targetCamera != null)
        {
            isOrthographic = targetCamera.orthographic;
            originalFOV = targetCamera.fieldOfView;
            originalOrthoSize = targetCamera.orthographicSize;
        }
    }

    private void LateUpdate()
    {
        if (activeProfile == null)
        {
            // No active shake — return to rest
            ApplyRestState();
            return;
        }

        // Spring physics — her frame update. Unscaled: hitstop zamanı durdururken shake donmasın.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        UpdateSpring(ref currentPositionOffset, ref positionVelocity, Vector3.zero,
                     activeProfile.springStiffness, activeProfile.springDamping, dt);
        UpdateSpring(ref currentTiltAngle, ref tiltVelocity, 0f,
                     activeProfile.springStiffness, activeProfile.springDamping, dt);
        UpdateSpring(ref currentZoomOffset, ref zoomVelocity, 0f,
                     activeProfile.springStiffness, activeProfile.springDamping, dt);

        // Apply to camera
        ApplyShake();
    }

    /// <summary>
    /// Shake tetikle. Direction multiplier +1 (sağ), -1 (sol), 0 (nötr).
    /// Intensity 0-1 arası, profile değerlerinin çarpanı.
    /// </summary>
    public void Shake(CameraShakeProfileSO profile, float directionMultiplier = 1f, float intensity = 1f)
    {
        if (profile == null) return;

        activeProfile = profile;
        this.directionMultiplier = directionMultiplier;
        this.shakeIntensity = intensity;

        // Spring'e "kick" ver — initial impulse
        Vector3 kickDirection = new Vector3(directionMultiplier, Random.Range(-0.3f, 0.3f), 0f).normalized;
        positionVelocity += kickDirection * profile.positionMagnitude * intensity * 20f;
        tiltVelocity += profile.tiltAngle * directionMultiplier * intensity * 20f;
        zoomVelocity -= profile.zoomAmount * intensity * 20f; // negative = zoom IN

        if (activeShakeRoutine != null) StopCoroutine(activeShakeRoutine);
        activeShakeRoutine = StartCoroutine(ShakeLifecycle(profile.duration));
    }

    private IEnumerator ShakeLifecycle(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        activeProfile = null;
        activeShakeRoutine = null;
    }

    /// <summary>
    /// Damped spring — mevcut değer target'a spring physics ile döner.
    /// Bu yöntem oscillation ve smooth settle sağlar.
    /// </summary>
    private void UpdateSpring(ref float current, ref float velocity, float target,
                              float stiffness, float damping, float dt)
    {
        float displacement = current - target;
        float springForce = -stiffness * displacement;
        float dampingForce = -damping * velocity;
        float acceleration = springForce + dampingForce;

        velocity += acceleration * dt;
        current += velocity * dt;
    }

    private void UpdateSpring(ref Vector3 current, ref Vector3 velocity, Vector3 target,
                              float stiffness, float damping, float dt)
    {
        Vector3 displacement = current - target;
        Vector3 springForce = -stiffness * displacement;
        Vector3 dampingForce = -damping * velocity;
        Vector3 acceleration = springForce + dampingForce;

        velocity += acceleration * dt;
        current += velocity * dt;
    }

    private void ApplyShake()
    {
        // Position
        shakeTransform.localPosition = originalLocalPosition + currentPositionOffset;

        // Tilt (Z rotation)
        shakeTransform.localRotation = originalLocalRotation * Quaternion.Euler(0f, 0f, currentTiltAngle);

        // Zoom
        if (isOrthographic)
            targetCamera.orthographicSize = originalOrthoSize + currentZoomOffset;
        else
            targetCamera.fieldOfView = originalFOV + currentZoomOffset;
    }

    private void ApplyRestState()
    {
        // Biten shake'in artık hızı bir sonrakine eklenmesin
        positionVelocity = Vector3.zero;
        tiltVelocity = 0f;
        zoomVelocity = 0f;

        // Rest state'e smoothly dön — spring hala kalanı absorb ediyorsa devam et
        if (currentPositionOffset.sqrMagnitude > 0.0001f ||
            Mathf.Abs(currentTiltAngle) > 0.01f ||
            Mathf.Abs(currentZoomOffset) > 0.01f)
        {
            // Küçük değerlerde bile spring'i decay ettir
            currentPositionOffset = Vector3.Lerp(currentPositionOffset, Vector3.zero, 10f * Time.unscaledDeltaTime);
            currentTiltAngle = Mathf.Lerp(currentTiltAngle, 0f, 10f * Time.unscaledDeltaTime);
            currentZoomOffset = Mathf.Lerp(currentZoomOffset, 0f, 10f * Time.unscaledDeltaTime);
            ApplyShake();
        }
    }

    /// <summary>
    /// Aktif shake'i durdur, kamerayı reset et.
    /// </summary>
    public void StopShake()
    {
        if (activeShakeRoutine != null) StopCoroutine(activeShakeRoutine);
        activeProfile = null;
        currentPositionOffset = Vector3.zero;
        positionVelocity = Vector3.zero;
        currentTiltAngle = 0f;
        tiltVelocity = 0f;
        currentZoomOffset = 0f;
        zoomVelocity = 0f;

        if (shakeTransform != null)
        {
            shakeTransform.localPosition = originalLocalPosition;
            shakeTransform.localRotation = originalLocalRotation;
        }
    }
}