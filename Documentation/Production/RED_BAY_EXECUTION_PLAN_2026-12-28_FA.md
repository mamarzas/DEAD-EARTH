# DEAD-EARTH — برنامه اجرایی مهندسی و QA جهان Red Bay
**نسخه:** 1.0  
**تاریخ مبنا:** 2026-12-28  
**مخزن مرجع:** `mamarzas/DEAD-EARTH`، شاخه `main`  
**Commit مبنا:** `7048224f40ee3e86c2d6ef436e599c29320c293a`  
**موتور هدف:** Unity 6000.7.1f1 / URP 17.7.0 / Android  
**دامنه:** Chapter 01 — Red Bay، جهان پیوسته 1,024 × 1,024 متر

> این سند یک برنامه اجرایی و معیار پذیرش است، نه گواهی تکمیل یا تأیید runtime. وضعیت هر مرحله باید با commit، لاگ، نتیجه تست و در صورت لزوم capture دستگاه ثبت شود. هیچ مرحله‌ای صرفاً به‌دلیل وجود کد یا فایل، Unity-verified یا Device-verified محسوب نمی‌شود.

---

## 0. تصمیم‌های معماری و مرجعیت داده

### 0.1 مرجع‌های قطعی
1. تنها مخزن توسعه، `mamarzas/DEAD-EARTH` است. `AssetStaging/` قرنطینه intake است و منبع runtime محسوب نمی‌شود.
2. نقشه و مختصات باید از اسناد مرجع مکانی Red Bay خوانده شوند؛ برای مختصات جغرافیایی از `RED_BAY_CHAPTER01_MASTER_MAP_V2.md` و `RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json` استفاده شود. `RED_BAY_WORLD_PRODUCTION_SPEC.md` سند پیاده‌سازی Terrain/Material/Performance است.
3. Unity نسخه `6000.7.1f1` و URP package نسخه `17.7.0` مبنای تست است.
4. شناسه‌های Mission، Objective، Evidence، Actor، Save، GUIDها و مالکیت‌های `CampaignDirector`، `AdventureSaveSystem` و `GameSettingsService` بدون migration برنامه‌ریزی‌شده تغییر نمی‌کنند.
5. شاخه‌های Feature و PRهای باز، تا زمان merge، بخشی از main نیستند. به‌ویژه PR #126 باز و merge نشده است؛ محتوای آن نباید به‌عنوان وضعیت main گزارش شود.

### 0.2 واژگان شواهد
| برچسب | تعریف قابل قبول |
|---|---|
| Authored | طرح، داده یا سند وجود دارد |
| Source implemented | کد و قراردادهای منبع وجود دارند |
| Repository integrated | فایل‌ها در مسیر canonical و متصل به ساختار پروژه‌اند |
| Static verified | تست/validator غیر Unity روی commit مشخص PASS شده |
| Unity verified | import، semantic compile و تست‌های Editor/PlayMode روی همان commit PASS شده‌اند |
| Device verified | APK/AAB همان commit روی دستگاه فیزیکی مشخص آزمایش و نتایج ثبت شده‌اند |

هیچ برچسبی به‌صورت خودکار برچسب بالاتر را نتیجه نمی‌دهد.

### 0.3 خط مبنای واقعی در تاریخ سند
- Main در commit فوق قرار دارد.
- آخرین CI main با شناسه `52195627283` هنگام checkout به‌علت LFS HTTP 404 شکست خورده است؛ بنابراین در آن اجرا هیچ Python test، validator یا Roslyn gate اجرا نشده است.
- آخرین اجرای موفق static با شناسه `52058627177` روی commit قدیمی‌تر `60757dc52d55` بوده؛ آن نتیجه برای commit فعلی معتبر نیست.
- `Packages/packages-lock.json` و `ProjectSettings/ProjectSettings.asset` در snapshot مبنا غایب‌اند.
- Unity Editor/license runner در شواهد مبنا در دسترس نبوده؛ Unity compile، EditMode، PlayMode و Android build تأیید نشده‌اند.
- Red Bay Environmental AI/Rendering و URP bootstrapper در main به‌صورت source موجودند؛ این موضوع اثبات فعال بودن pipeline یا صحت خروجی بصری نیست.

