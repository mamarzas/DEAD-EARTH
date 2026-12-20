using UnityEngine;
using UnityEngine.UI;
using DeadEarth.App;
using DeadEarth.World;
using DeadEarth.Story;
using DeadEarth.Combat;
using DeadEarth.Progression;
using static DeadEarth.UI.FieldUI;

namespace DeadEarth.UI
{
    public sealed class TitleConsole : MonoBehaviour
    {
        [SerializeField] Texture2D keyArt, wordmark;
        [SerializeField] TextAsset communications;
        FieldUI ui;
        FieldAudio audioBus;
        GameFlowController Flow => GameFlowController.Instance;
        AdventureSaveSystem Save => AdventureSaveSystem.Instance;
        string section;
        readonly string[] names={"Ajax","Shadow","Medix","Blaze","Cypher","Eldraski","Airman","Sentry","Warden","Crow","Marlowe"};
        int person;

        void Awake()
        {
            GameRoot.Ensure();
            var cameraObject=new GameObject("Menu camera",typeof(Camera),typeof(AudioListener));
            cameraObject.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
            cameraObject.GetComponent<Camera>().backgroundColor=Color.black;
            ui=new FieldUI(transform);
            audioBus=new FieldAudio(gameObject,communications);
        }

        void Start(){Draw("home");}

        void Update()
        {
            if (Flow.State==GameFlowState.Loading) return;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) Draw(section=="home"?"exit":"home");
            else if (ui.Resize()) Draw(section);
        }

        void Draw(string page)
        {
            section=page;
            ui.Clear();
            audioBus.Stop();
            audioBus.UpdateVolume();
            audioBus.Score("Menu","Coast");
            Flow.GoTo(page=="settings"?GameFlowState.Settings:GameFlowState.MainMenu);
            ui.Cover(keyArt);

            if (page=="settings")
            {
                ui.Settings(()=>Draw("settings"),()=>Draw("home"));
                return;
            }

            if (page=="home")
            {
                DrawHome();
                return;
            }

            ui.Fill(0,0,ui.Width,ui.Height,Night);
            float x=ui.Width*.073f;
            void Entry(string title,float y,System.Action action,bool hot=false) =>
                ui.Action(title,x,y,337,52,()=>{audioBus.Fx("Confirm");action();},hot);
            void StartRun(){if (Save.CanContinue) Draw("new"); else Flow.StartNewGame();}

            if (page=="armory")
            {
                DrawArmory();
                return;
            }

            if (page=="files")
            {
                string who=names[person];
                DrawTextureCover(Resources.Load<Texture2D>("Art/Dossiers/"+who),ui.Width/2-513,34,1026,526);
                ui.Action(L("BACK","بازگشت"),x,606,216,66,()=>Draw("home"));
                ui.Action("<",ui.Width/2-146,606,85,66,()=>{person=(person+names.Length-1)%names.Length;Draw("files");});
                ui.Action(">",ui.Width/2+61,606,85,66,()=>{person=(person+1)%names.Length;Draw("files");});
                ui.Label((person+1)+" / "+names.Length,ui.Width/2-57,606,114,66,25,true);
                return;
            }

            ui.ImageAt(wordmark,x,74,431,82);
            Entry(L("BACK","بازگشت"),611,()=>Draw("home"));

            if (page=="chapters")
            {
                ui.Label(L("01   /   THE QUIET LANDING","فصل اول: فرود خاموش"),x,215,750,65,46);
                for(int i=0;i<3;i++)
                    ui.Label(CampaignContent.Missions[i].id+"    "+
                        L(new[]{"Shore Landing","Fog Forest","Forest Escape"}[i],CampaignContent.Missions[i].title),
                        x,311+45*i,720,45,30);
                if (Save.CanContinue && Save.Current.campaignChapter==1)
                    Entry(L("CONTINUE","ادامه"),495,Flow.ContinueGame,true);
                else if(!Save.NewerSavePresent)
                    Entry(L("START","شروع"),495,StartRun,true);
            }

            if (page=="archive")
            {
                var transcript=ui.Label("",x,421,862,155,29);
                ui.Label(L("ECHO ARCHIVE","آرشیو پژواک"),x,181,665,76,41);
                void Record(float y,string id,string title,string line)
                {
                    if (Save.HasDiscoveredTrace(id))
                        Entry(title,y,()=>{audioBus.Say(line);transcript.text=Format(audioBus.Caption);},true);
                    else
                        ui.Label(L("Signal not yet recovered","سیگنال هنوز پیدا نشده است"),x,y,615,60);
                }
                Record(275,"trace.coastal",L("COASTAL RELAY","رله ساحل"),"tape");
                Record(345,"trace.perimeter",L("PERIMETER","محدوده"),"dlg.trace.01");
            }

            if (page=="credits")
                ui.Label("DEAD-EARTH   /   mamarzas\nField adaptation: OpenAI Codex\nArt and original music: Red Bay Atelier\nEnglish synthetic voices: Kokoro-82M\nBarlow Condensed, Anton, Vazirmatn",
                    x,228,930,293,36);

            if (page=="new")
            {
                ui.Label(L("Replace this campaign and its checkpoints?","ذخیره بازی قبلی پاک شود؟"),x,233,872,103,36);
                Entry(L("REPLACE SAVE","شروع دوباره"),370,Flow.StartNewGame,true);
            }

            if (page=="exit")
            {
                ui.Label(L("Leave the field operation?","از عملیات خارج می‌شوید؟"),x,233,760,86,36);
                Entry(L("CONFIRM EXIT","تأیید خروج"),370,()=>Application.Quit(),true);
            }
        }

