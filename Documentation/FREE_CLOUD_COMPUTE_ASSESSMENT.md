# DEAD-EARTH — ارزیابی گزینه‌های رایگان Cloud Workstation

**آخرین بررسی:** 29 دسامبر 2026  
**هدف:** پیدا کردن نزدیک‌ترین مسیر رایگان و قانونی به یک Cloud PC شبیه Shadow برای توسعه و اجرای DEAD-EARTH، با دسترسی از مرورگر گوشی.

## نتیجهٔ مهندسی

در حال حاضر جایگزین **کاملاً رایگان، همیشگی، دارای GPU و قابل‌استفاده به‌عنوان Windows Unity Desktop تعاملی** پیدا نشد که بتوان آن را با اطمینان به‌عنوان جایگزین Shadow معرفی کرد.

بهترین ترکیب رایگان قابل‌استفاده همین حالا:

1. **GitHub Actions** برای اجرای خودکار تست‌ها، auditها و بررسی C# — رایگان روی Repository عمومی.
2. **Lightning AI Free Studio** برای Cloud source workstation از مرورگر؛ یک CPU Studio رایگان (پروفایل پیش‌فرض 4 vCPU / 16GB RAM) با Restart هر 4 ساعت و 10GB فضای رایگان. ممکن است حساب واجد شرایط اعتبار تبلیغاتی داشته باشد، اما اعتبار GPU ثابت و تضمین‌شده‌ای برای همهٔ حساب‌های Free فرض نمی‌کنیم. GPU فقط وقتی انتخاب شود که Billing Dashboard همان حساب، اعتبار رایگانِ قابل‌مصرف، تاریخ انقضا و هزینهٔ نهایی را صریحاً نشان دهد.
3. **GitHub PR workflow** برای نگهداری تغییرات، بازبینی و ادغام امن؛ هیچ Agent نباید مستقیماً روی main بنویسد.

این ترکیب همین حالا کدنویسی Cloud و اعتبارسنجی ایستا را بدون خرید Shadow جلو می‌برد. اعتبار تبلیغاتی GPU، اگر برای حساب مشخصی واقعاً نمایش داده شود، فقط فرصت آزمایش محدود است و نه تعهد سرویس. **تا زمانی که Host Probe و اجرای واقعی Unity موفق نشده‌اند، Lightning را Unity Editor Desktop یا محیط قابل‌بازی نمی‌نامیم**: مستند Unity Editor 6000.7 برای Linux به Ubuntu پشتیبانی‌شده، GNOME روی X11/Wayland و درایور رسمی GPU نیاز دارد؛ Unity Desktop Editor در container/emulation/compatibility layer پشتیبانی نمی‌شود. تنها استثنای Container، Headless Editor رسمی در Docker است؛ اما آن هم برای وضعیت فعلی DEAD-EARTH قابل‌استفاده نیست: Unity فقط Floating License Server را در Container می‌پذیرد، Named-user license ازجمله Unity Personal پشتیبانی نمی‌شود و Floating License Server برای Unity Personal ارائه نمی‌شود. Headless Editor هم هیچ Editor window یا Rendered Frame/GPU Test ندارد و معادل `-nographics` است. افزون بر آن، Docker Host رسمی حداقل 8 CPU و 16GB RAM می‌خواهد، درحالی‌که Free Studio پیش‌فرض 4 CPU دارد. بنابراین Lightning را فعلاً فقط برای سورس، تست‌های Python و auditهای ایستا به‌کار می‌بریم؛ نه Unity Headless/GUI، نه Game View و نه Play Mode گرافیکی.

## مقایسهٔ گزینه‌ها