**دروازه صفر:** تا زمانی که checkout تمیز و LFS قابل بازیابی نباشد، هیچ نتیجه CI یا تستی برای commit جدید قابل استناد نیست.

---

## 1. اصلاح مغایرت‌ها و فرض‌های گزارش اولیه

| موضوع | نتیجه مهندسی معتبر | اقدام اجباری |
|---|---|---|
| تعداد درختان | گزارش اولیه 1,450 را ذکر می‌کند؛ `RED_BAY_OPEN_WORLD.md` هدف Builder را 2,800 instance (حدود 300 slot هندسه کامل و بقیه billboard) ثبت می‌کند. این دو عدد هم‌زمان حقیقت قطعی نیستند. | در Unity Builder خروجی واقعی `TerrainData.treeInstances`، prototype count، billboard/full-geometry distribution را export و با گزارش تطبیق دهید. |
| فاصله متوسط درخت | برای مساحت 1,048,576 m²، فاصله معادل شبکه‌ای `sqrt(A/N)` برای 1,450 درخت ≈ 26.9 m و برای 2,800 ≈ 19.35 m است. بنابراین «1,450 درخت و فاصله متوسط 20m» سازگار نیست. | فاصله واقعی nearest-neighbour را از مختصات درخت‌ها با median، P10/P90 و توزیع Biome محاسبه کنید؛ فاصله شبکه‌ای را به‌عنوان فاصله طبیعی ادعا نکنید. |
| پوشش تاج درخت | نسبت 10–20% از تعداد درخت به‌تنهایی به دست نمی‌آید. | پوشش تاج را از projection footprint تاج‌ها روی XY و union area محاسبه کنید؛ همپوشانی تاج‌ها دوباره‌شماری نشود. |
| مختصات جهان | سند تولید فعلی origin را `X=-512, Z=-60` معرفی می‌کند؛ فرض origin در گوشه جنوب‌غربی نباید مبنا باشد. | تبدیل local/world فقط از Master Map و builder فعلی استخراج شود. |
| Heightmap | 1,025 × 1,025 نمونه برای Terrain اسمی 1,024 × 1,024 m در اسناد آمده است. | مقدارهای runtime `heightmapResolution`، `size.x/z/y`، min/max height و bounds واقعی را از TerrainData بخوانید؛ 1,025 پیکسل به‌تنهایی صحت مقیاس را ثابت نمی‌کند. |
| شیب و Walkability | شیب <30° یک معیار اولیه است، نه اثبات قابلیت عبور. | slope، step height، agent radius/height، ledge، clearance، collider و NavMesh connectivity را مستقل تست کنید. |
| Audio rolloff | فرمول `10/log10(distance)` فرمول معتبر attenuation نیست. | از منحنی Unity AudioSource (Logarithmic/Linear/Custom) یا مدل inverse-distance محدودشده استفاده و سطح dB را در فاصله‌های معلوم اندازه‌گیری کنید. |
| Color workflow | Linear Color Space، ACES tonemapping و ACEScg سه مفهوم متفاوت‌اند. | Color Space پروژه، Volume tonemapping، working space و خروجی display جداگانه ثبت شوند. وجود ACES به معنی ACEScg workflow نیست. |
| URP HDR/Post | خاموش کردن عمومی HDR/Post-processing با معماری فعلی سازگار فرض نمی‌شود؛ Sky RGBAHalf، Depth Texture، Volume grading، SSAO و fog stack به قابلیت‌های مشخص وابسته‌اند. | هر قابلیت بر اساس Quality Tier و پشتیبانی Renderer فعال/غیرفعال شود؛ HDR را کورکورانه خاموش نکنید. |
| MSAA | MSAA 2x/4x نسخه universal recommendation نیست و با deferred/renderer features و GPU تفاوت دارد. | روی دستگاه‌های هدف A/B و با Frame Debugger/Profiler انتخاب شود. |
| WCAG | 4.5:1 برای متن معمولی است؛ متن بزرگ 3:1 و اجزای گرافیکی/کنترل‌ها عموماً 3:1 نیاز دارند. | کنتراست متن، آیکون، focus، هدف و نقشه جداگانه اندازه‌گیری شود؛ رنگ تنها حامل اطلاعات نباشد. |

