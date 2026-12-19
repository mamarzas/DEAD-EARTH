using UnityEngine;
using DeadEarth.Input;

public sealed class InteractionProbe : MonoBehaviour
{
    [SerializeField] Camera viewCamera;
    [SerializeField, Min(0.5f)] float range = 2.8f;
    [SerializeField] LayerMask interactionMask = ~0;
    IInteractable current;
    public string CurrentPrompt { get; private set; } = "";

    void Update()
    {
        current = null;
        CurrentPrompt = "";
        if (!viewCamera) return;
        Ray ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, range, interactionMask,
            QueryTriggerInteraction.Ignore))
        {
            current = hit.collider.GetComponentInParent<IInteractable>();
            if (current != null) CurrentPrompt = current.GetPrompt();
        }

        MobileInputService mobile = MobileInputService.Instance;
        bool pressed = mobile ? mobile.ConsumeInteract() : false;
#if UNITY_EDITOR || UNITY_STANDALONE
        if (!mobile && Input.GetKeyDown(KeyCode.E)) pressed = true;
#endif
        if (pressed && current != null) InteractNow();
    }

    public void InteractNow()
    {
        if (current is MonoBehaviour component && component)
            current.Interact(gameObject);
    }
}
