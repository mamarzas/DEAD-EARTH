# گزارش جست‌وجو و انتخاب دارایی‌ها/ابزارهای GitHub برای DEAD-EARTH

تاریخ بررسی: 2026-12-30  
مخزن مرجع: \`mamarzas/DEAD-EARTH\`، شاخهٔ \`main\`  
هدف: Unity 6000.7.1f1 / URP 17.7.0 / Android / بازی آفلاین تک‌نفره

## دامنه و روش غربال

در دو گذر جست‌وجوی GitHub، 20 پرس‌وجوی عمومی به 1,001 مخزن یکتای کاندید و گذر قبلی 15 پرس‌وجوی دیگر به 908 نتیجه یکتا رسید. این دو عدد هم‌پوشانی دارند و نباید با هم جمع شوند. این آمار، تعداد نتایج کشف اولیه است، نه ادعای بازبینی عمیق همهٔ مخزن‌ها.

غربال واقعی بر اساس نیازهای موجود پروژه انجام شد: سازگاری Unity/Android، جلوگیری از importer یا audio manager موازی، مجوز استفادهٔ تجاری، حفظ Lore، وابستگی‌های فعلی، اندازهٔ باینری و داشتن مسیر اعتبارسنجی قابل‌اجرا.

## نتیجهٔ انتخاب‌ها

### 1. Poly Haven CC0 props — Materialization در این PR

18 مدل از قبل در کاتالوگ داخلی پروژه با کاربرد داستانی مشخص، شناسهٔ منبع، اندازه و Git blob SHA-1 پین شده بودند. این PR همان کاتالوگ را واقعاً materialize می‌کند؛ مدل‌ها در \`AssetStaging/Community/PolyHaven-CC0-Props\` می‌مانند و هنوز به Unity Runtime وارد نمی‌شوند.

گروه‌های استفاده:
- Red Bay / outpost: ژنراتور، جعبهٔ برق، جعبهٔ utility، گالن سوخت، جعبهٔ مهمات و دو چراغ صنعتی.
- درمانگاه/روایت بازماندگان: تخت بیمارستانی، ویلچر و عصا.
- لجستیک و تعمیرات: چرخ‌دستی، قفسهٔ فولادی، میز فلزی، گیرهٔ کارگاهی، crowbar و کیسهٔ سیمان.
- خط درختی مه‌آلود: درخت خشک و کندهٔ درخت.

موارد تکراری با دارایی‌های موجود پروژه (barrel، crate، pipe، FieldRadio و plank) عمداً از انتخاب حذف شده‌اند. صفحهٔ رسمی Poly Haven مجوز CC0 را برای دارایی‌های اصلی اعلام می‌کند و استفادهٔ تجاری را مجاز می‌داند؛ Source URL هر مدل در کاتالوگ حفظ می‌شود.

### 2. Khronos glTF Validator — استفادهٔ مجدد، نه نصب دوباره

پروژه از قبل \`Tools/AjaxPipeline/validate_glb.mjs\` و نسخهٔ \`gltf-validator@2.0.0-dev.3.10\` را در مسیر Ajax دارد. PR جدید همان validator را برای 18 مدل اجرا می‌کند. importer یا validator موازی وارد نمی‌شود.

### 3. glTFast و Meshopt — نگه‌داشتن مسیر فعلی Unity

پروژه از قبل \`com.unity.cloud.gltfast 6.21.0\` و \`com.unity.meshopt.decompress 0.3.0-exp.1\` را pin کرده است. یک GLB importer دیگر فقط مسئولیت AssetDatabase را دوگانه می‌کند؛ بنابراین هیچ پکیج importer موازی اضافه نشده است.

### 4. MOSS-SoundEffect v2.0 — گزینهٔ AI برای Authoring صدا، نه Runtime

MOSS یک مدل Text-to-Audio برای افکت‌های غیرگفتاری است: ambience، صدای محیط شهری، موجودات و کنش‌های انسانی. نسخهٔ 2 خروجی تا 30 ثانیه و 48 kHz می‌دهد و کد/وزن‌های منتشرشده با Apache-2.0 معرفی شده‌اند. این مدل جایگزین TTS و دیالوگ نیست و نباید وارد Player Android یا Unity Runtime شود.

تصمیم فعلی: مدل به‌عنوان ابزار اختیاری Authoring ثبت شده، اما وزن‌ها دانلود نشده و هیچ صدایی با آن تولید نشده است. دلیل: بستهٔ 16تایی تنفس/ضربان و 8 صدای Red Bay/Score در PR جداگانهٔ شمارهٔ 156 materialize شده‌اند؛ تکرار آن‌ها ارزش ندارد. MOSS برای نیازهای واقعاً خالی آینده مثل صدای غیرکلامی دشمن، محیط صنعتی یا لایه‌های عملیاتی مناسب‌تر است. اجرای محلی به سخت‌افزار GPU و چندین گیگابایت وزن نیاز دارد؛ دانلود یا تولید محتوا در این تغییر انجام نشده است.

قالب Prompt Authoring پیشنهادی برای آینده:
- Lore/Location: Chapter 01، Red Bay communications outpost، ساحل خزر پس از رخداد BLACKTIDE.
- Content: فقط یک افکت غیرگفتاری؛ هیچ دیالوگ، موسیقی، ملودی، watermark یا صدای انسانِ قابل‌شناسایی.
- Timing: رخداد اصلی با زمان شروع و پایان مشخص؛ انتهای فایل با tail طبیعی، نه fade مصنوعی اجباری.
- Audio: mono 48 kHz source، dynamic range طبیعی، بدون clipping؛ در Unity مسیر spatialization، attenuation، obstruction و bus از \`DeadEarthAudioDirector\` عبور می‌کند.
- Integration: هر خروجی باید ID پایدار، checksum، مدت، sample rate، channel count، توضیح کاربرد، نسخهٔ منبع و آزمون loudness/true-peak داشته باشد.

### ابزارهایی که عمداً اضافه نشدند

- مخزن‌های عمومی دارای Unity serialized-file parsers یا AssetStudio جایگزین Unity Editor نیستند و برای ساخت GUID معتبر مناسب نیستند.
- ابزارهای عمومی GUID regeneration عمداً استفاده نشدند؛ تغییر GUID می‌تواند referenceهای serialized را خراب کند.
- Datasetهای صوتی خامِ تنفس/سرفه/ضربان انسان به‌صورت خودکار Asset بازی نمی‌شوند. مجوز محتوا، حریم خصوصی، consent، provenance و تناسب با طراحی بازی باید جداگانه سنجیده شود.
- مدل‌های AI با مجوز Non-Commercial برای بازی تجاری پذیرفته نمی‌شوند.
- پکیج‌های AI/Audio پولی یا دارای اعتبار حساب، بدون برآورد هزینه و تأیید بودجه اجرا نمی‌شوند.

## .meta و مرز Import

ممیزی مجدد شاخهٔ اصلی در زمان این بررسی 50 payload فاقد \`.meta\` و صفر فایل core فاقد metadata گزارش کرد. این 50 مورد asset payload هستند، نه script/scene/prefab اصلی. Unity Editor هنگام import شناسهٔ یکتا و فایل \`.meta\` می‌سازد؛ GUIDها را دستی یا با Regenerator تولید نکنید.

به همین دلیل مدل‌های جدید در \`AssetStaging\` قرار می‌گیرند و هنوز در \`Assets/\` نیستند. پس از تأیید محتوا و باز شدن پروژه در Unity 6000.7.1f1، مرحلهٔ promotion باید با Editor import واقعی انجام شود و \`.meta\`های تولیدشده همراه فایل‌ها commit شوند.

همچنین PR #156 روی شاخهٔ خودش 24 فایل WAV واقعی دارد: 16 physiological، شش SFX و دو cue موسیقی. آزمون materializer و hashهای منبع موفق بوده‌اند؛ PR هنوز Draft و جدا از main است. تا merge شدن آن، main همچنان ممکن است گزارش 0/16 بدهد.

## Gateهای اجباری پیش از Production

1. Hash / byte count / Git blob SHA-1 دقیقاً با منبع پین‌شده برابر باشد.
2. GLB 2.0 container و embedded images معتبر باشند.
3. Khronos glTF validation بدون error باشد.
4. Unity 6000.7.1f1 با glTFast 6.21.0 واقعاً import کند و \`.meta\` بسازد.
5. مقیاس متر، محور، pivot، ground contact، normals/tangents، UV، PBR و تعداد materialها در Editor بازبینی شوند.
6. LOD، collider، draw calls، حافظهٔ texture/mesh و زمان frame روی Android اندازه‌گیری شوند.
7. جایگاه هر شیء با Red Bay/Quarantine Docks lore و mission requirement تطبیق داده شود.

این PR فقط Gateهای منبع و GLB ایستا را اجرا می‌کند؛ هیچ مدل به prefab/scene/gameplay runtime ارتقا داده نمی‌شود.