---

## 2. بودجه‌های کمی و روش اندازه‌گیری

### 2.1 Frame-time
| پروفایل | نرخ هدف | بودجه کل هر فریم | سقف پیشنهادی CPU Main و GPU |
|---|---:|---:|---:|
| Minimum Android | 30 FPS پایدار | 33.33 ms | هرکدام ≤ 28 ms، با بررسی هم‌زمانی و bottleneck |
| Mid-tier | 30 FPS پایدار؛ 60 در صحنه‌های سبک | 33.33 / 16.67 ms | برای 60fps هرکدام ≤ 14.5 ms هدف اولیه |
| High tier | 60 FPS هدف | 16.67 ms | هرکدام ≤ 14.5 ms هدف اولیه |

این اعداد بودجه آغازین QA هستند، نه ادعای عملکرد فعلی. معیار قبولی نهایی: p95 frame time در gameplay route ≤ 33.33 ms روی Minimum، بدون thermal degradation غیرقابل قبول در تست پایدار 20 دقیقه‌ای. p99، 1% low، loading spikes و GC allocations نیز ثبت شوند؛ میانگین FPS به‌تنهایی معیار قبولی نیست.

### 2.2 حافظه و بارگذاری
در W0 دستگاه Minimum و Mid-tier باید نام‌گذاری و مشخص شوند؛ تا آن زمان سقف RAM/VRAM عدد قطعی تعیین نمی‌شود. در هر run موارد زیر ثبت شوند:
- Unity Profiler: Managed Heap، GC Alloc/frame، Main Thread، Render Thread، Job Worker.
- Memory Profiler: Texture/RenderTexture/Mesh/Audio/Native allocations و peak resident memory.
- Android: PSS/RSS، startup peak، scene transition peak، thermal status و process kill/relaunch.
- Streaming: زمان فعال‌سازی/غیرفعال‌سازی sector، تعداد objectهای زنده، pool high-water mark و hitch در مرز sector.

### 2.3 هندسه و رندر
به‌جای تعیین Draw Call ثابت و بی‌پشتوانه، baseline هر route را ثبت کنید: Batches، SetPass Calls، instanced batches، visible renderers، triangles، vertices، overdraw و shadow casters. پس از آن برای هر Tier سقف مجزا تعیین شود. هیچ بهینه‌سازی با کاهش کیفیت silhouette، سایه تماس یا خوانایی مسیر پذیرفته نیست.

### 2.4 Terrain و پراکندگی
برای height field با گام نمونه `Δx=Δz=1m`:
- `p = ∂h/∂x`، `q = ∂h/∂z`
- `slope = atan(sqrt(p²+q²))`
- `curvature` از مشتق دوم مرکزی با مرزهای کنترل‌شده محاسبه شود.
- Histogram شیب با binهای 0–5، 5–10، 10–20، 20–30 و >30 درجه، به تفکیک Biome خروجی داده شود.
- نقاط NaN/Inf، پله‌های ارتفاع غیرطبیعی، hole و spike با threshold مبتنی بر داده واقعی گزارش شوند.
- Walkability با پارامترهای واقعی NavMeshAgent و collider clearance ارزیابی شود، نه فقط ماسک شیب.

### 2.5 LOS و پوشش
برای مسیرهای حیاتی، از نقاط نمونه در ارتفاع چشم بازیکن و NPC استفاده شود. هر segment باید با physics raycast و همان collision layerهای gameplay بررسی شود. معیارها:
- درصد مسیر exposed، تعداد breakهای دید، طول بیشینه segment بدون cover؛
- تعداد مسیرهای مستقل بین POIهای حیاتی؛
- امکان دور زدن/فرار و برگشت؛
- عدم استفاده از foliage visual-only به‌عنوان cover فیزیکی مگر آنکه طراحی gameplay صریحاً چنین قراردادی داشته باشد.

