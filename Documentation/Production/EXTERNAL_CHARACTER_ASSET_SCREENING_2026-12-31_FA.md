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
| P0 | Zombie Survival Pack | ۱۹ Zombie Prefab، یک Skeleton مشترک Humanoid، ۱۲۱ کلیپ پکیج، سه LOD؛ Zombie LOD0 حدود ۷–۱۰k tris؛ ۹۶۲٫۸ MB | بهترین Pilot فنی اولیه برای بررسی چند نوع Infected روی Rig مشترک | LOD3 لازم است؛ per-prefab Material/Texture و Art Direction باید بررسی شوند؛ پکیج سیستم‌های بازی مستقل دارد |
| P0 | Complete Zombie Kit | ۱۰۸ Human + ۲۵ Animal، چهار LOD، Humanoid، URP و Unity 6000.7.0f1؛ ۳٫۲ GB | گزینه‌ی برتر برای تنوع زیاد و Crowd/Encounter بزرگ | Triangle، Bone و Material هر مدل هنوز اندازه‌گیری نشده؛ Shader و Ragdoll API فروشنده باید ایزوله شود |
| P0 | Crumbling Zombie 2 | سه Skinned character؛ Pale حدود ۴۰k، Rotten حدود ۳۷k و Soldier حدود ۷۳k tris؛ هفت Clip در هر کاراکتر | مقایسه‌ی نزدیک‌نمای چهره/بدن و Vertical Slice محدود | Soldier از سقف ۴۵k عبور می‌کند؛ ۸–۱۰ Material، Skin map 4K و LODهای واقعی نیازمند اصلاح‌اند |
| P1 | Akuyzer Horror Monsters & Zombies | ۵ زامبی انسانی Mixamo-compatible با ۶۵ Bone و حدود ۱۴k tris؛ GLB/FBX/PBR | مسیر کم‌هزینه برای Rig/Retarget و پنج سیلوئت انسانی | Animation آماده ندارد؛ raw files قابل‌فروش/توزیع مجدد نیستند؛ LOD و Material هنوز بررسی نشده |
| P1 | Polyy.AI — 3D Zombies Pack | ۱۶ مدل، ۷٫۳k–۱۹٫۸k tris، ۵۲ Bone، پنج Clip، یک PBR Material، ۱۰۲۴ px؛ CC0 اعلام‌شده | Crowd، دشمن دوربرد و Regression fixture | سبک Low-Poly/AI-assisted؛ پنج Clip کافی نیست و برخی اندازه‌ها زیر حداقل قد پروفایل‌اند |
| P1 | FREE Zombie Male AAB | حدود ۱۳k Vertex / ۲۱٬۱۴۵ Triangle، پنج Material، ۲۴ Texture 2K، Humanoid و Blendshape؛ URP ذکر شده | Pilot جایگزین برای چهره/Blendshape در صورت نبود دسترسی به بسته‌های دیگر | بدون Animation؛ پنج Material و نبود LODها نیازمند اصلاح است |
| P1 | Realistic Zombie Character | ۷۷٬۲۳۴ tris، سه Map 4K و ۳۰+ Animation در Listing؛ URP اعلام‌شده | مرجع مقایسه‌ی ظاهر نزدیک‌نما/Clip library | بیش از سقف ۴۵k و Texture 2K؛ LOD و Clip map واقعی نامعلوم |
| P1 | Modular Zombie Male | پنج Head در هشت Skin، هشت Body Skin، حدود ۲۵k tris، دو Mesh و ۱۲ Prefab | تنوع ظاهری ماژولار برای یک خانواده‌ی Infected | حدود ۱٫۱ GB و ۱۸۰ Texture؛ Animation/LOD طبق Listing ندارد؛ قیمت بالا |
| HOLD | Zombie Firefighter | ۹ Mesh، ۷ Material، ۱۷ Texture set با 4K، Humanoid؛ حدود ۵۱٬۰۷۷ Face | Silhouette تخصصی امدادگر/آتش‌نشان | URP/Animation/LOD ندارد؛ هزینه‌ی موبایل بالا |

**توصیه:** برای یک Pilot واقعاً قابل‌سنجش، Zombie Survival Pack را به‌عنوان پایه‌ی فنی اول بررسی کنیم؛ Complete Zombie Kit را برای تنوع حجیم با هزینه‌ی حافظه/شیدر بالاتر نگه داریم؛ Crumbling Zombie 2 را برای نزدیک‌نمای دو مدل Pale/Rotten مقایسه کنیم. هیچ‌کدام بدون دریافت مجاز پکیج و Unity Import در Runtime پذیرفته نمی‌شوند.

### C. SURVIVORS — منبع پایه

| نامزد | وضعیت حقوقی/فنی گزارش‌شده | استفاده‌ی پیشنهادی | محدودیت |
|---|---|---|---|
| Mint Realistic Man / Realistic Male Base Meshes | ۴۸ مدل مردانه در کل؛ ۱۱ مدل در زیرمجموعه‌ی Realistic Male Base Mesh؛ CC0. نمونه‌ی Realistic Man: 19,622 tris، 1 Mesh، 1 Material، 3 Texture و قد 1.90m | DCC/Base Mesh canary برای Survivor و تنوع بدن/صورت | GLB اصلی Static است؛ نسخه‌ی 17-Bone/16-Motion فایل جداگانه است و Avatar mapping آن بررسی نشده؛ لباس/مو/تجهیزات تولیدی ندارد |
| MakeHuman | کد نرم‌افزار AGPL؛ خروجی گرافیکی/مدل با assetهای صرفاً داخلی طبق سیاست پروژه CC0 گزارش شده است | ساخت Body Base و تنوع اندام/صورت | خروجی پیش‌فرض محصول AAA نیست؛ Hair/Clothing/Face/PBR/Rig/LOD باید تکمیل شود؛ Add-on license جداگانه بررسی شود |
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

## 8. تصمیم‌های مرحله‌ی ۱ و ترتیب اجرای مرحله‌ی ۲

**ترتیب اجرایی پیشنهادی، بر اساس شواهد جدیدتر:**
1. **BLACKTIDE / Tarin:** ابتدا باینری مدل آماده‌ی Creations3D را از Creative Claw storage به Workspace مهندسی منتقل کنیم؛ سپس SHA-256، GLB parser، Mesh/UV/PBR/Axis/BBox و Humanoid/Skin audit. تا زمان تأیید چهره‌ی Canonical Tarin، آن را generic Scout نگه داریم. Hyper3D Scout را به‌عنوان نامزد دوم برای مقایسه‌ی چهره/لباس/تراکم بررسی کنیم.
2. **INFECTED / technical pilot:** اگر پکیج مجاز تهیه شد، اول Zombie Survival Pack را بررسی کنیم؛ به‌خاطر اسکلت Humanoid مشترک، هندسه‌ی LOD0 حدود 7k–10k، 121 کلیپ در سطح پکیج و حجم حدود 963 MB. برای قرارداد پروژه باید LOD3 ساخته شود و 240 Material/1,029 Texture کلی پکیج به هزینه‌ی per-prefab تقلیل داده و اندازه‌گیری شود.
3. **INFECTED / broad variant pilot:** Complete Zombie Kit را به‌عنوان مسیر مقیاس‌پذیر 108 Human + 25 Animal و چهار LOD بررسی کنیم؛ اما تا مشاهده‌ی نمونه و اندازه‌گیری Triangle/Material/Memory خرید نکنیم.
4. **INFECTED / close-up quality control:** Crumbling Zombie 2 را برای دو مدل Pale/Rotten در یک شاخه‌ی آزمایشی مقایسه کنیم؛ Soldier با 73,079 Triangle خارج از سقف LOD0 است. Material/4K skin/LODها نیازمند اصلاح‌اند.
5. **INFECTED / free rig fallback:** Akuyzer پنج Rig انسانی Mixamo-compatible دارد اما Clip آماده ندارد؛ Zombie Animation Pack Vol. 01 مکمل بالقوه است، ولی پولی است و انتقال Root Motion باید کنترل شود. Polyy CC0 گزینه‌ی Crowd/دوربرد/Prototype است؛ مجوز و شرط عدم فروش خام باید رعایت شود.
6. **SURVIVORS:** Mint Realistic Man را به‌عنوان Base/DCC canary نگه داریم، نه کاراکتر Runtime. نسخه‌ی Static فقط Mesh/Material/Texture دارد؛ نسخه‌ی 17-Bone Animated جداست و Avatar mapping آن بررسی نشده است.

