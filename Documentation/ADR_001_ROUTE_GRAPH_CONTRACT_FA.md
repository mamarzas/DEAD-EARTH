# ADR-001 — قرارداد Route Graph مأموریت‌ها

- **وضعیت:** Accepted for data contract; runtime integration deferred
- **تاریخ:** 2026-12-24
- **دامنه:** Axis 1 / Phase 1B
- **تصمیم‌گیرنده فنی:** DEAD-EARTH project engineering

## Context

مخزن سه منبع حقیقت مستقل اما مرتبط دارد:
1. `CampaignContent.Missions` شناسه مأموریت و Objective IDهای canonical را تعریف می‌کند.
2. `Landing.json` داده فضایی opening mission و اهداف فصل اول را در قالب مختصات legacy نگه می‌دارد.
3. `MissionLayouts.json` برای مأموریت‌های 01-02 تا 05-03 layout جدا دارد؛ `MissionWorldProfiles.json` policy تبدیل مختصات را تعیین می‌کند.

`LandingIsland` برای مأموریت‌های بعد از 01-01، ریشه/sectorها را با scale پروفایل مقیاس می‌دهد. `CampaignMissionWorldProfileLibrary.MapPosition` نیز همان تبدیل را به‌صورت مستقل ارائه می‌کند. اعمال هر دو مسیر روی graph مختصات محلی، double scaling ایجاد می‌کند.

همچنین blockout بصری مأموریت‌ها به‌تنهایی collider، NavMesh connectivity، stair/ladder link یا مسیر قابل پیمایش را اثبات نمی‌کند.

## Decision

### D1 — مالکیت داده

- CampaignDirector تنها مالک progression و تکمیل Objective باقی می‌ماند.
- Route Graph فقط به mission/objective IDهای canonical ارجاع می‌دهد.
- graph منبع دوم برای متن Objective، پیشرفت کمپین، choice، evidence یا save state نیست.
- داده graph در فایل مستقل `Assets/Resources/RouteGraphs/<mission>.json` قرار می‌گیرد.

### D2 — فضای مختصات

قرارداد نسخه 1 برابر `mission-layout-local-xz-v1` است:
- X در بازه legacy `[-18, 18]`
- Z در بازه legacy `[0, 288]`
- ارتفاع Y در graph ذخیره نمی‌شود؛ ارتفاع و سطح قابل پیمایش متعلق به scene adapter است.
- adapter باید نقطه را با `missionRoot.TransformPoint(localPosition)` به فضای world ببرد.
- چون transform ریشه مأموریت scale پروفایل را برای مأموریت‌های بعد از 01-01 اعمال می‌کند، adapter حق ندارد `MapPosition` یا scale پروفایل را دوباره اعمال کند.
- برای 01-01، policy فعلی `applyRuntimeScale=false` حفظ می‌شود.

### D3 — تفکیک Objective و Node

Node ID مستقل و پایدار است. هر node می‌تواند به یک Objective موجود bind شود؛ Objective ID هرگز از Node ID تولید یا بازنویسی نمی‌شود. یک Objective در نسخه‌های آینده می‌تواند چند interaction/approach node داشته باشد، اما تکمیل آن همچنان به CampaignDirector واگذار می‌شود.

### D4 — قابلیت پیمایش و اعتماد

- edge دارای `runtimeEnabled=false` تا وقتی scene adapter اتصال واقعی را با NavMesh/physics/connector بررسی نکرده باشد.
- edgeهای فاز 1B صرفاً candidate topology هستند؛ مسیر واقعی، فاصله قابل پیمایش یا stealth viability را ادعا نمی‌کنند.
- node anchor نیز فقط یک مختصات هدف authored است؛ وجود collider یا نقطه ایستادن قابل دسترس را تضمین نمی‌کند.
- connector عمودی در نسخه 1 نیازمند scene reference، دو endpoint معتبر، traversal mode و NavMeshLink/معادل آن است. نبود هرکدام به معنی edge غیرفعال است.

### D5 — گشت دشمن

گشت‌ها به‌عنوان `threatBindings` جدا از player traversal graph ثبت می‌شوند. patrol segment دشمن مسیر قابل استفاده بازیکن نیست و نباید به‌عنوان edge گراف بازیکن مصرف شود.

### D6 — Save و تغییرات جهان

Route Graph authored content است و در Save کپی نمی‌شود. فقط runtime deltaهای واقعی (مثل وضعیت در/دوربین/ژنراتور) در مالک Save موجود ثبت می‌شوند. این ADR مجوز ساخت Save Manager یا World State Manager موازی نیست. پیش از ذخیره object state، یک interactable واقعی باید در vertical slice انتخاب و schema موجود بررسی شود.

### D7 — فعال‌سازی

Graph فقط وقتی قابل استفاده runtime می‌شود که:
1. همه nodeها به scene object/anchor واقعی resolve شوند؛
2. NavMesh/physics query اتصال مورد انتظار را تأیید کند؛
3. edge از نظر traversal/access معتبر باشد؛
4. تمام objective bindingها با CampaignContent تطبیق داشته باشند؛
5. هیچ transform دو بار scale نشود.

در غیر این صورت edge در runtime حذف/غیرفعال می‌ماند؛ fallback باید رفتار فعلی mission را حفظ کند.

## Alternatives considered

| گزینه | رد/پذیرش | دلیل |
|---|---|---|
| Route Graph درون CampaignContent | رد | coupling داستان و navigation و افزایش ریسک save contract |
| تولید graph از فاصله بین Objectiveها | رد | فاصله هندسی، وجود مسیر را ثابت نمی‌کند |
| استفاده مستقیم از world meters برای همه مأموریت‌ها | رد | 01-01 و mission layouts policy متفاوت دارند؛ double transform محتمل است |
| patrolها به‌عنوان edge بازیکن | رد | مسیر AI دشمن و affordance بازیکن دو مفهوم مستقل‌اند |
| manager و save مستقل برای graph | رد | منبع حقیقت و persistence موازی ایجاد می‌کند |

## Consequences

**مثبت**
- شناسه‌های پایدار و مرزبندی روشن مسئولیت‌ها.
- جلوگیری از double scaling.
- graph قابل lint و diff در Git.
- قابلیت گسترش به access conditions، stealth, vertical connectors و mission state.

**هزینه/محدودیت**
- fixture فعلی مسیرهای playable را تأیید نمی‌کند.
- فعال‌سازی runtime به scene inspection و Unity test نیاز دارد.
- باید coordinate transform در هر scene adapter یک بار و فقط یک بار انجام شود.

## Exit criteria فاز 1B

- schema و قرارداد مختصات تثبیت شده باشد.
- fixture سه مأموریت اول با objective catalog و spatial data تطبیق کند.
- validator بدون dependency خارجی، node/edge references، bounds، objective parity، source coordinates و scaling policy را کنترل کند.
- تست‌های مثبت و منفی validator اجرا شوند.
- تمام edgeهای unverified غیرفعال بمانند.

## Next phase

**فاز 1C:** بررسی Scene/Prefab واقعی 01-02 در Unity، ثبت scene object anchors و NavMesh evidence، سپس ساخت pure C# domain model و Unity adapter محدود. تا پیش از آن هیچ edge از این fixtureها runtime فعال نمی‌شود.
