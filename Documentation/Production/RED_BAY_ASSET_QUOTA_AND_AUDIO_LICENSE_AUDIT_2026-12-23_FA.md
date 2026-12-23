# ممیزی سهمیه ابزارها، دارایی‌های تولیدشده و مجوز صدا — DEAD-EARTH

تاریخ: 2026-12-23  
شاخه: `production/red-bay-realism-weapon-audio-2026-12-23`  
PR: #93 (Draft)

## 1) خروجی‌های واقعاً تولیدشده

| دسته | نتیجه | وضعیت |
|---|---:|---|
| تصویر Magnific | 10 تصویر اختصاصی 1024×1024 | کامل؛ فایل‌های JPEG داخل `Assets/ArtSource/RedBay/ConceptSheets` |
| ویدئوی Magnific | 2 کلیپ 5 ثانیه‌ای 720p | کامل؛ پیش‌نمایش‌ها در فضای شخصی Magnific هستند، به‌دلیل عدم دسترسی connector به payload خصوصی MP4 در repo وارد نشدند |
| مش/مدل 3D | 0 فایل GLB/FBX | دو درخواست SAM 3 با قیمت تخمینی 1 credit هرکدام fail شدند؛ balance پس از خطا 2 credits باقی ماند |
| PBR واقعی | 0 مجموعه تکسچر مستقل | concept sheetها تکسچرهای قابل استفاده نیستند |
| صداهای تولیدی WAV/OGG | 0 | تولید مستقیم Magnific SFX در این حساب در دسترس نبود |
| صدای کتابخانه | نتایج جست‌وجو پیدا شد | هیچ فایل دانلود/بسته‌بندی نشد؛ مجوز داخل بازی با پلن/قرارداد فعلی احراز نشده است |

## 2) وضعیت سهمیه‌ها و محدودیت مدل‌سازی

### Magnific
- سهمیه تصویر رایگان این نوبت: 10/10 مصرف شد.
- سهمیه ویدئوی رایگان 5 ثانیه‌ای 720p: 2/2 مصرف شد.
- ابزار تولید مش 3D در Magnific حساب فعلی را به پلن Premium ارجاع داد؛ درخواست تکراری انجام نشد.
- ابزار SFX Magnific در این حساب در دسترس نبود؛ WAV/OGG جعلی ساخته نشد.

### Higgsfield
پس از دو تلاش ناموفق SAM 3، موجودی خوانده‌شده **2 credits** بود.
- SAM 3 image-to-3D: هزینه برآوردی 1 credit برای هر مدل؛ دو job terminal شدند با خطای provider و هیچ‌کدام GLB تحویل ندادند؛ balance همچنان 2 باقی ماند.
- Hyper3D Low Poly چندنما: برآورد 6.5 credits برای 8k faces و PBR؛ در بودجه موجود نیست و کیفیت low-poly نیز با هدف AAA hero building سازگار نیست.
- Hunyuan 3D v3.1 چندنما: 22 credits؛ خارج از بودجه.
- IDOL Max Turbo: 6 credits؛ خارج از بودجه.
- Meshy/Tripo مدل‌های بررسی‌شده: 19 تا 37 credits؛ خارج از بودجه.
- یک free generation باقی‌مانده در counter مربوط به Genjutsu motion control / object replacement است؛ این counter برای ساخت mesh، texture یا SFX قابل استفاده نیست.
- free trial محدود با 150 trial credits در وضعیت pending/eligible دیده شد، اما فعال نشد؛ trial/auto-renewal بدون تأیید صریح صاحب حساب آغاز نمی‌شود.

### Makemancer / fal.ai / Runway / Creations3D
- در بررسی موجودی این نوبت، حساب‌های Makemancer، fal.ai، Runway و Creations3D اعتبار پرداختی قابل استفاده نداشتند.
- در نتیجه هیچ درخواست تولید پولی ارسال نشد.

## 3) جست‌وجوی بانک صدای بازی

