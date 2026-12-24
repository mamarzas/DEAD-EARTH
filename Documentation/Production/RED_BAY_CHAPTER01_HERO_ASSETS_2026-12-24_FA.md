# بسته دارایی‌های قهرمان فصل اول Red Bay

تاریخ: 2026-12-24  
هدف: Unity 6000.7.1f1 / URP 17.7.0  
شاخه: `world/red-bay-open-world-rebuild`

## تصمیم تولید

سه داراییِ مسدودکننده‌ی روایت فصل اول انتخاب شدند؛ نه پراکندگی بی‌هدف propها:

1. **Holding Annex** — محل نگهداری Eldraski؛ باید در objective مربوط به آزادسازی او خوانا و قابل‌ورود باشد.
2. **River Cave Mouth** — دهانه‌ی واقعی و قابل عبور برای مسیر فرار؛ یک توده‌سنگ تزئینی با دهانه‌ی نقاشی‌شده قابل قبول نیست.
3. **Echo Trace Recorder** — شیء تعاملی کوچک و قابل تشخیص در objective بازیابی Echo Trace.

مختصات نصب با نقشه‌ی مرجع Chapter 01 هماهنگ شده‌اند:
- Holding Annex: `(8, 0, 164)`
- Echo Trace Recorder: `(2, 0, 176)`
- River Cave Mouth: `(0, 0, 224)`

هیچ Objective ID، Patrol ID، Spawn، Save Key، فایل `Landing.json` یا صحنه‌ی مأموریت تغییر نکرده است.

## خروجی مخزن

Builder جدید:
`Assets/Editor/RedBayChapter01HeroAssetBuilder.cs`

منوهای Unity:
- `DEAD-EARTH/Production/Build Chapter 01 Hero Assets`
- `DEAD-EARTH/Production/Validate Chapter 01 Hero Assets`
- `DEAD-EARTH/Production/Rebuild Chapter 01 Hero Assets`

مسیر خروجی پس از اجرای Builder:
`Assets/Generated/RedBayChapter01Hero/`

Builder هندسه را با Meshهای اختصاصی می‌سازد؛ از `GameObject.CreatePrimitive` یا primitiveهای آماده به‌عنوان مش نهایی استفاده نمی‌کند. هر دارایی دارای LOD0 و LOD1 است. UV، Normal و Tangent تولید می‌شوند. متریال‌ها با URP Lit ساخته می‌شوند و Base Color و Normal Map رویه‌ای 512×512 دارند؛ Metallic و Smoothness فعلاً پارامترهای متریال هستند.

### جزئیات هندسی

**Holding Annex**
- حجم اصلی: 16×10 متر؛ ارتفاع تقریبی 4.65 متر با parapet.
- دیوارها به قطعات واقعی تقسیم شده‌اند تا بازشوهای پنجره و در از هندسه حذف شوند.
- دو پنجره‌ی باریک با قاب و میله‌های فلزی مجزا.
- در امنیتی recessed با kick plate، vision slit و لولا.
- سقف تخت، parapet، conduit و downpipe.
- cage متصل با میله‌های مجزا، ریل‌ها، قاب gate و میله‌های مستقل روی خود در.
- برخوردها روی قطعات سازه‌ای قرار می‌گیرند؛ یک collider حجمی نباید ورودی را ببندد.

**River Cave Mouth**
- ابعاد هدف: 22×12×8 متر.
- دهانه‌ی مرکزی واقعی با عرض حدود 6.4 متر و ارتفاع هندسی حدود 5.25 متر.
- مش arch از حلقه‌ی سنگی جلو/عقب، ضخامت بیرونی و سطح داخلی تونل ساخته می‌شود.
- LOD0 با 96 segment و LOD1 با 24 segment.
- MeshCollider غیرمحدب فقط روی مش arch قرار می‌گیرد؛ BoxCollider سراسری روی دهانه ممنوع است، چون مسیر عبور بازیکن را مسدود می‌کند.

**Echo Trace Recorder**
- envelope هدف: 0.12×0.19×0.05 متر.
- chassis، محافظ لاستیکی گوشه‌ها، دو لایه‌ی نمایشگر، rotary selector، دکمه‌ها، speaker ports، پایه و آنتن، درِ باتری و fastenerها مش‌های جدا دارند.
- pivot در پایین مدل و BoxCollider در ابعاد pickup قرار می‌گیرد.

## هندسه‌ی واقعی اضافه‌شده به Assets

سه فایل هندسی واقعی به‌صورت Wavefront OBJ به مسیر زیر اضافه شده‌اند و کنار هرکدام MTL متناظر قرار دارد:

`Assets/Art/RedBay/SourceModels/`

| دارایی | فایل OBJ | مثلث | حدود هندسی تقریبی |
|---|---|---:|---|
| Holding Annex | `DE_RB_HoldingAnnex_Source.obj` | 2,548 | 16.2×12.3×4.83 متر با cage |
| River Cave Mouth | `DE_RB_RiverCaveMouth_Source.obj` | 3,280 | 22×12×7.25 متر؛ دهانه‌ی باز حدود 6.4×5.25 متر |
| Echo Trace Recorder | `DE_RB_EchoTraceRecorder_Source.obj` | 1,276 | بدنه 0.12×0.19×0.05 متر؛ با آنتن ارتفاع کل حدود 0.235 متر |

