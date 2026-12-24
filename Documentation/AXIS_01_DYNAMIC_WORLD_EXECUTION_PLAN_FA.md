# محور ۱ — برنامه اجرایی جهان پویا و آزادی عمل بازیکن

**نسخه:** 1.0  
**تاریخ:** 2026-12-24  
**مبنای فنی:** Unity 6000.7.1f1 / URP 17.7 / Android / Offline-first  
**وضعیت:** طراحی اجرایی مبتنی بر ممیزی `main`؛ ممیزی داده و مصرف‌کننده‌های فاز 1A در `Documentation/AXIS_01_PHASE_1A_DATA_AUDIT_FA.md` ثبت شده است. Route Graph runtime یا محتوای جدید صحنه در این تغییر پیاده‌سازی نشده است.

---

## 1. خلاصه تصمیم فنی

محور اول به معنی ساخت یک نقشه بزرگ‌تر نیست. هدف، تبدیل فضای فعلی Red Bay به مجموعه‌ای از مسیرها و مکان‌های قابل فهم و قابل تعامل است که هر کدام affordance، شرط دسترسی، خطر و پیامد مشخص دارند.

**تصمیم پیشنهادی:** یک Route Graph داده‌محور و مستقل از Unity به‌عنوان قرارداد مسیریابی/عملیات اضافه شود؛ داده authored مأموریت از scene presentation جدا بماند. کد Unity فقط graph را به NavMesh، اشیای تعاملی، Objectiveها و HUD متصل کند. برای وضعیت پایدار اشیا از مالکیت ذخیره‌سازی موجود استفاده شود و هیچ Campaign Director، Save Manager یا World State Manager موازی ساخته نشود.

**دامنه اولین برش:** مأموریت‌های فعال فصل اول (01-01، 01-02، 01-03)؛ سپس یک vertical slice محدود در یکی از این مأموریت‌ها. طراحی ۱۵ مأموریت حفظ می‌شود، اما تا زمان اجرای واقعی سه مأموریت اول و عبور از gateها، ساخت graph برای ۱۵ مأموریت یا اعلام playable بودن همه آن‌ها در اولویت نیست.

---

## 2. یافته‌های ممیزی محور اول

### 2.1 پایه‌های موجود

| جزء | وضعیت مبتنی بر source/docs | مسیر مرجع |
|---|---|---|
| جهان پایه Red Bay | سازنده Editor-time برای Terrain حدود ۱ کیلومتر، terrain layers، landmark، tree population، water، rain/fog و NavMesh پایه تعریف شده است. | `Documentation/RED_BAY_OPEN_WORLD.md` |
| حفاظت کریدور قدیمی | world installer باید کریدور LandingIsland و مرز اتصال NavMesh را حفظ کند. | همان سند |
| ابعاد ۱۵ مأموریت | کاتالوگ profile و تبدیل مختصات برای مأموریت‌ها مستند است؛ ارتفاع و طبقات در آن فعلاً هدف تولیدند، نه هندسه عمودی کامل. | `Documentation/CAMPAIGN_WORLD_SCALE_AND_SPATIAL_DESIGN_FA.md` |
| Blockout مأموریت | landmarkها و propهای mission-specific در blockout وجود دارند. | `Assets/Scripts/World/CampaignMissionWorldBlockout.cs` |
| تعامل | قرارداد `IInteractable` و `InteractionProbe` وجود دارد؛ ray-selected object بر هدف proximity اولویت دارد. | `Assets/Scripts/Interaction/IInteractable.cs`, `InteractionProbe.cs` |
| پیامد منطقه | `WorldConsequenceModel` سیگنال‌های bounded و deterministic را روی region state اعمال می‌کند؛ `WorldConsequenceRuntime` با cadence ثابت و Save موجود کار می‌کند. | `Assets/Scripts/World/WorldConsequenceModel.cs`, `WorldConsequenceRuntime.cs` |
| حافظه کمپین | `WorldMemoryLedger` رویدادهای کمپین و player observations را با idempotency و provenance ذخیره می‌کند. | `Assets/Scripts/World/WorldMemoryLedger.cs` |
| تست | EditMode/PlayMode assemblies و تست‌های World Memory/Consequence وجود دارند. | `Assets/Tests/EditMode`, `Assets/Tests/PlayMode` |

