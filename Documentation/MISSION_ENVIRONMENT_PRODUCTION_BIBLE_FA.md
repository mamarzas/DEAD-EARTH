# DEAD-EARTH | کتاب تولید محیط برای ۱۵ مأموریت

**وضعیت:** مشخصات تولیدی داده‌محور + لایه‌ی بصری Greybox در Runtime  
**پروژه:** Unity 6000.7.1f1، Android، URP، آفلاین و تک‌نفره  
**منبع داده‌ی اصلی:** `Assets/Resources/Campaign/MissionEnvironmentLayouts.json`  
**لوت:** `Assets/Resources/Campaign/LootPlacementCatalog.json`

---

## ۱. هدف این سیستم

این سند قرار نیست صرفاً فهرست درخت و جعبه باشد. هر منطقه باید از روی معماری، آثار استفاده، تجهیزات، وضعیت تخریب، مسیرهای خدماتی و لوت، تاریخچه‌ی خودش را تعریف کند. بازیکن باید بتواند بدون توضیح مستقیم بفهمد چه کسانی اینجا زندگی یا کار می‌کرده‌اند، چه چیزی خراب شده، چه کسی اخیراً از محل عبور کرده و چرا یک وسیله در آن نقطه قرار دارد.

این لایه برای تمام ۱۵ مأموریت طراحی شده و شامل موارد زیر است:

- **۳۳ خانواده‌ی ساختمان** با ابعاد واقعی، تعداد طبقات، نمای معماری، سقف، برنامه‌ی اتاق‌ها و جزئیات شاخص.
- **۱۲ خانواده‌ی وسیله‌ی نقلیه** با ابعاد، نقش، حالت‌های فرسودگی و وضعیت صریح غیرقابل‌رانندگی.
- **۳۲ خانواده‌ی Prop** برای زیرساخت، تدارکات، زندگی انسانی، درگیری، تخریب و شواهد.
- **۱۵ مأموریت و ۷۵ منطقه‌ی نام‌گذاری‌شده** با نقش پیمایش، نقش تاکتیکی، هدف روایی، نور، صدا و مسیرهای ارتباطی.
- **۱۰۱ جای‌گذاری ساختمان، ۷۵ جای‌گذاری خودرو و ۸۲۵ جای‌گذاری جزئیات محیطی** در طرح داده.
- **۷ archetype لوت و ۵۷ pickup پایدار** که از مسیر Inventory و Save موجود استفاده می‌کنند.

این اعداد تعداد ورودی‌های طراحی هستند، نه ادعای وجود ۱۰۱ ساختمان هنری نهایی یا ۸۲۵ مدل مستقل. مدل‌های نهایی، prefabهای قابل ورود و QA تصویری هنوز مرحله‌ی تولید جداگانه دارند.

## ۲. قرارداد معماری و مقیاس

### ۲.۱ مختصات

- مختصات هر منطقه در فایل محیط به شکل نرمال‌شده‌ی `u/v` است.
- `u=0` غرب و `u=1` شرق است.
- `v=0` ابتدای مسیر/جنوب و `v=1` انتهای مسیر/شمال است.
- ابعاد ساختمان و خودرو بر حسب متر واقعی‌اند؛ **هیچ سازه‌ای نباید با کش‌آمدن نقشه بزرگ یا کوچک شود**.
- ۱۴ مأموریت بعد از 01-01 از `MissionWorldProfiles` ابعاد جهان را می‌گیرند.
- مأموریت 01-01 عمداً از مختصات و ابعاد Runtime قدیمی خود استفاده می‌کند؛ محیط جدید برای آن به محدوده‌ی 36×288 متر نگاشت می‌شود تا محل بازیکن، هدف‌ها و outpost فعلی جابه‌جا نشوند.

### ۲.۲ خانواده‌های معماری

هر ساختمان یک شناسه‌ی پایدار، footprint، ارتفاع، تعداد طبقه، نوع سقف، خانواده‌ی نما، room plan و signature detail دارد. خانواده‌ها از کلبه‌ی ماهیگیری و جنگلبانی تا پادگان، تعمیرگاه، آرشیو زیرزمینی، آزمایشگاه، مرکز فرماندهی، رادار، تأسیسات برق/خنک‌کننده و محفظه‌ی نهایی را پوشش می‌دهند.

اتاق‌ها فقط اسم تزئینی نیستند. هر room plan باید در مرحله‌ی ساخت prefab به در، پنجره، راهرو، مبلمان، تجهیزات تخصصی، چراغ، تابلو و مسیر خدماتی تبدیل شود. برای نمونه:
- **آمبولانس/ایستگاه امداد:** triage bay، تجهیزات امداد، برانکارد، کمد پزشکی و آثار تخلیه.
- **رله مخابراتی:** radio bench، battery cupboard، cable entry، patch panel و گزارش تعمیر.
- **آرشیو:** airlock، data stack، cooling plant، قفسه‌ی اسناد فیزیکی و ایستگاه اسکن.
- **آزمایشگاه:** decontamination، sample store، analysis suite، observation gallery و اتاق امن شاهد.
- **مرکز فرماندهی:** operations floor، briefing room، command office، basement records و مسیر خروج.
- **هسته:** power distribution، signal alignment، coolant loop، maintenance gallery و core chamber.

### ۲.۳ وضعیت عملکردی فعلی

| قابلیت | وضعیت فعلی |
|---|---|
| خواندن layout هر ۱۵ مأموریت | پیاده‌سازی شده در کد |
| ساخت silhouetteهای محیطی از داده | پیاده‌سازی شده؛ یک Mesh ترکیبی برای هر مأموریت |
| جای‌گذاری deterministic جزئیات | پیاده‌سازی شده؛ seed از missionId و zoneId |
| بودجه‌ی تعداد آبجکت و سقف vertex | در داده تعریف و در Runtime کنترل شده |
| collision دیوارهای ساختمان و خودروهای ثابت | فعال؛ یک MeshCollider ترکیبی و یک منبع NavMesh برای هر مأموریت |
| ورود واقعی به ساختمان و اتاق‌ها | هنوز پیاده‌سازی نشده؛ room plan آماده‌ی تولید prefab است |
| خودروهای قابل رانندگی/تعامل | هنوز پیاده‌سازی نشده؛ فقط silhouette محیطی |
| درهای کاربردی، آسانسور، پله و اتصال NavMesh طبقات | نیازمند مرحله‌ی prefab و QA |
| LOD، occlusion، متریال نهایی و نورپردازی نهایی | نیازمند تولید هنری و پروفایل Android |

