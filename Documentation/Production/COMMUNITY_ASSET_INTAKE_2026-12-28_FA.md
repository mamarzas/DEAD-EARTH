# بررسی و صف‌بندی دارایی‌های جامعه — DEAD-EARTH
تاریخ بررسی: 2026-12-28

## دامنه و وضعیت مخزن
- مخزن مرجع: `mamarzas/DEAD-EARTH`
- مبنای بررسی: `main@15134df08dfc5cd297affd42e7a76525e047892a`
- Unity: `6000.7.1f1`
- URP: `17.7.0`
- glTFast: `6.21.0`
- هدف اجرایی: Android، URP، آفلاین، تک‌نفره
- Ajax و هرگونه تغییر در هویت، مدل، ریگ، انیمیشن یا دارایی‌های Canonical او خارج از دامنه است.

این سند یک **صف ورودی کنترل‌شده** است، نه تأیید Runtime. هیچ فایل باینری از منابع بیرونی در این تغییر اضافه نشده و هیچ Prefab، Scene، GUID یا Asset Runtime تغییر نکرده است.

## نتیجهٔ تطبیق با پروژه
پروژه از قبل این سامانه‌ها/دارایی‌ها را دارد: مدل‌های محیط Red Bay و ماژولار، خانواده‌های سطح PBR، چندین Prop، مدل و منطق Radio، مجموعهٔ SFX/Ambience/Music، Field Console، شیدر آب و سامانه‌های VFX. بنابراین کپی‌کردن کورکورانهٔ پَک‌های عمومی باعث تکرار و افزایش حافظه می‌شود.

گلوگاه اصلی کاراکترهاست: کاتالوگ آرکتایپ‌ها 34 تعریف دشمن دارد، اما تعداد خانواده‌های مدل دشمن Runtime بسیار محدودتر است. اولویت تولید باید یک Humanoid پایهٔ باکیفیت برای BLACKTIDE باشد و سپس ساخت Scout/Rifleman/Lookout از همان Skeleton و پایهٔ مشترک با تجهیزات و Material Variant؛ بعد از آن Survivor و Infected. این راه از واردکردن چند ده اسکلت ناسازگار جلوگیری می‌کند.

## منابع پیشنهادی با اولویت

### P0 — Microsoft Rocketbox Avatar Library
- منبع اصلی: https://github.com/microsoft/Microsoft-Rocketbox
- مجوز مخزن: MIT؛ منبع رسمی Microsoft صراحتاً 115 آواتار Rigged و سازگاری Rig با Unity Humanoid را اعلام می‌کند.
- محتوا: مدل‌های FBX، بافت‌های سر/بدن، نسخه‌های Facial، سطوح جزئیات مختلف و کتابخانهٔ انیمیشن؛ README منبع 417 انیمیشن را اعلام می‌کند.
- نمونهٔ مسیرهای منبع برای تست محدود: 
  - `Assets/Avatars/Adults/Male_Adult_01/Export/Male_Adult_01.fbx`
  - `Assets/Avatars/Adults/Male_Adult_01/Export/Male_Adult_01_facial.fbx`
  - `Assets/Avatars/Adults/Female_Adult_01/Export/Female_Adult_01.fbx`
  - `Assets/Avatars/Adults/Female_Adult_01/Export/Female_Adult_01_facial.fbx`
- کاربرد پیشنهادی: Survivorها، NPCهای غیرقابل‌بازی و Crowd نزدیک/میانی؛ برای BLACKTIDE می‌تواند پایهٔ بدنی باشد اما لباس و تجهیزات نظامی باید از Kit مستقل ساخته شوند.
- محدودیت: کل مخزن حدود 4.1GB است؛ کل آن دریافت نشود. فقط چند مدل منتخب همراه با Textureهای متناظر برداشته شود. Textureهای TGA بزرگ باید در Pipeline به حداکثر رزولوشن موردنیاز، atlas و فرمت فشردهٔ پلتفرم تبدیل شوند.
- وضعیت: `DISCOVERED_LICENSED_NOT_FETCHED`. هنوز FBX در Unity 6000.7.1f1 وارد و تست نشده است.

