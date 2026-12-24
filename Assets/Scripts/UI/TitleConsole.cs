using System.Collections;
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
        CommandCenterEnvironment commandCenter;
        GameFlowController Flow => GameFlowController.Instance;
        AdventureSaveSystem Save => AdventureSaveSystem.Instance;
        string section;
        readonly string[] names={"Ajax","Shadow","Medix","Blaze","Cypher","Eldraski","Airman","Sentry","Warden","Crow","Marlowe"};
        int person;
        bool openingSequenceActive;
        bool openingSkipRequested;
        bool briefingReplaceSave;

        void Awake()
        {
            GameRoot.Ensure();
            var cameraObject=new GameObject("Menu camera",typeof(Camera),typeof(AudioListener));
            cameraObject.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
            cameraObject.GetComponent<Camera>().backgroundColor=Color.black;
            commandCenter=cameraObject.AddComponent<CommandCenterEnvironment>();
            ui=new FieldUI(transform);
            audioBus=new FieldAudio(gameObject,communications);
        }

        const string OpeningSeenKey = "dead_earth_opening_v1";

        IEnumerator Start()
        {
            if (PlayerPrefs.GetInt(OpeningSeenKey, 0) == 0)
            {
                yield return PlayOpeningSequence();
                yield return PlayCommandCenterArrival();
            }

            Draw("home");
        }

        IEnumerator ReplayOpeningRoutine()
        {
            yield return PlayOpeningSequence();
            yield return PlayCommandCenterArrival();
            Draw("home");
        }

        IEnumerator PlayCommandCenterArrival()
        {
            openingSequenceActive = true;
            openingSkipRequested = false;
            Flow.GoTo(GameFlowState.Intro);
            ui.Clear();
            Texture2D vista = Resources.Load<Texture2D>("Art/RedBay");
            ui.Cover(vista);
            Image veil = ui.Fill(0, 0, ui.Width, ui.Height,
                new Color(.003f, .012f, .022f, .28f));
            RawImage vistaImage = ui.Root.childCount > 0
                ? ui.Root.GetChild(0).GetComponent<RawImage>() : null;

            const float duration = 2.8f;
            Coroutine cameraMove = commandCenter
                ? StartCoroutine(commandCenter.EnterFromVista(duration)) : null;
            float elapsed = 0f;
            while (elapsed < duration && !openingSkipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t * (3f - 2f * t);
                if (vistaImage) vistaImage.color = new Color(1f, 1f, 1f, 1f - eased);
                if (veil) veil.color = new Color(.003f, .012f, .022f, .28f * (1f - eased));
                yield return null;
            }

            if (cameraMove != null && openingSkipRequested)
            {
                StopCoroutine(cameraMove);
                if (commandCenter) commandCenter.SnapToHome();
            }
            else if (cameraMove != null)
            {
                yield return cameraMove;
            }

            ui.Clear();
            openingSequenceActive = false;
            Flow.GoTo(GameFlowState.MainMenu);
        }

        IEnumerator PlayOpeningSequence()
        {
            openingSequenceActive = true;
            openingSkipRequested = false;
            Flow.GoTo(GameFlowState.Intro);
            audioBus.UpdateVolume();
            audioBus.Score("Three_Impulses", "Coast");

            string[] headings =
            {
                L("RED BAY  /  SOUTH SHORE", "خلیج سرخ  /  ساحل جنوبی"),
                L("THE EMPTY REGISTER", "دفتر خالی"),
                L("THREE KNOCKS  /  COASTAL SHELTER", "سه ضربه  /  پناهگاه ساحلی")
            };
            string[] reports =
            {
                L("A HELICOPTER CRASH  /  THE EVACUATION RECORD IS IN QUESTION", 
                    "سقوط بالگرد  /  گزارش تخلیه زیر سؤال می‌رود"),
                L("Each recovered page turns erased names from a statistic into people.",
                    "هر صفحه بازیابی‌شده، نام‌های حذف‌شده را از یک آمار به انسان‌هایی واقعی تبدیل می‌کند."),
                L("Three knocks began as a human emergency pattern from a coastal shelter. The network repeats it through audio reconstructions, stripping away its meaning.",
                    "سه ضربه، الگوی اضطراری انسان‌ها در یک پناهگاه ساحلی بود. شبکه آن را در بازسازی‌های صوتی تکرار می‌کند و معنای انسانی‌اش را می‌رباید.")
            };

            bool skipped = false;
            for (int i = 0; i < headings.Length; i++)
            {
                audioBus.Fx(i == 0 ? "Radio" : i == 1 ? "Interference" : "Alert");
                ui.Clear();
                ui.Cover(keyArt);
                ui.Fill(0, 0, ui.Width, ui.Height, new Color(.003f, .012f, .022f, .80f));
                ui.Fill(0, 0, ui.Width, 5, Ember);
                if (wordmark) ui.ImageAt(wordmark, 54, 28, 286, 58);
                else ui.Label("DEAD-EARTH", 54, 38, 286, 34, 22);
                ui.Label(L("RESTRICTED CHANNEL  /  INCIDENT FILE  00" + (i + 1),
                    "کانال محرمانه  /  پرونده حادثه  ۰۰" + (i + 1)),
                    54, 92, ui.Width - 108, 28, 15, true);
                ui.Label(headings[i], 70, ui.Height * .37f,
                    ui.Width - 140, 72, 34, true);
                ui.Label(reports[i], ui.Width * .15f, ui.Height * .49f,
                    ui.Width * .70f, 112, 24, true);
                ui.Fill(54, ui.Height - 20, (ui.Width - 108) * (i + 1f) / headings.Length,
                    2, Ember);

                bool advance = false;
                float buttonY = Mathf.Max(440f, ui.Height - 105f);
                ui.Action(L(i == headings.Length - 1 ? "ENTER THE FIELD" : "CONTINUE",
                    i == headings.Length - 1 ? "ورود به میدان" : "ادامه"),
                    ui.Width * .5f - 150f, buttonY, 300f, 58f,
                    () => advance = true, true);
                ui.Action(L("SKIP INTRO", "رد کردن مقدمه"),
                    ui.Width - 230f, 34f, 176f, 42f,
                    () => { skipped = true; advance = true; });

                yield return new WaitUntil(() => advance || openingSkipRequested);
                if (skipped || openingSkipRequested) break;
            }

            PlayerPrefs.SetInt(OpeningSeenKey, 1);
            PlayerPrefs.Save();
            openingSequenceActive = false;
            Flow.GoTo(GameFlowState.MainMenu);
        }

        void Update()
        {
            if (openingSequenceActive)
            {
                if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) openingSkipRequested = true;
                return;
            }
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
            audioBus.Score("Three_Impulses","Coast");
            Flow.GoTo(page=="settings"?GameFlowState.Settings:GameFlowState.MainMenu);
            if (page!="home" && page!="briefing") ui.Cover(keyArt);

            if (page=="settings")
            {
                ui.Settings(()=>Draw("settings"),()=>Draw("home"));
                MenuAtmosphere.Draw(ui,page);
                return;
            }

            if (page=="home")
            {
                DrawHome();
                MenuAtmosphere.Draw(ui,page);
                return;
            }

            if (page=="briefing")
            {
                DrawOperationBriefing();
                MenuAtmosphere.Draw(ui,page);
                return;
            }

            ui.Fill(0,0,ui.Width,ui.Height,Night);
            MenuAtmosphere.Draw(ui,page);
            float x=ui.Width*.073f;
            void Entry(string title,float y,System.Action action,bool hot=false) =>
                ui.Action(title,x,y,337,52,()=>{audioBus.Fx("Confirm");action();},hot);
            if (page=="armory")
            {
                DrawArmory();
                return;
            }

            if (page=="files")
            {
                string who=names[person];
                DrawTextureCover(LoadDossierArt(who),ui.Width/2-513,34,1026,526);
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
                DrawCampaignDossier();
                return;
            }

            if (page=="archive")
            {
                var transcript=ui.Label("",x,421,690,155,27);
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

                Texture2D device=Resources.Load<Texture2D>("Art/Campaign/EchoTraceDevice");
                DrawTextureCover(device,ui.Width-520,205,440,320);
                ui.Fill(ui.Width-520,468,440,57,new Color(.008f,.018f,.028f,.88f));
                ui.Label(L("ECHO TRACE  /  FIELD RECORDER","رد پژواک  /  ثبت‌کننده میدانی"),
                    ui.Width-500,475,400,40,18);
            }

            if (page=="credits")
                ui.Label("DEAD-EARTH   /   mamarzas\nField adaptation: OpenAI Codex\nArt and original music: Red Bay Atelier\nEnglish synthetic voices: Kokoro-82M\nBarlow Condensed, Anton, Vazirmatn",
                    x,228,930,293,36);

            if (page=="new")
            {
                ui.Label(L("Replace this campaign and its checkpoints?","ذخیره بازی قبلی پاک شود؟"),x,233,872,103,36);
                Entry(L("REVIEW NEW OPERATION","بررسی عملیات جدید"),370,
                    ()=>{briefingReplaceSave=true;Draw("briefing");},true);
            }

            if (page=="exit")
            {
                ui.Label(L("Leave the field operation?","از عملیات خارج می‌شوید؟"),x,233,760,86,36);
                Entry(L("CONFIRM EXIT","تأیید خروج"),370,()=>Application.Quit(),true);
            }
        }

        Texture2D LoadDossierArt(string dossier)
        {
            Texture2D portrait=Resources.Load<Texture2D>("Art/Dossiers/"+dossier);
            if(portrait) return portrait;

            string campaignAsset=null;
            switch(dossier)
            {
                case "Ajax": campaignAsset="AjaxField"; break;
                case "Shadow": campaignAsset="ShadowRecon"; break;
                case "Eldraski": campaignAsset="EldraskiLab"; break;
                case "Cypher": campaignAsset="CypherRadio"; break;
                case "Sentry":
                case "Warden": campaignAsset="EnemyPatrol"; break;
            }
            return string.IsNullOrEmpty(campaignAsset)
                ? null
                : Resources.Load<Texture2D>("Art/Campaign/"+campaignAsset);
        }

        void DrawCampaignDossier()
        {
            float width=ui.Width;
            string[] art={"AjaxField","CoastToForest","Blacksite","CypherRadio","DispersalCore"};
            string[] titleEn={"THE QUIET LANDING","FOGLINE","BLACK SITE","BROKEN COMMAND","LAST SIGNAL"};
            string[] titleFa={"فرود خاموش","خط مه","حریم سیاه","فرمان شکسته","آخرین سیگنال"};
            string[] missionEn={
                "01-01 Shore Landing  /  01-02 Fog Forest  /  01-03 Forest Escape",
                "02-01 Ridge Rally  /  02-02 Silent Convoy  /  02-03 Relay Station",
                "03-01 Perimeter  /  03-02 Ash Archive  /  03-03 The Witness",
                "04-01 Broken Command  /  04-02 Shadow Signal  /  04-03 Crow's Tribunal",
                "05-01 Core Descent  /  05-02 Last Transmission  /  05-03 Last Signal"
            };
            string[] missionFa={
                "ساحل فرود  /  جنگل مه‌آلود  /  فرار از جنگل",
                "خط مه  /  کاروان خاموش  /  ایستگاه تکرارگر",
                "حریم سیاه  /  آرشیو خاکستر  /  شاهد",
                "فرمان شکسته  /  سیگنال سایه  /  دادگاه کرو",
                "نزول به هسته  /  آخرین مخابره  /  آخرین سیگنال"
            };

            ui.Fill(0,0,width,ui.Height,new Color(.006f,.016f,.026f,.94f));
            ui.Label(L("CAMPAIGN DOSSIER","پرونده کمپین"),52,24,740,52,38);
            ui.Label(L("5 CHAPTERS  /  15 AUTHORED MISSIONS","۵ فصل  /  ۱۵ مأموریت طراحی‌شده"),
                55,77,760,28,17);
            ui.Label(L("THE OFFICIAL RECORD IS INCOMPLETE  /  VERIFY EVERY TRACE",
                "گزارش رسمی ناقص است  /  هر رد را بررسی کنید"),55,101,760,17,12);
            ui.Action(L("BACK","بازگشت"),width-235,31,180,46,()=>Draw("home"));

            float gap=14f;
            float cardWidth=(width-116f-gap)*.5f;
            float cardHeight=158f;
            for(int chapter=1;chapter<=5;chapter++)
            {
                int index=chapter-1;
                int column=index%2;
                int row=index/2;
                float x=52f+column*(cardWidth+gap);
                float y=122f+row*171f;
                ui.Fill(x,y,cardWidth,cardHeight,new Color(.018f,.043f,.061f,.94f));
                ui.Fill(x,y,4,cardHeight,chapter==1?Ember:new Color(.24f,.34f,.39f,.8f));

                Texture2D image=Resources.Load<Texture2D>("Art/Campaign/"+art[index]);
                DrawTextureCover(image,x+9,y+8,166,142);
                ui.Fill(x+9,y+112,166,38,new Color(.006f,.016f,.026f,.82f));
                ui.Label("CHAPTER 0"+chapter,x+20,y+115,145,30,14,true);

                ui.Label(L(titleEn[index],titleFa[index]),x+190,y+12,cardWidth-208,31,23);
                string status=chapter==1
                    ?L("PLAYABLE  /  3 MISSIONS","قابل بازی  /  ۳ مأموریت")
                    :L("IN DEVELOPMENT  /  ART PREVIEW ONLY","در دست ساخت  /  فقط پیش‌نمایش هنری");
                ui.Label(status,x+192,y+48,cardWidth-210,24,15,chapter==1);
                ui.Label(L(missionEn[index],missionFa[index]),x+192,y+78,cardWidth-212,66,15);
            }

            ui.Label(L("Only Chapter 01 is currently playable. Chapters 02–05 are story and art previews.",
                "در حال حاضر فقط فصل اول قابل بازی است؛ فصل‌های ۲ تا ۵ پیش‌نمایش داستان و تصویر هستند."),
                54,646,width-340,34,16);
            if(Save.NewerSavePresent)
                ui.Label(L("SAVE FROM A NEWER BUILD","ذخیره مربوط به نسخه جدیدتر است"),width-270,646,220,34,15);
            else
                ui.Action(L(Save.CanContinue&&Save.Current.campaignChapter==1?"CONTINUE CHAPTER 01":"DEPLOY CHAPTER 01",
                    Save.CanContinue&&Save.Current.campaignChapter==1?"ادامه فصل اول":"شروع فصل اول"),
                    width-270,642,216,44,()=>{if(Save.CanContinue&&Save.Current.campaignChapter==1)Flow.ContinueGame();else if(Save.CanContinue)Draw("new");else Flow.StartNewGame();},true);
        }

        void DrawHome()
        {
            float w=ui.Width;
            float h=ui.Height;
            ui.Fill(0,0,w,h,new Color(.008f,.018f,.03f,.66f));
            ui.Fill(0,0,6,h,Ember);
            ui.Fill(0,Mathf.Max(0,h-4),w,4,new Color(.92f,.26f,.095f,.78f));

            if(wordmark) ui.ImageAt(wordmark,52,23,294,60);
            ui.Label(L("SURVIVAL THRILLER  /  FIELD COMMAND","تریلر بقا  /  مرکز فرماندهی"),54,87,430,31,18);
            ui.Fill(w-355,31,304,42,new Color(.015f,.04f,.055f,.86f));
            ui.Label("OFFLINE  /  RED BAY QUARANTINE",w-340,31,278,42,16,true);
            ui.Action(L("REPLAY OPENING","پخش دوباره مقدمه"),
                w-250,78,196,27,()=>StartCoroutine(ReplayOpeningRoutine()));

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

            Texture2D ajax=LoadDossierArt("Ajax");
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
            ui.Label(mission!=null?(Fa?mission.title:MissionTitleEn(mission.id)):L("THE QUIET LANDING","فرود خاموش"),
                rx+25,211,rw-50,56,31);
            ui.Label(mission!=null?L("ISLAND OPERATIONS AREA",mission.location):L("RED BAY / SOUTH SHORE","خلیج سرخ / ساحل جنوبی"),
                rx+25,267,rw-50,31,18);
            ui.Label(L("OBJECTIVES SECURED","اهداف تکمیل‌شده"),rx+25,321,rw-50,28,17);
            ui.Label(completed+" / "+total,rx+25,351,90,32,20);
            ui.Fill(rx+25,392,rw-50,8,new Color(1,1,1,.13f));
            if(total>0&&completed>0)
                ui.Fill(rx+25,392,(rw-50)*completed/total,8,Ember);
            ui.Label(L("OFFLINE SAVE  /  LOCAL PROGRESS","ذخیره آفلاین  /  پیشرفت محلی"),rx+25,423,rw-50,26,15);
            ui.Label(L("UNVERIFIED SIGNAL  /  THREE KNOCKS","سیگنال تأییدنشده  /  سه ضربه"),
                rx+25,449,rw-50,18,13);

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
            briefingReplaceSave = Save.CanContinue;
            if (briefingReplaceSave) Draw("new");
            else Draw("briefing");
        }

        void DrawOperationBriefing()
        {
            CampaignMission mission = CampaignContent.Missions.Length > 0
                ? CampaignContent.Missions[0] : null;
            float width = ui.Width;
            ui.Fill(0, 0, width, ui.Height, new Color(.006f, .018f, .027f, .72f));
            ui.Fill(54, 44, width - 108, 3, Ember);
            ui.Label(L("MISSION BRIEFING  /  RESTRICTED",
                "توجیه مأموریت  /  محرمانه"), 66, 68, width - 132, 34, 19);
            ui.Label(mission != null ? mission.id + "  /  " + L("CHAPTER ONE", "فصل اول") : "01-01",
                66, 128, width - 132, 34, 18);
            ui.Label(mission != null ? L("THE QUIET LANDING", mission.title) : "THE QUIET LANDING",
                66, 174, width - 132, 64, 42);
            ui.Label(L("RED BAY / SOUTH SHORE", "خلیج سرخ / ساحل جنوبی"),
                66, 243, width - 132, 34, 21);
            ui.Fill(66, 294, width - 132, 1, new Color(1f, 1f, 1f, .2f));
            ui.Label(L("SITUATION", "وضعیت"), 66, 318, 250, 28, 17);
            ui.Label(L("Ajax wakes on the southern shore after a helicopter crash. Recover the radio and field kit, secure the weapon cache and reach the injured airman at the relay.",
                "آژاکس پس از سقوط بالگرد در ساحل جنوبی به هوش می‌آید. رادیو و کیت درمان را بازیابی کنید، صندوق سلاح را بردارید و به خلبان زخمی در رله برسید."),
                66, 354, width - 132, 90, 23);
            ui.Label(L("PRIMARY TASKS", "وظایف اصلی"), 66, 466, 300, 28, 17);
            string objectives = L(
                "Recover radio  /  Secure trauma kit  /  Collect weapon cache  /  Reach the injured airman",
                "بازیابی رادیو  /  یافتن کیت درمان  /  جمع‌آوری صندوق سلاح  /  رسیدن به خلبان زخمی");
            ui.Label(objectives, 66, 501, width - 132, 50, 17);
            if (briefingReplaceSave)
                ui.Label(L("DEPLOYING WILL REPLACE THE CURRENT CAMPAIGN SAVE.",
                    "با اعزام، ذخیره کمپین فعلی جایگزین خواهد شد."),
                    66, 558, width - 132, 28, 16);
            ui.Action(L("BACK TO COMMAND", "بازگشت به فرماندهی"),
                66, ui.Height - 88, 250, 58, () => Draw("home"));
            ui.Action(L("DEPLOY AJAX", "اعزام آژاکس"),
                width - 316, ui.Height - 88, 250, 58,
                () => { audioBus.Fx("Confirm"); Flow.StartNewGame(); }, true);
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

            // Scrollable catalogue keeps the armory usable as more real weapon assets
            // are added to Resources/Weapons. It avoids hiding late-game rewards below
            // the screen on landscape phones and smaller tablets.
            RectTransform viewport=CreateRect(ui.Root,"Armory viewport",new Vector2(642,410),new Vector2(55,190));
            Image viewportImage=viewport.gameObject.AddComponent<Image>();
            viewportImage.color=new Color(.01f,.025f,.038f,.2f);
            viewportImage.raycastTarget=true;
            Mask mask=viewport.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic=false;

            ScrollRect scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=viewport;
            scroll.horizontal=false;
            scroll.vertical=true;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity=54f;
            scroll.inertia=true;

            int rows=Mathf.Max(1,Mathf.CeilToInt(catalog.Length/2f));
            float contentHeight=Mathf.Max(410f,28f+rows*170f+(rows-1)*14f);
            RectTransform content=CreateRect(viewport,"Weapon cards",new Vector2(0,contentHeight),Vector2.zero);
            content.anchorMin=new Vector2(0,1);
            content.anchorMax=new Vector2(1,1);
            content.pivot=new Vector2(.5f,1);
            content.anchoredPosition=Vector2.zero;
            content.sizeDelta=new Vector2(0,contentHeight);
            scroll.content=content;

            for(int i=0;i<catalog.Length;i++)
            {
                WeaponDefinition weapon=catalog[i];
                if(!weapon) continue;
                bool unlocked=WeaponProgression.IsUnlocked(weapon,Save.Current);
                bool selected=weapon.Slot==WeaponSlot.Primary && unlocked &&
                    WeaponProgression.GetSelectedPrimary(Save.Current,null)==weapon;
                bool canEquip=weapon.Slot==WeaponSlot.Primary && unlocked && !selected;
                int col=i%2;
                int row=i/2;
                BuildArmoryCard(content,weapon,14+col*306,14+row*184,292,170,
                    unlocked,selected,canEquip);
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
                ui.Label(L("NEXT REWARD: ","جایزه بعدی: ")+L(next.DisplayName,next.DisplayNameFa)+
                    L("  /  COMPLETE ","  /  تکمیل ")+next.UnlockAfterMissionId,
                    76,620,Mathf.Max(600,w-360),30,18);
            }
            else
            {
                ui.Label(L("ALL WEAPONS IN THE CURRENT BUILD ARE UNLOCKED","تمام سلاح‌های نسخه فعلی آزاد شده‌اند"),
                    76,620,Mathf.Max(600,w-360),30,18);
            }
        }

        RectTransform CreateRect(Transform parent,string name,Vector2 size,Vector2 topLeftPosition)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.up;
            rect.anchoredPosition=new Vector2(topLeftPosition.x,-topLeftPosition.y);
            rect.sizeDelta=size;
            return rect;
        }

        void BuildArmoryCard(Transform content,WeaponDefinition weapon,float x,float y,float width,float height,
            bool unlocked,bool selected,bool canEquip)
        {
            var card=CreateRect(content,"Weapon "+weapon.Id,new Vector2(width,height),new Vector2(x,y));
            Image background=card.gameObject.AddComponent<Image>();
            background.color=selected?new Color(.16f,.075f,.045f,.97f):new Color(.03f,.065f,.083f,.96f);
            background.raycastTarget=canEquip;

            RectTransform accent=CreateRect(card,"Status accent",new Vector2(4,height),Vector2.zero);
            Image accentImage=accent.gameObject.AddComponent<Image>();
            accentImage.color=unlocked?Ember:new Color(.37f,.42f,.44f,.9f);
            accentImage.raycastTarget=false;

            AddGlyph(card,weapon.Slot==WeaponSlot.Primary?MenuGlyphKind.Rifle:MenuGlyphKind.Sidearm,
                18,18,51,51,unlocked?Frost:new Color(.57f,.62f,.64f));
            ui.Label(L(weapon.DisplayName,weapon.DisplayNameFa),78,19,width-95,31,22,false,card);
            ui.Label(weapon.Slot==WeaponSlot.Primary?L("PRIMARY WEAPON","سلاح اصلی"):L("SIDEARM","سلاح کمری"),
                78,51,width-95,24,15,false,card);
            ui.Label(L("DMG ","آسیب ")+weapon.Damage.ToString("0")+
                "    "+L("MAG ","خشاب ")+weapon.MagazineSize,
                18,91,width-36,26,16,false,card);

            string status;
            if(!unlocked)
                status=L("LOCKED  /  COMPLETE ","قفل  /  تکمیل مأموریت ")+weapon.UnlockAfterMissionId;
            else if(weapon.Slot==WeaponSlot.Sidearm)
                status=L("STANDARD ISSUE","تجهیزات اولیه");
            else if(selected)
                status=L("EQUIPPED","مجهز شده");
            else
                status=L("TAP TO EQUIP","برای انتخاب لمس کنید");
            ui.Label(status,18,127,width-36,25,16,false,card);

            if(canEquip)
            {
                Button button=card.gameObject.AddComponent<Button>();
                button.targetGraphic=background;
                ColorBlock colors=button.colors;
                colors.highlightedColor=new Color(.2f,.13f,.095f,.98f);
                colors.pressedColor=new Color(.38f,.17f,.09f,.98f);
                button.colors=colors;
                button.onClick.AddListener(()=>{
                    audioBus.Fx("Confirm");
                    WeaponProgression.TrySelectPrimary(weapon.Id,Save.Current);
                    Draw("armory");
                });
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

        static string MissionTitleEn(string id)
        {
            switch (id)
            {
                case "01-01": return "THE QUIET LANDING";
                case "01-02": return "FOG FOREST";
                case "01-03": return "FOREST ESCAPE";
                case "02-01": return "FOGLINE";
                case "02-02": return "SILENT CONVOY";
                case "02-03": return "RELAY STATION";
                case "03-01": return "BLACK PERIMETER";
                case "03-02": return "ASH ARCHIVE";
                case "03-03": return "THE WITNESS";
                case "04-01": return "BROKEN COMMAND";
                case "04-02": return "SHADOW SIGNAL";
                case "04-03": return "CROW'S TRIBUNAL";
                case "05-01": return "CORE DESCENT";
                case "05-02": return "LAST TRANSMISSION";
                case "05-03": return "LAST SIGNAL";
                default: return id;
            }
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