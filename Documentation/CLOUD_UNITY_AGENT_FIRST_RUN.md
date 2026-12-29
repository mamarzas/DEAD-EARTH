# DEAD-EARTH — Cloud Unity Agent: First-Run Procedure

**هدف:** اثبات اجرای واقعی پروژهٔ مرجع در Unity Editor، ورود به Play Mode در صحنهٔ درست Chapter 01، پیشروی Player Loop، ثبت تصویر Game View و امکان تعامل کاربر با بازی زنده از طریق Shadow Stream. این مرحله جایگزین QA روی دستگاه Android نیست.

## مرزهای غیرقابل‌مذاکره

- فقط روی مخزن mamarzas/DEAD-EARTH و شاخه feature/cloud-unity-workstation-refresh-2026-12-29 کار کن.
- روی main ننویس؛ reset، clean، force-push، rebase اشتراکی یا تعویض شاخه انجام نده.
- در این بررسی اولیه Lore، Scene، Level Design، Save Data، GUID، فایل‌های meta، Assets، نسخه‌های Package، Renderer Settings یا Build Profiles را تغییر نده.
- صحنهٔ شروع را حدس نزن. مسیر واقعی آغاز بازی باید از EditorBuildSettings.asset، صحنه‌های فعال، کد Boot/Scene Routing و اسناد رسمی Chapter 01 استخراج شود.
- فقط از Unity CLI و Unity Pipeline رسمی استفاده کن. Bridge خواندنی فعلی روی 127.0.0.1:43821 را حفظ کن و هیچ Endpoint محلی را به اینترنت، LAN، Railway، Vercel، Tunnel یا SSH Forwarding منتشر نکن.
- Approval Promptها روشن بمانند. از full-auto، حالت دسترسی نامحدود یا پذیرش خودکار تغییرات Package/Project استفاده نکن.
- اگر Unity در Safe Mode است، Compile Error، Modal Dialog، Package Mismatch یا LFS Pointer حل‌نشده وجود دارد، همان‌جا متوقف شو و شواهد را گزارش کن. فرمان تغییردهنده را پس از Timeout کورکورانه تکرار نکن.

## فاز A — صحت مخزن و پروژه

