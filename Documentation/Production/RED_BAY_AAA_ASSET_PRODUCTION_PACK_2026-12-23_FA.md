# بسته تولید دارایی AAA منطقه Red Bay — DEAD-EARTH

تاریخ تولید: 2026-12-23  
Unity هدف: 6000.7.1f1 / URP 17.7.0  
شاخه: `production/red-bay-realism-weapon-audio-2026-12-23`  
دامنه: Art Direction و asset handoff برای فصل اول، محیط ساحلی جنوب خزر، آبادی، ایستگاه رله، جنگل هیرکانی و مسیر رودخانه.

## نتیجه واقعی این مرحله

- ۱۰ تصویر مرجع اختصاصی 1024×1024 با سهمیه رایگان تصویر Magnific ساخته و به مخزن اضافه شده‌اند.
- ۲ کلیپ تصویری ۵ ثانیه‌ای 720p (ساحل و جنگل) ساخته و در فضای شخصی Magnific ذخیره شده‌اند؛ خروجی محلی MP4 از این اتصال قابل دریافت/ثبت در مخزن نشد، پس به Unity متصل نشده‌اند.
- مسیر 3D در Magnific نیازمند Premium بود. در Higgsfield دو درخواست SAM 3 image-to-3D با برآورد 1 credit برای هرکدام ارسال شدند؛ هر دو با خطای provider شکست خوردند و GLB تحویل ندادند. balance پس از خطا 2 credits باقی ماند. گزینه‌های مناسب‌تر برای مش‌های چندنما/با کیفیت بالاتر بین 6.5 تا 37 credits قیمت‌گذاری شدند و در بودجه موجود نبودند.
- تولید مستقیم SFX در Magnific برای این حساب در دسترس نبود. کاتالوگ Epidemic Sound برای صدای سلاح و محیط جست‌وجو شد، اما مجوز رسمی استفاده داخل بازی به Business Plus/Enterprise محدود است؛ بنابراین هیچ MP3 بدون مجوز مناسب دانلود یا به بازی اضافه نشد.
- trial واجد شرایط 150-credit در Higgsfield فعال نشد؛ هیچ trial دارای تمدید خودکار یا خریدی بدون تأیید انجام نشد.
- تصاویر این مرحله **concept / orthographic reference** هستند، نه مش Game-Ready، نه تکسچر tileable، نه photogrammetry، نه prefab و نه LOD. در مسیر `Assets/ArtSource` نگهداری می‌شوند تا وارد Resources و حافظه زمان اجرا نشوند.

## قرارداد یکپارچگی با پروژه

1. مقیاس جهان 1 Unity unit = 1 metre.
2. هندسه و چیدمان فصل 01-01 نباید با این بسته جابه‌جا شوند. `Assets/Resources/Landing.json`، ۱۳ هدف، ۱۰ جایگاه دشمن، مسیر 36×288 متر، نقاط تعامل، شناسه‌های objective/save و footprint محوطه رله حفظ شوند.
3. این دارایی‌ها ابتدا فقط reference art هستند. نصب هر مش نهایی باید از مسیر Import/Review و سپس installer صریح `ShoreLandingArtPassBuilder` یا builder اختصاصی خودش بگذرد؛ تصویر مرجع نباید مستقیماً روی دیوارهای procedural به‌عنوان decal یا facade billboard استفاده شود.
4. GLB عمومی به طور خودکار از `FieldModels.cs` بارگیری نمی‌شود؛ آن loader برای مسیرهای مشخص مدل‌های Character/Weapon است. ساختمان‌ها و props باید از مسیر Editor import، تأیید PBR/collider/scale و prefab سازی اضافه شوند.
5. هیچ collider، NavMeshSource، objective، save key، gameplay tag یا occlusion surface را صرفاً با placement تصویری اضافه نکن. مسیر gameplay و acoustic باید جداگانه تست شود.
6. مدل‌های نهایی باید با material/shader سازگار URP Lit ساخته شوند؛ نسخه‌ها و package lock را دستی نساز.

## مشخصات فنی تحویل مش نهایی (برای مرحله مدل‌سازی)