این تفکیک عمدی است. یک مکعب بدون collision را نباید «ساختمان قابل ورود» نامید؛ همین‌طور یک شکل خودرو نباید به‌عنوان وسیله‌ی قابل رانندگی معرفی شود.

## ۳. قواعد طراحی منطقه

هر Zone در JSON این اطلاعات را دارد:

1. شناسه‌ی یکتا و عنوان فارسی.
2. مرکز نرمال‌شده و شعاع محدوده.
3. تراکم کم/متوسط/زیاد.
4. نقش مسیر و نقش تاکتیکی.
5. یک beat روایی مستقل.
6. سازه‌ها با وضعیت، زاویه، قصد دسترسی و room plan.
7. خودروها با وضعیت فرسودگی و نقش محیطی.
8. گروه‌های prop با تعداد، الگوی پراکندگی، شعاع و توضیح جای‌گذاری.
9. آثار زندگی انسانی و آثار درگیری.
10. سیستم‌های برق/آب/مخابرات یا تعمیرات.
11. پروفایل نور و صدای محیط.
12. اتصال به مسیر اصلی، مسیر خدماتی، flank یا خروج.

### قانون تراکم

- ساختمان مهم باید حیاط، مسیر ورود، فضای خدماتی و فضای تنفس بصری داشته باشد.
- تراکم زیاد فقط در محوطه‌ی عملیاتی/صنعتی/پادگان مجاز است.
- مناطق طبیعی باید پوشش گیاهی و خط دید را بسازند، نه اینکه با ساختمان پُر شوند.
- لوت از منطق مکان پیروی می‌کند؛ آمبولانس برای دارو، تعمیرگاه برای ابزار و قطعات، آرشیو برای سند و خانه برای آثار شخصی.
- لوت حیاتی برای اتمام مأموریت نیست؛ همه‌ی pickupها اختیاری‌اند.
- شواهد مهم باید با منبع مستقل دیگری قابل cross-check باشند؛ Echo Trace حقیقت قطعی تولید نمی‌کند.

---

## ۴. نقشه‌ی تولید هر مأموریت

### 01-01 | ساحل فرود

**هویت محیط:** Arrival geography and human-scale civilian traces before the first organized threat.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| ساحل برخورد و پراکندگی | arrival_exposure / long_sightline | Coastal rescue station، Shore guard post | Rescue ambulance | supply_pallet×5، torn_clothing×3، rubble_pile×3؛ half-buried suitcase؛ salt-stained family photograph؛ torn evacuation wristband |
| محله ماهیگیری | optional_exploration / low_risk_search | Coastal fishing store | Coastal utility pickup | supply_pallet×5، supply_pallet×3، paper_file_stack×3؛ fish auction slate؛ wet wool coat؛ handwritten berth list |
| پست کنترل ساحل | guarded_approach / checkpoint | Shore guard post | Military patrol 4x4 | road_barrier×5، sandbag_stack×3، portable_radio×3؛ shift roster؛ uncollected tea flask؛ salt-faded warning board |
| میدان لاشه و تخلیه | cover_traversal / broken_sightlines | Fisher cottage | Mobile generator trailer | fuel_drum×5، broken_window_frame×3، rubble_pile×3؛ drag marks in wet sand؛ opened cargo tie؛ burned dispatch tag |
| کلبه رله ساحلی | mission_objective / controlled_access | Communications relay shelter | Communications service van | battery_rack×5، cable_reel×3، portable_radio×3؛ operator shift card؛ battery replacement note؛ cut coaxial lead |

**ساحل برخورد و پراکندگی:** Ajax reaches the shore among abandoned evacuation equipment.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، optional_flank.

**محله ماهیگیری:** A local fishing record contradicts the official evacuation summary.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، service_route.

**پست کنترل ساحل:** The first organized military presence appears beside a civilian rescue route.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، service_route.

**میدان لاشه و تخلیه:** The wreckage reveals that some equipment was moved after the evacuation.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، service_route.

**کلبه رله ساحلی:** A damaged relay stores a fragment of the first disputed transmission.  
- سامانه‌ها: power feed، cable route، service access.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 01-02 | جنگل مه‌آلود

**هویت محیط:** Forest search lanes, radio-control evidence and a witness rescue with optional risk.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| لبه جنگل و مسیر جنگلبانی | approach_lane / concealed_flank | Forest ranger hut | Forest service utility truck | workbench×5، tool_chest×3، torn_clothing×3؛ fresh boot prints؛ wet forestry permit؛ unlit hand lantern |
| محوطه جنگلبانی | optional_search / low_risk_search | Forest ranger hut | Coastal utility pickup | folding_bed×5، mess_table×3، family_photo×3؛ half-written weather note؛ muddy boots؛ unwashed enamel cup |
| کلبه مخابراتی و مختل‌ساز | objective_compound / multi_entry | Communications relay shelter، Forest ranger hut | Communications service van | antenna_panel×5، battery_rack×3، cable_reel×3؛ signal calibration sheet؛ replacement fuse log؛ recently cut branch screen |
| پاک‌سازیگاه نگهداری شاهد | rescue_encounter / guarded_rescue | Temporary prisoner shelter | Military patrol 4x4 | folding_bed×5، canteen_tray×3، portable_radio×3؛ numbered blanket؛ water ration tally؛ scratched day count |
| پناهگاه فرعی و مسیر مخفی | optional_detour / high_risk_reward | Mountain rescue shelter | Forest service utility truck | ammo_crate×5، tool_chest×3، paper_file_stack×3؛ cached spare key؛ hand-drawn footpath؛ unclaimed personal effects |

