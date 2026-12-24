# نقشه راه هفت‌محوری توسعه DEAD-EARTH

**نسخه:** 1.0  
**تاریخ:** 2026-12-24  
**شاخه مبنا:** `main`  
**شاخه این سند:** `codex/seven-pillars-axis1-roadmap-2026-12-24`  
**وضعیت:** نقشه راه مهندسی مبتنی بر ممیزی مخزن؛ این سند به‌تنهایی اثبات‌کننده پیاده‌سازی یا تأیید داخل Unity نیست.

---

## 1. هدف و قواعد حاکم

این نقشه راه، هفت حوزه توسعه را به یک برنامه پیوسته تبدیل می‌کند. هر قابلیت باید از نیاز بازیکن شروع شود، مالک داده و چرخه عمر مشخص داشته باشد، به سیستم‌های موجود متصل شود، آزمون‌پذیر باشد و با شواهد واقعی تأیید شود.

### قرارداد محصول

- DEAD-EARTH یک بازی سوم‌شخص بقا/تریلر داستانی، تک‌نفره و offline-first با هدف اصلی Android است.
- پروژه فعال Unity فقط ریشه مخزن است؛ پوشه‌های تو‌در‌تو `DEAD-EARTH/` و `IMPORT_EXTRACTED/` مرجع تاریخی‌اند.
- Ajax و دارایی‌های تأییدشده او immutable هستند؛ هویت بصری، مدل، بافت، تناسبات و GUIDها نباید برای ساده‌سازی تغییر کنند.
- `CampaignDirector` مالک یگانه پیشرفت کمپین است. سیستم موازی برای مأموریت، ذخیره‌سازی یا موجودی ساخته نمی‌شود.
- شناسه‌های پایدار مأموریت، Objective، Evidence، Actor، Region و Save حفظ می‌شوند؛ تغییر schema باید migration و regression test داشته باشد.
- هوش مصنوعی فقط به اطلاعاتی دسترسی دارد که از ادراک معتبر یا گزارش قابل ردیابی دریافت کرده است؛ هیچ omniscience پنهانی مجاز نیست.
- هزینه CPU، حافظه، GPU، GC، بارگذاری و فضای ذخیره‌سازی در طراحی هر قابلیت موبایل لحاظ می‌شود.
- «در سند طراحی شده»، «در کد موجود»، «در صحنه متصل»، «در Unity اجرا شده» و «روی دستگاه تأیید شده» پنج وضعیت متفاوت‌اند.

### اصل اجرایی مهم

به‌جای توسعه هم‌زمان همه ۱۵ مأموریت یا ساخت هفت سیستم عظیم، ابتدا حلقه قابل‌بازی فصل اول (01-01 تا 01-03) را به یک vertical slice با کیفیت قابل سنجش تبدیل می‌کنیم. پس از اثبات قراردادهای داده، مسیر، تعامل، ذخیره‌سازی و تست، آن‌ها را به مأموریت‌های بعدی تعمیم می‌دهیم. کاتالوگ ۱۵ مأموریت و اسناد روایی موجودند؛ اما طبق قرارداد کیفیت بازی، فقط 01-01 تا 01-03 به جریان فعال کمپین متصل‌اند و فصل‌های ۲ تا ۵ هنوز نباید «قابل‌بازی کامل» معرفی شوند.

---

## 2. وضعیت واقعی مبنا در مخزن

این ارزیابی از فایل‌های مخزن ریشه و شاخه `main` انجام شده است؛ نه از نسخه‌های آرشیوی یا شاخه‌های ادغام‌نشده.

