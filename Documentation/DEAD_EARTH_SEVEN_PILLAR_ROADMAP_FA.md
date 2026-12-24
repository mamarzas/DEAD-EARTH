# DEAD-EARTH — نقشه‌راه هفت‌محوری توسعه و برنامه اجرایی محور اول
**Revision:** 1.0  
**Target:** Unity 6 / URP / Android / Offline Single-player  
**Canonical project:** repository-root Unity project  
**Campaign canon:** پنج فصل، پانزده مأموریت، شناسه‌های فعلی مأموریت/Objective/Save و سه پایان رسمی بدون تغییر

> این سند نقشه توسعه است، نه فهرست قابلیت‌های تکمیل‌شده. وضعیت هر قابلیت باید با کد، تست و اجرای واقعی اثبات شود. «طراحی‌شده»، «پیاده‌سازی‌شده»، «تست خودکار موفق» و «تأییدشده در Unity/Android» چهار وضعیت جدا هستند.

---

## 0. اصول حاکم بر کل پروژه

1. **یک منبع حقیقت برای هر دامنه:** CampaignDirector مالک پیشرفت کمپین می‌ماند؛ WorldMemoryLedger مالک رویدادهای معنادار کمپین؛ WorldConsequenceRuntime مالک وضعیت منطقه‌ای؛ Mission Layout و World Profile مالک داده فضایی مأموریت.
2. **حفظ سازگاری:** هیچ Mission ID، Objective ID، Evidence ID، شخصیت canon، شناسه Save یا محتوای تأییدشده حذف/بازنویسی نمی‌شود. تغییر Save فقط با نسخه‌بندی و Migration تست‌شده مجاز است.
3. **بدون آگاهی پنهان AI:** دشمن و NPC فقط از ادراک یا گزارش معتبر، دارای منبع و تأخیر، اطلاعات می‌گیرند.
4. **Offline-first:** هیچ مسیر حیاتی کمپین به شبکه وابسته نیست.
5. **Vertical slice:** هر قابلیت باید داده، منطق، اتصال runtime، بازخورد بازیکن، ذخیره‌سازی و تست داشته باشد.
6. **محدودیت موبایل:** تعداد Actor فعال، جست‌وجو، صف پیام، حافظه رویداد، هزینه Physics، NavMesh و تخصیص حافظه باید محدود و قابل اندازه‌گیری باشد.
7. **حفظ دارایی‌ها:** مدل، ظاهر و تجهیزات تأییدشده Ajax و دارایی‌های موجود حفظ می‌شوند؛ توسعه سیستم‌ها پیرامون آن‌ها انجام می‌شود.
8. **گزارش صادقانه:** وجود Builder یا کلاس به معنی تولید Prefab، اجرای صحنه، تست PlayMode یا موفقیت Build نیست.

## 1. ممیزی مبنا و وضعیت فعلی

این برنامه روی شاخه موجود `feature/red-bay-world-freedom-v1` و PR شماره 100 ادامه پیدا می‌کند؛ ایجاد سیستم موازی یا شاخه جایگزین برای همان قابلیت مجاز نیست.

### شواهد موجود در شاخه

- لایه انتخاب رویکرد برای 15 مأموریت و 45 گزینه دوزبانه (Stealth / Direct Action / Environmental-Social) وجود دارد.
- انتخاب رویکرد از مسیر CampaignDirector به WorldMemoryLedger ثبت می‌شود و برای جلوگیری از ثبت دوباره از کلید idempotency استفاده می‌کند.
- پیامدهای انتخاب از WorldConsequenceRuntime و مدل موجود منطقه‌ای عبور می‌کنند؛ Save Schema جدیدی معرفی نشده است.
- برای 14 مأموریت بعد از مأموریت افتتاحیه، CampaignApproachSpatialPlanner پنج جایگاه پوشش برای هرکدام از سه Lane برنامه‌ریزی می‌کند؛ در مجموع 210 Anchor کاندید.
- برای 45 ترکیب مأموریت/Lane نقطه Insertion بررسی می‌شود. مأموریت 01-01 به دلیل نقشه دست‌ساز و تراکم بالای Prop از تزریق Cover عمومی مستثنا است.
- LandingIsland هندسه Cover و Marker را پس از فعال‌سازی Navigation ایجاد و هنگام Dispose پاک‌سازی می‌کند.
- گزارش‌های شاخه، تست‌های ایستا و Python را ثبت کرده‌اند؛ آخرین گزارش PR #100 از 49 تست اسکریپتی و 13 تست Causal World Memory موفق خبر می‌دهد.

