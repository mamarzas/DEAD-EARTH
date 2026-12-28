# DEAD-EARTH Character Rig Source Harvest and 1,000-Variant Plan

Audit date: 2026-12-28  
Repository baseline: mamarzas/DEAD-EARTH, main commit 15134df08dfc5cd297affd42e7a76525e047892a  
Target: Unity 6000.7.1f1, offline Android, third-person survival

## Executive result

This intake audits eight pinned GitHub repositories and 34 individual binary GLB files. Thirty-three have structural skin/weight data and one animated-looking zombie candidate has animation channels but no skin or weights, so it is rejected as a rigged character. The 33 structural passes are not 33 production humanoids: the sample includes a quadruped, a four-joint soft creature, and 12 seven-joint low-poly crowd variants. Twenty-nine of the 34 binary records come from the large Touhid/Kenney/Quaternius catalog; 28 of those 29 have structural skin/weight data. Only the selected files listed in the pinned catalog were individually parsed; the source repository's 3,309-model inventory and 81 character/enemy paths were not all audited. No sample is Unity- or production-approved.

The strongest scalable direction is not hundreds of unrelated skeletons. It is one shared, Unity Humanoid-compatible 65-bone game skeleton with reproducible appearance variation for human factions, plus separately authored infected deformation and motion. The primary generator candidate is Ara 3D Gen using its MakeHuman-derived CC0 character data and game rig. Other packs are pinned as import, retargeting, animation or modular-asset candidates.

A deterministic manifest of 1,000 appearance seeds has been generated. This is a catalogue of recipes, not 1,000 model files: generatedModelCount is explicitly zero. No generated meshes, skin textures, FBX files, GLBs, rigs or Unity prefabs are claimed in this change.

## Research and pinned sources

All repositories are pinned to immutable commit SHAs in rig-source-catalog.v1.json. Asset licensing is evaluated per source pack, not inferred from a GitHub repository's SPDX metadata alone.

1. Ara 3D Gen — https://github.com/olatunde85/3d-gen  
   Commit: 82fbaaa689d6b94fea5c05fda8edea6372c523be. The repository code is MIT; its MakeHuman character data is declared CC0-1.0 in the repository license notices. The documented game rig is a 65-bone Mixamo/Unity Humanoid profile; the full 163-bone rig is outside the project's current human bone cap. Reported character design data includes 78 presets, 935 morph targets, 219 detail sliders, 20 skin variants, 23 hairstyles and 27 outfit styles. The multiplicative combination is only an upper bound, not a count of exportable assets.

2. Heaven3D MakeHuman character data — https://github.com/lolgg313/Heaven3D  
   Commit: 14bc4c5084beaecfbfef8efc1218c875c00028a1. The repository code is Apache-2.0; the selected mh_characters package identifies its asset subset as CC0. The package catalog reports 52 bones, 253 parts, 66 skins and 840 targets; its package documentation describes 175 clothing items, 34 hair styles and 38 motion clips. The Unity project must consume only the licensed character-data subset, not the Python game engine.

3. KayKit Adventurers 1.0 — https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0  
   Commit: 672074b73ba276876a19e8816ecdc5241817ab47. The pack's LICENSE.txt specifies CC0-1.0. A real GLB sample was parsed: Barbarian has 41 skin joints, 5,922 vertices, 6,543 triangles, 76 embedded animation clips, one material and one texture. This is a stylized fantasy pack and is suitable for import/retarget regression, not the grounded DEAD-EARTH final character look.

4. KayKit Skeletons 1.0 — https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0  
   Commit: 15b62b9bad122f72926c10fb14d622c73819fa54. LICENSE.txt specifies CC0-1.0. A real Skeleton Warrior GLB sample has 41 skin joints, 6,117 vertices, 5,934 triangles, 95 clips, two materials and one texture. Treat it as a rig/animation regression fixture or silhouette reference, not a final infected-human art asset.

