using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeadEarth.Inventory
{
    /// <summary>
    /// Small, short-lived pickup feedback inspired by mobile shooter HUDs.
    /// It stays near the upper-right safe area and never blocks gameplay input.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InventoryPickupToast : MonoBehaviour
    {
        private const int QueueLimit = 4;
        private readonly Queue<PickupNotice> queue = new Queue<PickupNotice>();
        private InventoryService inventory;
        private RectTransform stack;
        private bool processing;
        private Rect lastSafeArea;

        private struct PickupNotice
        {
            public string id;
            public int amount;
            public PickupNotice(string itemId, int count) { id = itemId; amount = count; }
        }

        public void Bind(InventoryService source)
        {
            if (inventory == source) return;
            if (inventory != null) inventory.ItemAdded -= OnItemAdded;
            inventory = source;
            if (inventory != null) inventory.ItemAdded += OnItemAdded;
            EnsureCanvas();
        }

        private void Update()\n        {\n            Rect safe = Screen.safeArea;\n            if (safe != lastSafeArea && stack != null) ApplySafeArea(safe);\n        }\n\n        private void ApplySafeArea(Rect safe)\n        {\n            lastSafeArea = safe;\n            float width = Mathf.Max(1f, Screen.width);\n            float height = Mathf.Max(1f, Screen.height);\n            Vector2 safeTopRight = new Vector2(safe.xMax / width, safe.yMax / height);\n            stack.anchorMin = safeTopRight;\n            stack.anchorMax = safeTopRight;\n            stack.anchoredPosition = new Vector2(-12f, -72f);\n        }\n\n        private void OnDestroy()
        {
            if (inventory != null) inventory.ItemAdded -= OnItemAdded;
        }

        private void OnItemAdded(string id, int amount)
        {
            if (queue.Count >= QueueLimit) queue.Dequeue();
            queue.Enqueue(new PickupNotice(id, amount));
            if (!processing) StartCoroutine(ProcessQueue());
        }

        private void EnsureCanvas()
        {
            if (stack != null) return;

            GameObject canvasObject = new GameObject("PickupFeedbackCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject stackObject = new GameObject("PickupToastStack", typeof(RectTransform), typeof(VerticalLayoutGroup));
            stackObject.transform.SetParent(canvasObject.transform, false);
            stack = stackObject.GetComponent<RectTransform>();
            stack.anchorMin = new Vector2(1f, 1f);
            stack.anchorMax = new Vector2(1f, 1f);
            stack.pivot = new Vector2(1f, 1f);
            ApplySafeArea(Screen.safeArea);
            stack.sizeDelta = new Vector2(270f, 240f);

            VerticalLayoutGroup layout = stackObject.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperRight;
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(0, 0, 0, 0);
        }

        private IEnumerator ProcessQueue()
        {
            processing = true;
            while (queue.Count > 0)
            {
                PickupNotice notice = queue.Dequeue();
                yield return ShowNotice(notice);
            }
            processing = false;
        }

        private IEnumerator ShowNotice(PickupNotice notice)
        {
            EnsureCanvas();

            ItemDefinition definition = null;
            bool hasDefinition = inventory != null && inventory.TryGetDefinition(notice.id, out definition);
            string title = hasDefinition && !string.IsNullOrWhiteSpace(definition.DisplayName)
                ? definition.DisplayName : Humanize(notice.id);

            GameObject card = new GameObject("PickupToast", typeof(RectTransform),
                typeof(Image), typeof(CanvasGroup), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            card.transform.SetParent(stack, false);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.sizeDelta = new Vector2(258f, 48f);

            Image background = card.GetComponent<Image>();
            background.color = new Color(0.055f, 0.075f, 0.082f, 0.86f);
            background.raycastTarget = false;

            LayoutElement element = card.GetComponent<LayoutElement>();
            element.preferredWidth = 258f;
            element.preferredHeight = 48f;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;

            HorizontalLayoutGroup row = card.GetComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(8, 10, 5, 5);
            row.spacing = 9f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = false;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            GameObject iconObject = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconObject.transform.SetParent(card.transform, false);
            Image icon = iconObject.GetComponent<Image>();
            icon.sprite = hasDefinition ? definition.Icon : null;
            icon.preserveAspect = true;
            icon.color = icon.sprite != null ? Color.white : new Color(0.73f, 0.77f, 0.72f, 0.9f);
            LayoutElement iconLayout = iconObject.GetComponent<LayoutElement>();
            iconLayout.preferredWidth = 34f;
            iconLayout.preferredHeight = 34f;

            GameObject textColumn = new GameObject("ItemText", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            textColumn.transform.SetParent(card.transform, false);
            LayoutElement textLayout = textColumn.GetComponent<LayoutElement>();
            textLayout.preferredWidth = 185f;
            textLayout.preferredHeight = 36f;
            textLayout.flexibleWidth = 0f;
            VerticalLayoutGroup textGroup = textColumn.GetComponent<VerticalLayoutGroup>();
            textGroup.spacing = 0f;
            textGroup.childAlignment = TextAnchor.MiddleLeft;
            textGroup.childControlWidth = true;
            textGroup.childControlHeight = true;
            textGroup.childForceExpandWidth = true;
            textGroup.childForceExpandHeight = false;

            Text nameText = MakeText("ItemName", title, 13, FontStyle.Bold, new Color(0.91f, 0.92f, 0.87f), textColumn.transform);
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            nameText.verticalOverflow = VerticalWrapMode.Truncate;
            Text amountText = MakeText("PickupAmount", "COLLECTED   +" + notice.amount, 10, FontStyle.Normal,
                new Color(0.62f, 0.75f, 0.71f), textColumn.transform);

            CanvasGroup group = card.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            yield return Fade(group, 0f, 1f, 0.16f);
            yield return new WaitForSecondsRealtime(1.35f);
            yield return Fade(group, 1f, 0f, 0.28f);
            Destroy(card);
        }

        private static Text MakeText(string objectName, string value, int size, FontStyle style, Color color, Transform parent)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            textLayout(textObject.GetComponent<LayoutElement>());
            return text;
        }

        private static void textLayout(LayoutElement layout)
        {
            layout.minHeight = 16f;
            layout.preferredHeight = 17f;
            layout.flexibleWidth = 1f;
        }

        private static IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && group != null)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            if (group != null) group.alpha = to;
        }

        private static string Humanize(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return "ITEM";
            string value = id.Replace('_', ' ').Replace('-', ' ').Trim();
            return value.ToUpperInvariant();
        }
    }
}