### 2.2 شکاف‌هایی که باید صریح بمانند

1. Route Graph مستقل با Node/Edge، validation و traversal policy در ممیزی source اثبات نشده است.
2. بزرگ بودن bounds یا وجود landmark به معنی وجود مسیرهای جایگزین قابل پیمایش نیست.
3. Region state فعلی جایگزین state مستقل هر door/camera/generator/bridge نیست.
4. وجود `WorldConsequenceInteractable` به معنی اتصال همه prefabها و صحنه‌ها به آن نیست.
5. ارتفاع/طبقات در profileهای مأموریت، geometry، stairs، elevator، ladder، tunnel یا NavMesh link واقعی تولید نمی‌کنند.
6. سازنده جهان Editor-time است؛ اجرای آن و ذخیره Scene باید در Unity انجام شود.
7. GitHub CI فعلی بدون Unity license نمی‌تواند compile، EditMode/PlayMode یا Android build را اثبات کند.

---

## 3. اصول طراحی غیرقابل مذاکره

- **Graph truth ≠ visual dressing:** فقط مسیرهایی که هندسه و اتصال واقعی دارند در graph فعال باشند.
- **One source of truth:** شناسه‌های مأموریت و Objective از Campaign data موجود بیایند؛ Route Graph نسخه دوم progression نسازد.
- **Stable IDs:** شناسه node/edge/object/interaction پس از انتشار save تغییر نکند.
- **No hidden shortcuts:** مسیر مخفی فقط پس از کشف یا تعامل لازم در UI بازیکن شناخته شود؛ AI نیز فقط با perception معتبر آن را بداند.
- **Feasibility before preference:** مسیر قبل از scoring باید از نظر access, traversal, state و geometry معتبر باشد.
- **Deterministic core:** اعتبارسنجی و انتخاب مسیر خالص/قابل تست باشد؛ randomness فقط با seed صریح.
- **Bounded execution:** تعداد node/edge، جست‌وجو، event history، cache و عملیات هر tick سقف داشته باشند.
- **Mobile-first:** graph data کم‌حجم؛ NavMesh و scene objects فقط برای sector فعال؛ بدون جست‌وجوی کامل graph در هر فریم.
- **Fail safe:** graph خراب یا missing optional connector نباید بازیکن را در Objective اجباری softlock کند؛ fallback authored باید تعریف شود.
- **Evidence-based status:** داده graph، کد runtime، scene wiring و تأیید دستگاه چهار مرحله جدا هستند.

---

## 4. قرارداد Route Graph

### 4.1 Mission Route Graph

هر مأموریت یک graph با شناسه نسخه‌دار دارد:

- `missionId`: همان شناسه پایدار موجود در Campaign catalog.
- `graphId`: شناسه ثابت graph، مانند `redbay.01-02.routes`.
- `schemaVersion`: نسخه ساختار داده.
- `contentRevision`: نسخه authored برای تغییرات محتوایی.
- `coordinateSpace`: واحد متر و قرارداد local/world transform مشخص.
- `entryNodeIds`: یک یا چند insertion node.
- `extractionNodeIds`: نقاط استخراج مجاز.
- `nodes[]`: مکان‌ها/نقاط عملیات.
- `edges[]`: اتصال‌های قابل پیمایش.
- `objectiveBindings[]`: اتصال Objective موجود به nodeهای graph.
- `fallbackPolicy`: رفتار در نبود NavMesh/optional content.

### 4.2 Route Node

هر node حداقل این فیلدها را دارد:

| فیلد | معنا |
|---|---|
| `id` | stable ID، یکتا در graph |
| `kind` | Insertion, Landmark, Entry, Objective, Evidence, Cover, Observation, VerticalConnector, SafeArea, Extraction, Hazard, Interaction |
| `position` | موقعیت authored در coordinate space graph |
| `levelId` | لایه/طبقه/زیرزمین/پشت‌بام؛ مقدار پیش‌فرض `ground` |
| `radiusMeters` | شعاع تعامل/ناحیه، با حداقل و حداکثر اعتبارسنجی‌شده |
| `risk` | سطح authored خطر؛ تخمین gameplay، نه حقیقت پنهان AI |
| `concealment` | کیفیت پنهان‌سازی authored |
| `exposure` | میزان در معرض دید بودن |
| `capabilities` | امکان cover, observe, interact, climb, breach, hide, rescue و غیره |
| `accessTags` | کلید/ابزار/رویداد لازم برای دسترسی |
| `objectiveIds` | Objectiveهای متصل؛ فقط ارجاع به IDهای اصلی |
| `worldObjectId` | شناسه پایدار شیء، در صورت وجود |
| `discoveryRule` | آیا node از ابتدا شناخته‌شده است یا با مشاهده/مدرک کشف می‌شود |
| `sectorId` | شناسه sector برای streaming/activation |
| `isMandatory` | آیا برای تکمیل مسیر اصلی لازم است |

### 4.3 Route Edge

Edge جهت‌دار است؛ برای مسیر دوطرفه باید دو جهت معتبر تعریف شوند یا یک policy صریح دوطرفه داشته باشد.

| فیلد | معنا |
|---|---|
| `id` | stable edge ID |
| `fromNodeId`, `toNodeId` | دو سر اتصال |
| `traversalMode` | Walk, Crouch, Climb, Ladder, Door, Window, Swim, Crawl, Elevator, Drop, Vault |
| `distanceMeters` | هزینه هندسی تقریبی؛ هنگام validation با مسیر واقعی مقایسه می‌شود |
| `baseRisk` | خطر authored برای طراحی؛ ادراک AI باید جدا باشد |
| `noiseCost` | صدای مورد انتظار traversal |
| `visibilityCost` | exposure مسیر |
| `timeCostSeconds` | زمان تقریبی برای planning، نه زمان قطعی |
| `requirements[]` | کلید، ابزار، power، objective flag یا interaction state |
| `blockedByObjectId` | مانع/در/پل/دوربین مرتبط |
| `oneWay` | یک‌طرفه بودن |
| `isOptional` | اختیاری بودن |
| `unlockEventId` | رویداد لازم برای بازشدن edge، در صورت نیاز |
| `navMeshLinkId` | اتصال NavMesh یا adapter scene، نه reference خام داخل JSON |
| `fallbackEdgeId` | مسیر جایگزین در صورت unavailable شدن connector |

### 4.4 شرط دسترسی و traversal

شرط دسترسی نباید به رشته‌های دلخواه و غیرقابل اعتبارسنجی تبدیل شود. در نسخه اول فقط operatorهای محدود و قابل تست لازم‌اند:

- `HasItem(itemId)`
- `HasCampaignFlag(flagId)`
- `WorldObjectStateEquals(objectId, state)`
- `ObjectiveStateAtLeast(objectiveId, state)`
- `RegionValueAtLeast(regionId, field, value)`
- `NodeDiscovered(nodeId)`

برای AND/OR از ساختار تو‌در‌تو با عمق محدود استفاده شود. اجرای script یا expression آزاد در داده مأموریت ممنوع است.

### 4.5 وضعیت شیء تعاملی

برای اشیای پایدار مانند در، دوربین، ژنراتور، آژیر، پل و پنل برق:

- `worldObjectId` یکتا و پایدار است.
- `initialState` از authored data می‌آید.
- `allowedTransitions` محدود و صریح است.
- `interactionActionId` برای idempotency مشخص می‌شود.
- `resultingEvent` به World Consequence/World Memory موجود متصل می‌شود.
- `persistenceTier` تعیین می‌کند state transient، session یا campaign است.
- اگر state در Save ذخیره می‌شود، migration و reset-new-campaign باید تعریف شود.
- اثر فیزیکی در scene باید پس از load با state authoritative همگام شود.

