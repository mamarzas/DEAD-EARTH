# ممیزی داده و مصرف‌کننده‌های محور ۱ — فاز 1A

**تاریخ:** 2026-12-24  
**مبنای بررسی:** شاخه `main` با commit `120e8eac5433712bedfb0b268eb8a14531987f09`  
**وضعیت:** ممیزی منبع و قراردادهای داده انجام شد؛ اجرای Unity/Scene هنوز انجام نشده است.

---

## 1. دامنه بررسی

این ممیزی برای پاسخ به این پرسش انجام شد: «داده فعلی مأموریت‌ها دقیقاً کجا تعریف می‌شود، کدام سیستم آن را مصرف می‌کند، چه چیزهایی حقیقت معتبرند و Route Graph باید روی کدام قرارداد سوار شود؟»

فایل‌های مستقیم بررسی‌شده:

- `Assets/Resources/Landing.json`
- `Assets/Resources/Campaign/MissionLayouts.json`
- `Assets/Resources/Campaign/MissionWorldProfiles.json`
- `Assets/Scripts/World/FieldData.cs`
- `Assets/Scripts/World/LandingIsland.cs`
- `Assets/Scripts/World/CampaignMissionWorldBlockout.cs`
- `Assets/Scripts/Story/CampaignContent.cs`
- `Assets/Scripts/Story/CampaignDirector.cs`
- `Assets/Scripts/Story/CampaignMissionLayoutLibrary.cs`
- `Assets/Scripts/Story/CampaignMissionWorldProfileLibrary.cs`
- `Assets/Scripts/Story/CampaignMissionSceneCatalog.cs`
- `Assets/Scripts/Interaction/InteractionProbe.cs`
- `Assets/Scripts/World/WorldConsequenceRuntime.cs`
- `Assets/Scripts/World/WorldConsequenceModel.cs`
- `Assets/Scripts/World/WorldMemoryLedger.cs`

---

## 2. یافته‌های قطعی داده

### 2.1 کاتالوگ کمپین، مالک Objectiveهاست

در `CampaignContent.Missions` برای ۱۵ مأموریت، شناسه‌های Objective به‌صورت authored و پایدار تعریف شده‌اند. `CampaignDirector` مالک تکمیل Objective، پیشرفت مأموریت، choice، evidence و تغییر scene است.

**نتیجه معماری:** Route Graph نباید Objective catalog یا mission progression دوم بسازد. فقط باید به `missionId` و `objectiveId`های موجود ارجاع دهد. تکمیل Objective باید همچنان از `CampaignDirector.CompleteObjective` عبور کند.

### 2.2 Landing.json داده چند مأموریت فصل اول را در خود دارد

آمار مستقیم فایل:

- ۱۳ target؛
- ۱۰ enemy patrol؛
- ۱٬۷۰۳ prop؛
- ۱۳ شناسه target یکتا.

۱۳ شناسه target عبارت‌اند از:

`shore.radio`, `shore.medkit`, `shore.cache`, `shore.reach_relay`,  
`forest.map`, `forest.patrol`, `forest.disruptor`, `forest.free_eldraski`, `forest.trace`,  
`escape.smoke`, `escape.cave`, `escape.scout`, `escape.extract`.

در مقابل، `CampaignContent` برای 01-01 چهار Objective اصلی تعریف می‌کند؛ برای 01-02 پنج Objective و برای 01-03 چهار Objective دارد. بنابراین فایل Landing شامل targetهای هر سه مأموریت فصل اول است، اما مالکیت و مصرف هر target باید از mission ID و جریان runtime مشخص شود؛ نباید فرض کرد هر ۱۳ target هم‌زمان در یک مأموریت فعال‌اند.

### 2.3 MissionLayouts.json چهارده layout بعدی را دارد

- `schemaVersion = 1`
- دقیقاً ۱۴ layout برای مأموریت‌های 01-02 تا 05-03
- هر layout دارای environment و designNote است.
- هر layout در داده فعلی بین ۲ تا ۵ target، ۲ تا ۳ enemy و ۱۰ prop دارد.
- target IDهای هر layout با ترتیب Objectiveهای `CampaignContent` برای همان mission تطبیق داده می‌شوند.

نمونه داده واقعی:

| مأموریت | target | enemy | prop | نکته |
|---|---:|---:|---:|---|
| 01-02 | 5 | 3 | 10 | جنگل، کلبه مخابراتی، گشت و شاهد |
| 01-03 | 4 | 2 | 10 | دره رودخانه، غار و خروج |
| 02-01 | 3 | 3 | 10 | خط‌الرأس و دیده‌بانی |
| 03-01 | 3 | 3 | 10 | حریم پایگاه سیاه |
| 03-02 | 4 | 3 | 10 | آرشیو با هدف عمودی چهارسطحی در طراحی |
| 05-03 | 2 | 2 | 10 | پروتکل و حل نهایی |