---

## 3. معماری Quality Tiers

Quality Tier باید تنظیمات را از یک منبع واحد و قابل آزمون اعمال کند؛ از پراکندگی شرط‌های سخت‌کدشده در سیستم‌های مستقل اجتناب شود. تنظیمات باید در `GameSettingsService`/قرارداد گرافیک موجود ادغام شوند و مالک Save دیگری نسازند.

| قابلیت | Minimum | Mid | High |
|---|---|---|---|
| Resolution Scale | پویا/پایین‌تر با حداقل خوانایی UI | نزدیک Native | Native؛ upscale فقط در صورت پشتیبانی و سنجش |
| HDR | فقط اگر sky/volume path بدون هزینه نامتناسب قابل استفاده باشد؛ در غیر این صورت fallback معتبر | فعال در صورت قبولی GPU | فعال |
| Depth Texture | فقط برای effectهای ضروری؛ مسیر جایگزین برای fog/occlusion | فعال | فعال |
| SSAO | خاموش یا half-resolution/کم‌نمونه، در صورت وجود fallback | کم‌هزینه | کیفیت بالاتر با محدودیت radius |
| Raymarched Fog | خاموش یا جایگزین ساده‌تر | فعال با scale کنترل‌شده | کیفیت کامل، همچنان محدود به حجم محلی |
| Planar Reflection | خاموش | نزدیک‌میدان، throttled | نزدیک‌میدان با resolution بالاتر |
| Motion Blur | خاموش | اختیاری و event-gated | اختیاری، هرگز روی کنترل/هدف‌گیری مزاحم نباشد |
| Shadow | کوتاه‌برد، cascade کمتر، رزولوشن پایین‌تر | متوسط | بالاتر با shadow caster culling |
| Foliage | billboard زودتر، understory محدود | LOD crossfade | LOD crossfade و density authored |
| Particles | تعداد/overdraw پایین | متوسط | authored maximum |
| MSAA | A/B؛ لااقل لاگ سخت‌افزاری | A/B | A/B |
| Texture compression | ETC2 fallback سازگار؛ ASTC در دستگاه‌های تأییدشده | ASTC مناسب | ASTC کیفیت بالاتر در صورت پشتیبانی |

قواعد:
1. Bootstrapper فعلی ابتدا باید pipeline asset و Renderer معتبر را بسازد/تأیید کند؛ قابلیت ناسازگار نباید silently enable شود.
2. HDR/Post-processing را global خاموش نکنید؛ ابتدا وابستگی‌های Sky RGBAHalf، Depth, PostProcessData و Volumeها بررسی شوند.
3. هر Tier باید با تست تصویری ثابت (camera markers یکسان، exposure ثابت، device resolution ثابت) مقایسه شود.
4. Dynamic resolution فقط پس از baseline ثابت و ثبت render scale min/max فعال شود.
5. هر effect باید دارای graceful fallback و owner مشخص باشد.

---

## 4. Work Breakdown Structure — ترتیب اجرایی اجباری

### W0 — Reproducible Baseline و رفع CI
**اولویت: P0 | خروجی: یک commit قابل checkout و قابل تست**

کارها:
1. LFS pointerهای خراب را با manifest و SHA-256 تطبیق دهید؛ منبع اصلی binary را بازیابی کنید یا pointer غیرقابل بازیابی را پس از بررسی مالکیت و وابستگی اصلاح کنید. فایل binary جایگزین حدسی وارد نشود.
2. GitHub Actions را روی commit جدید اجرا کنید؛ مطمئن شوید checkout کامل قبل از اجرای تست‌ها موفق است.
3. پروژه را با Unity 6000.7.1f1 باز کنید؛ Package Manager resolve را انجام دهد و `packages-lock.json` واقعی تولید شود. lock را دستی ننویسید.
4. `ProjectSettings.asset` و تنظیمات واقعی Editor از طریق Unity ذخیره شوند؛ تنظیم ساختگی/دستی که Editor تولید نکرده باشد پذیرفته نیست.
5. Unity license runner را برای CI فعال کنید؛ اگر امکان ندارد، gateها صریحاً skipped بمانند و status همچنان Not verified ثبت شود.
6. baseline دقیق main و تمام PRهای باز مرتبط را ثبت کنید. PR #126 تا merge جداگانه بماند.

