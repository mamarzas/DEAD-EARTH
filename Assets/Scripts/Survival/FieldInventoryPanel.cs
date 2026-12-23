using System.Text;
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

            toggle = MakeButton(root.transform, FieldUI.L("BAG", "کوله"), new Vector2(.88f, .12f), new Vector2(120, 54));
            toggle.onClick.AddListener(() => SetVisible(!visible));

            GameObject panel = new GameObject("Inventory Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(650, 500);
            panel.GetComponent<Image>().color = new Color(.025f, .045f, .06f, .96f);

            contents = MakeText(panel.transform, "Inventory Contents", new Vector2(.04f, .94f), new Vector2(.92f, .42f), 22);
            status = MakeText(panel.transform, "Survival Status", new Vector2(.04f, .50f), new Vector2(.92f, .12f), 18);
            Button close = MakeButton(panel.transform, FieldUI.L("CLOSE", "بستن"), new Vector2(.85f, .08f), new Vector2(130, 48));
            close.onClick.AddListener(() => SetVisible(false));
            Button water = MakeButton(panel.transform, FieldUI.L("USE WATER", "نوشیدن آب"), new Vector2(.20f, .08f), new Vector2(160, 48));
            water.onClick.AddListener(() => Use("water-ration"));
            Button food = MakeButton(panel.transform, FieldUI.L("USE FOOD", "مصرف غذا"), new Vector2(.43f, .08f), new Vector2(150, 48));
            food.onClick.AddListener(() => Use("food-ration"));
            Button med = MakeButton(panel.transform, FieldUI.L("USE MEDKIT", "کیت درمان"), new Vector2(.66f, .08f), new Vector2(160, 48));
            med.onClick.AddListener(() => Use("field-medkit"));
            Button bandage = MakeButton(panel.transform, FieldUI.L("BANDAGE", "بانداژ"), new Vector2(.20f, .20f), new Vector2(150, 44));
            bandage.onClick.AddListener(() => Use("bandage"));
            Button painkillers = MakeButton(panel.transform, FieldUI.L("PAINKILLER", "مسکن"), new Vector2(.45f, .20f), new Vector2(160, 44));
            painkillers.onClick.AddListener(() => Use("painkillers"));
            Button energy = MakeButton(panel.transform, FieldUI.L("ENERGY BAR", "نوار انرژی"), new Vector2(.70f, .20f), new Vector2(160, 44));
            energy.onClick.AddListener(() => Use("energy-bar"));
            Button nextWeapon = MakeButton(panel.transform, FieldUI.L("NEXT RIFLE", "سلاح بعدی"), new Vector2(.70f, .31f), new Vector2(160, 42));
            nextWeapon.onClick.AddListener(CyclePrimaryWeapon);
            panel.SetActive(false);
            panelObject = panel;
        }

        GameObject panelObject;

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

        static Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 size)
        {
            GameObject go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(.12f, .25f, .29f, .98f);
            Text text = MakeText(go.transform, label, new Vector2(.5f, .5f), size, 17);
            text.alignment = TextAnchor.MiddleCenter;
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
            StringBuilder builder = new StringBuilder();
            builder.AppendLine(FieldUI.L("FIELD INVENTORY", "کوله میدانی"));
            builder.AppendLine("Weight: " + actor.Inventory.TotalWeightKg.ToString("0.0") + " kg");
            if (actor.Weapon && actor.Weapon.CurrentWeapon)
                builder.AppendLine("Equipped: " + actor.Weapon.CurrentWeapon.DisplayName);
            foreach (InventorySlot slot in actor.Inventory.Slots)
                builder.AppendLine(slot.itemId + "   x" + slot.quantity);
            contents.text = builder.ToString();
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