برای مثال خاموش‌کردن دوربین: `powered → disabled`. بازگشت آن به `powered` فقط با event مشخص مانند `generator-restored` یا repair interaction مجاز است؛ نه با timer تصادفی.

---

## 5. رفتار مورد انتظار در گیم‌پلی

### 5.1 قبل از ورود

- Briefing فقط اطلاعاتی را نشان می‌دهد که تیم از قبل می‌داند.
- Insertion options بر اساس مأموریت و وضعیت کمپین فیلتر می‌شوند.
- مسیرها به‌عنوان known/unknown از هم جدا می‌شوند.
- بازیکن می‌تواند مسیر reconnaissance را انتخاب کند؛ اما اطلاعاتی که هنوز کشف نشده در map نمایش داده نمی‌شود.

### 5.2 حین مأموریت

- نزدیک‌شدن به node قابل مشاهده، interaction prompt یا discovery را فعال می‌کند.
- استفاده از در/پنجره/نردبان/تونل فقط وقتی مجاز است که edge و geometry هر دو معتبر باشند.
- خاموش‌کردن برق یا دوربین، state object را تغییر می‌دهد و event پایدار ثبت می‌کند.
- AI از همین geometry و connector استفاده می‌کند، ولی knowledge/route choice آن بر اساس perception و squad reports خودش محدود می‌ماند.
- بازیکن می‌تواند با مسیر جایگزین از یک مانع عبور کند؛ در صورت عدم دسترسی، feedback روشن و مسیر قابل استفاده نمایش داده شود.
- objective اختیاری، evidence و rescue route باید از progression اصلی جدا باشند تا از softlock جلوگیری شود.

### 5.3 پس از مأموریت/بازگشت

- فقط پیامدهای authored و meaningful به Campaign Save منتقل شوند.
- رویدادهای transient مانند sound pulse، particle و temporary focus در ledger کمپین ذخیره نشوند.
- اشیای campaign-persistent پس از reload/scene revisit همان state را نشان دهند.
- گزارش مأموریت، تغییرهای قابل مشاهده و علت آن‌ها را نمایش دهد؛ نه فقط نمره کلی.

---

## 6. تقسیم محور ۱ به زیرمرحله‌های اجرایی

## فاز 1A — Baseline و قرارداد داده

**هدف:** روشن‌کردن ساختار فعلی و تثبیت قرارداد پیش از تغییر runtime.

کارها:
1. بررسی کامل `Landing.json`، `MissionLayouts.json`، `MissionWorldProfiles.json` و مصرف‌کننده‌های آن‌ها.
2. استخراج IDهای واقعی Objective/mission/prop و ثبت هرگونه collision یا ID ناپایدار.
3. ترسیم dependency map بین `CampaignDirector`، `AdventureSaveSystem`، `WorldConsequenceRuntime`، `WorldMemoryLedger`، `InteractionProbe`، NavMesh و sector streaming.
4. انتخاب فرمت نهایی Route Graph با توجه به pipeline فعلی Resources JSON و validatorهای Python/C# موجود.
5. تعیین بودجه: حداکثر node/edge در هر مأموریت، search expansion، JSON bytes، per-tick work و active sectors.
6. تعیین policy برای versioning و migration؛ از افزودن Save field تا زمانی که اولین persistent route object واقعاً لازم نشده پرهیز شود.

**خروجی:** audit تکمیلی داده، schema اولیه و ADR کوتاه.

**معیار عبور:** تمام IDهای referenced در schema به منبع معتبر اشاره کنند و هیچ owner موازی برای Campaign/Save معرفی نشود.

**مرحله بعد:** فاز 1B باید schema را با fixtureهای واقعی 01-01 تا 01-03 پر کند و validator را بنویسد.

## فاز 1B — Route Graph برای سه مأموریت فعال

**هدف:** تبدیل blockout و layout فعلی به گراف مسیر قابل اعتبارسنجی.

