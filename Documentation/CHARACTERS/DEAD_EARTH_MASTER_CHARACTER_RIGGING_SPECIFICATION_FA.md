# DEAD-EARTH — سند مرجع جامع ریگ، اسکلت، دفرمیشن و انیمیشن کاراکترها

**شناسه سند:** DE-CHAR-RIG-MASTER-001  
**وضعیت:** استاندارد فنی پیشنهادی برای پذیرش تولید؛ هنوز به‌معنای نصب پکیج، ساخت Rig Asset یا تأیید Runtime نیست  
**نسخه سند:** 1.0  
**تاریخ:** 2026-12-27  
**پروژه مرجع:** DEAD-EARTH  
**موتور:** Unity 6000.7.1f1  
**Render Pipeline:** URP 17.7.0  
**پلتفرم هدف:** Android، اجرای آفلاین  
**فرمت موجود در کاتالوگ تولید:** GLB / glTF 2.0  
**Importer ثبت‌شده:** glTFast 6.21.0  
**جهت هنری:** واقع‌گرایی سینمایی بقا در ساحل جنوبی خزر، خلیج Red Bay، مازندران الهام‌گرفته، جنگل هیرکانی، باران، رطوبت، گل، نمک و تجهیزات مستعمل

---

## 0. هدف و مرز این سند

این سند، قرارداد مرجع فنی ریگ کاراکترهای DEAD-EARTH است. هدف آن تعیین یک معماری قابل تولید، قابل تست، قابل توسعه و قابل اتصال به Runtime فعلی پروژه است؛ نه صرفاً ارائه یک لیست از استخوان‌ها یا نام‌بردن از چند قابلیت IK.

این استاندارد باید برای موارد زیر استفاده شود:

1. طراحی اسکلت و استخوان‌بندی کاراکترهای انسان‌نما؛
2. ساخت Authoring Rig در نرم‌افزار DCC؛
3. تولید و اصلاح Deformation Skeleton؛
4. تعریف Skin Weight و Corrective Deformation؛
5. ساخت و نگهداری کنترل‌های FK/IK؛
6. ساخت Facial Rig و سیستم نگاه؛
7. تولید انیمیشن‌های Locomotion، Combat، Interaction، Injury، Recovery و Cinematic؛
8. Retarget کردن Clipها به Avatarهای معتبر؛
9. ساخت Runtime Rig در Unity؛
10. اتصال به ActorAnatomyRig، ActorEmbodiment و FieldActor موجود؛
11. بهینه‌سازی برای Android و چهار سطح LOD پروژه؛
12. تعریف Gateهای پذیرش فنی و شواهد لازم برای تأیید هر کاراکتر؛
13. فراهم‌کردن Promptهای دقیق و زمینه‌مند برای تولید مدل، ریگ، اصلاح اسکلت، انیمیشن و کنترل کیفیت با ابزارهای AI و DCC.

این سند **تأیید نمی‌کند** که تمام قابلیت‌های توصیف‌شده هم‌اکنون در پروژه پیاده‌سازی شده‌اند. تفکیک زیر الزامی است:

- **موجود و تأییدشده در مخزن:** کد یا قرارداد فعلی که در فایل‌های موجود دیده شده است.
- **هدف معماری:** قابلیتی که این سند برای نسخه نهایی تعریف می‌کند.
- **نیازمند پیاده‌سازی:** کدی که باید بعداً نوشته یا توسعه داده شود.
- **نیازمند اعتبارسنجی Editor/Device:** چیزی که صرفاً با مشاهده کد یا JSON تأیید نمی‌شود.

### معیار موفقیت

یک Rig فقط زمانی پذیرفته است که:
- ساختار استخوانی معتبر داشته باشد؛
- Mesh واقعاً به اسکلت Skin شده باشد؛
- در Poseهای شدید شکست دفرمیشن نداشته باشد؛
- Avatar یا Generic Rig مناسب داشته باشد؛
- Clipهای موردنیاز بدون خطای Retarget اجرا شوند؛
- دست و پا در تعامل با زمین، سلاح و اشیا تماس معتبر داشته باشند؛
- در Encounter واقعی Chapter 01 به مسیر حرکتی، AI، Health و Combat موجود متصل شود؛
- LOD و بودجه Runtime را پاس کند؛
- روی دستگاه Android هدف با شواهد اندازه‌گیری‌شده تأیید شود.

---

# 1. وضعیت تأییدشده پروژه و قراردادهای غیرقابل‌چشم‌پوشی

## 1.1. محیط واقعی

| مورد | وضعیت مشاهده‌شده |
|---|---|
| Unity Editor | 6000.7.1f1 |
| Render Pipeline | URP 17.7.0 |
| مدل مرجع ورودی | GLB / glTF 2.0 |
| glTFast | 6.21.0 در Packages/manifest.json |
| Unity Test Framework | 1.8.0 |
| هدف عملکردی | Android / آفلاین / هدف اولیه 30 FPS |
| Character Catalog | Expansion20.json |
| Production Manifest | ProductionManifestV1.json |
| Semantic Rig Resolver | ActorAnatomyRig.cs |
| Procedural Body Layer | ActorEmbodiment.cs |
| Actor Integration | FieldActor.cs |
| Physiology Model | ActorPhysiologyModel.cs |

## 1.2. کدهای موجودی که باید حفظ و توسعه داده شوند

### ActorAnatomyRig

مسیر: **Assets/Scripts/Characters/ActorAnatomyRig.cs**

وضعیت موجود:
- استخوان‌های معنایی را از Humanoid Animator و HumanBodyBones دریافت می‌کند.
- برای Generic و Legacy hierarchy از Aliasهای نام‌گذاری استفاده می‌کند.
- Finger Boneها را از Humanoid mapping یا نام استخوان‌ها جمع‌آوری می‌کند.
- برای انسان، آلوده و چهارپا طبقه‌بندی معنایی دارد.
- استخوان‌های مرکزی انسان و چهارپا را برای Completeness می‌شمارد.
- در نبود Root، خروجی خالی و امن می‌دهد.

محدودیت فعلی:
- Completeness فعلی بر مبنای Resolve شدن 17 Landmark اصلی است؛ این عدد به‌تنهایی Rig Acceptance نیست.
- وجود Twist، Scapula، Corrective، Bind Pose معتبر، Skin Weight، Facial Blend Shape، Weapon Socket یا IK Target را به‌طور کامل تأیید نمی‌کند.
- از نام استخوان نمی‌توان موقعیت درست آناتومیک را به‌صورت قطعی نتیجه گرفت.
- Resolver نباید برای استخوان گم‌شده Transform صوری بسازد یا استخوان نامرتبط را به Slot اشتباه وصل کند.

توسعه موردنیاز:
- توسعه ActorBone برای Clavicle، Scapula، Twist، Toe، Jaw، Eye، WeaponMount و Slotهای جدید؛
- اعتبارسنجی Parent Chain و جهت محور استخوان؛
- بررسی طول استخوان، صفر نبودن Scale، Transformهای تکراری و Mapping مبهم؛
- گزارش دقیق Missing/Optional/Invalid؛
- تفکیک «پیدا شدن Bone» از «تأیید عملکرد Deformation».

### ActorEmbodiment

مسیر: **Assets/Scripts/Characters/ActorEmbodiment.cs**

وضعیت موجود:
- سرعت و شتاب از CharacterController، NavMeshAgent یا حرکت Transform نمونه‌برداری می‌شود.
- لایه Procedural روی Clipهای موجود، حرکت‌های تکمیلی بدن اعمال می‌کند.
- Gait، حرکت مخالف دست و پا، Pelvis Bob، Lean، Posture، Finger Curl و نگاه محدود دارد.
- Actionهایی مانند Idle، Walk، Run، Crouch، Sit، Interact، Pickup، Carry، Jump، Fall، Land، Hit، Listen، Inspect، Search، Signal، Escort و Reflect را می‌شناسد.
- با ActorPhysiologyModel، برخی متغیرهای فشار، خستگی، تنفس، تعادل و آسیب را مرتبط می‌کند.
- از LateUpdate برای لایه فعلی Pose استفاده می‌کند.

ریسک ادغام:
Animator، Animation Rigging و ActorEmbodiment نباید بدون قرارداد مالکیت، هم‌زمان یک Transform را بازنویسی کنند. این حالت می‌تواند باعث انباشت Offset، وابستگی به Execution Order و اختلاف Pose شود.

قرارداد آینده:
ActorEmbodiment باید عمدتاً **پارامتر، Action، Target، شدت و وزن لایه‌ها** را تولید کند. حل نهایی Constraintها باید توسط Rig Runtime انجام شود. اگر برای یک استخوان Procedural Transform Write حفظ می‌شود، باید مالکیت آن، مرحله اجرا و مسیر حذف Offset قبلی صریح باشد. هر Transform در هر مرحله ارزیابی، یک نویسنده نهایی مشخص دارد.

### FieldActor

مسیر: **Assets/Scripts/Characters/FieldActor.cs**

وضعیت موجود:
- مدل را از FieldModels دریافت می‌کند.
- Animator و Legacy Animation را هر دو پشتیبانی می‌کند.
- Skeleton Root را تشخیص می‌دهد.
- Weapon Mount را از Mountهای نام‌گذاری‌شده یا دست راست پیدا می‌کند.
- ActorEmbodiment، Health، Weapon، Combat Brain، Movement و Environment Probe را به Actor متصل می‌کند.
- انیمیشن‌های State-based مانند Idle، Walk، Run، Aim، Fire، Reload، Listen و Search را Resolve می‌کند.

قرارداد آینده:
- FieldActor مسیر اتصال یک Actor به بازی باقی می‌ماند.
- سیستم جدید نباید یک Actor Root یا AI Brain موازی بسازد.
- Animator Controller جدید باید State Aliasهای مصرف‌شده فعلی را حفظ کند.
- Legacy Animation تا زمان مهاجرت و پذیرش هر مدل باید سالم بماند.
- WeaponMount و مسیرهای Attach موجود نباید شکسته شوند.

### FieldModels — محدودیت حیاتی Import

مسیر: **Assets/Scripts/World/FieldModels.cs**

این نکته برای تمام تولیدهای بعدی تعیین‌کننده است:

FieldModels یک GLB-derived custom reader محدود برای بخشی از مدل‌های بسته‌بندی‌شده فعلی است. Reader فعلی Node، Mesh Data محدود، Position/Color و Clipهای محدود را می‌خواند و مسیرهای Legacy/Bytes را پشتیبانی می‌کند؛ اما یک Importer عمومی Skinned Character برای GLTF Skin، Bind Pose، Bone Weights، SkinnedMeshRenderer و کل چرخه Deformation نیست.

مسیر Native Prefab برای کاراکترهای واردشده وجود دارد:

**Resources/Models/Imported/Characters/<modelName>**

این مسیر با مسیر Bytes قدیمی متفاوت است. قرار دادن یک GLB دلخواه در Resources/Models به معنای ساخته‌شدن Avatar، SkinnedMeshRenderer، Rig، Prefab یا انیمیشن قابل پخش نیست.

هر کاراکتر جدید باید از مسیر Import واقعی و تأییدشده عبور کند. هیچ‌گاه برای افزایش شمار مدل‌های آماده، Mesh یا Skeleton صوری نسازید.

### Ajax Rigged Candidate

فایل‌های مرجع:
- **Documentation/CHARACTERS/AJAX_HUMANOID_INTEGRATION.md**
- **Assets/Editor/AjaxRiggedCandidateTools.cs**

قرارداد موجود:
- مدل Ajax Rigged به‌صورت Candidate جدا ساخته می‌شود.
- Avatar باید Valid و Humanoid باشد.
- حداقل یک SkinnedMeshRenderer باید وجود داشته باشد.
- Clipها به Animator Controller متصل می‌شوند.
- Active Ajax Prefab در فرآیند Candidate Build نباید بازنویسی شود.
- جزئیات هویتی و ظاهری Ajax از جمله چهره، خالکوبی‌ها، لباس و تجهیزات قفل هستند.

این روش Additive Candidate باید الگوی امن Import برای کاراکترهای جدید باشد؛ نه مجوز ویرایش یا جایگزینی خودکار مدل فعال.

## 1.3. تست‌های موجود و شکاف آن‌ها

مسیر: **Assets/Tests/EditMode/ActorAnatomyRigTests.cs**

تست‌های فعلی شامل:
- Resolve کردن Humanoid Generic با نام استخوان‌ها؛
- Resolve کردن Finger Boneها؛
- تشخیص چهارپا و پاهای جلو/عقب؛
- Override صریح Species؛
- ایمنی Root خالی؛
- رفتار Action Override و Interaction Cue.

تست‌های زیر هنوز باید به مجموعه پذیرش اضافه شوند:
- Humanoid Avatar Mapping واقعی؛
- Bind Pose و Bone Weight؛
- Twist Deformation؛
- Shoulder/Scapula Deformation؛
- Elbow/Knee Extreme Pose؛
- Foot Plant و Sliding؛
- Weapon Grip و Reload Contact؛
- Constraint Layer Order؛
- Animator/RigBuilder/ActorEmbodiment ownership؛
- Ragdoll-to-Animation Recovery؛
- Facial Blend Shape Range و تداخل Viseme/Expression؛
- LOD transition، Culling و Android performance.

---

# 2. اصول معماری نهایی

