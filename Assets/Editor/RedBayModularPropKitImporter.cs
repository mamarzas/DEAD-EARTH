#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using DeadEarth.EditorTools;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Imports the 20 canonical Red Bay gameplay props from the v16 GLB as additive,
    /// per-prop candidate prefabs. It never edits scenes, Landing.json, existing props,
    /// Ajax, model payloads, save data or stable gameplay identifiers.
    /// </summary>
    public static class RedBayModularPropKitImporter
    {
        private const string SourcePath =
            "Assets/ArtSource/RedBay/Generated/DEAD_EARTH_RedBay_PropKit_v16.glb";
        private const string GeneratedRoot =
            "Assets/Generated/RedBayModularPropKitV16";
        private const string PrefabRoot = GeneratedRoot + "/Prefabs";

        private static readonly string[] PropRootNames =
        {
            "PROP_01_Ammo_Crate",
            "PROP_02_Field_Case",
            "PROP_03_Fuel_Drum",
            "PROP_04_Sandbag_Barricade",
            "PROP_05_Concrete_Barrier",
            "PROP_06_Razor_Wire_Fence",
            "PROP_07_Diesel_Generator",
            "PROP_08_Relay_Terminal",
            "PROP_09_Radio_Mast",
            "PROP_10_Water_Jerrycan",
            "PROP_11_Medical_Case",
            "PROP_12_Field_Stretcher",
            "PROP_13_Road_Flare",
            "PROP_14_Quarantine_Sign",
            "PROP_15_Evidence_Locker",
            "PROP_16_Coastal_Survey_Beacon",
            "PROP_17_EchoTrace_Field_Recorder",
            "PROP_18_Handheld_VHF_Radio",
            "PROP_19_Portable_Tripod_Searchlight",
            "PROP_20_Field_Map_Clipboard"
        };

        // Initial screen-relative thresholds. They are conservative authoring defaults,
        // not a substitute for profiling and tuning on the supported Android devices.
        private const float Lod0TransitionHeight = 0.28f;
        private const float Lod1TransitionHeight = 0.06f;

        private sealed class PrefabAudit
        {
            public int MeshCount;
            public int RendererCount;
            public int MaterialSlots;
            public int MissingMaterials;
            public int MissingUvs;
            public int MissingNormals;
            public long Triangles;
            public bool HasBounds;
            public Vector3 BoundsSize;
        }

        [MenuItem("DEAD-EARTH/Production/Import Red Bay Modular Prop Kit v16")]
        public static void ImportAll()
        {
            if (!TryLoadSource(out GameObject source)) return;

            var outputs = new List<string> { SourcePath, GeneratedRoot, PrefabRoot };
            foreach (string rootName in PropRootNames)
            {
                string prefabPath = PrefabRoot + "/" + rootName + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                    outputs.Add(prefabPath);
            }

            if (outputs.Count > 3 &&
                !EditorDestructiveOperationGuard.Confirm(
                    "Import missing Red Bay modular-prop candidates from the reviewed v16 GLB. Existing candidate prefabs are preserved; only missing prefabs are created. A failed structural audit removes only the candidate created by this import pass.",
                    outputs.ToArray()))
                return;

            EnsureFolder("Assets/Generated");
            EnsureFolder(GeneratedRoot);
            EnsureFolder(PrefabRoot);

            int created = 0;
            int preserved = 0;
            int failed = 0;

            foreach (string rootName in PropRootNames)
            {
                Transform sourceRoot = FindDescendant(source.transform, rootName);
                if (sourceRoot == null)
                {
                    Debug.LogError("[Red Bay Modular Props] GLB is missing required root: " + rootName);
                    failed++;
                    continue;
                }

                string prefabPath = PrefabRoot + "/" + rootName + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
                {
                    Debug.Log("[Red Bay Modular Props] Preserved existing prefab: " + prefabPath);
                    preserved++;
                    continue;
                }

                GameObject candidate = null;
                try
                {
                    candidate = UnityEngine.Object.Instantiate(sourceRoot.gameObject);
                    candidate.name = rootName;
                    candidate.transform.SetParent(null, true);
                    candidate.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                    if (!TryGetLodBranches(candidate.transform, rootName,
                            out Transform lod0Branch, out Transform lod1Branch,
                            out string lodError))
                        throw new InvalidOperationException(lodError);

                    Renderer[] lod0Renderers = GetValidRenderers(lod0Branch);
                    Renderer[] lod1Renderers = GetValidRenderers(lod1Branch);
                    if (lod0Renderers.Length == 0 || lod1Renderers.Length == 0)
                        throw new InvalidOperationException(
                            "Both LOD branches must contain renderers. LOD0=" +
                            lod0Renderers.Length + ", LOD1=" + lod1Renderers.Length);

                    LODGroup lodGroup = candidate.GetComponent<LODGroup>();
                    if (lodGroup == null) lodGroup = candidate.AddComponent<LODGroup>();
                    lodGroup.fadeMode = LODFadeMode.None;
                    lodGroup.animateCrossFading = false;
                    lodGroup.SetLODs(new[]
                    {
                        new LOD(Lod0TransitionHeight, lod0Renderers),
                        new LOD(Lod1TransitionHeight, lod1Renderers)
                    });
                    lodGroup.RecalculateBounds();

                    AddCoarseAuthoringCollider(candidate, lod0Renderers);

                    PrefabUtility.SaveAsPrefabAsset(candidate, prefabPath);
                    GameObject saved = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (saved == null)
                        throw new InvalidOperationException("Prefab save did not produce a loadable asset.");

                    PrefabAudit audit = Inspect(saved);
                    if (audit.MeshCount == 0 || audit.RendererCount == 0 ||
                        audit.MissingMaterials > 0 || audit.MissingUvs > 0 ||
                        audit.MissingNormals > 0 || !audit.HasBounds ||
                        saved.GetComponent<LODGroup>() == null ||
                        saved.GetComponent<BoxCollider>() == null)
                        throw new InvalidOperationException("Saved prefab failed structural audit.");

                    created++;
                    Debug.Log("[Red Bay Modular Props] CREATED " + rootName +
                              " | meshes=" + audit.MeshCount +
                              " | triangles=" + audit.Triangles +
                              " | LOD0 renderers=" + lod0Renderers.Length +
                              " | LOD1 renderers=" + lod1Renderers.Length +
                              " | collider=" + audit.BoundsSize.ToString("F3") +
                              " | path=" + prefabPath);
                }
                catch (Exception exception)
                {
                    failed++;
                    Debug.LogError("[Red Bay Modular Props] FAILED " + rootName + ": " + exception);
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
                        AssetDatabase.DeleteAsset(prefabPath);
                }
                finally
                {
                    if (candidate != null)
                        UnityEngine.Object.DestroyImmediate(candidate);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Debug.Log("[Red Bay Modular Props] Import pass complete. Created=" + created +
                      ", preserved=" + preserved + ", failed=" + failed +
                      ". Prefabs are additive candidates only; no mission placement or runtime model mapping was changed.");
        }

        [MenuItem("DEAD-EARTH/Production/Validate Red Bay Modular Prop Kit v16 Prefabs")]
        public static void ValidateAll()
        {
            int valid = 0;
            int missing = 0;
            int invalid = 0;

            foreach (string rootName in PropRootNames)
            {
                string path = PrefabRoot + "/" + rootName + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogError("[Red Bay Modular Props] MISSING " + path);
                    missing++;
                    continue;
                }

                PrefabAudit audit = Inspect(prefab);
                LODGroup lodGroup = prefab.GetComponent<LODGroup>();
                BoxCollider collider = prefab.GetComponent<BoxCollider>();
                LOD[] lods = lodGroup != null ? lodGroup.GetLODs() : Array.Empty<LOD>();

                bool validStructure =
                    audit.MeshCount > 0 &&
                    audit.RendererCount > 0 &&
                    audit.MissingMaterials == 0 &&
                    audit.MissingUvs == 0 &&
                    audit.MissingNormals == 0 &&
                    audit.HasBounds &&
                    lods.Length == 2 &&
                    lods[0].renderers != null && lods[0].renderers.Length > 0 &&
                    lods[1].renderers != null && lods[1].renderers.Length > 0 &&
                    collider != null &&
                    collider.size.x > 0f && collider.size.y > 0f && collider.size.z > 0f;

                if (validStructure)
                {
                    valid++;
                    Debug.Log("[Red Bay Modular Props] PASS " + rootName +
                              " | meshes=" + audit.MeshCount +
                              " | triangles=" + audit.Triangles +
                              " | renderers=" + audit.RendererCount +
                              " | LOD0=" + lods[0].renderers.Length +
                              " | LOD1=" + lods[1].renderers.Length +
                              " | materials=" + audit.MaterialSlots +
                              " | bounds=" + audit.BoundsSize.ToString("F3"));
                }
                else
                {
                    invalid++;
                    Debug.LogError("[Red Bay Modular Props] INVALID " + rootName +
                                   " | meshes=" + audit.MeshCount +
                                   " | renderers=" + audit.RendererCount +
                                   " | missingMaterials=" + audit.MissingMaterials +
                                   " | missingUVs=" + audit.MissingUvs +
                                   " | missingNormals=" + audit.MissingNormals +
                                   " | LODs=" + lods.Length +
                                   " | collider=" + (collider != null));
                }
            }

            if (missing == 0 && invalid == 0)
                Debug.Log("[Red Bay Modular Props] STRUCTURAL PASS: " + valid +
                          " prefabs. This does not certify collider gameplay fit, visual fidelity, lighting, NavMesh, runtime wiring or Android performance.");
            else
                Debug.LogError("[Red Bay Modular Props] STRUCTURAL FAIL: valid=" + valid +
                               ", missing=" + missing + ", invalid=" + invalid);
        }

        private static bool TryLoadSource(out GameObject source)
        {
            source = null;
            if (!File.Exists(SourcePath))
            {
                Debug.LogError("[Red Bay Modular Props] Place the downloaded v16 GLB at: " + SourcePath);
                EditorUtility.DisplayDialog("Red Bay Prop Kit source missing",
                    "Download the DEAD-EARTH Red Bay Prop Kit v16 GLB and place it at:\n\n" +
                    SourcePath + "\n\nThen run this command again.", "OK");
                return false;
            }

            AssetDatabase.ImportAsset(SourcePath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            if (source == null)
            {
                UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(SourcePath);
                List<string> types = new List<string>();
                foreach (UnityEngine.Object asset in assets)
                    types.Add(asset == null ? "<null>" : asset.GetType().FullName + " (" + asset.name + ")");

                Debug.LogError("[Red Bay Modular Props] glTFast did not expose a GameObject at " +
                               SourcePath + ". Imported sub-assets: " + string.Join(", ", types));
                return false;
            }
            return true;
        }

        private static bool TryGetLodBranches(
            Transform propRoot,
            string rootName,
            out Transform lod0,
            out Transform lod1,
            out string error)
        {
            lod0 = FindDescendant(propRoot, "LOD0_" + rootName);
            lod1 = FindDescendant(propRoot, "LOD1_" + rootName);
            error = null;

            if (lod0 == null || lod1 == null)
            {
                error = "Expected named LOD branches LOD0_" + rootName + " and LOD1_" +
                        rootName + ". Found LOD0=" + (lod0 != null) + ", LOD1=" + (lod1 != null);
                return false;
            }
            return true;
        }

        private static Renderer[] GetValidRenderers(Transform branch)
        {
            Renderer[] all = branch.GetComponentsInChildren<Renderer>(true);
            List<Renderer> valid = new List<Renderer>(all.Length);
            foreach (Renderer renderer in all)
            {
                if (renderer == null) continue;
                if (renderer is MeshRenderer)
                {
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (filter != null && filter.sharedMesh != null)
                        valid.Add(renderer);
                }
                else if (renderer is SkinnedMeshRenderer skin && skin.sharedMesh != null)
                {
                    valid.Add(renderer);
                }
            }
            return valid.ToArray();
        }

        private static void AddCoarseAuthoringCollider(GameObject root, Renderer[] lod0Renderers)
        {
            Bounds bounds = new Bounds();
            bool initialized = false;
            foreach (Renderer renderer in lod0Renderers)
            {
                if (renderer == null) continue;
                if (!initialized)
                {
                    bounds = renderer.bounds;
                    initialized = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            if (!initialized || bounds.size.sqrMagnitude <= 0.000001f)
                throw new InvalidOperationException("LOD0 did not provide usable bounds for a collider proxy.");

            BoxCollider collider = root.GetComponent<BoxCollider>();
            if (collider == null) collider = root.AddComponent<BoxCollider>();
            collider.center = root.transform.InverseTransformPoint(bounds.center);
            collider.size = bounds.size;
            collider.isTrigger = false;
        }

        private static PrefabAudit Inspect(GameObject root)
        {
            PrefabAudit audit = new PrefabAudit();
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            SkinnedMeshRenderer[] skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            audit.MeshCount = filters.Length + skins.Length;
            audit.RendererCount = renderers.Length;

            foreach (MeshFilter filter in filters)
                AuditMesh(filter.sharedMesh, filter.GetComponent<Renderer>(), audit);
            foreach (SkinnedMeshRenderer skin in skins)
                AuditMesh(skin.sharedMesh, skin, audit);

            Bounds bounds = new Bounds();
            bool initialized = false;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled) continue;
                if (!initialized)
                {
                    bounds = renderer.bounds;
                    initialized = true;
                }
                else bounds.Encapsulate(renderer.bounds);
            }

            audit.HasBounds = initialized && bounds.size.sqrMagnitude > 0.000001f;
            audit.BoundsSize = audit.HasBounds ? bounds.size : Vector3.zero;
            return audit;
        }

        private static void AuditMesh(Mesh mesh, Renderer renderer, PrefabAudit audit)
        {
            if (mesh == null) return;
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                audit.Triangles += (long)(mesh.GetIndexCount(submesh) / 3);

            if (mesh.uv == null || mesh.uv.Length != mesh.vertexCount) audit.MissingUvs++;
            if (mesh.normals == null || mesh.normals.Length != mesh.vertexCount) audit.MissingNormals++;

            if (renderer == null) return;
            Material[] materials = renderer.sharedMaterials;
            audit.MaterialSlots += materials.Length;
            foreach (Material material in materials)
                if (material == null) audit.MissingMaterials++;
        }

        private static Transform FindDescendant(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDescendant(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(folder))
                throw new InvalidOperationException("Cannot create AssetDatabase folder: " + path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