### مقیاس، توپولوژی و سطوح جزئیات
- محور عمودی Y، واحد متر، pivot ساختمان در مرکز footprint و سطح زمین y=0؛ pivots props روی نقطه تماس طبیعی با زمین.
- مش‌های ساختمانی تا حد امکان modular؛ قطعات structural، doors/windows، roof trim، pipework و hero dressing در mesh sub-groups یا child renderers تفکیک شوند.
- هدف بودجه اولیه: ساختمان‌های عادی 25k–60k triangles در LOD0، عناصر کوچک 2k–12k؛ پس از واردسازی بر اساس نمای واقعی و profiling بازتنظیم شود. این اعداد سقف/هدف شروع هستند، نه اندازه‌گیری خروجی فعلی.
- LOD1 حدود 50% و LOD2 حدود 15–20% از silhouette triangles، با حفظ outline سقف/در/پنجره‌ها؛ HLOD فقط پس از تست occlusion و batching.
- UV0 بدون overlap ناخواسته، texel density یکنواخت در هر کلاس دارایی؛ UV2 جداگانه برای lightmap یا تولید توسط Unity.
- استفاده از bevelهای واقعی و کوچک برای catch نور؛ از bevelهای اغراق‌شده و لبه‌های کاملاً تیز پرهیز شود.
- برخوردها: colliderهای ساده، چندگانه و قابل فهم؛ MeshCollider پیچیده فقط برای اجسام ثابتِ لازم، نه روی props پویا. سطح برخورد با visual mesh یکی فرض نشود.

### مواد و تکسچر
- ساختمان hero: 2K–4K texture set فقط در صورت نزدیک بودن دوربین و اثبات بودجه؛ ساختمان‌های دور/تکراری 1K–2K.
- PBR جداگانه BaseColor (sRGB)، Normal (linear, DirectX/OpenGL طبق importer ثابت پروژه)، Mask/ORM packed (linear)، در صورت نیاز Height/Emission. Roughness variation در tileها، نه نویز تصادفی سراسری.
- مصالح منطقه‌ای: lime plaster با salt efflorescence، damp stone/concrete، timber با grain جهت‌دار و لبه‌های فرسوده، terracotta، oxide steel، galvanized/corrugated steel، wet canvas، smoked glass، rope/hemp.
- ماسک فرسودگی باید مبتنی بر منطق باران/آب/تماس/ارتفاع باشد: streak زیر پنجره و gutter، algae پایین دیوار، corrosion اطراف fastener و برش‌ها، لبه‌های رنگ‌رفته در نقاط لمس؛ از grunge یکنواخت خودداری شود.
- shaderها URP Lit و SRP Batcher-compatible؛ از shader اختصاصی/variant بدون نیاز خودداری شود.

### تحویل prefab و نصب
- هر دارایی باید GLB/FBX اصلی + texture source + prefab + فایل توضیحی scale/materials + برخوردها + LODها + provenance داشته باشد.
- نام‌گذاری: `RB_<Family>_<Variant>_SM` برای مش و `RB_<Family>_<Variant>_PF` برای prefab.
- prefabها static batching-friendly و lightmap static باشند، اما برای چراغ/در/قطعه تعاملی hierarchy مستقل داشته باشند.
- پیش از نصب در Chapter01: scale/axis, bounds, normals, tangents, UV, missing materials, LOD transitions, collider coverage و lightmap UV بررسی شود.
- نصب فقط روی footprintهای مشخص و بعد از screenshot diff صورت گیرد. objective، enemy patrol، player landing, extraction, save/load و navmesh باید قبل و بعد مقایسه شوند.

## پرامپت‌های تولید مرجع

پرامپت‌ها برای تولید یک دارایی مشخص نوشته شده‌اند. برای مرحله ساخت مش، از همین reference sheet به‌عنوان ورودی چندنما استفاده کن؛ برای ایجاد مدل، فقط 2 تا 4 view مستقلِ تمیز front/right/back/left را بده. از ارسال کل sheet به‌عنوان تک‌تصویر مدل‌سازی خودداری کن. پرامپت‌های تصویر، خروجی مفهومی‌اند و به تنهایی تضمین‌کننده‌ی هندسه دقیق نیستند.

