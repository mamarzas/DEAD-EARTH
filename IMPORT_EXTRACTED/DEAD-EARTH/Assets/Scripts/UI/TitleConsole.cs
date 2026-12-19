using UnityEngine;
using DeadEarth.App;
using DeadEarth.World;
using DeadEarth.Story;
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
        void Start(){ Draw("home"); }
        void Update()
        {
            if (Flow.State==GameFlowState.Loading) return;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) Draw(section=="home"?"exit":"home");
            else if (ui.Resize()) Draw(section);
        }
        void Draw(string page)
        {
            section=page; ui.Clear();audioBus.Stop();audioBus.UpdateVolume();audioBus.Score("Menu","Coast");
            Flow.GoTo(page=="settings"?GameFlowState.Settings:GameFlowState.MainMenu);
            ui.Cover(keyArt);
            if (page=="settings") { ui.Settings(()=>Draw("settings"),()=>Draw("home"));return; }
            float x=ui.Width*.073f;
            void Entry(string title,float y,System.Action action,bool hot=false) => ui.Action(title,x,y,337,52,()=>{audioBus.Fx("Confirm");action();},hot);
            void New()=>Draw("new");
            void StartRun(){if (Save.CanContinue)New();else Flow.StartNewGame();}
            if (page=="home")
            {
                ui.Action("//  AJAX",x,32,162,51,()=>Draw("files"));
                ui.ImageAt(wordmark,x,116,525,100);
                float y=262;
                if (Save.CanContinue && Save.Current.campaignChapter==1)
                {
                    Entry(L("CONTINUE","ادامه"),y,Flow.ContinueGame,true); y+=58;
                }
                if (!Save.NewerSavePresent) Entry(L("NEW GAME","بازی جدید"),y,StartRun,y==262);
                else ui.Label(L("Save requires a newer build.","نسخه جدیدتری لازم است."),x,y,540,48);
                Entry(L("CHAPTER SELECT","انتخاب فصل"),y+58,()=>Draw("chapters"));
                Entry(L("ECHO ARCHIVE","آرشیو پژواک"),y+116,()=>Draw("archive"));
                Entry(L("SETTINGS","تنظیمات"),y+174,()=>Draw("settings"));
                Entry(L("CREDITS","عوامل"),y+232,()=>Draw("credits"));
                Entry(L("EXIT GAME","خروج"),y+290,()=>Draw("exit"));
                return;
            }
            ui.Fill(0,0,ui.Width,ui.Height,Night);
            if (page=="files")
            {
                string who=names[person];
                ui.ImageAt(Resources.Load<Texture2D>("Art/Dossiers/"+who),ui.Width/2-513,34,1026,526);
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
                for(int i=0;i<3;i++) ui.Label(CampaignContent.Missions[i].id+"    "+L(new[]{"Shore Landing","Fog Forest","Forest Escape"}[i],CampaignContent.Missions[i].title),x,311+45*i,513,45,30);
                if (Save.CanContinue && Save.Current.campaignChapter==1)Entry(L("CONTINUE","ادامه"),495,Flow.ContinueGame,true);
                else if(!Save.NewerSavePresent)Entry(L("START","شروع"),495,StartRun,true);
            }
            if (page=="archive")
            {
                var transcript=ui.Label("",x,421,862,155,29);
                ui.Label(L("ECHO ARCHIVE","آرشیو پژواک"),x,181,665,76,41);
                void Record(float y,string id,string title,string line)
                {
                    if (Save.HasDiscoveredTrace(id)) Entry(title,y,()=>{audioBus.Say(line);transcript.text=Format(audioBus.Caption);},true);
                    else ui.Label(L("Signal not yet recovered","سیگنال هنوز پیدا نشده است"),x,y,615,60);
                }
                Record(275,"trace.coastal",L("COASTAL RELAY","رله ساحل"),"tape");
                Record(345,"trace.perimeter",L("PERIMETER","محدوده"),"dlg.trace.01");
            }
            if (page=="credits")ui.Label("DEAD-EARTH   /   mamarzas\nField adaptation: OpenAI Codex\nArt and original music: Red Bay Atelier\nEnglish synthetic voices: Kokoro-82M\nBarlow Condensed, Anton, Vazirmatn",x,228,930,293,36);
            if (page=="new")
            {
                ui.Label(L("Replace this campaign and its checkpoints?","ذخیره بازی قبلی پاک شود؟"),x,233,872,103,36);
                Entry(L("REPLACE SAVE","شروع دوباره"),370,Flow.StartNewGame,true);
            }
            if (page=="exit")Entry(L("CONFIRM EXIT","تأیید خروج"),370,()=>Application.Quit(),true);
        }
    }
}