- **Workflow:** `acquire-enemy-assets.yml` فعلی تا بازطراحی allowlist، visual-art filter و provenance gate اجرا نشود.
- **Runtime:** هیچ نامزد جدیدی تا پایان Rig/Animation/LOD/Prefab/PlayMode/Android gates در `ProductionManifestV1` به `runtime_approved` تغییر نکند.

### وضعیت واقعی منابع/ابزارها و محدودیت اجرایی

- Creations3D: موجودی 0 Credit؛ Tarin با وضعیت `ready` و Export metadata معتبر در اختیار حساب قرار دارد. خروجی به Creative Claw storage کپی شده، اما هنوز به Workspace محلی/Repository منتقل نشده است.
- Meshy: پلن Free، موجودی 0 Credit و Download quota صفر؛ درخواست Download رد شد. دو Task مشابه را یک خانواده تلقی می‌کنیم، نه دو کاراکتر.
- Mint CC0 Realistic Man: فایل Static GLB عمومی به Creative Claw storage کپی شده است؛ فایل هنوز محلی/Repository نشده و SHA-256/ساختار GLB بررسی نشده است.
- هیچ بسته‌ی Asset Store پولی خریداری نشده است؛ تصمیم مالی به تأیید جداگانه نیاز دارد.
- GitHub CI روی ancestor commit مشخص در این گزارش موفق بوده؛ Unity Editor، Blender UI، PlayMode، Android IL2CPP و Device Profiling اجرا نشده‌اند.
- این خروجی یک **Stage-1 screening + source-preservation handoff** است؛ نه تولید، Import، Prefab integration یا Runtime acceptance.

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



---

# الحاقیه‌ی اجرایی — غربال عمیق‌تر منابع و نامزدهای واقعی
**به‌روزرسانی:** 2026-12-31  
**وضعیت رجیستری:** 27 رکورد نامزد؛ هیچ‌کدام هنوز `runtime_approved` نیستند.

## 9. یافته‌های جدید با ارزش بالاتر

### 9.1 INFECTED — اولویت اول: Complete Zombie Kit

صفحه‌ی ناشر 133 پیکربندی/کاراکتر زامبی را معرفی می‌کند: 108 انسانی و 25 حیوانی؛ این عدد را نباید 133 بدن انسانی مستقل یا 133 خانواده‌ی اسکلت تلقی کرد. پکیج 4 سطح LOD برای هر کاراکتر، Humanoid، بیش از 50 پارامتر ظاهر و 9 Preset دارد. نسخه‌ی فهرست‌شده Unity 6000.7.0f1 و URP است؛ برای پروژه‌ی ما که 6000.7.1f1 و URP 17.7.0 دارد نزدیک‌ترین تطبیق نسخه‌ای در گزینه‌های فعلی است. حجم بسته 3.2 GB و قیمت ثبت‌شده 19.99 دلار است.

**تصمیم:** بهترین گزینه برای ارزیابی مقیاس‌پذیر تنوع INFECTED؛ نه تأیید خرید یا Import. قبل از هر ارتقا باید یک نمونه‌ی انسانی نزدیک‌نما و یک نمونه‌ی دوربرد، همه‌ی چهار LOD واقعی، Bone/Weights، Material slots، حافظه‌ی Texture، Shaderهای اختصاصی و رفتار Prefab بررسی شوند. API و سامانه‌های Zombie AI/Active Ragdoll خود پکیج نباید جایگزین `FieldActor`، `EnemyCombatBrain`، Health/Save ownership یا perception سیستم فعلی شوند. فقط لایه‌ی Mesh/Material/Animation/Presentation قابل‌اقتباس است، مگر یکپارچه‌سازی جداگانه با مالکیت واضح اثبات شود.

### 9.2 INFECTED — بهترین Vertical Slice فنی: Crumbling Zombie 2

این بسته سه کاراکتر Skinned دارد:
- Pale: 40,020 Triangle
- Rotten: 37,070 Triangle
- Soldier: 73,079 Triangle

دو مورد اول در سقف LOD0 پروفایل INFECTED یعنی 45,000 Triangle قرار می‌گیرند. Soldier از سقف 28,079 Triangle بیشتر است؛ نسبت به سقف پروژه:
`(73,079 - 45,000) / 45,000 = 62.4%`
بنابراین Soldier تا زمان Retopology/LOD و حفظ Silhouette قابل‌قبول نیست.

هر کاراکتر 7 انیمیشن درون‌مکانی 30fps دارد: Idle، Walk، Run، Attack، Crawl، Hit و Death. Rig از نام‌گذاری استخوان‌های Humanoid یونیتی به‌همراه Jaw استفاده می‌کند و در Import به‌صورت Generic گزارش شده است؛ بنابراین صرف نام استخوان‌ها را نباید معادل Avatar معتبر Humanoid دانست. بسته 8 تا 10 Material در هر کاراکتر دارد (29 URP/Lit Material در کل بسته)، درحالی‌که سقف پروژه 4 Material است. Skin maps تا 4K و لباس/کفش تا 2K هستند؛ 77 PNG در کل گزارش شده‌اند.

**تصمیم:** بهترین گزینه برای یک Vertical Slice سه‌کاراکتری با تمرکز روی دو مدل Pale و Rotten. باید Material Atlas/merge، چهار LOD واقعی، مشتق 2K با حفظ جزئیات پوست و بازنگری مستقل روی دفرمیشن شانه/آرنج/لگن/زانو انجام شود. سیستم dismemberment/health/AI اختصاصی فروشنده نباید به‌صورت موازی وارد Runtime شود؛ آسیب و hit authority در DEAD-EARTH باقی می‌ماند.

### 9.3 INFECTED — گزینه‌ی رایگان/کم‌هزینه برای Rig و Retarget: Akuyzer

