using UnityEngine;

/// <summary>Player-facing HUD editor with selection, scaling and persistent reset support.</summary>
public sealed class MobileHudLayoutController : MonoBehaviour
{
    [SerializeField] private bool startInEditMode;
    public bool IsEditing { get; private set; }
    public MobileHudLayoutItem SelectedItem { get; private set; }

    private void Awake() => SetEditMode(startInEditMode);

    public void ToggleEditMode() => SetEditMode(!IsEditing);

    public void SetEditMode(bool value)
    {
        IsEditing = value;
        if (!value && SelectedItem) SelectedItem.SetSelected(false);
        if (!value) SelectedItem = null;

        MobileHudLayoutItem[] items = GetComponentsInChildren<MobileHudLayoutItem>(true);
        for (int i = 0; i < items.Length; i++)
            if (items[i]) items[i].SetEditing(value);
    }

    public void Select(MobileHudLayoutItem item)
    {
        if (!IsEditing || !item) return;
        if (SelectedItem && SelectedItem != item) SelectedItem.SetSelected(false);
        SelectedItem = item;
        SelectedItem.SetSelected(true);
    }

    public void AdjustSelectedScale(float delta)
    {
        if (IsEditing && SelectedItem) SelectedItem.AdjustScale(delta);
    }

    public void ResetLayout()
    {
        MobileHudLayoutItem[] items = GetComponentsInChildren<MobileHudLayoutItem>(true);
        for (int i = 0; i < items.Length; i++)
            if (items[i]) items[i].ResetLayout();
        if (SelectedItem) SelectedItem.SetSelected(false);
        SelectedItem = null;
    }
}
