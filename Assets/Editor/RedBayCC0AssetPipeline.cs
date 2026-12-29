#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Imports pinned CC0 source GLBs, builds native Unity LOD prefabs and installs
    /// deterministic visual-only dressing into the canonical Red Bay world.
    /// Source models never enter Resources and never own gameplay collision.
    /// </summary>
    public static class RedBayCC0AssetPipeline
    {
        private const string RegistryPath = "Documentation/Production/REDBAY_CC0_CANDIDATES_2026-12-30.json";
        private const string PlacementPath = "Documentation/Production/REDBAY_CC0_PLACEMENTS_V1.json";
        private const string SourcePrefix = "Assets/ArtSource/RedBay/CC0/";
        private const string GeneratedRoot = "Assets/Generated/RedBayCC0";
        private const string PrefabRoot = GeneratedRoot + "/Prefabs";
        private const string DressingRootName = "RED BAY | CC0 Supplemental Assets";

        [Serializable] private sealed class RegistryDocument { public int schemaVersion; public Candidate[] assets; }
        [Serializable] private sealed class Candidate
        {
            public string id;
            public string name;
            public string format;
            public string status;
            public bool downloaded;
            public bool imported;
            public bool runtimePromotionAllowed;
            public string integrationTarget;
            public LicenseRecord license;
            public LodRecord[] lods;
            public IntegrityRecord sourceIntegrity;
        }
        [Serializable] private sealed class LicenseRecord { public string spdx; }
        [Serializable] private sealed class IntegrityRecord { public DownloadRecord[] downloadFiles; }
        [Serializable] private sealed class LodRecord { public int level; public int bytes; public int triangles; public string sha256; }
        [Serializable] private sealed class DownloadRecord { public int lod; public int bytes; public string sha256; public string url; }

        [Serializable] private sealed class PlacementDocument
        {
            public int schemaVersion;
            public PlacementConstraints constraints;
            public PlacementGroup[] placementSets;
            public ReviewRecord[] reviewOnly;
            public int expectedWorldInstances;
            public float minimumSupplementalInstanceSpacingM;
        }
        [Serializable] private sealed class PlacementConstraints
        {
            public WorldBounds bounds;
            public RouteExclusion[] routes;
            public PoiExclusion[] pointsOfInterest;
        }
        [Serializable] private sealed class WorldBounds { public float minX, maxX, minZ, maxZ; }
        [Serializable] private sealed class RouteExclusion { public string id; public float clearanceM; public Point2[] points; }
        [Serializable] private sealed class Point2 { public float x, z; }
        [Serializable] private sealed class PoiExclusion { public string id; public float x, z, radiusM; }
        [Serializable] private sealed class PlacementGroup
        {
            public string assetId;
            public string role;
            public float minRiverDistanceM;
            public float minExistingTreeClearanceM;
            public float minPoiClearanceM;
            public int count;
            public Placement[] placements;
        }
        [Serializable] private sealed class Placement { public float x, z, yaw, scale; }
        [Serializable] private sealed class ReviewRecord { public string assetId; public string reason; }
        private sealed class InstallPlan
        {
            public Candidate candidate;
            public PlacementGroup group;
            public Placement placement;
            public GameObject prefab;
            public bool adjusted;
        }

        [MenuItem("DEAD-EARTH/Production/Verify + Build CC0 Asset Prefabs")]
        public static void VerifyAndBuildMenu()
        {
            int prefabs = EnsurePrefabsBuilt();
            Debug.Log("[Red Bay CC0] Source SHA-256 verified; " + prefabs +
                " native three-LOD prefabs built. The map is not modified by this command.");
        }

        /// <summary>
        /// Fail-closed preflight; call before destroying/replacing any existing world.
        /// Validates all nine model families (27 source files), imports them through
        /// glTFast, and creates native prefabs with three LODs plus a cull tail.
        /// </summary>
        public static int EnsurePrefabsBuilt()
        {
            RegistryDocument registry = LoadRegistry();
            PlacementDocument placementSpec = LoadPlacements();
            var requiredIds = new HashSet<string>();
            foreach (PlacementGroup group in placementSpec.placementSets)
                requiredIds.Add(group.assetId);
            foreach (ReviewRecord review in placementSpec.reviewOnly)
                requiredIds.Add(review.assetId);

            EnsureFolder("Assets/Generated");
            EnsureFolder(GeneratedRoot);
            EnsureFolder(PrefabRoot);

            int built = 0;
            foreach (Candidate candidate in registry.assets)
            {
                if (candidate.format != "GLB" || !requiredIds.Contains(candidate.id))
                    continue;

                ValidateAndImportSource(candidate);
                BuildLodPrefab(candidate);
                built++;
            }

            foreach (string assetId in requiredIds)
            {
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(assetId)))
                    throw new InvalidOperationException("CC0 LOD prefab is missing after generation: " + assetId);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (built != requiredIds.Count)
                throw new InvalidOperationException("CC0 pipeline built " + built + "/" + requiredIds.Count +
                    " model families. The placement specification and source registry do not agree.");
            return built;
        }

        /// <summary>
        /// Installs the 35 authored source-model instances after the terrain, routes,
        /// ecology and landmarks have been generated, but before navigation is baked.
        /// The objects are visual-only: no colliders, gameplay scripts or NavMesh sources.
        /// </summary>
        public static int InstallIntoWorld(Transform worldRoot, Terrain terrain)
        {
            if (!worldRoot) throw new ArgumentNullException(nameof(worldRoot));
            if (!terrain || !terrain.terrainData)
                throw new ArgumentException("Canonical Red Bay TerrainData is required.", nameof(terrain));

            RegistryDocument registry = LoadRegistry();
            PlacementDocument spec = LoadPlacements();
            var candidateById = new Dictionary<string, Candidate>(StringComparer.Ordinal);
            foreach (Candidate candidate in registry.assets)
                candidateById.Add(candidate.id, candidate);

            int expected = 0;
            var plan = new List<InstallPlan>();
            foreach (PlacementGroup group in spec.placementSets)
            {
                if (!candidateById.ContainsKey(group.assetId))
                    throw new InvalidOperationException("Unknown CC0 placement asset: " + group.assetId);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(group.assetId));
                if (!prefab)
                    throw new InvalidOperationException("Native LOD prefab is missing: " + group.assetId);

                expected += group.placements == null ? 0 : group.placements.Length;
                foreach (Placement sourcePlacement in group.placements)
                {
                    Placement resolved;
                    if (!TryResolvePlacement(spec.constraints, group, sourcePlacement, terrain,
                        plan, spec.minimumSupplementalInstanceSpacingM, out resolved))
                        throw new InvalidOperationException("No route/POI/channel/tree-clear location was found within 8 m of " +
                            group.assetId + " at (" + sourcePlacement.x.ToString("F1") + ", " +
                            sourcePlacement.z.ToString("F1") + ").");
                    plan.Add(new InstallPlan
                    {
                        candidate = candidateById[group.assetId],
                        group = group,
                        placement = resolved,
                        prefab = prefab,
                        adjusted = Mathf.Abs(resolved.x - sourcePlacement.x) > 0.01f ||
                            Mathf.Abs(resolved.z - sourcePlacement.z) > 0.01f
                    });
                }
            }
            if (expected != spec.expectedWorldInstances || plan.Count != expected)
                throw new InvalidOperationException("CC0 placement count mismatch: " + plan.Count +
                    " planned, expected " + spec.expectedWorldInstances + ".");

            // All geometry, route, POI, channel, slope, existing-tree and peer spacing
            // checks finish before any previously-installed CC0 scene root is replaced.
            Transform oldRoot = worldRoot.Find(DressingRootName);
            if (oldRoot)
            {
                LODGroup[] oldGroups = oldRoot.GetComponentsInChildren<LODGroup>(true);
                Collider[] oldColliders = oldRoot.GetComponentsInChildren<Collider>(true);
                if (oldRoot.childCount != expected || oldGroups.Length != expected || oldColliders.Length != 0)
                    throw new InvalidOperationException(
                        "Refusing to replace unrecognized or manually-edited content named " + DressingRootName);
                UnityEngine.Object.DestroyImmediate(oldRoot.gameObject);
            }

            GameObject dressingRoot = new GameObject(DressingRootName);
            dressingRoot.transform.SetParent(worldRoot, false);

            int placed = 0;
            int adjusted = 0;
            foreach (InstallPlan entry in plan)
            {
                Placement item = entry.placement;
                if (entry.adjusted) adjusted++;

                GameObject instance = PrefabUtility.InstantiatePrefab(
                    entry.prefab, worldRoot.gameObject.scene) as GameObject;
                if (!instance)
                    throw new InvalidOperationException("Unity could not instantiate source prefab: " + entry.group.assetId);

                instance.name = entry.candidate.name + " | CC0 | " + entry.group.role + " | " + (placed + 1).ToString("00");
                instance.transform.SetParent(dressingRoot.transform, false);
                instance.transform.localPosition = new Vector3(item.x, 0f, item.z);
                instance.transform.localScale = Vector3.one * item.scale;

                Vector3 worldGround = worldRoot.TransformPoint(new Vector3(item.x, 0f, item.z));
                float u, v;
                GetTerrainUv(terrain, worldGround, out u, out v);
                Vector3 localNormal = terrain.terrainData.GetInterpolatedNormal(u, v);
                Vector3 worldNormal = terrain.transform.TransformDirection(localNormal).normalized;
                bool keepWorldUpright = entry.group.role.Contains("canopy") ||
                    entry.group.role.Contains("beached") || entry.group.role.Contains("fishing_gear");
                Quaternion surfaceFrame = keepWorldUpright
                    ? Quaternion.identity
                    : Quaternion.FromToRotation(Vector3.up, worldNormal);
                instance.transform.rotation = surfaceFrame * Quaternion.Euler(0f, item.yaw, 0f);

                if (instance.GetComponentsInChildren<Collider>(true).Length != 0)
                    throw new InvalidOperationException("Visual-only CC0 source unexpectedly contains colliders: " + entry.group.assetId);

                Bounds bounds = CalculateRendererBounds(instance);
                if (bounds.size.sqrMagnitude < 0.0001f)
                    throw new InvalidOperationException("Imported asset has no valid renderer bounds: " + entry.group.assetId);
                float terrainY = terrain.SampleHeight(worldGround) + terrain.transform.position.y;
                Vector3 corrected = instance.transform.position;
                corrected.y += terrainY - bounds.min.y;
                instance.transform.position = corrected;

                StaticEditorFlags flags = StaticEditorFlags.OccludeeStatic;
                if (entry.group.role.Contains("outer_bank") || entry.group.role.Contains("transition") ||
                    entry.group.role.Contains("beached") || entry.group.role.Contains("fishing_gear"))
                    flags |= StaticEditorFlags.BatchingStatic;
                GameObjectUtility.SetStaticEditorFlags(instance, flags);

                placed++;
            }

            if (placed != expected)
                throw new InvalidOperationException("Only " + placed + "/" + expected + " CC0 source models were placed.");
            EditorSceneManager.MarkSceneDirty(worldRoot.gameObject.scene);
            Debug.Log("[Red Bay CC0] Installed " + placed +
                " static, collider-free supplementary assets (" + adjusted +
                " locally offset to avoid existing Terrain trees); mission anchors and navigation inputs were not modified.");
            return placed;
        }

        private static bool TryResolvePlacement(
            PlacementConstraints constraints, PlacementGroup group, Placement source,
            Terrain terrain, List<InstallPlan> planned, float peerSpacing, out Placement resolved)
        {
            Placement exact = new Placement
            {
                x = source.x, z = source.z, yaw = source.yaw, scale = source.scale
            };
            if (IsCandidateValid(constraints, group, exact, terrain, planned, peerSpacing))
            {
                resolved = exact;
                return true;
            }

            const float maximumOffsetMeters = 8f;
            const float radialStepMeters = 0.5f;
            const int angularSamples = 24;
            const float goldenAngle = 2.39996323f;
            for (float radius = radialStepMeters; radius <= maximumOffsetMeters; radius += radialStepMeters)
            {
                for (int sample = 0; sample < angularSamples; sample++)
                {
                    float angle = sample * goldenAngle;
                    Placement candidate = new Placement
                    {
                        x = source.x + Mathf.Cos(angle) * radius,
                        z = source.z + Mathf.Sin(angle) * radius,
                        yaw = source.yaw,
                        scale = source.scale
                    };
                    if (!IsCandidateValid(constraints, group, candidate, terrain, planned, peerSpacing))
                        continue;
                    resolved = candidate;
                    return true;
                }
            }
            resolved = null;
            return false;
        }

        private static bool IsCandidateValid(
            PlacementConstraints constraints, PlacementGroup group, Placement placement,
            Terrain terrain, List<InstallPlan> planned, float peerSpacing)
        {
            try
            {
                ValidatePlacement(constraints, group, placement, terrain);
                if (peerSpacing > 0f)
                {
                    Vector2 point = new Vector2(placement.x, placement.z);
                    foreach (InstallPlan existing in planned)
                    {
                        Vector2 other = new Vector2(existing.placement.x, existing.placement.z);
                        if (Vector2.Distance(point, other) < peerSpacing)
                            return false;
                    }
                }
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static void ValidateAndImportSource(Candidate candidate)
        {
            if (candidate.license == null || candidate.license.spdx != "CC0-1.0")
                throw new InvalidOperationException("A non-CC0 source reached the Red Bay importer: " + candidate.id);
            if (candidate.status != "DOWNLOADED_SHA256_VERIFIED" || !candidate.downloaded ||
                candidate.imported || candidate.runtimePromotionAllowed)
                throw new InvalidOperationException("Source is not in the verified/not-yet-promoted lifecycle state: " + candidate.id);
            if (candidate.lods == null || candidate.lods.Length != 3 ||
                candidate.sourceIntegrity == null || candidate.sourceIntegrity.downloadFiles == null ||
                candidate.sourceIntegrity.downloadFiles.Length != 3)
                throw new InvalidOperationException("Expected pinned LOD0/LOD1/LOD2 source inventory: " + candidate.id);
            if (string.IsNullOrEmpty(candidate.integrationTarget) ||
                !candidate.integrationTarget.StartsWith(SourcePrefix, StringComparison.Ordinal) ||
                candidate.integrationTarget.Contains(".."))
                throw new InvalidOperationException("Unsafe CC0 import target: " + candidate.integrationTarget);

            foreach (DownloadRecord source in candidate.sourceIntegrity.downloadFiles)
            {
                LodRecord lod = Array.Find(candidate.lods, item => item.level == source.lod);
                if (lod == null || lod.bytes != source.bytes || !string.Equals(
                    lod.sha256, source.sha256, StringComparison.Ordinal))
                    throw new InvalidOperationException("Pinned source LOD metadata mismatch: " + candidate.id);

                string path = candidate.integrationTarget.TrimEnd('/') + "/LOD" + source.lod + ".glb";
                string absolute = Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));
                var file = new FileInfo(absolute);
                if (!file.Exists || file.Length != source.bytes)
                    throw new FileNotFoundException("Missing or incorrectly-sized verified source model: " + path, absolute);
                string actualSha = ComputeSha256(absolute);
                if (!string.Equals(actualSha, source.sha256, StringComparison.Ordinal))
                    throw new InvalidDataException("Source GLB SHA-256 changed after ingest: " + path);

                AssetDatabase.ImportAsset(path,
                    ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!model)
                    throw new InvalidOperationException(
                        "glTFast did not expose a GameObject for " + path +
                        ". Verify com.unity.cloud.gltfast and meshopt.decompress package import.");
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                    throw new InvalidOperationException("Imported GLB has no renderers: " + path);
                if (model.GetComponentsInChildren<Collider>(true).Length != 0)
                    throw new InvalidOperationException("Source GLB must remain visual-only and collider-free: " + path);
                foreach (Renderer renderer in renderers)
                {
                    if (renderer.sharedMaterials == null || renderer.sharedMaterials.Length == 0)
                        throw new InvalidOperationException("Imported renderer has no material slots: " + path);
                    foreach (Material material in renderer.sharedMaterials)
                        if (!material)
                            throw new InvalidOperationException("Imported renderer contains a null material: " + path);
                }
            }
        }

        private static void BuildLodPrefab(Candidate candidate)
        {
            string path = PrefabPath(candidate.id);
            // SaveAsPrefabAsset overwrites an existing generated prefab in place and preserves
            // its asset GUID. Never delete the old prefab first: an open Chapter01 scene may
            // still reference it if a later build step fails.

            GameObject root = new GameObject(candidate.name + " | verified CC0 LOD prefab");
            try
            {
                var lods = new LOD[4];
                Bounds referenceBounds = new Bounds();
                for (int i = 0; i < 3; i++)
                {
                    LodRecord sourceLod = Array.Find(candidate.lods, item => item.level == i);
                    if (sourceLod == null)
                        throw new InvalidOperationException("Missing LOD" + i + " in " + candidate.id);
                    string sourcePath = candidate.integrationTarget.TrimEnd('/') + "/LOD" + i + ".glb";
                    GameObject sourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                    if (!sourcePrefab)
                        throw new InvalidOperationException("glTFast source prefab unavailable: " + sourcePath);

                    GameObject child = PrefabUtility.InstantiatePrefab(sourcePrefab,
                        SceneManager.GetActiveScene()) as GameObject;
                    if (!child)
                        throw new InvalidOperationException("Cannot instantiate imported LOD source: " + sourcePath);
                    child.name = "LOD" + i.ToString();
                    child.transform.SetParent(root.transform, false);
                    child.transform.localPosition = Vector3.zero;
                    child.transform.localRotation = Quaternion.identity;
                    child.transform.localScale = Vector3.one;

                    Renderer[] renderers = child.GetComponentsInChildren<Renderer>(true);
                    Bounds bounds = CalculateRendererBounds(child);
                    if (renderers.Length == 0 || bounds.size.sqrMagnitude < 0.0001f)
                        throw new InvalidOperationException("Invalid LOD source geometry: " + sourcePath);
                    if (i == 0) referenceBounds = bounds;
                    else ValidateLodBounds(candidate.id, i, referenceBounds, bounds);

                    float threshold = GetLodScreenHeight(candidate.id, i);
                    lods[i] = new LOD(threshold, renderers);
                }

                // An explicit no-renderer tail culls the object beyond this screen height.
                lods[3] = new LOD(0.004f, new Renderer[0]);
                LODGroup group = root.AddComponent<LODGroup>();
                group.fadeMode = LODFadeMode.CrossFade;
                group.animateCrossFading = true;
                group.fadeTransitionWidth = 0.14f;
                group.SetLODs(lods);
                group.RecalculateBounds();

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                if (!saved || !saved.GetComponent<LODGroup>())
                    throw new InvalidOperationException("Unity failed to save a valid LOD prefab: " + path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ValidatePlacement(
            PlacementConstraints constraints, PlacementGroup group, Placement placement, Terrain terrain)
        {
            WorldBounds bounds = constraints.bounds;
            if (placement.x < bounds.minX || placement.x > bounds.maxX ||
                placement.z < bounds.minZ || placement.z > bounds.maxZ)
                throw new InvalidOperationException("Placement leaves world bounds: " + group.assetId);
            if (placement.scale < 0.5f || placement.scale > 1.5f)
                throw new InvalidOperationException("Unbounded source scale: " + group.assetId);

            foreach (RouteExclusion route in constraints.routes)
            {
                float distance = DistanceToPolyline(placement, route.points);
                if (distance < route.clearanceM)
                    throw new InvalidOperationException(group.assetId + " enters route clearance " +
                        route.id + " (" + distance.ToString("F2") + "m).");
            }
            foreach (PoiExclusion poi in constraints.pointsOfInterest)
            {
                float clearance = Vector2.Distance(
                    new Vector2(placement.x, placement.z), new Vector2(poi.x, poi.z)) - poi.radiusM;
                if (clearance < group.minPoiClearanceM)
                    throw new InvalidOperationException(group.assetId + " enters POI buffer " + poi.id +
                        " (" + clearance.ToString("F2") + "m).");
            }

            if (group.minRiverDistanceM > 0f)
            {
                float riverDistance = Mathf.Abs(placement.x - RiverCenterX(placement.z));
                if (riverDistance < group.minRiverDistanceM)
                    throw new InvalidOperationException(group.assetId + " enters active-channel envelope (" +
                        riverDistance.ToString("F2") + "m).");
            }

            float slope = SampleSlopeDegrees(terrain, placement.x, placement.z);
            float maxSlope = group.role.Contains("canopy") ? 30f :
                group.role.Contains("understory") ? 34f :
                group.role.Contains("outer_bank") || group.role.Contains("transition") ? 38f : 24f;
            if (slope > maxSlope)
                throw new InvalidOperationException(group.assetId + " slope " + slope.ToString("F1") +
                    "° exceeds placement limit " + maxSlope.ToString("F1") + "°.");

            if (group.minExistingTreeClearanceM > 0f &&
                !HasTerrainTreeClearance(terrain, placement.x, placement.z, group.minExistingTreeClearanceM))
                throw new InvalidOperationException(group.assetId +
                    " overlaps a canonical Terrain tree instance at the authored placement.");
        }

        private static bool HasTerrainTreeClearance(Terrain terrain, float localX, float localZ, float radius)
        {
            TreeInstance[] trees = terrain.terrainData.treeInstances;
            Vector3 worldPoint = terrain.transform.parent
                ? terrain.transform.parent.TransformPoint(new Vector3(localX, 0f, localZ))
                : terrain.transform.TransformPoint(new Vector3(localX, 0f, localZ));
            float radiusSq = radius * radius;
            foreach (TreeInstance tree in trees)
            {
                float x = terrain.transform.position.x + tree.position.x * terrain.terrainData.size.x;
                float z = terrain.transform.position.z + tree.position.z * terrain.terrainData.size.z;
                float dx = worldPoint.x - x;
                float dz = worldPoint.z - z;
                if (dx * dx + dz * dz < radiusSq)
                    return false;
            }
            return true;
        }

        private static float SampleSlopeDegrees(Terrain terrain, float localX, float localZ)
        {
            Vector3 point = terrain.transform.parent
                ? terrain.transform.parent.TransformPoint(new Vector3(localX, 0f, localZ))
                : terrain.transform.TransformPoint(new Vector3(localX, 0f, localZ));
            float u, v;
            GetTerrainUv(terrain, point, out u, out v);
            Vector3 normal = terrain.transform.TransformDirection(
                terrain.terrainData.GetInterpolatedNormal(u, v)).normalized;
            return Vector3.Angle(Vector3.up, normal);
        }

        private static void GetTerrainUv(Terrain terrain, Vector3 worldPoint, out float u, out float v)
        {
            u = (worldPoint.x - terrain.transform.position.x) / terrain.terrainData.size.x;
            v = (worldPoint.z - terrain.transform.position.z) / terrain.terrainData.size.z;
            if (u < 0f || u > 1f || v < 0f || v > 1f)
                throw new InvalidOperationException("CC0 placement is outside the canonical TerrainData bounds.");
        }

        private static float DistanceToPolyline(Placement placement, Point2[] points)
        {
            if (points == null || points.Length < 2)
                throw new InvalidOperationException("Route exclusion polyline is incomplete.");
            Vector2 p = new Vector2(placement.x, placement.z);
            float minimum = float.MaxValue;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = new Vector2(points[i].x, points[i].z);
                Vector2 b = new Vector2(points[i + 1].x, points[i + 1].z);
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                minimum = Mathf.Min(minimum, Vector2.Distance(p, a + ab * t));
            }
            return minimum;
        }

        private static float RiverCenterX(float z)
        {
            return 118f + Mathf.Sin(z * 0.008f) * 55f + Mathf.Sin(z * 0.021f) * 13f;
        }

        private static float GetLodScreenHeight(string assetId, int lod)
        {
            if (assetId == "tevy-grey-alder")
                return lod == 0 ? 0.22f : lod == 1 ? 0.075f : 0.020f;
            if (assetId == "tevy-harts-tongue-fern")
                return lod == 0 ? 0.26f : lod == 1 ? 0.085f : 0.022f;
            if (assetId == "tevy-granite-river-boulder" ||
                assetId == "tevy-greywacke-river-stone-veined")
                return lod == 0 ? 0.16f : lod == 1 ? 0.055f : 0.014f;
            return lod == 0 ? 0.19f : lod == 1 ? 0.060f : 0.016f;
        }

        private static void ValidateLodBounds(string assetId, int lod, Bounds lod0, Bounds current)
        {
            Vector3 a = lod0.size;
            Vector3 b = current.size;
            for (int axis = 0; axis < 3; axis++)
            {
                float denominator = Mathf.Max(0.05f, a[axis]);
                float error = Mathf.Abs(a[axis] - b[axis]) / denominator;
                if (error > 0.40f)
                    throw new InvalidOperationException(assetId + " LOD" + lod +
                        " bounds diverge from LOD0 by " + (error * 100f).ToString("F1") + "%.");
            }
        }

        private static Bounds CalculateRendererBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.zero);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static string ComputeSha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }

        private static RegistryDocument LoadRegistry()
        {
            string absolute = Path.GetFullPath(Path.Combine(Application.dataPath, "..", RegistryPath));
            if (!File.Exists(absolute))
                throw new FileNotFoundException("Red Bay CC0 candidate registry is missing.", absolute);
            RegistryDocument document = JsonUtility.FromJson<RegistryDocument>(File.ReadAllText(absolute));
            if (document == null || document.schemaVersion != 1 || document.assets == null)
                throw new InvalidDataException("Unsupported or malformed Red Bay CC0 source registry.");
            return document;
        }

        private static PlacementDocument LoadPlacements()
        {
            string absolute = Path.GetFullPath(Path.Combine(Application.dataPath, "..", PlacementPath));
            if (!File.Exists(absolute))
                throw new FileNotFoundException("Red Bay CC0 placement specification is missing.", absolute);
            PlacementDocument document = JsonUtility.FromJson<PlacementDocument>(File.ReadAllText(absolute));
            if (document == null || document.schemaVersion != 1 ||
                document.constraints == null || document.placementSets == null ||
                document.constraints.routes == null || document.constraints.pointsOfInterest == null)
                throw new InvalidDataException("Unsupported or malformed Red Bay CC0 placement specification.");
            return document;
        }

        private static string PrefabPath(string assetId)
        {
            return PrefabRoot + "/" + assetId + "_LOD.prefab";
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
#endif
