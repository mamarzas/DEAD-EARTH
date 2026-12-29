#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Builds the authored Red Bay open-world slice: 1 km terrain, biome layers,
    /// terrain trees, landmark clusters, a Caspian water plane and a baked NavMesh.
    /// All expensive generation happens in the Editor, never on Android startup.
    /// </summary>
    public static class RedBayOpenWorldBuilder
    {
        const string Root = "Assets/Resources/World/RedBay";
        const string Vegetation = Root + "/Vegetation";
        const string Materials = Root + "/Materials";
        const string Layers = Root + "/Layers";
        const int HeightResolution = 1025;
        const int AlphaResolution = 1024;
        const float Width = 1024f;
        const float Length = 1024f;
        const float Height = 220f;
        const float OriginX = -512f;
        const float OriginZ = -60f;
        const float TerrainY = -0.3f;
        const int TreeCount = 2800;
        static readonly Dictionary<int, RedBaySurfaceTextureGenerator.SurfaceMaps> TerrainTextureCache =
            new Dictionary<int, RedBaySurfaceTextureGenerator.SurfaceMaps>();

        // Single, source-reviewed visual candidate for the communications outpost.
        // The source remains outside Resources; this prefab is editor-generated and
        // is included only when the explicit candidate build step has passed.
        const string SatellitePanelSourcePath =
            "Assets/ArtSource/RedBay/Props/SatellitePanelComputer/gun_satellite_panel_computer.glb";
        const string SatellitePanelPrefabFolder =
            "Assets/Generated/RedBaySatellitePanelCandidate/Prefabs";
        const string SatellitePanelPrefabPath =
            SatellitePanelPrefabFolder + "/DE_RB_SatellitePanelComputer_Candidate.prefab";
        const float SatellitePanelTargetWidthMeters = 0.80f;
        static readonly Vector3 SatellitePanelLocalPosition = new Vector3(8f, 1.45f, -3.90f);

        static readonly string[] LayerNames =
            { "Caspian_Pebble", "Wet_Sand", "Forest_Soil", "Hyrcanian_Grass", "Exposed_Limestone" };
        static readonly Color[] LayerColors =
        {
            new Color(.36f,.32f,.25f), new Color(.48f,.40f,.28f),
            new Color(.22f,.19f,.13f), new Color(.20f,.27f,.13f), new Color(.34f,.34f,.31f)
        };

        [Serializable] sealed class OutpostLayout { public OutpostPiece[] placements; }
        [Serializable] sealed class OutpostPiece
        {
            public string asset;
            public float x, y, z, yaw, scale = 1f;
        }

        sealed class ArchitecturePlacement
        {
            public string id;
            public float x, z, yaw, width, depth;
            public bool enterable;
        }

        sealed class PropPlacement
        {
            public string id;
            public float x, z, yaw;
            public bool blocksNavigation;
        }

        struct TerrainPad
        {
            public float x, z, width, depth;
            public TerrainPad(float x, float z, float width, float depth)
            { this.x=x; this.z=z; this.width=width; this.depth=depth; }
        }

        static readonly TerrainPad[] LandmarkPads =
        {
            new TerrainPad(-350f,150f,40f,32f),
            new TerrainPad(365f,825f,24f,18f),
            new TerrainPad(90f,455f,30f,14f),
            new TerrainPad(285f,670f,14f,14f),
            new TerrainPad(-430f,-15f,36f,14f),
            new TerrainPad(-10f,130f,32f,26f)
        };

        static readonly ArchitecturePlacement[] ArchitecturePlacements =
        {
            new ArchitecturePlacement { id="CaspianFisherHouse", x=-370f, z=150f, yaw=28f, width=8.6f, depth=7.2f, enterable=true },
            new ArchitecturePlacement { id="FishingNetShed", x=-330f, z=180f, yaw=92f, width=7.4f, depth=5.8f, enterable=false },
            new ArchitecturePlacement { id="QuarantineCheckpointOffice", x=42f, z=310f, yaw=180f, width=12.5f, depth=8.4f, enterable=false },
            new ArchitecturePlacement { id="RelayServiceHut", x=3f, z=73f, yaw=12f, width=8.2f, depth=6.4f, enterable=true },
            new ArchitecturePlacement { id="FieldClinic", x=-48f, z=260f, yaw=90f, width=13.2f, depth=9.4f, enterable=true },
            new ArchitecturePlacement { id="ForestRangerShelter", x=-190f, z=560f, yaw=32f, width=7.8f, depth=6.8f, enterable=true },
            new ArchitecturePlacement { id="CoastalMaintenanceWarehouse", x=405f, z=850f, yaw=90f, width=18.4f, depth=12.4f, enterable=false },
            new ArchitecturePlacement { id="WaterPumpHouse", x=160f, z=510f, yaw=0f, width=9.4f, depth=7.8f, enterable=false }
        };

        static readonly Vector2[] WesternForestFlankRoute =
        {
            new Vector2(-30f,105f), new Vector2(-52f,130f),
            new Vector2(-45f,158f), new Vector2(-18f,180f)
        };
        static readonly Vector2[] EasternUtilityFlankRoute =
        {
            new Vector2(18f,105f), new Vector2(38f,126f),
            new Vector2(42f,153f), new Vector2(22f,178f)
        };
        const float WesternFlankTrailWidth = 2.2f;
        const float EasternFlankTrailWidth = 3.2f;
        const string HeroPrefabRoot = "Assets/Generated/RedBayChapter01Source/Prefabs";
        const string HeroAssetRootName = "Red Bay | Chapter 01 Hero Assets";
        static readonly string[] HeroAssetIds =
        {
            "DE_RB_HoldingAnnex", "DE_RB_RiverCaveMouth", "DE_RB_EchoTraceRecorder"
        };
        static readonly Vector2[] HeroAssetAnchors =
        {
            new Vector2(8f,164f), new Vector2(0f,224f), new Vector2(2f,176f)
        };

        static readonly PropPlacement[] PropPlacements =
        {
            new PropPlacement { id="CaspianFishCrate", x=-370f, z=138f, yaw=22f },
            new PropPlacement { id="CaspianFishCrate", x=-360f, z=160f, yaw=72f },
            new PropPlacement { id="CaspianFishCrate", x=-344f, z=164f, yaw=138f },
            new PropPlacement { id="NetDryingFrame", x=-322f, z=174f, yaw=88f, blocksNavigation=true },
            new PropPlacement { id="WeatheredBuoy", x=-382f, z=162f, yaw=0f },
            new PropPlacement { id="HempRopeCoil", x=-348f, z=142f, yaw=12f },
            new PropPlacement { id="CoastalCableReel", x=-327f, z=158f, yaw=42f, blocksNavigation=true },
            new PropPlacement { id="OxideFuelDrum", x=-325f, z=190f, yaw=0f },
            new PropPlacement { id="FieldSupplyChest", x=-358f, z=180f, yaw=18f },
            new PropPlacement { id="WreckedSeatFrame", x=-447f, z=-12f, yaw=18f, blocksNavigation=true },
            new PropPlacement { id="FieldSupplyChest", x=-414f, z=-9f, yaw=45f },
            new PropPlacement { id="OxideFuelDrum", x=-438f, z=-2f, yaw=0f },
            new PropPlacement { id="MilitarySandbagCover", x=-28f, z=118f, yaw=90f, blocksNavigation=true },
            new PropPlacement { id="ConcreteRoadBarrier", x=14f, z=112f, yaw=0f, blocksNavigation=true },
            new PropPlacement { id="DieselGenerator", x=13f, z=142f, yaw=90f, blocksNavigation=true },
            new PropPlacement { id="OxideFuelDrum", x=18f, z=148f, yaw=0f },
            new PropPlacement { id="CoastalCableReel", x=-25f, z=138f, yaw=0f, blocksNavigation=true },
            new PropPlacement { id="FieldSupplyChest", x=-22f, z=151f, yaw=15f },
            new PropPlacement { id="ConcreteRoadBarrier", x=110f, z=470f, yaw=0f, blocksNavigation=true },
            new PropPlacement { id="OxideFuelDrum", x=118f, z=466f, yaw=0f },
            new PropPlacement { id="FieldSupplyChest", x=78f, z=480f, yaw=35f },
            new PropPlacement { id="DieselGenerator", x=130f, z=485f, yaw=15f, blocksNavigation=true },
            new PropPlacement { id="MilitarySandbagCover", x=275f, z=655f, yaw=45f, blocksNavigation=true },
            new PropPlacement { id="ConcreteRoadBarrier", x=300f, z=685f, yaw=90f, blocksNavigation=true },
            new PropPlacement { id="DieselGenerator", x=340f, z=830f, yaw=45f, blocksNavigation=true },
            new PropPlacement { id="CoastalCableReel", x=344f, z=812f, yaw=0f, blocksNavigation=true },
            new PropPlacement { id="OxideFuelDrum", x=386f, z=840f, yaw=0f },
            new PropPlacement { id="FieldSupplyChest", x=385f, z=810f, yaw=20f }
        };

        [MenuItem("DEAD-EARTH/World/Assemble Red Bay Open World (1 km)")]
        public static void Build()
        {
            if (!DeadEarthUrpProjectBootstrapper.EnsureProjectPipelineForBuild())
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!EditorDestructiveOperationGuard.Confirm(
                "Rebuild the 1 km Red Bay world. Existing generated terrain, biome layers, NavMesh assets, realism/prop libraries and the same-named world GameObject will be replaced.",
                Root,
                "Assets/Generated/RedBayRealism",
                "Assets/Generated/RedBayPropPack",
                "Assets/Generated/RedBayCC0",
                "Assets/Scenes/(currently open scene — generated world root)",
                Root + "/RedBay_OpenWorld.prefab"))
                return;

            BuildInternal();
        }

        private static void BuildInternal()
        {
            // Fail before removing the previous world if a required source asset or
            // the versioned mathematical terrain profile cannot be prepared.
            RedBayChapter01SourceModelPipeline.EnsureWorldPrefabsBuilt();
            RedBayTerrainMorphology.ReloadAndValidate();
            // Verify every CC0 source hash and generate LOD prefabs before the current world is touched.
            RedBayCC0AssetPipeline.EnsurePrefabsBuilt();
            GameObject previousWorld = GameObject.Find("RED BAY | 1 km Open World");
            if (previousWorld) UnityEngine.Object.DestroyImmediate(previousWorld);

            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/World");
            EnsureFolder(Root);
            EnsureFolder(Vegetation);
            EnsureFolder(Materials);
            EnsureFolder(Layers);

            var data = new TerrainData
            {
                heightmapResolution = HeightResolution,
                alphamapResolution = AlphaResolution,
                size = new Vector3(Width, Height, Length),
                baseMapResolution = 1024
            };
            data.SetHeights(0, 0, BuildHeights());
            data.terrainLayers = BuildLayers();
            data.SetAlphamaps(0, 0, BuildSplatmap(data));
            data.SetDetailResolution(512, 16);

            string dataPath = Root + "/RedBay_OpenWorld_TerrainData.asset";
            AssetDatabase.DeleteAsset(dataPath);
            AssetDatabase.CreateAsset(data, dataPath);

            var root = new GameObject("RED BAY | 1 km Open World");
            var terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = "Caspian Coastal Basin | Terrain";
            terrainObject.transform.SetParent(root.transform, false);
            terrainObject.transform.localPosition = new Vector3(OriginX, TerrainY, OriginZ);
            var terrain = terrainObject.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 5f;
            terrain.basemapDistance = 1100f;
            terrain.treeDistance = 420f;
            terrain.treeBillboardDistance = 110f;
            terrain.treeCrossFadeLength = 24f;
            terrain.treeMaximumFullLODCount = 300;
            terrain.detailObjectDistance = 78f;
            terrain.detailObjectDensity = .38f;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            terrain.allowAutoConnect = false;

            var collider = terrainObject.GetComponent<TerrainCollider>();
            collider.terrainData = data;

            // Generate the authored PBR architecture/material library, LOD prop pack
            // and 500-point static dressing against this exact TerrainData.
            RedBayRealismAssetBuilder.BuildForOpenWorld(terrain);
            RedBayPropPackBuilder.BuildAll();
            RedBayRealismAssetBuilder.InstantiateOpenWorldDetailPass(root.transform);

            AddTerrainTrees(data, terrain);
            AddTerrainDetails(data);
            AddWaterAndRoutes(root.transform, data);
            AddOptionalFlankRoutes(root.transform, data);
            AddLandmarks(root.transform, data);
            AddStormWeather(root.transform);
            RedBayEnvironmentalFrameworkBuilder.Install(root.transform, terrainObject.GetComponent<Terrain>());
            ShoreLandingArtPassBuilder.Build(root.transform);
            int supplementalCc0Count = RedBayCC0AssetPipeline.InstallIntoWorld(root.transform, terrain);

            var terrainNavExclusions = new List<Bounds>();
            var additionalNavSources = new List<NavMeshBuildSource>();
            additionalNavSources.AddRange(AddWorldArchitecture(root.transform, data, terrainNavExclusions));
            additionalNavSources.AddRange(AddPropPackDressing(root.transform, data));
            additionalNavSources.AddRange(AddCommunicationsOutpost(root.transform, data));
            additionalNavSources.AddRange(AddChapter01HeroAssets(root.transform, data, terrainNavExclusions));
            additionalNavSources.AddRange(AddLandmarkNavigationSources(root.transform, terrainNavExclusions));

            Mesh navMeshSource = BuildNavigationSource(data, terrainNavExclusions);
            string navMeshSourcePath = Root + "/RedBay_NavMeshSource.asset";
            AssetDatabase.DeleteAsset(navMeshSourcePath);
            AssetDatabase.CreateAsset(navMeshSource, navMeshSourcePath);
            NavMeshData navData = BakeNavMesh(data, navMeshSource, additionalNavSources);
            string navDataPath = Root + "/RedBay_OpenWorld_NavMesh.asset";
            AssetDatabase.DeleteAsset(navDataPath);
            AssetDatabase.CreateAsset(navData, navDataPath);
            var navBootstrap = root.AddComponent<DeadEarth.World.RedBayNavMeshBootstrap>();
            var serialized = new SerializedObject(navBootstrap);
            serialized.FindProperty("navMeshData").objectReferenceValue = navData;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            string prefabPath = Root + "/RedBay_OpenWorld.prefab";
            AssetDatabase.DeleteAsset(prefabPath);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Undo.RegisterCreatedObjectUndo(root, "Assemble Red Bay open world");
            Selection.activeObject = prefab;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("RED BAY assembled: continuous 1,024 x 1,024 m Terrain, five diffuse/normal/mask biome sets, three canonical Hyrcanian tree silhouettes, instanced understory, 500-point biome dressing, eight story architecture prefabs, 12 LOD prop families, modular outpost, five landmarks, Caspian/river water, " + supplementalCc0Count + " SHA-verified CC0 visual-only source instances with three LODs and full-world baked NavMesh. Run the structural audit, Game-view review, Play Mode and Android profiling before release.");
        }

        [MenuItem("DEAD-EARTH/World/Build + Install Red Bay into Chapter 01")]
        public static void BuildAndInstallChapter01()
        {
            const string chapterScenePath = "Assets/Scenes/Chapter01.unity";
            if (!File.Exists(chapterScenePath))
                throw new FileNotFoundException("Chapter 01 scene is missing.", chapterScenePath);
            if (!DeadEarthUrpProjectBootstrapper.EnsureProjectPipelineForBuild())
                return;
            // The production CI entry point runs only in a fresh batch-mode Editor process
            // with explicit destructive-operation authorization. There is no interactive
            // unsaved-scene prompt in that environment; interactive users retain the prompt.
            if (!Application.isBatchMode &&
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!EditorDestructiveOperationGuard.Confirm(
                "Rebuild generated Red Bay world, realism/prop libraries and install the new world into the authored Chapter 01 scene.",
                Root,
                "Assets/Generated/RedBayRealism",
                "Assets/Generated/RedBayPropPack",
                "Assets/Generated/RedBayCC0",
                chapterScenePath,
                Root + "/RedBay_OpenWorld.prefab"))
                return;

            var scene = EditorSceneManager.OpenScene(chapterScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new InvalidOperationException("Unity could not open the Chapter 01 scene.");

            BuildInternal();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            RedBayOpenWorldAudit.Run();
            Debug.Log("Red Bay world generated, installed and audited in Assets/Scenes/Chapter01.unity. Run Play Mode and Android device QA before release.");
        }

        [MenuItem("DEAD-EARTH/World/Build Satellite Panel Candidate Prefab")]
        public static void BuildSatellitePanelCandidatePrefab()
        {
            if (!File.Exists(SatellitePanelSourcePath))
                throw new FileNotFoundException("Satellite panel source GLB is missing.", SatellitePanelSourcePath);

            if (AssetDatabase.LoadAssetAtPath<GameObject>(SatellitePanelPrefabPath) != null)
            {
                Debug.LogWarning("[Red Bay Satellite Panel] Existing candidate prefab was preserved: " +
                    SatellitePanelPrefabPath + ". Remove it deliberately before rebuilding.");
                return;
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Import the reviewed satellite-panel GLB and create its first candidate prefab wrapper after dimension/topology validation. The source GLB is not modified.",
                SatellitePanelSourcePath, SatellitePanelPrefabPath))
                return;

            AssetDatabase.ImportAsset(SatellitePanelSourcePath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SatellitePanelSourcePath);
            if (!source)
                throw new InvalidOperationException(
                    "glTFast did not expose a GameObject for the satellite panel. Check the GLB importer in Unity.");

            GameObject measuredSource = UnityEngine.Object.Instantiate(source);
            Bounds sourceBounds;
            try
            {
                sourceBounds = AggregateRenderBounds(measuredSource);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(measuredSource);
            }
            Vector3 sourceSize = sourceBounds.size;
            if (sourceSize.x <= 0.001f || sourceSize.y <= 0.001f || sourceSize.z <= 0.001f)
                throw new InvalidOperationException("Satellite panel has degenerate imported bounds: " + sourceSize);

            // The source audit recorded X=62.892, Y=34.370, Z=6.832 (relative
            // proportions). Refuse silent axis swaps or malformed importer output.
            float expectedHeightRatio = 34.370f / 62.892f;
            float expectedDepthRatio = 6.832f / 62.892f;
            if (sourceSize.x <= sourceSize.y || sourceSize.y <= sourceSize.z ||
                Mathf.Abs(sourceSize.y / sourceSize.x - expectedHeightRatio) > 0.025f ||
                Mathf.Abs(sourceSize.z / sourceSize.x - expectedDepthRatio) > 0.015f)
                throw new InvalidOperationException(
                    "Satellite panel axis/aspect audit failed. Imported bounds=" + sourceSize.ToString("F3") +
                    "; expected X-width/Y-height/Z-depth proportions. Do not auto-rotate an unreviewed model.");

            var uniqueMeshes = new HashSet<Mesh>();
            long triangles = 0;
            int missingUv = 0;
            int missingNormals = 0;
            foreach (MeshFilter filter in source.GetComponentsInChildren<MeshFilter>(true))
                AccumulateSatelliteMesh(filter.sharedMesh, uniqueMeshes, ref triangles, ref missingUv, ref missingNormals);
            foreach (SkinnedMeshRenderer skinned in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                AccumulateSatelliteMesh(skinned.sharedMesh, uniqueMeshes, ref triangles, ref missingUv, ref missingNormals);

            Renderer[] sourceRenderers = source.GetComponentsInChildren<Renderer>(true);
            int materialSlots = 0;
            int texturedSlots = 0;
            foreach (Renderer renderer in sourceRenderers)
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (!material) continue;
                    materialSlots++;
                    if (material.GetTexturePropertyNames().Length > 0) texturedSlots++;
                }
            }

            if (uniqueMeshes.Count == 0 || triangles == 0 || triangles > 45000 ||
                sourceRenderers.Length == 0 || materialSlots == 0 || texturedSlots == 0 ||
                missingUv != 0 || missingNormals != 0)
                throw new InvalidOperationException(
                    "Satellite panel structural gate failed: meshes=" + uniqueMeshes.Count +
                    ", triangles=" + triangles + ", renderers=" + sourceRenderers.Length +
                    ", materialSlots=" + materialSlots + ", texturedSlots=" + texturedSlots +
                    ", missingUV=" + missingUv + ", missingNormals=" + missingNormals +
                    ". No prefab was created.");

            EnsureFolder("Assets/Generated");
            EnsureFolder("Assets/Generated/RedBaySatellitePanelCandidate");
            EnsureFolder(SatellitePanelPrefabFolder);

            float uniformScale = SatellitePanelTargetWidthMeters / sourceSize.x;
            GameObject wrapper = new GameObject("DE_RB_SatellitePanelComputer_Candidate");
            try
            {
                GameObject visual = UnityEngine.Object.Instantiate(source);
                visual.name = "SOURCE | Satellite Panel Computer";
                visual.transform.SetParent(wrapper.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one * uniformScale;

                // Normalize the prefab pivot to bottom-centre so the authored
                // wall mount is measured from the wall/floor datum, not GLB origin.
                Bounds scaledBounds = AggregateRenderBounds(visual);
                visual.transform.localPosition += new Vector3(
                    -scaledBounds.center.x, -scaledBounds.min.y, -scaledBounds.center.z);

                // The source contains an animation clip ("01"). Preserve the clip,
                // but never autoplay an unreviewed mechanical motion in the map.
                foreach (Animator animator in visual.GetComponentsInChildren<Animator>(true))
                    animator.enabled = false;
                foreach (Animation animation in visual.GetComponentsInChildren<Animation>(true))
                    animation.enabled = false;

                foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                    renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(wrapper, SatellitePanelPrefabPath);
                if (!saved)
                    throw new InvalidOperationException("Unity did not save the satellite panel candidate prefab.");

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                float scaledHeight = sourceSize.y * uniformScale;
                float scaledDepth = sourceSize.z * uniformScale;
                Debug.Log("[Red Bay Satellite Panel] CANDIDATE PREFAB CREATED | " +
                    "triangles=" + triangles + " | scale=" + uniformScale.ToString("F6") +
                    " | target bounds=" + SatellitePanelTargetWidthMeters.ToString("F3") + " x " +
                    scaledHeight.ToString("F3") + " x " + scaledDepth.ToString("F3") +
                    " m | path=" + SatellitePanelPrefabPath +
                    ". Visual front axis, wall fit, animation intent, LOD, collider and Android texture memory remain review gates.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(wrapper);
            }
        }

        static void AccumulateSatelliteMesh(
            Mesh mesh, HashSet<Mesh> uniqueMeshes, ref long triangles,
            ref int missingUv, ref int missingNormals)
        {
            if (!mesh || !uniqueMeshes.Add(mesh)) return;
            for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
                triangles += (long)mesh.GetIndexCount(subMesh) / 3L;
            if (mesh.uv == null || mesh.uv.Length != mesh.vertexCount) missingUv++;
            if (mesh.normals == null || mesh.normals.Length != mesh.vertexCount) missingNormals++;
        }

        static Bounds AggregateRenderBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException("Satellite panel hierarchy has no renderers.");
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        static void InstallSatellitePanelCandidate(Transform outpost)
        {
            if (!outpost) throw new ArgumentNullException(nameof(outpost));
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SatellitePanelPrefabPath);
            if (!prefab)
            {
                Debug.LogWarning("[Red Bay Satellite Panel] Candidate prefab not built; outpost remains unchanged. " +
                    "Run DEAD-EARTH > World > Build Satellite Panel Candidate Prefab, then rebuild Red Bay.");
                return;
            }

            const string instanceName = "ART | Satellite Panel Computer | Visual Candidate";
            if (outpost.Find(instanceName)) return;

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, outpost.gameObject.scene) as GameObject;
            if (!instance)
                throw new InvalidOperationException("Could not instantiate the satellite panel candidate prefab.");

            instance.name = instanceName;
            instance.transform.SetParent(outpost, false);
            instance.transform.localPosition = SatellitePanelLocalPosition;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(child.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

            // Visual-only: deliberately no collider, interaction component or NavMesh
            // obstacle is introduced by this candidate placement.
            Debug.Log("[Red Bay Satellite Panel] Placed at outpost-local " +
                SatellitePanelLocalPosition.ToString("F2") +
                " m on the straight north wall (module centre x=8, z=-4). " +
                "Assumed +Z front faces into the room; verify the model front in Scene view.");
        }

        static float[,] BuildHeights()
        {
            var pads = new List<TerrainPad>(LandmarkPads);
            foreach (ArchitecturePlacement building in ArchitecturePlacements)
                pads.Add(new TerrainPad(building.x, building.z, building.width, building.depth));

            var padHeights = new float[pads.Count];
            var padRadii = new float[pads.Count];
            for (int i = 0; i < pads.Count; i++)
            {
                padHeights[i] = BaseTerrainHeight(pads[i].x, pads[i].z);
                padRadii[i] = Mathf.Max(pads[i].width, pads[i].depth) * .9f + 2f;
            }

            var heights = new float[HeightResolution, HeightResolution];
            for (int z = 0; z < HeightResolution; z++)
            {
                float wz = OriginZ + Length * z / (HeightResolution - 1f);
                for (int x = 0; x < HeightResolution; x++)
                {
                    float wx = OriginX + Width * x / (HeightResolution - 1f);
                    float h = BaseTerrainHeight(wx, wz);
                    for (int p = 0; p < pads.Count; p++)
                    {
                        float dx = wx - pads[p].x;
                        float dz = wz - pads[p].z;
                        float distance = Mathf.Sqrt(dx * dx + dz * dz);
                        float radius = padRadii[p];
                        if (distance >= radius) continue;
                        float blend = 1f - Mathf.SmoothStep(radius * .55f, radius, distance);
                        h = Mathf.Lerp(h, padHeights[p], blend);
                    }
                    heights[z, x] = Mathf.Clamp01(h / Height);
                }
            }
            return heights;
        }

        static float BaseTerrainHeight(float wx, float wz)
        {
            float broad = Noise(wx, wz, .0028f, 130f);
            float detail = Noise(wx, wz, .012f, 17f);
            float ridge = Noise(wx, wz, .0065f, 73f);
            float east = Mathf.SmoothStep(-95f, 410f, wx);
            float h = 3.5f + east * (8f + broad * 86f + detail * 16f + ridge * 42f);

            // Structured Hyrcanian foothills, a curved Black Ridge spine and incised
            // tributary gullies add coherent geomorphology on top of the existing
            // deterministic macro field. Parameters live in the versioned JSON profile.
            h += RedBayTerrainMorphology.EvaluateLandformRelief(wx, wz);

            float riverDistance = Mathf.Abs(wx - RiverCenterX(wz));
            h -= (1f - Mathf.SmoothStep(9f, 62f, riverDistance)) * 18f;

            float coast = 1f - Mathf.SmoothStep(-430f, -300f, wx);
            h = Mathf.Lerp(h, 2.2f + detail * 1.8f, coast * .92f);

            // The Chapter 01 insertion is on the southern shore. Match the southern
            // beach edge to the 1.75 m sea plane (2.05 m TerrainData-local elevation).
            float southCoast = 1f - Mathf.SmoothStep(-60f, 55f, wz);
            h = Mathf.Lerp(h, 2.05f + detail * .55f, southCoast * .92f);

            // Each authored route receives its own vertical profile. This removes the
            // former 2.35 m constant-height shelf across the entire 300 m mission spine,
            // while preserving distinct elevations for the western cove and both flanks.
            float mainRoute = RouteInfluence(
                wx, wz, new Vector2(0f, -15f), new Vector2(0f, 288f), 19f);

            float westCoveRoute = Mathf.Max(
                RouteInfluence(wx, wz, new Vector2(0f, 250f), new Vector2(-155f, 355f), 15f),
                RouteInfluence(wx, wz, new Vector2(-155f, 355f), new Vector2(-350f, 150f), 14f));
            westCoveRoute = Mathf.Max(westCoveRoute,
                RouteInfluence(wx, wz, new Vector2(-9f, 91f), new Vector2(-155f, 125f), 13f));
            westCoveRoute = Mathf.Max(westCoveRoute,
                RouteInfluence(wx, wz, new Vector2(-155f, 125f), new Vector2(-350f, 150f), 12f));

            float westFlankRoute = Mathf.Max(
                RouteInfluence(wx, wz, WesternForestFlankRoute[0], WesternForestFlankRoute[1], 13f),
                RouteInfluence(wx, wz, WesternForestFlankRoute[1], WesternForestFlankRoute[2], 13f));
            westFlankRoute = Mathf.Max(westFlankRoute,
                RouteInfluence(wx, wz, WesternForestFlankRoute[2], WesternForestFlankRoute[3], 13f));

            float eastFlankRoute = Mathf.Max(
                RouteInfluence(wx, wz, EasternUtilityFlankRoute[0], EasternUtilityFlankRoute[1], 13f),
                RouteInfluence(wx, wz, EasternUtilityFlankRoute[1], EasternUtilityFlankRoute[2], 13f));
            eastFlankRoute = Mathf.Max(eastFlankRoute,
                RouteInfluence(wx, wz, EasternUtilityFlankRoute[2], EasternUtilityFlankRoute[3], 13f));

            float northRoute = Mathf.Max(
                RouteInfluence(wx, wz, new Vector2(0f, 288f), new Vector2(115f, 465f), 16f),
                RouteInfluence(wx, wz, new Vector2(115f, 465f), new Vector2(290f, 670f), 13f));
            northRoute = Mathf.Max(northRoute,
                RouteInfluence(wx, wz, new Vector2(290f, 670f), new Vector2(365f, 825f), 12f));

            float route = Mathf.Max(mainRoute, westCoveRoute);
            route = Mathf.Max(route, westFlankRoute);
            route = Mathf.Max(route, eastFlankRoute);
            route = Mathf.Max(route, northRoute);

            float profileWeight = 0f;
            float profileHeightSum = 0f;
            if (mainRoute > .0001f)
            {
                profileWeight += mainRoute;
                profileHeightSum += mainRoute * RedBayTerrainMorphology.SampleMainMissionGrade(wz);
            }
            if (westCoveRoute > .0001f)
            {
                profileWeight += westCoveRoute;
                profileHeightSum += westCoveRoute * RedBayTerrainMorphology.SampleWestCoveGrade(wz);
            }
            if (westFlankRoute > .0001f)
            {
                profileWeight += westFlankRoute;
                profileHeightSum += westFlankRoute * RedBayTerrainMorphology.SampleWesternFlankGrade(wz);
            }
            if (eastFlankRoute > .0001f)
            {
                profileWeight += eastFlankRoute;
                profileHeightSum += eastFlankRoute * RedBayTerrainMorphology.SampleEasternFlankGrade(wz);
            }
            if (northRoute > .0001f)
            {
                profileWeight += northRoute;
                profileHeightSum += northRoute * RedBayTerrainMorphology.SampleNorthRidgeGrade(wz);
            }
            float routeHeight = profileWeight > .0001f ? profileHeightSum / profileWeight : h;
            h = Mathf.Lerp(h, routeHeight, route);

            float saddle = RouteInfluence(wx, wz, new Vector2(290f, 670f), new Vector2(365f, 825f), 28f);
            h = Mathf.Lerp(h,
                Mathf.Min(h, RedBayTerrainMorphology.SampleNorthRidgeGrade(wz) + 1.5f),
                saddle * .45f);
            return h;
        }

        static float RouteInfluence(float x, float z, Vector2 a, Vector2 b, float width)
        {
            Vector2 p = new Vector2(x, z);
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(.001f, ab.sqrMagnitude));
            float distance = Vector2.Distance(p, a + ab * t);
            return 1f - Mathf.SmoothStep(width * .55f, width * 1.55f, distance);
        }

        static float Noise(float x, float z, float scale, float seed)
        {
            return Mathf.PerlinNoise((x + seed) * scale, (z - seed * .73f) * scale);
        }

        static float RiverCenterX(float z)
        {
            // At z=455 the channel meets the authored Flooded River Crossing landmark.
            return 118f + Mathf.Sin(z * .008f) * 55f + Mathf.Sin(z * .021f) * 13f;
        }

        static TerrainLayer[] BuildLayers()
        {
            TerrainTextureCache.Clear();
            var result = new TerrainLayer[LayerNames.Length];
            for (int i = 0; i < LayerNames.Length; i++)
            {
                string texturePath = Layers + "/" + LayerNames[i] + ".png";
                WriteGeneratedTexture(texturePath, MakeTile(LayerColors[i], i));
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);
                ConfigureTextureImport(texturePath, false);
                Texture2D diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);

                string normalPath = Layers + "/" + LayerNames[i] + "_Normal.png";
                WriteGeneratedTexture(normalPath, MakeNormalTile(i));
                AssetDatabase.ImportAsset(normalPath, ImportAssetOptions.ForceUpdate);
                ConfigureTextureImport(normalPath, true);
                Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

                string maskPath = Layers + "/" + LayerNames[i] + "_Mask.png";
                WriteGeneratedTexture(maskPath, MakeMaskTile(i));
                AssetDatabase.ImportAsset(maskPath, ImportAssetOptions.ForceUpdate);
                ConfigureTextureImport(maskPath, false, false, true);
                Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);

                var layer = new TerrainLayer
                {
                    diffuseTexture = diffuse,
                    normalMapTexture = normal,
                    maskMapTexture = mask,
                    normalScale = i == 4 ? 1.05f : .78f,
                    metallic = 0f,
                    smoothness = i == 1 ? .22f : .08f,
                    tileSize = i < 2 ? new Vector2(14f, 14f) : new Vector2(24f, 24f),
                    tileOffset = Vector2.zero
                };
                string layerPath = Layers + "/" + LayerNames[i] + ".terrainlayer";
                AssetDatabase.DeleteAsset(layerPath);
                AssetDatabase.CreateAsset(layer, layerPath);
                result[i] = layer;
            }
            TerrainTextureCache.Clear();
            return result;
        }

        static RedBaySurfaceTextureGenerator.SurfaceMaps GetTerrainMaps(Color baseColor, int seed)
        {
            if (!TerrainTextureCache.TryGetValue(seed, out RedBaySurfaceTextureGenerator.SurfaceMaps maps))
            {
                string style = LayerNames[seed];
                float smoothness = seed == 1 ? .22f : .08f;
                maps = RedBaySurfaceTextureGenerator.Generate(
                    style, baseColor, 0f, smoothness, seed * 101 + 17, 0.72f, 512);
                TerrainTextureCache.Add(seed, maps);
                if (maps.MaxSeamRatio > 2.75f)
                    Debug.LogWarning("[Red Bay Terrain] Elevated measured texture seam ratio for " +
                        style + ": " + maps.MaxSeamRatio.ToString("F3"));
            }
            return maps;
        }

        static Texture2D ToTexture(Color32[] pixels, bool linear, string textureName)
        {
            const int size = 512;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, linear);
            texture.name = textureName;
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return texture;
        }

        static void WriteGeneratedTexture(string path, Texture2D texture)
        {
            if (!texture) throw new ArgumentNullException(nameof(texture));
            try
            {
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        static void ConfigureTextureImport(string path, bool normalMap, bool alphaIsTransparency = false, bool linearData = false)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normalMap && !linearData;
            importer.alphaIsTransparency = alphaIsTransparency;
            importer.mipmapEnabled = true;
            importer.wrapMode = normalMap || !alphaIsTransparency ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = normalMap ? 8 : 4;
            importer.maxTextureSize = normalMap || !alphaIsTransparency ? 512 : 128;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        static Texture2D MakeTile(Color baseColor, int seed)
        {
            return ToTexture(GetTerrainMaps(baseColor, seed).BaseColor, false,
                LayerNames[seed] + "_Diffuse_V2");
        }

        static Texture2D MakeNormalTile(int seed)
        {
            return ToTexture(GetTerrainMaps(LayerColors[seed], seed).Normal, true,
                LayerNames[seed] + "_Normal_V2");
        }

        static Texture2D MakeMaskTile(int layer)
        {
            return ToTexture(GetTerrainMaps(LayerColors[layer], layer).Mask, true,
                LayerNames[layer] + "_Mask_V2");
        }

        static float[,,] BuildSplatmap(TerrainData data)
        {
            var map = new float[AlphaResolution, AlphaResolution, LayerNames.Length];
            for (int z = 0; z < AlphaResolution; z++)
            for (int x = 0; x < AlphaResolution; x++)
            {
                float u = x / (AlphaResolution - 1f), v = z / (AlphaResolution - 1f);
                float wx = OriginX + u * Width, wz = OriginZ + v * Length;
                float h = data.GetInterpolatedHeight(u, v);
                float slope = data.GetSteepness(u, v);
                float beachWest = 1f - Mathf.SmoothStep(-420f, -285f, wx);
                float beachSouth = 1f - Mathf.SmoothStep(-60f, 85f, wz);
                float beach = Mathf.Max(beachWest, beachSouth);
                float wet = beach * (1f - Mathf.SmoothStep(2f, 11f, h));
                float forest = Mathf.SmoothStep(-20f, 65f, wx) * (1f - Mathf.SmoothStep(390f, 470f, wx));
                float path = Mathf.Max(
                    RouteInfluence(wx, wz, new Vector2(0f, -15f), new Vector2(0f, 288f), 7f),
                    RouteInfluence(wx, wz, new Vector2(-9f, 91f), new Vector2(-155f, 125f), 5f));
                path = Mathf.Max(path,
                    RouteInfluence(wx, wz, new Vector2(-155f, 125f), new Vector2(-350f, 150f), 5f));
                path = Mathf.Max(path,
                    RouteInfluence(wx, wz, new Vector2(0f, 288f), new Vector2(115f, 465f), 5f));
                path = Mathf.Max(path,
                    RouteInfluence(wx, wz, new Vector2(115f, 465f), new Vector2(290f, 670f), 5f));
                path = Mathf.Max(path,
                    RouteInfluence(wx, wz, new Vector2(290f, 670f), new Vector2(365f, 825f), 4.5f));
                float grass = Mathf.SmoothStep(18f, 52f, h) * (1f - Mathf.SmoothStep(105f, 145f, slope));
                float rock = Mathf.SmoothStep(92f, 150f, h) * .8f + Mathf.SmoothStep(30f, 52f, slope);
                float w0 = beach * .57f;
                float w1 = wet * .95f + .035f;
                // Packed forest soil doubles as a natural, non-paved footpath material.
                float w2 = Mathf.Max(forest * .72f, path * .68f);
                float w3 = grass * .66f;
                float w4 = Mathf.Clamp01(rock);
                float total = w0 + w1 + w2 + w3 + w4;
                map[z, x, 0] = w0 / total;
                map[z, x, 1] = w1 / total;
                map[z, x, 2] = w2 / total;
                map[z, x, 3] = w3 / total;
                map[z, x, 4] = w4 / total;
            }
            return map;
        }

        static void AddTerrainTrees(TerrainData data, Terrain terrain)
        {
            GameObject[] prefabs =
            {
                CreateTreePrefab(0), // Persian ironwood: broad, irregular crown.
                CreateTreePrefab(1), // Hornbeam: taller, tighter crown.
                CreateTreePrefab(2)  // Alder: asymmetric wet-ground crown.
            };
            var prototypes = new TreePrototype[prefabs.Length];
            for (int i = 0; i < prefabs.Length; i++)
                prototypes[i] = new TreePrototype { prefab = prefabs[i], bendFactor = i == 2 ? .18f : .12f };
            data.treePrototypes = prototypes;

            var trees = new List<TreeInstance>(TreeCount);
            var random = new System.Random(481516);
            int attempts = 0;
            while (trees.Count < TreeCount && attempts < TreeCount * 16)
            {
                attempts++;
                float u = (float)random.NextDouble();
                float v = (float)random.NextDouble();
                float wx = OriginX + u * Width;
                float wz = OriginZ + v * Length;
                if (wx < -35f || wx > 430f || wz < 30f) continue;
                float density = Noise(wx, wz, .003f, 91f);
                if (density < .29f) continue;
                if (!IsClearTreePoint(wx,wz)) continue;
                float normalizedY = data.GetInterpolatedHeight(u, v) / Height;
                float scale = Mathf.Lerp(.78f, 1.38f, (float)random.NextDouble());
                trees.Add(new TreeInstance
                {
                    position = new Vector3(u, normalizedY, v),
                    prototypeIndex = random.Next(0, prototypes.Length),
                    widthScale = scale,
                    heightScale = scale * Mathf.Lerp(.86f, 1.24f, (float)random.NextDouble()),
                    color = Color.Lerp(new Color(.82f,.88f,.78f), Color.white, (float)random.NextDouble()),
                    lightmapColor = Color.white
                });
            }
            data.SetTreeInstances(trees.ToArray(), true);
            terrain.Flush();
            if (trees.Count < TreeCount)
                Debug.LogWarning("Red Bay vegetation placement reached " + trees.Count + "/" + TreeCount + " trees.");
        }

        static bool IsClearTreePoint(float x,float z)
        {
            Vector2 point = new Vector2(x,z);
            if (Mathf.Abs(x - RiverCenterX(z)) < 34f && z >= 292f) return false;

            // Preserve the landing corridor, existing ridge spines and both new outpost flanks.
            if (IsNearPolyline(new Vector2(x,z), WesternForestFlankRoute, 6.0f) ||
                IsNearPolyline(new Vector2(x,z), EasternUtilityFlankRoute, 7.0f)) return false;
            if (RouteInfluence(x,z,new Vector2(0f,-15f),new Vector2(0f,288f),20f) > .05f) return false;
            if (RouteInfluence(x,z,new Vector2(0f,288f),new Vector2(115f,465f),14f) > .05f) return false;
            if (RouteInfluence(x,z,new Vector2(115f,465f),new Vector2(285f,670f),12f) > .05f) return false;
            if (RouteInfluence(x,z,new Vector2(285f,670f),new Vector2(365f,825f),11f) > .05f) return false;

            // Keep the compound, five landmarks and authored building footprints readable.
            if (Vector2.Distance(point,new Vector2(-10f,130f)) < 45f) return false;
            if (Vector2.Distance(point,new Vector2(-35f,95f)) < 19f) return false;
            if (Vector2.Distance(point,new Vector2(-48f,260f)) < 19f) return false;
            if (Vector2.Distance(point,new Vector2(42f,310f)) < 22f) return false;
            if (Vector2.Distance(point,new Vector2(160f,510f)) < 22f) return false;
            if (Vector2.Distance(point,new Vector2(285f,670f)) < 28f) return false;
            if (Vector2.Distance(point,new Vector2(365f,825f)) < 34f) return false;
            if (Vector2.Distance(point,new Vector2(90f,455f)) < 28f) return false;
            if (Vector2.Distance(point,new Vector2(405f,850f)) < 30f) return false;
            return true;
        }

        static bool IsNearPolyline(Vector2 point, Vector2[] route, float radius)
        {
            if (route == null || route.Length < 2) return false;
            float radiusSquared = radius * radius;
            for (int i = 0; i < route.Length - 1; i++)
            {
                Vector2 a = route[i];
                Vector2 ab = route[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Mathf.Max(.0001f, ab.sqrMagnitude));
                if ((point - (a + ab * t)).sqrMagnitude <= radiusSquared)
                    return true;
            }
            return false;
        }

        static GameObject CreateTreePrefab(int variant)
        {
            string suffix = (variant + 1).ToString("00");
            string prefabPath = Vegetation + "/SM_Hyrcanian_Broadleaf_Tree_" + suffix + ".prefab";
            string trunkPath = Vegetation + "/SM_Hyrcanian_Broadleaf_Tree_" + suffix + "_Structure.asset";
            string canopyPath = Vegetation + "/SM_Hyrcanian_Broadleaf_Tree_" + suffix + "_Canopy.asset";
            AssetDatabase.DeleteAsset(prefabPath);
            AssetDatabase.DeleteAsset(trunkPath);
            AssetDatabase.DeleteAsset(canopyPath);

            Material bark = CreateMaterial("Hyrcanian Bark", new Color(.20f,.13f,.075f), .02f);
            Color[] leafColors =
            {
                new Color(.12f,.22f,.075f),
                new Color(.16f,.25f,.095f),
                new Color(.10f,.19f,.075f)
            };
            Material leaves = CreateMaterial("Hyrcanian Leaves " + suffix, leafColors[variant], .02f);
            Shader foliageShader = Shader.Find("DeadEarth/RedBay/FoliageTransmission");
            if (foliageShader)
            {
                // Preserve material asset identity while adding wind response and
                // back-light transmission to the authored broadleaf canopy.
                leaves.shader = foliageShader;
                leaves.SetColor("_BaseColor", leafColors[variant]);
                leaves.SetColor("_TranslucencyColor",
                    Color.Lerp(leafColors[variant], new Color(.56f,.62f,.30f), .38f));
                leaves.SetFloat("_TranslucencyStrength", variant == 2 ? .56f : .44f);
                leaves.SetFloat("_TransmissionPower", 2.2f);
                leaves.SetFloat("_WindStrength", variant == 1 ? .085f : .12f);
                leaves.SetFloat("_WindFrequency", .18f);
                leaves.SetFloat("_WindSpeed", 1.15f);
                leaves.enableInstancing = true;
                EditorUtility.SetDirty(leaves);
            }

            Mesh structure = BuildTreeStructureMesh(variant);
            Mesh canopy = BuildTreeCanopyMesh(variant);
            AssetDatabase.CreateAsset(structure, trunkPath);
            AssetDatabase.CreateAsset(canopy, canopyPath);

            var root = new GameObject("SM_Hyrcanian_Broadleaf_Tree_" + suffix);
            var trunkObject = new GameObject("Trunk and Branch Structure");
            trunkObject.transform.SetParent(root.transform, false);
            trunkObject.AddComponent<MeshFilter>().sharedMesh = structure;
            trunkObject.AddComponent<MeshRenderer>().sharedMaterial = bark;

            var canopyObject = new GameObject("Broadleaf Canopy Clusters");
            canopyObject.transform.SetParent(root.transform, false);
            canopyObject.AddComponent<MeshFilter>().sharedMesh = canopy;
            canopyObject.AddComponent<MeshRenderer>().sharedMaterial = leaves;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static Mesh BuildTreeStructureMesh(int variant)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 top = variant == 1 ? new Vector3(.10f,7.1f,-.05f) :
                variant == 2 ? new Vector3(.42f,5.4f,-.22f) : new Vector3(.08f,5.9f,.12f);
            Vector3 middle = variant == 2 ? new Vector3(.18f,2.7f,0f) : new Vector3(0f,3.0f,0f);
            AddTaperedSegment(vertices,triangles,Vector3.zero,middle,variant==1?.25f:.30f,.20f,8);
            AddTaperedSegment(vertices,triangles,middle,top,.20f,.085f,7);

            int branchCount = variant == 1 ? 7 : variant == 2 ? 5 : 6;
            for (int i = 0; i < branchCount; i++)
            {
                float angle = (i / (float)branchCount) * Mathf.PI * 2f + variant * .47f;
                float height = variant == 1 ? 2.25f + i * .58f : 2.15f + i * .48f;
                float length = variant == 1 ? 1.55f + (i % 3) * .22f : 1.85f + (i % 2) * .48f;
                Vector3 origin = new Vector3(
                    Mathf.Sin(angle * .4f) * .12f,
                    height,
                    Mathf.Cos(angle * .4f) * .12f);
                Vector3 endPoint = origin + new Vector3(
                    Mathf.Cos(angle) * length,
                    length * (variant == 1 ? .52f : .34f),
                    Mathf.Sin(angle) * length);
                AddTaperedSegment(vertices,triangles,origin,endPoint,.105f,.035f,6);

                Vector3 twigEnd = endPoint + new Vector3(
                    Mathf.Cos(angle + .55f) * length * .42f,
                    length * .22f,
                    Mathf.Sin(angle + .55f) * length * .42f);
                AddTaperedSegment(vertices,triangles,endPoint,twigEnd,.045f,.012f,5);
            }

            var mesh = new Mesh { name = "Hyrcanian Tree " + variant + " | trunk and branches" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh BuildTreeCanopyMesh(int variant)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            if (variant == 0)
            {
                AddEllipsoid(vertices,triangles,new Vector3(0f,5.15f,0f),new Vector3(2.15f,1.45f,2.05f),5,7);
                AddEllipsoid(vertices,triangles,new Vector3(-1.25f,4.75f,.48f),new Vector3(1.45f,1.12f,1.48f),4,6);
                AddEllipsoid(vertices,triangles,new Vector3(1.28f,4.95f,-.52f),new Vector3(1.55f,1.18f,1.42f),4,6);
                AddEllipsoid(vertices,triangles,new Vector3(.15f,6.0f,.65f),new Vector3(1.25f,1.12f,1.28f),4,6);
                AddEllipsoid(vertices,triangles,new Vector3(-.35f,4.45f,-1.05f),new Vector3(1.15f,.95f,1.18f),4,6);
            }
            else if (variant == 1)
            {
                AddEllipsoid(vertices,triangles,new Vector3(0f,5.6f,0f),new Vector3(1.62f,2.05f,1.55f),5,7);
                AddEllipsoid(vertices,triangles,new Vector3(.18f,7.05f,-.12f),new Vector3(1.20f,1.45f,1.18f),4,6);
                AddEllipsoid(vertices,triangles,new Vector3(-.42f,4.55f,.28f),new Vector3(1.20f,1.05f,1.18f),4,6);
                AddEllipsoid(vertices,triangles,new Vector3(.62f,4.85f,-.35f),new Vector3(1.05f,1.12f,1.02f),4,6);
            }
            else
            {
                AddEllipsoid(vertices,triangles,new Vector3(.35f,4.7f,.10f),new Vector3(2.05f,1.32f,1.82f),5,7);
                AddEllipsoid(vertices,triangles,new Vector3(-1.18f,4.05f,.52f),new Vector3(1.42f,1.02f,1.32f),4,6);
                AddEllipsoid(vertices,triangles,new Vector3(1.52f,4.25f,-.62f),new Vector3(1.32f,1.08f,1.22f),4,6);
                AddEllipsoid(vertices,triangles,new Vector3(.65f,5.75f,-.15f),new Vector3(1.38f,1.18f,1.32f),4,6);
            }

            var mesh = new Mesh { name = "Hyrcanian Tree " + variant + " | leaf canopy clusters" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddTaperedSegment(
            List<Vector3> vertices, List<int> triangles,
            Vector3 start, Vector3 end, float startRadius, float endRadius, int sides)
        {
            Vector3 axis = (end - start).normalized;
            Vector3 tangent = Vector3.Cross(axis, Vector3.up);
            if (tangent.sqrMagnitude < .001f) tangent = Vector3.Cross(axis, Vector3.right);
            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(axis,tangent).normalized;
            int first = vertices.Count;
            for (int ring = 0; ring < 2; ring++)
            {
                Vector3 center = ring == 0 ? start : end;
                float radius = ring == 0 ? startRadius : endRadius;
                for (int side = 0; side < sides; side++)
                {
                    float angle = side / (float)sides * Mathf.PI * 2f;
                    Vector3 offset = (tangent * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle)) * radius;
                    vertices.Add(center + offset);
                }
            }
            for (int side = 0; side < sides; side++)
            {
                int a = first + side;
                int b = first + (side + 1) % sides;
                int c = first + sides + (side + 1) % sides;
                int d = first + sides + side;
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(d);
            }
        }

        static void AddEllipsoid(
            List<Vector3> vertices, List<int> triangles,
            Vector3 center, Vector3 scale, int rings, int segments)
        {
            int first = vertices.Count;
            for (int ring = 0; ring <= rings; ring++)
            {
                float phi = Mathf.PI * ring / rings;
                float y = Mathf.Cos(phi);
                float radius = Mathf.Sin(phi);
                for (int segment = 0; segment <= segments; segment++)
                {
                    float theta = Mathf.PI * 2f * segment / segments;
                    vertices.Add(center + new Vector3(
                        Mathf.Cos(theta) * radius * scale.x,
                        y * scale.y,
                        Mathf.Sin(theta) * radius * scale.z));
                }
            }
            int row = segments + 1;
            for (int ring = 0; ring < rings; ring++)
            for (int segment = 0; segment < segments; segment++)
            {
                int a = first + ring * row + segment;
                int b = a + row;
                int c = b + 1;
                int d = a + 1;
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
                triangles.Add(a); triangles.Add(d); triangles.Add(c);
            }
        }

        static void AddTerrainDetails(TerrainData data)
        {
            // At 512 samples over 1,024 m, each density cell represents 2 m x 2 m.
            // Ecological layers separate broad forest grass, moisture-biased ferns,
            // near-channel reeds and higher-bank floodplain sedge. Routes, bridge/pump
            // access and steep ground remain clear.
            const int resolution = 512;
            data.SetDetailResolution(resolution, 16);

            string grassPath = Vegetation + "/DT_Caspian_Grass.png";
            File.WriteAllBytes(grassPath, MakeDetailTexture(false).EncodeToPNG());
            AssetDatabase.ImportAsset(grassPath, ImportAssetOptions.ForceUpdate);
            ConfigureTextureImport(grassPath, false, true);
            Texture2D grassTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(grassPath);

            string fernPath = Vegetation + "/DT_Hyrcanian_Fern.png";
            File.WriteAllBytes(fernPath, MakeDetailTexture(true).EncodeToPNG());
            AssetDatabase.ImportAsset(fernPath, ImportAssetOptions.ForceUpdate);
            ConfigureTextureImport(fernPath, false, true);
            Texture2D fernTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(fernPath);

            string reedPath = Vegetation + "/DT_Caspian_River_Reed.png";
            File.WriteAllBytes(reedPath, MakeReedDetailTexture().EncodeToPNG());
            AssetDatabase.ImportAsset(reedPath, ImportAssetOptions.ForceUpdate);
            ConfigureTextureImport(reedPath, false, true);
            Texture2D reedTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(reedPath);
            
            string sedgePath = Vegetation + "/DT_Floodplain_Sedge.png";
            File.WriteAllBytes(sedgePath, MakeSedgeDetailTexture().EncodeToPNG());
            AssetDatabase.ImportAsset(sedgePath, ImportAssetOptions.ForceUpdate);
            ConfigureTextureImport(sedgePath, false, true);
            Texture2D sedgeTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(sedgePath);
            
            data.detailPrototypes = new[]
            {
                new DetailPrototype
                {
                    prototypeTexture = grassTexture,
                    renderMode = DetailRenderMode.GrassBillboard,
                    healthyColor = new Color(.38f,.48f,.24f),
                    dryColor = new Color(.38f,.32f,.20f),
                    minWidth = .45f, maxWidth = .95f,
                    minHeight = .55f, maxHeight = 1.15f,
                    noiseSpread = .18f,
                    usePrototypeMesh = false,
                    useInstancing = true
                },
                new DetailPrototype
                {
                    prototypeTexture = fernTexture,
                    renderMode = DetailRenderMode.GrassBillboard,
                    healthyColor = new Color(.20f,.34f,.12f),
                    dryColor = new Color(.30f,.28f,.17f),
                    minWidth = .80f, maxWidth = 1.55f,
                    minHeight = .55f, maxHeight = 1.25f,
                    noiseSpread = .28f,
                    usePrototypeMesh = false,
                    useInstancing = true
                },
                new DetailPrototype
                {
                    prototypeTexture = reedTexture,
                    renderMode = DetailRenderMode.GrassBillboard,
                    healthyColor = new Color(.34f,.39f,.20f),
                    dryColor = new Color(.46f,.38f,.24f),
                    minWidth = .28f, maxWidth = .62f,
                    minHeight = 1.10f, maxHeight = 2.05f,
                    noiseSpread = .34f,
                    usePrototypeMesh = false,
                    useInstancing = true
                },
                new DetailPrototype
                {
                    prototypeTexture = sedgeTexture,
                    renderMode = DetailRenderMode.GrassBillboard,
                    healthyColor = new Color(.31f,.40f,.22f),
                    dryColor = new Color(.43f,.39f,.25f),
                    minWidth = .38f, maxWidth = .82f,
                    minHeight = .42f, maxHeight = .92f,
                    noiseSpread = .42f,
                    usePrototypeMesh = false,
                    useInstancing = true
                }
                };

            var grass = new int[resolution, resolution];
            var ferns = new int[resolution, resolution];
            var reeds = new int[resolution, resolution];
            var sedges = new int[resolution, resolution];
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                float wx = OriginX + (x + .5f) * Width / resolution;
                float wz = OriginZ + (z + .5f) * Length / resolution;
                float slope = data.GetSteepness(
                    x / (float)(resolution - 1),
                    z / (float)(resolution - 1));

                float forestX = Mathf.SmoothStep(-55f, 35f, wx) *
                    (1f - Mathf.SmoothStep(395f, 465f, wx));
                float forestZ = Mathf.SmoothStep(45f, 115f, wz) *
                    (1f - Mathf.SmoothStep(850f, 950f, wz));
                float forest = forestX * forestZ;
                float slopeMask = 1f - Mathf.SmoothStep(26f, 42f, slope);

                float route = Mathf.Max(
                    RouteInfluence(wx,wz,new Vector2(0f,-15f),new Vector2(0f,288f),17f),
                    RouteInfluence(wx,wz,new Vector2(0f,288f),new Vector2(-155f,355f),14f));
                route = Mathf.Max(route,
                    RouteInfluence(wx,wz,new Vector2(115f,465f),new Vector2(290f,670f),12f));

                float riverDistance = Mathf.Abs(wx - RiverCenterX(wz));
                float riparianMask = wz >= 292f
                    ? 1f - Mathf.SmoothStep(14f, 86f, riverDistance)
                    : 0f;
                // Tall reeds occupy the immediate channel margin. The active water
                // strip remains clear; the shorter sedge layer occupies the upper bank.
                float riverBankMask = wz >= 292f
                    ? Mathf.SmoothStep(9f, 18f, riverDistance) *
                      (1f - Mathf.SmoothStep(24f, 38f, riverDistance))
                    : 0f;

                float forestFloor = forest * slopeMask * (1f - route);
                float macroPatch = .45f + Noise(wx,wz,.032f,47f) * .55f;
                float fernPatch = .35f + Noise(wx,wz,.018f,121f) * .65f;
                float reedPatch = .25f + Noise(wx,wz,.041f,211f) * .75f;

                // Grass is the continuous ground-cover layer. It must not be multiplied
                // by river proximity: doing so previously left nearly all forest soil bare.
                float grassDensity = 3.0f * forestFloor * macroPatch *
                    (1f - riparianMask * .18f);
                grass[z,x] = Mathf.RoundToInt(grassDensity);

                // Ferns prefer moist soil but retain a low background population between
                // streams so the forest floor is not visually empty away from the river.
                float fernMoisture = .16f + .84f * riparianMask;
                ferns[z,x] = Mathf.RoundToInt(
                    2.6f * forestFloor * fernMoisture * fernPatch);

                // Reeds are restricted to the riparian bank band and respect the same
                // traversability mask as grass and ferns.
                reeds[z,x] = Mathf.RoundToInt(
                    2.2f * forestFloor * riverBankMask * reedPatch);
                
                // Floodplain sedge occupies the outer, higher bank in the later
                // Flooded Valley. It is not generic meadow fill: longitudinal,
                // cross-channel, slope, route and landmark masks all constrain it.
                float floodplainZ = Mathf.SmoothStep(315f, 355f, wz) *
                    (1f - Mathf.SmoothStep(590f, 650f, wz));
                float wetlandSlope = 1f - Mathf.SmoothStep(18f, 30f, slope);
                float wetlandBankMask = Mathf.SmoothStep(38f, 46f, riverDistance) *
                    (1f - Mathf.SmoothStep(56f, 76f, riverDistance));
                float crossingClearance = Mathf.SmoothStep(9f, 18f,
                    Vector2.Distance(new Vector2(wx, wz), new Vector2(90f, 455f)));
                float pumpHouseClearance = Mathf.SmoothStep(8f, 15f,
                    Vector2.Distance(new Vector2(wx, wz), new Vector2(160f, 510f)));
                float wetlandPatch = .40f + .60f * Noise(wx, wz, .023f, 313f);
                float wetlandFloor = forestX * floodplainZ * wetlandSlope *
                    wetlandBankMask * (1f - route) *
                    Mathf.Min(crossingClearance, pumpHouseClearance);
                sedges[z,x] = Mathf.RoundToInt(2.0f * wetlandFloor * wetlandPatch);
                }
                
                data.SetDetailLayer(0, 0, 0, grass);
                data.SetDetailLayer(0, 0, 1, ferns);
                data.SetDetailLayer(0, 0, 2, reeds);
                data.SetDetailLayer(0, 0, 3, sedges);
        }

        static Texture2D MakeReedDetailTexture()
        {
            const int width = 64, height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float t = y / (float)(height - 1);
                float alpha = 0f;
                for (int stalk = 0; stalk < 6; stalk++)
                {
                    float baseX = 12f + stalk * 7.6f;
                    float lean = Mathf.Sin(stalk * 1.73f + t * 1.8f) * 3.4f;
                    float center = baseX + lean * t;
                    float halfWidth = Mathf.Lerp(1.15f, .34f, t);
                    if (y > 5 && Mathf.Abs(x - center) <= halfWidth)
                        alpha = 1f;

                    float headX = center + Mathf.Sin(stalk * 2.1f) * 1.2f;
                    float headY = 103f + Mathf.Cos(stalk * 1.4f) * 5f;
                    float dx = (x - headX) / 2.1f;
                    float dy = (y - headY) / 8.5f;
                    float seedHead = 1f - dx * dx - dy * dy;
                    if (seedHead > 0f && y > 92)
                        alpha = Mathf.Max(alpha, seedHead);
                }
                pixels[y * width + x] = new Color32(
                    255,255,255,(byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return texture;
        }

        static Texture2D MakeSedgeDetailTexture()
        {
            const int width = 64, height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float t = y / (float)(height - 1);
                float alpha = 0f;
                for (int stem = 0; stem < 8; stem++)
                {
                    float baseX = 7.5f + stem * 7.0f;
                    float sway = Mathf.Sin(stem * 1.61f + t * 2.4f) * 3.0f * t;
                    float center = baseX + sway - 1.8f * t;
                    float halfWidth = Mathf.Lerp(1.35f, .32f, t);
                    if (y > 4 && Mathf.Abs(x - center) <= halfWidth)
                        alpha = 1f;
        
                    // Broad, arching sedge blades distinguish this low wetland
                    // silhouette from the taller vertical reed seed heads.
                    for (int blade = 0; blade < 2; blade++)
                    {
                        float side = blade == 0 ? -1f : 1f;
                        float bladeT = Mathf.Clamp01((t - .12f) / .78f);
                        float bladeX = center + side * (1.0f + 7.0f * bladeT) +
                            Mathf.Sin(bladeT * 2.7f + stem) * 1.8f;
                        float bladeY = 18f + bladeT * 82f + stem % 3 * 2.5f;
                        float dx = (x - bladeX) / Mathf.Lerp(1.2f, .42f, bladeT);
                        float dy = (y - bladeY) / 13.0f;
                        float bladeAlpha = 1f - dx * dx - dy * dy;
                        if (bladeAlpha > 0f && y > 12)
                            alpha = Mathf.Max(alpha, bladeAlpha);
                    }
                }
                pixels[y * width + x] = new Color32(
                    255,255,255,(byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return texture;
        }
        
        
        static Texture2D MakeDetailTexture(bool fern)
        {
            const int width = 64, height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float alpha = 0f;
                float t = y / (float)(height - 1);
                if (!fern)
                {
                    for (int blade = 0; blade < 7; blade++)
                    {
                        float start = 30f + blade * 5.1f;
                        float bend = Mathf.Sin(t * (2.1f + blade * .13f) + blade) * (3f + blade * .45f);
                        float center = start + bend - 17f * t;
                        float halfWidth = Mathf.Lerp(2.2f, .35f, t) * (.72f + .28f * Mathf.Sin(blade + t * 4f));
                        if (y > 5 && Mathf.Abs(x - center) <= halfWidth) alpha = Mathf.Max(alpha,1f);
                    }
                }
                else
                {
                    float stemX = 32f + Mathf.Sin(t * 2.5f) * 3f;
                    if (y > 8 && y < 120 && Mathf.Abs(x - stemX) < 1.1f) alpha = 1f;
                    for (int pair = 0; pair < 7; pair++)
                    {
                        float py = 18f + pair * 14f;
                        float dx = (x - stemX) * (pair % 2 == 0 ? 1f : -1f);
                        float dy = y - py;
                        float leaf = 1f - (dx * dx / 115f + dy * dy / 44f);
                        if (dx >= 0f && leaf > 0f) alpha = Mathf.Max(alpha, leaf);
                    }
                }
                pixels[y * width + x] = new Color32(255,255,255,(byte)Mathf.RoundToInt(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return texture;
        }

        static void AddWaterAndRoutes(Transform root, TerrainData data)
        {
            Material water = CreateWaterMaterial();
            CreateWaterGrid(root, water, new Vector2(0f, -150f), new Vector2(1300f, 180f),
                64, 18, 1.75f, "Caspian Sea | southern landing shelf");
            CreateWaterGrid(root, water, new Vector2(-520f, 452f), new Vector2(260f, 1024f),
                38, 128, 1.75f, "Caspian Sea | animated western shelf");
            CreateRiver(root, data, water);

            Material road = CreateMaterial("Packed Forest Track", new Color(.25f,.22f,.16f), .01f);
            // All route segments are authored directly on the continuous Terrain. The old
            // 36 x 288 m floor has been retired; this path continues north into the forest network.
            CreateTrail(root, data, road, new Vector2(0f, 288f), new Vector2(-155f, 355f), 5f);
            CreateTrail(root, data, road, new Vector2(-9f, 91f), new Vector2(-155f, 125f), 4f);
            CreateTrail(root, data, road, new Vector2(-155f, 125f), new Vector2(-350f, 150f), 3.5f);
            CreateTrail(root, data, road, new Vector2(-155f, 355f), new Vector2(-350f, 150f), 4.5f);
            CreateTrail(root, data, road, new Vector2(0f, 288f), new Vector2(115f, 465f), 5f);
            CreateTrail(root, data, road, new Vector2(115f, 465f), new Vector2(290f, 670f), 4f);
            CreateTrail(root, data, road, new Vector2(290f, 670f), new Vector2(365f, 825f), 3.5f);
        }

        /// <summary>
        /// Builds two optional, physically traversable approaches around the outpost.
        /// Route C is a narrow wet forest/drainage path; Route D is a wider, exposed
        /// service track. Both remain optional and do not create or move objectives.
        /// </summary>
        static void AddOptionalFlankRoutes(Transform worldRoot, TerrainData data)
        {
            Material forestSoil = RedBayRealismAssetBuilder.GetSurfaceMaterial("WetCaspianSilt") ??
                CreateMaterial("Wet Hyrcanian Footpath", new Color(.17f,.17f,.12f), .015f);
            Material utilityGravel = CreateMaterial(
                "Quarantine Utility Gravel", new Color(.25f,.24f,.20f), .035f);
            Material timber = RedBayRealismAssetBuilder.GetSurfaceMaterial("WeatheredTimber") ??
                CreateMaterial("Weathered Timber", new Color(.31f,.22f,.13f), .02f);
            Material concrete = RedBayRealismAssetBuilder.GetSurfaceMaterial("SaltConcrete") ??
                CreateMaterial("Salt Stained Concrete", new Color(.31f,.33f,.31f), .12f);
            Material steel = RedBayRealismAssetBuilder.GetSurfaceMaterial("OxideSteel") ??
                CreateMaterial("Oxidized Steel", new Color(.19f,.13f,.09f), .62f);

            var routesRoot = new GameObject("Red Bay | Optional Flank Routes");
            routesRoot.transform.SetParent(worldRoot, false);
            var west = new GameObject("ROUTE C | Western Forest Flank");
            west.transform.SetParent(routesRoot.transform, false);
            var east = new GameObject("ROUTE D | Eastern Utility Flank");
            east.transform.SetParent(routesRoot.transform, false);

            CreatePolylineTrail(west.transform, data, forestSoil,
                WesternForestFlankRoute, WesternFlankTrailWidth, "Western forest footpath");
            CreatePolylineTrail(east.transform, data, utilityGravel,
                EasternUtilityFlankRoute, EasternFlankTrailWidth, "Eastern service track");

            AddFlankRouteDressing(west.transform, east.transform, data, timber, concrete, steel);
        }

        static void CreatePolylineTrail(Transform parent, TerrainData data, Material material,
            Vector2[] points, float width, string label)
        {
            if (points == null || points.Length < 2)
                throw new ArgumentException("A flank route needs at least two authored points.", nameof(points));
            for (int i = 0; i < points.Length - 1; i++)
            {
                if (Vector2.Distance(points[i], points[i + 1]) < 1f)
                    throw new InvalidOperationException("Flank route contains a degenerate segment: " + label);
                CreateTrail(parent, data, material, points[i], points[i + 1], width,
                    label + " | Segment " + (i + 1).ToString("00"));
            }
        }

        /// <summary>
        /// Route C gains natural drainage cues and a worn survey marker; Route D
        /// exposes the generator's service infrastructure. These are visual-only
        /// props, kept clear of the actual 2.2 m / 3.2 m traversal surfaces.
        /// </summary>
        static void AddFlankRouteDressing(Transform west, Transform east, TerrainData data,
            Material timber, Material concrete, Material steel)
        {
            Vector3 markerGround = TerrainPoint(data, -54f, 140f);
            var marker = new GameObject("Route C | Weathered Ranger Survey Marker");
            marker.transform.SetParent(west, false);
            marker.transform.localPosition = markerGround;
            AddVisualPrimitive(marker.transform, PrimitiveType.Cube, "Marker post",
                new Vector3(-2.2f,.78f,0f), new Vector3(.13f,1.56f,.13f),
                Quaternion.identity, timber);
            AddVisualPrimitive(marker.transform, PrimitiveType.Cube, "Faded direction board",
                new Vector3(-2.2f,1.36f,.02f), new Vector3(.82f,.20f,.065f),
                Quaternion.Euler(0f,-18f,0f), steel);
            AddVisualPrimitive(marker.transform, PrimitiveType.Cube, "Concrete marker footing",
                new Vector3(-2.2f,.10f,0f), new Vector3(.48f,.20f,.48f),
                Quaternion.identity, concrete);

            Vector3 drainGround = TerrainPoint(data, -45f, 158f);
            var drain = new GameObject("Route C | Washed Drainage Sluice");
            drain.transform.SetParent(west, false);
            drain.transform.localPosition = drainGround;
            AddVisualPrimitive(drain.transform, PrimitiveType.Cube, "Broken stone headwall",
                new Vector3(-2.4f,.22f,0f), new Vector3(2.8f,.44f,.42f),
                Quaternion.Euler(0f,14f,0f), concrete);
            AddVisualPrimitive(drain.transform, PrimitiveType.Cylinder, "Exposed culvert barrel",
                new Vector3(-2.4f,.22f,.35f), new Vector3(.38f,2.1f,.38f),
                Quaternion.Euler(90f,0f,0f), steel);

            Vector3 cabinetGround = TerrainPoint(data, 45f, 146f);
            var cabinet = new GameObject("Route D | Generator Service Junction");
            cabinet.transform.SetParent(east, false);
            cabinet.transform.localPosition = cabinetGround;
            AddVisualPrimitive(cabinet.transform, PrimitiveType.Cube, "Weatherproof junction cabinet",
                new Vector3(4.0f,.88f,0f), new Vector3(.82f,1.76f,.58f),
                Quaternion.Euler(0f,8f,0f), steel);
            AddVisualPrimitive(cabinet.transform, PrimitiveType.Cube, "Inspection panel",
                new Vector3(3.57f,.98f,-.305f), new Vector3(.46f,.58f,.035f),
                Quaternion.Euler(0f,8f,0f), concrete);

            Vector3 poleAGround = TerrainPoint(data, 34f, 130f);
            Vector3 poleBGround = TerrainPoint(data, 48f, 158f);
            Vector3 poleA = poleAGround + Vector3.up * 4.2f;
            Vector3 poleB = poleBGround + Vector3.up * 4.2f;
            AddVisualPrimitive(east, PrimitiveType.Cylinder, "Utility pole A",
                poleAGround + Vector3.up * 2.1f, new Vector3(.16f,4.2f,.16f),
                Quaternion.identity, timber);
            AddVisualPrimitive(east, PrimitiveType.Cylinder, "Utility pole B",
                poleBGround + Vector3.up * 2.1f, new Vector3(.16f,4.2f,.16f),
                Quaternion.identity, timber);
            AddVisualCableSegment(east, "Sag-free service cable A-B",
                poleA, poleB, .035f, steel);
        }

        static Material CreateWaterMaterial()
        {
            const string path = Materials + "/Caspian_Water.mat";
            Shader shader = Shader.Find("DeadEarth/RedBay/AnimatedWater");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader) { name = "Caspian Water", enableInstancing = true };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
                EditorUtility.SetDirty(material);
            }

            Color tint = new Color(.025f, .14f, .17f, .82f);
            material.color = tint;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_WaveAmplitude")) material.SetFloat("_WaveAmplitude", .16f);
            if (material.HasProperty("_WaveFrequency")) material.SetFloat("_WaveFrequency", .035f);
            if (material.HasProperty("_WaveSpeed")) material.SetFloat("_WaveSpeed", .8f);
            if (material.HasProperty("_FresnelPower")) material.SetFloat("_FresnelPower", 3.2f);
            return material;
        }

        static void CreateWaterGrid(Transform root, Material material, Vector2 center,
            Vector2 size, int widthSegments, int lengthSegments, float y, string objectName)
        {
            int row = widthSegments + 1;
            var vertices = new Vector3[row * (lengthSegments + 1)];
            var triangles = new int[widthSegments * lengthSegments * 6];
            for (int z = 0; z <= lengthSegments; z++)
            for (int x = 0; x <= widthSegments; x++)
            {
                float u = x / (float)widthSegments;
                float v = z / (float)lengthSegments;
                vertices[z * row + x] = new Vector3(
                    center.x - size.x * .5f + u * size.x,
                    y,
                    center.y - size.y * .5f + v * size.y);
                if (x == 0 || z == 0) continue;
                int i = z * row + x;
                int t = ((z - 1) * widthSegments + (x - 1)) * 6;
                triangles[t] = i - row - 1; triangles[t + 1] = i - 1; triangles[t + 2] = i;
                triangles[t + 3] = i; triangles[t + 4] = i - row; triangles[t + 5] = i - row - 1;
            }
            var mesh = new Mesh { name = objectName + " mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(objectName);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static void CreateRiver(Transform root, TerrainData data, Material material)
        {
            const int steps = 180;
            const float startZ = 292f;
            const float endZ = 964f;
            var vertices = new Vector3[(steps + 1) * 2];
            var triangles = new int[steps * 6];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float z = Mathf.Lerp(startZ, endZ, t);
                float centerX = RiverCenterX(z);
                float halfWidth = Mathf.Lerp(4.5f, 7.5f, .5f + .5f * Mathf.Sin(z * .013f));
                float u = Mathf.InverseLerp(OriginX, OriginX + Width, centerX);
                float v = Mathf.InverseLerp(OriginZ, OriginZ + Length, z);
                float waterY = TerrainY + data.GetInterpolatedHeight(u, v) + .85f;
                vertices[i * 2] = new Vector3(centerX - halfWidth, waterY, z);
                vertices[i * 2 + 1] = new Vector3(centerX + halfWidth, waterY, z);
                if (i == 0) continue;
                int tri = (i - 1) * 6;
                int a = (i - 1) * 2, b = a + 1, c = i * 2, d = c + 1;
                triangles[tri] = a; triangles[tri + 1] = c; triangles[tri + 2] = b;
                triangles[tri + 3] = b; triangles[tri + 4] = c; triangles[tri + 5] = d;
            }
            var mesh = new Mesh { name = "Red Bay | animated river surface" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject("River | Flooded Valley");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static void AddStormWeather(Transform root)
        {
            var weather = root.gameObject.AddComponent<DeadEarth.World.RedBayWeatherController>();
            var rainObject = new GameObject("Weather | Local Rain Emitter");
            rainObject.transform.SetParent(root, false);
            rainObject.transform.localPosition = Vector3.up * 14f;
            var rain = rainObject.AddComponent<ParticleSystem>();
            var main = rain.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 1.35f;
            main.startSpeed = 0f;
            main.startSize = .035f;
            main.maxParticles = 560;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = rain.emission;
            emission.rateOverTime = 310f;
            var shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, .2f, 22f);
            var velocity = rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = 2.2f;
            velocity.y = -17f;
            velocity.z = .3f;

            string rainPath = Materials + "/Rain_Streaks.mat";
            Material rainMaterial = AssetDatabase.LoadAssetAtPath<Material>(rainPath);
            Shader rainShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!rainShader) rainShader = Shader.Find("Particles/Standard Unlit");
            if (!rainShader) rainShader = Shader.Find("Universal Render Pipeline/Lit");
            if (!rainShader) rainShader = Shader.Find("Standard");
            if (!rainMaterial)
            {
                if (!rainShader)
                {
                    Debug.LogWarning("No compatible shader was found for the optional Red Bay rain effect.");
                    UnityEngine.Object.DestroyImmediate(rainObject);
                    UnityEngine.Object.DestroyImmediate(weather);
                    return;
                }
                rainMaterial = new Material(rainShader) { name = "Rain Streaks" };
                AssetDatabase.CreateAsset(rainMaterial, rainPath);
            }
            Color rainColor = new Color(.55f, .68f, .72f, .42f);
            if (rainMaterial.HasProperty("_BaseColor")) rainMaterial.SetColor("_BaseColor", rainColor);
            if (rainMaterial.HasProperty("_Color")) rainMaterial.SetColor("_Color", rainColor);
            var rainRenderer = rain.GetComponent<ParticleSystemRenderer>();
            rainRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            rainRenderer.lengthScale = 2.1f;
            rainRenderer.velocityScale = .08f;
            rainRenderer.sharedMaterial = rainMaterial;

            var serialized = new SerializedObject(weather);
            serialized.FindProperty("rain").objectReferenceValue = rain;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void CreateTrail(Transform root, TerrainData data, Material material,
            Vector2 a, Vector2 b, float width, string label = null)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(a, b) / 1.15f), 24, 96);
            var vertices = new Vector3[(steps + 1) * 2];
            var triangles = new int[steps * 6];
            Vector2 direction = (b - a).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x) * (width * .5f);
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
                for (int s = 0; s < 2; s++)
                {
                    Vector2 q = p + side * (s == 0 ? -1f : 1f);
                    float u = Mathf.InverseLerp(OriginX, OriginX + Width, q.x);
                    float v = Mathf.InverseLerp(OriginZ, OriginZ + Length, q.y);
                    float y = TerrainY + data.GetInterpolatedHeight(u, v) + .09f;
                    vertices[i * 2 + s] = new Vector3(q.x, y, q.y);
                }
                if (i == 0) continue;
                int t = (i - 1) * 6, p0 = (i - 1) * 2, p1 = i * 2;
                triangles[t] = p0; triangles[t+1] = p0+1; triangles[t+2] = p1;
                triangles[t+3] = p0+1; triangles[t+4] = p1+1; triangles[t+5] = p1;
            }
            var mesh = new Mesh { name = "Red Bay | " + (label ?? "packed earth trail") };
            mesh.vertices = vertices; mesh.triangles = triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Trail | " + (label ?? (a + " to " + b)));
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }

        static void AddLandmarks(Transform root, TerrainData data)
        {
            Material concrete = RedBayRealismAssetBuilder.GetSurfaceMaterial("SaltConcrete") ??
                CreateMaterial("Salt Stained Concrete", new Color(.31f,.33f,.31f), .12f);
            Material rust = RedBayRealismAssetBuilder.GetSurfaceMaterial("OxideSteel") ??
                CreateMaterial("Oxidized Steel", new Color(.19f,.13f,.09f), .62f);
            Material timber = RedBayRealismAssetBuilder.GetSurfaceMaterial("WeatheredTimber") ??
                CreateMaterial("Weathered Timber", new Color(.31f,.22f,.13f), .02f);
            Material warning = CreateMaterial("Faded Signal Paint", new Color(.48f,.34f,.12f), .08f);
            Material saltCrust = RedBayRealismAssetBuilder.GetSurfaceMaterial("SaltCrustEfflorescence") ??
                CreateMaterial("Caspian salt efflorescence", new Color(.66f,.63f,.54f), .0f);
            Material riverStone = RedBayRealismAssetBuilder.GetSurfaceMaterial("RiverBiofilmStone") ??
                CreateMaterial("River biofilm limestone", new Color(.24f,.28f,.22f), .02f);

            // 1. Fisherman's cove: jetty, net racks and beached skiff; house/shed are supplied by the story architecture kit.
            Vector3 cove = TerrainPoint(data, -350f, 150f);
            var village = new GameObject("POI 01 | Fisherman's Cove");
            village.transform.SetParent(root, false);
            village.transform.localPosition = cove;
            AddBox(village.transform, "Jetty", new Vector3(-36,1.1f,5), new Vector3(68,1.2f,5), timber);
            AddBox(village.transform, "Net rack", new Vector3(10,2.1f,-8), new Vector3(8,3.8f,.3f), rust);
            AddBox(village.transform, "Beached skiff", new Vector3(-12,.8f,-12), new Vector3(8,1.0f,2.2f), warning);

            // 2. Abandoned radar station on the forest ridge.
            Vector3 radar = TerrainPoint(data, 365f, 825f);
            var station = new GameObject("POI 02 | Black Pine Radar Station");
            station.transform.SetParent(root, false);
            station.transform.localPosition = radar;
            AddBox(station.transform, "Concrete bunker", Vector3.up * 2.2f, new Vector3(18,4.4f,14), concrete);
            AddBox(station.transform, "Roof slab", new Vector3(0,4.6f,0), new Vector3(20,.8f,16), rust);
            AddCylinder(station.transform, "Radar mast", new Vector3(7,12,4), new Vector3(.45f,8f,.45f), rust);
            AddCylinder(station.transform, "Dish", new Vector3(7,17,4), new Vector3(4.5f,.55f,4.5f), warning);
            AddBox(station.transform, "Generator shed", new Vector3(-14,1.6f,8), new Vector3(7,3.2f,6), concrete);
            AddBox(station.transform, "Collapsed wall", new Vector3(-12,1f,-10), new Vector3(8,2f,1.2f), rust);

            // 3. River crossing: concrete culvert, broken bridge and marsh markers.
            Vector3 crossing = TerrainPoint(data, 90f, 455f);
            var bridge = new GameObject("POI 03 | Flooded River Crossing");
            bridge.transform.SetParent(root, false);
            bridge.transform.localPosition = crossing;
            AddBox(bridge.transform, "Bridge deck", Vector3.up * 2.1f, new Vector3(24,1.2f,8), concrete);
            AddRotatedBox(bridge.transform, "Bridge approach ramp A", new Vector3(-16f,1.275f,0f),
                new Vector3(8f,.35f,8f), new Vector3(0f,0f,17.7f), concrete);
            AddRotatedBox(bridge.transform, "Bridge approach ramp B", new Vector3(16f,1.275f,0f),
                new Vector3(8f,.35f,8f), new Vector3(0f,0f,-17.7f), concrete);
            AddBox(bridge.transform, "Broken span", new Vector3(17,2.55f,3), new Vector3(8,.8f,7), rust);
            AddBox(bridge.transform, "Guard rail A", new Vector3(0,3.0f,-4), new Vector3(24,.45f,.45f), rust);
            AddBox(bridge.transform, "Guard rail B", new Vector3(0,3.0f,4), new Vector3(24,.45f,.45f), rust);
            AddCylinder(bridge.transform, "Culvert pipe", new Vector3(-10,.2f,0), new Vector3(2.2f,4f,2.2f), riverStone);

            // 4. Ridge watchtower and cable relay.
            Vector3 tower = TerrainPoint(data, 285f, 670f);
            var lookout = new GameObject("POI 04 | Ridge Watchtower");
            lookout.transform.SetParent(root, false);
            lookout.transform.localPosition = tower;
            AddBox(lookout.transform, "Tower legs", new Vector3(0,7,0), new Vector3(2.2f,14,2.2f), rust);
            AddBox(lookout.transform, "Observation platform", new Vector3(0,13.2f,0), new Vector3(10,1.1f,9), timber);
            AddBox(lookout.transform, "Cabin", new Vector3(0,16.0f,0), new Vector3(7,4.4f,6), concrete);
            AddBox(lookout.transform, "Roof", new Vector3(0,18.5f,0), new Vector3(8,.8f,7), rust);
            AddBox(lookout.transform, "Signal pole", new Vector3(4,23,2), new Vector3(.3f,9,.3f), warning);

            // 5. Coastal wreck: broken hull, scattered containers and a signal flare point.
            Vector3 wreck = TerrainPoint(data, -430f, -15f);
            var ship = new GameObject("POI 05 | The Salt Wreck");
            ship.transform.SetParent(root, false);
            ship.transform.localPosition = wreck;
            AddBox(ship.transform, "Broken hull", Vector3.up * 1.2f, new Vector3(30,2.4f,8), saltCrust);
            AddBox(ship.transform, "Raised bow", new Vector3(-12,3.2f,0), new Vector3(7,4f,8), concrete);
            AddBox(ship.transform, "Cargo container", new Vector3(7,2.1f,2), new Vector3(8,4.2f,5), warning);
            AddCylinder(ship.transform, "Mast", new Vector3(0,7,-2), new Vector3(.25f,5f,.25f), saltCrust);
        }

        static List<NavMeshBuildSource> AddLandmarkNavigationSources(
            Transform worldRoot, List<Bounds> terrainExclusions)
        {
            string[] landmarkNames =
            {
                "POI 01 | Fisherman's Cove",
                "POI 02 | Black Pine Radar Station",
                "POI 03 | Flooded River Crossing",
                "POI 04 | Ridge Watchtower",
                "POI 05 | The Salt Wreck"
            };
            var sources = new List<NavMeshBuildSource>();
            int walkableSources = 0;
            int obstacleSources = 0;

            foreach (string landmarkName in landmarkNames)
            {
                Transform landmark = worldRoot.Find(landmarkName);
                if (!landmark) continue;
                MeshFilter[] filters = landmark.GetComponentsInChildren<MeshFilter>(true);
                foreach (MeshFilter filter in filters)
                {
                    if (!filter || !filter.sharedMesh) continue;
                    MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
                    if (!renderer) continue;

                    Bounds worldBounds = renderer.bounds;
                    terrainExclusions.Add(new Bounds(
                        new Vector3(worldBounds.center.x,0f,worldBounds.center.z),
                        new Vector3(worldBounds.size.x+1f,Height+30f,worldBounds.size.z+1f)));

                    string partName = filter.gameObject.name;
                    bool walkable = partName == "Bridge deck" ||
                        partName == "Bridge approach ramp A" ||
                        partName == "Bridge approach ramp B";
                    sources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Mesh,
                        sourceObject = filter.sharedMesh,
                        transform = filter.transform.localToWorldMatrix,
                        area = walkable ? 0 : 1
                    });
                    if (walkable) walkableSources++; else obstacleSources++;
                }
            }

            Debug.Log("Red Bay landmark navigation: " + walkableSources +
                " walkable bridge surfaces and " + obstacleSources +
                " non-walkable landmark meshes registered; Terrain NavMesh cutouts applied.");
            return sources;
        }

        static Vector3 TerrainPoint(TerrainData data, float x, float z)
        {
            float u = Mathf.InverseLerp(OriginX, OriginX + Width, x);
            float v = Mathf.InverseLerp(OriginZ, OriginZ + Length, z);
            return new Vector3(x, TerrainY + data.GetInterpolatedHeight(u, v), z);
        }

        static GameObject AddVisualPrimitive(Transform parent, PrimitiveType type, string name,
            Vector3 position, Vector3 scale, Quaternion rotation, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            Collider collider = go.GetComponent<Collider>();
            if (collider) UnityEngine.Object.DestroyImmediate(collider);
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static void AddVisualCableSegment(Transform parent, string name, Vector3 start,
            Vector3 end, float diameter, Material material)
        {
            Vector3 delta = end - start;
            if (delta.sqrMagnitude < .0001f)
                throw new ArgumentException("Cable endpoints must be distinct.", nameof(end));
            AddVisualPrimitive(parent, PrimitiveType.Cube, name, (start + end) * .5f,
                new Vector3(diameter, diameter, delta.magnitude),
                Quaternion.LookRotation(delta.normalized, Vector3.up), material);
        }

        static void AddPrimitive(Transform parent, PrimitiveType type, string name,
            Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>();
            if (collider) UnityEngine.Object.DestroyImmediate(collider);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static void AddRotatedBox(Transform parent, string name, Vector3 position,
            Vector3 scale, Vector3 euler, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent,false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static void AddBox(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static void AddCylinder(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static Material CreateMaterial(string name, Color color, float metallic)
        {
            string path = Materials + "/" + name.Replace(" ", "_") + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
            {
                existing.color = color;
                if (existing.HasProperty("_BaseColor")) existing.SetColor("_BaseColor", color);
                if (existing.HasProperty("_Metallic")) existing.SetFloat("_Metallic", metallic);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = name, color = color, enableInstancing = true };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Mesh BuildNavigationSource(TerrainData data, List<Bounds> terrainExclusions)
        {
            const int stride = 2;
            int side = (HeightResolution - 1) / stride + 1;
            var vertices = new Vector3[side * side];
            var triangles = new List<int>((side - 1) * (side - 1) * 6);
            for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                float u = x * stride / (HeightResolution - 1f);
                float v = z * stride / (HeightResolution - 1f);
                vertices[z * side + x] = new Vector3(u * Width, data.GetInterpolatedHeight(u, v), v * Length);
                if (x == 0 || z == 0) continue;
                float cellWorldX = OriginX + (x - .5f) * stride * Width / (HeightResolution - 1f);
                float cellWorldZ = OriginZ + (z - .5f) * stride * Length / (HeightResolution - 1f);
                // The modular outpost owns its own walkable floor and obstacle sources.
                // Exclude its footprint from the Terrain NavMesh to avoid stacked surfaces.
                bool excluded = cellWorldX >= -17f && cellWorldX <= 9f &&
                    cellWorldZ >= 123f && cellWorldZ <= 145f;
                if (!excluded && terrainExclusions != null)
                {
                    Vector3 cellCenter = new Vector3(cellWorldX, 0f, cellWorldZ);
                    for (int e = 0; e < terrainExclusions.Count; e++)
                    {
                        if (!terrainExclusions[e].Contains(cellCenter)) continue;
                        excluded = true;
                        break;
                    }
                }
                if (excluded) continue;
                int i = z * side + x;
                triangles.Add(i - side - 1); triangles.Add(i - 1); triangles.Add(i);
                triangles.Add(i); triangles.Add(i - side); triangles.Add(i - side - 1);
            }
            var mesh = new Mesh { name = "Red Bay | navigation terrain (2 m grid)" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static List<NavMeshBuildSource> AddChapter01HeroAssets(Transform worldRoot, TerrainData data,
            List<Bounds> terrainExclusions)
        {
            var sources = new List<NavMeshBuildSource>();
            var group = new GameObject(HeroAssetRootName);
            group.transform.SetParent(worldRoot, false);

            for (int i = 0; i < HeroAssetIds.Length; i++)
            {
                string id = HeroAssetIds[i];
                string prefabPath = HeroPrefabRoot + "/" + id + "_PF.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (!prefab)
                    throw new InvalidOperationException(
                        "Required Chapter 01 hero prefab is missing after source preflight: " + prefabPath);

                GameObject instance = PrefabUtility.InstantiatePrefab(
                    prefab, SceneManager.GetActiveScene()) as GameObject;
                if (!instance)
                    throw new InvalidOperationException("Could not instantiate Chapter 01 hero prefab: " + prefabPath);

                instance.name = id;
                instance.transform.SetParent(group.transform, false);
                Vector2 anchor = HeroAssetAnchors[i];
                Vector3 ground = TerrainPoint(data, anchor.x, anchor.y);
                instance.transform.localPosition = ground + Vector3.up * .015f;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;
                instance.isStatic = id != "DE_RB_EchoTraceRecorder";

                if (id == "DE_RB_HoldingAnnex")
                    AddHoldingAnnexNavigationSources(instance.transform, terrainExclusions, sources);
                else if (id == "DE_RB_RiverCaveMouth")
                    AddCaveNavigationSources(instance.transform, sources);
            }

            RedBayChapter01SourceModelPipeline.CleanupLegacySceneInstancesIfOwned(worldRoot);
            Debug.Log("[Red Bay Hero Integration] Installed the holding annex, river cave arch and Echo Trace recorder as children of the 1 km world root. Annex floor/wall navigation proxies and cave rock obstacles were registered.");
            return sources;
        }

        static void AddHoldingAnnexNavigationSources(Transform annex,
            List<Bounds> terrainExclusions, List<NavMeshBuildSource> sources)
        {
            // Measured OBJ bounds: X [-8.1,+8.1], Z [-7.37,+5.1].
            // The detention cage projects from the south facade along -Z, not +X.
            // Keep the full authored footprint out of the Terrain NavMesh and supply
            // explicit floor/threshold/cage surfaces plus bounded wall volumes.
            terrainExclusions.Add(new Bounds(
                new Vector3(annex.position.x, 0f, annex.position.z - 1.1f),
                new Vector3(16.6f, Height + 100f, 12.8f)));

            AddNavMeshBoxSource(sources, annex, new Vector3(0f,.27f,0f),
                new Vector3(14.9f,.10f,9.0f), 0);
            AddNavMeshBoxSource(sources, annex, new Vector3(4.55f,.12f,-5.18f),
                new Vector3(1.70f,.24f,.78f), 0);
            AddNavMeshBoxSource(sources, annex, new Vector3(5.9f,.13f,-6.18f),
                new Vector3(3.25f,.12f,2.20f), 0);

            const float wallY = 2.27f;
            const float wallHeight = 3.9f;
            const float wallThickness = .34f;
            AddNavMeshBoxSource(sources, annex, new Vector3(0f,wallY,4.82f),
                new Vector3(16f,wallHeight,wallThickness), 1);
            AddNavMeshBoxSource(sources, annex, new Vector3(-7.82f,wallY,0f),
                new Vector3(wallThickness,wallHeight,9.65f), 1);
            AddNavMeshBoxSource(sources, annex, new Vector3(7.82f,wallY,0f),
                new Vector3(wallThickness,wallHeight,9.65f), 1);
            AddNavMeshBoxSource(sources, annex, new Vector3(-6.49f,wallY,-4.82f),
                new Vector3(3.02f,wallHeight,wallThickness), 1);
            // The west-facing barred window is a visual opening, not an AI doorway.
            AddNavMeshBoxSource(sources, annex, new Vector3(-4.3f,wallY,-4.82f),
                new Vector3(1.35f,wallHeight,wallThickness), 1);
            AddNavMeshBoxSource(sources, annex, new Vector3(.15f,wallY,-4.82f),
                new Vector3(7.55f,wallHeight,wallThickness), 1);
            AddNavMeshBoxSource(sources, annex, new Vector3(6.59f,wallY,-4.82f),
                new Vector3(2.82f,wallHeight,wallThickness), 1);
            AddNavMeshBoxSource(sources, annex, new Vector3(0f,4.22f,0f),
                new Vector3(16.25f,.28f,10.25f), 1);

            // The measured attached cage occupies X ~= 4.2..7.6 and Z ~= -7.37..-5.
            AddNavMeshBoxSource(sources, annex, new Vector3(4.2f,1.67f,-6.18f),
                new Vector3(.08f,3.08f,2.38f), 1);
            AddNavMeshBoxSource(sources, annex, new Vector3(7.6f,1.67f,-6.18f),
                new Vector3(.08f,3.08f,2.38f), 1);
            AddNavMeshBoxSource(sources, annex, new Vector3(5.9f,1.67f,-7.37f),
                new Vector3(3.4f,3.08f,.08f), 1);
        }

        static void AddCaveNavigationSources(Transform cave, List<NavMeshBuildSource> sources)
        {
            int registered = 0;
            foreach (MeshFilter filter in cave.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter || !filter.sharedMesh ||
                    filter.gameObject.name.StartsWith("LOD1", StringComparison.Ordinal))
                    continue;
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Mesh,
                    sourceObject = filter.sharedMesh,
                    transform = filter.transform.localToWorldMatrix,
                    area = 1
                });
                registered++;
            }
            if (registered == 0)
                throw new InvalidOperationException("River cave source prefab has no LOD0 mesh for navigation obstacle baking.");

            // Preserve the measured 6.4 m x 4.1 m portal. The mesh provides the authored
            // rock surface, while these compact volumes ensure the NavMesh cannot route
            // agents through the solid side piers or the overhead limestone spandrel.
            AddNavMeshBoxSource(sources, cave, new Vector3(-7.1f,3.0f,0f),
                new Vector3(7.8f,6.0f,12.0f), 1);
            AddNavMeshBoxSource(sources, cave, new Vector3(7.1f,3.0f,0f),
                new Vector3(7.8f,6.0f,12.0f), 1);
            AddNavMeshBoxSource(sources, cave, new Vector3(0f,6.05f,0f),
                new Vector3(6.4f,3.9f,12.0f), 1);
        }

        static void AddNavMeshBoxSource(List<NavMeshBuildSource> sources, Transform origin,
            Vector3 localCenter, Vector3 size, int area)
        {
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = size,
                transform = origin.localToWorldMatrix *
                    Matrix4x4.TRS(localCenter, Quaternion.identity, Vector3.one),
                area = area
            });
        }

        static List<NavMeshBuildSource> AddWorldArchitecture(
            Transform worldRoot, TerrainData data, List<Bounds> terrainExclusions)
        {
            const string prefabRoot = "Assets/Generated/RedBayRealism/Prefabs/Architecture";
            var navSources = new List<NavMeshBuildSource>();
            var group = new GameObject("Red Bay | Story Architecture");
            group.transform.SetParent(worldRoot, false);

            foreach (ArchitecturePlacement placement in ArchitecturePlacements)
            {
                string path = prefabRoot + "/DE_RB_" + placement.id + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab)
                    throw new FileNotFoundException("Red Bay architecture prefab is missing: " + path);

                GameObject instance = PrefabUtility.InstantiatePrefab(prefab, worldRoot.gameObject.scene) as GameObject;
                if (!instance) throw new InvalidOperationException("Could not instantiate Red Bay architecture: " + placement.id);
                instance.name = "ARCH | " + placement.id;
                instance.transform.SetParent(group.transform, false);
                Vector3 ground = TerrainPoint(data, placement.x, placement.z);
                instance.transform.localPosition = new Vector3(placement.x, ground.y - .20f, placement.z);
                instance.transform.localRotation = Quaternion.Euler(0f, placement.yaw, 0f);
                instance.transform.localScale = Vector3.one;

                float radians = placement.yaw * Mathf.Deg2Rad;
                Vector3 entryOffset = placement.enterable
                    ? Quaternion.Euler(0f, placement.yaw, 0f) * new Vector3(0f, 0f, -.9f)
                    : Vector3.zero;
                float halfX = Mathf.Abs(Mathf.Cos(radians)) * placement.width * .5f +
                              Mathf.Abs(Mathf.Sin(radians)) * placement.depth * .5f +
                              .25f + Mathf.Abs(entryOffset.x);
                float halfZ = Mathf.Abs(Mathf.Sin(radians)) * placement.width * .5f +
                              Mathf.Abs(Mathf.Cos(radians)) * placement.depth * .5f +
                              .25f + Mathf.Abs(entryOffset.z);
                terrainExclusions.Add(new Bounds(
                    new Vector3(placement.x, 0f, placement.z),
                    new Vector3(halfX * 2f, Height + 100f, halfZ * 2f)));

                MeshFilter[] filters = instance.GetComponentsInChildren<MeshFilter>(true);
                if (filters.Length == 0)
                    throw new InvalidOperationException("Red Bay architecture prefab contains no meshes: " + placement.id);
                foreach (MeshFilter filter in filters)
                {
                    if (!filter || !filter.sharedMesh) continue;
                    string partName = filter.gameObject.name;
                    if (partName.StartsWith("LOD1 |", StringComparison.Ordinal)) continue;
                    if (partName.StartsWith("Foundation |", StringComparison.Ordinal)) continue;
                    bool walkableFloor = placement.enterable &&
                        (partName.StartsWith("Interior | raised floor slab", StringComparison.Ordinal) ||
                         partName.StartsWith("Entry |", StringComparison.Ordinal));
                    navSources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Mesh,
                        sourceObject = filter.sharedMesh,
                        transform = filter.transform.localToWorldMatrix,
                        area = walkableFloor ? 0 : 1
                    });
                }

                foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(child.gameObject,
                        StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }
            return navSources;
        }

        static List<NavMeshBuildSource> AddPropPackDressing(Transform worldRoot, TerrainData data)
        {
            const string prefabRoot = "Assets/Generated/RedBayPropPack/Prefabs";
            var navSources = new List<NavMeshBuildSource>();
            var group = new GameObject("Red Bay | Production Prop Dressing");
            group.transform.SetParent(worldRoot, false);

            for (int i = 0; i < PropPlacements.Length; i++)
            {
                PropPlacement placement = PropPlacements[i];
                string path = prefabRoot + "/DE_RB_" + placement.id + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab)
                    throw new FileNotFoundException("Red Bay production prop prefab is missing: " + path);
                if (!prefab.GetComponent<LODGroup>() || !prefab.GetComponent<BoxCollider>())
                    throw new InvalidOperationException("Red Bay prop must contain LODGroup and root BoxCollider: " + path);

                GameObject instance = PrefabUtility.InstantiatePrefab(prefab, worldRoot.gameObject.scene) as GameObject;
                if (!instance) throw new InvalidOperationException("Could not instantiate Red Bay prop: " + placement.id);
                instance.name = "PROP | " + placement.id + " | " + i.ToString("00");
                instance.transform.SetParent(group.transform, false);
                Vector3 ground = TerrainPoint(data, placement.x, placement.z);
                instance.transform.localPosition = ground + Vector3.up * .015f;
                instance.transform.localRotation = Quaternion.Euler(0f, placement.yaw, 0f);
                instance.transform.localScale = Vector3.one;
                foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(child.gameObject,
                        StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

                if (placement.blocksNavigation)
                {
                    BoxCollider box = instance.GetComponent<BoxCollider>();
                    navSources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Box,
                        size = box.size,
                        transform = instance.transform.localToWorldMatrix *
                            Matrix4x4.TRS(box.center, Quaternion.identity, Vector3.one),
                        area = 1
                    });
                }
            }
            return navSources;
        }

        static List<NavMeshBuildSource> AddCommunicationsOutpost(Transform worldRoot, TerrainData terrainData)
        {
            TextAsset layoutAsset = Resources.Load<TextAsset>("Environment/RedBay/OutpostLayout");
            if (!layoutAsset)
                throw new FileNotFoundException("Red Bay OutpostLayout.json is required for the production world build.");

            OutpostLayout layout = JsonUtility.FromJson<OutpostLayout>(layoutAsset.text);
            if (layout == null || layout.placements == null || layout.placements.Length == 0)
                throw new InvalidOperationException("Red Bay communications outpost layout is empty.");

            Material concrete = CreateMaterial("Outpost Weathered Concrete", new Color(.31f,.34f,.32f), .06f);
            Material metal = CreateMaterial("Outpost Corroded Metal", new Color(.18f,.22f,.21f), .48f);
            Material timber = CreateMaterial("Outpost Aged Timber", new Color(.34f,.27f,.19f), .02f);
            Material rubble = CreateMaterial("Outpost Dark Rubble", new Color(.21f,.23f,.22f), .03f);

            float u = Mathf.InverseLerp(OriginX, OriginX + Width, -10f);
            float v = Mathf.InverseLerp(OriginZ, OriginZ + Length, 130f);
            float groundY = TerrainY + terrainData.GetInterpolatedHeight(u, v) + .02f;

            var outpost = new GameObject("Red Bay - Abandoned Communications Outpost");
            outpost.transform.SetParent(worldRoot, false);
            outpost.transform.localPosition = new Vector3(-10f, groundY, 130f);

            var navSources = new List<NavMeshBuildSource>();
            int builtMeshes = 0;
            foreach (OutpostPiece placement in layout.placements)
            {
                if (placement == null || string.IsNullOrEmpty(placement.asset))
                    throw new InvalidOperationException("Red Bay outpost layout contains an empty placement.");

                GameObject prefab = Resources.Load<GameObject>("Environment/RedBay/Models/" + placement.asset);
                if (!prefab)
                    throw new FileNotFoundException("Red Bay outpost model is missing: " + placement.asset);

                GameObject piece = UnityEngine.Object.Instantiate(prefab, outpost.transform, false);
                piece.name = placement.asset;
                foreach (Transform child in piece.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(child.gameObject,
                        StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                piece.transform.localPosition = new Vector3(placement.x, placement.y, placement.z);
                piece.transform.localRotation = Quaternion.Euler(0f, placement.yaw, 0f);
                piece.transform.localScale = Vector3.one * Mathf.Max(.01f, placement.scale);

                Material pieceMaterial = placement.asset == "SM_Crate_Broken" ? timber :
                    placement.asset == "SM_Rubble_Pile" ? rubble :
                    placement.asset == "SM_Barrel_Dented" || placement.asset == "SM_Pipe_2m" ||
                    placement.asset == "SM_Vent_Wall" || placement.asset.StartsWith("SM_Roof_", StringComparison.Ordinal) ||
                    placement.asset == "SM_Wall_Reinforced_4m" ? metal : concrete;

                MeshFilter[] filters = piece.GetComponentsInChildren<MeshFilter>(true);
                if (filters.Length == 0)
                    throw new InvalidOperationException("Outpost model has no MeshFilter: " + placement.asset);

                foreach (MeshFilter filter in filters)
                {
                    Mesh mesh = filter.sharedMesh;
                    MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
                    if (!mesh || !renderer)
                        throw new InvalidOperationException("Outpost mesh or renderer is missing: " + placement.asset);

                    Material[] slots = renderer.sharedMaterials;
                    if (slots == null || slots.Length == 0) slots = new Material[mesh.subMeshCount];
                    for (int i = 0; i < slots.Length; i++) slots[i] = pieceMaterial;
                    renderer.sharedMaterials = slots;

                    MeshCollider collider = filter.GetComponent<MeshCollider>();
                    if (!collider) collider = filter.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = mesh;
                    collider.convex = false;

                    bool walkable = placement.asset == "SM_Floor_4m" || placement.asset == "SM_Stairs_4m";
                    navSources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Mesh,
                        sourceObject = mesh,
                        transform = filter.transform.localToWorldMatrix,
                        area = walkable ? 0 : 1
                    });
                    builtMeshes++;
                }
            }

            if (builtMeshes == 0)
                throw new InvalidOperationException("Red Bay communications outpost produced no navigation/render meshes.");

            InstallSatellitePanelCandidate(outpost.transform);
            BuildOutpostLOD1(outpost);
            return navSources;
        }

        static void BuildOutpostLOD1(GameObject outpost)
        {
            if (!outpost) throw new ArgumentNullException(nameof(outpost));
            if (outpost.GetComponent<LODGroup>()) return;
            Material lodMaterial = CreateMaterial("Outpost Weathered Concrete",
                new Color(.31f,.34f,.32f), .06f);

            const string lodFolder = "Assets/Resources/World/RedBay/OutpostLOD";
            const string meshPath = lodFolder + "/DE_RB_Outpost_LOD1_Silhouette.asset";
            EnsureFolder("Assets/Resources/World");
            EnsureFolder("Assets/Resources/World/RedBay");
            EnsureFolder(lodFolder);
            AssetDatabase.DeleteAsset(meshPath);

            Renderer[] lod0 = outpost.GetComponentsInChildren<Renderer>(true);
            var boxes = new List<CombineInstance>(outpost.transform.childCount);
            Matrix4x4 worldToOutpost = outpost.transform.worldToLocalMatrix;
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cubeMesh = cube.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(cube);

            // One oriented bounds proxy per authored module, not one proxy per sub-mesh.
            // This keeps the distant compound silhouette to roughly 800 triangles.
            foreach (Transform piece in outpost.transform)
            {
                if (!piece || piece.name.StartsWith("LOD1 |", StringComparison.Ordinal)) continue;
                MeshFilter[] pieceFilters = piece.GetComponentsInChildren<MeshFilter>(true);
                bool hasBounds = false;
                Bounds pieceBounds = new Bounds();
                foreach (MeshFilter filter in pieceFilters)
                {
                    if (!filter || !filter.sharedMesh) continue;
                    Bounds meshBounds = filter.sharedMesh.bounds;
                    Matrix4x4 meshToPiece = piece.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        Vector3 localCorner = new Vector3(
                            (corner & 1) == 0 ? meshBounds.min.x : meshBounds.max.x,
                            (corner & 2) == 0 ? meshBounds.min.y : meshBounds.max.y,
                            (corner & 4) == 0 ? meshBounds.min.z : meshBounds.max.z);
                        Vector3 point = meshToPiece.MultiplyPoint3x4(localCorner);
                        if (!hasBounds)
                        {
                            pieceBounds = new Bounds(point,Vector3.zero);
                            hasBounds = true;
                        }
                        else pieceBounds.Encapsulate(point);
                    }
                }
                if (!hasBounds || pieceBounds.size.sqrMagnitude < .0001f) continue;
                boxes.Add(new CombineInstance
                {
                    mesh = cubeMesh,
                    transform = worldToOutpost * piece.localToWorldMatrix *
                                Matrix4x4.TRS(pieceBounds.center,Quaternion.identity,pieceBounds.size)
                });
            }

            if (boxes.Count == 0 || lod0.Length == 0)
                throw new InvalidOperationException("Red Bay outpost LOD generation found no source geometry.");

            var silhouette = new Mesh { name = "DE_RB_Outpost_LOD1_Silhouette" };
            silhouette.indexFormat = IndexFormat.UInt32;
            silhouette.CombineMeshes(boxes.ToArray(),true,true,false);
            silhouette.RecalculateBounds();
            silhouette.RecalculateNormals();
            AssetDatabase.CreateAsset(silhouette,meshPath);

            var lodObject = new GameObject("LOD1 | Outpost | Silhouette");
            lodObject.transform.SetParent(outpost.transform,false);
            lodObject.AddComponent<MeshFilter>().sharedMesh = silhouette;
            MeshRenderer lodRenderer = lodObject.AddComponent<MeshRenderer>();
            lodRenderer.sharedMaterial = lodMaterial;
            lodRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            GameObjectUtility.SetStaticEditorFlags(lodObject,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

            LODGroup group = outpost.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            group.fadeTransitionWidth = .15f;
            group.SetLODs(new[]
            {
                new LOD(.38f,lod0),
                new LOD(.08f,new Renderer[] { lodRenderer })
            });
            group.RecalculateBounds();
            AssetDatabase.SaveAssets();
            Debug.Log("Red Bay outpost LOD1: " + boxes.Count + " module bounds, " +
                      (silhouette.triangles.Length / 3) + " triangles, one renderer.");
        }

        static NavMeshData BakeNavMesh(TerrainData terrain, Mesh sourceMesh, List<NavMeshBuildSource> outpostSources)
        {
            if (NavMesh.GetSettingsCount() == 0)
                throw new InvalidOperationException("No NavMesh agent settings are configured in this project.");
            var settings = NavMesh.GetSettingsByIndex(0);
            var source = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Mesh,
                sourceObject = sourceMesh,
                transform = Matrix4x4.TRS(new Vector3(OriginX, TerrainY, OriginZ), Quaternion.identity, Vector3.one),
                area = 0
            };
            var sources = new List<NavMeshBuildSource> { source };
            if (outpostSources != null) sources.AddRange(outpostSources);
            var bounds = new Bounds(
                new Vector3(0f, Height * .5f + TerrainY, Length * .5f + OriginZ),
                new Vector3(Width, Height + 30f, Length));
            NavMeshData result = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (!result) throw new InvalidOperationException("Unity could not bake the Red Bay open-world NavMesh.");
            result.name = "RedBay_OpenWorld_NavMesh";
            return result;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
