using System;
using UnityEngine;
using DeadEarth.Settings;

namespace DeadEarth.Story
{
    [Serializable]
    public sealed class CampaignMission
    {
        public string id;
        public int chapter;
        public string title;
        [TextArea(2, 5)] public string premise;
        public string location;
        public string[] objectiveIds;
        public string unlock;
        public CampaignMission(string id, int chapter, string title, string premise, string location, string[] objectiveIds, string unlock)
        { this.id=id; this.chapter=chapter; this.title=title; this.premise=premise; this.location=location; this.objectiveIds=objectiveIds; this.unlock=unlock; }
    }

    [Serializable]
    public sealed class CampaignChoice
    {
        public string id, prompt, optionA, optionB;
        public int trustA, trustB, evidenceA, evidenceB, survivorA, survivorB;
        public bool stealthA, stealthB;
        public CampaignChoice(string id, string prompt, string a, string b, int trustA, int trustB, int evidenceA, int evidenceB,
            int survivorA, int survivorB, bool stealthA, bool stealthB)
        { this.id=id; this.prompt=prompt; optionA=a; optionB=b; this.trustA=trustA; this.trustB=trustB; this.evidenceA=evidenceA; this.evidenceB=evidenceB; this.survivorA=survivorA; this.survivorB=survivorB; this.stealthA=stealthA; this.stealthB=stealthB; }
    }

    [Serializable]
    public sealed class CampaignDialogueBeat
    {
        public string id, missionId, speaker;
        [TextArea(2, 5)] public string text;
        public bool captionOnly;
        public CampaignDialogueBeat(string id,string missionId,string speaker,string text,bool captionOnly=false)
        { this.id=id; this.missionId=missionId; this.speaker=speaker; this.text=text; this.captionOnly=captionOnly; }
    }