**لبه جنگل و مسیر جنگلبانی:** Fresh tire ruts show that the ranger track is still being used.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، optional_flank.

**محوطه جنگلبانی:** The hut contains a recent meal but no sign of a formal evacuation.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، service_route.

**کلبه مخابراتی و مختل‌ساز:** The jammer is maintained by a rotating crew, not abandoned equipment.  
- سامانه‌ها: power feed، cable route، service access.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، service_route.

**پاک‌سازیگاه نگهداری شاهد:** A witness was held in a temporary shelter built from forestry supplies.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، service_route.

**پناهگاه فرعی و مسیر مخفی:** A concealed maintenance cache links the forest operation to the relay crew.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 01-03 | فرار از جنگل

**هویت محیط:** A descending river escape with a readable exposed bank, service route and extraction shelf.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| لبه بالادست رودخانه | escape_route / exposed_crossing | Mountain rescue shelter، Coastal rescue station | Forest service utility truck | medical_stretcher×5، torn_clothing×3، rubble_pile×3؛ dragged rescue blanket؛ snapped rope؛ muddy boot trail |
| ایستگاه خدمات آب | optional_service_route / mechanical_puzzle | Coolant pump room | Mobile generator trailer | water_pipe_bundle×5، coolant_valve×3، tool_chest×3؛ pressure log؛ valve wheel grease mark؛ maintenance key hook |
| غار و تونل زهکشی | side_path / tight_visibility | Sea tunnel access building، Coastal rescue station | Industrial forklift | warning_beacon×5، cable_reel×3، paper_file_stack×3؛ miner's chalk arrows؛ sealed service envelope؛ waterline stain |
| پل خدماتی و سکوی استخراج | combat_transition / crossfire | Shore guard post | Military patrol 4x4 | road_barrier×5، sandbag_stack×3، spent_casings×3؛ abandoned signal flag؛ broken bridge inspection plate؛ fresh cartridge trail |
| کناره تخلیه و امداد | extraction / last_safe_pocket | Coastal rescue station | Rescue ambulance | medical_stretcher×5، medical_cabinet×3، evidence_case×3؛ stretcher strap cut cleanly؛ empty saline pouch؛ unopened witness tag |

**لبه بالادست رودخانه:** The river corridor carries signs of a hurried extraction.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، optional_flank.

**ایستگاه خدمات آب:** The pump station was shut down manually after a pressure alarm.  
- سامانه‌ها: fluid loop، pressure monitoring، maintenance isolation.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، service_route.

**غار و تونل زهکشی:** A service alcove contains evidence omitted from the extraction report.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، service_route.

**پل خدماتی و سکوی استخراج:** A damaged crossing forces a choice between speed and protected cover.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، service_route.

**کناره تخلیه و امداد:** The extraction bank preserves the final traces of the witness transfer.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `humid_caspian_diffuse` / `wet_forest_water_wind`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 02-01 | خط مه

**هویت محیط:** A mountain reconnaissance loop where skyline exposure and weather shape route choice.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| مسیر صعود خط‌الرأس | approach_lane / contour_stealth | Mountain rescue shelter، Mountain weather station | Mountain utility crawler | field_periscope×5، warning_beacon×3، supply_pallet×3؛ wind-bent route marker؛ frozen boot print؛ rescue flare wrapper |
| ایستگاه هواشناسی | primary_objective / technical_infiltration | Mountain weather station | Mobile generator trailer | battery_rack×5، portable_radio×3، paper_file_stack×3؛ wind chart correction؛ instrument calibration slip؛ uncollected meal tray |
| برج دیده‌بانی | high_ground / long_sightline | Shore guard post، Mountain weather station | Military patrol 4x4 | field_periscope×5، sandbag_stack×3، spent_casings×3؛ range card؛ spent flare cap؛ shift handover note |
| پناهگاه امداد کوهستان | safe_pocket / recovery | Mountain rescue shelter | Rescue ambulance | medical_cabinet×5، folding_bed×3، canteen_tray×3؛ blanket folded around a radio؛ unopened ration؛ pencil-marked casualty count |
| انبار پنهان یال | optional_detour / high_risk_reward | Forest ranger hut | Forest service utility truck | ammo_crate×5، tool_chest×3، paper_file_stack×3؛ camouflaged latch؛ old trail permit؛ scope lens cloth |

**مسیر صعود خط‌الرأس:** Wind exposure and sparse cover make the lower trail a deliberate risk.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، optional_flank.

**ایستگاه هواشناسی:** The station's log contains a weather timestamp inconsistent with the official report.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**برج دیده‌بانی:** The lookout provides a partial view of patrol movement, not omniscient coverage.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**پناهگاه امداد کوهستان:** A rescue shelter was used after the weather station was officially closed.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**انبار پنهان یال:** A difficult contour path reaches a cache with a unique observation record.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 02-02 | کاروان خاموش

**هویت محیط:** A convoy corridor with observation, bridge chokepoint, logistics evidence and prisoner rescue.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| مسیر مشاهده کاروان | recon_lane / long_sightline | Convoy checkpoint، Shore guard post | Military transport truck | road_barrier×5، field_periscope×3، supply_pallet×3؛ tire pressure chalk؛ dispatch time card؛ abandoned thermos |
| پل سنگی و کنترل عبور | chokepoint / crossfire | Shore guard post | Armored patrol vehicle | sandbag_stack×5، wire_coil×3، spent_casings×3؛ bridge load notice؛ fresh weld seam؛ broken radio earpiece |
| تعمیرگاه و توقف کاروان | logistics_hub / cover_and_resupply | Truck repair bay، Shore guard post | Military transport truck | workbench×5، supply_pallet×3، fuel_drum×3؛ unmatched wheel serial؛ oil-stained job card؛ open tool drawer |
| محل نگهداری اسرا | rescue_objective / guarded_rescue | Temporary prisoner shelter | Secure prisoner transport | folding_bed×5، personal_locker×3، canteen_tray×3؛ transfer tally؛ child-sized sleeve؛ scratched name initials |
| مسیر موازی جنگلی | stealth_bypass / concealed_flank | Forest ranger hut | Coastal utility pickup | cable_reel×5، torn_clothing×3، paper_file_stack×3؛ hidden wheel chock؛ fresh branch cuts؛ damp vehicle checklist |

