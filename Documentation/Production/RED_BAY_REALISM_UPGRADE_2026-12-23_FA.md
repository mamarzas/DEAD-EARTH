# DEAD-EARTH — Red Bay Realism Upgrade / 2026-12-23

## وضعیت و هدف

این بسته یک art-production pass جدید برای Red Bay است؛ نه یک تغییر در داستان یا یک بازنویسی سیستم مأموریت. هدف، جایگزین‌کردن حس «بلوک‌اوت مکعبی» با معماری ساحلی کاسپین، مصالح فرسوده‌ی PBR، جزئیات محیطی با مقیاس واقعی و افکت‌های کوتاه و کنترل‌شده است.

نسخه‌ی فعلی در این commit شامل ابزار تولید Unity Editor، تعریفات صوتی دقیق، تست‌های منبع و دستورالعمل نصب است. من در این محیط Unity Editor را اجرا نکرده‌ام؛ بنابراین prefabها، PNGهای PBR، خروجی OGG و نتیجه‌ی Android هنوز ادعای ساخته‌شدن یا تست‌شدن ندارند. خروجی‌های باینری هنگام اجرای ابزار در خود پروژه ساخته می‌شوند.

## 1. معماری و ساختمان‌ها

مسیر ابزار: `Assets/Editor/RedBayRealismAssetBuilder.cs`

منوی Unity: **DEAD-EARTH → Production → Build Red Bay Realism Kit**

هشت prefab معماری در مسیر `Assets/Generated/RedBayRealism/Prefabs/Architecture/` ساخته می‌شود:

| شناسه | ساختمان | ویژگی طراحی |
|---|---|---|
| CaspianFisherHouse | خانه‌ی خانوادگی صیاد | گچ نم‌خورده، الوار نمک‌زده، سقف سفالی، درگاه باز و فضای داخلی با میز/اجاق |
| FishingNetShed | انبار تور و قایق | الوار خیس، ورق فلزی موج‌دار، قلاب/سازه‌ی خدماتی |
| QuarantineCheckpointOffice | دفتر ایست بازرسی قرنطینه | بتن نمک‌زده، فریم پنجره‌ی فلزی، سقف تخت و جزئیات خدماتی |
| RelayServiceHut | اتاق خدمات رله‌ی ساحلی | بتن فرسوده، سقف فلزی، رک تجهیزات و میز کنترل |
| FieldClinic | درمانگاه صحرایی | گچ رنگ‌رفته، سقف تخت، تخت معاینه، پرده‌ی حریم و قفسه‌ی تجهیزات |
| ForestRangerShelter | پناهگاه جنگلبان هیرکانی | الوار عمودی، سقف سفالی، تخت و قفسه‌ی داخلی |
| CoastalMaintenanceWarehouse | انبار تعمیرات ساحلی | حجم صنعتی بزرگ، بتن، ورق موج‌دار، هواکش و لوور |
| WaterPumpHouse | موتورخانه‌ی پمپاژ آب | بدنه‌ی بتنی/فلزی، لوله و خروجی تهویه |

چهار ساختمان اولویت‌دارِ قابل ورود، خانه‌ی صیاد، اتاق رله، درمانگاه و پناهگاه جنگلبان هستند. انبار، ایست بازرسی، انبار تور و موتورخانه در این مرحله پوسته/نمای محیطی‌اند؛ نباید به‌عنوان interior نهایی جا زده شوند.

ابزار برای هر ساختمان از دیوارهای قطعه‌بندی‌شده با بازشوی واقعی پنجره، فریم فلزی، شیشه‌ی دودی، کف، فونداسیون، ناودان، لوله‌ی آب باران، کابل/تابلو، سقف شیب‌دار یا تخت و جزئیات داخلی استفاده می‌کند. درهای ورودی در prefab به‌صورت بازشوی قابل عبور ساخته می‌شوند؛ رفتار باز و بسته‌شدن در، انیمیشن و تعامل قفل هنوز مرحله‌ی جداگانه است.

## 2. سطح و متریال PBR

هفت خانواده‌ی سطحی در `Assets/Generated/RedBayRealism/Textures` و `Materials` ساخته می‌شوند:

- SaltPlaster — گچ ساحلی لکه‌دار با رسوب و تغییر رنگ
- WeatheredTimber — چوب خیس و آفتاب‌خورده
- OxideSteel — فولاد اکسیدشده
- SaltConcrete — بتن نمک‌زده
- TerracottaTile — سفال سقفی مات
- WetCanvas — برزنت سنگین و نم‌کشیده
- SmokedGlass — شیشه‌ی دودی و کم‌شفاف

