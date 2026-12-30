# Quarantine Docks Encounter Lab — Unity generation and acceptance

**Canonical target:** Unity 6000.7.1f1 / standalone Linux smoke player / Android project  
**Campaign boundary:** isolated scene only; never added to Editor Build Settings or the campaign mission catalog.

## Why this pipeline exists

The source builder can author static collision and bake a NavMesh, but a Unity scene and NavMeshData asset must be produced by the pinned Unity Editor. A C# syntax parse or source-only test is not a substitute for that operation.

The dedicated workflow is deliberately manual, feature-branch-only and create-only. It requires a repository Unity license secret, two explicit command-line authorization flags, and a fresh branch on which the generated scene and NavMesh do not already exist. It refuses to overwrite either output.

## What Unity actually validates

1. Opens the canonical visual blockout and hashes it before and after the operation.
2. Adds only missing static MeshColliders under the canonical blockout root.
3. Collects physics-collider NavMesh sources and bakes the 0.35 m radius / 1.87 m height humanoid agent using a 0.10 m voxel size and 128-voxel tile size.
4. Activates the candidate NavMesh temporarily and validates non-empty triangulation.
5. Parses the canonical scenario JSON and proves complete NavMesh paths for insertion → relay → detainee → extraction plus every hostile patrol route.
6. Saves the isolated scene and NavMeshData with Unity-generated metadata sidecars, reopens the serialized scene, and verifies that the root component references the saved NavMeshData.
7. Proves that the source blockout SHA-256 and Editor Build Settings signature are unchanged and that the Encounter Lab remains outside Build Settings.
8. Builds a standalone Linux player containing only the Encounter Lab scene; the workflow launches it headlessly and checks the real runtime initialization log.
9. Runs the full Unity EditMode/PlayMode test suites before committing any generated outputs.

## Asset-reference promotion policy

The workflow parses all Unity GUID references in the generated scene and NavMeshData. Every non-built-in GUID must resolve to an existing, Git-tracked asset. It stages only Unity-generated metadata sidecars referenced by those two generated outputs. It never imports, stages or promotes a new model, texture, source package or other binary payload. Unreferenced metadata files generated during Unity's project import remain unstaged for separate forensic review.

## Required GitHub Actions secrets

- UNITY_EMAIL
- UNITY_PASSWORD
- Either UNITY_LICENSE (Unity Personal license file content) or UNITY_SERIAL (Pro/Plus activation serial)

Never commit a license file, password, serial, token, Unity cache, Library or Temp data.

## Dispatch procedure

1. Create a fresh feature branch from the latest main; the outputs must not already exist.
2. Configure the Unity secrets under repository Settings → Secrets and variables → Actions.
3. Run **Quarantine Docks Encounter Lab Generation** with confirm_generation=true on that feature branch.
4. Review the Actions artifact and generated PR diff. The workflow commits only the scene, baked NavMesh and directly referenced Unity-generated dependency metadata sidecars.

A successful workflow proves the Editor-generated scene, baked NavMesh, isolated Linux player build, headless runtime initialization and the Unity test suite. It still does not prove Android IL2CPP, target-device frame-time, thermal, memory or touch-input acceptance; those remain separate device gates.