**مسیر مشاهده کاروان:** The player can read the convoy's composition before committing to an engagement.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، optional_flank.

**پل سنگی و کنترل عبور:** The bridge inspection book shows the convoy did not follow its declared route.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**تعمیرگاه و توقف کاروان:** The repair bay contains parts removed from a vehicle that is absent from the manifest.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**محل نگهداری اسرا:** The prisoner transport ledger treats people as cargo entries.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**مسیر موازی جنگلی:** A narrow parallel route allows the player to bypass the road without skipping the evidence.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 02-03 | ایستگاه تکرارگر

**هویت محیط:** A dispersed communications compound with three distinct infiltration routes.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| دروازه و نگهبانی رله | guarded_entry / checkpoint | Convoy checkpoint، Communications relay shelter | Military patrol 4x4 | road_barrier×5، portable_radio×3، sandbag_stack×3؛ gate pass stub؛ watch rotation card؛ damaged access reader |
| کانال کابل و مسیر خدماتی | service_route / low_profile_infiltration | Relay control hut | Mobile generator trailer | cable_reel×5، junction_box×3، water_pipe_bundle×3؛ numbered cable tags؛ fresh splice tape؛ maintenance chalk marks |
| تراس آنتن‌ها | high_ground / exposed_approach | Relay control hut، Communications relay shelter | Communications service van | antenna_panel×5، battery_rack×3، warning_beacon×3؛ dish alignment card؛ corroded ladder rung؛ weathered safety harness |
| پناهگاه کنترل مرکزی | objective_compound / technical_infiltration | Relay control hut | Communications service van | server_rack×5، portable_radio×3، paper_file_stack×3؛ revocation printout؛ operator's cold tea؛ fan replacement tag |
| انبار خدماتی یال | optional_cache / high_risk_reward | Mountain rescue shelter | Forest service utility truck | battery_rack×5، tool_chest×3، ammo_crate×3؛ spare access card؛ inventory discrepancy؛ storm-damaged cable guard |

**دروازه و نگهبانی رله:** The gate log records a maintenance crew that officially never arrived.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، optional_flank.

**کانال کابل و مسیر خدماتی:** Cable labels expose the relay's hidden connection to another site.  
- سامانه‌ها: power feed، cable route، service access.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**تراس آنتن‌ها:** Multiple antenna platforms create broken sightlines and meaningful vertical exposure.  
- سامانه‌ها: power feed، cable route، service access.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**پناهگاه کنترل مرکزی:** The control hut contains a certificate revocation request, not just a radio log.  
- سامانه‌ها: power feed، cable route، service access.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**انبار خدماتی یال:** A narrow ridge service path reaches the battery reserve and a hidden access card.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 03-01 | حریم سیاه

**هویت محیط:** A layered perimeter where service access, vehicle gate and garrison life are spatially distinct.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| کمربند امنیتی بیرونی | outer_security / long_sightline | Blacksite gatehouse، Guard barracks | Armored patrol vehicle | wire_coil×5، field_periscope×3، warning_beacon×3؛ camera maintenance sticker؛ faded sector number؛ recently replaced fence ties |
| دروازه خودروها | primary_gate / high_alert | Blacksite gatehouse | Military transport truck | road_barrier×5، sandbag_stack×3، portable_radio×3؛ vehicle inspection sheet؛ sealed visitor badge؛ damaged barrier motor |
| تونل خدماتی پایین‌دست | service_infiltration / tight_visibility | Industrial maintenance bay، Guard barracks | Industrial forklift | junction_box×5، water_pipe_bundle×3، rubble_pile×3؛ numbered conduit tags؛ emergency torch bracket؛ maintenance shift note |
| محوطه پادگان | human_activity / mixed_cover | Guard barracks | Military patrol 4x4 | folding_bed×5، personal_locker×3، mess_table×3؛ unopened family letter؛ two empty bunk frames؛ canteen tray still wet |
| محوطه تعمیرات و پشتیبانی | optional_route / cover_and_resupply | Truck repair bay | Communications service van | tool_chest×5، fuel_drum×3، supply_pallet×3؛ cut padlock؛ parts requisition؛ fresh hydraulic stain |

**کمربند امنیتی بیرونی:** The perimeter is layered; dead ground and patrol gaps can be read from cover.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، optional_flank.

**دروازه خودروها:** The gate records show two different authorization chains for the same convoy.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**تونل خدماتی پایین‌دست:** The service route carries power and data conduits into the compound.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**محوطه پادگان:** Personal effects reveal that the garrison received evacuation orders in stages.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، service_route.

**محوطه تعمیرات و پشتیبانی:** The maintenance yard provides a route behind the security wall.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `overcast_ridge` / `wind_ridge_radio_static`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 03-02 | آرشیو خاکستر

**هویت محیط:** A four-level evidence complex whose physical and digital records require cross-checking.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| پذیرش و امنیت | intake / controlled_access | Blacksite gatehouse، Evidence transfer vault | Industrial forklift | personal_locker×5، portable_radio×3، paper_file_stack×3؛ visitor badge fragment؛ manual override key tag؛ unclaimed staff mug |
| آرشیو دیجیتال | data_archive / technical_puzzle | Underground archive hall | Mobile generator trailer | server_rack×5، battery_rack×3، warning_beacon×3؛ rack migration label؛ cooling filter date؛ uncommitted checksum note |
| آرشیو اسناد فیزیکی | physical_archive / search_and_infer | Evidence transfer vault | Industrial forklift | paper_file_stack×5، evidence_case×3، supply_pallet×3؛ burned folder edge؛ manual index card؛ sealed analog tape |
| بایگانی صوتی | optional_evidence / quiet_investigation | Evidence transfer vault | Communications service van | portable_radio×5، server_rack×3، family_photo×3؛ microcassette sleeve؛ voice-room sign-in؛ damaged playback belt |
| مرکز انتقال شواهد | exit_route / vertical_transition | Industrial maintenance bay | Industrial forklift | cable_reel×5، junction_box×3، warning_beacon×3؛ lift service tag؛ fire door inspection؛ emergency lighting test |

