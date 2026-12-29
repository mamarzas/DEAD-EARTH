# ادامهٔ ممیزی و آماده‌سازی دریافت دارایی‌های جامعه — DEAD-EARTH
تاریخ: 2026-12-29

## وضعیت فعلی
- مرجع: `mamarzas/DEAD-EARTH`
- Branch کاری: `research/community-asset-intake-2026-12-28`
- PR: #143 (Draft، باز، فقط اسناد/ابزار دریافت)
- مبنای مقایسه: `main@15134df08dfc5cd297affd42e7a76525e047892a`
- Ajax: کاملاً خارج از دامنه و دست‌نخورده.

## کشف مهم در مخزن خود پروژه
یک Workflow قدیمی با نام `.github/workflows/acquire-enemy-assets.yml` از قبل روی main وجود دارد. این Workflow از `Touhid-HZ/shooter-asset-library` بیست GLB را می‌گیرد و در مسیر `Assets/ThirdParty/EnemyLibrary/Source` می‌گذارد.

ممیزی منبع نشان داد:
- مخزن upstream در README و LICENSE، مدل‌ها را به‌عنوان پَک‌های CC0 از Kenney و Quaternius معرفی می‌کند؛ فایل‌های ابزار/سایت MIT هستند.
- این کتابخانه 3,309 مدل دارد، اما تعداد زیاد به معنی کیفیت هنری مناسب نیست.
- بخش بزرگی از مدل‌های دشمن/کاراکتر آن Toon، Low-poly یا Stylized هستند؛ با جهت هنری واقع‌گرایانه DEAD-EARTH سازگار نیستند.
- Workflow فعلی 20 مدل از جمله frog/rat/snake/spider/wasp، dragon/skeleton/slime، alien/demon/ninja/orc/yeti و Toon Shooter soldier را انتخاب می‌کند.
- بنابراین این Workflow را عمداً اجرا نکردم؛ اجرای آن فقط تعداد فایل‌ها را زیاد می‌کرد، نه کیفیت بازی را. این مدل‌ها برای Greybox/Prototype و تست Import مفیدند، نه برای شخصیت‌های نهایی نزدیک دوربین.
- Workflow قدیمی مجوزها را با برچسب CC0 ثبت می‌کند؛ پیش از هر انتشار باید مجوز هر Pack و Attribution متناظر با منبع اصلی حفظ شود.

## منبع انسانی با اولویت واقعی: Microsoft Rocketbox
- Repository: `microsoft/Microsoft-Rocketbox`
- Commit بررسی‌شده: `master` (در زمان بررسی)
- مجوز: MIT در LICENSE.md و README رسمی؛ README می‌گوید مجوز در نوامبر 2020 به MIT تغییر کرده است.
- کتابخانه 115 آواتار Rigged دارد و README سازگاری اسکلت با Unity Humanoid را توضیح می‌دهد.
- مدل‌های عادی و facial blendshape جداگانه وجود دارند؛ کتابخانه 417 animation clip هم دارد.
- این گزینه برای پایهٔ بدنی Survivor/NPC و تست Human Rig مناسب‌تر از مدل‌های Toon است. برای BLACKTIDE فقط پایهٔ بدنی قابل‌استفاده است؛ لباس/زره/تجهیزات نظامی باید جداگانه و با طراحی خود DEAD-EARTH ساخته شود.
- مخزن حدود 4.1GB است؛ دریافت کل مخزن ممنوع/غیرضروری است.
- FBX مدل پایه Male_Adult_01 حدود 0.52MB است؛ فایل facial حدود 1.96MB. هر نقشهٔ TGA بدنه/سر حدود 12.6MB و opacity حدود 16.8MB است. به همین علت فقط یک Avatar probe در مرحلهٔ اول دریافت می‌شود، نه 115 کاراکتر.

## ابزار اجرایی جدید — نسخهٔ سخت‌سازی‌شده
فایل `.github/workflows/acquire-rocketbox-probe.yml` در همین Branch آماده شده و چند بار اصلاح شده است.