کارها:
1. graph برای 01-01: Shore Landing، wreckage، beach approach، ridge/rock approach، relay hut، evidence و extraction.
2. graph برای 01-02: forest trail، service track، communications outpost، observation points، evidence/rescue و alternate approach.
3. graph برای 01-03: river valley، crossing، cave/service passage، elevated bank و extraction.
4. تعریف vertical connectorها فقط در جاهایی که geometry فعلی واقعاً وجود دارد.
5. اتصال objectiveها به nodeها با stable ID موجود؛ هیچ index-based objective binding مجاز نیست.
6. تعریف stealth/direct/environmental-social به‌عنوان tags/route sets قابل اندازه‌گیری، نه سه دکمه نمایشی.
7. نوشتن validator برای duplicate IDs، dangling references، invalid coordinate، unreachable mandatory objective، extraction reachability، cycles ناخواسته و invalid access rules.

**خروجی:** سه graph داده‌محور و گزارش validation.

**معیار عبور:** همه objectiveهای اجباری از حداقل یک insertion node قابل دسترس باشند و حداقل یک extraction node reachable باشد. مسیرهای اختیاری باید از مسیر اصلی جدا و قابل توضیح باشند.

**مرحله بعد:** فاز 1C باید یک graph منتخب را به runtime traversal و NavMesh adapter وصل کند.

## فاز 1C — Runtime Graph Adapter و Traversal

**هدف:** اطمینان از اینکه داده graph با صحنه واقعی منطبق است.

کارها:
1. ساخت adapter کوچک برای تبدیل node/edge به world position و NavMesh query.
2. validation صحنه‌ای برای وجود collider، NavMesh area و connectorهای لازم.
3. جلوگیری از فعال‌شدن edgeهایی که در scene geometry واقعی ندارند.
4. تعریف مسیر fallback برای optional connectorهای غایب.
5. cache کردن graph و route query؛ از pathfinding graph در هر frame اجتناب شود.
6. ثبت diagnostics: node نامعتبر، edge blocked، مقصد unreachable، connector missing.
7. بررسی اتصال NavMesh جدید Red Bay به کریدور قدیمی LandingIsland.

**خروجی:** مسیرهای واقعی در یک مأموریت فعال، همراه با diagnostics.

**معیار عبور:** traversal واقعی بازیکن و AI به nodeها بدون teleport یا path mismatch؛ هیچ Objective اجباری softlock نشود.

**مرحله بعد:** فاز 1D باید اشیای محیطی را به state transition و event persistence متصل کند.

## فاز 1D — World Interaction و State Persistence

**هدف:** محیط با تعامل بازیکن تغییر کند و تغییرات مهم باقی بمانند.

اولویت تعامل‌ها:
1. در قفل‌دار: locked / unlocked / open / damaged.
2. دوربین: powered / disabled / destroyed.
3. ژنراتور: off / damaged / running.
4. آژیر: armed / disabled / triggered.
5. مانع/پل: intact / blocked / repaired / destroyed، فقط اگر physical representation مناسب وجود داشته باشد.
6. evidence container: sealed / accessible / collected.

کارها:
- تعریف transition table و precondition/result؛
- استفاده از `IInteractable` موجود و promptهای فعلی؛
- اعمال event با stable id و idempotency؛
- ذخیره فقط stateهای campaign-persistent در Save موجود؛
- sync کردن prefab/scene presentation پس از load؛
- افزودن تست duplicate interaction، invalid transition، interrupted save و new campaign reset.

**خروجی:** یک محیط کوچک که حداقل دو شیء stateful دارد و تغییرشان در reload باقی می‌ماند.

**معیار عبور:** interaction یک بار اثر کند، UI/visual state با Save همگام باشد و event replay state را خراب نکند.

**مرحله بعد:** فاز 1E باید پیامد object/region را به patrol، danger و mission state وصل کند.

## فاز 1E — تطبیق جهان و Campaign Consequences

**هدف:** رفتار منطقه به تصمیمات بازیکن واکنش دهد.

