# Ajax — ممیزی رفتار عصبی‌ـ‌عضلانی و لایهٔ بدن

## نتیجهٔ ممیزی کد

**نتیجهٔ دقیق:** Ajax در مسیر اجرایی بازی یک لایهٔ procedural body animation دارد و پس از تغییر اخیر، تنش و اعتمادبه‌نفس بدنی او با میزان جراحت و فشار حرکت تغییر می‌کند. این سیستم «شبیه‌سازی واقعی عصب و عضله» نیست؛ یک لایهٔ انیمیشن رفتاری روی اسکلت است. نباید در معرفی فنی بازی آن را شبیه‌سازی فیزیولوژیک یا muscle simulation بنامیم.

## زنجیرهٔ واقعی اجرا

1. Assets/Prefabs/Player/Ajax.prefab یک prefab bootstrap است که FieldActor و شناسهٔ مدل Ajax را نگه می‌دارد؛ مش و اسکلت به‌صورت فرزند ثابت در همین YAML قرار نگرفته‌اند.
2. FieldActor.Rig() مدل را از FieldModels با نام Ajax یا AjaxMobile بارگذاری می‌کند.
3. همین متد در صورت نبودن ActorEmbodiment آن را به Actor اضافه و به ریگ بصری bind می‌کند.
4. مسیر FieldActor.Player() پس از ساخت CharacterController و ThirdPersonExplorer دوباره Bind را با منابع حرکت واقعی انجام می‌دهد و دوربین را به‌عنوان هدف نگاه تنظیم می‌کند.
5. ActorEmbodiment.LateUpdate() سرعت، شتاب، وضعیت زمین، حرکت عمودی و وضعیت اکشن را نمونه‌برداری می‌کند و offsetهای additive را روی استخوان‌های شناسایی‌شده اعمال می‌کند.

## رفتارهایی که واقعاً در کد وجود دارند

- gait و هماهنگی مخالف دست و پا برای راه‌رفتن و دویدن؛
- خم‌شدن تنه بر اساس شتاب و تغییر جهت؛
- حرکت ثانویهٔ سر و گردن و دنبال‌کردن هدف نگاه؛
- تنفس آرام سینه در حالت ایستادن؛
- جمع‌شدن انگشتان و تقابل شست هنگام تعامل/گرفتن؛
- تغییر وضعیت بدن در crouch، نشستن، حمل، تعامل، گوش‌دادن، جست‌وجو و بررسی؛
- واکنش کوتاه به ضربه، محل تقریبی برخورد و فرود؛
- blend تدریجی بین وضعیت‌ها برای جلوگیری از پرش ناگهانی pose.

## تغییر اختصاصی Ajax در این شاخه

- هنگام Bind بازیکن، baseline اولیهٔ شخصیت با tension پایین و confidence نسبتاً بالا تنظیم می‌شود.
- در هر فریم، فقط برای بازیکنی که modelName برابر Ajax است، injury از نسبت سلامت فعلی به سلامت حداکثر و exertion از سرعت حرکت محاسبه می‌شود.
- آسیب بیشتر، قامت را کمی منقبض‌تر و اعتمادبه‌نفس بدنی را کمتر می‌کند؛ فشار دویدن نیز مقدار کمی تنش اضافه می‌کند.
- این مقدارها از طریق SetNarrativeTone() به همان لایهٔ procedural داده می‌شوند و با سرعت blend محدود تغییر می‌کنند.
- این تغییر شکل مش، بافت، تناسب اندام یا هویت ظاهری Ajax را دست‌کاری نمی‌کند.

## آنچه هنوز وجود ندارد و نباید ادعا شود

- مدل فیزیکی تارهای عضلانی، انقباض/شل‌شدن واقعی عضله یا muscle bulging؛
- سیستم عصبی زیستی، motor-unit recruitment، latency عصبی یا شبیه‌سازی خستگی عضله در سطح فیزیولوژیک؛
- facial action units، کنترل مستقل پلک/ابرو/لب و میکرو‌اکسپریشن چهره؛
- تنفس وابسته به ظرفیت ریه، ضربان قلب، اکسیژن خون یا مدل پزشکی جراحت؛
- انیمیشن‌های اختصاصی و دست‌نویس برای تمام حالات Ajax، مانند واکنش‌های متفاوت به جراحت دست، دنده، پا و سر؛
- تأیید بصری روی مدل rigged نهایی و تأیید deformation در Unity.

## موارد QA الزامی پیش از اعلام «کامل»

