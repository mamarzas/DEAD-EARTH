#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Imports the authored Caspian fishing-vessel GLB and extracts named reusable
    /// modules into prefabs. This editor tool never opens or saves mission scenes.
    /// </summary>
    public static class RedBayCaspianVesselImporter
    {
        private const string SourceFolder = "Assets/ArtSource/RedBay/CaspianVessel";
        private const string SourcePath = SourceFolder + "/DE_RB_CaspianFishingSkiff_R02.glb";
        private const string OutputRoot = "Assets/Generated/RedBayCaspianVessel";
        private const string PrefabRoot = OutputRoot + "/Prefabs";
        private const string HeroPrefabPath = PrefabRoot + "/DE_RB_CaspianFishingSkiff_R02.prefab";

        private static readonly string[] ModuleRoots =
        {
            "PROP_RB_FishCrate_Stackable_A",
            "PROP_RB_FishCrate_Stackable_B",
            "PROP_RB_Hemp_Rope_Coil_Heavy",
            "PROP_RB_Oxide_FuelDrum_200L",
            "PROP_RB_Weathered_Mooring_Buoy",
            "PROP_RB_Admiralty_Anchor_Heavy",
            "PROP_RB_Lifebuoy_Safety_Ring",
            "PROP_RB_Trawl_Net_Panel_Modular",
            "MODULE_RB_Marine_Diesel_Detailed_Inline4",
            "MODULE_RB_Wheelhouse_Helm_Station",
            "PROP_RB_Marine_Searchlight_Deck",
            "MODULE_RB_Hull_Repair_Plates_And_Scupper_Details",
            "PROP_RB_Transom_Boarding_Ladder"
        };

        [MenuItem("DEAD-EARTH/Production/Import Caspian Fishing Vessel GLB...")]
        public static void ImportGlbAndBuildPrefabs()
        {
            string selected = EditorUtility.OpenFilePanel(
                "Select exported DEAD-EARTH Caspian Vessel GLB", "", "glb");
            if (string.IsNullOrEmpty(selected))
                return;

            EnsureFolder(SourceFolder);
            string destination = AbsoluteAssetPath(SourcePath);
            if (!string.Equals(Path.GetFullPath(selected), Path.GetFullPath(destination),
                    StringComparison.OrdinalIgnoreCase))
                File.Copy(selected, destination, true);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(SourcePath, ImportAssetOptions.ForceSynchronousImport);
            BuildPrefabs(false);
        }

        [MenuItem("DEAD-EARTH/Production/Rebuild Caspian Vessel Prefabs (Overwrite Generated Outputs)")]
        public static void RebuildGeneratedPrefabs()
        {
            if (!File.Exists(AbsoluteAssetPath(SourcePath)))
            {
                EditorUtility.DisplayDialog("Caspian Vessel Source Missing",
                    "Copy the exported GLB to " + SourcePath + " or use the Import GLB menu first.", "OK");
                return;
            }

            bool confirmed = EditorUtility.DisplayDialog(
                "Rebuild Generated Caspian Vessel Prefabs",
                "This replaces only generated prefabs in " + PrefabRoot +
                ". The source GLB and all mission scenes remain untouched. Continue?",
                "Rebuild", "Cancel");
            if (confirmed)
                BuildPrefabs(true);
        }

        [MenuItem("DEAD-EARTH/Production/Validate Caspian Vessel Prefabs")]
        public static void ValidatePrefabs()
        {
            int valid = 0, missing = 0, invalid = 0;
            GameObject hero = AssetDatabase.LoadAssetAtPath<GameObject>(HeroPrefabPath);
            if (!hero)
            {
                Debug.LogError("[Caspian Vessel] Missing hero prefab: " + HeroPrefabPath);
                missing++;
            }
            else
            {
                int count = hero.GetComponentsInChildren<Renderer>(true).Length;
                if (count == 0) { Debug.LogError("[Caspian Vessel] Hero prefab has no renderers."); invalid++; }
                else { Debug.Log("[Caspian Vessel] PASS hero | renderers=" + count); valid++; }
            }

            foreach (string module in ModuleRoots)
            {
                string path = ModulePrefabPath(module);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) { Debug.LogError("[Caspian Vessel] Missing module: " + path); missing++; continue; }

                Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
                BoxCollider collider = prefab.GetComponent<BoxCollider>();
                bool materialsAssigned = true;
                foreach (Renderer renderer in renderers)
                    foreach (Material material in renderer.sharedMaterials)
                        if (!material) materialsAssigned = false;

                if (renderers.Length == 0 || !collider ||
                    collider.size.x <= 0f || collider.size.y <= 0f || collider.size.z <= 0f ||
                    !materialsAssigned)
                {
                    Debug.LogError("[Caspian Vessel] Invalid extracted module: " + module);
                    invalid++;
                    continue;
                }

                Debug.Log("[Caspian Vessel] PASS " + module + " | renderers=" + renderers.Length +
                          " | bounds=" + collider.size);
                valid++;
            }

            if (missing == 0 && invalid == 0)
                Debug.Log("[Caspian Vessel] VALIDATION PASS: " + valid +
                          " prefabs verified. This is a structure check only; visual QA, LOD authoring, " +
                          "collider review and Android profiling remain required.");
            else
                Debug.LogError("[Caspian Vessel] VALIDATION FAIL: valid=" + valid +
                               ", missing=" + missing + ", invalid=" + invalid);
        }

        private static void BuildPrefabs(bool overwrite)
        {
            EnsureFolder("Assets/Generated");
            EnsureFolder(OutputRoot);
            EnsureFolder(PrefabRoot);

            GameObject imported = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            if (!imported)
            {
                UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(SourcePath);
                foreach (UnityEngine.Object candidate in all)
                {
                    imported = candidate as GameObject;
                    if (imported) break;
                }
            }

            if (!imported)
                throw new InvalidOperationException(
                    "glTFast did not expose a GameObject asset for " + SourcePath +
                    ". Check the GLB import result and Unity Console.");

            GameObject instance = UnityEngine.Object.Instantiate(imported);
            instance.name = "DE_RB_CaspianFishingSkiff_R02";
            try
            {
                ConfigureRenderers(instance);
                if (overwrite || !AssetDatabase.LoadAssetAtPath<GameObject>(HeroPrefabPath))
                    SavePrefab(instance, HeroPrefabPath);

                int built = 0, preserved = 0;
                foreach (string moduleName in ModuleRoots)
                {
                    string path = ModulePrefabPath(moduleName);
                    if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(path))
                    {
                        preserved++;
                        continue;
                    }

                    Transform sourceNode = FindDescendant(instance.transform, moduleName);
                    if (!sourceNode)
                        throw new InvalidOperationException(
                            "The GLB is missing required modular root '" + moduleName +
                            "'. Export the latest revision 2 scene and retry.");

                    GameObject module = UnityEngine.Object.Instantiate(sourceNode.gameObject);
                    module.name = PrefabName(moduleName);
                    try
                    {
                        module.transform.SetParent(null, true);
                        ConfigureRenderers(module);
                        AddCenteredBoundsCollider(module);
                        SavePrefab(module, path);
                        built++;
                    }
                    finally { UnityEngine.Object.DestroyImmediate(module); }
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("[Caspian Vessel] Import complete. Hero: " + HeroPrefabPath +
                          " | new modules=" + built + " | preserved=" + preserved +
                          " | module catalog=" + ModuleRoots.Length +
                          ". No mission scene or gameplay system was modified.");
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        private static void ConfigureRenderers(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                if (!renderer) continue;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;

                foreach (Material material in renderer.sharedMaterials)
                    if (material) material.enableInstancing = true;

                GameObjectUtility.SetStaticEditorFlags(
                    renderer.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }
        }

        private static void AddCenteredBoundsCollider(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException("No renderers in module " + root.name);

            Bounds worldBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                worldBounds.Encapsulate(renderers[i].bounds);

            // Rebase the standalone prefab to its visual center while preserving child world positions.
            Vector3 center = worldBounds.center;
            root.transform.position = center;
            Transform[] children = new Transform[root.transform.childCount];
            for (int i = 0; i < children.Length; i++)
                children[i] = root.transform.GetChild(i);
            foreach (Transform child in children)
                child.position -= center;

            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            BoxCollider collider = root.GetComponent<BoxCollider>();
            if (!collider) collider = root.AddComponent<BoxCollider>();
            collider.center = root.transform.InverseTransformPoint(worldBounds.center);
            collider.size = worldBounds.size * 1.02f;
            collider.isTrigger = false;
        }

        private static Transform FindDescendant(Transform parent, string exactName)
        {
            if (parent.name == exactName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindDescendant(parent.GetChild(i), exactName);
                if (found) return found;
            }
            return null;
        }

        private static string ModulePrefabPath(string module)
        {
            return PrefabRoot + "/" + PrefabName(module) + ".prefab";
        }

        private static string PrefabName(string module)
        {
            string shortName = module.Replace("PROP_RB_", "").Replace("MODULE_RB_", "");
            return "DE_RB_" + shortName + "_R02";
        }

        private static void SavePrefab(GameObject root, string path)
        {
            string directory = Path.GetDirectoryName(path).Replace("\\", "/");
            EnsureFolder(directory);
            if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidOperationException("Unity failed to save prefab: " + path);
        }

        private static string AbsoluteAssetPath(string assetPath)
        {
            return Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length));
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
#endif