بسته‌ی 13 مدلی شامل 10 مدل Rigged است. ناشر مشخص کرده پنج زامبی انسانی از Skeleton نام‌گذاری‌شده‌ی Mixamo با 65 Bone استفاده می‌کنند و حدود 14k Triangle برای هر مدل دارند. بقیه‌ی موجودات از Rigهای متمایز استفاده می‌کنند؛ یکی از موجودات فانتزی بسیار سنگین و حدود 1.9 میلیون Triangle است و باید کاملاً از موبایل کنار گذاشته شود. بسته GLB/FBX و PBR دارد اما Animation Clip آماده ندارد. ناشر استفاده‌ی تجاری را مجاز می‌داند، ولی فروش/توزیع مجدد فایل خام را ممنوع کرده است.

**تصمیم:** اولین گزینه‌ی رایگان برای آزمایش پنج زامبی Mixamo-compatible، در صورتی که مجوز/Notice دقیق بایگانی و فایل اصلی واقعاً دریافت شود. هنوز باید همه‌ی Clips موردنیاز INFECTED، چهار LOD، Material cap، Scale، UV/PBR و Unity Avatar بررسی شوند.

### 9.4 INFECTED — تنوع گسترده با ریسک هنری: Kit Harbor / Derrickfall

بسته 35 کاراکتر Rigged را معرفی می‌کند: 30 خدمه‌ی آلوده، چهار Keeper و یک Diver. ناشر حدود 30k Triangle برای هر شخصیت و Textureهای 2048 را اعلام کرده و می‌گوید هر کاراکتر Skeleton مخصوص خودش را دارد. Clipهای Idle/Run/Attack/Hit/Death برای دشمنان معرفی شده‌اند. Full Rights License امکان استفاده تجاری، تغییر و حتی بازتوزیع را پس از دریافت بسته مجاز می‌داند؛ عدم استفاده برای آموزش مدل‌های ML و مجوز جداگانه‌ی اجزای Third-party همچنان باید رعایت شود.

**مانع اصلی، فنی صرف نیست:** هویت هنری بسته حول Horror روی سکوی نفتی، Barnacle، Rust و Glowing Sap شکل گرفته است. این زبان تصویری ممکن است با آلودگی زیستی زمینی و واقع‌گرایانه‌ی DEAD-EARTH تعارض داشته باشد. 35 Skeleton جدا نیز هزینه‌ی Retarget/Avatar validation را بالا می‌برد.

**تصمیم:** فقط 2–3 نمونه‌ی غیرماورایی/قابل‌تطبیق را در مرحله‌ی DCC ارزیابی کنیم؛ هیچ Glowing Sap یا موجودیت جدیدی بدون تأیید Canon وارد بازی نشود.

### 9.5 SURVIVORS — منبع CC0 برای تنوع بدن و صورت: Mint

Mint تعداد 48 مدل مردانه‌ی GLB را در کل مجموعه اعلام می‌کند؛ اما همه‌ی 48 مورد به معنی 48 مدل واقع‌گرایانه‌ی base-body نیستند. در مجموعه‌ی تخصصی Realistic Male Base Mesh تعداد 11 مدل با 18,626 تا 19,940 Triangle وجود دارد؛ کل مجموعه‌ی Male Base Mesh چهارده مدل دارد. مدل نمونه‌ی Realistic Man دقیقاً 19,622 Triangle، یک Mesh، یک Material، سه Texture، ابعاد 0.706 × 1.90 × 0.351 متر و فایل 1.17 MB دارد. GLB اصلی Static است و Skeleton/Animation ندارد. صفحه، مدل و Textureهای آن را CC0 1.0 می‌داند و صریحاً استفاده‌ی تجاری/ویرایش/توزیع را مجاز می‌کند.

یک مشتق Animated مجزا برای یک مدل در هر بازدیدکننده رایگان است: GLB جداگانه با 17 Bone و 16 Motion. این فایل را نباید با GLB Static یکی فرض کرد. کتابخانه‌ی بزرگ‌تر 317 کاراکتر با 171 Motion به‌صورت جداگانه با قیمت فهرست‌شده‌ی 19 دلار ارائه شده است؛ این محتوا جزو 48 مدل رایگان نیست. مشخصات 17 Bone و 16 Motion به‌خودی‌خود اثبات‌کننده‌ی Humanoid Avatar معتبر یا پوشش کامل بدن نیست.

برای جلوگیری از گم‌شدن منبع، GLB اصلی Realistic Man به فضای رسانه‌ای Creative Claw کاربر کپی شد:
- Asset ID: `f611ce03-f816-477a-9be2-92ec08fc71cb`
- Name: `DEAD-EARTH_Survivor_CC0_Mint_RealisticMan_Source`
- Permanent URL: `https://cdn.creativeclaw.co/u/8beccc2a/3d-models/784d489c-895b-497f-b457-5c64197aad52.glb`

این کپی هنوز در Workspace محلی/Repository materialize نشده و SHA-256 یا ساختار باینری آن در این نشست بررسی نشده است.

**تصمیم:** برای SURVIVORS، این یک منبع مناسب برای تنوع بدن/صورت یا DCC canary است، نه کاراکتر نهایی. لباس، مو، تجهیزات، rig، skinning و LOD اختصاصی DEAD-EARTH لازم است. برای BLACKTIDE فقط می‌تواند Body Base باشد، نه یونیفرم تاکتیکی آماده. مدل Static نباید به‌عنوان دشمن متحرک یا Prefab Runtime شمارش شود. مشتق 17-Bone فقط پس از بررسی دقیق Bone mapping و وزن‌ها قابل استفاده به‌عنوان canary است، نه Rig رزمی تأییدشده.

### 9.6 تست‌کیفیت Import — Soresa

دو نمونه‌ی بسیار Stylized با 1,356 Triangle، یک Material، Skeleton سبک Mixamo و مجموع 21 Animation ارائه می‌کند و ناشر ادعا می‌کند در Unity 6 URP/Built-in آزمایش کرده است. این مدل‌ها از نظر Art Direction اصلاً جایگزین دشمن‌های واقع‌گرای DEAD-EARTH نیستند.

**تصمیم:** فقط در صورت نیاز برای تست کم‌هزینه‌ی مسیر glTFast → Avatar → Animator → FieldActor → Resource resolution می‌توانند Fixture آزمایشی باشند. از Runtime release و فهرست مدل‌های هنری حذف بمانند.

### 9.7 گزینه‌ی کم‌اولویت: Night Stalkers

شش کاراکتر با 65 Bone، حداکثر چهار Skin Influence، سه LOD و ده Clip در هر کاراکتر معرفی شده‌اند. چهار مدل آلوده حدود 25k Triangle دارند؛ اما Textureهای 4K، فقدان AO، فقط سه LOD و سبک Stylized باعث می‌شوند با قرارداد فعلی پروژه هم‌خوان کامل نباشند. دو Survivor نیز به‌ترتیب 1.40m و 1.45m ارتفاع دارند و از حداقل پروفایل Civilian یعنی 1.48m کوتاه‌ترند.

**تصمیم:** صرفاً Prototype/Background candidate؛ تا ایجاد LOD چهارم، مشتق 2K و بازبینی Art Direction هیچ ارتقای Production انجام نشود.

### 9.8 INFECTED — منبع تکمیلی برای لباس/جنسیت/انیمیشن: Zombie Survival Pack

