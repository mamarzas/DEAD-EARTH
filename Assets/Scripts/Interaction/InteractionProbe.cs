using UnityEngine;
using DeadEarth.Input;

public sealed class InteractionProbe : MonoBehaviour
{
    [SerializeField] Camera viewCamera;
    [SerializeField, Min(0.5f)] float range = 2.8f;
    [SerializeField] LayerMask interactionMask = ~0;

    IInteractable current;
    MonoBehaviour focusComponent;
    Renderer[] focusRenderers;
    GameObject focusVisual;
    Transform focusMarker;
    Renderer focusMarkerRenderer;
    LineRenderer focusRing;
    Material focusMaterial;

    const int RingSegments = 32;

    public IInteractable Nearby { get; set; }
    public string CurrentPrompt { get; private set; } = "";
    public event System.Action<IInteractable> Interacted;

    public void SetView(Camera view) => viewCamera = view;

    void Update()
    {
        current = null;
        CurrentPrompt = "";

        if (!viewCamera || Time.timeScale == 0f)
        {
            SetFocus(null);
            return;
        }

        IInteractable directTarget = null;
        Ray ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
        float rayLength = range + Vector3.Distance(transform.position, ray.origin);

        if (Physics.Raycast(ray, out RaycastHit hit, rayLength, interactionMask,
            QueryTriggerInteraction.Ignore))
        {
            if (Vector3.Distance(hit.point, transform.position) < range)
                directTarget = hit.collider.GetComponentInParent<IInteractable>();
        }

        // A visible, ray-selected world item must win over the current story objective.
        // Nearby remains a fallback for the existing proximity-based mission targets.
        current = directTarget != null ? directTarget : Nearby;
        if (current != null) CurrentPrompt = current.GetPrompt();

        SetFocus(directTarget);

        MobileInputService mobile = MobileInputService.Instance;
        bool pressed = mobile ? mobile.ConsumeInteract() : false;
#if UNITY_EDITOR || UNITY_STANDALONE
        if (!mobile && Input.GetKeyDown(KeyCode.E)) pressed = true;
#endif
        if (pressed && current != null) InteractNow();
    }

    public void InteractNow()
    {
        IInteractable target = current;
        if (target is MonoBehaviour component && component)
        {
            target.Interact(gameObject);
            Interacted?.Invoke(target);
        }
    }

    void SetFocus(IInteractable target)
    {
        MonoBehaviour component = target as MonoBehaviour;
        if (!component)
        {
            ClearFocus();
            return;
        }

        Renderer[] renderers = component.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0)
        {
            ClearFocus();
            return;
        }

        if (focusComponent == component && focusVisual) return;

        ClearFocus();
        focusComponent = component;
        focusRenderers = renderers;
        BuildFocusVisual();
    }

    void BuildFocusVisual()
    {
        focusVisual = new GameObject("World interaction focus");
        focusRing = focusVisual.AddComponent<LineRenderer>();
        focusRing.useWorldSpace = true;
        focusRing.loop = true;
        focusRing.positionCount = RingSegments;
        focusRing.widthMultiplier = 0.025f;
        focusRing.numCapVertices = 2;
        focusRing.alignment = LineAlignment.View;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Unlit/Color");
        if (!shader) shader = Shader.Find("Sprites/Default");

        if (shader)
        {
            focusMaterial = new Material(shader);
            focusRing.sharedMaterial = focusMaterial;
        }

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "Pulsing pickup marker";
        Collider markerCollider = marker.GetComponent<Collider>();
        if (markerCollider)
        {
            markerCollider.enabled = false;
            Destroy(markerCollider);
        }

        marker.transform.SetParent(focusVisual.transform, false);
        focusMarker = marker.transform;
        focusMarkerRenderer = marker.GetComponent<Renderer>();
        if (focusMarkerRenderer && focusMaterial)
            focusMarkerRenderer.sharedMaterial = focusMaterial;
    }

    void LateUpdate()
    {
        if (!focusComponent || !focusVisual || focusRenderers == null)
        {
            if (focusVisual && !focusComponent) ClearFocus();
            return;
        }

        bool hasBounds = false;
        Bounds bounds = new Bounds(focusComponent.transform.position, Vector3.one * 0.2f);
        for (int i = 0; i < focusRenderers.Length; i++)
        {
            Renderer renderer = focusRenderers[i];
            if (!renderer || !renderer.enabled) continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        if (!hasBounds) return;

        float time = Time.unscaledTime;
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 4.2f);
        float radius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.z) + 0.2f,
            0.38f, 1.8f);
        float ringY = bounds.min.y + 0.025f;

        for (int i = 0; i < RingSegments; i++)
        {
            float angle = (i / (float)RingSegments) * Mathf.PI * 2f;
            focusRing.SetPosition(i, new Vector3(
                bounds.center.x + Mathf.Cos(angle) * radius,
                ringY,
                bounds.center.z + Mathf.Sin(angle) * radius));
        }

        float bob = 0.2f + pulse * 0.09f;
        focusMarker.position = new Vector3(
            bounds.center.x, bounds.max.y + bob, bounds.center.z);
        focusMarker.localScale = Vector3.one * (0.095f + pulse * 0.045f);

        Color cue = Color.Lerp(new Color(0.18f, 0.72f, 0.9f), Color.white, pulse * 0.45f);
        focusRing.startColor = cue;
        focusRing.endColor = cue;
        if (focusMaterial)
        {
            if (focusMaterial.HasProperty("_BaseColor"))
                focusMaterial.SetColor("_BaseColor", cue);
            if (focusMaterial.HasProperty("_Color"))
                focusMaterial.SetColor("_Color", cue);
            if (focusMaterial.HasProperty("_EmissionColor"))
            {
                focusMaterial.EnableKeyword("_EMISSION");
                focusMaterial.SetColor("_EmissionColor", cue * (0.65f + pulse));
            }
        }
    }

    void ClearFocus()
    {
        focusComponent = null;
        focusRenderers = null;

        if (focusVisual) Destroy(focusVisual);
        focusVisual = null;
        focusRing = null;
        focusMarker = null;
        focusMarkerRenderer = null;

        if (focusMaterial) Destroy(focusMaterial);
        focusMaterial = null;
    }

    void OnDisable() => ClearFocus();
    void OnDestroy() => ClearFocus();
}