### P0 — Rocketbox optimized GLB release (performance candidate; Unity compatibility blocked)
- Converter repository: https://github.com/ch-bas/rocketbox-threejs
- Converter code license: MIT؛ منبع مدل‌ها همچنان Microsoft Rocketbox با مجوز MIT است. هنگام استفاده باید هر دو NOTICE/CREDITS و Copyright داخل Asset حفظ شوند.
- Release بررسی‌شده: `v0.3.0`، تاریخ انتشار 2026-12-24، commit `e90d84a620e9b12c1ffd77ad77fed8bf0d0ec0a6`.
- نتیجهٔ گزارش سازنده: هر 115 آواتار تبدیل شده‌اند؛ 25 کلیپ مشترک برای دو Skeleton با حجم مجموع حدود 1.7 MiB موجود است.
- اندازهٔ آرشیوها: `low` حدود 38 MiB، `mid` حدود 102.4 MiB، `full` حدود 117.6 MiB و `high` حدود 331.3 MiB. نسخهٔ `low` برای Crowd موبایل جذاب است؛ نسخهٔ `mid` برای NPCهای دور/میانی قابل ارزیابی است. این اعداد، حجم بسته‌ها هستند و جای اندازه‌گیری حافظهٔ GPU/CPU در Android را نمی‌گیرند.
- SHA-256 رسمی Release:
  - `rocketbox-threejs-low.zip`: `e7cf6ef569bda64f103b7ea032a7c9f5e650cbe448faf0b6bedf832efb9c44c8`
  - `rocketbox-threejs-mid.zip`: `8c439c2edc230d625e754d7a4c3e6b621f603515d426d1410111dd0d4c6bb59f`
  - `rocketbox-threejs-animations.zip`: `7a7393b4a99b693ed82b77b6f24e0bed4c73ed591253f4b87b5b5aaf144e1d63`
- **مانع سازگاری قطعی برای Import مستقیم:** GLBهای این Release از `EXT_texture_webp`، `EXT_meshopt_compression` و `KHR_mesh_quantization` استفاده می‌کنند. جدول قابلیت‌های glTFast نشان می‌دهد Meshopt و Quantization پشتیبانی دارند، اما `EXT_texture_webp` پشتیبانی نمی‌شود. افزونهٔ نمونهٔ WebP هم به ساخت و نگهداری Native `libwebp` برای پلتفرم‌های هدف نیاز دارد و همراه پکیج اصلی ارائه نشده است.
- تصمیم فنی: فعلاً این GLBها را مستقیماً در پروژه وارد نمی‌کنیم و Package manifest را تغییر نمی‌دهیم. منبع خام FBX/TGA از Microsoft برای Probe اول انتخاب شده چون Unity Native FBX/TGA importer مسیر قابل پیش‌بینی‌تری دارد. Release به‌عنوان مسیر بهینه‌سازی ثانویه نگه داشته می‌شود؛ پذیرش آن منوط به Decode/تبدیل WebP به PNG یا KTX2 سازگار، حفظ Morph Targets/Animation، و تست در glTFast 6.21.0 است.
- وضعیت: `DISCOVERED_MIT_RELEASED_BLOCKED_EXT_TEXTURE_WEBP`.