### 01. Caspian Fisher Family House
**ابعاد هدف:** 8.6 × 7.2 m; eaves 2.8 m  
**فایل:** `Assets/ArtSource/RedBay/ConceptSheets/CaspianFisherHouse_Concept_2x2.jpg`

```text
Create one complete standalone rural southern-Caspian fisher family house as a premium AAA survival-game environment asset. Show a 2×2 orthographic turnaround: front top-left, right elevation top-right, rear elevation bottom-left, left elevation bottom-right. All views are straight-on, identical geometry and scale, no perspective. House footprint 8.6 m wide × 7.2 m deep, eaves 2.8 m. Modest single-storey masonry, irregular local stone foundation course, old pale lime plaster with damp salt streaks and restrained chipped edges, dark repaired timber shutters and lintels, old terracotta pitched roof with distinct irregular tile courses, two brick chimneys, believable gutter and downpipe. Keep openings, roof silhouette and construction logic consistent across views. Natural southern Caspian weathering, grounded rural architecture, subtle roughness breakup, realistic material thickness, studio photorealism. Full asset visible in every quadrant on seamless neutral grey background. No landscape, no extra structures, no characters, no readable text, no logos, no watermark.
```

### 02. Caspian Fishing-Net Shed
**ابعاد هدف:** 7.4 × 5.8 m; wall 2.65 m  
**فایل:** `Assets/ArtSource/RedBay/ConceptSheets/FishingNetShed_Concept_MultiView.jpg`

```text
Create one complete standalone Caspian fishing-net and boat shed for a grounded photoreal AAA survival game. Show a consistent multi-view turnaround on neutral grey studio background: front, rear, and both sides, straight-on orthographic elevations, same exact geometry. Single-storey footprint 7.4 m × 5.8 m, wall height 2.65 m. Weathered dark timber frame, salt-bleached vertical plank siding, oxidised corrugated steel lean-to roof, one wide usable open bay with visible rafters and empty interior, secondary narrow personnel door. Attach only restrained dressing that belongs to the shed: a few rope hooks, one small torn fishing net, two worn floats and one hemp rope coil. Realistic post-and-beam joinery, bracing, sill plates, roof thickness, damp algae staining at ground contact. No fantasy ornament, no boat, no people, no landscape, no readable text, no brand, no watermark. Premium PBR game-environment reference, crisp silhouette and believable dimensions.
```

### 03. Quarantine Checkpoint Office
**ابعاد هدف:** 12.5 × 8.4 m; height 3.2 m  
**فایل:** `Assets/ArtSource/RedBay/ConceptSheets/QuarantineCheckpoint_Concept_2x2.jpg`

```text
Create one complete modular quarantine checkpoint office for a grounded AAA survival shooter on a remote Caspian island. Exact 2×2 orthographic turnaround: front top-left, right top-right, rear bottom-left, left bottom-right. Straight-on elevations; identical dimensions and details in every view. Compact reinforced-concrete building 12.5 m wide × 8.4 m deep, height 3.2 m, flat roof with a slight drainage fall, realistic thick parapet, one projecting weather canopy, reinforced concrete columns, two smoked reinforced observation windows, one steel personnel door, one service shutter, simple exposed cable conduit, corroded bolt plates and restrained remnants of faded olive and quarantine-yellow paint. Use real construction joints, sill/drip details, wall thickness and practical structural supports. No sci-fi elements, no gun turrets, no road barriers detached from the building, no people, no text or logos, no landscape. Neutral grey seamless studio background, complete asset in each quadrant, high-end photoreal PBR reference.
```

### 04. Field Clinic and Triage Building
**ابعاد هدف:** 13.2 × 9.4 m; wall 3.15 m  
**فایل:** `Assets/ArtSource/RedBay/ConceptSheets/FieldClinic_Concept_2x2.jpg`

```text
Create one complete field clinic and triage building for a realistic AAA survival game. 2×2 orthographic turnaround: front top-left, right side top-right, rear bottom-left, left side bottom-right; exact same structure and scale, straight-on elevations, no perspective. Footprint 13.2 m × 9.4 m, wall height 3.15 m. Practical rural utility building adapted as a small clinic: pale worn plaster over concrete block, raised plinth, low-pitch weathered concrete roof with believable parapet and rainwater drainage, two large clinic windows, covered entrance, secondary service door, small external medical oxygen cage and wall-mounted utility cabinet, faded red-brown awning fabric. Show realistic frames, lintels, gutters, hardware, chipped plaster, water damage and construction thickness. No crosses, no medical logos, no readable lettering, no scene or characters. Neutral grey seamless studio background. Premium physically based material response, restrained wear, grounded Caspian coastal climate.
```