رفتار نسخهٔ فعلی:
1. فقط با `workflow_dispatch`، انتخاب یک Avatar و ورودی `include_facial` (پیش‌فرض روشن) اجرا می‌شود.
2. مخزن Microsoft Rocketbox روی Commit ثابت `0943055db6ec570bcef9f2c8b41c9e5467c808f9` دریافت می‌شود؛ دیگر به `master` متغیر متکی نیست.
3. Sparse checkout فقط پوشهٔ Avatar انتخابی و فایل‌های ریشهٔ مجوز/README را می‌گیرد؛ کل کتابخانه دانلود نمی‌شود.
4. FBX اصلی، FBX Facial دارای Blendshape، Textureهای اصلی TGA، Preview، MIT License و README در صورت درخواست جمع می‌شوند.
5. Signature فایل FBX و PNG و ابعاد/Bit-depth نقشه‌های TGA بررسی می‌شود؛ برای هر فایل اندازه و SHA-256 ثبت می‌شود.
6. فایل‌های FBX/TGA از Git LFS عبور می‌کنند. `.gitattributes` اکنون `*.tga` را هم مانند FBX/GLB با LFS دنبال می‌کند.
7. Checkout مخزن DEAD-EARTH در این Workflow با `lfs:false` انجام می‌شود تا آرشیوهای LFS نامرتبط موجود در AssetStaging جلوی Intake یک Avatar را نگیرند.
8. خروجی همچنان فقط در `AssetStaging/Community/Microsoft-Rocketbox/<Avatar>` می‌ماند و برای بررسی انسانی PR مستقل می‌سازد؛ هیچ Scene، Prefab، Animator Controller، GUID، Runtime یا Ajax را تغییر نمی‌دهد.

این Workflow هنوز اجرا نشده است؛ PR #143 همچنان Draft است. بنابراین تا زمان Merge یا اجرای مجاز روی default branch هیچ Binary جدیدی در پروژه نیست. افزودن و سخت‌سازی Workflow به معنی دریافت یا تست مدل نیست.

## مسیر جایگزین بهینه‌سازی Rocketbox — فعلاً مسدود در Compatibility Gate
یک Repository مستقل و MIT با نام `ch-bas/rocketbox-threejs` یافته شد که 115 آواتار Microsoft Rocketbox را به GLBهای فشرده تبدیل کرده و Release `v0.3.0` را در 2026-12-24 منتشر کرده است. گزارش آن 25 کلیپ مشترک را اعلام می‌کند و بسته‌های Low/Mid به‌ترتیب حدود 38 و 102.4 MiB هستند. SHA-256 و Release metadata در Manifest اصلی ثبت شده‌اند.
این خروجی برای Android امیدوارکننده است، اما GLBها از `EXT_texture_webp` استفاده می‌کنند. طبق جدول رسمی glTFast، نسخهٔ فعلی از `EXT_meshopt_compression` و `KHR_mesh_quantization` پشتیبانی دارد، اما `EXT_texture_webp` ندارد؛ نمونهٔ Add-on هم به Native `libwebp` برای پلتفرم‌های هدف نیاز دارد. بنابراین Import مستقیم ممنوع است. فعلاً FBX/TGA خام Microsoft مسیر Probe انتخابی است؛ GLBهای بهینه فقط پس از تبدیل WebP به PNG یا KTX2 و تست Morph/Animation قابل بررسی‌اند.

## Acceptance Gate برای Avatar Probe
- FBX parse و hierarchy بررسی شود.
- Unity 6000.7.1f1 باید Avatar را به Humanoid تبدیل کند؛ هیچ `.meta` یا GUID دستی ساخته نشود.
- T-pose، root orientation، scale به متر و Avatar mapping ثبت شود.
- Skin deformation در shoulder، elbow، wrist، hip، knee و ankle بررسی شود.
- Weapon grip و retarget روی یک Clip واقعی تست شود.
- Materialهای 3ds Max/Specular به URP Lit تبدیل شوند؛ opacity مو با Alpha Clipping/Transparent مناسب و بدون glass-like specular تست شود.
- نقشه‌های 4K/بزرگ باید به derivativeهای کنترل‌شده تبدیل شوند؛ فایل اصلی حفظ شود.
- LOD، draw calls، bone count، texture memory و GPU/CPU روی Android هدف اندازه‌گیری شود.
- فقط بعد از این مراحل می‌توان Avatar را به Prefab/Archetype و Runtime ارتقا داد.

