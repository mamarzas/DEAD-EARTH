using UnityEngine;
using UnityEngine.EventSystems;
using DeadEarth.Input;

/// <summary>Virtual joystick bridge with analog travel preserved for walk-to-run speed control.</summary>
[RequireComponent(typeof(RectTransform))]
public sealed class MobileJoystickInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField, Range(0.1f, 1f)] private float usableRadius = 0.42f;
    private RectTransform rect;
    private int pointerId = int.MinValue;
    private Vector2 origin;

    private void Awake() => rect = GetComponent<RectTransform>();

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pointerId != int.MinValue) return;
        pointerId = eventData.pointerId;
        UpdateMove(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId == pointerId) UpdateMove(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerId) return;
        pointerId = int.MinValue;
        if (MobileInputService.Instance) MobileInputService.Instance.ReleaseMoveControl();
    }

    private void UpdateMove(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rect, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;
        Vector2 half = rect.rect.size * 0.5f;
        Vector2 radius = new Vector2(Mathf.Max(1f, half.x * usableRadius), Mathf.Max(1f, half.y * usableRadius));
        Vector2 value = new Vector2(local.x / radius.x, local.y / radius.y);
        if (MobileInputService.Instance) MobileInputService.Instance.SetMove(Vector2.ClampMagnitude(value, 1f));
    }

    private void OnDisable()
    {
        pointerId = int.MinValue;
        if (MobileInputService.Instance) MobileInputService.Instance.ReleaseMoveControl();
    }
}
