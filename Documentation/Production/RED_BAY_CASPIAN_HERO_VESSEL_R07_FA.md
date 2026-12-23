# DEAD-EARTH — Red Bay Caspian Hero Fishing Vessel (R08)

**هدف:** ساخت یک دارایی محیطی شاخص برای ساحل جنوبی خزر / Red Bay که به‌جای blockout ابتدایی، ساختار ماژولار، سطوح PBR و سطوح جزئیات چندمرحله‌ای داشته باشد.

## تحویل هنری R08

مدل در پروژه 3D Jutsu ساخته و به‌صورت GLB و فایل منبع Blender ذخیره شده است. ابعاد هدف قایق 7.47 متر طول و 2.38 متر عرض است؛ محور طولی به سمت +X و واحد صحنه متر است.

| شاخص | مقدار ثبت‌شده |
|---|---:|
| مجموعه‌های مستقل ماژول / Prop | 19 |
| گروه‌های LOD | 19 |
| مثلث‌های LOD0 | 215,014 |
| مثلث‌های LOD1 | 63,141 |
| مثلث‌های LOD2 | 21,214 |
| Meshهای پایه پس از ادغام استاتیک | 22 |
| Meshهای کل شامل سه سطح جزئیات | 64 |
| UV coverage در audit | 100% |
| Material family | 12 |
| تصاویر texture بسته‌بندی‌شده | 36 |
| اندازه GLB در Revision 8 | 19,764,832 bytes |

### تغییرات هندسی مهم
- بدنه اصلی از یک پوسته ساده به hull loft هموارشده با 51 ایستگاه طولی و 15 نقطه مقطع در هر ایستگاه ارتقا یافته است.
- مجموعه پیشران عقب شامل shaft، stern tube، P-bracket، rudder و پروانه سه‌پره اضافه شده است.
- جزئیات تعمیرات بدنه شامل patch plate، weld bead، rivet، خوردگی موضعی و waterline boot stripe اضافه شده‌اند.
- تجهیزات عرشه شامل bow windlass، gypsy، زنجیر مهار، fairlead، چراغ‌های عرشه و اجزای mooring کامل‌تر شده‌اند.
- wheelhouse دارای radar، GPS، آنتن، گسکت و trim شیشه، conduit و grab rail است.
- هویت مکانی با registration، draft marking و hazard marking برای RB-07 تعریف شده است.
- مجموعه‌های طناب، تور، buoy، fuel drum، anchor، lifebuoy، searchlight، نردبان ترانسوم و crateها به‌صورت ماژولار حفظ شده‌اند.

## سطح مواد و تکسچر
12 متریال اشتراکی در یک زبان بصری واحد استفاده می‌شود. برای هر خانواده، Base Color، Roughness و Tangent-space Normal به‌صورت تصاویر بسته‌بندی‌شده داخل فایل Blender نگهداری شده‌اند؛ رزولوشن‌ها 512 یا 1024 هستند. این‌ها تکسچرهای procedural هستند، نه ادعای photogrammetry یا اسکن واقعی.

## ساختار LOD
برای هر یک از 19 assembly root، سه گره فرزند با نام‌های پایه `LOD0`، `LOD1` و `LOD2` ساخته شده‌اند. Blender برای یکتا بودن نام‌های گره‌ها suffixهایی مانند `LOD0.001` اضافه می‌کند؛ importer یونیتی این suffix عددی را تشخیص می‌دهد.

| سطح | منبع | مثلث |
|---|---|---:|
| LOD0 | هندسه کامل هر assembly | 215,014 |
| LOD1 | نسخه Decimate شده با هدف تقریبی 30% | 63,141 |
| LOD2 | نسخه Decimate شده با هدف تقریبی 10% | 21,214 |

این اعداد برای سه نسخه جایگزین هستند و نباید با هم به‌عنوان تعداد مثلث‌های هم‌زمان runtime جمع زده شوند. LODGroups واقعی Unity هنگام اجرای importer ساخته می‌شوند، نه در فایل GLB.

## ورود به Unity

فایل GLB باید در این مسیر قرار گیرد:

`Assets/ArtSource/RedBay/HeroVessel/DE_RB_Caspian_Fishing_Vessel_Hero.glb`

سپس در Unity 6400.7.1f1:

1. صبر کن تا glTFast فایل GLB را import کند و prefab/scene source در Project ظاهر شود.
2. از منوی `DEAD-EARTH → Production → Create Red Bay Hero Vessel Prefab` استفاده کن.
3. بعد از ساخت، `DEAD-EARTH → Production → Validate Red Bay Hero Vessel Prefab` را اجرا کن.
4. prefab را در محیط تست جداگانه بررسی کن: scale و orientation، LOD transition، برخورد hull/deck/wheelhouse، clipping و Android performance.

Importer، prefab غیرمخرب می‌سازد و اگر prefab هم‌نام از قبل وجود داشته باشد آن را overwrite نمی‌کند. برای hull/deck/wheelhouse و propها از BoxColliderهای محدود و کم‌هزینه استفاده می‌کند و MeshCollider متراکم تولید نمی‌کند. هیچ mission scene، objective، spawn، patrol، save یا progression file توسط این ابزار باز یا ذخیره نمی‌شود.

## مرز اعتبارسنجی

- GLB و Blender source در 3D Jutsu Revision 8 export شده‌اند.
- ساخت Unity prefab هنوز در Unity Editor اجرا نشده است.
- C# importer در محیط حاضر با Unity compile نشده؛ CI Unity و device profiling نیز نیازمند Unity license و اجرای واقعی Editor است.
- فایل هنوز runtime-ready یا gameplay-integrated اعلام نمی‌شود؛ خروجی manifest عمداً `unity_prefab_built=false` و `runtime_ready=false` نگه داشته است.
- این تحویل یک procedural hero-environment asset ارتقایافته است؛ هنوز معادل یک hero asset فوتوگرامتری استودیویی یا تأییدشده برای انتشار AAA نیست. کنترل هنری نهایی، برخوردها، transitionها و performance باید داخل Unity بررسی شوند.

## پروژه منبع
3D Jutsu project: https://higgsfield.ai/3d-jutsu/e669b39b-83cb-4b7b-bca3-6ab0bcd53166

