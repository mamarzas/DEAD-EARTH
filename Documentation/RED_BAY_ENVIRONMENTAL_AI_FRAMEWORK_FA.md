# DEAD-EARTH — چارچوب واقع‌گرایی محیطی و هوش محیطی Red Bay

**وضعیت:** پیاده‌سازی کد در شاخه Feature انجام شده؛ ساخت خروجی‌های Editor، اجرای Unity، Play Mode، تأیید بصری و پروفایل Android هنوز باید اجرا شوند.  
**شاخه:** `feature/red-bay-environment-ai-framework`  
**موتور:** Unity 6000.7.1f1  
**Render Pipeline:** URP 17.7.0  
**جهت محصول:** بازی بقا سوم‌شخص، آفلاین، Android  
**دامنه:** Chapter 01 — Red Bay، Terrain پیوسته 1024 × 1024 متر

---

## 0. زیرساخت Render Pipeline پروژه

در مخزن، پکیج `com.unity.render-pipelines.universal` نسخه 17.7.0 وجود دارد، اما فایل‌های استاندارد `ProjectSettings/GraphicsSettings.asset` و `ProjectSettings/QualitySettings.asset` در شاخه اصلی/Feature موجود نیستند. وجود پکیج به‌تنهایی به معنای فعال‌بودن URP نیست؛ بدون Pipeline Asset فعال، Shaderهای URP، Volumeها، Camera Depth و Render Requestها تضمین نمی‌شوند.

برای رفع این شکاف، `DeadEarthUrpProjectBootstrapper` اضافه شده است. این ابزار دو Asset می‌سازد:
- `Assets/Settings/Rendering/DEAD_EARTH_UniversalRenderer.asset`
- `Assets/Settings/Rendering/DEAD_EARTH_UniversalPipeline.asset`

سپس URP را به‌عنوان Graphics Default فعال می‌کند و تنظیم‌های لازم برای این سیستم را اعمال می‌کند: HDR، Camera Depth Texture، SRP Batcher، بدون MSAA اضافی، 2 Shadow Cascade، فاصله Shadow برابر 95 متر، Shadow Map اصلی 2048، و دو Light اضافی. Main Light Shadows و Soft Shadows نیز در serialized backing fields فعال می‌شوند. همچنین `UniversalRendererData.postProcessData` به Asset رسمی `Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset` متصل می‌شود؛ ساخت Renderer بدون این مرجع، Post Processing را غیرفعال می‌کند و Volumeهای Color Grading، Motion Blur، Vignette و SSAO عملاً اجرا نمی‌شوند. Bootstrapper در نبود این Asset عملیات را متوقف می‌کند.

فرمان:
**DEAD-EARTH → Rendering → Create + Assign URP Project Pipeline**

این فرمان به‌صورت بی‌صدا HDRP یا SRP دیگری را جایگزین نمی‌کند. اگر Pipeline غیر URP فعال باشد، عملیات متوقف می‌شود. در صورت نبود Pipeline، پیش از ساخت Assetها تأیید صریح می‌گیرد. Builder جهان Red Bay نیز پیش از عملیات تخریبی، وجود URP فعال و قابلیت‌های ضروری آن را کنترل می‌کند. در نتیجه اگر تنظیمات لازم نباشند، پروژه با چندین Shader/Volume غیرفعال وارد ساخت نیمه‌کاره نمی‌شود.

## 1. هدف و مرز معماری

این چارچوب، گرافیک محیطی، شرایط جوی، واکنش سطوح، اتمسفر، پوشش گیاهی و منطق ادراکی دشمن را به یک مسیر داده مشترک متصل می‌کند. افکت‌ها نباید هرکدام ساعت، وضعیت هوا یا منبع تصمیم‌گیری جداگانه داشته باشند.

سیستم جدید شامل دو بخش متمایز است:

1. **Environmental Utility AI:** یک عامل هوشمند محلی، قطعی و آفلاین که از موقعیت بازیکن، ساعت جهان، شدت بارش/مه، رویدادهای صوتی معتبر و رویدادهای عمومی CampaignDirector برای انتخاب پروفایل محیطی استفاده می‌کند.
2. **Environmental Presentation Stack:** اجزای URP، Shader، Particle، نور، Skybox و Reflection که خروجی عامل را به تصویر و صدای محیط تبدیل می‌کنند.

این سیستم از مدل زبانی ابری، API خارجی یا اتصال شبکه استفاده نمی‌کند. این تصمیم عمدی است: بازی باید کاملاً آفلاین اجرا شود، خروجی برای ورودی یکسان قابل‌بازتولید باشد و هزینه پردازشی در کنترل پروژه باقی بماند. نام AI در این سند به معنای Utility-Based Game AI است، نه ادعای استفاده از یک مدل مولد یا یادگیری عمیق آموزش‌دیده.

**مرز مالکیت:** این عامل حق تغییر Objective، انتخاب‌های داستانی، پایان‌بندی، Save یا Campaign Progress را ندارد. `CampaignDirector` همچنان تنها مرجع پیشرفت کمپین است. رویدادهای کمپین فقط به‌عنوان سیگنال نمایشی و فشار روایی مصرف می‌شوند.

---

## 2. منبع داده و قراردادهای پایدار

| ورودی | منبع معتبر | کاربرد |
|---|---|---|
| موقعیت بازیکن | Transform بازیکن؛ fallback دوربین اصلی فقط برای بازیابی مرجع | تعیین Biome فعال |
| ساعت جهان | `DayNightCycle.TimeOfDay` | نور روز، مه ساحلی و افق |
| بارش/رطوبت/باد | وضعیت داخلی Environmental Director | تصمیم و پاسخ پیوسته |
| رخدادهای صوتی | `AcousticStimulusBus.Emitted` | آشفتگی محیط، کاهش فعالیت حیات‌وحش |
| تغییر مأموریت | `CampaignDirector.MissionChanged` | تغییر تدریجی فشار محیطی |
| تکمیل هدف | `CampaignDirector.ObjectiveCompleted` | pulse محدود برای تشدید/آرامش صحنه |
| انتخاب روایی | `CampaignDirector.ChoiceResolved` | پاسخ اتمسفری کوچک، بدون تغییر نتیجه انتخاب |
| پایان مرحله | `CampaignDirector.EndingResolved` | fade نمایشی پایان مرحله |

شناسه‌های Mission، Objective، Evidence، Actor، Save و GUIDهای موجود تغییر نمی‌کنند. هیچ سرویس موازی برای Campaign، Save یا Inventory ایجاد نشده است.

---

**یکپارچگی Fog و Perception:** `RedBayEnvironmentalDirector` تنها مرجع `currentFog` است. `RedBayWeatherController` همان چگالی را بدون oscillator ثانویه به `RenderSettings.fogDensity` می‌فرستد؛ `GetVisibilityMultiplier` نیز از همان `currentFog/currentRain` استفاده می‌کند. این قرارداد مانع اختلاف میان مه قابل‌مشاهده و برد دید دشمن می‌شود.

## 3. Utility AI و منطق تصمیم

### 3.1 نواحی محیطی

`RedBayEnvironmentalZone` شش ناحیه دارد:

- Coast
- Forest
- Outpost
- River
- Cave
- Ridge

مرزبندی از مختصات محلی نقشه فعلی Red Bay استفاده می‌کند. این منطق به داده‌های مخفی مأموریت وابسته نیست.

### 3.2 پروفایل‌های آب‌وهوا

`RedBayWeatherPattern` پنج الگوی اصلی دارد:

| پروفایل | بارش اولیه | مه اولیه | باد اولیه | کاربرد |
|---|---:|---:|---:|---|
| CoastalOvercast | 0.24 | 0.0043 | 0.34 | پوشش ابری ساحل |
| SeaMist | 0.08 | 0.0076 | 0.48 | رطوبت/مه نزدیک ساحل |
| ForestDrizzle | 0.66 | 0.0064 | 0.29 | باران ریز جنگل |
| ValleyFog | 0.16 | 0.0094 | 0.19 | مه دره و رودخانه |
| PostStorm | 0.035 | 0.0047 | 0.54 | هوای پس از طوفان |

