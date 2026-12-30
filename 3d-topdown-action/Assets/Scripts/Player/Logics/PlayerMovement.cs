using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterStats), typeof(CharacterStateController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] private PlayerMoveConfigSO config;

    [Header("References")]
    [Tooltip("Tilt için döndürülecek visual child. Boş bırakırsan bu transform kullanılır.")]
    [SerializeField] private Transform visualRoot;

    // Cached components
    private InputAction moveAction;
    private CharacterController characterController;
    private PlayerAttack playerAttack;
    private PlayerFacing playerFacing;
    private CharacterStats stats;
    private CharacterStateController state;

    // Movement state
    private Vector2 moveInput;
    private Vector3 currentVelocity;   // XZ düzleminde smoothed velocity
    private float verticalVelocity;    // gravity için
    private float currentLean;         // derece cinsinden

    public Vector2 MoveInput => moveInput;
    public Vector3 CurrentVelocity => currentVelocity;
    public PlayerMoveConfigSO Config => config;

    private void Awake()
    {
        moveAction = GetComponent<PlayerInput>().actions["Movement"];
        characterController = GetComponent<CharacterController>();
        playerAttack = GetComponent<PlayerAttack>();
        playerFacing = GetComponent<PlayerFacing>();
        stats = GetComponent<CharacterStats>();
        state = GetComponent<CharacterStateController>();

        if (visualRoot == null) visualRoot = transform;
    }

    private void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>();

        // Dash karakteri kendi taşır
        if (state.Current == CharacterState.Dashing) return;

        UpdateHorizontalVelocity();
        ApplyGravityAndMove();
        UpdateFacingAndLean();
    }

    /// <summary>
    /// Velocity'yi hedef hıza smooth şekilde yaklaştırır.
    /// Asıl CharacterController.Move çağrısı ApplyGravityAndMove'da tek noktadan yapılır.
    /// </summary>
    private void UpdateHorizontalVelocity()
    {
        Vector3 target = new Vector3(moveInput.x, 0f, moveInput.y);
        if (target.sqrMagnitude > 1f) target.Normalize(); // diagonal clamp

        bool controllable = state.Current != CharacterState.Stunned && !state.IsDead;
        if (!controllable) target = Vector3.zero;
        target *= stats.Evaluate(StatType.MoveSpeed, config.moveSpeed);
        if (IsSlowedByAction) target *= config.attackMoveSpeedMultiplier;

        // Hızlanırken ve savuruş sırasında çabuk tepki ver, serbestken tuş bırakılınca kayarak dur
        float smoothTime = target.sqrMagnitude > 0.01f || IsSlowedByAction
            ? config.accelerationTime
            : config.decelerationTime;

        // SmoothDamp yerine exponential lerp — framerate'ten bağımsız
        float t = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.0001f, smoothTime));
        currentVelocity = Vector3.Lerp(currentVelocity, target, t);
    }

    private bool IsSlowedByAction =>
        state.Current == CharacterState.UsingSkill ||
        (playerAttack != null &&
         (playerAttack.CurrentState == AttackState.Windup || playerAttack.CurrentState == AttackState.Active));

    private void ApplyGravityAndMove()
    {
        // Gravity
        if (characterController.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f; // grounded'ken hafif negatif → yerde kalır
        else
            verticalVelocity += config.gravity * Time.deltaTime;

        Vector3 delta = (currentVelocity + Vector3.up * verticalVelocity) * Time.deltaTime;
        characterController.Move(delta);
    }

    /// <summary>Dash gibi hareketi geçici olarak devralan sistemler bitişte hızı buradan devreder.</summary>
    public void SetVelocity(Vector3 velocity)
    {
        currentVelocity = velocity;
        currentVelocity.y = 0f;
    }

    private void UpdateFacingAndLean()
    {
        Vector3 horiz = new Vector3(currentVelocity.x, 0f, currentVelocity.z);

        // Facing artık PlayerFacing'in işi — biz sadece hareket yönünü push ederiz
        if (playerFacing != null)
            playerFacing.SetMovementDirection(horiz);

        // Lean — bu hala Movement'ın işi çünkü visual efekt
        float speedRatio = horiz.magnitude / Mathf.Max(0.0001f, config.moveSpeed);
        float targetLean = Mathf.Clamp01(speedRatio) * config.maxLeanAngle;

        currentLean = Mathf.Lerp(currentLean, targetLean,
            1f - Mathf.Exp(-config.leanSmoothing * Time.deltaTime));

        visualRoot.localRotation = Quaternion.Euler(currentLean, 0f, 0f);
    }
}