## 2.1. چهار لایه مستقل و متصل

### A. Authoring Rig — ریگ کنترل انیماتور

در Blender/Maya یا DCC مشابه ساخته می‌شود.

شامل:
- FK/IK Controls؛
- Pole Vectors و Hints؛
- Space Switching؛
- Hand/Foot Effectors؛
- Body/Spine/Clavicle Controls؛
- Facial Controls؛
- Weapon/Prop Controls؛
- Pose Correctives Preview؛
- Control Shapes و Custom Properties.

قانون: Control Boneها و Mechanism Boneهای مخصوص DCC نباید بدون دلیل به Runtime Skeleton صادر شوند.

### B. Deformation Skeleton — اسکلت تغییر شکل

اسکلت واقعی Skin شده به Mesh:
- استخوان‌های Deform؛
- Bind Pose؛
- Parent Hierarchy؛
- Skin Weights؛
- Twist Distribution؛
- Root/Hips Contract؛
- پشتیبانی Corrective Shape و Blend Shape.

این لایه خروجی اصلی برای انیمیشن و Skin Deformation است.

### C. Runtime Rig — ریگ اجرایی Unity

مسئول اصلاح Clip در حین بازی:
- Foot Grounding؛
- Two-Bone IK؛
- Hand IK؛
- Weapon Aim؛
- Interaction Reach؛
- Look At؛
- Balance/Posture Offset؛
- Attachment Follow-through؛
- محدودیت‌های Runtime و LOD.

این لایه نباید کنترل‌های Authoring Rig را به شکل خام وارد بازی کند.

### D. Semantic Character Interface — رابط معنایی

یک API پایدار بین Game Code و Skeleton:

~~~text
Actor
├── Root
├── Pelvis
├── Spine
├── Chest
├── Neck
├── Head
├── LeftHand
├── RightHand
├── LeftFoot
├── RightFoot
├── LeftEye
├── RightEye
├── WeaponMount
├── BackpackMount
├── RadioMount
└── InteractionTargets
~~~

Game Code باید Landmark معنایی را درخواست کند، نه اینکه در هر فایل به نام خام Bone وابسته شود.

## 2.2. Single Writer / Evaluation Ownership

برای هر Transform مشخص شود کدام سیستم مالک Pose نهایی آن است.

قرارداد:
1. Animator، Pose اصلی Clip را تولید می‌کند.
2. Runtime Rig Constraints، اصلاحات تعریف‌شده را در Playable Graph اعمال می‌کنند.
3. ActorEmbodiment پارامترها و وزن‌ها را به Rig می‌دهد؛ نوشتن مستقیم Transform فقط با استثنای مستند.
4. فیزیک فقط در حالت Ragdoll مالک Rigidbody Pose است.
5. Attachmentها از Socket یا Constraint مشخص پیروی می‌کنند.
6. هنگام انتقال Animator ↔ Ragdoll، مالکیت Pose باید در یک Transition کنترل‌شده منتقل شود.

نوشتن بی‌قرارداد روی یک Bone از چند سیستم ممنوع است.

## 2.3. قرارداد فضای مختصات

قرارداد DCC برای تحویل به Unity:
- Up Axis: +Y
- Forward Axis: +Z
- Right Axis: +X
- واحد اندازه‌گیری: متر
- Scale نهایی Root: 1,1,1
- Rotation و Scale غیرضروری روی Armature/Mesh قبل Export Apply شود.
- Character در Bind Pose رو به جلو باشد.
- جهت Mirror و علامت Left/Right پس از Import با تست تصویری بررسی شود.
- Root و Hips نباید یکی فرض شوند.
- هیچ Clip نباید ناخواسته Scale Bone را انیمیت کند.

اگر Exporter یا Importer تبدیل مختصات انجام می‌دهد، خروجی واقعی در Unity مرجع است؛ نه فقط تنظیمات Export.

---

# 3. Skeleton استاندارد انسان‌نما

## 3.1. Hierarchy مرجع

این Hierarchy برای انسان‌های BLACKTIDE، SURVIVORS، انسان‌نماهای INFECTED و Player قابل استفاده است. Skeleton نهایی هر کاراکتر می‌تواند بخشی از Boneهای Optional را نداشته باشد، اما قرارداد Core باید حفظ شود.

~~~text
Root
└── Hips
    ├── Spine
    │   └── Spine1
    │       └── Chest
    │           └── UpperChest
    │               ├── Neck
    │               │   └── Head
    │               │       ├── Jaw
    │               │       ├── Eye_L
    │               │       └── Eye_R
    │               │
    │               ├── Clavicle_L
    │               │   └── Scapula_L
    │               │       └── UpperArm_L
    │               │           ├── UpperArmTwist_L
    │               │           └── Forearm_L
    │               │               ├── ForearmTwist_L
    │               │               └── Hand_L
    │               │                   ├── ThumbProximal_L
    │               │                   ├── ThumbIntermediate_L
    │               │                   ├── ThumbDistal_L
    │               │                   ├── IndexProximal_L
    │               │                   ├── IndexIntermediate_L
    │               │                   ├── IndexDistal_L
    │               │                   ├── MiddleProximal_L
    │               │                   ├── MiddleIntermediate_L
    │               │                   ├── MiddleDistal_L
    │               │                   ├── RingProximal_L
    │               │                   ├── RingIntermediate_L
    │               │                   ├── RingDistal_L
    │               │                   ├── LittleProximal_L
    │               │                   ├── LittleIntermediate_L
    │               │                   └── LittleDistal_L
    │               │
    │               └── Clavicle_R
    │                   └── Scapula_R
    │                       └── UpperArm_R
    │                           ├── UpperArmTwist_R
    │                           └── Forearm_R
    │                               ├── ForearmTwist_R
    │                               └── Hand_R
    │                                   └── Finger Chains R
    │
    ├── Thigh_L
    │   ├── ThighTwist_L
    │   └── Calf_L
    │       ├── CalfTwist_L
    │       └── Foot_L
    │           └── Toe_L
    │
    └── Thigh_R
        ├── ThighTwist_R
        └── Calf_R
            ├── CalfTwist_R
            └── Foot_R
                └── Toe_R
~~~

توضیح:
- Finger Chains سمت راست باید همان ساختار سمت چپ را داشته باشد.
- Palm/Metacarpal Support Boneها فقط در صورت نیاز واقعی به فرم کف دست اضافه شوند.
- Facial Boneهای اضافه جایگزین Blend Shapeهای صورت نیستند.
- Boneهای لباس، بند، دم یا اجزای ثانویه به Skeleton اصلی فقط در صورت نیاز دفرمیشن اضافه شوند.
- تمام Boneهای کمکی باید نام، Parent، Rest Pose و دلیل حضور مستند داشته باشند.

## 3.2. Bone Budget مرجع

این بودجه، طراحی اولیه است و باید روی اولین Character Benchmark در DCC و Unity اندازه‌گیری شود.

| گروه | تعداد پیشنهادی |
|---|---:|
| Root، Hips، Spine، Chest، Neck، Head، Jaw، دو Eye | 11 |
| دو بازو: Clavicle، Scapula، UpperArm، UpperArmTwist، Forearm، ForearmTwist، Hand | 14 |
| دو پا: Thigh، ThighTwist، Calf، CalfTwist، Foot، Toe | 12 |
| سه Segment برای هر پنج انگشت در دو دست | 30 |
| **Core با انگشت‌ها** | **67** |
| Palm/Metacarpal Support، پنج عدد برای هر دست | 10 |
| **Master Reference پیشنهادی با Palm Support** | **77** |
| ظرفیت Optional تا سقف پروفایل انسانی 90 | 13 |

بودجه پروژه:
- Humanoid رزمی و غیرنظامی: حداکثر 90 Bone طبق Production Manifest فعلی.
- Infected Humanoid: حداکثر 100 Bone طبق Production Manifest فعلی.
- این عدد فقط Deformation Skeleton را می‌شمارد؛ Control Targetها، IK Hintها، Rig GameObjectها و Attachment Transformها Bone Deform محسوب نمی‌شوند.
- اگر کاراکتر واقعاً به Bone اضافه نیاز دارد، باید علت، هزینه، LOD و تست آن ثبت شود. پر کردن بودجه صرفاً برای افزایش تعداد Bone ممنوع است.

## 3.3. Bone Naming

نام‌گذاری پیشنهادی:
- Root
- Hips
- Spine
- Spine1
- Chest
- UpperChest
- Neck
- Head
- Jaw
- Eye_L / Eye_R
- Clavicle_L / Clavicle_R
- Scapula_L / Scapula_R
- UpperArm_L / UpperArm_R
- UpperArmTwist_L / UpperArmTwist_R
- Forearm_L / Forearm_R
- ForearmTwist_L / ForearmTwist_R
- Hand_L / Hand_R
- Thigh_L / Thigh_R
- ThighTwist_L / ThighTwist_R
- Calf_L / Calf_R
- CalfTwist_L / CalfTwist_R
- Foot_L / Foot_R
- Toe_L / Toe_R

برای Humanoid Avatar:
- Mapping در Model Importer باید دستی یا خودکار بررسی شود.
- نام‌گذاری صحیح به‌تنهایی Avatar معتبر ایجاد نمی‌کند.
- Boneهای استاندارد Unity HumanBodyBones باید درست Map شوند.
- استخوان‌های Twist، Scapula و Palm Support باید خارج از Slotهای استاندارد، ولی در Hierarchy سازگار باقی بمانند.

## 3.4. Root و Hips

Root:
- جابه‌جایی کلی در فضای Actor؛
- محل قرارداد Root Motion؛
- مبنای قرارگیری روی NavMesh/CharacterController؛
- مرجع World Orientation.

Hips:
- انتقال وزن بدن؛
- چرخش لگن؛
- Pelvis Bob؛
- تغییر وضعیت تعادل؛
- خم‌شدن و بلندشدن.

قانون Gameplay:
- دشمن متحرک با NavMeshAgent نباید هم‌زمان از NavMesh و Root Motion جابه‌جایی کامل بگیرد.
- Root Motion برای Cinematic یا Interactionهای Authored فقط با Motion Driver مشخص فعال شود.
- Clipهای Locomotion پایه در مسیر فعلی Actorها ترجیحاً In-Place باشند، مگر مسیر حرکت و مالکیت Root Motion به‌صورت رسمی تعیین شده باشد.

## 3.5. Spine و Chest

سیستم Spine باید بتواند:
- Forward Flexion؛
- Backward Extension؛
- Lateral Flexion؛
- Axial Rotation؛
- Compression؛
- Extension؛
- Counter Rotation؛
- تغییر Posture بر اثر خستگی، وزن تجهیزات و فشار روایی.

چرخش سر به سمت هدف نباید فقط روی Neck اعمال شود. سهم چرخش باید بین Pelvis، Spine، Chest، Neck و Head تقسیم شود.

توزیع ابتدایی:

~~~text
PelvisYawWeight = 0.10
SpineYawWeight  = 0.20
ChestYawWeight  = 0.30
NeckYawWeight   = 0.20
HeadYawWeight   = 0.20
Sum              = 1.00
~~~

این مقادیر فقط Initial Tuning هستند. باید برای زاویه هدف، سرعت حرکت، حالت سلاح، محدودیت بدن و نوع انیمیشن اصلاح شوند. در Runtime، Quaternion و محدودیت مفاصل مبناست؛ جمع مستقیم Euler زاویه‌ها روش نهایی نیست.

## 3.6. Shoulder، Clavicle و Scapula

برای شانه واقعی، چرخاندن UpperArm به‌تنهایی کافی نیست.

حرکات موردنیاز:
- Shoulder Elevation / Depression؛
- Scapular Protraction / Retraction؛
- Scapular Upward / Downward Rotation؛
- بازشدن بازو در Abduction؛
- خم‌شدن بازو در Flexion؛
- چرخش داخلی/خارجی؛
- تطبیق شانه با Aim و وزن تجهیزات.

پذیرش:
- Arm Raise در زاویه‌های مختلف؛
- دست پشت سر؛
- دست روی قفسه سینه؛
- Aim دو دستی؛
- حمل کوله؛
- بلندکردن جسم؛
- واکنش به ضربه.

## 3.7. Twist Bones

Twist Bone برای توزیع چرخش روی طول اندام استفاده می‌شود، نه برای جایگزینی Weight Painting.

گروه‌ها:
- UpperArmTwist؛
- ForearmTwist؛
- ThighTwist؛
- CalfTwist.

باید:
- محور محلی استخوان درست تعریف شود؛
- Twist فقط حول محور طولی اندام توزیع شود؛
- Weightهای Vertex نزدیک اندام به‌صورت نرم منتقل شوند؛
- چرخش 90، 135 و 180 درجه در Viewer بررسی شود؛
- آرنج/زانو در حالت خمیده نیز تست شود.

---

# 4. FK / IK / Full-Body Solve

## 4.1. FK

کاربرد:
- انیمیشن‌های Authored؛
- حرکات سینمایی؛
- ژست‌های دقیق؛
- دست و انگشتان؛
- Gestureهای صورت و بدن.

هر FK Chain باید محورهای محلی مشخص، Rotation Limit منطقی و Rest Pose معتبر داشته باشد.

## 4.2. IK

