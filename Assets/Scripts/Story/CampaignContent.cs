using System;
using UnityEngine;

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
        public CampaignDialogueBeat(string id,string missionId,string speaker,string text)
        { this.id=id; this.missionId=missionId; this.speaker=speaker; this.text=text; }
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
            new CampaignDialogueBeat("dlg.ajax.memory.01","01-01","Ajax","There used to be lights along this coast. Fishing boats, windows, people waiting for dawn. Now every light out there is looking for us."),
            new CampaignDialogueBeat("dlg.trace.01","01-02","Unknown recording","Containment test seven. The coastal grid is not a weapon perimeter. It is a dispersal boundary."),
            new CampaignDialogueBeat("dlg.trace.02","01-02","Cypher","That recording is not in my mission packet. Preserve it. Do not transmit on the open channel."),
            new CampaignDialogueBeat("dlg.eldraski.01","01-02","Dr. Eldraski","You were sent for a data core. That is the cover story. They are testing a system that can make an entire region impossible to inhabit."),
            new CampaignDialogueBeat("dlg.eldraski.02","01-02","Ajax","Who is they?"),
            new CampaignDialogueBeat("dlg.eldraski.03","01-02","Dr. Eldraski","General Crow controls the island. Marlowe designed the system. Crow wants leverage; Marlowe wants proof that the world can be engineered through fear."),
            new CampaignDialogueBeat("dlg.cypher.doubt.01","01-02","Cypher","I signed your extraction order. I did not sign an order to leave people behind. If command tells you otherwise, make it prove who is speaking."),
            new CampaignDialogueBeat("dlg.escape.01","01-03","Cypher","The purge grid is moving. River route, now. I can buy you one smoke screen, not a second chance."),
            new CampaignDialogueBeat("dlg.shadow.warning.01","01-03","Shadow","If you hear my voice after the relay goes dark, don't follow it. I haven't been on this island since the breach."),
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
            new CampaignDialogueBeat("dlg.final.02","05-03","Ajax","Good. The truth should not need permission.")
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
            switch (id)
            {
                case "radio.parachute": return "آژاکس، باد داره می‌پیچتت. نور نزن؛ اول یک جای امن پیدا کن.";
                case "radio.shore": return "تا وقتی موقعیتت روشن نشده جلو نرو. رد لاشه را بگیر و تجهیزات را جمع کن.";
                case "radio.first_contact": return "دو نگهبان در مسیر رله‌اند. عجله نکن؛ پوشش داری، مسیر کناری هم باز است.";
                case "radio.trace": return "این پیام توی گزارش من نیست... آژاکس، فایل رو پاک نکن. دوباره گوشش کن.";
                case "radio.forest": return "گشت‌ها جابه‌جا شدند. دستگاه مختل‌ساز نزدیک کلبه است؛ الدراسکی را زنده می‌خواهم.";
                case "radio.escape": return "پاکسازی شروع شده. رودخانه تنها مسیر بازه؛ از دود استفاده کن و حرکت کن!";
                case "radio.shadow": return "سایه، موقعیتت را تأیید کن... آژاکس، جوابش با سیگنال ثبت‌شده نمی‌خونه.";
                case "radio.command": return "این دستور از کانال رسمی آمده. اما کلید امضا متعلق به کسی است که مرده اعلام شده.";
                case "radio.final": return "آژاکس، این بار دستور نمی‌دم. انتخاب با توئه؛ فقط مطمئن شو می‌دونی چه چیزی رو نجات می‌دی.";
                default: return string.Empty;
            }
        }
    }
}