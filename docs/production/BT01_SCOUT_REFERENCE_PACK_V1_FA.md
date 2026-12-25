# بسته مرجع شخصیت BLACKTIDE — BT-01 Scout

**شناسه طراحی:** `bt_01_scout`  
**شخصیت:** Tarin Vale / تارین ویل  
**فصل:** Chapter 01 — Red Bay  
**دسته:** BLACKTIDE / hostile / Scout  
**وضعیت فعلی:** مرجع تصویری آماده؛ تولید مش سه‌بعدی، ریگ و انیمیشن هنوز انجام نشده است.

## فایل‌های مرجع

- [بسته کامل مرجع ZIP](https://media.makemancer.com/makemancer/assets/486fe6f7-f555-469c-a0db-1691e2050299.zip)
- [تصویر Front T-Pose](https://media.makemancer.com/makemancer/assets/efb716cf-fc5b-4def-9b93-5fbc09458992.jpg)
- [صفحه Turnaround چهارقسمتی](https://media.makemancer.com/makemancer/assets/72eeccd4-c204-4715-8ec8-9d715a6af04a.jpg)
- [نمای Front جداشده](https://media.makemancer.com/makemancer/assets/314f30dc-b2fe-4619-a8f8-6af7711af118.jpg)
- [نمای Right Profile](https://media.makemancer.com/makemancer/assets/fa72cde8-23b9-4aea-a4a6-e1228662a5f5.jpg)
- [نمای Back](https://media.makemancer.com/makemancer/assets/a3dc14dc-2323-4659-ad71-0d91278486dd.jpg)
- [نمای Rear-Left Three-Quarter](https://media.makemancer.com/makemancer/assets/17f8a6a7-02e5-4ab9-baf9-0c8424b9a366.jpg)
- [رکورد شخصیت برای ثبات در تولیدهای آینده](https://www.magnific.com/app/library/characters/2618301)

## طراحی تثبیت‌شده

شخصیت یک مرد بزرگسال با اندام چابک و ورزیده، قد هدف حدود ۱٫۷۸ متر، موی کوتاه تیره و ریش بسیار کوتاه است. پوشش او برای شناسایی میدانی در ساحل خزر طراحی شده: ژاکت ضدآب زیتونی تیره با تقویت‌های زغالی، بافت نم‌خورده و فرسوده، جلیقه سبک با جیب‌های کاربردی، کیف رادیوی کوچک روی سینه، کمربند میدانی، شلوار کارگو، زانوبند و پوتین ضدآب فرسوده.

این طرح از زره علمی‌تخیلی، کلاه‌خود حجیم، سلاح در دست و نشانه‌های نوشتاری خوانا استفاده نمی‌کند. صورت بدون پوشش است و جهت پوست طبیعی و بدون روتوش دارد: منافذ پوست، موی کرکی، ناهمسانی طبیعی چهره، قرمزی موضعی و لکه‌های ریز دیده می‌شوند.

## بازبینی بصری انجام‌شده

- هویت چهره، فرم مو، ریش، تناسب بدن و لباس در مجموعه مرجع قابل‌تشخیص و پیوسته است.
- صفحه چهارقسمتی شامل Front، Right Profile، Back و یک نمای Rear-Left Three-Quarter است.
- نمای چهارم یک پروفایل چپ کاملاً عمود نیست؛ بنابراین در Manifest نیز به‌عنوان نمای سه‌ربع ثبت شده و نباید به‌اشتباه Orthographic Left معرفی شود.
- خط بازوها در نمای Front به T-Pose نزدیک است، اما انحراف جزئی از افق باقی مانده است. Pose نهایی باید هنگام ساخت مش/ریگ در DCC دقیق و با محور افقی صفر درجه تنظیم شود.
- این تصاویر مرجع طراحی‌اند، نه مدرک کیفیت مش، topology، rig، skin weights یا رفتار انیمیشن.

## بودجه فنی الزام‌آور پروژه

مطابق پروفایل `combat_humanoid` در `ProductionManifestV1.json`:

| شاخص | هدف |
|---|---:|
| ارتفاع هدف | 1.78 m |
| Skeleton | Unity Humanoid |
| حداکثر Bone | 90 |
| Skin Influence | حداکثر 4 |
| LOD0 | 40,000 triangles |
| LOD1 | 18,000 triangles |
| LOD2 | 7,000 triangles |
| LOD3 | 2,000 triangles |
| Material Slot | حداکثر 4 |
| Texture | حداکثر 2048 px |
| PBR | Base Color, Normal, Metallic-Roughness, Occlusion |

کلیپ‌های لازم: Idle، Walk، Run، Look، Listen، Investigate، HitReact، Death، Aim، Fire، Reload، RadioCall و Crouch.

## محدودیت فعلی تولید

مرجع تصویر و صفحه turnaround ساخته و به بسته ZIP و کتابخانه دارایی‌ها منتقل شده‌اند. با این حال مسیر Image-to-3D در حساب متصل Magnific روی پلن فعلی در دسترس نبود. موجودی قابل‌مصرف Meshy و Creations3D نیز برای تولید مدل کافی نبود و مسیر Fal به‌دلیل محدودیت اعتبار حساب، درخواست تولید را نپذیرفت.

در نتیجه فعلاً هیچ GLB/FBX، skeleton، Avatar Humanoid، PBR texture set، LOD واقعی، animation clip یا Unity prefab برای این شخصیت ساخته نشده است. Skin Enhancer اختصاصی نیز روی مش سه‌بعدی اجرا نشده؛ جزئیات پوست فعلاً فقط در تصویر مرجع دیده می‌شود.

## مسیر ورود به پروژه

فایل مرجع را به‌عنوان منبع هنری و طراحی نگه دارید؛ آن را در مسیر runtime مدل‌ها یا `Assets/Resources/Models` قرار ندهید.

مسیر Source نهایی پس از ساخت مدل باید همان مسیر قراردادی Manifest بماند:

`Assets/_Project/Art/Characters/Expansion20/bt-01-scout/Source/bt-01-scout.glb`

Prefab هدف:

`Assets/_Project/Art/Characters/Expansion20/bt-01-scout/bt-01-scout.prefab`

پس از تولید مش:
1. فایل GLB از نظر اصالت، مجوز، hash و ساختار بررسی شود.
2. مقیاس به ۱٫۷۸ متر نرمال‌سازی شود.
3. topology، UV، normal، وزن‌های اسکین و 4 LOD مطابق بودجه اصلاح شوند.
4. Avatar به Humanoid تبدیل و استخوان‌های اصلی بررسی شوند.
5. PBR maps و Materialها به URP سازگار شوند.
6. کلیپ‌های لازم متصل و root motion / foot contact بررسی شوند.
7. `DEAD-EARTH/Characters/Run Enemy Character Production Audit` اجرا شود.
8. سپس Chapter 01 PlayMode و Android device profiling انجام شود.

تا زمانی که این گزارش‌ها ثبت نشده‌اند، وضعیت `bt-01-scout` در Manifest باید `candidate_external_unreviewed` یا وضعیت معادلِ «reference-only / model-pending» باقی بماند؛ هیچ تأیید فنی یا runtime برای آن صادر نشده است.