مقادیر بارش، باد و رطوبت نرمال‌شده‌اند؛ مقدار مه، چگالی RenderSettings است. این‌ها پروفایل آغازین برای Art Direction هستند و پس از مشاهده در Unity باید تنظیم شوند.

### 3.3 تابع امتیاز

هر پروفایل بر اساس تناسب ناحیه، زمان، فشار روایی، رطوبت فعلی و تداوم الگوی موجود امتیاز می‌گیرد:

[
U(p,z,t,n,w)=A(p,z)+T(p,t)+N(p,n)+W(p,w)+H(p,p_{current})+epsilon
]

- (A): تناسب پروفایل با Biome
- (T): سازگاری با زمان روز
- (N): فشار روایی دریافت‌شده از رویدادهای عمومی کمپین
- (W): پاسخ به رطوبت سطح و جلوگیری از بارش تکراری ناموجه
- (H): پاداش ماندگاری برای جلوگیری از نوسان مداوم
- (epsilon): tie-breaker کوچک و deterministic بر پایه Seed

عامل هر 5 ثانیه تصمیم می‌گیرد؛ اما تغییر الگو فقط پس از حداقل زمان ماندگاری و عبور اختلاف امتیاز از آستانه hysteresis اعمال می‌شود. خروجی Cloud و Daylight علاوه بر مه، نور حجمی و Color Grading، Tint و Exposure متریال HDR Skybox runtime را نیز به‌صورت نرم تعدیل می‌کند؛ خود Cubemap در زمان بازی دوباره ساخته نمی‌شود. در نتیجه ابر، مه و بارش با هر تغییر کوچک داده، بین حالت‌ها پرش نمی‌کنند.

### 3.4 حافظه رخدادهای صوتی

حافظه صوتی یک ring buffer ثابت با ظرفیت 16 رکورد است. هر رکورد شامل موقعیت، شعاع، زمان و انرژی تقریبی محرک است. عمر مفید حافظه محدود و با تابع نمایی کاهش می‌یابد:

[
E(t)=E_0 cdot P(d) cdot e^{-t/	au}
]

این حافظه مستقیماً امتیاز الگوی هوا را تغییر نمی‌دهد؛ برای محاسبه آشفتگی محیطی، کاهش فعالیت بصری حیات‌وحش/ذرات جنگل و پاسخ بصری محدود استفاده می‌شود. امتیازدهی الگوی آب‌وهوا از Biome، ساعت، فشار روایی، رطوبت و تداوم الگوی فعلی استفاده می‌کند. عامل به مختصات مخفی دشمن یا Objectiveهای کشف‌نشده دسترسی ندارد.

---

## 4. پیوند AI به ادراک دشمن

`EnemyCombatBrain` همچنان مالک ماشین حالت، دید، حافظه شواهد، شنیدن، جست‌وجو، درگیری و تصمیم تاکتیکی دشمن است.

تغییر جدید فقط ضریب دید مؤثر را از وضعیت مه و باران دریافت می‌کند:

[
R_{effective}=R_{base}cdot M_{consequence}cdot M_{atmosphere}
]

ضریب جو از تابع محدود و finite-safe محاسبه می‌شود. در هوای صاف مقدار آن 1 است؛ در باران/مه شدید کاهش می‌یابد اما پایین‌تر از 0.62 نمی‌رود. Cave و Ridge تعدیل جداگانه دارند تا جریمه جوی با محدودیت هندسی آن مناطق بیش از حد جمع نشود.

این ضریب:
- دیوار، درخت یا مانع را حذف نمی‌کند؛
- Line of Sight را دور نمی‌زند؛
- FOV را مخفیانه تغییر نمی‌دهد؛
- مختصات زنده بازیکن را به دشمنی که او را نمی‌بیند نمی‌دهد؛
- حافظه آخرین موقعیت مشاهده‌شده را بازنویسی نمی‌کند.

