# بستهٔ تولید چنددارایی کشتی ماهیگیری خزر — Red Bay

## خروجی هنری

یک شناور ماهیگیری ساحلی با هویت بصری جنوب خزر ساخته شده است: بدنهٔ فولادی رنگ‌خورده و نمک‌زده، خط آب و رسوبات، کابین فرمان، پنجره‌های دودی، پورت‌هول، رادار و دکل، چراغ‌های ناوبری، دودکش، نرده‌های فرسوده، گنتری صید ترال، وینچ و کابل، پروانه، سکان و تجهیزات مهار.

طراحی عمداً یک «شیء مادر» منفرد نیست؛ قطعات مستقل و قابل استفادهٔ مجدد نیز از همان زبان هنری ساخته شده‌اند تا هزینهٔ ساخت محیط ساحلی بعدی کاهش یابد.

## لینک منبع سه‌بعدی

- پروژهٔ قابل بازبینی و ویرایش: https://higgsfield.ai/3d-jutsu/e7cda191-2a7e-4ee8-b806-d6f01577ff99
- Revision تحویل‌شده: **4**
- خروجی GLB: **4,247,440 bytes** (حدود 4.25 MB)
- منبع Blender: **7,959,310 bytes** (حدود 7.96 MB)
- صحنه: 601 آبجکت؛ 525 مش؛ 55 Curve؛ 13 متریال اختصاصی RB_PBR_*.
- گروه‌بندی: 16 ریشهٔ دارایی، 12 آبجکت proxy برخورد، چهار مش LOD جایگزین برای بدنه و کابین.

> محدودیت تحویل: فایل‌های باینری GLB و BLEND در پروژهٔ سه‌بعدی ذخیره شده‌اند، اما از محیط اتصال فعلی نتوانستم آن‌ها را به‌صورت بایت به GitHub منتقل کنم. بنابراین در این PR مسیر مقصد GLB و Importer یونیتی آماده است، ولی فایل GLB هنوز در مخزن قرار نگرفته است. تا زمانی که Revision 4 از پروژه دانلود و در مسیر زیر قرار نگیرد، هیچ Prefab تولیدشده‌ای را تحویل‌شده فرض نکنید:
>
> Assets/ArtSource/RedBay/CaspianTrawler/RB_CaspianTrawler_MultiAssetPack.glb

## خانواده‌های هدف برای استخراج در Unity

1. DE_RB_CaspianFishingTrawler — شناور اصلی RB-04
2. DE_RB_MarineDieselM650 — موتور دیزل دریایی
3. DE_RB_CaspianFishCrateA و DE_RB_CaspianFishCrateB — دو صندوق ماهی
4. DE_RB_OxideFuelDrum — بشکهٔ سوخت زنگ‌زده
5. DE_RB_WeatheredMooringBuoy — بویهٔ مهار
6. DE_RB_MarineLifeRing — حلقهٔ نجات
7. DE_RB_TireFenderSet — مجموعهٔ سه ضربه‌گیر لاستیکی
8. DE_RB_HempTrawlNet — پنل تور ترال
9. DE_RB_HempRopeCoil — کلاف طناب کنفی
10. DE_RB_StocklessAnchor — لنگر دریایی
11. DE_RB_MarineSteeringConsole — کنسول فرمان آنالوگ
12. DE_RB_FishSortingTable — میز تفکیک صید
13. DE_RB_CaspianCrabPot — تلهٔ فلزی خرچنگ/آبزی
14. DE_RB_SalvageToolChest — جعبه‌ابزار امداد و تعمیر
15. DE_RB_MarineWorkLamp — چراغ کار قابل حمل

به‌همراه شناور اصلی، مجموعاً **16 Prefab هدف** تعریف شده است.

## ساختار و استانداردهای فنی