1. خروجی git status --short --branch، git rev-parse HEAD، git branch --show-current، git remote -v و git diff --stat را به‌عنوان وضعیت اولیه ثبت کن. شاخه باید دقیقاً feature/cloud-unity-workstation-refresh-2026-12-29 و Origin باید مخزن رسمی باشد.
2. AGENTS.md، README.md، Documentation/AAA_GAME_VISION_AND_QUALITY_BAR.md، Documentation/PROJECT_STATUS_2026-12-28.md، Documentation/WORKFLOW_SECURITY.md، Documentation/UNITY_EDITOR_AI_BRIDGE.md، Documentation/CLOUD_UNITY_WORKSTATION.md و همین سند را کامل بخوان. سپس اسناد مرجع Chapter 01، نقشه Red Bay، مسیر Scene Routing، Runtime Startup و وضعیت ادغام Assets را از لینک‌های موجود در اسناد اصلی بررسی کن. فایل‌های تولیدشده، Intake، Archive یا AssetStaging را Canon تلقی نکن.
3. تأیید کن ProjectSettings/ProjectVersion.txt برابر 6000.7.1f1 و URP در Packages/manifest.json برابر 17.7.0 است. وجود Assets/، Packages/manifest.json و ProjectSettings/ را تأیید کن. Unity Pipeline باید نصب باشد و projectPath در Editor فعال دقیقاً با همین Checkout تطبیق داشته باشد.
4. Git LFS را فقط برای دو فایل source-stage ثبت‌شدهٔ Ajax در Assets/ArtSource/Characters/Ajax/AjaxReference.glb و AjaxRigged.glb hydrate کن. این‌ها مدل‌های نامزد و منبع import هستند، نه Runtime Prefab. هر LFS Pointer دیگری در Assets/** یا هر مسیر ناشناخته باید مانع قطعی ادامه باشد.
5. unity pipeline editors --json را اجرا کن؛ اتصال همین پروژه را تأیید کن و بررسی کن safeMode.detected برابر true نباشد. نسخه و مستندات محلی Unity Pipeline نصب‌شده را بخوان. سپس unity command editor status --format json و unity command console status را اجرا کن. وجود Compile Error یا Modal Dialog به معنی توقف است.

## فاز B — یافتن ورودی قابل‌بازی واقعی

1. ProjectSettings/EditorBuildSettings.asset را بررسی و فهرست صحنه‌های فعال را به ترتیب Build استخراج کن.
2. ورودی واقعی Chapter 01 را با دست‌کم این شواهد تطبیق بده:
   - ترتیب صحنه‌ها و Enabled Flag در Build Settings؛
   - کد Boot، منو، Scene Transition و آبجکت‌های Persistent؛
   - مستندات Chapter 01، مسیر مأموریت و وضعیت ادغام Red Bay؛
   - Dependencyهای ضروری صحنه.
3. از unity command برای شناسایی گروه‌های صحنه، Hierarchy، Asset، Script و Input استفاده کن. پیش از هر عملیات، Schema و Help زندهٔ همان نسخه را بخوان. نام یا آرگومان فرمان را از نسخه‌های دیگر حدس نزن.
4. مسیر دقیق Scene و شواهد Canonical بودن آن را گزارش کن. اگر شواهد متناقض یا ناکافی‌اند، صرفاً به اتکای نام فایل صحنه را انتخاب نکن؛ متوقف شو.
5. اگر Scene تغییرات ذخیره‌نشده دارد، متوقف شو تا کاربر آن را بررسی کند. در غیر این صورت فقط Scene تأییدشده را بدون Save کردن باز کن و وضعیت Serialized آن را دست‌نخورده نگه دار.

## فاز C — اثبات Play Mode زنده

1. پیش از اجرا، تعداد Console Errorها، Compile State، نسخه Editor، Scene جاری، Build Target، Render Pipeline فعال و مقدار autoTick را ثبت کن. از وضعیت اولیه Scene/Hierarchy تصویر یا Snapshot بگیر؛ چیزی را ویرایش نکن.
2. فقط پس از باز شدن Scene شروع معتبر، Play Mode را اجرا کن. ابزار Tools/CloudUnityWorkstation/Start-PlayMode.ps1 فقط برای Scene تأییدشده قابل استفاده است و اگر Session دیگری فعال باشد از تصاحب آن خودداری می‌کند.
3. اثبات Player Loop الزامی است: خروجی `unity status --format json` را برای همین `projectPath` حداقل در دو Snapshot جداگانه بخوان. `frameCount` باید بین دو Snapshot افزایش یابد و `playerLoopTicking` باید `true` باشد. `unity job wait` فقط برای Job جداشده‌ای است که قبلاً ID گرفته؛ از آن برای انتظار مستقیم Frame Change استفاده نکن. نشانگر Play Mode یا Screenshot ثابت به‌تنهایی اثبات اجرا نیست.
4. Game View واقعی را در Temp/CloudPlayMode ثبت و تصویر را بررسی کن. اطمینان حاصل کن تصویر از Game View است، نه Scene View، Splash Screen، فریم خالی، Compile Overlay یا Modal Dialog.
5. Session را برای تعامل کاربر باز بگذار. کاربر باید از Shadow Stream متصل شود و با Keyboard، Mouse یا Controller تعامل کند. اگر فقط Touch در دسترس است، Mapping واقعی Touch/Gamepad را بررسی کن؛ پیش از مشاهدهٔ ورودی قابل‌قبول، قابلیت Play با لمس موبایل را ادعا نکن.
6. بررسی کن آیا نسخهٔ نصب‌شدهٔ Unity Pipeline فرمان شبیه‌سازی Input با پشتیبانی رسمی ارائه می‌کند. فقط پس از خواندن Schema از آن استفاده کن و توالی محدود و غیرمخرب اجرا کن. برای شبیه‌سازی ورودی Player، Package یا Runtime Test Harness جدیدی به پروژه اضافه نکن.
7. اگر Scene پایدار است، حداقل ۳۰ ثانیه نمونه Runtime بگیر: Frame Count، توزیع Frame Time (Median و P95 برحسب ms)، Memory، GPU Utilization/VRAM، Console Errorها و Exceptionهای تکرارشونده. اعداد Editor/Shadow GPU را از عملکرد واقعی Android جدا گزارش کن.
8. وضعیت قابل‌بازی واقعی را بررسی کن: ورود به بازی یا منو، Spawn صحیح Player، Camera، حرکت/نگاه، حداقل یک Interaction پشتیبانی‌شده و اولین Objective/UI مورد انتظار. نمایش Scene یا Placeholder به معنای Gameplay قابل‌بازی نیست. Controls را حدس نزن؛ در صورت نیاز ورودی واقعی کاربر را مشاهده کن.

## فاز D — ثبت نتیجه و تحویل

1. تا زمان بررسی کاربر، بازی را در حال اجرا باقی بگذار مگر کاربر بخواهد متوقف شود. برای توقف فقط از Tools/CloudUnityWorkstation/Stop-PlayMode.ps1 استفاده کن تا مقدار قبلی autoTick بازیابی شود.
2. Scene یا Asset را برای سبز کردن Smoke Test تغییر نده. اگر Fix لازم است، آن را به‌عنوان کار جداگانه با Acceptance Criteria مشخص کن، Regression Test مناسب را ابتدا ایجاد کن و روی Branch بازبینی‌شده اجرا کن.
3. این شواهد را ثبت کن: Commit SHA و Branch؛ نسخه Editor/Pipeline؛ مسیر Scene شروع و شواهد Build؛ وضعیت Compile/Console؛ frameCount و met؛ مسیر تصویر Game View و ارزیابی آن؛ مسیر واقعی Input و Interaction مشاهده‌شده؛ داده‌های Performance با سخت‌افزار و محیط؛ محدودیت‌ها و اقدام بعدی.
4. Screenshot، Log، Library، Temp، Unity/Codex Auth، License File و دادهٔ مخصوص ماشین را وارد Git نکن. بدون بازبینی/تأیید کاربر Commit یا Push انجام نده.

## دستور شروع Codex

از ریشهٔ مخزن، پس از Unity Plugin و Codex Login، این مأموریت را به Agent بده:

> تو اپراتور Runtime یونیتی پروژه DEAD-EARTH هستی. ابتدا AGENTS.md، Documentation/CLOUD_UNITY_WORKSTATION.md و Documentation/CLOUD_UNITY_AGENT_FIRST_RUN.md را کامل بخوان. فازهای A تا D را دقیقاً به همین ترتیب و در محدودهٔ ایمنی اجرا کن. با دستورات Unity Pipeline و Schema زنده Editor را بررسی کن؛ فرمانی را حدس نزن. Scene شروع Canonical برای Chapter 01 را از Build Settings، کد Runtime و مستندات معتبر تعیین کن و قبل از ورود به Play Mode شواهد را ارائه بده. در این بررسی اولیه هیچ Asset، Scene Serialized، Package، Render Setting، Lore یا Branch را تغییر نده. مسیر بازی موجود و تأییدشده را اجرا کن، اثبات کن Time.frameCount جلو می‌رود، Game View را ثبت و بررسی کن، Console را بخوان و سپس بازی را برای کنترل کاربر از طریق Shadow Stream باز بگذار. بین Scene ثابت و Gameplay واقعاً قابل تعامل تفاوت بگذار و عملکرد Windows Editor را به‌جای Android معرفی نکن. اگر هر Gate قابل اثبات نیست، در همان Gate متوقف شو و شواهد و مانع دقیق را گزارش کن؛ موفقیت را حدس نزن.