    /// <summary>Canonical offline campaign content. IDs are stable save-contract identifiers.</summary>
    public static class CampaignContent
    {
        public static readonly CampaignMission[] Missions =
        {
            new CampaignMission("01-01",1,"ساحل فرود","آژاکس پس از سقوط هلیکوپتر در خلیج سرخ به هوش می‌آید؛ باید پیش از گشت بعدی تجهیزات و مسیر امن را پیدا کند.","خلیج سرخ / ساحل جنوبی",new[]{"shore.radio","shore.medkit","shore.cache","shore.reach_relay"},"تپانچه، کیت درمان، کمپ اول"),
            new CampaignMission("01-02",1,"جنگل مه‌آلود","رد سیگنال به کلبه ارتباطی و دانشمند اسیر می‌رسد. سایفر دستور جمع‌آوری داده می‌دهد، اما یک پیام بازیابی‌شده هدف دیگری را نشان می‌دهد.","جنگل جنوبی / کلبه مخابراتی",new[]{"forest.map","forest.patrol","forest.disruptor","forest.free_eldraski","forest.trace"},"تفنگ AR، دکتر الدراسکی، Echo Trace اول"),
            new CampaignMission("01-03",1,"فرار از جنگل","پاکسازی خودکار جزیره شروع شده است. آژاکس باید الدراسکی را از مسیر رودخانه به نقطه استخراج برساند.","دره مه / غار رودخانه",new[]{"escape.smoke","escape.cave","escape.scout","escape.extract"},"نارنجک دودزا، زره سبک، checkpoint"),
            new CampaignMission("02-01",2,"خط مه","تیم در ارتفاعات دوباره سازمان می‌گیرد. سایه مسیر گشت‌ها را شناسایی می‌کند و اولین تناقض در گزارش او ثبت می‌شود.","خط‌الرأس شمالی",new[]{"fogline.rally","fogline.patrols","fogline.signal_cache"},"پشتیبانی سایه، مسیر فرعی"),
            new CampaignMission("02-02",2,"کاروان خاموش","کاروان تدارکات دشمن حامل قطعات آزمایش است. بازیکن می‌تواند مسیر را مخفیانه منحرف کند یا با درگیری مستقیم راه را باز کند.","جاده جنگلی شمال",new[]{"convoy.observe","convoy.disable","convoy.rescue"},"مهمات و مدرک حمل‌ونقل"),
            new CampaignMission("02-03",2,"ایستگاه تکرارگر","ایستگاه ارتباطی امکان شنود فرکانس‌های فرماندهی را می‌دهد؛ یک بسته رمزگذاری‌شده با شناسه سایه پیدا می‌شود.","ایستگاه تکرارگر",new[]{"relay.infiltrate","relay.copy","relay.escape"},"صداخفه‌کن AR، خشاب افزوده، سرنخ خیانت"),
            new CampaignMission("03-01",3,"حریم سیاه","ورود به تأسیسات با سه راه ممکن است: تونل خدمات، مسیر مرتفع یا دروازه پرخطر. انتخاب مسیر منابع و هشدار دشمن را تغییر می‌دهد.","پیرامون پایگاه سیاه",new[]{"blacksite.route","blacksite.security","blacksite.enter"},"شاتگان در صورت جست‌وجوی انبار"),
            new CampaignMission("03-02",3,"آرشیو خاکستر","آژاکس و الدراسکی باید سوابق آزمایش را کنار هم بگذارند. حقیقت: پروژه Dead Earth شبکه‌ای برای انتشار عامل نانوییِ مختل‌کننده زیست‌پذیری است، نه یک سلاح انفجاری ساده.","آرشیو زیرزمینی",new[]{"archive.power","archive.echo","archive.records","archive.transmit"},"مدرک سطح بالا، هویت مارلو"),
            new CampaignMission("03-03",3,"شاهد","دکتر الدراسکی برای رمزگشایی کامل لازم است؛ بازیکن باید او را در برابر تیم بازیابی ژنرال کرو حفظ کند.","آزمایشگاه ایزوله",new[]{"witness.secure","witness.decrypt","witness.evacuate"},"رمز توقف آزمایش، زنده‌ماندن شاهد"),
            new CampaignMission("04-01",4,"فرمان شکسته","سایفر دستور نابودی آرشیو را می‌دهد، اما مدارک نشان می‌دهد این دستور پاک‌کردن ردپاست. آژاکس می‌تواند اطاعت کند یا فرمان را به چالش بکشد.","مرکز فرماندهی",new[]{"command.compare","command.challenge","command.route"},"اعتماد یا بی‌اعتمادی به سایفر"),
            new CampaignMission("04-02",4,"سیگنال سایه","ردیابی فرستنده پنهان، سایه را در ارتباط با نیروهای کرو نشان می‌دهد. او اطلاعات را فروخته تا جان گروگان‌ها حفظ شود؛ اما بخشی از اطلاعات باعث لو رفتن تیم شده است.","دره راداری",new[]{"shadow.track","shadow.confront","shadow.choose"},"انتخاب نجات یا رهاکردن سایه"),
            new CampaignMission("04-03",4,"دادگاه کرو","ژنرال کرو فرمانده عملیات میدانی است؛ دکتر مارلو معمار علمی و سیاسی پروژه است. آن‌ها هم‌پیمان‌اند، نه یک هویت واحد. بازیکن باید مسیر فرماندهی را قطع کند.","دژ ساحلی",new[]{"crow.disable","crow.capture_or_escape","crow.obtain_key"},"کلید دسترسی هسته"),
            new CampaignMission("05-01",5,"نزول به هسته","آژاکس وارد هسته انتشار می‌شود. دریچه‌ها با داده‌های Echo Trace باز می‌شوند و زمان باقی‌مانده از طریق هشدارهای محیطی نمایش داده می‌شود.","هسته جزیره",new[]{"core.restore_power","core.align","core.open"},"دسترسی به سه پروتکل پایان"),
            new CampaignMission("05-02",5,"آخرین مخابره","تیم باید هم‌زمان داده را ارسال و مسیر خروج را آماده کند. انتخاب کانال، میزان حقیقتی را که به جهان می‌رسد تعیین می‌کند.","مرکز مخابره",new[]{"signal.choose_channel","signal.upload","signal.hold_line"},"قفل انتخاب پایان"),
            new CampaignMission("05-03",5,"آخرین سیگنال","آژاکس تصمیم نهایی را می‌گیرد: توقف کامل با فداکاری، افشای عمومی با مدارک کافی، یا خروج فوری و واگذاری جزیره به سرنوشت نامعلوم.","هسته انتشار / سکوی خروج",new[]{"final.protocol","final.resolve"},"یکی از سه پایان رسمی")
        };

