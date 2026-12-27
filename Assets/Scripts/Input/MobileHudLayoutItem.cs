using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Draggable, scalable and persistent HUD element used by MobileHudLayoutController.</summary>
[RequireComponent(typeof(RectTransform))]
public sealed class MobileHudLayoutItem : MonoBehaviour, IPointerDownHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private MobileHudLayoutController layout;
    [SerializeField] private string elementId = "hud-element";
    [SerializeField, Min(0.25f)] private float minimumScale = 0.65f;
    [SerializeField, Min(0.25f)] private float maximumScale = 1.65f;
    private RectTransform rect;
    private Selectable selectable;
    private Outline selectionOutline;
    private CanvasGroup opacityGroup;
    private Vector2 defaultPosition;
    private Vector3 defaultScale;
    private Vector2 pointerOffset;
    private bool defaultInteractable = true;

    private string PositionKey => "DE_HUD_" + elementId + "_POS";
    private string ScaleKey => "DE_HUD_" + elementId + "_SCALE";
    private string OpacityKey => "DE_HUD_" + elementId + "_OPACITY";
    public string ElementId => elementId;
    public Vector2 LayoutPosition => rect ? rect.anchoredPosition : Vector2.zero;
    public float LayoutScale => rect
        ? rect.localScale.x / Mathf.Max(0.001f, defaultScale.x) : 1f;
    public float LayoutOpacity => opacityGroup ? opacityGroup.alpha : 1f;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        defaultPosition = rect.anchoredPosition;
        defaultScale = rect.localScale;
        selectable = GetComponent<Selectable>();
        if (selectable) defaultInteractable = selectable.interactable;
        opacityGroup = GetComponent<CanvasGroup>();
        if (!opacityGroup) opacityGroup = gameObject.AddComponent<CanvasGroup>();
        selectionOutline = GetComponent<Outline>();
        if (!selectionOutline) selectionOutline = gameObject.AddComponent<Outline>();
        selectionOutline.effectColor = new Color(.92f, .26f, .095f, .96f);
        selectionOutline.effectDistance = new Vector2(3f, 3f);
        selectionOutline.enabled = false;
        if (!layout) layout = GetComponentInParent<MobileHudLayoutController>();
        RestoreSavedLayout();
        SetEditing(layout && layout.IsEditing);
    }

    /// <summary>Assigns a stable save key when the HUD is built dynamically at runtime.</summary>
    public void Configure(MobileHudLayoutController owner, string id)
    {
        if (!rect)
        {
            rect = GetComponent<RectTransform>();
            defaultPosition = rect.anchoredPosition;
            defaultScale = rect.localScale;
        }

        layout = owner;
        if (!string.IsNullOrWhiteSpace(id)) elementId = id.Trim();
        RestoreSavedLayout();
        SetEditing(layout && layout.IsEditing);
    }

    private static bool IsFinite(float value) =>
        !float.IsNaN(value) && !float.IsInfinity(value);

    private void RestoreSavedLayout()
    {
        if (!rect) return;

        if (PlayerPrefs.HasKey(PositionKey))
        {
            string[] parts = PlayerPrefs.GetString(PositionKey).Split(',');
            if (parts.Length == 2 &&
                float.TryParse(parts[0], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float x) &&
                float.TryParse(parts[1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float y) &&
                IsFinite(x) && IsFinite(y))
            {
                rect.anchoredPosition = new Vector2(x, y);
            }
            else
            {
                Debug.LogWarning("Ignored invalid saved HUD position for '" + elementId + "'.", this);
            }
        }

        float scale = PlayerPrefs.GetFloat(ScaleKey, 1f);
        if (!IsFinite(scale)) scale = 1f;
        rect.localScale = defaultScale * Mathf.Clamp(scale, minimumScale, maximumScale);

        if (opacityGroup)
        {
            float opacity = PlayerPrefs.GetFloat(OpacityKey, 1f);
            if (!IsFinite(opacity)) opacity = 1f;
            opacityGroup.alpha = Mathf.Clamp(opacity, 0.25f, 1f);
        }

        ClampToSafeArea();
    }

    public void SetEditing(bool editing)
    {
        if (selectable) selectable.interactable = editing ? false : defaultInteractable;
        if (!editing) SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (selectionOutline) selectionOutline.enabled = selected && CanEdit();
    }

    private void ClampToSafeArea()
    {
        if (!rect || !(rect.parent is RectTransform parent)) return;
        float scale = Mathf.Abs(rect.localScale.x);
        float width = rect.rect.width * scale;
        float height = rect.rect.height * scale;
        Vector2 position = rect.anchoredPosition;
        position.x = Mathf.Clamp(position.x, 0f, Mathf.Max(0f, parent.rect.width - width));
        position.y = Mathf.Clamp(position.y, Mathf.Min(0f, -parent.rect.height + height), 0f);
        rect.anchoredPosition = position;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanEdit()) return;
        layout.Select(this);

        RectTransform parent = rect.parent as RectTransform;
        if (!parent || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;

        Vector2 anchorOrigin = new Vector2(
            -parent.rect.width * parent.pivot.x,
            parent.rect.height * (1f - parent.pivot.y));
        pointerOffset = rect.anchoredPosition - (local - anchorOrigin);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!CanEdit() || !rect.parent) return;

        RectTransform parent = rect.parent as RectTransform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;

        Vector2 anchorOrigin = new Vector2(
            -parent.rect.width * parent.pivot.x,
            parent.rect.height * (1f - parent.pivot.y));
        Vector2 wanted = local - anchorOrigin + pointerOffset;
        float scale = Mathf.Abs(rect.localScale.x);
        wanted.x = Mathf.Clamp(wanted.x, 0f,
            Mathf.Max(0f, parent.rect.width - rect.rect.width * scale));
        wanted.y = Mathf.Clamp(wanted.y,
            Mathf.Min(0f, -parent.rect.height + rect.rect.height * scale), 0f);
        rect.anchoredPosition = wanted;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (CanEdit()) Save();
    }

    public void AdjustScale(float delta)
    {
        if (!CanEdit()) return;
        float current = rect.localScale.x / Mathf.Max(0.001f, defaultScale.x);
        float next = Mathf.Clamp(current + delta, minimumScale, maximumScale);
        rect.localScale = defaultScale * next;
        ClampToSafeArea();
        Save();
    }

    public void AdjustOpacity(float delta)
    {
        if (!CanEdit() || !opacityGroup) return;
        opacityGroup.alpha = Mathf.Clamp(opacityGroup.alpha + delta, 0.25f, 1f);
        Save();
    }

    public bool ApplyLayout(float x, float y, float scale, float opacity)
    {
        if (!rect || !IsFinite(x) || !IsFinite(y) ||
            !IsFinite(scale) || !IsFinite(opacity))
            return false;

        rect.anchoredPosition = new Vector2(x, y);
        rect.localScale = defaultScale * Mathf.Clamp(scale, minimumScale, maximumScale);
        if (opacityGroup) opacityGroup.alpha = Mathf.Clamp(opacity, 0.25f, 1f);
        ClampToSafeArea();
        Save();
        return true;
    }

    public void ResetLayout()
    {
        if (!rect) return;
        rect.anchoredPosition = defaultPosition;
        rect.localScale = defaultScale;
        if (opacityGroup) opacityGroup.alpha = 1f;
        ClampToSafeArea();
        PlayerPrefs.DeleteKey(PositionKey);
        PlayerPrefs.DeleteKey(ScaleKey);
        PlayerPrefs.DeleteKey(OpacityKey);
        PlayerPrefs.Save();
    }

    private bool CanEdit() => layout && layout.IsEditing && rect;

    private void Save()
    {
        if (!rect || !IsFinite(rect.anchoredPosition.x) ||
            !IsFinite(rect.anchoredPosition.y) ||
            !IsFinite(rect.localScale.x) ||
            opacityGroup && !IsFinite(opacityGroup.alpha))
            return;

        PlayerPrefs.SetString(PositionKey,
            rect.anchoredPosition.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "," +
            rect.anchoredPosition.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        PlayerPrefs.SetFloat(ScaleKey,
            rect.localScale.x / Mathf.Max(0.001f, defaultScale.x));
        if (opacityGroup) PlayerPrefs.SetFloat(OpacityKey, opacityGroup.alpha);
        PlayerPrefs.Save();
    }
}