هدف این است که دید AI با مه و بارانی که بازیکن واقعاً می‌بیند سازگار باشد، نه اینکه آب‌وهوا به دیوار نامرئی AI تبدیل شود.

---

## 5. PBR، نویز و متریال

مولد فعلی `RedBaySurfaceTextureGenerator` مرجع تولید Procedural PBR باقی می‌ماند. این تغییر یک مولد رقیب با GUIDها و قراردادهای متفاوت ایجاد نمی‌کند.

مولد فعلی از Periodic Value Noise، FBM چند Octave، Domain Warping و مشتق مرکزی Wrapped برای Normal استفاده می‌کند. مجموعه خروجی آن شامل Base Color، Tangent Normal، Packed Mask و AO مستقل است.

### کانال‌های Mask

| کانال | داده |
|---|---|
| R | Metallic |
| G | Ambient Occlusion |
| B | Height |
| A | Smoothness |

برای Roughness از قرارداد معکوس استفاده می‌شود:

[
Roughness=1-Smoothness
]

نقشه‌های Normal و Mask باید Linear وارد شوند؛ Base Color با sRGB؛ همه نقشه‌های مورد استفاده در Terrain باید Mipmap، فشرده‌سازی و تنظیمات Repeat/Trilinear مناسب داشته باشند.

### پاسخ رطوبت

`RealityImperfectionController` پارامترهای global موجود `_RealityRain`، `_RealityWetness`، `_RealityWind` و `_RealityWindDirection` را دریافت می‌کند. بدین ترتیب رطوبت در زمان اجرا به‌جای تولید Texture جدید، به مواد پشتیبانی‌کننده این قرارداد Shader منتقل می‌شود.

افزایش Wetness باید به‌تدریج انجام شود و خشک‌شدن آهسته‌تر از خیس‌شدن باشد. عامل، تغییر را در هر Renderer جداگانه اعمال نمی‌کند و برای هر فریم Texture تولید نمی‌کند.

---

## 6. آسمان HDR و نور محیط

Editor Builder یک Cubemap از نوع RGBAHalf با وضوح 128 پیکسل در هر Face تولید می‌کند. توزیع رنگ آن شامل:
- گرادیان افق تا Zenith،
- ابرهای چندمقیاسی،
- هاله و قرص خورشید نرم،
- افق تاریک‌تر برای Silhouette جنگل،
- Mipmap برای نمونه‌برداری دوردست.

این یک **HDR Sky پروسیجرال** است؛ تصویر عکاسی‌شده HDRI از یک مکان واقعی نیست. برای نسخه هنری نهایی می‌توان آن را با HDRI دارای منشأ و مجوز ثبت‌شده جایگزین کرد، بدون تغییر قرارداد Skybox.

---

## 7. Soft Shadows و Color Grading

نور Directional موجود در زمان نصب به Soft Shadows تنظیم می‌شود؛ Shadow Strength، Bias و Normal Bias مقدار اولیه کنترل‌شده دارند.

پروفایل URP شامل:
- Color Adjustments
- White Balance
- ACES Tonemapping
- CameraOnly Motion Blur
- Vignette

Motion Blur در حالت عادی صفر/خاموش می‌ماند و فقط با سرعت بازیکن یا pulse رویدادهای روایی به مقدار محدود می‌رسد. این افکت نباید وضوح هدف و مسیر را در حالت عادی کاهش دهد.

Color Grading در runtime روی Volume Profile clone اعمال می‌شود؛ Asset اصلی Volume در پروژه به‌صورت مستقیم تغییر نمی‌کند.

---

## 8. Planar Reflection آب

`RedBayPlanarReflection` فقط برای محدوده نزدیک دو سطح دریای جنوبی و غربی نصب می‌شود.

مشخصات آغازین:
- Reflection Resolution: 384، با سقف 256 برای دستگاه کم‌حافظه؛
- به‌روزرسانی هر 5 فریم؛
- فاصله فعال‌سازی: 95 متر؛
- Culling آب برای جلوگیری از بازتاب خود آب؛
- Oblique Clip Plane؛
- بازگردانی `GL.invertCulling` با `finally`;
- Texture بدون Mipmap و فیلتر Bilinear.

