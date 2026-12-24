# بستهٔ دارایی کشتی ماهیگیری کاسپین — Red Bay

تاریخ تولید: ۲۳ دسامبر ۲۰۲۶
پروژهٔ مرجع سه‌بعدی: https://higgsfield.ai/3d-jutsu/e669b39b-83cb-4b7b-bca3-6ab0bcd53166
مقصد: Unity 6000.7.1f1 / URP 17.7.0

## هدف تولید

ساخت یک شناور ماهیگیری ساحلی با هویت تصویری دریای کاسپین و جداسازی اجزای آن به دارایی‌های قابل استفادهٔ مجدد. یک تولید واحد چند نوع خروجی می‌دهد: شناور قهرمان، ماژول‌های بدنه و کابین، تجهیزات صید، قطعات تعمیراتی و propهای مستقل.

این بسته صرفاً محتوای بصری محیط است. هیچ Mission، Scene، Objective، Save، AI، Spawn، NavMesh، Audio Routing یا Progression تغییر نمی‌کند.

## محتوای صحنهٔ مرجع

صحنه در Blender 5.2.5 LTS ساخته شده است. پیش‌نمایش ۱۵۰۰×۱۰۰۰ آن بازبینی شده و شکل کلی کشتی، کابین، سازهٔ تور، وینچ، نرده‌ها و جزئیات بدنه در رندر دیده می‌شوند.

- ۳۱۷ mesh object در گزارش صحنه
- ۱۳ ریشهٔ مستقل ماژول/prop با پیشوندهای MODULE_RB و PROP_RB
- GLB خروجی revision 2: حدود ۲٫۵۹ MB
- فایل Blender revision 2: حدود ۴٫۷۶ MB

این آمار تعداد آبجکت و حجم فایل است؛ polygon budget، draw-call budget، texture memory یا عملکرد موبایل را اثبات نمی‌کند.

### ریشه‌های مستقل

- MODULE_RB_Hull_Repair_Plates_And_Scupper_Details
- MODULE_RB_Marine_Diesel_Detailed_Inline4
- MODULE_RB_Wheelhouse_Helm_Station
- PROP_RB_Admiralty_Anchor_Heavy
- PROP_RB_FishCrate_Stackable_A
- PROP_RB_FishCrate_Stackable_B
- PROP_RB_Hemp_Rope_Coil_Heavy
- PROP_RB_Lifebuoy_Safety_Ring
- PROP_RB_Marine_Searchlight_Deck
- PROP_RB_Oxide_FuelDrum_200L
- PROP_RB_Transom_Boarding_Ladder
- PROP_RB_Trawl_Net_Panel_Modular
- PROP_RB_Weathered_Mooring_Buoy

## دریافت و ورود به Unity

۱. پروژهٔ سه‌بعدی را از لینک بالا باز کن و GLB را دانلود کن.
۲. در Unity دستور DEAD-EARTH / Production / Import Caspian Vessel GLB Source را اجرا و فایل GLB را انتخاب کن.
۳. بستهٔ com.unity.cloud.gltfast نسخهٔ 6.21.0 از قبل در Packages/manifest.json ثبت شده و برای import فایل GLB در Editor استفاده می‌شود.
۴. پس از پایان import، دستور Build Caspian Vessel Prefab Library را اجرا کن.
۵. دستور Validate Caspian Vessel Prefab Library را اجرا کن.

مسیر خروجی Prefabها:

- Assets/Generated/RedBayCaspianVessel/Prefabs/Hero
- Assets/Generated/RedBayCaspianVessel/Prefabs/Modules
- Assets/Generated/RedBayCaspianVessel/Prefabs/Props

گزارش build در Assets/Generated/RedBayCaspianVessel/BuildReport.json ایجاد می‌شود.

## مرز کیفیت و پذیرش

این نسخه یک مدل رویه‌ای high-detail / mid-poly برای ورود به مرحلهٔ production art است؛ تحویل نهایی AAA یا photogrammetry/scan-grade محسوب نمی‌شود. هندسه عمدتاً با پروفایل‌ها و اجزای مدل‌سازی‌شده ساخته شده و ظاهر فعلی هنوز نیازمند polish هنری، UV، تکسچر و QA موتور بازی است.

مواردی که Done ثبت نشده‌اند:

- Bake و QA مجموعهٔ BaseColor / Normal / Roughness / Metallic و بررسی texel density
- Topology cleanup، UV audit، weighted normals و بررسی non-manifold
- LOD0 / LOD1 / LOD2 واقعی با کاهش هندسهٔ کنترل‌شده؛ از تکرار یک mesh به‌عنوان LOD خودداری می‌شود
- Collision meshهای هدفمند؛ colliderهای envelope فقط برای propهای مستقل و به‌صورت موقت ساخته می‌شوند
- تأیید scale/orientation و material import در Unity Editor
- بررسی lightmap، batching، material slots، draw calls و profiling دستگاه Android
- بازبینی مستقل bow، stern، port، starboard و underside

## رفتار ابزار Unity

Builder فقط زیر Assets/ArtSource و Assets/Generated کار می‌کند. فایل GLB قبلی بدون تأیید جایگزین نمی‌شود. Prefabهای موجود حفظ می‌شوند. برای propهای مستقل، BoxCollider سادهٔ envelope فقط وقتی افزوده می‌شود که collider موجود نباشد. اجزای ساختاری بدنه collider خودکار نمی‌گیرند تا collision غیرواقعی تحمیل نشود.

هیچ Scene بازی باز، ذخیره یا ویرایش نمی‌شود. این ابزار LOD، gameplay logic یا برخورد دقیق هیدرودینامیکی تولید نمی‌کند.

## وضعیت تحویل

- صحنهٔ سه‌بعدی: ساخته شده و یک preview آن بازبینی شده است.
- GLB و Blender source: در پروژهٔ سه‌بعدی مرجع قابل دریافت‌اند.
- GLB در Git repository: هنوز اضافه نشده؛ باید از پروژهٔ سه‌بعدی دانلود و از منوی import وارد شود.
- Prefab bake در Unity: اجرا نشده و نیازمند Unity Editor است.
- Unity compile، runtime و Android profile: اجرا نشده‌اند.