**پذیرش و امنیت:** The visitor log separates physical entry from data-room authorization.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، optional_flank.

**آرشیو دیجیتال:** The server records and the paper archive disagree on one transfer identifier.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**آرشیو اسناد فیزیکی:** Paper evidence preserves handwriting and chain-of-custody details absent from the digital copy.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**بایگانی صوتی:** A voice recording can only be interpreted alongside its physical timestamp and log.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**مرکز انتقال شواهد:** The transfer spine links all four levels and preserves a route back to the security floor.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 03-03 | شاهد

**هویت محیط:** A compact laboratory with humane staff traces, protected witness space and a contested exit.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| پذیرش و کنترل ورودی | controlled_entry / security_screen | Isolation laboratory، Protected witness suite | Rescue ambulance | medical_cabinet×5، warning_beacon×3، paper_file_stack×3؛ decontamination checklist؛ staff access card؛ unclaimed lunch container |
| نگهداری نمونه‌ها | evidence_zone / careful_search | Isolation laboratory | Mobile generator trailer | server_rack×5، battery_rack×3، evidence_case×3؛ specimen freezer log؛ broken vial tray؛ temperature alarm note |
| آزمایشگاه اصلی | primary_objective / multi_room | Isolation laboratory، Protected witness suite | Communications service van | workbench×5، tool_chest×3، paper_file_stack×3؛ annotated test protocol؛ calibration slide؛ coffee ring on a lab report |
| اتاق حفاظت شاهد | rescue_objective / human_choice | Protected witness suite | Rescue ambulance | folding_bed×5، family_photo×3، canteen_tray×3؛ folded child's drawing؛ half-finished note؛ privacy screen pulled aside |
| سکوی تخلیه | extraction / exposed_exit | Coastal rescue station | Rescue ambulance | medical_stretcher×5، supply_pallet×3، torn_clothing×3؛ unused evacuation blanket؛ fuel receipt؛ handwritten passenger count |

**پذیرش و کنترل ورودی:** The lab's intake records show a sample transfer after the declared shutdown.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، optional_flank.

**نگهداری نمونه‌ها:** Sample labels carry two incompatible project codes that must not be conflated.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**آزمایشگاه اصلی:** The analysis room explains the protocol's limits without turning Echo Trace into certainty.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**اتاق حفاظت شاهد:** The protected room contains ordinary personal belongings, not only mission equipment.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**سکوی تخلیه:** The evacuation apron is functional but shows the staff left under pressure.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 04-01 | فرمان شکسته

**هویت محیط:** A command campus that makes order authentication a spatial investigation.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| حیاط بیرونی فرماندهی | outer_approach / cover_layers | Blacksite gatehouse، Command communications annex | Armored patrol vehicle | road_barrier×5، field_periscope×3، wire_coil×3؛ duty board wiped clean؛ damaged floodlight؛ fresh vehicle turn marks |
| ساختمان فرماندهی | primary_investigation / multi_level | Command headquarters | Military patrol 4x4 | server_rack×5، paper_file_stack×3، portable_radio×3؛ voice recorder reel؛ signature token tray؛ annotated operations map |
| ضمیمه مخابرات | signal_route / technical_infiltration | Command communications annex | Communications service van | antenna_panel×5، battery_rack×3، junction_box×3؛ line patch schedule؛ crypto operator note؛ headset left off-hook |
| ضمیمه بایگانی | evidence_route / quiet_search | Evidence transfer vault | Industrial forklift | paper_file_stack×5، evidence_case×3، personal_locker×3؛ order amendment ledger؛ ink stamp pad؛ unopened courier envelope |
| خروجی پشتی و پناهگاه | escape_route / contested_exit | Mountain rescue shelter | Military patrol 4x4 | sandbag_stack×5، medical_cabinet×3، torn_clothing×3؛ emergency route card؛ spent signal flare؛ crew photograph |

**حیاط بیرونی فرماندهی:** The courtyard permits observation of the command campus before entering the main building.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، optional_flank.

**ساختمان فرماندهی:** The command room preserves three independent sources for authenticating orders.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**ضمیمه مخابرات:** The annex contains the transmission metadata needed to compare a live voice with its digital signature.  
- سامانه‌ها: power feed، cable route، service access.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**ضمیمه بایگانی:** The records annex contains the paper order register and the revision history.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**خروجی پشتی و پناهگاه:** The rear route makes the command decision physically consequential.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 04-02 | سیگنال سایه

**هویت محیط:** A radar valley where the hidden transmitter is found by following physical infrastructure.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| یال غربی و دیده‌بانی | recon_high_ground / long_sightline | Mountain weather station، Relay control hut | Mountain utility crawler | field_periscope×5، warning_beacon×3، portable_radio×3؛ wind-scoured survey stake؛ range correction card؛ damaged headset |
| میدان دیش‌های راداری | radar_compound / exposed_crossing | Radar control station | Communications service van | antenna_panel×5، battery_rack×3، cable_reel×3؛ dish service log؛ corroded access ladder؛ calibration marker |
| مسیر دره و کابل | concealed_route / tight_visibility | Industrial maintenance bay، Relay control hut | Mobile generator trailer | water_pipe_bundle×5، junction_box×3، rubble_pile×3؛ fresh cable tie؛ maintenance chalk arrow؛ mud trapped in cable guard |
| فرستنده مخفی | secret_objective / high_risk_reward | Relay control hut | Communications service van | server_rack×5، antenna_panel×3، battery_rack×3؛ concealed service hatch؛ recent soldering iron mark؛ unregistered signal schedule |
| پناهگاه نگهداری گروگان | rescue_objective / guarded_rescue | Remote holding shelter | Secure prisoner transport | folding_bed×5، canteen_tray×3، personal_locker×3؛ torn personal photograph؛ water ration tally؛ scratched initials |