Reflection فقط برای دو سطح Sea Shelf با صفحه افقی Y=1.75m فعال است. رودخانه روی Terrain ارتفاع متغیر دارد؛ بنابراین بازتاب با یک صفحه ثابت برای آن از نظر هندسی نادرست است و Reflection Factor رودخانه عمداً صفر می‌ماند تا تصویر Reflection دریای دوردست روی سطح رودخانه کشیده نشود. رودخانه از Fresnel و رنگ/موج متریال آب استفاده می‌کند. این سیستم برای کل آب یک کیلومترمربعی رندر کامل انجام نمی‌دهد. بازتاب Planar در Unity باید در Scene و Device واقعاً بررسی شود؛ UV، Y-flip، clipping و هزینه GPU ممکن است به تنظیم نیاز داشته باشند.

---

## 9. پوشش گیاهی و Transmission

Shader اختصاصی `DeadEarth/RedBay/FoliageTransmission` برای تاج درختان:
- Wind displacement مبتنی بر جهت/شدت باد،
- Back-light transmission محدود،
- ShadowCaster pass هم‌راستا با جابه‌جایی باد،
- instancing-compatible properties

را فراهم می‌کند.

این یک **تقریب سبک Transmission برای برگ‌ها** است، نه SSS کامل پوست یا جایگزین سیستم Skin Shading. گیاهان در نور پشت باید اندکی نور عبوری داشته باشند، اما نباید مانند پلاستیک یا شیشه بدرخشند.

---

## 10. Volumetric Lighting و Fog حجمی محلی

این بخش اکنون دو سیستم مکمل دارد؛ نباید آن‌ها را یک افکت واحد فرض کنیم.

### 10.1 Local Light Shafts

Shader `DeadEarth/RedBay/VolumetricShaft` چهار پرتو مخروطی محدود برای شکاف تاج درختان و نقاط مشخص دره ایجاد می‌کند. این قسمت یک **Light Shaft Approximation** است: Fade شعاعی/محوری، نویز نرم، چگالی مه، پوشش ابر و نور روز را مصرف می‌کند.

### 10.2 Depth-Clipped Local Raymarched Fog

Shader جدید `DeadEarth/RedBay/LocalVolumetricFog` روی سه Volume Proxy محلی اجرا می‌شود:

- Hyrcanian Forest Hollow
- Flooded River Bend
- Black Pine Ridge Cloud

برای هر پیکسل، پرتو دوربین با جعبه حجم برخورد داده می‌شود. مسیر در مرز حجم شروع و در عمق اولین سطح opaque متوقف می‌شود. سپس 8 گام ثابت برای محاسبه چگالی، افت ارتفاعی، نویز پیوسته، انتقال نور و پراکندگی انجام می‌شود:

[
T_{i+1}=T_i e^{-\sigma_i \Delta s}
]

[
L_{i+1}=L_i+T_i(1-e^{-\sigma_i\Delta s})C_i
]

که در آن (T) انتقال نور، (sigma) چگالی مؤثر، (Delta s) طول گام و (C_i) رنگ پراکندگی محیطی/نور اصلی است. فاز پراکندگی با یک تابع Henyey–Greenstein محدود کنترل می‌شود. عمق Scene مانع می‌شود Fog روی اجسام نزدیک دوربین و پشت آن به‌صورت لایه‌ای نامعتبر کشیده شود.

این پیاده‌سازی **Local 8-step Raymarching** است، نه سیستم حجمی سراسری با سایه‌زنی و چند پراکندگی کامل. برای کنترل هزینه Android، حجم‌ها کم‌تعدادند و فقط در دستگاه‌های دارای Shader Model حداقل 3.0 و یا حداقل 1GB حافظه گرافیکی، یا حداقل 6GB حافظه سیستم فعال می‌شوند؛ در دستگاه پایین‌تر، Volume Proxyها خاموش می‌شوند و مه/Light Shaft سبک‌تر باقی می‌ماند. این آستانه صرفاً gate اولیه است و پس از GPU Profiling باید با Tier واقعی دستگاه تنظیم شود.

