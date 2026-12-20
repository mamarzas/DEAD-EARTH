using UnityEngine;
using UnityEngine.EventSystems;
using DeadEarth.Input;

/// <summary>Touch surface for camera look, supporting a second finger while fire is held.</summary>
public sealed class MobileLookDragArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private int pointerId = int.MinValue;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pointerId != int.MinValue) return;
        pointerId = eventData.pointerId;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId == pointerId && MobileInputService.Instance)
            MobileInputService.Instance.AddLookDelta(eventData.delta);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerId) return;
        pointerId = int.MinValue;
        if (MobileInputService.Instance) MobileInputService.Instance.ReleaseLookControl();
    }

    private void OnDisable()
    {
        pointerId = int.MinValue;
        if (MobileInputService.Instance) MobileInputService.Instance.ReleaseLookControl();
    }
}