هر سه OBJ دارای UV و indexهای معتبر هستند؛ شمارش و ارجاع indexها به‌صورت ایستا بررسی شد. MTLها شامل material groups و رنگ/پارامترهای پایه‌اند؛ این‌ها هنوز تکسچرهای PBR نهایی یا scanهای سطح AAA نیستند.

راهنمای import:
`Assets/Art/RedBay/SourceModels/README.md`

برای مرحله‌ی بعد، pipeline اجرایی Editor نیز به مخزن اضافه شده است:

`Assets/Editor/RedBayChapter01SourceModelPipeline.cs`

فرمان اصلی در Unity:
`DEAD-EARTH/Production/Import + Build Chapter 01 Source Prefabs`

این فرمان:
1. هر سه OBJ را با Scale=1، فشرده‌سازی خاموش، Normal/Tangent محاسبه‌شده و MTL import می‌کند.
2. Prefabهای واقعی و Materialهای پروژه را زیر `Assets/Generated/RedBayChapter01Source/` می‌سازد.
3. برای Annex و Cave، MeshCollider غیرمحدب می‌سازد. مثلث‌های تمام submeshهای متریال در collision mesh واحد تجمیع می‌شوند تا سطوحی از برخورد جا نیفتند؛ collider حجمی روی دهانه‌ی غار ساخته نمی‌شود.
4. برای Recorder، BoxCollider را از Bounds واقعی Renderer محاسبه می‌کند.
5. LOD0 را با هندسه‌ی کامل نگه می‌دارد و LOD1 را به‌صورت distance-cull تعریف می‌کند؛ این LOD کم‌پلی نیست و به‌عنوان LOD نهایی معرفی نمی‌شود.
6. سه Prefab را به‌صورت idempotent زیر `Red Bay/Chapter01_HeroAsset_Instances` در `Assets/Scenes/Chapter01.unity` و در مختصات نقشه نصب و Scene را ذخیره می‌کند.
7. بررسی ساختاری Mesh/UV/Normal/Material/LOD/Collider را در Console گزارش می‌کند.

فرمان‌های جداگانه‌ی Build Only، Install و Validate نیز در منوی DEAD-EARTH/Production موجودند. تست source-level این pipeline در `scripts/tests/test_red_bay_chapter01_source_model_pipeline.py` اضافه شده است.

**محدودیت اجرا:** Unity Editor یا یک Unity runner متصل به این نشست در دسترس نیست؛ بنابراین اسکریپت را به‌عنوان pipeline اجرایی ثبت کرده‌ام، اما نمی‌توانم ادعا کنم Prefabها bake شده‌اند یا Scene واقعاً ذخیره شده است. اجرای Unity و بازبینی بصری/برخورد همچنان گیت پذیرش هستند.

## محدودیت واقعی تولید ابری

سه مدل Meshy برای همین دارایی‌ها ساخته و تکسچر شدند، اما مرحله‌ی دانلود GLB با پیام `Please upgrade plan to download models` از طرف حساب Meshy رد شد. بنابراین آن مدل‌های ابری به مخزن منتقل نشده‌اند و در این بسته به‌عنوان فایل سه‌بعدی تحویل‌شده معرفی نمی‌شوند.

مصرف اعتبار Meshy در این تلاش: 48 از 49؛ مانده: 1. هیچ خرید یا ارتقای پلنی انجام نشده است. به‌جای وانمودکردن به تحویل GLB، مسیر قابل بازتولید داخل مخزن با Editor Builder اضافه شده است.

## وضعیت پذیرش

وضعیت فعلی: **سه Source Model در Assets ثبت شده‌اند و pipeline کامل Import → Prefab → Collider → Scene Install به Unity Editor اضافه شده است؛ اجرای Editor هنوز pending است.**

فایل‌های OBJ/MTL، pipeline ساخت Prefab، material mapping، collider mesh تجمیع‌شده و نصب idempotent در Chapter01 اکنون در مخزن موجودند. اما فایل‌های generated prefab و تغییر ذخیره‌شده‌ی Scene تنها پس از اجرای Unity Editor ساخته می‌شوند؛ این مرحله در این نشست اجرا نشده است.

### گیت‌های باز

1. اجرای `Import + Build Chapter 01 Source Prefabs` در Unity 6000.7.1f1 و تأیید ساخته‌شدن سه prefab و تمام وابستگی‌ها.
2. بازبینی بصری Annex، ضخامت دیوار، بازشوها، در، cage و خوانایی متریال.
3. عبور دادن بازیکن از دهانه‌ی غار از هر دو سمت و بررسی برخورد واقعی MeshCollider.
4. بررسی مقیاس، pivot و خوانایی recorder در فاصله‌ی دوربین gameplay.
5. نصب در مختصات Manifest فقط پس از تأیید بصری/برخورد؛ سپس بررسی NavMesh و اتصال به objectiveها.
6. تولید LOD کم‌پلی واقعی (در حال حاضر LOD1 فقط distance-cull است) و بررسی هزینه‌ی رندر روی سخت‌افزار هدف.

تا عبور از این گیت‌ها، هر سه دارایی در وضعیت **Needs Upgrade / Unverified** باقی می‌مانند؛ نه Production Ready.

Manifest ماشینی:
`Documentation/Production/RED_BAY_CHAPTER01_HERO_ASSETS_2026-12-24.json`

تست‌های source-level:
`scripts/tests/test_red_bay_chapter01_hero_assets.py`