| سرویس / ابزار | رایگان در چه حد؟ | محیط واقعی | کاربرد DEAD-EARTH | تصمیم |
|---|---|---|---|---|
| GitHub Actions (Public Repo) | Standard hosted runners برای Repository عمومی رایگان و نامحدود | VM لینوکس/ویندوز، حدود 4 CPU و 16GB RAM؛ بدون GPU/دسکتاپ تعاملی | تست‌های Python، auditهای پروژه، Roslyn، بررسی PR و در آینده Headless Unity پس از تأمین License/Editor prerequisites | **استفادهٔ دائمی** |
| Lightning AI Free Studio | یک CPU Studio رایگان؛ پیش‌فرض 4 vCPU / 16GB RAM؛ Restart چهار‌ساعته؛ 10GB فضای رایگان؛ GPU فقط با اعتبار رایگانِ واقعاً موجود یا پرداخت | Browser VS Code، Terminal و SSH؛ قابلیت Switch همان Studio بین CPU/GPU و Port Viewer | سورس و audit رایگان؛ آزمایش GPU فقط پس از کنترل Billing Dashboard و عبور Host Probe | **اولویت Cloud source work؛ GPU مشروط** |
| GitHub Codespaces | حساب شخصی Free: 120 core-hours و 15GB-month در ماه | Browser VS Code؛ بدون GPU تضمین‌شده | جایگزین دوم برای ویرایش سورس و terminal؛ idle timeout پیش‌فرض 30 دقیقه | **اختیاری؛ با Lightning هم‌پوشانی دارد** |
| Kaggle Notebooks | طبق راهنمای رسمی، یک NVIDIA P100 رایگان در صورت availability؛ سهمیهٔ GPU معمولاً 30 ساعت در هفته | Notebook runtime، نه Windows PC یا VPS تضمین‌شده | کارهای محدود notebook/ML؛ نه Unity Editor workstation | **برای Unity Desktop انتخاب نمی‌شود** |
| Google Colab Free | GPU Notebook با محدودیت‌های متغیر | Notebook UI | Google صریحاً remote desktop و SSH shell را در Managed Free Runtime ممنوع کرده است | **ممنوع برای RDP/VNC/SSH workaround** |
| Google Cloud Free Trial | 300 دلار اعتبار برای 90 روز؛ روش پرداخت معتبر لازم؛ در Trial غیرقابل‌صورتحساب، GPU به VM اضافه نمی‌شود، quota افزایش نمی‌یابد و Windows Server VM ساخته نمی‌شود | VM معمولی/CPU، نه GPU Desktop | برای آزمایش backend یا VMهای CPU مناسب است؛ برای Unity GPU workstation در مدت Trial مناسب نیست | **برای Unity فعلاً رد می‌شود** |
| Shadow PC | Free Trial ندارد؛ اشتراک ماهانه قابل لغو پیش از تمدید است | Windows 11 Cloud PC با GPU اختصاصی | نزدیک‌ترین جایگزین کامل برای Unity GUI، Play Mode و کنترل بازی از گوشی | **Fallback پولی** |
| Sunshine + Moonlight | نرم‌افزارهای Open Source و رایگان | فقط Remote Streaming از یک Host موجود | بعد از داشتن یک VM/PC، انتقال تصویر و ورودی به گوشی | **استریم‌کننده است، Compute نیست** |
| Colab/Kaggle Desktop GitHub scripts | بعضی Repoها XFCE/VNC/noVNC/SSH را پیشنهاد می‌کنند | ترفندهای Notebook، نه Cloud VM رسمی و پایدار | ریسک Terms، Session termination، Tunnel عمومی و ناهمخوانی Unity Editor | **استفاده نکن** |

## Lightning AI Free — مسیر پیشنهادی

صفحهٔ رسمی قیمت‌گذاری Lightning یک CPU Studio رایگان را معرفی می‌کند؛ پروفایل Default آن 4 CPU و 16GB RAM است و Studio رایگان هر 4 ساعت Restart می‌خواهد. Auto-sleep پیش‌فرض Studio در راهنمای جاری 10 دقیقه Idle است. همان Studio را می‌توان از CPU به GPU تغییر داد، اما این تغییر خودبه‌خود به معنای رایگان بودن GPU نیست. در نتیجه یک ماشین 24/7 بدون وقفه نیست؛ اسکریپت‌های در حال اجرا می‌توانند با بازبودن کار ادامه دهند، اما با Sleep/Restart پردازش قطع می‌شود و باید دوباره اجرا شود. فایل‌ها، پکیج‌های Python و apt packageها در Studio Home (`~` یا `/teamspace/studios/this_studio`) باقی می‌مانند و پس از Sleep، Restart و تغییر Machine بازیابی می‌شوند. مسیر checkout فعلی Bootstrap در Home قرار می‌گیرد تا از این Persistence استفاده کند.

### مسیر آزمایشی GPU رایگان — پیش از نصب Unity

