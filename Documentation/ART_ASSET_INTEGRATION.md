# DEAD-EARTH campaign art integration

## Integrated user-provided art

The campaign key art and environment/device concepts supplied with the project have been imported without retouching into both `Assets/Resources/Art/Campaign/` (Unity Resources) and `FieldPlayer/public/game/Art/Campaign/` (offline FieldPlayer build):

| File | Intended use |
|---|---|
| `AjaxField.jpg` | Chapter 01 / Ajax identity |
| `CoastToForest.jpg` | Chapter 02 / coastal-to-forest transition |
| `Blacksite.jpg` | Chapter 03 / Black Site |
| `CypherRadio.jpg` | Chapter 04 / broken command and radio uncertainty |
| `DispersalCore.jpg` | Chapter 05 / final dispersal core |
| `EldraskiLab.jpg` | Character/laboratory reference |
| `ShadowRecon.jpg` | Character/recon reference |
| `EchoTraceDevice.jpg` | Echo Trace device reference |
| `EnemyPatrol.jpg` | Enemy archetype reference |

The chapter archive uses the five chapter key-art pieces and campaign synopses in the offline FieldPlayer. The four supporting images are available to Unity and web content authors as visual references. These are concept/key-art images, **not rigged 3D characters, animation, or production environment geometry**. Existing GLB character and prop models remain in the web build; importing the images does not claim they were rebuilt.

## Provenance and limitations

These images were supplied by the project owner in the current task. Their external creation source, ownership chain, model releases, and redistribution rights were not independently verified. They are included only as project-provided working assets; obtain appropriate written rights and release approvals before a public or commercial release. Personal-looking portrait uploads and turnarounds were not copied into the shipped art folders.

No unsupported external packs or runtime packages were introduced. Current authored music, ambience, UI effects, and voice clips remain in the project's existing audio catalog. This pass adds no new audio recording or generated voice claims.

## Validation boundary

The web build can validate asset paths and the chapter archive UI. Unity texture import, scene wiring, Android packaging, 3D rig/animation review, audio mix, and real-device performance require Unity Editor and target-device testing. This integration does not claim those gates passed.
