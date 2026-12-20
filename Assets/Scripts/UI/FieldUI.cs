using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DeadEarth.Settings;
using DeadEarth.App;
using DeadEarth.Story;
using DeadEarth.Input;

namespace DeadEarth.UI
{
    public static class GameRoot
    {
        public static void Ensure()
        {
            if (GameFlowController.Instance) return;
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
        }
    }

    // Positions are in an upper-left 720p safe-area coordinate system.
    public sealed class FieldUI
    {
        public static readonly Color Night = new Color(.023f,.047f,.074f,.86f);
        public static readonly Color Ember = new Color(.92f,.26f,.095f,.97f);
        public static readonly Color Frost = new Color(.91f,.94f,.95f);
        readonly RectTransform root;
        readonly Canvas canvas;
        readonly Font english, farsi;
        Rect safe;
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
            float scale = Mathf.Clamp(GameSettings.Current.uiScale, .9f, 1.05f);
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
            float uiScale = Mathf.Clamp(GameSettings.Current.uiScale,.9f,1.05f);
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

        public FieldPad Pad(string title,float x,float y,float w,float h,
            Action<bool> press=null,Action<Vector2> drag=null,bool clear=false,
            Action<int,bool> pointerPress=null)
        {
            var image=Fill(x,y,w,h,clear?Color.clear:new Color(.02f,.07f,.12f,.58f));
            image.raycastTarget=true;
            if (!string.IsNullOrEmpty(title)) Label(title,3,0,w-6,h,23,true,image.transform);
            var pad=image.gameObject.AddComponent<FieldPad>();
            pad.Press=press; pad.Move=drag; pad.PointerPress=pointerPress;
            pad.VisualFeedback = !clear && !string.IsNullOrEmpty(title);
            return pad;
        }

        public void Settings(Action redraw,Action back)
        {
            Clear(); Fill(0,0,Width,Height,Night);
            Label(L("SETTINGS","تنظیمات"),88,25,600,77,52);
            var p=GameSettings.Current;
            void Change(Action apply){ apply();GameSettings.Save();redraw(); }
            void Row(int i,string name,Action apply)
            {
                const int rowsPerColumn = 11;
                float x = 65 + Mathf.FloorToInt(i / (float)rowsPerColumn) * 585;
                float y = 112 + (i % rowsPerColumn) * 44;
                Action(name,x,y,550,40,()=>Change(apply));
            }

            Row(0,L("Language: English","زبان: فارسی"),()=>p.language=Fa?"en":"fa");
            Row(1,L("Master: ","صدای اصلی: ")+p.masterVolume.ToString("0.0"),()=>p.masterVolume=p.masterVolume>=.99f?0:p.masterVolume+.2f);
            Row(2,L("Music: ","موسیقی: ")+p.musicVolume.ToString("0.0"),()=>p.musicVolume=p.musicVolume>=.99f?0:p.musicVolume+.2f);
            Row(3,L("Effects: ","افکت: ")+p.effectsVolume.ToString("0.0"),()=>p.effectsVolume=p.effectsVolume>=.99f?0:p.effectsVolume+.2f);
            Row(4,L("Dialogue: ","گفت‌وگو: ")+p.dialogueVolume.ToString("0.0"),()=>p.dialogueVolume=p.dialogueVolume>=.99f?0:p.dialogueVolume+.2f);
            Row(5,L("Ambience: ","محیط: ")+p.ambienceVolume.ToString("0.0"),()=>p.ambienceVolume=p.ambienceVolume>=.99f?0:p.ambienceVolume+.2f);
            Row(6,L("Look sensitivity: ","حساسیت دوربین: ")+p.lookSensitivity.ToString("0.00"),()=>p.lookSensitivity=p.lookSensitivity>=.45f?.08f:p.lookSensitivity+.08f);
            Row(7,L("Aim sensitivity: ","حساسیت نشانه‌گیری: ")+p.aimSensitivityMultiplier.ToString("0.0"),()=>p.aimSensitivityMultiplier=p.aimSensitivityMultiplier>=1.4f?.2f:p.aimSensitivityMultiplier+.2f);
            Row(8,L("Frame cap: ","نرخ فریم: ")+p.targetFrameRate,()=>p.targetFrameRate=p.targetFrameRate==30?45:p.targetFrameRate==45?60:30);
            Row(9,L("Graphics: ","گرافیک: ")+p.graphicsPreset,()=>p.graphicsPreset=(GraphicsPreset)(((int)p.graphicsPreset+1)%3));
            Row(10,p.leftHandedLayout?L("Left-handed layout","چیدمان چپ‌دست"):L("Right-handed layout","چیدمان راست‌دست"),()=>p.leftHandedLayout=!p.leftHandedLayout);
            Row(11,p.subtitlesEnabled?L("Subtitles: ON","زیرنویس: روشن"):L("Subtitles: OFF","زیرنویس: خاموش"),()=>p.subtitlesEnabled=!p.subtitlesEnabled);
            Row(12,L("Subtitle size: ","اندازه زیرنویس: ")+(p.subtitleSize+1),()=>p.subtitleSize=(p.subtitleSize+1)%3);
            Row(13,p.invertLookY?L("Invert vertical look","معکوس‌کردن محور عمودی"):L("Normal vertical look","محور عمودی عادی"),()=>p.invertLookY=!p.invertLookY);
            Row(14,L("UI scale: ","اندازه رابط: ")+p.uiScale.ToString("0.0"),()=>p.uiScale=p.uiScale>=1.2f?.9f:p.uiScale+.1f);
            Row(15,L("Joystick size: ","اندازه دسته: ")+p.joystickScale.ToString("0.0"),()=>p.joystickScale=p.joystickScale>=1.15f?.8f:p.joystickScale+.1f);
            Row(16,L("Joystick dead zone: ","ناحیه مرده دسته: ")+p.joystickDeadZone.ToString("0.00"),()=>p.joystickDeadZone=p.joystickDeadZone>=.23f?.05f:p.joystickDeadZone+.05f);
            Row(17,p.reducedMotion?L("Reduced motion: ON","حرکت کمتر: روشن"):L("Reduced motion: OFF","حرکت کمتر: خاموش"),()=>p.reducedMotion=!p.reducedMotion);
            Row(18,L("Camera shake: ","لرزش دوربین: ")+p.cameraShake.ToString("0.0"),()=>p.cameraShake=p.cameraShake>=.9f?0:p.cameraShake+.25f);
            Row(19,L("Difficulty: ","درجه سختی: ")+p.difficulty,()=>p.difficulty=(GameDifficulty)(((int)p.difficulty+1)%3));
            Row(20,p.vibrationEnabled?L("Vibration: ON","لرزش گوشی: روشن"):L("Vibration: OFF","لرزش گوشی: خاموش"),()=>p.vibrationEnabled=!p.vibrationEnabled);
            Row(21,p.tutorialHints?L("Tutorial hints: ON","راهنمای بازی: روشن"):L("Tutorial hints: OFF","راهنمای بازی: خاموش"),()=>p.tutorialHints=!p.tutorialHints);
            Action(L("BACK","بازگشت"),65,616,300,52,back,true);
        }
    }
}