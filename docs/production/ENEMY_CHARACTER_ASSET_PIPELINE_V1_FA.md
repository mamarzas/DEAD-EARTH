# DEAD-EARTH — خط تولید کاراکترهای دشمن، نسخه ۱

**شاخه:** production/enemy-character-asset-pipeline-v1-2026-12-24  
**پروژه مرجع:** Unity در ریشه مخزن  
**نسخه هدف:** Unity 6000.7.1f1  
**رندر:** URP 17.7.0  
**ورودی مدل:** GLB / glTF 2.0 با glTFast 6.21.0  
**جهت هنری:** واقع‌گرایی سینمایی بقا در ساحل جنوبی خزر، مازندران و جنگل هیرکانی

## ۱. وضعیت واقعی در زمان ایجاد این خط تولید

این سند بین «طرح شخصیت»، «وجود فایل مدل»، «ساخت Prefab»، «تأیید فنی» و «اتصال تأییدشده به بازی» تفاوت قطعی می‌گذارد.

- ممیزی فعلی مخزن ۱۰ ورودی Spawn در Chapter 01 و فقط ۲ خانواده مدل دشمن متمایز با کلیدهای Sentry و Warden ثبت می‌کند.
- هدف ممیزی ۲۰ خانواده دشمن متمایز است؛ بنابراین فاصله فعلی ۱۸ خانواده است.
- کاتالوگ توسعه شخصیت‌ها ۳۴ طرح دارد: ۲۰ BLACKTIDE، هفت SURVIVORS و هفت INFECTED.
- در شاخه main هنگام ایجاد این خط تولید، هیچ‌یک از ۳۴ مسیر Prefab تعریف‌شده در کاتالوگ وجود نداشت و هیچ GLB محلی برای این ۳۴ ورودی در مسیرهای تولیدی وجود نداشت.
- برای bt-01-scout یک نامزد خارجی Creations3D ثبت شده است. فهرست حساب، آن نامزد را GLB با ۱۷٬۹۱۴ مثلث و ارتفاع گزارش‌شده ۱٫۸۲ متر نشان می‌دهد؛ اما فایل هنوز در مخزن نیست، مجوزش بررسی نشده، Rig و جهت محورها تأیید نشده و Prefab ندارد. بنابراین مدل واردشده یا آماده بازی محسوب نمی‌شود.
- Intake قدیمی شامل مدل‌های low-poly/stylized نباید به‌عنوان جایگزین خودکار هدف واقع‌گرایانه استفاده شود.

این خط تولید عمداً مدل جعلی، Primitive یا Prefab خالی تولید نمی‌کند تا شمار مدل‌های آماده را به‌صورت مصنوعی بالا ببرد.

## ۲. دارایی‌های مرجع و قرارداد مسیر

فایل‌های مرجع:

- Assets/Resources/CharacterArchetypes/Expansion20.json — مرجع اصلی هویت، نام، روایت، ظاهر و Prompt هر شخصیت؛ تغییر شناسه‌ها یا Promptهای تأییدشده بدون بازبینی ممنوع است.
- Assets/Resources/CharacterArchetypes/ProductionManifestV1.json — وضعیت تولید، مسیر Source، مسیر Prefab، پروفایل فنی، Prompt همگام‌شده و سابقه منشأ هر دارایی.
- Assets/Editor/EnemyCharacterProductionPipeline.cs — ممیزی Read-only در Unity Editor.
- scripts/validate_enemy_character_pipeline.py — ممیزی مستقل Python برای کاتالوگ، Manifest و ساختار GLB.
- scripts/tests/test_enemy_character_pipeline.py — آزمون‌های رگرسیون خط تولید.

ساختار مقصد هر شخصیت:

    Assets/_Project/Art/Characters/Expansion20/<character-id>/
        Source/<character-id>.glb
        Animations/<character-specific-animation-assets>
        Materials/<authored-or-imported-materials>
        Textures/<PBR-textures>
        <character-id>.prefab

فایل GLB فقط در زمان توسعه و Import وارد Unity می‌شود. بازی در زمان اجرا نباید مدل را از اینترنت دانلود کند. هر Prefab باید از Hierarchy واقعی مدل واردشده ساخته شود؛ هیچ Mesh، Skeleton، Avatar یا انیمیشن ساختگی قابل‌قبول نیست.