**اعتبار GPU رایگان را از روی تبلیغات قدیمی یا ساعت‌های تبلیغاتیِ ذکرشده در صفحات ثالث تخمین نزن.** مستند Billing می‌گوید فقط کاربران واجد شرایط Free ممکن است اعتبار تبلیغاتی دریافت کنند؛ این اعتبارها غیرقابل‌انتقال‌اند، جمع نمی‌شوند و مقدار/شرایط/تاریخ انقضای آن‌ها ممکن است تغییر کند. بنابراین عدد قابل‌اتکا فقط موجودیِ همان حساب در Billing Dashboard است. در این تحقیق هیچ حساب Lightning متعلق به کاربر را نمی‌توانم مشاهده کنم؛ پس وجود یا مقدار اعتبار را تأیید نمی‌کنم.

Lightning اجازه می‌دهد همان Studio از CPU به GPU تغییر کند و فایل‌ها و پکیج‌هایش حفظ شوند. این برای ما یک فرصت است تا قبل از هر هزینه‌ای بررسی کنیم آیا ماشین می‌تواند Unity Editor Desktop را واقعاً اجرا کند یا خیر. GPU credit یک کامپیوتر دائمی نیست: در Free Studio چرخهٔ Restart/Idle همچنان برقرار است و اعتبار پس از اتمام تمام می‌شود.

**Unity 6000.7 Linux Desktop شروط واقعی دارد:** Ubuntu 24.04 یا 26.04، معماری x86_64، GNOME روی X11 یا Wayland، و درایور رسمی NVIDIA/AMD؛ Unity صراحتاً Desktop Editor در container، emulation یا compatibility layer را پشتیبانی نمی‌کند. صرف داشتن خروجی `nvidia-smi` یا GPU در یک Notebook برای اثبات سازگاری کافی نیست.

برای جلوگیری از نصب بی‌فایده، Branch یک Probe فقط‌خواندنی دارد. ابتدا با Studio روی GPU و پس از تأیید موجودی اعتبار، این فرمان را اجرا کن:

~~~bash
curl -fsSLo "$HOME/Probe-Lightning-Unity-Host.sh" 'https://raw.githubusercontent.com/mamarzas/DEAD-EARTH/feature/cloud-unity-workstation-refresh-2026-12-29/Tools/CloudUnityWorkstation/Probe-Lightning-Unity-Host.sh'
bash "$HOME/Probe-Lightning-Unity-Host.sh"
~~~

این Probe فقط OS، معماری، CPU، RAM، فضای آزاد، container markers، NVIDIA GPU/driver و پکیج‌های Desktop را می‌سنجد؛ Unity را نصب یا اجرا نمی‌کند، پورت باز نمی‌کند و هیچ GPU را خودش روشن نمی‌کند. گزارش در `~/.local/state/dead-earth/lightning-unity-host-probe.json` ذخیره می‌شود. اگر نتیجه `NOT A QUALIFIED UNITY DESKTOP HOST` بود، Unity را نصب نکن؛ اگر `CANDIDATE HOST — NOT YET VALIDATED` بود، هنوز باید GNOME/Xorg، OpenGL/Vulkan، VNC stream، ورود Unity، Editor import و Play Mode به‌صورت جداگانه اثبات شوند.

Lightning Port Viewer می‌تواند UI یک وب‌اپ را روی URL عمومی نمایش دهد. اگر در مرحله بعد noVNC نصب شد، باید با رمز تصادفی قوی و بدون دسترسی عمومیِ بدون احراز هویت محافظت شود؛ هیچ‌وقت Unity Pipeline/MCP محلی یا توکن آن را روی Port Viewer منتشر نکن. هنوز هیچ noVNC، GNOME desktop یا Unity GUI در این Branch نصب نشده است.

### اعتبار GPU

قیمت‌گذاری فعلی GPUهای نمونه را چنین نشان می‌دهد:
- NVIDIA T4 16GB: حدود 0.55 دلار برای هر GPU-hour.
- NVIDIA L4 24GB: حدود 0.79 دلار برای هر GPU-hour.

GPU در Lightning رایگان دائمی نیست. قیمت‌گذاری رسمی جاری T4 16GB را 0.55 دلار/GPU-hour و L4 24GB را 0.79 دلار/GPU-hour نشان می‌دهد. این نرخ‌ها هزینهٔ مصرف GPU هستند؛ قبل از Switch فقط موجودی رایگان واقعی Billing Dashboard، نرخ همان منطقه/ماشین، storage مصرفی و سیاست توقف هنگام اتمام اعتبار را بررسی کن. اعتبار تبلیغاتی برای کاربران واجد شرایط ممکن است داده شود، اما ثابت، تجمعی یا تضمین‌شده نیست. اعداد اعتباریِ پلن‌های پولی را به Free نسبت نده.

