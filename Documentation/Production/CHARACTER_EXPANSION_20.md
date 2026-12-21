# DEAD-EARTH — Expansion Roster 32

**Target:** Unity 6000.7.1f1, URP, offline Android  
**Visual direction:** semi-realistic cinematic survival realism  
**Scope:** 32 non-Ajax character archetypes, authored together as one roster batch.

## Narrative fit

Red Bay is a quarantined southern-Caspian coastal zone. The cast is shaped by the wreck shoreline, Hyrcanian forest, radar/communications outpost, village routes and flooded river valley. The BLACKTIDE containment force remains a human hostile faction. Nanochemical exposure cases are a separate infected family and are not silently mixed into BLACKTIDE patrols. Civilian and rescue survivors are allies and potential story witnesses.

The southern Caspian setting supports damp field layers, fishing/rescue equipment, salt-weathered fabric, rain shells, river gear and practical forest clothing. The Hyrcanian forest's dense broadleaf canopy and humid environment inform the forest-tracker and survivor silhouettes. Background references: UNESCO Hyrcanian Forests and published Mazandaran coastal geography.

## The 32 character definitions

| # | ID | Faction | Character / role |
|---:|---|---|---|
| 1 | bt-01-scout | BLACKTIDE | Tarin Vale — Scout |
| 2 | bt-02-rifleman | BLACKTIDE | Darya Kest — Rifleman |
| 3 | bt-03-lookout | BLACKTIDE | Nima Soren — Lookout |
| 4 | bt-04-patrol-lead | BLACKTIDE | Ilian Voss — Patrol Lead |
| 5 | bt-05-heavy-guard | BLACKTIDE | Boris Kade — Heavy Guard |
| 6 | bt-06-flanker | BLACKTIDE | Ramin Dast — Flanker |
| 7 | bt-07-field-medic | BLACKTIDE | Sadaf Mehr — Field Medic |
| 8 | bt-08-radio-tech | BLACKTIDE | Kian Rusk — Radio Technician |
| 9 | bt-09-rain-patrol | BLACKTIDE | Mara Venn — Rain Patrol |
| 10 | bt-10-night-patrol | BLACKTIDE | Soren Pike — Night Patrol |
| 11 | bt-11-veteran | BLACKTIDE | Farhad Orl — Veteran |
| 12 | bt-12-breacher | BLACKTIDE | Leyla Dorn — Breacher |
| 13 | sur-13-rescue-swimmer | SURVIVORS | Elias Venn — Rescue Swimmer |
| 14 | sur-14-village-guide | SURVIVORS | Nastaran Dary — Village Guide |
| 15 | sur-15-scientist | SURVIVORS | Dr. Arman Saye — Field Scientist |
| 16 | sur-16-river-boatwoman | SURVIVORS | Pari Nouri — River Boatwoman |
| 17 | inf-17-shoreline-drifter | INFECTED | The Drowned — Shoreline Infected |
| 18 | inf-18-forest-stalker | INFECTED | The Rootwalker — Forest Infected |
| 19 | inf-19-flooded-bloater | INFECTED | The Siltbound — Flooded Infected |
| 20 | inf-20-containment-runner | INFECTED | The Runner — Runner Infected |

Every entry includes English/Persian names, faction/alignment, hair, facial hair, face, teeth, wardrobe, equipment, silhouette, narrative hook and a full semi-realistic 3D generation prompt. Facial and dental variation is intentionally restrained and human; infected variants use non-graphic nanochemical exposure cues.

## Unity integration

- Runtime data: `Assets/Resources/CharacterArchetypes/Expansion20.json`
- Typed catalog reader and structural validator: `Assets/Scripts/Characters/CharacterArchetypeCatalog.cs`
- Editor roster inspection: `DEAD-EARTH > Characters > 20-Character Expansion Validator`
- Each archetype declares a stable future prefab path under `Assets/_Project/Art/Characters/Expansion20/<id>/`.
- Existing Ajax identity, active prefabs, Chapter 01 patrol positions, Sentry/Warden models and the existing 10 bilingual Chapter 01 profiles are untouched.
- The roster is an expansion catalogue, not a claim that all 32 models are already active in Chapter 01 gameplay.

## Asset-generation and acceptance status

**Important: this commit contains the 32 complete character designs and their generation prompts, not 20 finished 3D meshes.** The connected Creations3D account currently reports 4 credits, while its game-model generation cost is 4 credits per model. A 20-model batch would require 80 credits. No purchase or external charge was authorized, so no partial one-model generation was submitted and no credits were spent.

All 20 3D prompts target a consistent semi-realistic AAA survival-game look, 1.78 m human scale, full-body neutral A-pose, PBR materials, believable anatomy, and distinct hair/face/teeth/clothing/equipment. Model assets remain pending until the 20 outputs can be generated and inspected. No generated model is promoted to production without checking mesh, UVs, PBR maps, scale, rig/weights, deformation, materials and Unity import.

