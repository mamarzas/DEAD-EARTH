using UnityEngine;
using DeadEarth.Input;

[RequireComponent(typeof(CharacterController))]
public sealed class ThirdPersonExplorer : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 4.2f;
    [SerializeField, Min(1f)] private float sprintMultiplier = 1.25f;
    [SerializeField, Range(0.1f, 0.8f)] private float minimumStickSpeed = 0.24f;
    [SerializeField, Min(0.1f)] private float acceleration = 18f;
    [SerializeField, Min(0.1f)] private float deceleration = 24f;
    [SerializeField, Min(0f)] private float turnSpeed = 12f;
    [SerializeField, Min(0.1f)] private float gravity = 20f;
    [SerializeField, Min(0f)] private float jumpHeight = 1.15f;
    [SerializeField, Min(0f)] private float jumpBufferSeconds = 0.15f;
    [SerializeField, Min(0f)] private float coyoteTimeSeconds = 0.12f;

    [Header("Stealth movement")]
    [SerializeField, Min(0.1f)] private float footstepInterval = 0.48f;
    [SerializeField, Min(0f)] private float walkingNoiseRadius = 7f;
    [SerializeField, Min(0f)] private float sprintNoiseRadius = 15f;
    [SerializeField] private Transform cameraTransform;

    private CharacterController controller;
    private float verticalSpeed;
    private float jumpBufferRemaining;
    private float coyoteTimeRemaining;
    private float footstepTimer;
    private Vector3 planarVelocity;
    private Vector3 desiredVelocity;
    private bool aiming;
    private bool sprinting;
    private bool crouch;

    public Vector2 MoveInput { get; private set; }
    public float GroundSpeed => new Vector3(planarVelocity.x, 0f, planarVelocity.z).magnitude;
    public float Stride => crouch ? 0.64f : GroundSpeed > 4.6f ? 1.46f : GroundSpeed > 2.35f ? 1.09f : 0.78f;
    public event System.Action Stepped;
    public event System.Action Jumped;
    public event System.Action Landed;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!cameraTransform && Camera.main) cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        MobileInputService mobile = MobileInputService.Instance;
        MoveInput = mobile ? mobile.Move : ReadLegacyInput();
        sprinting = mobile ? mobile.SprintHeld : ReadLegacySprint();
        aiming = mobile ? mobile.AimHeld : ReadLegacyAim();
        crouch = mobile && mobile.Crouch;

        Vector3 forward = cameraTransform ? cameraTransform.forward : transform.forward;
        Vector3 right = cameraTransform ? cameraTransform.right : transform.right;
        forward.y = 0f;
        right.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = transform.forward;
        if (right.sqrMagnitude < 0.001f) right = transform.right;
        forward.Normalize();
        right.Normalize();

        Vector3 inputDirection = Vector3.ClampMagnitude(
            forward * MoveInput.y + right * MoveInput.x, 1f);

        // A small stick tilt walks slowly; full travel reaches the configured top speed.
        float stickAmount = Mathf.Clamp01(MoveInput.magnitude);
        float analogScale = stickAmount <= 0.1f
            ? 0f
            : Mathf.Lerp(minimumStickSpeed, 1f, Mathf.InverseLerp(0.1f, 1f, stickAmount));
        float stanceScale = crouch ? 0.48f : 1f;
        float sprintScale = sprinting && !crouch ? sprintMultiplier : 1f;
        desiredVelocity = inputDirection.sqrMagnitude > 0.001f
            ? inputDirection.normalized * moveSpeed * analogScale * stanceScale * sprintScale
            : Vector3.zero;

        float rate = desiredVelocity.sqrMagnitude > 0.001f ? acceleration : deceleration;
        planarVelocity = Vector3.MoveTowards(planarVelocity, desiredVelocity, rate * Time.deltaTime);

        if (aiming || inputDirection.sqrMagnitude > 0.001f)
        {
            Quaternion wanted = Quaternion.LookRotation(aiming ? forward : inputDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, wanted,
                1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
        }

        bool jumpPressed = mobile ? mobile.ConsumeJump() : ReadLegacyJump();
        jumpBufferRemaining = jumpPressed
            ? jumpBufferSeconds
            : Mathf.Max(0f, jumpBufferRemaining - Time.deltaTime);
        coyoteTimeRemaining = controller.isGrounded
            ? coyoteTimeSeconds
            : Mathf.Max(0f, coyoteTimeRemaining - Time.deltaTime);

        if (jumpBufferRemaining > 0f && coyoteTimeRemaining > 0f)
        {
            verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
            jumpBufferRemaining = 0f;
            coyoteTimeRemaining = 0f;
            Jumped?.Invoke();
        }
        else if (controller.isGrounded && verticalSpeed < 0f)
        {
            verticalSpeed = -2f;
        }
        else
        {
            verticalSpeed -= gravity * Time.deltaTime;
        }

        controller.Move((planarVelocity + Vector3.up * verticalSpeed) * Time.deltaTime);
        if (!controller.isGrounded && verticalSpeed <= 0f) { /* airborne; landing is emitted on the transition below */ }
        if (controller.isGrounded && verticalSpeed <= 0f && !grounded) Landed?.Invoke();

        if (controller.isGrounded && inputDirection.sqrMagnitude > 0.05f)
        {
            footstepTimer += Time.deltaTime;
            if (footstepTimer >= footstepInterval * (sprinting && !crouch ? 0.65f : 1f))
            {
                footstepTimer = 0f;
                Stepped?.Invoke();
                CombatNoiseBus.Emit(transform.position,
                    crouch ? 2f : sprinting ? sprintNoiseRadius : walkingNoiseRadius, gameObject);
            }
        }
        else
        {
            footstepTimer = 0f;
        }
    }

    private Vector2 ReadLegacyInput()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return Vector2.ClampMagnitude(new Vector2(
            Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
#else
        return Vector2.zero;
#endif
    }

    private bool ReadLegacySprint()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return Input.GetKey(KeyCode.LeftShift);
#else
        return false;
#endif
    }

    private bool ReadLegacyAim()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return Input.GetMouseButton(1);
#else
        return false;
#endif
    }

    private bool ReadLegacyJump()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return Input.GetKeyDown(KeyCode.Space);
#else
        return false;
#endif
    }

    public void SetCamera(Transform value) => cameraTransform = value;

    public void ResetMotion()
    {
        planarVelocity = Vector3.zero;
        desiredVelocity = Vector3.zero;
        verticalSpeed = -2f;
        jumpBufferRemaining = 0f;
        coyoteTimeRemaining = 0f;
        footstepTimer = 0f;
        MoveInput = Vector2.zero;
    }
}