---

## 10A. Subsurface Scattering و Skin Microdetail

Shader اختصاصی `DeadEarth/Character/SkinSSS` برای متریال پوست انسان اضافه شده است. این Shader همچنان از URP PBR برای سطح اصلی استفاده می‌کند و یک لایه single-scattering سبک به آن می‌افزاید:

- `_ThicknessMap`: ماسک ضخامت؛ گوش، لبه بینی و بخش‌های نازک باید روشن‌تر از پیشانی/جمجمه/تنه عبور نور نشان دهند.
- `_ScatterColor`: رنگ پراکندگی گرم و محدود؛ نباید کل پوست قرمز شود.
- `_ScatterStrength`, `_ScatterPower`, `_ScatterDistortion`: کنترل شدت، شکل لوب و جهت نور پشت.
- `_BumpMap`: Normal اصلی اسکن/مدل.
- `_SkinMicroNormalMap`: منافذ و ریزناهمواری سطح.
- `_SkinRoughnessMap`: تغییرات موضعی Roughness.
- `_SkinDetailMaskMap`: کانال R برای Roughness، کانال G برای قرمزی ظریف، کانال B برای لکه‌ها/نقص‌های کوچک.

### 10A.1 مولد جزئیات پوست

`CharacterSkinSurfaceAssetBuilder` دو Texture مشترک 512×512، tileable و deterministic می‌سازد:
1. Pore Micro Normal با حفره‌های کم‌عمق و مشتق Height Field.
2. Tone/Roughness/Blemish Mask با تغییرات محدود و بدون الگوی رنگی اغراق‌شده.
3. Thin-Tissue Fallback یک Texture خطی 1×1 با مقدار خنثی 0.35 است؛ این فقط برای جلوگیری از پراکندگی بیش‌ازحد در نبود نقشه هنری است. برای Scatter صحیح گوش، بینی و سایر نواحی نازک باید Thickness/Transmission mask مخصوص UV همان مدل توسط هنرمند ایجاد و جایگزین شود.

این Textureها جای Base Color، اسکن پوست یا Normal واقعی را نمی‌گیرند. وظیفه‌شان افزودن جزئیات ثانویه به نقشه‌های واقعی منبع است. منافذ نباید به نقطه‌های سیاه، الگوی تکراری یا پوست پلاستیکی تبدیل شوند.

### 10A.2 اتصال ایمن به شخصیت

فقط Materialهایی که نام صریح `skin`، `flesh` یا `epidermis` دارند وارد مسیر خودکار SSS می‌شوند. لباس، مو، چشم، تجهیزات و متریال‌های مبهم تغییر نمی‌کنند. Material مشتق‌شده در `Assets/Generated/CharacterSkinSSS/Materials` ساخته می‌شود؛ Material و GLB اصلی دست‌نخورده باقی می‌مانند و تعداد slotها افزایش پیدا نمی‌کند.

دو مسیر نصب موجود است:
- هنگام ساخت Prefab از مدل Humanoid واردشده، Materialهای صریحاً skin نام‌گذاری‌شده به‌صورت مشتق‌شده تبدیل می‌شوند.
- برای کار دستی، فرمان `DEAD-EARTH → Characters → Create Skin SSS Variants From Selected Materials` فقط Materialهای انتخاب‌شده و صریحاً skin را می‌پذیرد و یک نسخه مشتق‌شده تولید می‌کند. منبع اصلی را تغییر نمی‌دهد.
- برای Prefabهای موجود، فرمان `DEAD-EARTH → Characters → Apply Skin SSS To Existing Character Prefabs` کاتالوگ کاراکترها را می‌خواند، فقط Prefabهایی را هدف می‌گیرد که اسلات Skin صریح دارند، قبل از ذخیره تأیید destructive-operation می‌گیرد و سپس نسخه مشتق‌شده را به همان اسلات‌ها متصل می‌کند. اگر Materialهای واردشده نام مبهم داشته باشند، هیچ تغییری خودکار انجام نمی‌شود.

