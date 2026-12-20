using UnityEngine;
using UnityEngine.EventSystems;\nusing DeadEarth.Input;

/// <summary>
/// Pointer-safe bridge for mobile HUD buttons. Attach to each UI button and select its action.
/// Held actions are released on pointer-up, pointer-exit, disable and cancellation.
/// </summary>
public sealed class MobileActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public enum ActionType { Fire, Aim, Sprint, Jump, Interact, Reload }

    [SerializeField] private ActionType action;
    private bool held;

    public void OnPointerDown(PointerEventData eventData)
    {
        MobileInputService input = MobileInput.MobileInputService.Instance;
        if (!input) return;

        switch (action)
        {
            case ActionType.Fire: input.SetFire(true); held = true; break;
            case ActionType.Aim: input.SetAim(true); held = true; break;
            case ActionType.Sprint: input.SetSprint(true); held = true; break;
            case ActionType.Jump: input.PressJump(); break;
            case ActionType.Interact: input.PressInteract(); break;
            case ActionType.Reload: input.PressReload(); break;
        }
    }

    public void OnPointerUp(PointerEventData eventData) => ReleaseHeld();
    public void OnPointerExit(PointerEventData eventData) => ReleaseHeld();

    private void OnDisable() => ReleaseHeld();

    private void ReleaseHeld()
    {
        if (!held) return;
        MobileInput.MobileInputService input = MobileInput.MobileInputService.Instance;
        if (input)
        {
            if (action == ActionType.Fire) input.SetFire(false);
            else if (action == ActionType.Aim) input.SetAim(false);
            else if (action == ActionType.Sprint) input.SetSprint(false);
        }
        held = false;
    }
}