| حوزه | شواهد موجود در main | شکاف یا مرز فعلی |
|---|---|---|
| جهان Red Bay | سازنده Editor-time جهان ۱ کیلومتری، Terrain، پنج landmark، درخت‌ها، مسیرها، NavMesh پایه و streaming props مستند شده‌اند. | تولید Terrain/Scene نیازمند اجرای Unity است؛ اتصال NavMesh در مرز جزیره و کریدور قدیمی و عملکرد Android هنوز تأیید نشده است. |
| تعامل جهان | `IInteractable`، `InteractionProbe`، `WorldConsequenceInteractable` وجود دارند. | تعامل ray/proximity و نمایش focus وجود دارد؛ اما پوشش کامل در/پنجره/قفل/مسیر مخفی/تخریب و قرارداد دسترسی در تمام محیط‌ها اثبات نشده است. |
| پیامدهای منطقه‌ای | `WorldConsequenceModel` و `WorldConsequenceRuntime` با سیگنال‌های محدود، tick یک‌دقیقه‌ای، وضعیت منطقه و ذخیره وجود دارند. | مدل فعلی در سطح region است؛ وضعیت جزئی و پایدار هر ساختمان/در/دوربین/مسیر و تغییر route graph هنوز سیستم کامل مستقلی ندارد. |
| حافظه جهان | `WorldMemoryLedger` رویدادهای کمپین و مشاهده‌های بازیکن را با شناسه و provenance ذخیره می‌کند. | این ledger شبیه‌سازی کامل traces، تخریب فیزیکی، actor memory یا استنتاج فرضیه‌ها نیست. |
| نقشه مأموریت | `CampaignMissionWorldBlockout` و پروفایل ابعاد مأموریت‌ها وجود دارند. | landmarkهای blockout به‌تنهایی Route Graph کامل، مسیرهای جایگزین قابل‌اجرا یا تحلیل دسترسی/خطر نیستند. |
| AI | ادراک، state lifecycle، utility انتخاب تاکتیکی و هماهنگی squad وجود دارند. | calibration، cover-slot authored، provenance و سناریوهای کامل رفتاری همچنان شکاف دارند. |
| مبارزه و بقا | Weapon، ammo/reload، damage، inventory و SurvivalSystem گسترش یافته‌اند. | تعامل end-to-end، انیمیشن، UI، balancing، save/reload و device QA باید اثبات شوند. |
| روایت | کاتالوگ پنج فصل/۱۵ مأموریت، dialogue/choice/evidence و World Memory foundation موجودند. | فقط سه مأموریت فصل اول به جریان فعال وصل‌اند؛ شاخه‌های روایی و سه پایان باید با اجرای واقعی کمپین اثبات شوند. |
| UI و موبایل | HUD، کنترل لمسی، تنظیمات و touch fallbackها وجود دارند. | ماتریس کامل multitouch، safe area، localization/RTL، accessibility و دستگاه واقعی لازم است. |
| تست و انتشار | EditMode/PlayMode assemblies و CI استاتیک وجود دارند. | Unity license در runner موجود نبوده و مراحل Unity و Android در CI رد شده‌اند؛ این نتایج، تست Unity یا build موفق نیستند. |

### منابع اصلی وضعیت

- `Documentation/AAA_GAME_VISION_AND_QUALITY_BAR.md`
- `Documentation/AAA_SYSTEMS_GAP_AUDIT_2026-12-22.md`
- `Documentation/RED_BAY_OPEN_WORLD.md`
- `Documentation/CAMPAIGN_WORLD_SCALE_AND_SPATIAL_DESIGN_FA.md`
- `Documentation/CAUSAL_WORLD_MEMORY_DESIGN.md`
- `Documentation/CAUSAL_WORLD_MEMORY_TECHNICAL_SPEC.md`
- `Documentation/WORLD_MEMORY_RUNTIME_V1.md`
- `Documentation/MAIN_BRANCH_AUDIT_2026-12-20.md`
- `Documentation/ARCHITECTURE.md`

---

## 3. هفت محور توسعه

## محور ۱ — جهان پویا و آزادی عمل بازیکن
**Dynamic World, Traversal & Player Agency**

### هدف تجربه

Red Bay باید از یک فضای بزرگ قابل پیمایش به شبکه‌ای از مکان‌های معنادار تبدیل شود. بازیکن باید بتواند موقعیت را بخواند، راه ورود و خروج را انتخاب کند، از اشیا و سامانه‌های محیطی استفاده کند و نتیجه انتخابش را در همان مأموریت یا بازگشت بعدی ببیند.