        public static readonly CampaignDialogueBeat[] Dialogues =
        {
            new CampaignDialogueBeat("dlg.open.01","01-01","Cypher","Ajax, signal check. Your insertion window is collapsing. Keep your beacon dark until you reach cover."),
            new CampaignDialogueBeat("dlg.open.02","01-01","Ajax","Beacon is dead. I have wreckage, salt water and no visual on the rest of the team."),
            new CampaignDialogueBeat("dlg.shore.01","01-01","Cypher","Follow the wreck markers. Find the field kit, then report from the relay shack."),
            new CampaignDialogueBeat("dlg.contact.01","01-01","Shadow","Two patrols crossing the beach. One watches the open sand; the other keeps looking toward the treeline."),
            new CampaignDialogueBeat("dlg.contact.02","01-01","Ajax","They are not searching for survivors. They are guarding something."),
            new CampaignDialogueBeat("dlg.ajax.memory.01","01-01","Ajax","There used to be lights along this coast. Fishing boats, windows, people waiting for dawn. Now every light out there is looking for us.",true),
            new CampaignDialogueBeat("dlg.trace.01","01-02","Unknown recording","Containment test seven. The coastal grid is not a weapon perimeter. It is a dispersal boundary."),
            new CampaignDialogueBeat("dlg.trace.02","01-02","Cypher","That recording is not in my mission packet. Preserve it. Do not transmit on the open channel."),
            new CampaignDialogueBeat("dlg.eldraski.01","01-02","Dr. Eldraski","You were sent for a data core. That is the cover story. They are testing a system that can make an entire region impossible to inhabit."),
            new CampaignDialogueBeat("dlg.eldraski.02","01-02","Ajax","Who is they?"),
            new CampaignDialogueBeat("dlg.eldraski.03","01-02","Dr. Eldraski","General Crow controls the island. Marlowe designed the system. Crow wants leverage; Marlowe wants proof that the world can be engineered through fear."),
            new CampaignDialogueBeat("dlg.cypher.doubt.01","01-02","Cypher","I signed your extraction order. I did not sign an order to leave people behind. If command tells you otherwise, make it prove who is speaking.",true),
            new CampaignDialogueBeat("dlg.escape.01","01-03","Cypher","The purge grid is moving. River route, now. I can buy you one smoke screen, not a second chance."),
            new CampaignDialogueBeat("dlg.shadow.warning.01","01-03","Shadow","If you hear my voice after the relay goes dark, don't follow it. I haven't been on this island since the breach.",true),
            new CampaignDialogueBeat("dlg.fogline.01","02-01","Medix","I can patch a wound. I cannot patch a missing squad. Tell me who did not make the rally."),
            new CampaignDialogueBeat("dlg.convoy.01","02-02","Blaze","The transport has a live passenger compartment. We can take the crate or open the cage. Pick before the patrol loops back."),
            new CampaignDialogueBeat("dlg.relay.01","02-03","Ajax","This access key is signed with Shadow's old field certificate. He told us he lost it weeks ago."),
            new CampaignDialogueBeat("dlg.archive.01","03-02","Dr. Eldraski","The traces are not recordings of the past. They are signal imprints left by the control network. Useful, but they can be edited."),
            new CampaignDialogueBeat("dlg.archive.02","03-02","Ajax","Then we verify every fragment against a physical log. No more trusting a voice because it knows our names."),
            new CampaignDialogueBeat("dlg.command.01","04-01","Cypher","Destroy the archive. That is a direct order."),
            new CampaignDialogueBeat("dlg.command.02","04-01","Ajax","Your command key was revoked before insertion. Either you are compromised, or someone is speaking through you."),
            new CampaignDialogueBeat("dlg.shadow.01","04-02","Shadow","I gave them a route. They had the hostages. I thought I could trade one path for their lives."),
            new CampaignDialogueBeat("dlg.shadow.02","04-02","Ajax","You did not get to choose who paid for that trade. I am choosing what happens next."),
            new CampaignDialogueBeat("dlg.crow.01","04-03","General Crow","You think this island is an accident. It is a demonstration. The world only listens when the cost is visible."),
            new CampaignDialogueBeat("dlg.marlowe.01","04-03","Dr. Marlowe","Crow wanted a weapon. I built a condition. A weapon ends a battle; a condition decides who is allowed to live there."),
            new CampaignDialogueBeat("dlg.final.01","05-03","Cypher","The uplink is open. If you send the archive, there is no taking it back."),
            new CampaignDialogueBeat("dlg.final.02","05-03","Ajax","Good. The truth should not need permission."),
            new CampaignDialogueBeat("dlg.story.02-01.rally","02-01","Medix","I counted the names on your shore log. You saved a soldier. You did not save a report. Those are different things.",true),
            new CampaignDialogueBeat("dlg.story.02-01.patrols","02-01","Ajax","The patrol changed its route before the weather station transmitted. Someone knew the route already.",true),
            new CampaignDialogueBeat("dlg.story.02-01.cache","02-01","Shadow","The timestamp is wrong. The message was filed before the observation. That does not prove who sent it.",true),
            new CampaignDialogueBeat("dlg.story.02-02.observe","02-02","Blaze","The convoy is carrying more paper than equipment. Somebody is moving people's names as carefully as the cargo.",true),
            new CampaignDialogueBeat("dlg.story.02-02.disable","02-02","Medix","Do not call that compartment empty. I heard a voice answer the engine, and it was not the driver.",true),
            new CampaignDialogueBeat("dlg.story.02-02.rescue","02-02","Survivor","They wrote 'transferred' beside every name. Nobody told us where. I kept the original list because the copies kept changing.",true),
            new CampaignDialogueBeat("dlg.story.02-03.infiltrate","02-03","Ajax","Every cable is labelled for maintenance. None is labelled for the people who were meant to use the station.",true),
            new CampaignDialogueBeat("dlg.story.02-03.copy","02-03","Shadow","That certificate was not lost. I asked for it to be revoked. The request never reached the registry.",true),
            new CampaignDialogueBeat("dlg.story.02-03.escape","02-03","Cypher","The signature is old, but the relay accepted it. We have a breach in the chain of trust, not proof of the sender.",true),
            new CampaignDialogueBeat("dlg.story.03-01.route","03-01","Eldraski","The service tunnel was built for staff evacuation. The welds face inward. Someone wanted the doors to stay shut from this side.",true),
            new CampaignDialogueBeat("dlg.story.03-01.security","03-01","Ajax","The cameras are watching the corridors that lead out, not the doors that lead in. This place was afraid of its own staff.",true),
            new CampaignDialogueBeat("dlg.story.03-01.enter","03-01","Blaze","No flags, no memorial, no public entrance. Just a clean floor where the records say nobody ever worked.",true),
            new CampaignDialogueBeat("dlg.story.03-02.power","03-02","Eldraski","Choose which archive wakes first. Paper tells us who approved it. The signal room tells us how they hid it. We need both.",true),
            new CampaignDialogueBeat("dlg.story.03-02.echo","03-02","Eldraski","A Trace is not a memory. It is a reconstruction. If two copies disagree, we do not choose the one that comforts us.",true),
            new CampaignDialogueBeat("dlg.story.03-02.records","03-02","Ajax","This approval template was used in the report that closed my family's case. The names changed. The sentence did not.",true),
            new CampaignDialogueBeat("dlg.story.03-02.transmit","03-02","Cypher","If you send the archive now, they can call it incomplete. If you wait, they can try to erase it. There is no clean choice.",true),
            new CampaignDialogueBeat("dlg.story.03-03.secure","03-03","Eldraski","Do not call me a witness as if I only watched. I signed the first review. I stayed after I understood what it meant.",true),
            new CampaignDialogueBeat("dlg.story.03-03.decrypt","03-03","Eldraski","The code opens a path. It does not choose the order. The order is where the people who designed this system left their responsibility.",true),
            new CampaignDialogueBeat("dlg.story.03-03.evacuate","03-03","Medix","I have the names from the locked room. I will not let the next report call them equipment or samples.",true),
            new CampaignDialogueBeat("dlg.story.04-01.compare","04-01","Ajax","The voice matches. The authority does not. Someone copied the sound and borrowed the route.",true),
            new CampaignDialogueBeat("dlg.story.04-01.challenge","04-01","Cypher","I withheld the risk report. I thought keeping the team moving would preserve the evidence. I was wrong about the cost.",true),
            new CampaignDialogueBeat("dlg.story.04-01.route","04-01","Ajax","From here on, every order needs a source, a record and a second way to verify it. Including mine.",true),
            new CampaignDialogueBeat("dlg.story.04-02.track","04-02","Shadow recording","One route. Two hostages. That was the bargain. The next message says they used the map to mark the whole team.",true),
            new CampaignDialogueBeat("dlg.story.04-02.confront","04-02","Shadow","I wanted to save two people and told myself the boundary would hold. I was responsible for believing that without checking.",true),
            new CampaignDialogueBeat("dlg.story.04-02.choose","04-02","Ajax","Being afraid explains the choice. It does not erase the people who paid for it. We move with the truth, not a pardon.",true),
            new CampaignDialogueBeat("dlg.story.04-03.disable","04-03","Blaze","The command room is still clean. The evacuation ledger is not. Keep both records; one shows what they wanted seen.",true),
            new CampaignDialogueBeat("dlg.story.04-03.fate","04-03","Crow","You think arresting me changes the system. The system was built by people who will deny they ever met me.",true),
            new CampaignDialogueBeat("dlg.story.04-03.key","04-03","Marlowe","Crow guarded the door because he needed to believe there was a room behind it. You are about to discover what the room was for.",true),
            new CampaignDialogueBeat("dlg.story.05-01.power","05-01","Eldraski","The system is not asking for more power. It is asking which section receives it. Read the maintenance notes before you decide.",true),
            new CampaignDialogueBeat("dlg.story.05-01.align","05-01","Ajax","The three records agree on the time, not the reason. We can verify what happened without pretending we know why.",true),
            new CampaignDialogueBeat("dlg.story.05-01.open","05-01","Marlowe","You have reached the part of the system that cannot be explained away as an accident. What will you do with that certainty?",true),
            new CampaignDialogueBeat("dlg.story.05-02.channel","05-02","Cypher","The fast channel can be traced. The independent relays are slower. Neither is clean; choose what must survive the first attempt.",true),
            new CampaignDialogueBeat("dlg.story.05-02.upload","05-02","Blaze","The first copy is away. I am sending the checksum through a different route. If one goes missing, we will know.",true),
            new CampaignDialogueBeat("dlg.story.05-02.hold","05-02","Medix","The names are ready. I will read them aloud after we leave. No more lists that end with a blank status.",true),
            new CampaignDialogueBeat("dlg.story.05-03.protocol","05-03","Cypher","I will not choose the protocol for you. I will tell you what each one protects, what it cannot protect and what we still do not know.",true),
            new CampaignDialogueBeat("dlg.story.05-03.resolve","05-03","Ajax","No report gets to close this story for us. We decide what leaves this island, and what name it carries.",true),
            new CampaignDialogueBeat("dlg.ending.truth.01","05-03","Ajax","The archive has left the island. Every copy carries its source, its date and the records that challenge it. Let them answer in public.",true),
            new CampaignDialogueBeat("dlg.ending.truth.02","05-03","Cypher","The first independent receipt is confirmed. I cannot promise what the world will do with it. I can promise it will not disappear quietly.",true),
            new CampaignDialogueBeat("dlg.ending.sacrifice.01","05-03","Medix","The last relay is quiet. The people we brought out are together. I am keeping the register open until every name is checked.",true),
            new CampaignDialogueBeat("dlg.ending.sacrifice.02","05-03","Cypher","The signal ended before I could hear an answer. We will not turn that silence into a convenient report.",true),
            new CampaignDialogueBeat("dlg.ending.escape.01","05-03","Ajax","We brought people out. We did not bring the whole truth, and the island is not finished with the world.",true),
            new CampaignDialogueBeat("dlg.ending.escape.02","05-03","Cypher","The remaining signal is weak, not gone. We have time to speak, but not enough to pretend this is over.",true)
        };

