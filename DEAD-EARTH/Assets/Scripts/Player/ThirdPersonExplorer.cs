using UnityEngine;
using DeadEarth.Input;

[RequireComponent(typeof(CharacterController))]
public sealed class ThirdPersonExplorer : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0f)] float moveSpeed = 4.2f;
    [SerializeField, Min(1f)] float sprintMultiplier = 1.5f;
    [SerializeField, Min(0.1f)] float acceleration = 18f;
    [SerializeField, Min(0.1f)] float deceleration = 24f;
    [SerializeField, Min(0f)] float turnSpeed = 12f;
    [SerializeField, Min(0.1f)] float gravity = 20f;
    [SerializeField, Min(0f)] float jumpHeight = 1.15f;
    [SerializeField, Min(0f)] float jumpBufferSeconds = 0.15f;
    [SerializeField, Min(0f)] float coyoteTimeSeconds = 0.12f;
    [Header("Stealth movement")]
    [SerializeField, Min(0f)] float walkingNoiseRadius = 7f;
    [SerializeField, Min(0f)] float sprintNoiseRadius = 15f;
    [SerializeField] Transform cameraTransform;

    private CharacterController controller;
    private float verticalSpeed;
    private float jumpBufferRemaining;
    private float coyoteTimeRemaining;
    private float stepPhase=.65f;
    public float GroundSpeed {get; private set;}
    public float Stride {get; private set;} = 1;
    public event System.Action Jumped, Landed;
    private Vector3 planarVelocity;
    public Vector2 MoveInput { get; private set; }
    public event System.Action Stepped;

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

        Vector3 forward = cameraTransform ? cameraTransform.forward : transform.forward;
        Vector3 right = cameraTransform ? cameraTransform.right : transform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 inputDirection = Vector3.ClampMagnitude(forward * MoveInput.y + right * MoveInput.x, 1f);
        bool aiming = mobile && (mobile.AimHeld || mobile.FireHeld);
        bool crouch = mobile && mobile.Crouch;
        bool sprinting = !aiming && !crouch && (mobile ? mobile.SprintHeld : ReadLegacySprint());
        Vector3 desiredVelocity = inputDirection * moveSpeed * (crouch ? .36f : sprinting ? sprintMultiplier : aiming ? .6f : 1f);
        float rate = inputDirection.sqrMagnitude > 0.001f ? acceleration : deceleration;
        planarVelocity = Vector3.MoveTowards(planarVelocity, desiredVelocity, rate * Time.deltaTime);

        if (aiming || inputDirection.sqrMagnitude > 0.001f)
        {
            Quaternion wanted = Quaternion.LookRotation(aiming ? forward : inputDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, wanted,
                1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
        }

        bool jumpPressed = mobile ? mobile.ConsumeJump() : ReadLegacyJump();
        jumpBufferRemaining = jumpPressed ? jumpBufferSeconds :
            Mathf.Max(0f, jumpBufferRemaining - Time.deltaTime);
        coyoteTimeRemaining = controller.isGrounded ? coyoteTimeSeconds :
            Mathf.Max(0f, coyoteTimeRemaining - Time.deltaTime);

        if (jumpBufferRemaining > 0f && coyoteTimeRemaining > 0f)
        {
            Jumped?.Invoke();
            verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
            jumpBufferRemaining = 0f;
            coyoteTimeRemaining = 0f;
        }
        else if (controller.isGrounded && verticalSpeed < 0f)
        {
            verticalSpeed = -2f;
        }
        else
        {
            verticalSpeed -= gravity * Time.deltaTime;
        }

        var origin=transform.position;
        bool air=!controller.isGrounded;
        controller.Move((planarVelocity + Vector3.up * verticalSpeed) * Time.deltaTime);
        var travelled=transform.position-origin;travelled.y=0;
        float metres=travelled.magnitude;
        GroundSpeed=metres/Mathf.Max(Time.deltaTime,.0001f);
        if(air&&controller.isGrounded&&verticalSpeed< -3){Landed?.Invoke();stepPhase=0;CombatNoiseBus.Emit(transform.position,8f,gameObject);}
        if (controller.isGrounded && GroundSpeed>.23f)
        {
            Stride=crouch?.64f:GroundSpeed>4.6f?1.5f:GroundSpeed>2.35f?1.14f:.78f;
            stepPhase += metres/Stride;
            if (stepPhase>=1f)
            {
                stepPhase %= 1f;
                Stepped?.Invoke();
                CombatNoiseBus.Emit(transform.position,
                    crouch ? 2f : sprinting ? sprintNoiseRadius : walkingNoiseRadius, gameObject);
            }
        }
    }

    private Vector2 ReadLegacyInput()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")), 1f);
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
        verticalSpeed = -2f;
        jumpBufferRemaining = 0f;
        coyoteTimeRemaining = 0f;
        stepPhase = .65f;GroundSpeed=0;
        MoveInput = Vector2.zero;
    }
}
