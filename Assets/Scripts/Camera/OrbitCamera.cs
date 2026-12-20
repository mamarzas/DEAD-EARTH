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
    [SerializeField, Min(0.05f)] float obstructionRadius = 0.2f;
    [SerializeField, Min(0.05f)] float minObstructionDistance = 0.5f;
    float yaw, pitch = 8f, aim;
    float armLength,focusHeight;
    Vector2 pending;
    Camera view;
    float kick;
    public float Yaw => yaw;
    public float Pitch => pitch;
    void Awake(){view=GetComponent<Camera>();focusHeight=offset.y;armLength=distance;}
    public void RestoreLook(float heading,float tilt)
    {
        yaw=heading;pitch=Mathf.Clamp(tilt,minPitch,maxPitch);pending=Vector2.zero;
    }
    public void Recoil(float amount){if(!GameSettings.Current.reducedMotion)kick=Mathf.Min(3,kick+amount);}

    public void SetTarget(Transform value) => target = value;
    public void Exclude(int layer) => obstructionMask = ~(1 << layer);

    void LateUpdate()
    {
        if (!target || Time.timeScale == 0f) {pending=Vector2.zero;return;}
        ReadLook();
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Quaternion rotation = Quaternion.Euler(pitch-kick, yaw, 0f);
        kick*=Mathf.Exp(-17*Time.deltaTime);
        var input = MobileInputService.Instance;
        float blend=1-Mathf.Exp(-17*Time.deltaTime);
        aim = Mathf.Lerp(aim, input && input.AimHeld ? 1f : 0f, blend);
        if(view)view.fieldOfView=Mathf.Lerp(56,41,aim);
        float length = Mathf.Lerp(distance, 1.85f, aim);
        focusHeight=Mathf.Lerp(focusHeight,input&&input.Crouch?1.02f:offset.y,blend);
        Vector3 focus = target.position + new Vector3(offset.x,focusHeight,offset.z) + rotation * Vector3.right * Mathf.Lerp(.59f,.43f,aim);
        Vector3 desired = focus - rotation * Vector3.forward * length;
        Vector3 ray = desired - focus;
        if (Physics.SphereCast(focus, obstructionRadius, ray.normalized, out RaycastHit hit,
            length, obstructionMask, QueryTriggerInteraction.Ignore))
            length=Mathf.Min(length,Mathf.Max(minObstructionDistance,hit.distance-.12f));
        // Retract immediately for collision. Dampen only the return, not the focus point.
        armLength=length<armLength?length:Mathf.Lerp(armLength,length,blend);
        transform.position = focus - rotation * Vector3.forward * armLength;
        transform.rotation = rotation;
    }

    void ReadLook()
    {
        LegacyGameSettingsData settings = GameSettings.Current;
        float configuredSensitivity = settings != null
            ? sensitivity * Mathf.Clamp(settings.lookSensitivity, 0.2f, 3f)
            : sensitivity;
        float invertY = settings != null && settings.invertLookY ? 1f : -1f;

        MobileInputService mobile = MobileInputService.Instance;
        if (mobile)
        {
            Vector2 delta = mobile.ConsumeLookDelta();
            if(mobile.AimHeld)configuredSensitivity=sensitivity*settings.adsSensitivity;
            if(Application.isMobilePlatform)
                configuredSensitivity*=Mathf.Clamp(1350f/Mathf.Max(1,Mathf.Min(Screen.width,Screen.height)),.7f,4f);
            if(delta.sqrMagnitude>.18f)pending+=new Vector2(delta.x,delta.y*invertY*settings.verticalSensitivity)*configuredSensitivity;
            float response=settings.smoothing<=.001f?1:1-Mathf.Exp(-Time.deltaTime/(settings.smoothing*.082f));
            yaw=Mathf.Repeat(yaw+pending.x*response,360);
            pitch+=pending.y*response;
            pending*=1-response;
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
