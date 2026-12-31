# DEAD-EARTH — غربال تخصصی دارایی‌های کاراکتر خارجی
**تاریخ بررسی:** 2026-12-31  
**مبنای Repository:** `mamarzas/DEAD-EARTH`، شاخه `main`، Commit `d299a6e760ac80e01b74ca818140bb921bf7688c`  
**هدف:** مرحله ۱ از خط تأمین کاراکتر — کشف، غربال، رتبه‌بندی و تعیین مسیر ارزیابی؛ نه تأیید Runtime.

---

## 1. تصمیم اجرایی

برای DEAD-EARTH خرید یا دریافت انبوه مدل‌های تصادفی راه‌حل نیست. مسئله اصلی، کمبود **خانواده‌های واقعی کاراکتر قابل‌استفاده در Runtime** است؛ نه تعداد Spawn، پروفایل یا طرح داستانی.

نتیجه این غربال:

1. **BLACKTIDE:** بهترین مسیر، استفاده از یک یا چند Humanoid پایه‌ی واقع‌گرایانه با اسکلت مشترک و ساخت ظاهرهای متمایز از طریق لباس، تجهیزات، سرپوش، متریال و Silhouette ماژولار است. نامزد Scout تولیدشده برای DEAD-EARTH باید پیش از خرید هر بسته‌ای بررسی شود. بهترین گزینه بازار برای ارزیابی ماژولار، Soldier-AAA-Pack.vol2 است؛ خرید آن هنوز توصیه/تأیید نشده و نیازمند مجوز صریح مالک پروژه است.
2. **INFECTED:** یک مسیر رایگان با تنوع زیاد (Polyy.AI، شانزده مدل CC0) و یک مسیر فنی رایگان برای Pilot (FREE Zombie Male AAB) وجود دارد. اولی برای Crowd/Background یا Prototype مناسب‌تر است و دومی با وجود پایه‌ی فنی بهتر، انیمیشن آماده ندارد و پنج Material آن باید به سقف چهار Material برسد. برای نماهای نزدیک، باید یک گزینه واقع‌گرایانه‌تر مانند Realistic Zombie Character یا Modular Zombie Male را با بسته واقعی و در Unity مقایسه کرد.
3. **SURVIVORS:** MakeHuman می‌تواند منبع بدن‌های پایه باشد؛ خروجی‌های گرافیکی آن CC0 گزارش شده‌اند، اما خود نرم‌افزار AGPL است. خروجی پیش‌فرض به‌تنهایی کاراکتر AAA نیست و به لباس، مو، جزئیات پوست، متریال، ریگ و QA اختصاصی نیاز دارد.
4. **دارایی‌های قرنطینه فعلی:** از ۲۹ بسته‌ی قبلی هیچ‌کدام صرفاً به‌خاطر Parse شدن یا Preview شدن مجاز به Promotion نیستند. مدل ArmyCharacter1 که در Repository پیدا شد، Static Mesh است و Rig/Animation ندارد؛ برای دشمن متحرک فعلی مناسب نیست.
5. **Workflow خودکار فعلی:** `.github/workflows/acquire-enemy-assets.yml` بیست GLB را از یک کتابخانه عمدتاً Stylized/Low-Poly انتخاب می‌کند. این انتخاب با Art Direction واقع‌گرایانه‌ی DEAD-EARTH برای BLACKTIDE هم‌خوان نیست و مقدار CC0 در آن باید در برابر Noticeهای upstream دوباره احراز شود. این Workflow در این مرحله اجرا نشده و نباید بدون بازطراحی انتخاب‌ها اجرا شود.

**هیچ‌یک از گزینه‌های این گزارش Approved، Imported، Prefab-built یا Runtime-approved اعلام نمی‌شود.** وضعیت هر مورد در JSON همراه گزارش ثبت شده است.

## 2. حقیقت فعلی Repository

وضعیت واقعی `main` در زمان بررسی:

| مورد | وضعیت مشاهده‌شده | معنی درست |
|---|---:|---|
| خانواده‌های دشمن Runtime | ۲: `Sentry` و `Warden` | تنها دو خانواده‌ی فعال فعلی؛ نه ۵۰ کاراکتر یکتا |
| حضورهای دشمن Chapter 01 | ۵۰ | ۵۰ حضور/Spawn authored، نه ۵۰ Mesh یا Prefab |
| Enemy Profileها | ۵۰ | ۵۰ پروفایل رفتاری/هویتی؛ نه ۵۰ مدل |
| Expansion Character Catalogue | ۳۴ | ۲۰ BLACKTIDE، ۷ SURVIVORS، ۷ INFECTED |
| وضعیت Manifest تولید شخصیت | ۱ `candidate_external_unreviewed` و ۳۳ `design_only` | هنوز هیچ‌یک به سطح Runtime-approved نرسیده |
| Candidate ثبت‌شده در Manifest | `bt-01-scout` / Tarin Vale | صفحه‌ی Creations3D ثبت شده؛ دانلود و Import انجام نشده و تأیید مالکیت/مجوز لازم است |
| Prefabهای دشمن موجود | `Sentry.prefab` و `Warden.prefab` | مسیر `Assets/Resources/Models/Imported/Characters` هنوز خانواده‌های جدیدی ندارد |
| مدل موجود در ExternalUnreviewed | `ArmyCharacter1/army_character_1.glb` | فایل واقعی GLB موجود است، اما Static و بدون Skin/Animation است |

این اعداد با هم جمع نمی‌شوند. پنجاه حضور دشمن، سی‌وچهار طراحی، یک Candidate و دو خانواده‌ی Runtime چهار نوع موجودیت مستقل‌اند.

### نکته مهم در تعریف «تنوع»

برای ۲۰ نقش BLACKTIDE لازم نیست ۲۰ اسکلت، ۲۰ سیستم انیمیشن و ۲۰ بدن مستقل بسازیم. بهتر است تعداد محدودی Base Humanoid با تنوع واقعی بدن/چهره داشته باشیم و ۲۰ **Variant قابل‌تشخیص** از آن‌ها بسازیم. تفاوت هر Variant باید در Silhouette، تجهیزات، لباس، سن/چهره، پوشش آب‌وهوایی و رفتار نقش آشکار باشد؛ تغییر رنگ ساده کافی نیست.

پیشنهاد می‌شود در فاز بعد، شمارش تولیدی این دو شاخص را جدا کند:
- **Base Rig / Mesh Family:** خانواده‌ی بدن و اسکلت پایه.
- **Approved Visual Variant / Prefab:** ظاهر مستقل تأییدشده با شناسه‌ی پایدار، تجهیزات و پروفایل نقش.

در این PR شناسه‌ها و Manifest فعلی تغییر نکرده‌اند؛ این فقط پیشنهاد روشن‌سازی معیار شمارش است.

## 3. قرارداد فنی لازم برای پذیرش در DEAD-EARTH

مبنای فنی از `ProductionManifestV1.json` است؛ نه بودجه‌های قدیمی‌تر یا تخمین بازاریاب:

| مشخصه | BLACKTIDE رزمی | SURVIVORS | INFECTED |
|---|---:|---:|---:|
| قد هدف | ۱٫۵۰–۲٫۰۸ m | ۱٫۴۸–۲٫۰۸ m | ۱٫۴۵–۲٫۲۰ m |
| حداکثر Bone | ۹۰ | ۹۰ | ۱۰۰ |
| حداکثر Skin Influence | ۴ | ۴ | ۴ |
| LOD0 سقف | ۴۰٬۰۰۰ tris | ۳۲٬۰۰۰ tris | ۴۵٬۰۰۰ tris |
| LOD1 سقف | ۱۸٬۰۰۰ tris | ۱۴٬۰۰۰ tris | ۱۹٬۰۰۰ tris |
| LOD2 سقف | ۷٬۰۰۰ tris | ۶٬۰۰۰ tris | ۷٬۵۰۰ tris |
| LOD3 سقف | ۲٬۰۰۰ tris | ۱٬۸۰۰ tris | ۲٬۲۰۰ tris |
| Material slot سقف | ۴ | ۴ | ۴ |
| Texture dimension runtime | حداکثر ۲۰۴۸ px | حداکثر ۲۰۴۸ px | حداکثر ۲۰۴۸ px |