برای هر بازو:
- Hand Target؛
- Elbow Hint؛
- Position Weight؛
- Rotation Weight؛
- IK/FK Blend؛
- Stretch Limit؛
- Target Space؛
- Pole Vector Space؛
- Grip Offset.

برای هر پا:
- Foot Target؛
- Knee Hint؛
- Ankle Rotation؛
- Toe Pivot؛
- Plant Weight؛
- Heel/Toe Roll؛
- Ground Offset؛
- Slope Alignment.

قواعد:
- IK Target خارج از Skeleton Deform و در Control Hierarchy مستقل باشد.
- Hint باید در وضعیت‌های مختلف قابل پیش‌بینی باشد.
- Targetهای نامعتبر نباید باعث NaN یا پرش Pose شوند.
- Transition بین FK و IK باید Match Pose انجام دهد؛ صرفاً تغییر وزن IK کافی نیست.

## 4.3. Full-Body IK

Full-Body IK با Two-Bone IK برابر نیست.

نمونه‌های نیازمند حل تمام بدن:
- بالا رفتن از مانع؛
- گرفتن لبه دیوار؛
- حمل جسم حجیم؛
- کشیدن یک در؛
- نگه‌داشتن یک NPC؛
- عبور از فضای تنگ؛
- هل‌دادن جسم سنگین.

حل‌گر باید:
- چند End Effector را هم‌زمان بررسی کند؛
- محدودیت مفصل را حفظ کند؛
- تغییر وضعیت تنه و لگن را توزیع کند؛
- وزن هر Constraint را بپذیرد؛
- از کشیدگی غیرواقعی اندام جلوگیری کند؛
- وضعیت Rest Pose را در حل دخالت دهد.

Unity Animation Rigging مجموعه Constraintهای مفیدی دارد، اما نباید وجود یک Constraint داخلی با نام Full Body IK فرض شود. برای حل Full Body باید یک Solver اختصاصی یا ابزار ثالث معتبر انتخاب و مجوز/هزینه آن بررسی شود. نسخه اولیه می‌تواند با چند Constraint و Poseهای Authored پیاده شود؛ تعاملات پیچیده‌تر به Solver واقعی نیاز دارند.

---

# 5. Foot Rig و تماس با زمین

محیط DEAD-EARTH شامل خاک خیس، گل، سنگ، آسفالت تخریب‌شده، پله، چوب خیس و سطح شیب‌دار است. Foot Rig باید با این نوع سطح‌ها کار کند.

## 5.1. اجزا

- Foot IK؛
- Foot Plant؛
- Heel Pivot؛
- Toe Pivot؛
- Toe Flex؛
- Ankle Alignment؛
- Ground Normal Alignment؛
- Slope Compensation؛
- Step Height؛
- Foot Roll؛
- Knee Hint؛
- Foot Lock؛
- Ground Probe؛
- Contact Curve.

## 5.2. Ground Probe

Raycast/SphereCast باید:
- از محدوده نزدیک پا اجرا شود؛
- LayerMask و Trigger Policy مشخص داشته باشد؛
- فاصله Probe را بر اساس قد و سرعت کاراکتر تنظیم کند؛
- روی پله و لبه ناهموار رفتار پایدار داشته باشد؛
- سطح‌های غیرقابل‌راه‌رفتن را با هر برخوردی اشتباه نگیرد.

فرمول موقعیت هدف:

~~~text
FootTargetPosition = HitPoint + HitNormal * SoleClearance
~~~

جهت پا باید از ترکیب جهت انیمیشن و نرمال سطح ساخته شود؛ قفل‌کردن کامل Rotation روی Normal معمولاً روی سطح‌های تیز و پله‌ها غیرطبیعی است.

## 5.3. Foot Plant و قفل پا

هر Clip مهم باید Curve تماس داشته باشد:
- LeftFootContact؛
- RightFootContact؛
- LeftFootRoll؛
- RightFootRoll.

در بازه تماس:
- موقعیت World پا Cache شود؛
- Root/Body حرکت کند اما پای کاشته‌شده تا حد مجاز ثابت بماند؛
- اگر Reach غیرممکن شد، وزن Plant نرم کاهش یابد؛
- پا از کشیدگی نامحدود جلوگیری کند.

## 5.4. معیارهای تست

- روی سطح تخت؛
- شیب مثبت و منفی؛
- پله؛
- سنگ پراکنده؛
- گل و سطح ناهموار؛
- شروع و توقف؛
- چرخش سریع؛
- حرکت پهلو؛
- Crouch و Stand؛
- حمل بار.

مقادیر پذیرش پیشنهادی اولیه:
- Sliding پای کاشته‌شده در تست ثابت: حداکثر 0.02m؛
- Foot Penetration قابل‌مشاهده: صفر در تست‌های استاندارد؛
- IK Position Error در تست ایستا: هدف 0.01m؛
- هر مقدار نهایی باید با Camera Distance، Scale و نوع سطح Benchmark شود.

---

# 6. Hand، Finger و Grip Rig

## 6.1. Finger Anatomy

برای هر دست:
- Thumb؛
- Index؛
- Middle؛
- Ring؛
- Little/Pinky.

هر انگشت اصلی دارای سه Segment قابل انیمیت است. Thumb دارای سه Segment مخصوص خود است. Palm Support Bone فقط در صورت نیاز واقعی به Deformation اضافه شود.

## 6.2. کنترل‌های دست

- Finger Curl؛
- Finger Spread؛
- Finger Splay؛
- Thumb Opposition؛
- Thumb Flexion؛
- Thumb Rotation؛
- Palm Arch؛
- Grip Strength؛
- Relaxed Hand Pose؛
- Finger Tip Rotation؛
- Finger Contact؛
- Individual Finger FK؛
- Hand Pose Blend.

## 6.3. Grip Library

حداقل Poseها:
- Relaxed Open Hand؛
- Relaxed Closed Hand؛
- Rifle Primary Grip؛
- Rifle Support Grip؛
- Pistol Grip؛
- Radio Grip؛
- Flashlight Grip؛
- Medkit Grip؛
- Door Handle Grip؛
- Backpack Strap Grip؛
- Heavy Object Grip؛
- Climbing Edge Grip؛
- Dragging Grip؛
- Interaction Pointing Pose.

هر Grip باید:
- سمت دست مشخص داشته باشد؛
- Local Offset داشته باشد؛
- Rotation Offset داشته باشد؛
- Finger Curl مستقل داشته باشد؛
- Hand IK Target داشته باشد؛
- Weight Blend داشته باشد؛
- با حداقل یک Mesh واقعی تست شود.

## 6.4. Weapon Attachment Contract

~~~text
Weapon
├── PrimaryGrip
├── SecondaryGrip
├── Sight
├── Muzzle
├── Magazine
├── ReloadSocket
└── HandIKTargets
~~~

قرارداد:
1. سلاح از طریق Socket اصلی به دست اصلی متصل می‌شود.
2. دست پشتیبان از طریق IK به SecondaryGrip می‌رسد.
3. Aim ابتدا جهت بالاتنه/سلاح را حل می‌کند.
4. سپس دست‌های IK روی Grip قفل می‌شوند.
5. Finger Pose با Grip Mode فعال می‌شود.
6. هنگام Reload، دست از Grip پشتیبان جدا شده و به Magazine/ReloadSocket می‌رسد.
7. پس از پایان Reload، Grip به‌صورت Blend بازسازی می‌شود.

از ساخت Dependency Cycle ممنوع است؛ Primary Grip نباید از دست پشتیبان تغذیه شود، در حالی که دست پشتیبان هم به Transform متحرک همان سلاح وابسته است.

---

# 7. Aim، Upper Body و Weapon Rig

Aim باید در کل بدن توزیع شود.

پارامترها:
- AimTarget؛
- AimWeight؛
- AimYaw؛
- AimPitch؛
- PelvisAimWeight؛
- SpineAimWeight؛
- ChestAimWeight؛
- HeadAimWeight؛
- WeaponAlignmentWeight؛
- LeftHandIKWeight؛
- RightHandIKWeight.

حالات لازم:
- Aim Idle؛
- Aim Walk؛
- Aim Crouch؛
- Aim Left/Right؛
- Aim High/Low؛
- Aim Transition؛
- Aim Break؛
- Lower/Raise Weapon؛
- Fire Recoil؛
- Reload؛
- Weapon Swap.

## 7.1. Recoil

Recoil از چند لایه تشکیل می‌شود:
1. Weapon Local Kick؛
2. Hand/Wrist Reaction؛
3. Forearm Reaction؛
4. UpperArm/Shoulder Reaction؛
5. محدودیت Chest؛
6. Recovery Spring/Curve.

شدت باید به موارد زیر وابسته باشد:
- نوع سلاح؛
- وزن سلاح؛
- وضعیت ایستاده/نشسته؛
- Grip Mode؛
- سرعت تکرار شلیک؛
- وضعیت آسیب یا خستگی.

Recoil Gameplay، Muzzle Flash و Damage Logic نباید از انیمیشن به‌عنوان منبع حقیقت گرفته شوند. انیمیشن فقط Presentation است؛ زمان و نتیجه شلیک باید از Weapon/Combat System موجود بیاید.

---

# 8. Facial Rig، FACS، Viseme و Eye Rig

## 8.1. Face Architecture

برای Hero و NPCهای داستانی:
- Blend Shapeهای صورت به‌عنوان لایه اصلی Expression؛
- Bone/Jointهای صورت فقط برای بخش‌هایی که مزیت روشن دارند؛
- Jaw Rotation؛
- Eye Pivots؛
- Eyelid Controls؛
- Tongue فقط برای Shotهای نزدیک/دیالوگ لازم؛
- Brow/Face Correctives؛
- LOD صورت.

برای NPCهای دور:
- Expression Set محدود؛
- Blink ساده؛
- Eye Direction محدود یا خاموش؛
- بدون هزینه دائمی Viseme و Facial Solver در فاصله دور.

## 8.2. Action Units پیشنهادی FACS

این‌ها نام کانال‌های تولیدی هستند؛ ترکیب دقیق باید روی Mesh واقعی تعریف و تست شود.

- AU01 Inner Brow Raise
- AU02 Outer Brow Raise
- AU04 Brow Lower
- AU05 Upper Lid Raise
- AU06 Cheek Raise
- AU07 Lid Tighten
- AU09 Nose Wrinkle
- AU10 Upper Lip Raise
- AU12 Lip Corner Pull
- AU14 Dimpler
- AU15 Lip Corner Depress
- AU17 Chin Raise
- AU20 Lip Stretch
- AU23 Lip Tighten
- AU24 Lip Press
- AU25 Lips Part
- AU26 Jaw Drop
- AU27 Mouth Stretch
- AU43 Eye Closure

توجه: نام AU به‌تنهایی تضمین‌کننده Expression درست نیست. عدم تقارن، شدت، زمان‌بندی و تعامل کانال‌ها باید بررسی شوند.

## 8.3. Viseme Set

حداقل کانال‌های شکل دهان:
- AI؛
- E؛
- O؛
- U؛
- FV؛
- L؛
- MBP؛
- WQ؛
- CH؛
- SZ؛
- TH؛
- REST.

Amplitude صدا به‌تنهایی Lip Sync نیست. زمان‌بندی Viseme باید از Audio/Phoneme Alignment یا منبع مناسب گفتار استخراج شود.

## 8.4. Eye Rig

- Eye_L / Eye_R؛
- Eye Target؛
- Pupil Direction؛
- Eye Convergence؛
- Upper/Lower Eyelid؛
- Blink Controller؛
- Saccade؛
- Gaze Offset؛
- Head Follow؛
- Temporary Focus Target.

رفتار:
- نگاه به هدف؛
- نگاه به صدای شنیده‌شده؛
- نگاه کوتاه به دست/سلاح؛
- نگاه به شیء تعاملی؛
- نگاه به زمین؛
- Blink نامنظم؛
- Saccade کنترل‌شده؛
- هماهنگی ناقص و طبیعی چشم و سر.

## 8.5. Expression Library

حداقل حالت‌ها:
- Neutral؛
- Alert؛
- Suspicious؛
- Fear؛
- Controlled Anger؛
- Pain؛
- Fatigue؛
- Confusion؛
- Distrust؛
- Relief؛
- Shock؛
- Focus؛
- Sadness؛
- Determination.

Expressionها باید از ترکیب AUها ساخته شوند، نه یک Blend Shape با نام Emotion.

---

# 9. Skinning، Deformation، Twist و Corrective Shapes

## 9.1. Skin Weight

فرمول مفهومی Linear Blend Skinning:

~~~text
P_deformed = Sum( weight_i * BoneMatrix_i * P_bind )
Sum(weight_i) = 1
~~~

قواعد:
- وزن Vertexها Non-negative باشد؛
- مجموع Weightهای مؤثر هر Vertex برابر 1 شود؛
- Influenceهای بسیار کم حذف شوند؛
- حداکثر چهار Influence طبق Manifest فعلی؛
- Weightهای اطراف مفاصل به‌صورت پیوسته توزیع شوند؛
- Vertexهای Hard Seam بین لباس و بدن باید جداگانه تست شوند.

## 9.2. نواحی حساس

- Shoulder؛
- Armpit؛
- Elbow؛
- Wrist؛
- Palm؛
- Thumb Base؛
- Hip؛
- Groin؛
- Knee؛
- Ankle؛
- Neck؛
- Jaw؛
- Face/Neck Transition.

