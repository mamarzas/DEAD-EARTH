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
    float yaw, pitch = 8f, aim;
    float shakeAmplitude, shakeRemaining;

    public void SetTarget(Transform value) => target = value;
    public void Exclude(int layer) => obstructionMask = ~(1 << layer);

    void LateUpdate()
    {
        if (!target || Time.timeScale == 0f) return;
        ReadLook();
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        var input = MobileInputService.Instance;
        aim = Mathf.MoveTowards(aim, input && input.AimHeld ? 1f : 0f, Time.deltaTime * 7f);
        float length = Mathf.Lerp(distance, 1.85f, aim);
        Vector3 focus = target.position + offset + rotation * Vector3.right * .59f;
        Vector3 desired = focus - rotation * Vector3.forward * length;
        Vector3 ray = desired - focus;
        if (Physics.SphereCast(focus, obstructionRadius, ray.normalized, out RaycastHit hit,
            length, obstructionMask, QueryTriggerInteraction.Ignore))
            desired = focus - rotation * Vector3.forward *
                Mathf.Max(minObstructionDistance, hit.distance - 0.12f);
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desired,
            1f - Mathf.Exp(-14f * Time.deltaTime));
        if (shakeRemaining > 0f)
        {
            shakeRemaining = Mathf.Max(0f, shakeRemaining - Time.unscaledDeltaTime);
            if (!GameSettings.Current.reducedMotion && shakeAmplitude > 0f)
                smoothedPosition += UnityEngine.Random.insideUnitSphere * shakeAmplitude;
            shakeAmplitude = Mathf.MoveTowards(shakeAmplitude, 0f, Time.unscaledDeltaTime * 2f);
        }
        transform.position = smoothedPosition;
        transform.rotation = rotation;
    }

    public void AddShake(float strength)
    {
        GameSettingsData settings = GameSettings.Current;
        if (settings == null || settings.reducedMotion) return;
        float amount = Mathf.Clamp01(strength) * Mathf.Clamp01(settings.cameraShake);
        shakeAmplitude = Mathf.Max(shakeAmplitude, amount);
        shakeRemaining = Mathf.Max(shakeRemaining, 0.075f);
    }

    void ReadLook()
    {
        GameSettingsData settings = GameSettings.Current;
        float configuredSensitivity = settings != null
            ? sensitivity * Mathf.Clamp(settings.lookSensitivity / 0.16f, 0.25f, 3.125f)
            : sensitivity;
        float invertY = settings != null && settings.invertLookY ? 1f : -1f;

        MobileInputService mobile = MobileInputService.Instance;
        if (mobile)
        {
            Vector2 delta = mobile.ConsumeLookDelta();
            float aimScale = 1f;
            if (mobile.AimHeld)
            {
                GameSettingsService advancedSettings = GameSettingsService.Instance;
                aimScale = advancedSettings
                    ? Mathf.Clamp(advancedSettings.Current.aimSensitivityMultiplier, 0.2f, 1.5f)
                    : 0.62f;
            }

            // Touch deltas are pixels, so retain the same gentle per-pixel response as desktop.
            float touchScale = configuredSensitivity * 4f * aimScale;
            yaw += delta.x * touchScale;
            pitch += delta.y * touchScale * invertY;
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