Mapهای مورد انتظار PBR: Base Color، Tangent-Space Normal، Metallic/Roughness و Occlusion. حضور نام Texture در فایل GLB به معنی اتصال صحیح آن در Shader نیست؛ Channelها باید در Unity بازبینی شوند.

Clipهای الزامی:
- **BLACKTIDE:** Idle, Walk, Run, Look, Listen, Investigate, HitReact, Death, Aim, Fire, Reload, RadioCall, Crouch.
- **SURVIVORS:** Idle, Walk, Run, Look, Listen, Investigate, HitReact, Death, Talk, Interact, Flinch, Carry.
- **INFECTED:** Idle, Walk, Run, Investigate, Attack, HitReact, Death, Stagger.

### مسیر Runtime و Import

بازرسی کد فعلی نشان داد `FieldModels.Spawn` ابتدا Prefabهای Native را از مسیرهای `Resources/Models/Imported/Weapons`، `CombatItems` و `Characters` بارگذاری می‌کند؛ تنها در نبود آن‌ها به Reader قدیمی `.bytes` بازمی‌گردد. Reader قدیمی، فرمت محدود Meshهای غیر-Skinned را می‌خواند و جایگزین Importer استاندارد Rig/Bind Pose/Weights نیست.

بنابراین:
- مدل Skinned/Humanoid باید با glTFast 6.21.0 در Unity Editor وارد و به Native Prefab تبدیل شود.
- مسیر Runtime کاراکتر جدید باید از `Resources/Models/Imported/Characters/<Name>.prefab` resolve شود.
- استفاده از `.bytes` برای دور زدن Skinning یا ساخت Parser موازی ممنوع است.
- `Animator`، `ActorAnatomyRig`، مسیر `FieldActor`، WeaponMount، EnemyCombatBrain، Collider/Hit Zones و NavMesh باید با Prefab واقعی ارزیابی شوند.
- Ajax و ظاهر تأییدشده‌ی او دست‌نخورده می‌ماند.
- هیچ مدل Third-party نباید در زمان اجرای بازی از اینترنت دریافت شود.

### بودجه حافظه Texture

برای یک Texture چهارکاناله‌ی RGBA32 با ابعاد ۲۰۴۸×۲۰۴۸:
`2048 × 2048 × 4 bytes × 4/3 ≈ 21.33 MiB`
با فرض Mipmap کامل. چهار Map با همین فرمت/ابعاد حدود ۸۵٫۳ MiB به ازای هر کاراکتر می‌شود، پیش از Compression و بدون درنظرگرفتن Mesh/Animation/Overhead. این فقط تخمین بدترین حالت خام است، نه حافظه‌ی اندازه‌گیری‌شده‌ی بازی. Runtime باید با ASTC/فرمت مناسب دستگاه، Texture Atlas/Sharing و پروفایل واقعی حافظه ارزیابی شود.

## 4. رتبه‌بندی نامزدها

### A. BLACKTIDE — اولویت بررسی