**محدودیت:** وجود layout data به معنی وجود ساختمان نهایی، راه‌پله، تونل، چند طبقه قابل پیمایش یا سه مسیر کامل نیست. برای مثال، هدف verticalLevels در profile داده طراحی است؛ باید با هندسه و NavMesh واقعی تأیید شود.

### 2.4 MissionWorldProfiles.json برای هر ۱۵ مأموریت profile دارد

- `schemaVersion = 1`
- ۱۵ profile، دقیقاً یک مورد برای هر مأموریت.
- `CampaignMissionWorldProfileLibrary.ValidateAgainstCampaign` bounds، route length، terrain relief، verticalLevels، playtime و policy مقیاس را اعتبارسنجی می‌کند.
- برای 01-01 مقیاس runtime عمداً غیرفعال است؛ ۱۴ مأموریت بعدی از فضای محلی legacy به عرض/طول مأموریت تبدیل می‌شوند.
- تبدیل X/Z انجام می‌شود؛ Y مستقل می‌ماند.

**ریسک مهم:** Route Graph باید coordinate space و mission profile را صریح ثبت کند. نباید مختصات world-meters یک graph دوباره به‌عنوان مختصات legacy (حدود X=-18..18 و Z=0..288) تبدیل شود.

---

## 3. زنجیره مصرف داده

زنجیره‌ای که از source تأیید شد:

1. `CampaignContent.Missions` شناسه مأموریت و Objective IDهای canonical را تعریف می‌کند.
2. `CampaignMissionLayoutLibrary`، `MissionLayouts.json` را از Resources می‌خواند و برای ۱۴ مأموریت بعدی layout را پیدا می‌کند.
3. `CampaignMissionLayoutLibrary.ValidateAgainstCampaign` تعداد layoutها، target count، ترتیب target ID، bounds مختصات، مدل target و patrol data را کنترل می‌کند.
4. `CampaignMissionWorldProfileLibrary` profile ابعاد را از Resources می‌خواند و تبدیل local-to-world را انجام می‌دهد.
5. `LandingIsland` از `LandingData` floor، prop sectors، collisionهای ساده و NavMesh build را می‌سازد؛ برای مأموریت‌های scale شده مختصات را با profile تبدیل می‌کند.
6. `CampaignMissionWorldBlockout` landmarkهای بصری مأموریت‌های بعدی را می‌سازد. در comment کلاس تصریح شده که این landmarkها non-colliding هستند و traversal/objective/NavMesh مالک دیگری دارند.
7. `InteractionProbe` ابتدا raycast مستقیم به `IInteractable` را بررسی می‌کند و سپس به هدف proximity فعلی fallback می‌کند.
8. `CampaignDirector` تکمیل Objective را اعتبارسنجی و persist می‌کند.
9. `WorldConsequenceRuntime` پیامدهای منطقه‌ای را اعمال می‌کند؛ `WorldMemoryLedger` رویدادهای مهم کمپین و observation بازیکن را ثبت می‌کند.

### پیام معماری

Route Graph باید بین authored mission data و scene traversal قرار بگیرد؛ نه جایگزین CampaignDirector، نه جایگزین LandingIsland، نه مالک Save. وظیفه آن توصیف اتصال فضایی/دسترسی/affordance است و adapter صحنه باید صحت هندسی آن را اثبات کند.

---

## 4. شکاف Route Graph که با source تأیید شد

در فایل‌های بررسی‌شده قرارداد مستقل `RouteNode`/`RouteEdge`، validator اتصال مسیر و mission graph runtime پیدا نشد. در عوض:

- layout فعلی نقاط target، patrol و prop را توصیف می‌کند؛
- world profile bounds و coordinate mapping را تعریف می‌کند؛
- blockout landmarkهای غیرقابل برخورد می‌سازد؛
- NavMesh توسط `LandingIsland` ساخته می‌شود؛
- interaction از raycast/proximity عبور می‌کند.

پس هنوز داده‌ای که صریحاً بگوید «از node A به B با traversal mode X و شرط access Y می‌توان رفت» در قرارداد فعلی وجود ندارد.

**این یک gap معماری است، نه ادعای bug در سیستم موجود.** سیستم فعلی برای mission layout ساده و patrol پایه ساخته شده؛ Route Graph قابلیت جدیدی است که باید به‌صورت افزایشی وارد شود.

---

## 5. ریسک‌های داده‌ای و تصمیم‌های لازم قبل از schema نهایی

### R1 — دو فضای مختصات