این بسته 19 Zombie Prefab دارد: 13 ظاهر مردانه، پنج ظاهر زنانه و یک Crawler بدون پا؛ یک Survivor نیز دارد. همه‌ی زامبی‌ها و Survivor از یک Skeleton مشترک Humanoid استفاده می‌کنند. هندسه‌ی منتشرشده برای Zombie base برابر 9,368 / 4,683 / 2,338 Triangle در LOD0/1/2 است و لباس‌ها حدود 7,000–10,000 Triangle در LOD0 دارند؛ Survivor برابر 10,928 / 6,629 / 4,567 Triangle است. بنابراین هندسه در بودجه‌ی موبایل DEAD-EARTH جا می‌گیرد، اما بسته فقط سه LOD دارد و برای قرارداد چهارسطحی پروژه باید LOD3 واقعی اضافه شود.

تعداد انیمیشن‌ها دقیق‌تر از برآورد اولیه است: 121 کلیپ در کل پکیج شامل 99 کلیپ FBX برای Survivor، 15 کلیپ FBX برای زامبی‌ها و هفت کلیپ .anim برای Impact/Death. زامبی‌ها Blend Shapeهای Heavy/Muscular/Gaunt دارند. پکیج مجموعاً 100 مدل FBX، 114 فایل Animation FBX، 140 Prefab، 240 Material و 1,029 Texture دارد. ابعاد Textureها: 247 عدد 2048، 671 عدد 1024، 95 عدد 512 و 15 عدد 256. این آمار کلی پکیج است؛ به معنی 240 Material روی یک Character نیست. باید میزان Material/Texture واقعی هر Prefab و Atlas مشترک اندازه‌گیری شود.

حجم فایل 962.8 MB است؛ در زمان بررسی قیمت 19.99 دلار با تخفیف 50 درصدی از 39.99 دلار ثبت شده بود. پشتیبانی اعلام‌شده Unity 6000.6.3f1 یا بالاتر و URP 17.6 است؛ پروژه‌ی ما Unity 6000.7.1f1 و URP 17.7.0 دارد. این تطبیق نسخه‌ای امیدوارکننده است، اما جایگزین Import واقعی نیست.

**نکته‌ی یکپارچه‌سازی:** این بسته یک کیت بازی کامل است و Building، Vehicle، Weapon، Day/Night، Wave AI، Sight/Sound AI و NavMesh خودش را دارد. ما فقط Mesh/Rig/Animationهای منتخب را ارزیابی می‌کنیم؛ هیچ Player Controller، AI، Weapon System، Save owner یا Scene template نباید وارد DEAD-EARTH شود. ظاهر مدل‌ها هنوز باید در نور و دوربین RED BAY بازبینی شود؛ مثلث کم به معنی تأیید هنری یا Photorealism نیست.

**تصمیم:** این بسته اکنون بهترین **Pilot فنی اولیه‌ی INFECTED** از نظر اندازه‌ی هندسه، Skeleton مشترک، کلیپ‌های فراوان و هزینه/حجم دریافت است. با این حال پیش از خرید باید یک Walker، یک Runner، یک Crawler و یک مدل زنانه در تصاویر/نمونه‌ی واقعی بررسی شوند. شرط ارتقا: چهار LOD واقعی، تأیید Material/Texture، Import Humanoid واقعی و اتصال به FieldActor موجود.

منبع: [Zombie Survival Pack — Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/humanoids/zombie-survival-pack-mesh-rig-animations-props-environment-431518).


### 9.9 منبع تکمیلی Animation برای INFECTED: Zombie Animation Pack Vol. 01

این بسته 23 کلیپ Humanoid FBX اعلام می‌کند: 15 Loop و 8 One-shot، با شش کلیپ دارای Root Motion. گروه‌ها شامل حرکت‌های Walk/Jog/Drag/Injured Run/Crawl/Turn، چهار Idle، چهار Attack، دو Reaction و سه Action محیطی هستند. نسخه‌ی فهرست‌شده Unity 6000.3.23f1 و URP 17.3 است. بسته Mesh یا Rig ارائه نمی‌کند و فقط کتابخانه‌ی Animation است.

**کاربرد واقعی:** می‌تواند کمبود Clipهای زامبی در یک Rig منتخب را پر کند؛ به‌خصوص Akuyzer که پنج زامبی Humanoid دارد ولی Animation ندارد. با این حال Clipهای Root Motion باید به مسیر Code-driven Movement پروژه تبدیل یا به‌صورت صریح مدیریت شوند. Clipهای Death و Stagger موردنیاز نیز باید جداگانه تأمین شوند، چون در فهرست 23 کلیپ نام Death به‌وضوح وجود ندارد.

**تصمیم:** گزینه‌ی Animation-only برای مرحله‌ی Retarget؛ نه خانواده‌ی کاراکتر و نه جایگزین Animator Controller پروژه.

