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
    LineRenderer focusRing;
    LineRenderer focusTravelArc;
    Material focusMaterial;

    const int RingSegments = 48;
    const int ArcSegments = 12;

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
        focusRing = CreateLine("Soft full halo", RingSegments, 0.012f);
        focusTravelArc = CreateLine("Traveling highlight", ArcSegments, 0.032f);

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Unlit/Color");
        if (!shader) shader = Shader.Find("Sprites/Default");
        if (shader)
        {
            focusMaterial = new Material(shader);
            focusRing.sharedMaterial = focusMaterial;
            focusTravelArc.sharedMaterial = focusMaterial;
        }

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "Subtle interaction glint";
        Collider markerCollider = marker.GetComponent<Collider>();
        if (markerCollider)
        {
            markerCollider.enabled = false;
            Destroy(markerCollider);
        }
        marker.transform.SetParent(focusVisual.transform, false);
        focusMarker = marker.transform;
        Renderer markerRenderer = marker.GetComponent<Renderer>();
        if (markerRenderer && focusMaterial) markerRenderer.sharedMaterial = focusMaterial;
    }

    LineRenderer CreateLine(string objectName, int pointCount, float width)
    {
        GameObject lineObject = new GameObject(objectName);
        lineObject.transform.SetParent(focusVisual.transform, false);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = false;
        line.positionCount = pointCount;
        line.widthMultiplier = width;
        line.numCapVertices = 2;
        line.alignment = LineAlignment.View;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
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
            if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        if (!hasBounds) return;

        float time = Time.unscaledTime;
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 3.4f);
        float radius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.z) + 0.055f,
            0.12f, 0.9f);
        float ringY = bounds.center.y;
        float rotation = time * 1.75f;

        // A quiet complete ring establishes the interaction boundary.
        for (int i = 0; i < RingSegments; i++)
        {
            float angle = (i / (float)(RingSegments - 1)) * Mathf.PI * 2f;
            focusRing.SetPosition(i, new Vector3(
                bounds.center.x + Mathf.Cos(angle) * radius,
                ringY,
                bounds.center.z + Mathf.Sin(angle) * radius));
        }

        // A bright short arc travels around the ring, like a moving glint rather than
        // a static loot beacon. Its direction and pulse remain readable at close range.
        const float arcSweep = 1.05f;
        for (int i = 0; i < ArcSegments; i++)
        {
            float t = i / (float)(ArcSegments - 1);
            float angle = rotation + t * arcSweep;
            focusTravelArc.SetPosition(i, new Vector3(
                bounds.center.x + Mathf.Cos(angle) * (radius + 0.008f),
                ringY + 0.012f,
                bounds.center.z + Mathf.Sin(angle) * (radius + 0.008f)));
        }

        focusMarker.position = new Vector3(
            bounds.center.x + Mathf.Cos(rotation) * radius,
            bounds.center.y + bounds.extents.y + 0.025f + pulse * 0.018f,
            bounds.center.z + Mathf.Sin(rotation) * radius);
        focusMarker.localScale = Vector3.one * (0.025f + pulse * 0.012f);

        Color baseCue = new Color(0.20f, 0.66f, 0.72f, 0.24f);
        Color brightCue = Color.Lerp(new Color(0.35f, 0.85f, 0.88f), Color.white, pulse * 0.32f);
        focusRing.startColor = baseCue;
        focusRing.endColor = baseCue;
        focusTravelArc.startColor = brightCue;
        focusTravelArc.endColor = new Color(brightCue.r, brightCue.g, brightCue.b, 0.12f);

        if (focusMaterial && focusMaterial.HasProperty("_BaseColor"))
            focusMaterial.SetColor("_BaseColor", brightCue);
        else if (focusMaterial && focusMaterial.HasProperty("_Color"))
            focusMaterial.SetColor("_Color", brightCue);
    }

    void ClearFocus()
    {
        focusComponent = null;
        focusRenderers = null;
        if (focusVisual) Destroy(focusVisual);
        focusVisual = null;
        focusRing = null;
        focusTravelArc = null;
        focusMarker = null;
        if (focusMaterial) Destroy(focusMaterial);
        focusMaterial = null;
    }

    void OnDisable() => ClearFocus();
    void OnDestroy() => ClearFocus();
}