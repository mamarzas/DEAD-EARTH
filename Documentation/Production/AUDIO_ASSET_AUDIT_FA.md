# ممیزی دارایی‌های صوتی DEAD-EARTH

**تاریخ ممیزی:** 2026-12-22  
**ریشه بررسی‌شده:** Unity project در ریشه repository  
**محدوده:** فایل‌های OGG، متادیتای Unity، Comms.json، نگاشت رخدادها در C#، fallbackهای AudioDirector و کاتالوگ تاریخی دارایی‌ها.

## جمع‌بندی اجرایی

کتابخانه فعلی برای یک vertical slice قابل استفاده است، اما هنوز کتابخانه صوتی نهایی و production-approved نیست. بخش مهمی از صداها procedural یا TTS هستند و بسته تکمیلی AudioForge که کد runtime انتظارش را دارد در ریشه پروژه import نشده است.

### موجودی واقعی Unity پس از بازیابی Foley

| دسته | تعداد | مشخصات ثبت‌شده |
|---|---:|---|
| Ambience | 5 | حدود 16 ثانیه، 24 kHz؛ چهار فایل stereo و Static تک‌کاناله |
| Music | 14 | حدود 14 تا 30 ثانیه، 24 kHz stereo |
| SFX پایه | 25 | حدود 0.12 تا 3.48 ثانیه، 24 kHz mono |
| Foley / surface variants | 20 | پنج سطح × چهار برداشت، حدود 0.51 ثانیه، 24 kHz mono |
| Equipment / casing accents | 8 | چهار Harness rattle و چهار Brass casing bounce |
| Spoken VO | 41 | 24 kHz mono، تولیدشده با Kokoro-82M v1.0 |
| **مجموع** | **113** | فایل‌های OGG در Resources صوتی |

فایل‌های 28تایی Foley/Equipment از نسخه mirror موجود در مخزن بازیابی و به مسیر canonical یعنی `Assets/Resources/Audio/SFX` اضافه شدند؛ فایل‌های `.meta` اصلی نیز همراهشان منتقل شدند. محتوای باینری تغییر نکرده است.

## بررسی دیالوگ و تطابق محتوا

- `Comms.json` شامل 44 شناسه است.
- 41 شناسه فایل OGG واقعی دارند و تمام 41 فایل با شناسه‌های گفتاری تطابق دارند.
- مدت ثبت‌شده در `Comms.json` برای هر 41 فایل با مدت ثبت‌شده در inventory صوتی تطابق دارد.
- سه مورد زیر عمداً caption-only هستند و نبود OGG برایشان نقص محسوب نمی‌شود:
  - `dlg.ajax.memory.01`
  - `dlg.cypher.doubt.01`
  - `dlg.shadow.warning.01`
- 27 beat داستانی CampaignContent همگی در Comms تعریف شده‌اند.
- گفتار موجود انگلیسی و synthetic است؛ فارسی فعلاً زیرنویس است، نه دوبله. پروفایل‌های Kokoro برای شخصیت‌ها ترکیب/سرعت متفاوت دارند، اما این جایگزین اجرای بازیگر، کارگردانی دیالوگ و بازبینی انسانی نیست.

### اصلاح مسیر صدای دیالوگ

پیش از این تمام خطوط `FieldAudio.Say` با `radio=true` پخش می‌شدند؛ در نتیجه حتی گفت‌وگوی رو‌در‌رو با Eldraski یا Crow نیز فیلتر رادیویی می‌گرفت. به `Comms.json` فیلد `radio` اضافه شد و پخش اکنون بر اساس نوع واقعی خط انجام می‌شود:
- ارتباطات تیمی/رادیویی: band-pass رادیویی.
- گفت‌وگوی محلی و صحنه‌های رو‌در‌رو: صدای تمیز و centered.
- سه خط caption-only: بدون هشدار اشتباهِ فایل گمشده.

## تطابق رخدادها با صدا

| رخداد | دارایی/رفتار | نتیجه بررسی |
|---|---|---|
| موسیقی منو | `Menu.ogg` | نام مستعار `main` به فایل ناموجود اشاره می‌کرد؛ مسیر اصلاح شد تا نام واقعی resource استفاده شود. |
| موسیقی Canopy | `Canopy.ogg` | همان مشکل alias؛ اکنون نام اصلی حفظ می‌شود. |
| ساحل/هلیکوپتر/جنگل | Coast, Rotor, Jungle ambience | فایل‌های legacy موجودند و در نبود manifest از آن‌ها crossfade می‌شود. |
| شلیک بازیکن | Rifle / Pistol | مسیر 3D legacy از موقعیت سلاح استفاده می‌کند. |
| شلیک دشمن | `w_enemy_shot` در manifest | چون manifest و AudioSource اختصاصی prefabها موجود نبود، شلیک دشمن می‌توانست کاملاً بی‌صدا باشد. fallback سه‌بعدی به `Rifle.ogg` اضافه شد. |
| قدم‌ها | Dune, Brush, Shale, Plank, Wash | 20 برداشت سطحی بازیابی شد و fallback بر اساس سطح با انتخاب تصادفی از چهار برداشت سیم‌کشی شد. |
| پرش/فرود/بارگذاری/تعامل/اسکن/دود/تصادف | Jump, Land, Reload, Equip, Scanner, Smoke, Crash و سایر SFX | دارایی‌های پایه وجود دارند و مسیر legacy آن‌ها حفظ شده است. |
| Echo/Radio interference | Static ambience و Interference SFX | فایل‌ها موجودند؛ پخش از مسیر ambience و SFX جدا انجام می‌شود. |