### مواردی که هنوز اثبات نشده‌اند

- اجرای کامل Unity 6000.7.1f1، Compile واقعی پروژه، EditMode و PlayMode روی آخرین Head.
- Bake و Carving واقعی NavMesh، حرکت واقعی بازیکن روی تمام مسیرها و بررسی برخوردها در صحنه.
- سه مسیر فیزیکی کامل و مستقل برای هر مأموریت؛ Anchorهای فعلی یک Route Graph پیوسته یا مسیر تضمین‌شده قابل عبور نیستند.
- واکنش Patrol AI، خط دید و آگاهی دشمن به رویکرد انتخاب‌شده.
- تعامل واقعی پنجره/در/تونل/قفل/دستگاه و ماندگاری هر شیء دست‌کاری‌شده.
- پروفایلینگ Android، حافظه، FPS، زمان بارگذاری و تست دستگاه واقعی.

---

# 2. هفت محور توسعه

## محور 1 — جهان پویا و آزادی عمل بازیکن
**Dynamic World, Traversal & Player Agency**

### هدف تجربه
Red Bay باید از «صحنه‌ای با اهداف» به مجموعه‌ای از فضاهای عملیاتی قابل‌خواندن تبدیل شود. بازیکن پیش از ورود، محیط را می‌خواند؛ مسیر و ریسک را انتخاب می‌کند؛ در میدان با اطلاعات ناقص تصمیم می‌گیرد؛ و اثر تصمیمش را در همان مأموریت و مأموریت‌های بعدی می‌بیند.

### زیرسیستم‌ها
- **World/Zones:** تعریف Sector، منطقه عملیاتی، Landmark، مرز، ارتفاع، سطح خطر، مالکیت و وضعیت دسترسی.
- **Mission Topology:** گراف Insertion، Recon, Objective، Interaction، Evidence، Combat، Resupply، Safe Point و Extraction.
- **Traversal Affordances:** در، پنجره، نردبان، پشت‌بام، تونل، دریچه، شکاف دیوار، قفل، برق و مسیر زیرزمینی؛ هرکدام با پیش‌نیاز و نتیجه مشخص.
- **Route Evaluation:** زمان، فاصله، پوشش، خط دید، صدای تولیدشده، تراکم دشمن، منابع و ریسک کشف.
- **World Interaction:** خاموش/روشن کردن تجهیزات، تخریب/مسدودسازی، بازکردن قفل، تغییر برق، آزادسازی مسیر و ایجاد حواس‌پرتی.
- **Persistent State:** وضعیت اشیای مهم، مسیرهای باز/بسته، آلارم، ژنراتور، دوربین، گیت، شاهد نجات‌یافته و منابع منطقه.
- **Sector Streaming:** بارگذاری و تخلیه Sector بر اساس فاصله/اهمیت؛ Actor و اشیای persistent از داده بازسازی شوند.
- **World Feedback:** نشانه بصری و صوتی واضح برای فهمیدن اینکه محیط واقعاً تغییر کرده است.

### حلقه رفتاری مورد انتظار
1. بازیکن از Briefing و Recon فقط اطلاعات کشف‌شده را می‌بیند.
2. نقشه مسیرهای شناخته‌شده و ناشناخته را از هم جدا می‌کند.
3. بازیکن Approach و سپس مسیر/تعامل میدانی را انتخاب می‌کند.
4. جهان رویدادهای دارای منبع و شناسه پایدار ثبت می‌کند.
5. Patrol، دسترسی، NPC و مأموریت بعدی فقط بر اساس پیامدهای معتبر تغییر می‌کنند.
6. پس از Load، وضعیت معنادار بازسازی می‌شود؛ ذرات و شبیه‌سازی گذرا ذخیره نمی‌شوند.

