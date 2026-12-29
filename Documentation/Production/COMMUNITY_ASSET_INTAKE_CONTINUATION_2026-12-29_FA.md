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

## ابزار اجرایی جدید
فایل `.github/workflows/acquire-rocketbox-probe.yml` به این Branch اضافه شد.

رفتار آن:
1. فقط با `workflow_dispatch` و انتخاب صریح یک Avatar اجرا می‌شود.
2. از `git clone --filter=blob:none --sparse` استفاده می‌کند تا کل 4.1GB دریافت نشود.
3. فقط یک پوشهٔ Avatar منتخب، FBX پایه، نقشه‌های رنگ/Normal/Specular/Opacity و فایل‌های مجوز/README را کپی می‌کند.
4. برای تک‌تک فایل‌ها SHA-256 و اندازه ثبت می‌کند.
5. فایل‌ها را در `AssetStaging/Community/Microsoft-Rocketbox/<Avatar>` می‌گذارد، نه در Runtime.
6. یک PR جداگانه برای بررسی انسانی می‌سازد؛ هیچ Scene، Prefab، Animator Controller، GUID یا Ajax تغییر نمی‌کند.

این Workflow هنوز اجرا نشده است؛ چون PR تحقیقاتی هنوز Draft است و قبل از Merge/اجرای دستی باید کد Workflow بازبینی شود. افزودن Workflow به Branch به معنی دریافت فایل باینری نیست.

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

## محدودیت اجرایی صادقانه
در این مرحله:
- باینری Rocketbox دریافت نشده.
- Unity Editor import اجرا نشده.
- Blender visual inspection اجرا نشده.
- Prefab/Animator/Scene integration اجرا نشده.
- Android build یا device profiling اجرا نشده.
- هیچ‌یک از این‌ها را Pass یا Complete اعلام نمی‌کنیم.

گام بعدی بعد از تأیید/ادغام PR: اجرای Workflow فقط برای یک Avatar، دریافت فایل‌ها در AssetStaging، بررسی SHA-256 و ساخت یک گزارش Rig/Texture/Geometry؛ سپس تصمیم دربارهٔ انتقال به Runtime.