**یال غربی و دیده‌بانی:** The ridge reveals only the visible radar field; the hidden transmitter remains masked by terrain.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، optional_flank.

**میدان دیش‌های راداری:** The radar installations are separated by service tracks and local blind spots.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**مسیر دره و کابل:** Following the cable path is slower but avoids the main radar sightline.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**فرستنده مخفی:** The concealed transmitter is found through physical cable evidence, not a map marker.  
- سامانه‌ها: power feed، cable route، service access.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**پناهگاه نگهداری گروگان:** The holding shelter contains traces of coercion and an incomplete transfer order.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 04-03 | دادگاه کرو

**هویت محیط:** A coastal fortress with human-scale interiors, multiple approaches and a sea escape.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| مسیر ساحلی دژ | coastal_approach / exposed_approach | Shore guard post، Sea tunnel access building | Coastal patrol boat | road_barrier×5، field_periscope×3، wire_coil×3؛ salt-corroded mooring tag؛ coastal watch note؛ abandoned flare tin |
| دیوار و برجک بیرونی | fortification_belt / multiple_entries | Coastal fortress keep | Armored patrol vehicle | sandbag_stack×5، spent_casings×3، warning_beacon×3؛ stone repair patch؛ watch roster؛ damaged signal flag |
| ساختمان فرماندهی کرو | primary_confrontation / vertical_combat | Coastal fortress keep، Sea tunnel access building | Military patrol 4x4 | paper_file_stack×5، portable_radio×3، personal_locker×3؛ private order envelope؛ family photograph؛ sealed key cabinet |
| حیاط پادگان | garrison_activity / mixed_cover | Guard barracks | Military transport truck | folding_bed×5، mess_table×3، ammo_crate×3؛ canteen tray؛ unopened letter؛ bunk label |
| تونل فرار دریایی | escape_route / narrow_traversal | Sea tunnel access building | Coastal patrol boat | water_pipe_bundle×5، warning_beacon×3، cable_reel×3؛ tide record؛ emergency pump test؛ fresh rope abrasion |

**مسیر ساحلی دژ:** The sea-facing route exposes the fortress silhouette while keeping the main gate under cover.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، optional_flank.

**دیوار و برجک بیرونی:** The wall has a service breach and a controlled vehicle entrance, each with a different risk.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**ساختمان فرماندهی کرو:** The keep separates public command spaces from private records and the sea stair.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**حیاط پادگان:** The garrison's domestic traces humanize the soldiers without excusing their actions.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**تونل فرار دریایی:** The sea tunnel gives Crow a plausible exit and a readable pursuit route.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 05-01 | نزول به هسته

**هویت محیط:** A five-level industrial descent organized by power, signal, cooling, maintenance and core.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| توزیع برق | subsystem_one / industrial_hazard | Power distribution hall، Industrial maintenance bay | Mobile generator trailer | battery_rack×5، junction_box×3، warning_beacon×3؛ switchgear inspection card؛ burned fuse label؛ lockout tag |
| هم‌ترازی سیگنال | subsystem_two / technical_puzzle | Signal alignment chamber | Communications service van | antenna_panel×5، server_rack×3، cable_reel×3؛ phase alignment strip؛ shielding seam؛ calibration log |
| حلقه خنک‌سازی | subsystem_three / environmental_hazard | Coolant pump room، Industrial maintenance bay | Industrial forklift | coolant_valve×5، water_pipe_bundle×3، warning_beacon×3؛ condensation trail؛ pressure alarm printout؛ manual valve key |
| گالری تعمیرات | service_loop / resource_management | Industrial maintenance bay | Industrial forklift | tool_chest×5، workbench×3، supply_pallet×3؛ parts requisition؛ grease pencil diagram؛ shift meal container |
| محفظه هسته | core_objective / vertical_exposure | Central core chamber | Mobile generator trailer | warning_beacon×5، battery_rack×3، evidence_case×3؛ thermal warning plate؛ manual override seal؛ unclaimed operator badge |

**توزیع برق:** The power floor exposes the dependency chain before the player reaches the core.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، optional_flank.

**هم‌ترازی سیگنال:** The signal layer contains independent alignment controls, not a single master switch.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**حلقه خنک‌سازی:** The coolant loop shows pressure loss and physical maintenance history.  
- سامانه‌ها: fluid loop، pressure monitoring، maintenance isolation.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**گالری تعمیرات:** The maintenance floor links all subsystems and offers a costly return route.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**محفظه هسته:** The central chamber makes the scale of the system visible without hiding the manual shutdown path.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 05-02 | آخرین مخابره

**هویت محیط:** A transmission campus with independent relay nodes, upload shelter and a defensible team line.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| محوطه بیرونی مرکز مخابره | outer_approach / guarded_entry | Blacksite gatehouse، Protected upload shelter | Armored patrol vehicle | road_barrier×5، wire_coil×3، field_periscope×3؛ shift board؛ floodlight test card؛ fresh tire tracks |
| دکل اصلی مخابره | primary_relay / vertical_traversal | Relay control hut | Communications service van | antenna_panel×5، cable_reel×3، warning_beacon×3؛ mast inspection tag؛ corroded rung؛ alignment compass note |
| گره‌های رله مستقل | multi_node_objective / route_choice | Communications relay shelter، Protected upload shelter | Mobile generator trailer | battery_rack×5، junction_box×3، portable_radio×3؛ node identity card؛ battery swap record؛ cable splice label |
| پناهگاه آپلود داده | upload_objective / hold_position | Protected upload shelter | Communications service van | server_rack×5، battery_rack×3، paper_file_stack×3؛ sealed drive case؛ checksum printout؛ team bunk assignment |
| خط دفاع و محل تجمع تیم | final_defense / layered_cover | Guard barracks | Military transport truck | sandbag_stack×5، ammo_crate×3، medical_stretcher×3؛ spent casing cluster؛ field ration wrapper؛ damaged squad radio |