قبولی:
- Clean checkout بدون LFS 404.
- Repository validators + Python tests + Roslyn روی همان SHA سبز.
- Unity clean import و semantic compile موفق.
- تعداد sceneهای canonical و enabled build entries برابر انتظار repository.
- هیچ Save/Mission/Objective/GUID تغییر ناخواسته ندارد.

### W1 — World Data & Terrain Integrity
**اولویت: P0 | وابستگی: W0**

کارها:
1. اجرای builder روی Scene کپی/branch و ثبت TerrainData.
2. Export CSV/JSON از size، resolution، height range، alphamap، layers، holes، tree instances و world bounds.
3. تطبیق origin/rotation با Master Map؛ آزمون چند landmark با مختصات شناخته‌شده.
4. محاسبه slope/curvature، drainage proxy و height discontinuity.
5. محاسبه توزیع nearest-neighbour درخت و canopy union coverage به تفکیک Biome.
6. کنترل Terrain holes، overlap با legacy floor و مرز coast/water/river.
7. ساخت گزارش machine-readable با commit، timestamp، seed و hash ورودی.

قبولی:
- Terrain اسمی 1,024 × 1,024m و heightmap 1,025 × 1,025 مطابق Builder.
- پنج TerrainLayer مورد انتظار به material maps صحیح متصل‌اند.
- origin/landmarks با Master Map تطبیق دارند.
- هیچ NaN/Inf یا height spike خارج از tolerance تعریف‌شده باقی نمانده.
- اعداد درخت، prototype، billboard و canopy به‌صورت مجزا گزارش شده‌اند؛ هیچ عدد تقریبی به‌عنوان runtime truth منتشر نشده.

### W2 — Material, Color & Lighting Validation
**اولویت: P0 | وابستگی: W1**

کارها:
1. فهرست تکسچرها را با نقش رنگی مشخص کنید: BaseColor=sRGB؛ Normal/Mask/AO/Height=Linear مگر قرارداد asset صریحاً چیز دیگری بگوید.
2. Channel packing ماسک را با Shader مصرف‌کننده تطبیق دهید؛ در قرارداد فعلی generator: R=Metallic، G=AO، B=Height، A=Smoothness.
3. Roughness و Smoothness را دوباره‌کاری نکنید: `Roughness=1-Smoothness`.
4. normal map orientation، tangent basis، mipmaps، wrap mode و compression را روی نمونه‌های سنگ، چوب، فلز، خاک و برگ تست کنید.
5. ثبت کنید: Player Color Space، URP Tonemapping، White Balance، Exposure، sky intensity و display output. ACES tonemapping را با ACEScg اشتباه نگیرید.
6. Color chart و material spheres با نور ثابت بسازید؛ albedo clipping، crushed blacks، specular aliasing و normal seams بررسی شوند.
7. SkinSSS فقط روی materialهای تأییدشده actor اجرا شود؛ pore، micro-roughness، redness، blemish و انتقال نور زیرپوستی باید طبیعی و کم‌اغراق باشند. این مسیر نباید به foliage/cloth تعمیم داده شود.

قبولی:
- texture import settings در گزارش قابل ممیزی‌اند.
- هیچ BaseColor به‌اشتباه Linear یا Normal/Mask به‌اشتباه sRGB وارد نشده.
- seams و tangent errors در تست نمونه مشاهده نشوند.
- ظاهر روز ابری Red Bay در تمام Tierها خوانا و از نظر exposure قابل مقایسه باشد.

### W3 — Navigation, Collision, Traversal & LOS
**اولویت: P0 | وابستگی: W1**