منبع: [Zombie Animation Pack Vol. 01 — Unity Asset Store](https://assetstore.unity.com/packages/3d/animations/zombie-animation-pack-vol-01-431556).

### 9.10 گزینه‌ی اقتصادی Crowd/Background: Supercyan Zombie Survival

هشت کاراکتر Low-Poly با بیش از 310 Animation/Pose، حدود 1,800–2,600 Triangle، 28 Bone و چهار Skin Influence برای هر Vertex معرفی می‌کند. هر شخصیت دو Texture 1024 دارد. پکیج 116.2 MB، قیمت فهرست‌شده 19.90 دلار و نسخه‌ی اصلی Unity 2022.3.32f1 است؛ Shaderهای Built-in باید به URP تبدیل شوند. ناشر هشدار داده است که سازگاری Mecanim با Rigهای خارج از خانواده‌ی Supercyan تضمین‌شده نیست.

**تصمیم:** فقط برای Crowd دوردست، Prototype یا مرجع انتقال State/Animation. 28 Bone و 2k Triangle به‌هیچ‌وجه جایگزین کیفیت نزدیک‌نمای بدن انسان، دست، صورت و تجهیزات DEAD-EARTH نیستند.


## 10. رتبه‌بندی نهایی بر اساس ارزش تولیدی

| اولویت | بخش | نامزد | دلیل انتخاب | تصمیم فعلی |
|---|---|---|---|---|
| P0 | INFECTED | Zombie Survival Pack | 19 Prefab زامبی، 1 Skeleton مشترک، 121 Clip در کل بسته، 3 LOD، Zombie LOD0 حدود 7k–10k، Unity 6000.6.3f1+/URP17.6 | بهترین Pilot فنی اولیه؛ LOD3 و Art Direction باید تأیید شوند؛ خرید نیازمند مجوز |
| P0 | INFECTED | Complete Zombie Kit | 108 Human + 25 Animal، 4 LOD، Humanoid، Unity 6000.7.0f1 و URP | بهترین مسیر تنوع گسترده؛ Triangles/Materials واقعی هنوز نامعلوم؛ 3.2GB |
| P0 | INFECTED | Crumbling Zombie 2 | سه Skinned character با 7 Clip؛ Pale و Rotten داخل سقف 45k | بهترین مقایسه‌ی نزدیک‌نمای چهره/بدن؛ مواد 8–10، Skin maps 4K و LODها نیازمند اصلاح |
| P0 | BLACKTIDE | Meshy dead_earth_soldier | مدل موجود در حساب پروژه، قد حدود 1.90m و CC0 اعلام‌شده | دریافت فایل مسدود به‌خاطر پلن Free؛ Rig واقعی و Unity نامعلوم |
| P0 | BLACKTIDE | Creations3D Tarin / Hyper3D Scout | طراحی اختصاصی و هم‌خوان با Lore و هویت پروژه | GLB هنوز وارد Runtime نشده؛ باینری و حقوق/کیفیت باید تأیید شوند |
| P1 | INFECTED | Akuyzer 5 Mixamo zombies | 65 Bone و حدود 14k Triangle؛ استفاده تجاری مجاز | مناسب Pilot رایگان پس از دریافت و ثبت License؛ بدون Clip |
| P1 | SURVIVORS | Mint CC0 Realistic Man / Realistic Male Base Meshes | 48 مدل مردانه در کل؛ 11 مدل در زیرمجموعه‌ی Realistic Male Base Mesh، نمونه‌ی 19,622 tris و 1 Material/3 Texture | منبع Body Base/DCC canary؛ نسخه‌ی رایگان 17-Bone باید جداگانه Avatar-tested شود |
| P1 | BLACKTIDE | Soldier-AAA-Pack.vol2 | 14 Prefab، 150+ gear parts، 18 Camo و Humanoid | بهترین گزینه Modular بازار؛ 4.3 GB و 119.99 USD؛ نیازمند اجازه‌ی خرید |
| P1 | INFECTED | Kit Harbor 35 | 35 Rigged characters با 2K map و 30k Triangle حدودی | تنوع بالا، ولی Lore/Visual و skeletonهای مجزا ریسک جدی‌اند |
| P2 | CROWD/QA | Polyy 16 + Soresa | هزینه‌ی هندسه/Material پایین و Clips/Rig پایه | Prototype/دوربرد/Regression fixture، نه Hero close-up |
| HOLD | INFECTED | Realistic Zombie Character | ظاهر و 30+ animation تبلیغ‌شده | 77,234 tris، 4K maps و LOD نامعلوم؛ تا Optimization متوقف |

این اولویت‌بندی **امتیاز تبلیغاتی نیست**؛ مبنای آن فاصله با بودجه‌ی واقعی پروژه، قابلیت استفاده از Rig/Animation، هزینه‌ی موبایل، حقوق و انطباق با Art Direction است. هیچ رتبه‌ای مجوز خودکار Import یا خرید ایجاد نمی‌کند.

## 11. ماتریس پذیرش برای هر بسته

قبل از انتخاب نهایی هر بسته، موارد زیر باید از خود باینری و در Unity اندازه‌گیری شود؛ اعداد صفحه‌ی فروشنده فقط فیلتر اولیه‌اند:

1. **Identity / Silhouette:** نمای Front/Side/Back، تناسبات، لباس و تجهیزات در دوربین Third-Person؛ تطبیق با فصل و Lore.
2. **Geometry:** Triangle count هر LOD، welded/unwelded vertices، degenerate faces، normals/tangents، UV overlap، topology نواحی مفصل، material submesh.
3. **Rig:** تعداد Bone واقعی، Bone naming، root، bind pose، SkinWeight sum، maximum influences، missing/broken transform، T-pose/A-pose.
4. **Animation:** Clip name/duration/FPS، in-place/root motion، pose coverage، foot skating، transitions، hand/finger contact، hit/death/crawl.
5. **PBR:** اندازه/کانال BaseColor، Normal، MetallicRoughness، AO، packing و color-space؛ مقایسه‌ی تحت نور overcast/indoor RED BAY.
6. **Mobile:** Texture residency/mips/ASTC، material count، renderer/submesh count، skinned bone count، CPU/GPU skinning، LOD transition/cross-fade، culling.
7. **Integration:** glTFast native import، generated .meta توسط Unity، Prefab، Animator، ActorAnatomyRig، WeaponMount، collider/HitZone، NavMeshAgent، runtime Resource resolution.
8. **QA:** EditMode/PlayMode در Encounter واقعی Chapter 01، Android ARM64 IL2CPP، P50/P95/P99 CPU/GPU frametime، memory، thermal و 10-minute repeated encounter loop.

**ملاک Triangle و Texture از ProductionManifestV1 است.** برای مثال هر مدل با 19k Triangle می‌تواند در LOD0 از نظر هندسه مناسب باشد؛ اما بدون Rig، Animation، PBR، LODها، Prefab و تست Runtime هیچ ارزش تأییدشده‌ی بازی ندارد.

## 12. محدودیت‌های واقعی و تصمیم مالی

- **Creations3D / Tarin:** اعتبار حساب 0 است؛ مدل با ID `3ceebz4plbPjduTH5IrB` وضعیت `ready` دارد. Export metadata باینری را 364,588 bytes، 17,914 Triangle و قد 1.82m گزارش می‌کند. Prompt اصلی یک A-pose، یک PBR set با هدف 1K و حدود 18k Triangle درخواست کرده است. Bounds اعلام‌شده X=0.454m، Y=1.82m، Z=1.538m است؛ این نسبت غیرمعمول نیازمند بررسی Forward Axis/pose/bounds است و نباید بدون دیدن GLB چرخانده یا اصلاح شود. علاوه بر این، Prompt تولیدشده فقط کلاه/Visor و تجهیزات Scout را مشخص می‌کند و جزئیات هویتی Tarin در Canon (گونه‌ی باریک، بینی قلابی، بریدگی ترمیم‌شده‌ی ابرو، ته‌ریش و دندان لب‌پریده) را صریحاً بازتولید نمی‌کند؛ تا بازبینی چهره، این مدل را Tarin قطعی نشماریم.
- مدل CC0 دیگری نیز برای SURVIVORS به همان فضای رسانه‌ای کپی شده است: Mint Realistic Man، Asset ID `f611ce03-f816-477a-9be2-92ec08fc71cb` و URL دائمی `https://cdn.creativeclaw.co/u/8beccc2a/3d-models/784d489c-895b-497f-b457-5c64197aad52.glb`. آن نیز هنوز در Repository materialize نشده و SHA-256/ساختار GLB آن بررسی نشده است.

برای جلوگیری از گم‌شدن فایل، Export به‌صورت مستقیم به فضای رسانه‌ای Creative Claw کاربر کپی شد: شناسه‌ی ذخیره `2a634b80-cd88-4469-badd-ea77af3581bb` و نام `DEAD-EARTH_BT01_Tarin_Creations3D_Source`. لینک دائمی ذخیره‌شده در رجیستری آمده است؛ با این حال باینری هنوز در Workspace محلی/Repository materialize نشده و هیچ Structural GLB audit یا Unity Import انجام نشده است. بنابراین وضعیت Manifest همچنان external candidate است، نه source_imported.
- **Meshy:** پلن متصل Free، اعتبار 0 و Download quota صفر؛ درخواست Download برای `dead_earth_soldier` با پیام Upgrade required رد شد. دو Task با Prompt و Bounds بسیار مشابه ثبت شده‌اند؛ آن‌ها را دو خانواده‌ی مدل نمی‌شماریم. Meshy metadata مجوز CC0 را گزارش می‌کند و rig-check تاریخی بایپد را پذیرفته، اما Rig واقعی تولید نشده و باینری/Avatar در Repository وجود ندارد.
- **Hyper3D Scout:** دو فایل GLB در سند پروژه ثبت شده‌اند؛ فایل Rigged نامزد اصلی است، اما این نشست نتوانست باینری را materialize یا audit کند.
- **Asset Store:** هیچ بسته‌ی پولی خریداری نشده است. خرید هرکدام نیازمند اجازه‌ی صریح است؛ بررسی 3.2GB/4.3GB پکیج بدون Sample/metadata و بودجه‌ی ذخیره‌سازی، به‌صرفه نیست.
- **GitHub Actions (latest exact HEAD at that checkpoint):** اجرای Unity CI شماره `52905184761` (Run `2418`) روی HEAD مستنداتی قبلی `e8fad05427bfb1a5c2065398153a12ab744bce7c` موفق شد. جزئیات نهایی اعتبارسنجی نسخه‌ی فعلی ابزار ممیزی در بخش 13 آمده است.
- **مرز Asset Intake:** 27 شناسه‌ی نامزد در JSON ثبت و یکتا هستند؛ `runtimeApproved = 0`. باینری‌های Tarin/Mint در محیط مهندسی فعلی materialize نشده‌اند؛ SHA-256، parse واقعی GLBهای آن‌ها، مقادیر واقعی skin weights، bind-pose deformation، UV/PBR، DCC visual review و Unity import انجام نشده است. پس هیچ نامزدی به `source_imported` یا مرحله‌های بعد ارتقا داده نمی‌شود.
- Unity Editor، Blender UI، PlayMode و Android Device QA در این محیط در دسترس نبودند؛ هیچ‌کدام اجرا نشده‌اند.

**خروجی این مأموریت غربال:** رجیستری از 16 به 27 رکورد رسیده است. این کار Asset Intake/Selection Gate به‌همراه CI ایستای سبز است، نه پذیرش Runtime. هیچ مدل خارجی جدیدی در Runtime بازی نصب یا فعال نشده است.


## منابع تکمیلی بررسی‌شده در این به‌روزرسانی

- [Complete Zombie Kit — Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/humanoids/complete-zombie-kit-435370)
- [Crumbling Zombie 2 — Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/creatures/crumbling-zombie-2-dismemberment-crumble-system-261052)
- [Zombie Survival Pack — Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/humanoids/zombie-survival-pack-mesh-rig-animations-props-environment-431518)
- [Horror Monsters & Zombies — Akuyzer](https://akuyzer.itch.io/horror-monsters-zombies-pack)
- [Derrickfall 35 Rigged Characters — Kit Harbor](https://kitharbor.itch.io/derrickfall-characters)
- [Kit Harbor Full Rights License](https://kitharbor.com/license)
- [Mint 48 CC0 Male Base Meshes](https://mint.gg/free-3d-man-models)
- [Mint Realistic Man — exact mesh facts and separate animated file](https://mint.gg/free-3d-models/realistic-man)
- [Soresa Survivor + Walker Zombie canary](https://soresa-assets.itch.io/free-stylized-city-characters)
- [Night Stalkers — EarthAliveDesign](https://earthalivedesign.com/)

- [Supercyan Zombie Survival — Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/humanoids/character-pack-zombie-survival-118970)

## 13. ارتقای GLB Structural Forensics و Regression Validation — 2026-12-31

### اصلاحات ابزار

ابزار موجود `Tools/AssetForensics/asset_forensic_audit.py` برای Intake کاراکترهای Skinned دقیق‌تر شد؛ این تغییر فقط در ابزار Offline/گزارش‌گیری است و به Runtime بازی متصل نشده است.

- GLB 2.0 اکنون با تطبیق دقیق طول Header با اندازه‌ی فایل، هم‌ترازی چهار‌بایتی Chunk، مرز واقعی Chunkها، اجباری بودن JSON به‌عنوان Chunk اول، منع JSON تکراری و بررسی Root Object خوانده می‌شود. فایل ناقص/بدساخت به‌جای عبور خاموش به `PARSE_FAILED` می‌رود.
- برای هر Skin، تعداد و شناسه‌ی Jointها، نام Nodeهای Joint، Skeleton Root و مشخصات Accessor مربوط به Inverse Bind Matrices ثبت می‌شود؛ مشخص می‌شود تعداد ماتریس‌ها با تعداد Jointها و نوع `MAT4` تطابق دارد یا خیر.
- برای هر Primitive، وجود و تطابق جفت‌های `JOINTS_n` و `WEIGHTS_n` فهرست می‌شود تا مجموعه‌ی وزن/Joint ناقص پنهان نماند.
- برای Animationها، Input/Output Accessor، Interpolation، Duration حاصل از بازه‌ی زمانی Sampler، تعداد Channelها و Target Node/Path ثبت می‌شود.
- تعداد Morph Targetها به تفکیک Mesh ثبت می‌شود. Bounds موجود همچنان Accessor-local هستند و تبدیل World/Axis از روی Metadata حدس زده نمی‌شود.

### مرز اعتبار نتایج Static

این ارتقا **گواهی Skinning نهایی نیست**. ممیزی فعلی هنوز مقادیر باینری تک‌تک وزن‌های Vertex را Decode و جمع وزن‌ها، تعداد Influenceهای غیرصفر، خطای وزن نرمال‌شده، صحت Deformation در Bind Pose، انتقال شانه/آرنج/مچ/لگن/زانو یا Humanoid Avatar Unity را تأیید نمی‌کند. برای آن‌ها باینری واقعی، DCC review و Import/Test در Unity 6000.7.1f1 لازم است. Presence یک Attribute با Valid Weight Distribution یکسان نیست.

### تست‌های افزوده‌شده

فایل `scripts/tests/test_asset_forensic_audit.py` شامل ۸ Fixture/Regression تست مستقل است: GLB JSON+BIN، تطبیق طول اعلام‌شده با اندازه‌ی واقعی، Chunk خارج از مرز Container، الزام JSON-first، JSON تکراری، استخراج اطلاعات Skin/Bind-Matrix/Joint/Animation/Morph، ثبت شکست Parse، و جلوگیری از Path Traversal در Archive. این تست‌ها در Discovery موجود `scripts/tests` اجرا می‌شوند و به Workflow جدید یا Dependency ثالث وابسته نیستند.

### نتیجه‌ی CI روی HEAD مهندسی‌شده

GitHub Actions run `52905983321` (Run `2425`) روی Commit دقیق `1adc6e363f259da7ff81005f433d1c8b6a4812d6` در `2026-12-31T05:05:53Z` آغاز و با `success` پایان یافت:

- `scripts/tests`: **338 تست موفق**؛ هر ۸ تست جدید Asset Forensics نیز `ok` بودند.
- Causal World Memory tests: 13 موفق.
- Route graph tests: 24 موفق.
- Roslyn C# parsing و دو مجموعه‌ی Policy Tests: موفق.
- Repository invariants/readiness، Runtime asset budgets، promotion gates، roster/manifest، campaign/audio/scene/route و Unity structure/GUID audits: موفق.
- Job مربوط به Unity Editor/Android به‌صورت `skipped` ماند. Readiness log علت‌های فعلی را صریحاً اعلام کرد: `Packages/packages-lock.json` و `ProjectSettings/ProjectSettings.asset` در Repository موجود نیستند. در نتیجه Unity Editor Import، EditMode/PlayMode، Android ARM64 IL2CPP و Device QA اجرا نشده‌اند.

در اولین اجرای تست جدید یک Fixture باینری اشتباهاً به‌صورت متن Escapeشده ساخته شده بود؛ شکست آن تست در Run `52905877705` شناسایی و Fixture به Byteهای واقعی GLB اصلاح شد. Run نهایی `52905983321` روی HEAD جدید تمام تست‌ها را با موفقیت گذراند.

## 14. دریافت واقعی Source GLB و تصمیم Technical Intake — 2026-12-31

### نتیجه‌ی Preflight واقعی

Workflow مستقل `External Character Source Preflight` در Run `52906385515` روی HEAD `15e5ca873ba8fa0797aba5ea349881fae803361b` با نتیجه‌ی `success` اجرا شد. دو فایل اصلی از URLهای ثبت‌شده دانلود شدند؛ گزارش ممیزی `checksumPass=2`, `checksumFail=0`, `checksumMissing=0`, `errors=0` را گزارش می‌کند. فایل‌های اصلی به‌صورت Artifact شماره‌ی `18304873613` ذخیره شدند و پس از دانلود در محیط مهندسی SHA-256 آن‌ها دوباره محاسبه و با Manifest تطبیق داده شد. این Artifact هفت روز نگهداری می‌شود؛ باینری‌ها در Git commit نشده‌اند.

| Candidate | SHA-256 | Bytes | Vertices | Triangles | Mesh / Material | Textures | UV / Skin / Animation |
|---|---|---:|---:|---:|---|---|---|
| Tarin | `3e18ee2482b2e1839680043610e51ae2005acc2714f7f78355b97396c30ee5fc` | 364,588 | 11,088 | 17,914 | 1 / 1 | 3× WebP 1024² | UV0 valid; normals+tangents; 0 skins; 0 clips; 0 morphs |
| Mint Realistic Man | `a5e57c33f8f0347a049c4a62cb50afa330f6b2b7f7a6adece90824422b8ed2ae` | 1,170,180 | 12,804 | 19,622 | 1 / 1 | 3× JPEG 2048² | UV0 valid; normals; no tangent accessor; 0 skins; 0 clips; 0 morphs |

### Tarin — BLACKTIDE visual candidate

- GLB contains one triangle primitive, one mesh/material and three embedded 1024×1024 WebP images assigned to Base Color, ORM and OpenGL Normal. UV0 has no accessor-bound issue; POSITION/NORMAL/TANGENT attributes are present.
- The node transform chain is non-trivial: net scale is `0.5 × 1.82 = 0.91` and Y translation is `+0.91m`. POSITION accessors are normalized signed 16-bit values. Applying the complete node chain to the normalized bounds yields about `0.4536 × 1.8200 × 1.5377m`; this reconciles the earlier dimensions, but the character facing axis still requires DCC inspection.
- `extensionsRequired` includes `EXT_meshopt_compression`, `EXT_texture_webp` and `KHR_mesh_quantization`. The project already declares `com.unity.meshopt.decompress 0.3.0-exp.1`; glTFast 6.21.0 documents meshopt and quantization support. The stock glTFast feature table does not support `EXT_texture_webp`; keep the original immutable and create a separate WebP→PNG/JPEG derivative before the Unity importer gate. References: Unity glTFast feature table and WebP issue: https://github.com/Unity-Technologies/com.unity.cloud.gltfast/blob/main/Packages/com.unity.cloud.gltfast/Documentation~/features.md ; https://github.com/atteneder/glTFast/issues/716 .
- No `skins`, no joint nodes, no `JOINTS_n`/`WEIGHTS_n`, no animation and no morph targets exist. Therefore this is not a skinned humanoid and cannot be connected to `FieldActor` as a production character yet. Its 17,914 triangles fit the combat LOD0 cap (40,000), but the LOD1–LOD3 meshes are absent.
- Creations3D current terms state generated results may be used commercially subject to third-party rights and that the service does not claim ownership of generated assets. Retain the model/account/inputs evidence and assess third-party elements before any redistribution/release. Terms: https://creations3d.com/terms .

### Mint Realistic Man — SURVIVORS base-mesh candidate

- Standard GLB is 12,804 vertices / 19,622 triangles, one mesh/material, 3 embedded 2048×2048 JPEGs (diffuse, ORM, normal), one valid UV0 set and no parse/UV issue. POSITION bounds are approximately `0.70589 × 1.90427 × 0.35131m` (X/Y/Z, Y-up).
- Source primitive has POSITION, NORMAL and TEXCOORD_0 but no TANGENT. The glTF 2.0 specification recommends clients calculate MikkTSpace tangents when tangents are absent; that is not proof that this specific glTFast importer/build produces the expected result. Validate tangent generation and normal-map seams in Unity with the actual material. Specification: https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html .
- It meets the civilian LOD0 ceiling (32,000 triangles), four-material maximum and 2048 texture-resolution cap, but has no skeleton, skin weights, clips or geometric LODs. The normal map makes tangent-space verification necessary. The model’s published page explicitly declares CC0 1.0 for this model and its three textures, permits commercial use, editing and redistribution without attribution: https://mint.gg/free-3d-models/realistic-man .
- The separately listed animated Mint GLB is a different download. Its stated 17-bone/16-motion rig must not be attributed to this static file unless the exact animated derivative is separately downloaded, hashed and audited. A 17-bone skeleton is not presumed to meet DEAD-EARTH's 90-bone humanoid ceiling or full hand/foot/weapon-grip requirements.

### Engineering decision

1. Both source GLBs remain at `candidate_external_unreviewed`; `sourceImported=false`, `technicalApproved=false`, `runtimeApproved=false`. No character prefab is created from the static meshes.
2. Tarin’s next derived operation is texture compatibility only: keep original bytes unchanged, convert only its three WebP maps into a supported image format in a new versioned GLB, remove only the WebP extension declarations and set the standard glTF texture `source` indices. Keep meshopt compression and quantization intact; validate every rebuilt GLB chunk, offsets, image hashes, node matrices and source/derivative provenance.
3. Mint’s next operation is independent acquisition of the separately published free animated derivative (if needed), followed by hash comparison, skeleton/clip inspection and a measured body-mesh correspondence check. Do not guess that the two GLBs are vertex-compatible or share identical UV layout.
4. Neither candidate is promoted until Unity 6000.7.1f1 Editor import succeeds with the actual project manifest, DCC visual review is signed off, rig/weights/clip coverage and LOD0–LOD3 are complete, actor sockets/hit zones are verified, and EditMode/PlayMode plus Android ARM64 IL2CPP/device QA pass.

### Current CI boundary

After the source-preflight workflow was added, Unity CI run `52906391385` on exact head `15e5ca873ba8fa0797aba5ea349881fae803361b` completed successfully: repository/static audit and Roslyn/policy checks passed; gated Unity Editor/Android job was skipped. This validates repository/static contracts and the source-preflight job, not Unity rendering/import or runtime animation.

## 15. WebP compatibility derivative و آزمون نهایی 11تایی — 2026-12-31

### خروجی مشتق مستقل

فایل اصلی Tarin دست‌نخورده باقی ماند. ابزار `Tools/AssetForensics/convert_gltf_webp_images.py` سه Texture داخلی WebP (BaseColor، ORM، NormalGL؛ هر سه 1024×1024) را Decode و به PNG بازنویسی کرد و GLB مستقل `Tarin_WebPCompat.glb` ساخت.

- SHA-256 منبع: `3e18ee2482b2e1839680043610e51ae2005acc2714f7f78355b97396c30ee5fc`
- SHA-256 مشتق: `e59420b1776464076a5183210c8eb9d99478089ccdb25a3875e02435e4f2eb5d`
- اندازه‌ی منبع: `364,588` بایت؛ اندازه‌ی مشتق: `2,598,784` بایت. افزایش اندازه ناشی از Decode مجدد سه Texture از WebP فشرده به PNG است؛ از نظر import-compatible بودن بهتر است، اما هزینه‌ی Storage و دانلود را حدود 7.13 برابر می‌کند. منبع را نگه می‌داریم و نسخه‌ی مشتق را فقط در صورت تایید بودجه‌ی واقعی پروژه مصرف می‌کنیم.
- `EXT_texture_webp` از `extensionsUsed` و `extensionsRequired` حذف شد؛ `EXT_meshopt_compression` و `KHR_mesh_quantization` حفظ شدند. Payload فشرده‌ی Meshopt در Prefix باینری عیناً حفظ شده، Meshes و Nodes بدون تغییرند، و هر سه PNG از نو Decode/Verify شدند.
- تبدیل‌کننده در انتها همان GLB را مجدداً باز می‌کند، حدود BufferViewها و محدوده‌ی بایت‌های Meshopt را می‌سنجد، Source SHA را دوباره می‌خواند تا عدم تغییر فایل اصلی ثابت شود، و `runtimeApproved=false` برمی‌گرداند.

### Regression اصلاح‌شده و نتیجه

اولین اجرای مرحله‌ی صریح آزمون‌های Converter در Run `52907384230` با دو خطای Fixture شکست خورد: در دو نقطه از تست، Null byte باینری به‌صورت دو کاراکتر `\\0` وارد شده بود و چهار بایت Chunk Type واقعی `BIN\\0` ساخته نمی‌شد. این نقص مربوط به Test Fixture بود، نه به باینری اصلی Tarin. Fixture با `bytes((0,))` اصلاح شد.

Run `52907589705` روی Commit دقیق `00329f465447ce87f16fd6c33c9dcfc9c29ea316` با نتیجه‌ی `success` پایان یافت. گام‌های نصب Pillow 12.3.0، اجرای `scripts.tests.test_asset_forensic_audit`، دریافت هر دو Source GLB، ساخت Derivative، ممیزی Source و بازبینی Fail-Closed همگی موفق شدند. آزمون اختصاصی شامل **11 تست موفق** بود: 8 تست ساختار GLB/Skin/Animation و 3 تست تبدیل WebP (حذف Extension، حفظ Geometry/Node/Source، رد overwrite منبع و منبع Texture مبهم).

Artifact نهایی `18305712950` با حجم `4,161,891` بایت ذخیره شد؛ SHA-256 خود ZIP برابر `e3e2d8ac98069bf189e1332fbd823a6e5ae0738c9b10e1a2b36d0194709d32f2` و اعتبار آن تا `2027-01-07T05:19:09Z` است. Sourceها، Derivative، JSON/CSV/Markdown audit، گزارش Textureهای تبدیل‌شده و SHA manifest در این Artifact موجودند.

### Unity CI

Unity CI Run `52907594717` روی همان commit `00329f465447ce87f16fd6c33c9dcfc9c29ea316` با نتیجه‌ی `success` پایان یافت؛ Repository invariants/readiness و Roslyn/policy suites موفق شدند، اما `Gated Unity tests and Android build` به‌صورت `skipped` باقی ماند. این نتیجه Unity import/rendering، Humanoid Avatar، EditMode/PlayMode، Android ARM64 IL2CPP یا device profiling را ثابت نمی‌کند.

### تصمیم تولیدی

این Derivative فقط مشکل WebP importer extension را حل می‌کند. Tarin همچنان یک Static Mesh است: 0 Skin، 0 Joint، 0 Animation و 0 Morph Target؛ پس نه `FieldActor` candidate قابل اجراست و نه Production Humanoid. مسیر بعدی: DCC inspection برای محور/pose/ظاهر، سپس rig/skin weights و authored locomotion/combat/death coverage، LOD0–LOD3، sockets/hit zones و تنها پس از Unity tests و Android/device QA مرحله‌ی Promotion بررسی می‌شود.

## 16. بازبینی اولیه‌ی نقشه‌های رنگ و Normal برای Skin Quality — 2026-12-31

این بازبینی صرفاً روی Texture Mapهای تعبیه‌شده در GLB و در سطح تصویر انجام شده است؛ به معنی DCC Render Review، تایید هندسه‌ی صورت یا تایید متریال نهایی در Unity نیست.

### Tarin
- اطلس BaseColor با 1024×1024 بیشتر از Islandهای پارچه‌ی تاکتیکی، زره، قطعات تجهیزات و لباس تشکیل شده است. هر سه Map در یک Material مشترک استفاده می‌شوند.
- از این فایل، Skin Material مستقل، Skin/SSS Mask یا پوشش مستقل برای roughness و micro-normal قابل اثبات نیست. منافذ پوستی یا Skin Fidelity در سطح قهرمان AAA از روی این نقشه تایید نمی‌شود.
- برای یک Scout پوشیده از تجهیزات می‌تواند کاندید Mesh/wardrobe باشد، اما اگر بخش‌هایی از صورت یا پوست قرار است دیده شود باید در DCC جدا و Mask شود و بعد با متریال پوست مختص بازی آزمون شود.

### Mint Realistic Man
- اطلس BaseColor با 2048×2048 بخش‌های پوست/صورت، لباس و سطوح تیره را در یک Material مشترک pack کرده است. به‌تنهایی اندازه‌ی 2048² اثبات جزئیات pore-scale نیست.
- Normal Map مشاهده‌شده در سطح تصویر عمدتاً کم‌دامنه/آبی است و منبع فاقد TANGENT accessor است. glTF اجازه می‌دهد Importer در نبود Tangent آن را محاسبه کند، اما نتیجه‌ی MikkTSpace و جهت normal باید در Importer واقعی پروژه بررسی و با تست seam زیر نور grazing تایید شود.
- فایل یک Skin Material یا Mask مستقل ندارد. اعمال یک Shader با SSS سراسری بر کل Material موجب اثر روی پیراهن/کفش/لباس نیز می‌شود؛ چنین کاری بدون جداکردن Skin region یا ساخت Mask/Material slot جدید پذیرفته نیست.

### Production Gate برای Human Skin

برای ورود به مسیر قهرمان یا NPC نزدیک دوربین، این دو مدل هنوز باید از نظر پوست/صورت به‌صورت مستقل ارتقا یابند: جداسازی Skin از Cloth/Equipment، ساخت Maskهای Skin/SSS و Roughness، تولید micro-normal/pores با مقیاس UV کنترل‌شده، variation قرمزی/رگ/لکه و imperfections طبیعی بدون روتوش، و سپس رندر در نور طبیعی و grazing؛ SSS باید فقط روی ناحیه‌ی پوست فعال شود. همه‌ی این موارد نیازمند DCC و Unity material validation هستند و در این مرحله اجرا نشده‌اند.