        void DrawHome()
        {
            float w=ui.Width;
            float h=ui.Height;
            ui.Fill(0,0,w,h,new Color(.008f,.018f,.03f,.66f));
            ui.Fill(0,0,6,h,Ember);
            ui.Fill(0,Mathf.Max(0,h-4),w,4,new Color(.92f,.26f,.095f,.78f));

            if(wordmark) ui.ImageAt(wordmark,52,23,294,60);
            ui.Label(L("TACTICAL SURVIVAL  /  FIELD COMMAND","بقای تاکتیکی  /  مرکز فرماندهی"),54,87,430,31,18);
            ui.Fill(w-355,31,304,42,new Color(.015f,.04f,.055f,.86f));
            ui.Label("OFFLINE  /  SOLO CAMPAIGN",w-340,31,278,42,17,true);

            float left=54;
            float menuW=318;
            ui.Label(L("COMMAND","فرماندهی"),left,137,menuW,31,20);
            ui.Fill(left,170,menuW,2,new Color(1f,1f,1f,.18f));

            bool canContinue=Save.CanContinue && Save.Current.campaignChapter==1;
            if (Save.NewerSavePresent)
            {
                ui.Fill(left,185,menuW,70,new Color(.34f,.08f,.045f,.9f));
                AddGlyph(null,MenuGlyphKind.Lock,left+17,203,34,34,Ember);
                ui.Label(L("SAVE FROM A NEWER BUILD","ذخیره مربوط به نسخه جدیدتر است"),left+63,190,menuW-77,58,18);
            }
            else
            {
                NavAction(canContinue?L("RESUME OPERATION","ادامه عملیات"):L("DEPLOY / NEW OPERATION","شروع عملیات"),
                    MenuGlyphKind.Target,left,186,menuW,72,
                    ()=>{audioBus.Fx("Confirm");if(canContinue)Flow.ContinueGame();else StartRunFromMenu();},true);
            }

            if(canContinue)
                ui.Action(L("START A NEW CAMPAIGN","شروع کمپین جدید"),left,263,menuW,40,()=>Draw("new"));
            float row=canContinue?312:267;
            NavAction(L("CAMPAIGN DOSSIER","پرونده مراحل"),MenuGlyphKind.Dossier,left,row,menuW,52,()=>{audioBus.Fx("Confirm");Draw("chapters");});
            NavAction(L("WEAPON ARMORY","اسلحه‌خانه"),MenuGlyphKind.Rifle,left,row+57,menuW,52,()=>{audioBus.Fx("Confirm");Draw("armory");});
            NavAction(L("SQUAD FILES","پرونده نیروها"),MenuGlyphKind.Signal,left,row+114,menuW,52,()=>{audioBus.Fx("Confirm");Draw("files");});
            NavAction(L("ECHO ARCHIVE","آرشیو پژواک"),MenuGlyphKind.Dossier,left,row+171,menuW,52,()=>{audioBus.Fx("Confirm");Draw("archive");});
            NavAction(L("SETTINGS","تنظیمات"),MenuGlyphKind.Settings,left,row+228,menuW,52,()=>{audioBus.Fx("Confirm");Draw("settings");});
            NavAction(L("CREDITS","عوامل"),MenuGlyphKind.Dossier,left,row+285,menuW,52,()=>{audioBus.Fx("Confirm");Draw("credits");});
            NavAction(L("EXIT GAME","خروج از بازی"),MenuGlyphKind.Exit,left,row+342,menuW,39,()=>{audioBus.Fx("Confirm");Draw("exit");});

            Texture2D ajax=Resources.Load<Texture2D>("Art/Dossiers/Ajax");
            ui.Fill(399,108,395,500,new Color(.015f,.035f,.052f,.58f));
            if(ajax) DrawTextureCover(ajax,402,110,389,494);
            ui.Fill(402,494,389,110,new Color(.008f,.018f,.028f,.88f));
            ui.Fill(402,494,4,110,Ember);
            ui.Label("AJAX",425,508,260,39,35);
            ui.Label(L("FIELD OPERATIVE  /  CALLSIGN 01","نیروی عملیاتی  /  شناسه ۰۱"),426,550,333,28,17);
            ui.Label(L("RED BAY  //  ISLAND THEATRE","خلیج سرخ  //  منطقه جزیره"),426,578,333,24,15);

            CampaignMission mission=CurrentMission();
            int completed=0;
            int total=mission!=null&&mission.objectiveIds!=null?mission.objectiveIds.Length:0;
            if(mission!=null&&mission.objectiveIds!=null)
                for(int i=0;i<mission.objectiveIds.Length;i++)
                    if(Contains(Save.Current.campaignObjectiveIds,mission.objectiveIds[i])) completed++;

            float rx=822;
            float rw=Mathf.Max(344,w-rx-54);
            ui.Fill(rx,108,rw,367,new Color(.018f,.043f,.061f,.9f));
            ui.Fill(rx,108,rw,4,Ember);
            ui.Label(L("ACTIVE OPERATION","عملیات فعال"),rx+25,130,rw-50,29,18);
            ui.Label(mission!=null?mission.id+"  /  "+L("CHAPTER "+mission.chapter,"فصل "+mission.chapter):"01-01",rx+25,170,rw-50,36,22);
            ui.Label(mission!=null?L("THE QUIET LANDING",mission.title):L("THE QUIET LANDING","فرود خاموش"),
                rx+25,211,rw-50,56,31);
            ui.Label(mission!=null?L("ISLAND OPERATIONS AREA",mission.location):L("RED BAY / SOUTH SHORE","خلیج سرخ / ساحل جنوبی"),
                rx+25,267,rw-50,31,18);
            ui.Label(L("OBJECTIVES SECURED","اهداف تکمیل‌شده"),rx+25,321,rw-50,28,17);
            ui.Label(completed+" / "+total,rx+25,351,90,32,20);
            ui.Fill(rx+25,392,rw-50,8,new Color(1,1,1,.13f));
            if(total>0&&completed>0)
                ui.Fill(rx+25,392,(rw-50)*completed/total,8,Ember);
            ui.Label(L("OFFLINE SAVE  /  LOCAL PROGRESS","ذخیره آفلاین  /  پیشرفت محلی"),rx+25,423,rw-50,26,15);

            ui.Fill(rx,493,rw,115,new Color(.018f,.043f,.061f,.9f));
            ui.Label(L("NEXT ARMORY REWARD","جایزه بعدی اسلحه‌خانه"),rx+25,507,rw-50,25,17);
            WeaponDefinition next=WeaponProgression.GetNextPrimaryUnlock(Save.Current);
            if(next!=null)
            {
                AddGlyph(null,MenuGlyphKind.Lock,rx+24,542,42,42,Ember);
                ui.Label(L(next.DisplayName,next.DisplayNameFa),rx+79,536,rw-105,32,24);
                CampaignMission unlockMission=FindMission(next.UnlockAfterMissionId);
                ui.Label(L("COMPLETE MISSION ","با تکمیل مأموریت ")+next.UnlockAfterMissionId+
                    (unlockMission!=null?"  /  "+L(unlockMission.title,unlockMission.title):""),
                    rx+79,568,rw-105,32,16);
            }
            else
            {
                ui.Label(L("ALL CURRENT WEAPONS UNLOCKED","تمام سلاح‌های فعلی آزاد شده‌اند"),
                    rx+25,544,rw-50,48,20);
            }
        }