کارها:
1. پارامترهای واقعی Player capsule و NavMeshAgentها را از source استخراج و در گزارش ثبت کنید.
2. colliderهای ساختمان، کف، پله، سنگ، تنه و موانع gameplay را audit کنید؛ foliage visual-only را cover فیزیکی نشمارید.
3. NavMesh islands، disconnected components، narrow corridors، clearance و slope limits را اندازه‌گیری کنید.
4. traversal route برای هر POI را در هر دو جهت اجرا کنید؛ cave entry/exit، Annex openings، river crossing و ridge access شامل باشند.
5. OffMeshLink فقط برای شکاف واقعی و با animation/interaction قابل اجرا اضافه شود؛ لینک تزئینی یا مسیر teleport پنهان ممنوع.
6. LOS را با physics raycasts و gameplay masks بسنجید؛ testهای cover-to-cover و flanking داشته باشید.
7. تست softlock: بازیکن نتواند به ناحیه خارج از بازگشت یا مسیر objective وارد شود؛ مسیر برگشت و fail-safe تعریف شود.

قبولی:
- هیچ مقصد اجباری mission به island غیرقابل دسترس وصل نباشد.
- هر مسیر حیاتی حداقل یک مسیر traversal معتبر داشته باشد؛ مسیرهای اختیاری باید مشخص شوند.
- cave از دو سمت موردنیاز قابل عبور باشد؛ collision و NavMesh با سطح بصری همخوان باشند.
- NPC از مانع فیزیکی عبور نکند و LOS با مه به‌صورت غیرمنصفانه دیوار نامرئی نسازد.

### W4 — Rendering & Mobile Performance
**اولویت: P1 | وابستگی: W0–W3**

کارها:
1. Unity Frame Debugger و Profiler baseline را در سه route ثابت (coast, forest, outpost/river) ثبت کنید.
2. CPU/GPU bottleneck را تفکیک کنید؛ SRP Batcher و GPU Instancing فقط در material/property قراردادهای سازگار فعال شوند.
3. LODGroup transitions را با screen-relative height و hysteresis تنظیم کنید؛ pop/crossfade در مسیر دوربین ثابت QA شود.
4. HLOD/sector combine برای detailها، نه برای actor، interactable یا اجسام دارای state مستقل.
5. Occlusion Culling فقط پس از بررسی هزینه bake و false occlusion؛ در فضای جنگل پرتراکم ممکن است سود آن کم باشد.
6. سایه‌ها را بر اساس gameplay relevance و distance budget محدود کنید؛ hero silhouettes و contact grounding حفظ شوند.
7. Fog، planar reflection، light shafts، SSAO، particles و water را با GPU timing و overdraw بررسی کنید.
8. Texture residency و ASTC/ETC2 format را روی GPU واقعی بررسی کنید؛ ASTC را صرفاً از روی vendor family تضمین‌شده فرض نکنید.
9. Adaptive Performance/thermal response فقط از API/package پشتیبانی‌شده و با fallback استفاده شود؛ تغییرات کیفیت باید hysteresis داشته باشند تا نوسان مداوم رخ ندهد.

قبولی:
- Minimum device: p95 ≤ 33.33 ms در route gameplay و تست پایدار 20 دقیقه‌ای.
- Mid/High: targetهای جدول 2.1 با گزارش واقعی.
- بدون crash، thermal shutdown، allocation spike تکرارشونده یا texture fallback غیرمنتظره.
- قبل/بعد برای GPU ms، CPU ms، batches, SetPass, triangles, overdraw و memory peak منتشر شود.

### W5 — Audio Spatialization & Mix
**اولویت: P2 | وابستگی: W1/W3**

کارها:
1. دسته‌های صوتی Coast, Forest, River/Cave, Outpost و Ridge را به AudioMixer snapshot/zone مالکیت‌دار متصل کنید.
2. هر loop دارای fade-in، steady state، random modulation محدود و fade-out/crossfade باشد؛ loop point بدون click.
3. AudioSource spatialBlend، min/max distance، rolloff curve، doppler و spread را برای هر family ثبت کنید.
4. Occlusion با raycastهای throttled و محدودشده به listener/source؛ چند ray فقط برای موانع بزرگ/پوشش پیچیده، نه یک raycast بی‌نهایت برای هر منبع در هر frame.
5. Reverb zone cave/interior با send محدود و transition نرم.
6. gunshot/footstep/metal impacts با transient، tail و distance filtering متفاوت؛ از بلندشدن غیرواقعبینانه صدای دور جلوگیری شود.
7. اندازه‌گیری SPL-relative/dBFS در نقطه مرجع و تست شنیداری با headphones و بلندگوی گوشی.