برای سطح فلزی/صنعتی بانک اختصاصی قدم وجود ندارد؛ فعلاً از Shale به‌عنوان fallback سطح سخت استفاده می‌شود. صدای Brass مربوط به برخورد پوکه است و عمداً به‌عنوان قدم فلزی استفاده نشده است. Harness و Brass در پروژه حاضرند، اما هنوز به تمام رخدادهای تجهیزات/پوکه متصل نشده‌اند.

## موارد ناقص یا مسدودکننده کیفیت

### 1. بسته AudioForge وارد پروژه نشده است

سند integration به بسته companion اشاره می‌کند که قرار بوده شامل 293 OGG طراحی‌شده و manifest با 456 slot باشد. خود ZIP، پوشه `Assets/Resources/Audio/DEAD-EARTH_AUDIO` و فایل manifest در شاخه canonical وجود ندارند. بنابراین IDهای AudioForge قابل resolve نیستند و runtime به fallbackهای legacy وابسته است.

### 2. لایه تنفس و ضربان قلب هنوز بی‌صداست

`NeuroBodyAudio` به 16 فایل زیرساختی در دسته‌های PLAYER/BREATHING و PLAYER/HEARTBEAT ارجاع می‌دهد. این فایل‌ها در پروژه نیستند؛ در نتیجه breathing، exertion، gasp، water-exit و heartbeat فعلاً صدای واقعی تولید نمی‌کنند. هشدار runtime اضافه شد تا این فقدان دیگر بی‌صدا پنهان نماند. عمداً صدای نامرتبط مثل Hurt یا Radio جایگزین تنفس نشده است.

### 3. صدای کلامی دشمن‌ها هنوز تولید نشده است

کاتالوگ integration تعداد زیادی slot برای enemy profile callout دارد، اما VO بازیگر برای آن‌ها عمداً تحویل نشده است. دشمن‌ها می‌توانند با SFX شلیک کنند، اما فریادهای تاکتیکی/گزارش موقعیت آن‌ها هنوز صدای گفتاری ندارند و فعلاً فقط caption ممکن است نمایش داده شود.

### 4. آکوستیک سطح‌ها هنوز author نشده است

سیستم raycast occlusion و `AudioAcousticSurface` وجود دارد و تست‌های سطح بتنی/شیشه‌ای/مسیر باز نوشته شده‌اند؛ اما در صحنه‌ها و prefabهای canonical نمونه‌ای از `AudioAcousticSurface` پیدا نشد. بنابراین انتقال صدا فعلاً عمدتاً از heuristic نام collider، tag و Physic Material استفاده می‌کند، نه پروفایل آکوستیک دستی برای دیوار، در، پنجره و پوشش گیاهی.

## کیفیت فنی و مرز تأیید

- Music و ambience فعلی 24 kHz هستند؛ ambienceها loopهای 16 ثانیه‌ای‌اند و موسیقی‌ها تقریباً 14 تا 30 ثانیه طول دارند.
- SFX و Foley عمدتاً 24 kHz mono هستند. Foleyهای سطحی برداشت ضبط‌شده نیستند؛ از اسکریپت procedural `footsteps.py` ساخته شده‌اند.
- دیالوگ‌ها synthetic و 24 kHz mono هستند. بعضی پروفایل‌ها برای حس رادیویی فیلتر و bit-crush شده‌اند. این انتخاب برای خطوط radio قابل دفاع است، اما نباید روی گفت‌وگوی محلی اعمال شود.
- متادیتای Unity برای SFX/Voice عمدتاً mono و preload، و برای Music/Ambience عمدتاً streaming و stereo تنظیم شده است.
- یک نمونه VO با متن مرجع تطبیق ماشینی شد؛ اما شنود انسانی و A/B کامل 41 فایل در این محیط انجام نشده است.
- Unity Editor import/compile، تست شنیداری PlayMode، اندازه‌گیری loudness/true-peak روی خروجی نهایی و QA روی دستگاه Android اجرا نشده‌اند. CI فقط ممیزی ایستا را اجرا می‌کند.

## تغییرات کد و کنترل کیفیت ثبت‌شده

- بازیابی 28 فایل OGG و 28 فایل meta برای Foley/Equipment.
- انتخاب چهار برداشت سطحی برای قدم‌ها و fallback امن به سه صدای قدیمی در صورت نبود فایل جدید.
- اصلاح نام resource موسیقی منو و Canopy.
- fallback صدای شلیک دشمن به Rifle سه‌بعدی در نبود AudioForge manifest.
- جداسازی صدای radio از گفت‌وگوی محلی با metadata در Comms.
- هشدار برای VO واقعاً گمشده و برای 16 فایل physiological audio غایب.
- افزودن تست‌های PlayMode برای نگاشت سطح قدم‌ها و نوع پخش دیالوگ.
- گسترش `scripts/validate_repo.py` برای بررسی OGGها، شناسه‌های VO، فایل‌های caption-only، Foley و مسیرهای fallback.

**حکم نهایی:** رخدادهای اصلی Chapter 01 اکنون fallbackهای منطقی‌تری دارند و چند مسیر بی‌صدا/اشتباه اصلاح شده‌اند؛ اما صدا هنوز production-ready نیست. برای تأیید نهایی باید AudioForge companion library، breathing/heartbeat و enemy actor VO وارد شوند و سپس تمام صحنه‌ها روی Unity Editor و دستگاه واقعی شنود و mix شوند.