### قابلیت‌های هدف

1. **هویت فضایی و عملیاتی منطقه:** هر District دارای نقش، landmark، ورودی/خروجی، لایه ارتفاعی، سطح خطر، تراکم و affordanceهای مشخص باشد.
2. **Route Graph:** مسیرها به Node و Edge داده‌محور تبدیل شوند؛ هر Node دارای مختصات، ارتفاع/لایه، نوع، ظرفیت، خطر، پوشش، دید، تعامل، نیازمندی دسترسی و Objective مرتبط باشد.
3. **نفوذ چندمسیره:** پنجره، در، سقف، زیرزمین، تونل، شکاف حصار، مسیر آب و مسیر اجتماعی فقط در صورت وجود هندسه و اتصال واقعی، مسیر معتبر محسوب شوند.
4. **تعامل و وضعیت اشیا:** در، قفل، دوربین، ژنراتور، آژیر، نور، آسانسور، پل و مانع باید state machine و شناسه پایدار داشته باشند.
5. **پیامد ماندگار:** تغییرات مهم به رویدادهای idempotent و Save متصل شوند؛ وضعیت transient مثل ذرات یا صدا نباید بی‌دلیل در Save انباشته شود.
6. **واکنش منطقه‌ای:** هشدار، برق، تدارکات، آلودگی و اعتماد می‌توانند بر گشت، دسترسی، روشنایی، حضور نیرو و وضعیت NPC اثر بگذارند.
7. **جهان چندلایه:** پشت‌بام، طبقه داخلی، تونل و زیرزمین باید NavMesh/Traversal و نقاط اتصال مشخص داشته باشند.
8. **Streaming موبایل:** sector activation، pooling، LOD، occlusion و unload باید bounded و قابل بازیابی باشند.

### خروجی قابل تحویل

- Route Graphهای نسخه‌دار برای مأموریت‌های فعال فصل اول؛
- قرارداد World Interaction و persistent object state؛
- ابزار اعتبارسنجی اتصال مسیر، دسترسی و Objective؛
- یک مأموریت نمونه که سه رویکرد واقعی و نتیجه قابل مشاهده دارد؛
- سناریوهای تست ذخیره، بارگذاری، تخریب/غیرفعال‌سازی و بازگشت به منطقه.

### معیار موفقیت

- هر مسیر نمایش‌داده‌شده در Graph از نظر هندسه، NavMesh و شرط دسترسی قابل پیمایش باشد.
- هیچ Objective اجباری به یک مسیر غیرقابل‌دسترس وابسته نباشد.
- رویداد تکراری اثر را دوباره اعمال نکند.
- وضعیت مهم پس از save/load و scene transition باقی بماند.
- افت فریم، حافظه و زمان بارگذاری در بودجه دستگاه هدف بماند.
- بازیکن بتواند با حداقل دو رویکرد متفاوت به Objective برسد؛ سه رویکرد هدف طراحی است، نه وعده‌ای که بدون تست برای همه مأموریت‌ها اعلام شود.

### وابستگی‌ها و handoff

این محور قرارداد فضایی را به AI، combat، mission design و narrative تحویل می‌دهد. در مقابل، به Save/Load، Interaction، Navigation، streaming و event ownership وابسته است.

**مرحله بعدی دقیق:** محور ۱ ابتدا باید Route Graph برای 01-01، 01-02 و 01-03 را با ورودی، خروجی، Node/Edge، Objective، interaction، خطر، پوشش، sightline، vertical connector و مسیر جایگزین تعریف کند. سپس validator و تست‌های graph را اضافه کند؛ بعد یک vertical slice از یک مسیر چندروشی را به اشیای واقعی scene وصل کند. تعمیم به ۱۵ مأموریت پس از تأیید این slice انجام می‌شود.

---

## محور ۲ — هوش مصنوعی ادراکی و تاکتیکی
**Perception, Memory & Squad Tactics**

### هدف تجربه