جست‌وجوی sound effects در کاتالوگ Epidemic Sound، نمونه‌های نزدیک و مشخص برای این گروه‌ها پیدا کرد:
- Pistols: HK USP 9MM various shots، Glock singles/combo.
- AR: M4A1 single/burst، AK47 single/bursts.
- SMG: HK MP5 / MP7 short bursts.
- Shotgun: 12-gauge outdoor fire, shell drops, pump/reload mechanics.
- Precision rifle: semi-auto rifle single shot / long tail.
- Foley: bolt/slide, magazine insert/remove, dry-fire click, shell casings on concrete.
- World: small waves on pebble beach, wind/forest foliage, wet forest birds, rain on tin roof, diesel generator idle, analog radio tuning/static, wet gravel/leaf footsteps.

این نتایج «فایل صوتی بازی» محسوب نمی‌شوند؛ فقط کاتالوگ و metadata جست‌وجو شده‌اند. صفحه رسمی Epidemic Sound تصریح می‌کند استفاده از SFX داخل بازی یا اپ به Business Plus و Enterprise محدود است؛ پلن‌های Creator/Pro/Pro Plus برای استفاده داخل بازی کافی نیستند. صفحه Developer Portal نیز Free را برای prototyping معرفی می‌کند، نه انتشار تجاری. بنابراین بدون مجوز مناسب هیچ MP3 دانلود یا به Unity/repo اضافه نشد:
- https://www.epidemicsound.com/sound-effects/
- https://www.epidemicsound.com/game-development/
- https://developers.epidemicsound.com/

## 4) اتصال به Unity و وضعیت QA

این PR:
- ده reference sheet را خارج از `Resources` قرار می‌دهد تا در build/runtime بارگذاری نشوند.
- یک Editor Concept Gallery برای بازبینی 10 تصویر اضافه می‌کند.
- یک Editor-only validator برای import شدن منبع تصویری اضافه می‌کند.
- پرامپت‌های تخصصی و acceptance gates G0–G5 را در بسته تولید فارسی مستند می‌کند.

این PR **هیچ‌یک** از 2D referenceها را به mesh، prefab یا facade texture تبدیل نمی‌کند. هیچ scene، objective، patrol، spawn، extraction، save key، NavMesh یا collider gameplay تغییر نکرده است. افزودن مستقیم یک عکس به دیوار یا وارد کردن GLB عمومی به `FieldModels.cs`، integration صحیحی نیست؛ ساختمان و props باید از مسیر Editor import، مقیاس‌سنجی، PBR/material review، collider/LOD setup و scene validation وارد شوند.

## 5) CI

برای آخرین commit مستندات `b4ced3226f9ba544fbdd1498b969042cd13ca90e`:
- Unity CI run #635: **success** — repository audit، validators و Python unittest discovery موفق شدند؛ در خروجی unittest تعداد **53 تست** با نتیجه OK ثبت شده است.
- NeuroBody source validation run #133: **success**.
- Unity EditMode/PlayMode و Android build: **skipped**، چون secret لایسنس Unity و برخی bootstrap prerequisites تنظیم نشده‌اند. بنابراین موفقیت CI به معنی تأیید compile/runtime یا تست device نیست.

## 6) دروازه بعدی پیش از انتشار دارایی

برای تبدیل این مجموعه به محتوای واقعی قابل استفاده در بازی:
1. برای هر hero asset یک GLB/FBX مجزا با geometry واقعی، UV، PBR، LOD و مقیاس متر تولید/دریافت شود.
2. import در Unity 6000.7.1f1 انجام شود؛ Unity metadata توسط Editor ساخته و review شود، نه با GUID جعلی.
3. prefabهای جدا با pivot، collider ساده، material setup و LODGroup ساخته شوند.
4. روی footprintهای مصوب نصب و screenshot diff گرفته شود؛ Chapter 01 corridor و gameplay ids دست‌نخورده بمانند.
5. Editor/PlayMode، Android build و profiling واقعی پیش از ادعای production-ready بودن اجرا شوند.

تا این مراحل انجام نشده‌اند، وضعیت تحویل فعلی **G0 — concept/reference source only** است؛ نه G1–G5.
