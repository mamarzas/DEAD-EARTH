# DEAD-EARTH — ارزیابی گزینه‌های رایگان Cloud Workstation

**آخرین بررسی:** 28 دسامبر 2026  
**هدف:** پیدا کردن نزدیک‌ترین مسیر رایگان و قانونی به یک Cloud PC شبیه Shadow برای توسعه و اجرای DEAD-EARTH، با دسترسی از مرورگر گوشی.

## نتیجهٔ مهندسی

در حال حاضر جایگزین **کاملاً رایگان، همیشگی، دارای GPU و قابل‌استفاده به‌عنوان Windows Unity Desktop تعاملی** پیدا نشد که بتوان آن را با اطمینان به‌عنوان جایگزین Shadow معرفی کرد.

بهترین ترکیب رایگان قابل‌استفاده همین حالا:

1. **GitHub Actions** برای اجرای خودکار تست‌ها، auditها و بررسی C# — رایگان روی Repository عمومی.
2. **Lightning AI Free Studio** برای یک Linux cloud coding workstation از داخل مرورگر؛ یک CPU Studio رایگان، 4 vCPU و 16GB RAM در پلن فعلی، با Restart اجباری هر 4 ساعت و Auto-sleep هنگام Idle (در Free، timeoutهای 2 یا 10 دقیقه). برای کدنویسی، Python، اسناد، auditها و آماده‌سازی مأموریت‌های Agent مفید است.
3. **GitHub PR workflow** برای نگهداری تغییرات، بازبینی و ادغام امن؛ هیچ Agent نباید مستقیماً روی main بنویسد.

این ترکیب می‌تواند کار مهندسی و اعتبارسنجی ایستا را بدون خرید Shadow جلو ببرد. اما **Lightning Free Studio را Unity Editor Desktop یا محیط قابل‌بازی فرض نمی‌کنیم**: مستند Unity Editor 6000.7 برای Linux به Ubuntu پشتیبانی‌شده، GNOME روی X11/Wayland و درایور رسمی GPU نیاز دارد؛ Unity Desktop Editor در container/emulation/compatibility layer پشتیبانی نمی‌شود. تنها استثنای Container، Headless Editor رسمی در Docker است؛ اما آن هم برای وضعیت فعلی DEAD-EARTH قابل‌استفاده نیست: Unity فقط Floating License Server را در Container می‌پذیرد، Named-user license ازجمله Unity Personal پشتیبانی نمی‌شود و Floating License Server برای Unity Personal ارائه نمی‌شود. Headless Editor هم هیچ Editor window یا Rendered Frame/GPU Test ندارد و معادل `-nographics` است. افزون بر آن، Docker Host رسمی حداقل 8 CPU و 16GB RAM می‌خواهد، درحالی‌که Free Studio پیش‌فرض 4 CPU دارد. بنابراین Lightning را فعلاً فقط برای سورس، تست‌های Python و auditهای ایستا به‌کار می‌بریم؛ نه Unity Headless/GUI، نه Game View و نه Play Mode گرافیکی.

## مقایسهٔ گزینه‌ها

