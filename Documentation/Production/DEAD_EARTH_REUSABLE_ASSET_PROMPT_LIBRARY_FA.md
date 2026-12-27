# DEAD-EARTH — کتابخانه جامع پرامپت و استفاده‌مجدد دارایی‌ها

**نسخه:** 1.0  
**تاریخ ممیزی مخزن:** 2026-12-27  
**مخزن:** mamarzas/DEAD-EARTH  
**شاخه مبنا:** main  
**پروژه مرجع:** Unity 6000.7.1f1 / URP 17.7 / Android / بازی تک‌نفره آفلاین  
**هدف سند:** تبدیل نام‌ها و توضیحات محلی‌محور به شناسه‌ها و شرح‌های معناییِ قابل استفاده مجدد، همراه با پرامپت‌های تولید/ارتقا، شروط فنی، provenance، وضعیت اتصال و مرزهای روایی.

---

## 0. حکم اجرایی و قاعده حیاتی

بخش قابل‌توجهی از دارایی‌های DEAD-EARTH با نام‌هایی مثل RedBay، Caspian، Hyrcanian، Coastal، Shore یا Chapter01 ثبت شده‌اند. این نام‌ها معمولاً منشأ تولید، نسخه هنری یا محل استفاده فعلی را مشخص می‌کنند؛ به‌خودی‌خود ثابت نمی‌کنند که مدل، متریال یا ایده بصری فقط در همان نقطه قابل استفاده است.

این سند برای هر دارایی دو مفهوم را از هم جدا می‌کند:

1. **شناسه و مسیر اصلی مخزن:** نام فایل، مسیر Unity، GUID، فایل .meta، شناسه runtime، شناسه مأموریت و manifest موجود. این موارد مرجع فنی پروژه‌اند و نباید برای عمومی‌سازی نام‌گذاری دست‌کاری شوند.
2. **نام معنایی و نقش قابل‌استفاده مجدد:** توضیح مستقل از صحنه یا منطقه که می‌توان در پرامپت‌های بعدی، محیط‌های دیگر، مأموریت‌های دیگر و ابزارهای تولید دارایی استفاده کرد.

بنابراین، هدف این سند rename یا انتقال فایل‌ها نیست؛ هدف این است که «داراییِ اکنون در Red Bay» را بتوان با هویت فنی ثابت، در یک بندر، ایستگاه مخابراتی، پایگاه جنگلی، شهر صنعتی یا صحنه داستانی دیگری نیز ارزیابی و استفاده کرد.

### قوانین غیرقابل مذاکره

