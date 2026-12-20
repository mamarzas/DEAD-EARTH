using UnityEngine;

/// <summary>Player-facing HUD edit mode. Bind ToggleEditMode and ResetLayout to settings buttons.</summary>
public sealed class MobileHudLayoutController : MonoBehaviour
{
    [SerializeField] private bool startInEditMode;
    public bool IsEditing { get; private set; }

    private void Awake() => IsEditing = startInEditMode;

    public void ToggleEditMode() => IsEditing = !IsEditing;
    public void SetEditMode(bool value) => IsEditing = value;

    public void ResetLayout()
    {
        foreach (MobileHudLayoutItem item in GetComponentsInChildren<MobileHudLayoutItem>(true))
            item.ResetLayout();
    }
}