        public static readonly CampaignChoice[] Choices =
        {
            new CampaignChoice("choice.medkit","در ساحل، تنها کیت درمان را چگونه مصرف می‌کنی؟","درمان بازمانده زخمی","ذخیره برای ادامه مسیر",1,0,0,0,1,0,false,true),
            new CampaignChoice("choice.eldraski","الدراسکی می‌خواهد فایل خام آزمایش را همراه ببرد؛ سایفر دستور حذف آن را می‌دهد.","به دانشمند اعتماد کن و نسخه را نگه دار","طبق دستور، نسخه را تحویل بده",1,-1,2,0,1,0,true,false),
            new CampaignChoice("choice.convoy","کاروان متوقف شده و یک اسیر در محفظه پشتی است؛ فرصت هر دو کار را نداری.","اسیر را آزاد کن","قطعات آزمایش را بردار",1,0,0,2,1,0,false,true),
            new CampaignChoice("choice.cypher","سایفر دستور نابودی آرشیو را صادر می‌کند؛ شواهد خلاف روایت رسمی‌اند.","فرمان را به چالش بکش","فعلاً اطاعت کن",1,-1,2,0,0,0,true,false),
            new CampaignChoice("choice.shadow","سایه می‌گوید برای نجات گروگان‌ها اطلاعات داده؛ اما افشای او جان تیم را به خطر انداخته است.","او را نجات بده و بازجویی کن","او را رها کن و مسیر را ادامه بده",1,-1,1,0,1,0,false,true),
            new CampaignChoice("choice.evidence","پیش از ورود به هسته، کدام اولویت را انتخاب می‌کنی؟","ارسال مدارک به جهان","تمرکز بر توقف فیزیکی هسته",0,0,2,0,0,1,true,false)
        };