- هیچ فایل اصلی، مسیر، نام، GUID، فایل .meta، Resource key، مدل .bytes، شناسه مأموریت، Objective ID، Save ID، Weapon ID یا شناسه Audio Manifest را برای عمومی‌سازی تغییر نده.
- هرگز فایل source را با prefab یا runtime asset یکی فرض نکن.
- هیچ تصویر concept یا key art را هندسه سه‌بعدی، مدل rigged، انیمیشن، texture set کامل یا محیط playable معرفی نکن.
- هر GLB/FBX/OBJ جدید قبل از مصرف runtime باید از نظر axis، scale، pivot، normals، tangents، UV، material، collision، LOD، importer و performance تأیید شود.
- مدل‌های canonical در Assets/Resources/Models/*.bytes محتوای runtime هستند؛ آن‌ها را با GLB خام جایگزین نکن. مسیر loader فعلی، قالب محدود و اختصاصی خود را دارد.
- هویت، هندسه، تناسبات، لباس، تجهیزات، بافت‌ها، خالکوبی‌ها و نشانه‌های مصوب Ajax ثابت‌اند. از این کتابخانه برای بازطراحی یا جایگزینی Ajax استفاده نکن.
- دارایی‌های داستانی/شخصیتی مثل پرتره Ajax، Crow، Eldraski، Shadow و key art فصل‌ها «قابل استفاده آزاد برای هر نقش» نیستند. می‌توان سبک، کیفیت ساخت، نور و زبان بصری آن‌ها را الهام گرفت؛ هویت تصویر نباید بدون تصمیم هنری صریح به شخصیت دیگری منتقل شود.
- وضعیت‌های «طراحی‌شده»، «source-only»، «candidate»، «editor bake pending» و «runtime-connected» باید جدا باقی بمانند. وجود کد سازنده یا manifest به معنی وجود prefab ساخته‌شده نیست.
- هیچ مجوز کلی برای کل مخزن شناسایی نشده است. مجوز CC0 یا CC-BY یک بسته را به کل بازی تعمیم نده.

---

## 1. واژگان استاندارد وضعیت و قابلیت استفاده مجدد

در این سند هر خانواده دارایی با یکی یا چند برچسب زیر ارزیابی می‌شود:

| برچسب | معنی |
|---|---|
| RUNTIME_CONNECTED | فایل موجود و از طریق مسیر/داده فعلی به runtime متصل است؛ این برچسب به معنی تأیید نهایی AAA نیست. |
| SOURCE_REFERENCE_ONLY | تصویر، concept sheet، نقشه یا مدل مرجع برای طراحی؛ خودش دارایی نهایی runtime نیست. |
| SOURCE_STAGED_UNREVIEWED | فایل منبع در مخزن هست، اما import، rig، material، scale یا تطبیق بصری آن کامل تأیید نشده است. |
| EDITOR_BAKE_PENDING | ابزار ساخت در مخزن وجود دارد، اما Unity Editor هنوز prefab/mesh/material خروجی را bake نکرده است. |
| DESIGN_ONLY | شرح، archetype، طراحی یا manifest وجود دارد، اما فایل مدل/صدا/تصویر تولیدیِ تأییدشده وجود ندارد. |
| EXTERNAL_NOT_STAGED | خروجی در سرویس یا بسته خارجی معرفی شده، اما فایل باینری در شاخه فعلی مخزن نیست. |
| BLOCKED_OR_QUARANTINED | مجوز، منشأ، ساختار یا تناسب استفاده روشن نیست؛ برای تولید یا انتشار استفاده نشود. |

سطح استفاده مجدد:

- **HIGH:** از نظر ماهیت یک شیء عمومی/ماژولار است؛ پس از بررسی فنی و مجوز می‌تواند در چند منطقه استفاده شود.
- **CONDITIONAL:** فقط بعد از بررسی اندازه، محور، متریال، collision، LOD، نقش gameplay، مجوز یا تناسب روایی قابل استفاده است.
- **NARRATIVE_LOCKED:** به شخصیت، برند داستانی، رویداد یا روایت مشخص متصل است؛ فقط با حفظ همان هویت استفاده شود.
- **REFERENCE_ONLY:** تنها زبان بصری/کانسپت را منتقل می‌کند و نباید به‌عنوان دارایی اجرایی مصرف شود.

---

## 2. DNA مشترک هنری DEAD-EARTH

### 2.1 تعریف جهان

جهان باید شبیه مکان واقعی و قابل لمس باشد که اخیراً از کار افتاده است؛ نه یک پارک تفریحی زامبی، نه فانتزی آخرالزمانی، نه محیط نئونی علمی‌تخیلی و نه لباس نظامی نو و نمایشی. جغرافیای مرجع شامل ساحل خزر، آب‌وهوای مرطوب، جنگل پهن‌برگ هیرکانی، مناطق صنعتی، جاده‌های فرسوده، ساختمان‌های خدماتی و زیرساخت‌هایی است که مدت کوتاهی پیش هنوز کار می‌کرده‌اند.

هر دارایی تازه باید یک علت فیزیکی برای وجودش داشته باشد: چرا اینجا قرار گرفته؟ چه کسی از آن استفاده کرده؟ آب، نمک، باران، گل، اصطکاک، نور خورشید، تعمیر یا فرسودگی چه اثری روی آن گذاشته است؟ جزئیات فرسودگی باید با جنس ماده و محل تماس منطقی باشد؛ یک grunge overlay یکنواخت روی همه سطح‌ها پذیرفته نیست.

### 2.2 توکن‌های رنگی مرجع

| نقش | رنگ |
|---|---|
| پایه عمیق UI / اقیانوس | #101B22 |
| سنگ خیس / slate | #29383D |
| زیتونی میدانی | #59634D |
| پارچه canvas فرسوده | #9A967F |
| سفید استخوانی / متن | #E5E0D2 |
| نارنجی نجات / نشانگر محدود | #D87942 |
| تهدید و آسیب | #C65B4D |
| داده و Echo Trace | #78A9A4 |

رنگ نباید تنها حامل وضعیت باشد؛ برای رابط کاربری، gameplay و نشانه‌گذاری باید شکل، آیکون، متن یا رفتار هم وجود داشته باشد.

### 2.3 دستور عمومی برای ابزارهای تولید تصویر، مدل سه‌بعدی و تکسچر

این متن پایه را با مشخصات هر asset card در بخش‌های بعد ترکیب کن؛ آن را بدون جزئیات اختصاصی همان دارایی به ابزار نفرست:

**پرامپت پایه:**

یک دارایی مستقل و قابل استفاده مجدد برای بازی واقع‌گرایانه DEAD-EARTH بساز. خروجی باید در جهان بقای نظامی/غیرنظامی معاصر و زمینی قرار بگیرد: مواد واقعی، ابعاد واقعی، کارکرد قابل فهم، تعمیرات میدانی، فرسودگی نامتقارن و آثار محیطی که بر اساس جنس ماده ایجاد شده‌اند. ظاهر کلی سینمایی و نیمه‌واقع‌گرایانه باشد اما به photoreal scan جعلی، sci-fi، cyberpunk، steampunk، فانتزی، اسباب‌بازی یا low-poly کارتونی تبدیل نشود. هیچ لوگوی واقعی، برند تجاری، پرچم واقعی، نوشته ناخوانا، watermark، قاب رابط کاربری یا متن baked-in اضافه نکن. فرم کلی از فاصله دور خوانا بماند و در نمای نزدیک جزئیات واقعی داشته باشد. به‌جای شلوغ کردن همه سطح با نویز، محل‌های تماس، لبه‌های ضربه‌خورده، پیچ‌ها، اتصالات، درزها، لکه‌های آب، رسوب نمک و نقاط تعمیر را با منطق فیزیکی مشخص کن.

**قرارداد فنی پایه برای مدل سه‌بعدی:**

- واحد هندسی: متر؛ Unity Y-up و Z-forward، مگر آنکه importer مقصد خلاف آن را به‌صورت صریح تعیین کند.
- pivot در نقطه‌ای که برای placement و انیمیشن منطقی است؛ origin را در توضیحات asset مشخص کن.
- هندسه non-manifold، faceهای وارونه، z-fighting، اجزای شناور و ضخامت صفر نداشته باشد.
- UVها بدون overlap ناخواسته، با texel density هماهنگ؛ normals و tangents تمیز.
- materialها از PBR واقعی استفاده کنند: Base Color، Tangent-space Normal، Metallic/Roughness و AO در صورت نیاز. وجود یک Base Color یا roughness image را PBR set کامل تلقی نکن.
- texture resolution را با screen size، فاصله دوربین و بودجه موبایل تعیین کن؛ برای شخصیت حداکثر 2048 مطابق manifest فعلی مگر با اندازه‌گیری و مجوز فنی جدید.
- اجزای جداشونده/انیمیشنی مثل در، خشاب، چرخ، دسته، درپوش، اهرم و کلید باید mesh/hierarchy مستقل و محور pivot مشخص داشته باشند.
- برای asset ثابت، collider ساده و هدفمند؛ برای راهرو، پنجره، درگاه و تونل، collider نباید فضای عبور واقعی را مسدود کند.
- LOD باید هندسه واقعی کم‌جزئیات باشد؛ یک خاموش‌کردن renderer یا silhouette proxy را LOD polygon-reduced جا نزن.
- قبل از قبول، LOD transition، overdraw، draw call، memory، shader variant، collider cost و زمان فریم روی Android بررسی شود.

### 2.4 پرامپت پایه برای شخصیت انسانی

شخصیت بزرگسال با anatomy و تناسبات طبیعی، مرکز ثقل درست، وزن قابل باور، دست و پا با ساختار صحیح، شانه و لگن نامتقارن طبیعی، لباس کاربردی و قابل دوخت. صورت را retouch، beautify یا airbrush نکن. منافذ پوست، vellus hair، قرمزی محدود و طبیعی، لکه‌های ریز، جای زخم بهبود‌یافته، roughness ناهموار و عدم تقارن ظریف باید باقی بمانند. پوست نباید مومی، پلاستیکی، صاف، عروسکی یا بیش از حد روغنی شود. آثار باران، نمک و گل باید با الگوی تماس لباس و پوست منطبق باشند. Skin Enhancer فقط در آخرین مرحله و بسیار ظریف برای بازگرداندن جزئیات انسانی استفاده شود؛ این ابزار جایگزین shader، roughness، normal یا آناتومی درست نیست.

برای کاراکتر رزمی، قرارداد موجود manifest را حفظ کن: Humanoid rig، حداکثر 90 استخوان، حداکثر 4 skin influences، حداکثر 4 material slots، ارتفاع هدف 1.50 تا 2.08 متر، چهار LOD و clipهای لازم شامل Idle، Walk، Run، Look، Listen، Investigate، HitReact، Death، Aim، Fire، Reload، RadioCall و Crouch. بودجه‌های فعلی: LOD0 حداکثر 40k مثلث، LOD1 حداکثر 18k، LOD2 حداکثر 7k و LOD3 حداکثر 2k. این بودجه‌ها سقف‌اند، نه هدف اجباری.

### 2.5 پرامپت پایه برای صدای طبیعی

صدای محیط یا رویداد را به‌صورت لایه‌های مستقل طراحی کن: transient شروع، بدنه اصلی، اجزای میانی، tail محیطی و پایان قابل شنیدن. برای هر صدا duration، attack، decay، sustain، release، loop status، نقطه شروع/پایان loop، پهنای باند، مرکز فرکانسی یا بازه فرکانسی، RMS/LUFS هدف، true peak، mono/stereo و spatial distance را بنویس. فرکانس‌های درج‌شده در brief فقط هدف طراحی‌اند؛ تا زمانی که spectrum فایل اندازه‌گیری نشده، آن‌ها را مقدار تأییدشده معرفی نکن. One-shot باید به سکوت کنترل‌شده برسد؛ loop باید بدون click، پرش فاز یا تغییر ناگهانی ambience تکرار شود. فایل 48 kHz منبع قابل قبول برای pipeline است؛ تنظیم نهایی codec و importer را مطابق Audio Manifest نگه دار.

---

## 3. نقشه سریع دارایی‌های قابل استفاده مجدد

ممیزی شاخه main در تاریخ بالای سند، خانواده‌های اصلی زیر را نشان می‌دهد. شمارش، فایل‌های واقعی موجود را از prefabهای هنوز ساخته‌نشده، طراحی‌ها و منابع خارجی جدا می‌کند.

| خانواده | مقدار قابل مشاهده در مخزن | وضعیت غالب | استفاده مجدد |
|---|---:|---|---|
| مدل‌های canonical با فرمت اختصاصی .bytes | 43 | Runtime/source payload | CONDITIONAL؛ مسیر runtime و هویت‌ها ثابت |
| مدل‌های ماژولار محیطی ModKit FBX | 17 | فایل واردشونده Unity | HIGH؛ مجوز CC0 منبع |
| مدل‌های GLB محیطی Kenney/Quaternius | 15 | فایل منبع | HIGH؛ مجوز CC0 منبع |
| GLBهای سفارشی/کاندید | 4 | Source staged | CONDITIONAL؛ import/حقوق/کیفیت pending |
| مدل‌های OBJ/MTL سفارشی Red Bay | 3 جفت | Source geometry | CONDITIONAL؛ Unity bake pending |
| prefabهای واقعی فعلی | 3 | Ajax، Sentry، Warden | NARRATIVE_LOCKED / runtime use |
| تصویر و تکسچر raster | 61 | ترکیب Reference/Runtime/Source | CONDITIONAL |
| فایل‌های صوتی OGG | 113 | Runtime/resource audio | HIGH برای eventهای عمومی، با حفظ manifest |
| شناسه‌های رخداد Audio Manifest | 137 | داده runtime | شناسه‌ها ثابت؛ 8 فایل مورد انتظار هنوز pending |
| archetypeهای شخصیت | 34 | داده طراحی/پروفایل | DESIGN_ONLY به‌جز candidate خارجی Scout |
| ساختمان‌های kit واقع‌گرایی | 8 | Editor builder | EDITOR_BAKE_PENDING |
| prop prefabهای Red Bay | 12 | Editor builder | EDITOR_BAKE_PENDING |
| VFXهای محیطی تعریف‌شده | 11 | Editor builder | EDITOR_BAKE_PENDING |
| prop rootهای کیت ماژولار v16 | 20 | بسته خارجی توصیف‌شده | EXTERNAL_NOT_STAGED |

نکته شمارش: 43 مدل .bytes به معنی 43 دشمن نیست. فصل اول 17 حضور دشمن در داده دارد اما فقط دو خانواده مدل runtime یعنی Sentry و Warden. همچنین 34 شخصیت roster به معنی 34 مش، rig یا prefab نیست.

---

## 4. مدل‌های canonical و کلیدهای runtime

### 4.1 فهرست کامل 43 فایل .bytes

مسیر canonical برای همه این مدل‌ها: Assets/Resources/Models/

| نام فایل | نام معنایی قابل استفاده در prompt | قید استفاده |
|---|---|---|
| Ajax.bytes | قهرمان اصلی Ajax | NARRATIVE_LOCKED؛ مدل مصوب را دست‌کاری یا جایگزین نکن |
| AjaxMobile.bytes | نسخه موبایل همان Ajax | فقط variant پلتفرم؛ شخصیت جدا نیست |
| Airman.bytes | کاراکتر/مدل Airman | هویت را حفظ کن؛ نقش بصری جدید نساز |
| AirmanMobile.bytes | نسخه موبایل Airman | variant عملکردی، نه کاراکتر جدا |
| Blaze.bytes | کاراکتر Blaze | هویت و dossier خودش |
| Crow.bytes | General Crow | شخصیت داستانی؛ نقش عمومی سرباز نیست |
| Cypher.bytes | اپراتور ارتباطی Cypher | هویت و نقش ارتباطی خودش |
| Eldraski.bytes | Dr. Eldraski | شخصیت علمی/روایی؛ identity locked |
| EldraskiMobile.bytes | نسخه موبایل Eldraski | variant پلتفرم |
| Marlowe.bytes | Dr. Marlowe | شخصیت روایی مستقل |
| Medix.bytes | شخصیت Medix | نقش medic/پزشکی؛ identity locked |
| Shadow.bytes | شخصیت Shadow | نقش recon/story-specific |
| Tracker.bytes | مدل کلید Tracker | کاربرد دقیق هندسه را قبل از تغییر نقش بررسی کن |
| Sentry.bytes | خانواده دشمن Sentry | مدل دشمن runtime فصل اول |
| SentryMobile.bytes | نسخه موبایل Sentry | variant فنی خانواده Sentry |
| Warden.bytes | خانواده دشمن Warden | مدل دشمن runtime فصل اول |
| WardenMobile.bytes | نسخه موبایل Warden | variant فنی خانواده Warden |
| AR4.bytes | کلید مدل سلاح AR-4 | تطبیق با WeaponDefinition را حفظ کن |
| K9.bytes | کلید مدل تپانچه K9 | تطبیق با سلاح جانبی K9 را حفظ کن |
| Bags.bytes | کیسه/بار/بسته‌های محیطی | در Landing به‌عنوان prop kind استفاده شده |
| Basalt.bytes | توده/سطح بازالتی | prop محیطی؛ ماده و scale را بررسی کن |
| Cabin.bytes | سازه/کابین کوچک | هندسه و جایگاه را قبل از reuse بازبینی کن |
| Cache.bytes | مخزن یا cache تجهیزات | مأموریت/محتویات آن را با داده جدید هماهنگ کن |
| Crate.bytes | جعبه بار/تدارکات | HIGH برای محیط‌های لجستیکی |
| Debris.bytes | آوار و قطعات پراکنده | HIGH؛ شکل و سطح برخورد را متناسب با صحنه بچین |
| Fan.bytes | گیاه/فرم Fan در محیط | مدل را به‌عنوان foliage بررسی کن؛ نام به‌تنهایی گونه‌شناسی را اثبات نمی‌کند |
| Fern.bytes | سرخس | foliage؛ مناسب کف جنگل مرطوب با تنوع scale |
| Flare.bytes | فلر/نشانگر نجات | اگر روشن/تعامل‌پذیر است، VFX و audio جدا لازم دارد |
| Granite.bytes | سنگ گرانیتی | HIGH؛ تکرارپذیری باید با rotation/scale کنترل شود |
| Jammer.bytes | دستگاه اخلال‌گر | نقش ارتباطی/مأموریتی مشخص؛ شکل و عملکرد مستقل از مکان قابل استفاده است |
| Kapok.bytes | درخت/فرم Kapok | foliage بلند؛ گونه و بوم‌شناسی را در مکان جدید تأیید کن |
| Map.bytes | نقشه/مدرک نقشه‌برداری | محتوای داستانی نقشه ممکن است location-locked باشد |
| Mast.bytes | دکل/سازه آنتن | HIGH؛ ارتفاع، پایه، کابل مهار و باد را مدل کن |
| Medic.bytes | کیت/نشانگر تجهیزات درمان | نام runtime را ثابت نگه دار؛ نقش item را تغییر نده |
| Palm.bytes | درخت نخل | فقط برای بیوم مناسب؛ در جنگل هیرکانی بی‌دلیل قرار نده |
| Radio.bytes | رادیوی میدانی | HIGH به‌عنوان کلاس سخت‌افزار، با حفظ نسخه روایی دستگاه |
| Reeds.bytes | نی‌زار/نی کنار آب | HIGH در تالاب و حاشیه رودخانه |
| Reef.bytes | فرم صخره/سنگ ساحلی | در محیط ساحلی/زیرآبی پس از بررسی مش |
| Ridge.bytes | فرم زمین/برآمدگی ridge | نام مدل باید با terrain role تطبیق داده شود |
| Shelter.bytes | پناهگاه/سازه سرپناه | نوع پناهگاه و ظرفیت داخلی را قبل از استفاده مشخص کن |
| Trunk.bytes | تنه درخت | HIGH؛ شکستگی/پوست درخت را با زیست‌بوم تطبیق بده |
| Watch.bytes | سازه/نقطه دیده‌بانی | مکان‌پذیر است؛ دید، ارتفاع و دسترسی را بازبینی کن |
| Wreck.bytes | لاشه/بقایای وسیله | فرم کلی قابل استفاده مجدد، اما داستان سقوط و علائم خاص را حفظ کن یا از نسخه عمومی جدا کن |

**نکته دقت:** برای کلیدهایی که در اسناد runtime نام معنایی دقیق یا تصویر مدل ثبت نشده، این جدول صرفاً alias بر پایه نام و داده مصرف‌کننده است؛ ظاهر واقعی فایل باید در Unity یا ابزار سه‌بعدی دیده شود. نامی مثل Fan، Ridge یا Tracker به‌تنهایی مجوز نتیجه‌گیری درباره نوع هندسه نیست.

### 4.2 مصرف واقعی Landing.json که نباید بی‌دلیل به نقشه‌های دیگر منتقل شود

داده فعلی Chapter 01 شامل 1,703 قرارگیری prop در 18 دسته، 13 هدف، 17 حضور دشمن، 15 مأموریت تعریف‌شده و 6 انتخاب داستانی است. شمار prop kindها:

| کلید | تعداد در Landing فعلی | معنی اجرایی فعلی |
|---|---:|---|
| Bags | 9 | مجموعه بسته/کیسه |
| Basalt | 88 | جزئیات سنگی |
| Cabin | 5 | سازه کوچک |
| Crate | 13 | جعبه |
| Debris | 24 | آوار |
| Fan | 136 | foliage/model key با نام Fan |
| Fern | 462 | سرخس |
| Granite | 79 | سنگ گرانیتی |
| Kapok | 140 | درخت/foliage Kapok |
| Mast | 4 | دکل |
| Palm | 35 | نخل |
| Reeds | 322 | نی‌زار |
| Reef | 182 | فرم صخره ساحلی |
| Ridge | 188 | فرم terrain/landmark |
| Shelter | 5 | سرپناه |
| Trunk | 5 | تنه درخت |
| Watch | 5 | نقطه/سازه دیده‌بانی |
| Wreck | 1 | لاشه |

کلیدهای مدل هدف فعلی: Airman، Cache، Eldraski، Flare، Jammer، Map، Medic، Radio و Tracker. دشمن‌ها در این فایل 14 حضور Sentry و 3 حضور Warden دارند.

**برای استفاده در نقشه جدید:** از دسته‌ها، نقش‌ها و هندسه‌ها به‌عنوان catalog استفاده کن، نه از مختصات فعلی. Placement، فاصله‌ها، seedهای پراکندگی، مسیر patrol، clearance هدف‌ها، NavMesh و objectiveها باید برای نقشه مقصد از نو محاسبه و تست شوند. هیچ‌گاه 1,703 prop را کورکورانه در map دیگر کپی نکن.

---

## 5. خانواده سلاح‌ها و دارایی‌های متصل به Armory

شش WeaponDefinition در Assets/Resources/Weapons/ وجود دارد. شناسه‌ها، progression، balance و مسیر visual model قرارداد gameplay هستند؛ نام نمایشی را نباید برای استفاده عمومی در یک صحنه عوض کرد.

| شناسه | هویت/نقش معنایی | مشخصات داده‌ای شاخص | مدل/وضعیت |
|---|---|---|---|
| AR4 | تفنگ میدانی استاندارد | خشاب 30، نرخ 540 RPM، برد داده‌ای 85؛ unlock بعد از 01-01 | کلید مدل AR4؛ جزئیات visual را از خود payload بررسی کن |
| K9 | تپانچه نیمه‌خودکار سازمانی | خشاب 12، نرخ 255 RPM، برد داده‌ای 48؛ سلاح آغازین | کلید K9 |
| Breach12 | شاتگان سنگین برای نقش breaching | خشاب 8، نرخ 78 RPM، damage داده‌ای 76، برد داده‌ای 24 | q-guns50-shotgun-1.glb |
| ViperSMG | سلاح خودکار فشرده برای درگیری نزدیک/میان‌برد | خشاب 32، نرخ 780 RPM، برد داده‌ای 58 | q-guns50-submachinegun-1.glb |
| SentinelAR | تفنگ تهاجمی پایدارتر با برد مؤثر بالاتر | خشاب 30، نرخ 510 RPM، برد داده‌ای 112 | q-guns50-assaultrifle2-1.glb |
| Longwatch | تفنگ دقیق دوربرد | خشاب 5، نرخ 72 RPM، برد داده‌ای 190 | q-guns50-sniperrifle-1.glb |

چهار GLB بالا در مسیر Assets/Resources/Models/Imported/Weapons/ به WeaponDefinition واقعی متصل هستند. این مدل‌ها CC0 pack و از نظر ظاهر low-poly/موقت‌اند؛ آن‌ها را AAA ننام. هر replacement باید از نظر silhouette در نمای over-shoulder، scale، rotation، hand grip، muzzle origin، magazine separation، material، animation، LOD، memory و Android profiling پذیرفته شود. حذف یا خالی‌کردن visualModelName بدون جایگزین آزموده‌شده ممنوع است.

**پرامپت عمومی برای ساخت نسخه جایگزین سلاح:**

یک نمونه مستقل از خانواده سلاح میدانی معاصر و واقع‌گرایانه بساز که silhouette واضح و تناسبات صنعتی قابل ساخت داشته باشد. طراحی را به برند یا سازنده واقعی منتسب نکن. Receiver، handguard، stock، magazine، sling، grip، optic و muzzle attachment را فقط در صورت نیاز فنی و به‌صورت اجزای منطقی جدا کن. محل گرفتن دست، محور barrel، محل muzzle، pivot خشاب و نقطه اتصال sling را دقیق علامت‌گذاری کن. سطح فلزی parkerized/anodized و پلیمر مات داشته باشد؛ edge wear فقط در لبه‌های تماس واقعی و نه به‌صورت خط سفید دور همه قطعات. مدل برای shoulder camera خوانا باشد و از تزئینات sci-fi، لوگو، حکاکی واقعی یا نور درخشان غیرواقعی اجتناب کند. خروجی باید امکان retarget animation و بررسی مستقل در Unity را فراهم کند. قبل از تبدیل یا جایگزینی، با WeaponDefinition و قرارداد FieldModels تطبیق داده شود.

---

## 6. مدل‌های ماژولار محیطی و بسته‌های مجاز

### 6.1 کیت ModKit — 17 قطعه FBX

مسیر: Assets/Resources/Environment/RedBay/Models/  
منبع: ModKit — Modular Building Kit & Prop Pack  
مجوز اعلام‌شده: CC0 1.0 در فایل attribution پروژه.

| فایل | alias معنایی قابل استفاده مجدد | کاربردهای تازه قابل تصور |
|---|---|---|
| SM_Floor_4m.fbx | پنل کف ماژولار 4 متری | انبار، پایگاه، اتاق خدماتی، سازه موقت |
| SM_Wall_Straight_4m.fbx | دیوار مستقیم 4 متری | بدنه ساختمان، راهرو، اتاق صنعتی |
| SM_Wall_Corner_4m.fbx | گوشه دیوار | اتصال گوشه و تغییر جهت پلان |
| SM_Wall_Damaged_4m.fbx | دیوار آسیب‌دیده | سازه متروک/درگیری‌دیده |
| SM_Wall_Reinforced_4m.fbx | دیوار تقویت‌شده | اتاق حساس، پناهگاه، محوطه امنیتی |
| SM_Wall_Doorway_4m.fbx | دیوار با بازشوی در | مسیر عبور |
| SM_Wall_Window_4m.fbx | دیوار پنجره‌دار | دید و نور طبیعی |
| SM_Wall_Arch_4m.fbx | دیوار/طاق قوسی | گذرگاه، اتصال معماری |
| SM_Roof_Flat_4m.fbx | پنل سقف تخت | ساختمان خدماتی/صنعتی |
| SM_Roof_Pitched_4m.fbx | پنل سقف شیب‌دار | خانه و ساختمان روستایی |
| SM_Stairs_4m.fbx | پله ماژولار | دسترسی عمودی |
| SM_Support_Column_3m.fbx | ستون سازه‌ای 3 متری | نگهداری سقف و سایه‌بان |
| SM_Vent_Wall.fbx | دیوار دارای تهویه | موتورخانه و فضای خدماتی |
| SM_Barrel_Dented.fbx | بشکه فرورفته | محوطه سوخت/انبار |
| SM_Crate_Broken.fbx | جعبه شکسته | انبار و صحنه‌های بار |
| SM_Pipe_2m.fbx | لوله 2 متری | انتقال سیال/تأسیسات |
| SM_Rubble_Pile.fbx | توده آوار | خرابی کنترل‌شده و انسداد مسیر |

**کاربرد عمومی:** این مجموعه را می‌توان از «ساختمان مخابراتی Red Bay» به یک ساختمان صنعتی، انبار، پاسگاه، درمانگاه، ساختمان مرزی یا اتاق موتورخانه تبدیل کرد. زبان هندسی و اندازه ماژول‌ها reusable است؛ کاربری نهایی را از layout مقصد بگیر.

**پرامپت reuse برای کیت ماژولار:**

با قطعات ماژولار 4 متری یک ساختمان قابل باور در محیط واقعی بساز. قبل از placement، footprint، ارتفاع، ضخامت دیوار، grid snapping، محل بازشوها و دسترسی تعمیرات را محاسبه کن. هیچ دیوار یا کف دو بار روی هم قرار نگیرد. هر doorway باید عرض و ارتفاع عبور واقعی داشته باشد؛ پنجره باید بازشوی حقیقی یا شیشه/fitting مستقل داشته باشد. پنل سقف نباید مسیر دسترسی یا فضای داخلی را ناخواسته ببندد. برای هر سازه structural، visual و non-walkable بودن را جدا تعیین کن. Collider دیوار و کف باید هم‌خوان با mesh باشد؛ NavMesh روی سطوح واقعاً قابل قدم‌زدن bake شود. سقف، پله، نرده و افت ارتفاع باید برای پرش/گیرکردن بازبینی شوند. مصالح را با محل جدید تطبیق بده؛ ظاهر نمک‌خورده ساحلی را در مکان خشک یا داخلی بدون علت فیزیکی کپی نکن.

### 6.2 مجموعه Kenney / Quaternius — 15 مدل GLB محیطی

مسیر: Assets/GameArt/CC0ShooterLibrary/Environment/  
منبع اعلام‌شده: Touhid-HZ/shooter-asset-library، بر پایه آثار Kenney و Quaternius.  
مجوز اعلام‌شده برای فایل‌های انتخاب‌شده: CC0 1.0. نام سازندگان به‌عنوان courtesy credit حفظ شود.

| دسته | فایل | alias عمومی |
|---|---|---|
| Cover | k-building-barricade-doorway-a.glb | دهانه ساختمان با مانع دفاعی |
| Cover | k-building-barricade-window-a.glb | پنجره ساختمانی مسدودشده |
| Industrial | k-city-industrial-building-a.glb | ساختمان صنعتی شهری |
| Industrial | k-city-industrial-building-e.glb | واریانت ساختمان صنعتی |
| Industrial | k-city-industrial-chimney-large.glb | دودکش صنعتی بزرگ |
| Industrial | k-city-industrial-detail-tank.glb | مخزن جزئیات صنعتی |
| Industrial | k-factory-box-large.glb | جعبه/ماشین‌آلات بزرگ کارخانه |
| Industrial | k-factory-catwalk-stairs.glb | پله دسترسی catwalk |
| Industrial | k-factory-catwalk-straight.glb | راهروی مرتفع صنعتی |
| Roads | k-city-roads-construction-barrier.glb | مانع موقت جاده |
| Roads | k-city-roads-road-intersection-barrier.glb | تقاطع خیابان با مانع |
| Roads | k-city-roads-road-straight-barrier.glb | قطعه مستقیم جاده با مانع |
| Roads | k-city-roads-road-straight.glb | قطعه مستقیم جاده |
| Vehicles | k-car-ambulance.glb | آمبولانس خدماتی |
| Vehicles | k-car-delivery-flat.glb | خودروی باری/تحویل |

**استفاده مجدد:** HIGH برای نقشه‌های شهری، صنعتی، بندری و جاده‌ای. برای محیط جدید، layout و signage و material و damage variation را از نو طراحی کن؛ خود GLBهای منبع را بدون نیاز تغییر نده. این asset library مجوز کل DEAD-EARTH را تعیین نمی‌کند.

---

## 7. سه مدل سفارشی OBJ/MTL — منبع هندسه Red Bay

مسیر: Assets/Art/RedBay/SourceModels/  
فرمت: Wavefront OBJ به‌همراه MTL هم‌نام.  
تنظیم import مستند: متر، Y-up، Z-forward، Scale Factor 1، Import Materials فعال، Normals محاسبه توسط Unity، Generate Lightmap UV فعلاً غیرفعال تا workflow نور تأیید شود.

| فایل source | alias عمومی | داده هندسی مستند | وضعیت/احتیاط |
|---|---|---|---|
| DE_RB_HoldingAnnex_Source.obj + .mtl | ساختمانک امنیتی/بازداشتگاه کوچک | حدود 2,548 مثلث؛ حدود 16.2m عرض، 12.3m عمق با cage، 4.83m ارتفاع؛ در فولادی، پنجره میله‌ای، parapet/drain، cage و gate | source geometry موجود؛ Unity import، prefab bake، collision و scene review pending |
| DE_RB_RiverCaveMouth_Source.obj + .mtl | دهانه قوس سنگی/ورودی تونل طبیعی | حدود 3,280 مثلث؛ 22m گستره بیرونی، 12m عمق؛ دهانه اسمی 6.4m عرض؛ اندازه ارتفاع در اسناد متفاوت ثبت شده | پیش از reuse، aperture واقعی mesh اندازه‌گیری شود؛ collider نباید راه عبور را ببندد |
| DE_RB_EchoTraceRecorder_Source.obj + .mtl | رکوردر/تحلیل‌گر سیگنال قابل حمل | حدود 1,276 مثلث؛ chassis حدود 120×190mm، با آنتن تا حدود 235mm؛ صفحه، دکمه، کنترل چرخشی، speaker ports، battery hatch، fasteners | نقش hardware عمومی قابل استفاده است؛ محتویات/نشان Echo Trace از mesh جدا و روایی مدیریت شود؛ prefab bake pending |

**قانون reuse:** عنوان «RedBay» بخشی از ردیابی منبع است، نه الزام placement. برای یک نقشه دیگر می‌توان alias عمومی به کار برد؛ اما اگر خود asset نشانگر داستانی/رنگ‌بندی/جزئیات ویژه Echo Trace دارد، باید آن قسمت به‌عنوان variant روایی باقی بماند.

---

## 8. GLBهای سفارشی و کاندیدهای منبع

| فایل موجود در مخزن | ارزیابی فنی ثبت‌شده | alias/امکان reuse | تصمیم |
|---|---|---|---|
| Assets/ArtSource/Characters/ExternalUnreviewed/ArmyCharacter1/army_character_1.glb | حدود 9,761 tris، 7 mesh، 7 material؛ skin و animation ندارد؛ scale/axis/visual fit تأیید نشده | فقط یک مدل انسانی static candidate؛ نه دشمن rigged | SOURCE_STAGED_UNREVIEWED؛ برای BLACKTIDE یا Humanoid runtime استفاده نشود |
| Assets/ArtSource/RedBay/Generated/DE_RB_CaspianFishingSkiff_Hero_Tripo.glb | حدود 8.2MB؛ فایل منبع GLB موجود؛ wrapper فعلی LOD/collision proxy قابل‌اعتماد ندارد | قایق کوچک ماهیگیری/قایق ساحلی | SOURCE_STAGED_UNREVIEWED؛ برای ساحل/رودخانه قابل ارزیابی، نه runtime placement تا import و QA |
| Assets/ArtSource/RedBay/Props/SatellitePanelComputer/gun_satellite_panel_computer.glb | حدود 8.71MB، 38,209 tris، 3 mesh، animation به نام 01؛ حدود bounds ثبت‌شده 62.892×34.370×6.832 واحد | کنسول کنترل/پنل ارتباطی صنعتی؛ نام فایل شامل gun را به کاربرد سلاح تعبیر نکن | SOURCE_STAGED_UNREVIEWED؛ CC-BY 4.0 طبق provenance intake؛ attribution/scale/pivot/material/collider/LOD/animation و Android review لازم |
| Assets/ArtSource/Weapons/Candidates/RocketsGun/rockets_gun.glb | حدود 8.91MB، 133,486 tris، 9 mesh، بدون animation؛ محور و scale نامطمئن | صرفاً candidate یک prop سلاح بزرگ | SOURCE_STAGED_UNREVIEWED؛ به دلیل polygon و scale/axis/rigging pending مستقیماً مصرف نشود |

**قاعده ویژه برای panel computer:** یک Editor-time builder و طرح placement برای Communications Outpost ثبت شده است؛ این به معنی prefab یا scene instance آماده نیست. نقش اولیه آن visual-only بوده و collider، mission objective، interaction، save key یا NavMesh obstacle ندارد. برای reuse در محل دیگر، فقط پس از import/bake و visual inspection، محل جدید و نقش جدید تعریف شود.

---

## 9. بسته‌های procedural و prefabهایی که ابزار ساختشان وجود دارد

### 9.1 بسته 12تایی Red Bay Prop Pack

سازنده: Assets/Editor/RedBayPropPackBuilder.cs  
مسیر خروجی تعریف‌شده: Assets/Generated/RedBayPropPack/Prefabs/  
منو: DEAD-EARTH/Production/Build Red Bay Prop Pack  
اعتبارسنجی: DEAD-EARTH/Production/Validate Red Bay Prop Pack  
وضعیت مستند: ساخت prefab در Unity Editor هنوز pending؛ runtime-ready نیست.

| شناسه/نام | ابعاد هدف (متر) | توصیف reusable |
|---|---:|---|
| CaspianFishCrate | 0.82×0.56×0.54 | جعبه حمل ماهی/بار چوبی با slat و corner post؛ برای بندر، بازار، انبار و وسیله نقلیه |
| NetDryingFrame | 2.8×1.9×0.28 | قاب خشک‌کردن تور با رشته‌های طناب مجزا؛ برای اسکله، حیاط صیادی و کارگاه طناب |
| WeatheredBuoy | 0.42×0.80×0.42 | بویه پهلوگیری با rope eye و نوار بازتابی؛ برای ساحل و آبراه |
| HempRopeCoil | 1.00×0.16×0.72 | کلاف طناب کنفی چهار دور با انتهای آزاد؛ برای اسکله و انبار |
| DieselGenerator | 1.05×0.90×0.68 | ژنراتور قابل‌حمل با بدنه، مخزن سوخت، louver، اگزوز، skid و کنترل |
| CoastalCableReel | 0.56×1.02×0.98 | قرقره کابل با flange، spoke، محور و کابل پیچیده |
| OxideFuelDrum | 0.58×0.98×0.58 | بشکه سوخت زنگ‌زده با rib، port، filler و vent |
| MilitarySandbagCover | 2.45×0.92×0.68 | مانع کیسه‌شنی سه ردیفه، seam و tie؛ برای کنترل مسیر و cover |
| ConcreteRoadBarrier | 2.2×0.92×0.72 | مانع بتنی پیش‌ساخته با remnant نوار بازتابی |
| WreckFuselageFragment | 1.35×1.35×3.00 | قطعه بدنه هواگرد با rib داخلی و skin پاره؛ مناسب debris field، نه کل لاشه هواگرد |
| WreckedSeatFrame | 0.68×1.10×0.72 | قاب صندلی هواگرد، pan، belt و بقایای cushion |
| FieldSupplyChest | 0.96×0.62×0.84 | صندوق فلزی تجهیزات با در، corner guard، hinge و latch |

**ساختار مورد انتظار builder:** LOD0 جزئیات کامل، LOD1 silhouette ساده، rendererهای دارای material و یک root BoxCollider. هندسه طناب‌ها meshهای tube کم‌ضلع است. ابزار باید خروجی‌های موجود را حفظ کند و فقط فایل‌های مفقود را بسازد. ساخت prefab به‌تنهایی scene placement یا gameplay integration نیست.

**پرامپت عمومی بسته prop:**

از شرح دقیق و ابعاد درج‌شده برای ساخت یک prop مستقل استفاده کن. هر قطعه را به اجزای واقعی سازنده تقسیم کن (چوب، ورق فلز، پارچه، طناب، پیچ، لولا، لاستیک، کابل). در LOD0 شکل، لبه، seam، بست، جزئیات آسیب و اتصال قابل دیدن باشد؛ LOD1 فقط silhouette و قطعات بزرگ را حفظ کند. مدل را روی pivot منطقی بساز و bounding box را از ابعاد هدف فراتر نبر. collider باید محدوده فیزیکی واقعی را پوشش دهد، نه اینکه حجم خالی داخل قاب یا فضای قابل عبور را پر کند. برای variantهای منطقه‌ای فقط material/weathering و accessory را عوض کن؛ ساختار اصلی prop را بی‌دلیل دوباره طراحی نکن.

### 9.2 بسته ماژولار v16 — 20 ریشه prop

سند: Documentation/Production/RED_BAY_MODULAR_PROP_KIT_V16_FA.md  
فایل GLB و ZIP در لینک خارجی آن سند معرفی شده‌اند اما باینری اصلی در شاخه فعلی مخزن نیست؛ بنابراین این فهرست را دارایی حاضر/واردشده مخزن نشمار.

ریشه‌های معرفی‌شده:
1. Ammo Crate — جعبه مهمات
2. Field Case — کیف/کیس میدانی
3. Fuel Drum — بشکه سوخت
4. Sandbag Barricade — سنگر کیسه‌شنی
5. Concrete Barrier — مانع بتنی
6. Razor Wire Fence — حصار سیم خاردار
7. Diesel Generator — ژنراتور دیزلی
8. Relay Terminal — ترمینال رله
9. Radio Mast — دکل رادیویی
10. Water Jerrycan — گالن آب
11. Medical Case — جعبه پزشکی
12. Field Stretcher — برانکارد
13. Road Flare — فلر جاده‌ای
14. Quarantine Sign — تابلوی قرنطینه
15. Evidence Locker — کمد شواهد
16. Coastal Survey Beacon — بیکن نقشه‌برداری ساحلی
17. Echo Trace Device — دستگاه Echo Trace
18. VHF Handheld Radio — رادیوی دستی
19. Portable Tripod Searchlight — نورافکن سه‌پایه
20. Field Map Board with Compass — تخته نقشه میدانی و قطب‌نما

بسته همچنین اجزا/ریشه‌های مرتبط با قایق و عرشه Caspian را شامل می‌شود؛ تعداد اجزای قایق را نباید با تعداد دسته‌های مستقل prop یکی گرفت.

آمار ثبت‌شده خروجی خارجی: GLB 2.0؛ 683 node؛ 603 mesh definition؛ 11 material؛ 3 PNG تعبیه‌شده. برای 20 ریشه اصلی، LOD0 حدود 51,368 مثلث و LOD1 حدود 7,520 مثلث؛ نسبت LOD1 به LOD0 حدود 0.1464، یعنی نزدیک 85.4% کاهش تعداد مثلث. این آمار، اندازه‌گیری داخل فریم یا Android benchmark نیست.

**پرامپت reuse برای این کیت:** همه 20 ریشه را به‌عنوان خانواده propهای مستقل ببین؛ نام RedBay را به‌عنوان metadata منشأ نگه دار، ولی هر ریشه را با اسم عمومی مثل field case، signal mast یا portable searchlight توصیف کن. ریشه‌ها را در بسته جدید از نو دسته‌بندی نکن مگر اینکه hierarchy و root object واقعی بررسی شده باشد. source GLB، Blender source، preview و guide باید به‌عنوان یک بسته provenance-linked باقی بمانند. قبل از import، axis، unit، scale، hierarchy، LOD، collider و texture mapping را بررسی کن.

### 9.3 بسته ساختمان و مصالح Realism Kit

سازنده: Assets/Editor/RedBayRealismAssetBuilder.cs  
منو: DEAD-EARTH/Production/Build Red Bay Realism Kit  
وضعیت: ابزار تعریف‌شده؛ اجرای Unity Editor و تولید خروجی‌ها در این ممیزی انجام نشده است.

هشت ساختمان با ابعاد پایه:

| شناسه | alias عمومی | ابعاد پایه W×D×wall height | قابلیت ورود اعلام‌شده |
|---|---|---:|---|
| CaspianFisherHouse | خانه خانوادگی/روستایی | 8.6×7.2×2.8m | بله |
| FishingNetShed | انبار تور و قایق | 7.4×5.8×2.65m | خیر؛ پوسته محیطی |
| QuarantineCheckpointOffice | دفتر ایست بازرسی | 12.5×8.4×3.2m | خیر؛ پوسته محیطی |
| RelayServiceHut | اتاق خدمات ارتباطی/رله | 8.2×6.4×2.9m | بله |
| FieldClinic | درمانگاه و اتاق triage | 13.2×9.4×3.15m | بله |
| ForestRangerShelter | پناهگاه جنگلبان/کلبه جنگلی | 7.8×6.8×2.75m | بله |
| CoastalMaintenanceWarehouse | انبار تعمیرات صنعتی | 18.4×12.4×4.4m | خیر؛ پوسته محیطی |
| WaterPumpHouse | موتورخانه/خانه پمپ آب | 9.4×7.8×3.0m | خیر؛ پوسته محیطی |

برای reuse در مناطق دیگر، نوع ساختمان را نگه دار اما مصالح، roof system، drainage، interior، wiring و weathering را با اقلیم مقصد بازطراحی کن. ساختمان‌هایی که Enterable=false دارند، نباید در توضیح/پرامپت به interior قابل بازی یا مسیر عبور تبدیل شوند مگر اینکه interior و openings واقعاً ساخته و تست شوند.

#### هفت خانواده surface/material

Builder فعلی هفت خانواده می‌سازد و برای هر یک Base، Normal و Mask texture در 1024px تعریف می‌کند:

| Material ID | رفتار سطحی مورد انتظار | استفاده |
|---|---|---|
| SaltPlaster | گچ مات با لکه آب و رسوب نمک | خانه، دیوار و ساختمان ساحلی |
| WeatheredTimber | چوب نم‌خورده، آفتاب‌دیده و خراش‌دار | قاب، تخته، سازه چوبی |
| OxideSteel | فولاد اکسیدشده، metallic بالا و زبری کنترل‌شده | سقف، مخزن، لولا و اتصالات |
| SaltConcrete | بتن خشن و رسوب‌گرفته | دیوار، کف و سازه خدماتی |
| TerracottaTile | سفال/تایل با roughness و تغییر رنگ طبیعی | سقف‌های شیب‌دار |
| WetCanvas | پارچه خیس، مات و دارای weave | پوشش، کیسه، برزنت |
| SmokedGlass | شیشه دودی با بازتاب محدود | پنجره و نمایشگر |

این‌ها material family procedural هستند، نه اسکن فتوگرامتری. اگر PBR را به یک pipeline دیگر منتقل می‌کنی، Base/Normal/Mask و color space را جدا بررسی کن؛ Mask در این builder به MetallicGloss workflow متصل می‌شود و آن را بدون بررسی به packed ORM استاندارد دیگری نسبت نده.

#### یازده VFX کوچک و قابل انتقال

Builder دقیقاً 11 prefab VFX تعریف کرده است. مدت‌ها و نرخ‌ها پارامتر authored در کد هستند، نه performance measurement نهایی:

| شناسه | کاربرد معنایی | رفتار/زمان authored |
|---|---|---|
| RainPuddleImpact | برخورد قطره باران به آب جمع‌شده | one-shot، حدود 0.45s، burst 2–5، سقف 24 particle |
| ShallowWaterSplash | پاشش آب کم‌عمق | one-shot، حدود 0.70s، burst 7–12، سقف 48 |
| MudFootstepPuff | پف کوچک گل هنگام قدم | one-shot، حدود 0.55s، burst 4–8، سقف 32 |
| WetLeafGust | وزش برگ خیس | looping، emission حدود 12/s، سقف 72 |
| CoastalDustPuff | گردوغبار سبک ساحلی | one-shot، حدود 0.80s، burst 8–14، سقف 56 |
| ConcreteImpactDust | گرد بتن ناشی از ضربه | one-shot، حدود 0.65s، burst 9–16، سقف 64 |
| MetalImpactSparks | جرقه برخورد فلز | one-shot، حدود 0.55s، burst 7–13، سقف 48 |
| RelayElectricalArc | قوس کوتاه الکتریکی روی رله | one-shot، حدود 0.40s، burst 5–9، سقف 32 |
| GeneratorSteamLeak | نشت بخار از ژنراتور | looping، حدود 9/s، سقف 84 |
| SignalFlareSmoke | دود پیوسته فلر | looping، حدود 17/s، سقف 120 |
| WreckDistantSmoke | ستون دود دوردست از لاشه | looping، حدود 8/s، سقف 160 |

**محدوده reuse:** از این افکت‌ها به‌عنوان خانواده اثرات کوتاه محیطی استفاده کن. اگر اثر در فضای سرد، گرم، داخل تونل، باد شدید یا محیط کم‌نور دیده می‌شود، سرعت، gravity، opacity، رنگ، particle size، cone، drift و duration را براساس فیزیک محل تنظیم کن. جرقه الکتریکی نباید مثل نور جادویی بدرخشد؛ دود باید با باد و منبع احتراق جهت‌گیری کند؛ پاشش آب باید با سطح آب و سرعت برخورد هماهنگ باشد.

#### 500-point Environmental Detail Pass

ابزار، یک prefab تزئینات محیطی بصری با 500 placement تعریف می‌کند؛ تقسیم authored به شرح زیر است: 110 ساحل غربی، 90 خلیج صیادی، 150 جنگل هیرکانی، 65 یال کاج و 85 حاشیه floodplain. این توزیع مختص نقشه 1 کیلومتری Red Bay است و نباید به نقشه‌ای دیگر کپی شود. ده خانواده جزئیات عبارت‌اند از CaspianShale، Driftwood، SaltPlank، ConcreteFragment، Sandbag، OxideDrum، ReedStem، FishingFloat، TornCanvas و NetWeight. این pass برای جزئیات بصری است، نه collision، pathfinding، objective trigger یا interactive gameplay. در نقشه دیگر، density و biome table را مجدداً نمونه‌برداری و برای مسیرهای بازیکن و objectiveها clearance تعریف کن.

---

## 10. تصاویر، conceptها، پرتره‌ها و UI art

### 10.1 ده concept sheet در ArtSource

مسیر: Assets/ArtSource/RedBay/ConceptSheets/  
این فایل‌ها مرجع طراحی دوبعدی‌اند؛ هیچ‌کدام به‌تنهایی mesh، UV، PBR map، collision، NavMesh یا prefab نیستند.

| فایل | alias تصویری عمومی | نقش مجاز |
|---|---|---|
| CaspianFisherHouse_Concept_2x2.jpg | خانه مسکونی ساحلی | مرجع معماری/مصالح؛ برای هر خانه جدید بدون کپی عین layout |
| CaspianFishingSkiff_Concept_2x2.jpg | قایق صیادی کوچک | مرجع silhouette، اجزای عرشه و اتصالات |
| CoastalRelayMast_Concept_2x2.jpg | دکل مخابراتی | مرجع سازه، مهاربندی و کابل |
| CoastalWarehouse_Concept_2x2.jpg | انبار صنعتی ساحلی | مرجع حجم، درگاه و ورق فلزی |
| FieldClinic_Concept_2x2.jpg | درمانگاه میدانی | مرجع interior و تجهیزات پزشکی |
| FieldRadio_Concept_2x2.jpg | رادیوی میدانی | مرجع prop و کنترل‌ها |
| FishingNetShed_Concept_MultiView.jpg | انبار و قاب خشک‌کردن تور | مرجع معماری/prop |
| HyrcanianRangerShelter_Concept_2x2.jpg | سرپناه جنگلبان جنگل مرطوب | مرجع کلبه و مواد طبیعی |
| QuarantineCheckpoint_Concept_2x2.jpg | ایست بازرسی و گیت | مرجع کنترل دسترسی |
| WaterPumpHouse_Concept_2x2.jpg | موتورخانه پمپاژ | مرجع تاسیسات آب و piping |

**پرامپت استفاده از concept sheet:** از تصویر فقط برای نسبت، silhouette، material breakup و منطق کارکرد الهام بگیر. نام جغرافیایی را به role عمومی تبدیل کن، ولی معماری را با اقلیم جدید بازتولید کن. در نسخه جدید، نسبت پنجره، شیب سقف، drainage، دسترسی تعمیرات، foundation و مسیر کابل/لوله را منطقی بساز. خروجی باید یک asset جدید و مستقل باشد، نه کپی pixel-level از تصویر مرجع.

### 10.2 نه تصویر Campaign Key Art

مسیر: Assets/Resources/Art/Campaign/  
همه این موارد 2D concept/key art هستند، نه مدل یا محیط سه‌بعدی.

| فایل | موضوع فعلی | محدودیت |
|---|---|---|
| AjaxField.jpg | key art قهرمان فصل اول | Ajax identity؛ NARRATIVE_LOCKED |
| CoastToForest.jpg | پیش‌نمایش مسیر ساحل تا جنگل فصل دوم | reference فصل دوم، نه level قابل بازی |
| Blacksite.jpg | تصویر محیط Black Site فصل سوم | reference محیط/روایت |
| CypherRadio.jpg | key art فرماندهی/ارتباط فصل چهارم | هویت Cypher و context روایی |
| DispersalCore.jpg | key art پایان/هسته فصل پنجم | عنصر روایی حساس |
| EldraskiLab.jpg | دانشمند/آزمایشگاه | identity و داستان Eldraski |
| ShadowRecon.jpg | مرجع کاراکتر شناسایی Shadow | identity locked |
| EchoTraceDevice.jpg | مرجع دستگاه Echo Trace | hardware reference؛ جزئیات story prop |
| EnemyPatrol.jpg | مرجع archetype گشت دشمن | concept، نه مدل rigged |

حقوق منبع خارجی این تصاویر در مستندات فعلی به‌طور مستقل تأیید نشده است. برای انتشار عمومی/تجاری، حقوق و provenance باید تکمیل شود. Chapters 02–05 در حال حاضر visual preview هستند؛ از این تصاویر نتیجه نگیری که آن فصل playable یا محیط سه‌بعدی نهایی دارد.

### 10.3 چهار background / environment plate

مسیر: Assets/Resources/Art/Environments/

| فایل | composition و استفاده فعلی | alias عمومی و reuse |
|---|---|---|
| RedBay_MainMenu_Background.jpg | establishing view ساحل خزر، pebble shore، خط جنگل/کوه، mast دوردست و هواگرد آسیب‌دیده؛ فضای خالی سمت چپ و پایین برای متن | plate ساحل/منطقه ساحلی؛ برای صفحه منو یا dossier با فضای منفی کافی قابل اقتباس |
| RedBay_ShoreLanding_Background.jpg | پیامد فرود، لاشه هلیکوپتر، تجهیزات نجات، mast و دیواره جنگل | plate «پس از فرود اضطراری»؛ نه صرفاً صفحه shore |
| RedBay_EchoArchive_Background.jpg | اتاق رله متروک، radio receiver، کابل، نقشه بدون متن خوانا و پنجره بارانی | plate اتاق آرشیو/مخابرات؛ برای UI archive یا investigation |
| RedBay_CaspianCoast_Concept.jpg | concept ساحل کاسپین | مرجع بصری محیط، نه geometry |

سه background اول JPEG landscape با نسبت 16:9 هستند؛ mipmaps خاموش، alpha خاموش، texture import max 2048. تصویرها نباید لوگو، عنوان، دکمه، HUD، متن یا watermark baked-in داشته باشند؛ typography و panel باید در uGUI قابل ویرایش بماند. مسیر resource routing فعلی: Home/Settings/personnel/credits/exit از MainMenu؛ campaign dossier/armory از ShoreLanding؛ Echo Archive از EchoArchive؛ fallback keyArt برای صفحات دیگر. این routing را هنگام انتقال screen نگه دار یا با تست UI جایگزین کن.

### 10.4 یازده dossier portrait و سیزده portrait/icon

مسیر dossier: Assets/Resources/Art/Dossiers/  
فایل‌ها: Airman، Ajax، Blaze، Crow، Cypher، Eldraski، Marlowe، Medix، Sentry، Shadow و Warden با پسوند JPG.

مسیر portrait: Assets/Resources/Art/Portraits/  
فایل‌ها: AR4، Airman، Ajax، Blaze، Crow، Cypher، Eldraski، K9، Marlowe، Medix، Sentry، Shadow و Warden با پسوند PNG.

این‌ها portrait یا UI icon هستند؛ مدل سه‌بعدی، texture صورت، rig یا مدل NPC نیستند. نام character را حفظ کن. Portrait یک شخصیت را برای شخصیت دیگری استفاده نکن. AR4 و K9 در دسته portrait به خانواده weapon مربوط‌اند، نه شخصیت انسانی. هر استفاده جدید باید نسبت تصویر، alpha، face crop، رنگ پس‌زمینه، وضوح و خوانایی در اندازه UI موبایل را حفظ کند.

### 10.5 Atlas بیست آیکون Inventory

فایل runtime: Assets/Resources/Art/Inventory/DEAD_EARTH_InventoryAtlas.png  
منبع برداری: Documentation/Production/ArtSource/DEAD_EARTH_InventoryAtlas.svg

مشخصات ثابت: 640×512px؛ grid برابر 5 ستون × 4 ردیف؛ هر سلول 128×128px؛ 20 icon با background شفاف.

ترتیب spriteها یک قرارداد runtime است و نباید جابه‌جا شود:
1. AmmoCrate
2. FieldCase
3. FuelDrum
4. Sandbag
5. Generator
6. RelayTerminal
7. RadioMast
8. WaterJerrycan
9. MedicalCase
10. FieldStretcher
11. RoadFlare
12. QuarantineSign
13. EvidenceLocker
14. CoastalBeacon
15. RadioHandset
16. Compass
17. AccessCard
18. Respirator
19. BatteryPack
20. FieldMap

رنگ‌های اصلی: Bone، Rescue Orange و Signal. کد loader در Unity مختصات ردیف را برای تفاوت top-left و bottom-left origin معکوس می‌کند. ترتیب را با Names array در InventoryIconAtlas.cs هماهنگ نگه دار.

**پرامپت توسعه atlas:** یک icon سیلوئت‌محور و خوانا در فضای 128×128 با پس‌زمینه transparent بساز. ضخامت خط، زاویه دوربین، نور، palette، margin داخلی، optical center و کنتراست را با iconهای فعلی هماهنگ کن. نوشته، سایه خارج از سلول، قاب، watermark یا جزئیات ریز غیرقابل‌خواندن اضافه نکن. اضافه‌شدن آیکون جدید باید با تغییر کنترل‌شده atlas و Names array و regression test همراه باشد؛ آیکون‌های موجود جابه‌جا نشوند.

### 10.6 هشت تصویر در ریشه Art

فایل‌ها: Approach.jpg، Egress.jpg، Mayday.jpg، RedBay.jpg، Shore.jpg، Station.jpg، Storm.jpg و DeadEarth.png در مسیر Assets/Resources/Art/.

اسم فایل به‌تنهایی برای نسبت دادن scene، کاراکتر یا نقش کافی نیست. قبل از reuse خود تصویر را بررسی کن، aspect ratio، resolution و compositional negative space را ثبت کن. DeadEarth.png را به‌عنوان هویت/گرافیک اصلی پروژه فرض کن مگر اینکه خود asset review چیز دیگری ثابت کند؛ آن را به لوگوی faction یا signage محیطی تبدیل نکن. این فایل‌ها را در manifest تصویر دسته‌بندی کن و به صرف مشابه بودن نام فایل با یک مأموریت، آن را به مأموریت دیگر map نکن.

### 10.7 پنج texture خام

مسیر: Assets/Resources/Textures/

- Fibre.png
- Grit.png
- Roughness.png
- Trail.png
- Weave.png

این‌ها texture source هستند. نام Roughness به معنی channel packing یا color-space صحیح در تمام shaderها نیست. قبل از reuse، ابعاد، channelها، gamma/linear، tileability، seam، نوع map، فشردگی و پاسخ آن در shader مقصد را بررسی کن. این پنج فایل را بدون بررسی، یک PBR material set کامل اعلام نکن.

---

## 11. صدا و موسیقی — 113 فایل OGG و 137 رخداد Manifest

### 11.1 قرارداد اتصال

Manifest canonical:
Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json

در آن 137 event ID با Resource path، bus، loop flag، spatial flag و فاصله min/max ثبت شده است. این تعداد event ID با تعداد فایل‌های فیزیکی OGG برابر نیست؛ eventهای متعدد ممکن است یک clip را بازاستفاده کنند. در شاخه ممیزی‌شده 113 فایل OGG قابل مشاهده است: 5 ambience، 14 music، 53 SFX و 41 voice. مستند integration ledger هشت event را هنوز فاقد فایل نهایی معرفی می‌کند؛ بنابراین قبل از ادعای تکمیل بانک صدا، Manifest و فایل‌های واقعی را در همان commit دوباره reconcile کن.

شناسه‌ها را برای reuse عوض نکن. اگر یک صدا در محیط دیگری مصرف می‌شود، event ID تازه فقط در صورت نیاز واقعی به رفتار مستقل تعریف شود؛ همان clip می‌تواند چند event مستقل داشته باشد اما routing باید صریح باشد. صدای UI دوبعدی را به صدای world-space تبدیل نکن و صدای world-space را به UI بدون دلیل تبدیل نکن.

### 11.2 پنج ambience موجود

مسیر: Assets/Resources/Audio/Ambience/

| فایل | نقش عمومی | loop |
|---|---|---|
| Cave.ogg | فضای آکوستیکی غار/تونل | بله، با تست loop boundary |
| Coast.ogg | ساحل و آب دور/نزدیک | بله، با تغییرات باد/موج کنترل‌شده |
| Jungle.ogg | پوشش صوتی جنگل | بله؛ گونه زیستی و اقلیم را با صحنه تطبیق بده |
| Rotor.ogg | صدای rotor/هواگرد | loop طبق Manifest؛ فاصله و attenuation اهمیت دارد |
| Static.ogg | نویز/حامل رادیویی | loop طبق Manifest؛ EQ و ducking کنترل شود |

### 11.3 چهارده موسیقی موجود

مسیر: Assets/Resources/Audio/Music/

Canopy.ogg، Combat.ogg، Echo.ogg، Ending.ogg، Escape.ogg، Insertion.ogg، Mayday.ogg، Menu.ogg، Reveal.ogg، Shore.ogg، Stealth.ogg، Suspense.ogg، Transition.ogg و Trust.ogg.

این‌ها music bedهای موجود هستند؛ استفاده در mission جدید باید با شدت روایی، tempo، ورود/خروج، ducking دیالوگ و transition هماهنگ شود. loop بودن هر cue را از Manifest بخوان؛ از عنوان فایل درباره loopable بودن نتیجه نگیر.

### 11.4 پنجاه‌وسه SFX موجود

مسیر: Assets/Resources/Audio/SFX/

| خانواده | فایل‌ها | پیشنهاد کاربرد |
|---|---|---|
| brass | Brass1.ogg تا Brass4.ogg | variation برای تعامل/فلز؛ جنس واقعی و loudness را گوش کن |
| brush | Brush1.ogg تا Brush4.ogg | قدم/تماس روی سطح نرم گیاهی یا برس‌مانند |
| dune | Dune1.ogg تا Dune4.ogg | قدم در شن/سطح خشک |
| harness | Harness1.ogg تا Harness4.ogg | حرکت تجهیزات/بند و gear foley |
| plank | Plank1.ogg تا Plank4.ogg | قدم/تماس روی تخته |
| shale | Shale1.ogg تا Shale4.ogg | قدم روی سنگ‌ریزه/سنگ شکسته |
| wash | Wash1.ogg تا Wash4.ogg | تماس/قدم در سطح خیس |
| سایر | Alert.ogg، Checkpoint.ogg، Confirm.ogg، Crash.ogg، Down.ogg، Empty.ogg، Equip.ogg، Found.ogg، Health.ogg، Hostile.ogg، Hurt.ogg، Impact.ogg، Interference.ogg، Jump.ogg، Land.ogg، Leaves.ogg، Pistol.ogg، Radio.ogg، Reload.ogg، Rifle.ogg، Sand.ogg، Scanner.ogg، Select.ogg، Smoke.ogg، Stone.ogg | eventهای UI، weapon، interaction، impact، player foley و Echo Trace؛ routing و bus را از Manifest بخوان |

Variationهای 1 تا 4 را طوری استفاده کن که صدای قدم پشت‌سرهم pattern مکانیکی و تکراری نسازد. انتخاب سطح باید از نوع سطح واقعی، سرعت و وزن کاراکتر بیاید، نه random انتخاب بی‌قید.

### 11.5 چهل‌ویک فایل Voice موجود

مسیر: Assets/Resources/Audio/Voice/

breach.ogg، check.ogg، dlg.archive.01.ogg، dlg.archive.02.ogg، dlg.command.01.ogg، dlg.command.02.ogg، dlg.contact.01.ogg، dlg.contact.02.ogg، dlg.convoy.01.ogg، dlg.crow.01.ogg، dlg.eldraski.01.ogg، dlg.eldraski.02.ogg، dlg.eldraski.03.ogg، dlg.escape.01.ogg، dlg.final.01.ogg، dlg.final.02.ogg، dlg.fogline.01.ogg، dlg.marlowe.01.ogg، dlg.open.01.ogg، dlg.open.02.ogg، dlg.relay.01.ogg، dlg.shadow.01.ogg، dlg.shadow.02.ogg، dlg.shore.01.ogg، dlg.trace.01.ogg، dlg.trace.02.ogg، early.ogg، evac.ogg، exit.ogg، forest.ogg، grid.ogg، kit.ogg، leave.ogg، locator.ogg، loop.ogg، mayday.ogg، patrol.ogg، proof.ogg، rescue.ogg، tape.ogg و wounded.ogg.

این 41 clip طبق اسناد فعلی synthetic TTS هستند، نه performance ضبط‌شده توسط بازیگر نهایی. صدای کاراکتر، radio filter، spatial mode، subtitles و duration metadata باید با Comms و Audio Manifest سازگار بماند.

### 11.6 Voice routing و شناسه‌های کلیدی Comms

داده Assets/Resources/Comms.json شامل 86 خط است: 41 clip صوتی و 45 خط caption-only. caption-only را به‌عنوان صدا حساب نکن.

| خط | مأموریت | گوینده | مدت ثبت‌شده | radio |
|---|---|---|---:|---|
| dlg.open.01 | 01-01 | Cypher | 6.435s | بله |
| dlg.open.02 | 01-01 | Ajax | 4.949s | بله |
| dlg.shore.01 | 01-01 | Cypher | 4.760s | بله |
| dlg.contact.01 | 01-01 | Shadow | 6.236s | بله |
| dlg.contact.02 | 01-01 | Ajax | 3.616s | بله |
| dlg.trace.01 | 01-02 | Unknown recording | 6.574s | بله |
| dlg.trace.02 | 01-02 | Cypher | 5.598s | بله |
| dlg.eldraski.01 | 01-02 | Dr. Eldraski | 7.788s | خیر |
| dlg.eldraski.02 | 01-02 | Ajax | 1.017s | خیر |
| dlg.eldraski.03 | 01-02 | Dr. Eldraski | 8.678s | خیر |
| dlg.escape.01 | 01-03 | Cypher | 6.017s | بله |
| dlg.fogline.01 | 02-01 | Medix | 5.397s | خیر |
| dlg.convoy.01 | 02-02 | Blaze | 7.985s | بله |
| dlg.relay.01 | 02-03 | Ajax | 5.944s | بله |
| dlg.archive.01 | 03-02 | Dr. Eldraski | 7.498s | خیر |
| dlg.archive.02 | 03-02 | Ajax | 6.463s | خیر |
| dlg.command.01 | 04-01 | Cypher | 3.085s | بله |
| dlg.command.02 | 04-01 | Ajax | 6.170s | بله |
| dlg.shadow.01 | 04-02 | Shadow | 5.275s | خیر |
| dlg.shadow.02 | 04-02 | Ajax | 4.949s | خیر |
| dlg.crow.01 | 04-03 | General Crow | 7.646s | خیر |
| dlg.marlowe.01 | 04-03 | Dr. Marlowe | 7.198s | خیر |
| dlg.final.01 | 05-03 | Cypher | 4.320s | بله |
| dlg.final.02 | 05-03 | Ajax | 2.689s | خیر |
| check | 01-01 | Ajax | 3.977s | بله |
| grid | 01-01 | Cypher | 3.703s | بله |
| loop | 01-01 | Cypher | 3.146s | بله |
| mayday | 01-01 | Pilot | 2.153s | بله |
| kit | 01-01 | Medix | 4.971s | بله |
| tape | 01-01 | Unknown recording | 4.713s | بله |
| wounded | 01-01 | Pilot | 2.415s | خیر |
| rescue | 01-02 | Medix | 3.861s | خیر |
| leave | 01-02 | Medix | 3.733s | بله |
| forest | 01-02 | Shadow | 4.173s | بله |
| patrol | 01-02 | Blaze | 4.168s | بله |
| breach | 01-02 | Cypher | 4.650s | بله |
| early | 01-03 | Dr. Eldraski | 2.734s | خیر |
| locator | 01-03 | Shadow | 3.540s | بله |
| exit | 01-03 | Ajax | 2.983s | بله |
| evac | 01-03 | Cypher | 4.606s | بله |
| proof | 01-03 | Ajax | 4.362s | بله |

این مدت‌ها durationهای ثبت‌شده در Comms هستند، نه مجوز crop کردن فایل یا تغییر pitch. دیالوگ‌های radio باید با channel bandwidth، radio noise و spatial ownership درست پردازش شوند؛ گفت‌وگوی رو در رو نباید به‌طور خودکار radio filter بگیرد.

### 11.7 هشت رخداد صوتی دارای فایل نهاییِ مورد انتظار

در مستند integration صوتی، 129 event از 137 event به فایل resolve می‌شوند و 8 رخداد زیر هنوز به فایل تولیدی/نهایی نیاز دارند:

| ID | resource path | توضیح |
|---|---|---|
| et_echo_trace_pulse | SFX/Generated/DE_EchoTrace_Pulse | پالس دستگاه |
| et_radio_carrier_lost | SFX/Generated/DE_Radio_CarrierLost | از دست رفتن carrier رادیو |
| et_three_impulse | SFX/Generated/DE_ThreeImpulse_Signal | سیگنال سه‌ضربه‌ای |
| int_evidence_seal | SFX/Generated/DE_Evidence_Seal | بستن پاکت/مهر شواهد |
| m_quarantine_gate | SFX/Generated/DE_Quarantine_Gate | دروازه مکانیکی |
| m_relay_power_on | SFX/Generated/DE_Relay_PowerOn | روشن‌شدن تجهیزات رله |
| mus_blacktide_pressure | Music/Blacktide_Pressure | cue تهدید BLACKTIDE |
| mus_three_impulses | Music/Three_Impulses | cue عنوان/نشانه سه ضربه |

شش SFX بالا در brief تولید جداگانه توضیح داده شده‌اند، اما صرف وجود prompt یا preview بیرونی ثابت نمی‌کند فایل WAV نهایی در مسیر runtime وجود دارد. دو موسیقی نیز در مستندات به‌صورت بسته جداگانه معرفی شده‌اند و نباید بدون تأیید باینری داخل repository آن‌ها را نصب‌شده محسوب کرد.

### 11.8 مشخصات authored برای شش SFX اختصاصی

brief جداگانه، master را WAV PCM16، stereo، 48 kHz، حدود 4.000229s و one-shot توصیف می‌کند؛ fade انتهایی 200ms دارد. مقادیر loudness/true-peak زیر گزارش مستندات بسته‌اند، نه اندازه‌گیری تازه روی repository file:

| نام | طراحی صوتی و فرکانسی هدف | ویژگی خروج |
|---|---|---|
| Echo Trace Pulse | click مکانیکی؛ carrier باریک‌باند با مرکز طراحی 1.1kHz و هارمونیک حدود 2.2kHz؛ tail کوتاه رادیویی | one-shot؛ 200ms fade |
| Three Impulse Signal | سه transient با مرکز طراحی 880Hz، 1.05kHz و 1.32kHz؛ هر ضربه با mechanical attack و noise tail کوتاه | one-shot؛ فاصله ضربه‌ها باید واضح و غیرمساویِ ماشینی/بی‌روح نباشد |
| Radio Carrier Lost | carrier باریک VHF در bed نویز، دو dropout/crackle، بسته شدن squelch | one-shot؛ پایان tail باید به سکوت کنترل‌شده برسد |
| Evidence Seal | حرکت دستکش، تماس با پاکت، کشیدن نوار tamper-evident، جداشدن چسب، snap قفل و فشرده‌شدن پارچه | one-shot؛ جزئیات نزدیک و خشک، نه صدای UI الکترونیکی |
| Quarantine Gate | click رله، موتور کم‌فرکانس، سایش زنجیر/غلتک، ضربه انتهایی و لرزش قفل | one-shot؛ decay مکانیکی با توقف کامل |
| Relay Power On | کلید، دو click الکترومکانیکی رله، hum ترانسفورمر، chirp کوتاه و tick نهایی | one-shot؛ hum با fade کنترل‌شده |

اعداد فرکانس در brief هدف طراحی‌اند و تا وقتی spectrum هر master اندازه‌گیری نشود، نباید آن‌ها را frequency calibration قطعی تلقی کرد.

### 11.9 دو موسیقی ویژه که loop نیستند

| cue | ساختار موسیقی | طول | fade داخلی | زمان runtime |
|---|---|---:|---|---|
| Three Impulses | D Dorian، 68 BPM، 5/4 | 88.235s | شروع 15.5s، پایان 14s | start delay 0.85s، transition 9s، non-loop |
| Blacktide Pressure | F-sharp Phrygian، 96 BPM، 7/8 با گروه‌بندی 4+3 | 87.500s | شروع 13.5s، پایان 14s | start delay 0.85s، transition 9s، non-loop |

این دو cue در مستندات به شکل source-rendered arrangements توصیف شده‌اند؛ ساخته‌شدن موسیقی از نت یا SoundFont را با ضبط ارکستر زنده یکی ندان. فایل نهایی، checksum، download، Unity import و Android listening باید جداگانه تأیید شود. آن‌ها را به‌دلیل fade طولانی به loop تبدیل نکن.

### 11.10 دستور عمومی تولید صدا برای دارایی‌های جدید

برای هر cue جدید یک جدول زمان‌بندی بساز: 0.00s attack، بازه بدنه، transientهای فرعی، decay، tail و نقطه silence. اگر loop است، waveform و phase continuity در مرز ابتدا/انتها را بررسی کن؛ اگر one-shot است، صدای آخر را ناگهانی truncate نکن. spectrum را اندازه بگیر و فرکانس‌های مزاحم برای دیالوگ را کنترل کن. bus و distance را طبق فضای بازی تعیین کن. موسیقی باید جای دیالوگ را نگیرد، ambience نباید از جهت فضایی غلط پخش شود و صدای UI نباید با world-space attenuation محو شود. خروجی master را قبل از تبدیل به OGG از نظر clipping، true peak، integrated loudness، noise floor، stereo compatibility و headset/mobile playback بررسی کن.

---

## 12. roster شخصیت‌ها — 34 archetype طراحی‌شده

منبع: Assets/Resources/CharacterArchetypes/ProductionManifestV1.json  
این فایل roster و prompt/profile است؛ 34 مدل 3D حاضر در مخزن نیست.

| ID | نام | faction | نقش | وضعیت |
|---|---|---|---|---|
| bt-01-scout | Tarin Vale | BLACKTIDE | Scout | candidate خارجی؛ دانلود/rig/import تأیید نشده |
| bt-02-rifleman | Darya Kest | BLACKTIDE | Rifleman | DESIGN_ONLY |
| bt-03-lookout | Nima Soren | BLACKTIDE | Lookout | DESIGN_ONLY |
| bt-04-patrol-lead | Ilian Voss | BLACKTIDE | Patrol Lead | DESIGN_ONLY |
| bt-05-heavy-guard | Boris Kade | BLACKTIDE | Heavy Guard | DESIGN_ONLY |
| bt-06-flanker | Ramin Dast | BLACKTIDE | Flanker | DESIGN_ONLY |
| bt-07-field-medic | Sadaf Mehr | BLACKTIDE | Field Medic | DESIGN_ONLY |
| bt-08-radio-tech | Kian Rusk | BLACKTIDE | Radio Technician | DESIGN_ONLY |
| bt-09-rain-patrol | Mara Venn | BLACKTIDE | Rain Patrol | DESIGN_ONLY |
| bt-10-night-patrol | Soren Pike | BLACKTIDE | Night Patrol | DESIGN_ONLY |
| bt-11-veteran | Farhad Orl | BLACKTIDE | Veteran | DESIGN_ONLY |
| bt-12-breacher | Leyla Dorn | BLACKTIDE | Breacher | DESIGN_ONLY |
| sur-13-rescue-swimmer | Elias Venn | SURVIVORS | Rescue Swimmer | DESIGN_ONLY |
| sur-14-village-guide | Nastaran Dary | SURVIVORS | Village Guide | DESIGN_ONLY |
| sur-15-scientist | Dr. Arman Saye | SURVIVORS | Field Scientist | DESIGN_ONLY |
| sur-16-river-boatwoman | Pari Nouri | SURVIVORS | River Boatwoman | DESIGN_ONLY |
| inf-17-shoreline-drifter | The Drowned | INFECTED | Shoreline Infected | DESIGN_ONLY |
| inf-18-forest-stalker | The Rootwalker | INFECTED | Forest Infected | DESIGN_ONLY |
| inf-19-flooded-bloater | The Siltbound | INFECTED | Flooded Infected | DESIGN_ONLY |
| inf-20-containment-runner | The Runner | INFECTED | Runner Infected | DESIGN_ONLY |
| bt-13-signal-interceptor | Mina Rook | BLACKTIDE | Signal Interceptor | DESIGN_ONLY |
| bt-14-breach-specialist | Oren Vask | BLACKTIDE | Breach Specialist | DESIGN_ONLY |
| bt-15-tracker | Soren Pell | BLACKTIDE | Tracker | DESIGN_ONLY |
| bt-16-detention-warden | Vera Noll | BLACKTIDE | Detention Warden | DESIGN_ONLY |
| bt-17-comms-officer | Hadi Mercer | BLACKTIDE | Communications Officer | DESIGN_ONLY |
| bt-18-dock-enforcer | Petra Sol | BLACKTIDE | Dock Enforcer | DESIGN_ONLY |
| sv-05-evacuation-guide | Roya Daryan | SURVIVORS | Evacuation Guide | DESIGN_ONLY |
| sv-06-mechanic | Arman Khosravi | SURVIVORS | Field Mechanic | DESIGN_ONLY |
| sv-07-radio-amateur | Niloofar Saye | SURVIVORS | Radio Amateur | DESIGN_ONLY |
| inf-05-echo-carrier | The Husher | INFECTED | Echo Carrier | DESIGN_ONLY |
| inf-06-brine-stalker | Brine Stalker | INFECTED | Brine Stalker | DESIGN_ONLY |
| inf-07-ash-sentinel | Ash Sentinel | INFECTED | Ash Sentinel | DESIGN_ONLY |
| bt-19-purge-liaison | Nadia Kelm | BLACKTIDE | Purge Liaison | DESIGN_ONLY |
| bt-20-evidence-custodian | Reza Nouri | BLACKTIDE | Evidence Custodian | DESIGN_ONLY |

### 12.1 قانون تبدیل نقش به prompt عمومی

برای مدل‌سازی چند کاراکتر با اسکلت مشترک، فقط بدن پایه و skeleton را مشترک کن؛ شخصیت، لباس، تجهیزات، proportions، scars، hair، face، material، pose و رفتار باید از archetype مخصوص خودش بیاید. برای Scout/Rifleman/Lookout و نقش‌های دیگر، variation را با gear/material/hierarchy انجام بده، نه اینکه سه بدن بی‌ربط بسازی یا همه را با یک لباس و head یکسان تولید کنی.

برای شخصیت‌های infected، «آسیب» را به آناتومی، رفتار حرکتی و وضعیت بافت متصل کن؛ پوست سوخته/خیس/متورم نباید صرفاً یک overlay قرمز باشد. رطوبت، گل، نمک، زخم و پارگی لباس باید با محل و علت آسیب منطبق باشد. از gore غیرضروری یا ظاهر کارتونی اجتناب کن.

### 12.2 گیت فنی شخصیت

| معیار | Combat Humanoid | Civilian Humanoid |
|---|---:|---:|
| قد هدف | 1.50–2.08m | 1.48–2.08m |
| حداکثر استخوان | 90 | 90 |
| حداکثر skin influences | 4 | 4 |
| حداکثر material slots | 4 | 4 |
| حداکثر texture dimension | 2048 | 2048 |
| LOD0 | 40,000 tris | 32,000 tris |
| LOD1 | 18,000 tris | 14,000 tris |
| LOD2 | 7,000 tris | 6,000 tris |
| LOD3 | 2,000 tris | 1,800 tris |

PBR channels لازم: BaseColor، Normal، MetallicRoughness و Occlusion. قبل از قبول کاراکتر، deformation در مفاصل شانه/لگن/آرنج/زانو/مچ، clipping لباس، hand pose، کف پا، root motion، weapon mount و تمام clipهای لازم تست شود.

---

## 13. دارایی‌های مواد و بافت که فقط در provenance ثبت شده‌اند

manifest provenance چند منبع خارجی/تولیدی معرفی می‌کند که فایل نهایی آن‌ها لزوماً در repository نیست:

| شناسه | نام | وضعیت ثبت‌شده | تصمیم |
|---|---|---|---|
| MAT-WET-BASALT-SOURCE-001 | تصویر منبع M_WetBasalt | تصویر تولیدی 1024×1024؛ PBR maps در manifest خالی؛ Unity import نشده | source reference؛ PBR کامل نیست |
| MAT-FADED-CORDURA-SOURCE-001 | تصویر منبع M_FadedCordura | تصویر تولیدی 1024×1024؛ maps درخواست شده اما دریافت نشده | source reference؛ PBR کامل نیست |
| MAT-WET-BASALT-SOURCE-002 | تصویر seamless Wet Basalt | 1024×1024؛ استخراج map ناموفق؛ seam تأیید نشده | source reference؛ نه seamless تأییدشده و نه PBR |

هیچ‌یک را بدون دریافت mapهای درست و بررسی tileability، color space، normal orientation و roughness response به Unity material نهایی تبدیل‌شده معرفی نکن. برای رندر واقعی، Base Color/Normal/Roughness/Metalness/AO/Height را فقط در صورت نیاز surface بساز و برای هرکدام رزولوشن، bit depth، compression، channel و hash ثبت کن.

---

## 14. مواردی که عمداً در شاخه فعلی دارایی فعال محسوب نمی‌شوند

- فایل‌های Blacktail و Laser Headphones و textureهای همراه در cleanup قبلی به‌علت ابهام منبع/مجوز یا وابستگی به IP تجاری از tree فعال حذف/قرنطینه شده‌اند؛ آن‌ها را از تاریخچه Git دوباره به pipeline وارد نکن.
- بسته Ajax_new.zip و GLB داخل آن در مستندات به‌عنوان فایل بررسی‌شده ثبت شده، اما باینری موردنظر در شاخه فعلی قرار ندارد و prefab مقصد AjaxMedium ساخته نشده است. آن را runtime-ready ننام و Ajax اصلی را جایگزین نکن.
- Seven-package archive، project ZIP و archiveهای تاریخی در شاخه فعال نیستند. استخراج یا merge کامل archive به Unity root ممنوع است.
- ArtSource/IncomingAssetCandidates/01-UTCM-POV تا 07-Rocket-2 درخت فعلی فقط READMEهای intake دارند؛ وجود README را با وجود فایل مدل اشتباه نگیر.
- IncomingAssets/ZombieWalkTest/README.md شرح تست است؛ درخت فعلی مدل یا انیمیشن binary مربوطه را نشان نمی‌دهد.
- Scout خارجی با شناسه Creations3D در manifest ثبت شده، اما باینری GLB آن در repository staged نشده است؛ رگ، skin weights، UV/PBR، animation، deformation و Android هنوز تأیید نشده.
- دو موسیقی Storm Coast که در provenance ثبت شده‌اند، candidate بیرونی‌اند؛ فایل‌های نهایی در مخزن حاضر نیستند و شنود انسانی pending است.
- Assets/Resources/Art/Campaign/ تصاویر کلیدی هستند؛ نمی‌توان آن‌ها را به‌عنوان asset scene سه‌بعدی فصل‌های 02 تا 05 شمرد.
- prefabهای RedBay Prop Pack، Building Realism Kit، VFX Library و detail pass تا زمان اجرای Unity Editor و مشاهده خروجی‌ها نباید به شمار assetهای baked یا runtime اضافه شوند.

---

## 15. قالب استاندارد prompt card برای هر دارایی جدید یا reused

برای هر دارایی، قبل از فراخوانی ابزار تولید یا شروع Blender/Unity این card را کامل کن. مقدارهایی که هنوز معلوم نیستند باید با UNKNOWN — INSPECT SOURCE ثبت شوند؛ مقدار ساختگی ننویس.

**A. هویت و منشأ**
- Asset ID:
- Logical alias (مستقل از نام لوکیشن):
- Canonical path:
- Source filename:
- Creator / provider:
- Source URL:
- License + version:
- Attribution:
- SHA-256:
- Existing Unity GUID / .meta: حفظ شود.
- Current status:
- Existing runtime references:

**B. کارکرد**
- Primary function:
- Secondary use cases:
- Interaction required?:
- Static / animated / destructible:
- Story-locked details:
- Neutral details that may vary:
- Scene/biome context:
- Placement constraints:
- Player/enemy readability distance:

**C. هندسه و مقیاس**
- Units:
- Target dimensions (W×H×D):
- Pivot/origin:
- Up/forward axis:
- Mesh count:
- Triangle budget:
- UV channels:
- Normals/tangents:
- Separate parts:
- Collision type:
- Traversable openings:
- LOD0/LOD1/LOD2/LOD3 targets:
- Shadow/culling behavior:

**D. سطح و نور**
- Material families:
- Base Color:
- Normal:
- Metallic/Roughness:
- AO:
- Height/opacity/emission if justified:
- Texture resolution:
- Texel density:
- Surface wear causes:
- Wetness/salt/dirt distribution:
- Day/night lighting response:
- No baked highlight or fake bloom:

**E. انیمیشن و رفتار**
- Rig type:
- Bone count:
- Skin influences:
- Clips:
- Root motion:
- Socket/attachment points:
- Mechanical axis:
- Loop range / one-shot duration:
- Physics constraints:
- Failure cases and edge tests:

**F. اتصال و تحویل**
- Unity importer/package:
- Native prefab path:
- Resource path (only if actual runtime lookup requires it):
- Data/manifest owner:
- New or existing ID:
- Required code/runtime adapter:
- Required EditMode/PlayMode tests:
- Android memory/CPU/GPU budget:
- Visual acceptance evidence:
- License acceptance evidence:
- Explicitly unverified items:

---

## 16. پرامپت‌های آماده برای دسته‌های پرتکرار

### 16.1 تبدیل prop محلی به prop عمومی

نام مکان را فقط در metadata منبع نگه دار. از asset موجود، نقش فیزیکی عمومی را استخراج کن: مثلاً Caspian Fuel Drum را به «بشکه سوخت فلزی» alias کن. ابعاد، شکل، attachment، متریال و wear را از خود asset واقعی بگیر؛ چیزهای جدید را حدس نزن. طراحی بصری را برای صحنه مقصد adapt کن، ولی GUID، file path، root hierarchy، collision و شناسه‌های مصرف‌کننده را تغییر نده. اگر نشانه faction، شماره سریال داستانی یا رنگ نشانه‌گذاری ویژه وجود دارد، آن را به variant جداگانه تبدیل کن؛ نسخه عمومی و نسخه روایی را در یک فایل مخلوط نکن.

### 16.2 انتقال asset ساحلی به منطقه شهری/صنعتی

ساختار عملکردی دارایی را حفظ کن، اما الگوی فرسودگی را با آب‌وهوا و تماس محیط مقصد بازنویسی کن. لکه نمک فقط وقتی باقی بماند که منبع نمک/آب در محیط جدید وجود دارد. در فضای شهری خشک، dust deposition، soot، روغن، زنگ‌زدگی صنعتی، ضربه و تعمیرات شهری جایگزین شود. در محیط سرد/بارانی، runoff، تجمع آب، یخ‌زدگی و تیره‌شدن پارچه را در سطوح درست اعمال کن. هیچ texture یکسانی را روی همه مواد bake نکن.

### 16.3 تبدیل asset جنگلی به ساحلی

گونه گیاهی یا تنه درخت را بدون تحقیق اقلیمی جابه‌جا نکن. تفاوت رطوبت، شوری، باد، نوع خاک و نور را در form/roughness/leaf density اعمال کن. یک asset foliage که صرفاً در یک منطقه قابل رشد است نباید در بیوم دیگر با تغییر tint ظاهری قابل‌قبول فرض شود.

### 16.4 تولید یک character variant با حفظ اسکلت

از یک Humanoid base مشترک استفاده کن؛ لباس و تجهیزات را در mesh/material modules جدا بساز. تغییرات silhouette باید از role بیاید: Scout سبک‌تر، Heavy Guard پرحجم‌تر، Radio Tech دارای radio/antenna، Field Medic دارای medical pouch. تغییرات را با weight painting، deformation و animation retarget تست کن. صورت‌ها نباید clone یکدیگر باشند. منافذ پوست، vellus hair، قرمزی، blemish و asymmetry حفظ شود؛ Skin Enhancer فقط final subtle pass.

### 16.5 تولید ساختمان modular

ابتدا footprint و عملکرد را مشخص کن؛ سپس grid و ماژول را انتخاب کن. فضای داخلی قابل‌عبور، دیوارهای bearing، سقف، پله، پنجره، در و drainage را جداگانه حل کن. چراغ و کابل را فقط جایی بگذار که مسیر برق قابل توضیح است. درها باید pivot و مسیر بازشدن داشته باشند؛ پنجره‌ها باید thickness/frame/glass داشته باشند؛ collider باید با فضای خالی واقعی سازگار باشد. در پایان LOD و static batching و occlusion و NavMesh test شود.

### 16.6 ساخت SFX یا ambience جدید

برای هر event یک waveform plan بنویس: transient، body، tail، fade، total duration؛ سپس spectrum plan: frequency bands، tonal center، noise type، low-end management و EQ notchهای مزاحم گفتار. loop یا one-shot را در ابتدای درخواست تعیین کن. برای loop، ابتدا و انتهای waveform باید phase/energy-continuous باشند؛ برای one-shot، fade-out و final silence تعریف کن. channel، sample rate، bit depth، loudness و peak را بنویس. در مرحله runtime، bus و 2D/3D و min/max distance و occlusion را با event owner تنظیم کن.

---

## 17. گیت‌های پذیرش مشترک (Definition of Done)

هیچ دارایی فقط با «فایل تولید شد» یا «در Unity پوشه دارد» قبول نمی‌شود. برای ورود به مرحله بالاتر باید شواهد این گیت‌ها ثبت شود:

| Gate | حداقل شاهد قابل قبول |
|---|---|
| G0 — Identity & provenance | منبع، سازنده، مجوز، attribution، hash، حقوق انتشار |
| G1 — Geometry/source integrity | فایل باز می‌شود، meshها معتبر، scale/axis/pivot و topology بررسی شده |
| G2 — Materials | mapهای واقعی و صحیح، UV، normal/tangent، texel density و shader review |
| G3 — Runtime integration | importer و native prefab، hierarchy و resource resolution، no missing refs |
| G4 — Gameplay/visual | collision، LOD، animation، interaction، NavMesh، camera readability و scene fit |
| G5 — Performance/release | Unity build/test، Android device profiling، memory/frame-time، license و visual sign-off |

### معیار ریاضی برای کنترل هزینه و کیفیت

- نسبت مثلث LOD را به‌صورت r = T_LOD / T_LOD0 محاسبه کن. کاهش تقریبی تعداد مثلث برابر 1-r است؛ این عدد به‌تنهایی کیفیت silhouette را ثابت نمی‌کند.
- نسبت حافظه texture را با جمع width × height × bytesPerPixel × mipFactor تخمین بزن؛ فشرده‌سازی واقعی platform و streaming باید جدا اندازه‌گیری شود.
- بودجه draw call را با شمار material/submesh و batching واقعی تخمین بزن؛ تعداد mesh definition معادل draw call فریم نیست.
- برای حرکت و physics، bounds، collider و center of mass را با مقیاس جهان و انیمیشن بررسی کن.
- برای افکت ذره‌ای، N_expected ≈ emissionRate × lifetime را با maxParticles مقایسه کن تا emitter در steady-state سقف را بی‌دلیل پر نکند.
- برای audio، peak و loudness را جدا ثبت کن؛ صرف پایین بودن sample peak به معنی mix مناسب نیست. loop seam باید با مقایسه RMS و اختلاف waveform در مرز ابتدا/انتها بررسی شود.
- برای foliage/detail scattering، density را به‌صورت ρ = N/A در هر biome بسنج؛ توزیع فعلی Red Bay را به نقشه دیگر منتقل نکن.

---

## 18. فهرست اسناد و مالکان حقیقت (Source of Truth)

این کتابخانه جایگزین manifestهای اجرایی نیست. برای جزئیات فنی هر خانواده، منبع اصلی را بخوان:

- AGENTS.md — قواعد تغییرات و حفاظت repository.
- README.md — پروژه canonical و وضعیت playable/preview.
- Documentation/Production/ART_DIRECTION_ASSET_BIBLE.md — art direction و visual quality bar.
- Documentation/ART_ASSET_INTEGRATION.md — campaign key art و حقوق/محدودیت.
- Documentation/ART_ASSETS_AND_MAPS.md — CC0 environment kit و map blockout.
- Documentation/MAP_ASSETS.md — 17 قطعه ModKit و outpost.
- Documentation/ENEMY_MODEL_AUDIT.md — شمار واقعی enemy modelها و مجوز.
- Documentation/ENEMY_ASSET_LIBRARY.md — intake و pipeline دشمنان.
- Documentation/Production/ASSET_INTEGRATION_LEDGER_2026-12-25.md — وضعیت intake و کاندیدها.
- Documentation/Production/ASSET_PROVENANCE_MANIFEST.json — provenance دارایی‌های خارجی/تولیدی.
- Documentation/Production/ASSET_QUALITY_GATE_AUDIT_2026-12-26.md — کیفیت و cleanup.
- Documentation/Production/RED_BAY_UI_ART_ASSET_MANIFEST.md — background plate و inventory atlas.
- Documentation/Production/RED_BAY_PROP_PACK_MANIFEST_2026-12-23.json — 12 prefab prop و وضعیت bake.
- Documentation/Production/RED_BAY_PROP_PACK_2026-12-23_FA.md — توضیح ساخت 12 prop.
- Documentation/Production/RED_BAY_MODULAR_PROP_KIT_V16_FA.md — بسته خارجی 20-root، هنوز داخل repository binary نیست.
- Documentation/Production/RED_BAY_REALISM_UPGRADE_2026-12-23_FA.md — ساختمان، مواد و ابزارهای Realism.
- Documentation/Production/RED_BAY_CHAPTER01_HERO_ASSETS_2026-12-24.json — سه source model اصلی و محدودیت bake.
- Assets/Art/RedBay/SourceModels/README.md — import contract سه OBJ/MTL.
- Documentation/Production/CHAPTER01_AUDIO_PRODUCTION_IMPORT_FA.md — audio event، installer و music cue timing.
- Documentation/Production/RED_BAY_GENERATED_SFX_PACK_V1_FA.md — شش SFX اختصاصی.
- Documentation/Production/USER_SUPPLIED_ASSET_IMPORT_STATUS_FA.md — وضعیت Ajax medium و audio authoring source.
- Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json — شناسه و routing صوتی runtime.
- Assets/Resources/Comms.json — speaker، subtitle، mission و radio flag.
- Assets/Resources/CharacterArchetypes/ProductionManifestV1.json — roster و پروفایل شخصیت.
- Assets/Resources/Landing.json — placements و کلیدهای فعلی فصل اول.

---

## 19. دستور نهایی برای مدل/عامل هوش مصنوعی که این مخزن را تغییر می‌دهد

پیش از ساخت هر asset، ابتدا asset manifest، فایل منبع، کد مصرف‌کننده، tests، path references، Unity GUID و provenance را بررسی کن. از عنوان لوکیشن در نام فایل، محدودیت مصرف نتیجه نگیر؛ logical alias مستقل بساز، اما source identity را دست نزن. هر بار که دارایی در صحنه جدید استفاده می‌شود، یک integration record اضافه کن که روشن کند آیا فقط source reference است، native prefab شده، به scene نصب شده یا در runtime و Android تأیید شده است.

پرامپت را به شکلی بنویس که ابزار دقیقاً بداند: این دارایی برای چه بازی و چه جهانی ساخته می‌شود؛ چه مشکلی را حل می‌کند؛ کدام جزئیات باید ثابت بمانند؛ کدام جزئیات قابل تغییرند؛ چه چیزهایی نباید تولید شوند؛ از چه زاویه‌ای و در چه مقیاسی دیده می‌شود؛ چه ساختار، متریال، نور، بافت، حرکت، صدا، LOD و collider لازم دارد؛ خروجی در کدام مسیر و با کدام مالک runtime استفاده می‌شود؛ چگونه باید validate شود؛ و چه مواردی هنوز تأیید نشده‌اند.

هیچ چیز را با حدس «تکمیل‌شده» اعلام نکن. فایل concept را مدل ننام؛ GLB خام را prefab ننام؛ prefab را runtime feature ننام؛ اجرای static test را به‌جای Unity/Android QA جا نزن. نتیجه باید هم قابل استفاده مجدد باشد و هم provenance، هویت داستانی و قرارداد فنی DEAD-EARTH را حفظ کند.

---

**پایان سند — این فایل یک کتابخانه prompt و reuse است؛ جایگزین asset manifest، importer، test، مجوز یا تأیید هنری/فنی Unity نیست.**