`Landing.json` برای opening mission و داده‌های فصل اول، و `MissionLayouts.json` برای مأموریت‌های بعدی، مختصات محلی متفاوت/تکرارشونده دارند. `MissionWorldProfile` فقط برای 01-02 به بعد scale می‌کند.

**تصمیم:** هر graph باید `coordinateSpace = mission-local-v1` یا `world-meters-v1` داشته باشد؛ transform فقط یک‌بار اعمال شود.

### R2 — Objective ID را با Node ID یکی نکنیم

یک Objective ممکن است از چند node/route قابل دسترسی باشد؛ چند Objective نیز ممکن است در یک فضای عملیاتی مشترک رخ دهند.

**تصمیم:** node/edge IDهای مستقل باشند و `objectiveBindings` صرفاً ارجاع به Objective IDهای canonical بدهند.

### R3 — Landmark بصری معادل collider یا مسیر نیست

`CampaignMissionWorldBlockout` عمدتاً visual landmark می‌سازد و خودش traversal graph نیست.

**تصمیم:** node فقط وقتی `traversalReady` محسوب شود که scene adapter geometry/collider/NavMesh/connector را تأیید کند.

### R4 — VerticalLevels صرفاً metadata است

وجود مقدار ۴ یا ۵ در profile اثبات‌کننده چندطبقه قابل پیمایش نیست.

**تصمیم:** هر vertical connector باید endpoint، ارتفاع، traversal mode و NavMesh/scene reference معتبر داشته باشد؛ connector missing نباید فعال شود.

### R5 — Region consequence و object state دو سطح متفاوت‌اند

مدل منطقه‌ای فعلی مقادیری مثل alert، power integrity و supply level را ذخیره می‌کند. این مقادیر جایگزین state یکتای دوربین یا در نیستند.

**تصمیم:** برای objectهای پایدار یک state contract کوچک لازم است؛ فقط eventهای meaningful به مدل منطقه‌ای موجود map شوند.

### R6 — Save ownership

`CampaignDirector` و `AdventureSaveSystem` مسئولیت‌های موجود دارند.

**تصمیم:** هیچ `RouteGraphManager` یا `MissionProgressManager` با state موازی ساخته نشود. persistence از قرارداد Save فعلی عبور کند و schema جدید تنها پس از اثبات نیاز اضافه شود.

---

## 6. تصمیم پیشنهادی (ADR candidate)

1. فایل‌های فعلی campaign حفظ شوند؛ Route Graph در یک catalog مستقل نسخه‌دار اضافه شود.
2. Graph فقط node/edge/access/objective binding/sector metadata را نگهداری کند؛ متن روایت و mission progression را تکرار نکند.
3. برای هر graph coordinate space و content revision صریح باشد.
4. یک pure C# domain/validator مستقل از Unity نوشته شود؛ Unity adapter فقط NavMesh/scene object resolution را انجام دهد.
5. validator ابتدا در Python/static CI یا EditMode با fixture اجرا شود؛ ترجیح نهایی به pipeline فعلی مخزن وابسته است.
6. اولین fixtureها فقط برای 01-01 تا 01-03 باشند؛ از توسعه graphهای مأموریت‌های ۲ تا ۵ قبل از اثبات slice خودداری شود.
7. object state persistence فقط برای دو interactable واقعی slice پیاده شود؛ Save schema بدون نیاز واقعی ارتقا نیابد.

---

## 7. Gate خروج از فاز 1A

| معیار | وضعیت |
|---|---|
| Mission ID و Objective ID canonical شناسایی شدند | Pass — source |
| ساختار Landing/Layouts/Profiles و تعداد داده‌ها استخراج شد | Pass — source |
| مصرف‌کننده‌های اصلی data mapping شناسایی شدند | Pass — source |
| تفاوت coordinate space و scaling policy ثبت شد | Pass — source |
| نبود Route Graph مستقل در فایل‌های بررسی‌شده ثبت شد | Pass — source review |
| هندسه واقعی و اتصال NavMesh در Unity بررسی شد | Pending — نیازمند Unity Editor |
| دو ورودی واقعی و مسیرهای قابل پیمایش 01-02 تأیید شد | Pending — نیازمند scene inspection |
| schema نهایی و fixtureهای graph تصویب/پیاده شدند | Pending — فاز 1B |
| Unity compile/EditMode/PlayMode و Android QA | Pending — runner/device |

**نتیجه:** فاز 1A در سطح بررسی داده و source تکمیل شده است؛ بخش scene/runtime verification آن باز است. مرحله بعد فاز 1B است: ADR نهایی و fixtureهای Route Graph برای سه مأموریت فعال، با مختصات واقعی و بدون حدس درباره هندسه.
