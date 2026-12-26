# DEAD-EARTH — ممیزی ورودی ۲۹ بسته دارایی Sketchfab

**تاریخ ممیزی:** 2026-12-27  
**مخزن منبع:** `DEAD-EARTH-ASSET-STAGING`، شاخه `audit/asset-forensics-2026-12-27`  
**کامیت منبع:** `2958a5a747be41755dedd2c2e22ec9c81097ba53`  
**مخزن مقصد:** `DEAD-EARTH`، شاخه مستقل `asset-intake/29-sketchfab-forensics-2026-12-27`  
**وضعیت این PR:** فقط manifest و گزارش فنی؛ انتقال باینری و Unity import انجام نشده است.

## نتیجه قطعی فعلی

۲۹ فایل مادر با مجموع **1,642,106,429 بایت** در مخزن خصوصی staging نگهداری می‌شوند. SHA-256 هر ۲۹ فایل با `SHA256SUMS.txt` برابر است: **۲۹ PASS، صفر FAIL، صفر checksum گمشده**. فایل‌های مادر در جریان ممیزی تغییر نکرده‌اند.

ممیزی استاتیک قبلی:
- ۲۳ ZIP container شامل nested ZIPها شناسایی و با محدودیت مسیر، لینک، عمق و اندازه استخراج شدند.
- ۳۸۲ فایل داخلی فهرست شدند.
- ۱۵ مدل مستقیماً با parser استاتیک GLB/USDZ شناسایی شدند: ۱۴ GLB و یک USDZ.
- ۸ گروه hash تکراری در اعضای تصویری یافت شد.
- خطای CRC/استخراج ZIP ثبت نشد.
- یک RAR داخل بسته MPX برای استخراج و بازرسی کامل باقی مانده بود؛ اجرای جدید pipeline برای حل همین نقص در شاخه forensic مستقل در حال QA است.

**نکته مهم:** شمارش‌های Mesh/Vertex/Triangle در جدول‌ها از parser استاتیک GLB/USDZ است؛ این داده‌ها معادل DCC visual inspection یا Unity import نیستند. FBX/OBJ/PLY هنوز در همه موارد parse و ارزیابی کامل نشده‌اند.

## ماتریس تصمیم اولیه

