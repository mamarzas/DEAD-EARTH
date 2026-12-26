# CC0 Art Assets and Map Expansion

## Asset source and licensing

The imported models in this change come from the public GitHub collection [Touhid-HZ/shooter-asset-library](https://github.com/Touhid-HZ/shooter-asset-library). Its asset manifest identifies the selected Kenney and Quaternius packs as **CC0 1.0**. The source repository states that its repackaged model files and preview images are CC0; its repository tooling and documentation are MIT-licensed. The model files in this project are copied unchanged.

Original pack creators are credited even though CC0 does not require attribution:
- Kenney — https://kenney.nl/
- Quaternius — https://quaternius.com/

License reference: https://creativecommons.org/publicdomain/zero/1.0/

Do not add ripped maps, extracted models, logos, or textures from commercial games. Use these licensed modular assets to build original environments.

## Weapon variants — runtime-linked

The weapon source set was reconciled against the actual `WeaponDefinition` assets. Four distinct GLB silhouettes are still required by the campaign armory and therefore remain connected:

| WeaponDefinition | Visual model key | Role |
| --- | --- | --- |
| `ViperSMG` | `q-guns50-submachinegun-1` | Close-range automatic weapon |
| `Breach12` | `q-guns50-shotgun-1` | Shotgun |
| `SentinelAR` | `q-guns50-assaultrifle2-1` | Alternate assault rifle |
| `Longwatch` | `q-guns50-sniperrifle-1` | Precision rifle |

These four GLBs are stored at `Assets/Resources/Models/Imported/Weapons/`. `FieldModels.Spawn` resolves that path through glTFast's Unity ScriptedImporter, and each matching `WeaponDefinition` keeps its existing stable ID, progression gate and independent balance profile. The Unity EditMode weapon-catalogue test and repository validator now check that each configured visual resource exists.

The remaining four weapon candidates had no active `WeaponDefinition` or progression reference and were removed from the tracked tree. This preserves the four required weapon roles without retaining unused duplicate silhouettes.

**Quality status:** the four retained source models are still low-poly CC0 pack assets. They are transitional visual dependencies for distinct weapon silhouettes, not a final AAA art approval. A replacement must pass PBR/material, silhouette, scale, hand-grip, muzzle-origin, animation, LOD and Android profiling gates before the old visual is retired. Do not blank their `visualModelName` fields or allow the runtime to silently fall back to generic primitives.

## Added environment kit

Environment models are stored outside `Resources` so unreferenced map art is not automatically pulled into the Android player build. They are ready to inspect and place in Unity scenes:

- **Industrial:** two industrial building modules, chimney, tank detail, factory catwalk, stairs, and large factory box.
- **Roads:** road segment, road segment with barrier, intersection with barriers, and construction barrier.
- **Cover:** barricaded doorway and barricaded window.
- **Vehicles:** delivery van and ambulance.

The chosen kit is deliberately modular and comparatively light. A much larger Downtown City building model was reviewed but excluded from this first mobile-oriented import because its single GLB is about 6.1 MB and contains roughly 18k triangles plus many textures.

## Unity import path

- Unity Editor: `6000.7.1f1` (the version recorded by the project).
- Render pipeline: URP `17.7.0`.
- Importer: `com.unity.cloud.gltfast` pinned to `6.21.0`.
- Four campaign weapon GLBs are connected under `Assets/Resources/Models/Imported/Weapons`; their visual-quality replacement remains an explicit production gate.
- Environment models remain normal project assets under `Assets/GameArt/CC0ShooterLibrary/Environment`; they are not loaded through `Resources`.

glTFast uses Unity's Editor ScriptedImporter to turn `.glb`/ `.gltf` files into native Unity assets. The package is pinned in `Packages/manifest.json`; Unity will generate/update `Packages/packages-lock.json` when the project is opened. Do not hand-author that lock file.

## Original map direction: Chapter 02 — Quarantine Docks

This is a **design/blockout brief**, not a completed or playable scene. Chapter 01 (Red Bay) and its mission data are intentionally left untouched.

Target footprint: approximately **220 m × 180 m**, split into streamed sectors using the project's existing 24 m sector approach.

```text
                         NORTH — RIVERSIDE EXTRACTION
                  [Flood channel]       [Extraction beacon]
                         |                       |
             [Raised catwalk] ---- [Tank / chimney yard]
                    |                         |
        [Covered service lane] --- [Warehouse / processing]
                    |                         |
         [Barricaded alley]  --- [Cargo and vehicle yard]
                    |                         |
              [Checkpoint / insertion road]
                         SOUTH
```

### Play spaces and routes

1. **South checkpoint:** insertion point, road barriers, a damaged delivery vehicle, first patrol and a readable route into the yard.
2. **Cargo yard:** stacked cover, a wide exposed road, a narrow service lane, and alternate lines of sight. It should support stealth or a direct firefight.
3. **Processing block:** industrial buildings, tanks and chimney silhouettes. Place the main objective here (restore power or disable a signal jammer).
4. **Elevated service route:** catwalk and stairs create a risky high-ground flank. Add railings, collision, and a fall-safe route before this becomes navigable gameplay.
5. **Riverside extraction:** a constrained final approach with cover on both banks and an exposed signal point.

Three viable approaches should connect the zones: the fast exposed road, a slower covered alley, and the elevated catwalk flank. Enemies should own overlapping but imperfect sight lines rather than seeing the entire map from spawn. Add explicit cover points, patrol anchors, occlusion, and NavMesh connectivity during the playable-scene pass.


## Chapter 02 visual blockout generator

An Editor-only generator is included at `Assets/Editor/QuarantineDocksBlockoutBuilder.cs`. After the project has resolved glTFast and finished importing the GLB files, run:

`DEAD-EARTH → Maps → Generate Chapter 02 - Quarantine Docks Blockout`

It creates `Assets/Scenes/Chapter02_QuarantineDocks_Blockout.unity` as a separate visual scene with an insertion checkpoint, cargo cover lanes, two processing buildings, tanks/chimney silhouettes, an elevated catwalk route, vehicles, and objective/extraction markers. It asks before replacing an existing blockout scene.

The generator does not alter Chapter 01, the campaign database, mission progression, or Android Build Settings. The generated scene is a **visual blockout only**: it does not yet include a playable character, enemy patrol logic, interaction objectives, baked NavMesh, complete building interiors, or cover-query metadata. Those systems must be implemented and play-tested before this can become a playable chapter.

## Mobile production checks still required

The repository has not been opened in a local Unity Editor in this integration session. Therefore model import warnings, material appearance, weapon orientation, collisions, NavMesh baking, Android memory, and frame-time performance are **not yet verified**. On the first Unity open:

1. Let Package Manager resolve glTFast and let the Editor finish importing the GLBs.
2. Inspect every imported weapon from the player's shoulder camera; tune scale, rotation, grip position, and muzzle transform before wiring it to a WeaponDefinition.
3. Inspect URP materials and shader variants. glTFast documents shader-variant preloading as a required build consideration for materials used in player builds.
4. Add LODs or simplify oversized meshes, compress textures, add explicit colliders only where needed, then bake and test NavMesh.
5. Build and profile on a representative Android device before enabling the environment kit in a shipped scene.

No existing weapon stats, Chapter 01 placements, enemy behavior, or mission progression are changed by this art-import change.

## Selected future map candidate — Abandoned City Street

The project owner selected **abandoned city street for games** by dasy444 as a future urban-map source candidate. This is a hold-for-level-design entry, not an installed or playable map. The source is a compact approximately 22.76 × 28-unit street segment, not a complete open-world city. Its chapter/mission assignment remains undecided; the existing Chapter 02 — Quarantine Docks blockout and Chapter 01 / Red Bay are not replaced.

- Source: https://sketchfab.com/3d-models/abandoned-city-street-for-games-0232bce6a27d477c947b6ef4e985fff2
- License shown by Sketchfab: **Free Standard**; the embedded GLB metadata says **SKETCHFAB Standard**. This is not a CC0/CC BY asset. Preserve the applicable Standard license terms and provenance.
- Local source inspection: 15,767 triangles, 92 meshes, 181 nodes, 6 materials, 8 embedded images (six 2K and two 1K), 37,951,716 bytes.
- Expected source path: Assets/ArtSource/Maps/AbandonedCityStreet/abandoned_city_street_for_games.glb.
- **Binary status:** supplied and inspected in the review conversation, but not committed to this repository yet. The available GitHub connector in this session supports text-file writes only; do not mistake the expected path for a committed file.
- **Unity status:** not imported, not instantiated, no Prefab/Scene created, and no collision, LOD, NavMesh, Android or runtime validation claimed.

See [ABANDONED_CITY_STREET_MAP_INTAKE.md](Production/ABANDONED_CITY_STREET_MAP_INTAKE.md) and [MAP_ASSET_CANDIDATES.json](Production/MAP_ASSET_CANDIDATES.json) for the full technical intake and pending acceptance gates.