## ۳. جهت هنری و طراحی شخصیت

### BLACKTIDE

نیروی انسانی منسجم و فرسوده در اقلیم مرطوب ساحلی: slate تیره، زیتونی خاموش، پارچه Ripstop خیس، لبه‌های نمک‌زده، تجهیزات کاربردی، رادیو و وسایل تعمیرشده. زره علمی‌تخیلی، تزئینات فانتزی، یونیفرم تمیز و مدل‌های اسباب‌بازی‌مانند ممنوع است. نقش هر شخصیت باید در سیلوئت، تجهیزات، پوشش و رفتار خوانا باشد.

### SURVIVORS

لباس‌های کاربردی و ناهمگون، تعمیرات دستی، پارچه خیس، تجهیزات امداد و بقا، آثار خستگی و مواجهه با آب‌وهوای واقعی. نباید شبیه سربازان BLACKTIDE با رنگ متفاوت ساخته شوند.

### INFECTED

بدن انسانی قابل‌باور با تغییرات زیستی محدود و هدفمند: رنگ‌پریدگی یا تیرگی موضعی، بافت نمک‌زده، لباس آب‌خورده، پارگی و تغییر Roughness بر اساس جنس ماده. نور درونی، چشم‌های درخشان فانتزی، تناسبات کارتونی و Gore غیرضروری ممنوع است. شخصیت‌های آلوده نیز باید Rig پایدار و انیمیشن قابل‌کنترل داشته باشند.

### جزئیات پوست انسان

برای شخصیت‌های انسانی:
- منافذ واقعی و بافت میکروسکوپی غیرتکراری؛
- قرمزی موضعی طبیعی، لکه‌های کوچک، آثار ترمیم‌شده و عدم تقارن چهره؛
- Vellus hair و تفاوت Roughness در نواحی مختلف صورت؛
- نورپردازی طبیعی و بدون Beauty Retouch؛
- Skin Enhancer فقط در آخرین مرحله و با شدت ظریف؛ این مرحله نباید چین‌وچروک، منافذ یا نقص‌های واقعی را پاک کند.

این قرارداد با Prompt اصلی هر شخصیت در Expansion20.json همگام می‌ماند.

## ۴. قرارداد فنی مدل

### هندسه و مقیاس

| پروفایل | قد هدف | LOD0 | LOD1 | LOD2 | LOD3 |
|---|---:|---:|---:|---:|---:|
| BLACKTIDE / Humanoid رزمی | ۱٫۵۰ تا ۲٫۰۸ متر | ۴۰٬۰۰۰ | ۱۸٬۰۰۰ | ۷٬۰۰۰ | ۲٬۰۰۰ مثلث |
| SURVIVORS / Humanoid غیرنظامی | ۱٫۴۸ تا ۲٫۰۸ متر | ۳۲٬۰۰۰ | ۱۴٬۰۰۰ | ۶٬۰۰۰ | ۱٬۸۰۰ مثلث |
| INFECTED / Humanoid آلوده | ۱٫۴۵ تا ۲٫۲۰ متر | ۴۵٬۰۰۰ | ۱۹٬۰۰۰ | ۷٬۵۰۰ | ۲٬۲۰۰ مثلث |

این اعداد سقف بودجه برای هر LOD هستند، نه هدفی برای پرکردن بی‌دلیل Polygonها. مدل باید Silhouette و جزئیات ضروری را با کمترین هندسه لازم نگه دارد. کاهش Polygon نباید به دفرمه‌شدن دست، صورت، زانو، آرنج، لباس یا تجهیزات منجر شود.

### Rig و Skinning

- Avatar باید در Unity معتبر و از نوع Humanoid باشد.
- Boneهای Hips، Head، بازوها، دست‌ها، پاها و کف پا باید قابل Resolve باشند.
- حداکثر ۹۰ Bone برای شخصیت انسانی رزمی و غیرنظامی؛ حداکثر ۱۰۰ برای آلوده‌ها.
- حداکثر چهار Skin Influence برای هر Vertex.
- Bind Poseها، Bone Referenceها و Bounds باید معتبر باشند.
- محور رو به جلو، جهت بالا، Root و مقیاس متری باید پس از Import بررسی شوند.
- اگر Importer نتواند Avatar معتبر بسازد، دارایی Reject می‌شود؛ مجاز نیستیم با خاموش‌کردن Gate یا ساخت Avatar صوری آن را تأیید کنیم.