دشمنان و NPCها بر اساس آنچه واقعاً دیده، شنیده یا از هم‌گروهی دریافت کرده‌اند تصمیم بگیرند. بازیکن باید بتواند با پنهان‌کاری، قطع ارتباط، ایجاد حواس‌پرتی و تغییر مسیر، عدم‌قطعیت دشمن را مدیریت کند.

### قابلیت‌های هدف

- Perception چندحسی: دید با FOV/range/occlusion، شنوایی با شدت/جهت/نویز محیط، تشخیص حرکت و ردپا.
- حافظه محدود: آخرین مشاهده، زمان، منبع، confidence، decay و expiry.
- Alert lifecycle: آرامش، شک، تحقیق، هشدار، درگیری، جست‌وجو و فروکش.
- تصمیم‌گیری نقش‌محور با Utility/Behavior policy؛ action feasibility قبل از scoring.
- Squad coordination با پیام دارای sender، recipient، timestamp/tick، confidence، hop limit و deduplication.
- تطبیق patrol بر اساس رخدادهای معتبر، نه دسترسی مستقیم به موقعیت بازیکن.
- NPCهای غیرنظامی با نیاز/ترس/اعتماد و گفت‌وگوی محدود به دانش خود.

### خروجی و معیار

- رفتار قابل توضیح با decision trace؛
- تست‌های deterministic برای LOS loss، stale intel، مسیر مسدود، مرگ عضو squad و گزارش دیررس؛
- هیچ دشمنی بدون perception/report معتبر موقعیت لحظه‌ای بازیکن را نداند؛
- صف پیام، جست‌وجو و حافظه سقف داشته باشند.

**Handoff به محور بعد:** AI باید از Route Graph و cover affordance محور ۱ استفاده کند و نیازهای combat محور ۳ را از طریق intent/action contract درخواست کند؛ اجرای انیمیشن یا شلیک نباید در کد تصمیم‌گیری ادغام شود.

---

## محور ۳ — مبارزه تاکتیکی و بقا
**Tactical Combat & Survival**

### هدف تجربه

درگیری باید بر اساس موقعیت، زمان، صدا، پوشش، منابع و آمادگی بازیکن شکل بگیرد. منابع و درمان باید انتخاب ایجاد کنند؛ نه اینکه سیستم به یک نوار پرشدنی تقلیل یابد.

### قابلیت‌های هدف

- Weapon definitions داده‌محور با recoil، spread، rate، reload, range، damage، mass و حالت خرابی.
- تفکیک hit detection، projectile/ballistics، damage zones، armor و feedback.
- Cover/LOS متصل به geometry و authored cover slots؛ پوشش کامل/ناقص/تخریب‌پذیر.
- مهمات و consumableها با یک مالک state و تراکنش اتمیک inventory.
- injury و medical actions با اثر موضعی، هزینه و زمان recovery.
- بقا: hydration/nutrition/fatigue/stress و منابع وابسته به authored gameplay؛ بدون شبیه‌سازی پزشکی ادعایی.
- محیط: باران، مه، تاریکی، آلودگی و اختلال ارتباطی با اثر قابل فهم.
- AI دشمن از همان قواعد ammo/cover/medical استفاده کند، با محدودیت‌های منصفانه.

### خروجی و معیار

- encounterهای authored با counterplay روشن؛
- تست‌های مرزی damage، ammo، interruption، inventory transaction و save migration؛
- هیچ منبعی در reload/scene transition دوباره ایجاد یا حذف نشود؛
- هر اثر محیطی به بازیکن cue دیداری/شنیداری بدهد.

**Handoff:** از محور ۱ مسیر/cover و از محور ۲ tactical intent دریافت می‌کند؛ eventهای معنادار را به محور ۴ تحویل می‌دهد.

---

## محور ۴ — روایت شاخه‌ای و حافظه جهان
**Branching Narrative & Persistent World Memory**

### هدف تجربه

داستان باید تاریخچه‌ای قابل پیگیری داشته باشد. حقیقت رخداد، شواهد موجود، برداشت بازیکن و دانسته‌های هر شخصیت باید از هم جدا بمانند.

### قابلیت‌های هدف

