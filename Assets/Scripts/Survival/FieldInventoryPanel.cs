using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DeadEarth.Characters;
using DeadEarth.Combat;
using DeadEarth.Inventory;
using DeadEarth.Progression;
using DeadEarth.UI;

namespace DeadEarth.Survival
{
    /// <summary>Runtime mobile-safe inventory panel. I toggles on desktop; the button is touch accessible.</summary>
    public sealed class FieldInventoryPanel : MonoBehaviour
    {
        FieldActor actor;
        Canvas canvas;
        Text contents;
        Text status;
        Button toggle;
        bool visible;
        float noticeUntil;
        readonly List<Image> slotIcons = new List<Image>(24);
        readonly List<Text> slotLabels = new List<Text>(24);
        readonly List<Text> slotQuantities = new List<Text>(24);

        public void Bind(FieldActor owner)
        {
            actor = owner;
            Build();
            if (actor.Inventory) actor.Inventory.Changed += Refresh;
            SurvivalSystem survival = actor.GetComponent<SurvivalSystem>();
            if (survival)
            {
                survival.Changed += Refresh;
                survival.FieldEvent += OnFieldEvent;
            }
            Refresh();
            SetVisible(false);
        }

        void Build()
        {
            GameObject root = new GameObject("Field Inventory Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);

            toggle = MakeButton(root.transform, FieldUI.L("BAG", "کوله"), new Vector2(.88f, .12f), new Vector2(120, 54), "FieldCase");
            toggle.onClick.AddListener(() => SetVisible(!visible));

            GameObject panel = new GameObject("Inventory Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(650, 500);
            panel.GetComponent<Image>().color = MenuThemeTokens.WithAlpha(MenuThemeTokens.Panel, .97f);

            contents = MakeText(panel.transform, "Inventory Contents",
                new Vector2(.05f, .94f), new Vector2(585, 46), 20);
            BuildInventoryIconGrid(panel.transform);
            status = MakeText(panel.transform, "Survival Status",
                new Vector2(.05f, .44f), new Vector2(585, 48), 16);
            Button close = MakeButton(panel.transform, FieldUI.L("CLOSE", "بستن"), new Vector2(.85f, .08f), new Vector2(130, 48), null);
            close.onClick.AddListener(() => SetVisible(false));
            Button water = MakeButton(panel.transform, FieldUI.L("USE WATER", "نوشیدن آب"), new Vector2(.20f, .08f), new Vector2(160, 48), "WaterJerrycan");
            water.onClick.AddListener(() => Use("water-ration"));
            Button food = MakeButton(panel.transform, FieldUI.L("USE FOOD", "مصرف غذا"), new Vector2(.43f, .08f), new Vector2(150, 48), "FieldCase");
            food.onClick.AddListener(() => Use("food-ration"));
            Button med = MakeButton(panel.transform, FieldUI.L("USE MEDKIT", "کیت درمان"), new Vector2(.66f, .08f), new Vector2(160, 48), "MedicalCase");
            med.onClick.AddListener(() => Use("field-medkit"));
            Button bandage = MakeButton(panel.transform, FieldUI.L("BANDAGE", "بانداژ"), new Vector2(.20f, .20f), new Vector2(150, 44), "MedicalCase");
            bandage.onClick.AddListener(() => Use("bandage"));
            Button painkillers = MakeButton(panel.transform, FieldUI.L("PAINKILLER", "مسکن"), new Vector2(.45f, .20f), new Vector2(160, 44), "MedicalCase");
            painkillers.onClick.AddListener(() => Use("painkillers"));
            Button energy = MakeButton(panel.transform, FieldUI.L("ENERGY BAR", "نوار انرژی"), new Vector2(.70f, .20f), new Vector2(160, 44), "BatteryPack");
            energy.onClick.AddListener(() => Use("energy-bar"));
            Button nextWeapon = MakeButton(panel.transform, FieldUI.L("NEXT RIFLE", "سلاح بعدی"), new Vector2(.70f, .31f), new Vector2(160, 42), "AmmoCrate");
            nextWeapon.onClick.AddListener(CyclePrimaryWeapon);
            panel.SetActive(false);
            panelObject = panel;
        }

        GameObject panelObject;

        void BuildInventoryIconGrid(Transform parent)
        {
            GameObject gridObject = new GameObject("Inventory icon grid",
                typeof(RectTransform), typeof(GridLayoutGroup));
            gridObject.transform.SetParent(parent, false);
            RectTransform gridRect = gridObject.GetComponent<RectTransform>();
            gridRect.anchorMin = gridRect.anchorMax = new Vector2(.5f, .60f);
            gridRect.pivot = new Vector2(.5f, .5f);
            gridRect.anchoredPosition = Vector2.zero;
            gridRect.sizeDelta = new Vector2(582, 250);

            GridLayoutGroup layout = gridObject.GetComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(87, 57);
            layout.spacing = new Vector2(8, 5);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 6;
            layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            layout.startAxis = GridLayoutGroup.Axis.Horizontal;
            layout.childAlignment = TextAnchor.MiddleCenter;

            for (int i = 0; i < 24; i++)
            {
                GameObject cell = new GameObject("Inventory slot " + (i + 1),
                    typeof(RectTransform), typeof(Image));
                cell.transform.SetParent(gridObject.transform, false);
                Image plate = cell.GetComponent<Image>();
                plate.color = MenuThemeTokens.WithAlpha(MenuThemeTokens.Slate, .43f);
                plate.raycastTarget = false;

                RectTransform iconRect = new GameObject("Item icon",
                    typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                iconRect.SetParent(cell.transform, false);
                iconRect.anchorMin = iconRect.anchorMax = new Vector2(.5f, .78f);
                iconRect.pivot = new Vector2(.5f, .5f);
                iconRect.sizeDelta = new Vector2(30, 30);
                Image icon = iconRect.GetComponent<Image>();
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                slotIcons.Add(icon);

                Text label = MakeText(cell.transform, "Item label",
                    new Vector2(.5f, .31f), new Vector2(81, 15), 10);
                label.alignment = TextAnchor.MiddleCenter;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 8;
                slotLabels.Add(label);

                Text quantity = MakeText(cell.transform, "Item quantity",
                    new Vector2(.5f, .06f), new Vector2(81, 14), 11);
                quantity.alignment = TextAnchor.MiddleCenter;
                quantity.color = MenuThemeTokens.RescueOrange;
                slotQuantities.Add(quantity);
                cell.SetActive(false);
            }
        }

        static Text MakeText(Transform parent, string name, Vector2 anchor, Vector2 size, int fontSize)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(anchor.x, anchor.y);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            Text text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 size, string iconId = null)
        {
            GameObject go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = MenuThemeTokens.WithAlpha(MenuThemeTokens.Panel, .98f);
            Sprite iconSprite = string.IsNullOrEmpty(iconId) ? null : InventoryIconAtlas.Load(iconId);
            Text text = MakeText(go.transform, label, new Vector2(.5f, .5f), size, 17);
            text.alignment = TextAnchor.MiddleCenter;
            if (iconSprite)
            {
                RectTransform textRect = text.rectTransform;
                textRect.anchorMin = textRect.anchorMax = new Vector2(.59f, .5f);
                textRect.pivot = new Vector2(.5f, .5f);
                textRect.anchoredPosition = Vector2.zero;
                textRect.sizeDelta = new Vector2(size.x * .76f, size.y);

                RectTransform iconRect = new GameObject("Inventory action icon",
                    typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                iconRect.SetParent(go.transform, false);
                iconRect.anchorMin = iconRect.anchorMax = new Vector2(.19f, .5f);
                iconRect.pivot = new Vector2(.5f, .5f);
                iconRect.sizeDelta = new Vector2(30, 30);
                Image icon = iconRect.GetComponent<Image>();
                icon.sprite = iconSprite;
                icon.preserveAspect = true;
                icon.color = Color.white;
                icon.raycastTarget = false;
            }
            go.GetComponent<Button>().targetGraphic = go.GetComponent<Image>();
            return go.GetComponent<Button>();
        }

        void OnFieldEvent(string kind, string message) => ShowNotice(message);

        public void ShowNotice(string message)
        {
            if (!status) return;
            status.text = message;
            noticeUntil = Time.time + 5.5f;
        }

        void CyclePrimaryWeapon()
        {
            if (!actor || !AdventureSaveSystem.Instance) return;
            WeaponDefinition[] catalog = WeaponProgression.GetCatalog();
            string selectedId = AdventureSaveSystem.Instance.Current.selectedPrimaryWeaponId;
            int current = -1;
            var unlocked = new System.Collections.Generic.List<WeaponDefinition>();
            for (int i = 0; i < catalog.Length; i++)
            {
                WeaponDefinition candidate = catalog[i];
                if (!candidate || candidate.Slot != WeaponSlot.Primary ||
                    !WeaponProgression.IsUnlocked(candidate, AdventureSaveSystem.Instance.Current)) continue;
                if (candidate.Id == selectedId) current = unlocked.Count;
                unlocked.Add(candidate);
            }
            if (unlocked.Count == 0) return;
            WeaponDefinition next = unlocked[(current + 1) % unlocked.Count];
            if (WeaponProgression.TrySelectPrimary(next.Id, AdventureSaveSystem.Instance.Current))
            {
                actor.RefreshUnlockedWeapons();
                ShowNotice("EQUIPPED: " + next.DisplayName);
                Refresh();
            }
        }

        void Use(string id)
        {
            SurvivalSystem survival = actor ? actor.GetComponent<SurvivalSystem>() : null;
            if (survival && survival.Use(id)) Refresh();
        }

        void Refresh()
        {
            if (!actor || !contents) return;
            IReadOnlyList<InventorySlot> slots = actor.Inventory.Slots;
            StringBuilder builder = new StringBuilder();
            builder.Append(FieldUI.L("FIELD INVENTORY", "کوله میدانی"));
            builder.Append("   /   ").Append(slots.Count).Append(" / ").Append(actor.Inventory.Capacity);
            builder.Append("    /    ").Append(actor.Inventory.TotalWeightKg.ToString("0.0")).Append(" kg");
            if (actor.Weapon && actor.Weapon.CurrentWeapon)
                builder.AppendLine().Append(FieldUI.L("EQUIPPED: ", "سلاح: "))
                    .Append(actor.Weapon.CurrentWeapon.DisplayName);
            contents.text = FieldUI.Format(builder.ToString());

            for (int i = 0; i < slotIcons.Count; i++)
            {
                bool hasSlot = i < slots.Count;
                slotIcons[i].transform.parent.gameObject.SetActive(hasSlot);
                if (!hasSlot) continue;

                InventorySlot slot = slots[i];
                Sprite icon = InventoryIconAtlas.LoadForItem(slot.itemId);
                slotIcons[i].sprite = icon;
                slotIcons[i].enabled = icon != null;
                slotLabels[i].text = FieldUI.Format(slot.itemId.Replace("-", " ").ToUpperInvariant());
                slotQuantities[i].text = "x" + Mathf.Max(0, slot.quantity);
            }
            SurvivalSystem s = actor.GetComponent<SurvivalSystem>();
            if (s && status)
                status.text = "HYDRATION " + s.Hydration.ToString("0") + "%   |   FOOD " +
                    s.Nutrition.ToString("0") + "%\nFATIGUE " + s.Fatigue.ToString("0") +
                    "%   |   STRESS " + s.Stress.ToString("0") + "%";
        }

        void SetVisible(bool value)
        {
            visible = value;
            if (panelObject) panelObject.SetActive(value);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.I)) SetVisible(!visible);
            if (status && noticeUntil > 0f && Time.time >= noticeUntil)
            {
                noticeUntil = 0f;
                Refresh();
            }
        }

        void OnDestroy()
        {
            if (actor && actor.Inventory) actor.Inventory.Changed -= Refresh;
            SurvivalSystem s = actor ? actor.GetComponent<SurvivalSystem>() : null;
            if (s)
            {
                s.Changed -= Refresh;
                s.FieldEvent -= OnFieldEvent;
            }
        }
    }
}