1. تأیید اینکه Ajax و AjaxMobile هر دو اسکلت و استخوان‌های مورد انتظار را در hierarchy دارند.
2. بررسی Rig Completeness در runtime و ثبت استخوان‌های پیدا نشده؛ نبودن bone باید به fallback امن منجر شود.
3. بررسی عدم تداخل offsetهای procedural با کلیپ‌های legacy Animation.
4. ضبط مقایسه‌ای از حالت idle، walk، run، crouch، aim، reload، pickup، hit به ناحیه‌های مختلف، landing و death.
5. بررسی حرکت دست روی قبضهٔ سلاح و عدم لغزش انگشتان در تمام سلاح‌های پشتیبانی‌شده.
6. مقایسهٔ مدل کیفیت بالا و AjaxMobile برای جلوگیری از اختلاف pose و استخوان‌بندی.
7. تست روی دستگاه Android واقعی و اندازه‌گیری هزینهٔ CPU؛ به‌خصوص چون LateUpdate روی هر Actor اجرا می‌شود.
8. بازبینی انسانی برای اطمینان از اینکه جراحت فقط به تغییر ظریف posture منجر می‌شود و به انیمیشن اغراق‌آمیز یا درد غیرواقعی تبدیل نمی‌شود.

## قفل هویت

این ممیزی هیچ تغییری در مدل، متریال، تکسچر، چهره، خالکوبی، لباس، تجهیزات، قد یا تناسب اندام Ajax ایجاد نمی‌کند. Ajax همچنان شخصیت اصلی و غیرقابل‌جایگزین است. هیچ‌یک از مدل‌های فعلی Ajax، prefab فعال یا مسیرهای بارگذاری آن با مدل جدید جایگزین نشده‌اند.

## محدودیت اعتبارسنجی

بررسی حاضر از روی کد و ساختار مخزن انجام شده است. Unity Editor، صحنهٔ اجرایی، مدل rigged نهایی و دستگاه Android در این محیط اجرا نشده‌اند؛ بنابراین صحت بصری و عملکرد نهایی هنوز نیازمند QA واقعی است.


## NeuroBody physiology implementation update

A first physiology-inspired state model is now present in
`Assets/Scripts/Characters/ActorPhysiologyModel.cs` and is owned by
`ActorEmbodiment`.

**Now implemented in source:**
- bounded heart-rate and breathing-rate estimates driven by exertion, stress, injury and load;
- stress/adrenaline impulses for physical impacts, plus gradual recovery;
- accumulated muscle-fatigue state with rest recovery;
- slow body-temperature drift from ambient temperature, exertion and wetness;
- balance reserve reduced by fatigue, injury, load, wetness and stress;
- public immutable runtime snapshot for gameplay/UI consumers;
- direct pose feedback: breathing cadence, fatigue posture/gait, balance sway and stress-driven grip;
- external environment/load input through `SetEnvironment`, and stress input through `AddStressImpulse`.

**Automatically connected:** actor movement speed, current health ratio, and received damage events.
**Not yet connected to live world data:** ambient weather/temperature, wet-ground state, and
equipment mass. Their public input contract is available, but a world/equipment provider must
supply those values before those effects can occur during play.

This remains a lightweight game-feel model, not biological simulation or medical diagnosis.
It does not implement oxygen saturation, blood pressure, real muscle contraction, motor-unit
recruitment, nerve latency, facial action units, or region-specific injury mechanics. The
existing skinned-mesh deformation and final visual quality constraints described above remain
unchanged.

EditMode source tests were added for resting ranges, exertion response, recovery, cold/wet/load
effects, impact response and input clamping. They are committed but have not been executed in
this environment; source presence is not a test-pass claim.

 
## NeuroBody expansion status

The first physiology pass has been expanded into a connected character/gameplay loop.

**Newly integrated:**
- Anatomical hit-point mapping into head, torso, left/right arm and left/right leg injury channels.
- Injury accumulation, slow passive recovery and explicit treatment recovery.
- Protective arm posture and asymmetric limp/stride changes driven by localized injury.
- Weapon spread, recoil and reload timing penalties driven by arm injury, stress and fatigue.
- Movement speed/acceleration/turning changes driven by fatigue, leg injury, carried load and wet traction.
- Inventory and equipped-weapon mass are combined into the carried-load signal.
- A low-frequency ground/environment probe estimates surface wetness and day/night temperature;
  external climate systems can override it through `SetClimate`.
- Hostile gunfire noise and enemy AI awareness now feed threat/stress signals into the model.

**Automated source validation:** `Tools/NeuroBody.Validation` links the production model source
directly into a .NET 8 runner. Its ten behavioral contracts are executed by the dedicated
`NeuroBody source validation` GitHub Actions workflow. The EditMode suite contains matching
model-level tests. Runtime pose quality, rig-specific joint directions and the actual feel of
weapon handling still require later visual/gameplay review.

**Still outside this pass:** clinical physiology, oxygen saturation, blood pressure, motor-unit
recruitment, neural conduction latency, facial action units, contact-aware hand/foot IK, and
physical skin/muscle deformation. Climate accuracy depends on a live weather source calling
`SetClimate`; the built-in probe is a useful baseline, not a meteorological simulation.