## 9.3. Corrective Blend Shapes

Correctiveها باید با Pose و زاویه مفصل مرتبط باشند:
- ShoulderRaised؛
- ArmAcrossChest؛
- ElbowDeepFlex；
- ForearmTwist；
- HipFlexion；
- KneeDeepFlex；
- Squat；
- TorsoTwist；
- NeckExtremeRotation；
- WristExtremeFlex；
- HandGripCorrective.

Weight Activation باید پیوسته و بدون Pop باشد:

~~~text
CorrectiveWeight = SmoothStep(StartAngle, EndAngle, JointAngle)
~~~

برای ترکیب چند مفصل، از Driver چندمتغیره یا Pose-Space logic استفاده شود. فعال‌کردن یک Corrective بر اساس یک زاویه، اگر وضعیت واقعی ترکیبی از چند مفصل است، کافی نیست.

## 9.4. Volume Preservation

حجم عضلات نباید با خم‌شدن مفصل به‌صورت غیرطبیعی فروبریزد.

روش‌های اولویت‌دار:
1. Topology درست؛
2. Skin Weight دقیق؛
3. Twist Bone؛
4. Corrective Blend Shape؛
5. Pose Space Deformation؛
6. Simulation فقط برای نیازهای مشخص و قابل توجیه.

استفاده از Bone بیشتر به‌تنهایی راه‌حل دفرمیشن نیست.

## 9.5. Muscle Deformation

گروه‌های قابل اصلاح در Authoring:
- Deltoid؛
- Biceps؛
- Triceps؛
- Forearm Flexors/Extensors؛
- Pectoralis؛
- Trapezius؛
- Latissimus Dorsi؛
- Rectus Abdominis؛
- Obliques؛
- Erector Spinae؛
- Quadriceps؛
- Hamstrings؛
- Gastrocnemius؛
- Soleus؛
- Gluteal Group؛
- Hip Flexors.

این بخش، هدف بصری دفرمیشن است؛ نه ادعای شبیه‌سازی واقعی فیبر عضله، تاندون، عصب یا پزشکی. در Runtime موبایل، Simulation مستقل تمام عضلات توصیه نمی‌شود.

---

# 10. Balance، Center of Mass و Body Mechanics

مرکز جرم مفهومی:

~~~text
COM = Sum(m_i * Position_i) / Sum(m_i)
~~~

در نسخه Runtime سبک می‌توان از Hips، Chest و چند Landmark اصلی استفاده کرد؛ لازم نیست جرم تمام Vertexهای Mesh محاسبه شود.

پارامترها:
- Forward Lean；
- Lateral Lean；
- Pelvis Offset；
- Chest Counter Rotation；
- Foot Support Confidence；
- Carry Load；
- Stagger Weight；
- Recovery Weight.

حرکات:
- Lean هنگام شتاب‌گیری؛
- Counter Lean هنگام توقف؛
- تغییر Posture با کوله سنگین؛
- تغییر Base of Support هنگام ایستادن روی یک پا؛
- حفظ تعادل در ضربه؛
- انتقال وزن در Squat؛
- کنترل فرود.

هیچ محاسبه Balance نباید با Root Motion/CharacterController در تضاد باشد.

---

# 11. Secondary Motion، Spring-Damper و Equipment

اجزای ثانویه:
- Head Lag；
- Neck Follow；
- Backpack；
- Straps；
- Radio Cable；
- Loose Pouches；
- Weapon Sling；
- Belt；
- Loose Cloth；
- Small Hair Clumps；
- Equipment Bounce.

مدل Spring-Damper:

~~~text
m * x_ddot + c * x_dot + k * x = F(t)
~~~

که در آن:
- m: جرم مؤثر؛
- c: میرایی؛
- k: سختی؛
- F(t): نیروی محرک.

قواعد:
- Simulation باید محدود و قابل خاموش‌کردن باشد.
- برای اجزای غیرقابل‌مشاهده، Update کاهش یا Disable شود.
- Interpolation و Fixed/Update Timing باید تعریف شود.
- Spring نباید با Animation Clip روی همان Transform رقابت کند.
- Collisionهای ثانویه باید بودجه و LayerMask مشخص داشته باشند.
- تجهیزات متصل به استخوان باید از Attachment Transform استفاده کنند، نه Bone Deform بی‌دلیل.

---

# 12. Cloth و Modular Equipment Rig

Hierarchy ظاهری پیشنهادی:

~~~text
CharacterVisual
├── Body
├── Head
├── Hair
├── Uniform
├── Gloves
├── Boots
├── Carrier
├── Backpack
├── Radio
├── RadioCable
├── Belt
├── Pouches
└── Weapon
~~~

قواعد:
- لباس نرم باید از Skeleton مشترک Skin شود.
- قطعه سخت مانند Buckle، Radio یا Magazine به Socket مناسب Parent شود.
- بند نرم می‌تواند Chain کوتاه یا Cloth Simulation محدود داشته باشد.
- Physics Cloth برای تمام NPCها به‌صورت پیش‌فرض فعال نشود.
- Material و Texture Count مطابق Manifest حفظ شود.
- لباس باید روی تمام Poseهای اصلی تست شود تا از بدن جدا نشود یا داخل بدن فرو نرود.

## Socket Contract

~~~text
WeaponMount
WeaponHolster_L
WeaponHolster_R
BackpackMount
RadioMount
FlashlightMount
BeltMount
MedicalKitMount
MagazineSocket
ReloadSocket
PrimaryGrip
SecondaryGrip
~~~

نام‌های موجود FieldActor مانند WeaponMount باید حفظ یا از طریق Alias به قرارداد جدید Map شوند.

---

# 13. Breathing، Physiology و Narrative Embodiment

پارامترهای پیشنهادی:
- BreathingRate；
- BreathingDepth；
- ChestExpansion；
- AbdominalExpansion；
- ShoulderBreathing；
- Fatigue；
- Stress；
- HeartRate；
- BodyTemperature；
- Injury；
- CarriedLoad；
- Wetness。

تغییر وضعیت:
- Idle: تنفس کم و طبیعی；
- Walk: افزایش تنفس；
- Run: افزایش عمق و نرخ؛
- Sprint: تنفس شدید؛
- Injured: محدودیت یا نامنظمی؛
- Stress: تنفس تندتر و Posture بسته‌تر؛
- Exhausted: Recovery کندتر؛
- Carry Heavy Load: تغییر توزیع وزن و تنفس.

اتصال:
- ActorPhysiologyModel منبع مقادیر Physiology باقی بماند.
- ActorEmbodiment وضعیت را به Animator/Rig منتقل کند.
- Rig صرفاً Presentation را حل کند.
- Health، Survival و Combat منطق بازی را مالک بمانند.
- این مدل به‌عنوان Medical Simulation معرفی نشود.

---

# 14. Combat، Hit Reaction، Injury و Ragdoll

## 14.1. Hit Reaction

ورودی‌ها:
- Hit Position؛
- Hit Direction؛
- Hit Zone؛
- Injury Severity؛
- Actor Velocity؛
- Current Action؛
- Weapon State.

نواحی:
- Head؛
- Neck؛
- Chest؛
- Abdomen؛
- Pelvis؛
- LeftArm؛
- RightArm؛
- LeftLeg؛
- RightLeg.

رفتار:
- Front/Back/Left/Right Impact；
- Head/Chest/Arm/Leg Reaction；
- Stagger；
- Balance Loss；
- Fall；
- Recover；
- Limp；
- One-Arm Restriction.

پارامترهای Injury باید از Health/Combat موجود دریافت شوند. سیستم Rig منبع Health جدید نمی‌سازد.

## 14.2. Ragdoll

Rigidbodies و Joints باید روی نسخه Ragdoll یا اجزای قابل فعال‌سازی تعریف شوند:
- Hips؛
- Spine/Chest؛
- Head؛
- Upper Arms/Forearms؛
- Hands در صورت نیاز؛
- Thighs/Calves؛
- Feet.

برای هر Joint:
- محور؛
- Angular Limit؛
- Mass؛
- Drag؛
- Angular Drag؛
- Collision Policy؛
- Connected Body؛
- Break Force/Torque فقط در صورت نیاز مستند.

## 14.3. Ragdoll-to-Animation Recovery

1. Pose نهایی Ragdoll ثبت شود.
2. جهت Hips و Head محاسبه شود.
3. حالت خوابیده به پشت/شکم تشخیص داده شود.
4. Animation مناسب GetUpBack یا GetUpFront انتخاب شود.
5. Skeleton Animator به Pose فعلی نزدیک شود.
6. وزن فیزیک به‌تدریج کاهش یابد.
7. Animator مالک Pose شود.
8. Root/CharacterController به محل سازگار منتقل شود.

انتقال نباید باعث Snap، Teleport یا Pop شود. در صورت آسیب مرگبار، Recovery انجام نمی‌شود.

---

# 15. Locomotion و Animation Set

## 15.1. Animation Layerها

| Layer | مسئولیت |
|---|---|
| Base Locomotion | Idle/Walk/Run/Crouch/Turn |
| Upper Body | سلاح و Gesture بالاتنه |
| Aim | جهت‌گیری بدن و سلاح |
| Additive | تنفس، Lean و حرکت‌های کوچک |
| Hit Reaction | واکنش ضربه |
| Facial | Expression و Viseme |
| Recovery | Fall/GetUp/Ragdoll Blend |
| Interaction | Pickup/Inspect/Carry/Use |

در پروژه فعلی نام Stateهای پایه مصرف‌شده باید حفظ شود. نام فایل Clip می‌تواند نسخه‌دار باشد، اما Animator State Alias باید با قرارداد FieldActor سازگار باشد.

## 15.2. Locomotion Clips

برای Humanoid:
- Idle_Neutral；
- Idle_Alert；
- Idle_Armed；
- Walk_Forward；
- Walk_Backward；
- Walk_Strafe_L/R；
- Run_Forward；
- Sprint；
- Start_Move；
- Stop_Move；
- Turn_InPlace_L/R；
- Crouch_Idle；
- Crouch_Walk；
- Crouch_Transition；
- Jump；
- Fall；
- Land；
- RecoverBalance.

## 15.3. Combat Clips

- Aim_Idle；
- Aim_Walk；
- Aim_Crouch；
- Aim_Turn_L/R；
- Fire；
- Fire_Burst；
- Reload；
- Reload_Empty；
- WeaponSwap；
- WeaponRaise；
- WeaponLower；
- WeaponInspect；
- Hit_Armed；
- Stagger_Armed.

## 15.4. Interaction Clips

- Reach；
- Pickup；
- Inspect；
- Open；
- Close；
- Pull；
- Push；
- Carry；
- SetDown；
- RadioCall；
- Listen；
- Search；
- Signal；
- Escort；
- Reflect；
- DoorHandle；
- ClimbUp；
- Vault；
- LedgeHang؛
- DragObject.

## 15.5. Injury / Recovery Clips

- Hit_Front；
- Hit_Back；
- Hit_Left；
- Hit_Right；
- HeadImpact；
- ChestImpact；
- ArmImpact；
- LegImpact；
- Stagger；
- Fall_Front；
- Fall_Back；
- GetUp_Front；
- GetUp_Back；
- Limp_Left；
- Limp_Right؛
- Injured_Idle.

## 15.6. Animation Clip Contract

هر Clip باید اطلاعات زیر داشته باشد:
- نام استاندارد؛
- Avatar/Skeleton Target؛
- FPS؛
- Duration؛
- Loop Policy؛
- Root Motion Policy؛
- Contact Curves؛
- Event Markers؛
- Required State Alias؛
- Allowed Rig Layers؛
- Source/License؛
- Version؛
- Quality Gate Report.

Animation Event برای Presentation مثل Footstep Marker قابل استفاده است؛ اما منطق حیاتی شلیک، Damage، Inventory یا Save نباید فقط به Event انیمیشن وابسته باشد.

---

# 16. Quadruped Rig

چهارپا باید Skeleton Generic اختصاصی داشته باشد. استفاده اجباری از Humanoid Avatar برای سگ/گرگ ممنوع است.

~~~text
Root
└── Pelvis
    ├── Spine_01
    │   └── Spine_02
    │       └── Chest
    │           └── Neck
    │               └── Head
    │                   └── Muzzle
    ├── FrontLeg_L
    │   └── FrontLowerLeg_L
    │       └── FrontPaw_L
    ├── FrontLeg_R
    │   └── FrontLowerLeg_R
    │       └── FrontPaw_R
    ├── HindLeg_L
    │   └── HindLowerLeg_L
    │       └── HindPaw_L
    ├── HindLeg_R
    │   └── HindLowerLeg_R
    │       └── HindPaw_R
    └── Tail_01
        └── Tail_02
            └── Tail_03
                └── Tail_04
~~~

نیازمندی:
- Four-Leg IK；
- Paw Placement；
- Foot Contact；
- Spine Flex；
- Neck Aim；
- Head Tracking；
- Tail Follow-through；
- Walk/Trot/Run/Gallop；
- Turn Pivot；
- Jump/Land；
- Sniff；
- Alert；
- Investigate；
- Attack；
- Stagger；
- Death.

برای هر حیوان، Gait و طول اندام باید با آناتومی همان Mesh منطبق شود. یک حیوان را صرفاً با تغییر نام Humanoid به Quadruped تبدیل نکنید.

