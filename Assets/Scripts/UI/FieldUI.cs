using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DeadEarth.Settings;
using DeadEarth.App;
using DeadEarth.Story;
using DeadEarth.Input;
using DeadEarth.Performance;

namespace DeadEarth.UI
{
    public static class GameRoot
    {
        public static void Ensure()
        {
            if (GameFlowController.Instance)
            {
                EnsureMobileRuntimeGovernor(GameFlowController.Instance.gameObject);
                return;
            }
            QualitySettings.vSyncCount = 0;
            var services = new GameObject("Offline services");
            services.AddComponent<AdventureSaveSystem>();
            services.AddComponent<GameSettingsService>();
            GameSettings.Load();
            services.AddComponent<GameFlowController>();
            services.AddComponent<CampaignDirector>();
            services.AddComponent<MobileInputService>().RoutedTouch = true;
            services.AddComponent<EventSystem>();
            services.AddComponent<StandaloneInputModule>();
            EnsureMobileRuntimeGovernor(services);
        }

        private static void EnsureMobileRuntimeGovernor(GameObject services)
        {
            if (Application.isMobilePlatform && services &&
                !services.GetComponent<MobileRuntimeBudgetGovernor>())
                services.AddComponent<MobileRuntimeBudgetGovernor>();
        }
    }

    // Positions are in an upper-left 720p safe-area coordinate system.
    public sealed class FieldUI
    {
        private static bool HighContrast => GameSettings.Current != null && GameSettings.Current.highContrastUI;
        public static Color Night => HighContrast
            ? new Color(.004f, .008f, .016f, .98f)
            : MenuThemeTokens.WithAlpha(MenuThemeTokens.Ink, .92f);
        public static Color Ember => HighContrast
            ? new Color(1f, .88f, .12f, 1f)
            : MenuThemeTokens.WithAlpha(MenuThemeTokens.RescueOrange, .97f);
        public static Color Frost => MenuThemeTokens.Bone;
        readonly RectTransform root;
        readonly Canvas canvas;
        readonly CanvasGroup rootGroup;
        readonly Font english, farsi;
        Rect safe;
        int settingsTab;
        bool confirmSettingsReset;
        public float Width { get; private set; }
        public float Height { get; private set; }
        public Transform Root => root;
        public static bool Fa => GameSettings.Current.language == "fa";
        public static string L(string en, string fa) => Fa ? fa : en;

