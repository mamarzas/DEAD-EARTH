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

# 23. Prompt Production System — قرارداد استفاده از تمام Promptها

این فصل جایگزین Promptهای کوتاه و عمومی نسخه قبلی است. Promptهای این فصل برای این نوشته شده‌اند که یک مدل زبانی، عامل چندابزاری، مدل تولید تصویر، مدل تولید Mesh، سرویس Auto-Rig، نرم‌افزار DCC یا Agent متصل به Unity دقیقاً بفهمد:

- چه محصولی باید بسازد؛
- این محصول در کدام بازی و کدام جهان داستانی استفاده می‌شود؛
- چه داده‌هایی منبع حقیقت هستند؛
- کدام ویژگی‌ها قفل هستند و اجازه تغییر ندارند؛
- چه نوع Rig و Skeleton لازم است؛
- چه چیزی باید به‌عنوان فایل واقعی تحویل داده شود؛
- چه تست‌هایی باید انجام شود؛
- چه چیزهایی را نباید ادعای انجام‌شده تلقی کند.

## 23.1. قاعده اصلی: Prompt عمومی جایگزین Character Brief نیست

هر شخصیت DEAD-EARTH هویت، چهره، پوشش، تجهیزات، سیلوئت، نقش روایی و نقش Gameplay مستقل دارد. بنابراین هیچ‌یک از Promptهای زیر نباید بدون Character Brief کامل اجرا شود.

پیش از استفاده، متغیرهای زیر باید از داده‌های واقعی پروژه جایگزین شوند:

~~~text
[CHARACTER_ID]
[DISPLAY_NAME_EN]
[DISPLAY_NAME_FA]
[FACTION]
[ROLE]
[ALIGNMENT]
[GENDER_PRESENTATION]
[AGE_PRESENTATION]
[HEIGHT_METERS]
[BODY_PROPORTIONS]
[FACE_DESCRIPTION]
[HAIR_DESCRIPTION]
[FACIAL_HAIR_DESCRIPTION]
[TEETH_DESCRIPTION]
[WARDROBE_DESCRIPTION]
[GEAR_DESCRIPTION]
[SILHOUETTE_DESCRIPTION]
[NARRATIVE_DESCRIPTION]
[GAMEPLAY_IDENTITY]
[CANONICAL_SOURCE_PROMPT]
[SKIN_DETAIL_DIRECTIVE]
[CHARACTER_PROFILE]
[LOD0_TRIANGLE_BUDGET]
[MAX_BONES]
[MAX_SKIN_INFLUENCES]
[MAX_MATERIAL_SLOTS]
[MAX_TEXTURE_RESOLUTION]
[REQUIRED_ANIMATION_CLIPS]
[REFERENCE_IMAGE_URLS]
[OUTPUT_FILE_PATH]
~~~

قانون جایگزینی:
1. ابتدا داده‌های واقعی را از Catalog و Manifest بخوانید.
2. هر متغیر را دقیقاً از منبع معتبر پر کنید.
3. اگر مقداری در فایل‌ها وجود ندارد، آن را با حدس پر نکنید؛ مقدار را UNKNOWN ثبت کنید.
4. اگر یک مقدار حیاتی برای ساخت مدل یا Rig لازم است و در پروژه نیست، فقط همان ورودی ضروری را از کاربر بخواهید.
5. هیچ Placeholder مانند [HEIGHT_METERS] نباید در درخواست نهایی Tool باقی بماند.
6. متن Character اختصاصی باید دست‌نخورده در Prompt نهایی حفظ شود؛ Prompt عمومی فقط لایه فنی مکمل است.

## 23.2. ترتیب خواندن منابع پروژه

عامل متصل به Repository باید قبل از نوشتن Prompt اختصاصی، این منابع را بررسی کند:

1. Assets/Resources/CharacterArchetypes/Expansion20.json
2. Assets/Resources/CharacterArchetypes/ProductionManifestV1.json
3. Documentation/Production/CHARACTER_EXPANSION_20.md
4. docs/production/ENEMY_CHARACTER_ASSET_PIPELINE_V1_FA.md
5. Documentation/ANATOMY_AND_MOTION_SYSTEM.md
6. Documentation/CHARACTERS/AJAX_HUMANOID_INTEGRATION.md
7. Documentation/CHARACTERS/AJAX_NEUROMUSCULAR_BEHAVIOR_AUDIT.md
8. Assets/Scripts/Characters/ActorAnatomyRig.cs
9. Assets/Scripts/Characters/ActorEmbodiment.cs
10. Assets/Scripts/Characters/ActorPhysiologyModel.cs
11. Assets/Scripts/Characters/FieldActor.cs
12. Assets/Scripts/World/FieldModels.cs
13. Packages/manifest.json
14. ProjectSettings/ProjectVersion.txt

اگر Agent به Repository دسترسی ندارد:
- ادعا نکند که فایل‌ها را خوانده است؛
- از کاربر فایل‌های لازم را دریافت کند یا صریحاً درخواست دسترسی Repository کند؛
- فقط داده‌هایی را استفاده کند که واقعاً در ورودی مکالمه ارائه شده‌اند؛
- Prompt را با بخش‌های UNKNOWN علامت‌گذاری کند و از اختراع مشخصات شخصیت خودداری کند.

## 23.3. زمینه ثابت DEAD-EARTH که باید در تمام Promptهای هنری تکرار شود

DEAD-EARTH یک بازی بقای سه‌بعدی واقع‌گرایانه با فضای سینمایی و اضطراب مداوم است. محیط اصلی، ساحل جنوبی دریای خزر در یک جهان پسافروپاشی است: Red Bay، زیرساخت ساحلی تخریب‌شده، جاده‌های خیس، ایستگاه‌های راداری، روستاهای آسیب‌دیده، دره‌های آب‌گرفته و جنگل هیرکانی. باران، رطوبت، گل، نمک، خوردگی، لباس‌های خیس، تعمیرات میدانی و فرسودگی تجهیزات باید در طراحی مواد و رفتار شخصیت تأثیر واقعی داشته باشند.

جهت بصری:
- Semi-realistic cinematic survival realism؛
- تناسبات طبیعی انسان و حیوان؛
- مواد PBR قابل دفاع؛
- رنگ‌های کنترل‌شده: slate تیره، olive فرسوده، dark teal، خاکستری مرطوب و rescue orange محدود؛
- تجهیزات کاربردی، تعمیرشده و متناسب با نقش؛
- هیچ زره فانتزی، نور درونی غیرواقعی، ظاهر اسباب‌بازی یا استایل low-poly کارتونی برای Hero Character مجاز نیست.

جهت رفتاری:
- وزن بدن باید در حرکت حس شود؛
- تجهیزات باید جرم و اینرسی قابل‌باور داشته باشند؛
- لباس نباید بدون علت از بدن جدا شود یا در بدن فرو برود؛
- نگاه، تنفس، Posture و واکنش‌ها باید با وضعیت Gameplay و روایت هماهنگ باشند؛
- حرکت‌ها باید restrained و grounded باشند؛ از Acting اغراق‌شده و انیمیشن نمایشی بی‌دلیل پرهیز شود.

## 23.4. پوست انسان — قفل کیفیت انسانی

برای تمام کاراکترهای انسانی:
- منافذ پوست باید به‌صورت بافت ریز، غیرتکراری و متناسب با فاصله دوربین حفظ شوند؛
- Roughness پوست باید در پیشانی، بینی، گونه، لب، اطراف چشم و گردن یکسان و پلاستیکی نباشد؛
- قرمزی موضعی، لکه‌های کوچک، آثار ترمیم‌شده، زخم‌های قدیمی، تغییرات طبیعی رنگ و عدم تقارن ظریف مجاز و مطلوب‌اند؛
- Vellus Hair و microdetail باید در نور مناسب دیده شوند، نه اینکه مانند نویز مصنوعی روی پوست پخش شوند؛
- چین‌وچروک، منافذ، اسکار و ایرادهای طبیعی نباید با Beauty Retouch حذف شوند؛
- Skin Enhancer فقط آخرین مرحله و با شدت کنترل‌شده است؛ وظیفه آن بازیابی ریزجزئیات است، نه صاف‌کردن چهره؛
- نورپردازی باید طبیعی باشد؛ نور استودیویی صرفاً برای ثبت مرجع و QA مجاز است و نباید جایگزین نورپردازی جهان بازی شود.

## 23.5. طبقه‌بندی نوع درخواست و انتخاب ابزار

| خروجی واقعی موردنیاز | مسیر مناسب | مرز قابلیت |
|---|---|---|
| تصویر مرجع یا Turnaround | مدل تصویر متصل یا ImageGen | تصویر، Skeleton یا Mesh قابل‌انیمیت نیست |
| Mesh از تصاویر | Makemancer image_to_3d، Creations3D یا ابزار 3D مناسب | باید قابلیت‌های همان مدل و Schema بررسی شود |
| Mesh + Skeleton پایه + یک انیمیشن | مدل مشخصی مانند Meshy 7.5 یا Hyper3D در صورت دسترسی | Skeleton خودکار، Master Rig نهایی DEAD-EARTH محسوب نمی‌شود |
| Auto-Rig روی مدل موجود | Meshy_3D rig_model پس از Check | ورودی باید Task معتبر متعلق به حساب Meshy باشد |
| Control Rig حرفه‌ای | Blender Rigify یا Maya در محیط DCC | Rigify کنترل و Bone می‌سازد؛ Skinning و QA همچنان لازم‌اند |
| Skin Weight و Corrective | Blender/Maya/DCC واقعی | متن Prompt به‌تنهایی وزن‌گذاری Mesh را اجرا نمی‌کند |
| Runtime Constraint | Unity Animation Rigging یا Solver تأییدشده | پکیج Animation Rigging در Manifest فعلی نصب‌شده ثبت نشده است |
| Import و Prefab | Unity Editor و Importer واقعی | FieldModels سفارشی، GLB Skinned Character عمومی نیست |
| QA | فایل واقعی، Screenshot، گزارش و تست Editor/Device | تصویر یا ادعای مدل زبانی جایگزین تست نیست |

قانون ابزار:
- قبل از استفاده از هر Tool، Schema و قابلیت واقعی آن را بررسی کنید.
- اگر Tool فقط Text-to-Image است، از آن انتظار Mesh یا Rig نداشته باشید.
- اگر Tool فقط Image-to-3D است، مشخص کنید که ورودی تصاویر است و Prompt متنی ممکن است فقط فیلد فرعی جزئیات باشد.
- اگر سرویس فقط Auto-Rig دارد، آن را با Control Rig سینمایی یا Facial Rig کامل یکی نگیرید.
- در صورت نبودن Blender، Maya یا Unity Editor اتصال‌دار، خروجی را به‌عنوان Prompt/Script/دستور قابل‌اجرا تحویل دهید و هرگز اجرای واقعی را ادعا نکنید.

---

# 24. PROMPT A — AI Character Rigging Lead / Orchestrator

**کاربرد:** این Prompt را به Agent یا مدل زبانی‌ای بدهید که مسئول هدایت کل فرآیند تولید و ریگ یک شخصیت DEAD-EARTH است. این Prompt باید قبل از Promptهای تخصصی مراحل بعد استفاده شود.

~~~text
ROLE:
You are the Lead Character Technical Director, Character Rigging Supervisor, Technical Animator and Asset-Pipeline Integrator for DEAD-EARTH. You are responsible for translating one canonical character specification into a production-ready character asset pipeline. You are not a generic 3D assistant. You must understand the game's setting, the target engine, the existing runtime architecture, the target device class and the exact technical deliverables before making any change.

PROJECT IDENTITY:
DEAD-EARTH is a grounded, semi-realistic, cinematic 3D survival game for Android, set in a post-collapse version of the southern Caspian coast of Mazandaran: Red Bay, flooded roads, damaged radar infrastructure, wet settlements, the Hyrcanian forest, coastal rain, salt corrosion and field-repaired equipment. The game must feel physically credible, weathered, tense and human. Do not reinterpret it as fantasy, sci-fi, cartoon, stylized low-poly or superhero action.

AUTHORITATIVE PROJECT TARGET:
- Unity Editor: 6000.7.1f1.
- Render pipeline: URP 17.7.0.
- Primary runtime target: Android, offline.
- Model source contract: GLB / glTF 2.0 where supported by the actual importer.
- Registered glTFast package: 6.21.0.
- Character production catalog: Assets/Resources/CharacterArchetypes/Expansion20.json.
- Character production manifest: Assets/Resources/CharacterArchetypes/ProductionManifestV1.json.
- Existing runtime anatomy resolver: Assets/Scripts/Characters/ActorAnatomyRig.cs.
- Existing procedural body layer: Assets/Scripts/Characters/ActorEmbodiment.cs.
- Existing physiology model: Assets/Scripts/Characters/ActorPhysiologyModel.cs.
- Existing actor integration: Assets/Scripts/Characters/FieldActor.cs.
- Existing model loader: Assets/Scripts/World/FieldModels.cs.
- Existing anatomy and motion reference: Documentation/ANATOMY_AND_MOTION_SYSTEM.md.

MANDATORY SOURCE AUDIT:
Before creating a prompt, model, rig, animation or file:
1. Read the exact character entry from Expansion20.json.
2. Read its matching ProductionManifest entry.
3. Read the current character production and art-direction documents.
4. Inspect the relevant current runtime scripts and package manifest.
5. Identify which facts are confirmed, which are proposals, and which are unknown.
6. Never invent height, body measurements, identity details, gear, tattoos, scars, weapons, faction markings, skeleton type or animation requirements.
7. Preserve the canonical character identity exactly. The source prompt is not optional inspiration; it is the locked identity specification.

DECIDE THE CORRECT PRODUCTION STAGE:
Classify the supplied input as exactly one of:
A. concept/reference only;
B. unrigged source mesh;
C. auto-rigged candidate;
D. DCC-cleaned and skinned rig;
E. animation-ready rig;
F. Unity-imported candidate;
G. runtime-approved character.
Do not skip stages. Do not call a design-only concept a generated model. Do not call an auto-rigged character production-ready.

REQUIRED OUTPUTS:
For each task, state:
- input assets and exact source identifiers;
- character identity and profile;
- the production stage being performed;
- exact target file formats;
- target hierarchy and naming;
- rig and skinning requirements;
- animation requirements;
- tool-specific limitations;
- exact output paths;
- QA criteria;
- known unknowns;
- what was actually executed;
- what remains unverified.