### UV و PBR

هر Material مورد استفاده باید دست‌کم دارای این Mapها باشد:

- Base Color
- Tangent-space Normal
- Metallic/Roughness
- Occlusion

Textureهای Unity باید حداکثر ۲۰۴۸ پیکسل باشند، مگر اینکه یک استثنای مستند با اندازه‌گیری مصرف حافظه و GPU تأیید شود. Materialها باید تا حد امکان بین LODها مشترک باشند. سقف پروفایل چهار Material یکتا برای هر شخصیت است. وجود نام Map در GLB کافی نیست؛ Import، Shader و اتصال واقعی Texture در Unity باید بازبینی شود.

### LOD و Cull

چهار سطح LOD با آستانه‌های Screen Relative زیر تعریف شده‌اند:

- LOD0: ۰٫۵۵
- LOD1: ۰٫۲۷
- LOD2: ۰٫۰۹
- LOD3: ۰٫۰۲۵
- Cull پیشنهادی پس از ۰٫۰۱۵، فقط پس از بررسی Pop-in و خوانایی بازی.

چهار سطح باید Mesh واقعی و مستقل یا نسخه‌های بهینه‌شده معتبر داشته باشند. یک LODGroup با چهار نام ولی یک Mesh تکراری، تأیید نمی‌شود.

## ۵. انیمیشن و رفتار

Clipها می‌توانند از GLB، فایل‌های مستقل .anim یا Animator Controller تأمین شوند؛ اما نام Clip موردنیاز باید از Prefab نهایی قابل Resolve باشد.

**BLACKTIDE:** Idle، Walk، Run، Look، Listen، Investigate، HitReact، Death، Aim، Fire، Reload، RadioCall و Crouch.

**SURVIVORS:** Idle، Walk، Run، Look، Listen، Investigate، HitReact، Death، Talk، Interact، Flinch و Carry.

**INFECTED:** Idle، Walk، Run، Investigate، Attack، HitReact، Death و Stagger.

انیمیشن‌های سلاح باید با Grip، Hand IK، محل تماس دست، وزن تجهیزات و Animator فعلی هماهنگ شوند. Transition نباید باعث لغزش پا، جابه‌جایی ناگهانی Root، عبور سلاح از بدن یا بازشدن انگشت‌ها شود. انیمیشن تازه نباید یک AI Brain جدا بسازد؛ حرکت باید از مسیر Runtime موجود تغذیه شود.

## ۶. مراحل وضعیت و معنی شمارش

Manifest فقط از این مراحل استفاده می‌کند:

1. design_only — طرح و Prompt؛ مدل تولیدشده نیست.
2. candidate_external_unreviewed — نامزد خارجی؛ مجوز، دانلود، Import و تست انجام نشده است.
3. source_imported — GLB محلی با نسخه ۲٫۰، Mesh، Skin، UV، Normal، Tangent، PBR و بودجه اولیه بررسی شده؛ هنوز Prefab نیست.
4. prefab_built — Prefab واقعی ساخته شده، Avatar و Clipهای موردنیاز قابل Resolve هستند.
5. technical_approved — ممیزی Unity شامل چهار LOD، Polygon، Material، Texture، Bone، Skinning و Scale را پاس کرده است.
6. runtime_approved — تست Chapter 01 و پروفایل دستگاه Android همراه با شواهد ذخیره شده و منشأ/مجوز دارایی نیز تأیید شده است.

فقط مرحله آخر، دارایی را «ادغام‌شده در Runtime و تأییدشده» به حساب می‌آورد. candidate_external_unreviewed، تعداد Spawnها، تعداد Prefabهای خالی یا وجود فایل GLB به‌تنهایی تعداد مدل‌های پذیرفته‌شده را افزایش نمی‌دهد.

## ۷. منشأ و مجوز

برای هر مدل باید آدرس منبع، سازنده، نام مدل/نسخه، مجوز دقیق، تاریخ دریافت، Attribution، SHA-256 و شخص بازبین ثبت شود. مجوز یک وب‌سایت یا ابزار به‌طور خودکار تمام Referenceها و مدل‌های خروجی را پاک‌سازی حقوقی نمی‌کند. licenseState=cleared فقط پس از بررسی واقعی مجاز است. تا آن زمان وضعیت باید not_assessed یا owner_confirmation_required باقی بماند.

