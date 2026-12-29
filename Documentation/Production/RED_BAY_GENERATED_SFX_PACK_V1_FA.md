# بسته افکت‌های صوتی Red Bay — نسخه ۱

**تاریخ تولید:** 2026-12-25  
**هدف:** DEAD-EARTH / Chapter 01 — Red Bay  
**Unity:** 6000.7.1f1 / URP 17.7 / Android  
**فرمت تحویل:** WAV PCM S16LE، استریو، 48 kHz، حدود 4.0002 ثانیه، One-shot

## چرا این بسته ساخته شد؟

در `Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json` شش رویداد با مسیرهای `SFX/Generated/` از قبل تعریف شده بودند، ولی پوشه و فایل‌های باینری آن‌ها وجود نداشتند. این بسته همان مسیرها را تأمین می‌کند و هیچ Event ID یا runtime mapping را تغییر نمی‌دهد.

## شش صدای ساخته‌شده

| شناسه Manifest | فایل | Bus | نوع |
|---|---|---|---|
| `et_echo_trace_pulse` | `DE_EchoTrace_Pulse.wav` | ECHO_TRACE | پالس دستگاه ضبط شواهد |
| `et_three_impulse` | `DE_ThreeImpulse_Signal.wav` | ECHO_TRACE | سیگنال سه‌ضربه‌ای |
| `et_radio_carrier_lost` | `DE_Radio_CarrierLost.wav` | ECHO_TRACE | قطع حامل رادیوی VHF |
| `int_evidence_seal` | `DE_Evidence_Seal.wav` | INTERACTION | بستن پاکت شواهد |
| `m_quarantine_gate` | `DE_Quarantine_Gate.wav` | MACHINERY | حرکت دروازه قرنطینه |
| `m_relay_power_on` | `DE_Relay_PowerOn.wav` | MACHINERY | روشن‌شدن رله ساحلی |

تمامی فایل‌ها non-looping و مطابق bus / فاصله‌های تعریف‌شده در Manifest هستند.

### پیش‌شنوی فایل‌های Master