کارها:
- نگاشت object event به Region signal موجود؛
- تعیین ناحیه اثر و دامنه اثر، نه افزایش global alert برای هر اتفاق کوچک؛
- اتصال خاموش‌شدن alarm/camera به detection pressure و مسیر گشت، با تاخیر و محدودیت منطقی؛
- اتصال power state به چراغ/door/terminalهای مشخص؛
- اتصال rescue/supply/evidence به وضعیت منطقه و narrative flags موجود؛
- ثبت علت تغییر برای debrief/journal؛
- حفظ تفکیک world truth، actor knowledge و player observation.

**خروجی:** یک انتخاب محیطی با پیامد فوری و پیامد قابل مشاهده در بازدید/مأموریت بعدی.

**معیار عبور:** نتیجه قابل بازتولید، قابل توضیح و migration-safe باشد؛ AI فقط از طریق perception/report آن را بداند.

**مرحله بعد:** فاز 1F باید streaming و performance را برای graph و object states بررسی کند.

## فاز 1F — Streaming، مقیاس و بودجه موبایل

**هدف:** افزایش جزئیات بدون رشد کنترل‌نشده حافظه و frame time.

کارها:
- اتصال graph sectorId به سیستم prop sector streaming؛
- active set با hysteresis برای جلوگیری از load/unload thrash؛
- pooling با سقف و reset کامل state؛
- LOD/culling و کاهش rendererهای غیرقابل مشاهده؛
- کاهش update frequency برای regionهای دور از بازیکن؛
- instrumentation برای active objects، pooled objects، graph query count، GC alloc، load latency و memory;
- تست بازگشت به sector و load/unload مکرر.

**خروجی:** بودجه مشخص per device class و گزارش profiling.

**معیار عبور:** no unbounded growth، no duplicate objects، no stale pooled state، frame-time و memory در بودجه توافق‌شده.

**مرحله بعد:** فاز 1G باید کل slice را با تست‌های ترکیبی و QA انسانی در Unity و Android ببندد.

## فاز 1G — Acceptance و تحویل محور

**هدف:** اثبات یک تجربه قابل‌بازی، نه فقط graph معتبر.

سناریوهای تست:
- بازیکن از insertion A وارد شود و با مسیر stealth به Objective برسد.
- همان Objective با مسیر مستقیم/پرخطر قابل انجام باشد.
- یک optional path پس از کشف/تعامل باز شود.
- در یا دوربین تغییر state دهد و پس از reload همان state باقی بماند.
- یک optional objective شکست بخورد بدون اینکه مسیر اصلی قفل شود.
- extraction اصلی unavailable شود و fallback authored فعال شود.
- AI مسیر را با توجه به اطلاعات خودش انتخاب کند، نه بازیکن.
- scene unload/reload و pause/resume state را خراب نکند.
- بازیکن در حداقل دستگاه هدف از مسیر عبور کند و performance ثبت شود.

**خروجی:** Test report، Unity logs، ویدئوی QA کوتاه، profiler capture و PR جداگانه runtime.

**معیار عبور:** همه acceptanceهای اجباری pass؛ موارد unverified به‌صراحت open باقی بمانند.

**مرحله بعد:** پس از عبور فاز 1G، فاز 1B/1C برای 02-01 به بعد تکرار شود و محور ۲ روی graph پایدار توسعه یابد.

---

## 7. پیشنهاد اولین Vertical Slice

**مکان پیشنهادی:** communications outpost در مأموریت 01-02، چون به هویت جنگل/رله و کشف اطلاعات متصل است و چند رفتار را با هزینه محدود می‌آزماید.

### عناصر slice

- دو ورودی واقعی: مسیر service track و مسیر جنگلی/پوشیده.
- یک مسیر دیدبانی برای reconnaissance؛ موقعیت آن باید واقعاً line-of-sight مفید داشته باشد.
- یک door/entry interactable با state پایدار.
- یک camera یا alarm قابل غیرفعال‌سازی، در صورتی که prefab/asset و gameplay loop آن آماده باشد.
- یک objective اصلی و یک evidence optional با stable IDs موجود.
- دو extraction/retreat choices یا یک خروج اصلی و یک fallback واقعی.
- patrolهای فعلی با route constraints؛ اضافه‌کردن تعداد دشمن به‌عنوان جایگزین طراحی مسیر ممنوع.