| # | بسته | ماهیت/کاربرد احتمالی در DEAD-EARTH | تصمیم فعلی |
|---:|---|---|---|
| 1 | `72-roof.zip` | قطعه سقف معماری برای ساختمان‌های Red Bay | توقف تا روشن‌شدن مالکیت منبع SFM |
| 2 | `Stormtrooper_Imperial_Helmet_Oscar_creativo.usdz` | کلاه Stormtrooper / مدل IP ثالث | قرنطینه حقوقی؛ خارج از تولید |
| 3 | `a-map-for-a-shooter-a-city-with-streets.zip` | محیط شهر/خیابان برای فصل شهری آینده | صفحه منبع و مجوز هنوز تطبیق قطعی نشده |
| 4 | `a_pile_of_clay.glb` | توده گل/رس برای ساحل و مسیر جنگلی | نامزد مشروط؛ حفظ نقشه‌های 4K تا پروفایل |
| 5 | `aaa-crate-finished.zip` | جعبه تدارکات/ذخیره‌سازی | نامزد مشروط؛ صفحه مجوز پیدا نشده |
| 6 | `abandoned_city_street_for_games.glb` | قطعه خیابان شهر متروکه | مجوز Free Standard و حقوق منبع باید ثبت/بازبینی شود |
| 7 | `bell-boeing-v-22-osprey-military-helicopter.zip` | سیلوئت یا لاشه V-22 در فاصله دور | نامزد مشروط؛ تطبیق مستقیم صفحه/مقیاس لازم |
| 8 | `bird-footprint-soft-mud-raby-wirral-2.zip` | ردپای پرنده در گل؛ بهتر است به decal/height stamp تبدیل شود | مجوز سازنده و هندسه PLY هنوز بررسی نشده |
| 9 | `blacktail.zip` | مدل سلاح Blacktail مشتق از Resident Evil | قرنطینه IP ثالث |
| 10 | `blue-archive-kaiser-pmc-military-robots.zip` | ربات/مک مکانیکی Blue Archive | قرنطینه IP و عدم تطابق هنری |
| 11 | `boeing_ch-47_chinook_military_transport_aircraft.glb` | هلیکوپتر/لاشه ثابت در صحنه | نامزد مشروط؛ ۸ متریال و کمبود نقشه‌های PBR بررسی شود |
| 12 | `clone-vulcanic-shock-trooper-phase-ii.zip` | شخصیت Clone Trooper از Star Wars | قرنطینه IP ثالث |
| 13 | `clover_spring.glb` | پوشش گیاهی کلوور/کف زمین | نامزد محیطی؛ هندسه بسیار سنگین و binding تکسچر باید اصلاح شود |
| 14 | `combine_hazmat.glb` | شخصیت Hazmat با استایل Combine | قرنطینه IP/استایل؛ ۱۱۷ استخوان و ۱۷ متریال از سقف اولیه بالاتر |
| 15 | `crash-of-a-b-17.zip` | صحنه سقوط بمب‌افکن جنگ جهانی دوم | فقط مرجع تاریخی؛ با روایت معاصر Chapter 01 تطابق مستقیم ندارد |
| 16 | `dry-mud-pbr-material.zip` | متریال PBR گل خشک | نامزد قوی متریال؛ آزمون seam/channel در URP لازم |
| 17 | `girl-cartoon-cyber-by-oscar-creativo.zip` | کاراکتر کارتونی/سایبر | توقف حقوقی به دلیل تعارض CC-BY با عبارت personal-use/all-rights-reserved |
| 18 | `gravel-rally-tree-pack-27-trees-3-seasons.zip` | مجموعه درخت؛ انتخاب گونه‌های سازگار با جنگل هیرکانی | نامزد قوی با Attribution؛ نیازمند LOD/impostor و جداسازی گونه‌ها |
| 19 | `gray-big-rock.zip` | سنگ فوتوگرامتری برای ساحل/جنگل | نامزد محیطی؛ parse هندسه و collision لازم |
| 20 | `grundig-radio-fr-250-free-am-fm-sw.zip` | رادیوی موج کوتاه برای روایت/ارتباطات/Echo Trace | نامزد Prop؛ مقایسه با Radio فعلی و برند/مجوز لازم |
| 21 | `laser-headphones.zip` | هدفون با طراحی نئونی/سایبر | خارج از مسیر تولید فعلی؛ عدم تطابق سبک |
| 22 | `med-kit.glb` | جعبه کمک‌های اولیه/آیتم inventory | نامزد فنی قوی؛ تطبیق دقیق صفحه Sketchfab هنوز مبهم |
| 23 | `mud-material.zip` | متریال PBR گل مرطوب | نامزد قوی؛ مقایسه با Dry Mud و کتابخانه فعلی |
| 24 | `office_is_old_abandoned_free.glb` | محیط داخلی دفتر/اتاق کنترل متروکه | نامزد فصل بعد؛ نیازمند شکستن مش و اصلاح UV/متریال |
| 25 | `old-tin-barrel.zip` | بشکه فلزی کهنه برای clutter صنعتی ساحلی | نامزد Prop با Attribution |
| 26 | `overwatch_-_sentinel_gun_sombra.glb` | سلاح مشتق از Overwatch | قرنطینه IP ثالث و بودجه هندسی |
| 27 | `sig-sauer-mpx.zip` | مدل سلاح واقعی SIG Sauer MPX | توقف تا تأیید کتبی سازنده و بازبینی برند؛ RAR هنوز نیازمند QA استخراج |
| 28 | `simple_grass_chunks.glb` | قطعات چمن/پوشش زمین | نامزد محیطی؛ BaseColor binding و UV/LOD باید اصلاح شود |
| 29 | `soldier_character.glb` | مش سرباز بدون Rig | playable نیست؛ Rig/weights/animation از صفر نیاز دارد، پس از حقوق و طراحی |

## نکات مهندسی مهم

### شخصیت‌ها
هیچ‌یک از فایل‌های این مجموعه فعلاً به‌عنوان کاراکتر playable تأیید نشده‌اند. برای نمونه:
- `soldier_character.glb`: حدود 22,793 tris، پنج متریال، اما بدون Skin و Animation.
- `combine_hazmat.glb`: حدود 64,961 tris، 117 joint، 17 material؛ فراتر از پروفایل اولیه کاراکتر موبایل.
- `blacktail.glb`: 8 joint و بدون clip؛ ماهیت آن سلاح مشتق از یک IP ثالث است، نه بدن کاراکتر.

Retopology و Rigging خودکار بدون بررسی deformation loops، bind pose، weight normalization، shoulder/hip deformation و weapon sockets تأیید نمی‌شود. ابتدا باید تناسبات و silhouette با Art Bible فصل مربوطه تطبیق داده شوند؛ سپس اسکلت Humanoid، وزن‌دهی و clipهای لازم به‌صورت نسخه مشتق مستقل ساخته و تست شوند.

### بافت و متریال
هیچ رزولوشنی به‌صورت پیش‌فرض کوچک نمی‌شود. تصمیم بر اساس texel density و projected screen coverage است:

`T = (texture_pixels / UV_coverage)`, سپس `screen_texel_ratio = T / projected_pixels`.