`CharacterSkinEnvironmentBinder` با `MaterialPropertyBlock`، رطوبت و دمای محیط را در بازه نیم‌ثانیه‌ای به اسلات‌های SSS می‌فرستد؛ هیچ Material clone جداگانه‌ای برای هر دشمن ساخته نمی‌شود.

### 10A.3 محدودیت کیفیت

این تکنیک یک **single-scattering / back-light approximation** سازگار با URP موبایل است؛ جایگزین diffusion profile، multi-layer diffusion یا screen-space multi-scattering در Rendererهای سینمایی نیست. برای امضای نهایی چهره‌ها، BaseColor، Normal، Roughness و Thickness واقعی و متناسب با UV همان شخصیت لازم است. Skin Enhancer همچنان آخرین مرحله microdetail هنری است، نه جایگزین نقشه‌های واقعی.

---

## 11. Particle و بودجه محیط

سیستم جدید پنج Emitter محلی دارد:
- Coastal Sea Mist
- Forest Moisture Motes
- Falling Forest Leaves
- Outpost Generator Steam
- River Surface Spray

Emitter فعال بر اساس Biome و وضعیت محیط تعیین می‌شود. تعداد ذرات هر یک حداکثر 180 است؛ نرخ انتشار محدود و سیستم‌ها به بازیکن نزدیک نگه داشته می‌شوند. باران اصلی موجود در پروژه همچنان emitter محلی Camera-Follow با سقف 560 ذره است.

سیستم جدید در زمان اجرا GameObject یا Material جدید تولید نمی‌کند و هنگام خروج از Biome emitterهای غیرضروری را متوقف می‌کند.

---

## 12. فایل‌های پیاده‌سازی

| فایل | مسئولیت |
|---|---|
| `RedBayEnvironmentalPolicy.cs` | امتیازدهی deterministic و ضریب دید جوی |
| `RedBayEnvironmentalDirector.cs` | عامل تصمیم‌گیری و هماهنگ‌کننده محیط |
| `RedBayEnvironmentalParticles.cs` | Emitterهای محدود Biome |
| `RedBayWeatherController.cs` | پل به Rain/Fog/Wind موجود |
| `RealityImperfectionController.cs` | ارسال Weather Globals به متریال‌ها |
| `RedBayPlanarReflection.cs` | Reflection Camera محدود و throttled |
| `RedBayWater.shader` | بازتاب صفحه‌ای در آب |
| `RedBayFoliageTransmission.shader` | باد و انتقال نور برگ‌ها |
| `RedBayVolumetricShaft.shader` | پرتو نور موضعی |\n| `RedBayLocalVolumetricFog.shader` | Raymarching حجمی محلی 8 گامه، depth-clipped |\n| `DE_CharacterSkinSSS.shader` | PBR پوست و single-scattering سبک |\n| `CharacterSkinSurfaceAssetBuilder.cs` | ساخت ماسک Roughness/Redness/Blemish و Pore Normal و متریال مشتق‌شده |\n| `CharacterSkinEnvironmentBinder.cs` | اتصال دما/رطوبت بازیگر به MaterialPropertyBlock پوست |
| `RedBayEnvironmentalFrameworkBuilder.cs` | ساخت و نصب دارایی‌های محیطی |
| `RedBayOpenWorldBuilder.cs` | اتصال Builder جدید به ساخت جهان |
| `RedBayOpenWorldAudit.cs` | ممیزی ساختاری قابلیت‌ها |
| `RedBayEnvironmentalPolicyTests.cs` | تست‌های EditMode منطق Policy |
| `test_red_bay_environment_framework.py` | تست‌های Static Contract |

---

## 13. نصب و تولید صحنه

در Unity 6000.7.1f1، پروژه ریشه مخزن را باز کن و این فرمان Editor را اجرا کن:

**DEAD-EARTH → World → Build + Install Red Bay into Chapter 01**