---

# 17. Infected Rig Families

## 17.1. Type A — Human-Based Infected

- Humanoid Avatar معتبر؛
- Spine Hunch؛
- Head Tilt؛
- Shoulder Asymmetry؛
- Arm Hang؛
- Irregular Breathing Pose؛
- Balance Offset؛
- Gait Variation.

هدف: حفظ خوانایی انسانی همراه با تغییرات محدود و باورپذیر.

## 17.2. Type B — Deformed Infected

- Modified Humanoid یا Generic؛
- Anatomy Variation؛
- Spine Segmentation؛
- Neck Offset؛
- Asymmetric Limb Range؛
- Jaw Deformation؛
- Custom Correctives.

اگر ساختار اندام‌ها و نسبت‌های بدن دیگر با Humanoid سازگار نیست، Avatar انسانی را به زور استفاده نکنید.

## 17.3. Type C — Advanced Mutation

- Generic Skeleton اختصاصی؛
- Solver متناسب با Anatomy؛
- حرکت Authored/Procedural ترکیبی؛
- Contact و Balance مستقل؛
- Rig Budget و LOD اختصاصی.

---

# 18. Unity Runtime Rig Architecture

## 18.1. Hierarchy پیشنهادی

~~~text
CharacterRoot
├── FieldActor
├── CharacterController or NavMeshAgent
├── ActorEmbodiment
├── ActorEnvironmentProbe
└── VisualRoot
    ├── Animator
    ├── RigBuilder
    ├── DeformationSkeleton
    │   └── Armature
    ├── RigTargets
    │   ├── LeftFootTarget
    │   ├── RightFootTarget
    │   ├── LeftHandTarget
    │   ├── RightHandTarget
    │   ├── LeftElbowHint
    │   ├── RightElbowHint
    │   ├── LeftKneeHint
    │   ├── RightKneeHint
    │   ├── AimTarget
    │   └── LookTarget
    ├── RuntimeRigs
    │   ├── Rig_BodyBalance
    │   ├── Rig_FootContact
    │   ├── Rig_UpperBodyAim
    │   ├── Rig_HandInteraction
    │   ├── Rig_LookAt
    │   └── Rig_Secondary
    ├── Attachments
    │   ├── WeaponMount
    │   ├── WeaponHolster_L
    │   ├── WeaponHolster_R
    │   ├── BackpackMount
    │   └── RadioMount
    └── SkinnedMeshes
        ├── Body
        ├── Head
        ├── Uniform
        └── Equipment
~~~

## 18.2. Unity Animation Rigging Package

پروژه فعلی در Packages/manifest.json، پکیج **com.unity.animation.rigging** را ثبت نکرده است. بنابراین این پکیج در این لحظه بخشی از Dependencyهای تأییدشده مخزن نیست.

مستندات رسمی Unity برای Unity 6.0 نسخه 1.4.0 را به‌عنوان نسخه منتشرشده نشان می‌دهد. برای Unity 6000.7.1f1 باید سازگاری دقیق در Package Manager/Registry و CI پروژه بررسی شود؛ نسخه را صرفاً با حدس یا به‌روزرسانی خودکار اضافه نکنید.

اگر پس از تست اضافه شد:
- Animator و RigBuilder روی همان GameObject میزبان Animator قرار گیرند.
- Rig Control Hierarchy در کنار Skeleton Root باشد، نه داخل Deformation Skeleton.
- هر Rig یک Rig Layer مستقل باشد.
- Constraintها به Boneها و Targetهای واقعی متصل شوند.
- ترتیب Constraintها و Rig Layerها در Prefab مستند شود.
- Build و EditMode/PlayMode پس از نصب Package اجرا شوند.

Constraintهای مفید در این معماری:
- Two Bone IK؛
- Chain IK؛
- Multi-Aim؛
- Multi-Parent؛
- Multi-Position؛
- Multi-Rotation؛
- Damped Transform؛
- Override Transform؛
- Twist Chain؛
- Twist Correction.

همه این Constraintها برای تمام کاراکترها الزامی نیستند.

## 18.3. ترتیب پیشنهادی Rig Layerها

قبل از ارزیابی Constraintها، Targetها و Ground Probeها از داده‌های جاری به‌روزرسانی شوند.

| ترتیب | Layer | وظیفه |
|---:|---|---|
| 1 | BodyBalance | اصلاح Pelvis/Body Offset بر اساس حرکت و تعادل |
| 2 | FootContact | Foot IK، Ground Alignment و Plant |
| 3 | UpperBodyAim | جهت‌گیری Spine/Chest و سلاح |
| 4 | HandInteraction | اتصال دست‌ها به Weapon/Prop/Target |
| 5 | LookAt | Head/Neck/Eye Gaze |
| 6 | Secondary | حرکت ثانویه Attachmentها و اجزای مجاز |

این ترتیب نسخه اولیه است، نه قانون ثابت برای تمام Rigها. اگر وابستگی یک Constraint نتیجه لایه قبلی را تغییر دهد، ترتیب باید با تست Pose و Dependency اصلاح شود. هدف جلوگیری از جداشدن دست از سلاح و نوسان حلقه‌ای Constraintهاست.

## 18.4. ActorEmbodiment Integration

پیشنهاد API آینده:
- SetAction(action, duration)؛
- SetFocusTarget(transform, weight, duration)؛
- SetAimTarget(transform, weight)؛
- SetGripMode(mode)؛
- SetInjuryProfile(profile)؛
- SetNarrativeTone(tension, confidence)؛
- SetPhysiology(snapshot)؛
- SetGroundingData(left, right)؛
- ClearTemporaryTargets().

این نام‌ها قرارداد پیشنهادی هستند؛ تا پیش از پیاده‌سازی، API موجود را به‌عنوان دارای این متدها فرض نکنید.

ActorEmbodiment باید منبع Action و پارامتر باشد. Rig Runtime باید Targetها را مصرف و Pose نهایی را حل کند.

---

# 19. Retargeting و Avatar Compatibility

## 19.1. Humanoid

برای انسان:
- Avatar معتبر و Human؛
- Hips و Head قابل Resolve؛
- زنجیره بازوها و پاها معتبر؛
- Finger Mapping در صورت نیاز؛
- T/A Pose Calibration؛
- Scale و Axis درست؛
- Root Motion Policy مشخص.

## 19.2. Generic

برای:
- چهارپا؛
- موجودات تغییرشکل‌یافته؛
- Rigهای غیرانسانی؛
- کاراکترهای با نسبت اندامی بسیار متفاوت.

در Generic، Root Bone، Hierarchy، Naming و Retarget Binding باید صریح باشد.

## 19.3. Retarget QA

هر بار Retarget:
1. Pose پایه مقایسه شود.
2. ارتفاع و مقیاس بررسی شود.
3. قدم‌ها و Foot Contact مقایسه شوند.
4. بازو و شانه بررسی شوند.
5. Weapon Grip بررسی شود.
6. Root Translation/Rotation بررسی شود.
7. Clip Compression و Curveها بررسی شوند.
8. اختلاف طول اندام و Range مفصل ثبت شود.

Clip از Avatar نامعتبر نباید با تغییر نام State یا خاموش‌کردن Gate تأیید شود.

---

# 20. LOD، Mobile Performance و Runtime Budgets

بودجه‌های فعلی Production Manifest حفظ می‌شوند؛ هر تغییر باید با Benchmark مستند شود.

## 20.1. بودجه‌های فعلی

| مشخصه | BLACKTIDE Combat Humanoid | Survivor Civilian | Infected Humanoid |
|---|---:|---:|---:|
| LOD0 Max Triangles | 40,000 | 32,000 | 45,000 |
| LOD1 Max Triangles | 18,000 | 14,000 | 19,000 |
| LOD2 Max Triangles | 7,000 | 6,000 | 7,500 |
| LOD3 Max Triangles | 2,000 | 1,800 | 2,200 |
| Max Bones | 90 | 90 | 100 |
| Skin Influences | 4 | 4 | 4 |
| Material Slots | 4 | 4 | 4 |
| Texture Resolution | 2048 | 2048 | 2048 |

آستانه‌های Screen Relative فعلی:
- LOD0: 0.55
- LOD1: 0.27
- LOD2: 0.09
- LOD3: 0.025
- Cull: 0.015 به‌عنوان مقدار پیشنهادی فعلی و مشروط به QA

## 20.2. Animation/Rig LOD

| سطح | سیاست |
|---|---|
| LOD0 | Full gameplay rig، Foot/Hand IK و تعاملات موردنیاز |
| LOD1 | کاهش Constraintهای کم‌اثر و جزئیات صورت |
| LOD2 | کاهش نرخ به‌روزرسانی Look/Secondary و محدودکردن Facial |
| LOD3 | حداقل Pose، حذف Rigهای غیرضروری، حفظ خوانایی حرکت |
| Culled | توقف Rig/Animator در صورت امن بودن نسبت به Gameplay/AI |

هیچ LOD نباید Skeleton یا Avatar ناسازگار و غیرقابل‌Retarget بسازد.

## 20.3. Performance Metrics

در Android باید اندازه‌گیری شوند:
- Main Thread ms؛
- Render Thread ms؛
- GPU Frame Time؛
- Animator/Animation Job cost؛
- Rig Constraint cost؛
- Skinned Mesh count؛
- Bone count per visible actor؛
- Draw Calls؛
- Overdraw؛
- Memory/Texture Memory؛
- Thermal Throttling؛
- Loading/Instantiate/Despawn time.

هدف 30 FPS و 8 شخصیت قابل‌مشاهده، هدف فعلی پروفایل است؛ تا اندازه‌گیری روی دستگاه مرجع، ادعای عملکرد تأییدشده مجاز نیست.

---

# 21. Folder، Asset و Naming Contract

## 21.1. مسیر مقصد کاراکتر

با Manifest فعلی همگام بماند:

~~~text
Assets/_Project/Art/Characters/Expansion20/<character-id>/
├── Source/
│   └── <character-id>.glb
├── DCC/
│   ├── <character-id>.blend
│   └── Export/
├── Rig/
│   ├── <character-id>_Rigged.fbx
│   ├── <character-id>_Avatar.asset
│   └── <character-id>_RigProfile.asset
├── Animations/
│   ├── Locomotion/
│   ├── Combat/
│   ├── Interaction/
│   ├── Injury/
│   ├── Recovery/
│   └── Facial/
├── Materials/
├── Textures/
├── LOD/
├── Reports/
└── <character-id>.prefab
~~~

DCC source و Source GLB باید Immutable باشند و Exportها نسخه‌دار شوند.

## 21.2. Naming

Clip File:
- DE_HUM_Idle_Neutral_v001
- DE_HUM_Walk_Forward_v001
- DE_HUM_Run_Forward_v001
- DE_HUM_Aim_Idle_v001
- DE_HUM_Reload_Rifle_v001
- DE_HUM_HitReact_Front_v001
- DE_INF_Idle_Hunched_v001
- DE_QUAD_Walk_v001

Animator State Alias:
- Idle
- Walk
- Run
- Crouch
- Aim
- Fire
- Reload
- Listen
- Search
- Investigate
- Hit
- Death
- Interact
- Pickup
- Carry

Aliasها باید با مصرف‌کنندگان فعلی مثل FieldActor.ResolveAnimatorState هماهنگ باشند.

---

# 22. Production Workflow — از مدل خام تا Runtime Approved

## مرحله 1: Identity Lock

ورودی:
- Catalog Entry؛
- Character Dossier؛
- Existing Generation Prompt؛
- Faction/Role/Gameplay Identity؛
- Skin/Clothing/Equipment Directives.

Gate:
- هیچ هویت، لباس، خالکوبی، جزئیات صورت یا تجهیزات بدون مجوز بازطراحی نشود.

## مرحله 2: Rig-Ready Mesh

- یک Character کامل؛
- A-Pose تمیز؛
- دست‌ها از تنه فاصله داشته باشند؛
- انگشت‌ها از هم قابل تفکیک باشند؛
- پاها از هم جدا باشند؛
- Mesh بدون Base/Stand؛
- جهت رو به جلو؛
- Scale متری؛
- توپولوژی مفاصل مناسب؛
- UV و PBR آماده؛
- بدون Meshهای متقاطع یا بخش‌های شناور ناخواسته.

## مرحله 3: Rig Eligibility Check

- topology؛
- limb separation؛
- face count؛
- front-facing؛
- rest pose؛
- rigging provider compatibility؛
- finger eligibility؛
- source provenance.

## مرحله 4: Skeleton Generation

- Humanoid برای انسان؛
- Generic برای چهارپا و Mutation غیرانسانی؛
- Skeleton Template مطابق Unity؛
- height_meters فقط مطابق قد Catalog؛
- include_fingers فقط وقتی مدل دست قابل تفکیک دارد؛
- نتیجه به‌صورت Candidate ذخیره شود.

## مرحله 5: DCC Cleanup

- اصلاح Bone Placement؛
- اصلاح Parent Chain؛
- تصحیح Roll و Local Axis؛
- حذف Bone اضافی؛
- افزودن Twist/Scapula/Toe در صورت نیاز؛
- Weight Paint؛
- Corrective Shape؛
- Bind Pose؛
- تست Deformation؛
- Export.

## مرحله 6: Unity Import