### P0 — Ara 3D Gen
- منبع: https://github.com/olatunde85/3d-gen
- مستندات CLI: https://github.com/olatunde85/3d-gen/blob/main/docs/cli.md
- Rig: Game Rig با 65 استخوان و نام‌گذاری Mixamo؛ مناسب Retarget به Unity Humanoid؛ سوکت `WeaponR` نیز ارائه می‌شود.
- دادهٔ پایهٔ کاراکتر از MakeHuman و CC0 است؛ خود ابزار MIT است. حرکات MoCap از CMU هستند و مجوزشان باید همراه خروجی نگه داشته شود.
- کاربرد پیشنهادی: تولید پایهٔ سفارشی BLACKTIDE و Survivorها بدون مصرف Credit سرویس‌های پولی؛ خروجی GLB/FBX سپس از مسیر Unity Editor و glTFast وارد شود.
- محدودیت مجوزی: همهٔ افزونه‌ها/پوشاک/انیمیشن‌های جدید ابزار را خودکار CC0 فرض نکنید. مجموعهٔ پوشاک Ara Style و بخشی از موشن‌های 100STYLE دارای CC BY 4.0 هستند و به Attribution نیاز دارند. برای پَک بدون تعهد Attribution، فقط خروجی‌ها و اجزایی را نگه دارید که مجوزشان در فایل مجوز خروجی CC0 تأیید شده باشد.
- محدودیت فنی: ابزار می‌تواند مدل‌هایی تا حدود 120K triangle تولید کند؛ این مقدار هدف نهایی موبایل نیست. مدل نزدیک دوربین باید با Budget پروژه Retopology/LOD و Texture Budget داشته باشد.
- وضعیت: `FREE_TOOL_VERIFIED_NOT_RUN`. ابزار رایگان و بدون Credit معرفی شده، اما اجرای CLI یا Export از محیط حاضر انجام نشده است.

### P1 — Quaternius Universal Animation Library 1 و 2
- UAL1: https://quaternius.com/packs/universalanimationlibrary.html
- UAL2: https://quaternius.com/packs/universalanimationlibrary2.html
- مجوزی که روی همین دو صفحهٔ رسمی درج شده: CC0 1.0.
- محتوای مناسب: locomotion، jog/sprint، crouch/crawl، death/fall، hit، combat و armed/melee motion؛ هر دو نسخه برای Unity و Retarget معرفی شده‌اند و نسخه‌های Root Motion و In-Place دارند.
- اولویت: تست و استخراج فقط Standard/Free downloadهای موجود؛ Source/Blendهای پولی خریداری نشوند.
- ریسک سازگاری: مخزن `IAFahim/humanoid-clips` یک Unity package با `unity: 7000.0` ثبت کرده، درحالی‌که پروژه Unity 6000.7.1f1 است. آن را به `Packages/manifest.json` اضافه نکنید. FBXها فقط پس از Import آزمایشی مستقل قابل پذیرش‌اند.
- وضعیت: `LICENSE_VERIFIED_COMPATIBILITY_PENDING`.

### P1 — Poly Haven Props
مجوز رسمی همهٔ مدل‌ها، تکسچرها و HDRIهای Poly Haven برابر CC0 اعلام شده است: https://polyhaven.com/en/license

یک Manifest عمومی در https://github.com/je55pr/zombonz/blob/dev/public/assets/props/manifest.json منبع Poly Haven و CC0 را برای Propهای زیر ثبت کرده است:
- Jerrycan فلزی: https://polyhaven.com/a/metal_jerrycan
- جعبهٔ مهمات: https://polyhaven.com/a/ammo_box
- ژنراتور قابل‌حمل: https://polyhaven.com/a/portable_generator
- لوله‌های صنعتی: https://polyhaven.com/a/modular_industrial_pipes_01
- Crowbar: https://polyhaven.com/a/crowbar_01
- لامپ صنعتی قفس‌دار: https://polyhaven.com/a/industrial_wall_lamp

این‌ها با محیط Red Bay و پست‌های صنعتی/نظامی هم‌راستا هستند و در درخت فعلی پروژه معادل نام‌گذاری‌شده‌ای برایشان پیدا نشد؛ ولی پیش از دریافت نهایی باید Preview، مقیاس، Pivot، Collider، UV، Material و تعداد Draw Call بررسی شود. Radio جدید وارد نشود، چون مدل و سیستم Radio اکنون در پروژه وجود دارد.