Builder:
1. TerrainData و لایه‌های موجود Red Bay را بازسازی می‌کند؛
2. Texture و کتابخانه متریال PBR را می‌سازد؛
3. درختان، Propها، ساختمان‌ها و Outpost را می‌چیند؛
4. آب، مسیرها، آب‌وهوا و NavMesh را می‌سازد؛
5. HDR Cubemap، Volume Profile، Particle، Shaft، Local Fog Volume و Reflection را نصب می‌کند؛
6. Prefab و Chapter01 Scene را ذخیره می‌کند؛
7. Structural Audit را اجرا می‌کند.

این عملیات Editor-time است؛ هیچ تولید Cubemap، Texture، Mesh یا NavMesh سنگینی در شروع بازی Android انجام نمی‌شود.

---

## 14. تست‌های خودکار و Release Gates

### تست‌های کد

- Utility AI برای ورودی یکسان deterministic بماند.
- NaN و Infinity وارد وضعیت محیطی نشوند.
- تغییر مه/باران ضریب دید دشمن را در بازه مجاز نگه دارد.
- الگوی هر Biome با Biomeهای دیگر تفاوت منطقی داشته باشد.
- CampaignDirector همچنان مالک واحد Story Progression باقی بماند.
- حافظه محرک صوتی bounded باشد.
- تعداد Particleها از سقف تعریف‌شده عبور نکند.

### تست‌های الزامی Unity

1. Compile کامل Editor و Runtime Assembly.
2. Build + Install و اجرای Structural Audit.
3. بررسی HDR Sky در Scene/Game View.
4. بررسی Reflection در ساحل جنوبی و cove غربی، شامل clipping و UV.
5. بررسی چهار Shaft در جنگل و رودخانه، در روز و هوای مه‌آلود.
6. بررسی حرکت تاج درختان و ShadowCaster.
7. پیمایش Coast، Forest، Outpost، River و Cave.
8. آزمون sight acquisition دشمن در هوای صاف و مه/باران، بدون عبور از مانع.
9. تأیید اینکه Echo Trace و Mission progression بدون تغییر باقی مانده‌اند.
10. بررسی Low/Medium/High و پروفایل روی حداقل و میان‌رده Android.

### بودجه اندازه‌گیری

Frame Time، GPU Time، CPU Time، Memory، Draw Calls، Transparent Overdraw، Shadow Cost، Texture Residency و Scene Load Stalls باید روی دستگاه واقعی ثبت شوند. اعداد هدف 30 FPS حداقل و 60 FPS دستگاه قوی‌تر، معیار طراحی‌اند؛ نه نتیجه تست انجام‌شده.

---

## 15. وضعیت صادقانه

**در کد این شاخه پیاده‌سازی شده:**
- Environmental Utility AI آفلاین و deterministic
- اتصال سیگنال‌های عمومی Campaign و Acoustic
- ضریب دید جوی در EnemyCombatBrain
- HDR procedural Cubemap
- URP grading / ACES / conditional motion blur / vignette
- near-field planar reflection
- local light shaft approximations
- wind / foliage transmission
- biome-local particle emitters
- bridge رطوبت/باران/باد به Global Shader Properties
- Static contracts و EditMode tests

**هنوز تأیید نشده:**
- اجرای Unity Editor و ساخت assets/scene واقعی
- موفقیت compile واقعی Unity
- نتیجه Play Mode
- بصری بودن/کیفیت Reflection، Fog Volume و Shaderها در دستگاه\n- تولید Variant واقعی SSS برای هر شخصیت؛ این مرحله فقط وقتی Materialهای منبع وارد و با نام صریح skin/flesh/epidermis شناخته شوند رخ می‌دهد
- GPU/CPU/Memory و FPS روی Android
- تمام‌شدن تست‌های End-to-End هر سه مأموریت

تا انجام این مراحل، این تغییرات باید «کد پیاده‌سازی‌شده و آماده اعتبارسنجی در Unity» نامیده شوند، نه محیط نهایی Production-Ready یا تست‌شده روی Android.