5. Vuena Free CC0 Game Assets Mega Starter — https://github.com/Vuena/free-game-assets-mega-starter-cc0  
   Commit: a03dbe1dcfce15e6f1d704661989de087d5aa8c8. The repository provides a CC0 declaration for the included sample assets. The author describes 76 assets, including eight humanoid characters, three animals and three monsters. The sampled hero GLB has 22 joints, 2,872 vertices, 2,976 triangles and ten clips. It is very light but distinctly blocky; keep it in importer/performance test tiers. The related Vuena eight-character repository contains the same sample set and is not double-counted.

6. Shooter Asset Library — https://github.com/Touhid-HZ/shooter-asset-library  
   Commit: 1009454e3be1490de7e25a14191a3f3248b06a6d. The pinned source LICENSE and README explicitly state that the distributed Kenney and Quaternius 3D models are CC0-1.0; attribution is not required (the source authors may still be credited as a courtesy). Its index lists 3,309 mixed models, 65 character files and 16 enemy files. The source tree contains 81 character/enemy GLBs; 29 selected binary files were individually parsed for this audit, not the full set. Among those selected binaries, 28 pass the structural skin/weight check and one zombie is skinless. High-value findings include:
   - Soldier: 43 joints, 21,469 vertices, 20,725 triangles, 17 clips and 11 materials.
   - Hazmat: 43 joints, 20,359 triangles, 17 clips and nine materials.
   - Female runner: 23 joints, 8,958 vertices, 6,624 triangles, nine clips and nine materials.
   These stylized samples are useful for importer, motion and crowd tests, but several have six to eleven material slots and exceed the project's four-slot budget. Their art style is not the final realistic direction. A graveyard zombie file contains animation channels but no skin or skin weights; it is deliberately rejected.

7. Founden free rigged game characters — https://github.com/founden-bot/free-rigged-game-characters  
   Commit: 821abcc09442908709af3ad4d451ab9ed0dbfdf0. The repository license declares CC0-1.0. The sampled Orc Cook has 78 joints, 5,697 vertices, 8,660 triangles and five clips. The War Boar has 37 joints, 10,175 vertices, 7,316 triangles and one clip; the boar is quadruped and is excluded from humanoid retargeting.

8. Kinemiq free game animations — https://github.com/Kinemiq/free-game-animations  
   Commit: 647fcdbad15e19de4b05c384896deeae81061f83. The repository declares CC0-1.0 and describes 35 humanoid clips, a 66-bone reference skeleton and 30 fps. This is an animation source, not a set of 35 rigged character models. Release binaries were not downloaded/parsed in this audit, so those clips are not counted as inspected binary assets.

### Sources excluded from redistribution

- Renderpeople free scans: commercial use does not authorize redistribution of raw model files to this public project repository under the inspected terms.
- MMWilliams/char-kit: a manifest mentions 16 GLBs and 66 clips, but no verifiable license was found in the inspected repository paths.
- TonFard/zombie-hold: no verifiable asset license was found.
- Quaternius Ultimate Animated Character Pack: a useful CC0 lead, but its model binaries were not hosted in the inspected GitHub repository and are not counted as a GitHub binary harvest.

## Static binary findings

The audit reads the GLB 2.0 header, declared file length, JSON chunk, mesh accessors, primitive topology, skin joint references, weighted attributes, nodes, materials and animation counts. A candidate only passes this static gate when a skin is referenced by a mesh node and a primitive has paired JOINTS_0/WEIGHTS_0 data; an additional JOINTS_1/WEIGHTS_1 set is treated as more than four influence channels and rejected.

