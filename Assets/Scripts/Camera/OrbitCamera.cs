using UnityEngine;
using DeadEarth.Input;
using DeadEarth.Settings;

public sealed class OrbitCamera : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Vector3 offset = new Vector3(0f, 1.5f, 0f);
    [SerializeField, Min(1f)] float distance = 4.5f;
    [SerializeField] float sensitivity = 0.16f;
    [SerializeField] float minPitch = -25f, maxPitch = 65f;
    [SerializeField] LayerMask obstructionMask = ~0;
    float yaw, pitch = 15f;
    int lookFinger = -1;

    public void SetTarget(Transform value) => target = value;

    void LateUpdate()
    {
        if (!target) return;
        ReadLook();
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + offset;
        Vector3 desired = focus - rotation * Vector3.forward * distance;
        Vector3 ray = desired - focus;
        if (Physics.SphereCast(focus, 0.2f, ray.normalized, out RaycastHit hit,
            distance, obstructionMask, QueryTriggerInteraction.Ignore))
            desired = focus - rotation * Vector3.forward * Mathf.Max(0.5f, hit.distance - 0.12f);
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-14f * Time.deltaTime));
        transform.rotation = rotation;
    }

    void ReadLook()
    {
        MobileInputService mobile = MobileInputService.Instance;
        if (mobile)
        {
            Vector2 delta = mobile.ConsumeLookDelta();
            yaw += delta.x * sensitivity;
            float configuredSensitivity = GameSettingsService.Instance ? GameSettingsService.Instance.Current.lookSensitivity : sensitivity;
            float aimMultiplier = mobile.AimHeld && GameSettingsService.Instance ? GameSettingsService.Instance.Current.aimSensitivityMultiplier : 1f;
            float invertY = GameSettingsService.Instance && GameSettingsService.Instance.Current.invertLookY ? -1f : 1f;
            yaw += delta.x * (configuredSensitivity / Mathf.Max(0.01f, sensitivity)) * sensitivity * aimMultiplier;
            pitch -= delta.y * (configuredSensitivity / Mathf.Max(0.01f, sensitivity)) * sensitivity * aimMultiplier * invertY;
            return;
        }
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxis("Mouse X") * sensitivity * 8f;
            pitch -= Input.GetAxis("Mouse Y") * sensitivity * 8f;
        }
#endif
        foreach (Touch t in Input.touches)
        {
            if (t.phase == TouchPhase.Began && lookFinger == -1 && t.position.x > Screen.width * 0.45f)
                lookFinger = t.fingerId;
            if (t.fingerId != lookFinger) continue;
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) lookFinger = -1;
            else { yaw += t.deltaPosition.x * sensitivity; pitch -= t.deltaPosition.y * sensitivity; }
            break;
        }
    }
}