| سرویس / ابزار | رایگان در چه حد؟ | محیط واقعی | کاربرد DEAD-EARTH | تصمیم |
|---|---|---|---|---|
| GitHub Actions (Public Repo) | Standard hosted runners برای Repository عمومی رایگان و نامحدود | VM لینوکس/ویندوز، حدود 4 CPU و 16GB RAM؛ بدون GPU/دسکتاپ تعاملی | تست‌های Python، auditهای پروژه، Roslyn، بررسی PR و در آینده Headless Unity پس از تأمین License/Editor prerequisites | **استفادهٔ دائمی** |
| Lightning AI Free Studio | یک CPU Studio رایگان؛ هر 4 ساعت Restart؛ Promotional GPU credits به‌شرط Eligibility | Browser VS Code، Terminal، Jupyter و SSH؛ Default CPU حدود 4 core / 16GB RAM | کدنویسی Cloud، اجرای Python tests/audits، نگهداری checkout و مدیریت فایل‌ها از گوشی | **بهترین Cloud workspace رایگان** |
| GitHub Codespaces | حساب شخصی Free: 120 core-hours و 15GB-month در ماه | Browser VS Code؛ بدون GPU تضمین‌شده | جایگزین دوم برای ویرایش سورس و terminal؛ idle timeout پیش‌فرض 30 دقیقه | **اختیاری؛ با Lightning هم‌پوشانی دارد** |
| Kaggle Notebooks | طبق راهنمای رسمی، یک NVIDIA P100 رایگان در صورت availability؛ سهمیهٔ GPU معمولاً 30 ساعت در هفته | Notebook runtime، نه Windows PC یا VPS تضمین‌شده | کارهای محدود notebook/ML؛ نه Unity Editor workstation | **برای Unity Desktop انتخاب نمی‌شود** |
| Google Colab Free | GPU Notebook با محدودیت‌های متغیر | Notebook UI | Google صریحاً remote desktop و SSH shell را در Managed Free Runtime ممنوع کرده است | **ممنوع برای RDP/VNC/SSH workaround** |
| Google Cloud Free Trial | 300 دلار اعتبار برای 90 روز؛ روش پرداخت معتبر لازم؛ در Trial غیرقابل‌صورتحساب، GPU به VM اضافه نمی‌شود، quota افزایش نمی‌یابد و Windows Server VM ساخته نمی‌شود | VM معمولی/CPU، نه GPU Desktop | برای آزمایش backend یا VMهای CPU مناسب است؛ برای Unity GPU workstation در مدت Trial مناسب نیست | **برای Unity فعلاً رد می‌شود** |
| Shadow PC | Free Trial ندارد؛ اشتراک ماهانه قابل لغو پیش از تمدید است | Windows 11 Cloud PC با GPU اختصاصی | نزدیک‌ترین جایگزین کامل برای Unity GUI، Play Mode و کنترل بازی از گوشی | **Fallback پولی** |
| Sunshine + Moonlight | نرم‌افزارهای Open Source و رایگان | فقط Remote Streaming از یک Host موجود | بعد از داشتن یک VM/PC، انتقال تصویر و ورودی به گوشی | **استریم‌کننده است، Compute نیست** |
| Colab/Kaggle Desktop GitHub scripts | بعضی Repoها XFCE/VNC/noVNC/SSH را پیشنهاد می‌کنند | ترفندهای Notebook، نه Cloud VM رسمی و پایدار | ریسک Terms، Session termination، Tunnel عمومی و ناهمخوانی Unity Editor | **استفاده نکن** |

## Lightning AI Free — مسیر پیشنهادی

منبع قیمت‌گذاری جاری Lightning AI یک CPU Studio رایگان با 4 CPU و 16GB RAM معرفی می‌کند. Free Studio را می‌توان از مرورگر باز نگه داشت، اما هر 4 ساعت به Restart نیاز دارد و روی پلن Free پس از 2 یا 10 دقیقه بیکاری به خواب می‌رود. در نتیجه یک ماشین 24/7 بدون وقفه نیست؛ اسکریپت‌های در حال اجرا می‌توانند با بازبودن کار ادامه دهند، اما با Sleep/Restart پردازش قطع می‌شود و باید دوباره اجرا شود. فایل‌ها، پکیج‌های Python و apt packageها در Studio Home (`~` یا `/teamspace/studios/this_studio`) باقی می‌مانند و پس از Sleep، Restart و تغییر Machine بازیابی می‌شوند. مسیر checkout فعلی Bootstrap در Home قرار می‌گیرد تا از این Persistence استفاده کند.

### اعتبار GPU

قیمت‌گذاری فعلی GPUهای نمونه را چنین نشان می‌دهد:
- NVIDIA T4 16GB: حدود 0.55 دلار برای هر GPU-hour.
- NVIDIA L4 24GB: حدود 0.79 دلار برای هر GPU-hour.

GPU در Lightning رایگان دائمی نیست. جدول فعلی قیمت T4 16GB را 0.55 دلار/GPU-hour و L4 24GB را 0.79 دلار/GPU-hour نشان می‌دهد. بعضی Free accountها ممکن است Promotional Credit دریافت کنند، اما اعطا، مقدار و تاریخ انقضای آن متغیر و وابسته به Eligibility است؛ فقط موجودی Billing Dashboard خودت را مرجع بدان. اعتبار تبلیغاتی را با Free GPU quota تضمین‌شده اشتباه نگیر و پیش از انتخاب GPU، نرخ و سقف هزینه را بررسی کن.

اولین 10GB Storage رایگان است؛ فضای بالاتر از آن در اسناد Billing با نرخ 0.10 دلار/GB/month محاسبه می‌شود. در نتیجه هیچ GPU یا Storage پولی را بدون مشاهدهٔ اعتبار باقی‌مانده و حد هزینه فعال نکن.

### روش استفاده

1. از مرورگر گوشی به Lightning AI وارد شو و یک Studio از نوع Free CPU بساز؛ Machine باید CPU باشد، نه GPU.
2. از Browser VS Code یا Terminal داخل Studio استفاده کن. این محیط برای سورس، تست‌های Python، اسناد و توسعهٔ ابزارهای کمکی است.
3. برای شروع لازم نیست مخزن را دستی Clone کنی. اسکریپت Bootstrap را مستقیم از همان Branch دانلود و اجرا کن؛ خودش Git/Git LFS را بررسی و در صورت نیاز Git LFS را از apt نصب می‌کند، سپس فقط Branch معین را دریافت می‌کند، origin و مرز LFS را کنترل می‌کند و تست‌ها/auditها را اجرا می‌کند:

~~~bash
curl -fsSL 'https://raw.githubusercontent.com/mamarzas/DEAD-EARTH/feature/cloud-unity-workstation-2026-12-28/Tools/CloudUnityWorkstation/Initialize-Lightning-FreeStudio.sh' | bash
~~~

اگر پیش از آن خودت Checkout را ساخته‌ای، اسکریپت همان مسیر را از متغیر `DEAD_EARTH_ROOT` می‌گیرد و به Branch دیگری Switch نمی‌کند.

4. فایل‌ها در Studio Home (`~` / `/teamspace/studios/this_studio`) نگهداری و پس از Sleep/Restart بازیابی می‌شوند؛ خود پردازش‌ها بازیابی نمی‌شوند. بعد از هر Restart یا Wake باید فرمان را دوباره اجرا کنی. Studio رایگان در صورت Idle نیز پس از timeout انتخابی 2 یا 10 دقیقه به Sleep می‌رود.
5. این Studio به main Push نمی‌کند، هیچ تغییر Git را پاک نمی‌کند و هیچ Unity GUI یا Play Mode را ادعا نمی‌کند.

### محدودیت Unity

Unity Editor 6000.7 Linux Desktop برای Ubuntu 24.04/26.04، GNOME روی X11/Wayland و درایور NVIDIA رسمی یا AMD Mesa مستند شده است. Desktop Editor در Container پشتیبانی‌شده نیست. فقط Headless Editor داخل Docker image رسمی Unity Editor استثناست.

Lightning Studio امکان اجرای Terminal، Docker و بازکردن Web App Port را مستند می‌کند؛ اما این به‌خودی‌خود اثبات نمی‌کند که می‌توان Unity Desktop را در آن به‌صورت پشتیبانی‌شده اجرا کرد. بنابراین روی آن noVNC/XFCE/VirtualGL یا Unity GUI نصب نمی‌کنیم و از Tunnel عمومی به‌عنوان راه‌حل Unity استفاده نمی‌کنیم.

## چرا اسکریپت‌های رایگان GitHub را کورکورانه اجرا نمی‌کنیم؟

بررسی چند Repository عمومی:

- [M5Devs/Cloud-Desktop-Colab-kaggle](https://github.com/M5Devs/Cloud-Desktop-Colab-kaggle): ابزار XFCE/VNC/noVNC برای Colab و Kaggle را تبلیغ می‌کند، اما برای Colab Free با ممنوعیت صریح Remote Desktop/SSH گوگل سازگار نیست. وجود یک URL تونل عمومی هم یک ریسک امنیتی اضافی است.
- [demotomohiro/remocolab](https://github.com/demotomohiro/remocolab): خود README اعلام می‌کند Google Remote Desktop/SSH را در Colab محدود کرده و Kaggle بعد از شروع SSH Session را قطع می‌کند؛ این Repo Archived است.
- [jgfvps1-collab/vps2](https://github.com/jgfvps1-collab/vps2): ادعای Kaggle VPS/P100/VNC دارد، اما مخزن کم‌فعالیت، دارای دستور Clone placeholder و رمزهای پیش‌فرض مشترک VNC است. برای دسترسی به پروژهٔ اصلی قابل‌اعتماد نیست.

این Repoها را وارد DEAD-EARTH نمی‌کنیم؛ از localhost.run، ngrok یا Tunnelهای عمومی برای دورزدن محدودیت‌های سرویس‌ها هم استفاده نمی‌کنیم.

## مسیر موقت GPU واقعی: Google Cloud Free Trial

Google Cloud Free Trial برای GPU Desktop **راه‌حل رایگان Unity نیست**. هرچند Trial برای مشتری واجد شرایط 300 دلار اعتبار 90روزه دارد، در حساب Trial غیرقابل‌صورتحساب نمی‌توان GPU را به VM اضافه کرد، quota را بالا برد یا VM مبتنی بر Windows Server ساخت. پس Linux CPU VM شاید برای یک backend/سرویس عادی مفید باشد، اما این Trial برای Windows+GPU Unity Desktop مناسب نیست. بعد از ارتقای Billing به Paid ممکن است قابلیت‌های بیشتری فعال شود، اما از آن لحظه مصرف GPU، دیسک، IP و شبکه می‌تواند هزینه‌زا باشد و quota همچنان تضمین نیست. هیچ ارتقا یا منبع هزینه‌داری بدون بررسی Checkout و تأیید صاحب حساب انجام نشود.

## وضعیت فعلی DEAD-EARTH در مسیر رایگان

در Branch feature/cloud-unity-workstation-2026-12-28:
- Git LFS checkout خرابی داشت چون GitHub CI تلاش می‌کرد 10 فایل قرنطینه‌شدهٔ AssetStaging/SourceAssets/*.glb را دریافت کند و چند Object با HTTP 404 برمی‌گشتند.
- سه Checkout در Unity CI به lfs: false تغییر یافتند.
- scripts/validate_runtime_lfs_boundary.py اضافه شد تا CI و Runtime اجازهٔ استفاده از LFS pointer در Assets/** را ندهند و Intake قرنطینه‌شده را به Runtime وارد نکنند.
- دو تست قدیمی اصلاح شدند: یکی LFS checkout را خلاف سیاست جدید الزام می‌کرد؛ دیگری انتظار Spawn قدیمی Ajax را داشت، در حالی‌که Runtime فعلی از ResolveGroundPosition و پروفایل سطح/کف Cave برای تعیین spawn معتبر استفاده می‌کند.
- اعتبارسنجی کامل استاتیک GitHub روی Head فعلی موفق شد:
  - 251 تست Python در workflow repository audit؛
  - Git diff/whitespace check؛
  - C# Roslyn syntax gate؛
  - Runtime LFS boundary check؛
  - auditهای مسیر، جهان، Audio، Campaign، Scene و Unity GUID/structure؛
  - 13 تست قرارداد Lightning/Cloud Workstation و Bash/PowerShell parser در workflow جداگانه.

**اما Unity Editor Test و Android Build هنوز اجرا نشده‌اند.** Audit آمادگی می‌گوید Packages/packages-lock.json و ProjectSettings/ProjectSettings.asset باید توسط Unity 6000.7.1f1 ساخته/بازبینی شوند؛ 48 فایل Imported در Assets نیز .meta ندارند و باید Unity برایشان Metadata بسازد. این فایل‌ها را دستی جعل نمی‌کنیم. Play Mode، Game View، ورودی Player، GPU performance و Android device QA هنوز اثبات نشده‌اند.

## تصمیم نهایی

- مسیر رایگان دائمی برای کدنویسی، تست‌های ایستا، تحلیل و مدیریت PR: **GitHub Actions + Lightning Free CPU Studio**.
- مسیر GPU Notebook محدود: فقط برای workloadهای notebook مجاز؛ نه VNC/Unity Desktop.
- مسیر GPU/Unity GUI واقعی: Shadow ماهانه به‌عنوان مسیر شناخته‌شدهٔ Windows workstation؛ هر VM دارای GPU دیگر فقط پس از فعال‌شدن Billing/Quota و محاسبهٔ هزینه، دیگر Free Trial محسوب نمی‌شود.
- Sunshine/Moonlight فقط پس از ایجاد Host واقعی، برای نمایش و کنترل از گوشی.

تا وقتی Editor واقعی، Scene شروع Chapter 01، Player Loop، Game View و ورودی بازی تست نشده، هیچ‌کدام از این مسیرهای رایگان را «جایگزین کامل Shadow» یا «بازی قابل اجرا» اعلام نکن.

## منابع رسمی

- Lightning Free / GPU pricing: https://lightning.ai/pricing
- Lightning Billing and promotional credits: https://lightning.ai/docs/platform/overview/faq/billing
- Lightning Studio overview: https://lightning.ai/docs/platform/overview/getting-started
- Lightning SSH: https://lightning.ai/docs/platform/build/ai-studio/ssh-access
- Lightning Port Viewer: https://lightning.ai/docs/platform/build/host-web-apps/expose-web-apps
- Unity 6000.7 system requirements: https://docs.unity.com/en-us/engine/6000.7/manual/get-started/install-and-upgrade/getting-started-installing-unity/system-requirements
- Unity Headless Editor in Docker: https://docs.unity.com/en-us/engine/6000.7/manual/building-and-publishing/docker/introduction
- Unity Headless container requirements and licensing: https://docs.unity.com/en-us/engine/6000.7/manual/building-and-publishing/docker/requirements-reference
- GitHub Actions hosted runners: https://docs.github.com/en/actions/reference/runners/github-hosted-runners
- GitHub Codespaces free quota: https://docs.github.com/en/billing/concepts/product-billing/github-codespaces
- Google Colab FAQ / usage restrictions: https://research.google.com/colaboratory/faq.html
- Kaggle notebook GPUs: https://www.kaggle.com/docs/notebooks
- Google Cloud Free Trial: https://docs.cloud.google.com/free/docs/free-cloud-features
- Shadow PC no-free-trial / monthly billing: https://support.shadow.tech/hc/en-us/articles/53929148367761-How-much-does-Shadow-PC-cost-and-is-there-a-free-trial
- Sunshine host: https://github.com/LizardByte/Sunshine
- Moonlight client: https://github.com/moonlight-stream/moonlight-qt