برای هر سطح، Base Color، Normal و Mask (Metallic/Smoothness) با اندازه‌ی 1024×1024 در Editor ساخته می‌شود. متریال‌ها URP/Lit هستند و GPU Instancing فعال می‌شود. خروجی procedural است؛ این pass جایگزین photogrammetry یا texture scan واقعی 4K نیست. برای رسیدن به کیفیت نهایی نزدیک به اسکن واقعی، مرحله‌ی بعد باید textureهای tileable معتبر یا textureهای تولیدشده و بازبینی‌شده را وارد کند.

## 3. 500 جزئیات محیطی، نه 500 particle system

در صورت فعال بودن Terrain ردبی، ابزار یک prefab مستقل با دقیقاً 500 جایگذاری بصری می‌سازد:

| سکتور محیطی | تعداد |
|---|---:|
| ساحل غربی | 110 |
| آبادی/خور صیادی | 90 |
| جنگل هیرکانی | 150 |
| خط‌الرأس کاج | 65 |
| کناره‌های دشت سیلابی/رودخانه | 85 |
| **مجموع** | **500** |

ده خانواده‌ی جزئیات شامل سنگ ساحلی، چوب رانده‌شده، تخته‌ی نم‌خورده، بتن شکسته، کیسه‌ی شن، بشکه‌ی زنگ‌زده، ساقه‌ی نی، شناور ماهیگیری، برزنت پاره و وزنه‌ی تور هستند. توزیع با seed ثابت و در sectorهای 24 متری انجام می‌شود. Meshها بر اساس خانواده و sector ادغام می‌شوند تا 500 GameObject و 500 Renderer مجزا به صحنه اضافه نشود.

جایگذاری‌ها visual-only هستند: collider، NavMesh source، objective trigger، loot state و gameplay cover اضافه نمی‌کنند. ناحیه‌ی مسیر میراثی Chapter 01، خط رودخانه و شعاع نزدیک landmarkهای اصلی از scatter خالی نگه داشته می‌شود. prefab مسیر زیر را دارد:

`Assets/Generated/RedBayRealism/Prefabs/RedBay_500_DetailPass.prefab`

برای تولید این prefab باید Scene فصل اول باز باشد و Terrain ردبی active باشد. اگر Terrain فعال نباشد، ابزار ساختمان‌ها و VFX را می‌سازد و scatter را به‌صورت واضح skip می‌کند.

نصب روی دنیای بازی از منوی جداگانه انجام می‌شود: **DEAD-EARTH → World → Install 500-point Detail Pass into Chapter 01**. این عمل Chapter01 و prefab دنیای Red Bay را ذخیره می‌کند؛ پیش از اجرا باید backup/commit تمیز داشته باشید و پس از آن مسیر objectiveها را دستی بازبینی کنید. نصب دوباره عمداً متوقف می‌شود تا دو نسخه روی هم قرار نگیرند.

## 4. VFX قابل استفاده و محدود

یازده prefab کوچک و مستقل در `Assets/Generated/RedBayRealism/Prefabs/VFX/` آماده‌ی ساخت هستند:

1. RainPuddleImpact
2. ShallowWaterSplash
3. MudFootstepPuff
4. WetLeafGust
5. CoastalDustPuff
6. ConcreteImpactDust
7. MetalImpactSparks
8. RelayElectricalArc
9. GeneratorSteamLeak
10. SignalFlareSmoke
11. WreckDistantSmoke

این افکت‌ها یک بانک authoring محدود هستند، نه 500 سیستم ذره‌ای فعال. هر prefab سقف maxParticles مشخص دارد و one-shotها loop نمی‌شوند. Trigger، pooling و event-binding در runtime هنوز به رخدادهای برخورد، قدم، رله، ژنراتور و flare متصل نشده‌اند؛ تا قبل از آن، این‌ها assetهای آماده‌ی نصب‌اند، نه افکت‌هایی که همه‌جا خودکار اجرا شوند.

## 5. تعداد سلاح‌ها و ساختار صدای هرکدام

در مخزن فعلی **6 WeaponDefinition فعال** وجود دارد:

| شناسه | نوع | داده‌ی فعلی مهم |
|---|---|---|
| K9 | تپانچه‌ی سازمانی | نیمه‌خودکار، خشاب 12 |
| AR4 | تفنگ سازمانی | خودکار، خشاب 30 |
| ViperSMG | SMG | خودکار، خشاب 32 |
| Breach12 | شات‌گان نیمه‌خودکار | خشاب 8 |
| SentinelAR | تفنگ رزمی جایگزین | خودکار، خشاب 30 |
| Longwatch | تفنگ دقیق‌زن | نیمه‌خودکار، خشاب 5 |

دو مدل دیگر در کتابخانه‌ی مدل‌ها هستند، اما WeaponDefinition و unlock قابل بازی ندارند: revolver و sawed-off shotgun. آن‌ها را در شمار سلاح‌های فعال حساب نکرده‌ام و وارد progression نشده‌اند.

فایل prompt pack: `Documentation/Production/WEAPON_AUDIO_PROMPT_PACK_2026-12-23.json`

برای هر یک از 6 سلاح، 6 صدای مجزا تعریف شده؛ در مجموع **36 prompt دقیق**:

- Fire_Close — گزارش شلیک نزدیک و dry
- Fire_Distant — همان شلیک از فاصله با افت فرکانس و بازتاب طبیعی
- Fire_Mechanism — لایه‌ی کوتاه مکانیکی؛ بدون شلیک دوم
- Reload_Manual — دست‌کاری و تعویض خشاب/چرخه‌ی متناسب با همان خانواده
- DryFire — کلیک خالیِ بدون شلیک
- Equip — تماس دست، پارچه/بند و آماده‌شدن سلاح

هر prompt مدت هدف، توصیف اختصاصی صدای همان سلاح، negative prompt و مسیر خروجی دارد. صداها نباید با pitch-shift کردن یک فایل عمومی به‌جای شش هویت صوتی متفاوت ساخته شوند. برای Breach12 صراحتاً صدای pump-action ممنوع است چون asset فعلی نیمه‌خودکار تعریف شده؛ برای Longwatch هم bolt-action فرض نشده است.

### مسیر خروجی صوتی

`Assets/Resources/Audio/DEAD-EARTH_AUDIO/WeaponLibrary/<WeaponId>/<CueName>.ogg`

Runtime حالا از AudioDirector و CharacterAudioEmitter موجود استفاده می‌کند. وقتی Fire_Close یک سلاح موجود باشد، لایه‌های Close / Mechanism / Distant به‌صورت 3D از muzzle پخش می‌شوند؛ Reload_Manual و DryFire هم از مسیر busهای فعلی عبور می‌کنند. اگر Fire_Close یا Reload آن سلاح هنوز موجود نباشد، صدای legacy فعلی به‌عنوان fallback باقی می‌ماند. هیچ entry ساختگی به audio_manifest اضافه نشده است؛ مسیر فقط بعد از تولید واقعی OGG و بررسی decode باید وارد manifest شود.

**فایل صوتی واقعی در این commit تولید نشده است.** promptها و اتصال runtime آماده‌اند، اما برای جلوگیری از ایجاد فایل‌های گم‌شده یا ادعای صدای نساخته، باید WAVهای master ساخته، audition، export به OGG و سپس manifest شوند. خروجی هدف 48 kHz / 24-bit WAV mono و OGG quality 5 است. برای هر شش سلاح blind A/B، تست فاصله/occlusion و 10 شلیک پیاپی لازم است.

## 6. تست و acceptance gates

تست static اضافه‌شده:

`python -m unittest discover -s scripts/tests -p "test_*.py" -v`

پیش از پذیرش نهایی:
- Unity 6000.7.1f1 باید فایل Editor را compile کند و هفت خانواده‌ی PBR را import کند.
- هشت prefab معماری از نظر doorway، collider، پنجره، scale و normals بازبینی شوند.
- scatter روی terrain واقعی نصب شود؛ مسیر legacy و تمام objectiveها/cover/navmesh بدون انسداد باقی بمانند.
- هر 11 VFX در scene test اجرا شوند؛ سقف particle و pooling بررسی شود.
- همه‌ی صداها در coast, forest, indoor concrete, wood/metal occlusion شنیده شوند.
- EditMode/PlayMode، Android IL2CPP، حافظه‌ی texture، draw calls، GPU/CPU و sustained frame-time روی دستگاه واقعی اندازه‌گیری شوند.

این commit تغییر منبع و pipeline را فراهم می‌کند؛ اجرای Unity و QA دستگاه را جایگزین نمی‌کند.