**محوطه بیرونی مرکز مخابره:** The perimeter exposes independent power feeds and the defense line.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، optional_flank.

**دکل اصلی مخابره:** The primary mast is a visible landmark but does not contain every transmission route.  
- سامانه‌ها: power feed، cable route، service access.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**گره‌های رله مستقل:** Each relay node has its own service approach and a different local defense pattern.  
- سامانه‌ها: power feed، cable route، service access.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**پناهگاه آپلود داده:** The upload shelter contains a checksum copy and the team's emergency fallback channel.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**خط دفاع و محل تجمع تیم:** The final defense line is built from field expedients and service vehicles, not a fortress wall.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، extraction_or_cache.

### 05-03 | آخرین سیگنال

**هویت محیط:** A focused final chamber with three distinct decision stations and an unmistakable extraction route.

| منطقه | نقش پیمایش / تاکتیک | سازه‌های شاخص | خودروها | جزئیات و آثار انسانی |
|---|---|---|---|---|
| آستانه محفظه نهایی | entry_threshold / controlled_access | Final protocol chamber، Emergency shutdown gantry | Industrial forklift | warning_beacon×5، junction_box×3، evidence_case×3؛ protocol seal fragment؛ emergency route stencil؛ inspection signature plate |
| ایستگاه تصمیم نخست | decision_station / close_readability | Final protocol chamber | Mobile generator trailer | server_rack×5، paper_file_stack×3، warning_beacon×3؛ public release key؛ record integrity card؛ sealed witness note |
| ایستگاه تصمیم دوم | decision_station / close_readability | Final protocol chamber، Emergency shutdown gantry | Communications service van | medical_cabinet×5، family_photo×3، evidence_case×3؛ staff consent ledger؛ personal effects envelope؛ medical status card |
| ایستگاه تصمیم سوم | decision_station / close_readability | Emergency shutdown gantry | Industrial forklift | coolant_valve×5، battery_rack×3، junction_box×3؛ manual authority seal؛ pressure isolation card؛ override interlock note |
| سکوی خروج نهایی | extraction / vertical_exposure | Emergency shutdown gantry | Rescue ambulance | warning_beacon×5، cable_reel×3، medical_stretcher×3؛ evacuation tether؛ last crew roll-call؛ damaged emergency beacon |

**آستانه محفظه نهایی:** The threshold frames the core chamber and preserves a clear retreat line.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، optional_flank.

**ایستگاه تصمیم نخست:** The first station represents the evidence and public-record axis of the final choice.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**ایستگاه تصمیم دوم:** The second station represents the human cost and protection axis of the final choice.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**ایستگاه تصمیم سوم:** The third station represents system containment and shutdown authority.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، service_route.

**سکوی خروج نهایی:** The exit is visible from the chamber and remains distinct from the irreversible decision point.  
- سامانه‌ها: local lighting، service access، drainage.  
- نور/صدا: `controlled_industrial_low_key` / `machinery_ventilation_electrical_hum`.  
- اتصال مسیر: main_route، extraction_or_cache.

## ۵. کاتالوگ خودروها و وضعیت‌ها

خانواده‌های خودرو شامل pickup ساحلی، آمبولانس، 4×4 نظامی، وانت جنگلبانی، کامیون کاروان، ون انتقال زندانی، خودروی زرهی، ون مخابرات، تریلر ژنراتور، وسیله‌ی کوهستانی، قایق گشتی و لیفتراک صنعتی هستند.

هر خودرو پنج حالت طراحی دارد: operational، abandoned، damaged، burned_out و under_repair. این حالت‌ها در حال حاضر metadata هستند. مدل نهایی باید آثار واقعی همان وضعیت را داشته باشد: شیشه‌ی شکسته، لاستیک پنچر، پنل باز، کابل تعمیر، لکه‌ی سوخت/روغن، خوردگی ساحلی یا برف و گل متناسب با منطقه.

**محدودیت فعلی:** همه‌ی vehicle archetypeها در کاتالوگ `drivable=false` و `interactable=false` هستند. silhouette ثابت آن‌ها collision ایستا دارد، اما موتور فیزیک خودرو، کنترل، دوربین، آسیب، خروج اضطراری، AI و محدودیت دسترسی هنوز پیاده‌سازی نشده است.

## ۶. کاتالوگ Prop و آثار انسانی

Propها در هفت خانواده‌ی کاربردی سازمان‌دهی شده‌اند:

- **نظامی:** sandbag، سیم خاردار، مانع جاده، مهمات و periscope.
- **لجستیک:** pallet، بشکه و بارهای حمل.
- **صنعتی:** ژنراتور، باتری، کابل، junction box، لوله، شیر و ابزار.
- **مخابرات:** آنتن، رادیو و رک سرور.
- **پزشکی:** برانکارد و کمد تجهیزات.
- **زندگی انسانی:** تخت، میز غذا، کمد شخصی، عکس و ظرف غذا.
- **روایت/تخریب:** پرونده، جعبه‌ی مدرک، لباس پاره، قاب شکسته، آوار و پوکه.

اصل مهم این است که prop باید با وضعیت مکان هماهنگ باشد. یک اتاق استراحت تخلیه‌شده نباید مثل یک انبار نظامی چیده شود؛ در عوض فنجان سرد، تخت نیمه‌مرتب، نامه‌ی بازنشده و لباس خیس می‌تواند حضور انسان را بدون دیالوگ منتقل کند.

## ۷. لوت و اتصال به Inventory

کاتالوگ لوت اکنون هفت archetype دارد:

| شناسه | کاربرد | محل طبیعی |
|---|---|---|
| `field-medkit` | درمان میدانی | آمبولانس، ایستگاه امداد، پادگان |
| `rifle-ammo-556` | مهمات | گشت، نگهبانی، انبار نظامی |
| `flare-stick` | علامت‌دهی | امداد، ساحل، پناهگاه کوهستانی |
| `field-evidence-reel` | مدرک صوتی/فنی | رله، آرشیو صوتی، محفظه‌ی مدرک |
| `water-ration` | بقا | کلبه، پناهگاه، خودرو |
| `battery-cell` | زیرساخت فنی | رله، تعمیرگاه، مرکز برق |
| `field-notes` | سند/یادداشت | دفتر، آرشیو، اتاق کارکنان |