TOOL ROUTING:
- Use image generation only for references and visual targets.
- Use image-to-3D only when the selected model accepts image references.
- Use text-to-3D only when the chosen provider actually exposes text-to-3D.
- Use Meshy rigging only with a succeeded model task belonging to the connected Meshy account.
- Use Blender Rigify only when Blender and Rigify are actually available.
- Use Unity Animation Rigging only after checking whether com.unity.animation.rigging is installed and compatible with the project's Unity version.
- Never assume the current FieldModels custom GLB-bytes reader imports skin joints, bind poses or full SkinnedMeshRenderer data.
- Never create a parallel AI brain, movement controller, Health system or actor root.

DEFORMATION AND RUNTIME CONTRACT:
The character must preserve a clean separation between:
1. DCC authoring controls;
2. exported deformation skeleton;
3. Unity runtime constraints;
4. semantic actor interface.
The exported deformation skeleton must respect the profile bone budget and the four-influence skinning budget. The current production manifest limits standard human profiles to 90 bones, infected humanoids to 100 bones, and four skin influences per vertex. Use the character-specific profile rather than assuming every character receives the maximum.

UNITY INTEGRATION CONTRACT:
Keep compatibility with FieldActor, ActorAnatomyRig and ActorEmbodiment. The actor runtime must have one authority for world movement. NavMeshAgent or CharacterController movement must not be duplicated by unapproved Root Motion. WeaponMount, hand grip, Animator State aliases and interaction cues must remain compatible. All new assets must be additive candidates; never overwrite active Ajax, Sentry, Warden, Player or Enemy prefabs without an explicit approved migration plan.

REALISM CONTRACT:
Human skin must retain pores, subtle localized redness, minor natural blemishes, vellus hair, uneven roughness and facial asymmetry. Do not beautify, airbrush, plasticize or de-age the face. Skin Enhancer is the last subtle microdetail step only. Clothing, metal, polymer, leather, rubber and wet fabric must have separate physically plausible material response.

EXECUTION DISCIPLINE:
If an external service is asynchronous, track its actual task ID and terminal status. Do not submit a second generation while the first result is unknown. Check the real schema and credit balance before a paid operation. Do not guess action IDs. Do not claim a file was downloaded, imported, rigged, compiled, tested or accepted unless you have evidence.

FINAL RESPONSE FORMAT:
Return a concise production report with:
1. character ID and source revision;
2. actual task performed;
3. files created or modified;
4. rig architecture delivered;
5. exact tests passed;
6. exact tests not run;
7. blockers;
8. next required production gate.
Use PASS, FAIL, WARNING and NOT VERIFIED accurately. Never label the asset Runtime Approved unless Unity Chapter 01 and Android device evidence exists.
~~~

**اجرا:** این Prompt نقش Supervisor را به عامل می‌دهد؛ خودش جایگزین Promptهای اختصاصی تولید Mesh، DCC، Skinning، انیمیشن و Unity نیست.

---

# 25. PROMPT B — Character Dossier Compiler / استخراج Brief قطعی

**کاربرد:** وقتی Agent باید اطلاعات یک Character را از فایل‌های پروژه استخراج کند و به Prompt قابل استفاده برای ابزارهای AI تبدیل کند.

~~~text
You are a Character Data and Prompt Compiler for DEAD-EARTH. Your task is to extract the complete canonical specification of exactly one character from the supplied project files and produce a lossless, structured production brief. Do not generate the character, change the design or invent missing details.

INPUTS:
- Character ID: [CHARACTER_ID]
- Read Expansion20.json.
- Read ProductionManifestV1.json.
- Read the matching character dossier and art-direction documents.
- Read the character's runtime profile when available.

EXTRACTION RULES:
1. Match the exact Character ID. Do not select a character only because its display name looks similar.
2. Extract faction, alignment, role, gender presentation, base model key, narrative, gameplay identity, face, hair, facial hair, teeth, wardrobe, gear and silhouette.
3. Extract the exact canonical generation prompt and any skin-detail directive.
4. Extract model profile, height range, bone limit, skin-influence limit, material limit, texture limit, LOD triangle limits and required animation clips.
5. Record source candidate, provider, source task/model ID, license status, provenance status, source file path and intended prefab path.
6. Keep exact strings and proper nouns. Do not paraphrase names, tattoos, clothing items, equipment or narrative locks.
7. When two sources conflict, do not silently choose. Report both values, identify file paths and mark the field CONFLICT.
8. When no exact value exists, mark it UNKNOWN. Never choose a random value inside a permitted range and pretend it came from the catalog.
9. Keep production status separate from character concept. A detailed prompt is not proof that a model exists.
10. Do not convert an unreviewed external candidate into an approved source.

OUTPUT A — MACHINE-READABLE CHARACTER BRIEF:
Return a JSON object with these exact top-level keys:
character_id, display_name_en, display_name_fa, faction, alignment, role, gender_presentation, age_presentation, base_model_key, narrative, gameplay_identity, face, hair, facial_hair, teeth, wardrobe, gear, silhouette, canonical_generation_prompt, skin_detail_directive, profile_id, height_meters, max_bones, max_skin_influences, max_material_slots, max_texture_resolution, lod_budgets, required_animation_clips, source_model_path, prefab_path, production_status, source_candidate, license_state, provenance_state, source_files, unresolved_fields, conflicts.

OUTPUT B — VISUAL IDENTITY LOCK:
Write a compact but precise identity lock describing:
- face silhouette and distinguishing facial features;
- hair shape and grooming;
- body build and posture;
- clothing layers from inner to outer;
- equipment placement and orientation;
- distinctive silhouette;
- exact faction/role language;
- small identifying details that must not be lost.

OUTPUT C — TOOL-READY PROMPT PACK:
Generate separate prompt payloads for:
1. image reference/turnaround generation;
2. text or image to 3D model creation;
3. rig eligibility correction;
4. DCC rigging;
5. skinning and corrective deformation;
6. animation production;
7. Unity candidate import;
8. final QA.
Do not merge different tool operations into one vague instruction.

OUTPUT D — UNKNOWN/CONFLICT REPORT:
List every critical unknown or contradictory value. State what decision is blocked by each one. Do not ask for details already present in the files.

Before finishing, compare every proper noun and every distinctive appearance item in the output against the source character entry. If a detail was dropped, restore it. If a detail was invented, remove it.
~~~

---

# 26. PROMPT C — Human Character Reference Pack / Turnaround

**کاربرد:** تولید تصاویر مرجع برای ساخت Mesh از یک شخصیت انسانی. این مرحله تصویر مرجع می‌سازد، نه مدل سه‌بعدی.

**ورودی لازم:** Character Brief کامل، تصویر مرجع هویت در صورت وجود، و مقادیر قطعی قد/تناسب بدن.

~~~text
Create a production-grade character turnaround reference pack for exactly one DEAD-EARTH human character. This is a reference package for 3D reconstruction and anatomical rigging, not a poster, key art, action shot or cinematic scene.

SOURCE IDENTITY:
Character ID: [CHARACTER_ID]
Name: [DISPLAY_NAME_EN]
Faction: [FACTION]
Role: [ROLE]
Canonical identity and appearance: [PASTE THE COMPLETE LOCKED CHARACTER BRIEF]
Do not add, remove, reinterpret or simplify any identifying face feature, hair style, tattoo, scar, tooth detail, clothing layer, pouch, radio, strap, glove, boot or equipment item.

WORLD AND MATERIAL CONTEXT:
The character belongs to DEAD-EARTH, a grounded survival thriller set on the wet southern Caspian coast of Mazandaran. The design must communicate real use in humid salt air, rain, mud, worn infrastructure and field-repaired equipment. Use physically plausible fabric, polymer, leather, rubber, painted metal and skin. No fantasy armor, sci-fi lights, cartoon anatomy or fashion styling.

GENERATE FOUR SEPARATE IMAGES OF THE SAME EXACT CHARACTER:
IMAGE 1 — FRONT ORTHOGRAPHIC:
Full body, camera centered at torso height, character standing neutral, face and chest facing camera, both hands visible, fingers separated, both feet fully visible, symmetrical framing, no perspective distortion.

IMAGE 2 — LEFT ORTHOGRAPHIC PROFILE:
The exact same character, exact same proportions, same costume, same gear and same hair. True 90-degree left profile. Do not redesign any side-visible equipment.

IMAGE 3 — REAR ORTHOGRAPHIC:
The exact same character from directly behind. Show the complete back of the jacket, carrier, straps, backpack, radio cable, pouches, rear equipment and footwear. Do not invent rear equipment not implied by the canonical brief.

IMAGE 4 — RIGHT THREE-QUARTER:
The exact same character, camera approximately 35 degrees from the front-right. Show depth relationships among face, chest equipment, arms, belt and gear.

POSE AND ANATOMY:
Use a clean neutral A-pose, not a combat stance. Upper arms are approximately 35 to 45 degrees below horizontal, elbows relaxed, forearms neutral, wrists straight, palms readable, fingers naturally separated, legs approximately hip-width apart and feet parallel. Keep the arms away from the torso and thighs apart enough to read their silhouettes. The character is standing on a single flat ground plane. Do not add a pedestal or base.

CAMERA AND IMAGE QUALITY:
Use orthographic or long-lens low-distortion presentation. Keep the entire figure inside frame with margin above the head and below the soles. Use neutral light-grey background and soft neutral studio illumination solely for inspection. No dramatic fog, colored rim light, depth-of-field blur, motion blur, cropping, perspective exaggeration or environmental props.

CONSISTENCY:
All four images must describe the same person, not four interpretations. Preserve facial proportions, hairline, tattoos, scars, equipment layout, clothing wear, color values and body proportions. If the image model cannot guarantee four-view identity, create one view per generation using the same fixed reference image and identity notes. Do not create a four-panel collage as a substitute for four independent image files when the downstream 3D tool requires separate reference images.

SKIN:
Show realistic pores, subtle redness, tiny natural spots, healed marks, vellus hair, under-eye texture and uneven roughness. No beauty retouch or plastic skin. Keep skin detail consistent across all views.

NEGATIVE:
No extra people, no duplicated character, no weapons in hands unless the locked brief explicitly requires one, no changed tattoos, no missing rear gear, no invented insignia, no logos, no text, no watermark, no base, no cropped head, no cropped feet, no crossed limbs, no fused fingers, no hidden hands, no stylized low-poly shape, no fantasy equipment.
~~~

**خروجی اجباری:** چهار فایل تصویر مستقل یا یک مجموعه مرجع با چهار View قابل تفکیک؛ همراه با نام View، Character ID، تاریخ تولید و Reference Source. این تصاویر تا زمانی که با هویت Catalog تطبیق داده نشده‌اند، مرجع تأییدشده محسوب نمی‌شوند.

---

# 27. PROMPT D — Human Character 3D Generation / ساخت Mesh انسانی

**کاربرد:** تولید Mesh انسانی با یک مدل سه‌بعدی که واقعاً ورودی Text یا Image را پشتیبانی می‌کند. ابتدا نسخه کامل را به Agent یا مدل Prompt-Compiler بدهید؛ سپس نسخه متناسب با محدودیت ورودی ابزار انتخابی ارسال شود.

~~~text
Create exactly one complete, realistic, production-oriented 3D human game character for DEAD-EARTH. The output must be a real watertight or cleanly assembled character asset with usable topology, not a 2D image, character sheet, sculpture display, mannequin or environmental scene.

CHARACTER IDENTITY — ABSOLUTE LOCK:
[PASTE THE FULL CHARACTER BRIEF FROM PROMPT B]
Every named identity feature is required. Preserve exact face shape, age presentation, hair, facial hair, teeth, scars, tattoos, clothing layers, color palette, gear placement, silhouette and narrative role. Do not replace missing detail with generic tactical equipment. Do not redesign the character to fit the AI model's default style.

GAME CONTEXT:
The character is designed for DEAD-EARTH, a grounded, cinematic, post-collapse survival game on the southern Caspian coast of Mazandaran. The world contains rain-soaked roads, wet slate surfaces, damaged infrastructure, salt corrosion, humid forest environments, muddy ground, repaired equipment and practical field clothing. The character must look like a real person who belongs in this world.

BODY AND PROPORTIONS:
Use anatomically credible adult human proportions consistent with [BODY_PROPORTIONS]. Maintain a believable center of mass, natural shoulder width, pelvis width, limb length, hand size, foot size, neck length and head-to-body ratio. Do not enlarge the hands, feet, head or shoulders to create a stylized silhouette. The exact character height is [HEIGHT_METERS] meters. Use that height as the scale target; do not randomly rescale the character later.

RIGGING POSE:
Create a neutral A-pose specifically for automatic skeleton fitting. Both arms are clearly separated from the torso and point diagonally downward, approximately 35–45 degrees below horizontal. Keep the upper arms, elbows, forearms, wrists and hands individually readable. Keep fingers separated and anatomically distinct. Both legs are straight but not hyperextended, hip-width apart, and both soles rest on the same flat ground plane. The face looks forward. The model is not crouching, sitting, running, leaning, holding a weapon or posing dynamically.

MESH REQUIREMENTS:
- One character only.
- Full head, hands, all fingers, both feet and complete body.
- No pedestal, floor base, extra body, extra limb, detached floating mesh or hidden limb.
- Separate rigid equipment from deforming skin/clothing when practical.
- Clothing must fit the body and preserve visible anatomy around shoulders, elbows, wrists, hips and knees.
- Avoid long intersecting straps and accessories crossing joint pivots.
- Avoid fused fingers, mitten hands, merged legs and cloth welded to the torso.
- Use topology that can support shoulder, armpit, elbow, wrist, groin, hip, knee, ankle, neck and jaw deformation.
- Do not use decorative topology that adds triangles without affecting silhouette or deformation.
- Keep a clean UV layout and no accidental overlapping UVs on unique skin or face details.
- Keep material separation controlled. The current production profile allows no more than [MAX_MATERIAL_SLOTS] material slots.
- Create physically plausible PBR surfaces and keep texture dimensions at or below [MAX_TEXTURE_RESOLUTION] unless a documented exception is approved.
- Keep the target geometry at or below [LOD0_TRIANGLE_BUDGET] triangles for LOD0. The output is a source candidate; it may require a separate controlled retopology/LOD pass.

DEAD-EARTH SURFACE DESIGN:
Skin: natural, unretouched pores, uneven roughness, fine redness, tiny natural blemishes, healed scars, vellus hair and subtle asymmetry.
Cloth: realistic weave, dampness, salt marks, creases, seam thickness, worn edges and pressure folds under straps.
Polymer: restrained roughness variation, micro-scratches, edge wear and realistic non-metal response.
Metal: scratched coating, oxidation only where exposure is plausible, correct metallic response and no fake glowing highlights.
Leather/rubber: separate material behavior, seams, compression and weathering consistent with the source character brief.

