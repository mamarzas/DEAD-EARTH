# DEAD-EARTH — Caspian Fishing Vessel Asset Family

**تاریخ:** 2026-12-23  
**هدف Unity:** 6000.7.1f1 / URP 17.7.0 / glTFast 6.21.0  
**وضعیت:** دارایی سه‌بعدی در پروژهٔ 3D Jutsu ساخته و ممیزی ساختاری شده؛ GLB هنوز به‌عنوان فایل باینری در مخزن commit نشده و Bake در Unity Editor اجرا نشده است.

## هدف تولید

یک مدل مادر برای کشتی ماهیگیری متروکهٔ ساحل خزر ساخته شده تا از یک تولید واحد، مجموعه‌ای از Prefabهای قابل استفادهٔ مجدد به‌دست آید. این بسته صرفاً محتوای هنری است؛ هیچ منطق بازی، مأموریت، Objective، مسیر گشت، Spawn، Save، NavMesh یا Scene بازی را تغییر نمی‌دهد.

## محتوای خروجی مؤلفه‌ای

- یک Hero Asset: کشتی ماهیگیری کاسپین با بدنهٔ loft شده، کابین، پنجره‌ها، عرشه، ریل‌ها، آسیب بدنه، دکل، وینچ، بوم تور، تور ماهیگیری، تجهیزات پهلوگیری و جزئیات روایی.
- هجده ریشهٔ مستقل برای استخراج Prefab:
  1. MarineDieselEngine
  2. DeckWinchAssembly
  3. NetDrumFrame
  4. CaspianFishCrate
  5. WeatheredMooringBuoy
  6. HempRopeCoil
  7. CaspianAnchorAndChain
  8. OxideFuelDrum
  9. TornFishingNetSection
  10. DeckLadder
  11. MooringCleat
  12. DeckHatch
  13. RubberHullFender
  14. MarineLantern
  15. WovenFishBasket
  16. WreckedHullPlateSet
  17. DeckSeat
  18. CaspianNetFloatBundle

## ساخت و ممیزی واقعی مدل

پروژهٔ منبع: https://higgsfield.ai/3d-jutsu/09fec87f-5a4f-402e-aa97-fb06b0737fba  
نسخهٔ تأییدشده: revision 4  
نسخهٔ Blender سرویس: 5.2.5 LTS

گزارش ممیزی revision 4:
- Hero collection: 194 mesh object و 195 object در کل.
- Standalone kit: هجده root، شامل 134 mesh object.
- مجموع meshهای دو مجموعه: 328؛ هیچ mesh بدون UV layer در ممیزی پیدا نشد.
- چهارده تصویر بافت Base Color و Tangent Normal به‌صورت packed در فایل Blender.
- بافت‌های فلز، زنگ‌زدگی، رنگ بدنه و چوب 1024×1024؛ بوم و الیاف طناب 512×512.
- GLB خروجی ثبت‌شده در پروژه حدود 2.12 MB و فایل Blender حدود 4.58 MB است.

بافت‌ها procedural و tileable هستند؛ این خروجی photogrammetry، scan data یا material scan نیست. کیفیت نهایی باید در import واقعی glTFast و روی دستگاه هدف بررسی شود.

## ورود به Unity

1. revision 4 را از پروژهٔ 3D Jutsu به‌صورت GLB خروجی بگیر.
2. فایل را دقیقاً در مسیر زیر قرار بده:
   `Assets/ArtSource/RedBay/CaspianFishingVesselAssetFamily.glb`
3. Unity 6000.7.1f1 را باز کن و صبر کن glTFast فایل را به‌عنوان GameObject import کند.
4. منوی `DEAD-EARTH → Production → Import Caspian Vessel Asset Family` را اجرا کن.
5. برای ممیزی دوباره از `DEAD-EARTH → Production → Validate Caspian Vessel Asset Family` استفاده کن.

Builder فقط ریشه‌های نام‌گذاری‌شدهٔ `ASSET_...` را استخراج می‌کند؛ `PREVIEW_ONLY` و دوربین/نور/زمین ارائه وارد Prefabها نمی‌شوند. فایل GLB بیرون از Resources نگه داشته می‌شود. خروجی Prefabها در `Assets/Generated/CaspianVesselAssetFamily/Prefabs` قرار می‌گیرد.

Hero با MeshCollider غیرمحدب روی پوستهٔ بدنه ذخیره می‌شود؛ هر prop مستقل یک BoxCollider محاسبه‌شده از bounds محلی rendererها می‌گیرد. این colliderها صرفاً بخشی از Prefab هنری‌اند و هیچ Scene یا gameplay system به آن‌ها متصل نشده است.

## مرز تحویل و محدودیت‌ها

- منبع GLB در پروژهٔ 3D Jutsu آمادهٔ export است، اما فایل باینری در این commit مخزن قرار نگرفته است.
- Unity Editor bake، بررسی ظاهری Prefabها در Unity، LOD authoring، Android profiling، memory/render-thread budget و device QA هنوز انجام نشده‌اند.
- LOD1 ساخته نشده و این بسته نباید به‌عنوان LOD-complete معرفی شود.
- ساختار، UV، packed texture و وجود colliderها پس از bake توسط validator کنترل می‌شوند؛ این آزمون جایگزین visual art review، shading review یا performance acceptance نیست.
- هیچ Scene یا دادهٔ مأموریت تغییر نکرده است؛ ساخت Prefabها از منوی Editor و خارج از بازی انجام می‌شود.
