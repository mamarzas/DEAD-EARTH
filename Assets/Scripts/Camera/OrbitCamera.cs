using UnityEngine;
using DeadEarth.Input;
using DeadEarth.Settings;

public sealed class OrbitCamera : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Vector3 offset = new Vector3(0f, 1.5f, 0f);
    [SerializeField, Min(1f)] float distance = 4.5f;
    [SerializeField] float sensitivity = 0.045f;
    [SerializeField] float minPitch = -25f, maxPitch = 65f;
    [SerializeField] LayerMask obstructionMask = ~0;
    [SerializeField, Min(0.05f)] float obstructionRadius = 0.2f;
    [SerializeField, Min(0.05f)] float minObstructionDistance = 0.5f;
    float yaw, pitch = 15f;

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
        if (Physics.SphereCast(focus, obstructionRadius, ray.normalized, out RaycastHit hit,
            distance, obstructionMask, QueryTriggerInteraction.Ignore))
            desired = focus - rotation * Vector3.forward *
                Mathf.Max(minObstructionDistance, hit.distance - 0.12f);
        transform.position = Vector3.Lerp(transform.position, desired,
            1f - Mathf.Exp(-14f * Time.deltaTime));
        transform.rotation = rotation;
    }

    void ReadLook()
    {
        GameSettingsData settings = GameSettings.Current;
        float configuredSensitivity = settings != null
            ? sensitivity * Mathf.Clamp(settings.lookSensitivity, 0.2f, 1.5f)
            : sensitivity;
        float invertY = settings != null && settings.invertLookY ? 1f : -1f;

        MobileInputService mobile = MobileInputService.Instance;
        if (mobile)
        {
            Vector2 delta = mobile.ConsumeLookDelta();
            yaw += delta.x * configuredSensitivity;
            pitch += delta.y * configuredSensitivity * invertY;
            return;
        }
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxis("Mouse X") * configuredSensitivity * 8f;
            pitch += Input.GetAxis("Mouse Y") * configuredSensitivity * 8f * invertY;
        }
#endif
    }
}