اولین 10GB Storage رایگان است؛ فضای بالاتر از آن با نرخ 0.10 دلار/GB/month محاسبه می‌شود. Unity Editor، پکیج‌ها و Library ممکن است از 10GB بیشتر شوند. قبل از نصب، حجم مصرف‌شده را در Billing بررسی کن و اگر فقط مسیر کاملاً رایگان می‌خواهی، از آستانهٔ 10GB عبور نکن؛ هیچ GPU یا Storage پولی را بدون بررسی Checkout و تأیید جداگانه فعال نکن.

### روش استفاده

1. از مرورگر گوشی به Lightning AI وارد شو و یک Studio از نوع Free CPU بساز؛ Machine باید CPU باشد، نه GPU.
2. از Browser VS Code یا Terminal داخل Studio استفاده کن. این محیط برای سورس، تست‌های Python، اسناد و توسعهٔ ابزارهای کمکی است.
3. برای شروع لازم نیست مخزن را دستی Clone کنی. اسکریپت Bootstrap را مستقیم از همان Branch دانلود و اجرا کن؛ خودش Git/Git LFS را بررسی و در صورت نیاز Git LFS را از apt نصب می‌کند، سپس فقط Branch معین را دریافت می‌کند، origin و مرز LFS را کنترل می‌کند و تست‌ها/auditها را اجرا می‌کند:

~~~bash
curl -fsSLo "$HOME/Initialize-Lightning-FreeStudio.sh" 'https://raw.githubusercontent.com/mamarzas/DEAD-EARTH/feature/cloud-unity-workstation-refresh-2026-12-29/Tools/CloudUnityWorkstation/Initialize-Lightning-FreeStudio.sh'
less "$HOME/Initialize-Lightning-FreeStudio.sh"
bash "$HOME/Initialize-Lightning-FreeStudio.sh"
~~~

این سه مرحله دانلود، بازبینی و اجرا را جدا نگه می‌دارند؛ اسکریپت را مستقیماً از شبکه به Bash Pipe نکن.

اگر پیش از آن خودت Checkout را ساخته‌ای، اسکریپت همان مسیر را از متغیر `DEAD_EARTH_ROOT` می‌گیرد و به Branch دیگری Switch نمی‌کند.

4. فایل‌ها در Studio Home (`~` / `/teamspace/studios/this_studio`) نگهداری و پس از Sleep/Restart بازیابی می‌شوند؛ خود پردازش‌ها بازیابی نمی‌شوند. بعد از هر Restart یا Wake باید فرمان را دوباره اجرا کنی. Studio رایگان در حالت Idle به‌طور پیش‌فرض پس از 10 دقیقه به Sleep می‌رود؛ پس از بیدارشدن باید پردازش‌ها را دوباره راه‌اندازی کرد.
5. این Studio به main Push نمی‌کند، هیچ تغییر Git را پاک نمی‌کند و هیچ Unity GUI یا Play Mode را ادعا نمی‌کند.

### محدودیت Unity و شرط اجرای واقعی

Unity Editor 6000.7 Linux Desktop برای Ubuntu 24.04/26.04، x86_64، GNOME روی X11/Wayland و درایور NVIDIA رسمی یا AMD Mesa مستند شده است. Desktop Editor در Container پشتیبانی‌شده نیست. تنها Headless Editor داخل Docker image رسمی Unity Editor استثناست؛ آن مسیر به Floating License Server نیاز دارد، Named-user/Personal را نمی‌پذیرد، هیچ Render Frame تولید نمی‌کند و برای بازی تعاملی جایگزین نیست.

Lightning Studio یک cloud development machine قابل تغییر بین CPU و GPU است و امکان اجرای پکیج‌های سیستم، Terminal و بازکردن web-app port را مستند می‌کند؛ ولی سیستم‌عامل/نحوه اجرای دقیق هر Studio باید روی خود حساب بررسی شود. Free Plan امکان ساخت Base Studio سفارشی را ندارد. به همین دلیل Branch فعلاً Probe را تحویل می‌دهد، نه ادعای نصب Unity. تا زمانی که Probe نشان ندهد میزبان واقعی، غیر Container و مطابق نسخهٔ پشتیبانی‌شده است، GNOME/noVNC یا Unity Editor نصب نکن. از Tunnelهای ناشناس Colab/Kaggle و از انتشار عمومی Unity Pipeline استفاده نکن.