        void StartRunFromMenu()
        {
            if(Save.CanContinue) Draw("new");
            else Flow.StartNewGame();
        }

        void DrawArmory()
        {
            float w=ui.Width;
            ui.Label(L("FIELD ARMORY","اسلحه‌خانه میدانی"),58,34,650,57,43);
            ui.Label(L("CAMPAIGN-GATED WEAPON CONTROL","باز شدن سلاح‌ها با پیشرفت کمپین"),60,91,650,28,17);
            ui.Action(L("BACK","بازگشت"),w-250,39,190,52,()=>Draw("home"));

            WeaponDefinition[] catalog=WeaponProgression.GetCatalog();
            ui.Fill(55,139,642,468,new Color(.018f,.043f,.061f,.88f));
            ui.Label(L("AVAILABLE WEAPON DATABASE","فهرست سلاح‌ها"),78,155,580,31,19);

            for(int i=0;i<catalog.Length;i++)
            {
                WeaponDefinition weapon=catalog[i];
                if(!weapon) continue;
                int col=i%2;
                int row=i/2;
                float cx=75+col*310;
                float cy=202+row*190;
                float cw=292;
                bool unlocked=WeaponProgression.IsUnlocked(weapon,Save.Current);
                bool selected=weapon.Slot==WeaponSlot.Primary && unlocked &&
                    WeaponProgression.GetSelectedPrimary(Save.Current,null)==weapon;
                ui.Fill(cx,cy,cw,170,selected?new Color(.16f,.075f,.045f,.94f):new Color(.03f,.065f,.083f,.92f));
                ui.Fill(cx,cy,4,170,unlocked?Ember:new Color(.37f,.42f,.44f,.9f));
                AddGlyph(null,weapon.Slot==WeaponSlot.Primary?MenuGlyphKind.Rifle:MenuGlyphKind.Sidearm,
                    cx+17,cy+18,51,51,unlocked?Frost:new Color(.57f,.62f,.64f));
                ui.Label(L(weapon.DisplayName,weapon.DisplayNameFa),cx+78,cy+19,cw-95,31,22);
                ui.Label(weapon.Slot==WeaponSlot.Primary?L("PRIMARY WEAPON","سلاح اصلی"):L("SIDEARM","سلاح کمری"),
                    cx+78,cy+51,cw-95,24,15);
                ui.Label(L("DMG ","آسیب ")+weapon.Damage.ToString("0")+
                    "    "+L("MAG ","خشاب ")+weapon.MagazineSize,
                    cx+18,cy+91,cw-36,26,16);

                if(unlocked)
                {
                    string badge=weapon.Slot==WeaponSlot.Sidearm?L("STANDARD ISSUE","تجهیزات اولیه"):
                        selected?L("EQUIPPED","مجهز شده"):L("UNLOCKED","آزاد شده");
                    ui.Label(badge,cx+18,cy+127,cw-36,25,16);
                    if(weapon.Slot==WeaponSlot.Primary && !selected)
                        ui.Action(L("EQUIP PRIMARY","انتخاب سلاح اصلی"),cx+143,cy+123,132,34,
                            ()=>{audioBus.Fx("Confirm");WeaponProgression.TrySelectPrimary(weapon.Id,Save.Current);Draw("armory");},true);
                }
                else
                {
                    ui.Label(L("LOCKED  /  COMPLETE ","قفل  /  تکمیل مأموریت ")+weapon.UnlockAfterMissionId,
                        cx+18,cy+126,cw-36,32,15);
                }
            }

            ui.Fill(725,139,Mathf.Max(390,w-780),468,new Color(.018f,.043f,.061f,.88f));
            WeaponDefinition active=WeaponProgression.GetSelectedPrimary(Save.Current,null);
            WeaponDefinition display=active?active:WeaponProgression.Find("K9");
            if(display)
            {
                ui.Label(L("CURRENT LOADOUT","تجهیزات فعلی"),752,157,430,31,19);
                AddGlyph(null,display.Slot==WeaponSlot.Primary?MenuGlyphKind.Rifle:MenuGlyphKind.Sidearm,
                    755,205,88,88,Ember);
                ui.Label(L(display.DisplayName,display.DisplayNameFa),855,205,310,40,29);
                ui.Label(display.Slot==WeaponSlot.Primary?L("PRIMARY SLOT","جایگاه سلاح اصلی"):L("SIDEARM SLOT","جایگاه سلاح کمری"),
                    855,246,310,25,16);
                ui.Label(L(display.Description,display.DescriptionFa),755,306,Mathf.Max(330,w-840),58,18);
                DrawStat(L("DAMAGE","قدرت آسیب"),display.Damage,60,755,377,Mathf.Max(330,w-840));
                DrawStat(L("RANGE","برد"),display.Range,120,755,431,Mathf.Max(330,w-840));
                DrawStat(L("FIRE RATE","سرعت آتش"),60f/Mathf.Max(.001f,display.SecondsPerShot),900,755,485,Mathf.Max(330,w-840));
                ui.Label(L("MAGAZINE  ","ظرفیت خشاب  ")+display.MagazineSize+
                    "     "+L("RELOAD  ","بارگذاری  ")+display.ReloadSeconds.ToString("0.0")+"s",
                    755,548,Mathf.Max(330,w-840),29,16);
            }

            WeaponDefinition next=WeaponProgression.GetNextPrimaryUnlock(Save.Current);
            if(next!=null)
            {
                ui.Label(L("NEXT REWARD: ","جایزه بعدی: ")+next.DisplayName+
                    L("  /  COMPLETE ","  /  تکمیل ")+next.UnlockAfterMissionId,
                    76,620,Mathf.Max(600,w-360),30,18);
            }
            else
            {
                ui.Label(L("ALL WEAPONS IN THE CURRENT BUILD ARE UNLOCKED","تمام سلاح‌های نسخه فعلی آزاد شده‌اند"),
                    76,620,Mathf.Max(600,w-360),30,18);
            }
        }

