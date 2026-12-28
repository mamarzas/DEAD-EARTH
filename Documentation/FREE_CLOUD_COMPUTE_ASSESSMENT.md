# DEAD-EARTH — ارزیابی گزینه‌های رایگان Cloud Workstation

**آخرین بررسی:** 28 دسامبر 2026  
**هدف:** پیدا کردن نزدیک‌ترین مسیر رایگان و قانونی به یک Cloud PC شبیه Shadow برای توسعه و اجرای DEAD-EARTH، با دسترسی از مرورگر گوشی.

## نتیجهٔ مهندسی

در حال حاضر جایگزین **کاملاً رایگان، همیشگی، دارای GPU و قابل‌استفاده به‌عنوان Windows Unity Desktop تعاملی** پیدا نشد که بتوان آن را با اطمینان به‌عنوان جایگزین Shadow معرفی کرد.

بهترین ترکیب رایگان قابل‌استفاده همین حالا:

1. **GitHub Actions** برای اجرای خودکار تست‌ها، auditها و بررسی C# — رایگان روی Repository عمومی.
2. **Lightning AI Free Studio** برای یک Linux cloud coding workstation از داخل مرورگر؛ یک CPU Studio رایگان، 4 vCPU و 16GB RAM در پلن فعلی، با Restart اجباری هر 4 ساعت. برای کدنویسی، Python، اسناد، auditها و آماده‌سازی مأموریت‌های Agent مفید است.
3. **GitHub PR workflow** برای نگهداری تغییرات، بازبینی و ادغام امن؛ هیچ Agent نباید مستقیماً روی main بنویسد.

این ترکیب می‌تواند کار مهندسی و اعتبارسنجی ایستا را بدون خرید Shadow جلو ببرد. اما **Lightning Free Studio را Unity Editor Desktop یا محیط قابل‌بازی فرض نمی‌کنیم**: مستند Unity Editor 6000.7 برای Linux به Ubuntu پشتیبانی‌شده، GNOME روی X11/Wayland و درایور رسمی GPU نیاز دارد؛ Unity Desktop Editor در container/emulation/compatibility layer پشتیبانی نمی‌شود. استثنای Container فقط Headless Editor در Docker با Unity Editor base image است. پس Studio رایگان برای کارهای سورس/Headless مناسب است، نه جایگزین اثبات‌شدهٔ Game View و Play Mode تعاملی.

## مقایسهٔ گزینه‌ها

| سرویس / ابزار | رایگان در چه حد؟ | محیط واقعی | کاربرد DEAD-EARTH | تصمیم |
|---|---|---|---|---|
| GitHub Actions (Public Repo) | Standard hosted runners برای Repository عمومی رایگان و نامحدود | VM لینوکس/ویندوز، حدود 4 CPU و 16GB RAM؛ بدون GPU/دسکتاپ تعاملی | تست‌های Python، auditهای پروژه، Roslyn، بررسی PR و در آینده Headless Unity پس از تأمین License/Editor prerequisites | **استفادهٔ دائمی** |
| Lightning AI Free Studio | یک CPU Studio رایگان؛ هر 4 ساعت Restart؛ Promotional GPU credits به‌شرط Eligibility | Browser VS Code، Terminal، Jupyter و SSH؛ Default CPU حدود 4 core / 16GB RAM | کدنویسی Cloud، اجرای Python tests/audits، نگهداری checkout و مدیریت فایل‌ها از گوشی | **بهترین Cloud workspace رایگان** |
| GitHub Codespaces | حساب شخصی Free: 120 core-hours و 15GB-month در ماه | Browser VS Code؛ بدون GPU تضمین‌شده | جایگزین دوم برای ویرایش سورس و terminal؛ idle timeout پیش‌فرض 30 دقیقه | **اختیاری؛ با Lightning هم‌پوشانی دارد** |
| Kaggle Notebooks | طبق راهنمای رسمی، یک NVIDIA P100 رایگان در صورت availability؛ سهمیهٔ GPU معمولاً 30 ساعت در هفته | Notebook runtime، نه Windows PC یا VPS تضمین‌شده | کارهای محدود notebook/ML؛ نه Unity Editor workstation | **برای Unity Desktop انتخاب نمی‌شود** |
| Google Colab Free | GPU Notebook با محدودیت‌های متغیر | Notebook UI | Google صریحاً remote desktop و SSH shell را در Managed Free Runtime ممنوع کرده است | **ممنوع برای RDP/VNC/SSH workaround** |
| Google Cloud Free Trial | 300 دلار اعتبار برای 90 روز؛ ثبت‌نام نیازمند payment method معتبر؛ دسترسی GPU/Quota تضمین‌شده نیست | می‌تواند Compute Engine VM واقعی بسازد | بهترین مسیر موقت برای آزمایش یک GPU Linux/Windows Desktop، در صورت تأیید quota و هزینه | **گزینهٔ آزمایشی، نه Free Forever** |
| Shadow PC | Free Trial ندارد؛ اشتراک ماهانه قابل لغو پیش از تمدید است | Windows 11 Cloud PC با GPU اختصاصی | نزدیک‌ترین جایگزین کامل برای Unity GUI، Play Mode و کنترل بازی از گوشی | **Fallback پولی** |
| Sunshine + Moonlight | نرم‌افزارهای Open Source و رایگان | فقط Remote Streaming از یک Host موجود | بعد از داشتن یک VM/PC، انتقال تصویر و ورودی به گوشی | **استریم‌کننده است، Compute نیست** |
| Colab/Kaggle Desktop GitHub scripts | بعضی Repoها XFCE/VNC/noVNC/SSH را پیشنهاد می‌کنند | ترفندهای Notebook، نه Cloud VM رسمی و پایدار | ریسک Terms، Session termination، Tunnel عمومی و ناهمخوانی Unity Editor | **استفاده نکن** |