### چرا این slice؟

- محیط فعلی و اسناد مأموریت با آن هم‌راستا هستند.
- یک محیط محدود برای اثبات graph، access condition، interaction، Save و AI فراهم می‌کند.
- ریسک تغییر scene بزرگ یا بازنویسی سیستم Campaign پایین‌تر است.
- اگر graph/interaction/save contract شکست بخورد، هزینه اصلاح از توسعه هم‌زمان ۱۵ نقشه بسیار کمتر است.

### شرط شروع پیاده‌سازی

قبل از کدنویسی runtime باید تأیید شود که scene فعلی 01-02 واقعاً ورودی دوم، مسیر جنگلی، LOS و محل interaction قابل استفاده دارد. اگر geometry موجود نیست، ابتدا blockout/scene authoring انجام شود؛ نباید با افزودن node خیالی، قابلیت جعلی اعلام شود.

---

## 8. طراحی آزمون و ابزار اعتبارسنجی

### Unit/EditMode

- schema version و required fields؛
- duplicate/missing node IDs؛
- dangling edge references؛
- invalid/NaN/infinite positions و costs؛
- edge requirement با operator ناشناخته؛
- graph بدون insertion/extraction؛
- mandatory objective unreachable؛
- extraction unreachable؛
- one-way edge و cycle policy؛
- deterministic serialization/load؛
- maximum node/edge/query budgets؛
- state transition invalid و idempotency.

### Integration/PlayMode

- node position با transform و mission profile؛
- NavMesh reachability و connector existence؛
- interaction probe به شیء درست برسد؛
- state transition با visual state همگام شود؛
- Save/load و scene reload؛
- objective completion با CampaignDirector یگانه؛
- graph route و AI patrol هماهنگ شوند؛
- sector unload/load هیچ state یا object duplicate نسازد.

### Manual/Device QA

- کنترل landscape و multitouch؛
- مسیرهای مختلف با کنترل لمسی؛
- camera collision و visibility؛
- load transition و pause/resume؛
- profiling روی low/mid Android؛
- بررسی thermal و sustained frame-time، نه فقط یک فریم benchmark.

**محدودیت محیط فعلی:** دسترسی فعلی این کار به GitHub API است؛ Unity Editor، scene runtime، Android device و Unity licensed runner در این نشست در دسترس/اثبات‌شده نیستند. بنابراین هر تستی که اینجا اجرا نشده باید در وضعیت pending باقی بماند.

---

## 9. ریسک‌ها و راهکار کاهش

| ریسک | اثر | کاهش ریسک |
|---|---|---|
| Graph و MissionLayout داده‌های تکراری شوند | تناقض مسیر/Objective | graph فقط navigation/affordance باشد؛ Campaign data مالک Objective بماند |
| مسیر گرافی بدون هندسه واقعی | softlock و AI stuck | scene validator و NavMesh verification قبل از فعال‌سازی |
| Save schema زودهنگام تغییر کند | ناسازگاری Save | ابتدا فقط event/ID موجود؛ schema جدید فقط با نیاز اثبات‌شده و migration |
| AI از graph اطلاعات مخفی بگیرد | omniscience | discovered/known graph view مجزا برای player و actor |
| state اشیا در pooling reset نشود | duplicate/false state | authoritative state lookup در spawn/enable و test pool reuse |
| update هر فریم یا graph search بزرگ | افت موبایل | cache، cadence، bounded search و profiling |
| گسترش به ۱۵ مأموریت پیش از slice | scope explosion | gate سه مأموریت فعال و یک slice نمونه |
| Unity tests در CI skip شوند | اعتماد کاذب به green CI | statusهای static/Unity/device مستقل گزارش شوند |

---

## 10. فازبندی اجرایی و وضعیت واقعی