- Narrative state و choice consequence با شناسه پایدار؛
- Character relationship matrix برای Ajax، Cypher، Shadow، Medix، Blaze، Dr. Eldraski، General Crow و Marlow؛
- Evidence graph با source, provenance, reliability و contradiction؛
- Hypothesis model که شواهد موافق/مخالف و عدم‌قطعیت را نمایش دهد؛
- actor knowledge مستقل از world truth؛
- پایان‌ها با ارزیابی زنجیره‌ای campaign state و نه یک انتخاب نهایی تنها؛
- Save migration و جلوگیری از تناقض دیالوگ/رویداد.

### خروجی و معیار

- رویدادهای مهم با idempotency و provenance؛
- دیالوگ فقط از knowledge state شخصیت استفاده کند؛
- تست‌های تضاد، شواهد ناقص، انتخاب‌های متناقض، death/absence و سه پایان؛
- پایان هر مسیر با علت‌های قابل توضیح در داده کمپین.

**Handoff:** محور ۴ رویدادها و consequences را به محور ۱ برای تغییر وضعیت منطقه، به محور ۲ برای actor knowledge و به محور ۵ برای تغییر mission graph بازمی‌گرداند.

---

## محور ۵ — طراحی مأموریت و عملیات
**Mission Design & Tactical Operations**

### هدف تجربه

هر مأموریت مسئله‌ای خاص، ریتم مشخص و مسیرهای معتبر داشته باشد. ساختار مشترک عملیات خوانایی می‌دهد؛ تنوع objective و شرایط از تکرار جلوگیری می‌کند.

### قابلیت‌های هدف

- Mission contract: Briefing, Insertion, Recon, Primary/Secondary Objectives, Extraction, Debrief.
- Route Graph با node type، edge requirement، threat، visibility، traversal mode و objective linkage.
- رویکردهای stealth/direct/environmental-social با تفاوت واقعی در ورود، objective و extraction.
- dynamic events محدود و authored: reinforcements، weather، target relocation، communications loss و civilian evacuation.
- extraction director با شروط خطر، زمان، resources و campaign state.
- vertical spaces با stair/elevator/ladder/tunnel connector قابل اعتبارسنجی.
- Mission data جدا از scene presentation؛ scene فقط realization معتبر داده باشد.

### خروجی و معیار

- مأموریت‌های فعال دارای مسیرهای تست‌شده و قابل تکمیل؛
- route validator، objective dependency validator و campaign regression؛
- شکست optional objective مسیر اصلی را softlock نکند؛
- extraction نتیجه رفتار بازیکن را منعکس کند.

**Handoff:** محور ۵ به محور ۱ نیازهای محیط و route nodeها را تعریف می‌کند؛ محور ۲ encounter/patrolها را روی آن می‌نشاند؛ محور ۴ پیامدهای روایی را تعیین می‌کند.

---

## محور ۶ — UI/UX و اطلاعات عملیاتی
**HUD, Tactical UI & Accessibility**

### هدف تجربه

بازیکن اطلاعات درست را در زمان درست دریافت کند، بدون آنکه HUD جای مشاهده جهان را بگیرد. UI باید برای landscape/touch و صفحه‌های کوچک طراحی شود.

### قابلیت‌های هدف

- HUD وضعیت سلامت، مهمات، weapon state، interaction، alert و objective.
- Tactical map فقط اطلاعات کشف‌شده/شناخته‌شده را نشان دهد؛ مسیر ناشناخته به‌عنوان دانسته نمایش داده نشود.
- Inventory/Journal/Evidence/Hypothesis/Dialogue به stateهای واقعی متصل باشند.
- localization فارسی/انگلیسی با RTL، فونت و layout آزموده‌شده.
- safe area، scale، left-handed layout، remapping و touch cancellation.
- accessibility: subtitle controls، contrast، text size، camera sensitivity و feedback alternatives.

### خروجی و معیار

- هر UI state با domain data واقعی تغذیه شود؛
- کنترل کیبورد/موس/کنترلر/لمس به‌صورت جداگانه و ترکیبی تست شود؛
- no dead-end focus، overflow یا lost pointer ownership؛
- هیچ اطلاعات پنهانی در map/HUD افشا نشود.

