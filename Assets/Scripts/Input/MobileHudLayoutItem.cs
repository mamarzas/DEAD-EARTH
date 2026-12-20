using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Draggable, scalable and persistent HUD element used by MobileHudLayoutController.</summary>
[RequireComponent(typeof(RectTransform))]
public sealed class MobileHudLayoutItem : MonoBehaviour, IPointerDownHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private MobileHudLayoutController layout;
    [SerializeField] private string elementId = "hud-element";
    [SerializeField, Min(0.25f)] private float minimumScale = 0.65f;
    [SerializeField, Min(0.25f)] private float maximumScale = 1.65f;
    private RectTransform rect;
    private Vector2 defaultPosition;
    private Vector3 defaultScale;
    private Vector2 pointerOffset;

    private string PositionKey => "DE_HUD_" + elementId + "_POS";
    private string ScaleKey => "DE_HUD_" + elementId + "_SCALE";

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        defaultPosition = rect.anchoredPosition;
        defaultScale = rect.localScale;
        if (!layout) layout = GetComponentInParent<MobileHudLayoutController>();
        if (PlayerPrefs.HasKey(PositionKey))
        {
            string[] parts = PlayerPrefs.GetString(PositionKey).Split(',');
            if (parts.Length == 2 && float.TryParse(parts[0], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float x) &&
                float.TryParse(parts[1], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float y))
                rect.anchoredPosition = new Vector2(x, y);
        }
        float scale = PlayerPrefs.GetFloat(ScaleKey, 1f);
        rect.localScale = defaultScale * Mathf.Clamp(scale, minimumScale, maximumScale);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanEdit()) return;
        RectTransform parent = rect.parent as RectTransform;
        if (!parent || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;
        pointerOffset = rect.anchoredPosition - local;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!CanEdit() || !rect.parent) return;
        RectTransform parent = rect.parent as RectTransform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent, eventData.position, eventData.pressEventCamera, out Vector2 local))
            rect.anchoredPosition = local + pointerOffset;
    }

    public void OnEndDrag(PointerEventData eventData) => Save();

    public void AdjustScale(float delta)
    {
        if (!CanEdit()) return;
        float current = rect.localScale.x / Mathf.Max(0.001f, defaultScale.x);
        float next = Mathf.Clamp(current + delta, minimumScale, maximumScale);
        rect.localScale = defaultScale * next;
        PlayerPrefs.SetFloat(ScaleKey, next);
        PlayerPrefs.Save();
    }

    public void ResetLayout()
    {
        rect.anchoredPosition = defaultPosition;
        rect.localScale = defaultScale;
        PlayerPrefs.DeleteKey(PositionKey);
        PlayerPrefs.DeleteKey(ScaleKey);
        PlayerPrefs.Save();
    }

    private bool CanEdit() => layout && layout.IsEditing;

    private void Save()
    {
        PlayerPrefs.SetString(PositionKey,
            rect.anchoredPosition.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "," +
            rect.anchoredPosition.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
    }
}