## GitHub Codespaces: مسیر موقت CPU-only — بررسی 29 دسامبر 2026

- حساب شخصی GitHub Free در صفحه Billing مقدار 120 core-hour و 15 GB-month storage رایگان ماهانه دارد. Codespace چهار هسته‌ای به‌ازای هر ساعت فعال 4 core-hour مصرف می‌کند.
- بررسی read-only حساب در 29 دسامبر نشان داد مصرف Codespaces تا آن لحظه با سهمیه رایگان پوشش داده شده بود، روش پرداختی ثبت نشده و Budget با سقف $0 usage اضافی را Block می‌کند. این حالت مانع صورتحساب می‌شود، اما پس از اتمام سهمیه، اجرای Codespace جدید/ادامه‌دار مسدود خواهد شد.
- یک Codespace چهارهسته‌ای 16GB RAM / 32GB disk در US West روی Branch مربوط به PR #161 ساخته شده است. این یک محیط VS Code و CPU است؛ GPU یا Desktop Unity Editor را فراهم نمی‌کند.
- هنگام اتمام کار Codespace را Stop کن؛ idle timeout پیش‌فرض 30 دقیقه است. Stop شدن compute را متوقف می‌کند اما storage را حذف نمی‌کند؛ بعد از اتمام مأموریت Delete لازم است تا storage مصرف نشود.

## اصلاح قیمت‌گذاری رسمی Lightning — بررسی 29 دسامبر 2026

- Free شامل یک CPU Studio رایگان با پروفایل Default برابر 4 vCPU / 16GB RAM و Restart هر 4 ساعت است؛ 10GB فضای ذخیره‌سازی نخست رایگان است.
- جدول قیمت‌گذاری GPU، T4 16GB را 0.55 دلار به‌ازای GPU-hour و L4 24GB را 0.79 دلار به‌ازای GPU-hour فهرست می‌کند. این نرخ GPU به‌خودی‌خود رایگان نیست.
- Billing FAQ فقط می‌گوید کاربران Free واجد شرایط ممکن است اعتبار تبلیغاتی دریافت کنند و مقدار/شرایط/انقضای آن می‌تواند تغییر کند. ساعت GPU تضمین‌شده‌ای برای همهٔ حساب‌های Free فرض نمی‌کنیم؛ فقط موجودی داشبورد حساب، مرجع اجرای واقعی است.
- پیش از هر تغییر Machine به GPU، اعتبار موجود، نرخ/منطقه، storage و خطر Pay-as-you-go را کنترل کن. اگر صفحهٔ تأیید هزینه یا اعتبار واضح نیست، روی CPU بمان.

## چرا اسکریپت‌های رایگان GitHub را کورکورانه اجرا نمی‌کنیم؟

بررسی چند Repository عمومی:

- [M5Devs/Cloud-Desktop-Colab-kaggle](https://github.com/M5Devs/Cloud-Desktop-Colab-kaggle): ابزار XFCE/VNC/noVNC برای Colab و Kaggle را تبلیغ می‌کند، اما برای Colab Free با ممنوعیت صریح Remote Desktop/SSH گوگل سازگار نیست. وجود یک URL تونل عمومی هم یک ریسک امنیتی اضافی است.
- [demotomohiro/remocolab](https://github.com/demotomohiro/remocolab): خود README اعلام می‌کند Google Remote Desktop/SSH را در Colab محدود کرده و Kaggle بعد از شروع SSH Session را قطع می‌کند؛ این Repo Archived است.
- [jgfvps1-collab/vps2](https://github.com/jgfvps1-collab/vps2): ادعای Kaggle VPS/P100/VNC دارد، اما مخزن کم‌فعالیت، دارای دستور Clone placeholder و رمزهای پیش‌فرض مشترک VNC است. برای دسترسی به پروژهٔ اصلی قابل‌اعتماد نیست.

این Repoها را وارد DEAD-EARTH نمی‌کنیم؛ از localhost.run، ngrok یا Tunnelهای عمومی برای دورزدن محدودیت‌های سرویس‌ها هم استفاده نمی‌کنیم.

## مسیر موقت GPU واقعی: Google Cloud Free Trial

Google Cloud Free Trial برای GPU Desktop **راه‌حل رایگان Unity نیست**. هرچند Trial برای مشتری واجد شرایط 300 دلار اعتبار 90روزه دارد، در حساب Trial غیرقابل‌صورتحساب نمی‌توان GPU را به VM اضافه کرد، quota را بالا برد یا VM مبتنی بر Windows Server ساخت. پس Linux CPU VM شاید برای یک backend/سرویس عادی مفید باشد، اما این Trial برای Windows+GPU Unity Desktop مناسب نیست. بعد از ارتقای Billing به Paid ممکن است قابلیت‌های بیشتری فعال شود، اما از آن لحظه مصرف GPU، دیسک، IP و شبکه می‌تواند هزینه‌زا باشد و quota همچنان تضمین نیست. هیچ ارتقا یا منبع هزینه‌داری بدون بررسی Checkout و تأیید صاحب حساب انجام نشود.

## وضعیت فعلی DEAD-EARTH در مسیر رایگان

در Branch feature/cloud-unity-workstation-refresh-2026-12-29:
- Git LFS checkout خرابی داشت چون GitHub CI تلاش می‌کرد 10 فایل قرنطینه‌شدهٔ AssetStaging/SourceAssets/*.glb را دریافت کند و چند Object با HTTP 404 برمی‌گشتند؛ دو Ajax GLB در Assets/ArtSource/Characters/Ajax/ نیز source-stage هستند و جداگانه با include صریح hydrate می‌شوند.
- سه Checkout در Unity CI به lfs: false تغییر یافتند.
- scripts/validate_runtime_lfs_boundary.py اضافه شد تا Runtime هیچ LFS وابسته‌ای نداشته باشد؛ فقط دو GLB source-stage با نام‌های دقیق Ajax در Assets/ArtSource/Characters/Ajax/ مجازند و فقط در محیط Editor/Unity با LFS hydrate می‌شوند. ریشه‌های خارج از پروژه (AssetStaging/** و ArtSource/**) نیز source-only می‌مانند و هیچ‌گاه overlay نمی‌شوند.
- دو تست قدیمی اصلاح شدند: یکی LFS checkout را خلاف سیاست جدید الزام می‌کرد؛ دیگری انتظار Spawn قدیمی Ajax را داشت، در حالی‌که Runtime فعلی از ResolveGroundPosition و پروفایل سطح/کف Cave برای تعیین spawn معتبر استفاده می‌کند.
- در Cloud Unity Workstation Contract روی Head فعلی، این Gateها موفق شدند:
  - 16 تست قرارداد Python؛
  - Bash syntax برای هر دو اسکریپت Linux؛
  - اجرای Probe روی Runner بدون GPU: خروجی باید با Code 2 رد شود و گزارش JSON شامل blockerها ساخته شود؛ این Gate موفق شد؛
  - Parser ویندوزی برای هر 3 اسکریپت PowerShell؛
  - Git diff/whitespace check.
- مهم‌تر از تست‌های قراردادی، Job جداگانهٔ Lightning Free Studio bootstrap rehearsal خود اسکریپت واقعی را روی یک Ubuntu CPU runner تمیز اجرا کرد و موفق شد: 13 تست Causal World Memory، 254 تست Python در scripts/tests، 6 تست Tools/tests، auditهای پروژه، Roslyn برای 172 فایل C# و کنترل نهایی Clean Worktree همگی پاس شدند. این اثبات می‌کند Bootstrap رایگانِ CPU مسیر سورس/آدیت را کامل اجرا می‌کند؛ **این Runner فاقد GPU بود و نه Lightning GPU Studio، نه نصب Unity، نه Unity Editor Import، نه Render/Play Mode را آزمایش نکرد.**
- در بررسی قبلی Unity CI نیز Static readiness موفق بود، اما Unity Tests/Android Build به‌خاطر نبود Packages/packages-lock.json و ProjectSettings/ProjectSettings.asset آماده/قابل اجرا نیستند. این دو فایل باید توسط Unity 6000.7.1f1 ساخته و بازبینی شوند، نه دستی. 48 فایل Imported زیر Assets نیز .meta ندارند و باید Unity برایشان Metadata بسازد. Play Mode، Game View، ورودی Player، GPU performance و Android device QA هنوز اثبات نشده‌اند.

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
- Lightning free GPU credits and eligibility: https://lightning.ai/docs/platform/overview/faq/billing
- Lightning GPU switching: https://lightning.ai/docs/platform/build/ai-studio/add-gpus
- Lightning Free GPU hours: https://lightning.ai/pricing
- Lightning Base Studios availability: https://lightning.ai/docs/platform/build/ai-studio/base-studios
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