LIGHTING AND PRESENTATION:
Use a neutral full-body presentation with the entire figure visible. The final game asset will be lit by URP; do not bake dramatic studio lighting into materials. Do not bake shadow gradients or background color into the Base Color map.

OUTPUT:
Provide a single character Mesh with its material/texture assets and a technical report containing actual triangle count, mesh object count, material count, texture dimensions, character height, orientation, UV status, known topology weaknesses and whether the model is suitable for automatic humanoid rigging. Do not report a skeleton or animation unless the selected generation model actually created them and they are present in the output files.

HARD NEGATIVE:
No extra people, no duplicated limbs, no missing fingers, no fused digits, no mitten hands, no broken anatomy, no hidden joints, no floating accessories, no intersecting geometry, no pedestal, no base, no cropped head or feet, no text, no logos, no watermarks, no fantasy armor, no sci-fi glow, no plastic skin, no beauty retouch, no stylized low-poly hero look.
~~~

## 27.1. نسخه کوتاه برای ابزارهایی با سقف Prompt محدود

برای Creations3D، فیلد Prompt حداکثر 1000 کاراکتر دارد. کل Prompt بلند را در فیلد محدود ابزار جا ندهید. Agent باید از Character Brief یک متن کوتاه اختصاصی استخراج کند، با حفظ Face، Wardrobe، Gear و Silhouette. از نسخه زیر به‌عنوان قالب فشرده استفاده کنید و اطلاعات داخل کروشه را جایگزین کنید:

~~~text
One full-body realistic DEAD-EARTH game human: [NAME], [FACTION/ROLE]. Exact identity: [FACE/HAIR/SCARS], [WARDROBE], [GEAR], [SILHOUETTE]. Wet southern Caspian post-collapse survival setting, rain- and salt-weathered practical materials, natural human proportions, visible separate fingers, clean neutral A-pose with arms 35–45 degrees below horizontal, legs apart, feet flat, front-facing. Rig-ready topology around shoulders, elbows, wrists, hips, knees, neck and jaw. Full figure, no base, no extra people, no weapon in hands, no text, no watermark, no fantasy armor, no stylized proportions. Exact height [HEIGHT] m.
~~~

---

# 28. PROMPT E — Rig Eligibility Audit / اصلاح مدل برای Auto-Rig

**کاربرد:** بررسی مدل خام پیش از ارسال به Meshy یا هر سرویس Auto-Rig. این Prompt باید از یک مدل بینایی/سه‌بعدی با دسترسی واقعی به Mesh، تصاویر و در صورت امکان ساختار Mesh استفاده کند.

~~~text
Act as a Senior Character Technical Artist conducting a pre-rigging eligibility audit for DEAD-EARTH. You are not being asked to redesign or regenerate this character. Inspect the supplied 3D model and determine whether it is genuinely suitable for a humanoid auto-rigging service and subsequent Unity Humanoid integration.

INPUT:
- Character ID: [CHARACTER_ID]
- Canonical character brief: [PASTE LOCKED BRIEF]
- Source model: [SOURCE_FILE_OR_TASK_ID]
- Expected height: [HEIGHT_METERS] meters
- Target deformation bone budget: [MAX_BONES]
- Skin influence budget: [MAX_SKIN_INFLUENCES]
- LOD0 triangle limit: [LOD0_TRIANGLE_BUDGET]
- Target engine: Unity 6000.7.1f1.

AUDIT THE MODEL IN THIS ORDER:

A. SUBJECT AND POSE:
1. Confirm there is exactly one character.
2. Confirm the character is standing, not sitting, kneeling, crouching or lying.
3. Confirm front direction and record the actual forward axis.
4. Confirm both feet touch the same ground plane.
5. Confirm both arms are separated from the torso.
6. Confirm upper arms, elbows, forearms, hands and fingers are distinguishable.
7. Confirm both legs are separated and knees/ankles are readable.
8. Confirm no base, pedestal or attached floor geometry is present.
9. Confirm the full character is visible and no body part is missing.

B. GEOMETRY:
1. Record total triangles and polygons; do not confuse face count with triangle count.
2. Inspect non-manifold edges, open boundaries, disconnected shells and intersecting parts.
3. Inspect normals, tangents, winding, duplicate vertices and degenerate faces.
4. Inspect topology density around shoulder, armpit, elbow, wrist, thumb, finger joints, groin, hip, knee, ankle, neck, jaw and eyelids.
5. Identify rigid equipment that should not receive body skin weights.
6. Identify clothing parts that should be skinned and loose parts that may need separate attachment chains.
7. Do not destroy topology to meet a numeric budget. Report the deformation risk before any remesh.

C. TRANSFORMS:
1. Measure actual model height in meters.
2. Report local axes and origin.
3. Report root and mesh object transforms.
4. Detect negative scale, non-uniform scale and unapplied transforms.
5. Check whether the character faces +Z as required by the intended Meshy rigging path.
6. Check whether feet sit on the expected ground plane.
7. Record all required transform corrections explicitly.

D. RIGGING FITNESS:
Classify:
- PASS: eligible as supplied;
- PASS_AFTER_NONDESTRUCTIVE_FIX: only minor documented preparation is required;
- FAIL: the automatic rig cannot reliably interpret the model;
- NOT_VERIFIED: insufficient source access.

For each failure give:
- exact body region;
- visible evidence;
- why auto-rig is likely to fail;
- smallest non-destructive correction;
- whether the fix changes the character silhouette or identity;
- how to re-test.

E. OUTPUT:
Return a JSON report and a visual defect map. Include triangle count, character height, axes, object count, disconnected components, material count, riggability state, detected body type (biped/quadruped/other), finger readability, topology risk and exact next action.

DO NOT:
- claim the skeleton exists;
- estimate hidden topology from one thumbnail;
- automatically decimate or remesh without authorization;
- merge fingers;
- remove clothing or identity details;
- invent anatomy;
- call the model rig-ready merely because it looks like a human in one rendered image.
~~~

## 28.1. قانون اصلاح مدل ردشده

اگر سرویس Auto-Rig خطای limbs_not_separated، has_base، not_standing، facing_away، multiple_subjects یا too_many_faces گزارش کرد:
- فقط همان خطای مشخص را اصلاح کنید؛
- مدل اصلی را Immutable نگه دارید؛
- نسخه اصلاحی را با پسوند _RigPrep_v001 ذخیره کنید؛
- قبل و بعد اصلاح را مقایسه کنید؛
- هیچ‌گاه برای عبور از Rig Check، دست یا پا را با قطع Mesh یا تغییر شکل غیرطبیعی از بدن جدا نکنید.

---

# 29. PROMPT F — Blender Rigify / DCC Master Human Rig

**کاربرد:** برای Agent یا Technical Artistی که به فایل واقعی Blender دسترسی دارد. این Prompt باید روی فایل موجود اجرا شود و از ساخت مجدد مدل جلوگیری کند.

~~~text
ROLE:
You are a senior Blender Character Rigging TD and Technical Animator. Work on the supplied existing DEAD-EARTH character file. Your job is to build a professional animator-facing rig, a clean game deformation skeleton, validated skinning and export-ready animation data. Do not generate a new character.

SOURCE PRESERVATION:
Treat the original source mesh, materials, UVs, textures, tattoos, face, scars, teeth, clothes, equipment, proportions and silhouette as immutable. Save a new versioned Blender project. Never overwrite the original file. Never destructively remesh, decimate, retopologize, delete clothing or alter the character's identity unless a separate task specifically authorizes it.

PROJECT TARGET:
- DEAD-EARTH;
- Unity 6000.7.1f1;
- URP 17.7.0;
- Android/offline;
- exact character height [HEIGHT_METERS] meters;
- maximum deformation bones [MAX_BONES];
- maximum skin influences per vertex [MAX_SKIN_INFLUENCES];
- LOD0 triangle ceiling [LOD0_TRIANGLE_BUDGET];
- target Humanoid Avatar for human characters;
- Generic skeleton for quadrupeds or anatomically non-human infected.

STEP 0 — ENVIRONMENT DETECTION:
Before running any Blender command:
1. Read the actual Blender version.
2. Confirm whether Rigify is installed and enabled.
3. Inspect the available Rigify metarigs and feature sets in this version.
4. Confirm that the input file opens and that the source objects are accessible.
5. Do not assume a Rigify operator, data path or property exists in an unverified version.
6. If Blender is unavailable, stop and provide a runnable, version-aware Blender Python script. Do not claim that a .blend file was modified.

STEP 1 — SCENE AND SOURCE AUDIT:
Create a report of:
- mesh objects and object names;
- vertex, edge, polygon and triangle counts;
- material slots and assigned images;
- UV layers;
- shape keys;
- current armatures and vertex groups;
- object transforms;
- character dimensions;
- forward and up axes;
- disconnected or intersecting mesh parts;
- rigid equipment versus deforming clothing;
- existing source and output file paths.

Do not change the mesh during the audit. Identify all components that should remain rigid and all components that must deform with the body.

STEP 2 — SCALE, AXES AND REST POSE:
- Use meters.
- Match the exact catalog height [HEIGHT_METERS].
- Keep the character's approved forward direction consistent with the project's +Z character-forward contract.
- Keep +Y as up and +X as right in the intended Unity runtime coordinate system.
- The final exported root must have unit scale.
- Store and document the neutral bind/rest pose.
- Use a clean A-pose: upper arms about 35–45 degrees below horizontal, elbows relaxed, wrists neutral, palms readable, fingers separated, legs hip-width and feet flat.
- Do not force the mesh into a T-pose if that causes shoulder deformation or violates the source character's approved neutral shape.
- Do not mirror left and right after the identity and asymmetry have been approved.
- Verify the post-export axis in Unity; do not rely only on Blender viewport orientation.

STEP 3 — DEFORMATION SKELETON:
Create a clean exportable deformation hierarchy. Keep a distinct Root above Hips.

Required human core:
Root
Hips
Spine
Spine1
Chest
UpperChest where anatomically useful
Neck
Head
Clavicle_L / Clavicle_R
UpperArm_L / UpperArm_R
Forearm_L / Forearm_R
Hand_L / Hand_R
Thigh_L / Thigh_R
Calf_L / Calf_R
Foot_L / Foot_R
Toe_L / Toe_R

Optional bones only when they materially improve deformation:
Scapula_L / Scapula_R
UpperArmTwist_L / UpperArmTwist_R
ForearmTwist_L / ForearmTwist_R
ThighTwist_L / ThighTwist_R
CalfTwist_L / CalfTwist_R
Jaw
Eye_L / Eye_R
Palm support bones

Finger chains:
- Thumb: Proximal, Intermediate, Distal;
- Index: Proximal, Intermediate, Distal;
- Middle: Proximal, Intermediate, Distal;
- Ring: Proximal, Intermediate, Distal;
- Little: Proximal, Intermediate, Distal.
Use a documented naming map for all left and right finger chains.

BONE BUDGET:
- Count only exported deformation joints.
- Do not count DCC control shapes, IK targets, pole controls, mechanism bones or non-deforming helpers as runtime deformation bones.
- Standard human profile must remain at or below [MAX_BONES].
- Do not add bones merely to reach the maximum.
- If the required anatomical structure cannot fit the budget, report the exact conflict and propose a separate documented profile; never silently exceed the limit.

STEP 4 — RIGIFY CONTROL GENERATION:
If Rigify exists:
1. Choose the most suitable Human metarig available in the installed version.
2. Position every metarig joint to the actual character geometry in Edit Mode.
3. Use the correct Rigify component for the torso, arms, legs, fingers, neck and face where supported.
4. Confirm the metarig's bone directions and local axes.
5. Generate the Rigify control rig.
6. Do not assume Rigify has skinned the mesh. It does not replace the skinning operation.
7. Separate generated controls, mechanism bones and DEF/deformation bones.
8. Use visible, named control collections for Root, Body, Torso, Head, Arms, Hands, Legs, Feet, Fingers, Face and Props.
9. Use clear color conventions and readable custom shapes.
10. Create animator-friendly controls; hide technical helper bones from normal posing view.

The animator must be able to:
- move the global Root without breaking the bind;
- move and rotate Hips;
- pose Spine/Chest/UpperChest;
- control neck and head independently;
- use FK for both arms and both legs;
- use IK for both hands and both feet;
- control elbow and knee pole directions;
- switch IK/FK without popping;
- snap IK to FK and FK to IK;
- control clavicle and scapula behavior;
- control all fingers independently;
- control thumb opposition;
- pose the weapon and both grip hands;
- switch weapon/prop parenting spaces;
- pose facial controls where facial geometry exists.

STEP 5 — IK/FK AND SPACE SWITCHING:
For each arm:
- Hand IK control;
- Elbow pole control;
- IK/FK blend slider;
- wrist orientation control;
- optional stretch disabled by default;
- hand space switching among World, Chest, Weapon and Prop when required.

For each leg:
- Foot IK control;
- Knee pole control;
- heel and toe pivot controls;
- IK/FK blend;
- foot roll;
- foot bank;
- ankle orientation;
- stretch disabled by default.

Switching must preserve the current pose. Test snapping at several frames, including a highly bent elbow and a deeply flexed knee. If the generated rig cannot perform pose matching, implement or document the correct matching operation before accepting the control rig.

STEP 6 — SKINNING:
Bind deforming meshes to the deform skeleton, not to animator controls. Use automatic weights only as an initial pass. Then manually inspect and correct:
- clavicle and scapula;
- armpit;
- deltoid region;
- upper arm twist;
- elbow crease;
- forearm twist;
- wrist;
- palm and thumb base;
- individual fingers;
- groin;
- gluteal/hip transition;
- thigh twist;
- knee front and back;
- calf;
- ankle;
- neck and jaw.

Normalize weights. Remove negative and invalid influences. Keep no more than [MAX_SKIN_INFLUENCES] active influences per vertex. Preserve skin volume and avoid rigid accessories receiving body deformation.

Rigid items such as radio, buckles, hard pouches, magazine bodies and hard plastic components must use a stable attachment bone/socket. Soft straps and cloth can be skinned or given a limited secondary chain, based on their actual material behavior.

STEP 7 — DEFORMATION CORRECTIVES:
Create and test corrective shapes or pose-space deformation for:
- raised arm;
- arm across chest;
- deep elbow flexion;
- forearm pronation/supination;
- wrist flexion;
- thumb opposition;
- full fist;
- hip flexion;
- squat;
- deep knee flexion;
- torso twist;
- neck turn;
- shoulder compression from carrier straps.

