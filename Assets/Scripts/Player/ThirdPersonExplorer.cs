using UnityEngine;
using DeadEarth.Input;

[RequireComponent(typeof(CharacterController))]
public sealed class ThirdPersonExplorer : MonoBehaviour
{
    [SerializeField] float moveSpeed = 4.2f;
    [SerializeField] float sprintMultiplier = 1.5f;
    [SerializeField] float turnSpeed = 12f;
    [SerializeField] float gravity = -20f;
    [SerializeField] Transform cameraTransform;
    [SerializeField, Range(0.1f, 0.8f)] float touchZoneWidth = 0.42f;
    [SerializeField, Range(20f, 180f)] float joystickRadius = 95f;

    CharacterController controller;
    float verticalSpeed;
    int moveFinger = -1;
    Vector2 touchMove;
    public Vector2 MoveInput { get; private set; }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!cameraTransform && Camera.main) cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        MobileInputService mobile = MobileInputService.Instance;
        MoveInput = mobile ? mobile.Move : ReadLegacyInput();
        Vector3 forward = cameraTransform ? cameraTransform.forward : transform.forward;
        Vector3 right = cameraTransform ? cameraTransform.right : transform.right;
        forward.y = right.y = 0f;
        forward.Normalize(); right.Normalize();
        Vector3 planar = Vector3.ClampMagnitude(forward * MoveInput.y + right * MoveInput.x, 1f);

        if (planar.sqrMagnitude > 0.001f)
        {
            Quaternion wanted = Quaternion.LookRotation(planar, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, wanted, turnSpeed * Time.deltaTime);
        }

        if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed += gravity * Time.deltaTime;
        float speed = moveSpeed * (mobile && mobile.SprintHeld ? sprintMultiplier : 1f);
        controller.Move((planar * speed + Vector3.up * verticalSpeed) * Time.deltaTime);
    }

    Vector2 ReadLegacyInput()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        Vector2 keys = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (keys.sqrMagnitude > 0.01f) return Vector2.ClampMagnitude(keys, 1f);
#endif
        touchMove = Vector2.zero;
        foreach (Touch t in Input.touches)
        {
            if (t.phase == TouchPhase.Began && moveFinger == -1 &&
                t.position.x < Screen.width * touchZoneWidth && t.position.y < Screen.height * 0.55f)
                moveFinger = t.fingerId;
            if (t.fingerId != moveFinger) continue;
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) moveFinger = -1;
            else touchMove = Vector2.ClampMagnitude(t.deltaPosition / Mathf.Max(joystickRadius, 1f), 1f);
            break;
        }
        return touchMove;
    }

    public void SetCamera(Transform value) => cameraTransform = value;
}