| Candidate | Joints | Triangles | Clips | Materials | Static disposition |
|---|---:|---:|---:|---:|---|
| Ara/Touhid universal base human — male | 65 | 14,318 | 0 | 3 | Best 65-bone mapping fixture; no clips bundled |
| Ara/Touhid universal base human — female | 65 | 15,060 | 0 | 3 | Matched 65-bone mapping fixture; no clips bundled |
| Toon Shooter Orc | 43 | 7,344 | 7 | 1 | Two skinned nodes; creature-motion reference only |
| Kenney mini-character — male/female variants (12 files) | 7 per skin | 690–876 | 32 | 1 | Background crowd LOD and state-machine test only |
| Toon Shooter 23-bone human variants (5 files) | 23 per skin | 2,524–6,492 | 7–9 | 6–9 | Gear/silhouette prototype; material atlas required |
| KayKit Barbarian | 41 | 6,543 | 76 | 1 | Skinned, prototype only |
| KayKit Skeleton Warrior | 41 | 5,934 | 95 | 2 | Skinned, prototype only |
| Vuena Blocky Hero | 22 | 2,976 | 10 | 1 | Skinned, prototype only |
| Founden Orc Cook | 78 | 8,660 | 5 | 1 | Skinned; humanoid mapping unverified |
| Founden War Boar | 37 | 7,316 | 1 | 1 | Skinned quadruped, not humanoid |
| Toon Shooter Soldier | 43 | 20,725 | 17 | 11 | Skinned; material atlas required |
| Toon Shooter Hazmat | 43 | 20,359 | 17 | 9 | Skinned; material atlas required |
| Toon Shooter Female Runner | 23 | 6,624 | 9 | 9 | Skinned; material/skin dedup review |
| Graveyard Zombie | 0 | not counted | 32 channels | — | Rejected: no skin/weights |

Additional parsed candidates in the catalog include 43-joint Alien/Demon/Ninja/Yeti creature variants, a four-joint pink blob, and the 78-joint Founden Orc Cook. The latter remains under the 100-bone infected ceiling but its creature anatomy is not a valid survivor/Blacktide human target. Across all 34 records, 33 pass only the static skin/weight gate; one fails because it has no skin. Of the 33, the War Boar is quadruped and the pink blob is non-humanoid; twelve seven-joint Kenney samples are suitable only for distant-crowd and animation-system tests.

The 65-bone universal Base Character samples are the most valuable human rig fixtures. Their skin nodes reference the 65-joint hierarchy, and WEIGHTS_0 is VEC4. A numeric audit of every sampled weight vector found no negative or zero vectors, no more than four positive influences, and a maximum absolute deviation of the per-vertex weight sum from 1.0 of 1.39 × 10⁻⁷ (female) and 1.23 × 10⁻⁷ (male). This is a strong static skinning result, not proof of good deformation. Their joint labels are Unreal-style (`pelvis`, `spine_01`, `upperarm_l`, etc.), not Mixamo names; Unity Humanoid Avatar mapping, T-pose, bone-axis calibration and motion retargeting are still required. They ship with no animation clips, so a separate animation set must be retargeted.

The table is not an art-quality ranking. A skeleton joint count alone cannot establish anatomical correctness, Unity Humanoid mapping, retarget fidelity, deformation stability or animation quality.

## DEAD-EARTH rig and asset contract

- Human target: 65-bone Mixamo-compatible skeleton; hard cap 90 bones. That leaves 25 bones of headroom for carefully justified extras, not permission to inflate every character rig.
- Infected target: separately authored deformation/animation profile, hard cap 100 bones. Infected motion is not created by simply renaming a civilian skeleton.
- Skinning: at most four influences per vertex. Validate influence count and weights, not just the presence of JOINTS/WEIGHTS attributes.
- Material slots: maximum four per game character. Reduce slots through a deliberate atlas/PBR pass rather than dropping gear materials indiscriminately.
- Texture: maximum 2,048 px for the current intake contract; final pore, roughness, normal, SSS and microdetail authoring remains a separate approved realism pass.
- LOD0 targets: combat 40,000 triangles, civilian 32,000, infected 45,000. Lower LODs must be generated and measured separately; no automatic reduction is authorized for an approved hero model.
- Preserve the approved Ajax source identity and active Ajax prefab. This intake does not change Ajax, active prefabs, runtime loading, authored archetypes or canon.
- Existing runtime FieldModels supports a narrow custom GLB-derived .bytes subset and is not a general skin-weight importer. The additive native imported-character prefab path plus existing editor candidate/audit tools are the safe route for reviewed imports.

## Mathematical variant plan

The first human-variant program uses one shared 65-bone game rig and deterministic appearance recipes. Ara 3D Gen's documented parameter-space upper bound is:

78 presets × 23 hairstyles × 27 outfit styles × 20 skin variants = 968,760 combinations.

