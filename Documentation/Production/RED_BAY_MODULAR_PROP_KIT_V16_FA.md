# بسته دارایی ماژولار Red Bay — نسخه ۱۶

**تاریخ تولید:** 2026-12-24  
**پروژه Unity هدف:** Unity 6000.7.1f1 / URP 17.7 / Android  
**پروژه سه‌بعدی قابل ویرایش:** [3D Jutsu Red Bay Modular Prop Kit](https://higgsfield.ai/3d-jutsu/895865cb-e2af-4b80-a5fe-4e46c89e6ac8)  
**خروجی GLB دائمی:** https://media.makemancer.com/makemancer/assets/62266248-eae4-46f3-8694-04012bca5b03.glb  
**بسته کامل GLB + Blender + پیش‌نمایش + راهنما:** https://media.makemancer.com/makemancer/assets/2806e6c4-6dcf-4c8f-8809-aa1aead57001.zip

## دامنه و محتوا

این بسته ۲۰ ریشه پروپ اصلی برای Chapter 01 / Red Bay را در بر می‌گیرد:

1. مهمات‌دان (Ammo Crate)
2. جعبه میدانی (Field Case)
3. بشکه سوخت (Fuel Drum)
4. سنگر کیسه‌شنی (Sandbag Barricade)
5. مانع بتنی (Concrete Barrier)
6. سیم خاردار (Razor Wire Fence)
7. ژنراتور دیزلی (Diesel Generator)
8. ترمینال ارتباطی (Relay Terminal)
9. دکل رادیویی (Radio Mast)
10. گالن آب (Water Jerrycan)
11. جعبه پزشکی (Medical Case)
12. برانکارد (Field Stretcher)
13. فلر جاده‌ای (Road Flare)
14. تابلوی قرنطینه (Quarantine Sign)
15. کمد شواهد (Evidence Locker)
16. بیکن نقشه‌برداری ساحلی (Coastal Survey Beacon)
17. دستگاه ضبط شواهد Echo Trace
18. رادیوی دستی VHF
19. نورافکن سه‌پایه قابل حمل
20. تخته نقشه میدانی همراه قطب‌نما

علاوه بر این‌ها، مجموعه صحنه شامل ۱۹ ریشه شیء مربوط به قایق و عرشه Caspian است. برخی از این ریشه‌ها نسخه مستقل/متصل یا اجزای خانواده مشابه‌اند؛ بنابراین نباید آن‌ها را ۱۹ دسته کاملاً متمایز قلمداد کرد.

چهار دارایی ۱۷ تا ۲۰ به‌صورت افزوده برای نیازهای مأموریت و شواهد Red Bay ساخته شده‌اند. دستگاه Echo Trace به‌صورت سخت‌افزار واقعی میدانی طراحی شده و از رابط هولوگرافیک یا جلوه علمی‌تخیلی غیرمتناسب استفاده نمی‌کند.

## ساختار فنی GLB

- فرمت: GLB 2.0
- حجم: 17,002,372 بایت (حدود 16.2 MiB)
- Nodeها: 683
- Mesh definitionها: 603
- Materialها: 11
- تصویرهای بافت تعبیه‌شده: 3 PNG
- دوربین/چراغ/زمین review در خروجی نهایی: صفر
- جمع triangleها روی تمام mesh definitionها: 130,503

عدد triangle فوق جمع تعریف مش‌هاست؛ هر دو شاخه LOD و اجزای قایق را نیز شامل می‌شود و معادل تعداد مثلث‌های قابل‌مشاهده در یک فریم یا بودجه draw-call نیست.

## حسابرسی LOD

برای ۲۰ ریشه اصلی Red Bay، شاخه‌های جداگانه LOD0 و LOD1 ساخته شده‌اند. حسابرسی Blender نتیجه زیر را ثبت کرده است:

| معیار | مقدار |
|---|---:|
| LOD0 triangles (evaluated) | 51,368 |
| LOD1 triangles | 7,520 |
| نسبت LOD1 / LOD0 | 0.1464 |
| کاهش مثلث شاخه LOD1 | حدود 85.4٪ |
| ریشه‌های دارای هر دو LOD | 20 از 20 |

این مقایسه فقط برای ۲۰ پروپ اصلی است. کیفیت silhouette هر LOD، فاصله تعویض سطح جزئیات، overdraw، draw call، GPU/CPU، حافظه و رفتار واقعی روی دستگاه اندروید هنوز باید در Unity پروفایل شوند.

## مسیر و روش وارد کردن در Unity

خروجی GLB را از لینک دائمی بالا دریافت کنید و در مسیر زیر قرار دهید:

`Assets/ArtSource/RedBay/Generated/DEAD_EARTH_RedBay_PropKit_v16.glb`

کد Editor-only افزوده‌شده در این شاخه:

`Assets/Editor/RedBayModularPropKitImporter.cs`

در Unity 6000.7.1f1، پس از import توسط glTFast:

1. منوی **DEAD-EARTH → Production → Import Red Bay Modular Prop Kit v16** را اجرا کنید.
2. کد برای ۲۰ ریشه اصلی، prefabهای مجزا و افزایشی در `Assets/Generated/RedBayModularPropKitV16/Prefabs/` ایجاد می‌کند.
3. برای هر prefab، LODGroup دو سطحی را از شاخه‌های LOD0/LOD1 می‌سازد و یک BoxCollider اولیه را از bounds شاخه LOD0 محاسبه می‌کند.
4. منوی **DEAD-EARTH → Production → Validate Red Bay Modular Prop Kit v16 Prefabs** را اجرا و گزارش Console را ذخیره کنید.

Colliderها proxy اولیه‌اند، نه collider تأییدشده گیم‌پلی. شکل و اندازه آن‌ها باید برای پوشش، تعامل، فیزیک و ناوبری در صحنه بازبینی شوند. Thresholdهای LOD فعلی نیز مقادیر اولیه‌اند و باید برای دستگاه‌های هدف اندازه‌گیری و تنظیم شوند.

## مرز تغییرات و ایمنی

Importer صرفاً prefabهای کاندید را به‌صورت افزایشی تولید می‌کند. این کد:
- صحنه‌ها یا Build Settings را تغییر نمی‌دهد؛
- `Landing.json`، Objectiveها، Patrolها، شناسه‌ها، ذخیره‌ها یا پیشرفت کمپین را تغییر نمی‌دهد؛
- به prefabها یا مدل‌های موجود Ajax دست نمی‌زند؛
- assetهای موجود Red Bay را overwrite یا حذف نمی‌کند؛
- هنوز اشیاء را در mission scene قرار نمی‌دهد و runtime model lookup را تغییر نمی‌دهد.

## وضعیت اعتبارسنجی

**انجام‌شده در ابزار مدل‌سازی:** تولید scene revision 16، ساخت چهار پروپ افزوده‌شده، ایجاد LOD0/LOD1 برای ۲۰ ریشه، حسابرسی مثلث LOD، بررسی UVهای مش‌های جدید/مانع بتنی، خروجی GLB و parse ساختار GLB، حذف دوربین‌ها/چراغ‌ها/زمین review، تولید فایل Blender و دو تصویر پیش‌نمایش.

**هنوز انجام‌نشده:** Unity Editor import/compile، اجرای importer، ساخت prefab در AssetDatabase، بررسی بصری متریال‌ها داخل Unity، بررسی collider fit، Scene placement، NavMesh/interaction test، Play Mode، Android build و profiling دستگاه واقعی.

بنابراین این commit و بسته، دارایی‌ها و مسیر ورود به پروژه را آماده می‌کنند؛ به‌تنهایی اثبات‌کننده اتصال نهایی یا تأیید کیفیت درون‌بازی نیستند.
