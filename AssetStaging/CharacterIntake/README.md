# DEAD-EARTH Character Source Intake

This directory is the registry and forensic record for character meshes staged for later production review. The binary source models live in the canonical `AssetStaging/SourceAssets/` folder; a compatibility derivative lives in `AssetStaging/Derived/Characters/`.

## Scope of this intake phase

This phase gathers all character source files that are currently held by the project or explicitly preserved in the preceding character-screening work. It does not create Unity Prefabs, change character identity, replace Ajax, alter the campaign, or add runtime dependencies.

### Newly staged sources

- `SourceAssets/Character_Tarin_Creations3D_Source.glb` — preserved BLACKTIDE visual candidate. Its source bytes are immutable.
- `SourceAssets/Character_Mint_RealisticMan_CC0_Source.glb` — static CC0 SURVIVORS base-mesh candidate.
- `SourceAssets/Character_Mint_RealisticHuman_CC0_StaticVariant.glb` — separate free CC0 **static** model variant (13,488 vertices / 19,602 triangles; 0 skins / 0 clips), distinct from Realistic Man.
- The separately advertised 17-bone / 16-motion animated moving-pack file is **not staged yet**; its exact binary download, hash and rig audit remain pending.
- `Derived/Characters/BLACKTIDE/Tarin_WebPCompat.glb` — separate PNG-texture compatibility derivative for importer evaluation. Never overwrite the original Tarin file.

The machine-readable current state is `CHARACTER_SOURCE_INVENTORY.v1.json`. Every binary's exact SHA-256, byte length, mesh statistics, skin/animation inventory, license declaration and admission flags are recorded there. `STAGED_SHA256SUMS.txt` is the integrity ledger for newly staged source and derived binaries.

## Existing project character sources

The inventory also points to models that are already in the repository. Their original paths are retained:

- `ArtSource/Ajax/Models/AjaxReference.glb`
- `ArtSource/Ajax/Models/AjaxRigged.glb`
- `Assets/ArtSource/Characters/ExternalUnreviewed/ArmyCharacter1/army_character_1.glb`
- `AssetStaging/SourceAssets/soldier_character.glb`

These files are not recopied, renamed, or silently promoted by this phase.

## Rights quarantine

Several character-like archives already exist in `AssetStaging/SourceAssets/` but the project's lore/rights register explicitly blocks their use or derivative work. They remain quarantined and are not extracted into the playable character catalogue:

- Blacktail / probable Capcom or Resident Evil derivative.
- Blue Archive Kaiser PMC robots.
- Star Wars clone/shock trooper and Stormtrooper helmet sources.
- Half-Life/Combine hazmat suit.
- The cyber-cartoon model with conflicting creator terms.

Their existence in the source quarantine is not permission to import, retexture, rig, or redistribute them.

## Folder and Runtime boundary

`AssetStaging/` is outside Unity's `Assets/` import tree. These files are available to the team for controlled source review, but they are not Unity-imported and are not Resources-loadable runtime assets.

For every new model, the current status remains:

- `sourceImported = false`
- `technicalApproved = false`
- `runtimeApproved = false`

No Unity `.meta` files or GUIDs are created here. Unity must generate those only after DCC review and a separately approved import operation.

## Required next gates

1. Confirm source provenance and redistribution terms.
2. Open the model in the pinned DCC tool and inspect front/side/back, orientation, proportions, topology, normals, UVs and embedded textures.
3. For the separately advertised Mint animated source, obtain the true moving-pack binary first, then verify skin joint hierarchy, bind matrices, per-vertex weights, clip names, durations and root-motion semantics; do not infer Humanoid compatibility from a static GLB or from a bone-count marketing claim.
4. Resolve skin/cloth material separation, skin-region masks and SSS coverage before hero/NPC skin-quality sign-off.
5. Produce project-owned LOD0–LOD3, colliders, hit zones, weapon sockets and animation coverage where required.
6. Only then import through the existing character pipeline, preserve Unity-generated GUIDs, and run Editor, PlayMode, Android IL2CPP and target-device QA.

Source presence, LFS integrity, static parsing, or a successful compatibility conversion is not a production or runtime approval.