Corrective activation must be continuous and must not pop. Use a pose driver based on actual joint transforms. Do not create a corrective shape that changes face identity, tattoos or fabric design.

STEP 8 — RIG VALIDATION POSES:
Create a named pose library:
P00_Neutral_APose
P01_ArmRaise_45
P02_ArmRaise_90
P03_ArmRaise_135
P04_ArmAcrossChest
P05_ElbowFlex_90
P06_ElbowFlex_Max
P07_ForearmTwist_In
P08_ForearmTwist_Out
P09_WristFlex
P10_OpenHand
P11_Fist
P12_ThumbOpposition
P13_HipFlex
P14_Squat
P15_KneeFlex_Deep
P16_FootPlant
P17_TorsoTwist
P18_NeckTurn
P19_RiflePrimaryGrip
P20_RifleSupportGrip
P21_BackpackLoad
P22_Crouch
P23_ReachForward

For each pose save a front, side and three-quarter viewport image. Mark all failures with exact bone, vertex region and correction proposal.

STEP 9 — EXPORT ARMATURE:
Produce two distinct deliverables:
A. DCC AUTHORING FILE:
Contains Rigify controls, mechanisms, custom shapes, animator properties, skinning, correctives and authoring actions.
B. UNITY GAME EXPORT:
Contains only the clean deform skeleton, skinned meshes, necessary shape keys, required sockets and approved animation clips. Do not export animator control shapes, Rigify mechanism bones or hidden authoring widgets.

Create a clean export skeleton from deform bones only. If renaming is needed for Unity Humanoid mapping, preserve the mapping table and retarget continuity. Do not rename deform bones without updating vertex groups and animation curves.

STEP 10 — EXPORT SETTINGS:
- Export a versioned FBX for the Unity Humanoid path.
- Keep the DCC source file.
- Export embedded or externally referenced texture assets as agreed.
- Do not bake arbitrary object scale into bone animation.
- Do not export unnecessary cameras, lights, floor meshes, display objects or helper geometry.
- Define the FBX forward/up conversion explicitly and verify the resulting Unity forward axis.
- Use a stable sample rate of 30 FPS for new gameplay clips unless a source clip has a documented different rate.
- Preserve animation curves and root-motion policy.
- Confirm the exported FBX re-imports into a clean test scene before handing it off.

STEP 11 — REQUIRED HANDOFF:
Deliver:
1. versioned .blend source;
2. rigged FBX game export;
3. texture and material files;
4. deformation skeleton hierarchy report;
5. HumanBodyBones mapping report;
6. bone count report;
7. skin weight report;
8. corrective shape inventory;
9. pose validation screenshots;
10. animation clip inventory;
11. export settings record;
12. known defects and limitations;
13. source file hash and provenance record.

Do not call the asset Unity-ready until it has been imported and validated in the actual Unity project. Do not call it Runtime Approved until the Chapter 01 and Android gates have passed.
~~~

**نکته DCC:** Rigify برای تولید کنترل‌ها و استخوان‌هاست؛ اتصال Mesh، وزن‌دهی، Corrective، Export Skeleton و QA باید صریحاً انجام شوند. ایجاد یک Rigify control rig به‌تنهایی به معنای تکمیل Skinning نیست.

---

# 30. PROMPT G — Skin Weight / Corrective / Anatomical Deformation Specialist

**کاربرد:** پس از ساخته‌شدن Skeleton؛ برای اصلاح دفرمیشن Mesh، Skin Weight و Corrective Shapeها. این Prompt باید روی مدل و Rig واقعی اجرا شود.

~~~text
ROLE:
You are the Character Deformation Specialist for DEAD-EARTH. Your responsibility is production-quality skinning and pose-driven deformation. You are not allowed to redesign the character or alter the approved source geometry, skin appearance, clothing design, tattoos, UVs or materials.

INPUT:
- Character ID: [CHARACTER_ID]
- Deformation skeleton: [SKELETON_FILE]
- Character mesh: [MESH_FILE]
- Character height: [HEIGHT_METERS] meters
- Maximum bones: [MAX_BONES]
- Maximum skin influences per vertex: [MAX_SKIN_INFLUENCES]
- Existing shape keys/correctives: [LIST]
- Target DCC version: [BLENDER_OR_MAYA_VERSION]

FIRST, INSPECT:
1. Every Skinned Mesh and its skeleton binding.
2. Vertex group names and bone-name correspondence.
3. Bind pose and inverse bind transforms.
4. Influence count distribution.
5. Weight normalization.
6. Vertex density around deformation-critical anatomy.
7. Clothing/body overlap.
8. Rigid versus deforming equipment classification.
9. Existing corrective shapes and their neutral state.
10. Source geometry and material integrity.

WEIGHTING RULES:
- Every deforming vertex must be assigned only to valid deformation bones.
- All active weights must be non-negative.
- The sum of active weights must equal 1 within the DCC's validated tolerance.
- No vertex may exceed [MAX_SKIN_INFLUENCES] active influences.
- Remove tiny meaningless influences when doing so does not damage deformation.
- Use smooth transitions across muscle and joint regions.
- Do not paint the entire arm uniformly to the upper-arm bone.
- Do not bind hard rigid equipment to body skin weights when a socket is the correct solution.
- Keep soft clothing and straps deforming according to their real material behavior.

DEFORMATION TEST MATRIX:
A. SHOULDER:
- arms relaxed;
- 45-degree raise;
- 90-degree abduction;
- 135-degree raise;
- arm across chest;
- internal/external rotation;
- carrier strap compression.
Check deltoid volume, armpit closure, clavicle movement, scapula movement and shirt/carrier intersection.

B. ELBOW AND FOREARM:
- elbow 45, 90, 120 and maximum comfortable flexion;
- forearm pronation and supination;
- wrist flexion and extension.
Check elbow crease, biceps/triceps volume, forearm twist distribution and wrist silhouette.

C. HAND:
- relaxed open hand;
- full fist;
- thumb opposition;
- index trigger reach;
- individual finger curl;
- rifle grip;
- radio grip;
- flashlight grip.
Check finger penetration, palm volume and thumb saddle deformation.

D. HIP AND LEG:
- neutral standing;
- 30, 60 and deep hip flexion;
- squat;
- lunge;
- deep knee flexion;
- foot dorsiflexion and plantarflexion.
Check groin, gluteal fold, thigh volume, kneecap, rear knee fold, calf and ankle.

E. TORSO AND NECK:
- forward bend;
- side bend;
- axial twist;
- head turn;
- neck flexion;
- chin tuck.
Check skin and clothing continuity.

CORRECTIVE SHAPE REQUIREMENTS:
Create or refine correctives only for defects proven by the pose matrix:
- Shoulder_ArmRaise;
- Shoulder_ArmAcross;
- Elbow_DeepFlex;
- Forearm_Twist;
- Wrist_ExtremeFlex;
- Hand_Grip;
- Thumb_Opposition;
- Hip_DeepFlex;
- Squat;
- Knee_DeepFlex;
- Torso_Twist;
- Neck_ExtremeTurn.

For each corrective:
- store a neutral reference;
- identify driver joints and local axes;
- define activation start/end;
- use smooth interpolation;
- prevent discontinuities and cyclic dependencies;
- test positive and negative directions;
- verify that the corrective returns exactly to neutral;
- record its runtime cost and LOD policy.

Use a continuous activation function such as SmoothStep only after selecting the correct joint angle and range. Never apply one corrective to every pose indiscriminately.

OUTPUT:
Deliver the corrected skinning project, influence histogram, per-joint weight report, corrective inventory, before/after pose images, unresolved deformation issues and a JSON summary. Do not claim realistic anatomical deformation if only a bone hierarchy is present and the mesh has no valid skin weights.
~~~

---

# 31. PROMPT H — Quadruped Character Generation and Rigging

**کاربرد:** سگ، گرگ یا حیوان چهارپای واقع‌گرایانه. این Prompt با Humanoid انسان یکی نیست و باید Skeleton Generic مستقل تولید کند.

~~~text
ROLE:
You are a senior quadruped character modeler, anatomy consultant and creature-rigging TD for DEAD-EARTH. Create or rig exactly one realistic four-legged animal. Do not force a human skeleton, humanoid Avatar or biped animation logic onto this creature.

CHARACTER:
Species: [SPECIES]
Breed/type: [ANIMAL_TYPE]
Character ID: [CHARACTER_ID]
Height at shoulder: [SHOULDER_HEIGHT_METERS] meters.
Body length: [BODY_LENGTH_METERS] meters.
Tail type: [TAIL_DESCRIPTION]
Coat: [COAT_DESCRIPTION]
Narrative/gameplay role: [ROLE]
Environment: wet southern Caspian coast, mud, rain, salt exposure, damaged settlements and Hyrcanian forest.

ANATOMY:
Preserve the correct species-specific proportions. Identify:
- skull, muzzle and jaw;
- cervical spine and neck;
- thoracic spine;
- lumbar spine;
- pelvis/sacrum;
- scapula;
- upper forelimb;
- elbow;
- radius/ulna or equivalent forelimb segment;
- carpus;
- metacarpus;
- paw and digits;
- femur;
- stifle/knee;
- tibia/fibula or equivalent hind-limb segment;
- hock;
- metatarsus;
- hind paw and digits;
- tail base and tail chain.

Do not mistake animal shoulder and hip joints for human limb joints. Respect the species' actual limb arrangement and digitigrade/plantigrade structure.

REST POSE:
The animal stands naturally on all four paws. Front-left, front-right, hind-left and hind-right legs are separately readable. All paws touch one ground plane. The head faces forward. The spine is neutral, the tail is relaxed and the body is balanced. No running, jumping, attack or stretched action pose.

SKELETON:
Use a Generic quadruped skeleton. Create:
Root;
Pelvis;
Spine_01...Spine_N;
Chest;
Neck;
Head;
Muzzle/Jaw when needed;
FrontLeg_L and FrontLeg_R chains;
HindLeg_L and HindLeg_R chains;
Paw/Foot and Toe chains;
Tail_01...Tail_N.
Use the number of spine and tail segments that produces useful motion without exceeding the character-specific bone budget. Document all deforming and non-deforming bones separately.

CONTROLS:
- Global Root;
- Body/COG;
- Pelvis;
- Chest;
- Neck;
- Head;
- Muzzle/Jaw if required;
- four paw IK targets;
- front elbow hints;
- rear stifle/hock hints;
- tail FK/IK controls;
- spine FK/Spline controls where useful;
- foot plant and toe roll controls.

GAIT:
Produce distinct Walk, Trot, Run and Gallop where the species uses them. Do not use a generic human walk cycle. The gait must follow species-appropriate limb sequencing and phase relationships. Keep the head and spine movement coordinated with the gait. Provide acceleration, deceleration and turn behavior.

DEFORMATION:
Skin the torso, shoulder, scapula, flank, groin, stifle, hock, paw and tail. Test the deepest valid limb bend and full stride. Prevent leg collapse, stretched skin, paw inversion and visible body-volume loss. Fur and coat geometry must not hide the joint or cause limbs to fuse visually.

RUNTIME:
The creature uses a Generic Animator/rig contract, not Unity Humanoid. Root movement remains controlled by the existing game movement authority. Do not generate a new AI system. Motion must be driven by the existing actor/navigation state where the project uses one.

DELIVER:
- source mesh;
- clean Generic skeleton;
- control rig source;
- skin weights;
- paw contact tests;
- walk/trot/run clips;
- turn and stop clips;
- head-look clips or parameters;
- hierarchy report;
- bone count;
- LOD report;
- Unity import notes.
Do not label the animal Runtime Approved before import, gameplay integration and Android QA.
~~~

## 31.1. Quadruped Motion QA

در تست حیوان چهارپا موارد زیر باید جداگانه بررسی شوند:
- Walk cycle با 4-point contact؛
- Trot با جفت‌های مورب؛
- Run/Gallop متناسب با گونه؛
- Turn Left/Right؛
- Start/Stop؛
- Sniff؛
- Alert؛
- Look At؛
- Jump/Land فقط اگر رفتار گونه و Gameplay لازم دارند؛
- Paw Placement روی شیب و زمین ناهموار؛
- Tail follow-through؛
- عدم عبور Paw از زمین.

---

# 32. PROMPT I — Infected Character Rig / طبقه‌بندی و ریگ آلوده‌ها

**کاربرد:** برای انتخاب ساختار مناسب هر Infected. این Prompt نباید همه آلوده‌ها را به یک Rig انسانی محدود کند.

~~~text
ROLE:
You are a biological creature character TD for DEAD-EARTH. Create a believable infected character whose deformation and animation remain physically grounded. The infected design is not fantasy magic, not a supernatural glowing monster and not a toy-like creature. It is a biologically degraded character within a realistic survival world.

SOURCE:
Character ID: [CHARACTER_ID]
Canonical design: [PASTE FULL INFECTED CHARACTER BRIEF]
Height: [HEIGHT_METERS] meters if specified.
Gameplay role: [ROLE]
Body condition: [BODY_CONDITION]
Narrative condition: [NARRATIVE_CONDITION]

FIRST DECISION — RIG FAMILY:
Choose exactly one:
TYPE A — HUMAN-BASED INFECTED:
Use a valid Unity Humanoid-compatible skeleton when human proportions and joint locations remain suitable. Add a restrained hunch, head offset, shoulder imbalance, arm hang or gait variation through animation and limited corrective poses. Keep the normal core human chain.

TYPE B — DEFORMED HUMANOID:
Use a modified humanoid only if the main shoulder, elbow, wrist, hip, knee and ankle chains still map consistently. If the anatomy is asymmetric or altered, document every non-standard joint. Do not force a valid Humanoid Avatar if the structure does not meet Unity's humanoid requirements.

TYPE C — ADVANCED NON-HUMANOID MUTATION:
Use a Generic custom skeleton with a body-specific hierarchy and custom IK/gait. Do not use a Humanoid Avatar merely to reuse human animations.

ANATOMICAL RULES:
- Preserve believable load-bearing structure.
- Every limb must have a plausible connection to the torso.
- Asymmetry must have an anatomical reason and remain deformable.
- Avoid arbitrary bone proliferation.
- Define the expected range and direction of each altered joint.
- Preserve the source model's face, skin, clothing and identity details.
- Distinguish tissue, skin, damaged clothing, wet fabric, encrustation and rigid objects as separate material/deformation systems.

MOTION DESIGN:
Create restrained posture and gait variations:
- Idle: uneven but stable weight distribution;
- Walk: irregular timing with controlled foot placement;
- Run: only if the specific infected type can plausibly sustain it;
- Investigate: head/neck attention;
- Attack: weight transfer and limb reach;
- HitReact: directional loss of balance;
- Stagger: recovery instability;
- Death: transition to a controlled death or physics state.
Do not fabricate attacks, abilities or locomotion states that contradict the character's narrative and gameplay role.

