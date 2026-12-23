# DEAD-EARTH — بسته تولید دارایی Red Bay، 2026-12-23

**شاخه:** \`production/asset-batch-2026-12-23\`  
**هدف:** افزودن پنج خانواده دارایی بدون دست‌زدن به قراردادهای کمپین، ذخیره، هویت Ajax یا مسیرهای تأییدشده Chapter 01.  
**وضعیت تحویل:** سورس‌ساز دارایی، اتصال صوتی، manifest و مستندات در شاخه ثبت شده‌اند. اجرای Unity Editor و تولید فایل‌های باینری توسط من در این محیط ممکن نبود؛ فایل‌های prefab/PNG/WAV با یک فرمان منوی Editor در پروژه ساخته می‌شوند. بنابراین این شاخه را «Unity-verified» یا «Android-ready» علامت نزنید.

---

## 1. ممیزی پروژه پیش از تولید

این بسته بر اساس ساختار فعلی شاخه اصلی و اسناد اجرایی کمپین ساخته شده است، نه بر اساس فرض یک پروژه کوچک یا یک دمو.

### قراردادهایی که نباید شکسته شوند

- نسخه Editor پروژه: **Unity 6000.7.1f1**؛ رندر اصلی URP است.
- بازی یک تجربه single-player و offline-first برای Android با دوربین سوم‌شخص است.
- \`CampaignDirector\` تنها مالک پیشرفت مأموریت، انتخاب، شواهد و پایان‌هاست.
- \`AdventureSaveSystem\` تنها مالک ذخیره بازی است.
- \`CampaignStoryScriptLibrary\` داده روایی را می‌خواند و مالک پیشرفت نیست.
- \`QuietLanding\` نمایش زیرنویس، رویدادهای روایی و debrief را انجام می‌دهد.
- کاتالوگ کمپین ۱۵ مأموریت دارد و برای هر مأموریت صحنه مستقل تعریف شده است؛ Chapter 01 مسیر playable مرجع است و فصل‌های ۲ تا ۵ در وضعیت authored preview / blockout هستند، نه تحویل نهایی AAA.
- شش انتخاب و سه پایان رسمی موجود باید ثابت بمانند. این بسته هیچ mission ID، objective ID، choice ID یا save schema تازه‌ای نمی‌سازد.
- ظاهر و هویت تأییدشده Ajax دست‌نخورده می‌ماند. مدل تازه BLACKTIDE جایگزین Ajax نیست.
- پروژه هنوز به Unity EditMode/PlayMode، Android build و QA دستگاه نیاز دارد. عبور از static validator معادل اجرای بازی نیست.

### تصمیم معماری

دارایی‌ها ابتدا در مسیرهای مستقل \`Assets/Generated\` و \`Resources\` ساخته می‌شوند. هیچ prefab تازه‌ای به صحنه زنده اضافه نمی‌شود و هیچ layout مأموریتی تغییر نمی‌کند. این تصمیم عمدی است: واردکردن یک asset بدون کنترل scale، collider، NavMesh، save یا streaming می‌تواند مأموریت playable را خراب کند. اول prefab و منبع صدا را بسازید، بعد در vertical slice و با تست، آن را به encounter واقعی وصل کنید.

---

## 2. خانواده اول: دارایی‌های دوبعدی

### خروجی هدف

- ۲۰ آیکون inventory/evidence در یک atlas پنج‌ستونه و چهارردیفه.
- هر خانه ۲۵۶×۲۵۶ پیکسل؛ atlas نهایی ۱۲۸۰×۱۰۲۴.
- پس‌زمینه شفاف در بیرون قاب، حاشیه داخلی ثابت و مرکز بصری مشترک.
- رنگ‌ها مطابق منوی in-world field console:
  - Ink: \`#101B22\`
  - Panel: \`#16242A\`
  - Slate: \`#29383D\`
  - Olive: \`#59634D\`
  - Canvas: \`#9A967F\`
  - Bone: \`#E5E0D2\`
  - Rescue orange: \`#D87942\`
  - Signal teal: \`#78A9A4\`

### شناسه‌های آیکون

\`AmmoCrate\`, \`FieldCase\`, \`FuelDrum\`, \`Sandbag\`, \`Generator\`, \`RelayTerminal\`, \`RadioMast\`, \`WaterJerrycan\`, \`MedicalCase\`, \`FieldStretcher\`, \`RoadFlare\`, \`QuarantineSign\`, \`EvidenceLocker\`, \`CoastalBeacon\`, \`RadioHandset\`, \`Compass\`, \`AccessCard\`, \`Respirator\`, \`BatteryPack\`, \`FieldMap\`.

### مسیرهای خروجی

- \`Assets/Resources/Art/Inventory/DEAD_EARTH_InventoryAtlas.png\`
- \`Assets/Resources/Art/Inventory/InventoryIconAtlas.json\`
- loader: \`Assets/Scripts/UI/InventoryIconAtlas.cs\`

### دستور هنری / prompt مرجع

> Create a coherent 20-icon tactical survival inventory and evidence atlas for DEAD-EARTH. Five columns by four rows, exactly one isolated icon per cell, equal cell size, no labels, no letters, no numbers, no watermark, no external border between cells. Every icon must remain readable at 64×64 pixels. Use a restrained in-world field-console language: deep ink/navy, oxidised slate, faded olive drab, weathered canvas, bone-white linework, a single rescue-orange warning accent and muted signal-teal telemetry. Use consistent line weight, silhouette scale, corner radii and negative space. Subjects: ammunition crate, field case, fuel drum, sandbag, diesel generator, relay terminal, radio mast, water jerrycan, medical case, field stretcher, road flare, quarantine sign, evidence locker, coastal beacon, radio handset, compass, access card, respirator, battery pack and folded field map. Avoid cartoon proportions, glossy gradients, emoji language, fantasy motifs and readable text. Each object should look like a practical item from the Red Bay quarantine theatre.

### شرط پذیرش

- هر ۲۰ شناسه دقیقاً یک‌بار در JSON ظاهر شوند.
- هیچ آیکونی به متن یا رنگ وابسته نباشد؛ در ۶۴×۶۴ هم silhouette قابل تشخیص باشد.
- atlas فقط یک بار در Resources بارگذاری شود و Spriteها cache شوند.
- آیکون‌ها تا زمانی که item-definition و inventory UX تست نشده‌اند، جایگزین UI فعلی نشوند.

---

## 3. خانواده دوم: مدل‌ها و prefabهای سه‌بعدی محیط

### کیت Red Bay

۱۶ prefab مستقل و ماژولار:

1. AmmoCrate
2. FieldCase
3. FuelDrum
4. SandbagBarricade
5. ConcreteBarrier
6. RazorWireFence
7. DieselGenerator
8. RelayTerminal
9. RadioMast
10. WaterJerrycan
11. MedicalCase
12. FieldStretcher
13. RoadFlare
14. QuarantineSign
15. EvidenceLocker
16. CoastalBeacon

### قرارداد مدل‌سازی

- واحد: متر؛ محور Y رو به بالا؛ origin در مرکز footprint و نزدیک سطح زمین.
- نام هر قطعه باید semantic باشد، نه \`Cube.014\`.
- هر prefab یک root پایدار، childهای نام‌گذاری‌شده و یک collider ساده در root دارد؛ child meshها collider تکراری ندارند.
- جزئیات ریز با geometry کم‌هزینه ساخته می‌شوند؛ هیچ collider برای سیم خاردار/پیچ/لبه تزئینی جداگانه اضافه نشود.
- materialها از palette مشترک ساخته می‌شوند و با تکرار اجرای builder روی material یا prefab ویرایش‌شده بازنویسی نمی‌شوند.
- این کیت LOD، occlusion bake، lightmap bake یا NavMesh bake تولید نمی‌کند. این‌ها باید در صحنه هدف و با بودجه Android بررسی شوند.

### دستور هنری / prompt مرجع برای 3D Jutsu

> Build a production-minded modular environment prop kit for DEAD-EARTH, a grounded third-person survival game set around a fictional Caspian quarantine theatre. Create sixteen separate semantic prop roots, not one fused mesh: ammunition crate, hard-shell field case, fuel drum, sandbag barricade, cast concrete road barrier, razor-wire fence section, portable diesel generator, field relay terminal, foldable radio mast with guy wires, water jerrycan, medical hard case, field stretcher, road flare, quarantine sign, evidence locker and coastal survey beacon. Use metre-scale dimensions, real-world believable proportions, origins at the ground contact point, clean pivots, separate moving/replaceable sub-parts, bevelled manufactured edges, restrained wear and a consistent PBR material family. Palette: faded olive drab, oxidised gunmetal, weathered canvas, coastal rust, rescue orange, bone stencil and signal teal. Avoid sci-fi greebles, oversized bolts, toy-like bevels, unreadable decals, random debris and unnecessary polygons. Preserve each prop as a separately named root with children named by function. The kit must remain legible at gameplay distance and usable as modular cover/set dressing on mobile hardware.

### خروجی builder

\`Assets/Generated/DEAD_EARTH_AssetBatch/Prefabs/RedBay/DE_*.prefab\`

Builder عمداً prefab موجود را overwrite نمی‌کند. برای بازسازی یک prefab، نسخه قبلی را پس از backup حذف کنید و builder را دوباره اجرا کنید.

### منبع بصری 3D Jutsu

یک scene جداگانه با ۱۶ root، ۱۶۵ جزء mesh، مقیاس متریک و camera/light rig ساخته شده است. این scene مرجع بررسی فرم و ساختار است؛ جایگزین import و تست Unity نیست. لینک پروژه:  
\`https://higgsfield.ai/3d-jutsu/895865cb-e2af-4b80-a5fe-4e46c89e6ac8\`

---

## 4. خانواده سوم: مدل شخصیت BLACKTIDE

### مدل ساخته‌شده

- نقش: BLACKTIDE radio operator / scout.
- خروجی: GLB.
- مثلث گزارش‌شده: **17,914**.
- ارتفاع گزارش‌شده: **1.82 متر**.
- ابعاد bounding box گزارش‌شده: تقریباً 0.454 × 1.82 × 1.538 متر.
- حجم فایل گزارش‌شده: تقریباً 351 KB.
- ظاهر: jacket زیتونی، plate carrier کم‌حجم، شلوار charcoal، helmet ساده، radio روی شانه و antenna؛ بدون پرچم، insignia واقعی، متن یا سلاح.

صفحه مدل: \`https://creations3d.com/models/3ceebz4plbPjduTH5IrB\`

### محدودیت مهم

خروجی GLB آماده‌شده به‌تنهایی اثبات نمی‌کند که skeleton، humanoid avatar، retarget، root motion، hitboxes، LOD یا animation clip دارد. بنابراین این مدل **source candidate** است، نه enemy prefab قابل‌استفاده در runtime. تا زمانی که rig/skin و animation stateها بررسی نشده‌اند، آن را به \`Landing.json\`، \`FieldModels\`، NavMesh یا enemy spawner وصل نکنید. این کار عمداً انجام نشده تا دشمن بی‌انیمیشن یا collider اشتباه وارد بازی نشود.

### prompt دقیق مدل

> A single full-body grounded semi-realistic coastal quarantine tactical human enemy character for DEAD-EARTH, a BLACKTIDE radio operator/scout, adult athletic but not exaggerated proportions, weathered olive drab field jacket over a realistic low-profile plate carrier, muted charcoal combat trousers with reinforced knees, practical worn boots, compact shoulder radio with long flexible antenna, restrained utility pouches and weathered gloves, low-profile matte helmet with fabric cover and neutral dark visor, no national flags, no real-world insignia, no readable text, no weapon, no blood, no gore. Neutral A-pose with arms slightly separated from torso, feet shoulder-width, clean silhouette, physically plausible clothing construction, realistic material separation, game-ready scale 1.82 metres, optimized topology, 18k triangle target, single 1k PBR texture set, consistent grounded visual language, not a stylized toy, not a fantasy soldier.

---

## 5. خانواده چهارم: شش SFX داستانی

### شناسه و نقش

| نام | مدت هدف | Bus | رخداد |
|---|---:|---|---|
| \`DE_ThreeImpulse_Signal\` | 2.30 s | ECHO_TRACE | ورود به صفحه Echo Trace؛ سه ضربه با فاصله‌های نامساوی |
| \`DE_EchoTrace_Pulse\` | 1.90 s | ECHO_TRACE | بازسازی موفق سیگنال |
| \`DE_Relay_PowerOn\` | 2.80 s | MACHINERY | روشن‌شدن رله پس از بازسازی |
| \`DE_Evidence_Seal\` | 1.25 s | INTERACTION | ثبت/قفل‌شدن مدرک در آرشیو |
| \`DE_Quarantine_Gate\` | 3.10 s | MACHINERY | ورود به مسیر مأموریت/بازشدن gate |
| \`DE_Radio_CarrierLost\` | 1.55 s | ECHO_TRACE | قطع carrier در beat رادیویی |

### استاندارد فنی

- بسته باینری همراه: OGG با sample rate برابر 48 kHz؛ music استریو و SFX مونو.
- Unity builder در نبود OGG، WAV PCM16 را به‌عنوان fallback تولید می‌کند.
- attack هر cue بین 6 تا 20 ms و release بین 140 تا 300 ms تنظیم شده؛ هیچ SFX با sample ناگهانی از صفر به full-scale شروع نمی‌شود.
- SFXها loop نیستند و باید با \`PlayManifest2D\` پخش شوند.
- سطح صدا و EQ نهایی باید در mix واقعی تنظیم شود؛ اعداد فعلی طراحی اولیه‌اند، نه loudness master تأییدشده.

### promptهای طراحی صوتی

**Three impulses**

> Three dry but resonant metallic impacts, deliberately unequal spacing (roughly 300 ms then 440 ms), each with a distinct but related pitch, a restrained low-frequency body, short controlled decay, no cinematic boom, no synthetic UI chirp, no reverb wash that hides the gaps. The pattern must read as a human emergency code tapped on a hollow coastal pipe.

**Echo Trace pulse**

> A low sub pulse under a filtered radio-like rising shimmer, slight granular reverse swell, a narrow resonant sweep that resolves into a soft static tail. It should feel like evidence reconstruction, not a magical spell or futuristic laser. Keep the transient soft and the tail clean.

**Relay power-on**

> A heavy field relay waking up: transformer hum slowly rising, three small electromechanical clicks, a restrained motor/coil whine, then stable power. No explosive hit, no exaggerated sci-fi engine and no hard digital cutoff.

**Evidence seal**

> A tactile archive action: one compact latch snap, a short paper/metal movement, a low padded closure thump and a tiny mechanical settling sound. Close, intimate, believable, with a short tail.

**Quarantine gate**

> A large coastal quarantine gate moving under hydraulic load: slow motor strain, low mechanical resonance, two distinct lock clanks, then a soft stop. Heavy but not deafening; no sharp transient at the end and no looping motor tail.

**Radio carrier lost**

> A narrow-band radio carrier descending into filtered static, one low-frequency dropout thump and a short controlled noise tail. Avoid a loud white-noise burst, harsh clipping or an abrupt digital mute.

---

## 6. خانواده پنجم: موسیقی و رفتار شروع/پایان

### دو cue

- \`Three_Impulses\`: موسیقی title console؛ فضای سرد، کم‌حرف و رازآلود.
- \`Blacktide_Pressure\`: لایه فشار/تهدید برای Echo Trace و کشف اسناد.

بسته باینری دو فایل OGG استریو، 48 kHz و 48 ثانیه دارد. اگر OGGها در پروژه حاضر نباشند، Unity builder نسخه WAV PCM16 fallback را می‌سازد. فرکانس‌ها و مدولاسیون‌ها روی تعداد چرخه صحیح در طول ۴۸ ثانیه quantize می‌شوند تا loop seam تا حد ممکن هم‌فاز بماند. موتیف سه ضربه هر ۱۶ ثانیه تکرار می‌شود؛ پس چرخه در انتهای ۴۸ ثانیه به نقطه فاز قبلی برمی‌گردد.

### رفتار runtime که در کد اصلاح شده

- هر دو music deck به \`DeadEarthAudioDirector\` منتقل می‌شوند تا با نابودی scene owner ناگهان قطع نشوند.
- crossfade با منحنی equal-power انجام می‌شود:
  - outgoing: \`cos(t × π/2)\`
  - incoming: \`sin(t × π/2)\`
- مدت crossfade موسیقی: **4.5 ثانیه**.
- زمان‌بندی با \`Time.unscaledDeltaTime\` انجام می‌شود؛ بازشدن pause/settings باعث توقف ناخواسته fade نمی‌شود.
- \`FieldAudio.Stop()\` دیگر music و ambience را hard-stop نمی‌کند؛ transition بعدی باید از مسیر \`Score()\` و crossfade انجام شود.
- منو از \`Three_Impulses\` استفاده می‌کند.
- صفحه Echo Trace از \`Blacktide_Pressure\` استفاده می‌کند.
- هر دو cue در manifest با \`loop: true\` ثبت شده‌اند. پایان موسیقی در gameplay با قطع clip انجام نمی‌شود؛ خروج از cue با crossfade به cue بعدی انجام می‌شود.

### prompt موسیقی مرجع

> Instrumental cinematic survival thriller score, 76 BPM, minor mode, restrained and emotionally intelligent, low bowed cello and contrabass, distant processed piano harmonics, subtle analog sub-bass, sparse muted frame drum, delicate metallic three-impact motif separated by silence, cold Caspian wind texture, slow evolving tension without trailer braams or heroic brass, intimate field-recording realism, no vocals, no choir, no lyrics, no recognizable melody, long atmospheric opening that gently fades in over 8 seconds, no abrupt first transient, build gradually through the middle, final 14 seconds resolve to a soft sustained harmonic and long natural reverb tail that gently fades to silence, avoid hard cutoff, no sudden ending.

این prompt برای دو draft در Suno استفاده شده است. فایل‌های Suno هنوز به پروژه وارد نشده‌اند؛ دانلود آن‌ها از حساب Free یک download credit برای هر آهنگ می‌خواهد و باید جداگانه تأیید شود. موسیقی procedural builder مستقل از آن دو draft است و برای کارکرد پروژه به دانلود Suno وابسته نیست.

### معیار شنیداری نهایی

- شروع از سکوت: 4.5 ثانیه fade-in، بدون transient کامل در اولین frame.
- تعویض cue: 4.5 ثانیه equal-power crossfade، بدون افت محسوس loudness در مرکز transition.
- pause/resume: هیچ click، جهش volume یا restart ناخواسته.
- پایان مأموریت: transition به cue debrief/منو با fade، نه \`AudioSource.Stop()\` مستقیم.
- loop seam: حداقل ۱۰ بار تکرار متوالی با هدفون؛ هیچ click یا تغییر ناگهانی ambience نباید شنیده شود.
- هدف mix اولیه: music حدود -20 تا -18 LUFS integrated و true peak حداکثر -1 dBTP؛ SFXها باید زیر music و VO جا بگیرند. این اعداد باید روی خروجی واقعی اندازه‌گیری شوند، نه از روی سورس فرض شوند.

---

## 7. مسیر اجرا از شروع تا پایان

1. شاخه از آخرین \`main\` ساخته شد؛ تغییرات روی شاخه جدا هستند.
2. مالکیت کمپین، ذخیره، صحنه‌ها، مسیرهای audio، manifest و محدودیت‌های Editor دوباره بررسی شدند.
3. scene مرجع 3D Jutsu با ۱۶ root prop و اجزای نام‌گذاری‌شده ساخته شد.
4. مدل BLACKTIDE با Creations3D ساخته شد؛ آمار GLB ثبت شد، اما rig/runtime integration فرض نشد.
5. \`DeadEarthAssetBatchBuilder.cs\` اضافه شد. اجرای منوی آن ۲۰ icon atlas، ۱۶ prefab، دو موسیقی و شش SFX را در پروژه می‌سازد.
6. manifest صوتی، اتصال music cueها و شش رخداد SFX ثبت شد.
7. music crossfade از linear به equal-power تغییر کرد و deckها از عمر scene مستقل شدند.
8. static regression check برای این قراردادها به \`scripts/validate_repo.py\` اضافه شد.
9. بعد از دریافت شاخه در Unity 6000.7.1f1، یک بار فرمان زیر را اجرا کنید:
   \`DEAD-EARTH > Production > Build Red Bay Asset Batch\`
10. سپس static validator، Unity compile، EditMode، PlayMode و Android device QA اجرا شوند. تا قبل از این مرحله، build نهایی تأیید نشده است.

### چه چیزهایی عمداً انجام نشد

- prefabها به صحنه‌های مأموریت اضافه نشدند.
- دشمن جدید به spawn table یا AI وصل نشد.
- هیچ save schema یا campaign state تغییر نکرد.
- هیچ asset از Ajax جایگزین نشد.
- GLB شخصیت بدون تأیید rig/skin/animation وارد enemy runtime نشد.
- هیچ ادعایی درباره Android performance، memory budget، LOD، lightmap یا NavMesh validation ثبت نشد.

---

## 8. نتیجه CI و blockerهای فعلی پروژه

در اجرای GitHub Actions روی این شاخه در 2026-12-23:

- Repository invariants و static validation: **PASS**.
- Unity Editor validation: **اجرا نشد**؛ متغیر `UNITY_LICENSE` در runner تنظیم نشده است.
- Android build: **تأیید نشده**.
- Unity structure audit تعداد ۴۱ payload واردشده بدون `.meta` را گزارش کرده است؛ این‌ها عمدتاً GLBهای intake قبلی هستند، نه فایل‌های همین asset batch.
- `Packages/packages-lock.json` و `ProjectSettings/ProjectSettings.asset` هنوز وجود ندارند؛ هر دو باید توسط Unity 6000.7.1f1 ساخته و بازبینی شوند، نه اینکه دستی جعل شوند.
- به همین دلیل PR عمداً Draft است و نباید merge یا release شود تا Editor import، C# compile، EditMode/PlayMode و Android device QA انجام شوند.

## 9. چک‌لیست تحویل Unity

### Compile / Import
- [ ] بازشدن پروژه با Unity 6000.7.1f1
- [ ] صفر compile error در Editor
- [ ] اجرای یک‌باره asset builder
- [ ] وجود ۱۶ prefab، ۲۰ icon slot، ۸ audio clip
- [ ] عدم overwrite شدن prefab/materialهای artist-edited در اجرای دوم

### Audio
- [ ] شروع منو از سکوت با fade-in
- [ ] تعویض Menu → Echo Trace با equal-power crossfade
- [ ] pause/settings/resume بدون click یا قطع ناگهانی
- [ ] تست loop seam موسیقی در حداقل ۱۰ چرخه
- [ ] تست صدای SFX با music، VO، ambience و limiter واقعی
- [ ] تست Android audio focus، pause و resume

### Gameplay safety
- [ ] هیچ prefab جدیدی ناخواسته وارد scene نشده باشد
- [ ] collider rootها با پوشش واقعی prop منطبق باشد
- [ ] props جدید روی NavMesh یا objective triggerها مسدودکننده نباشند
- [ ] BLACKTIDE model تا تکمیل rigging به enemy spawner وصل نشود
- [ ] Chapter 01 smoke test و save/load regression بدون تغییر باقی بماند

**حکم:** این بسته یک مسیر تولید تکرارپذیر و تغییرات runtime صوتی را آماده می‌کند. تأیید هنری و فنی نهایی فقط بعد از اجرای واقعی Unity و تست دستگاه ممکن است.