**Handoff:** محور ۶ داده واقعی محورهای ۱ تا ۵ را نمایش می‌دهد؛ منبع حقیقت یا مالک gameplay state نیست.

---

## محور ۷ — معماری فنی، QA و انتشار
**Architecture, QA, Performance & Release**

### هدف تجربه

بازی قابل نگهداری، قابل تکرار، قابل تست و قابل انتشار شود. «کد نوشته شد» پایان کار نیست؛ Unity import/compile، تست runtime و دستگاه واقعی گیت‌های مستقل‌اند.

### قابلیت‌های هدف

- domain logic خالص و engine adapters؛ یک مالک برای Campaign/Inventory/Save؛
- schema versioning و migration؛ recovery برای interrupted/corrupt save؛
- static validation، Unit/EditMode/PlayMode، campaign regression و performance tests؛
- metrics برای frame time، memory، GC, load time، save size، draw calls و streaming;
- CI licensed Unity و Android ARM64 IL2CPP؛ artifact retention؛
- QA ماتریسی روی دستگاه low/mid/high؛
- build signing، privacy/store checks، localization و release checklist.

### خروجی و معیار

- clean checkout در Unity نسخه pin شده باز و compile شود؛
- test/build واقعی با log و artifact قابل بازبینی؛
- هیچ skipped job به‌عنوان pass گزارش نشود؛
- release gate با شواهد device، crash/soak و regression بسته شود.

**Handoff:** این محور گیت مشترک همه محورهاست؛ هر محور برای هر increment باید معیار و شواهد QA تحویل دهد.

---

## 4. ترتیب اجرا و وابستگی بین محورها

ترتیب عددی، ترتیب اولویت محصولی است؛ نه waterfall سفت و سخت. محور ۷ از روز اول کیفیت را کنترل می‌کند و محور ۴ باید از ابتدا با محور ۱ هماهنگ باشد.

| موج | حوزه | خروجی کلیدی | شرط عبور |
|---|---|---|---|
| Wave 0 | QA/Architecture | baseline، Unity reproducibility، مالکیت داده و test harness | شواهد baseline و مرزهای فنی ثبت شوند |
| Wave 1 | محور ۱ + برش کوچک ۵ | Route Graph و تعامل محیطی برای 01-01..03 | validator و یک مسیر چندروشی در Unity |
| Wave 2 | محور ۲ | perception → investigation → squad report روی همان مسیر | AI بدون omniscience و با تست deterministic |
| Wave 3 | محور ۳ | encounter، cover، ammo، injury و recovery | حلقه combat/survival کامل و save-safe |
| Wave 4 | محور ۴ | trace/event → observation → consequence | یک زنجیره causal قابل مشاهده و migration-safe |
| Wave 5 | محور ۶ | UI برای اطلاعات کشف‌شده و منابع واقعی | touch/accessibility/localization QA |
| Wave 6 | محور ۵ | تعمیم الگو به مأموریت‌های بعدی | mission/campaign regression و content gates |
| Wave 7 | محور ۷ | Android profiling و release candidate | build/device evidence و release checklist |

### چرا محور ۱ را قبل از گسترش AI/Combat جلو می‌بریم؟

AI و combat بدون affordanceهای فضایی معتبر، به دشمنانی در یک زمین خاکستری تبدیل می‌شوند. Route Graph و interactable contract به AI می‌گوید کجا می‌تواند برود و چه چیزی را می‌تواند بررسی کند؛ به combat می‌گوید cover واقعی چیست؛ به mission design می‌گوید کدام مسیرها واقعاً معتبرند. بنابراین اولین سرمایه‌گذاری باید روی «فضای قابل خواندن و قابل اعتبارسنجی» باشد، نه افزایش تعداد دشمن یا سلاح.

---

## 5. Definition of Done مشترک

هر increment باید تمام موارد مرتبط را پوشش دهد:

1. **Player contract:** رفتار قابل مشاهده و قابل دسترس بازیکن دقیقاً تعریف شده باشد.
2. **Ownership:** مالک state، نویسنده state، خواننده‌ها و lifecycle مشخص باشند.
3. **Data contract:** stable IDs، schema version، validation و migration روشن باشند.
4. **Failure modes:** missing reference، blocked path، duplicate event، invalid numeric input، interrupted save و scene unload پوشش داده شوند.
5. **Determinism:** simulation خالص یا seeded باشد؛ زمان با tick/delta مشخص کنترل شود.
6. **Bounded cost:** صف، cache، search، candidate count، update cadence، pooling و allocations سقف داشته باشند.
7. **Tests:** invariant، boundary، idempotency، migration، integration و runtime tests متناسب اضافه شوند.
8. **Integration:** scene/prefab wiring، HUD، audio/visual feedback و save path به‌صورت واقعی بررسی شوند.
9. **Documentation:** وضعیت طراحی/کد/اتصال/تست/دستگاه جداگانه اعلام شود.
10. **Delivery:** diff کوچک، commit قابل بازبینی، PR با scope مشخص و مرحله بعد روشن باشد.

---

## 6. سیاست وضعیت و گزارش پیشرفت

برای هر قابلیت از این برچسب‌ها استفاده می‌کنیم:

- **Design-only:** فقط طراحی/قرارداد دارد.
- **Source-implemented:** کد در مخزن وجود دارد.
- **Integrated:** به مالک runtime و asset/scene مصرف‌کننده متصل است.
- **Unity-verified:** در Unity Editor/PlayMode با log قابل بازبینی تأیید شده است.
- **Device-verified:** روی دستگاه هدف و با اندازه‌گیری تأیید شده است.

در پایان هر PR باید این جدول تکمیل شود؛ از عباراتی مانند «کامل»، «AAA»، «کاملاً playable» یا «بهینه» بدون evidence استفاده نشود.

| قابلیت | وضعیت | شواهد/مسیر | گام بعد |
|---|---|---|---|
| Red Bay terrain pipeline | Source-implemented / Editor-time | `Documentation/RED_BAY_OPEN_WORLD.md` | اجرای builder و بررسی scene/navmesh |
| Region consequence model | Source-implemented | `Assets/Scripts/World/WorldConsequenceModel.cs` | اتصال object state به route graph |
| World memory ledger | Source-implemented | `Assets/Scripts/World/WorldMemoryLedger.cs` | trace lifecycle و actor knowledge |
| 15 mission catalog | Authored data | README و campaign docs | playable integration برای مأموریت‌های باقی‌مانده |
| Unity tests | Test sources exist | `Assets/Tests` | اجرای واقعی در Unity licensed runner |
| Android build/device QA | Not verified | Main branch audit | build و profiling واقعی |

---

## 7. کار بعدی مصوب برای شروع توسعه

1. سند اجرایی محور ۱ را در `Documentation/AXIS_01_DYNAMIC_WORLD_EXECUTION_PLAN_FA.md` دنبال کنید.
2. ابتدا route data و validator را برای 01-01 تا 01-03 طراحی کنید؛ از ایجاد manager موازی یا Save schema جدید بدون ضرورت خودداری شود.
3. قبل از کدنویسی، مسیرهای فعلی `Landing.json`، `MissionLayouts.json`، `CampaignMissionWorldBlockout`، `WorldConsequenceRuntime` و `WorldMemoryLedger` را با قرارداد Route Graph تطبیق دهید.
4. یک vertical slice محدود انتخاب کنید: یک ساختمان/محوطه با حداقل دو ورودی واقعی، یک interactable با state پایدار، یک objective و دو مسیر استخراج/فرار.
5. تست‌های pure C# برای graph connectivity، شرط دسترسی، invalid node/edge، objective reachability و deterministic serialization را پیش از اتصال Unity بنویسید.
6. سپس integration در Unity، PlayMode و Android profiling انجام شود. اگر محیط فاقد Unity Editor یا license است، آن مرحله صریحاً باز بماند.

**این نقشه راه جایگزین اسناد موجود نیست؛ قرارداد اولویت‌بندی و اتصال آن‌هاست.**