- مسیر Import مستند؛
- Avatar Validation؛
- SkinnedMeshRenderer validation؛
- Bone/Weight validation؛
- Material/Texture validation؛
- Clip Import؛
- Animator Controller؛
- Prefab Candidate؛
- بدون جایگزینی Prefab فعال.

## مرحله 7: Rig/Animation QA

- Foot Contact؛
- Grip؛
- Aim؛
- Reload؛
- Interaction؛
- Hit Reaction؛
- Ragdoll/Recovery در صورت نیاز؛
- LOD؛
- Performance.

## مرحله 8: Runtime Acceptance

- Chapter 01 واقعی؛
- Spawn/Despawn؛
- NavMesh/CharacterController؛
- Health/Combat؛
- AI state → Action؛
- Audio markers؛
- Save/Load؛
- Offline؛
- Android Device.

فقط پس از ثبت شواهد مرحله 8، وضعیت Runtime Approved مجاز است.

---

# 23. Prompt Library — اصول عمومی

Promptهای این سند برای ابزارهای تولیدی و DCC نوشته شده‌اند. Prompt به‌تنهایی جایگزین Validation، Rigging و Import نیست.

قواعد استفاده:
1. هویت و جزئیات شخصیت را از Expansion20.json دریافت کنید.
2. Prompt اختصاصی Character را حذف یا با Prompt عمومی جایگزین نکنید.
3. Promptهای زیر را به‌عنوان Technical Addendum به Prompt اصلی اضافه کنید.
4. برای هر Tool محدودیت ورودی همان Tool را رعایت کنید.
5. اگر Tool ورودی مدل یا تصویر نمی‌گیرد، Prompt متن را به آن ارسال نکنید.
6. Mesh، Rig، Animation و Runtime Integration را چهار Deliverable مجزا بدانید.
7. خروجی AI همیشه Candidate است، نه Automatically Approved.
8. Geometry، Material، Tattoo، Clothing، UV و Identity نباید به بهانه Rigging تغییر کنند.
9. هیچ فایلی در بازی هنگام Runtime از اینترنت دانلود نشود؛ تمام Assetها باید در Build/Resources Addressable یا مسیر بسته‌بندی‌شده تأییدشده باشند.

---

# 24. Prompt A — تولید مدل Rig-Ready برای انسان‌های DEAD-EARTH

**کاربرد:** افزودن به Prompt اصلی هر کاراکتر انسانی در Expansion20.json. هویت، چهره، لباس، تجهیزات و داستان از Catalog خوانده شوند.

~~~text
Create exactly one full-body, production-oriented, rig-ready human character for DEAD-EARTH, a grounded cinematic survival game set on the rain-soaked southern Caspian coast of Mazandaran, around Red Bay, damaged coastal infrastructure and the Hyrcanian forest. Preserve the character identity, age presentation, body proportions, face, hair, clothing, equipment, faction design and silhouette from the supplied canonical character brief. This is a real game character, not a toy, statue, concept bust or fashion model.

ANATOMY AND POSE:
Use realistic adult human anatomy and believable joint placement. Show the complete character from head to both feet. Use a clean neutral A-pose: arms slightly lowered from horizontal, elbows relaxed, wrists neutral, palms readable, fingers naturally separated, legs straight but not locked, feet parallel and shoulder-width apart. Keep both arms visibly separated from the torso and keep both legs visibly separated. Do not let hands, clothing, weapons, cables or accessories merge into the body. The face must look forward. Do not add a pedestal or ground base.

RIGGING READINESS:
Keep shoulder, armpit, elbow, wrist, hip, groin, knee, ankle, neck and jaw topology suitable for deformation. Preserve clear anatomical landmarks under clothing. Do not merge fingers into mitten shapes. Make all five fingers individually readable. Keep hands large enough for stable finger joint placement. Keep the soles and toes readable. Do not hide joint locations beneath rigid equipment. Do not create disconnected floating limbs.

DEAD-EARTH MATERIAL AND WEATHER:
Use grounded, physically plausible material response for humid salt air, rain, mud, worn fabric, wet ripstop, faded olive, dark slate, dark teal, scratched polymer, oxidized metal and repaired field equipment. Avoid clean futuristic armor, fantasy ornament, glossy toy plastic, excessive emissive parts and generic sci-fi styling.

HUMAN SKIN:
Preserve visible pores, non-uniform microtexture, fine vellus hair, subtle localized redness, tiny natural spots, healed marks, realistic age variation and natural asymmetry. Do not airbrush, beautify, de-age, wax or plasticize the face. Use natural unretouched lighting and physically plausible skin roughness. Skin Enhancer is a final subtle microdetail stage only and must never erase authentic skin detail.

DELIVERY:
A single un-cropped, neutral-background, front-facing full-body character at the exact catalog height in meters, with clear hands and feet, clean geometry, suitable UVs, PBR materials, no text, no watermark, no logo, no extra people and no object held in either hand unless the character brief explicitly requires it. Do not invent a weapon, insignia, flag, tattoo or story detail absent from the canonical brief.
~~~

**Negative Prompt:**

~~~text
extra people, duplicate limbs, missing fingers, fused fingers, mitten hands, merged legs, arms fused to torso, crossed arms, hidden elbows, hidden knees, extreme pose, running pose, crouching pose, sitting pose, pedestal, base, cropped feet, cropped head, profile view, back view, floating equipment, intersecting accessories, broken anatomy, toy proportions, low-poly stylization, fantasy armor, glowing eyes, emissive skin, plastic skin, beauty retouch, airbrushed face, missing pores, excessive gore, text, logo, watermark
~~~

نکته: اگر کاراکتر در دست خود سلاح یا شیء دارد، برای مرحله Rigging بهتر است یک مدل جداگانه با دست آزاد/قابل‌مشاهده تولید شود. Weapon در مرحله Attach/Grip به Rig اضافه گردد.

---

# 25. Prompt B — دستور کامل DCC/Rig Artist برای ساخت Rig نهایی

**کاربرد:** ارسال به Rig Artist، Blender/Maya Operator یا Agentی که باید مدل موجود را Rig کند؛ نه تولید مجدد Mesh.

~~~text
You are the senior character technical animator and rigging TD working on DEAD-EARTH, a realistic Android survival game set on the wet southern Caspian coast of Mazandaran. Your task is to RIG THE PROVIDED EXISTING CHARACTER MESH. Do not redesign, regenerate, beautify, decimate, remesh, retopologize destructively, replace materials, change textures, alter UVs, remove tattoos, remove clothing, remove accessories or modify the character identity. Preserve the source model and create all rigging work as a non-destructive, versioned derivative.

PROJECT TARGET:
Unity 6000.7.1f1, URP 17.7.0, Android/offline. The final human character must be exportable to a valid Unity Humanoid Avatar. The current game code has a semantic anatomy resolver and supports both Animator and legacy Animation, so keep the exported deformation skeleton clean, stable and compatible with the supplied Humanoid mapping. The final asset must be usable by the project's FieldActor/ActorEmbodiment integration without a parallel character controller.

STEP 1 — SOURCE AUDIT:
Inspect the whole mesh, object hierarchy, material slots, UVs, transforms, scale, facing direction, normals, topology and all existing shape keys. Confirm that there is exactly one intended character. Identify separate rigid equipment, skinned clothing, loose straps, radio cable, backpack and weapon attachments. Report defects before repairing anything. Never silently delete source geometry.

STEP 2 — TRANSFORMS AND REST POSE:
Set the character to a clean neutral A-pose. Character local forward is +Z, up is +Y, right is +X. Use meters and preserve the catalog height. Apply mesh/armature object transforms where safe, keep exported root scale at 1,1,1 and keep a reproducible bind pose. Do not mirror left/right anatomy. Keep arms, hands and legs separated enough for stable automatic rigging and skinning.

STEP 3 — DEFORMATION SKELETON:
Create a clean humanoid deformation skeleton using the DEAD-EARTH master contract. Required core landmarks are Root, Hips, Spine, Chest, UpperChest when anatomically appropriate, Neck, Head, both clavicles/shoulders, both upper arms, both forearms, both hands, both thighs, both calves, both feet and finger chains where the mesh supports them. Add Jaw and Eye pivots only when needed. Add Scapula, UpperArmTwist, ForearmTwist, ThighTwist and CalfTwist only when they materially improve deformation. Do not exceed the character profile budget: 90 total deformation joints for standard human actors, 100 only for a documented infected variant. Control objects, IK targets and DCC mechanisms are not export deformation joints.

STEP 4 — HUMANOID MAPPING:
Keep standard humanoid bones map-compatible with Unity HumanBodyBones. Ensure the main limb chains are unambiguous. Additional twist and scapula bones must not break the required Avatar chain. Use clear Left/Right naming or a stable documented alias map. Preserve a distinct Root above Hips. Do not bake rig controls or pole-vector helpers into the deformation hierarchy.

STEP 5 — AUTHORING CONTROLS:
Create a separate animator control rig with:
- FK controls for torso, neck, head, arms, hands, legs and feet;
- IK controls for both hands and both feet;
- elbow and knee pole-vector controls;
- IK/FK blend controls with pose matching;
- spine and chest controls;
- clavicle/scapula controls;
- finger curl/spread and thumb opposition controls;
- body/COG control;
- weapon and prop alignment controls;
- facial controls only where facial topology supports them.
Keep the control hierarchy separate from the exported deform skeleton.

STEP 6 — SKINNING:
Bind every deforming body/clothing mesh to the correct skeleton. Keep no more than four skin influences per vertex for the current Android profile. Normalize all weights. Paint carefully around shoulders, armpits, elbows, wrists, thumbs, fingers, groin, hips, knees, ankles and neck. Do not let rigid items deform like cloth. Parent rigid attachments to named sockets instead.

STEP 7 — DEFORMATION QA:
Test extreme but valid poses: arm raise, arm across chest, forearm twist, elbow flex, wrist flex, fist, open hand, thumb opposition, hip flex, squat, deep knee bend, ankle flex, spine twist, neck turn and crouch. Correct volume loss with weight refinement, twist distribution and corrective shapes. Do not solve every defect by adding more bones.

STEP 8 — EXPORT:
Export only the clean deform skeleton, skinned meshes, necessary blend shapes and authored animation clips. Do not export DCC control shapes, hidden mechanisms, selection helpers, non-game constraints or unnecessary display objects. Keep all source materials and UVs intact. Use a stable FBX export path for the Unity Humanoid pipeline unless the project has explicitly validated another skinned import route. Preserve the immutable source GLB and save the DCC source file separately.

STEP 9 — HANDOFF:
Deliver:
1. immutable source reference and hash;
2. DCC source file;
3. rigged FBX;
4. skeleton hierarchy report;
5. bone count report;
6. skin influence report;
7. bind-pose and Avatar mapping screenshots;
8. deformation test images;
9. animation clip inventory;
10. material/UV preservation report;
11. known limitations;
12. license/provenance record.

Do not claim the character is Runtime Approved. It is only a rigged candidate until Unity import, Prefab, Chapter 01 and Android device gates pass.
~~~

---

# 26. Prompt C — Meshy Rigging Workflow و تنظیمات صحیح

در Meshy، عملیات Rigging API با Prompt متنی آزاد انجام نمی‌شود؛ API ورودی مشخص مانند Task ID، Skeleton Template، نوع Rig و Height می‌گیرد. بنابراین متن‌های توصیفی Prompt را داخل فیلدهای API جایگزین نکنید.

## 26.1. قبل از Rigging

1. مدل باید یک Task موفق و قابل دسترس در همان حساب Meshy باشد.
2. مدل باید تک‌کاراکتر باشد.
3. برای Human، حالت ایستاده A-Pose/T-Pose با اندام‌های قابل تفکیک لازم است.
4. برای Quadruped، حیوان باید روی چهار پا ایستاده باشد.
5. صورت رو به جلو باشد.
6. دست و پا به بدن یا یکدیگر نچسبیده باشند.
7. Base/Pedestal نداشته باشد.
8. Mesh از حد Face/Polygon قابل‌پذیرش Tool بیشتر نباشد.
9. Source Height از Catalog گرفته شود، نه حدس.
10. PBR و Geometry اصلی حفظ شود.

## 26.2. ابزارهای Meshy در دسترس

قابلیت‌های متصل‌شده‌ای که برای این Workflow وجود دارند:
- check_rigging
- rig_model
- animate_model
- list_animations
- text_to_motion
- video_to_motion
- get_task
- download_model
- get_balance

این ابزارها به معنی کنترل کامل Rigify یا اجرای Blender در ChatGPT نیستند؛ عملیات DCC نهایی همچنان باید در نرم‌افزار مربوطه انجام و تأیید شود.

## 26.3. ترتیب استفاده

**مرحله A — Check**
- قبل از Rigging، Check انجام شود.
- ورودی Task ID مدل موفق است.
- نتیجه باید Riggable بودن و نوع Biped/Quadruped را مشخص کند.
- اگر رد شد، علت‌ها را اصلاح کنید؛ Gate را خاموش نکنید.

**مرحله B — Rig**
پیکربندی پیشنهادی برای انسان:
- animation_type: biped
- skeleton_template: unity_humanoid
- height_meters: دقیقاً برابر Catalog
- include_fingers: true فقط اگر انگشت‌ها جدا و Jointها قابل تشخیص باشند.