## Lightning AI Free — مسیر پیشنهادی

منبع قیمت‌گذاری جاری Lightning AI در حال حاضر یک Studio رایگان CPU را معرفی می‌کند که می‌تواند روشن بماند، اما هر 4 ساعت باید Restart شود. مشخصات پیش‌فرض CPU در جدول فعلی 4 core و 16GB RAM است. Free Studio با GPU اشتباه گرفته نشود.

### اعتبار GPU

قیمت‌گذاری فعلی GPUهای نمونه را چنین نشان می‌دهد:
- NVIDIA T4 16GB: حدود 0.55 دلار برای هر GPU-hour.
- NVIDIA L4 24GB: حدود 0.79 دلار برای هر GPU-hour.

Lightning بعضی حساب‌های واجد شرایط را با Promotional Credits شارژ می‌کند. صفحهٔ قیمت فعلی تا 30 Credit را تبلیغ می‌کند؛ Billing FAQ می‌گوید 5 Credit هنگام ثبت‌نام و حداکثر 25 Credit اضافه پس از افزودن روش پرداخت. Credit برابر 1 دلار است و این کمک‌هزینه تضمین‌شده یا دائمی نیست؛ Eligibility و میزان واقعی را باید در Dashboard حساب خودت بررسی کنی. با نرخ فهرست‌شده، 5 Credit تقریباً 9 ساعت T4 یا 6.3 ساعت L4 می‌شود، پیش از هزینهٔ Storage/مصرف‌های دیگر.

اولین 10GB Storage رایگان است؛ فضای بالاتر از آن در اسناد Billing با نرخ 0.10 دلار/GB/month محاسبه می‌شود. در نتیجه هیچ GPU یا Storage پولی را بدون مشاهدهٔ اعتبار باقی‌مانده و حد هزینه فعال نکن.

### روش استفاده

1. از مرورگر گوشی به Lightning AI وارد شو و یک Studio از نوع Free CPU بساز؛ Machine باید CPU باشد، نه GPU.
2. از Browser VS Code یا Terminal داخل Studio استفاده کن. این محیط برای سورس، تست‌های Python، اسناد و توسعهٔ ابزارهای کمکی است.
3. Branch آزمایشی DEAD-EARTH را Clone کن. اسکریپت زیر فقط Branch معین را می‌پذیرد، origin را کنترل می‌کند، LFS را فقط برای مرزبندی بررسی می‌کند و تست‌ها/auditها را اجرا می‌کند:

~~~bash
bash Tools/CloudUnityWorkstation/Initialize-Lightning-FreeStudio.sh
~~~

4. فایل‌ها در مسیر Home/Studio نگهداری می‌شوند و با Sleep/Restart معمولی Studio باقی می‌مانند. پردازش‌های در حال اجرا باقی نمی‌مانند؛ بعد از Restart باید فرمان را دوباره اجرا کنی.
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

اگر هدف، **Unity Editor واقعی در یک Desktop VM** باشد، Google Cloud Free Trial تنها مسیر موقت قابل‌بررسی در بین گزینه‌های بررسی‌شده است:
- 300 دلار اعتبار به‌مدت 90 روز برای مشتری جدید واجد شرایط.
- نیاز به کارت یا روش پرداخت معتبر برای تأیید هویت.
- در طول Trial برای مصرف تحت پوشش اعتبار، هزینه‌ای از کاربر گرفته نمی‌شود؛ Trial پس از تمام‌شدن اعتبار یا 90 روز بسته می‌شود و منابع متوقف می‌شوند مگر حساب به Paid ارتقا داده شود.
- وجود GPU، quota و Zone مناسب را نباید فرض کرد؛ ممکن است پیش از ساخت VM نیاز به درخواست Quota باشد.

این مسیر «رایگان دائمی» نیست. قبل از ساخت VM باید قیمت ماشین، دیسک، GPU، IP و Egress محاسبه شود. از ساخت Resource پولی یا ارتقای Billing به Paid بدون تأیید صریح جلوگیری کن.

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
- مسیر GPU/Unity GUI واقعی: یک VM موقت Google Cloud Trial در صورت quota و محاسبهٔ هزینه، یا Shadow ماهانه به‌عنوان گزینهٔ پایدار.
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
- GitHub Actions hosted runners: https://docs.github.com/en/actions/reference/runners/github-hosted-runners
- GitHub Codespaces free quota: https://docs.github.com/en/billing/concepts/product-billing/github-codespaces
- Google Colab FAQ / usage restrictions: https://research.google.com/colaboratory/faq.html
- Kaggle notebook GPUs: https://www.kaggle.com/docs/notebooks
- Google Cloud Free Trial: https://docs.cloud.google.com/free/docs/free-cloud-features
- Shadow PC no-free-trial / monthly billing: https://support.shadow.tech/hc/en-us/articles/53929148367761-How-much-does-Shadow-PC-cost-and-is-there-a-free-trial
- Sunshine host: https://github.com/LizardByte/Sunshine
- Moonlight client: https://github.com/moonlight-stream/moonlight-qt