| اولویت | نامزد | شواهد اصلی | ارزیابی برای DEAD-EARTH | مانع اصلی |
|---|---|---|---|---|
| P0 | BLACKTIDE Scout تولیدشده برای پروژه | فایل Rigged GLB با حجم ثبت‌شده‌ی ۴٫۸۷ MB؛ درخواست تولید ۱۰٬۰۰۰ Face، Human Rig و PBR/4K | بهترین انطباق روایی/هنری بالقوه؛ باید اولین فایل واقعی برای بررسی باشد | خروجی واقعی Rig/Weights/UV/Texture/Scale و حقوق خروجی هنوز تأیید نشده |
| P0 | Soldier-AAA-Pack.vol2 | ۱۴ Prefab، بیش از ۱۵۰ قطعه‌ی Modular Gear، ۱۸ Camo، سه Head، Humanoid/Mecanim، PBR و Atlas | بهترین گزینه‌ی بازار برای ساخت Variantهای متعدد BLACKTIDE با اسکلت مشترک | پولی، حدود ۴٫۳ GB و نسخه‌های سازگاری فهرست‌شده شامل Unity 6000.7.1f1 نیست؛ Import آزمایشی لازم |
| P1 | Male Tactical Operator | حدود ۳۷٬۰۳۸ Polygon، ۱۹ Material، ۳۴ Texture در رده ۲K/4K، ۲۱ Prefab؛ Humanoid | Base تکی قابل‌مقایسه برای هزینه‌ی پایین‌تر | ۱۹ Material بسیار بالاتر از سقف ۴؛ بدون Animation و LOD طبق Listing |
| P2 | US Soldier 04 | چهار Prefab، پنج Camouflage، Humanoid، ARKit Blendshape، ۶۰٬۹۴۳ تا ۷۹٬۰۲۰ Polygon و ۵۸ Material | جزئیات ظاهری/چهره بالقوه مفید | هندسه و Material زیاد برای موبایل؛ هزینه‌ی ادغام و کاهش بالا |

**توصیه:** قبل از خرید، Candidate تولیدشده‌ی Scout را دریافت و ساختاری بررسی کنیم. اگر واقعاً Rigged و از نظر کیفیت مناسب نبود، Soldier-AAA-Pack.vol2 را به‌عنوان گزینه‌ی اصلی برای یک Import آزمایشی در Unity مقایسه کنیم. هیچ خریدی در این مرحله انجام نشده است.

### B. INFECTED — اولویت بررسی

| اولویت | نامزد | شواهد اصلی | استفاده‌ی مناسب | مانع اصلی |
|---|---|---|---|---|
| P0 | FREE Zombie Male AAB | رایگان؛ حدود ۱۳k Vertex / ۲۱٬۱۴۵ Triangle، پنج PBR Material، ۲۴ Texture با رده‌ی ۲K، Humanoid و Blendshape؛ URP سازگار اعلام شده | Pilot فنی برای Import و ساخت یک Infected نزدیک دوربین | Animation آماده ندارد؛ پنج Material باید به چهار یا کمتر برسد؛ چهار LOD لازم است |
| P0 | Polyy.AI — 3D Zombies Pack | ۱۶ مدل، ۷٫۳k–۱۹٫۸k tris، Rig با ۵۲ Bone، پنج Clip (Idle/Shamble/Drag/Reach/Attack)، Material و Textureهای PBR ۱۰۲۴، مجوز CC0 | تنوع تعداد بالا برای Prototype، Crowd یا فاصله‌ی میانی/دور | صفحه آن را Low-Poly و AI-assisted معرفی می‌کند؛ تنها پنج Clip، کیفیت بصری باید با Art Direction نزدیک بررسی شود |
| P1 | Realistic Zombie Character | Listing به Rigged Humanoid، سازگاری URP/Unity 6000.0 و مجموعه‌ی انیمیشن اشاره می‌کند؛ قیمت فهرست‌شده ۹٫۹۹ دلار | نامزد کم‌هزینه برای مقایسه‌ی کیفیت و انیمیشن | اطلاعات کافی درباره‌ی Triangle/Material/LOD و Clip map هنوز از باینری واقعی تأیید نشده |
| P1 | Modular Zombie Male | پنج Head در هشت Skin، هشت Body Skin، لباس‌های قابل‌تغییر، Humanoid؛ حدود ۲۵k tris در حالت پوشیده، دو Mesh و ۱۲ Prefab | بیشترین ظرفیت تنوع ظاهری برای یک خانواده‌ی Infected | حدود ۱٫۱ GB و ۱۸۰ Texture؛ بدون Animation/LOD طبق Listing و حدود ۱۲۰ دلار |
| HOLD | Zombie Firefighter | ۹ Mesh، ۷ Material، ۱۷ Texture set با رزولوشن ۴K، Humanoid؛ حدود ۵۱٬۰۷۷ Face در Listing | Silhouette تخصصی امدادگر/آتش‌نشان برای Infected خاص | URP در Listing سازگار اعلام نشده؛ Animation/LOD ندارد؛ حجم و Textureهای 4K برای موبایل پرریسک |