### معیار پذیرش
- هر 15 مأموریت دارای گراف توپولوژی معتبر با Node/Edge یکتا و Objectiveهای canon باشد.
- هر مسیر ادعاشده از نظر Bounds، Collider، ارتفاع، NavMesh و Clearance بررسی شود.
- هیچ Edge به Node ناموجود یا Objective حذف‌شده اشاره نکند.
- تغییر مهم جهان پس از Save/Load باقی بماند و اجرای دوباره همان رویداد پیامد را دوبرابر نکند.
- بازیکن دست‌کم دو روش قابل‌اجرا برای رسیدن به Objectiveهای کلیدی داشته باشد؛ فقط در صورت تأیید فیزیکی صحنه، «مسیر جایگزین» اعلام شود.
- بودجه Actor/Prop/Physics/Memory و زمان Load برای Android تعریف و اندازه‌گیری شود.

### زیرمراحل اجرایی محور اول
- **W0 — Audit & Baseline:** استخراج تمام Mission Layout/Profile/Objective/Patrol/Prop، بررسی صحنه‌ها، تعیین مقیاس، مختصات، NavMesh و وضعیت فعلی تعاملات.
- **W1 — Mission Topology Contract:** تعریف مدل RouteNode/RouteEdge، انواع Node، پیش‌نیازها، خطر، ظرفیت، ارتفاع، شناسه پایدار و اعتبارسنجی گراف؛ بدون ادعای عبورپذیری فیزیکی.
- **W2 — 15 Mission Graphs:** ساخت گراف مستقل هر مأموریت از Insertion تا Extraction و مسیرهای جایگزین؛ اتصال Objective و Evidence با شناسه‌های فعلی.
- **W3 — Physical Traversal:** تبدیل Edgeها به مسیرهای واقعی؛ در/پنجره/پله/تونل/پشت‌بام، Collider، NavMesh Link، مسیرهای فرود و تست Capsule/LOS.
- **W4 — Interaction & World State:** تعاملات محیطی data-driven با پیش‌نیاز، هزینه، نتیجه، رویداد حافظه و پیامد منطقه‌ای.
- **W5 — Persistent World Reconstruction:** ذخیره وضعیت اشیای مهم و Sectorها با کلیدهای پایدار، سقف اندازه Save و Migration سازگار.
- **W6 — Adaptive World Response:** اتصال رویدادها به Patrol/Access/NPC/Extraction؛ واکنش‌ها باید قابل‌مشاهده و دارای مهلت/قواعد بازگشت باشند.
- **W7 — Streaming & Mobile Optimization:** Sector lifecycle، pooling، بازسازی deterministic، محدودیت حافظه و پروفایل Android.
- **W8 — Campaign Validation:** پیمایش هر 15 مأموریت، مسیرهای جایگزین، Save/Load، شکست Objective، retry و بازگشت از Main Menu.

**گام بعدی دقیق:** ابتدا W0 را با کد و داده واقعی کامل می‌کنیم؛ سپس W1 را به‌صورت قرارداد داده‌ای و Validator مستقل پیاده می‌کنیم. تا قبل از W3 هیچ گرافی به‌عنوان مسیر فیزیکی قابل عبور معرفی نمی‌شود.

## محور 2 — هوش مصنوعی دشمن و NPC
**Perception, Tactical Decision & Social Behaviour**