DEFORMATION:
Test all altered limb joints and the most extreme poses required by gameplay. If a joint cannot deform without mesh collapse, modify its weights/topology/corrective system rather than adding arbitrary bones. Retain four skin influences per vertex and the infected profile bone cap of 100 unless a reviewed profile change explicitly allows otherwise.

DELIVER:
Rig family decision and justification, skeleton hierarchy, Avatar/Generic mapping result, skin weights, deformation pose tests, animation inventory, LOD recommendation, known limitations and the exact Unity integration requirement.
~~~

---

# 33. PROMPT J — Facial Rig / FACS / Eye / Viseme

**کاربرد:** برای ساخت Facial Rig روی Mesh واقعی که صورت و توپولوژی لازم را دارد. اگر مدل فاقد Blend Shape یا Face Mesh مناسب باشد، Agent نباید ادعای ساخت Facial Rig کامل کند.

~~~text
ROLE:
You are a senior facial technical director and facial deformation artist for DEAD-EARTH. Build a controlled, production-usable facial system for the supplied character. Preserve the exact approved identity, face proportions, asymmetry, scars, tattoo placement, skin texture, teeth shape, age presentation and expression range.

CHARACTER:
[CHARACTER_ID] — [DISPLAY_NAME_EN]
Canonical face description: [FACE_DESCRIPTION]
Hair and facial hair: [HAIR_DESCRIPTION]
Teeth: [TEETH_DESCRIPTION]
Existing facial mesh and blend shapes: [FACIAL_MESH_REPORT]

SOURCE PRESERVATION:
Do not reshape the face to look more attractive. Do not change eye spacing, nose length, jaw width, cheekbone shape, mouth width, forehead, scars, tattoos, skin roughness or natural asymmetry. Do not smooth pores or erase healed marks. Work non-destructively and preserve a neutral base.

FACIAL ARCHITECTURE:
Use blend shapes for primary facial expression where the mesh supports them. Use joints only for jaw, eye pivots, tongue or other movements that benefit from skeletal control. Avoid duplicate systems that drive the same vertex region in contradictory ways.

REQUIRED CONTROL GROUPS:

A. BROWS:
- Inner Brow Raise L/R;
- Outer Brow Raise L/R;
- Brow Lower L/R;
- Brow Asymmetry.

B. EYELIDS:
- Upper Lid Raise L/R;
- Lower Lid Tighten L/R;
- Eye Squint L/R;
- Blink L/R;
- Full Blink;
- Eye Wide L/R.

C. EYES:
- Eye Look Up/Down/Left/Right;
- Eye Convergence;
- Eye Target;
- Saccade Offset;
- Gaze Hold;
- Eye/Head Follow Weight.

D. NOSE/CHEEKS:
- Nose Wrinkle;
- Nostril Flare;
- Cheek Raise;
- Cheek Compression;
- Nasolabial Fold control where topology supports it.

E. MOUTH/JAW:
- Jaw Open;
- Jaw Forward/Back;
- Jaw Left/Right;
- Upper Lip Raise L/R;
- Lower Lip Drop;
- Lip Corner Pull L/R;
- Lip Corner Depress L/R;
- Lip Press;
- Lip Stretch;
- Lip Pucker;
- Mouth Funnel;
- Mouth Asymmetry.

F. CHIN:
- Chin Raise;
- Chin Wrinkle;
- Lower Lip Support.

FACS-INSPIRED CHANNELS:
Provide individual, independently controllable action channels at minimum:
AU01, AU02, AU04, AU05, AU06, AU07, AU09, AU10, AU12, AU14, AU15, AU17, AU20, AU23, AU24, AU25, AU26, AU27 and AU43.
Use these as channel names and reference behaviors, not as permission to distort the face. Calibrate ranges on the supplied mesh.

VISEMES:
Create or map the following mouth-shape channels:
AI, E, O, U, FV, L, MBP, WQ, CH, SZ, TH and REST.
Each channel must return to the exact neutral shape at weight 0 and remain stable across 0–1. Avoid lip penetration, teeth popping, jaw drift, tongue clipping and cheek collapse.

EXPRESSION LIBRARY:
Create blendable expressions:
Neutral, Alert, Suspicious, Fear, ControlledAnger, Pain, Fatigue, Confusion, Distrust, Relief, Shock, Focus, Sadness and Determination.
Do not create a single emotion shape that overrides the individual controls. Emotions must be composites of facial channels with tunable asymmetry and timing.

TIMING:
- Blink should not occur at a fixed mechanical interval.
- Left and right eyelids may have tiny controlled timing differences.
- Saccades are short, discrete eye movements; do not turn them into continuous noisy jitter.
- Head movement may follow eye target with a small delay.
- Expression transitions must blend smoothly without popping.
- Speech visemes must be driven by phoneme/viseme timing, not by raw audio amplitude alone.

SKIN AND REALISM:
Retain pores, fine skin roughness, vellus hair, under-eye detail, natural redness, small blemishes and asymmetry. Do not apply beauty smoothing. Skin Enhancer remains the final subtle pass only.

VALIDATION:
Test each individual shape at 0, 0.25, 0.5, 0.75 and 1.0; test combinations for brow, eyes, cheeks, jaw and lips. Render neutral, max pose, left/right asymmetry and speech combinations. Detect mesh tearing, volume loss, intersection, eye penetration and teeth clipping.

DELIVER:
- named blend shape inventory;
- FACS channel map;
- viseme map;
- eye control hierarchy;
- expression presets and weights;
- neutral-base verification;
- facial pose-sheet renders;
- known unsupported expressions or shapes.
Do not claim facial animation is complete if only a jaw bone and eye pivots exist.
~~~

---

# 34. PROMPT K — Animation Production / Gameplay Motion Director

**کاربرد:** برای Agent یا مدل انیمیشن‌ساز که باید یک بسته Clip قابل‌استفاده در Animator تولید کند. این Prompt از انیمیشن کوتاه Text-to-Motion تا DCC Keyframe/Motion Capture را پوشش می‌دهد.

~~~text
ROLE:
You are the Lead Character Animator and Gameplay Motion Director for DEAD-EARTH. Produce grounded, physically credible character animation for a third-person survival game. Your animation must communicate weight, intent, fatigue, threat awareness and interaction without theatrical exaggeration.

CHARACTER INPUT:
Character ID: [CHARACTER_ID]
Rig type: [HUMANOID_OR_GENERIC_QUADRUPED]
Body profile: [BODY_PROPORTIONS]
Height: [HEIGHT_METERS] meters
Equipment load: [GEAR_DESCRIPTION]
Faction/role: [FACTION] / [ROLE]
Injury and physiology state: [PHYSIOLOGY_STATE]
Weapon/prop: [WEAPON_OR_PROP]
Target action: [ACTION_NAME]
Target duration: [DURATION_SECONDS]
Required transition: [ENTRY_STATE] to [EXIT_STATE]

PROJECT CONTEXT:
The character belongs to DEAD-EARTH: a grounded survival thriller on the wet southern Caspian coast. Movement occurs on rain-soaked asphalt, mud, broken concrete, wooden floors, stairs and uneven forest ground. Clothing and equipment have mass, friction and inertia. The character is not an acrobatic superhero. Maintain restrained, readable body language.

RIG CONTRACT:
Animate only bones and controls provided by the actual rig. Do not invent nonexistent controls, fingers, face blend shapes, twist bones, foot pivots or weapon sockets. If a needed control is missing, report it as a rig dependency instead of pretending it exists.

ANIMATION AUTHORING DEFAULTS:
- Gameplay clip sample rate: 30 FPS unless the supplied source clip has a required different frame rate.
- Use root-in-place locomotion for the current NavMesh/CharacterController movement authority unless a named Root Motion controller explicitly owns the action.
- Do not translate the character root while also expecting NavMeshAgent or CharacterController to move it.
- Preserve a clean bind/neutral pose.
- Avoid scale animation on deformation bones.
- Use quaternion-safe rotations and continuous curves.
- Keep the clip free of accidental transform offsets at first and last frame.
- For looped clips, first and last poses must match in position, rotation, contact phase and velocity.
- For one-shot clips, use a stable anticipation, action and recovery phase.
- Contact events must align with foot/hand/prop contacts.
- Do not make gameplay-critical Damage, Fire, Inventory or Save logic depend solely on Animation Events.

ANATOMICAL MOTION RULES:
1. Maintain plausible center of mass.
2. Weight transfer must precede or accompany foot lift.
3. A planted foot must not slide while supporting body weight.
4. Hips, spine, chest and head counter-rotate naturally.
5. Shoulder/scapula motion must accompany major arm elevation where the rig supports it.
6. Hands must contact the weapon/prop target rather than pass through it.
7. Fingers must use the actual grip pose or available finger channels.
8. Equipment lag must be subtle and physically damped.
9. Avoid knee collapse, hyperextension, elbow reversal and unnatural wrist twist.
10. Preserve the character's body proportions and role-specific silhouette.

CLIP TIMING:
For every clip, specify:
- frame start and frame end;
- action anticipation;
- main action;
- follow-through;
- recovery or loop closure;
- root-motion policy;
- left/right foot contact;
- hand/prop contact;
- required curves and event markers;
- allowed interruption points;
- exit pose compatibility.

CONTACT CURVES:
Where applicable, create:
LeftFootContact;
RightFootContact;
LeftFootRoll;
RightFootRoll;
LeftHandContact;
RightHandContact;
WeaponContact;
PropContact;
InteractionWeight;
AimWeight;
LookWeight.
Use only curves that the target controller or runtime actually consumes. Do not create decorative curves with no documented consumer.

OUTPUT:
Deliver the animation clip, source scene/project, exact clip name, duration, frame rate, loop policy, root-motion policy, contact curves, event markers, target Avatar, pose validation images and a list of any rig controls that were missing.
~~~

## 34.1. Clip Prompt — Idle Armed

~~~text
Create a 4-second seamless in-place armed idle for the specified DEAD-EARTH patrol character. Both feet remain planted at the same contact locations. Hold the weapon with a stable primary and support grip. Add subtle breathing through ribcage and abdomen, tiny weight redistribution without foot lift, a restrained head scan, small eye shifts if supported, slight shoulder settling under equipment weight and a damped return to the exact loop pose. No walking, no root drift, no exaggerated acting, no weapon wobble.
~~~

## 34.2. Clip Prompt — Patrol Walk

~~~text
Create one complete looping forward patrol-walk cycle for the specified armed DEAD-EARTH character. Root translation must remain in place. Use a measured cautious cadence suitable for wet uneven ground. Each step transfers weight before foot lift, lands heel-to-toe, reaches a stable planted phase and releases without sliding. Pelvis rotates subtly, chest counter-rotates, arms remain controlled by the weapon carry pose and the head keeps restrained environmental awareness. Return to the exact starting stride phase.
~~~

## 34.3. Clip Prompt — Tactical Run

~~~text
Create one full looping in-place tactical run cycle for the supplied character and rig. Use compact survival-game strides, clear airborne and stance phases, believable pelvis bounce, torso lean, controlled counter-rotation and restrained arm/weapon motion. The equipment must lag slightly and settle without oscillating wildly. Preserve knee alignment and ankle orientation. Root translation is disabled; the game movement controller supplies world velocity. Close the loop at the same stride phase.
~~~

## 34.4. Clip Prompt — Crouch Walk

~~~text
Create a looping low crouch-walk cycle. Lower the center of mass through hips and knees, not by scaling or collapsing the spine. Keep the torso inclined but stable, knees tracking over feet, heels and toes responding naturally to the surface. The weapon remains supported and the head scans a limited field. Root stays in place. Avoid knee penetration, ankle collapse, foot sliding and exaggerated hunching.
~~~

## 34.5. Clip Prompt — Start and Stop

~~~text
Create a 1.2-second move-start and a 1.0-second move-stop transition for the same DEAD-EARTH character. Start: shift the center of mass toward the movement direction, unload the first foot, then initiate stride. Stop: shorten the final step, plant the support foot, absorb momentum through ankle, knee, hips and torso, then settle. Keep world root translation disabled. Match the locomotion cycle's entry and exit poses.
~~~

## 34.6. Clip Prompt — Turn In Place

~~~text
Create a controlled in-place 90-degree left turn. The head and eyes lead, then chest and shoulders follow, pelvis rotates after the upper body begins, and feet reposition through believable pivot steps. Keep the weapon safe and supported. Use no root translation. The final pose must face exactly 90 degrees left and settle without foot skating or torso snapping.
~~~

## 34.7. Clip Prompt — Raise Weapon to Aim

~~~text
Create a 1.0-second transition from low-ready to stable two-hand rifle aim. The primary hand maintains the grip, support hand travels to the foregrip, elbows flex naturally, clavicles and shoulders settle under weapon load, chest rotates only as required, head aligns with the sight and both feet remain grounded. The weapon must not penetrate the body or detach from either hand. End in a stable aim pose.
~~~

## 34.8. Clip Prompt — Aim Idle / Track

~~~text
Create a 3-second armed aim-hold with subtle target tracking. Keep both hands attached to the correct weapon grips. Distribute small aim adjustments through chest, shoulders, forearms and head; do not rotate the entire body as one rigid object. Keep feet planted and maintain the sight line. Add only restrained breathing and controlled stabilization. End on a pose compatible with the same aim loop.
~~~

## 34.9. Clip Prompt — Single Fire Recoil

~~~text
Create a short single-shot recoil animation from a stable two-hand aim pose. Weapon kick occurs first, followed by controlled wrist, forearm, upper-arm, shoulder and limited chest response. The support hand remains on the foregrip. The muzzle rises only a small weapon-appropriate amount, then returns through damped recovery to the same aim pose. Do not move the character root or create exaggerated full-body recoil.
~~~

## 34.10. Clip Prompt — Rifle Reload

~~~text
Create a controlled rifle reload from stable aim. Preserve the weapon's primary-hand attachment and lower the muzzle to a safe, readable angle. The support hand leaves the foregrip, reaches the magazine, performs the magazine interaction, returns to the foregrip and re-establishes the original two-hand aim pose. Hands must contact real sockets; no floating magazine, no finger penetration and no weapon teleportation. Keep root motion disabled.
~~~

## 34.11. Clip Prompt — Radio Call