**توصیه:** FREE Zombie Male AAB و Polyy را در یک Pilot فنی/هنری مقایسه کنیم؛ هیچ‌کدام را از روی Listing وارد Runtime نکنیم. برای نزدیک‌نما، Modular Zombie Male و Realistic Zombie Character باید با فایل اصلی و نورپردازی Red Bay مقایسه شوند.

### C. SURVIVORS — منبع پایه

| نامزد | وضعیت حقوقی/فنی گزارش‌شده | استفاده‌ی پیشنهادی | محدودیت |
|---|---|---|---|
| MakeHuman | کد نرم‌افزار AGPL؛ خروجی‌های گرافیکی/مدل طبق مجوز پروژه CC0 گزارش شده‌اند | ساخت Body Baseهای متنوع؛ لباس و تجهیزات DEAD-EARTH به‌صورت اختصاصی | خروجی پیش‌فرض محصول نهایی AAA نیست؛ Hair/Clothing/Face/PBR/Rig/LOD باید تکمیل شود؛ مجوز هر Add-on جدا بررسی شود |
| Quaternius Universal Base Characters | شش Base Character، حدود ۱۳k tris میانگین، ۲۰ Hair Style، Humanoid؛ CC0 | Greybox، Background NPC یا تست انیمیشن | سبک Stylized دارد و با کاراکتر واقع‌گرای نزدیک‌نما هم‌سطح نیست |

## 5. دارایی‌های موجود در Repository و قرنطینه

### ArmyCharacter1 — تحلیل ساختاری واقعی GLB

فایل `Assets/ArtSource/Characters/ExternalUnreviewed/ArmyCharacter1/army_character_1.glb` از Repository خوانده و JSON Chunk داخلی GLB 2.0 آن Parse شد:

- اندازه فایل: ۲٬۴۳۵٬۶۹۲ بایت.
- ۹ Node، هفت Mesh/Primitive و حدود ۹٬۷۶۱ Triangle.
- هفت Material و هفت Image payload.
- هیچ Skin، Skeleton یا Animation وجود ندارد.
- Materialها Base Color دارند، اما Normal/Metallic-Roughness/Occlusion در Material تعریف نشده‌اند.
- Metadata فایل: عنوان Army Character 1، سازنده‌ی درج‌شده Muhamad Mirza Arrafi، منبع Sketchfab و برچسب CC-BY-4.0.

**تصمیم:** برای Enemy متحرک قابل‌قبول نیست؛ Rigging، Skin Weight، Animation، PBR و کاهش Material لازم دارد. CC-BY نیازمند ثبت Attribution دقیق است. به همین دلیل فعلاً در `ExternalUnreviewed` باقی می‌ماند و وارد Manifest تولید یا Runtime نمی‌شود.

### سایر موارد Forensic

