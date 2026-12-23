# Red Bay — Caspian Fishing Skiff / R06 Hero Asset

**تاریخ:** 2026-12-23  
**شناسه:** `DE-RB-VEH-007`  
**وضعیت:** نسخهٔ پرجزئیات LOD0 در پروژهٔ 3D Jutsu ساخته و ممیزی Blender شده است؛ **فایل R06 هنوز به GitHub منتقل نشده** و import آن در Unity تأیید نشده است.

## ارتقای کیفی R06

این نسخه برای یک قایق صیادی فرسودهٔ ساحل خزر در Red Bay طراحی شده است. نسبت به blockout سادهٔ قبلی، ساختار بدنه، سیلوئت، تجهیزات دریایی و لایه‌های خرابی افزایش یافته‌اند:

- پوستهٔ بدنهٔ faired با شبکهٔ طولی متراکم، ضخامت پوسته، UV و قطعات تعمیر و جوش.
- آسیب موضعی بدنه با لبه‌های ورق پاره، تقویت‌کننده‌ها، پرچ‌ها و سازهٔ نمایان.
- کابین با فریم پنجره‌ها، شیشه و تجهیزات ناوبری.
- سامانهٔ پیشران عقب شامل shaft، strut، rudder و پروانهٔ چهارپره.
- موتور دیزل و وینچ با اجزای مکانیکی و خطوط/اتصالات جزئی.
- تجهیزات صیادی، تور، طناب، فندر، buoy، چراغ، صندوق و متعلقات عرشه.
- فرسودگی ساحلی، خوردگی، لکه‌های نمک و جزئیات biofouling.
- متریال‌های PBR دارای Base Color، Roughness و Tangent Normal؛ تکسچرها در GLB بسته‌بندی شده‌اند.

## ممیزی revision 6 در Blender 5.2.5

| معیار | مقدار |
|---|---:|
| مثلث | 215,014 |
| رأس | 116,653 |
| Mesh نهایی پس از static merge | 22 |
| ماژول‌های static-merged با نام LOD0 | 19 |
| خانوادهٔ متریال PBR | 12 |
| نقشه‌های Base Color / Roughness / Normal | 36 |
| وضوح نقشه‌ها | 512 تا 1024 پیکسل |
| Mesh بدون UV | 0 |
| Mesh بدون Material | 0 |
| اندازهٔ GLB روی پروژهٔ 3D Jutsu | 12,861,496 بایت |
| اندازهٔ فایل Blender | 21,682,522 بایت |
| Bounding envelope کل | حدود 7.79 × 2.49 × 5.98 متر |

ابعاد envelope شامل دکل و تجهیزات بالایی است؛ طول بدنه به‌تنهایی حدود 7.47 متر است. اعداد بالا ممیزی صحنهٔ Blender در revision 6 هستند؛ آن‌ها را نباید با نتیجهٔ import در Unity یا شمارش مثلث GLB پس از export یکسان دانست.

## منبع و وضعیت انتقال به مخزن

- پروژهٔ Blender قابل‌ویرایش و GLB revision 6: [3D Jutsu — Red Bay Caspian Vessel](https://higgsfield.ai/3d-jutsu/e669b39b-83cb-4b7b-bca3-6ab0bcd53166).
- مسیر مقصد در repository: `Assets/ArtSource/RedBay/Generated/DE_RB_CaspianFishingSkiff_Hero_3DJutsu_R06.glb`.
- **وضعیت فعلی binary:** هنوز در repository نیست؛ هیچ checksum یا اعتبارسنجی GLB در GitHub برای R06 ثبت نشده است.
- GLB قدیمی‌تر Tripo همچنان در مخزن موجود است و pipeline از آن به‌عنوان fallback استفاده می‌کند تا مسیر import فعلی نشکند.
- وقتی binary R06 به مسیر مقصد کپی شود، pipeline آن را به‌صورت خودکار بر فایل قدیمی ترجیح می‌دهد.

## استفاده در Unity

پکیج پروژه `com.unity.cloud.gltfast 6.21.0` است و هدف Editor برابر `6000.7.1f1` است. پس از قراردادن R06 در مسیر بالا، این منوها را اجرا کن:

1. `DEAD-EARTH → Production → Validate Red Bay Hero GLB`
2. `DEAD-EARTH → Production → Create Red Bay Hero Prefab Wrapper`
3. `DEAD-EARTH → Production → Validate Red Bay Hero Prefab Wrapper`

Wrapper فقط ساختار منبع را حفظ می‌کند. مسیرهای LOD و Collider به‌صورت خودکار و بدون بازبینی ساخته نمی‌شوند.

## مرز پذیرش تولید

این نسخه یک **High-detail hero LOD0 candidate** است؛ ادعای photogrammetry، اسکن واقعی یا AAA sign-off ندارد. موارد زیر همچنان gate تولید هستند:

- ساخت و بازبینی LOD1 و LOD2 و ایجاد LODGroup واقعی در Unity.
- ساخت collision proxyهای سبک و تأیید برخوردها؛ collider پیچیده روی تمام جزئیات ممنوع است.
- بررسی جهت، مقیاس، tangent/normal و color space بعد از import واقعی GLB در Unity.
- بررسی سایه، overdraw، batching و هزینهٔ هندسه روی Android هدف.
- تست prefab، صحنه و PlayMode در Unity؛ این بررسی‌ها هنوز اجرا نشده‌اند.

هیچ Scene مأموریت، Objective، patrol، spawn، save، NavMesh یا progression برای تحویل مدل تغییر نکرده است.
