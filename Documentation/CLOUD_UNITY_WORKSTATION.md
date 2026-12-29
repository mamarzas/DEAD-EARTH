# DEAD-EARTH — Cloud Unity Workstation

**وضعیت:** یک GitHub Codespace موقت 4-core برای کار ابری روی Branch آزمایشی ایجاد شده است؛ این محیط CPU-only است و هنوز Unity Editor واقعی، GPU Rendering یا Play Mode گرافیکی در آن اجرا نشده است. هیچ Windows GPU Host خریداری یا Provision نشده است.

## هدف

برای DEAD-EARTH یک Windows workstation ابری با GPU اختصاصی می‌خواهیم که Unity Editor واقعی را باز کند، Assets را Import کند، Runtime را در Play Mode اجرا کند، تصویر Game View بگیرد و امکان کنترل بازی زنده از گوشی را بدهد. این راه‌حل صرفاً CI یا Test Runner نیست؛ هدف یک محیط تعاملی توسعه و اجرای بازی است.

## قرارداد پروژه که بررسی شده است

منبع واحد و معتبر پروژه، مخزن mamarzas/DEAD-EARTH روی شاخه main است. مخزن DEAD-EARTH-ASSET-STAGING منبع کار نیست.

در Snapshot بررسی‌شده:
- Unity Editor دقیقاً 6000.7.1f1 است.
- Universal Render Pipeline دقیقاً 17.7.0 است.
- بازی یک Third-Person Survival Thriller تک‌نفره و آفلاین برای Android است.
- اولین معیار اجرای واقعی، Chapter 01 playable vertical slice است؛ آماده‌سازی Workstation به‌تنهایی به معنای قابل‌بازی بودن کل بازی نیست.
- Documentation/UNITY_EDITOR_AI_BRIDGE.md یک Bridge موجود با Bearer Token و اتصال Loopback روی 127.0.0.1:43821 را توصیف می‌کند. آن Bridge فقط خواندنی است و Play Mode را کنترل نمی‌کند. آن را حفظ می‌کنیم و جایگزینش نمی‌کنیم.
- CI اولیه به دلیل دریافت Git LFS objectهای خراب 404 از مسیر AssetStaging شکست می‌خورد. در Branch این PR، LFS از Checkoutهای Unity CI حذف شده، مرز Assets/Runtime در برابر ریشه‌های منبع AssetStaging/ و ArtSource/ enforce می‌شود و فقط دو Ajax GLB مشخص در Assets/ArtSource/Characters/Ajax/ به‌عنوان source-stage مجازند و آزمون‌های Repository + Roslyn موفق هستند. Unity Editor tests و Android build هنوز به دلیل نبود Editor-generated package lock/project settings و مجوز فعال‌شده، gate شده‌اند.

## Free-first compute route

**Do not pay for Shadow before exhausting the free engineering path.** The current recommended starting point is documented in [FREE_CLOUD_COMPUTE_ASSESSMENT.md](FREE_CLOUD_COMPUTE_ASSESSMENT.md).

- Use GitHub Actions for the public repository's source audits, Python contracts, LFS boundary, and Roslyn syntax checks. Standard GitHub-hosted runners on public repositories are free.
- Use one Lightning AI Free CPU Studio (browser VS Code/Jupyter/Terminal, default 4 CPU cores, 16 GB RAM, 4-hour restart cadence and 10 GB free storage) for mobile-accessible cloud source work. GPU is not assumed free: use it only if the account Billing Dashboard explicitly shows unexpired promotional credits covering the intended session. Run Tools/CloudUnityWorkstation/Initialize-Lightning-FreeStudio.sh from its terminal.
- The free Lightning CPU Studio is not a GPU desktop and is not approved as the Unity Editor/Play Mode host. Unity 6000.7 Desktop Editor does not support container/emulation environments. Headless Editor in the official Docker image is also not a free bypass: it requires a Floating License Server (Unity Personal named-user licenses are unsupported and Unity Personal has no floating license server), at least 8 CPU cores/16 GB RAM, and cannot render frames or run GPU/graphics tests. The default Free Studio has 4 CPUs and therefore does not meet the documented Docker host baseline.
- Do not use free Colab RDP/SSH or public tunnel scripts: Google's free managed Colab runtime expressly disallows remote desktops/SSH. Treat Kaggle as a notebook GPU, not as a persistent VNC VPS.
- Google Cloud Free Trial is not a free GPU-VM fallback: during the non-billable trial, GPU attachment, quota increases and Windows Server VM creation are disabled. Once a real Unity desktop becomes essential, evaluate a paid GPU VM only after an explicit cost/budget review; otherwise use the monthly Shadow fallback.