- [Echo Trace Pulse](https://media.makemancer.com/makemancer/assets/8260263a-d9ac-4d97-a998-9ec2e12b0d5b.mp3)
- [Three Impulse Signal](https://media.makemancer.com/makemancer/assets/bb7fa0e1-c6ba-4f66-8699-e9d4022ec6e5.mp3)
- [Radio Carrier Lost](https://media.makemancer.com/makemancer/assets/e3978e54-ea08-4151-a86b-34131435792e.mp3)
- [Evidence Pouch Seal](https://media.makemancer.com/makemancer/assets/eff2da6f-16be-471a-bc76-f4e7e5c45a1b.mp3)
- [Quarantine Gate](https://media.makemancer.com/makemancer/assets/4f83dbe9-77c7-4acf-8dad-2b583a64df99.mp3)
- [Relay Power On](https://media.makemancer.com/makemancer/assets/535e3a73-0191-437b-a663-fe413fed5bac.mp3)

این MP3ها صرفاً preview هستند؛ منبع runtime همان WAVهای PCM16 داخل ZIP است.

## طراحی زمانی و فرکانسی

**Echo Trace Pulse:** صدای کلیک مکانیکی کوتاه، حامل باریک‌باند با مرکز طراحی 1.1 kHz، هارمونیک حدود 2.2 kHz و tail نویز رادیویی کوتاه.

**Three Impulse Signal:** سه ضربه مجزا با مراکز فرکانسی هدف 880 Hz، 1.05 kHz و 1.32 kHz. هر ضربه transient مکانیکی دارد و پس از آن tail نویز کوتاه شنیده می‌شود. این اعداد مشخصات طراحی prompt هستند، نه تضمین فرکانس دقیق یک oscillator کالیبره؛ برای تأیید pitch دقیق، spectrum فایل باید جداگانه اندازه‌گیری شود.

**Radio Carrier Lost:** صدای حامل باریک VHF در بستر hiss، دو dropout/crackle و بسته‌شدن squelch در انتها.

**Evidence Seal:** فولی نزدیک از تماس دستکش با پاکت، کشیده‌شدن نوار tamper-evident، جداشدن چسب، snap قفل پلاستیکی و فشار نهایی پارچه.

**Quarantine Gate:** کلیک رله، بستر موتور کم‌فرکانس، سایش زنجیر و غلتک، برخورد در انتهای مسیر و لرزش قفل.

**Relay Power On:** کلیک کلید، دو صدای رله الکترومکانیکی، hum ترانسفورمر، chirp کوتاه نشانگر و tick انتهایی.

برای هر شش کلیپ، fade انتهایی 200 میلی‌ثانیه اعمال شده تا فایل به سکوت ختم شود. این افکت‌ها مستقل‌اند؛ موسیقی و ambience loop نیستند.

## کنترل فنی و Mastering

تمام شش master با FFprobe و EBU R128 کنترل شده‌اند:

- PCM S16LE، 48,000 Hz، 2 کانال
- مدت: 4.000229 s
- صدای پایان: fade بیست‌صدم ثانیه
- سقف True Peak هدف حدود -2 dBFS
- بدون sample clipping در نسخه‌های master

| فایل | Integrated LUFS | True Peak |
|---|---:|---:|
| DE_EchoTrace_Pulse | -21.7 | -2.0 dBFS |
| DE_ThreeImpulse_Signal | -18.1 | -4.7 dBFS |
| DE_Radio_CarrierLost | -17.9 | -7.1 dBFS |
| DE_Evidence_Seal | -21.7 | -2.0 dBFS |
| DE_Quarantine_Gate | -16.5 | -2.2 dBFS |
| DE_Relay_PowerOn | -21.2 | -2.0 dBFS |

این اعداد اندازه‌گیری مستقل هر فایل‌اند؛ gain، ducking و اولویت میکس باید داخل ترکیب کامل بازی و روی دستگاه هدف بررسی شوند.

## مسیر نصب

Installer بعد از دریافت ZIP و اجرای منوی Unity، فایل‌های WAV را در مسیر زیر می‌گذارد:

`Assets/Resources/Audio/SFX/Generated/`

منوی Editor:

`DEAD-EARTH → Audio → Install Red Bay Generated SFX Pack v1`

پس از نصب، منوی زیر را اجرا کنید:

`DEAD-EARTH → Audio → Validate Red Bay Generated SFX Pack v1`

Installer شش SHA-256 را بررسی می‌کند، فقط شش فایل whitelist شده را استخراج می‌کند، مسیرها و Busها را با Manifest فعلی تطبیق می‌دهد و AudioImporter را روی 48 kHz Preserve، Stereo، Vorbis و Compressed In Memory تنظیم می‌کند.

## حفاظت از فایل‌های موجود

در `DeadEarthAssetBatchBuilder` شش WAV قدیمی procedural fallback با فرمت mono و مدت‌های کوتاه ساخته می‌شوند. Installer فقط وقتی این signatureهای دقیق را تشخیص دهد، یک پنجره تأیید جایگزینی نشان می‌دهد. فایل‌های ناشناخته، دستی یا artist-adjusted overwrite نمی‌شوند؛ در صورت collision نامشخص نصب متوقف می‌شود و فایل قبلی باقی می‌ماند. اگر OGG با همان Resource key وجود داشته باشد نیز نصب متوقف می‌شود تا Unity بین دو asset هم‌نام ابهام نداشته باشد.

هیچ صحنه، Objective، Mission، Save ID، Actor ID یا مدل Ajax تغییر نمی‌کند. این بسته تا زمان اجرای منوها در Unity و بررسی خروجی‌ها، آمادهٔ نصب است اما نصب‌شده یا runtime-tested محسوب نمی‌شود.

**لینک دائمی بسته:** https://media.makemancer.com/makemancer/assets/e3dc0ef0-a745-4af8-8f73-2639a9c9648c.zip


## وضعیت اجرای واقعی در Repository — ۲۹ دسامبر ۲۰۲۶

شش فایل runtime این بسته اکنون در مسیر Assets/Resources/Audio/SFX/Generated/ در شاخه feature/physiological-audio-pack-v1-materialization قرار دارند. فایل‌ها از همان ZIP اعلام‌شده در این سند دریافت شدند؛ هیچ WAV آزمایشی یا placeholder به‌جای Master وارد نشده است.

- اندازهٔ ZIP منبع: 6,716,756 بایت.
- هر ۶ فایل runtime با SHA-256 قرارداد و installer تطابق دارند.
- مشخصات هر فایل: stereo / PCM16 / 48,000 Hz / 192,011 frames / 4.000229 s.
- آخرین فریم هر شش WAV سکوت دیجیتال است؛ پایان فید 200ms در metadata تولید حفظ شده است.
- SHA-256 مربوط به DE_Quarantine_Gate.wav پس از مقایسهٔ بایت‌به‌بایت با Master آرشیو، در JSON و Unity installer اصلاح شد؛ مقدار قبلی ناقص بود.
- ZIP علاوه بر شش فایل runtime، شش فایل Source_Raw/ نیز دارد. این‌ها به‌عنوان منبع/ردیابی نگهداری و checksum-inventory شده‌اند، اما به Resources کپی نشده‌اند.
- شش WAV runtime در یک commit محدود به همین whitelist ثبت شده‌اند؛ هیچ فایل دیگری از پروژه با این مرحله stage نشده است.

Workflow موفق: [Physiological Audio Pack v1 — run 52436135072](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52436135072)

اعتبارسنجی یکپارچه شامل تست‌های materializer و محافظت در برابر SHA دستکاری‌شده، WAV با کانال نادرست، OGG هم‌نام، WAV ناشناختهٔ قبلی، ZIP path-traversal، ورودی تکراری و نصب تکراری بود. پس از materialization، validate_audio_loot_design.py تعداد 137 شناسهٔ صوتی را گزارش کرد که 135 فایل آن حاضرند و فقط دو payload دیگرِ Editor-generated باقی مانده‌اند.

### مرز تأیید Unity

این مرحله فقط payloadهای منبع و مسیرهای Resources را اثبات می‌کند. Unity Editor هنوز اجرا نشده است؛ در نتیجه .meta و AudioImporterهای واقعی، AssetDatabase import، منوی Install/Validate Red Bay Generated SFX Pack v1، شنیدن داخل Mix/Scene و Android device QA هنوز باید در Unity 6000.7.1f1 اجرا شوند. تا آن زمان این شش WAV در Git موجود و checksum-verified هستند، اما Play Mode/listening pass اعلام نمی‌شوند.
