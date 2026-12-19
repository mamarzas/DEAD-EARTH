using UnityEngine;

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
        var ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, range, interactionMask,
            QueryTriggerInteraction.Ignore)) return;
        current = hit.collider.GetComponentInParent<IInteractable>();
        if (current != null) CurrentPrompt = current.GetPrompt();
#if UNITY_EDITOR || UNITY_STANDALONE
        if (current != null && Input.GetKeyDown(KeyCode.E)) InteractNow();
#endif
    }

    public void InteractNow()
    {
        if (current is MonoBehaviour component && component)
            current.Interact(gameObject);
    }
}
