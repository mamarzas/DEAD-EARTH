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
- دهانه‌ی مرکزی واقعی با عرض 6.4 متر و ارتفاع 4.1 متر.
- مش arch از حلقه‌ی سنگی جلو/عقب، ضخامت بیرونی و سطح داخلی تونل ساخته می‌شود.
- LOD0 با 96 segment و LOD1 با 24 segment.
- MeshCollider غیرمحدب فقط روی مش arch قرار می‌گیرد؛ BoxCollider سراسری روی دهانه ممنوع است، چون مسیر عبور بازیکن را مسدود می‌کند.

**Echo Trace Recorder**
- envelope هدف: 0.12×0.19×0.05 متر.
- chassis، محافظ لاستیکی گوشه‌ها، دو لایه‌ی نمایشگر، rotary selector، دکمه‌ها، speaker ports، پایه و آنتن، درِ باتری و fastenerها مش‌های جدا دارند.
- pivot در پایین مدل و BoxCollider در ابعاد pickup قرار می‌گیرد.

## محدودیت واقعی تولید ابری

سه مدل Meshy برای همین دارایی‌ها ساخته و تکسچر شدند، اما مرحله‌ی دانلود GLB با پیام `Please upgrade plan to download models` از طرف حساب Meshy رد شد. بنابراین آن مدل‌های ابری به مخزن منتقل نشده‌اند و در این بسته به‌عنوان فایل سه‌بعدی تحویل‌شده معرفی نمی‌شوند.

مصرف اعتبار Meshy در این تلاش: 48 از 49؛ مانده: 1. هیچ خرید یا ارتقای پلنی انجام نشده است. به‌جای وانمودکردن به تحویل GLB، مسیر قابل بازتولید داخل مخزن با Editor Builder اضافه شده است.

## وضعیت پذیرش

وضعیت فعلی: **Source Builder موجود است؛ Bake در Unity انجام نشده است.**

این یعنی هنوز ادعا نمی‌کنیم prefab، mesh، texture یا material نهایی روی دیسک ساخته و بازبینی شده است. اجرای منوی Build در Unity Editor لازم است. پس از آن منوی Validate باید اجرا شود و شمارش واقعی Mesh/triangles، UV، normals، tangents، LOD و collider ثبت گردد.

### گیت‌های باز

1. اجرای Builder و تأیید ساخته‌شدن سه prefab و تمام وابستگی‌ها.
2. بازبینی بصری Annex، ضخامت دیوار، بازشوها، در، cage و خوانایی متریال.
3. عبور دادن بازیکن از دهانه‌ی غار از هر دو سمت و بررسی برخورد واقعی MeshCollider.
4. بررسی مقیاس، pivot و خوانایی recorder در فاصله‌ی دوربین gameplay.
5. نصب در مختصات Manifest فقط پس از تأیید بصری/برخورد؛ سپس بررسی NavMesh و اتصال به objectiveها.
6. بررسی نهایی LOD و هزینه‌ی رندر روی سخت‌افزار هدف.

تا عبور از این گیت‌ها، هر سه دارایی در وضعیت **Needs Upgrade / Unverified** باقی می‌مانند؛ نه Production Ready.

Manifest ماشینی:
`Documentation/Production/RED_BAY_CHAPTER01_HERO_ASSETS_2026-12-24.json`

تست‌های source-level:
`scripts/tests/test_red_bay_chapter01_hero_assets.py`
