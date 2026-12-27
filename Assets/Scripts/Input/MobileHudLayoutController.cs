using System;
using UnityEngine;

/// <summary>Player-facing HUD editor with selection, opacity and three local layout profiles.</summary>
public sealed class MobileHudLayoutController : MonoBehaviour
{
    [Serializable]
    private sealed class LayoutProfile
    {
        public int version = 1;
        public LayoutEntry[] items;
    }

    [Serializable]
    private sealed class LayoutEntry
    {
        public string id;
        public float x;
        public float y;
        public float scale;
        public float opacity;
    }

    [SerializeField] private bool startInEditMode;
    public bool IsEditing { get; private set; }
    public MobileHudLayoutItem SelectedItem { get; private set; }

    private static string ProfileKey(int slot) => "DE_HUD_PROFILE_" + slot;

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

    public void AdjustSelectedOpacity(float delta)
    {
        if (IsEditing && SelectedItem) SelectedItem.AdjustOpacity(delta);
    }

    public bool HasProfile(int slot)
    {
        return slot >= 1 && slot <= 3 && PlayerPrefs.HasKey(ProfileKey(slot));
    }

    public bool SaveProfile(int slot)
    {
        if (!IsEditing || slot < 1 || slot > 3) return false;

        MobileHudLayoutItem[] items = GetComponentsInChildren<MobileHudLayoutItem>(true);
        LayoutEntry[] entries = new LayoutEntry[items.Length];
        int count = 0;

        for (int i = 0; i < items.Length; i++)
        {
            MobileHudLayoutItem item = items[i];
            if (!item || string.IsNullOrWhiteSpace(item.ElementId)) continue;

            entries[count++] = new LayoutEntry
            {
                id = item.ElementId,
                x = item.LayoutPosition.x,
                y = item.LayoutPosition.y,
                scale = item.LayoutScale,
                opacity = item.LayoutOpacity
            };
        }

        Array.Resize(ref entries, count);
        LayoutProfile profile = new LayoutProfile { version = 1, items = entries };
        PlayerPrefs.SetString(ProfileKey(slot), JsonUtility.ToJson(profile));
        PlayerPrefs.Save();
        return true;
    }

    public bool LoadProfile(int slot)
    {
        if (!IsEditing || slot < 1 || slot > 3 || !HasProfile(slot)) return false;

        try
        {
            LayoutProfile profile = JsonUtility.FromJson<LayoutProfile>(
                PlayerPrefs.GetString(ProfileKey(slot), string.Empty));
            if (profile == null || profile.version != 1 || profile.items == null) return false;

            MobileHudLayoutItem[] items = GetComponentsInChildren<MobileHudLayoutItem>(true);
            int applied = 0;
            for (int i = 0; i < items.Length; i++)
            {
                MobileHudLayoutItem item = items[i];
                if (!item) continue;

                for (int j = 0; j < profile.items.Length; j++)
                {
                    LayoutEntry entry = profile.items[j];
                    if (entry == null || !string.Equals(entry.id, item.ElementId,
                        StringComparison.Ordinal)) continue;

                    if (item.ApplyLayout(entry.x, entry.y, entry.scale, entry.opacity))
                        applied++;
                    else
                        Debug.LogWarning("Ignored invalid HUD layout values for '" + entry.id + "'.", this);
                    break;
                }
            }

            return applied > 0;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("HUD layout profile could not be loaded: " + exception.Message);
            return false;
        }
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
