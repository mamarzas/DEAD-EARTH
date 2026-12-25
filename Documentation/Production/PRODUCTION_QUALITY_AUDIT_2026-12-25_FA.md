# DEAD-EARTH — ممیزی کیفیت تولید (Production Quality Audit)

**تاریخ مبنا:** 2026-12-25  
**مخزن:** \`mamarzas/DEAD-EARTH\`  
**شاخه مبنا:** \`main\`  
**Commit مبنا:** \`2256388bcea2be97db8485880ece72ff723577e1\`  
**نسخه Unity اعلام‌شده:** \`6000.7.1f1\`  
**هدف محصول:** بازی آفلاین، تک‌نفره، سوم‌شخص و بقا برای Android  
**نوع ممیزی:** بررسی ساختار Git، فایل‌های canonical، مستندات، قراردادهای داده، کد قابل‌مشاهده و نتایج واقعی GitHub Actions

---

## 1. حکم اجرایی

DEAD-EARTH در حال حاضر یک پایه فنی قابل‌توجه دارد: کدهای جداگانه برای حرکت، مبارزه، ادراک و تاکتیک دشمن، ذخیره‌سازی، کمپین، صدا، بدن و فیزیولوژی شخصیت، محیط Red Bay، ابزارهای تولید دارایی و مجموعه‌ای از validatorها در مخزن وجود دارد.

اما فاصله مهمی بین «وجود زیرساخت در سورس» و «یک تجربه کامل، پایدار، یکپارچه و اثبات‌شده در دستگاه Android» باقی مانده است. گلوگاه اصلی پروژه در این مرحله کمبود کلاس یا سند جدید نیست؛ گلوگاه، بازتولیدپذیری پروژه Unity، اتصال سیستم‌ها در یک vertical slice واقعی، تکمیل محتوای قابل‌بازی Chapter 01 و عبور از آزمون‌های Unity و دستگاه فیزیکی است.

**نتیجه ممیزی:** پروژه از نظر source-level دارای زیرساخت‌های جدی است، اما بر اساس شواهد فعلی هنوز نمی‌توان آن را Unity-verified، Android-ready، release-ready یا AAA production-approved اعلام کرد.

### مهم‌ترین یافته‌ها

| اولویت | حوزه | یافته قابل اثبات | اثر |
|---|---|---|---|
| P0 | Unity / Repository | CI شاخه main در commit مبنا در ممیزی ساختاری شکست خورده است؛ یک فایل C# اصلی metadata پایدار ندارد. | وضعیت main در CI قرمز است و بازتولیدپذیری پروژه آسیب می‌بیند. |
| P0 | Project reproducibility | \`Packages/packages-lock.json\` و \`ProjectSettings/ProjectSettings.asset\` در ریشه canonical وجود ندارند. | import تمیز Unity هنوز اثبات نشده است. |
| P0 | Runtime verification | اجرای Unity EditMode/PlayMode و Android build در CI اخیر اجرا نشده‌اند. | کامپایل واقعی، رفتار runtime و APK/AAB اثبات نشده‌اند. |
| P0 | Campaign | از ۱۵ مأموریت catalog، فقط ۳ مأموریت Chapter 01 به مسیر gameplay فعال متصل‌اند؛ فصل‌های ۰۲ تا ۰۵ هنوز محتوای کامل قابل‌بازی نیستند. | محصول هنوز یک campaign کامل ۵ فصلی نیست. |
| P0 | Mobile performance | داده اندازه‌گیری‌شده CPU/GPU، حافظه، دما و frame pacing روی دستگاه واقعی در شواهد بررسی‌شده وجود ندارد. | هیچ ادعای performance target قابل تأیید نیست. |
| P1 | Enemy AI / Roster | ۱۰ spawn در Chapter 01 وجود دارد، اما فقط ۲ خانواده مدل runtime متمایز: Sentry و Warden. | تعداد spawn نباید به‌عنوان تنوع roster گزارش شود. |
| P1 | Character / Animation | پایه procedural embodiment و physiology وجود دارد؛ اما پوشش نهایی clip/rig/face و QA تغییرشکل در محتوای قابل‌ردیابی اثبات نشده است. | کیفیت نهایی انیمیشن و اجرای بدن هنوز sign-off نشده است. |
| P1 | Environment / Rendering | ابزارهای سازنده Red Bay و shaderها موجودند، اما خروجی‌های نهایی Editor-generated و بررسی بصری/device هنوز تأیید نشده‌اند. | وجود Builder معادل محیط نهایی buildشده نیست. |
| P1 | Audio | ۱۱۳ فایل OGG وجود دارد؛ ۸ مسیر در manifest صوتی به فایل موجود resolve نمی‌شوند؛ ۱۶ فایل فیزیولوژیک هنوز در شاخه main نصب نشده‌اند. | برخی eventها هنوز فاقد payload صوتی قابل resolve هستند. |
| P1 | Production control | ۱۲ Pull Request باز در شاخه‌های مختلف وجود دارد؛ تعدادی روی زیرسیستم‌های مشترک کار می‌کنند. | خطر تداخل، عقب‌ماندن main و ادغام نسخه‌های قدیمی وجود دارد. |

---

## 2. روش ممیزی و سطح اعتبار شواهد

برای جلوگیری از اشتباه گرفتن مستندات با محصول واقعی، هر یافته در یکی از این سطوح قرار می‌گیرد:

| سطح | تعریف | وضعیت در این ممیزی |
|---|---|---|
| S0 — Repository evidence | فایل، سورس، صحنه، prefab، manifest یا داده واقعاً در Git وجود دارد. | بررسی شد. |
| S1 — Static CI evidence | validatorهای Python و قراردادهای repository در GitHub Actions اجرا شده‌اند. | بخشی از آن بررسی شد. |
| S2 — Unity Editor evidence | Unity import/compile، EditMode، PlayMode و تولید build در Editor اجرا شده‌اند. | در runهای بررسی‌شده اجرا نشده است. |
| S3 — Device / Human QA | آزمون روی Android واقعی، بررسی بصری، شنود انسانی، profiling و thermal soak انجام شده است. | در شواهد بررسی‌شده موجود نیست. |

عبارت‌هایی مانند «پیاده‌سازی شده» در این سند به معنای وجود سورس یا قرارداد داده است؛ نه به معنای آن‌که ویژگی در بازی نهایی اجرا، شنود، اندازه‌گیری و تأیید شده باشد.

### محدوده و موجودی بررسی‌شده

- Git tree شاخه main شامل ۲٬۹۳۶ entry، از جمله ۲٬۶۸۸ فایل و ۲۴۸ پوشه است.
- پوشه canonical یعنی \`Assets/\` شامل ۹۳۵ فایل tracked و حدود ۴۶٫۷ میلیون بایت داده است.
- در \`Assets/\` تعداد ۱۴۸ فایل C#، تعداد ۱۶ صحنه Unity، سه prefab، ۴۳ payload مدل \`.bytes\`، تعداد ۲۴ فایل GLB، تعداد ۱۷ فایل FBX، سه shader و ۱۱۳ فایل OGG قابل‌شمارش است.
- نسخه Editor در \`ProjectSettings/ProjectVersion.txt\` برابر Unity \`6000.7.1f1\` ثبت شده است.
- در \`Packages/manifest.json\`، URP با نسخه \`17.7.0\`، Test Framework با نسخه \`1.8.0\`، UGUI با نسخه \`2.7.0\` و glTFast با نسخه \`6.21.0\` اعلام شده‌اند.

این آمار شمارش Git tree است؛ تعداد فایل به‌تنهایی معیار کیفیت مدل، متریال، rig، عملکرد یا آمادگی تولید نیست.

---

## 3. معماری canonical و سلامت Repository

### 3.1 ریشه فعال پروژه

ریشه canonical بازی همان پروژه Unity در ریشه repository است:

- \`Assets/\`
- \`Packages/\`
- \`ProjectSettings/\`

دو درخت زیر فقط مرجع تاریخی/import هستند و نباید با ریشه اصلی ادغام کامل شوند:

- \`DEAD-EARTH/\`
- \`IMPORT_EXTRACTED/DEAD-EARTH/\`

این مرزبندی در README و \`AGENTS.md\` صریح است. هر اسکریپت build، import یا CI باید از ریشه repository اجرا شود و نباید به پوشه‌های تاریخی به‌عنوان پروژه فعال وابسته باشد.

### 3.2 موارد ساختاری با اولویت P0

**الف) فایل‌های تولیدشده توسط Unity غایب‌اند**

در ریشه canonical این دو فایل وجود ندارند:

- \`Packages/packages-lock.json\`
- \`ProjectSettings/ProjectSettings.asset\`

این فایل‌ها نباید با دست و بر اساس حدس ساخته شوند. راه صحیح: باز کردن ریشه repository در Unity نسخه pinned، اجازه دادن به Package Manager برای resolution واقعی، بررسی تنظیمات تولیدشده و سپس commit کردن خروجی Editor است.

**ب) metadata دارایی‌ها ناقص است**

مقایسه فایل‌های importable با companion \`.meta\` نشان داد:

- یک فایل اصلی C# فاقد metadata است: \`Assets/Editor/RedBayModularPropKitImporter.cs\`.
- ۴۹ payload قابل‌import دیگر نیز در snapshot مبنا فاقد companion metadata هستند؛ عمدتاً GLB/FBX/OBJ و بعضی JSONهای importشونده.

برای فایل C#، این نقص مستقیماً در validator ساختار Unity به خطا تبدیل شده است. برای payloadهای واردشونده، شناسه GUID نباید توسط اسکریپت حدس زده یا دستی جعل شود؛ Unity Editor باید metadata را تولید کند و تغییرات پس از import بازبینی شوند.

**رفع موجود اما هنوز ادغام‌نشده:** Pull Request شماره ۱۱۲ فایل \`Assets/Editor/RedBayModularPropKitImporter.cs.meta\` را اضافه کرده است. این PR در زمان ممیزی Draft و باز است؛ بنابراین رفع آن در main انجام‌شده محسوب نمی‌شود.

### 3.3 حجم آرشیو و کپی‌های تاریخی

در ریشه repository شش فایل آرشیوی/چندبخشی با مجموع حدود ۱۰۱٫۲ میلیون بایت وجود دارد. علاوه بر آن:

- درخت تاریخی \`DEAD-EARTH/\`: حدود ۸۰۲ فایل و ۲۴٫۶ میلیون بایت.
- درخت تاریخی \`IMPORT_EXTRACTED/\`: حدود ۷۶۶ فایل و ۲۲٫۲ میلیون بایت.

این موارد لزوماً باید فوراً حذف شوند؛ ممکن است نقش recovery/provenance داشته باشند. اما باید سیاست نگهداری مشخص شود: مالک هر archive، منبع، checksum، استفاده‌کننده، تاریخ انقضا و شرط حذف. تا وقتی این بررسی انجام نشده، نه ادغام‌شان امن است و نه حذف خودکارشان.

### 3.4 چندشاخه‌ای شدن توسعه

در زمان snapshot تعداد ۱۲ Pull Request باز وجود داشت. موضوع‌های آن‌ها شامل rebuild جهان، pipeline شخصیت، محیط Red Bay، HUD، campaign، audio و archive import است. این حوزه‌ها برخی فایل‌ها و قراردادهای مشترک دارند.

ریسک فنی: ادغام هم‌زمان شاخه‌هایی که هر کدام نسخه متفاوتی از Builder، scene contract، manifest یا runtime owner دارند می‌تواند regression ایجاد کند، حتی اگر هر شاخه به‌تنهایی CI سبز داشته باشد.

**قاعده پیشنهادی:** ادغام سریالی و بر اساس dependency graph؛ هر PR باید روی آخرین main rebase/compare شود، changed-file overlap بررسی شود و پس از هر merge، CI روی commit جدید main دوباره اجرا شود. PRهای تاریخی #24 و #36 نباید بدون بازبینی diff و جداسازی تغییرات غیرمرتبط یک‌جا merge شوند.

---

## 4. وضعیت CI و مرز تأیید

### 4.1 main در commit مبنا

GitHub Actions run شماره \`51709117180\`، Unity CI run #953، روی commit مبنای main در 2026-12-25 شکست خورده است.

مراحل زیر موفق بودند:

- قرارداد Causal World Memory
- تست‌های reference model
- بررسی whitespace
- audit مدل‌های دشمن
- اعتبارسنجی catalog گسترش شخصیت‌ها
- validator اسکریپت‌های Campaign Director
- validator audio/loot
- manifest دارایی‌های سینمایی Red Bay
- validator پانزده scene و layout مأموریت
- validator مقیاس جهان و mapping مختصات

مرحله **Audit ساختار پروژه Unity و یکپارچگی GUID** شکست خورد. علت قابل ردیابی، metadata غایب فایل \`RedBayModularPropKitImporter.cs\` است. در نتیجه مرحله readiness بعدی skip شد.

### 4.2 شاخه PR #112

روی head شاخه PR #112، اجرای Unity CI شماره #957 در تاریخ 2026-12-25، validatorهای static و audit ساختار را با موفقیت گذرانده است. این شاهد مفیدی است که اصلاح metadata و validator افزوده‌شده در آن شاخه با قرارداد static فعلی سازگارند.

اما این اجرای CI نیز **Unity Editor tests و Android build را اجرا نکرده است**؛ job مربوطه skipped شده است. همچنین خود PR #112 هنوز Draft است و payloadهای WAV فیزیولوژیک را به‌صورت فایل‌های نصب‌شده داخل \`Assets/\` تحویل نمی‌دهد؛ installer و قرارداد نصب را فراهم می‌کند.

### 4.3 معنی «CI سبز»

CI سبز فعلی در این مسیر به معنی پاس‌شدن validatorهای repository است. در حال حاضر، این موارد به‌عنوان نتیجه اجراشده اثبات نشده‌اند:

- Unity package resolution و import تمیز
- کامپایل کامل Runtime و Editor assemblies
- اجرای EditMode tests
- اجرای PlayMode tests
- تولید Android ARM64 IL2CPP build
- اجرای بازی روی دستگاه فیزیکی
- کیفیت بصری/شنیداری و profiling واقعی

**Gate:** تا زمانی که Unity license و prerequisites فراهم نشده‌اند و artifact/log معتبر تولید نشده، نباید Unity test pass یا Android build pass گزارش شود.

---

## 5. ممیزی سیستم‌های بازی

### 5.1 Campaign و Mission Flow — اولویت P0

**شواهد موجود**

- catalog داستانی: پنج فصل و پانزده مأموریت.
- پانزده صحنه مأموریت به‌علاوه صحنه منو در \`Assets/Scenes/\`.
- مسیر gameplay فعال فعلی: مأموریت‌های 01-01، 01-02 و 01-03.
- فصل‌های ۰۲ تا ۰۵ دارای داده/طرح و صحنه‌های mission-specific هستند، اما مطابق README هنوز محیط‌های blockout/greybox هستند؛ محتوای کامل و تأییدشده playable محسوب نمی‌شوند.
- \`CampaignDirector\` مالک اصلی progression است و باید تنها مرجع تغییر وضعیت campaign باقی بماند.

**نقص اصلی**

وجود پانزده scene و پانزده mission definition به معنی وجود پانزده مأموریت کامل نیست. برای ادامه تولید، هر مأموریت باید از نظر route، encounter، objective، interaction، narrative beat، checkpoint، save/load، debrief و replayability به یک مسیر قابل‌بازی تبدیل شود.

**اصلاح**

ابتدا مسیر 01-01 → 01-02 → 01-03 به‌صورت end-to-end تثبیت شود. سناریوهای مرگ، checkpoint recovery، انتخاب داستانی، جمع‌آوری evidence، ذخیره ناقص/قطع‌شده، pause/resume و cold restart پوشش داده شوند. پس از آن توسعه فصل‌های بعدی به ترتیب dependency آغاز شود.

**معیار پذیرش**

بازیکن بتواند Chapter 01 را از شروع تا پایان چند بار تکمیل کند؛ objectiveها و انتخاب‌ها پس از restart درست بمانند؛ هیچ softlock یا checkpoint غیرقابل‌بازی رخ ندهد؛ و تمام سناریوها در Unity PlayMode و تست انسانی تکرارپذیر باشند.

### 5.2 Enemy AI و Tactical Decision — اولویت P0/P1

**فایل‌ها و زیرسیستم‌های اصلی**

- \`Assets/Scripts/Combat/EnemyCombatBrain.cs\`
- \`Assets/Scripts/Combat/EnemyAgentMemory.cs\`
- \`Assets/Scripts/Combat/EnemySquadCoordinator.cs\`
- \`Assets/Scripts/Combat/EnemyTacticalUtility.cs\`
- \`Assets/Scripts/Characters/PerceptionNoiseBus.cs\`
- \`Assets/Scripts/Combat/CombatNoiseBus.cs\`

**آنچه در سورس دیده می‌شود**

چرخه state دشمن، perception، hearing، investigate/search، combat lifecycle، memory و tactical utility وجود دارد. ممیزی قبلی نیز اصلاح‌هایی مثل action hysteresis، رد کردن ورودی non-finite، محدودسازی پیام‌های squad و coalescing گزارش‌های تکراری را ثبت کرده است.

**شکاف‌ها**

- تصمیم‌گیری هنوز به Utility scoreهای authored متکی است و باید با سناریوهای کالیبره‌شده ارزیابی شود.
- تصمیم انتخاب‌شده باید از action execution جدا و قابل‌ردیابی باشد.
- گزارش squad باید observer، timestamp، confidence، uncertainty، TTL و hop count داشته باشد؛ انتقال اطلاعات نباید باعث omniscience یا انتقال نامحدود اطلاعات شود.
- cover slotها باید داده واقعی درباره exposure، concealment، occupancy، approach cost و peek direction داشته باشند.
- AI باید در شرایط loss of sight، صدای فریبنده، مسیر مسدود، stale intel و مرگ عضو squad تست شود.
- تصمیم‌های تاکتیکی باید commitment window/hysteresis داشته باشند تا با تغییر کوچک score دچار thrashing نشوند.

**نکته roster**

در \`Landing.json\` ده ورودی spawn وجود دارد، اما فقط دو model key مستقل runtime یعنی \`Sentry\` و \`Warden\` دیده می‌شود. فایل‌های متعدد \`.bytes\` را نباید به‌عنوان تعداد شخصیت‌های دشمن شمرد؛ بعضی payloadها variant موبایل یا مدل محیط هستند.

**معیار پذیرش**

سناریوهای deterministic با seed ثابت، ورودی‌های یکسان و outcomeهای قابل‌مقایسه؛ decision trace برای هر انتخاب؛ و تضمین اینکه دشمن فقط از مشاهده مستقیم یا report معتبر و با تأخیر اطلاعات می‌گیرد.

### 5.3 Combat و Weapon Handling — اولویت P1

**پایه موجود**

\`WeaponController.cs\`، \`WeaponDefinition.cs\`، damage، ammo/reload، recoil/spread و مسیرهای hit در سورس وجود دارند. دو تعریف سلاح AR4 و K9 در audit داده/گیم‌پلی ثبت شده‌اند. مدل‌های دیگر سلاح نیز در مسیر \`Assets/Resources/Models/Imported/Weapons/\` دیده می‌شوند.

**شکاف**

مدل GLB به‌تنهایی به معنی سلاح قابل‌استفاده نیست. هر سلاح اضافه باید تعریف gameplay، acquisition/unlock، socket و alignment، recoil identity، ammo economy، animation، reload interruption، damage tuning و sound routing داشته باشد.

موارد توسعه بعدی بر اساس نیاز واقعی gameplay:

- مدل armor/penetration و projectile در صورت نیاز طراحی مبارزه.
- suppressive fire فقط با telegraph و counterplay واضح.
- authored cover slots و ارتباط آن با AI.
- animation-bound reload و hit reaction.
- یکسان‌سازی جریان ammo pickup با مرجع ammo موجود؛ موجودی ammo را در Inventory دوم و موازی نگه نداریم.

**معیار پذیرش**

برای هر weapon ID یک ماتریس تست شامل firing، reload، interruption، empty state، range، hit zone، audio event، muzzle alignment و save/progression وجود داشته باشد.

### 5.4 Character، Rig و Animation — اولویت P1

**پایه موجود**

- \`ActorEmbodiment.cs\`
- \`ActorAnatomyRig.cs\`
- \`ActorPhysiologyModel.cs\`
- \`ActorEnvironmentProbe.cs\`
- ابزارهای Editor بررسی compatibility و ساخت prefab در \`Assets/Editor/\`

Ajax دارایی محوری بازی است و هویت بصری تأییدشده او باید حفظ شود: چهره، خالکوبی‌ها، نشان قلب سیاه، لباس، تجهیزات، تناسبات، هندسه و بافت‌ها نباید برای ساده‌سازی سیستم‌ها حذف یا جایگزین شوند.

**شکاف و ریسک**

- procedural pose و physiology foundation معادل animation coverage نهایی نیست.
- در snapshot canonical، فایل مستقل \`.anim\` و \`.controller\` وجود ندارد. این موضوع ثابت نمی‌کند procedural animation وجود ندارد؛ اما نشان می‌دهد پوشش clip/controller قابل‌ردیابی برای sign-off از repository قابل اثبات نیست.
- contact-aware hand/foot IK، grip alignment، foot planting، slope handling، facial micro-expression و deformation review نیازمند acceptance واقعی rig هستند.
- pipeline شخصیت باید stageهای source → import → skeleton/weights → material → rig → animation → LOD → prefab → scene → device QA را جداگانه ثبت کند.

**کیفیت انسانی و skin**

در خروجی نهایی Ajax و شخصیت‌های انسانی، پوست نباید plastic یا beauty-retouched دیده شود. معیار بصری باید شامل pore scale طبیعی، micro-roughness، variation ظریف رنگ، قرمزی موضعی، لک/نقص‌های کوچک، subtle subsurface response و نور طبیعی باشد. این ویژگی‌ها فقط وقتی پذیرفته‌اند که در lighting matrix واقعی و فاصله دوربین gameplay خوانا و غیراغراق‌آمیز باشند؛ صرف وجود یک texture یا enhancer sign-off محسوب نمی‌شود.

**معیار پذیرش**

QA ثابت برای idle، walk/run، turn، crouch، aim، reload، pickup، injury و death در Low/Medium/High graphics؛ بررسی rig deformation؛ و حفظ هویت تأییدشده Ajax.

### 5.5 Inventory، Loot و Survival — اولویت P1

**پایه موجود**

- \`InventoryService.cs\` و \`ItemDefinition.cs\`
- \`SurvivalSystem.cs\`
- \`AdaptiveLootDirector.cs\`
- \`FieldInventoryPanel.cs\`
- save DTO و مسیر restore
- medkit و برخی item registrationها

**شکاف**

ثبت item ID به معنی تکمیل تجربه loot نیست. موارد زیر باید در یک flow قابل‌بازی بسته شوند:

1. pickup world object با stable ID
2. feedback لمسی/بصری/صوتی
3. تغییر موجودی و capacity/weight
4. استفاده از consumable و اثر قابل مشاهده
5. ذخیره و بازیابی پس از restart
6. رفتار full inventory و interaction cancel
7. عدم duplication در مرجع ammo یا campaign progression

آیتم‌های water و battery نباید صرفاً برای بزرگ کردن فهرست inventory باقی بمانند؛ هر کدام باید device/mechanic واقعی و اثر تعریف‌شده داشته باشند.

**معیار پذیرش**

حداقل یک loop کامل از pickup تا use تا effect تا save/reload در Unity و Android، همراه با تست capacity، double pickup، interruption، death و interrupted save.

### 5.6 Environment و Red Bay — اولویت P1

**شواهد موجود**

- \`RedBayOpenWorldBuilder.cs\`
- \`RedBayTerrainBuilder.cs\`
- \`RedBayRealismAssetBuilder.cs\`
- \`RedBayPropPackBuilder.cs\`
- \`RedBayHeroAssetPipeline.cs\`
- \`RedBayOpenWorldAudit.cs\`
- \`RedBayNavMeshBootstrap.cs\`
- \`RedBayWeatherController.cs\`

مستند Red Bay، Terrain حدود ۱٬۰۲۴ × ۱٬۰۲۴ متر، heightmap، terrain layers، foliage، route، outpost، prop packs و NavMesh را به‌عنوان خروجی مورد انتظار Builder توصیف می‌کند.

**مرز مهم**

این‌ها دستورالعمل و ابزار authoring هستند؛ نباید بدون اجرای Unity menu، تولید scene data، NavMesh bake، بازبینی بصری و آزمون Android، ادعا شود جهان نهایی ساخته و تأیید شده است. سند \`RED_BAY_OPEN_WORLD.md\` همین مرز را اعلام کرده است.

**شکاف**

- بعضی landmarkها هنوز blockout/procedural هستند و باید با hero/mid-tier assets دارای provenance، UV، PBR، LOD و collision مناسب تکمیل شوند.
- source GLB/FBX باید در Unity import شود و metadata تولیدشده بررسی شود.
- collision و NavMesh باید از visual mesh مستقل و budgeted باشند.
- sector streaming باید در مسیر واقعی بازی با تعداد actor، prop، pool و loading stall اندازه‌گیری شود.

**معیار پذیرش**

ساخت Editor-time موفق، اتصال پیوسته NavMesh، traversal کامل سه مأموریت Chapter 01، بررسی coast/forest/river/outpost و تست streaming در حالت cold start و تغییر sector.

### 5.7 Rendering، Shader و Materials — اولویت P1

در canonical \`Assets/\` سه shader tracked وجود دارد:

- \`Assets/Resources/Field.shader\`
- \`Assets/Resources/Shaders/RedBayWater.shader\`
- \`Assets/Shaders/RealityImperfectionLit.shader\`

در snapshot فعلی فایل tracked از نوع \`.mat\` و \`.terrainlayer\` وجود ندارد. ممکن است بعضی materialها در runtime یا در مرحله Editor ساخته شوند؛ بنابراین نتیجه درست این نیست که «سیستم متریال وجود ندارد»، بلکه این است که **خروجی material/terrain-layer نهایی و بازبینی‌شده در فایل‌های tracked فعلی قابل اثبات نیست**.

**محورهای بررسی لازم**

- URP shader compatibility و variant stripping
- linear/sRGB correctness
- normal-map orientation و compression
- roughness/smoothness mapping
- wetness response با conservation و blending قابل‌کنترل
- fog/atmosphere و shadow cascades
- water foam، shoreline depth fade و interaction
- GPU overdraw در foliage، fog و transparent water
- texture residency و mip streaming
- artifact review در Low / Medium / High

**معیار پذیرش**

Unity Editor screenshots و frame captures با شرایط ثابت، shader compilation بدون error، بررسی visual regression و profile GPU روی دستگاه هدف. Shader موجود یا تصویر concept جایگزین این شواهد نیست.

### 5.8 Audio و Music — اولویت P1

**وضعیت موجود در main**

- ۱۱۳ فایل OGG در \`Assets/Resources/Audio/\`.
- manifest صوتی با ۱۳۷ entry در \`Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json\`.
- ۴۱ فایل گفتار با تطابق شناسه طبق ممیزی صوتی قبلی؛ سه beat عمداً caption-only هستند.
- \`DeadEarthAudioDirector.cs\`، \`AudioAcousticPropagation.cs\`، \`AudioAcousticSurface.cs\` و \`NeuroBodyAudio.cs\` وجود دارند.

بررسی مسیرهای resource manifest نشان می‌دهد ۸ entry به فایل موجود در مسیر اعلام‌شده resolve نمی‌شوند:

- \`et_echo_trace_pulse\`
- \`et_radio_carrier_lost\`
- \`et_three_impulse\`
- \`int_evidence_seal\`
- \`m_quarantine_gate\`
- \`m_relay_power_on\`
- \`mus_blacktide_pressure\`
- \`mus_three_impulses\`

این بررسی فقط وجود فایل در مسیر مورد انتظار را می‌سنجد؛ وجود فایل نیز به‌تنهایی کیفیت، import صحیح یا playback را ثابت نمی‌کند.

**فیزیولوژی صدا**

\`NeuroBodyAudio.cs\` به ۱۶ clip فیزیولوژیک نیاز دارد: ۱۲ مورد breathing و چهار مورد heartbeat. در main مبنا WAVهای مورد انتظار نصب نشده‌اند. PR #111 installer را اضافه کرده است؛ PR #112 قرارداد، manifest، validator و metadata تکمیلی را به‌صورت Draft پیشنهاد می‌کند. این pipeline تا زمانی که installer داخل Unity اجرا و ۱۶ فایل با hash معتبر وارد Resources نشده‌اند، complete نیست.

**شکاف‌های تولید صوت**

- companion library بزرگ‌تر AudioForge در ریشه canonical به‌صورت کامل وارد نشده است.
- voice callout اختصاصی دشمن‌ها به‌صورت actor VO تحویل نشده است.
- audit قبلی وجود نداشتن نمونه‌های دستی \`AudioAcousticSurface\` در scene/prefabهای canonical را ثبت کرده است.
- شنود کامل، A/B، mix review، loudness/true-peak روی خروجی runtime و Android speaker/headphone QA انجام‌شده محسوب نمی‌شوند.

**معیار پذیرش**

برای هر event: source file، license/provenance، format، duration، loop point، peak/loudness، resource key، bus، spatial policy، fallback و playback test تعریف شود. صدای loop باید seam بدون click داشته باشد؛ one-shot باید attack و tail طبیعی داشته باشد؛ crossfade بین ambience/music باید بدون قطع ناگهانی و تغییر محسوس loudness انجام شود.

### 5.9 Save / Checkpoint / Persistence — اولویت P0

\`AdventureSaveSystem.cs\`، \`PlayerCheckpointController.cs\` و \`CampaignDirector.cs\` پایه‌های persistence را فراهم می‌کنند. README نیز migration save schema v4 از نسخه‌های قبلی را برای بخش World Memory ثبت کرده است.

**ریسک اصلی** صرف وجود migration نیست؛ باید consistency میان objective، choice، evidence، inventory، weapon state، checkpoint و world consequence در cold restart و interrupted write ثابت شود.

**معیار پذیرش**

- save در زمان mission transition و پس از interaction حساس atomic باشد.
- primary و backup save recovery تست شود.
- corrupt/partial payload، process kill و device suspend بررسی شود.
- migration برای نسخه‌های پشتیبانی‌شده با fixture واقعی تست شود.
- هیچ service دوم، progression موازی یا شناسه جایگزین ایجاد نشود.

### 5.10 Mobile UX و Performance — اولویت P0

زیرسیستم‌های touch، multi-touch، safe-area، orientation، accessibility و HUD در سورس دیده می‌شوند. اما آزمون Unity و hardware در شواهد فعلی اجرا نشده است.

**ریسک‌های لازم برای آزمون**

- simultaneous move + look + aim + fire
- touch cancellation و pointer ownership
- left-handed layout
- safe-area و notch
- landscape lock بعد از restart، pause/resume و app switch
- کنترل در دمای بالا و session طولانی
- GC allocation و stutter هنگام streaming
- audio voice pool exhaustion و scene transition
- texture residency و memory spikes هنگام ورود به sector جدید

---

## 6. مدل کمی و معیارهای اندازه‌گیری

هیچ CPU/GPU/memory benchmark واقعی در این snapshot به دست نیامده است؛ بنابراین این بخش **تعریف روش اندازه‌گیری** است، نه گزارش عدد ساختگی.

### 6.1 Frame-time

برای هدف نرخ فریم \(F\)، بودجه هر فریم:

\[
T_{\text{frame}} = \frac{1000}{F}\ \text{ms}
\]

نمونه بودجه نظری:

- ۳۰ FPS → ۳۳٫۳۳ ms برای هر فریم
- ۶۰ FPS → ۱۶٫۶۷ ms برای هر فریم

زمان فریم واقعی تقریباً تحت سلطه مسیر کندتر CPU/GPU و synchronization است:

\[
T_{\text{frame}} \approx \max(T_{\text{CPU}},T_{\text{GPU}}) + T_{\text{sync}}
\]

برای اعلام موفقیت باید P50، P95 و P99 frame-time ثبت شوند؛ average FPS به‌تنهایی spikeها را پنهان می‌کند. ۳۰ FPS را می‌توان به‌عنوان baseline اولیه target بررسی کرد، اما تا زمان device profile نباید آن را عملکرد achieved معرفی کرد.

### 6.2 بودجه AI

برای جلوگیری از burst در Android، هزینه AI باید با تعداد actor و نرخ update کنترل شود:

\[
C_{\text{AI}} \approx N_{\text{active}} \times
\left(f_p C_{\text{perception}} + f_d C_{\text{decision}} + f_a C_{\text{action}}\right)
\]

که در آن:

- \(N_{\text{active}}\): تعداد actorهای فعال در sector
- \(f_p\): نرخ perception
- \(f_d\): نرخ تصمیم‌گیری
- \(f_a\): نرخ به‌روزرسانی action
- \(C\): هزینه اندازه‌گیری‌شده هر مسیر

اقدام‌ها: stagger کردن perception، استفاده از NonAlloc queries، محدودکردن candidateها، کنترل تعداد raycast و توقف/کاهش update actorهای خارج از relevance range. تغییر نرخ‌ها باید رفتار AI را تغییر ناعادلانه نکند و با زمان/فاصله قابل پیش‌بینی بماند.

### 6.3 بودجه حافظه

\[
M_{\text{peak}} =
M_{\text{runtime}} +
M_{\text{resident assets}} +
M_{\text{audio}} +
M_{\text{render targets}} +
M_{\text{temporary}} +
M_{\text{GC headroom}}
\]

برای هر کیفیت گرافیکی باید residency مستقل اندازه‌گیری شود. صرف اندازه فایل Git، اندازه decode شده texture، mesh، clip یا render target را نشان نمی‌دهد.

### 6.4 امتیازدهی ریسک و اولویت

برای رتبه‌بندی موارد بعدی از مدل قابل‌ردیابی استفاده شود:

\[
R = S \times L \times E
\]

- \(S\): شدت اثر در مقیاس ۱ تا ۵
- \(L\): احتمال/تکرار وقوع در مقیاس ۱ تا ۵
- \(E\): میزان exposure در مسیرهای قابل‌بازی در مقیاس ۱ تا ۵

این مدل ابزار triage است، نه اندازه‌گیری دقیق احتمال شکست. هر امتیاز باید با reproduction steps یا شواهد تست پشتیبانی شود.

---

## 7. Risk Register و اصلاح پیشنهادی

| ID | حوزه | اولویت | محل/شاهد | علت | اثر بازیکن/تولید | اقدام اصلاحی | معیار خروج |
|---|---|---|---|---|---|---|---|
| DE-P0-01 | Unity structure | P0 | \`Assets/Editor/RedBayModularPropKitImporter.cs\` | فایل C# فاقد \`.meta\` در main | CI ساختاری main fail می‌شود. | اصلاح metadata را به hotfix کوچک و مستقل تبدیل یا PR #112 را پس از بازبینی dependencyها تفکیک کنید. | structure audit روی main جدید pass شود. |
| DE-P0-02 | Project reproducibility | P0 | \`Packages/\`, \`ProjectSettings/\` | lock/settings تولیدشده توسط Editor موجود نیستند. | clean import در محیط دیگر تضمین نشده است. | Unity 6000.7.1f1 را روی ریشه canonical باز کنید؛ فایل‌ها را از Editor تولید و بازبینی کنید. | import تمیز بدون package/config error و commit فایل‌های generated. |
| DE-P0-03 | Unity validation | P0 | \`.github/workflows/unity-ci.yml\` | Unity test/build gated است و مجوز Unity در runهای بررسی‌شده موجود نیست. | compile، EditMode، PlayMode و Android build اثبات نشده‌اند. | تنظیم licensed runner و اجرای workflow validation صریح. | test results و Android development artifact ذخیره‌شده. |
| DE-P0-04 | Campaign slice | P0 | \`CampaignDirector.cs\`, \`Assets/Scenes/\`, campaign docs | ۱۲ مأموریت فصل‌های بعدی هنوز محتوای کامل playable نیستند؛ حتی Chapter 01 نیز نیاز به end-to-end QA دارد. | وعده campaign با تجربه اجراشده هم‌سطح نیست. | بستن 01-01→01-02→01-03 قبل از content breadth. | تکمیل مکرر مسیر و حفظ state در restart. |
| DE-P0-05 | Mobile performance | P0 | runtime builders, streaming, input, render stack | benchmark دستگاه واقعی وجود ندارد. | خطر stutter، thermal throttling، crash یا memory pressure. | تعریف device matrix و instrumentation برای frame-time، memory، GC، GPU و thermal. | گزارش P50/P95/P99 و soak test روی دستگاه هدف. |
| DE-P1-01 | Asset metadata | P1 | canonical \`Assets/\` | ۴۹ payload فاقد \`.meta\` هستند. | importer/GUID stability و مصرف بعضی assetها مبهم است. | Editor import، generate metadata، review GUID و commit. | zero missing metadata برای payloadهای پذیرفته‌شده. |
| DE-P1-02 | Enemy roster | P1 | \`Landing.json\`, \`Sentry\`, \`Warden\`, enemy pipeline | ۱۰ spawn به دو family ختم می‌شوند. | تکرار بصری/رفتاری در encounterها. | تکمیل stage-by-stage roster و پذیرش rig/animation/LOD/prefab/device. | هر archetype با source/license/runtime evidence. |
| DE-P1-03 | Audio resolution | P1 | \`audio_manifest.json\` | ۸ resource target فایل ندارند. | cueهای مربوطه ممکن است به fallback یا سکوت برسند. | تکمیل payload یا حذف/اصلاح آگاهانه manifest reference و افزودن test هر مسیر. | ۱۰۰٪ manifest entryهای الزامی resolve و playback QA شوند. |
| DE-P1-04 | Physiology audio | P1 | \`NeuroBodyAudio.cs\`, PR #111/#112 | ۱۶ WAV در main نصب نشده‌اند. | breathing/heartbeat واقعی هنوز قابل تأیید نیست. | اجرای installer با checksum، validate و audition transitionها. | ۱۶/۱۶ hash و import pass؛ سپس Unity/Android listening pass. |
| DE-P1-05 | Materialized world | P1 | Red Bay builders/docs | Builder وجود دارد، اما output Editor و device pass اثبات نشده است. | خطر فاصله concept، blockout و gameplay واقعی. | Build + Install در Unity و audit terrain/NavMesh/collision/LOD. | scene generated و traversal/visual/performance gate pass. |
| DE-P1-06 | Character animation | P1 | \`ActorEmbodiment.cs\`, \`ActorAnatomyRig.cs\`, Editor tools | coverage نهایی rig/clip/IK/face با فایل و QA evidence کامل نیست. | حرکت/تماس/تغییرشکل ممکن است در gameplay ناپیوسته باشد. | animation coverage matrix و review در هر quality tier. | همه actionهای Chapter 01 با rig و تجهیز واقعی پاس شوند. |
| DE-P1-07 | Persistence | P1 | \`AdventureSaveSystem.cs\`, \`CampaignDirector.cs\`, \`InventoryService.cs\` | invariant cross-service و interrupted writes به‌صورت end-to-end اثبات نشده است. | احتمال state loss، duplication یا checkpoint break. | تست save lifecycle و migration fixture در Unity. | cold restart/interrupted save/recovery pass. |
| DE-P1-08 | PR integration | P1 | ۱۲ PR باز | تغییرات موازی در فایل‌ها و subsystemهای مشترک. | conflict و regression در main. | ادغام ترتیبی، rebase و CI پس از هر merge. | main پایدار؛ PRهای obsolete تفکیک یا بسته شوند. |
| DE-P2-01 | Campaign breadth | P2 | Chapters 02–05 | authored data و greybox کافی نیستند. | محتوای کامل پنج فصل هنوز موجود نیست. | پس از release-quality Chapter 01، فصل‌به‌فصل تولید کنید. | هر فصل playable، saved، tested و reviewed باشد. |
| DE-P2-02 | Advanced simulation | P2 | Causal World Memory docs/runtime v1 | زیرساخت event/observation اولیه است؛ full causal world simulation طراحی/مرجع باقی مانده. | خطر توسعه پیچیدگی قبل از اثبات اثر بازیکن. | یک incident قابل‌مشاهده با evidence و persistence کامل بسازید. | consequence قابل‌فهم و قابل‌تکرار، با actor knowledge معتبر. |

**هزینه و حافظه:** برای هیچ موردی مقدار ساعت، MB، ms یا VRAM تخمینی بدون benchmark یا اجرای ابزار ثبت نشده است. هزینه واقعی اصلاح metadata، import، rig یا render فقط پس از اجرای Editor و مشاهده log قابل برآورد است. هر ticket اجرایی باید پس از اندازه‌گیری actual CPU/GPU/memory و scope واقعی، effort ثبت کند.

---

## 8. نقشه اجرای پیشنهادی با dependency gate

### Gate 0 — سبز کردن main بدون پوشاندن خطا

1. اصلاح \`.meta\` فایل \`RedBayModularPropKitImporter.cs\` را از تغییرات بزرگ PR #112 جدا کنید تا CI اصلی با یک hotfix کوچک unblock شود.
2. run ساختاری جدید را روی commit جدید main اجرا کنید.
3. validator را ضعیف نکنید و missing metadata را به warning تبدیل نکنید.

### Gate 1 — بازتولیدپذیری واقعی Unity

1. فقط ریشه canonical repository را در Unity \`6000.7.1f1\` باز کنید.
2. Package Manager را resolve کنید و \`packages-lock.json\` را از Editor بگیرید.
3. \`ProjectSettings.asset\` را از Editor تولید/بازبینی کنید.
4. payloadهای ۴۹گانه را import و metadata را بررسی کنید؛ GUID دستی نسازید.
5. console/compiler log کامل ذخیره و unresolved assets را رفع کنید.

### Gate 2 — Unity Test Evidence

1. تمام EditMode tests را اجرا کنید.
2. تمام PlayMode tests را اجرا کنید.
3. خطاها را با reproduction، owner و regression test اصلاح کنید.
4. گزارش test count/pass/fail/skip و artifact را به commit SHA مربوط متصل کنید.

### Gate 3 — Chapter 01 Vertical Slice

مسیر پذیرش یکپارچه:

- Main Menu → شروع campaign
- 01-01 Shore Landing
- movement، aim/fire/reload، enemy perception و combat
- loot، inventory، medkit و world interaction
- Echo Trace و evidence observation
- checkpoint، death، recover و mission transition
- 01-02 Fog Forest
- 01-03 Forest Escape و پایان مأموریت
- save، app close/restart و load
- حفظ choice/objective/evidence/inventory بدون duplication

هر رفتار باید هم در سورس و هم از طریق تست قابل مشاهده باشد.

### Gate 4 — Android Build و Device QA

- Android ARM64 IL2CPP development build
- نصب/اجرا روی حداقل یک دستگاه low-tier و یک دستگاه mid-tier
- تست landscape، safe-area، multitouch، pause/resume و process restart
- ثبت CPU/GPU frame-time، P50/P95/P99، GC allocations، memory peak، texture residency، audio voice count، load stalls و temperature
- اجرای session طولانی برای thermal stability و memory leak
- مقایسه Low/Medium/High و تنظیم quality tier بر پایه داده، نه حدس

### Gate 5 — تکمیل سیستم‌ها و محتوای گسترده‌تر

پس از عبور از Gateهای بالا، اولویت توسعه چنین باشد:

1. inventory/consumable loop کامل
2. AI scenario harness و tactical intent/decision trace
3. weapon handling و animation-bound interaction
4. Red Bay world output، collision/NavMesh و visual pass
5. audio payload resolution و انسانی‌سازی شنیداری با QA
6. roster distinct و تولید کاراکتر stage-by-stage
7. Chapter 02 به بعد، یک فصل در هر بار با acceptance کامل

---

## 9. Quality Gate استاندارد برای هر دارایی

هیچ دارایی تولیدشده با AI، دانلودشده یا procedural نباید مستقیماً «نهایی» شمرده شود. برای هر asset باید این زنجیره ثبت شود:

\[
\text{Brief} \rightarrow \text{Source} \rightarrow \text{Provenance/License}
\rightarrow \text{Import} \rightarrow \text{Validation}
\rightarrow \text{Runtime Integration} \rightarrow \text{Device QA}
\]

### مدل و شخصیت

- منبع، مجوز، checksum و نام سازنده
- scale/orientation/units
- topology، UV، normals، material slots
- skeleton، skin weights و retarget validity
- animation coverage و deformation
- LOD و distance thresholds
- collider و physics cost
- prefab و scene reference
- runtime memory و frame cost
- visual review در نور طبیعی و شرایط gameplay

### صدا

- source و مجوز
- sample rate، bit depth، channels و codec
- duration و loop boundaries
- integrated loudness و true peak
- attack، body، tail و fade envelope
- bus، spatialization، attenuation، occlusion و fallback
- overlap/concurrency policy
- شنود انسانی در speaker و headphone
- state transition و scene transition test

### محیط و متریال

- scale واقعی و grid alignment
- PBR map completeness و color space
- material/instance policy
- LOD، batching و culling
- collision/navigation separation
- overdraw و transparent coverage
- streaming footprint
- visual reference، screenshot و regression comparison

---

## 10. Commands و artifactهای لازم برای تکرار ممیزی

دستورهای static که در مسیر CI فعلی استفاده شده‌اند، شامل این خانواده‌اند:

\`\`\`bash
python Tools/CausalWorldMemory/cwm_reference.py Documentation/DesignData/red_bay_medical_incident.json
python -m unittest discover -s Tools/CausalWorldMemory -p "test_*.py" -v
python -m unittest discover -s scripts/tests -p "test_*.py" -v
python scripts/audit_enemy_assets.py --target 5 --archetype-target 20
python scripts/audit_character_expansion.py
python scripts/validate_campaign_director_scripts.py
python scripts/validate_audio_loot_design.py
python scripts/validate_cinematic_asset_manifest.py
python scripts/validate_campaign_mission_scenes.py
python scripts/validate_campaign_world_scale.py
python scripts/audit_unity_structure.py
python scripts/validate_repo.py
\`\`\`

این دستورها static/source validation هستند؛ اجرای آن‌ها جایگزین Unity import، C# compilation، PlayMode، Android build یا device profiling نیست.

---

## 11. منابع داخلی و نقاط اتکا

این ممیزی بر مبنای commit مشخص انجام شده و برای بررسی عمیق‌تر باید این منابع در کنار هم خوانده شوند:

- \`AGENTS.md\` — مرزهای پروژه و پروتکل تغییر
- \`Documentation/AAA_GAME_VISION_AND_QUALITY_BAR.md\` — معیار محصول و تعریف AAA
- \`Documentation/AAA_SYSTEMS_GAP_AUDIT_2026-12-22.md\` — شکاف سیستم‌ها و tactical AI
- \`Documentation/GAMEPLAY_ASSET_GAP_AUDIT_2026-12-23.md\` — inventory/weapon/loot
- \`Documentation/REPOSITORY_STRUCTURE_AUDIT_2026-12-22.md\` — ساختار پروژه و ownership
- \`Documentation/MAIN_BRANCH_AUDIT_2026-12-20.md\` — baseline قبلی و verification boundary
- \`Documentation/ENEMY_MODEL_AUDIT.md\` — شمارش واقعی enemy model family
- \`Documentation/RED_BAY_OPEN_WORLD.md\` — Red Bay Editor build و acceptance
- \`Documentation/Production/AUDIO_ASSET_AUDIT_FA.md\` — وضعیت کتابخانه صوتی
- \`Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json\` — قرارداد resource keyهای audio

### GitHub CI / Pull Request evidence

- Main Unity CI run #953: \`51709117180\` — failure در structural audit.
- PR #112 Unity CI run #957: \`51709428487\` — static repository validation passed؛ Unity test/build همچنان skipped.
- PR #112: \`https://github.com/mamarzas/DEAD-EARTH/pull/112\` — Draft؛ metadata fix و physiological audio validation contract را شامل می‌شود.
- مبنای ممیزی: \`2256388bcea2be97db8485880ece72ff723577e1\`.

---

## 12. محدودیت این ممیزی

این کار با GitHub tree، فایل‌های قابل‌خواندن، اسناد، metadata و نتایج ثبت‌شده Actions انجام شد. در این محیط Unity Editor باز و اجرا نشده است؛ بنابراین هیچ‌کدام از موارد زیر ادعا نمی‌شوند:

- C# compile pass
- Unity import pass
- EditMode/PlayMode pass
- Android APK/AAB ساخته‌شده
- عملکرد تأییدشده روی گوشی
- کیفیت نهایی shader/material/animation/skin
- شنود یا mix نهایی صدا
- thermal stability یا memory budget تأییدشده

گام بعدی باید تبدیل این ممیزی به acceptance evidence باشد؛ نه تولید هم‌زمان تعداد زیادی سیستم یا دارایی تازه. **اول main و پروژه Unity را reproducible می‌کنیم، بعد Chapter 01 را روی Editor و دستگاه واقعی اثبات می‌کنیم، و سپس توسعه را با بزرگ‌ترین گلوگاه تأییدشده ادامه می‌دهیم.**