        public FieldUI(Transform parent)
        {
            english = Resources.Load<Font>("Type/FieldText");
            farsi = Resources.Load<Font>("Type/Farsi");
            var go = new GameObject("Field display",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            go.transform.SetParent(parent,false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            root = new GameObject("Safe area",typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(go.transform,false);
            rootGroup = root.gameObject.AddComponent<CanvasGroup>();
            rootGroup.alpha = GameSettings.Current.uiOpacity;
            Resize();
        }

        public bool Resize()
        {
            Rect next = Screen.safeArea;
            if (next == safe || next.width <= 0 || next.height <= 0) return false;
            safe = next;
            canvas.scaleFactor = Mathf.Min(safe.width / 1280f, safe.height / 720f);
            Width = safe.width / canvas.scaleFactor;
            Height = safe.height / canvas.scaleFactor;
            root.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            root.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            root.offsetMin = root.offsetMax = Vector2.zero;
            return true;
        }

        public void Clear()
        {
            MobileInputService.Instance?.ResetInputs();
            for (int i = root.childCount-1; i >= 0; --i)
            {
                var go = root.GetChild(i).gameObject;
                go.SetActive(false);
                UnityEngine.Object.Destroy(go);
            }
        }

        RectTransform RectAt(string name,float x,float y,float w,float h,Transform parent=null)
        {
            bool rootElement = !parent;
            bool fullScreen = x <= 0.01f && y <= 0.01f &&
                w >= Width - 1f && h >= Height - 1f;
            float scale = Mathf.Clamp(GameSettings.Current.uiScale, .9f, 1.25f);
            if (!fullScreen)
            {
                if (rootElement)
                {
                    x += w * (1f - scale) * .5f;
                    y += h * (1f - scale) * .5f;
                }
                else
                {
                    x *= scale;
                    y *= scale;
                }
                w *= scale;
                h *= scale;
            }

            var view = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            view.SetParent(parent ? parent : root, false);
            view.anchorMin = view.anchorMax = view.pivot = Vector2.up;
            view.anchoredPosition = new Vector2(x,-y);
            view.sizeDelta = new Vector2(w,h);
            return view;
        }

        public Image Fill(float x,float y,float w,float h,Color color)
        {
            var panel=RectAt("Fill",x,y,w,h).gameObject.AddComponent<Image>();
            panel.color=color; panel.raycastTarget=false;
            return panel;
        }

        public RawImage ImageAt(Texture image,float x,float y,float w,float h)
        {
            var r=RectAt(image ? image.name : "Image",x,y,w,h).gameObject.AddComponent<RawImage>();
            r.texture=image; r.raycastTarget=false;
            return r;
        }

        public void Cover(Texture image)
        {
            if (!image)
            {
                Fill(0, 0, Width, Height, new Color(.018f, .035f, .055f, 1f));
                Fill(0, Height - 5, Width, 5, Ember);
                Label(L("NO SIGNAL  /  FIELD DISPLAY UNAVAILABLE",
                    "بدون سیگنال  /  تصویر محیط در دسترس نیست"), 54, Height * .72f,
                    Width - 108, 72, 26, true);
                return;
            }

            var r=ImageAt(image,0,0,Width,Height);
            float scale=(Width/Height)/((float)image.width/image.height);
            r.uvRect=scale>1 ? new Rect(0,1-1/scale,1,1/scale) : new Rect((1-scale)*.6f,0,scale,1);
        }

        public Text Label(string text, float x,float y,float w,float h,int size=28,bool center=false,Transform parent=null)
        {
            var label=RectAt("Label",x,y,w,h,parent).gameObject.AddComponent<Text>();
            label.font=Fa ? farsi : english;
            label.text=Format(text);
            label.color=Frost;
            label.alignment=center ? TextAnchor.MiddleCenter : Fa ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            float uiScale = Mathf.Clamp(GameSettings.Current.uiScale,.9f,1.25f);
            label.fontSize=Mathf.RoundToInt((Fa ? size*.83f : size) * uiScale);
            label.resizeTextForBestFit=true; label.resizeTextMinSize=13; label.resizeTextMaxSize=label.fontSize;
            label.raycastTarget=false; label.supportRichText=false;
            return label;
        }

        public static string Format(string text) => Fa ? Persian.Display(text) : text;

        public Button Action(string title,float x,float y,float w,float h,Action callback,bool hot=false)
        {
            var image=Fill(x,y,w,h,hot?Ember:Night);
            image.raycastTarget=true; image.name=title;
            var button=image.gameObject.AddComponent<Button>();
            button.targetGraphic=image;
            var colors=button.colors; colors.highlightedColor=new Color(.94f,.87f,.85f); colors.pressedColor=Color.gray;
            button.colors=colors;
            Label(title,12,0,w-24,h,Mathf.RoundToInt(Mathf.Min(31,h*.5f)),true,image.transform);
            button.onClick.AddListener(()=>{ if (button && button.isActiveAndEnabled) callback(); });
            return button;
        }

        public FieldPad Pad(string title,float x,float y,float w,float h,Action<bool> press=null,Action<Vector2> drag=null,bool clear=false)
        {
            var image=Fill(x,y,w,h,clear?Color.clear:new Color(.02f,.07f,.12f,.58f));
            image.raycastTarget=true;
            if (!string.IsNullOrEmpty(title)) Label(title,3,0,w-6,h,23,true,image.transform);
            var pad=image.gameObject.AddComponent<FieldPad>();
            pad.Press=press; pad.Move=drag;
            pad.VisualFeedback = !clear && !string.IsNullOrEmpty(title) && GameSettings.Current.touchFeedback;
            return pad;
        }

        /// <summary>Creates a vector-drawn circular touch pad with independent pointer handling.</summary>
        public FieldPad HudPad(string title, FieldHudGraphic.IconKind icon,
            float x, float y, float size, Action<bool> press = null,
            Action<Vector2> drag = null, bool joystick = false)
        {
            FieldHudGraphic graphic = RectAt("HUD " + title, x, y, size, size)
                .gameObject.AddComponent<FieldHudGraphic>();
            graphic.Configure(icon, joystick);

            FieldPad pad = graphic.gameObject.AddComponent<FieldPad>();
            pad.Press = held =>
            {
                if (!held) graphic.SetAnalog(Vector2.zero);
                press?.Invoke(held);
            };
            pad.Move = value =>
            {
                if (joystick) graphic.SetAnalog(value);
                drag?.Invoke(value);
            };
            pad.VisualFeedback = GameSettings.Current.touchFeedback;

            if (!string.IsNullOrEmpty(title))
                Label(title, 2, size * .70f, size - 4, size * .22f,
                    16, true, graphic.transform);
            return pad;
        }

        /// <summary>Creates an icon-first action button using the shared vector HUD graphic.</summary>
        public Button HudAction(string title, FieldHudGraphic.IconKind icon,
            float x, float y, float size, System.Action callback, bool hot = false)
        {
            FieldHudGraphic graphic = RectAt(title, x, y, size, size)
                .gameObject.AddComponent<FieldHudGraphic>();
            graphic.Configure(icon);

            Button button = graphic.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = hot ? Ember : Frost;
            colors.highlightedColor = Color.white;
            colors.pressedColor = Ember;
            colors.selectedColor = hot ? Ember : Frost;
            colors.disabledColor = new Color(.52f, .57f, .58f, .55f);
            button.colors = colors;

            if (!string.IsNullOrEmpty(title))
                Label(title, 2, size * .70f, size - 4, size * .22f,
                    16, true, graphic.transform);
            button.onClick.AddListener(() =>
            {
                if (button && button.isActiveAndEnabled) callback?.Invoke();
            });
            return button;
        }

        public FieldHudGraphic HudIcon(FieldHudGraphic.IconKind icon,
            float x, float y, float size, Transform parent = null)
        {
            FieldHudGraphic graphic = RectAt("HUD Icon " + icon, x, y, size, size, parent)
                .gameObject.AddComponent<FieldHudGraphic>();
            graphic.Configure(icon);
            graphic.raycastTarget = false;
            return graphic;
        }

        /// <summary>Health fill whose width is driven by the live HealthComponent value.</summary>
        public Image MeterFill(float x, float y, float width, float height,
            Color trackColor, Color fillColor, out float fullWidth)
        {
            Image track = Fill(x, y, width, height, trackColor);
            track.name = "Health meter track";
            track.raycastTarget = false;

            RectTransform fillRect = RectAt("Health meter fill", 4, 4,
                Mathf.Max(1f, width - 8f), Mathf.Max(1f, height - 8f), track.transform);
            Image fill = fillRect.gameObject.AddComponent<Image>();
            fill.color = fillColor;
            fill.raycastTarget = false;
            fullWidth = fillRect.sizeDelta.x;
            return fill;
        }

        public MobileHudLayoutController EnsureHudLayoutController()
        {
            MobileHudLayoutController controller = root.GetComponent<MobileHudLayoutController>();
            if (!controller) controller = root.gameObject.AddComponent<MobileHudLayoutController>();
            return controller;
        }

        public void MakeHudEditable(Component target, string elementId)
        {
            if (!target) return;
            MobileHudLayoutController controller = EnsureHudLayoutController();
            MobileHudLayoutItem item = target.GetComponent<MobileHudLayoutItem>();
            if (!item) item = target.gameObject.AddComponent<MobileHudLayoutItem>();
            item.Configure(controller, elementId);
        }

        public void Settings(Action redraw, Action back, Action editHud = null)
        {
            Clear();
            Texture2D settingsBackdrop = Resources.Load<Texture2D>(
                "Art/Environments/RedBay_MainMenu_Background");
            if (settingsBackdrop)
            {
                Cover(settingsBackdrop);
                Fill(0, 0, Width, Height,
                    MenuThemeTokens.WithAlpha(MenuThemeTokens.Ink, .68f));
            }
            else
            {
                Fill(0, 0, Width, Height, Night);
            }

            GameSettingsData p = GameSettings.Current;
            GameSettingsService service = GameSettingsService.Instance;
            float margin = Width < 900f ? 24f : Width < 1120f ? 32f : 48f;
            float gap = Width < 900f ? 16f : Width < 1120f ? 24f : 40f;
            float cardWidth = (Width - margin * 2f - gap) * .5f;
            float rightX = margin + cardWidth + gap;
            const float cardHeight = 106f;
            float[] rowY = { 176f, 294f, 412f, 530f };
            RectTransform ChildRect(Transform parent, string name, float x, float y, float w, float h)
            {
                var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(parent, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
                rect.anchoredPosition = new Vector2(x, -y);
                rect.sizeDelta = new Vector2(w, h);
                return rect;
            }

            void AddGlyph(Transform parent, MenuGlyphKind kind, float x, float y, float size, Color tint)
            {
                RectTransform holder = ChildRect(parent, "Settings icon", x, y, size, size);
                MenuGlyph icon = holder.gameObject.AddComponent<MenuGlyph>();
                icon.glyph = kind;
                icon.color = tint;
                icon.raycastTarget = false;
            }

            RectTransform CreateCard(string titleEn, string titleFa, MenuGlyphKind glyph,
                float x, float y, float w, float h)
            {
                RectTransform card = RectAt("Settings card", x, y, w, h);
                Image background = card.gameObject.AddComponent<Image>();
                background.color = MenuThemeTokens.WithAlpha(MenuThemeTokens.Panel, .96f);
                background.raycastTarget = false;

                RectTransform accent = ChildRect(card, "Accent", 0, 0, 4, h);
                Image accentImage = accent.gameObject.AddComponent<Image>();
                accentImage.color = Ember;
                accentImage.raycastTarget = false;

                bool compactCard = w < 400f;
                AddGlyph(card, glyph, compactCard ? 12 : 15, compactCard ? 17 : 13,
                    compactCard ? 24 : 30, Ember);
                Label(L(titleEn, titleFa), compactCard ? 48 : 55, 8,
                    Mathf.Max(110f, w - (compactCard ? 195f : 220f)), 36,
                    compactCard ? 15 : 20, false, card);
                return card;
            }

            void AttachCardButton(RectTransform card, System.Action callback)
            {
                Image image = card.GetComponent<Image>();
                image.raycastTarget = true;
                Button button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.ColorTint;
                Navigation navigation = button.navigation;
                navigation.mode = Navigation.Mode.None;
                button.navigation = navigation;
                button.onClick.AddListener(() => callback());
            }

            void AddSliderCard(string titleEn, string titleFa, MenuGlyphKind glyph,
                int column, int row, float value, float min, float max,
                System.Func<float, string> format, System.Action<float> apply)
            {
                float x = column == 0 ? margin : rightX;
                RectTransform card = CreateCard(titleEn, titleFa, glyph, x, rowY[row], cardWidth, cardHeight);
                Text valueText = Label(format(value), cardWidth - 142, 8, 118, 34,
                    cardWidth < 400f ? 16 : 19, true, card);

                RectTransform trackRect = ChildRect(card, "Slider track", 25, 68, cardWidth - 50, 18);
                Image trackImage = trackRect.gameObject.AddComponent<Image>();
                trackImage.color = MenuThemeTokens.WithAlpha(MenuThemeTokens.Ink, .98f);
                trackImage.raycastTarget = true;

                RectTransform fillRect = ChildRect(trackRect, "Slider fill", 0, 0,
                    cardWidth - 50, 18);
                fillRect.anchorMin = Vector2.zero;
                fillRect.anchorMax = Vector2.one;
                fillRect.pivot = new Vector2(0f, .5f);
                fillRect.offsetMin = Vector2.zero;
                fillRect.offsetMax = Vector2.zero;
                Image fillImage = fillRect.gameObject.AddComponent<Image>();
                fillImage.color = Ember;
                fillImage.raycastTarget = false;

                RectTransform handleArea = ChildRect(trackRect, "Slider handle area",
                    0, 5, cardWidth - 50, 28);
                RectTransform handleRect = ChildRect(handleArea, "Slider handle", 0, 0, 20, 0);
                handleRect.anchorMin = Vector2.zero;
                handleRect.anchorMax = Vector2.one;
                handleRect.pivot = new Vector2(.5f, .5f);
                handleRect.sizeDelta = new Vector2(20, 0);
                handleRect.anchoredPosition = Vector2.zero;
                Image handleImage = handleRect.gameObject.AddComponent<Image>();
                handleImage.color = Frost;
                handleImage.raycastTarget = true;

                Slider slider = trackRect.gameObject.AddComponent<Slider>();
                slider.targetGraphic = handleImage;
                slider.fillRect = fillRect;
                slider.handleRect = handleRect;
                slider.direction = Slider.Direction.LeftToRight;
                slider.minValue = min;
                slider.maxValue = max;
                slider.wholeNumbers = false;
                slider.navigation = new Navigation { mode = Navigation.Mode.None };
                slider.value = Mathf.Clamp(value, min, max);
                slider.onValueChanged.AddListener(v =>
                {
                    apply(v);
                    valueText.text = Format(format(v));
                });
            }

            void AddStateCard(string titleEn, string titleFa, MenuGlyphKind glyph,
                int column, int row, string state, System.Action callback)
            {
                float x = column == 0 ? margin : rightX;
                RectTransform card = CreateCard(titleEn, titleFa, glyph, x, rowY[row], cardWidth, cardHeight);
                RectTransform pill = ChildRect(card, "State indicator", cardWidth - 126, 54, 100, 34);
                Image pillImage = pill.gameObject.AddComponent<Image>();
                bool activeState = state == L("ON", "روشن") || state == L("LEFT", "چپ");
                pillImage.color = MenuThemeTokens.WithAlpha(
                    activeState ? MenuThemeTokens.Signal : MenuThemeTokens.Slate, .34f);
                pillImage.raycastTarget = false;
                Label(state, cardWidth - 124, 54, 96, 34, 16, true, card);
                AttachCardButton(card, callback);
            }

            void AddChoiceCard(string titleEn, string titleFa, MenuGlyphKind glyph,
                int column, int row, string state, System.Action callback)
            {
                float x = column == 0 ? margin : rightX;
                RectTransform card = CreateCard(titleEn, titleFa, glyph, x, rowY[row], cardWidth, cardHeight);
                RectTransform pill = ChildRect(card, "Choice indicator", cardWidth - 154, 54, 128, 34);
                Image pillImage = pill.gameObject.AddComponent<Image>();
                pillImage.color = MenuThemeTokens.WithAlpha(MenuThemeTokens.Olive, .36f);
                pillImage.raycastTarget = false;
                Label(state, cardWidth - 151, 54, 122, 34, 16, true, card);
                AttachCardButton(card, callback);
            }

            string[] compactEn = { "AUD", "GFX", "CTRL", "UI", "ACCESS", "GAME" };
            string[] compactFa = { "صدا", "گرافیک", "کنترل", "رابط", "دسترسی", "بازی" };

            void Tab(int index, string titleEn, string titleFa, MenuGlyphKind glyph)
            {
                float tabGap = 12f;
                const int tabCount = 6;
                float tabWidth = (Width - margin * 2f - tabGap * (tabCount - 1)) / tabCount;
                float x = margin + index * (tabWidth + tabGap);
                RectTransform tab = RectAt("Settings tab", x, 96, tabWidth, 58);
                Image background = tab.gameObject.AddComponent<Image>();
                bool selected = settingsTab == index;
                background.color = MenuThemeTokens.WithAlpha(
                    selected ? MenuThemeTokens.RescueOrange : MenuThemeTokens.Panel,
                    selected ? .24f : .90f);
                background.raycastTarget = true;
                Button button = tab.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                button.transition = Selectable.Transition.ColorTint;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                ColorBlock tabColors = button.colors;
                tabColors.normalColor = Color.white;
                tabColors.highlightedColor = MenuThemeTokens.WithAlpha(MenuThemeTokens.Bone, .28f);
                tabColors.pressedColor = MenuThemeTokens.WithAlpha(MenuThemeTokens.RescueOrange, .42f);
                button.colors = tabColors;
                button.onClick.AddListener(() =>
                {
                    settingsTab = index;
                    confirmSettingsReset = false;
                    redraw();
                });
                bool compactTabs = tabWidth < 150f;
                float iconSize = compactTabs ? 22f : 30f;
                float iconX = compactTabs ? 7f : 12f;
                float labelX = compactTabs ? 34f : 48f;
                string labelEn = compactTabs ? compactEn[index] : titleEn;
                string labelFa = compactTabs ? compactFa[index] : titleFa;
                AddGlyph(tab, glyph, iconX, compactTabs ? 18 : 14, iconSize,
                    selected ? MenuThemeTokens.Bone : MenuThemeTokens.Signal);
                Text title = Label(L(labelEn, labelFa), labelX, 0,
                    tabWidth - labelX - 5f, 58, compactTabs ? 12 : 17, false, tab);
                title.alignment = compactTabs ? TextAnchor.MiddleCenter :
                    Fa ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                RectTransform selectedEdge = ChildRect(tab, "Selected tab edge", 0, 55, tabWidth, 3);
                Image selectedEdgeImage = selectedEdge.gameObject.AddComponent<Image>();
                selectedEdgeImage.color = selected
                    ? MenuThemeTokens.RescueOrange
                    : MenuThemeTokens.WithAlpha(MenuThemeTokens.Signal, .18f);
                selectedEdgeImage.raycastTarget = false;
            }

            Label(L("FIELD SETTINGS", "تنظیمات میدان"), margin, 21, 700, 55, 42);
            Label(L("PERSONALIZE YOUR SURVIVAL EXPERIENCE",
                "تجربه بقا را مطابق سلیقه خودت تنظیم کن"), margin + 2, 67, 760, 23, 15);

            Tab(0, "AUDIO", "صدا", MenuGlyphKind.Audio);
            Tab(1, "GRAPHICS", "گرافیک", MenuGlyphKind.Display);
            Tab(2, "CONTROLS", "کنترل", MenuGlyphKind.Controls);
            Tab(3, "INTERFACE", "رابط کاربری", MenuGlyphKind.Interface);
            Tab(4, "ACCESSIBILITY", "دسترسی‌پذیری", MenuGlyphKind.Accessibility);
            Tab(5, "GAMEPLAY", "بازی", MenuGlyphKind.Gameplay);
            Fill(margin, 160, Width - margin * 2f, 1,
                MenuThemeTokens.WithAlpha(MenuThemeTokens.Signal, .22f));

            switch (settingsTab)
            {
                case 0:
                    AddSliderCard("Master volume", "صدای اصلی", MenuGlyphKind.Audio, 0, 0,
                        p.masterVolume, 0f, 1f, v => Mathf.RoundToInt(v * 100f) + "%",
                        v => { if (service) service.SetMasterVolume(v); else { p.masterVolume = v; GameSettings.Save(); } });
                    AddSliderCard("Music volume", "موسیقی", MenuGlyphKind.Audio, 1, 0,
                        p.musicVolume, 0f, 1f, v => Mathf.RoundToInt(v * 100f) + "%",
                        v => { if (service) service.SetMusicVolume(v); else { p.musicVolume = v; GameSettings.Save(); } });
                    AddSliderCard("Sound effects", "افکت‌های صوتی", MenuGlyphKind.Signal, 0, 1,
                        p.sfxVolume, 0f, 1f, v => Mathf.RoundToInt(v * 100f) + "%",
                        v => { if (service) service.SetSfxVolume(v); else { p.sfxVolume = v; GameSettings.Save(); } });
                    AddSliderCard("Ambient sound", "صدای محیط", MenuGlyphKind.Audio, 1, 1,
                        p.ambienceVolume, 0f, 1f, v => Mathf.RoundToInt(v * 100f) + "%",
                        v => { if (service) service.SetAmbienceVolume(v); else { p.ambienceVolume = v; GameSettings.Save(); } });
                    AddSliderCard("Dialogue volume", "صدای مکالمه", MenuGlyphKind.Radio, 0, 2,
                        p.dialogueVolume, 0f, 1f, v => Mathf.RoundToInt(v * 100f) + "%",
                        v => { if (service) service.SetDialogueVolume(v); else { p.dialogueVolume = v; GameSettings.Save(); } });
                    break;

                case 1:
                    string quality = p.graphicsPreset == GraphicsPreset.Performance
                        ? L("PERFORMANCE", "عملکرد")
                        : p.graphicsPreset == GraphicsPreset.Quality ? L("QUALITY", "کیفیت") : L("BALANCED", "متعادل");
                    AddChoiceCard("Graphics preset", "حالت گرافیک", MenuGlyphKind.Display, 0, 0, quality,
                        () => { if (service) service.SetGraphicsPreset((GraphicsPreset)(((int)p.graphicsPreset + 1) % 3)); else p.graphicsPreset = (GraphicsPreset)(((int)p.graphicsPreset + 1) % 3); redraw(); });
                    AddChoiceCard("Frame rate limit", "محدودیت فریم", MenuGlyphKind.Display, 1, 0,
                        p.targetFrameRate + " FPS",
                        () => { int next = p.targetFrameRate == 30 ? 45 : p.targetFrameRate == 45 ? 60 : 30; if (service) service.SetTargetFrameRate(next); else p.targetFrameRate = next; redraw(); });
                    break;

                case 2:
                    AddSliderCard("Camera look sensitivity", "سرعت چرخش دوربین", MenuGlyphKind.Compass, 0, 0,
                        p.lookSensitivity, .04f, .5f, v => (v / .16f).ToString("0.00") + "x",
                        v => { if (service) service.SetLookSensitivity(v); else { p.lookSensitivity = v; GameSettings.Save(); } });
                    AddSliderCard("Movement stick size", "اندازه دسته حرکت", MenuGlyphKind.Controls, 1, 0,
                        p.joystickScale, .8f, 1.2f, v => Mathf.RoundToInt(v * 100f) + "%",
                        v => { if (service) service.SetJoystickScale(v); else { p.joystickScale = v; GameSettings.Save(); } });
                    AddSliderCard("Joystick dead zone", "ناحیه مرده دسته", MenuGlyphKind.Target, 0, 1,
                        p.joystickDeadZone, .05f, .25f, v => Mathf.RoundToInt(v * 100f) + "%",
                        v => { if (service) service.SetJoystickDeadZone(v); else { p.joystickDeadZone = v; GameSettings.Save(); } });
                    AddStateCard("Invert vertical camera", "معکوس‌کردن محور عمودی", MenuGlyphKind.Compass, 1, 1,
                        p.invertLookY ? L("ON", "روشن") : L("OFF", "خاموش"),
                        () => { if (service) service.SetInvertLookY(!p.invertLookY); else { p.invertLookY = !p.invertLookY; GameSettings.Save(); } redraw(); });
                    AddStateCard("Left-handed layout", "چیدمان چپ‌دست", MenuGlyphKind.Controls, 0, 2,
                        p.leftHandedLayout ? L("LEFT", "چپ") : L("RIGHT", "راست"),
                        () => { if (service) service.SetLeftHandedLayout(!p.leftHandedLayout); else { p.leftHandedLayout = !p.leftHandedLayout; GameSettings.Save(); } redraw(); });
                    AddStateCard("Touch press feedback", "بازخورد لمس دکمه‌ها", MenuGlyphKind.Interact, 1, 2,
                        p.touchFeedback ? L("ON", "روشن") : L("OFF", "خاموش"),
                        () => { if (service) service.SetTouchFeedback(!p.touchFeedback); else { p.touchFeedback = !p.touchFeedback; GameSettings.Save(); } redraw(); });

                    if (editHud != null && Application.isMobilePlatform)
                    {
                        Button editButton = Action(L("CUSTOMIZE TOUCH HUD", "شخصی‌سازی دکمه‌های لمسی"),
                            margin, 535, Width - margin * 2f, 56, editHud, true);
                        editButton.gameObject.name = "Customize touch HUD";
                    }
                    break;

                case 3:
                    AddSliderCard("Interface scale", "اندازه رابط کاربری", MenuGlyphKind.Display, 0, 0,
                        p.uiScale, .9f, 1.25f, v => Mathf.RoundToInt(v * 100f) + "%",
                        v => { if (service) service.SetUiScale(v); else { p.uiScale = v; GameSettings.Save(); } });
                    AddSliderCard("Interface opacity", "شفافیت رابط کاربری", MenuGlyphKind.Interface, 1, 0,
                        p.uiOpacity, .55f, 1f, v => Mathf.RoundToInt(v * 100f) + "%",
                        v => {
                            if (service) service.SetUiOpacity(v);
                            else { p.uiOpacity = v; GameSettings.Save(); }
                            rootGroup.alpha = v;
                        });
                    AddStateCard("High-contrast interface", "رابط با کنتراست بالا", MenuGlyphKind.Accessibility, 0, 1,
                        p.highContrastUI ? L("ON", "روشن") : L("OFF", "خاموش"),
                        () => { if (service) service.SetHighContrastUI(!p.highContrastUI); else { p.highContrastUI = !p.highContrastUI; GameSettings.Save(); } redraw(); });
                    break;

                case 4:
                    AddStateCard("Subtitles", "زیرنویس", MenuGlyphKind.Archive, 0, 0,
                        p.subtitlesEnabled ? L("ON", "روشن") : L("OFF", "خاموش"),
                        () => { if (service) service.SetSubtitlesEnabled(!p.subtitlesEnabled); else { p.subtitlesEnabled = !p.subtitlesEnabled; GameSettings.Save(); } redraw(); });
                    AddChoiceCard("Subtitle size", "اندازه زیرنویس", MenuGlyphKind.Display, 1, 0,
                        L(new[] { "SMALL", "MEDIUM", "LARGE" }[Mathf.Clamp(p.subtitleSize, 0, 2)],
                          new[] { "کوچک", "متوسط", "بزرگ" }[Mathf.Clamp(p.subtitleSize, 0, 2)]),
                        () => { int next = (p.subtitleSize + 1) % 3; if (service) service.SetSubtitleSize(next); else { p.subtitleSize = next; GameSettings.Save(); } redraw(); });
                    AddStateCard("Reduced motion", "کاهش حرکت", MenuGlyphKind.Accessibility, 0, 1,
                        p.reducedMotion ? L("ON", "روشن") : L("OFF", "خاموش"),
                        () => { if (service) service.SetReducedMotion(!p.reducedMotion); else { p.reducedMotion = !p.reducedMotion; GameSettings.Save(); } redraw(); });
                    AddSliderCard("Camera shake", "لرزش دوربین", MenuGlyphKind.Compass, 1, 1,
                        p.cameraShake, 0f, 1f, v => Mathf.RoundToInt(v * 100f) + "%",
                        v => { if (service) service.SetCameraShake(v); else { p.cameraShake = v; GameSettings.Save(); } });
                    AddStateCard("Controller vibration", "لرزش گوشی", MenuGlyphKind.Signal, 0, 2,
                        p.vibrationEnabled ? L("ON", "روشن") : L("OFF", "خاموش"),
                        () => { if (service) service.SetVibrationEnabled(!p.vibrationEnabled); else { p.vibrationEnabled = !p.vibrationEnabled; GameSettings.Save(); } redraw(); });
                    AddStateCard("Speaker names", "نمایش نام گوینده", MenuGlyphKind.Personnel, 1, 2,
                        p.subtitleSpeakerNames ? L("ON", "روشن") : L("OFF", "خاموش"),
                        () => { if (service) service.SetSubtitleSpeakerNames(!p.subtitleSpeakerNames); else { p.subtitleSpeakerNames = !p.subtitleSpeakerNames; GameSettings.Save(); } redraw(); });
                    AddStateCard("Character portraits", "نمایش تصویر شخصیت", MenuGlyphKind.Personnel, 0, 3,
                        p.showCallerPortrait ? L("ON", "روشن") : L("OFF", "خاموش"),
                        () => { if (service) service.SetShowCallerPortrait(!p.showCallerPortrait); else { p.showCallerPortrait = !p.showCallerPortrait; GameSettings.Save(); } redraw(); });
                    AddSliderCard("Subtitle panel opacity", "شفافیت پس‌زمینه زیرنویس", MenuGlyphKind.Display, 1, 3,
                        p.subtitleBackgroundOpacity, .15f, 1f, v => Mathf.RoundToInt(v * 100f) + "%",
                        v => { if (service) service.SetSubtitleBackgroundOpacity(v); else { p.subtitleBackgroundOpacity = v; GameSettings.Save(); } });
                    break;

                default:
                    AddChoiceCard("Difficulty", "درجه سختی", MenuGlyphKind.Gameplay, 0, 0,
                        p.difficulty == GameDifficulty.Story ? L("STORY", "داستانی") :
                        p.difficulty == GameDifficulty.Tactical ? L("TACTICAL", "تاکتیکی") : L("STANDARD", "استاندارد"),
                        () => { GameDifficulty next = (GameDifficulty)(((int)p.difficulty + 1) % 3); if (service) service.SetDifficulty(next); else { p.difficulty = next; GameSettings.Save(); } redraw(); });
                    AddStateCard("Tutorial hints", "راهنمای آموزشی", MenuGlyphKind.Evidence, 1, 0,
                        p.tutorialHints ? L("ON", "روشن") : L("OFF", "خاموش"),
                        () => { if (service) service.SetTutorialHints(!p.tutorialHints); else { p.tutorialHints = !p.tutorialHints; GameSettings.Save(); } redraw(); });
                    AddChoiceCard("Language", "زبان", MenuGlyphKind.Signal, 0, 1,
                        p.language == "fa" ? "فارسی" : "ENGLISH",
                        () => { p.language = p.language == "fa" ? "en" : "fa"; if (service) service.SaveAndApply(); else GameSettings.Save(); redraw(); });
                    break;
            }

            Action(L("BACK", "بازگشت"), margin, Height - 66, 205, 50, () =>
            {
                confirmSettingsReset = false;
                back();
            }, true);

            string resetTitle = confirmSettingsReset
                ? L("CONFIRM RESET", "تأیید بازنشانی")
                : L("RESET ALL", "بازنشانی همه");
            Action(resetTitle, Width - margin - 222, Height - 66, 222, 50, () =>
            {
                if (!confirmSettingsReset)
                {
                    confirmSettingsReset = true;
                    redraw();
                    return;
                }

                if (service) service.ResetToDefaults();
                rootGroup.alpha = GameSettings.Current.uiOpacity;
                confirmSettingsReset = false;
                settingsTab = 0;
                redraw();
            });

            if (confirmSettingsReset)
            {
                Text warning = Label(L("All player settings will return to default values.",
                    "همه تنظیمات بازیکن به حالت پیش‌فرض برمی‌گردد."), 320, Height - 65,
                    Mathf.Max(250, Width - 590), 48, 17, true);
                warning.color = Ember;
            }
            else
            {
                Label(L("SAVED LOCALLY  /  CHANGES APPLY IMMEDIATELY",
                    "ذخیره محلی  /  تغییرات بلافاصله اعمال می‌شوند"),
                    320, Height - 65, Mathf.Max(250, Width - 590), 48, 15, true);
            }
        }
    }
}