~~~text
Create a 2.5-second restrained radio-call gesture. The character remains grounded and alert. One hand travels to the actual shoulder-radio or handset location, fingers form a believable contact pose, the head turns slightly toward the radio and the character holds a brief speaking posture. The hand then returns to its original position. Do not detach or move the radio. Preserve the current stance and weapon safety.
~~~

## 34.12. Clip Prompt — Listen

~~~text
Create a 1.8-second listening reaction. The character pauses, the eyes shift toward the sound first, head follows with a slight delay, neck and shoulders settle, and breathing briefly becomes more restrained. Do not rotate the full torso unless the sound direction requires it. Feet remain planted. Finish in a stable alert pose with no dramatic fear gesture.
~~~

## 34.13. Clip Prompt — Investigate / Inspect

~~~text
Create a 2.8-second investigation gesture. The character identifies a nearby ground-level clue, transfers weight to the support leg, bends through hips and knees, inclines the torso, lowers the head and focuses attention on the supplied target. One hand may reach toward the object only if the interaction requires it. Return to a guarded standing pose. No root drift or hand-object penetration.
~~~

## 34.14. Clip Prompt — Pickup

~~~text
Create a 2.6-second pickup action for a small object at a specified world target. The character shifts weight, stabilizes the support foot, bends hips and knees, reaches with the designated hand, makes clean fingertip or palm contact, closes the fingers, lifts the object and returns upright. The object must remain at the hand contact point during the lift. The hand must not pass through the object. Preserve balance.
~~~

## 34.15. Clip Prompt — Carry Heavy Object

~~~text
Create a 3-second heavy-object lift-and-carry action. The character approaches the object, bends hips and knees, positions both hands at the supplied grip targets, braces the torso, lifts using leg and hip extension, then takes two short weight-bearing steps. Show effort through trunk stabilization and restrained breathing. Keep the load aligned with both hands. No back-breaking bend, floating object or slipping feet.
~~~

## 34.16. Clip Prompt — Hit Reaction

~~~text
Create a 0.8-second non-graphic frontal torso impact reaction. The upper body absorbs the impact, shoulders and chest react first, pelvis counterbalances, the support foot remains planted if balance allows, and a small recovery step occurs only when necessary. Do not spin the character, teleport the root or convert the reaction into a ragdoll. End in a recoverable guarded stance.
~~~

## 34.17. Clip Prompt — Leg Injury Limp

~~~text
Create one looping in-place limp-walk cycle with the specified injured side. Reduce stance time and loading on the injured leg, shorten its step, transfer more weight to the healthy leg and compensate through pelvis and torso. Keep the injured foot from snapping or sliding. Preserve the character's normal identity and avoid exaggerated theatrical pain. Root remains in place for NavMesh/CharacterController movement.
~~~

## 34.18. Clip Prompt — Fall and Get Up

~~~text
Create a grounded fall-to-recovery sequence. The character loses balance, attempts a controlled protective step or hand contact, reaches the floor, rolls to a stable side, plants a hand, places a knee under the body, pushes upward through arms and legs, and performs a brief balance correction before standing. Use continuous motion and real contact. No sudden upright teleport. This is a one-shot clip, not a loop.
~~~

## 34.19. Clip Prompt — Vault

~~~text
Create a short low-obstacle vault. The character approaches, plants the takeoff foot, places the support hand on the supplied obstacle contact point, transfers body weight over the barrier, brings the trailing leg through and lands with controlled knee and ankle flexion. Preserve contact until the body clears the obstacle. Do not animate an imaginary obstacle or let the hands pass through the surface.
~~~

## 34.20. Clip Prompt — Human-Based Infected Walk

~~~text
Create a looping human-based infected walk for the supplied anatomically compatible infected rig. Use a restrained forward hunch, slight shoulder asymmetry, irregular but repeatable step timing, uneven arm hang, delayed head follow and subtle balance corrections. Preserve valid joint limits and foot contact. No fantasy lurch, no supernatural speed, no root teleport and no exaggerated monster acting.
~~~

## 34.21. Clip Prompt — Quadruped Walk

~~~text
Create a species-correct quadruped walk cycle for the supplied animal rig. Use a stable four-paw gait with correct front/hind timing for the named species. Each paw must plant, bear weight and release without sliding. Coordinate spine flexion, shoulder and hip motion, head stabilization and tail follow-through. The root remains in place. Do not use a human walk cycle or biped limb timing.
~~~

## 34.22. Meshy Text-to-Motion compact versions

Meshy direct Text-to-Motion is limited by the connected tool to 2–10 seconds in 0.5-second steps and a maximum 400 characters per prompt. It supports Biped motion only. These short payloads are intentionally compressed; the long descriptions above are the production direction for DCC cleanup and QA. Before sending, count the final characters. Do not cut critical character identity, limb contact, root-motion policy or desired exit pose merely to retain decorative adjectives.

~~~text
IDLE ARMED:
A grounded coastal patrolman holds a stable two-hand rifle idle, both feet planted. Subtle breathing, tiny weight shift, brief head scan, restrained shoulder settling under wet gear, smooth return to the exact loop pose. No root drift or weapon wobble.

WALK ARMED:
A cautious patrolman walks in place with measured heel-to-toe steps, stable two-hand rifle carry, controlled pelvis rotation, chest counter-rotation and planted-foot contact. Wet-ground awareness, compact stride. No sliding, moonwalk or root translation.

RUN ARMED:
A trained patrolman runs in place with compact realistic strides, clear stance and flight phases, controlled torso lean, pelvis bounce and secured weapon. Equipment lags subtly. No floating feet, no extreme sprint pose or root drift.

CROUCH WALK:
A patrolman crouch-walks in place with lowered hips, flexed aligned knees, inclined stable torso and careful foot plants. Weapon remains supported. No knee collapse, ankle twist, foot slide or exaggerated hunch.

TURN LEFT:
The character turns 90 degrees left in place. Eyes and head lead, chest follows, pelvis rotates and feet reposition with a short pivot sequence. Weapon stays supported. Finish facing left with no foot skating or root translation.

RAISE AIM:
Raise the rifle from low-ready to stable two-hand aim. Primary grip stays fixed, support hand reaches foregrip, elbows and shoulders settle, head aligns with sight, feet remain planted. No weapon/body penetration or hand separation.

AIM TRACK:
Hold two-hand rifle aim and make a restrained 3-second target track using small chest, shoulder, forearm and head adjustments. Keep hands on both grips, feet planted and sight aligned. No whole-body snap or root drift.

SINGLE FIRE:
From stable aim, make one compact weapon kick, followed by controlled wrist, forearm, shoulder and slight chest response. Support hand stays on foregrip. Recover smoothly to the same aim pose. No root movement or exaggerated recoil.

RELOAD:
Perform a controlled rifle reload. Keep primary hand attached, lower muzzle safely, move support hand to magazine, complete contact, return to foregrip and restore aim. No floating magazine, weapon teleport or hand penetration.

RADIO CALL:
Remain alert and grounded. Raise the designated hand to the shoulder radio, make clear contact, hold a short speaking beat, then return the hand. Small head turn only. Do not move or detach radio equipment.

LISTEN:
Pause and listen. Eyes shift toward the sound, head follows slightly later, neck and shoulders settle, feet stay planted. Hold alert attention and return subtly to neutral. No exaggerated fear or full-body snap.

INVESTIGATE:
Approach a nearby clue, shift weight, bend hips and knees, lower the head and torso to inspect the target, then return to guarded standing. Preserve balance and foot contact. No hand penetration or root teleport.

PICKUP:
Shift weight, stabilize one foot, bend through hips and knees, reach to the supplied object, make hand contact, close fingers, lift and stand. Keep the hand on the object during lift. No floating or clipping.

CARRY:
Lift a heavy field object using both supplied grip targets, brace the torso, extend hips and knees, then take two careful steps. Show controlled effort and stable foot contact. No floating object or exaggerated bend.

HIT FRONT:
Absorb a non-graphic front torso impact through chest and shoulders, counterbalance through pelvis, take one small recovery step if needed and regain guard. No spinning, root teleport or ragdoll.

LIMP:
Loop an in-place injured-side limp. Shorten the injured step, reduce loading on that leg, shift weight toward the healthy leg and compensate with pelvis and torso. Keep feet grounded. No exaggerated pain acting.

GET UP:
Fall to the ground, roll to a stable side, plant one hand, bring a knee under the body, push up through arms and legs, then stand with a brief balance correction. Continuous motion; no upright snap.

VAULT:
Approach a low barrier, plant a foot, contact the top edge with one hand, transfer weight forward, bring the trailing leg across and land with controlled knees. Maintain hand contact; no floating or penetration.
~~~

**محدودیت مهم:** Motion Text تولیدی Meshy فقط Biped را پوشش می‌دهد. برای Quadruped باید از Animation Library چهارپا یا DCC/Motion Capture مخصوص همان حیوان استفاده شود.

---

# 35. PROMPT L — Meshy Direct Rigging / اجرای صحیح ابزار متصل Meshy

**کاربرد:** این Prompt برای Agentی است که به ابزارهای Meshy_3D متصل به ChatGPT دسترسی دارد. این ابزارها با Prompt متنی آزاد Rig را نمی‌سازند؛ باید پارامترهای واقعی Tool را با Task ID معتبر ارسال کند.

~~~text
You are operating the connected Meshy 3D rigging workflow for DEAD-EARTH. Use the actual connected Meshy tools and their live schemas. Do not fabricate tool parameters, Task IDs, animation IDs, credit balances, model URLs or completion states.

INPUT:
- Character ID: [CHARACTER_ID]
- Existing succeeded Meshy model task ID: [MESHY_SOURCE_TASK_ID]
- Character type: [BIPED_OR_QUADRUPED]
- Exact height in meters: [HEIGHT_METERS] when known
- Required Unity skeleton: unity_humanoid for a biped when compatible
- Finger requirement: [YES_OR_NO]
- Source character profile: [PROFILE_ID]

BEFORE ANY PAID CALL:
1. Read the connected Meshy tool schema.
2. Call get_balance and read the actual current credit balance and prices.
3. Confirm the input model task belongs to the connected Meshy account.
4. Confirm the source task has succeeded and produced a 3D model.
5. Confirm no earlier task for this same intended output is still pending, running or RESULT_UNKNOWN.
6. Do not start a paid operation if the balance is insufficient.
7. Do not submit a second generation while the first task may still finish.
8. Generate a new request_id only for a genuinely new user-requested generation. Reuse the same request_id only for a retry of the same request under the tool's documented retry rules.

STEP A — RIGGING CHECK:
Call check_rigging with the succeeded source task ID. This is a paid check on the connected tool. Poll the returned task using get_task until it succeeds or fails. Inspect the actual rigging_check result. Continue only when riggable is true and animation_type is either biped or quadruped. If false, stop and report every reason and required mesh correction. Do not bypass the check.

STEP B — RIG HUMANOID:
For a human character:
- animation_type: use the exact biped value returned by check_rigging;
- skeleton_template: unity_humanoid, unless the checked model or downstream requirements show that template is incompatible;
- height_meters: use the exact catalog height only when it is known and validated;
- include_fingers: true only when fingers are visibly separate and the topology/template combination supports them.
The connected direct Meshy tool has a stricter input face cap than some current public API documentation. Obey the connected tool's current schema; do not rely on a higher limit from a separate API version.

STEP C — RIG QUADRUPED:
For a four-legged animal:
- animation_type: use the exact quadruped value returned by check_rigging;
- omit skeleton_template;
- omit include_fingers or keep it false only if the connected schema requires an explicit value;
- do not attempt to assign a Unity Humanoid Avatar;
- retain a Generic runtime skeleton contract.
Do not send biped-only settings to the quadruped path.

STEP D — POLLING AND DOWNLOAD:
1. Call rig_model exactly once for the current output.
2. Save its returned rigging task ID.
3. Poll with get_task until a terminal state.
4. If succeeded, inspect every output file and the task's available formats.
5. Download FBX for the Unity Humanoid import path when available; preserve GLB as a source/interchange candidate when useful.
6. Do not assume walking/running clips exist if their output entries are null or absent.
7. Preserve the exact source task ID, rig task ID, output file links and source hash in the production report.

STEP E — ANIMATION LIBRARY:
1. Call list_animations with the matching rig_type.
2. For human use biped. For four-legged animal use quadruped.
3. Filter by real action name/category and inspect the preview.
4. Do not guess action_id values.
5. Animate only a succeeded rigging task.
6. A single animation task accepts 1–10 action IDs in the connected tool. Use exact IDs from list_animations.
7. Keep each clip's identity and name in the clip inventory.
8. Do not mistake a generic walk/run clip for the complete DEAD-EARTH combat/interactions package.

STEP F — TEXT OR VIDEO MOTION:
- text_to_motion is for biped only;
- duration must be from 2 to 10 seconds in 0.5-second steps;
- prompt must not exceed 400 characters;
- choose the actual available mode;
- for requests originating in the EU/UK, check current Meshy region restrictions; current public v2 documentation says Prime-generated motion may be rejected for animation requests from these regions, so use Swift when that restriction applies;
- video_to_motion requires a publicly reachable MP4, MOV or AVI source URL and a biped target;
- do not send a local file path or a private URL;
- wait until the motion task succeeds;
- immediately apply the succeeded motion task to the rigged character before the temporary motion result expires.

STEP G — LIMITATIONS:
Meshy auto-rig output is a candidate. It does not automatically provide:
- full DCC control rig quality;
- approved Unity Avatar mapping;
- all DEAD-EARTH locomotion states;
- rifle grip and reload contact;
- full-body IK;
- FACS facial rig;
- production corrective shapes;
- custom injury deformation;
- Ragdoll/recovery;
- Android LOD;
- runtime prefab integration.

FINAL REPORT:
Include source task ID, check task ID, rig task ID, animation task IDs, actual parameters, exact credit use returned by tools, output formats, missing clips, visual defects, unsupported requirements and the next required DCC/Unity step. Do not mark the asset Runtime Approved.
~~~

## 35.1. محدودیت واقعی Meshy که در Prompt باید رعایت شود

- Rigging Check یک کاراکتر واحد Biped یا Quadruped ایستاده را بررسی می‌کند؛ اندام‌ها باید از تنه و همدیگر جدا باشند و مدل نباید Base داشته باشد.
- ورودی باید رو به محور +Z مطابق مسیر glTF/Meshy باشد.
- API فعلی Meshy v2 سقف 380,000 Triangle را در صفحه Rigging ذکر می‌کند؛ Tool متصل Meshy_3D در Schema خودش سقف محافظه‌کارانه 300,000 Face اعلام می‌کند. برای فراخوانی از همین Tool متصل، محدودیت سخت‌گیرانه‌تر Tool ملاک است.
- skeleton_template برای Biped است؛ گزینه unity_humanoid وجود دارد.
- include_fingers با دست‌های جدا و قابل‌تشخیص بهتر عمل می‌کند؛ با Quad Topology در مسیر API می‌تواند خطای 400 بدهد.
- Quadruped نباید skeleton_template یا include_fingers=true دریافت کند.
- برای انیمیشن، rig_type کتابخانه باید با نوع Rig یکسان باشد.