| مورد | داده‌ی ثبت‌شده | تصمیم |
|---|---|---|
| `combine_hazmat.glb` | ۶۴٬۹۶۱ tris، یک Skin با ۱۱۷ Joint، ۱۷ Material، صفر Animation | از سقف ۱۰۰ Bone پروفایل INFECTED بالاتر است؛ حقوق/منشأ و Clipها هم حل نشده‌اند؛ HOLD |
| `soldier_character.glb` | ۲۲٬۷۹۳ tris، بدون Skin و Animation، پنج Material | Static Mesh؛ Humanoid/Weights/Animation از صفر نیاز دارد؛ HOLD |
| `blacktail.zip` | ۲۴٬۵۰۳ tris، Skin با هشت Joint و صفر Animation | Skeleton انسانی معتبر نیست؛ HOLD |
| ۲۹ بسته‌ی AssetStaging | انتقال و Hash audit انجام شده، اما مجوز/حقوق/Unity Import/Runtime پذیرش عمومی نشده | Quarantine؛ هیچ فایل خامی به `Assets/` کپی نشود |

## 6. GitHub: چرا هر Repo منبع مدل AAA نیست؟

جست‌وجوی Repositoryهای عمومی با عبارات Rigged/Animated/CC0/Realistic عمدتاً به ابزار، Catalog، پروژه‌ی نمونه و Assetهای Stylized رسید؛ نه مجموعه‌های گسترده‌ی کاراکتر فوتورئال با مجوز روشن و Rig/Animation کامل. GitHub برای **کد Import، Validator، Blender Pipeline، Retargeting و ابزارهای توزیع** عالی است؛ اما فایل‌های هنری با رزولوشن بالا غالباً در Asset Store، Sketchfab، itch.io یا وب‌سایت سازنده منتشر می‌شوند.

نمونه‌ی موجود `Touhid-HZ/shooter-asset-library` در Workflow فعلی شامل شخصیت‌ها و موجودات Quaternius/Toon Shooter است. این منبع برای Prototype/Graybox مفید است، ولی با هدف نهایی BLACKTIDE واقع‌گرایانه یکی نیست. همچنین نوشتن `CC0-1.0` در Manifest داخلی جای بررسی License/Attribution upstream را نمی‌گیرد.

## 7. روش امتیازدهی و دروازه‌های توقف

برای دور بعد هر نامزد پس از عبور از دروازه‌ی حقوقی، با وزن‌های زیر بررسی می‌شود:

| معیار | وزن |
|---|---:|
| تطبیق Visual Direction و کیفیت نزدیک‌نما | ۲۰٪ |
| Rig، Skinning، Bind Pose و Animation Coverage | ۲۰٪ |
| هندسه، UV، PBR و کیفیت متریال | ۱۵٪ |
| سازگاری Unity/Importer و اتصال به Runtime | ۱۵٪ |
| هزینه‌ی موبایل: LOD، Texture Memory، Material و Draw Call | ۲۰٪ |
| ارزش تنوع: تعداد Variantهای واقعی به ازای زمان/هزینه | ۱۰٪ |

**License/Provenance یک Hard Gate جداگانه است و با امتیاز خوب قابل جبران نیست.** اگر سازنده، URL دقیق، نسخه‌ی مجوز، حق استفاده تجاری، Attribution و حق ساخت/توزیع Derivative قابل اثبات نباشد، مدل Hold می‌شود.

### چک‌لیست پذیرش مرحله‌ی بعد

1. دریافت فایل اصلی از منبع معتبر، ثبت تاریخ، Byte Size و SHA-256.
2. خواندن کامل License و Attribution؛ بررسی مالکیت بارگذار و حقوق مدل پایه.
3. GLB Validator و Parse هندسه/Accessor/UV/Normal/Tangent/Material/Skin/Animation.
4. بازبینی Blender در Neutral Pose و چند Pose شدید: شانه، آرنج، مچ، لگن، زانو، گردن و فک.
5. سنجش ارتفاع متری، Forward Axis، Root، Pivot، Bind Pose و Skin Weights.
6. Import واقعی در Unity 6000.7.1f1 با glTFast 6.21.0؛ بررسی Avatar واقعی و بدون جعل Humanoid.
7. ساخت چهار LOD واقعی، ادغام Material به سقف چهار و کاهش Texture Runtime به حداکثر 2K طبق پروفایل.
8. نگاشت Clipها به نیاز Combat/Movement/Reaction و رفع Root Motion/Foot Sliding.
9. ساخت Prefab از Hierarchy واردشده، WeaponMount، Collider/Hit Zones، Animator و اتصال به FieldActor/EnemyCombatBrain.
10. اجرای EditMode/PlayMode در Encounter واقعی Chapter 01، سپس Android IL2CPP و اندازه‌گیری CPU/GPU/Memory/Thermal.