قبولی:
- هیچ click/pop در loop transition وجود ندارد.
- occlusion در حضور مانع سطح دریافت‌شده را به‌صورت قابل اندازه‌گیری کاهش می‌دهد.
- attenuation بین نقاط تست monotonic و مطابق curve است.
- صدای مأموریت و UI در تمام snapshotها قابل شنیدن و بدون clipping است.

### W6 — UI Accessibility & Navigation Readability
**اولویت: P2 | وابستگی: W2/W4**

کارها:
1. متن معمولی contrast ≥4.5:1؛ متن بزرگ ≥3:1؛ کنترل‌ها و نشانه‌های غیرمتنی حیاتی حداقل 3:1 به‌عنوان baseline.
2. color-blind simulation برای protan/deutan/tritan؛ رنگ تنها حامل objective/alert نباشد.
3. icon shape، pattern، label و outline مکمل رنگ باشند.
4. هدف/مسیر روی ساحل، جنگل، مه و شب تست شود؛ contrast در پس‌زمینه پویا از بین نرود.
5. safe area، touch target، font scaling و خوانایی روی رزولوشن پایین بررسی شود.

قبولی:
- تمام objectiveها بدون تشخیص رنگ به‌تنهایی قابل فهم باشند.
- HUD در هر Tier و نسبت تصویر پشتیبانی‌شده clip نشود.
- کنتراست اندازه‌گیری‌شده برای حالت‌های عادی و accessibility ثبت شود.

### W7 — Integration, Regression & Release Evidence
**اولویت: P0 برای هر انتشار | وابستگی: W0–W6**

کارها:
1. Test matrix از mission 01-01، 01-02 و 01-03؛ حفظ Mission/Objective/Save IDs.
2. Save/load، pause/resume، death/checkpoint، scene transition و Android lifecycle.
3. gameplay regression برای weapon/audio, enemy perception, Echo Trace, environmental weather و campaign progression.
4. Android ARM64 IL2CPP development build و smoke test روی Minimum و Mid-tier.
5. ذخیره artifactهای CI، Editor.log، test results، APK hash، Profiler captures، Memory snapshots و تصاویر route ثابت.
6. تولید Release Evidence Report با commit SHA، device model، OS، GPU/API، resolution، thermal state، test duration و PASS/FAIL.

قبولی:
- تمام gateهای اجباری روی همان commit PASS شده باشند.
- هیچ نتیجه تاریخی یا branch دیگر به commit جدید نسبت داده نشود.
- موارد skipped به‌صراحت Not verified باقی بمانند.

---

## 5. ماتریس تست و artifactهای الزامی

| شناسه | تست | ورودی | Artifact |
|---|---|---|---|
| RB-001 | Clean checkout/LFS | commit SHA | checkout log + LFS manifest/hash |
| RB-002 | Unity package resolve | Unity 6000.7.1f1 | packages-lock.json + Editor.log |
| RB-003 | Terrain integrity | Chapter01 scene | Terrain JSON/CSV + heatmaps |
| RB-004 | Material import contract | all Red Bay maps | texture audit CSV |
| RB-005 | NavMesh connectivity | all required POIs | component report + traversal video |
| RB-006 | Collision/LOS | player/NPC masks | automated test results |
| RB-007 | Rendering baseline | fixed cameras/routes | Profiler + Frame Debugger captures |
| RB-008 | Thermal soak | 20-minute route | frame-time/thermal CSV |
| RB-009 | Memory/lifecycle | launch/transition/pause/resume | Memory Profiler + Android logcat |
| RB-010 | Spatial audio | fixed listener/source points | attenuation table + listening notes |
| RB-011 | Accessibility | HUD + world markers | contrast report + simulation screenshots |
| RB-012 | Campaign regression | 01-01/02/03 | EditMode/PlayMode results + save diff |