        void DrawStat(string title,float value,float maximum,float x,float y,float width)
        {
            ui.Label(title,x,y,150,25,15);
            ui.Label(value.ToString("0"),x+width-52,y,52,25,15,true);
            ui.Fill(x,y+29,width,6,new Color(1,1,1,.13f));
            ui.Fill(x,y+29,width*Mathf.Clamp01(value/Mathf.Max(1f,maximum)),6,Ember);
        }

        void NavAction(string title,MenuGlyphKind glyph,float x,float y,float width,float height,
            System.Action callback,bool hot=false)
        {
            var image=ui.Fill(x,y,width,height,hot?new Color(.72f,.16f,.075f,.97f):new Color(.012f,.04f,.06f,.86f));
            image.raycastTarget=true;
            image.name=title;
            var button=image.gameObject.AddComponent<Button>();
            button.targetGraphic=image;
            ColorBlock colors=button.colors;
            colors.normalColor=Color.white;
            colors.highlightedColor=new Color(1f,.82f,.75f,1f);
            colors.pressedColor=new Color(.73f,.73f,.73f,1f);
            button.colors=colors;

            var iconRect=new GameObject("Menu glyph",typeof(RectTransform),typeof(MenuGlyph)).GetComponent<RectTransform>();
            iconRect.SetParent(image.transform,false);
            iconRect.anchorMin=iconRect.anchorMax=new Vector2(.13f,.5f);
            iconRect.pivot=new Vector2(.5f,.5f);
            iconRect.sizeDelta=new Vector2(34,34);
            iconRect.anchoredPosition=Vector2.zero;
            var icon=iconRect.GetComponent<MenuGlyph>();
            icon.glyph=glyph;
            icon.color=hot?Frost:Ember;
            icon.raycastTarget=false;

            ui.Label(title,58,0,width-72,height,24,false,image.transform);
            button.onClick.AddListener(()=>{if(button&&button.isActiveAndEnabled)callback();});
        }

