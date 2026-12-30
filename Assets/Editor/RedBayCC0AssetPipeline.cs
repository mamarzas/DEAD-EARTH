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
        private const string StagingRootName = DressingRootName + " | STAGING";
        private const string RollbackRootName = DressingRootName + " | ROLLBACK";
        private const int ExpectedRegistryCandidates = 11;
        private const int ExpectedCandidateFamilies = 9;
        private const int ExpectedUndownloadedTextureCandidates = 2;
        private const int ExpectedWorldInstances = 35;
        private const float MinimumFootprintClearanceM = 0.25f;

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
            public DimensionsRecord dimensionsMeters;
            public string sourcePage;
            public LicenseRecord license;
            public LodRecord[] lods;
            public IntegrityRecord sourceIntegrity;
            public DownloadedFileRecord[] downloadedFiles;
        }
        [Serializable] private sealed class DimensionsRecord { public float x, y, z; }
        [Serializable] private sealed class LicenseRecord { public string spdx; public string evidenceUrl; }
        [Serializable] private sealed class IntegrityRecord
        {
            public string version;
            public string manifestSource;
            public DownloadRecord[] downloadFiles;
        }
        [Serializable] private sealed class DownloadedFileRecord
        {
            public string path;
            public int bytes;
            public string sha256;
            public string state;
        }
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

        [MenuItem("DEAD-EARTH/Production/Preflight CC0 Asset Sources")]
        public static void PreflightSourcesMenu()
        {
            try
            {
                RegistryDocument registry = LoadRegistry();
                PlacementDocument placement = LoadPlacements();
                ValidateCatalog(registry, placement);

                int files = 0;
                long bytes = 0;
                foreach (Candidate candidate in registry.assets)
                {
                    if (candidate.format != "GLB") continue;
                    foreach (DownloadRecord source in candidate.sourceIntegrity.downloadFiles)
                    {
                        VerifySourcePayload(candidate, source);
                        files++;
                        bytes += source.bytes;
                    }
                }

                Debug.Log("[Red Bay CC0] PREFLIGHT PASS: " + ExpectedCandidateFamilies +
                    " CC0 model families, " + files + " SHA-256 verified GLB files, " +
                    bytes.ToString("N0") + " source bytes, " + placement.expectedWorldInstances +
                    " deterministic visual-only placements. No Unity import, prefab write or scene mutation occurred.");
            }
            catch (Exception exception)
            {
                Debug.LogError("[Red Bay CC0] PREFLIGHT FAILED: " + exception);
                throw;
            }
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
            HashSet<string> requiredIds = ValidateCatalog(registry, placementSpec);

            EnsureFolder("Assets/Generated");
            EnsureFolder(GeneratedRoot);
            EnsureFolder(PrefabRoot);

            // Verify every source payload before importing any of them or overwriting
            // an existing generated prefab. This keeps a late bad hash from producing a
            // partially refreshed family set.
            foreach (Candidate candidate in registry.assets)
            {
                if (!requiredIds.Contains(candidate.id))
                    continue; // Undownloaded texture candidates remain catalog-only.
                foreach (DownloadRecord source in candidate.sourceIntegrity.downloadFiles)
                    VerifySourcePayload(candidate, source);
            }

            foreach (Candidate candidate in registry.assets)
                if (requiredIds.Contains(candidate.id))
                    ValidateAndImportSource(candidate);

            int built = 0;
            foreach (Candidate candidate in registry.assets)
            {
                if (!requiredIds.Contains(candidate.id))
                    continue;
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
            ValidateCatalog(registry, spec);

            var candidateById = new Dictionary<string, Candidate>(StringComparer.Ordinal);
            foreach (Candidate candidate in registry.assets)
                candidateById.Add(candidate.id, candidate);

            int expected = 0;
            var plan = new List<InstallPlan>();
            foreach (PlacementGroup group in spec.placementSets)
            {
                Candidate candidate;
                if (!candidateById.TryGetValue(group.assetId, out candidate))
                    throw new InvalidOperationException("Unknown CC0 placement asset: " + group.assetId);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(group.assetId));
                if (!prefab || !prefab.GetComponent<LODGroup>())
                    throw new InvalidOperationException("Native three-LOD prefab is missing or malformed: " + group.assetId);

                expected += group.placements.Length;
                foreach (Placement sourcePlacement in group.placements)
                {
                    Placement resolved;
                    if (!TryResolvePlacement(spec.constraints, candidate, group, sourcePlacement, terrain,
                        plan, spec.minimumSupplementalInstanceSpacingM, out resolved))
                        throw new InvalidOperationException("No route/POI/channel/tree-clear location was found within 8 m of " +
                            group.assetId + " at (" + sourcePlacement.x.ToString("F1") + ", " +
                            sourcePlacement.z.ToString("F1") + ").");
                    plan.Add(new InstallPlan
                    {
                        candidate = candidate,
                        group = group,
                        placement = resolved,
                        prefab = prefab,
                        adjusted = Mathf.Abs(resolved.x - sourcePlacement.x) > 0.01f ||
                            Mathf.Abs(resolved.z - sourcePlacement.z) > 0.01f
                    });
                }
            }

            if (expected != spec.expectedWorldInstances || plan.Count != ExpectedWorldInstances)
                throw new InvalidOperationException("CC0 placement count mismatch: " + plan.Count +
                    " planned, expected " + spec.expectedWorldInstances + ".");

            // Validate the currently installed root before creating a replacement.
            // Unknown/manual content is never treated as disposable pipeline output.
            Transform unexpectedRollback = worldRoot.Find(RollbackRootName);
            Transform unexpectedStaging = worldRoot.Find(StagingRootName);
            if (unexpectedRollback || unexpectedStaging)
                throw new InvalidOperationException(
                    "A previous CC0 rollback/staging root exists; inspect it before rebuilding.");

            Transform previousRoot = worldRoot.Find(DressingRootName);
            if (previousRoot)
                ValidateDressingRoot(previousRoot, expected, "existing");

            GameObject stagingRoot = null;
            var spawned = new List<GameObject>(expected);
            int adjusted = 0;
            try
            {
                stagingRoot = new GameObject(StagingRootName);
                stagingRoot.transform.SetParent(worldRoot, false);

                int placed = 0;
                foreach (InstallPlan entry in plan)
                {
                    Placement item = entry.placement;
                    if (entry.adjusted) adjusted++;

                    GameObject instance = PrefabUtility.InstantiatePrefab(
                        entry.prefab, worldRoot.gameObject.scene) as GameObject;
                    if (!instance)
                        throw new InvalidOperationException("Unity could not instantiate source prefab: " + entry.group.assetId);
                    spawned.Add(instance);

                    instance.name = entry.candidate.name + " | CC0 | " + entry.group.role + " | " + (placed + 1).ToString("00");
                    instance.transform.SetParent(stagingRoot.transform, false);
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
                    if (bounds.size.sqrMagnitude < 0.0001f ||
                        !IsFinite(bounds.center.x) || !IsFinite(bounds.center.y) || !IsFinite(bounds.center.z) ||
                        !IsFinite(bounds.size.x) || !IsFinite(bounds.size.y) || !IsFinite(bounds.size.z))
                        throw new InvalidOperationException("Imported asset has invalid renderer bounds: " + entry.group.assetId);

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

                ValidateDressingRoot(stagingRoot.transform, expected, "staged");
                if (spawned.Count != expected)
                    throw new InvalidOperationException("Only " + spawned.Count + "/" + expected + " CC0 source models were staged.");

                // Two-phase scene swap: keep the old, verified root intact but inactive
                // until the complete replacement passes structural checks.
                if (previousRoot)
                {
                    previousRoot.gameObject.SetActive(false);
                    previousRoot.name = RollbackRootName;
                }

                stagingRoot.name = DressingRootName;
                stagingRoot.SetActive(true);
                ValidateDressingRoot(stagingRoot.transform, expected, "replacement");
                EditorSceneManager.MarkSceneDirty(worldRoot.gameObject.scene);

                if (previousRoot)
                    UnityEngine.Object.DestroyImmediate(previousRoot.gameObject);

                Debug.Log("[Red Bay CC0] Installed " + expected +
                    " static, collider-free supplementary assets (" + adjusted +
                    " locally offset to avoid route, POI, channel, slope, tree or peer-clearance violations). " +
                    "The prior root was retained until the complete replacement passed validation; " +
                    "mission anchors and navigation inputs were not modified.");
                return expected;
            }
            catch
            {
                // Remove only this operation's staged objects, then restore the previous
                // canonical root. Any manually edited or unrecognized root is preserved.
                if (stagingRoot)
                    UnityEngine.Object.DestroyImmediate(stagingRoot);
                foreach (GameObject instance in spawned)
                {
                    if (instance && (!stagingRoot || instance.transform.parent != stagingRoot.transform))
                        UnityEngine.Object.DestroyImmediate(instance);
                }
                if (previousRoot)
                {
                    previousRoot.name = DressingRootName;
                    previousRoot.gameObject.SetActive(true);
                }
                throw;
            }
        }

        private static bool TryResolvePlacement(
            PlacementConstraints constraints, Candidate candidate, PlacementGroup group, Placement source,
            Terrain terrain, List<InstallPlan> planned, float peerSpacing, out Placement resolved)
        {
            Placement exact = new Placement
            {
                x = source.x, z = source.z, yaw = source.yaw, scale = source.scale
            };
            if (IsCandidateValid(constraints, candidate, group, exact, terrain, planned, peerSpacing))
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
                    Placement candidatePlacement = new Placement
                    {
                        x = source.x + Mathf.Cos(angle) * radius,
                        z = source.z + Mathf.Sin(angle) * radius,
                        yaw = source.yaw,
                        scale = source.scale
                    };
                    if (!IsCandidateValid(constraints, candidate, group, candidatePlacement, terrain, planned, peerSpacing))
                        continue;
                    resolved = candidatePlacement;
                    return true;
                }
            }
            resolved = null;
            return false;
        }

        private static bool IsCandidateValid(
            PlacementConstraints constraints, Candidate candidate, PlacementGroup group, Placement placement,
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
                        if (Vector2.Distance(point, other) < peerSpacing ||
                            !HasFootprintClearance(candidate, placement,
                                existing.candidate, existing.placement, MinimumFootprintClearanceM))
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

        private static HashSet<string> ValidateCatalog(RegistryDocument registry, PlacementDocument spec)
        {
            if (registry == null || registry.schemaVersion != 1 || registry.assets == null ||
                registry.assets.Length != ExpectedRegistryCandidates)
                throw new InvalidDataException("Expected the version 1 registry with exactly " +
                    ExpectedRegistryCandidates + " candidate records (nine GLB families and two undownloaded PBR texture sets).");
            if (spec == null || spec.schemaVersion != 1 || spec.constraints == null ||
                spec.constraints.bounds == null || spec.placementSets == null ||
                spec.reviewOnly == null || spec.constraints.routes == null ||
                spec.constraints.pointsOfInterest == null)
                throw new InvalidDataException("The version 1 CC0 placement contract is incomplete.");
            if (spec.expectedWorldInstances != ExpectedWorldInstances ||
                !IsFinite(spec.minimumSupplementalInstanceSpacingM) ||
                spec.minimumSupplementalInstanceSpacingM <= 0f)
                throw new InvalidDataException("Unexpected CC0 placement total or peer-spacing constraint.");

            WorldBounds bounds = spec.constraints.bounds;
            if (!IsFinite(bounds.minX) || !IsFinite(bounds.maxX) ||
                !IsFinite(bounds.minZ) || !IsFinite(bounds.maxZ) ||
                bounds.minX >= bounds.maxX || bounds.minZ >= bounds.maxZ ||
                Mathf.Abs((bounds.maxX - bounds.minX) - 1024f) > 0.01f ||
                Mathf.Abs((bounds.maxZ - bounds.minZ) - 1024f) > 0.01f)
                throw new InvalidDataException("CC0 world bounds must describe the canonical 1,024 x 1,024 m map.");

            var candidateIds = new HashSet<string>(StringComparer.Ordinal);
            var modelIds = new HashSet<string>(StringComparer.Ordinal);
            var integrationTargets = new HashSet<string>(StringComparer.Ordinal);
            int textureCandidates = 0;
            foreach (Candidate candidate in registry.assets)
            {
                if (candidate == null || !IsSafeId(candidate.id) || string.IsNullOrEmpty(candidate.name))
                    throw new InvalidDataException("CC0 registry contains an invalid candidate identity.");
                if (!candidateIds.Add(candidate.id))
                    throw new InvalidDataException("Duplicate CC0 candidate ID: " + candidate.id);
                if (candidate.license == null || candidate.license.spdx != "CC0-1.0" ||
                    string.IsNullOrEmpty(candidate.license.evidenceUrl) ||
                    !candidate.license.evidenceUrl.StartsWith("https://", StringComparison.Ordinal) ||
                    string.IsNullOrEmpty(candidate.sourcePage) ||
                    !candidate.sourcePage.StartsWith("https://", StringComparison.Ordinal))
                    throw new InvalidDataException("CC0 license evidence and publisher source page must be explicitly pinned: " + candidate.id);
                if (string.IsNullOrEmpty(candidate.integrationTarget) ||
                    !IsSafeSourceTarget(candidate.integrationTarget) ||
                    !integrationTargets.Add(candidate.integrationTarget))
                    throw new InvalidDataException("Unsafe or duplicate CC0 source target: " + candidate.integrationTarget);
                if (candidate.imported || candidate.runtimePromotionAllowed)
                    throw new InvalidOperationException("Catalog candidates must not self-authorize Unity import or runtime promotion: " + candidate.id);

                if (candidate.format == "PBR texture set")
                {
                    textureCandidates++;
                    if (candidate.status != "DISCOVERED_NOT_DOWNLOADED" || candidate.downloaded ||
                        candidate.lods != null || candidate.sourceIntegrity != null ||
                        candidate.downloadedFiles != null)
                        throw new InvalidOperationException(
                            "Undownloaded PBR texture candidates must remain catalog-only until a separate verified ingest: " + candidate.id);
                    continue;
                }

                if (candidate.format != "GLB" || candidate.status != "DOWNLOADED_SHA256_VERIFIED" ||
                    !candidate.downloaded)
                    throw new InvalidDataException("Unsupported or incorrectly-stated CC0 candidate format/lifecycle: " + candidate.id);
                if (candidate.dimensionsMeters == null ||
                    !IsFinite(candidate.dimensionsMeters.x) || !IsFinite(candidate.dimensionsMeters.y) ||
                    !IsFinite(candidate.dimensionsMeters.z) ||
                    candidate.dimensionsMeters.x <= 0f || candidate.dimensionsMeters.y <= 0f ||
                    candidate.dimensionsMeters.z <= 0f)
                    throw new InvalidDataException("Physical source dimensions must be finite and positive in metres: " + candidate.id);
                if (!modelIds.Add(candidate.id))
                    throw new InvalidDataException("Duplicate CC0 model family: " + candidate.id);
                if (candidate.lods == null || candidate.lods.Length != 3 ||
                    candidate.sourceIntegrity == null || candidate.sourceIntegrity.version != "v1" ||
                    string.IsNullOrEmpty(candidate.sourceIntegrity.manifestSource) ||
                    !candidate.sourceIntegrity.manifestSource.StartsWith("https://", StringComparison.Ordinal) ||
                    candidate.sourceIntegrity.downloadFiles == null ||
                    candidate.sourceIntegrity.downloadFiles.Length != 3)
                    throw new InvalidDataException("Every CC0 model family requires a pinned v1 publisher manifest and exactly three LOD sources: " + candidate.id);

                var lodLevels = new HashSet<int>();
                foreach (LodRecord lod in candidate.lods)
                {
                    if (lod == null || lod.level < 0 || lod.level > 2 || !lodLevels.Add(lod.level) ||
                        lod.bytes <= 0 || lod.triangles <= 0 || !IsSha256(lod.sha256))
                        throw new InvalidDataException("Invalid or duplicate LOD metadata in " + candidate.id);
                }

                var downloadLevels = new HashSet<int>();
                var downloadUrls = new HashSet<string>(StringComparer.Ordinal);
                foreach (DownloadRecord source in candidate.sourceIntegrity.downloadFiles)
                {
                    if (source == null || source.lod < 0 || source.lod > 2 ||
                        !downloadLevels.Add(source.lod) || source.bytes <= 0 || !IsSha256(source.sha256) ||
                        string.IsNullOrEmpty(source.url) || !source.url.StartsWith("https://", StringComparison.Ordinal) ||
                        !downloadUrls.Add(source.url))
                        throw new InvalidDataException("Invalid or duplicate source download record in " + candidate.id);

                    LodRecord lod = Array.Find(candidate.lods, item => item != null && item.level == source.lod);
                    if (lod == null || lod.bytes != source.bytes ||
                        !string.Equals(lod.sha256, source.sha256, StringComparison.Ordinal))
                        throw new InvalidDataException("Source/LOD metadata mismatch in " + candidate.id);
                }

                if (lodLevels.Count != 3 || downloadLevels.Count != 3)
                    throw new InvalidDataException("Candidate does not contain LOD0/LOD1/LOD2: " + candidate.id);

                LodRecord lod0 = Array.Find(candidate.lods, item => item.level == 0);
                LodRecord lod1 = Array.Find(candidate.lods, item => item.level == 1);
                LodRecord lod2 = Array.Find(candidate.lods, item => item.level == 2);
                if (lod0.triangles <= lod1.triangles || lod1.triangles <= lod2.triangles ||
                    lod0.bytes <= lod1.bytes || lod1.bytes <= lod2.bytes)
                    throw new InvalidDataException("Source LOD triangle/byte budgets must decrease monotonically from LOD0 to LOD2: " + candidate.id);

                if (candidate.downloadedFiles == null || candidate.downloadedFiles.Length != 3)
                    throw new InvalidDataException("Every model family requires three canonical downloadedFiles records: " + candidate.id);
                foreach (DownloadRecord source in candidate.sourceIntegrity.downloadFiles)
                {
                    string expectedPath = candidate.integrationTarget.TrimEnd('/') + "/LOD" + source.lod + ".glb";
                    DownloadedFileRecord downloaded = Array.Find(candidate.downloadedFiles, item =>
                        item != null && item.path == expectedPath);
                    if (downloaded == null || downloaded.bytes != source.bytes ||
                        downloaded.state != "DOWNLOADED_VERIFIED" ||
                        !string.Equals(downloaded.sha256, source.sha256, StringComparison.Ordinal))
                        throw new InvalidDataException("Downloaded payload metadata mismatch: " + candidate.id + " LOD" + source.lod);
                }
            }

            if (modelIds.Count != ExpectedCandidateFamilies ||
                textureCandidates != ExpectedUndownloadedTextureCandidates)
                throw new InvalidDataException("Expected exactly nine verified GLB families and two undownloaded PBR texture candidates.");

            var requiredIds = new HashSet<string>(StringComparer.Ordinal);
            int placementCount = 0;
            var routeIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (RouteExclusion route in spec.constraints.routes)
            {
                if (route == null || string.IsNullOrEmpty(route.id) || !routeIds.Add(route.id) ||
                    !IsFinite(route.clearanceM) || route.clearanceM < 0f ||
                    route.points == null || route.points.Length < 2)
                    throw new InvalidDataException("Invalid CC0 route-exclusion record.");
                for (int i = 0; i < route.points.Length; i++)
                {
                    Point2 point = route.points[i];
                    if (point == null || !IsFinite(point.x) || !IsFinite(point.z))
                        throw new InvalidDataException("Non-finite point in CC0 route exclusion: " + route.id);
                    if (i > 0)
                    {
                        Vector2 delta = new Vector2(point.x - route.points[i - 1].x,
                            point.z - route.points[i - 1].z);
                        if (delta.sqrMagnitude <= 0.00000001f)
                            throw new InvalidDataException("Degenerate route segment in CC0 route exclusion: " + route.id);
                    }
                }
            }

            var poiIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (PoiExclusion poi in spec.constraints.pointsOfInterest)
            {
                if (poi == null || string.IsNullOrEmpty(poi.id) || !poiIds.Add(poi.id) ||
                    !IsFinite(poi.x) || !IsFinite(poi.z) || !IsFinite(poi.radiusM) || poi.radiusM < 0f)
                    throw new InvalidDataException("Invalid CC0 point-of-interest exclusion.");
            }

            foreach (PlacementGroup group in spec.placementSets)
            {
                if (group == null || !modelIds.Contains(group.assetId) ||
                    !requiredIds.Add(group.assetId) || string.IsNullOrEmpty(group.role) ||
                    group.placements == null || group.count != group.placements.Length ||
                    !IsFinite(group.minRiverDistanceM) || group.minRiverDistanceM < 0f ||
                    !IsFinite(group.minExistingTreeClearanceM) || group.minExistingTreeClearanceM < 0f ||
                    !IsFinite(group.minPoiClearanceM) || group.minPoiClearanceM < 0f)
                    throw new InvalidDataException("Invalid or duplicate CC0 placement group.");
                placementCount += group.placements.Length;

                foreach (Placement placement in group.placements)
                {
                    if (placement == null || !IsFinite(placement.x) || !IsFinite(placement.z) ||
                        !IsFinite(placement.yaw) || !IsFinite(placement.scale) ||
                        placement.x < bounds.minX || placement.x > bounds.maxX ||
                        placement.z < bounds.minZ || placement.z > bounds.maxZ ||
                        placement.yaw < 0f || placement.yaw >= 360f ||
                        placement.scale < 0.5f || placement.scale > 1.5f)
                        throw new InvalidDataException("Invalid, non-finite or out-of-bounds CC0 placement for " + group.assetId);
            }
            }

            var reviewIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (ReviewRecord review in spec.reviewOnly)
            {
                if (review == null || !modelIds.Contains(review.assetId) ||
                    !reviewIds.Add(review.assetId) || !requiredIds.Add(review.assetId) ||
                    string.IsNullOrEmpty(review.reason))
                    throw new InvalidDataException("Invalid, duplicate or already-placed CC0 review-only candidate.");
            }

            if (placementCount != ExpectedWorldInstances || placementCount != spec.expectedWorldInstances)
                throw new InvalidDataException("CC0 authored placement total is " + placementCount +
                    ", expected " + spec.expectedWorldInstances + ".");
            if (!requiredIds.SetEquals(modelIds))
                throw new InvalidDataException("The placement/review registry must account for all nine GLB model families exactly once.");

            ValidateAuthoredStaticPlacementGeometry(spec, registry.assets);
            return requiredIds;
        }

        private static void ValidateAuthoredStaticPlacementGeometry(
            PlacementDocument spec, Candidate[] candidates)
        {
            var candidateById = new Dictionary<string, Candidate>(StringComparer.Ordinal);
            foreach (Candidate candidate in candidates)
                if (candidate.format == "GLB")
                    candidateById.Add(candidate.id, candidate);

            var accepted = new List<InstallPlan>(spec.expectedWorldInstances);
            foreach (PlacementGroup group in spec.placementSets)
            {
                Candidate candidate;
                if (!candidateById.TryGetValue(group.assetId, out candidate))
                    throw new InvalidDataException("No verified GLB source exists for placement group " + group.assetId + ".");

                foreach (Placement placement in group.placements)
                {
                    foreach (RouteExclusion route in spec.constraints.routes)
                    {
                        float distance = DistanceToPolyline(placement, route.points);
                        if (distance + 0.0001f < route.clearanceM)
                            throw new InvalidDataException(group.assetId + " violates authored route clearance " +
                                route.id + " (" + distance.ToString("F2") + " m).");
                    }

                    foreach (PoiExclusion poi in spec.constraints.pointsOfInterest)
                    {
                        float clearance = Vector2.Distance(
                            new Vector2(placement.x, placement.z),
                            new Vector2(poi.x, poi.z)) - poi.radiusM;
                        if (clearance + 0.0001f < group.minPoiClearanceM)
                            throw new InvalidDataException(group.assetId + " violates authored POI clearance " +
                                poi.id + " (" + clearance.ToString("F2") + " m).");
                    }

                    float riverDistance = Mathf.Abs(placement.x - RiverCenterX(placement.z));
                    if (riverDistance + 0.0001f < group.minRiverDistanceM)
                        throw new InvalidDataException(group.assetId + " violates the authored active-channel envelope (" +
                            riverDistance.ToString("F2") + " m).");

                    foreach (InstallPlan previous in accepted)
                    {
                        float centerDistance = Vector2.Distance(
                            new Vector2(placement.x, placement.z),
                            new Vector2(previous.placement.x, previous.placement.z));
                        if (centerDistance + 0.0001f < spec.minimumSupplementalInstanceSpacingM)
                            throw new InvalidDataException("Authored CC0 placements violate " +
                                spec.minimumSupplementalInstanceSpacingM.ToString("F2") + " m peer spacing.");
                        if (!HasFootprintClearance(candidate, placement,
                            previous.candidate, previous.placement, MinimumFootprintClearanceM))
                            throw new InvalidDataException("Authored CC0 footprint overlap or clearance violation: " +
                                group.assetId + " / " + previous.group.assetId + ".");
                    }

                    accepted.Add(new InstallPlan
                    {
                        candidate = candidate,
                        group = group,
                        placement = placement
                    });
                }
            }

            if (accepted.Count != ExpectedWorldInstances)
                throw new InvalidDataException("Static authored placement validation did not account for all 35 instances.");
        }

        private static bool IsSafeId(string value)
        {
            if (string.IsNullOrEmpty(value) || value[0] == '-' || value[value.Length - 1] == '-')
                return false;
            bool previousDash = false;
            foreach (char character in value)
            {
                bool dash = character == '-';
                if (!(dash || (character >= 'a' && character <= 'z') ||
                    (character >= '0' && character <= '9')))
                    return false;
                if (dash && previousDash) return false;
                previousDash = dash;
            }
            return true;
        }

        private static bool IsSafeSourceTarget(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith(SourcePrefix, StringComparison.Ordinal) ||
                !path.EndsWith("/", StringComparison.Ordinal) || path.Contains("\\") || path.Contains(":"))
                return false;
            string relative = path.Substring(SourcePrefix.Length).TrimEnd('/');
            if (string.IsNullOrEmpty(relative)) return false;
            foreach (string segment in relative.Split('/'))
            {
                if (string.IsNullOrEmpty(segment) || segment == "." || segment == "..")
                    return false;
                foreach (char character in segment)
                    if (!((character >= 'a' && character <= 'z') ||
                        (character >= 'A' && character <= 'Z') ||
                        (character >= '0' && character <= '9') ||
                        character == '-' || character == '_'))
                        return false;
            }
            return true;
        }

        private static bool IsSha256(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length != 64) return false;
            foreach (char character in value)
                if (!((character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')))
                    return false;
            return true;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static string VerifySourcePayload(Candidate candidate, DownloadRecord source)
        {
            string relativePath = candidate.integrationTarget.TrimEnd('/') + "/LOD" + source.lod + ".glb";
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string absolute = Path.GetFullPath(Path.Combine(projectRoot, relativePath));
            string targetRoot = Path.GetFullPath(Path.Combine(projectRoot, candidate.integrationTarget.TrimEnd('/')));
            string targetPrefix = targetRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                Path.DirectorySeparatorChar;
            if (!absolute.StartsWith(targetPrefix, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Resolved CC0 source path escaped its approved target: " + relativePath);

            // Refuse symbolic links and filesystem junctions in the source path.
            // Repository CI performs the same fail-closed check before Unity starts;
            // this keeps local Editor imports from silently following external targets.
            string cursor = projectRoot;
            foreach (string segment in relativePath.Split('/'))
            {
                cursor = Path.Combine(cursor, segment);
                if (!File.Exists(cursor) && !Directory.Exists(cursor))
                    continue;
                FileAttributes attributes = File.GetAttributes(cursor);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("CC0 source path contains a symbolic link/reparse point: " + relativePath);
            }

            var file = new FileInfo(absolute);
            if (!file.Exists || file.Length != source.bytes)
                throw new FileNotFoundException("Missing or incorrectly-sized verified source model: " + relativePath, absolute);
            string actualSha = ComputeSha256(absolute);
            if (!string.Equals(actualSha, source.sha256, StringComparison.Ordinal))
                throw new InvalidDataException("Source GLB SHA-256 changed after ingest: " + relativePath);
            return relativePath;
        }

        private static void ValidateDressingRoot(Transform root, int expected, string label)
        {
            if (!root || root.childCount != expected)
                throw new InvalidOperationException("CC0 " + label + " root has " +
                    (root ? root.childCount : 0) + "/" + expected + " direct children.");
            if (root.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new InvalidOperationException("CC0 " + label + " root contains gameplay colliders.");
            LODGroup[] groups = root.GetComponentsInChildren<LODGroup>(true);
            if (groups.Length != expected)
                throw new InvalidOperationException("CC0 " + label + " root has " + groups.Length +
                    "/" + expected + " LODGroups.");
            foreach (Transform child in root)
            {
                LODGroup group = child.GetComponent<LODGroup>();
                if (!group)
                    throw new InvalidOperationException("CC0 " + label + " instance has no root LODGroup: " + child.name);
                LOD[] lods = group.GetLODs();
                if (lods == null || lods.Length != 4)
                    throw new InvalidOperationException("CC0 " + label + " instance must have three LODs and one cull tail: " + child.name);

                float previousThreshold = float.PositiveInfinity;
                for (int i = 0; i < 3; i++)
                {
                    if (lods[i].renderers == null || lods[i].renderers.Length == 0 ||
                        !IsFinite(lods[i].screenRelativeTransitionHeight) ||
                        lods[i].screenRelativeTransitionHeight <= 0f ||
                        lods[i].screenRelativeTransitionHeight >= previousThreshold)
                        throw new InvalidOperationException("CC0 " + label + " instance has invalid LOD ordering: " + child.name);
                    previousThreshold = lods[i].screenRelativeTransitionHeight;
                }

                float cullThreshold = lods[3].screenRelativeTransitionHeight;
                if ((lods[3].renderers != null && lods[3].renderers.Length != 0) ||
                    !IsFinite(cullThreshold) || cullThreshold <= 0f ||
                    cullThreshold >= previousThreshold ||
                    group.fadeMode != LODFadeMode.CrossFade || !group.animateCrossFading)
                    throw new InvalidOperationException("CC0 " + label + " instance has an invalid cull tail or cross-fade configuration: " + child.name);

                Renderer[] renderers = child.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                    throw new InvalidOperationException("CC0 " + label + " instance has no renderers: " + child.name);
                foreach (Renderer renderer in renderers)
                {
                    if (!renderer)
                        throw new InvalidOperationException("CC0 " + label + " instance has a missing renderer: " + child.name);
                    Material[] materials = renderer.sharedMaterials;
                    if (materials == null || materials.Length == 0)
                        throw new InvalidOperationException("CC0 " + label + " instance has a renderer without materials: " + child.name);
                    foreach (Material material in materials)
                        if (!material || !material.shader)
                            throw new InvalidOperationException("CC0 " + label + " instance has an unresolved material or shader: " + child.name);

                    Bounds bounds = renderer.bounds;
                    Vector3 size = bounds.size;
                    if (size.sqrMagnitude < 0.0001f ||
                        !IsFinite(bounds.center.x) || !IsFinite(bounds.center.y) || !IsFinite(bounds.center.z) ||
                        !IsFinite(size.x) || !IsFinite(size.y) || !IsFinite(size.z))
                        throw new InvalidOperationException("CC0 " + label + " instance has invalid renderer bounds: " + child.name);
                }
            }
        }

        private static void ValidateAndImportSource(Candidate candidate)
        {
            foreach (DownloadRecord source in candidate.sourceIntegrity.downloadFiles)
            {
                string path = VerifySourcePayload(candidate, source);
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

                long measuredTriangles = CountUniqueTriangles(model);
                LodRecord lod = Array.Find(candidate.lods, item => item.level == source.lod);
                long maximumTriangles = (long)Math.Ceiling(lod.triangles * 1.05d) + 8L;
                if (measuredTriangles <= 0 || measuredTriangles > maximumTriangles)
                    throw new InvalidOperationException("Imported GLB triangle budget failed for " + path +
                        ": measured " + measuredTriangles + ", source budget " + lod.triangles + ".");

                foreach (Renderer renderer in renderers)
                {
                    if (renderer.sharedMaterials == null || renderer.sharedMaterials.Length == 0)
                        throw new InvalidOperationException("Imported renderer has no material slots: " + path);
                    foreach (Material material in renderer.sharedMaterials)
                        if (!material)
                            throw new InvalidOperationException("Imported renderer contains a null material: " + path);
                }

                Bounds bounds = CalculateRendererBounds(model);
                if (bounds.size.sqrMagnitude < 0.0001f ||
                    !IsFinite(bounds.center.x) || !IsFinite(bounds.center.y) || !IsFinite(bounds.center.z) ||
                    !IsFinite(bounds.size.x) || !IsFinite(bounds.size.y) || !IsFinite(bounds.size.z))
                    throw new InvalidOperationException("Imported GLB has invalid renderer bounds: " + path);
            }
        }

        private static long CountUniqueTriangles(GameObject root)
        {
            var meshes = new HashSet<Mesh>();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh) meshes.Add(filter.sharedMesh);
            foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (skinned.sharedMesh) meshes.Add(skinned.sharedMesh);

            long triangles = 0;
            foreach (Mesh mesh in meshes)
            {
                for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
                    triangles += mesh.GetIndexCount(subMesh) / 3L;
            }
            return triangles;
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

        private static bool HasFootprintClearance(
            Candidate firstCandidate, Placement firstPlacement,
            Candidate secondCandidate, Placement secondPlacement, float requiredClearance)
        {
            if (firstCandidate == null || secondCandidate == null ||
                firstCandidate.dimensionsMeters == null || secondCandidate.dimensionsMeters == null)
                return false;

            Vector2 firstU, firstV, secondU, secondV;
            GetFootprintAxes(firstPlacement.yaw, out firstU, out firstV);
            GetFootprintAxes(secondPlacement.yaw, out secondU, out secondV);

            float firstHalfX = firstCandidate.dimensionsMeters.x * firstPlacement.scale * 0.5f;
            float firstHalfZ = firstCandidate.dimensionsMeters.z * firstPlacement.scale * 0.5f;
            float secondHalfX = secondCandidate.dimensionsMeters.x * secondPlacement.scale * 0.5f;
            float secondHalfZ = secondCandidate.dimensionsMeters.z * secondPlacement.scale * 0.5f;
            Vector2 centerDelta = new Vector2(
                secondPlacement.x - firstPlacement.x,
                secondPlacement.z - firstPlacement.z);

            // Separating-axis theorem for two rotated rectangles in the XZ footprint.
            // Check both local axes of both assets, including a 25 cm non-overlap margin.
            return IsFootprintSeparated(firstU, centerDelta, firstU, firstV, secondU, secondV,
                       firstHalfX, firstHalfZ, secondHalfX, secondHalfZ, requiredClearance) ||
                   IsFootprintSeparated(firstV, centerDelta, firstU, firstV, secondU, secondV,
                       firstHalfX, firstHalfZ, secondHalfX, secondHalfZ, requiredClearance) ||
                   IsFootprintSeparated(secondU, centerDelta, firstU, firstV, secondU, secondV,
                       firstHalfX, firstHalfZ, secondHalfX, secondHalfZ, requiredClearance) ||
                   IsFootprintSeparated(secondV, centerDelta, firstU, firstV, secondU, secondV,
                       firstHalfX, firstHalfZ, secondHalfX, secondHalfZ, requiredClearance);
        }

        private static bool IsFootprintSeparated(
            Vector2 axis, Vector2 centerDelta,
            Vector2 firstU, Vector2 firstV, Vector2 secondU, Vector2 secondV,
            float firstHalfX, float firstHalfZ, float secondHalfX, float secondHalfZ,
            float requiredClearance)
        {
            float centerProjection = Mathf.Abs(Vector2.Dot(centerDelta, axis));
            float firstRadius = firstHalfX * Mathf.Abs(Vector2.Dot(axis, firstU)) +
                firstHalfZ * Mathf.Abs(Vector2.Dot(axis, firstV));
            float secondRadius = secondHalfX * Mathf.Abs(Vector2.Dot(axis, secondU)) +
                secondHalfZ * Mathf.Abs(Vector2.Dot(axis, secondV));
            return centerProjection - firstRadius - secondRadius >= requiredClearance;
        }

        private static void GetFootprintAxes(float yawDegrees, out Vector2 axisX, out Vector2 axisZ)
        {
            float radians = yawDegrees * Mathf.Deg2Rad;
            float cosine = Mathf.Cos(radians);
            float sine = Mathf.Sin(radians);
            axisX = new Vector2(cosine, sine);
            axisZ = new Vector2(-sine, cosine);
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