### زیرسیستم‌ها
- ادراک دیداری با FOV، برد، نور، حرکت، Occlusion و زمان مشاهده.
- ادراک صوتی با نوع محرک، شعاع، مانع، شدت، منبع و عدم‌قطعیت.
- ردپا و آثار محیطی با عمر، قابلیت کشف و کیفیت شواهد.
- Belief/Blackboard با آخرین موقعیت مشاهده‌شده، Confidence، زمان و Provenance؛ نه Transform زنده بازیکن.
- Alert State Machine: Calm، Suspicious، Investigating، Alerted، Combat، Search، Cooldown.
- Squad Coordinator برای تقسیم نقش، پوشش مسیر، درخواست کمک و جلوگیری از پیام‌های تکراری.
- Utility/Behavior policy با hysteresis و commitment window.
- نقش‌ها: Guard، Rifleman، Sniper، Commander، Rapid Response، Researcher، Security Operator.
- NPC غیرنظامی با Fear، Trust، Motivation، Memory و Dialogue Gates.

### ارتباط داستان/گیم‌پلی
صدای خاموش‌شدن ژنراتور می‌تواند گشت را به بررسی بکشاند؛ اما دشمن فقط در صورت شنیدن/دریافت گزارش معتبر از آن مطلع می‌شود. نجات شاهد اعتماد ایجاد می‌کند؛ تهدید غیرنظامی یا رهاکردن او در دیالوگ و پشتیبانی بعدی منعکس می‌شود.

### معیار پذیرش
- تست FOV/LOS/occlusion، تشخیص صوت، افت Confidence، گم‌کردن هدف و بازگشت به گشت.
- تأخیر ارتباط Squad و جلوگیری از Omniscience/Alert loop.
- تصمیم یکسان برای ورودی یکسان و Seed یکسان.
- هزینه CPU و تعداد تصمیم‌گیری در هر Tick روی Android اندازه‌گیری شود.

**گام بعدی دقیق:** پس از تثبیت Route Graph محور اول، Perception System را به Route Node/World Interaction وصل می‌کنیم؛ سپس Blackboard، Investigation, Alert Propagation و Patrol Adaptation را روی دشمنان واقعی صحنه‌ها فعال می‌کنیم.

## محور 3 — مبارزه و بقا
**Tactical Combat & Survival Simulation**

### زیرسیستم‌ها
Weapon Definition و Attachment؛ recoil/handling؛ Ballistics و projectile policy؛ Damage/Hit Zones/Armor؛ Cover Material/penetration؛ Inventory و scarcity؛ Medical decisions؛ status effects؛ environmental exposure؛ enemy resource policy.

### ایده‌های تکمیلی
- مهمات با نوع و کیفیت متفاوت؛ خشاب نیمه‌پر و تعویض تاکتیکی.
- آسیب اندام‌محور با اثر قابل‌فهم روی حرکت/هدف‌گیری، بدون شبیه‌سازی پزشکی غیرضروری.
- زخم و درمان چندمرحله‌ای؛ درمان سریع برای تثبیت، درمان کامل با منابع و زمان.
- منابع حیاتی بر اساس فصل/منطقه تغییر کنند؛ کمبود باید بازیکن را به انتخاب وادارد، نه grind.
- پوشش بر اساس Material و زاویه برخورد ارزیابی شود؛ ظاهر پوشش به‌تنهایی تضمین حفاظت نیست.

### معیار پذیرش
تست بالستیک deterministic، آسیب/زره، مصرف مهمات، درمان، ذخیره‌سازی Inventory و تعادل منابع؛ عملکرد با تعداد Projectile/Hit Query محدود و اندازه‌گیری‌شده.

**گام بعدی دقیق:** پس از تثبیت World Interaction و Route Risk، Cover Material و Ballistic Occlusion را به محیط متصل می‌کنیم؛ سپس Weapon Data، Damage Model، Medical و Survival را یکپارچه می‌سازیم.

## محور 4 — داستان تعاملی و حافظه جهان
**Branching Narrative, Evidence & Persistent Memory**

### زیرسیستم‌ها
Narrative State، Character Relationship Matrix، Evidence Provenance، Hypothesis Graph، Choice Consequence، Dialogue Gates، Campaign Ending Evaluator و Save Migration.