تمام artifactها باید به commit SHA متصل شوند. فایل‌های حجیم capture به‌صورت artifact در CI نگهداری شوند؛ binaryهای حجیم و غیرقابل diff بدون ضرورت به Git اضافه نشوند.

---

## 6. ریسک‌ها و کنترل تغییر

| ریسک | احتمال/اثر | کنترل |
|---|---|---|
| LFS object missing | بالا/بحرانی برای CI | W0 blocker؛ checksum و provenance |
| Unity project settings ناقص | بالا/بالا | تولید فقط با Editor نسخه pinned |
| تغییر global URP باعث شکستن Fog/SSAO/Sky | متوسط/بالا | capability matrix و regression camera tests |
| Terrain rebuild حذف محتوای دستی | متوسط/بحرانی | branch/scene copy، backup و confirmation guard |
| NavMesh source اشتباه یا LOD1 overlap | متوسط/بالا | source audit و Editor bake verification |
| بیش‌بهینه‌سازی برای یک GPU | متوسط/بالا | Minimum/Mid/High device matrix |
| صوت بدون مجوز یا payload غایب | متوسط/بالا | provenance/license manifest پیش از import |
| عددهای تقریبی به‌عنوان واقعیت | بالا/متوسط | machine-readable telemetry و evidence label |

**قانون تغییر:** هر PR فقط یک work package اصلی را پیاده کند؛ قبل/بعد و testهای مرتبط را در همان PR بیاورد؛ تغییرات runtime و سند status جداگانه و قابل ردیابی باشند. هیچ PR نباید صرفاً با static string checks به‌عنوان Unity-verified معرفی شود.

---

## 7. توالی اجرا و Definition of Done

ترتیب غیرقابل جابه‌جایی: **W0 → W1 → W2 → W3 → W4 → W5/W6 → W7**. W5 و W6 می‌توانند پس از تثبیت قراردادهای W2/W3 موازی شوند، اما انتشار بدون W7 مجاز نیست.

هر Work Package باید این اقلام را داشته باشد:
- baseline commit و محدوده فایل‌ها؛
- تغییرات source/documentation؛
- تست‌های مثبت و منفی؛
- گزارش قبل/بعد و محدودیت‌های اعتبار؛
- ریسک rollback؛
- معیار پذیرش عددی؛
- وضعیت شواهد: Authored / Source / Static / Unity / Device.

**Definition of Done برای Red Bay vertical slice:** Terrain/biomes/landmarks در Unity ساخته و بازبینی شده‌اند؛ مسیرهای ضروری و collision/navmesh روی زمین واقعی تست شده‌اند؛ آب‌وهوا با ادراک دشمن منطبق است؛ مواد و نور در سه Tier خوانا هستند؛ مأموریت‌های 01-01 تا 01-03 بدون regression اجرا می‌شوند؛ صدا و UI قابل استفاده‌اند؛ و حداقل یک Minimum و یک Mid-tier Android device دارای گزارش frame-time، memory، thermal و lifecycle است.

تا تحقق این شرایط، وضعیت پروژه «پایه مهندسی و سیستم‌های منبع پیاده‌سازی‌شده، در انتظار اعتبارسنجی Unity و دستگاه» است؛ نه Android-ready یا AAA-complete.

---

## 8. اسناد مرجع داخل مخزن
- `Documentation/PROJECT_STATUS_2026-12-28.md`
- `Documentation/PRODUCTION_READINESS_GATES.md`
- `Documentation/RED_BAY_OPEN_WORLD.md`
- `Documentation/RED_BAY_WORLD_PRODUCTION_SPEC.md`
- `Documentation/RED_BAY_ENVIRONMENTAL_AI_FRAMEWORK_FA.md`
- `Documentation/Reports/MAIN_BRANCH_RELIABILITY_REPAIR_2026-12-27.md`
- `Documentation/RED_BAY_CHAPTER01_MASTER_MAP_V2.md`
- `Documentation/Production/RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json`