| فاز | خروجی | وضعیت |
|---|---|---|
| 1A — Data/consumer audit | ممیزی منابع و مصرف‌کننده‌های واقعی | انجام‌شده در سطح source؛ Scene/NavMesh هنوز pending |
| 1B — Route Graph contract & fixtures | ADR، JSON Schema، fixture سه مأموریت، validator و تست invariant | ایجاد و commit شده؛ اجرای validator/test suite هنوز نیازمند runner |
| 1C — Scene evidence & runtime adapter | بررسی Chapter01/Mission0102، anchor resolution، NavMesh validation، pure C# model و adapter | بعدی؛ نیازمند Unity Editor |
| 1D — Persistent interactables | دو object state واقعی با Save ownership موجود | بعد از انتخاب object و audit Save |
| 1E — AI/World integration | patrol adaptation، alert propagation و world consequence bindings | پس از 1C/1D |
| 1F — Streaming/performance | sector budgets، pooling و profiling | پس از vertical slice |
| 1G — Regression/release gate | campaign flow و device validation | پیش از گسترش به ۱۵ مأموریت |

### خروجی‌های افزوده‌شده در فاز 1B

- `Documentation/ADR_001_ROUTE_GRAPH_CONTRACT_FA.md`
- `Assets/Resources/RouteGraphs/route-graph-v1.schema.json`
- `Assets/Resources/RouteGraphs/0101.json`
- `Assets/Resources/RouteGraphs/0102.json`
- `Assets/Resources/RouteGraphs/0103.json`
- `Tools/validate_route_graphs.py`
- `Tools/tests/test_route_graphs.py`

Fixtureها دقیقاً از Objective IDهای `CampaignContent` و مختصات target/patrol در فایل‌های canonical ساخته شده‌اند. در 01-01 فقط چهار Objective همان مأموریت انتخاب شده‌اند؛ targetهای 01-02 و 01-03 که در `Landing.json` هم حضور دارند به اشتباه به graph مأموریت اول نسبت داده نشده‌اند.

تعداد anchorهای Objective به‌ترتیب ۴، ۵ و ۴ است. edgeها فقط topology پیشنهادی هستند؛ همه edgeها و کل graph با `runtimeEnabled=false` باقی می‌مانند، چون وجود اتصال هندسی/قابل پیمایش از JSON قابل اثبات نیست. Patrol bindingها نیز جدا از مسیر بازیکن نگهداری می‌شوند.

### دستور اعتبارسنجی

از ریشه مخزن:

```bash
python3 Tools/validate_route_graphs.py
python3 -m unittest discover -s Tools/tests -v
```

Validator از کتابخانه استاندارد Python استفاده می‌کند و Objective parity، coordinate parity، bounds، edge references، patrol parity و policy جلوگیری از double-scale را بررسی می‌کند. این دستورات هنوز در این محیط اجرا نشده‌اند؛ تا زمان اجرای موفق، فاز 1B از نظر آزمون خودکار سبز اعلام نمی‌شود.

## 11. معیارهای تکمیل فاز 1B

| Gate | وضعیت |
|---|---|
| ADR و coordinate ownership | ثبت و commit شد |
| JSON Schema نسخه ۱ | ثبت و commit شد |
| Fixtureهای 01-01 تا 01-03 | ثبت و با source JSON در سطح authoring تطبیق داده شد |
| Candidate edges بدون ادعای geometry | ثبت؛ runtime غیرفعال |
| Patrol bindings مستقل | ثبت |
| Validator و تست‌های منفی/مثبت | کد ثبت شد؛ اجرا pending |
| Unity Scene/NavMesh validation | pending |
| Unity EditMode/PlayMode | pending |
| Android build/device profiling | pending |

**گام بعدی قطعی — فاز 1C:** در Unity صحنه‌های Chapter01 و Mission0102 را بازبینی کن؛ برای 01-02 ابتدا یک route corridor واقعی از دو approach قابل پیمایش انتخاب کن، collider/NavMesh evidence و transform root را ثبت کن، سپس pure C# RouteGraph domain و adapter صحنه را بساز. تا آن زمان edgeهای fixture فعال نشوند و Save schema تغییر نکند.