The free compute assessment is the authoritative matrix of service limits, costs, risks, and currently tested alternatives. A Lightning AI account/VM has not been provisioned. The temporary GitHub Codespace described above is active for CPU-only engineering; a separate GPU desktop still requires an eligible host and a verified no-charge credit balance.

## 
## موقتاً از GitHub Codespaces استفاده می‌کنیم

برای کارهای سورس، تست، Roslyn، بررسی Repository و آماده‌سازی Pipeline، یک Codespace موقت روی همان PR #161 ساخته شده است:

- Repository: `mamarzas/DEAD-EARTH`
- Branch: `feature/cloud-unity-workstation-refresh-2026-12-29`
- Machine: چهار هسته CPU، 16 GB RAM، دیسک 32 GB، منطقه US West
- مسیر بازکردن در مرورگر: [DEAD-EARTH Codespace](https://github.com/codespaces/ubiquitous-doodle-r4xg7975g7r93xqpr?editor=web)
- GitHub Free personal quota: ماهانه 120 core-hour و 15 GB-month storage. ماشین 4-core به‌ازای هر ساعت فعالیت 4 core-hour مصرف می‌کند. Codespace هنگام بیکاری پس از 30 دقیقه Stop می‌شود؛ storage تا زمان حذف همچنان باقی می‌ماند. قبل از پایان کار Stop یا Delete شود.
- این Codespace GPU ندارد و جایگزین Desktop Unity Editor نیست. برای مرور سورس، اجرای Python/Roslyn و تست‌های CPU مناسب است؛ Game View، رندر GPU، Play Mode گرافیکی، Android device QA یا performance profiling را اثبات نمی‌کند.
- Dev Container مسیر CPU-only را با 4 core / 16 GB RAM / 32 GB disk تنظیم می‌کند و اسکریپت `Initialize-Codespaces-FreeCPU.sh` را اجرا می‌کند: LFS را فقط در حالت skip-smudge تنظیم می‌کند، مرز Runtime را ممیزی می‌کند، تست‌های Python/Route و Roslyn را اجرا می‌کند و گزارش را خارج از Repository نگه می‌دارد. هیچ LFS fetch/push، clone خصوصی، upload، commit یا تغییر Asset اجرا نمی‌شود. انتقال 29 بستهٔ قرنطینه‌شده فقط از مسیر جداگانه و با درخواست صریح انجام می‌شود.

Unity Editor روی Linux به محیط Desktop سازگار و GPU پشتیبانی‌شده نیاز دارد؛ برای Headless Editor نیز License معتبر و سازگاری Runtime باید جداگانه اثبات شود. Codespaces فعلی را به‌عنوان محیط CPU/headless-experiment ثبت می‌کنیم، نه یک Workstation کامل Production.

### Legacy binary asset / Git LFS attribute correction

A clean-runner rehearsal of the exact Codespaces bootstrap exposed 81 already-committed `.glb`, `.fbx`, and `.bytes` assets whose Git attributes requested `filter=lfs` even though their Git index entries were ordinary blobs. That mismatch made the files appear locally modified despite no asset being edited or any LFS payload being fetched. The current branch records exact per-file `-filter -diff -merge -text` exceptions for those 81 legacy blobs; new binary assets at new paths still follow the extension-wide LFS rules. The LFS boundary validator now compares Git's effective filter attributes with the actual LFS pointer index and fails closed on future mismatches. No binary file contents or Git history were rewritten.

## Workstation پیشنهادی

**انتخاب پیشنهادی اول: Shadow PC Pro — Expert Pro در منطقهٔ اروپا.**

مشخصات فعلی عرضهٔ رسمی Expert Pro:
- Windows 11
- NVIDIA Quadro RTX 6000 با 24 GB VRAM
- Intel Xeon با 12 vCPU و فرکانس اعلامی تا 4.5 GHz
- 41 GB RAM
- صفحهٔ پیشنهاد رسمی 256 GB SSD + 512 GB HDD دوم را فهرست می‌کند؛ در صفحهٔ پشتیبانی Shadow نحوهٔ نمایش ظرفیت Pro متفاوت است. جزئیات واقعی در Checkout/Manager را پیش از خرید کنترل کن.
- قیمت استاندارد فهرست‌شده برای Expert Pro برابر 74.99 یورو در ماه است؛ آفر سالانه قیمت معادل 56.24 یورو در ماه را نشان می‌دهد و برای پلن 12ماهه پیش‌پرداخت دارد (معادل محاسباتی 674.88 یورو پیش از هزینه/مالیات احتمالی). مبلغ نهایی و روش پرداخت را فقط در Checkout قطعی بدان.
- **برای شروع، پلن ماهانهٔ بدون تعهد را ترجیح می‌دهم**: مستندات پشتیبانی Shadow می‌گویند اشتراک ماهانه تعهد بلندمدت ندارد، ماهانه تمدید می‌شود و تا پیش از تاریخ تمدید قابل لغو است؛ سرویس هم Free Trial ندارد. بنابراین ماه اول را با قیمت استاندارد Checkout (حدود 74.99 یورو در صفحهٔ فعلی) به‌عنوان Pilot بگیر؛ تا زمانی که Editor Import، Play Mode و کنترل از گوشی اثبات نشده، یک‌ساله نخر.
- آفر سالانهٔ فعلی برای مشتری جدید و بازارهای واجد شرایط تا 4 ژانویهٔ 2027 ساعت 17:00 به وقت پاریس اعلام شده است. تخفیف فقط برای دورهٔ اول اعمال می‌شود و اشتراک در پایان دوره با قیمت استانداردِ آن زمان، خودکار برای همان طول دوره تمدید می‌شود مگر لغو شود.
- Pro به‌صورت پایه 210 ساعت در ماه، حداکثر 8 ساعت برای هر Session و 120 دقیقه Idle Timeout دارد. Always On یک گزینهٔ هزینه‌دار جداگانه است و برای اجرای 24/7 باید جداگانه فعال و پرداخت شود.

این مشخصات برای واردکردن پروژهٔ سنگین Unity از نظر RAM و VRAM انتخاب مناسب‌تری از پلن‌های 16/28GB RAM است. Bootstrap حداقل 120 GB فضای آزاد روی Volume انتخاب‌شده می‌خواهد و مسیر پیش‌فرض پروژه را روی C: SSD می‌سازد. Git Checkout، Unity Editor، Download Cache و Library را روی SSD نگه دار؛ HDD ثانویه را برای آرشیو/فایل‌های حجیم نگه دار.

این یک پیشنهاد سخت‌افزاری است، نه سفارش یا خرید. هنوز هیچ هزینه‌ای پرداخت نشده است. برای اولین Runtime milestone فقط یک ماه Pilot پیشنهاد می‌شود؛ Always On و Storage add-on عمداً Provision نمی‌شوند تا نیاز واقعی پس از Import اندازه‌گیری شود.

## دسترسی از گوشی

Shadow یک Windows PC کامل در Cloud است؛ از Android/iOS App یا مرورگر Chromium سازگار می‌توان به Stream آن متصل شد. برای کار در Unity Editor، Keyboard و Mouse بلوتوثی بسیار کمک می‌کند. گوشی صرفاً نمایشگر بازی نیست: در صورت پشتیبانی برنامه و کنترل‌های ورودی، می‌تواند دسکتاپ و بازی را کنترل کند. پشتیبانی Touch را نباید به‌جای Keyboard/Gamepad بدون آزمایش فرض کرد.

## معماری کنترل Unity

~~~text
ChatGPT / Engineering Agent
          │
          ▼
Codex CLI + Official Unity Agent Plugin
     (روی همان Shadow Windows Host)
          │  local process / MCP stdio
          ▼
       Unity CLI
          │  127.0.0.1 only
          ▼
    Unity Pipeline package
          │
          ▼
 Unity Editor 6000.7.1f1
       │           │
       ▼           ▼
   Inspect/Edit   Play Mode
       │           │
       └─────┬─────┘
             ▼
      Runtime / Game View
             │
             ▼
   Shadow stream to phone
~~~

Unity در مسیر رسمی جدید خود، Unity CLI به‌همراه Package با نام com.unity.pipeline را برای کنترل Editor ارائه می‌کند. این مسیر جایگزین روش قدیمی MCP داخل AI Assistant شده است. CLI، Codex و Editor را روی همان Shadow PC نصب و اجرا می‌کنیم تا ارتباط با Pipeline محلی باقی بماند.

نکتهٔ امنیتی حیاتی: فقط Pipeline با نسخهٔ 0.8.0 یا بالاتر قابل‌قبول است و آدرس‌های آن باید Loopback باشند. Do not expose Pipeline ports to the Internet or a reverse proxy. Bootstrap مقدار pipelineServer.endpoints را در پاسخ Unity CLI بررسی می‌کند و فقط 127.0.0.1، localhost یا ::1 را می‌پذیرد. هیچ Pipeline Port را به Public Internet، LAN، Reverse Proxy، Vercel، Railway Tunnel یا SSH Forwarding متصل نکن.

Unity CLI در مستند رسمی فعلی هنوز Experimental علامت‌گذاری شده است؛ بنابراین نصب آن را به یک Workstation و Branch ایزوله محدود می‌کنیم، نسخهٔ دقیقش را در workstation-report.json ثبت می‌کنیم و هر تغییر CLI را پیش از مأموریت Runtime بررسی می‌کنیم. نصب Winget از MSIX استفاده می‌کند و طبق مستند Unity می‌تواند در پس‌زمینه به‌روزرسانی شود؛ پیش از هر اجرای حساس، نسخه را با `unity --version` کنترل کن. Unity CLI به‌خودی‌خود رایگان است و از مجوز Unity Editor جداست. مالک حساب باید شخصاً Sign-in، فعال‌سازی License و پذیرش Unity Editor Software Terms را در Session خودش انجام دهد. Codex CLI نیز با حساب ChatGPT کاربر Sign-in می‌شود. Secret، License File و Token نباید وارد Git یا Chat شوند.

## فایل‌های پیاده‌سازی این Branch

- Tools/CloudUnityWorkstation/Initialize-CloudUnityWorkstation.ps1 — بررسی سیستم Windows، RAM، GPU و فضای آزاد؛ نصب Git/Git LFS و Unity CLI؛ دریافت Branch مشخص پروژه؛ Hydration محدود LFS؛ کنترل نسخه Unity/URP؛ نصب Editor و Android module در صورت درخواست؛ گزارش Preflight پس از نصب Editor و تأیید دستی License/Terms توسط صاحب حساب؛ نصب Pipeline؛ تأیید Loopback و نصب Unity Agent Plugin رسمی Codex از Marketplace رسمی.
- Tools/CloudUnityWorkstation/Start-PlayMode.ps1 — فقط روی Branch و پروژهٔ Canonical مشخص‌شده کار می‌کند؛ Safe Mode و Endpoint را بررسی می‌کند؛ اگر Play Mode از قبل فعال باشد Session را تصاحب نمی‌کند؛ autoTick قبلی را ثبت می‌کند؛ Play Mode را شروع می‌کند؛ تغییر Time.frameCount را می‌سنجد و Game View واقعی را در Temp ذخیره می‌کند.
- Tools/CloudUnityWorkstation/Stop-PlayMode.ps1 — فقط Session ثبت‌شده توسط Start helper را متوقف می‌کند و مقدار قبلی autoTick را برمی‌گرداند.
- Documentation/CLOUD_UNITY_AGENT_FIRST_RUN.md — روند بررسی Canonical Scene، تعیین نقطهٔ شروع Chapter 01، اثبات Play Mode و کنترل واقعی بازی.
- scripts/tests/test_cloud_unity_workstation_contract.py — تست‌های Static برای قراردادهای ایمنی و یکپارچگی مستندات.
- .github/workflows/cloud-unity-workstation-contract.yml — Job مستقل تست‌های Python و Parser ویندوزی برای PowerShell.

## راه‌اندازی پس از Provision شدن Shadow

1. در Shadow PC Pro Expert یک Windows Host در EU ایجاد کن. پیش از هر import، در Shadow Console ظرفیت واقعی GPU/RAM و حداقل 120 GB فضای آزاد روی C: را بررسی کن. Storage Upgrade و Always On را خودکار فعال نکن.
2. از Android App یا Browser وارد دسکتاپ Shadow شو. در صورت امکان Keyboard و Mouse بلوتوثی متصل کن. PowerShell را با کاربر معمولی باز کن.
3. از Branch آزمایشی اسکریپت Bootstrap را دانلود کن، ابتدا Hash را حساب کن و با SHA-256 زیر تطبیق بده. فقط در صورت تطبیق کامل آن را اجرا کن:

~~~powershell
$uri = 'https://raw.githubusercontent.com/mamarzas/DEAD-EARTH/feature/cloud-unity-workstation-refresh-2026-12-29/Tools/CloudUnityWorkstation/Initialize-CloudUnityWorkstation.ps1'
$bootstrap = Join-Path $env:TEMP 'Initialize-CloudUnityWorkstation.ps1'
Invoke-WebRequest -Uri $uri -OutFile $bootstrap
$expectedSha256 = 'b2281203f00f17d3175494dc2d635c331ac7cc3e05d0602f231da97420086235'
$actualSha256 = (Get-FileHash -LiteralPath $bootstrap -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualSha256 -ne $expectedSha256) {
    throw "Bootstrap SHA-256 mismatch. Expected $expectedSha256 but got $actualSha256. Refusing to execute."
}
Unblock-File -LiteralPath $bootstrap
& $bootstrap -InstallAndroidModule -InstallPipeline -InstallCodex
~~~

4. Bootstrap فقط شاخهٔ feature/cloud-unity-workstation-refresh-2026-12-29 را Clone می‌کند؛ LFS Fetch را فقط به دو Ajax GLB از پیش ثبت‌شده در Assets/ArtSource/Characters/Ajax/ محدود می‌کند؛ AssetStaging و سایر مسیرهای منبع را وارد Project نمی‌کند؛ بررسی به پسوند خاصی محدود نیست؛ نسخه‌های Unity 6000.7.1f1 و URP 17.7.0 را کنترل می‌کند؛ Editor و Android Build Support را نصب می‌کند؛ سپس `unity auth login` را باز می‌کند، Editor را اجرا و با `unity status --until-ready` منتظر بالا آمدن Editor می‌ماند؛ بعد از نصب Pipeline برای تکمیل Domain Reload از `unity wait ready` استفاده می‌کند. `unity preflight --format json` را بعد از نصب Editor نشان می‌دهد تا وضعیت دقیق حساب، License و Editor Terms دیده شود. چون موفقیت اجرای فرمان Preflight به معنای فعال‌بودن License نیست، اسکریپت از صاحب حساب می‌خواهد فعال‌بودن License و پذیرش Terms نسخهٔ دقیق 6000.7.1f1 را در Unity Hub شخصاً تأیید کند و فقط با تایپ دقیق `YES` ادامه می‌دهد. هیچ مجوز یا Terms خودکار پذیرفته نمی‌شود.
5. سپس Project را باز می‌کند، منتظر Ready شدن Editor می‌ماند، Unity Pipeline را نصب می‌کند و در خروجی pipeline editors --json مسیر و Endpoint را بررسی می‌کند. پس از تأیید Loopback، Codex CLI را نصب می‌کند، `codex login` را اجرا می‌کند، Marketplace رسمی Unity-Technologies/unity-agent-plugin را اضافه می‌کند و `unity@unity-agent-plugin` را نصب می‌کند؛ در پایان `codex plugin list` را برای کنترل وضعیت اجرا می‌کند.
6. Import اولیه می‌تواند زمان‌بر باشد. اگر Unity Safe Mode، Compile Error، Package Upgrade Prompt، Modal Dialog یا درخواست Upgrade پروژه نشان داد، ادامه نده؛ ابتدا وضعیت را بررسی کن. فقط برای خاموش کردن Promptها Unity، URP، Package یا Render Setting را ارتقا نده.
7. پس از Import، git status --short و git diff -- Packages/manifest.json Packages/packages-lock.json را بررسی کن. نصب Pipeline ممکن است Manifest و Lock را در Worktree محلی تغییر دهد. فقط پس از Import پاک و بازبینی Diff دربارهٔ Commit در همین Branch تصمیم بگیر. Bootstrap هیچ Commit، Push، Reset، Clean یا Branch Switch انجام نمی‌دهد و پس از تغییرات Pipeline نباید دوباره اجرا شود؛ چون برای جلوگیری از نابودکردن تغییرات، Worktree کثیف را رد می‌کند.
8. Codex را از ریشهٔ مخزن اجرا کن. Approval Promptها را روشن نگه دار و از --full-auto یا حالت دسترسی نامحدود استفاده نکن. سپس Documentation/CLOUD_UNITY_AGENT_FIRST_RUN.md را به‌عنوان مأموریت نخست اجرا کن.
9. ابتدا وضعیت Scene و Console را فقط بخوان. Agent باید از Build Settings، کد Scene Routing و اسناد Canonical صحنهٔ شروع واقعی Chapter 01 را ثابت کند. هیچ Scene تازه‌ای نسازد و Story Canon را تغییر ندهد.
10. فقط پس از اثبات Scene شروع، Start-PlayMode.ps1 را اجرا کن. این Helper بازی را در حال اجرا می‌گذارد تا بتوانی از Shadow Stream آن را کنترل کنی. برای پایان دادن به Session مدیریت‌شده از Stop-PlayMode.ps1 استفاده کن.

### SHA-256 اسکریپت Bootstrap

Initialize-CloudUnityWorkstation.ps1: `4a8775ef9a46c9d09060efc95768d1dfb504ae87b7c9dbd9d6e1e2597ad7747e` (SHA-256). (SHA-256). (SHA-256). این Hash دقیقاً باید با Get-FileHash روی فایل دانلودشده برابر باشد.

## فرمان‌های بررسی پس از نصب

~~~powershell
unity --version
# version is also recorded in %LOCALAPPDATA%\\DEAD-EARTH\\CloudUnityWorkstation\\workstation-report.json
unity editors --installed
unity auth status
unity preflight --format json
unity wait ready --project-path C:\DEAD-EARTH
unity pipeline editors --json
unity command --detail full --format json --project-path C:\DEAD-EARTH
unity command console status --project-path C:\DEAD-EARTH
unity status --format json --project-path C:\DEAD-EARTH
unity command capture game_view --project-path C:\DEAD-EARTH --output-path Temp/CloudPlayMode/manual.png
unity command console get --project-path C:\DEAD-EARTH --tail 50 --level error
~~~

فرمان‌ها و Flagهای دقیق را از Help نسخهٔ نصب‌شده بخوان؛ فقط چون مثالی در این سند آمده آن را کورکورانه اجرا نکن. Timeout به معنای نامشخص‌بودن نتیجه است؛ پیش از هر تلاش مجدد ابتدا وضعیت Editor و Job را بخوان.

## LFS و ریسک Checkout

CI و Bootstrap هیچ‌کدام LFS را از `AssetStaging/**` یا `ArtSource/**` دریافت نمی‌کنند. دو فایل مشخص `Assets/ArtSource/Characters/Ajax/AjaxReference.glb` و `AjaxRigged.glb` استثنای source-stage مستندشده‌اند؛ این‌ها مدل‌های نامزد Ajax هستند، نه Prefab یا Runtime Character. Unity bootstrap و فقط Job دارای مجوز Editor، همین دو فایل را صریحاً hydrate می‌کنند تا glTFast بتواند آن‌ها را import کند. هیچ مسیر LFS دیگری در `Assets/**` مجاز نیست. اسکریپت `scripts/validate_runtime_lfs_boundary.py` تمام مسیرها را fail-closed بررسی می‌کند. Bootstrap نیز همهٔ فایل‌های کوچک‌تر از 1 KiB را در تمام Assets/ برای امضای دقیق Git LFS Pointer بررسی می‌کند؛ بنابراین PNG، WAV، FBX، GLB، فایل Scene و هر Asset دیگر از قلم نمی‌افتد. در صورت باقی‌ماندن Pointer اجازهٔ بازکردن Unity را نمی‌دهد.

AssetStaging، top-level ArtSource، SourceIntake و پوشه‌های Intake منبع Runtime نیستند؛ تنها دو Ajax GLB ثبت‌شده در `Assets/ArtSource/Characters/Ajax/` source-stage استثنا هستند و نباید به Prefab یا Runtime Character تبدیل شوند. Root Assets payload و GUIDهای .meta مرجع Runtime هستند و باید در محل خود حفظ شوند.

## امنیت Agent و مرزهای Git

- تنها یک Checkout مجزا روی feature/cloud-unity-workstation-refresh-2026-12-29؛ هرگز Editor بازشدهٔ main یا Worktree دیگر را هدف قرار نده.
- Agent از طریق Unity Pipeline قادر به اجرای C# و تغییر Assets است؛ این سطح دسترسی پرقدرت محسوب می‌شود. Approvalها روشن و Diffها بازبینی شوند.
- GUIDها، .metaها، Save Identifiers، Mission/Object IDs، Ajax، مدل‌های canonical، Lore و Runtime Content دست‌نخورده بمانند.
- Bridge خواندنی موجود حفظ شود. Pipeline فقط Loopback باشد.
- Screenshot و Log، Library، Temp، Cache، Token و فایل‌های Machine-specific وارد Git نشوند.
- PR این آماده‌سازی تا زمانی که Editor Import، Pipeline Connection، Play Mode، Frame Advancement و Game View واقعی اثبات نشده‌اند نباید Merge شود.

## معیارهای پذیرش

| Gate | مدرک لازم | وضعیت فعلی |
|---|---|---|
| Windows GPU Host | Windows 11، RTX، RAM حداقل 32GB، 120GB فضای SSD آزاد | Provision نشده |
| Unity Editor دقیق | نصب و گزارش 6000.7.1f1 | اجرا نشده |
| Project Canonical | Assets، Manifest و ProjectVersion تطبیق داشته باشند | از مخزن بررسی شده؛ Import روی Host انجام نشده |
| LFS Assets | فایل‌های Runtime واقعی باشند، نه Pointer | روی Host بررسی نشده |
| Unity Pipeline | نسخهٔ 0.8.0+، اتصال Editor و Endpoint Loopback | نصب نشده |
| Play Mode | وضعیت Editor ثابت کند وارد Play Mode شده | اجرا نشده |
| Game Loop | Time.frameCount تغییر کند و Job نتیجهٔ met=true بدهد | اجرا نشده |
| Visual Output | Game View واقعی ذخیره و بازبینی شود | موجود نیست |
| Runtime Health | Console، Frame Time، Memory، GPU/VRAM بررسی شوند | اندازه‌گیری نشده |
| Phone Access | کاربر Stream را ببیند و با ورودی قابل‌قبول کنترل کند | Provision نشده |

Testهای Static اسکریپت، تست PowerShell Parser، Unity Build، Runtime Import، Play Mode یا Performance Profile نیستند. هیچ‌یک از Gateهای Runtime را تا زمان دریافت مدرک واقعی موفق اعلام نکن.

## هزینه و مانع باقی‌مانده

کد و Runbook آماده‌سازی در Branch آزمایشی قرار می‌گیرند؛ اما خود Shadow PC هنوز ایجاد نشده است. هزینهٔ یک‌ساله، مبلغ پرداختی یکجا، تمدید خودکار و شرایط Always On باید پیش از سفارش در Checkout تأیید و توسط کاربر مجاز شوند. من این اشتراک یا گزینهٔ پولی را خریداری یا فعال نکرده‌ام.

پس از ایجاد Shadow، نصب Unity، پذیرش مجوز/Terms و Sign-in به حساب ChatGPT باید توسط صاحب حساب در همان Session انجام شود. تا وقتی ماشین واقعی، Codex و Unity Pipeline عملیاتی نشده‌اند هیچ Agent دائم یا زمان‌بندی 24/7 فعال نیست.

## منابع رسمی

- Unity CLI: https://docs.unity.com/en-us/unity-cli/use-unity-cli
- Unity CLI experimental status / update behavior: https://docs.unity.com/en-us/unity-cli/use-unity-cli
- Unity CLI command reference: https://docs.unity.com/en-us/unity-cli/reference/editor-project-commands
- Unity CLI preflight schema: https://docs.unity.com/en-us/unity-cli/reference/cli-config-diagnostics-commands
- Unity Plugin for Codex: https://docs.unity.com/en-us/ai/unity-plugin/codex
- Unity Editor / Project CLI commands: https://docs.unity.com/en-us/unity-cli/reference/editor-project-commands
- Unity preflight: https://docs.unity.com/en-us/unity-cli/reference/cli-config-diagnostics-commands
- Unity Pipeline security: https://docs.unity.com/en-us/unity-cli/unity-cli-security
- Unity CLI replaces legacy in-Editor MCP: https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli
- Shadow Expert Pro offers: https://shadow.tech/eu/pro/offers/
- Shadow monthly subscription, cancellation and free-trial policy: https://support.shadow.tech/hc/en-us/articles/53929148367761-How-much-does-Shadow-PC-cost-and-is-there-a-free-trial
- Shadow hardware specifications: https://support.shadow.tech/hc/en-us/articles/31001157820049-What-hardware-is-included-with-each-Shadow-PC-offer
- Shadow usage/session limits: https://support.shadow.tech/hc/en-us/articles/49466532218385-What-features-and-usage-limits-apply-to-each-Shadow-PC-plan
- Shadow mobile/browser access: https://shadow.tech/eu/pro/features/
