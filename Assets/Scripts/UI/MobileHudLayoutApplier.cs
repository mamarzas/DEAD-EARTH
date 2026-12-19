using UnityEngine;
using DeadEarth.Settings;

namespace DeadEarth.UI
{
    /// <summary>Applies Android safe-area anchors and a mirrored left/right HUD preset.</summary>
    [DisallowMultipleComponent]
    public sealed class MobileHudLayoutApplier : MonoBehaviour
    {
        [Header("Canvas safe area")]
        [SerializeField] private RectTransform safeAreaRoot;

        [Header("HUD controls")]
        [SerializeField] private RectTransform movementStick;
        [SerializeField] private RectTransform lookPad;
        [SerializeField] private RectTransform fireButton;
        [SerializeField] private RectTransform aimButton;
        [SerializeField] private RectTransform reloadButton;
        [SerializeField] private RectTransform interactButton;

        [Header("Joystick sizing")]
        [SerializeField, Range(0.8f, 1.2f)] private float defaultJoystickScale = 1f;

        private Rect lastSafeArea;
        private Vector2 lastScreenSize;

        private void OnEnable()
        {
            if (GameSettingsService.Instance) GameSettingsService.Instance.Changed += OnSettingsChanged;
            ApplyAll();
        }

        private void OnDisable()
        {
            if (GameSettingsService.Instance) GameSettingsService.Instance.Changed -= OnSettingsChanged;
        }

        private void OnRectTransformDimensionsChange() => ApplySafeAreaIfChanged();

        private void OnSettingsChanged(GameSettingsData settings) => ApplyControlLayout(settings);

        private void ApplyAll()
        {
            ApplySafeArea();
            ApplyControlLayout(GameSettingsService.Instance ? GameSettingsService.Instance.Current : null);
        }

        private void ApplySafeAreaIfChanged()
        {
            if (!safeAreaRoot) return;
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            if (!safeAreaRoot || Screen.width <= 0 || Screen.height <= 0) return;
            Rect area = Screen.safeArea;
            safeAreaRoot.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safeAreaRoot.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safeAreaRoot.offsetMin = Vector2.zero;
            safeAreaRoot.offsetMax = Vector2.zero;
            lastSafeArea = area;
            lastScreenSize = new Vector2(Screen.width, Screen.height);
        }

        private void ApplyControlLayout(GameSettingsData settings)
        {
            bool leftHanded = settings != null && settings.leftHandedLayout;
            float joystickScale = settings != null ? settings.joystickScale : defaultJoystickScale;

            SetAnchor(movementStick, leftHanded ? new Vector2(0.87f, 0.18f) : new Vector2(0.13f, 0.18f));
            SetAnchor(lookPad, leftHanded ? new Vector2(0.28f, 0.48f) : new Vector2(0.72f, 0.48f));
            SetAnchor(fireButton, leftHanded ? new Vector2(0.12f, 0.23f) : new Vector2(0.88f, 0.23f));
            SetAnchor(aimButton, leftHanded ? new Vector2(0.27f, 0.22f) : new Vector2(0.73f, 0.22f));
            SetAnchor(reloadButton, leftHanded ? new Vector2(0.09f, 0.43f) : new Vector2(0.91f, 0.43f));
            SetAnchor(interactButton, leftHanded ? new Vector2(0.38f, 0.18f) : new Vector2(0.62f, 0.18f));

            if (movementStick) movementStick.localScale = Vector3.one * Mathf.Clamp(joystickScale, 0.8f, 1.2f);
        }

        private static void SetAnchor(RectTransform control, Vector2 anchor)
        {
            if (!control) return;
            control.anchorMin = anchor;
            control.anchorMax = anchor;
            control.anchoredPosition = Vector2.zero;
        }
    }
}