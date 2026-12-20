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
            GameSettings.Load();
            var services = new GameObject("Offline services");
            services.AddComponent<AdventureSaveSystem>();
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
        public static readonly Color Ember = new Color(1f,.37f,.14f,.98f);
        public static readonly Color Frost = new Color(.91f,.94f,.95f);
        readonly RectTransform root;
        readonly Canvas canvas;
        readonly Font english, farsi;
        Rect safe;
        public float Width { get; private set; }
        public float Height { get; private set; }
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
            var rect=RectAt(image ? image.name : "Image fallback",x,y,w,h);
            var r=rect.gameObject.AddComponent<RawImage>();
            r.texture=image; r.raycastTarget=false;
            if (!image)
            {
                r.color=Color.clear;
                var fallback=rect.gameObject.AddComponent<Text>();
                fallback.font=Fa ? farsi : english;
                fallback.text=Format("DEAD-EARTH");
                fallback.color=Ember;
                fallback.alignment=TextAnchor.MiddleCenter;
                fallback.fontSize=Mathf.RoundToInt(Mathf.Min(42,h*.34f));
                fallback.resizeTextForBestFit=true;
                fallback.resizeTextMinSize=14;
                fallback.resizeTextMaxSize=fallback.fontSize;
                fallback.raycastTarget=false;
            }
            return r;
        }

        private static string IconGlyph(string icon)
        {
            switch (icon)
            {
                case "Resume": return ">>";
                case "Start": return "+";
                case "Chapters": return "01";
                case "Online": return "NET";
                case "Echo": return "E";
                case "Settings": return "*";
                case "Credits": return "i";
                case "Exit": return "X";
                default: return "•";
            }
        }

        public RawImage Mark(string icon,float x,float y,float size,Color color,Transform parent=null)
        {
            var rect=RectAt(icon,x,y,size,size,parent);
            var img=rect.gameObject.AddComponent<RawImage>();
            img.texture=Resources.Load<Texture2D>("Art/Marks/"+icon);
            img.color=color;img.raycastTarget=false;
            if (!img.texture)
            {
                img.color=Color.clear;
                var glyph=rect.gameObject.AddComponent<Text>();
                glyph.font=Fa ? farsi : english;
                glyph.text=IconGlyph(icon);
                glyph.color=color;
                glyph.alignment=TextAnchor.MiddleCenter;
                glyph.fontSize=Mathf.RoundToInt(size*.62f);
                glyph.resizeTextForBestFit=true;
                glyph.resizeTextMinSize=10;
                glyph.resizeTextMaxSize=glyph.fontSize;
                glyph.raycastTarget=false;
            }
            return img;
        }

        public void MenuEntry(string name,string icon,float x,float y,float width,float height,Action click,bool selected)
        {
            var button=Action(name,x,y,width,height,click,selected);
            var label=button.GetComponentInChildren<Text>();
            label.alignment=Fa?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
            label.color=selected?new Color(.038f,.055f,.075f):Frost;
            label.rectTransform.anchoredPosition=new Vector2(Fa?21:70,0);
            label.rectTransform.sizeDelta=new Vector2(width-90,height);
            Mark(icon,Fa?width-50:22,(height-25)*.5f,25,label.color,button.transform);
            if(!selected)button.image.color=new Color(.02f,.04f,.06f,.29f);
        }

        public void Cover(Texture image)
        {
            if (!image)
            {
                Fill(0,0,Width,Height,new Color(.018f,.035f,.055f,1f));
                Fill(0,Height-5,Width,5,Ember);
                Label(L("DEAD-EARTH  /  FIELD DISPLAY","دد اِرث  /  نمایشگر میدانی"),
                    54,Height*.72f,Width-108,72,30,true);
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
            label.fontSize=Fa ? Mathf.RoundToInt(size*.83f) : size;
            label.resizeTextForBestFit=true; label.resizeTextMinSize=13; label.resizeTextMaxSize=label.fontSize;
            label.raycastTarget=false; label.supportRichText=false;
            return label;
        }

        public static string Format(string text) => Fa ? Persian.Display(text) : text;

        public Button Action(string title,float x,float y,float w,float h,Action callback,bool hot=false,string icon=null)
        {
            var image=Fill(x,y,w,h,hot?Ember:Night);
            image.raycastTarget=true; image.name=title;
            var button=image.gameObject.AddComponent<Button>();
            button.targetGraphic=image;
            var colors=button.colors; colors.highlightedColor=new Color(.94f,.87f,.85f); colors.pressedColor=Color.gray;
            button.colors=colors;
            var caption=Label(title,12,0,w-24,h,Mathf.RoundToInt(Mathf.Min(31,h*.5f)),true,image.transform);
            if(hot)caption.color=new Color(.038f,.055f,.075f);
            if(icon!=null)
            {
                caption.enabled=false;
                float size=Mathf.Min(w,h)*.52f;
                Mark(icon,(w-size)*.5f,(h-size)*.5f,size,caption.color,image.transform);
            }
            button.onClick.AddListener(()=>{ if (button && button.isActiveAndEnabled) callback(); });
            return button;
        }

        public FieldPad Pad(string title,float x,float y,float w,float h,Action<bool> press=null,Action<Vector2> drag=null,bool clear=false,string icon=null)
        {
            var image=Fill(x,y,w,h,clear?Color.clear:new Color(.02f,.07f,.12f,.58f));
            image.raycastTarget=true;
            if(icon!=null)
            {
                float size=Mathf.Min(w,h)*.53f;
                Mark(icon,(w-size)*.5f,(h-size)*.5f,size,Frost,image.transform);
            }
            else if (!string.IsNullOrEmpty(title)) Label(title,3,0,w-6,h,23,true,image.transform);
            var pad=image.gameObject.AddComponent<FieldPad>();
            pad.Press=press; pad.Move=drag;
            return pad;
        }

        public void Settings(Action redraw,Action back)
        {
            Clear(); Fill(0,0,Width,Height,Night);
            Label(L("SETTINGS","تنظیمات"),88,31,600,77,56);
            var p=GameSettings.Current;
            void Change(Action apply){ apply();GameSettings.Save();redraw(); }
            void Row(int i,string name,Action apply)
            {
                float x=85+Mathf.FloorToInt(i/5f)*374;
                Action(name,x,133+(i%5)*87,356,76,()=>Change(apply));
            }
            float Level(float value)=>value>=.99f?0:Mathf.Min(1,Mathf.Round((value+.1f)*10)/10f);
            string Percent(float value)=>Mathf.RoundToInt(value*100)+"%";
            Row(0,L("Language: English","زبان: فارسی"),()=>p.language=Fa?"en":"fa");
            Row(1,L("Frame cap: ","نرخ فریم: ")+p.targetFrameRate,()=>p.targetFrameRate=p.targetFrameRate==30?60:30);
            string quality=new[]{L("Low","پایین"),L("Medium","متوسط"),L("High","بالا")}[p.qualityLevel];
            Row(2,L("Quality: ","کیفیت: ")+quality,()=>p.qualityLevel=(p.qualityLevel+1)%3);
            Row(3,p.leftHanded?L("Left handed","چپ دست"):L("Right handed","راست دست"),()=>p.leftHanded=!p.leftHanded);
            Row(4,p.subtitles?L("Subtitles: ","زیرنویس: ")+(p.subtitleSize+1):L("Subtitles off","بدون زیرنویس"),()=>{
                if(!p.subtitles){p.subtitles=true;p.subtitleSize=0;}
                else if(p.subtitleSize==2)p.subtitles=false;else p.subtitleSize++;
            });
            Row(5,L("Master: ","صدای اصلی: ")+Percent(p.masterVolume),()=>p.masterVolume=Level(p.masterVolume));
            Row(6,L("Music: ","موسیقی: ")+Percent(p.musicVolume),()=>p.musicVolume=Level(p.musicVolume));
            Row(7,L("Effects: ","افکت: ")+Percent(p.effectsVolume),()=>p.effectsVolume=Level(p.effectsVolume));
            Row(8,L("Voice: ","گفتگو: ")+Percent(p.voiceVolume),()=>p.voiceVolume=Level(p.voiceVolume));
            Row(9,L("Ambient: ","صدای محیط: ")+Percent(p.ambientVolume),()=>p.ambientVolume=Level(p.ambientVolume));
            Row(10,L("Camera: ","حساسیت دوربین: ")+Percent(p.lookSensitivity),()=>p.lookSensitivity=p.lookSensitivity>=2f?.4f:p.lookSensitivity+.2f);
            Row(11,L("ADS: ","نشانه‌گیری: ")+Percent(p.adsSensitivity),()=>p.adsSensitivity=p.adsSensitivity>=1.5f?.2f:p.adsSensitivity+.1f);
            Row(12,L("Vertical: ","عمودی: ")+Percent(p.verticalSensitivity),()=>p.verticalSensitivity=p.verticalSensitivity>=1.35f?.2f:p.verticalSensitivity+.1f);
            Row(13,L("Damping: ","نرمی: ")+Percent(p.smoothing),()=>p.smoothing=Level(p.smoothing));
            Row(14,p.invertLookY?L("Vertical: inverted","محور عمودی معکوس"):L("Vertical: normal","محور عمودی عادی"),()=>p.invertLookY=!p.invertLookY);
            Action(L("BACK","بازگشت"),85,581,300,62,back,true);
            Label(L("Tap a control to cycle its value. Changes save automatically.","برای تغییر، گزینه را لمس کنید. تنظیمات خودکار ذخیره می‌شوند."),424,581,753,62,25);
        }
    }
}