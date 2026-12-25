# یکپارچه‌سازی آزمایشی Zombie Walk

## وضعیت

این تغییر یک مسیر ورودی امن و یک صحنهٔ آزمایش مستقل برای فایل ارسالی `zombie-walk-test.zip` فراهم می‌کند. مدل به سیستم دشمن فصل اول وصل نمی‌شود و هیچ‌یک از Prefabهای Sentry/Warden یا مدل Ajax تغییر نمی‌کنند.

**وضعیت محتوا:** فایل منبع در گفت‌وگو دریافت شده، اما باینری FBX و تکسچرها در این PR عمومی بازنشر نشده‌اند. وضعیت مجوز و انتساب سازنده هنوز بررسی نشده است. بعد از تأیید مجوز، فایل ZIP را به‌صورت محلی در مسیر ورودی قرار دهید.

## ورودی مورد انتظار

در ریشهٔ پروژهٔ Unity (کنار پوشه‌های `Assets` و `ProjectSettings`) این فایل را قرار دهید:

```
IncomingAssets/ZombieWalkTest/zombie-walk-test.zip
```

ساختار ZIP مورد انتظار:

- `source/Zombie Walk.fbx`
- `textures/zombie_Packed0_Diffuse.png`
- `textures/zombie_Packed0_Normal.png`
- `textures/zombie_Packed0_Specular.png`
- `textures/zombie_Packed0_Gloss.png`

Importer فقط همین پنج فایل را استخراج می‌کند، مسیرهای خطرناک و ورودی‌های تکراری ZIP را رد می‌کند، اندازهٔ هر ورودی را به ۶۴ مگابایت و مجموع دادهٔ بازشده را به ۲۵۶ مگابایت محدود می‌کند و برای فایل‌های موجود پیش از جایگزینی تأیید می‌گیرد.

## اثرانگشت فایل دریافت‌شده

- حجم ZIP: `7,919,269` بایت
- SHA-256: `a27936068e1e94e2c225778993452534922b95b4ce93877d63241312f155e267`
- هدر FBX باینری معتبر است و هر چهار PNG در آرشیو ابعاد `2048 × 2048` دارند. این بررسی ساختار فایل است، نه تأیید واردسازی، Avatar یا کیفیت بصری در Unity.

## نصب در Unity 6

1. فایل ZIP را در مسیر ورودی بالا کپی کنید.
2. پروژهٔ ریشهٔ مخزن را با Unity `6000.7.1f1` باز کنید.
3. از منوی `DEAD-EARTH > Characters > Import Zombie Walk Test ZIP` اجرا کنید.
4. Importer مدل را با Rig نوع Humanoid و Avatar ساخته‌شده از همان مدل وارد می‌کند. اگر Avatar معتبر Humanoid ساخته نشود، مرحلهٔ ساخت Prefab متوقف می‌شود؛ Rig به‌صورت Generic پنهانی پذیرفته نمی‌شود.
5. تکسچر Diffuse به‌عنوان Base Color و Normal به‌عنوان Normal Map تنظیم می‌شود. Specular و Gloss در یک نقشهٔ RGBA ادغام می‌شوند (RGB از Specular و Alpha از کانال قرمز Gloss) تا با مسیر Specular در URP/Lit سازگار باشند.
6. یک Animator Controller با حالت `Walk` و یک Prefab آزمایشی ساخته می‌شود.
7. صحنهٔ `Assets/Scenes/Testing/ZombieWalkTest.unity` باز می‌شود. Play را بزنید تا چرخهٔ راه‌رفتن درجا دیده شود.

## خروجی‌های تولیدشده

- `Assets/ThirdParty/EnemyLibrary/ZombieWalkTest/Source/`
- `Assets/ThirdParty/EnemyLibrary/ZombieWalkTest/Textures/`
- `Assets/ThirdParty/EnemyLibrary/ZombieWalkTest/Materials/`
- `Assets/ThirdParty/EnemyLibrary/ZombieWalkTest/Animations/ZombieWalkTest.controller`
- `Assets/Prefabs/Enemies/ZombieWalkTest.prefab`
- `Assets/Scenes/Testing/ZombieWalkTest.unity`
- `Assets/ThirdParty/EnemyLibrary/ZombieWalkTest/SourceManifest.json`

Manifest هش فایل ZIP و هر فایل استخراج‌شده را ثبت می‌کند. مقدار `licenseState` عمداً `not_assessed` باقی می‌ماند تا مجوز واقعی تأیید شود.

## کنترل‌های فنی و محدودیت‌های صادقانه

- Runtime driver سرعت چرخهٔ راه‌رفتن را از سرعت واقعی NavMeshAgent مشتق می‌کند؛ ورودی‌های نامعتبر و سرعت‌های خارج از محدوده را clamp می‌کند.
- تست‌های EditMode برای نگاشت سرعت و ورودی‌های نامعتبر اضافه شده‌اند.
- منبع ارائه‌شده فقط یک چرخهٔ راه‌رفتن دارد؛ Idle، Run، Attack، Hit React، Fall، Get Up، LOD، حمله و انیمیشن‌های واکنشی از این بسته ساخته یا جعل نمی‌شوند.
- Prefab مستقل است و هنوز به `FieldActor`، `FieldModels` یا `EnemyCombatBrain` وصل نشده است. مسیر قدیمی `.bytes` و قرارداد Legacy Animation در بازی فعال، یکپارچه‌سازی مستقیم FBX را تضمین نمی‌کند. اتصال به دشمن‌های فصل اول باید در گام جداگانه با تست انیمیشن و بازی انجام شود.
- این محیط ChatGPT قادر به اجرای Unity Editor، ساخت Android یا PlayMode واقعی نیست. نتیجهٔ اجرایی باید در Unity با مراحل بالا بررسی شود؛ CI مخزن جایگزین این آزمون نیست.