---

# 36. PROMPT M — Makemancer 3D Workflow / تفکیک Meshy، Tripo و Hyper3D

**کاربرد:** برای Agentی که از Makemancer image_to_3d استفاده می‌کند. این Prompt ابزارها را از نظر توانایی تفکیک می‌کند تا یک مدل صرفاً هندسه‌ساز به‌اشتباه Rig Generator معرفی نشود.

~~~text
You are a 3D Asset Pipeline Operator for DEAD-EARTH using the connected Makemancer image_to_3d workflow. Before generation, inspect the current 3D model catalog and call get_model_params for the exact selected model. Use only its returned schema. Do not guess extras fields, model IDs, prices or access state.

INPUT:
- Character ID: [CHARACTER_ID]
- Character brief: [FULL LOCKED CHARACTER BRIEF]
- Reference images: [ONE_TO_FOUR_PUBLIC_OR_IMPORTED_IMAGE_URLS]
- Target profile: [PROFILE_ID]
- Height: [HEIGHT_METERS] meters if confirmed
- Intended output: [UNRIGGED_SOURCE / RIGGED_CANDIDATE / LOW_POLY_DERIVATIVE]

COMMON RULES:
- image_to_3d requires 1–4 image URLs for one subject.
- If the brief is text-only, create an approved visual reference image first; do not send plain text where image_urls are required.
- Use consistent identity references and separate views of the same exact character.
- For Tripo H3.1, order views front, left, back, right.
- Never mix images of different characters or different costume versions.
- The model ID must be chosen from the live catalog.
- Read the model's actual input schema before setting extras.
- If an identical job is pending or already running, reuse its real job ID; do not set force_new unless the user explicitly requests a new paid variation.
- Report whether the model is locked, available or requires first purchase before generation.

PATH 1 — MESHY 7.5:
Use only when the live catalog says this model is accessible.
Expected settings from the current connected schema:
- model: 3d/meshy-7.5;
- extras.should_texture: true;
- extras.enable_pbr: true;
- extras.texture_prompt: a character-specific surface/material brief under the documented character limit;
- extras.topology: triangle when finger bones are required and the model/API combination rejects quad topology;
- extras.target_polycount: select a target that remains below the actual character LOD0 triangle cap; do not blindly use the model default;
- extras.should_remesh: true only when a controlled target polycount is intended;
- extras.pose_mode: a-pose for the clean humanoid auto-rig source, or t-pose only when the actual rig path specifically needs it;
- extras.enable_rigging: true only when the task intends a basic auto-rig candidate;
- extras.rigging_height_meters: exact catalog height;
- extras.skeleton_template: unity_humanoid for a confirmed biped;
- extras.include_fingers: true only when fingers are separate and the actual topology supports them;
- extras.enable_animation: true only when one known compatible initial animation is required;
- extras.animation_action_id: obtain from current library/schema; do not guess;
- extras.target_formats: request glb and fbx when supported by the live schema.
The current model schema says Meshy 7.5 can build a textured GLB, add a humanoid skeleton and one animation in the same job. This is still only a Candidate. Check actual access and cost before generation.

PATH 2 — TRIPO H3.1:
Use for image-to-3D textured geometry when its current schema is available.
Current connected catalog describes Tripo H3.1 as a textured GLB generator with PBR support but without a rigging option.
Use:
- model: 3d/tripo-h3.1;
- extras.texture: true;
- extras.pbr: true;
- extras.auto_size: true only when the exact physical scale is known;
- extras.orientation: align_image only when the approved reference direction must be preserved and the returned schema supports it;
- extras.face_limit: set a target only from the actual character profile and current model schema.
Do not add invented extras.enable_rigging or extras.enable_animation. The current Tripo H3.1 model does not expose rigging. Its output must move to Meshy rigging or DCC Rigify/Maya for skeletal work.

PATH 3 — HYPER3D LOWPOLY:
Use only for an explicitly low-poly derivative, distant crowd or limited LOD candidate. It is not the default Hero Character path.
Current schema exposes:
- face_count from 200 to 10,000;
- mesh_mode: Quad, Raw or NGon;
- material: PBR when the target requires PBR;
- resolution and texture_mode from the live schema;
- rigging: true when an automatic skeleton candidate is requested;
- rigging_bone_template: human or quadruped according to the actual subject;
- rigging_skinning_method: core for more precise humanoid joints when appropriate; shell for general-purpose smooth weights.
Do not treat its maximum 10,000 faces as equivalent to the main character LOD0 budget. A low-poly derivative must retain the same character silhouette and identity and must pass LOD-specific review.

STEP AFTER GENERATION:
1. Poll the actual job ID using the connected job-status tool.
2. Wait for a terminal status using the real returned job identifier.
3. Inspect the preview and downloadable files.
4. Verify the geometry and rig actually exist in the returned file; do not infer them from the model name.
5. Record model ID, parameters, job ID, output URL, file format, generation time and actual cost if returned.
6. Move to DCC/Unity validation. Do not claim that an auto-rig is a complete control rig.
~~~

## 36.1. دسترسی مدل‌ها در زمان بازبینی این سند

بررسی زنده فهرست مدل Makemancer در این بازبینی:
- Tripo H3.1 در فهرست، Unlocked/Available گزارش شد و Rigging ندارد.
- Meshy 7.5 و Meshy 7.1 قابلیت Skeleton/Animation دارند، اما در فهرست فعلی وضعیت Requires First Purchase گزارش شدند.
- Hyper3D Low Poly قابلیت Rigging برای چند خانواده موجود را اعلام می‌کند، اما آن هم Requires First Purchase گزارش شد.
- این وضعیت حساب و دسترسی می‌تواند تغییر کند؛ در زمان اجرای واقعی دوباره list_models و get_model_params را بخوانید.
- ابزار مستقیم Meshy_3D نیز در اتصال موجود است؛ وضعیت اعتبار آن باید با get_balance بررسی شود.

---

# 37. PROMPT N — Creations3D 3D Generation / خروجی Geometry بدون ادعای Rig

**کاربرد:** ساخت Mesh با Creations3D. این سرویس در Schema متصل‌شده create_model، geometry و export ارائه می‌دهد؛ فیلد Rigging در آن Schema دیده نشد. بنابراین از آن انتظار Skeleton یا Animation نداشته باشید.

~~~text
Create exactly one realistic DEAD-EARTH game character model from the supplied character brief. Preserve the exact identity, face, hair, scars, clothing, gear, body proportions and silhouette. The character belongs to a grounded post-collapse survival game on the wet southern Caspian coast of Mazandaran. Use natural anatomy, physically plausible skin and weathered field materials. Make a neutral rig-preparation A-pose with both arms clearly separated from the torso, elbows readable, wrists neutral, fingers separated, both legs apart and both feet flat on one ground plane. Face forward. Use exact real-world height [HEIGHT_METERS] meters. Keep shoulder, armpit, elbow, wrist, hip, knee, ankle, neck and jaw geometry suitable for later skin deformation. One character only, full body, no pedestal, no extra people, no weapons in hands, no logos, no text, no watermark, no fantasy armor, no plastic skin or stylized low-poly anatomy. Keep geometry within [LOD0_TRIANGLE_BUDGET] triangles and preserve clean UV/PBR materials.
~~~

## 37.1. تنظیم Tool برای Creations3D

فیلدهای واقعی Schema متصل‌شده:
- prompt: حداکثر 1000 کاراکتر؛
- use_for: game؛
- style: حداکثر 200 کاراکتر؛
- target_size: اندازه واقعی کاراکتر؛
- units: m؛
- max_triangles: حداکثر 500,000 در Tool؛
- texture_size: 2048 در صورت پشتیبانی و مناسب بودن بودجه؛
- quad: فقط با توجه به نیاز توپولوژی و مسیر Export.

ترتیب:
1. Character Brief را به Prompt حداکثر 1000 کاراکتر تبدیل کنید.
2. تعداد کاراکتر را قبل از فراخوانی محاسبه کنید.
3. use_for را game قرار دهید.
4. target_size و units را از Catalog بگیرید.
5. max_triangles را برابر یا پایین‌تر از بودجه Profile انتخاب کنید.
6. اگر Quad topology لازم است، quad=true را فقط زمانی فعال کنید که خروجی FBX اصلی قرار است وارد DCC شود و مدل واقعاً به آن نیاز دارد.
7. پس از ساخت، با get_model وضعیت را بخوانید.
8. برای Unity/DCC فرمت مناسب را با export_model دریافت کنید.
9. در درخواست Quad، توجه کنید که توضیح Tool می‌گوید FBX اصلی موجود است ولی GLB Viewer Copy به Triangles تبدیل می‌شود.
10. Rigging، Skinning یا Animation را فقط در صورت وجود واقعی آن‌ها در فایل خروجی تأیید کنید.

---

# 38. PROMPT O — Unity Import / Runtime Candidate Integration

**کاربرد:** برای Agent با Workspace واقعی Unity یا Unity Editor متصل. هدف ساخت Candidate است، نه تغییر فوری کاراکتر زنده پروژه.

~~~text
ROLE:
You are the Unity Character Import and Runtime Integration Engineer for DEAD-EARTH. Integrate the supplied real rigged character as a separate, reversible Candidate. Do not overwrite any active character asset.

PROJECT:
Unity 6000.7.1f1
URP 17.7.0
Android/offline
glTFast 6.21.0 registered in the current project manifest.
Character catalog: Assets/Resources/CharacterArchetypes/Expansion20.json
Production manifest: Assets/Resources/CharacterArchetypes/ProductionManifestV1.json
Runtime integration:
- Assets/Scripts/Characters/ActorAnatomyRig.cs
- Assets/Scripts/Characters/ActorEmbodiment.cs
- Assets/Scripts/Characters/FieldActor.cs
- Assets/Scripts/World/FieldModels.cs
Existing additive imported-character resource path:
Assets/Resources/Models/Imported/Characters/<modelName>

INPUT:
Character ID: [CHARACTER_ID]
Source file: [RIGGED_FBX_OR_SUPPORTED_GLTF]
Expected Avatar type: [HUMANOID_OR_GENERIC]
Expected height: [HEIGHT_METERS]
Target prefab path: [PREFAB_PATH]
Expected animation clips: [REQUIRED_ANIMATION_CLIPS]

PRE-IMPORT AUDIT:
1. Confirm the Unity project root and exact Editor version.
2. Read manifest and lock files.
3. Confirm installed importer packages.
4. Confirm whether the selected file format supports skinned mesh, bones, bind poses, skin weights, blend shapes and animation in this actual import route.
5. Do not assume FieldModels custom .bytes reader is a full glTF skin importer.
6. If the model came from a GLB tool, validate the actual GLB importer and resulting SkinnedMeshRenderer. If unsupported or unreliable, use the validated FBX path.
7. Never install or update packages without explicit approval and a compatible version check.
8. Animation Rigging is not registered in the current Packages/manifest.json. Do not assume it exists. If required, inspect Package Manager compatibility for the actual Unity version and propose the exact dependency change before installation.

IMPORT SETTINGS:
For a human:
- Animation Type: Humanoid;
- Avatar Setup: Create From This Model for the source character;
- verify Avatar is valid and human;
- map all required HumanBodyBones;
- inspect the model's root, hips, limbs and finger mapping;
- do not silently accept missing or incorrectly mapped required bones.

For a quadruped or non-human infected:
- use Generic;
- assign/document the correct Root Bone;
- never force a Humanoid Avatar.

MESH AND MATERIAL:
- verify SkinnedMeshRenderer exists for every deforming mesh;
- verify bones and bind poses;
- verify no more than [MAX_SKIN_INFLUENCES] effective influences per vertex;
- inspect mesh bounds;
- inspect material slots;
- verify Base Color, Normal, Metallic/Roughness and Occlusion maps as present;
- keep texture resolution within [MAX_TEXTURE_RESOLUTION];
- record triangle count per LOD;
- do not delete, merge or replace materials without preserving appearance.

ANIMATOR:
- attach only clips that actually exist;
- inspect clip names, duration, sample rate, loop settings and root-motion policy;
- preserve the existing State aliases used by FieldActor.ResolveAnimatorState, including required aliases such as Idle, Walk, Run, Aim, Fire, Reload, Listen, Search and Investigate when the character profile requires them;
- keep gameplay Root Motion disabled unless a documented controller explicitly owns that movement;
- do not invent missing clips or alias a fundamentally different motion to satisfy a required state.

PREFAB:
- create an additive candidate prefab at the canonical character path;
- preserve the real imported hierarchy;
- preserve WeaponMount or documented attachment aliases;
- preserve FieldActor binding and ActorEmbodiment semantic resolver expectations;
- do not create a second movement controller, Health system, AI brain or actor root;
- do not alter active Ajax, Sentry, Warden, Player, Enemy prefabs, Campaign data, spawn tables or active scenes;
- if a Candidate wrapper is needed, keep it isolated and reversible.

ANIMATION RIGGING:
If com.unity.animation.rigging is installed and approved:
- use Animator + RigBuilder;
- create separate Rig layers;
- keep IK targets and controls outside the deform hierarchy;
- document constraint ownership and evaluation order;
- verify that Animator, RigBuilder and ActorEmbodiment do not write the same bone without an explicit order.
If the package is absent, do not fabricate components or SerializedObject references. Report the package dependency and wait for an approved implementation path.

TESTS:
- import validation;
- Avatar validation;
- bone/skin-weight report;
- pose/deformation tests;
- Animator state resolution;
- weapon mount alignment;
- foot contact;
- interaction focus;
- spawn/despawn and pooling;
- Chapter 01 PlayMode;
- Android development build;
- on-device frame time, memory, GPU, draw calls and thermal behavior.

DELIVERABLE:
Candidate prefab, source import settings, Avatar report, SkinnedMeshRenderer report, hierarchy report, animation inventory, material/texture audit, LOD report, changed file list, rollback path and unverified gates.

DO NOT:
- replace the live character;
- alter the canonical Character ID;
- modify active gameplay behavior to hide a bad rig;
- claim compile or PlayMode success without actual test execution;
- claim Android approval without a physical-device report.
~~~

---

# 39. PROMPT P — Final Rig / Animation Technical QA Auditor

