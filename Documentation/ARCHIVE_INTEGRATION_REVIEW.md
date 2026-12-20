# Archive-to-Unity Integration Review

**Updated:** 2026-12-20  
**Canonical target:** root Unity project  
**Repair branch:** `repair/unity-core-recovery`

## Executive decision

Do not replace root project scripts or settings with either nested project copy. The root runtime contains later defensive changes in input, movement, AI, save, pooling and world systems. The nested copies remain useful as historical references for individual functions only.

The earlier conclusion that the original model payloads were unrecoverable was incorrect. The payloads are recoverable from the repository's own exporter mirror.

## Model payload provenance

- `scripts/atelier/geometry.py` emits GLB-derived binary payloads with the `.bytes` extension.
- `scripts/export_player.py` changes the output suffix from `.bytes` to `.glb` and copies the file bytes unchanged.
- `Assets/Scripts/World/FieldModels.cs` loads those payloads as `TextAsset.bytes` and parses GLB 2.0 chunks.
- The root Resources directory had 43 existing `.bytes.meta` files but no corresponding payloads.
- All 43 matching GLBs exist in `FieldPlayer/public/game/Models/`. The repair restores the 43 payloads byte-for-byte and preserves the existing `.meta` files/GUIDs.
- The repository validator now checks GLB magic/version/declared length, SHA-256 equality with the exporter GLB, and the model references in `Landing.json`.

This is restoration from the project's own exporter output, not fabricated binary data. The FieldPlayer application source is not modified.

## Project-root decision

The root is canonical because its CI, build scripts and scene paths target `Assets/`, `Packages/` and `ProjectSettings/` at repository root. `DEAD-EARTH/` and `IMPORT_EXTRACTED/DEAD-EARTH/` are duplicate project copies. Do not copy their scripts, scenes, prefabs or metadata wholesale over root files.

## Script comparison policy

Where nested scripts differ, compare behavior and tests before borrowing anything. Preserve the root's:
- focus/pause/disable input resets and EventSystem touch ownership;
- movement acceleration, jump buffering and coyote-time behavior;
- NavMesh and combat null/state guards;
- lease-version protection in object pooling;
- save validation and backup recovery;
- GLB parser and runtime world generation.

The repair branch additionally adds variable jump height, air-control tuning, bounded enemy search, sector prop streaming, asynchronous NavMesh startup, settings consolidation and weapon visual binding.

## Remaining verification

Restored payloads and static contracts do not prove that Unity imported every asset or that the custom parser renders every model correctly. Verify in Unity Editor: import, model/material inspection, animation playback, Chapter01 PlayMode, Android IL2CPP and physical-device profiling. None of those Unity/device gates is currently claimed as passed.