### 05. Hyrcanian Forest Ranger Shelter
**ابعاد هدف:** 7.8 × 6.8 m; wall 2.75 m  
**فایل:** `Assets/ArtSource/RedBay/ConceptSheets/HyrcanianRangerShelter_Concept_2x2.jpg`

```text
Create one complete compact Hyrcanian forest ranger shelter for a grounded AAA survival game. 2×2 orthographic turnaround: front, right side, rear and left side, in reading order; straight-on elevations, same exact building and scale. Footprint 7.8 m × 6.8 m, single-storey wall height 2.75 m. Dark weathered timber posts, salt-aged cedar plank siding, stone plinth, low terracotta tiled pitched roof, modest shaded veranda with practical supports, realistic roof overhang, two timber-framed windows, one entrance door and a restrained stovepipe. Include subtle wet-leaf staining and moss at ground contact and roof runoff, small maintenance repairs and plausible joinery. Southern Caspian Hyrcanian forest palette, not Scandinavian fantasy, not alpine chalet, no ornament. Full structure in every quadrant, neutral grey seamless studio background, no vegetation, no people, no readable text, no watermark. Premium photoreal PBR environment art.
```

### 06. Coastal Maintenance Warehouse
**ابعاد هدف:** 18.4 × 12.4 m; eaves 4.4 m  
**فایل:** `Assets/ArtSource/RedBay/ConceptSheets/CoastalWarehouse_Concept_2x2.jpg`

```text
Create one complete coastal maintenance warehouse for a grounded photoreal AAA survival game. 2×2 orthographic turnaround: front, right side, rear, left side, identical geometry and scale, straight-on views. Industrial footprint 18.4 m × 12.4 m, eaves height 4.4 m. Durable cast-concrete lower walls, corrugated oxide-steel cladding above, broad metal roller shutter, separate personnel door, simple steel roof trusses under corrugated gable roof, louver vents, restrained external service pipework and wall lights. The wide shutter may reveal a dark but structurally coherent empty interior. Show realistic purlins, seams, bolt rows, flashing, gutters, wall thickness and drainage. Salt corrosion, rain streaks, faded grey-green paint and damp lower concrete. No crates, no vehicles, no people, no signs or logos. Neutral grey seamless studio background, high-end PBR material separation and realistic scale.
```

### 07. Floodplain Water-Pump House
**ابعاد هدف:** 9.4 × 7.8 m; height 3.0 m  
**فایل:** `Assets/ArtSource/RedBay/ConceptSheets/WaterPumpHouse_Concept_2x2.jpg`

```text
Create one standalone floodplain water-pump house as a realistic AAA survival-game environment asset. Exact 2×2 orthographic turnaround: front, right, rear, left, consistent geometry and scale, straight-on elevations. Footprint 9.4 m × 7.8 m, height 3 m. Reinforced concrete utility hut with flat roof and parapet, raised flood-resistant foundation, two small high louvered vents, one steel access door, external large-diameter corroded steel pipes entering and exiting through proper wall sleeves, visible valves, flanged joints, support brackets and one small service panel. Add realistic drainage channel, algae and mineral deposits around the flood line, damp paint and corrosion localized to runoff. Engineering must look buildable, pipe runs must connect plausibly and not float. No futuristic controls, no extra machinery, no people, no text. Neutral seamless grey background, premium PBR concrete and aged steel.
```

### 08. Coastal Communications Relay Installation
**ابعاد هدف:** hut 8.2 × 6.4 m; mast 11 m  
**فایل:** `Assets/ArtSource/RedBay/ConceptSheets/CoastalRelayMast_Concept_2x2.jpg`