### P1 — Poly Haven / ambientCG PBR و Decal
- Poly Haven: CC0 برای مدل، تکسچر و HDRI؛ https://polyhaven.com/en/license
- ambientCG: CC0 برای تمام دارایی‌های منتشرشده؛ https://ambientcg.com/
- نمونه‌های هدفمند برای مقایسه با خانواده‌های فعلی: Concrete043B، Concrete042D، Concrete047A، Asphalt010، و Decalهای rust/leak/grime.
- کاربرد: بتن فرسوده، آسفالت خیس/کثیف، زنگ‌زدگی، گچ پوسته‌شده، خاک و سطح جنگلی. از دانلود 4K/8K برای موبایل خودداری شود؛ انتخاب 1K/2K با توجه به Texel Density و تست روی دستگاه.
- وضعیت: `CC0_SOURCE_FOUND_EXISTING_SURFACE_OVERLAP_REVIEW_REQUIRED`.

## مواردی که نباید وارد شوند
- دارایی‌های Sketchfab با مجوز یا مالکیت مبهم و هر دارایی دارای IP/Franchise بدون مجوز مستقل.
- از Zombonz فقط مدل‌هایی که Manifest دقیقاً CC0 Poly Haven ثبت کرده؛ مدل‌های Zombie Soldier، اسلحه‌ها و برخی مدل‌های دیگر در همان مخزن CC BY 4.0 هستند و نباید به‌اشتباه CC0 فرض شوند.
- سلاح‌های `Heaven3D` در https://github.com/lolgg313/Heaven3D/packages/hqfps_weapons: مجوز همان مخزن استفاده در بازی‌های ساخته‌شده با Heaven3D را می‌دهد و Unity را صراحتاً خارج می‌کند؛ برای DEAD-EARTH رد شوند.
- زامبی‌های کارتونی/Low-poly و پَک‌های Stylized برای Runtime نهایی؛ در صورت نیاز فقط به‌عنوان Rig/Importer test fixture.
- UI/SFX/Radio عمومی تکراری؛ پروژه همین حالا UI و سیستم صوتی و مدل/منطق Radio دارد.

## قرارداد پذیرش Unity
هر asset قبل از Runtime باید:
1. منبع، نسخه، Creator، SPDX/License و مجوز اجزای ثالث داشته باشد.
2. SHA-256 فایل اصلی ثبت شود و Original دست‌نخورده در قرنطینه بماند.
3. Scale/axis/pivot و اندازه بر حسب متر بررسی شود؛ Mesh، UV0/UV1، normals/tangents و material mapها parse شوند.
4. Humanoid: Avatar mapping معتبر، حداکثر 90 استخوان، حداکثر 4 bone influence، حداکثر 4 material slot و 2K texture؛ deformation در shoulder/elbow/wrist/hip/knee و weapon grip تست شود.
5. تا 4 LOD و budget رندر موبایل ساخته/اندازه‌گیری شود؛ مدل نزدیک و دور جداگانه تست شوند.
6. Import در Unity 6000.7.1f1 با glTFast 6.21 یا FBX importer واقعی انجام شود؛ Unity خودش `.meta` و GUID بسازد.
7. Asset از مسیرهای موجود Project وارد شود و به Prefab، Animator Controller، Archetype/Weapon/Scene و Runtime contract متصل شود.
8. EditMode/PlayMode، Android build و GPU/CPU/memory profiling پاس شوند.

## علت توقف در این تغییر
این Branch فقط کاتالوگ منبع و مجوز و اولویت را ثبت می‌کند. فایل‌های FBX/GLB/Texture هنوز دریافت یا در Unity وارد نشده‌اند. همهٔ پسوندهای `.fbx`، `.glb` و `.bytes` در مخزن با Git LFS ردیابی می‌شوند؛ آپلود Binary با GitHub Contents API راه درست LFS نیست و باعث دور زدن قرارداد مخزن می‌شود. در این محیط Unity Editor و Blender و Git LFS upload/build runtime در دسترس نبودند؛ بنابراین هیچ دارایی را به‌عنوان Runtime-ready یا تست‌شده اعلام نمی‌کنیم.

هدف گام بعد: انتقال گزینشی چند FBX منتخب Rocketbox، خروجی‌های CC0 Ara برای Scout، و چند Prop/Material مشخص به Intake با Git LFS، سپس اجرای دروازه‌های فوق در Unity.