- واحد طراحی متر است؛ شناور تقریباً 10.32 متر طول و 3.16 متر عرض دارد.
- متریال‌ها به‌صورت نقش‌محور و قابل استفادهٔ مجدد تعریف شده‌اند: فولاد اکسیدشده، رنگ فرسوده، چوب نم‌کشیده، شیشهٔ دودی، لاستیک گریسی، تور کنفی، بوم خیس، استنسیل و نارنجی ایمنی.
- مش‌های اصلی بدنه و کابین دارای سطوح جایگزین LOD هستند؛ چهار مش LOD1/LOD2 برای این دو بخش ساخته شده‌اند. این LODها هنوز در Unity وارد و از نظر آستانهٔ Screen Relative Height روی دستگاه پروفایل نشده‌اند.
- 12 آبجکت proxy برخورد در صحنهٔ منبع موجود است. Importer فعلی Colliderهای ساده را از Bounds هندسه می‌سازد؛ proxyهای مخفی منبع را به‌عنوان منطق فیزیک بازی به صحنه وارد نمی‌کند.
- Importer مش‌های ایستای تک‌متریال را در chunkهای حداکثر 40,000 رأس ادغام می‌کند و مش‌های دارای نام LOD را دست‌نخورده نگه می‌دارد. این روش برای کاهش Renderer/Draw Call در دارایی‌های پرتکه است؛ عدد نهایی Draw Call فقط پس از Import/Profiling واقعی در Unity قابل تأیید است.
- متریال‌های GLB باید پس از Import در URP 17.7 بازبینی شوند. Importer عمداً متریال‌ها و Textureهای موجود را بدون دلیل جایگزین نمی‌کند.

## نصب در Unity

1. از لینک پروژه، GLB مربوط به Revision 4 را دانلود کنید.
2. فایل را با نام دقیق RB_CaspianTrawler_MultiAssetPack.glb در مسیر تعیین‌شده بالا قرار دهید.
3. اطمینان بگیرید پکیج com.unity.cloud.gltfast 6.21.0 نصب و Import کامل شده باشد.
4. از منوی Unity اجرا کنید: DEAD-EARTH → Production → Build Caspian Trawler Asset Pack.
5. سپس اجرا کنید: DEAD-EARTH → Production → Validate Caspian Trawler Asset Pack.
6. خروجی‌ها در Assets/Generated/RedBayCaspianTrawler/Prefabs، مش‌های ادغام‌شده در Meshes و گزارش‌ها در Reports قرار می‌گیرند.

Builder از Prefabهای موجود محافظت می‌کند و آن‌ها را overwrite نمی‌کند. اگر خانواده‌ای از نام‌گذاری مورد انتظار در GLB پیدا نشود، آن خانواده را نمی‌سازد و در گزارش به‌عنوان Missing ثبت می‌کند.

## مرز ادعا و اعتبارسنجی

این تحویل یک مجموعهٔ سه‌بعدی procedural با جزئیات سخت‌سطحی و هویت هنری سازگار است؛ **نباید آن را photogrammetry، اسکن واقعی، یا AAA نهایی مبتنی بر 4K baked PBR textures معرفی کرد**. در Revision فعلی، متریال‌های PBR دارای مقادیر Principled و نقش‌های مشخص‌اند، اما مجموعهٔ کامل texture atlasهای baked در 2K/4K تولید نشده است.

در زمان ایجاد این PR:
- GLB/BLEND در پروژهٔ 3D Jutsu موجود است؛ GLB هنوز commit نشده است.
- Importer و قرارداد ساخت Prefab در مخزن قرار داده شده‌اند.
- Unity Editor bake، compilation، Prefab validation، PlayMode، Android build، memory/draw-call profiling و بازبینی دیداری روی دستگاه اجرا نشده‌اند.
- هیچ Scene مأموریت، Objective، Spawn، NavMesh، Save/Progression یا کد Gameplay تغییر نکرده است.
- این بسته به‌عنوان دارایی محیطی و prop است؛ هیچ رفتار Gameplay یا اتصال به مأموریت به آن اضافه نمی‌شود.

## وابستگی ادغام

این شاخه از production/red-bay-prop-pack-2026-12-23 ساخته شده و پس از PR #94 و در نتیجه پس از PR #93 باید rebase/merge شود.