```text
Create one complete compact coastal communications relay installation for a grounded AAA survival game. 2×2 orthographic turnaround: front, right, rear and left side, same geometry and scale, straight-on elevations. A practical 8.2 m × 6.4 m relay service hut, wall height 2.9 m, salt-stained concrete walls, oxidised corrugated roof, one access door, small reinforced window, attached weatherproof electrical cabinet, slim 11 m lattice radio mast fixed to its own concrete footing beside hut, restrained antenna elements, believable guy wires and anchor points, visible cable conduit from mast base into hut. Faded rescue-red beacon housing without readable symbols. Wet coastal wear, corroded brackets, cable glands, rain streaks and structurally plausible mast bracing. No people, no landscape, no text or logo, no sci-fi. Neutral grey studio background, high-end photoreal PBR.
```

### 09. Southern Caspian Wooden Fishing Skiff
**ابعاد هدف:** length 5.5 m  
**فایل:** `Assets/ArtSource/RedBay/ConceptSheets/CaspianFishingSkiff_Concept_2x2.jpg`

```text
Create one complete small southern-Caspian wooden fishing skiff for a grounded AAA survival game. Four-view orthographic product turnaround in a 2×2 grid: bow view, starboard side, stern view, port side; straight-on and identical vessel geometry. Utilitarian open wooden boat 5.5 m long, shallow draft, blunt practical bow, low transom stern, narrow inner benches, simple worn outboard motor mount with no engine. Aged plank hull with readable seams and realistic thickness, faded dark green paint over timber, chipped paint exposing wet grey wood, salt deposits, a few rope cleats and one restrained mooring rope coil. Plausible Caspian working craft, not a yacht, not a Viking ship, no fantasy styling. Neutral seamless light-grey studio backdrop, entire boat visible in every quadrant, photoreal PBR textures and realistic proportions, no people, no text, no watermark.
```

### 10. Rugged Military Field Radio
**ابعاد هدف:** width 24 cm  
**فایل:** `Assets/ArtSource/RedBay/ConceptSheets/FieldRadio_Concept_2x2.jpg`

```text
Create one rugged vintage early-2000s military field radio for a realistic AAA survival game as a precise 2×2 orthographic product turnaround: front, right side, rear, left side; same exact object and proportions in all quadrants, straight-on views. Compact shoulder-portable device, 24 cm wide, olive-drab painted metal chassis, worn black rubber corner guards, tactile frequency dial and guarded push controls, small scratched smoked-glass display with no readable text, robust metal carry handle, short flexible antenna socket, capped external connectors, realistic screws, panel seams, gasket details and subtle tape residue without legible writing. Believable military surplus hardware, calibrated manufacturing detail, restrained abrasion and grime in creases. No smartphone styling, no sci-fi lights, no holograms, no hands or extra props. Neutral grey seamless studio background, high-end photoreal PBR, clean material separation.
```


## Negative / exclusion prompt مشترک برای مرحله مدل و تکسچر

```text
No stylized low-poly, no voxel/blockout shapes, no cartoon proportions, no fantasy/Viking motifs, no sci-fi detailing, no ornamental clutter, no arbitrary readable text, no logos, no floating pipes/cables/roof parts, no inconsistent doors/windows between views, no impossible structural spans, no fused ground plane, no baked studio shadow on texture maps, no perspective projection in orthographic views, no people unless requested, no extra props that obscure silhouette, no watermarks, no excessive edge damage, no uniform procedural grunge.
```

## Acceptance gates

- **G0 — Source:** concept sheet present, source provenance and prompt saved, visual reviewed.
- **G1 — Geometry:** scale and silhouette reviewed across 4 views, normals/tangents correct, no non-manifold/degenerate geometry, named materials.
- **G2 — PBR:** BaseColor/Normal/ORM valid; material response reviewed in URP over dry, wet and overcast lighting.
- **G3 — Game asset:** LODs, bounds, colliders, pivots, static flags and memory budget reviewed.
- **G4 — Scene:** explicit placement and prefab references, no conflict with Landing.json and existing outpost, screenshot diff approved.
- **G5 — Runtime:** Chapter01 objectives/patrols/save/load/occlusion tested in Unity Editor and Android device build; performance budget verified.

این commit فقط G0 را برای ده تصویر مرجع برآورده می‌کند. G1–G5 هنوز انجام نشده‌اند.