This is strictly a combinatorial ceiling. Outfit/body/age/skin dependencies, unavailable combinations, duplicates, art-direction constraints and human review reduce the usable set. It must not be reported as 968,760 existing characters.

The checked-in seed manifest contains 1,000 reproducible seeds. Faction allocation uses an integer error accumulator at the authored 20:7 BLACKTIDE:SURVIVORS ratio: 740 BLACKTIDE recipes and 260 SURVIVORS recipes. This minimizes cumulative integer-rounding error without floating-point drift. INFECTED is intentionally excluded from this human generator; it needs its own approved mesh deformation, surface, gait, hit reaction and locomotion pipeline.

Seed uniqueness uses a finite-field multiplicative permutation:

p = 2,147,483,647 (prime)  
a = 1,103,515,245, with a not congruent to zero modulo p  
seed(i) = (a × i) mod p

For 1 ≤ i ≤ 1,000 (and the generator's allowed upper bound 10,000 < p), multiplication by a non-zero residue modulo a prime is injective. The resulting seeds are positive and distinct over the requested range. This guarantees reproducible inputs, not visually unique meshes; generated outputs still require perceptual deduplication and review.

## Intake, storage and validation workflow

1. Source catalogue records immutable upstream commits, individual model paths, Git blob SHA-1, observed GLB metrics, license evidence and a conservative selection classification.
2. The acquisition script downloads only candidates whose catalogue entry explicitly allows redistribution. It verifies upstream Git blob SHA-1, SHA-256, GLB 2.0 container structure and all recorded metrics before writing files.
3. Acquired binaries go only to AssetStaging/CharacterRigSources/<source-id>/. They are not written into Assets/ and are marked productionApproval=false.
4. The manual GitHub Actions workflow opens a draft source-intake PR after the repository's Git LFS path is available. The project tracks GLB/FBX/binary models with Git LFS; do not commit these files as ordinary Git blobs.
5. The separate catalog workflow runs Python regression tests and validates the catalog and seed manifest.
6. Only after a source-intake review should a small representative batch be imported into Blender/Unity. Validate scale, axes, rest pose, bind matrices, bone hierarchy/naming, avatar mapping, retarget, root motion, foot contact, hand/weapon socket, four-influence skinning, material atlas, texture dimensions, LODs and prefab references.
7. Approved candidates must then pass EditMode/PlayMode, target-device Android performance, memory, animation and visual art-direction checks. Only then may a reviewed prefab enter the runtime Resources path and be associated with an authored archetype.

### Current storage blocker

The current repository has an open LFS payload-transfer remediation PR (#142). During this audit, existing LFS object payload requests returned 404. This change therefore prepares the pinned catalogue, acquisition code and a manual draft-intake workflow, but it does not pretend the source binaries have already been committed to the project. Run the intake workflow only after LFS write/read is verified.

## Validation performed for this change

- Python syntax compilation of the local authoring scripts.
- Catalog validator: eight pinned source repositories and 34 binary audit records (33 structural skin/weight passes, one skinless rejection).
- Seed validator: 1,000 IDs, 1,000 distinct deterministic seeds, exact 740/260 faction allocation, zero model exports.
- The first GitHub Actions validation run passed all nine regression tests and validated the original catalog. The expanded 34-record catalog is committed in the current PR update and must be revalidated by its newly triggered CI run before it is treated as green.
- Existing repository Unity CI checkout fails before reaching Unity/Python/C# gates because older Git LFS objects return 404. This repository-wide storage issue is tracked separately in PR #142.
- Unity Humanoid mapping, Blender deformation, PlayMode and Android-device profiling have not been performed.
- No Unity Editor, Blender deformation session, Android build, PlayMode session or physical-device performance run was available. No candidate is production-approved.

## Definition of done for the next production pass

The next pass must generate and review a small sample from the 1,000 seeds, compare morphology and clothing against the 34 authored character archetypes, and determine whether Ara 3D Gen can produce the required silhouette/face/clothing/skin fidelity without erasing DEAD-EARTH's grounded art direction. A shared rig should be validated once and then reused; the infected set requires a distinct art/deformation and locomotion branch. Production claims require imported Unity prefabs, measured LOD/material/bone budgets, validated animation clips and target-device evidence.
