using UnityEngine;
using DeadEarth.Input;
using DeadEarth.Characters;
using DeadEarth.Audio;

[RequireComponent(typeof(CharacterController))]
public sealed class ThirdPersonExplorer : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 4.2f;
    [SerializeField, Min(1f)] private float sprintMultiplier = 1.25f;
    [SerializeField, Range(0.1f, 0.8f)] private float minimumStickSpeed = 0.24f;
    [SerializeField, Min(0.1f)] private float acceleration = 18f;
    [SerializeField, Min(0.1f)] private float deceleration = 24f;
    [SerializeField, Min(0.1f)] private float airAcceleration = 7f;
    [SerializeField, Min(0.1f)] private float airDeceleration = 2.5f;
    [SerializeField, Min(0f)] private float turnSpeed = 12f;
    [SerializeField, Min(0.1f)] private float gravity = 20f;
    [SerializeField, Min(0f)] private float jumpHeight = 1.15f;
    [SerializeField, Min(0f)] private float jumpBufferSeconds = 0.15f;
    [SerializeField, Min(0f)] private float coyoteTimeSeconds = 0.12f;
    [SerializeField, Range(1f, 4f)] private float jumpReleaseGravityMultiplier = 2.15f;
    [SerializeField, Min(1f)] private float maximumFallSpeed = 26f;

    [Header("Stealth movement")]
    [SerializeField, Min(0.1f)] private float footstepInterval = 0.48f;
    [SerializeField, Min(0f)] private float walkingNoiseRadius = 7f;
    [SerializeField, Min(0f)] private float sprintNoiseRadius = 15f;
    [SerializeField] private Transform cameraTransform;

    private CharacterController controller;
    private ActorEmbodiment embodiment;
    private float verticalSpeed;
    private float jumpBufferRemaining;
    private float coyoteTimeRemaining;
    private float footstepTimer;
    private float locomotionPhase;
    private float measuredGroundSpeed;
    private Vector3 planarVelocity;
    private Vector3 desiredVelocity;
    private bool aiming;
    private bool sprinting;
    private bool crouch;

    public Vector2 MoveInput { get; private set; }
    public float GroundSpeed => new Vector3(planarVelocity.x, 0f, planarVelocity.z).magnitude;
    public bool IsAiming => aiming;
    public bool IsSprinting => sprinting;
    public bool IsCrouching => crouch;
    public bool IsGrounded => controller && controller.isGrounded;
    public float LocomotionPhase => locomotionPhase;
    public float MeasuredGroundSpeed => measuredGroundSpeed;
    public Vector3 PlanarVelocity => planarVelocity;
    public float FootstepNoiseRadius => crouch ? 2f : sprinting ? sprintNoiseRadius : walkingNoiseRadius;
    public float Stride
    {
        get
        {
            float baseStride = crouch ? 0.64f :
                sprinting && MeasuredGroundSpeed > 2.35f ? 1.46f :
                MeasuredGroundSpeed > 2.35f ? 1.09f : 0.78f;
            ActorPhysiologySnapshot physiology = embodiment ? embodiment.Physiology : default;
            return baseStride * (embodiment
                ? NaisFootstepDynamics.EffectiveStrideScale(physiology) : 1f);
        }
    }
    public event System.Action Stepped;
    public event System.Action Jumped;
    public event System.Action Landed;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        embodiment = GetComponent<ActorEmbodiment>();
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
        ActorPhysiologySnapshot bodyState = embodiment
            ? embodiment.Physiology : default;
        float legInjury = Mathf.Max(bodyState.LeftLegInjury, bodyState.RightLegInjury);
        float mobilityScale = Mathf.Clamp(1f - bodyState.MuscleFatigue * 0.14f -
            legInjury * 0.34f - bodyState.CarriedLoad * 0.18f, 0.52f, 1f);
        desiredVelocity = inputDirection.sqrMagnitude > 0.001f
            ? inputDirection.normalized * moveSpeed * analogScale * stanceScale *
                sprintScale * mobilityScale
            : Vector3.zero;

        bool grounded = controller.isGrounded;
        float rate = grounded
            ? desiredVelocity.sqrMagnitude > 0.001f ? acceleration : deceleration
            : desiredVelocity.sqrMagnitude > 0.001f ? airAcceleration : airDeceleration;
        rate *= Mathf.Lerp(1f, 0.78f, bodyState.SurfaceWetness);
        planarVelocity = Vector3.MoveTowards(planarVelocity, desiredVelocity, rate * Time.deltaTime);

        if (aiming || inputDirection.sqrMagnitude > 0.001f)
        {
            Quaternion wanted = Quaternion.LookRotation(aiming ? forward : inputDirection, Vector3.up);
            float effectiveTurnSpeed = turnSpeed *
                Mathf.Lerp(1f, 0.84f, bodyState.SurfaceWetness) *
                (1f - legInjury * 0.16f);
            transform.rotation = Quaternion.Slerp(transform.rotation, wanted,
                1f - Mathf.Exp(-effectiveTurnSpeed * Time.deltaTime));
        }

        bool jumpPressed = mobile ? mobile.ConsumeJump() : ReadLegacyJump();
        bool jumpHeld = mobile ? mobile.JumpHeld : ReadLegacyJumpHeld();
        jumpBufferRemaining = jumpPressed
            ? jumpBufferSeconds
            : Mathf.Max(0f, jumpBufferRemaining - Time.deltaTime);
        coyoteTimeRemaining = grounded
            ? coyoteTimeSeconds
            : Mathf.Max(0f, coyoteTimeRemaining - Time.deltaTime);

        if (jumpBufferRemaining > 0f && coyoteTimeRemaining > 0f)
        {
            verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
            jumpBufferRemaining = 0f;
            coyoteTimeRemaining = 0f;
            Jumped?.Invoke();
        }
        else if (grounded && verticalSpeed < 0f)
        {
            verticalSpeed = -2f;
        }
        else
        {
            float gravityScale = verticalSpeed > 0f && !jumpHeld
                ? jumpReleaseGravityMultiplier
                : 1f;
            verticalSpeed = Mathf.Max(-maximumFallSpeed,
                verticalSpeed - gravity * gravityScale * Time.deltaTime);
        }

        bool wasGrounded = grounded;
        Vector3 movementStart = transform.position;
        controller.Move((planarVelocity + Vector3.up * verticalSpeed) * Time.deltaTime);
        Vector3 actualPlanarDisplacement = Vector3.ProjectOnPlane(
            transform.position - movementStart, Vector3.up);
        measuredGroundSpeed = actualPlanarDisplacement.magnitude /
            Mathf.Max(Time.deltaTime, 0.0001f);
        if (!wasGrounded && controller.isGrounded)
        {
            Landed?.Invoke();
            CombatNoiseBus.Emit(transform.position, verticalSpeed < -8f ? 13f : 8f, gameObject, AcousticStimulusKind.Landing);
        }

        if (controller.isGrounded)
            locomotionPhase = CharacterAnimationTuning.AdvanceGaitPhase(
                locomotionPhase, measuredGroundSpeed, Stride, Time.deltaTime);

        if (controller.isGrounded && measuredGroundSpeed > 0.05f)
        {
            footstepTimer += Time.deltaTime;
            float kinematicStepTime = Stride / Mathf.Max(measuredGroundSpeed, 0.25f);
            float cadenceSeconds = Mathf.Clamp(
                kinematicStepTime, footstepInterval * 0.65f, footstepInterval * 1.35f);
            if (footstepTimer >= cadenceSeconds)
            {
                footstepTimer -= cadenceSeconds;
                Stepped?.Invoke();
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

    private bool ReadLegacyJumpHeld()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return Input.GetKey(KeyCode.Space);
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
        locomotionPhase = 0f;
        measuredGroundSpeed = 0f;
        MoveInput = Vector2.zero;
    }
}