هر pickup دارای ابعاد، جرم، container، silhouette، جنس، شناسه‌ی پایدار، quantity، جای‌گذاری روایی، سطح دیده‌شدن، ریسک دشمن و خانواده‌ی انیمیشن است. خانواده‌های انیمیشن در Runtime به cue و مدت متفاوت تبدیل می‌شوند: کیف پزشکی سنگین‌تر، خشاب سریع‌تر، باتری میانی و مدرک با مکث بررسی.

**اتصال فنی:** `LandingIsland` لوت مأموریت جاری را از کاتالوگ می‌خواند؛ `RuntimeLootFactory` مدل‌های اولیه‌ی هر archetype را می‌سازد؛ `WorldLootPickup` شناسه‌ی پایدار را به `AdventureSaveSystem` می‌فرستد؛ `FieldActor` تمام شناسه‌های کاتالوگ را در `InventoryService` ثبت می‌کند. pickup جمع‌آوری‌شده با همان ID پس از بارگذاری دوباره ظاهر نمی‌شود.

در 01-01 کیت پزشکی قدیمی حفظ شده و کاتالوگ فقط سه pickup مکمل می‌سازد تا medkit تکراری تولید نشود.

## ۸. بودجه‌ی Runtime و موبایل

| محدودیت | مقدار |
|---|---:|
| ساختمان در هر مأموریت | حداکثر ۱۴ |
| خودرو در هر مأموریت | حداکثر ۱۰ |
| Prop instance در هر مأموریت | حداکثر ۲۲۰ |
| vertex برای mesh ترکیبی | حداکثر ۶۰٬۰۰۰ |
| renderer محیطی جدید | یک renderer ترکیبی برای هر مأموریت |
| shadow روی mesh blockout | خاموش |
| collision دیوارها و خودروهای ثابت | یک MeshCollider ترکیبی؛ propهای کوچک بدون collision |
| لوت در هر مأموریت | حداکثر ۸ |

هندسه‌ی محیط در یک mesh ترکیب می‌شود تا تعداد rendererها و overhead صحنه محدود بماند. پراکندگی propها با seed پایدار از missionId و zoneId ساخته می‌شود؛ بارگذاری دوباره‌ی یک مأموریت نباید چیدمان متفاوتی تولید کند.

این اعداد بودجه‌ی اولیه‌اند، نه ادعای ۳۰/۶۰ FPS. باید روی دستگاه Android ضعیف و متوسط، زمان ساخت mesh، حافظه، تعداد vertex، draw call، زمان بارگذاری و نرخ فریم اندازه‌گیری شود.

## ۹. فایل‌ها و کدهای متصل

- `Assets/Resources/Campaign/MissionEnvironmentLayouts.json`: منبع داده‌ی ۳۳ ساختمان، ۱۲ خودرو، ۳۲ prop و ۷۵ zone.
- `Assets/Scripts/World/CampaignMissionEnvironmentBlockout.cs`: بارگذاری، lookup، scatter قطعی و mesh ترکیبی.
- `Assets/Resources/Campaign/LootPlacementCatalog.json`: ۷ archetype و ۵۷ pickup.
- `Assets/Scripts/World/CampaignLootPlacementLibrary.cs`: بارگذاری و جای‌گذاری لوت.
- `Assets/Scripts/Interaction/RuntimeLootFactory.cs`: ساخت شکل فیزیکی pickup.
- `Assets/Scripts/Interaction/WorldLootPickup.cs`: cue خانواده‌ی انیمیشن، مدت تعامل و ذخیره‌ی جمع‌آوری.
- `Assets/Scripts/World/LandingIsland.cs`: اتصال دو کاتالوگ به مأموریت جاری.
- `Assets/Scripts/Characters/FieldActor.cs`: ثبت همه‌ی item IDها در Inventory.
- `scripts/validate_mission_environment.py`: اعتبارسنجی مستقل داده، ارجاعات، بودجه، فاصله‌ی لوت و اتصال Runtime.
- `scripts/tests/test_mission_environment.py`: تست‌های regression برای داده‌ی مأموریت.
- `Assets/Tests/EditMode/MissionEnvironmentCatalogTests.cs`: تست‌های Unity برای اتصال catalogها به ۱۵ مأموریت.

## ۱۰. دروازه‌های باقی‌مانده تا محیط نهایی

1. تبدیل archetypeهای ساختمان به prefabهای modular واقعی با متریال URP، UV، collision و LOD.
2. ساخت interior واقعی و مسیرهای قابل عبور؛ اتاق‌ها باید به هم متصل باشند و درها عرض قابل عبور داشته باشند.
3. اتصال پله، آسانسور، نردبان و off-mesh link برای مأموریت‌های چندطبقه.
4. جایگزینی silhouette خودرو با مدل‌های مجاز و تعیین collision/interaction/driving فقط برای خودروهایی که واقعاً وارد گیم‌پلی می‌شوند.
5. اتصال NavMesh به سازه‌های نهایی بدون بستن مسیرهای مأموریت و بدون تغییر شناسه‌ی objective یا checkpoint.
6. رندر و نورپردازی اختصاصی هر biome؛ مه ساحلی، canopy جنگل، ridge wind، نور صنعتی و محفظه‌ی هسته نباید یکسان باشند.
7. QA روایی: هر prop و هر سند باید با داستان و زمان‌بندی همان مرحله سازگار باشد.
8. QA عملکردی: Unity Editor، PlayMode، Android build و دستگاه واقعی.

**خط قرمز:** هیچ مأموریت، objective ID، save ID، مختصات مأموریت آغازین، سیستم CampaignDirector یا asset تأییدشده‌ای برای ساخت این لایه حذف یا جایگزین نشده است.
