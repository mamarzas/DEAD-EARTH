# بستهٔ تولید اولیهٔ Humanoid برای BLACKTIDE و بازماندگان — DEAD-EARTH

تاریخ طراحی: 2026-12-29  
پایهٔ پروژه: Unity 6000.7.1f1 / URP 17.7.0 / Android / glTFast 6.21.0  
مخزن مرجع: mamarzas/DEAD-EARTH

## دامنه

این بسته یک Batch کوچک و قابل‌اندازه‌گیری برای سنجش خط لولهٔ Human Character Generation است؛ هدف آن جایگزینی فوری تمام کاراکترها نیست. چهار مدل ورودی از روی چهار Archetype موجود در Assets/Resources/CharacterArchetypes/Expansion20.json ساخته می‌شوند:

| Archetype ID | نام Canonical | Faction | نقش | Model key |
|---|---|---|---|---|
| bt-01-scout | Tarin Vale / تارین ویل | BLACKTIDE | Scout | BT_Scout |
| bt-02-rifleman | Darya Kest / داریا کِست | BLACKTIDE | Rifleman | BT_Rifleman |
| bt-03-lookout | Nima Soren / نیما سورن | BLACKTIDE | Lookout | BT_Lookout |
| sv-07-radio-amateur | Niloofar Saye / نیلوفر سایه | SURVIVORS | Radio Amateur | SV_RadioAmateur |

این انتخاب عمدی است: سه نقش BLACKTIDE که مستقیماً در خوانایی تاکتیکی گشت و برخوردهای Chapter 01 مؤثرند، به‌علاوه یک نقش غیرنظامی/بازمانده که تفاوت بصری و روایی با نیروهای نظامی را می‌سنجد.

هیچ هویت، نام، پیشینه، گفت‌وگو، انگیزه، راز، Character Arc، faction، alignment یا رفتار مبارزه‌ای از Canon تغییر نمی‌کند. مدل تولیدشده فقط یک اجرای بصری/فنی برای Model key موجود است. مدل‌های موجود یا Candidateهای فعلی overwrite نمی‌شوند.

## پیوند داستانی و Art Direction

فضا، ساحل جنوبی خزر و Red Bay پس از فروپاشی است: رطوبت نمکی، باران، گل، آب شور، بتن فرسوده، تجهیزات مخابراتی قدیمی، لباس‌های عملیاتی فرسوده و پوشاک غیرنظامی تعمیرشده. BLACKTIDE باید از طریق silhouette، تناسب تجهیزات، وضعیت بدن و رفتار تاکتیکی از Survivorها قابل تشخیص باشد؛ نه از طریق زره علمی‌تخیلی، نورهای نئونی یا رنگ‌بندی فانتزی.

- **Tarin Vale — Scout:** اندام چابک با جرم عضلانی متوسط، carrier سبک، رادیوی شانه‌ای و کولهٔ کم‌حجم. سیلوئت متمایل به جلو و آمادهٔ حرکت، نه Heavy armor.
- **Darya Kest — Rifleman:** مدل زن بالغ با تناسبات طبیعی، موهای cornrow با قابلیت جمع‌شدن زیر کلاه، carrier متوازن و pouchهای مهمات. تناسب زره باید به مفاصل و فرم طبیعی شانه/سینه احترام بگذارد؛ هیچ body clipping در poseهای Aim و Reload قابل قبول نیست.
- **Nima Soren — Lookout:** لایهٔ ضدآب تیره، شلوار fatigue، تجهیزات دیده‌بانی و silhouette یقه/اپتیک؛ شخصیت او رصدگر است، نه یک Rifleman با رنگ متفاوت.
- **Niloofar Saye — Radio Amateur:** پوشش غیرنظامی فرسوده، لباس چندلایه، دستگاه گیرنده و کوله. او نباید با tactical vest یا uniform نظامی اشتباه گرفته شود.

هیچ نشان واقعی، پرچم، لوگوی ارتش یا IP متعلق به بازی/فرانچایز ثالث وارد نشود.

## خط لولهٔ تولید

