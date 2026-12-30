## Ara3D Unity candidate import — guarded Editor pipeline

Four Ara3D human FBX files are candidates for the existing authored identities: Tarin Vale (BLACKTIDE Scout), Darya Kest (BLACKTIDE Rifleman), Nima Soren (BLACKTIDE Lookout), and Niloofar Saye (SURVIVORS Radio Amateur).

The Editor importer copies only the medium FBX from AssetStaging/CharacterRigSources/Ara3DGen into Assets/_Project/Art/Characters/Expansion20/<id>/Candidate/Ara3D. It configures a Unity Humanoid import, verifies the avatar and SkinnedMeshRenderer, anatomy map, bind-pose/bone parity, normalized bone weights, UV0/normals/tangents, PBR texture coverage, scale, material and triangle budgets, and actual imported animation sub-assets. A candidate-only prefab is created only after a valid Humanoid import. The copy and prefab outputs are create-only: existing identical source files are preserved, and mismatched or existing candidate outputs are never replaced.

The candidate folder is not under Assets/Resources and does not match the canonical prefabPath in Expansion20.json. The importer does not update the canonical production manifest, character roster, mission/campaign scenes, runtime save data, or Ajax. All candidate records remain productionApproved=false.

The importer creates a neutral WeaponMount at the mapped RightHand origin only when absent. This is not weapon calibration. It applies the existing SkinSSS builder only to explicitly named skin/flesh/epidermis materials; original imported materials and source FBX are not overwritten. The imported candidate remains CPU-readable for mesh/weight review and is not a runtime tier.

Production readiness remains false until the candidate has complete required semantic clips, four real LOD levels, mobile triangle/material/texture budgets, complete PBR maps, visually reviewed skin microdetail/SSS, calibrated weapon socket, a verified AnimatorController, deformation/PlayMode tests, Chapter01 encounter tests, Android IL2CPP, and named-device profiling. The pinned clip set does not prove a dedicated Listen or shoulder RadioCall action; the importer reports those as missing rather than relabelling look_around or phone_call.
