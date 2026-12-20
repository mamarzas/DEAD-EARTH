# Enemy Character Asset Candidate: 3D Zombies Pack

## Review status

**Reviewed as a strong candidate; source files are not yet imported into the Unity project.**

This pack is a better visual-direction match for DEAD-EARTH than the low-poly/stylized samples previously considered, but it still needs an in-Unity visual review before being accepted as the game's final enemy art style.

## Source

- Creator: Polyy.AI
- Asset page: https://polyyai.itch.io/3d-zombies-pack
- Download listed by creator: `3D Zombies Pack.zip` (75 MB)
- License stated on the asset page: CC0 1.0 Universal
- License summary: commercial and personal use, modification and remixing permitted; do not resell the unmodified pack as a standalone asset pack.
- The asset page describes the pack as AI-assisted.

## Pack contents stated by the creator

- 16 distinct zombie characters.
- GLB format with embedded PBR textures.
- One humanoid rig per character, 52 bones, Mixamo-style bone names.
- Five animation clips per character: Idle, Shamble, Drag, Reach and Attack.
- Approximate geometry range: 7.3k–19.8k triangles per character.
- Texture maps are embedded at 1024 px.
- Y-up, +Z forward, metre-scale character dimensions.

## Character roster

1. Zombie Cop
2. Zombie Overalls
3. Zombie Rotten Suit
4. Zombie Ragged
5. Zombie Bloater
6. Zombie Yellow Hoodie
7. Zombie Green Sweater
8. Zombie Brute
9. Zombie Bathrobe
10. Zombie Office Clerk
11. Zombie Runner
12. Zombie Grocer
13. Zombie Chef
14. Zombie Red Dress
15. Zombie Butcher
16. Zombie Red Hoodie

## Unity integration plan

1. Download the original archive from the creator's page and preserve its original license/readme.
2. Extract into a dedicated source folder under `Assets/ThirdParty/EnemyLibrary/Source/PolyyAI_3DZombies/`.
3. Import GLB files and verify scale, orientation, materials and humanoid avatar mapping in the project's actual Unity version.
4. Create project-owned prefabs under `Assets/Prefabs/Enemies/PolyyAI/`; do not overwrite the existing Sentry or Warden prefabs.
5. Configure animation clips and Animator Controllers, then connect prefabs to the existing enemy spawn/configuration system only after testing.
6. Profile memory, draw calls and frame time on the target mobile device. Use LODs or reduced texture sizes if needed.
7. Keep the 16 models behind a separate test scene/config until visual and gameplay QA passes.

## Important limitations

- The pack page confirms GLB, humanoid rigs, animations and CC0, but it does not establish that the models have been tested in this repository's Unity project.
- No Unity import, material validation, avatar retargeting, prefab creation, gameplay integration or device profiling is claimed by this document.
- Do not count these 16 candidates as installed game enemies until the source archive is committed and the Unity integration checks pass.
