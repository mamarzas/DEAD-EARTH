#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Imports the authored Caspian vessel GLB as a reusable art library.
    /// This tool intentionally never opens, modifies, or saves a gameplay scene.
    /// </summary>
    public static class CaspianVesselAssetPackBuilder
    {
        private const string SourceGlbPath =
            "Assets/ArtSource/RedBay/CaspianFishingVesselAssetFamily.glb";
        private const string OutputRoot =
            "Assets/Generated/CaspianVesselAssetFamily";
        private const string HeroPrefabRoot = OutputRoot + "/Prefabs/Hero";
        private const string PropPrefabRoot = OutputRoot + "/Prefabs/Props";

        private const string HeroSourceRoot = "ASSET_CaspianFishingVesselWreck";

        private static readonly string[] PropSourceRoots =
        {
            "ASSET_PROP_MarineDieselEngine",
            "ASSET_PROP_DeckWinchAssembly",
            "ASSET_PROP_NetDrumFrame",
            "ASSET_PROP_CaspianFishCrate",
            "ASSET_PROP_WeatheredMooringBuoy",
            "ASSET_PROP_HempRopeCoil",
            "ASSET_PROP_CaspianAnchorAndChain",
            "ASSET_PROP_OxideFuelDrum",
            "ASSET_PROP_TornFishingNetSection",
            "ASSET_PROP_DeckLadder",
            "ASSET_PROP_MooringCleat",
            "ASSET_PROP_DeckHatch",
            "ASSET_PROP_RubberHullFender",
            "ASSET_PROP_MarineLantern",
            "ASSET_PROP_WovenFishBasket",
            "ASSET_PROP_WreckedHullPlateSet",
            "ASSET_PROP_DeckSeat",
            "ASSET_PROP_CaspianNetFloatBundle"
        };

        [MenuItem("DEAD-EARTH/Production/Import Caspian Vessel Asset Family")]
        public static void ImportAndBuild()
        {
            if (!File.Exists(SourceGlbPath))
            {
                EditorUtility.DisplayDialog(
                    "Caspian Vessel GLB missing",
                    "Export the committed Caspian Vessel Asset Family GLB and copy it to:\n\n" +
                    SourceGlbPath +
                    "\n\nThe source is intentionally kept outside Resources.",
                    "OK");
                return;
            }

            EnsureFolder("Assets/ArtSource");
            EnsureFolder("Assets/ArtSource/RedBay");
            EnsureFolder("Assets/Generated");
            EnsureFolder(OutputRoot);
            EnsureFolder(OutputRoot + "/Prefabs");
            EnsureFolder(HeroPrefabRoot);
            EnsureFolder(PropPrefabRoot);

            AssetDatabase.ImportAsset(SourceGlbPath, ImportAssetOptions.ForceUpdate);
            GameObject imported = AssetDatabase.LoadAssetAtPath<GameObject>(SourceGlbPath);
            if (!imported)
            {
                EditorUtility.DisplayDialog(
                    "Caspian Vessel import not ready",
                    "glTFast did not expose a GameObject for the source GLB.\n" +
                    "Check package resolution and the import result in the Project window.",
                    "OK");
                return;
            }

            List<string> existing = FindExistingOutputs();
            bool overwrite = false;
            if (existing.Count > 0)
            {
                overwrite = EditorUtility.DisplayDialog(
                    "Rebuild Caspian Vessel prefabs?",
                    existing.Count + " generated prefab(s) already exist.\n" +
                    "Rebuilding replaces only this asset pack's generated prefab files. " +
                    "No gameplay scenes or mission data are touched.",
                    "Rebuild asset pack",
                    "Cancel");
                if (!overwrite) return;
            }

            Transform hero = FindDescendant(imported.transform, HeroSourceRoot);
            if (!hero)
                throw new InvalidOperationException("GLB is missing required source root: " + HeroSourceRoot);

            List<Transform> props = new List<Transform>(PropSourceRoots.Length);
            foreach (string rootName in PropSourceRoots)
            {
                Transform prop = FindDescendant(imported.transform, rootName);
                if (!prop)
                    throw new InvalidOperationException("GLB is missing required modular prop root: " + rootName);
                props.Add(prop);
            }

            int heroMeshes = BuildPrefab(
                hero,
                HeroPrefabRoot + "/DE_RB_CaspianFishingVesselWreck.prefab",
                isHero: true);

            int propMeshes = 0;
            for (int i = 0; i < props.Count; i++)
            {
                string sourceName = PropSourceRoots[i].Substring("ASSET_PROP_".Length);
                propMeshes += BuildPrefab(
                    props[i],
                    PropPrefabRoot + "/DE_RB_" + sourceName + ".prefab",
                    isHero: false);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log(
                "[Caspian Vessel Asset Family] Imported 1 hero vessel + " + props.Count +
                " standalone prop families. Mesh renderers: " + (heroMeshes + propMeshes) +
                ". No gameplay scenes or mission data were modified.");

            ValidateBuiltPack();
        }

        [MenuItem("DEAD-EARTH/Production/Validate Caspian Vessel Asset Family")]
        public static void ValidateBuiltPack()
        {
            int valid = 0;
            int missing = 0;
            int invalid = 0;
            ValidatePrefab(
                HeroPrefabRoot + "/DE_RB_CaspianFishingVesselWreck.prefab",
                isHero: true,
                ref valid,
                ref missing,
                ref invalid);

            foreach (string sourceName in PropSourceRoots)
            {
                string key = sourceName.Substring("ASSET_PROP_".Length);
                ValidatePrefab(
                    PropPrefabRoot + "/DE_RB_" + key + ".prefab",
                    isHero: false,
                    ref valid,
                    ref missing,
                    ref invalid);
            }

            if (missing == 0 && invalid == 0)
                Debug.Log(
                    "[Caspian Vessel Asset Family] VALIDATION PASS: " + valid +
                    " prefabs have mesh renderers, assigned materials, UV channels and " +
                    "their expected prefab-level collider setup. This is a structural " +
                    "check, not a visual, LOD, Android or runtime acceptance test.");
            else
                Debug.LogError(
                    "[Caspian Vessel Asset Family] VALIDATION FAIL: valid=" + valid +
                    ", missing=" + missing + ", invalid=" + invalid);
        }

        private static int BuildPrefab(Transform source, string path, bool isHero)
        {
            GameObject clone = UnityEngine.Object.Instantiate(source.gameObject);
            try
            {
                clone.name = isHero
                    ? "DE_RB_CaspianFishingVesselWreck"
                    : "DE_RB_" + source.name.Substring("ASSET_PROP_".Length);

                // The authoring scene lays prop roots out on a catalog grid. Reset only the
                // extracted root transform; child-local transforms remain intact.
                clone.transform.SetParent(null, true);
                clone.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                clone.transform.localScale = Vector3.one;

                Renderer[] renderers = clone.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                    throw new InvalidOperationException("No renderers found under " + source.name);

                int meshCount = 0;
                foreach (MeshFilter filter in clone.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!filter || !filter.sharedMesh) continue;
                    meshCount++;
                }

                if (meshCount == 0)
                    throw new InvalidOperationException("No mesh geometry found under " + source.name);

                PrepareRenderers(renderers);
                if (isHero)
                    AddHeroHullCollider(clone.transform);
                else
                    AddBoundsCollider(clone.transform, renderers);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(clone, path);
                if (!saved)
                    throw new InvalidOperationException("Unity failed to save prefab: " + path);
                return renderers.Length;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clone);
            }
        }

        private static void PrepareRenderers(Renderer[] renderers)
        {
            foreach (Renderer renderer in renderers)
            {
                if (!renderer) continue;
                renderer.receiveShadows = true;

                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (!material) continue;
                    material.enableInstancing = true;
                    EditorUtility.SetDirty(material);
                }
            }
        }

        private static void AddHeroHullCollider(Transform root)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            MeshFilter hull = null;
            foreach (MeshFilter filter in filters)
            {
                if (!filter || !filter.sharedMesh) continue;
                if (filter.gameObject.name.IndexOf("HULL_Continuous_Lofted_Steel_Shell",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hull = filter;
                    break;
                }
            }

            if (!hull)
                throw new InvalidOperationException(
                    "Hero vessel is missing the lofted hull mesh required for its static MeshCollider.");

            MeshCollider collider = hull.GetComponent<MeshCollider>();
            if (!collider) collider = hull.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = hull.sharedMesh;
            collider.convex = false;
        }

        private static void AddBoundsCollider(Transform root, Renderer[] renderers)
        {
            Bounds localBounds = CalculateLocalBounds(root, renderers);
            if (localBounds.size.x <= 0f || localBounds.size.y <= 0f || localBounds.size.z <= 0f)
                throw new InvalidOperationException("Could not calculate valid local bounds for " + root.name);

            BoxCollider collider = root.GetComponent<BoxCollider>();
            if (!collider) collider = root.gameObject.AddComponent<BoxCollider>();
            collider.center = localBounds.center;
            collider.size = localBounds.size;
        }

        private static Bounds CalculateLocalBounds(Transform root, Renderer[] renderers)
        {
            bool initialized = false;
            Bounds result = new Bounds(Vector3.zero, Vector3.zero);
            foreach (Renderer renderer in renderers)
            {
                if (!renderer) continue;
                Bounds world = renderer.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = new Vector3(
                        (corner & 1) == 0 ? world.min.x : world.max.x,
                        (corner & 2) == 0 ? world.min.y : world.max.y,
                        (corner & 4) == 0 ? world.min.z : world.max.z);
                    point = root.InverseTransformPoint(point);
                    if (!initialized)
                    {
                        result = new Bounds(point, Vector3.zero);
                        initialized = true;
                    }
                    else result.Encapsulate(point);
                }
            }

            return result;
        }

        private static void ValidatePrefab(
            string path,
            bool isHero,
            ref int valid,
            ref int missing,
            ref int invalid)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab)
            {
                Debug.LogError("[Caspian Vessel Asset Family] Missing prefab: " + path);
                missing++;
                return;
            }

            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            bool hasGeometry = false;
            bool uvReady = true;
            foreach (MeshFilter filter in filters)
            {
                if (!filter || !filter.sharedMesh) continue;
                hasGeometry = true;
                Vector2[] uv = filter.sharedMesh.uv;
                if (uv == null || uv.Length != filter.sharedMesh.vertexCount)
                    uvReady = false;
            }

            bool materialsAssigned = renderers.Length > 0;
            foreach (Renderer renderer in renderers)
            {
                if (!renderer) { materialsAssigned = false; continue; }
                Material[] materials = renderer.sharedMaterials;
                if (materials.Length == 0) materialsAssigned = false;
                foreach (Material material in materials)
                    if (!material) materialsAssigned = false;
            }

            bool colliderReady = isHero
                ? prefab.GetComponentInChildren<MeshCollider>(true) != null
                : prefab.GetComponent<BoxCollider>() != null;

            if (!hasGeometry || !uvReady || !materialsAssigned || !colliderReady)
            {
                Debug.LogError(
                    "[Caspian Vessel Asset Family] Invalid prefab: " + path +
                    " | geometry=" + hasGeometry +
                    " | UV=" + uvReady +
                    " | materials=" + materialsAssigned +
                    " | collider=" + colliderReady);
                invalid++;
                return;
            }

            Debug.Log(
                "[Caspian Vessel Asset Family] PASS: " + prefab.name +
                " | renderers=" + renderers.Length + " | meshes=" + filters.Length);
            valid++;
        }

        private static List<string> FindExistingOutputs()
        {
            List<string> existing = new List<string>();
            string hero = HeroPrefabRoot + "/DE_RB_CaspianFishingVesselWreck.prefab";
            if (File.Exists(hero)) existing.Add(hero);
            foreach (string sourceName in PropSourceRoots)
            {
                string key = sourceName.Substring("ASSET_PROP_".Length);
                string path = PropPrefabRoot + "/DE_RB_" + key + ".prefab";
                if (File.Exists(path)) existing.Add(path);
            }
            return existing;
        }

        private static Transform FindDescendant(Transform parent, string exactName)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
                if (child.name.Equals(exactName, StringComparison.Ordinal))
                    return child;
            return null;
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