        void AddGlyph(Transform parent,MenuGlyphKind kind,float x,float y,float width,float height,Color tint)
        {
            var glyphRect=new GameObject("Menu glyph",typeof(RectTransform),typeof(MenuGlyph)).GetComponent<RectTransform>();
            glyphRect.SetParent(parent?parent:ui.Root,false);
            glyphRect.anchorMin=glyphRect.anchorMax=Vector2.up;
            glyphRect.pivot=Vector2.up;
            glyphRect.anchoredPosition=new Vector2(x,-y);
            glyphRect.sizeDelta=new Vector2(width,height);
            var icon=glyphRect.GetComponent<MenuGlyph>();
            icon.glyph=kind;
            icon.color=tint;
            icon.raycastTarget=false;
        }

        void DrawTextureCover(Texture2D texture,float x,float y,float width,float height)
        {
            if(!texture) return;
            RawImage image=ui.ImageAt(texture,x,y,width,height);
            float sourceAspect=(float)texture.width/Mathf.Max(1,texture.height);
            float targetAspect=width/Mathf.Max(1,height);
            if(sourceAspect>targetAspect)
            {
                float visible=targetAspect/sourceAspect;
                image.uvRect=new Rect((1f-visible)*.5f,0,visible,1);
            }
            else
            {
                float visible=sourceAspect/targetAspect;
                image.uvRect=new Rect(0,(1f-visible)*.5f,1,visible);
            }
        }

        CampaignMission CurrentMission()
        {
            return FindMission(Save.Current.campaignMissionId);
        }

        CampaignMission FindMission(string id)
        {
            for(int i=0;i<CampaignContent.Missions.Length;i++)
                if(CampaignContent.Missions[i].id==id) return CampaignContent.Missions[i];
            return CampaignContent.Missions.Length>0?CampaignContent.Missions[0]:null;
        }

        static bool Contains(string[] values,string value)
        {
            if(values==null||string.IsNullOrEmpty(value))return false;
            for(int i=0;i<values.Length;i++)if(values[i]==value)return true;
            return false;
        }
    }
}