Generator: Ara 3D Gen CLI  
نسخهٔ CLI: 0.34.0  
Source commit: 82fbaaa689d6b94fea5c05fda8edea6372c523be  
مدل داده: MakeHuman-derived CC0 1.0  
Game Rig: 65-bone, Mixamo-compatible, Unity Humanoid, with WeaponR socket.

برای هر Archetype دو سطح خروجی تولید می‌شود:
- **Medium:** Candidate موبایل و نزدیک‌ترین سطح به Runtime؛ هدف حدود 30k triangle، تکسچر 1K، سقف 45k triangle و 4 material slots.
- **HighSource:** منبع مرجع برای bake کردن جزئیات پوست/لباس، استخراج normal detail و retopology؛ هدف حدود 120k–160k triangle و تکسچر تا 2K. این فایل صراحتاً برای Android Runtime نیست و فقط در Source Intake می‌ماند.

فرآیند هر Recipe:

1. Recipe مخصوص Archetype خوانده می‌شود و به HumanParams کامل CLI تبدیل می‌گردد؛ سن سالانه به دامنهٔ normalized موردنیاز MakeHuman نگاشت می‌شود.
2. Seed مستقل چهره اعمال می‌شود تا چهار چهره از نظر ترکیب morphology/face variation قابل تکرار باشند.
3. Export با GLB و FBX، T-pose، Game Rig، jaw/eye bones و Animation groups شامل Idle، Walk، Run، Shooter و Jump انجام می‌شود.
4. هیچ Weapon mesh در مدل بدن embed نمی‌شود. سیستم موجود FieldActor و WeaponController باید سلاح را روی WeaponR نصب کند.
5. باینری‌ها فقط در AssetStaging/CharacterRigSources/Ara3DGen ذخیره می‌شوند؛ همراه Recipe، پارامترهای کامل، LICENSE، Attribution و SHA-256 manifest.
6. فایل‌ها با Git LFS push می‌شوند و یک Runner مستقل آن‌ها را مجدداً از remote دریافت و hash و ساختارشان را بررسی می‌کند.

## بودجهٔ فنی ورودی

این‌ها سقف‌های پذیرش برای Candidate موبایل هستند، نه ادعای عملکرد اندازه‌گیری‌شده:

| شاخص | سقف/هدف |
|---|---:|
| Humanoid skin joints | حداکثر 90 |
| Skin influences per vertex | حداکثر 4 |
| LOD0 geometry | هدف 45,000؛ سقف موقت Intake برابر 60,000 triangle |
| Material slots | هدف 4؛ سقف Runtime برابر 8؛ Source Intake تا 32 برای bake |
| Character texture dimension | حداکثر 2048 px |
| Visible character concurrency | بر اساس قرارداد فعلی بازی، حداکثر 8 نزدیک/قابل‌مشاهده |
| Rig rest pose | T-pose |
| Unit scale | متر، قد طبیعی حدود 1.65–1.90 m پس از import calibration |

خروجی آزمایشی Ara برای Scout در Detail=Medium برابر 51,474 triangle و 23 material slot بود؛ Detail=High برابر 162,136 triangle. Medium زیر سقف Intake هندسهٔ 60,000 است، اما 6,474 triangle بالاتر از هدف 45k و 19 slot بالاتر از هدف 4 و 15 slot بالاتر از hard cap هشت‌تایی Runtime است. بنابراین این خروجی‌ها صرفاً Source Candidate هستند؛ پیش از Runtime به LOD/Retopology و Material Atlas/Section Merge نیاز دارند. HighSource فقط مرجع Bake/Retopology خواهد بود.

### نتیجهٔ اندازه‌گیری اولیهٔ خروجی Medium

در اجرای واقعی Generator و پیش از انتقال فایل‌ها به Branch ورودی، چهار مدل Medium ساخته و از نظر GLB structure، skin joint count، animation inventory، material slots و height اندازه‌گیری شدند. این داده‌ها از Runner همان اجرای تولیدی هستند؛ آن مرحله در نهایت به‌علت محدودیت Permission توکن برای Push Workflow به Branch جدید نرسید، بنابراین هنوز Binary read-back از Git LFS و Unity Import تأیید نشده است.