### ایده‌های تکمیلی
- هر شاهد دارای منبع، زمان، روش به‌دست‌آمدن، کیفیت، ارتباط و محدودیت باشد.
- فرضیه از چند شاهد مستقل پشتیبانی بگیرد؛ شواهد هم‌بسته امتیاز کاذب تولید نکنند.
- بازیکن بتواند «نامطمئن» باقی بماند؛ Journal میان Fact، Testimony، Reconstruction و Hypothesis تمایز بگذارد.
- دیالوگ از وضعیت واقعی شخصیت و دانش بازیکن تولید/انتخاب شود.
- سه پایان رسمی حفظ شوند، اما اپیلوگ و وضعیت شخصیت‌ها از زنجیره تصمیمات قبلی استخراج شود.

### معیار پذیرش
تست تناقض روایت، Evidence dependency، شواهد متناقض، فرضیه ناقص/اشتباه، Load قدیمی و سه پایان canon.

**گام بعدی دقیق:** اتصال Evidence و Character Dialogue به رویدادهای واقعی Route/Interaction؛ سپس ارزیابی فرضیه و پیامدهای روایی با WorldMemoryLedger.

## محور 5 — طراحی مأموریت و عملیات تاکتیکی
**Mission Design & Operational Flow**

### زیرسیستم‌ها
Briefing، Insertion، Recon، Objective Graph، Secondary Objectives، Evidence Flow، Dynamic Events، Extraction، Debrief و Campaign Director.

### ایده‌های تکمیلی
- هر مأموریت یک مسئله منحصربه‌فرد داشته باشد: قطع ارتباط، تخلیه شاهد، بازیابی آرشیو، عبور از منطقه آلوده، حفاظت از کاروان یا راستی‌آزمایی فرمان.
- ریتم مأموریت: آرامش/اکتشاف، تنش، مواجهه، بازیابی، تصمیم و پیامد.
- Objectiveهای اختیاری باید بر پایان/منابع/اطلاعات اثر واقعی داشته باشند.
- Extraction با هشدار، وضعیت مسیر و نجات‌یافتگان تغییر کند؛ اما شکست Extraction باید راه برگشت و fail-state روشن داشته باشد.

### معیار پذیرش
15 مسیر کمپین بدون soft-lock، Objective dependency معتبر، مسیرهای جایگزین تأییدشده و تست شکست/Retry/Extraction.

**گام بعدی دقیق:** استفاده از Route Graph محور اول برای تعریف Objective Dependency و Dynamic Event؛ سپس Campaign Director را به رخدادهای معتبر جهان وصل می‌کنیم.

## محور 6 — UI/UX و اطلاعات عملیاتی
**HUD, Tactical Map & Player Information**

### زیرسیستم‌ها
HUD، Tactical Map، Interaction Prompt، Inventory، Journal/Evidence Board، Dialogue، Debrief، Settings، Localization و Accessibility.

### ایده‌های تکمیلی
- نقشه بین «شناخته‌شده»، «حدس‌زده‌شده» و «نامعلوم» تمایز بصری داشته باشد.
- مسیر دشمن فقط پس از مشاهده/گزارش نمایش داده شود؛ نه از داده مخفی AI.
- اطلاعات مهم با اولویت و زمان مناسب ظاهر شوند؛ اعلان‌های غیرضروری مزاحم نباشند.
- فارسی/انگلیسی از کلیدهای Localization استفاده کنند؛ متن UI در کد hard-code نشود.
- کنترل لمسی، safe-area، اندازه فونت، کنتراست، remapping و کنترلر در طراحی اصلی لحاظ شوند.

### معیار پذیرش
تست ناوبری UI، وضوح روی نمایشگر موبایل، Localization، Safe Area، touch cancellation، accessibility و عدم افشای اطلاعات ناشناخته.

**گام بعدی دقیق:** نمایش Route Graph و سطح دانش نقشه را از داده واقعی محور اول تغذیه می‌کنیم؛ سپس Journal و Interaction UI را به رویدادهای واقعی متصل می‌سازیم.

## محور 7 — کیفیت فنی، تست و انتشار
**Architecture, Performance, QA & Release**