        public static CampaignDialogueBeat FindDialogue(string id)
        {
            for (int i=0;i<Dialogues.Length;i++) if (Dialogues[i].id==id) return Dialogues[i];
            return null;
        }

        public static string RadioLine(string id)
        {
            bool persian = GameSettings.Current.language == "fa";
            switch (id)
            {
                case "radio.parachute": return persian
                    ? "آژاکس، باد داره می‌پیچتت. نور نزن؛ اول یک جای امن پیدا کن."
                    : "Ajax, the wind is turning you. Keep the light off; find cover first.";
                case "radio.shore": return persian
                    ? "تا وقتی موقعیتت روشن نشده جلو نرو. رد لاشه را بگیر و تجهیزات را جمع کن."
                    : "Do not move until your position is clear. Follow the wreck markers and recover your equipment.";
                case "radio.first_contact": return persian
                    ? "دو نگهبان در مسیر رله‌اند. عجله نکن؛ پوشش داری، مسیر کناری هم باز است."
                    : "Two guards are on the relay approach. Do not rush. You have cover, and a side route is open.";
                case "radio.trace": return persian
                    ? "این پیام توی گزارش من نیست... آژاکس، فایل رو پاک نکن. دوباره گوشش کن."
                    : "That message is not in my report... Ajax, do not erase the file. Listen again.";
                case "radio.forest": return persian
                    ? "گشت‌ها جابه‌جا شدند. دستگاه مختل‌ساز نزدیک کلبه است؛ الدراسکی را زنده می‌خواهم."
                    : "The patrols have shifted. The jammer is near the shack. I want Eldraski alive.";
                case "radio.escape": return persian
                    ? "پاکسازی شروع شده. رودخانه تنها مسیر بازه؛ از دود استفاده کن و حرکت کن!"
                    : "The purge is moving. The river is your only open route. Use the smoke and move!";
                case "radio.shadow": return persian
                    ? "سایه، موقعیتت را تأیید کن... آژاکس، جوابش با سیگنال ثبت‌شده نمی‌خونه."
                    : "Shadow, confirm your position... Ajax, his response does not match the recorded signal.";
                case "radio.command": return persian
                    ? "این دستور از کانال رسمی آمده. اما کلید امضا متعلق به کسی است که مرده اعلام شده."
                    : "This order came through the official channel. But the signature key belongs to someone declared dead.";
                case "radio.final": return persian
                    ? "آژاکس، این بار دستور نمی‌دم. انتخاب با توئه؛ فقط مطمئن شو می‌دونی چه چیزی رو نجات می‌دی."
                    : "Ajax, I will not give you an order this time. It is your choice. Make sure you know what you are saving.";
                default: return string.Empty;
            }
        }
    }
}