## 8. تصمیم‌های مرحله‌ی ۱

**اولویت‌های پیشنهادی برای مرحله‌ی ۲:**
- **BLACKTIDE Pilot:** بررسی Rigged Scout تولیدشده برای DEAD-EARTH؛ در صورت شکست، ارزیابی یک نمونه از Soldier-AAA-Pack.vol2 فقط پس از اجازه‌ی خرید/دسترسی به Package.
- **INFECTED Pilot:** دریافت FREE Zombie Male AAB و Polyy؛ مقایسه‌ی کیفیت/ریگ/انیمیشن/Material/LOD. برای Close-up، یک نمونه‌ی Realistic Zombie Character یا Modular Zombie Male را هم بررسی کنیم.
- **SURVIVORS Pilot:** فقط یک Base Character از MakeHuman با لباس و متریال اختصاصی؛ Quaternius صرفاً به‌عنوان مرجع Prototype.
- **Workflow:** `acquire-enemy-assets.yml` تا زمان اصلاح فهرست و License Gate اجرا نشود.
- **Repository:** هیچ Binary، Meta GUID، Prefab، Manifest Runtime یا فایل Ajax در این PR تغییر نکرده است.

### محدودیت‌های اجرایی ثبت‌شده

- موجودی فعلی Creations3D: صفر Credit.
- موجودی فعلی Meshy: صفر Credit؛ حساب Free و Download quota صفر.
- بنابراین در این مرحله هیچ مدل تازه‌ای از این دو سرویس Generate نشده است.
- این بررسی از طریق GitHub Connector و تحلیل ساختاری فایل GLB موجود انجام شد. Unity Editor، Blender UI، PlayMode، Android Build و Device Profiling در این نشست در دسترس نبودند و اجرا نشده‌اند.
- گزارش، کشف و غربال مرحله‌ی اول است؛ **ماموریت تولید/ادغام دشمن تمام نشده است**.

---

## منابع بیرونی اصلی

- [Soldier-AAA-Pack.vol2 — Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/soldier-aaa-pack-vol2-326560)
- [Male Tactical Operator — Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/humanoids/male-tactical-operator-264248)
- [US Soldier 04 — Unity Asset Store](https://assetstore-fallback.unity.com/packages/3d/characters/humanoids/humans/us-soldier-04-345718)
- [FREE Zombie Male AAB — Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/humanoids/free-zombie-male-aab-336744)
- [Modular Zombie Male — Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/humanoids/modular-zombie-male-271100)
- [Realistic Zombie Character — Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/creatures/realistic-zombie-character-329585)
- [Zombie Firefighter — Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/humanoids/zombie-firefighter-438164)
- [Polyy.AI — 3D Zombies Pack](https://polyyai.itch.io/3d-zombies-pack)
- [MakeHuman](https://www.makehumancommunity.org/)
- [MakeHuman CC0 Asset Repository](https://github.com/Makehuman-2/MH2_Asset_Repository_CCO)
- [Quaternius — Universal Base Characters](https://quaternius.com/packs/universalbasecharacters.html)
- [Existing DEAD-EARTH Scout candidate source record](ASSET_BATCH_001_BLACKTIDE_SCOUT.md)
- [Existing 34-archetype production manifest](../../Assets/Resources/CharacterArchetypes/ProductionManifestV1.json)
- [Enemy Character Asset Pipeline V1](../../docs/production/ENEMY_CHARACTER_ASSET_PIPELINE_V1_FA.md)
- [Asset Promotion Seven-Gate Report](../Reports/ASSET_PROMOTION_GATE_REPORT_2026-12-29.md)