### زیرسیستم‌ها
Assembly boundaries، data validation، save/load/migrations، logging، crash recovery، profiling، Addressables/streaming policy، CI، build signing و release checklist.

### ایده‌های تکمیلی
- بودجه عملکرد برای دستگاه هدف تعریف شود: FPS پایدار، RAM، زمان بارگذاری، حجم Save، GC allocation و Draw Calls.
- CI فقط تست‌های واقعاً اجراشده را Pass اعلام کند؛ Unity tests skipped باید صریح بمانند.
- تست کمپین از شروع تا پایان و با Saveهای میانی اجرا شود.
- داده‌ها با schema version و validator کنترل شوند.
- هر Build دارای commit SHA، Unity version، target platform و manifest دارایی‌ها باشد.

### معیار پذیرش
CI قابل تکرار، Unity EditMode/PlayMode، Android build، تست دستگاه، Save/Load migration و گزارش Performance.

**گام بعدی دقیق:** هر قابلیت محورهای 1 تا 6 را به یک test contract تبدیل می‌کنیم؛ سپس QA کمپین و Build Pipeline را بر اساس نتایج واقعی توسعه می‌دهیم.

---

## 3. وابستگی و ترتیب اجرای بین‌محوری

| ترتیب | خروجی لازم | مصرف‌کننده بعدی |
|---|---|---|
| 1 | World topology، تعامل و persistence | AI، Combat، Mission، UI |
| 2 | Perception و واکنش تاکتیکی | Mission، Combat، Narrative |
| 3 | Combat/Survival data و نتیجه تعامل | Mission، Narrative، UI |
| 4 | Evidence/Choice/Memory | Mission، Dialogue، Ending |
| 5 | Objective/Route/Extraction orchestration | کل کمپین |
| 6 | نمایش وضعیت واقعی و سطح دانش بازیکن | تمام سیستم‌ها |
| 7 | تست، بودجه عملکرد و Release gates | همه محور‌ها به‌صورت پیوسته |

این ترتیب به معنی توقف QA تا پایان پروژه نیست؛ محور 7 از روز اول در قالب تست و اندازه‌گیری همراه هر مرحله اجرا می‌شود.

## 4. چرخه اجباری تحویل هر زیرمرحله

1. خواندن دستورهای مخزن و ممیزی کد، داده، Call Site و تست.
2. ثبت رفتار فعلی و مشکل قابل مشاهده برای بازیکن.
3. طراحی قرارداد داده و مالکیت سیستم.
4. پیاده‌سازی کوچک و عمودی در پروژه Unity اصلی.
5. افزودن تست منطق مستقل و تست اتصال.
6. اجرای Python/CI و Unity EditMode/PlayMode در صورت دسترسی.
7. بازبینی Diff برای شناسه‌های پایدار، Save compatibility، هزینه موبایل و سیستم موازی.
8. به‌روزرسانی مستندات و PR با تفکیک Pass/Skipped/Not Run.
9. تعیین معیار خروج و کار دقیق مرحله بعد.

## 5. گام اجرایی بعدی

**کار بعدی روی همین PR و همین شاخه: W0 — Audit & Baseline برای محور اول.**

تحویل W0 باید شامل این موارد باشد:
- جدول 15 مأموریت با Mission ID، Scene، Layout/Profile، Objective count، Patrol count، Prop count و Extraction.
- نقشه مختصات و مقیاس هر مأموریت و تشخیص layoutهای دست‌ساز از تولیدشده.
- فهرست تمام تعاملات موجود و وضعیت واقعی آن‌ها (runtime، data-only، editor-only یا design-only).
- گزارش Route/Navigation/Collider/LOS و نقاطی که نیازمند بررسی Scene View هستند.
- فهرست اشکالات، ریسک Save، ریسک Android و اولویت‌بندی W1.
- عدم تغییر محتوای canon یا Save تا زمانی که ممیزی و تست migration کامل نشده است.

**خروجی W0 نباید به‌عنوان پیاده‌سازی قابلیت جدید گزارش شود؛ خروجی آن یک baseline قابل اتکا برای قرارداد W1 است.**