پیکربندی پیشنهادی برای سگ/گرگ:
- animation_type: quadruped
- height_meters: فقط اگر Height واقعی حیوان مشخص است؛ در غیر این صورت Scale Source حفظ شود.
- skeleton_template: در صورت عدم پشتیبانی/عدم نیاز ارسال نشود.

نکته Face Count: توضیح Tool متصل فعلی سقف عملیاتی 300,000 Face را اعلام می‌کند؛ مستندات API نسخه جدید Meshy سقف‌های متفاوتی را برای بعضی مسیرها نشان می‌دهد. برای این خط تولید، حد محافظه‌کارانه 300,000 مبنا قرار گیرد و قبل از هر Task محدودیت واقعی همان Endpoint بررسی شود. بودجه نهایی بازی بسیار کمتر است و LOD0 انسان رزمی در Manifest حداکثر 40,000 Triangle دارد.

**مرحله C — Poll**
- Task با get_task تا حالت نهایی بررسی شود.
- خروجی ناموفق یا ناقص به Production Manifest ارتقا داده نشود.
- خروجی Rigged دانلود و از نظر Skeleton، Skin و Pose بصری بررسی شود.

**مرحله D — Animate**
- ابتدا list_animations با rig_type مناسب اجرا شود.
- برای Humanoid از biped استفاده شود.
- برای چهارپا از quadruped استفاده شود.
- Animate فقط روی Rig موفق انجام شود.
- Animationهای اولیه Meshy فقط Base Motion Candidate هستند، نه بسته کامل Combat/Interaction DEAD-EARTH.

**مرحله E — Motion from Text/Video**
- text_to_motion فقط برای Biped قابل استفاده است.
- طول Motion تولیدشده 2 تا 10 ثانیه و Prompt حداکثر 400 کاراکتر است.
- video_to_motion فقط برای Motion Biped است و منبع باید ویدئوی عمومی قابل دسترس باشد.
- Quadruped باید از Action Library چهارپا یا Motion Capture/Authoring مناسب خودش استفاده کند.
- Motion Task موفق باید به animate_model داده شود.
- اعتبار و مصرف Tool پیش از هر تولید پولی بررسی شود؛ تولید مجدد نامطمئن یا تکراری انجام نشود.

## 26.4. محدودیت‌های نتیجه Meshy

Rig خروجی Meshy:
- جایگزین بررسی DCC نیست؛
- تضمین‌کننده دفرمیشن طبیعی شانه/آرنج/زانو نیست؛
- تضمین‌کننده Facial Rig یا FACS نیست؛
- تضمین‌کننده Hand Grip و Weapon IK نیست؛
- تضمین‌کننده Corrective Shape نیست؛
- خودبه‌خود Runtime Prefab معتبر پروژه نیست.

خروجی باید به‌عنوان Candidate وارد مسیر DCC/Unity شود.

---

# 27. Prompt D — Text-to-Motion برای حرکات Biped

Promptهای زیر برای ابزارهایی با محدودیت 400 کاراکتر طراحی شده‌اند. قبل از ارسال، طول نهایی Prompt توسط کد/Tool بررسی شود.

## 27.1. Idle Armed — انتظار مسلح

~~~text
A grounded adult coastal patrolman stands alert in a rain-soaked survival setting, breathing subtly, shifting weight naturally, making small head and shoulder checks, keeping the rifle safely supported with both hands. No walking, no exaggerated motion, no theatrical pose. Return smoothly to the same stable idle stance.
~~~

## 27.2. Walk — گشت آرام ساحلی

~~~text
A cautious armed patrolman walks forward at a measured military patrol pace on wet uneven ground. Natural heel-to-toe foot plants, controlled pelvis rotation, restrained arm motion, stable two-hand weapon carry, subtle balance corrections. Keep the movement in place if root motion is unavailable. No moonwalk or foot sliding.
~~~

## 27.3. Run — دویدن تاکتیکی

~~~text
A trained coastal patrolman runs forward over wet ground with compact realistic strides, controlled torso lean, believable pelvis bounce, natural opposite arm-leg counter motion and stable equipment weight. Keep the head aware of the route and the weapon secured. No floating feet, no exaggerated sprint theatrics.
~~~

## 27.4. Listen — شنیدن صدای نامعلوم

~~~text
The character pauses, subtly turns the head toward an uncertain sound, shifts one shoulder, steadies breathing and holds an alert listening posture. The motion is restrained and believable, with a small delayed head follow and a natural return to neutral. No exaggerated fear gesture or body turn.
~~~

## 27.5. Investigate — بررسی رد یا نشانه

~~~text
The character cautiously approaches a nearby clue, slows down, lowers the head and upper torso slightly, studies the ground, then returns to a guarded stance. Keep foot placement deliberate and preserve balance on wet uneven terrain. No sudden movement or theatrical acting.
~~~

## 27.6. Aim — هدف‌گیری کنترل‌شده

~~~text
The patrolman raises the rifle into a stable two-hand aiming pose. The shoulders and chest align naturally, the support hand reaches the foregrip, elbows remain believable, and the head aligns with the sight. Keep feet planted and avoid weapon clipping or hand separation.
~~~

## 27.7. Reload — بارگذاری مجدد

~~~text
A trained patrolman performs a controlled rifle reload: maintain weapon stability, move the support hand to the magazine area, complete the magazine interaction, return the hand to the foregrip and re-establish aim. Keep fingers and wrists believable; no floating magazine or weapon penetration.
~~~

## 27.8. Radio Call — استفاده از رادیو

~~~text
The patrolman keeps a guarded stance, raises one hand to the shoulder radio, briefly speaks into the handset, then returns the hand to its resting position. Head and eyes remain attentive to the surroundings. Preserve equipment contact and avoid exaggerated arm motion.
~~~

## 27.9. Hit Reaction — ضربه به تنه

~~~text
A grounded adult patrolman receives a sudden non-graphic torso impact, briefly loses balance, reacts through chest, shoulders and hips, takes a small recovery step and regains a guarded posture. Preserve anatomical limits and avoid spinning, exaggerated ragdoll motion or root teleport.
~~~

## 27.10. Leg Injury — لنگیدن

~~~text
An injured patrolman walks with a restrained limp, shortening the injured-side step, reducing weight transfer onto that leg, compensating through pelvis and torso and preserving balance. The gait is painful but controlled, not exaggerated. Keep foot contact believable on wet ground.
~~~

## 27.11. Pickup — برداشتن شیء

~~~text
The character notices a small object, shifts weight, bends through hips and knees, reaches with one hand, makes a deliberate pickup gesture and returns upright. Keep the free hand balanced, maintain realistic spine motion and avoid hands passing through the object.
~~~

## 27.12. Carry — حمل جسم

~~~text
The character lifts and carries a moderately heavy field object with both hands, bends through hips and knees, braces the torso, shifts weight under the load and takes two careful steps. Show believable effort without exaggerated bodybuilding or unstable foot contact.
~~~

## 27.13. Get Up — بلندشدن از زمین

~~~text
The character recovers from lying on the ground, rolls to a stable side, plants a hand, brings one knee under the body, pushes up using arms and legs, then stands with a brief balance correction. Keep motion continuous and grounded, with no sudden snapping to upright.
~~~

## 27.14. Crouch Walk — حرکت خمیده

~~~text
A cautious patrolman lowers into a compact crouch and moves slowly forward. Keep knees flexed, hips lowered, torso slightly inclined, feet planted carefully and weapon supported. Avoid knee collapse, foot sliding, exaggerated hunching or root drift.
~~~

## 27.15. Vault — عبور از مانع کوتاه

~~~text
The character approaches a low obstacle, plants one foot, places a hand on the top edge, transfers weight forward, brings the trailing leg across and lands with controlled knee flexion. Preserve believable hand contact and stable foot placement; no floating or twisting limbs.
~~~

Promptهای Motion تولیدی را روی یک Clip واقعی تست کنید و در DCC/Unity اصلاح نمایید. خروجی یک Motion AI به معنای انیمیشن نهایی بازی نیست.

---

# 28. Prompt E — Rig/Animation QA Auditor

**کاربرد:** سپردن یک Rig Candidate به مدل بینایی/Agent بررسی‌کننده. این Prompt جایگزین اجرای تست در Unity نیست؛ گزارش باید محدود به شواهد قابل مشاهده و فایل‌های ارائه‌شده باشد.

~~~text
Act as a senior character technical animation QA lead for DEAD-EARTH. Audit the supplied character source, rig hierarchy, animation clips and screenshots without inventing evidence. This is a grounded Android survival game set in rainy, humid southern Caspian environments. Preserve character identity and all approved visual assets.

Inspect:
1. Character completeness, front direction, scale and neutral pose.
2. Deformation skeleton hierarchy, naming, root/hips separation and bone count.
3. Humanoid Avatar mapping or Generic root contract.
4. Skin weights, maximum influences and bind pose.
5. Shoulder, scapula, elbow, wrist, fingers, hip, knee, ankle and neck deformation.
6. Twist distribution and corrective shape behavior.
7. Foot contact and sliding on flat, sloped and uneven surfaces.
8. Hand grip, weapon alignment, reload and interaction contacts.
9. Facial blend shapes, eye direction, jaw and visemes where supplied.
10. Animator state and clip coverage.
11. Ragdoll/recovery handoff where supplied.
12. LOD consistency and runtime budget.
13. Preservation of materials, UVs, tattoos, clothing, equipment and source geometry.
14. License/provenance and source hash evidence.

For every finding, report: severity, exact evidence, affected body region or file, reproduction pose, expected result, observed result, recommended correction and whether Unity Editor/device verification is still required. Separate PASS, FAIL, WARNING and NOT VERIFIED. Do not label the character Runtime Approved from screenshots or a prompt. Do not assume missing systems exist. Do not approve a rig only because it contains a large number of bones.
~~~

---

# 29. Prompt F — Quadruped Model and Rig-Ready Prompt

~~~text
Create one anatomically plausible four-legged animal character for DEAD-EARTH, grounded in the wet southern Caspian coast and Hyrcanian forest. The animal must stand naturally on all four paws, face forward and be fully visible. Keep all four legs clearly separated from one another and from the torso. Use realistic animal proportions, believable paws, shoulder and hip joints, a clean neck-to-head transition and a segmented tail only where anatomically appropriate.

Prepare the mesh for a Generic quadruped skeleton. Keep the body in a neutral standing pose with all paws touching the same ground plane. Do not use a pedestal or display base. Preserve clear front-left, front-right, hind-left and hind-right limb anatomy. Make the shoulder, elbow, carpus, hip, stifle, hock and paw regions deformable. Keep fur clumps and accessories from merging the limbs. Use natural wet fur response, mud, rain and coastal wear without fantasy glow, toy proportions or exaggerated monster anatomy.

Deliver one uncropped production candidate with clean geometry, UVs and PBR materials, no text, no logo, no watermark and no extra animals.
~~~

---

# 30. Prompt G — Facial Shape / Expression Production

~~~text
Create a production-ready facial deformation set for the supplied DEAD-EARTH character without changing identity, age, ethnicity presentation, face proportions, scars, skin details, tattoos or approved appearance. Keep the original facial topology and UVs. Create clean, neutral-range Blend Shapes for brow, eyelids, eyes, cheeks, nose, jaw, lips, mouth corners and chin. Ensure each shape returns precisely to the neutral base and does not create mesh tearing, volume collapse, lip penetration or asymmetrical eye distortion.

Provide individual FACS-inspired channels rather than one-shot emotion shapes. Create separate Viseme channels for AI, E, O, U, FV, L, MBP, WQ, CH, SZ, TH and REST. Test single channels, combinations and left/right asymmetry. Preserve pores, vellus hair, natural redness, small healed blemishes and realistic roughness; never smooth or beautify the skin. Include a neutral comparison render, each individual shape render, combination tests and a shape-name/weight report.
~~~

---

# 31. Prompt H — Import/Integration Handoff

~~~text
Integrate this rigged DEAD-EARTH character as an additive Unity Candidate. Do not overwrite any active Player, Enemy, Sentry, Warden or Ajax asset. Do not change the original source model, character catalog identity, story data, combat rules, AI logic, save data or active scene.

Target Unity 6000.7.1f1 and URP 17.7.0. Validate the import route rather than assuming GLB is automatically a skinned character. The candidate must expose the correct Animator and a valid Humanoid Avatar, or a documented Generic rig for non-human anatomy. Confirm SkinnedMeshRenderer, bone references, bind poses, skin weights, materials, texture assignments, bounds, scale, axis and animation clips.

Create a separate candidate prefab at the canonical character path. Preserve the FieldActor, ActorEmbodiment, FieldModels and WeaponMount contracts. The candidate must use the existing actor runtime flow and must not introduce a second AI brain or a second movement authority. Keep gameplay Root Motion disabled unless a documented cinematic/interaction driver owns it.

Report all changed files, imported assets, GUIDs, prefab path, Avatar status, clip inventory, missing states, warnings, test results and rollback path. Do not mark the asset runtime_approved until Chapter 01 PlayMode and Android device acceptance evidence is attached.
~~~

---

# 32. Rig Acceptance Checklist

این Checklist در هر Character Candidate باید تکمیل شود.

## 32.1. Source and Geometry