برای هر دارایی، تصمیم 4K→2K یا 2K→1K فقط پس از بررسی اندازه روی صفحه، mip chain، حافظه GPU و نمای نزدیک گرفته می‌شود. حفظ سورس 4K الزامی است؛ derivative runtime در مسیر جداگانه قرار می‌گیرد.

### هندسه و Runtime
بودجه‌های اولیه Art Bible پروژه برای Android/URP راهنما هستند، نه حکم کور:
- دشمن Humanoid: LOD0 حدود 12–20k tris؛ LOD1 حدود 6–10k؛ LOD2 حدود 2–4k.
- سلاح استاندارد: حدود 8–18k tris.
- قطعه محیطی ماژولار: حدود 1–8k tris.
- clutter کوچک: حدود 100–1.5k tris.

مدل‌های clover/tree/grass باید با impostor، GPU instancing، alpha clipping، culling و کنترل overdraw سنجیده شوند. Colliderهای gameplay از نسخه low-poly/primitive جدا ساخته می‌شوند؛ collider پیچیده به‌طور پیش‌فرض از render mesh گرفته نمی‌شود.

## قفل‌های حقوقی و مجوز

«Free download» به‌تنهایی مجوز تجاری یا اجازه ویرایش را اثبات نمی‌کند. Sketchfab بین CC0، CC-BY، CC-BY-NC، CC-BY-ND، CC-BY-SA و مجوزهای فروشگاه مانند Standard و Editorial تمایز می‌گذارد. برای CC-BY باید attribution سازنده/مدل/Sketchfab همراه دارایی باقی بماند. مجوز Standard هم محدودیت‌هایی مثل منع توزیع مدل به‌صورت standalone و منع نقض حقوق IP ثالث دارد. منبع: [Sketchfab License Agreement](https://sketchfab.com/licenses) و [تعریف انواع لایسنس قابل دانلود](https://sketchfab.com/blogs/community/refine-downloadable-model-searches-with-new-license-filters/).

هر دارایی با franchise/brand مشخص یا متن متعارض در صفحه سازنده تا بررسی حقوقی در quarantine باقی می‌ماند؛ برچسب CC روی یک صفحه لزوماً ثابت نمی‌کند uploader مالک IP underlying است.

## وضعیت تحویل / کارهای انجام‌نشده

این شاخه مقصد فعلاً فقط پرونده ممیزی و manifest را نگه می‌دارد. اتصال فعلی GitHub در این محیط فایل‌های باینری 1.64GB را از مخزن خصوصی staging به مقصد انتقال نمی‌دهد، و Unity Editor 6000.7.1f1 در این نشست قابل اجرا/کنترل نیست. بنابراین موارد زیر صادقانه **انجام‌نشده** هستند:
- انتقال واقعی باینری‌های ۲۹ بسته به مخزن مقصد؛
- اجرای استخراج RAR نهایی و تأیید فایل‌های داخلی آن در گزارش موفق جدید؛
- DCC preview نهایی برای همه فرمت‌ها در run اصلاح‌شده؛
- ساخت derived retopology/LOD/normal/material/collider؛
- اجرای Unity importer و تولید `.meta` توسط خود Unity؛
- ساخت Prefab و اتصال به Scene/Addressables/Resources؛
- اجرای EditMode/PlayMode و Android device profiling.

**هیچ فایل موجود، .bytes، prefab، scene، GUID، ID یا منبع اجرایی پروژه جایگزین نشده است.** فایل مادر محفوظ است. تا زمانی که باینری واقعاً در مقصد موجود و Unity import/QA پاس نشده، هیچ‌یک از ۲۹ دارایی را runtime-ready اعلام نکن.

## مسیر تکمیل صحیح

1. بازیابی و انتقال باینری از staging با مجوز read به staging در runner مقصد، با hash قبل/بعد برابر.
2. نگهداری اصل هر بسته در `Assets/ArtSource/.../Source/` یا مخزن آرشیوی LFS؛ مشتق‌ها در `Derived/` و فایل‌های runtime در مسیر canonical تعریف‌شده پروژه.
3. بازبینی دقیق FBX/OBJ/PLY/GLB/USDZ در نسخه پین‌شده Blender/Assimp و ثبت نماهای front/side/back/close-up.
4. ثبت Material/Texture/UV/Rig/Animation report به‌ازای تک‌تک Meshها، نه فقط فایل مادر.
5. ساخت asset derivatives غیرمخرب، Unity import با presetهای پروژه، تولید .meta توسط Unity، اجرای audit سازگاری و تست performance.
6. قرار دادن هر asset در Scene فقط وقتی مکان داستانی و gameplay role مشخص دارد؛ هیچ مدل به صرف وجود فایل در محیط اضافه نمی‌شود.
7. PR جداگانه برای انتقال باینری و PR/commit بعدی برای مشتقات تأییدشده؛ هیچ promotion به main تا پاس‌شدن QA.