## ۸. اجرای ممیزی

### ممیزی ایستا با Python

    python scripts/validate_enemy_character_pipeline.py
    python -m unittest scripts.tests.test_enemy_character_pipeline -v
    python scripts/audit_character_expansion.py
    python scripts/audit_enemy_assets.py --target 5 --archetype-target 20

برای Release Gate سخت‌گیرانه:

    python scripts/validate_enemy_character_pipeline.py --strict-assets

Strict Gate عمداً تا زمانی که همه دارایی‌ها به وضعیت runtime_approved نرسیده‌اند، شکست می‌خورد.

### ممیزی Unity Editor

بعد از Import مدل واقعی:
1. Import GLB در پروژه ریشه و با glTFast انجام شود.
2. Avatar Humanoid و Bone Mapping بررسی شود.
3. Materialها، Textureها، Skin Weights و Bounds بررسی شوند.
4. Prefab فقط از Hierarchy واقعی Source ساخته شود.
5. Animator Controller و Clipهای موردنیاز متصل شوند.
6. چهار LOD واقعی و آستانه‌های Screen Relative تنظیم شوند.
7. از منوی DEAD-EARTH > Characters > Run Enemy Character Production Audit ممیزی اجرا شود.
8. خروجی در Documentation/Production/Reports/EnemyCharacterProductionAudit.json ذخیره شود.

### تست بازی و Android

پس از تأیید فنی:
- Prefab باید در Encounter واقعی Chapter 01 ظاهر شود.
- Spawn، Despawn، Streaming، NavMesh، Collider و آسیب‌پذیری/Hit Zone بررسی شوند.
- AI باید فقط از Perception و گزارش‌های معتبر خودش استفاده کند؛ هیچ آگاهی پنهان از موقعیت بازیکن قابل‌قبول نیست.
- رفتار، انیمیشن، صدا، Combat، Save/Load و حالت آفلاین بررسی شوند.
- روی دستگاه مرجع Android، FPS، زمان فریم، حافظه، GPU، Draw Call، Overdraw، حرارت و زمان بارگذاری اندازه‌گیری شوند.
- بودجه ۳۰ FPS و حداکثر هشت شخصیت قابل‌مشاهده هم‌زمان، هدف اولیه پروفایل هستند؛ تا ثبت نتیجه روی دستگاه واقعی، هیچ ادعای عملکردی مجاز نیست.

## ۹. محدودیت اجرایی فعلی

در زمان ساخت این شاخه، اعتبار حساب‌های متصل برای تولید ۳D کافی نبود: Meshy و Creations3D اعتبار قابل‌مصرف نداشتند؛ Makemancer برای مدل Tripo H3.1 اعتبار کمتری از هزینه نمونه اعلام‌شده داشت؛ اعتبار Runway و fal نیز صفر/مسدود بود. Higgsfield فقط دو اعتبار آزاد نشان می‌داد، در حالی که برآورد یک کاراکتر کامل با PBR، Humanoid Rig و ۳۵ هزار Polygon حدود ۳۴٫۵ اعتبار بود. پیشنهاد آزمایشی ۱۵۰ اعتباری Higgsfield در وضعیت Pending بود و فعال نشد.

بنابراین این Commit خط تولید، Manifest، ممیزی و تست‌ها را ایجاد می‌کند؛ **هیچ مدل جدیدی تولید یا به‌عنوان دارایی نهایی وارد پروژه نشده است**. نامزد بیرونی Tarin نیز هنوز تأیید نشده است. برای تولید مدل‌های واقعی، اعتبار کافی و سپس Import/تأیید در Unity و تست Android لازم است.

## ۱۰. مرز تأیید

این Commit فقط قرارداد تولید و ابزارهای ممیزی را اضافه می‌کند. Python/CI می‌تواند ساختار و داده را بررسی کند؛ ولی جایگزین Unity Import، Avatar Validation، PlayMode، Android Build یا Device Profiling نیست. وضعیت واقعی پروژه باید بر مبنای گزارش‌های قابل‌بازبینی به‌روزرسانی شود، نه بر اساس وجود کد یا سند.