## Quality and preservation rules

- Never overwrite Ajax, the live Sentry/Warden prefabs or the existing model payloads.
- Do not use the legacy `.bytes` loader for arbitrary skinned GLBs.
- Do not label an image or an unrigged GLB as a production-ready rigged character.
- Do not reduce geometry, textures, material detail or appearance to meet a guessed Android limit. Profile actual full-quality assets on the target device and make any quality-tier decision explicit.
- Keep infected characters as a separate model/animation family unless a narrative change explicitly approves otherwise.
- The editor validator reports missing model prefabs instead of generating placeholder geometry.

## Verification boundary

The JSON is structurally validated during authoring. Unity Editor compilation, native resource import, model generation, Humanoid mapping, animation retargeting, PlayMode, Android build and device profiling remain pending. The editor tool provides a one-click audit once opened in the pinned Unity Editor.


## Model compatibility gate (new)

Before a character prefab is accepted, run **DEAD-EARTH > Characters > Run 20-Character Model Compatibility Audit** in the pinned Unity Editor. The audit is read-only: it does not repair or rewrite assets.

Hard failures include:
- missing prefab, Animator or valid Humanoid Avatar;
- missing required hips/head/limb mappings;
- no SkinnedMeshRenderer, missing mesh, UV0, bind poses or bone references;
- null/out-of-hierarchy skin bones, bind-pose/bone-count mismatch, empty/non-triangle submeshes;
- missing material slots/shaders;
- non-Humanoid ModelImporter, non-positive import scale or enabled mesh compression.

Warnings include:
- suspicious human-scale bounds, low vertex count, absent normals/tangents, absent blend shapes;
- unrecognized base-colour, normal or metallic/roughness texture slots;
- animation import disabled or unset skinning root.

The audit intentionally does not auto-fix, decimate, compress, simplify, remap or replace any geometry. A warning about blend shapes means facial variants need explicit blend-shape support or modular face/teeth meshes; the validator does not invent those features. A passing audit is a compatibility gate, not a substitute for animation retargeting, deformation tests, visual review, PlayMode or Android device profiling.

EditMode tests added:
- 32 unique and complete character definitions;
- exact 18/7/7 faction distribution and valid catalog invariants;
- duplicate IDs and prefab paths are rejected.

**Current asset state remains pending:** the 32 visual designs/prompts are in the catalog; actual 3D meshes/prefabs have not been generated or imported. The account currently has 4 Creations3D credits and game-model generation costs 4 credits each. No purchase was authorized. The audit therefore reports all 32 model files as missing until real assets are supplied.


## Safe prefab import (new)

1. Place each approved source model inside its character folder:
   `Assets/_Project/Art/Characters/Expansion20/<character-id>/`.
2. Name the source file exactly as the character `id` or `baseModelKey` in the JSON catalog (for example `bt-01-scout.glb` or `BT_Scout.fbx`).
3. Confirm Unity imports a valid Humanoid Avatar and a skinned mesh. The batch builder will reject a missing/invalid Avatar, absent skinning data, bind-pose mismatch, or empty material/shader slot.
4. Run **DEAD-EARTH > Characters > Build Missing Prefabs From Imported Models**.
5. Run **DEAD-EARTH > Characters > Run 20-Character Model Compatibility Audit**.

The builder only creates missing prefab wrappers, never overwrites an existing prefab, never edits the source model or importer settings, and never applies decimation, mesh compression, texture resizing or LOD reduction. The compatibility audit remains read-only. Source assets that fail validation stay in their original import location for review.


## Expanded narrative and 32-character production update

The catalogue now contains 32 character definitions with an 18 BLACKTIDE / 7 SURVIVORS / 7 INFECTED distribution. Every entry includes structured backstory, motivation, secret, character arc, voice profile and combat-behavior profile in addition to the visual design fields. The Persian dossier and relationship bible is stored at Documentation/CHARACTERS/CHARACTER_DOSSIER_BIBLE_FA.md. It covers the 32 roster characters and the eight central campaign characters, including relationship conflicts and implementation rules.

The 12 additional roster entries are Mina Rook, Oren Vask, Soren Pell, Vera Noll, Hadi Mercer, Petra Sol, Roya Daryan, Arman Khosravi, Niloofar Saye, The Husher, Brine Stalker and Ash Sentinel. All 32 models remain pending generation/import. At 4 credits per model, generating the full 32-model roster requires 128 credits; no purchase was made.

The legacy filename Expansion20.json and Expansion20 resource key are retained to avoid breaking existing Resources references. The runtime catalog and editor validator now expect 32 entries.