## دارایی‌های محیطی
مخزن 3,309 مدل Kenney/Quaternius دارای گزینه‌های زیادی برای کارخانه، راه، حصار، سازه و Prop است، اما بخش عمدهٔ آن Stylized است. این‌ها را برای Blockout و Layout فقط در صورت نیاز نگه می‌داریم. برای نسخهٔ نهایی باید از مدل‌های واقع‌گرایانه‌تر Poly Haven/BlenderKit با مجوز روشن و از Propهای فعلی Red Bay که از قبل در پروژه هستند جلوگیری از تکرار کنیم.

## مانع CI پیدا شده در بررسی عملی
در اجرای Unity CI با شناسهٔ `52419823683`، زمان `2026-12-29 00:47:59 UTC`، دو Job پیش از اجرای هر تست در `actions/checkout@v4` متوقف شدند. لاگ صریحاً 20 شناسهٔ LFS مختلف را با پیام `Object does not exist on the server: [404]` گزارش می‌کند. در میان pointerهای تطبیق‌داده‌شده، نمونه‌ها شامل `combine_hazmat.glb`، `abandoned_city_street_for_games.glb`، `boeing_ch-47_chinook_military_transport_aircraft.glb`، `a_pile_of_clay.glb`، `med-kit.glb`، `office_is_old_abandoned_free.glb`، `overwatch_-_sentinel_gun_sombra.glb` و `soldier_character.glb` در `AssetStaging/SourceAssets` هستند.
این‌ها در آرشیو SourceAssets قرار دارند، نه زیر `Assets/` و نه در Runtime build. بنابراین سه Checkout در `unity-ci.yml` به `lfs:false` تغییر داده شدند، اما پس از Checkout هر Job با دستور `git lfs fetch --exclude="AssetStaging/SourceAssets/**" origin HEAD` و سپس `git lfs checkout` فایل‌های LFS لازم در مسیرهای دیگر را Hydrate می‌کند. این کار آرشیو غیر Runtime را از اجرای اصلی CI جدا می‌کند، بدون آنکه LFS مربوط به خود پروژه نادیده گرفته شود. تست قرارداد CI نیز اکنون همین سیاست را بررسی می‌کند. Workflow مجزای `asset-forensic-audit.yml` هنوز برای بررسی SourceAssets به بازیابی کامل همان LFS objects نیاز دارد.
پس از تغییر Targeted LFS، اجرای `52420931731` از Checkout عبور کرد و Roslyn C# syntax با موفقیت Pass شد. در Repository audit تعداد 238 تست اجرا شد؛ دو تست Fail شدند: یکی تست قدیمی که هنوز وجود سه `lfs:true` روی خود Checkout را الزام می‌کرد، و دیگری تست Player Entry که عبارت قدیمی Instantiate مستقیم را می‌جست، درحالی‌که Runtime فعلی از قبل `ResolveGroundPosition(...)` را استفاده می‌کند. هر دو تست اصلاح شدند تا سیاست LFS هدفمند و Ground-resolved spawn موجود را بررسی کنند؛ هیچ Runtime code یا Ajax asset تغییر نکرد. نتیجهٔ اجرای بعدی پس از این اصلاحات هنوز باید دریافت شود. Unity EditMode/PlayMode و Android build به‌علت Gate دستی اجرا نشدند. 20 شیء LFS مفقود نیز هنوز در آرشیو SourceAssets یک مشکل جداگانه‌اند و برای Forensic audit باید بازیابی یا با تصمیم مستند از آرشیو حذف/جایگزین شوند.

## محدودیت اجرایی صادقانه
در این مرحله:
- باینری Rocketbox دریافت نشده.
- Unity Editor import اجرا نشده.
- Blender visual inspection اجرا نشده.
- Prefab/Animator/Scene integration اجرا نشده.
- Android build یا device profiling اجرا نشده.
- هیچ‌یک از این‌ها را Pass یا Complete اعلام نمی‌کنیم.

گام بعدی بعد از تأیید/ادغام PR: اجرای Workflow فقط برای یک Avatar، دریافت فایل‌ها در AssetStaging، بررسی SHA-256 و ساخت یک گزارش Rig/Texture/Geometry؛ سپس تصمیم دربارهٔ انتقال به Runtime.