| مدل | Triangle | Skin joints | Animation channels/clips | Material slots | قد اندازه‌گیری‌شده | وضعیت بودجه |
|---|---:|---:|---:|---:|---:|---|
| BT_Scout | 59,510 | 69 | 41 | 23 | 1.76457 m | زیر سقف 60k؛ بالاتر از هدف 45k و نیازمند کاهش متریال |
| BT_Rifleman | 74,880 | 69 | 41 | 23 | 1.69017 m | Source-only؛ نیازمند Retopology و Atlas |
| BT_Lookout | 55,682 | 69 | 41 | 23 | 1.76354 m | زیر سقف 60k؛ بالاتر از هدف 45k و نیازمند کاهش متریال |
| SV_RadioAmateur | 76,466 | 69 | 41 | 17 | 1.64957 m | Source-only؛ نیازمند Retopology و Atlas |

این‌ها خروجی اولیهٔ Generator هستند؛ هیچ‌کدام Runtime-approved نیستند. 69 joint از نظر شمارش زیر سقف 90 است، اما وزن‌دهی، Human Avatar mapping و deformation هنوز فقط پس از Import واقعی Unity قابل قبول است. 41 clip ثبت‌شده نیز باید از نظر semantics، loop, root motion، foot sliding و transitions در Animator آزمایش شوند.

به‌روزرسانی Validator اکنون geometry و material budget را جداگانه اندازه می‌گیرد و برای HighSource هم آمار مستقل در Manifest ذخیره می‌کند؛ HighSource فقط Bake/Retopology master است. در اجرای بعدی، علاوه بر این جدول، HighSource triangle/material/texture metrics، SHA-256 metadata و تطابق face morphology hash بین Medium/High نیز در خروجی Runner ثبت خواهد شد.

### LOD پیشنهادی برای موبایل

LODها باید از مش اصلی با حفظ silhouette، silhouette تجهیزات و deformation نواحی مفصل تولید و در Unity اندازه‌گیری شوند:

- LOD0: نزدیک دوربین؛ سقف 45k triangle.
- LOD1: تقریباً 50% LOD0، حفظ facial silhouette، carrier و props کلیدی.
- LOD2: تقریباً 20% LOD0؛ برای گشت‌های میانی.
- LOD3: تقریباً 5–10% LOD0؛ فقط در فاصلهٔ زیاد، بدون facial blendshape فعال.

LODها تا زمان bake/QA واقعی در Unity، صرفاً هدف طراحی هستند و در Manifest به‌عنوان فایل موجود ثبت نمی‌شوند.

### متریال و پوست

از تکسچرهای پایهٔ Ara به‌عنوان منبع استفاده می‌شود، اما ظاهر نهایی باید با pipeline پروژه هماهنگ شود:

- Skin: Base Color، Normal، Roughness و SSS کنترل‌شده؛ جزئیات ریز با فرکانس مکانی طبیعی.
- Cloth/Gear: الیاف و weave با roughness غیر یکنواخت، edge wear، گل و لکهٔ نمک.
- Hair: بدون transparency overdraw سنگین؛ ابتدا opaque/alpha-clip بررسی شود.
- Eye/teeth: سطح جداگانه با roughness و specular طبیعی، نه پلاستیکی.
- Skin Enhancer فقط در آخرین مرحله و با شدت ظریف استفاده شود؛ منافذ، vellus hair، قرمزی خفیف، لکه‌ها، اسکارهای کوچک و عدم تقارن حفظ شوند. هرگونه airbrush، smoothing یا پوست wax/plastic رد است.
- SSS نباید روی لباس، چرم، چشم یا فلز اعمال شود. فقط slotهای صریح پوست می‌توانند از مسیر موجود CharacterSkinSurfaceAssetBuilder به material variant شناخته‌شده تبدیل شوند.

## اتصال به Runtime فعلی

مسیرهای موجود و مجاز:

- مدل‌های native character در Assets/Resources/Models/Imported/Characters/<ModelKey> توسط FieldModels.Spawn بارگذاری می‌شوند.
- FieldActor.Rig Animator را شناسایی می‌کند، skeleton را به ActorEmbodiment متصل می‌کند و WeaponController موجود را از طریق WeaponR/hand mount متصل می‌کند.
- ابزار CharacterModelPrefabBuilder فقط Prefabهای مفقود را از مدل‌های Humanoid معتبر ایجاد می‌کند؛ Prefab موجود یا source mesh را overwrite نمی‌کند.
- CharacterModelCompatibilityAudit برای Humanoid mapping، SkinnedMeshRenderer، bindposes، bone references، UV، normals/tangents، material slots، importer و bounds در Unity Editor وجود دارد.

ترتیب Promotion پس از تأیید باینری:

1. Source FBX به مسیر archetype خودش در Assets/_Project/Art/Characters/Expansion20/<id>/ Import شود.
2. ModelImporter روی Humanoid / Create From This Model / T-Pose تنظیم شود؛ Unity باید Avatar و .meta را بسازد.
3. Deformation در shoulder، elbow، wrist، hip، knee، ankle، neck و jaw بررسی شود.
4. WeaponR socket، WeaponController attachment و Aim/Reload/Fire clips بررسی شوند.
5. Prefab canonical فقط از طریق CharacterModelPrefabBuilder و پس از explicit confirmation ساخته شود.
6. یک Prefab/Resource reference سازگار با FieldModels.Spawn در مسیر Resources/Models/Imported/Characters ایجاد و تست شود؛ duplicate canonical prefab یا GUID دستی ساخته نشود.
7. Asset در همان archetype/profile فعلی ثبت شود؛ هیچ profile، objective، dialogue، spawn یا AI behavior به‌صورت خودکار عوض نمی‌شود.

## Acceptance Gate

### Source-level (در این Batch قابل اجرا)
- recipe schema و preset pair معتبر؛
- deterministic face seed؛
- FBX binary signature و GLB v2 header/length؛
- GLB skin/weights، joint references، <=4 influence channels و تعداد bones؛
- triangle/material/image/texture dimensions؛
- حداقل 8 animation channel-set در خروجی؛
- SHA-256 باینری‌ها پس از round-trip Git LFS.

### Unity Editor (هنوز باید اجرا شود)
- Avatar valid/human و تمام required humanoid bones؛
- correct root orientation، scale و T-pose؛
- skin deformation و Animator transition/retarget؛
- weapon socket/grip در Rifle Aim/Reload/Fire؛
- skin/SSS، face microdetail، hair and clothing clipping؛
- LOD transitions، memory، draw calls و GPU skinning؛
- EditMode/PlayMode tests و Android Development Build؛
- Android target device profile: CPU/GPU frame time، peak memory و thermal throttling.

### وضعیت دقیق

این فایل طراحی و پروتکل پذیرش را تعریف می‌کند. تا وقتی GitHub Action خروجی باینری را بسازد و LFS read-back موفق شود، تعداد مدل‌های تولیدشده صفر است. حتی پس از عبور Static GLB validation، هیچ مدل به Runtime-approved تبدیل نمی‌شود تا Unity Editor import، visual QA، PlayMode و Android device profiling اجرا و ثبت شوند.

## مجوزها

- Ara 3D Gen code: MIT؛ متن کامل در LICENSE-Ara3DGen-MIT.txt.
- MakeHuman-derived character data: CC0 1.0؛ notice اصلی در ASSETS-LICENSE-MakeHuman-CMU-100STYLE.txt.
- CMU motion data: مجاز برای استفادهٔ تجاری/غیرتجاری؛ فروش مجدد مستقل داده ممنوع و attribution محفوظ.
- 100STYLE: CC BY 4.0؛ attribution به Ian Mason، Sebastian Starke و Taku Komura و پیوند Zenodo در notice حفظ می‌شود.

Original sources و attribution همراه فایل‌ها باقی می‌مانند. منبع ثالث یا مدل با مجوز مبهم به Runtime ارتقا داده نمی‌شود.