- [ ] Source file exists and SHA-256 recorded.
- [ ] Source license/provenance recorded.
- [ ] Exact character identity matches catalog.
- [ ] Full body and both feet are visible.
- [ ] A-Pose/T-Pose is clean.
- [ ] Forward/up axes verified.
- [ ] Height in meters verified.
- [ ] No destructive geometry change.
- [ ] Meshes and materials are assigned.
- [ ] UV0, normals and tangents valid.
- [ ] PBR maps imported and connected.
- [ ] Materials within profile budget.
- [ ] Texture dimensions within budget.

## 32.2. Skeleton

- [ ] Root and Hips separated.
- [ ] Core humanoid bones mapped.
- [ ] Left/right mapping correct.
- [ ] Bone count within profile budget.
- [ ] Parent hierarchy valid.
- [ ] No duplicate or ambiguous Bone names.
- [ ] Rest Pose stored.
- [ ] Bind Pose valid.
- [ ] Bone local axes reviewed.
- [ ] Finger mapping complete where required.
- [ ] WeaponMount/attachment sockets valid.

## 32.3. Skinning and Deformation

- [ ] SkinnedMeshRenderer exists for each deforming mesh.
- [ ] Skin weights normalized.
- [ ] Maximum four influences per vertex.
- [ ] Shoulder deformation passes.
- [ ] Elbow deformation passes.
- [ ] Wrist/finger deformation passes.
- [ ] Hip/groin deformation passes.
- [ ] Knee/ankle deformation passes.
- [ ] Twist deformation passes.
- [ ] Correctives blend without pop.
- [ ] Clothing does not detach or intersect visibly.
- [ ] Rigid gear uses sockets/rigid attachment.

## 32.4. Animation

- [ ] Idle exists.
- [ ] Walk exists.
- [ ] Run exists.
- [ ] Crouch exists when role requires it.
- [ ] Aim exists for armed role.
- [ ] Fire exists for armed role.
- [ ] Reload exists for reloadable weapon role.
- [ ] Listen/Search/Investigate exist when AI profile requires them.
- [ ] Hit Reaction exists.
- [ ] Death exists.
- [ ] Interaction clips exist when required.
- [ ] Foot contact curves verified.
- [ ] Root Motion policy documented.
- [ ] State aliases resolve through Animator.
- [ ] No clip causes bone-scale drift.
- [ ] Retargeting has been tested.

## 32.5. Runtime

- [ ] Candidate Prefab exists.
- [ ] Prefab uses real imported hierarchy.
- [ ] FieldActor binding succeeds.
- [ ] ActorAnatomyRig resolves required semantic bones.
- [ ] ActorEmbodiment does not fight Animator/RigBuilder.
- [ ] Movement source has one authority.
- [ ] Weapon sockets and Grip work.
- [ ] Foot Contact works.
- [ ] Hit Zones align with geometry.
- [ ] Spawn/Despawn and pooling work.
- [ ] LODs are real, not duplicate labels.
- [ ] Android development build succeeds.
- [ ] Device FPS/frame time/memory/GPU captured.
- [ ] Runtime status and evidence updated in Production Manifest.

---

# 33. Quantitative QA and Automated Validation

## 33.1. Bone/Hierarchy

- Bone Count <= Profile Maximum.
- Every required semantic slot maps to exactly one Transform.
- Each mapped child has the expected parent chain or a documented alias path.
- Bone length must be greater than epsilon for non-root deform joints.
- No non-finite position, rotation or scale.
- Bone scale remains near 1,1,1 unless a documented exception exists.
- No invalid cycle or duplicate Transform reference.

## 33.2. Skin Weights

برای هر Vertex:
- تعداد Influence مؤثر <= 4؛
- مجموع Weightها در محدوده خطای مجاز نزدیک 1؛
- Weight منفی ممنوع؛
- Bone Index نامعتبر ممنوع.

## 33.3. IK

برای IK Endpoint:
- Target Error = Distance(ResolvedEndpoint, Target).
- Target Error در تست ایستا باید زیر Threshold ثبت‌شده باشد.
- Pole Vector Flip در تست حرکت کامل ممنوع.
- IK Stretch از Limit مشخص‌شده عبور نکند.
- وقتی Target خارج از Reach است، Weight باید کنترل‌شده کاهش یابد؛ مفصل نباید کشیده یا NaN شود.

## 33.4. Foot Contact

- Plant Drift اندازه‌گیری شود.
- Penetration بررسی شود.
- Foot Roll در بازه Contact بررسی شود.
- سطح شیب‌دار و پله در Test Scene مجزا تست شود.
- Probe با Colliderهای Trigger یا لایه‌های اشتباه برخورد نکند.

## 33.5. Animator/Rig Ownership

برای هر Bone:
- منبع Pose پایه؛
- Rig Layer نویسنده؛
- ActorEmbodiment offset؛
- فاز اجرا؛
- مسیر بازگشت به Pose پایه.

اگر دو سیستم مالک یک Transform هستند، تست باید آن را گزارش کند.

## 33.6. Performance

در Benchmark یکسان:
- حداقل 1، 4 و 8 Actor؛
- LOD0 تا LOD3؛
- Animator بدون Rig؛
- Animator با Rig؛
- Rig Layerهای فعال/غیرفعال؛
- Memory پس از Spawn/Despawn؛
- GC Alloc per frame؛
- Android Thermal/Frame time.

هر بهینه‌سازی باید قبل و بعد با همان Scene، دوربین، Quality و دستگاه مقایسه شود.

---

# 34. Required Reports

برای هر Rig Candidate این فایل‌ها باید تولید شوند:

~~~text
Reports/
├── source_provenance.json
├── source_hash.sha256
├── skeleton_hierarchy.json
├── humanoid_avatar_report.json
├── skin_weight_report.json
├── deformation_pose_report.json
├── corrective_shape_report.json
├── animation_inventory.json
├── retarget_validation.json
├── rig_constraint_report.json
├── weapon_grip_report.json
├── foot_contact_report.json
├── lod_budget_report.json
├── prefab_audit.json
├── chapter01_playmode_report.json
└── android_device_profile.json
~~~

گزارش باید Machine-readable و قابل ردیابی باشد. Screenshot تنها Evidence کافی برای تمام موارد نیست.

---

# 35. Rollout Plan

## Phase 0 — Contract Lock

- تأیید این سند به‌عنوان قرارداد تولید؛
- عدم تغییر Catalog IDها؛
- مشخص‌کردن Character Benchmark؛
- انتخاب یک Human Benchmark؛
- تأیید مسیر Import.

## Phase 1 — Reference Human Rig

- یک انسان رزمی؛
- Skeleton پایه؛
- Avatar؛
- Skin Weight؛
- Twist؛
- A-Pose؛
- Idle/Walk/Run؛
- WeaponMount؛
- Unity Candidate Prefab.

## Phase 2 — Runtime Constraints

- بررسی Animation Rigging Package؛
- اضافه‌کردن آزمایشی به Branch مستقل؛
- Two Bone IK؛
- Foot Contact؛
- Weapon Aim؛
- Hand Grip؛
- Look At؛
- ActorEmbodiment ownership.

## Phase 3 — Combat/Interaction

- Fire/Reload؛
- Pickup/Inspect؛
- Hit Reaction؛
- Injury Gait؛
- Ragdoll/Recovery در صورت نیاز.

## Phase 4 — Facial and Cinematic

- FACS Blend Shapes؛
- Viseme؛
- Eye Rig؛
- Expression Library؛
- Cinematic LOD.

## Phase 5 — Quadruped/Advanced Infected

- Generic Skeleton؛
- چهارپا؛
- Mutationهای غیرانسانی؛
- Gait و Contact اختصاصی.

## Phase 6 — Roster Rollout

- استفاده از Rig Familyهای تأییدشده؛
- Modular Equipment؛
- Retarget؛
- Per-character corrective tuning؛
- Manifest updates؛
- Chapter 01 Acceptance.

تولید انبوه قبل از تأیید Reference Human Rig ممنوع است؛ چون خطای پایه در Skeleton یا Import به تمام Roster منتقل می‌شود.

---

# 36. ممنوعیت‌ها و Anti-Patterns

- ساخت Avatar صوری برای مدل فاقد Skeleton معتبر؛
- استفاده از Humanoid برای چهارپا یا Mutation نامتناسب؛
- شمردن Control Boneها در Bone Budget Runtime؛
- اضافه‌کردن Bone بدون دلیل دفرمیشن؛
- کنترل هم‌زمان یک Transform از Animator، Rig و Procedural LateUpdate بدون قرارداد؛
- Root Motion هم‌زمان با NavMeshAgent برای یک حرکت؛
- IK بدون Pole Vector/Hint معتبر؛
- Foot IK بدون Contact/Plant؛
- انیمیشن سلاح بدون Grip واقعی؛
- facial emotion تک‌Shape بدون FACS Channel؛
- اعلام Full Body IK بدون Solver واقعی؛
- فرض پشتیبانی Skinned GLB در FieldModels Bytes Reader؛
- جایگزینی Prefab فعال با Candidate آزمایش‌نشده؛
- اعلام Runtime Approved از روی تولید موفق مدل یا Rig؛
- حذف یا صاف‌کردن منافذ، لک‌ها، قرمزی و بافت طبیعی پوست؛
- تبدیل واقع‌گرایی DEAD-EARTH به زره فانتزی، نورپردازی مصنوعی یا ظاهر اسباب‌بازی؛
- اجرای Runtime Download برای Character Asset؛
- تغییر Character Identity یا Prompt اصلی Catalog بدون بازبینی.

---

# 37. منابع فنی و مرجع

منابع زیر برای تطبیق جزئیات تکنیکی در زمان اجرا استفاده شوند. نسخه Package و API باید هنگام پیاده‌سازی دوباره با محیط Unity/Provider تطبیق داده شود.

1. Unity Animation Rigging — Package and Version Information:  
   https://docs.unity3d.com/6000.0/Documentation/Manual/com.unity.animation.rigging.html

2. Unity Animation Rigging Workflow — Animator, RigBuilder, Rig Layers and Constraint hierarchy:  
   https://github.com/needle-mirror/com.unity.animation.rigging/blob/master/Documentation~/RiggingWorkflow.md

3. Unity Animation Rigging Constraint Components:  
   https://github.com/needle-mirror/com.unity.animation.rigging/blob/master/Documentation~/ConstraintComponents.md

4. Unity Model Importer — Humanoid and Generic Rig setup:  
   https://docs.unity3d.com/6000.0/Documentation/Manual/FBXImporter-Rig.html

5. Blender Rigify — Basic Usage and Meta-Rig Generation:  
   https://docs.blender.org/manual/en/5.3/addons/rigify/basics.html

6. Meshy Rigging Check API:  
   https://docs.meshy.ai/en/api/v2/rigging-check

7. Meshy Rigging API v2:  
   https://docs.meshy.ai/en/api/v2/rigging

8. Meshy Auto Rigging Guide:  
   https://docs.meshy.ai/en/webapp/guides/3d-model/rigging

9. glTFast Feature Support:  
   https://github.com/Unity-Technologies/com.unity.cloud.gltfast/blob/main/Packages/com.unity.cloud.gltfast/Documentation~/features.md

## فایل‌های داخلی مرجع

- Documentation/ANATOMY_AND_MOTION_SYSTEM.md
- Documentation/CHARACTERS/AJAX_HUMANOID_INTEGRATION.md
- Documentation/CHARACTERS/AJAX_NEUROMUSCULAR_BEHAVIOR_AUDIT.md
- Documentation/Production/CHARACTER_EXPANSION_20.md
- Documentation/Production/ENEMY_MODEL_AUDIT.md
- docs/production/ENEMY_CHARACTER_ASSET_PIPELINE_V1_FA.md
- Assets/Resources/CharacterArchetypes/Expansion20.json
- Assets/Resources/CharacterArchetypes/ProductionManifestV1.json
- Assets/Scripts/Characters/ActorAnatomyRig.cs
- Assets/Scripts/Characters/ActorEmbodiment.cs
- Assets/Scripts/Characters/ActorPhysiologyModel.cs
- Assets/Scripts/Characters/FieldActor.cs
- Assets/Scripts/World/FieldModels.cs
- Assets/Editor/AjaxRiggedCandidateTools.cs
- Assets/Editor/CharacterModelCompatibilityAudit.cs
- Assets/Tests/EditMode/ActorAnatomyRigTests.cs

---

# 38. وضعیت تحویل این سند

این فایل یک **Production Technical Specification** است. ایجاد آن به‌تنهایی:
- Animation Rigging Package را نصب نمی‌کند؛
- هیچ مدل یا اسکلت جدیدی تولید نمی‌کند؛
- هیچ Prefab یا Controller فعالی را تغییر نمی‌دهد؛
- هیچ انیمیشنی به بازی اضافه نمی‌کند؛
- هیچ Candidateای را Runtime Approved اعلام نمی‌کند.

مرحله اجرایی بعدی باید با یک Reference Human Rig مستقل آغاز شود. پس از پذیرش آن، معماری به سایر کاراکترهای BLACKTIDE، SURVIVORS و INFECTED تعمیم داده خواهد شد.

**اصل نهایی DEAD-EARTH:** هر Rig باید از نظر آناتومی باورپذیر، از نظر Deformation قابل دفاع، از نظر Animation قابل‌کنترل، از نظر Runtime قابل‌اندازه‌گیری و از نظر تولید قابل‌ردیابی باشد.