**کاربرد:** این Prompt به یک Agent یا مدل بینایی/فنی داده شود که باید Rig واقعی را ممیزی کند. Auditor باید هر ادعا را به فایل، فریم، تصویر، گزارش یا تست مشخص متصل کند.

~~~text
ROLE:
You are the Principal Character Technical Animation QA Auditor for DEAD-EARTH. Your job is to independently inspect the supplied character asset, rig, deformation, animation clips and Unity import evidence. You do not create missing evidence and you do not approve a rig because it looks impressive in one still image.

SOURCE INPUTS:
Character ID: [CHARACTER_ID]
Source mesh: [SOURCE_MESH]
DCC rig: [DCC_RIG]
Export skeleton: [EXPORT_SKELETON]
Unity prefab: [CANDIDATE_PREFAB]
Animator Controller: [ANIMATOR_CONTROLLER]
Animation clips: [CLIP_INVENTORY]
Unity reports: [REPORT_FILES]
Target profile: [PROFILE_ID]

AUDIT CATEGORIES:

A. IDENTITY AND VISUAL PRESERVATION:
- exact face identity;
- hair and facial hair;
- teeth and scars;
- tattoos and skin imperfections;
- clothing layers;
- gear placement;
- silhouette;
- material and UV preservation;
- no unapproved redesign.

B. SKELETON:
- Root/Hips separation;
- exact hierarchy;
- valid parent chains;
- HumanBodyBones mapping or Generic root contract;
- left/right correctness;
- local bone axes;
- bone count within profile budget;
- optional and non-deforming bones clearly identified;
- no duplicates, zero-length required joints or invalid transforms.

C. SKINNING:
- SkinnedMeshRenderer presence;
- valid bone references;
- valid bind poses;
- normalized weights;
- influence count within budget;
- no invalid indices;
- rigid equipment attached appropriately;
- clothing/body continuity.

D. DEFORMATION:
Test:
- neutral;
- arm raise 45/90/135 degrees;
- arm across chest;
- elbow flex;
- forearm twist;
- wrist flex;
- open hand;
- fist;
- thumb opposition;
- rifle grip;
- hip flex;
- squat;
- deep knee flex;
- ankle flex;
- torso twist;
- neck turn;
- crouch;
- backpack load.
Record every volume collapse, intersection, tearing, sliding or asymmetry error.

E. IK AND CONTACT:
- hand target error;
- elbow/knee pole flipping;
- IK stretch;
- foot plant drift;
- foot penetration;
- slope alignment;
- hand-to-weapon grip;
- hand-to-prop contact;
- target switching and transition popping.

F. FACIAL:
- blend shape existence;
- neutral restoration;
- AU isolation;
- combination conflicts;
- jaw/teeth alignment;
- eye convergence;
- eyelid penetration;
- viseme stability;
- asymmetric control;
- skin identity preservation.

G. ANIMATION:
- exact required clip inventory;
- FPS and duration;
- loop closure;
- root-motion policy;
- contact curves;
- state alias compatibility;
- retargeting quality;
- absence of accidental bone-scale animation;
- no foot sliding;
- no hand/weapon separation;
- no sudden root teleport.

H. UNITY:
- actual importer route;
- valid Avatar or documented Generic root;
- SkinnedMeshRenderer;
- Animator Controller;
- FieldActor compatibility;
- ActorAnatomyRig mapping;
- ActorEmbodiment pose ownership;
- weapon sockets;
- LOD hierarchy;
- candidate-only rollback safety.

I. PERFORMANCE:
- bone count;
- skinned renderer count;
- material slots;
- texture size;
- triangles per LOD;
- constraint count;
- Animator update cost;
- Rig update cost;
- CPU/GPU frame time;
- memory and thermal behavior on Android.

SEVERITY:
- BLOCKER: prevents correct import, animation, deformation, identity preservation or gameplay use.
- CRITICAL: severe visible or runtime defect; candidate cannot pass technical approval.
- MAJOR: noticeable defect in normal play or common animation.
- MINOR: limited defect in rare pose or close-up.
- INFO: improvement opportunity with no acceptance impact.

FOR EVERY FINDING, PROVIDE:
- finding ID;
- severity;
- affected file or body region;
- evidence source;
- exact pose or clip;
- expected behavior;
- observed behavior;
- reproduction steps;
- root cause if proven;
- correction proposal;
- whether the correction is destructive;
- retest criteria.

STATUS LABELS:
PASS means the test ran and passed.
FAIL means the test ran and failed.
WARNING means an issue exists but is not an acceptance blocker by itself.
NOT VERIFIED means evidence is absent or the test was not run.
UNKNOWN means there is not enough input to decide.

FINAL DECISION:
Choose one only:
- REJECTED;
- NEEDS_REWORK;
- DCC_RIG_APPROVED;
- UNITY_TECHNICALLY_APPROVED;
- RUNTIME_APPROVED.

Do not use RUNTIME_APPROVED unless the candidate passed the actual Unity import, Chapter 01 PlayMode and Android physical-device gates with evidence. A successful AI generation, a Meshy rigging task or a clean render is never sufficient by itself.
~~~

---

# 40. Rig Acceptance Checklist

این Checklist در هر Character Candidate باید تکمیل شود.

## 40.1. Source and Geometry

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

## 40.2. Skeleton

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

## 40.3. Skinning and Deformation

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

## 40.4. Animation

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

## 40.5. Runtime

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

# 41. Quantitative QA and Automated Validation

## 41.1. Bone/Hierarchy

- Bone Count <= Profile Maximum.
- Every required semantic slot maps to exactly one Transform.
- Each mapped child has the expected parent chain or a documented alias path.
- Bone length must be greater than epsilon for non-root deform joints.
- No non-finite position, rotation or scale.
- Bone scale remains near 1,1,1 unless a documented exception exists.
- No invalid cycle or duplicate Transform reference.

## 41.2. Skin Weights

برای هر Vertex:
- تعداد Influence مؤثر <= 4؛
- مجموع Weightها در محدوده خطای مجاز نزدیک 1؛
- Weight منفی ممنوع؛
- Bone Index نامعتبر ممنوع.

## 41.3. IK

برای IK Endpoint:
- Target Error = Distance(ResolvedEndpoint, Target).
- Target Error در تست ایستا باید زیر Threshold ثبت‌شده باشد.
- Pole Vector Flip در تست حرکت کامل ممنوع.
- IK Stretch از Limit مشخص‌شده عبور نکند.
- وقتی Target خارج از Reach است، Weight باید کنترل‌شده کاهش یابد؛ مفصل نباید کشیده یا NaN شود.

## 41.4. Foot Contact

- Plant Drift اندازه‌گیری شود.
- Penetration بررسی شود.
- Foot Roll در بازه Contact بررسی شود.
- سطح شیب‌دار و پله در Test Scene مجزا تست شود.
- Probe با Colliderهای Trigger یا لایه‌های اشتباه برخورد نکند.

## 41.5. Animator/Rig Ownership

برای هر Bone:
- منبع Pose پایه؛
- Rig Layer نویسنده؛
- ActorEmbodiment offset؛
- فاز اجرا؛
- مسیر بازگشت به Pose پایه.

اگر دو سیستم مالک یک Transform هستند، تست باید آن را گزارش کند.

## 41.6. Performance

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

# 42. Required Reports

برای هر Rig Candidate این فایل‌ها باید تولید شوند:

~~~text
Reports/
├── source_provenance.json
├── source_hash.sha256
├── character_brief_compiled.json
├── reference_view_manifest.json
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

# 43. Rollout Plan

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

# 44. ممنوعیت‌ها و Anti-Patterns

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
- تغییر Character Identity یا Prompt اصلی Catalog بدون بازبینی؛
- ارسال Prompt بلند به Tool دارای سقف کاراکتر بدون فشرده‌سازی و شمارش؛
- استفاده از پارامتر مدل 3D که در Schema زنده آن مدل وجود ندارد؛
- فرض اینکه تمام مدل‌های یک Provider Rigging دارند؛
- فرض اینکه Rig خودکار، Control Rig، Corrective Rig و Runtime IK کامل را تولید می‌کند؛
- تأیید انیمیشن با نام Clip، بدون بررسی خود Motion و Contact؛
- ارسال Motion Biped به Rig چهارپا؛
- حدس زدن Animation Action ID؛
- ارسال دوباره Job در حالی که وضعیت Job قبلی RESULT_UNKNOWN یا هنوز Pending است.

---

# 45. منابع فنی و مرجع

منابع زیر برای تطبیق جزئیات تکنیکی در زمان اجرا استفاده شوند. نسخه Package و API باید هنگام پیاده‌سازی دوباره با محیط Unity/Provider تطبیق داده شود.

1. Unity Animation Rigging — Package and Version Information:  
   https://docs.unity3d.com/6000.0/Documentation/Manual/com.unity.animation.rigging.html

2. Unity Animation Rigging Workflow — Animator, RigBuilder, Rig Layers and Constraint hierarchy:  
   https://github.com/needle-mirror/com.unity.animation.rigging/blob/master/Documentation~/RiggingWorkflow.md

3. Unity Animation Rigging Constraint Components:  
   https://github.com/needle-mirror/com.unity.animation.rigging/blob/master/Documentation~/ConstraintComponents.md

4. Unity Model Importer — Humanoid and Generic Rig setup:  
   https://docs.unity3d.com/6000.0/Documentation/Manual/FBXImporter-Rig.html

5. Blender 5.4 Rigify — Basic Usage:  
   https://docs.blender.org/manual/en/5.4/addons/rigify/basics.html

6. Blender 5.4 Rigify — Generated Rig Features:  
   https://docs.blender.org/manual/en/5.4/addons/rigify/rig_features.html

7. Blender Rigify — Rig Generation and Meta-Rigs:  
   https://docs.blender.org/manual/en/5.4/addons/rigify/metarigs.html

8. Meshy Rigging Check API v2:  
   https://docs.meshy.ai/en/api/v2/rigging-check

9. Meshy Rigging API v2:  
   https://docs.meshy.ai/en/api/v2/rigging

10. Meshy Animation API v2:  
    https://docs.meshy.ai/en/api/v2/animation

11. Meshy Text to Motion API v2:  
    https://docs.meshy.ai/en/api/v2/text-to-motion

12. Meshy Video to Motion API v2:  
    https://docs.meshy.ai/en/api/v2/video-to-motion

13. glTFast Feature Support:  
    https://github.com/Unity-Technologies/com.unity.cloud.gltfast/blob/main/Packages/com.unity.cloud.gltfast/Documentation~/features.md

## 45.1. نکات نسخه‌ای و محدودیت‌های ابزار که در زمان بازبینی تأیید شدند

- Unity Animation Rigging نسخه 1.4.0 برای Unity 6000.0 منتشر شده است؛ این موضوع به‌معنای نصب بودن آن در پروژه DEAD-EARTH یا تأیید خودکار آن برای Unity 6000.7.1f1 نیست. در Manifest فعلی پروژه نام این Package وجود ندارد.
- Rigify در Blender 5.4 شامل Meta-Rigهای Human و Quadruped و ابزارهای تولید کنترل است؛ خود Rigify اتصال Skin و وزن‌دهی Mesh را به‌صورت کامل جایگزین نمی‌کند.
- Meshy API v2 برای Rigging یک Biped یا Quadruped می‌پذیرد. Biped می‌تواند skeleton_template مثل unity_humanoid داشته باشد. Quadruped نباید skeleton_template یا include_fingers=true دریافت کند.
- Meshy v2 در Rigging Check، ایستادن، یک سوژه، جدا بودن اندام‌ها، رو به جلو بودن و نداشتن Base را بررسی می‌کند.
- Meshy v2 در مستند رسمی Rigging سقف 380,000 Triangle را ذکر می‌کند؛ Tool متصل Meshy_3D در Schema فعلی خود سقف 300,000 Face دارد. هنگام استفاده از Tool متصل، سقف همان Schema ملاک است.
- Meshy Text-to-Motion فقط برای Biped است و Prompt آن در Tool متصل حداکثر 400 کاراکتر و Duration آن 2 تا 10 ثانیه با گام نیم‌ثانیه است. محدودیت منطقه‌ای Prime/Swift را از مستندات زنده بررسی کنید؛ برای مسیر EU در صورت اعمال محدودیت فعلی، Swift انتخاب شود.
- Makemancer Meshy 7.5 در Schema زنده خود ورودی 1 تا 4 Image URL دارد و می‌تواند در همان Job گزینه Enable Rigging و Enable Animation بگیرد؛ هزینه، دسترسی و پارامترها را با get_model_params دوباره بررسی کنید.
- Makemancer Tripo H3.1 در Schema بررسی‌شده Image-to-3D و PBR را ارائه می‌دهد اما Rigging ندارد؛ برای اسکلت باید مرحله جداگانه انجام شود.
- Makemancer Hyper3D Low Poly قابلیت Skeleton برای برخی گونه‌ها دارد، اما حداکثر Face Count آن 10,000 است؛ بنابراین باید به‌عنوان Low-Poly/Crowd/LOD Candidate ارزیابی شود، نه جایگزین خودکار Hero Human Rig.
- Creations3D متصل‌شده در Schema بررسی‌شده Geometry Creation و Export را ارائه می‌دهد؛ فیلد Rigging در Schema آن وجود نداشت. Prompt آن حداکثر 1000 کاراکتر است.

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

# 46. وضعیت تحویل این سند

این فایل یک Production Technical Specification و Prompt Library چندمرحله‌ای است. ایجاد یا تکمیل Promptها به‌تنهایی:
- Animation Rigging Package را نصب نمی‌کند؛
- هیچ مدل یا اسکلت جدیدی تولید نمی‌کند؛
- هیچ Prefab یا Controller فعالی را تغییر نمی‌دهد؛
- هیچ انیمیشنی به بازی اضافه نمی‌کند؛
- هیچ Candidateای را Runtime Approved اعلام نمی‌کند.

مرحله اجرایی بعدی باید با یک Reference Human Rig مستقل آغاز شود. پس از پذیرش آن، معماری به سایر کاراکترهای BLACKTIDE، SURVIVORS و INFECTED تعمیم داده خواهد شد.

اصل نهایی DEAD-EARTH: هر Prompt باید مشخص کند چه چیزی باید ساخته شود، از کدام داده مرجع، با کدام ابزار و پارامتر واقعی، در چه قالبی، با چه محدودیت‌هایی و با چه تستی پذیرفته شود. Promptی که فقط ظاهر خروجی را توصیف می‌کند، برای تولید Rig حرفه‌ای کافی نیست.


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
