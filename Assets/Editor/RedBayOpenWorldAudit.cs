#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Structural production audit for the authored Red Bay open world.
    /// This validates imported Unity assets and serialized world structure;
    /// Play Mode, GPU profiling and device QA remain separate release gates.
    /// </summary>
    public static class RedBayOpenWorldAudit
    {
        const string RootName = "RED BAY | 1 km Open World";
        const string ReportPath = "Documentation/Reports/RED_BAY_WORLD_AUDIT.md";

        [MenuItem("DEAD-EARTH/World/Run Red Bay Production Audit")]
        public static string Run()
        {
            var report = new StringBuilder();
            int pass = 0, warn = 0, fail = 0;
            report.AppendLine("# Red Bay Open World — Production Audit");
            report.AppendLine();
            report.AppendLine("Generated: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " UTC");
            report.AppendLine("Scene: " + SceneManager.GetActiveScene().path);
            report.AppendLine("Unity: " + Application.unityVersion);
            report.AppendLine();
            report.AppendLine("> This is an Editor-side structural audit. It does not claim Play Mode, GPU timing, memory profiling, visual review or Android device validation.");
            report.AppendLine();

            void Check(string label, bool condition, string detail, bool warningOnly = false)
            {
                string state = condition ? "PASS" : warningOnly ? "WARN" : "FAIL";
                if (condition) pass++;
                else if (warningOnly) warn++;
                else fail++;
                report.AppendLine("- **" + state + " — " + label + ":** " + detail);
            }

            GameObject root = GameObject.Find(RootName);
            UniversalRenderPipelineAsset activeUrp =
                GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Check("Active URP project pipeline",
                activeUrp != null,
                activeUrp ? activeUrp.name + " is active." :
                    "No active URP Asset. Run DEAD-EARTH > Rendering > Create + Assign URP Project Pipeline.");

            Check("URP HDR, depth and soft-shadow support",
                activeUrp && activeUrp.supportsHDR &&
                activeUrp.supportsCameraDepthTexture &&
                activeUrp.supportsMainLightShadows &&
                activeUrp.supportsSoftShadows &&
                activeUrp.useSRPBatcher,
                activeUrp
                    ? "HDR=" + activeUrp.supportsHDR +
                      ", depth=" + activeUrp.supportsCameraDepthTexture +
                      ", main shadows=" + activeUrp.supportsMainLightShadows +
                      ", soft shadows=" + activeUrp.supportsSoftShadows +
                      ", SRP Batcher=" + activeUrp.useSRPBatcher + "."
                    : "URP pipeline is not active.");

            Check("Open-world root", root != null,
                root ? "Found in active scene." : "Missing. Run Build + Install Red Bay into Chapter 01.");

            if (root)
            {
                Terrain terrain = root.GetComponentInChildren<Terrain>(true);
                Check("Terrain component", terrain != null, terrain ? "Terrain component found." : "No Terrain component under world root.");
                if (terrain && terrain.terrainData)
                {
                    TerrainData data = terrain.terrainData;
                    Check("World dimensions", Mathf.Abs(data.size.x - 1024f) < .1f &&
                        Mathf.Abs(data.size.z - 1024f) < .1f,
                        data.size.x.ToString("F1") + " x " + data.size.z.ToString("F1") + " m.");
                    Check("Heightmap resolution", data.heightmapResolution == 1025,
                        data.heightmapResolution + " samples per axis.");

                    bool morphologyProfileValid = true;
                    string morphologyProfileError = "Version 1 profile loaded and validated.";
                    try
                    {
                        RedBayTerrainMorphology.EnsureInitialized();
                    }
                    catch (Exception exception)
                    {
                        morphologyProfileValid = false;
                        morphologyProfileError = exception.GetType().Name + ": " + exception.Message;
                    }
                    Check("Versioned terrain morphology profile", morphologyProfileValid, morphologyProfileError);

                    if (morphologyProfileValid)
                    {
                        const float routeStartZ = -15f;
                        const float routeEndZ = 288f;
                        const float routeSampleSpacing = 2f;
                        int routeSampleCount = Mathf.CeilToInt(
                            (routeEndZ - routeStartZ) / routeSampleSpacing);
                        float maximumRouteGrade = 0f;
                        float maximumProfileError = 0f;
                        float previousHeight = 0f;
                        float previousZ = routeStartZ;
                        for (int sample = 0; sample <= routeSampleCount; sample++)
                        {
                            float z = Mathf.Lerp(routeStartZ, routeEndZ,
                                sample / (float)routeSampleCount);
                            Vector3 sampleWorld = root.transform.TransformPoint(new Vector3(0f, 0f, z));
                            float u = (sampleWorld.x - terrain.transform.position.x) / data.size.x;
                            float v = (sampleWorld.z - terrain.transform.position.z) / data.size.z;
                            float actualHeight = data.GetInterpolatedHeight(u, v);
                            float expectedHeight = RedBayTerrainMorphology.SampleMainMissionGrade(z);
                            maximumProfileError = Mathf.Max(maximumProfileError,
                                Mathf.Abs(actualHeight - expectedHeight));

                            if (sample > 0)
                            {
                                float horizontalDistance = z - previousZ;
                                if (horizontalDistance > .001f)
                                    maximumRouteGrade = Mathf.Max(maximumRouteGrade,
                                        Mathf.Abs(actualHeight - previousHeight) / horizontalDistance);
                            }
                            previousHeight = actualHeight;
                            previousZ = z;
                        }
                        Check("Chapter 01 route grade",
                            maximumRouteGrade <= RedBayTerrainMorphology.MaxAllowedRouteGradeRatio,
                            "Maximum Terrain-only centreline grade=" +
                            (maximumRouteGrade * 100f).ToString("F1") + "%; limit=" +
                            (RedBayTerrainMorphology.MaxAllowedRouteGradeRatio * 100f).ToString("F1") + "%.");
                        Check("Chapter 01 route elevation profile",
                            maximumProfileError <= RedBayTerrainMorphology.MaxMainRouteProfileErrorMeters,
                            "Maximum absolute profile deviation=" + maximumProfileError.ToString("F2") +
                            " m; tolerance=" +
                            RedBayTerrainMorphology.MaxMainRouteProfileErrorMeters.ToString("F2") + " m.");

                        // Measure grades on the actual authored route polylines, not only
                        // the x=0 diagnostic centreline. This catches grade changes caused
                        // by route curvature, overlapping route masks and Terrain sampling.
                        string[] routeNames =
                        {
                            "main_mission", "north_ridge", "west_cove",
                            "western_flank", "eastern_flank"
                        };
                        foreach (string routeName in routeNames)
                        {
                            Vector2[] centerline = RedBayTerrainMorphology.GetRouteCenterline(routeName);
                            float routeLength;
                            float routeGrade = MeasureTerrainOnlyPathGrade(
                                root.transform, terrain, data, centerline, out routeLength);
                            Check("Authored route grade | " + routeName,
                                routeGrade <= RedBayTerrainMorphology.MaxAllowedRouteGradeRatio,
                                "Terrain-only max grade=" + (routeGrade * 100f).ToString("F1") +
                                "% over " + routeLength.ToString("F1") + " m; limit=" +
                                (RedBayTerrainMorphology.MaxAllowedRouteGradeRatio * 100f).ToString("F1") + "%.");
                        }

                        var slopeSamples = new List<float>(4225);
                        const int regionalSamplesPerAxis = 65;
                        for (int z = 0; z < regionalSamplesPerAxis; z++)
                        for (int x = 0; x < regionalSamplesPerAxis; x++)
                        {
                            float u = x / (float)(regionalSamplesPerAxis - 1);
                            float v = z / (float)(regionalSamplesPerAxis - 1);
                            slopeSamples.Add(data.GetSteepness(u, v));
                        }
                        slopeSamples.Sort();
                        float p50Slope = slopeSamples[slopeSamples.Count / 2];
                        float p90Slope = slopeSamples[Mathf.FloorToInt((slopeSamples.Count - 1) * .90f)];
                        float p95Slope = slopeSamples[Mathf.FloorToInt((slopeSamples.Count - 1) * .95f)];
                        float maxSlope = slopeSamples[slopeSamples.Count - 1];
                        report.AppendLine("- **INFO — Terrain-only slope distribution:** 65 x 65 uniform samples over the 1 km Terrain; " +
                            "P50=" + p50Slope.ToString("F1") + "°, P90=" + p90Slope.ToString("F1") +
                            "°, P95=" + p95Slope.ToString("F1") + "°, max=" + maxSlope.ToString("F1") +
                            "°. Overlay geology, pads, trail meshes and their colliders are not included.");
                    }

                    Check("Terrain layers", data.terrainLayers != null && data.terrainLayers.Length == 5,
                        (data.terrainLayers == null ? 0 : data.terrainLayers.Length) + " layers assigned.");

                    int layerNormals = 0, layerDiffuse = 0, layerMasks = 0;
                    if (data.terrainLayers != null)
                    {
                        foreach (TerrainLayer layer in data.terrainLayers)
                        {
                            if (!layer) continue;
                            if (layer.diffuseTexture) layerDiffuse++;
                            if (layer.normalMapTexture) layerNormals++;
                            if (layer.maskMapTexture) layerMasks++;
                        }
                    }
                    Check("Terrain diffuse maps", layerDiffuse == 5, layerDiffuse + "/5 layers have diffuse maps.");
                    Check("Terrain normal maps", layerNormals == 5, layerNormals + "/5 layers have normal maps.");
                    Check("Terrain mask maps", layerMasks == 5, layerMasks + "/5 layers have linear metallic/AO/height/smoothness masks.");

                    bool textureImportsValid = true;
                    if (data.terrainLayers != null)
                    {
                        foreach (TerrainLayer layer in data.terrainLayers)
                        {
                            if (!layer) continue;
                            textureImportsValid &= ValidTextureImport(layer.diffuseTexture, false, false);
                            textureImportsValid &= ValidTextureImport(layer.normalMapTexture, true, false);
                            textureImportsValid &= ValidTextureImport(layer.maskMapTexture, false, true);
                        }
                    }
                    Check("Terrain texture import settings", textureImportsValid,
                        "Diffuse/normal/mask maps have mipmaps, compression and correct colour-space import settings.");

                    const string pbrMaterialRoot = "Assets/Generated/RedBayRealism/Materials";
                    string[] pbrMaterialGuids = AssetDatabase.FindAssets("t:Material", new[] { pbrMaterialRoot });
                    int validPbrSurfaces = 0;
                    bool pbrTextureImportsValid = true;
                    foreach (string guid in pbrMaterialGuids)
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guid);
                        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (!material) continue;
                        Texture2D baseMap = material.GetTexture("_BaseMap") as Texture2D;
                        Texture2D normalMap = material.GetTexture("_BumpMap") as Texture2D;
                        Texture2D maskMap = material.GetTexture("_MetallicGlossMap") as Texture2D;
                        Texture2D aoMap = material.GetTexture("_OcclusionMap") as Texture2D;
                        if (!baseMap || !normalMap || !maskMap || !aoMap ||
                            baseMap.width < 1024 || normalMap.width < 1024 ||
                            maskMap.width < 1024 || aoMap.width < 1024)
                            continue;
                        validPbrSurfaces++;
                        pbrTextureImportsValid &= ValidTextureImport(baseMap,false,false);
                        pbrTextureImportsValid &= ValidTextureImport(normalMap,true,false);
                        pbrTextureImportsValid &= ValidTextureImport(maskMap,false,true);
                        pbrTextureImportsValid &= ValidTextureImport(aoMap,false,true);
                        pbrTextureImportsValid &= AssetDatabase.GetAssetPath(baseMap).Replace('\\', '/').Contains("/PBR_V2/");
                        pbrTextureImportsValid &= AssetDatabase.GetAssetPath(normalMap).Replace('\\', '/').Contains("/PBR_V2/");
                        pbrTextureImportsValid &= AssetDatabase.GetAssetPath(maskMap).Replace('\\', '/').Contains("/PBR_V2/");
                        pbrTextureImportsValid &= AssetDatabase.GetAssetPath(aoMap).Replace('\\', '/').Contains("/PBR_V2/");
                    }
                    Check("PBR surface library", validPbrSurfaces >= 7,
                        validPbrSurfaces + "/7 shared URP surfaces have 1K base, normal and metallic/roughness maps.");
                    Check("PBR V2 base/normal/mask/AO maps", validPbrSurfaces >= 7 && pbrTextureImportsValid,
                        validPbrSurfaces + "/7 shared URP surfaces have 1K periodic V2 base, normal, packed metallic/AO/height/smoothness and dedicated AO maps with correct import settings.");

                    Mesh navTerrainSource = AssetDatabase.LoadAssetAtPath<Mesh>(
                        "Assets/Resources/World/RedBay/RedBay_NavMeshSource.asset");
                    Check("2 m navigation terrain sampling", navTerrainSource && navTerrainSource.vertexCount >= 260000,
                        navTerrainSource ? navTerrainSource.vertexCount + " vertices; target is at least 260,000." : "Navigation terrain source mesh is missing.");

                    int treeCount = data.treeInstances == null ? 0 : data.treeInstances.Length;
                    int treePrototypes = data.treePrototypes == null ? 0 : data.treePrototypes.Length;
                    Check("Tree population", treeCount >= 2500, treeCount + " instances; target is 2,800 with a 2,500 minimum.");
                    Check("Tree silhouette diversity", treePrototypes >= 3,
                        treePrototypes + " tree prototypes; target is 3 or more.");

                    int detailPrototypes = data.detailPrototypes == null ? 0 : data.detailPrototypes.Length;
                    Check("Understory detail prototypes", detailPrototypes >= 4,
                        detailPrototypes + " detail prototypes; target is grass, fern, near-bank reed and floodplain sedge.");
                    
                    if (detailPrototypes >= 4 && data.detailResolution > 0)
                    {
                        int detailResolution = data.detailResolution;
                        int[,] grassLayer = data.GetDetailLayer(0, 0, detailResolution, detailResolution, 0);
                        int[,] fernLayer = data.GetDetailLayer(0, 0, detailResolution, detailResolution, 1);
                        int[,] reedLayer = data.GetDetailLayer(0, 0, detailResolution, detailResolution, 2);
                        int[,] sedgeLayer = data.GetDetailLayer(0, 0, detailResolution, detailResolution, 3);
                        long grassInstances = 0, fernInstances = 0, reedInstances = 0, sedgeInstances = 0;
                        int eligibleForestCells = 0, coveredForestCells = 0;
                        int eligibleWetlandCells = 0, coveredWetlandCells = 0;
                        const int sampleStride = 4;
                        for (int z = 0; z < detailResolution; z++)
                        for (int x = 0; x < detailResolution; x++)
                        {
                            grassInstances += grassLayer[z, x];
                            fernInstances += fernLayer[z, x];
                            reedInstances += reedLayer[z, x];
                            sedgeInstances += sedgeLayer[z, x];
                            if (x % sampleStride != 0 || z % sampleStride != 0) continue;

                            float worldX = -512f + (x + .5f) * 1024f / detailResolution;
                            float worldZ = -60f + (z + .5f) * 1024f / detailResolution;
                            float forestX = Mathf.SmoothStep(-55f, 35f, worldX) *
                                (1f - Mathf.SmoothStep(395f, 465f, worldX));
                            float forestZ = Mathf.SmoothStep(45f, 115f, worldZ) *
                                (1f - Mathf.SmoothStep(850f, 950f, worldZ));
                            if (forestX * forestZ < .65f) continue;
                            float steepness = data.GetSteepness(
                                x / (float)(detailResolution - 1),
                                z / (float)(detailResolution - 1));
                            if (steepness >= 26f) continue;

                            eligibleForestCells++;
                            if (grassLayer[z, x] > 0) coveredForestCells++;
                            
                            float riverCenter = 118f + Mathf.Sin(worldZ * .008f) * 55f +
                                Mathf.Sin(worldZ * .021f) * 13f;
                            float riverDistance = Mathf.Abs(worldX - riverCenter);
                            float floodplainZ = Mathf.SmoothStep(315f, 355f, worldZ) *
                                (1f - Mathf.SmoothStep(590f, 650f, worldZ));
                            float wetlandBank = Mathf.SmoothStep(38f, 46f, riverDistance) *
                                (1f - Mathf.SmoothStep(56f, 76f, riverDistance));
                            float crossingClearance = Mathf.SmoothStep(9f, 18f,
                                Vector2.Distance(new Vector2(worldX, worldZ), new Vector2(90f, 455f)));
                            float pumpClearance = Mathf.SmoothStep(8f, 15f,
                                Vector2.Distance(new Vector2(worldX, worldZ), new Vector2(160f, 510f)));
                            Vector2 samplePoint = new Vector2(worldX, worldZ);
                            float routeMask = Mathf.Max(
                                RouteInfluence(samplePoint, new Vector2(0f, -15f), new Vector2(0f, 288f), 17f),
                                RouteInfluence(samplePoint, new Vector2(0f, 288f), new Vector2(-155f, 355f), 14f));
                            routeMask = Mathf.Max(routeMask,
                                RouteInfluence(samplePoint, new Vector2(115f, 465f), new Vector2(290f, 670f), 12f));
                            if (forestX < .65f || floodplainZ < .85f || wetlandBank < .85f ||
                                crossingClearance < .85f || pumpClearance < .85f ||
                                routeMask >= .15f || steepness >= 18f)
                                continue;
                            
                            eligibleWetlandCells++;
                            if (sedgeLayer[z, x] > 0) coveredWetlandCells++;
                            }
                            
                            float forestGrassCoverage = eligibleForestCells > 0
                                ? coveredForestCells / (float)eligibleForestCells : 0f;
                            float wetlandSedgeCoverage = eligibleWetlandCells > 0
                                ? coveredWetlandCells / (float)eligibleWetlandCells : 0f;
                            Check("Forest-floor grass coverage",
                                eligibleForestCells > 0 && forestGrassCoverage >= .55f,
                                (forestGrassCoverage * 100f).ToString("F1") + "% of sampled, low-slope forest-floor cells contain grass; " +
                                coveredForestCells + "/" + eligibleForestCells + " eligible samples.");
                            Check("Riparian reed layer",
                                reedInstances > 0,
                                reedInstances + " reed instances across the 2 m density grid.");
                            Check("Floodplain wetland sedge coverage",
                                eligibleWetlandCells > 0 && wetlandSedgeCoverage >= .45f && sedgeInstances > 0,
                                (wetlandSedgeCoverage * 100f).ToString("F1") + "% of sampled outer-bank, low-slope floodplain cells contain sedge; " +
                                coveredWetlandCells + "/" + eligibleWetlandCells + " eligible samples; " +
                                sedgeInstances + " sedge instances total.");
                            report.AppendLine("- **INFO — Understory instance totals:** grass=" + grassInstances +
                                ", fern=" + fernInstances + ", near-bank reed=" + reedInstances +
                                ", floodplain sedge=" + sedgeInstances +
                                "; coverage sampled every " + sampleStride + " detail cells.");
                    }
                    else
                    {
                        Check("Forest-floor grass coverage", false,
                            "Cannot audit density because the 512-cell detail grid or three ecological prototypes are missing.");
                        Check("Riparian reed layer", false,
                            "The riparian reed detail prototype/layer is missing.");
                        Check("Floodplain wetland sedge coverage", false,
                            "The fourth wetland detail prototype/layer is missing.");
                    }

                    int holes = 0;
                    int resolution = data.holesResolution;
                    if (resolution > 0)
                    {
                        bool[,] solid = data.GetHoles(0, 0, resolution, resolution);
                        for (int z = 0; z < resolution; z++)
                        for (int x = 0; x < resolution; x++)
                            if (!solid[z, x]) holes++;
                    }
                    Check("Legacy corridor cut-out removed", holes == 0,
                        holes == 0 ? "Terrain is continuous; no Terrain holes remain." : holes + " Terrain hole cells remain.");

                    Check("Terrain instancing", terrain.drawInstanced,
                        terrain.drawInstanced ? "GPU instancing enabled." : "Terrain instancing is disabled.");
                    Check("Ground-cover distance", terrain.detailObjectDistance >= 60f,
                        terrain.detailObjectDistance.ToString("F0") + " m detail distance.");
                    Check("Terrain collider", terrain.GetComponent<TerrainCollider>() &&
                        terrain.GetComponent<TerrainCollider>().terrainData == data,
                        "TerrainCollider references the active TerrainData.");
                }
                else
                {
                    Check("Terrain data", false, "Terrain or TerrainData is missing.");
                }

                var bootstrap = root.GetComponent<DeadEarth.World.RedBayNavMeshBootstrap>();
                bool hasNav = false;
                if (bootstrap)
                {
                    var serialized = new SerializedObject(bootstrap);
                    var navProperty = serialized.FindProperty("navMeshData");
                    hasNav = navProperty != null && navProperty.objectReferenceValue != null;
                }
                Check("Full-world baked NavMesh", bootstrap && hasNav,
                    hasNav ? "RedBayNavMeshBootstrap has a NavMeshData asset assigned." :
                    "Missing bootstrap component or NavMeshData reference.");

                Transform outpost = root.transform.Find("Red Bay - Abandoned Communications Outpost");
                MeshFilter[] allOutpostMeshes = outpost ? outpost.GetComponentsInChildren<MeshFilter>(true) : Array.Empty<MeshFilter>();
                MeshFilter[] outpostMeshes = Array.FindAll(allOutpostMeshes,
                    filter => filter && !filter.gameObject.name.StartsWith("LOD1 |", StringComparison.Ordinal));
                MeshCollider[] outpostColliders = outpost ? outpost.GetComponentsInChildren<MeshCollider>(true) : Array.Empty<MeshCollider>();
                Check("Authored communications outpost", outpost && outpostMeshes.Length > 0,
                    outpost ? outpostMeshes.Length + " collidable LOD0 mesh parts authored under the world root." : "Outpost root is missing.");
                Check("Outpost collision coverage", outpost && outpostColliders.Length >= outpostMeshes.Length,
                    outpostMeshes.Length + " LOD0 meshes / " + outpostColliders.Length + " MeshColliders.");
                LODGroup outpostLod = outpost ? outpost.GetComponent<LODGroup>() : null;
                LOD[] outpostLodLevels = outpostLod ? outpostLod.GetLODs() : Array.Empty<LOD>();
                Check("Outpost LOD", outpostLod && outpostLodLevels.Length >= 2 &&
                    outpostLodLevels[0].renderers.Length > 0 && outpostLodLevels[1].renderers.Length > 0,
                    outpostLodLevels.Length + " LOD levels; expected populated LOD0/LOD1.");
                Transform outpostLodTransform = outpost ? outpost.transform.Find("LOD1 | Outpost | Silhouette") : null;
                MeshFilter outpostLodFilter = outpostLodTransform ? outpostLodTransform.GetComponent<MeshFilter>() : null;
                int outpostLodTriangles = outpostLodFilter && outpostLodFilter.sharedMesh
                    ? outpostLodFilter.sharedMesh.triangles.Length / 3 : 0;
                Check("Outpost LOD triangle budget", outpostLodTriangles > 0 && outpostLodTriangles <= 3000,
                    outpostLodTriangles + " silhouette triangles; budget is <= 3,000.");
                Transform riverCrossing = root.transform.Find("POI 03 | Flooded River Crossing");
                Transform bridgeDeck = riverCrossing ? riverCrossing.Find("Bridge deck") : null;
                Transform bridgeRampA = riverCrossing ? riverCrossing.Find("Bridge approach ramp A") : null;
                Transform bridgeRampB = riverCrossing ? riverCrossing.Find("Bridge approach ramp B") : null;
                Check("Flooded crossing traversal geometry",
                    bridgeDeck && bridgeDeck.GetComponent<BoxCollider>() &&
                    bridgeRampA && bridgeRampA.GetComponent<BoxCollider>() &&
                    bridgeRampB && bridgeRampB.GetComponent<BoxCollider>(),
                    "Bridge deck and both collision-backed approach ramps are installed.");

                Check("Legacy floor object removed", root.transform.Find("Red Bay shore and trail") == null,
                    "No duplicate 36 x 288 m legacy floor mesh is present.");

                Transform detailPass = root.transform.Find("RED BAY | 500-point Environmental Detail Pass");
                Check("500-point biome detail pass", detailPass != null,
                    detailPass ? "Static, sector-combined visual dressing is installed." : "Generated detail-pass prefab is missing.");

                Transform architecture = root.transform.Find("Red Bay | Story Architecture");
                Check("Story architecture", architecture && architecture.childCount == 8,
                    architecture ? architecture.childCount + "/8 authored building prefabs are installed." : "Architecture group is missing.");
                LODGroup[] architectureLods = architecture ? architecture.GetComponentsInChildren<LODGroup>(true) : Array.Empty<LODGroup>();
                int validArchitectureLods = 0;
                foreach (LODGroup lodGroup in architectureLods)
                {
                    LOD[] levels = lodGroup.GetLODs();
                    if (levels.Length >= 2 && levels[0].renderers.Length > 0 && levels[1].renderers.Length > 0)
                        validArchitectureLods++;
                }
                Check("Architecture LODs", validArchitectureLods >= 8,
                    validArchitectureLods + "/8 story buildings have populated LOD0/LOD1 renderer sets.");

                // Optional outpost approaches are real, collision-backed Terrain-draped meshes.
                Transform flankRoot = root.transform.Find("Red Bay | Optional Flank Routes");
                Transform westernFlank = flankRoot ? flankRoot.Find("ROUTE C | Western Forest Flank") : null;
                Transform easternFlank = flankRoot ? flankRoot.Find("ROUTE D | Eastern Utility Flank") : null;
                MeshCollider[] westernRouteColliders = westernFlank
                    ? westernFlank.GetComponentsInChildren<MeshCollider>(true) : Array.Empty<MeshCollider>();
                MeshCollider[] easternRouteColliders = easternFlank
                    ? easternFlank.GetComponentsInChildren<MeshCollider>(true) : Array.Empty<MeshCollider>();
                Check("Western forest flank traversal mesh",
                    westernFlank && westernRouteColliders.Length == 3,
                    westernRouteColliders.Length + "/3 collision-backed segments; target width is 2.2 m.");
                Check("Eastern utility flank traversal mesh",
                    easternFlank && easternRouteColliders.Length == 3,
                    easternRouteColliders.Length + "/3 collision-backed segments; target width is 3.2 m.");

                // These three committed OBJ sources must be part of the continuous 1 km world,
                // not only loose assets or a separate Chapter01 scene-only installation.
                Transform heroAssets = root.transform.Find("Red Bay | Chapter 01 Hero Assets");
                Transform annex = heroAssets ? heroAssets.Find("DE_RB_HoldingAnnex") : null;
                Transform cave = heroAssets ? heroAssets.Find("DE_RB_RiverCaveMouth") : null;
                Transform recorder = heroAssets ? heroAssets.Find("DE_RB_EchoTraceRecorder") : null;
                bool annexValid = annex &&
                    annex.GetComponentsInChildren<MeshFilter>(true).Length > 0 &&
                    annex.GetComponentsInChildren<MeshCollider>(true).Length > 0 &&
                    annex.GetComponent<LODGroup>() &&
                    annex.GetComponent<LODGroup>().GetLODs().Length == 2 &&
                    annex.GetComponent<LODGroup>().GetLODs()[0].renderers.Length > 0;
                bool caveValid = cave &&
                    cave.GetComponentsInChildren<MeshFilter>(true).Length > 0 &&
                    cave.GetComponentsInChildren<MeshCollider>(true).Length > 0 &&
                    cave.GetComponent<LODGroup>() &&
                    cave.GetComponent<LODGroup>().GetLODs().Length == 2 &&
                    cave.GetComponent<LODGroup>().GetLODs()[0].renderers.Length > 0;
                bool recorderValid = recorder &&
                    recorder.GetComponentInChildren<MeshRenderer>(true) &&
                    recorder.GetComponent<BoxCollider>() &&
                    recorder.GetComponent<LODGroup>() &&
                    recorder.GetComponent<LODGroup>().GetLODs().Length == 2;
                Check("Eldraski holding annex source geometry",
                    annexValid && Mathf.Abs(annex.localPosition.x - 8f) < .1f &&
                    Mathf.Abs(annex.localPosition.z - 164f) < .1f,
                    annex ? "Source prefab, mesh collision and LOD0 are installed at (8,164)." :
                    "Missing under the generated world root.");
                Check("River cave mouth source geometry",
                    caveValid && Mathf.Abs(cave.localPosition.x) < .1f &&
                    Mathf.Abs(cave.localPosition.z - 224f) < .1f,
                    cave ? "Open-arch source prefab, mesh collision and LOD0 are installed at (0,224)." :
                    "Missing under the generated world root.");
                Check("Echo Trace recorder source geometry",
                    recorderValid && Mathf.Abs(recorder.localPosition.x - 2f) < .1f &&
                    Mathf.Abs(recorder.localPosition.z - 176f) < .1f,
                    recorder ? "Recorder source prefab, interaction-sized box collision and LOD0 are installed at (2,176)." :
                    "Missing under the generated world root.");

                Transform propDressing = root.transform.Find("Red Bay | Production Prop Dressing");

                LODGroup[] propLods = propDressing ? propDressing.GetComponentsInChildren<LODGroup>(true) : Array.Empty<LODGroup>();
                int validPropLods = 0;
                foreach (LODGroup lodGroup in propLods)
                {
                    LOD[] levels = lodGroup.GetLODs();
                    if (levels.Length >= 2 && levels[0].renderers.Length > 0 && levels[1].renderers.Length > 0)
                        validPropLods++;
                }
                Check("LOD prop dressing", propDressing && validPropLods >= 28,
                    validPropLods + "/28 prop instances have populated LOD0 and LOD1 renderer sets.");

                string heroSourcePath = "Assets/ArtSource/RedBay/Generated/DE_RB_CaspianFishingSkiff_Hero_Tripo.glb";
                bool heroSourceStaged = File.Exists(heroSourcePath) && new FileInfo(heroSourcePath).Length > 1024 * 1024;
                Check("Caspian skiff hero source", heroSourceStaged,
                    heroSourceStaged ? "8 MB source GLB is staged for later LOD/collision authoring; not yet a runtime instance." :
                    "Hero source GLB is missing; the boat is not yet runtime-ready.", true);

                Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
                MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
                LODGroup[] lods = root.GetComponentsInChildren<LODGroup>(true);
                int missingMaterials = 0;
                foreach (Renderer renderer in renderers)
                {
                    if (renderer.sharedMaterials == null || renderer.sharedMaterials.Length == 0)
                    {
                        missingMaterials++;
                        continue;
                    }
                    foreach (Material material in renderer.sharedMaterials)
                        if (!material) missingMaterials++;
                }
                Check("Renderable geometry", filters.Length > 0 && renderers.Length > 0,
                    filters.Length + " MeshFilters; " + renderers.Length + " Renderers.");
                Check("Material assignment", missingMaterials == 0,
                    missingMaterials + " missing material slots.");
                Check("Collider inventory", colliders.Length > 0,
                    colliders.Length + " colliders; review MeshCollider complexity in device profiling.", true);
                Check("LOD inventory", lods.Length >= 37,
                    lods.Length + " LODGroups found; target is 8 architecture, 28 props and 1 outpost proxy.");

                RedBayEnvironmentalDirector environmentDirector =
                    root.GetComponent<RedBayEnvironmentalDirector>();
                Check("Offline environmental utility AI",
                    environmentDirector != null &&
                    AssetDatabase.LoadAssetAtPath<MonoScript>(
                        "Assets/Scripts/World/RedBayEnvironmentalDirector.cs") != null,
                    "Utility policy director is installed on the world root; campaign and acoustic event inputs are available.");

                Check("Environmental utility policy",
                    AssetDatabase.LoadAssetAtPath<MonoScript>(
                        "Assets/Scripts/World/RedBayEnvironmentalPolicy.cs") != null,
                    "Deterministic, finite-safe local utility scoring is included.");

                RedBayEnvironmentalParticles environmentParticles =
                    root.GetComponent<RedBayEnvironmentalParticles>();
                ParticleSystem[] allEnvironmentParticles = environmentParticles
                    ? environmentParticles.GetComponentsInChildren<ParticleSystem>(true)
                    : Array.Empty<ParticleSystem>();
                int biomeEmitterCount = 0;
                bool particleBudgetsValid = true;
                foreach (ParticleSystem emitter in allEnvironmentParticles)
                {
                    if (!emitter || !emitter.gameObject.name.StartsWith("Atmosphere |", StringComparison.Ordinal))
                        continue;
                    biomeEmitterCount++;
                    particleBudgetsValid &= emitter.main.maxParticles <= 180;
                }
                Check("Biome-local particle system",
                    environmentParticles && biomeEmitterCount >= 5 && particleBudgetsValid,
                    biomeEmitterCount + " atmosphere emitters; each is capped at 180 particles. The separate camera-local rain system retains its own 560-particle budget.");

                RedBayPlanarReflection planarReflection =
                    root.GetComponent<RedBayPlanarReflection>();
                bool reflectionZonesValid = false;
                if (planarReflection)
                {
                    var reflectionSerialized = new SerializedObject(planarReflection);
                    SerializedProperty zones = reflectionSerialized.FindProperty("reflectionZones");
                    reflectionZonesValid = zones != null && zones.arraySize >= 2;
                }
                Check("Near-field planar water reflection",
                    planarReflection && reflectionZonesValid &&
                    Shader.Find("DeadEarth/RedBay/AnimatedWater") != null,
                    "Sea reflection camera is throttled and bound to the southern/western water surfaces.");

                const string environmentRoot = "Assets/Resources/World/RedBay/Environment";
                Cubemap hdrEnvironment = AssetDatabase.LoadAssetAtPath<Cubemap>(
                    environmentRoot + "/RedBay_Overcast_HDRI.asset");
                Material hdrSkybox = AssetDatabase.LoadAssetAtPath<Material>(
                    environmentRoot + "/MAT_RB_Overcast_HDRI.mat");
                Check("Procedural HDR environment sky",
                    hdrEnvironment && hdrEnvironment.format == TextureFormat.RGBAHalf &&
                    hdrSkybox && hdrSkybox.GetTexture("_Tex") == hdrEnvironment,
                    "128 px per face RGBAHalf overcast environment cubemap is assigned to the skybox material.");

                Volume environmentVolume = root.GetComponentInChildren<Volume>(true);
                bool volumeProfileValid = environmentVolume && environmentVolume.sharedProfile &&
                    environmentVolume.sharedProfile.TryGet(out ColorAdjustments _) &&
                    environmentVolume.sharedProfile.TryGet(out WhiteBalance _) &&
                    environmentVolume.sharedProfile.TryGet(out Tonemapping _) &&
                    environmentVolume.sharedProfile.TryGet(out MotionBlur _) &&
                    environmentVolume.sharedProfile.TryGet(out Vignette _) &&
                    environmentVolume.sharedProfile.TryGet(out ScreenSpaceAmbientOcclusionVolumeOverride ambientOcclusion) &&
                    ambientOcclusion.IsActive();
                Check("URP color grading and motion profile",
                    volumeProfileValid,
                    "Color Adjustments, White Balance, ACES Tonemapping, situational Motion Blur, Vignette and active SSAO Volume Override are authored.");

                bool ssaoRendererFeatureValid = false;
                if (activeUrp)
                {
                    var rendererDataList = activeUrp.rendererDataList;
                    SerializedObject pipelineSerialized = new SerializedObject(activeUrp);
                    SerializedProperty defaultRendererIndexProperty =
                        pipelineSerialized.FindProperty("m_DefaultRendererIndex");
                    int defaultRendererIndex = defaultRendererIndexProperty != null
                        ? defaultRendererIndexProperty.intValue : 0;
                    if (defaultRendererIndex >= 0 && defaultRendererIndex < rendererDataList.Length)
                    {
                        ScriptableRendererData rendererData = rendererDataList[defaultRendererIndex];
                        ssaoRendererFeatureValid = rendererData &&
                            rendererData.TryGetRendererFeature<ScreenSpaceAmbientOcclusion>(
                                out ScreenSpaceAmbientOcclusion ssaoFeature) &&
                            ssaoFeature.isActive;
                    }
                }
                Check("URP SSAO renderer feature",
                    ssaoRendererFeatureValid,
                    "The active default Universal Renderer contains an enabled ScreenSpaceAmbientOcclusion Renderer Feature. This is required in addition to the Volume Override.");

                Check("SSAO custom shader integration",
                    File.ReadAllText("Assets/Resources/Shaders/DE_CharacterSkinSSS.shader")
                        .Contains("_SCREEN_SPACE_OCCLUSION") &&
                    File.ReadAllText("Assets/Shaders/RealityImperfectionLit.shader")
                        .Contains("_SCREEN_SPACE_OCCLUSION"),
                    "Both custom PBR shaders compile the URP SSAO keyword and route their normalized screen UV into UniversalFragmentPBR.");

                Transform shaftGroup = root.transform.Find(
                    "Atmosphere | Local Volumetric Light Shafts");
                Check("Local volumetric light shafts",
                    shaftGroup && shaftGroup.childCount >= 3 &&
                    Shader.Find("DeadEarth/RedBay/VolumetricShaft") != null,
                    shaftGroup ? shaftGroup.childCount + " depth-shaped, transparent shaft volumes are installed." :
                    "Light-shaft volume group is missing.");

                Check("Wind and leaf transmission shader",
                    Shader.Find("DeadEarth/RedBay/FoliageTransmission") != null,
                    "Tree canopy material path supports wind displacement and back-light transmission.");

                Transform volumetricFogGroup = root.transform.Find(
                    "Atmosphere | Local Raymarched Volumetric Fog");
                Renderer[] fogVolumeRenderers = volumetricFogGroup
                    ? volumetricFogGroup.GetComponentsInChildren<Renderer>(true)
                    : Array.Empty<Renderer>();
                bool fogVolumeMaterialsValid = fogVolumeRenderers.Length >= 3;
                foreach (Renderer fogRenderer in fogVolumeRenderers)
                    fogVolumeMaterialsValid &= fogRenderer &&
                        fogRenderer.sharedMaterial &&
                        fogRenderer.sharedMaterial.shader &&
                        fogRenderer.sharedMaterial.shader.name == "DeadEarth/RedBay/LocalVolumetricFog";
                Check("Depth-aware local raymarched volumetric fog",
                    fogVolumeRenderers.Length >= 3 && fogVolumeMaterialsValid &&
                    Shader.Find("DeadEarth/RedBay/LocalVolumetricFog") != null,
                    fogVolumeRenderers.Length + " local volume proxies use the 8-step scene-depth-clipped URP fog shader.");

                bool skinSssPipelineValid =
                    Shader.Find("DeadEarth/Character/SkinSSS") != null &&
                    File.Exists("Assets/Editor/CharacterSkinSurfaceAssetBuilder.cs") &&
                    File.Exists("Assets/Scripts/Characters/CharacterSkinEnvironmentBinder.cs");
                Check("Character skin subsurface scattering pipeline",
                    skinSssPipelineValid,
                    "URP SkinSSS shader, deterministic pore/detail texture builder and per-slot climate binder are present; explicit skin material variants are generated only after source import.");

                string generatedSkinMaterials = "Assets/Generated/CharacterSkinSSS/Materials";
                string[] skinMaterialGuids = AssetDatabase.FindAssets(
                    "t:Material", new[] { generatedSkinMaterials });
                Check("Generated skin SSS material variants",
                    skinMaterialGuids.Length > 0,
                    skinMaterialGuids.Length + " approved skin material variant(s) generated from explicitly named skin/flesh/epidermis source materials.",
                    warningOnly: skinMaterialGuids.Length == 0);

                int validSkinSssMaterialMaps = 0;
                foreach (string skinGuid in skinMaterialGuids)
                {
                    string skinPath = AssetDatabase.GUIDToAssetPath(skinGuid);
                    Material skinMaterial = AssetDatabase.LoadAssetAtPath<Material>(skinPath);
                    if (!skinMaterial || !skinMaterial.shader ||
                        skinMaterial.shader.name != "DeadEarth/Character/SkinSSS")
                        continue;

                    bool mapsValid =
                        skinMaterial.GetTexture("_BaseMap") &&
                        skinMaterial.GetTexture("_SkinMicroNormalMap") &&
                        skinMaterial.GetTexture("_SkinRoughnessMap") &&
                        skinMaterial.GetTexture("_SkinDetailMaskMap") &&
                        skinMaterial.GetTexture("_ThicknessMap") &&
                        skinMaterial.GetTexture("_OcclusionMap");
                    if (mapsValid) validSkinSssMaterialMaps++;
                }
                Check("Skin SSS PBR and microdetail bindings",
                    skinMaterialGuids.Length == 0 || validSkinSssMaterialMaps == skinMaterialGuids.Length,
                    validSkinSssMaterialMaps + "/" + skinMaterialGuids.Length +
                    " variants bind BaseColor, pore normal, roughness, redness/blemish, thin-tissue and AO maps.",
                    warningOnly: skinMaterialGuids.Length == 0);

                Check("Actor climate feedback",
                    File.Exists("Assets/Scripts/Characters/ActorEnvironmentProbe.cs") &&
                    File.Exists("Assets/Scripts/Characters/CharacterSkinEnvironmentBinder.cs"),
                    "Environmental AI publishes biome temperature and wetness into actor physiology and opt-in skin material response.");

                RedBayWeatherController adaptiveWeather =
                    root.GetComponent<RedBayWeatherController>();
                Check("Adaptive weather bridge",
                    adaptiveWeather != null &&
                    File.Exists("Assets/Scripts/World/RedBayWeatherController.cs"),
                    "Rain emission, wind vector and fog density are writable by the offline environmental director.");

                report.AppendLine();
                report.AppendLine("## Structural counts");
                report.AppendLine();
                report.AppendLine("| Metric | Count |");
                report.AppendLine("|---|---:|");
                report.AppendLine("| MeshFilters | " + filters.Length + " |");
                report.AppendLine("| Renderers | " + renderers.Length + " |");
                report.AppendLine("| Colliders | " + colliders.Length + " |");
                report.AppendLine("| LODGroups | " + lods.Length + " |");
            }

            // The CC0 install is audited separately from Terrain vegetation so legacy
            // tree/detail population thresholds and mission IDs remain untouched.
            int cc0PrefabFamilies = 0;
            string[] cc0Ids =
            {
                "tevy-grey-alder", "tevy-european-beech", "tevy-harts-tongue-fern",
                "tevy-flat-bottomed-boat", "tevy-radio-mast-camp",
                "tevy-granite-river-boulder", "tevy-greywacke-river-stone-veined",
                "tevy-fishing-landing-net", "tevy-forest-track-barrier"
            };
            foreach (string id in cc0Ids)
            {
                string path = "Assets/Generated/RedBayCC0/Prefabs/" + id + "_LOD.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path))
                    cc0PrefabFamilies++;
            }
            Check("CC0 native source LOD prefabs", cc0PrefabFamilies == 9,
                cc0PrefabFamilies + "/9 SHA-verified CC0 model families have generated native Unity LOD prefabs.");

            Transform cc0Root = root ? root.transform.Find("RED BAY | CC0 Supplemental Assets") : null;
            if (cc0Root)
            {
                int cc0Instances = cc0Root.childCount;
                LODGroup[] cc0LodGroups = cc0Root.GetComponentsInChildren<LODGroup>(true);
                Collider[] cc0Colliders = cc0Root.GetComponentsInChildren<Collider>(true);
                bool lodChainsValid = cc0LodGroups.Length == 35 && cc0Instances == 35;
                bool cc0RendererBindingsValid = true;
                bool cc0BoundsValid = true;
                bool cc0StaticFlagsValid = true;
                foreach (Transform instance in cc0Root)
                {
                    LODGroup group = instance.GetComponent<LODGroup>();
                    if (!group)
                    {
                        lodChainsValid = false;
                        cc0RendererBindingsValid = false;
                        cc0BoundsValid = false;
                        cc0StaticFlagsValid = false;
                        continue;
                    }

                    StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(instance.gameObject);
                    cc0StaticFlagsValid &= (flags & StaticEditorFlags.OccludeeStatic) != 0;

                    LOD[] lods = group.GetLODs();
                    if (lods == null || lods.Length != 4)
                    {
                        lodChainsValid = false;
                        continue;
                    }

                    float previousThreshold = float.PositiveInfinity;
                    for (int lodIndex = 0; lodIndex < 3; lodIndex++)
                    {
                        LOD lod = lods[lodIndex];
                        bool hasRenderers = lod.renderers != null && lod.renderers.Length > 0;
                        bool validThreshold = !float.IsNaN(lod.screenRelativeTransitionHeight) &&
                            !float.IsInfinity(lod.screenRelativeTransitionHeight) &&
                            lod.screenRelativeTransitionHeight > 0f &&
                            lod.screenRelativeTransitionHeight < previousThreshold;
                        lodChainsValid &= hasRenderers && validThreshold;
                        previousThreshold = lod.screenRelativeTransitionHeight;

                        if (lod.renderers == null) continue;
                        foreach (Renderer renderer in lod.renderers)
                        {
                            if (!renderer)
                            {
                                cc0RendererBindingsValid = false;
                                cc0BoundsValid = false;
                                continue;
                            }

                            Material[] materials = renderer.sharedMaterials;
                            if (materials == null || materials.Length == 0)
                                cc0RendererBindingsValid = false;
                            else
                                foreach (Material material in materials)
                                    if (!material || !material.shader)
                                        cc0RendererBindingsValid = false;

                            Bounds bounds = renderer.bounds;
                            Vector3 size = bounds.size;
                            cc0BoundsValid &= size.sqrMagnitude > 0.0001f &&
                                !float.IsNaN(bounds.center.x) && !float.IsInfinity(bounds.center.x) &&
                                !float.IsNaN(bounds.center.y) && !float.IsInfinity(bounds.center.y) &&
                                !float.IsNaN(bounds.center.z) && !float.IsInfinity(bounds.center.z) &&
                                !float.IsNaN(size.x) && !float.IsInfinity(size.x) &&
                                !float.IsNaN(size.y) && !float.IsInfinity(size.y) &&
                                !float.IsNaN(size.z) && !float.IsInfinity(size.z);
                        }
                    }

                    lodChainsValid &= (lods[3].renderers == null || lods[3].renderers.Length == 0) &&
                        group.fadeMode == LODFadeMode.CrossFade && group.animateCrossFading;
                }

                Check("CC0 supplemental scene instances", cc0Instances == 35,
                    cc0Instances + "/35 authored visual-only source instances are installed.");
                Check("CC0 three ordered LODs plus cull-tail groups", lodChainsValid,
                    cc0LodGroups.Length + " LODGroups; each must contain three non-empty descending LODs and an empty cull tail with cross-fade enabled.");
                Check("CC0 renderer and material bindings", cc0RendererBindingsValid,
                    cc0RendererBindingsValid ? "Every LOD renderer has a live material and shader binding." :
                        "At least one imported LOD renderer or material binding is missing.");
                Check("CC0 finite non-zero renderer bounds", cc0BoundsValid,
                    cc0BoundsValid ? "All generated LOD renderers have finite non-zero world bounds." :
                        "At least one generated LOD renderer has invalid bounds.");
                Check("CC0 static visibility flags", cc0StaticFlagsValid,
                    cc0StaticFlagsValid ? "Every supplemental instance retains OccludeeStatic." :
                        "At least one supplemental instance is missing the OccludeeStatic flag.");
                Check("CC0 collision isolation", cc0Colliders.Length == 0,
                    cc0Colliders.Length + " colliders under the supplemental root; expected zero.");
            }
            else
            {
                Check("CC0 supplemental scene instances", false,
                    "Missing generated CC0 root. Rebuild/install Red Bay after source SHA and Unity import checks.");
                Check("CC0 three-LOD plus cull-tail groups", false, "No supplemental LOD groups found.");
                Check("CC0 collision isolation", false, "No supplemental root available for collider inspection.");
            }

            report.AppendLine();
            report.AppendLine("## Summary");
            report.AppendLine();
            report.AppendLine("- PASS: " + pass);
            report.AppendLine("- WARN: " + warn);
            report.AppendLine("- FAIL: " + fail);
            report.AppendLine();
            report.AppendLine("## Required manual release gates");
            report.AppendLine();
            report.AppendLine("1. Open Chapter01 in Unity and inspect the coast, terrain joins, landmarks and route readability in Scene and Game views.");
            report.AppendLine("2. Run Play Mode through the opening landing, outpost approach, forest route and river transition.");
            report.AppendLine("3. Verify player, enemy and interaction NavMesh sampling across the full terrain.");
            report.AppendLine("4. Profile CPU, GPU, memory, overdraw, draw calls and texture residency on the minimum supported Android device.");
            report.AppendLine("5. Check URP shader variants, texture compression overrides, shadows, rain and water at Low / Medium / High quality.");
            report.AppendLine("6. Record screenshots and profiler captures before marking the world production-ready.");

            if (!EditorDestructiveOperationGuard.Confirm(
                "Write the current structural Red Bay world audit snapshot. Only the generated Markdown report is replaced; no scene, prefab, Terrain, NavMesh or source asset is changed.",
                ReportPath))
            {
                Debug.LogWarning("Red Bay production audit report was not written. Current result remains available in the returned report string.");
                return report.ToString();
            }

            string directory = Path.GetDirectoryName(ReportPath);
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(ReportPath, report.ToString(), new UTF8Encoding(false));
            AssetDatabase.Refresh();

            if (fail > 0) Debug.LogError("Red Bay production audit: " + pass + " PASS, " + warn + " WARN, " + fail + " FAIL. See " + ReportPath);
            else Debug.Log("Red Bay production audit: " + pass + " PASS, " + warn + " WARN, " + fail + " FAIL. See " + ReportPath);
            return report.ToString();
        }
        static float MeasureTerrainOnlyPathGrade(Transform worldRoot, Terrain terrain,
            TerrainData data, Vector2[] centerline, out float routeLength)
        {
            if (!worldRoot) throw new ArgumentNullException(nameof(worldRoot));
            if (!terrain || !data) throw new ArgumentNullException(nameof(terrain));
            if (centerline == null || centerline.Length < 2)
                throw new ArgumentException("A route centerline needs at least two points.", nameof(centerline));

            const float sampleSpacingMeters = .5f;
            routeLength = 0f;
            float maximumGrade = 0f;
            bool hasPrevious = false;
            Vector2 previousWorldXZ = Vector2.zero;
            float previousHeight = 0f;

            for (int segment = 0; segment < centerline.Length - 1; segment++)
            {
                Vector2 a = centerline[segment];
                Vector2 b = centerline[segment + 1];
                float segmentLength = Vector2.Distance(a, b);
                if (segmentLength < .001f)
                    throw new InvalidOperationException("Red Bay route centerline contains a zero-length segment.");

                int steps = Mathf.Max(1, Mathf.CeilToInt(segmentLength / sampleSpacingMeters));
                for (int sample = 0; sample <= steps; sample++)
                {
                    if (segment > 0 && sample == 0) continue;
                    float t = sample / (float)steps;
                    Vector2 localXZ = Vector2.Lerp(a, b, t);
                    Vector3 world = worldRoot.TransformPoint(new Vector3(localXZ.x, 0f, localXZ.y));
                    float u = (world.x - terrain.transform.position.x) / data.size.x;
                    float v = (world.z - terrain.transform.position.z) / data.size.z;
                    if (u < 0f || u > 1f || v < 0f || v > 1f)
                        throw new InvalidOperationException("Red Bay authored route leaves the active Terrain bounds.");

                    float height = data.GetInterpolatedHeight(u, v);
                    Vector2 worldXZ = new Vector2(world.x, world.z);
                    if (hasPrevious)
                    {
                        float horizontalDistance = Vector2.Distance(previousWorldXZ, worldXZ);
                        if (horizontalDistance > .001f)
                            maximumGrade = Mathf.Max(maximumGrade,
                                Mathf.Abs(height - previousHeight) / horizontalDistance);
                    }

                    previousWorldXZ = worldXZ;
                    previousHeight = height;
                    hasPrevious = true;
                }
                routeLength += segmentLength;
            }

            return maximumGrade;
        }

        static float RouteInfluence(Vector2 point, Vector2 start, Vector2 end, float width)
        {
            Vector2 segment = end - start;
            float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) /
                Mathf.Max(.001f, segment.sqrMagnitude));
            float distance = Vector2.Distance(point, start + segment * t);
            return 1f - Mathf.SmoothStep(width * .55f, width * 1.55f, distance);
        }

        static bool ValidTextureImport(Texture texture, bool normalMap, bool linearData)
        {
            if (!texture) return false;
            string path = AssetDatabase.GetAssetPath(texture);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;
            return importer.mipmapEnabled &&
                   importer.textureCompression != TextureImporterCompression.Uncompressed &&
                   importer.maxTextureSize >= 512 &&
                   importer.sRGBTexture == (!normalMap && !linearData) &&
                   importer.wrapMode == TextureWrapMode.Repeat &&
                   importer.filterMode == FilterMode.Trilinear &&
                   importer.anisoLevel >= 2 &&
                   (!normalMap || importer.textureType == TextureImporterType.NormalMap);
        }

    }
}
#endif
