#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using DeadEarth.World;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Editor-only production builder for a grounded Caspian architectural kit,
    /// bounded environmental dressing and small, reusable Red Bay VFX prefabs.
    /// It never edits mission data, save data, campaign IDs or Ajax assets.
    /// </summary>
    public static class RedBayRealismAssetBuilder
    {
        private const string Root = "Assets/Generated/RedBayRealism";
        private const string TextureRoot = Root + "/Textures";
        private const string TextureV2Root = TextureRoot + "/PBR_V2";
        private const string LegacyBackupRoot = Root + "/LegacyMaterialBackups";
        private const string MaterialRoot = Root + "/Materials";
        private const string MeshRoot = Root + "/Meshes";
        private const string PrefabRoot = Root + "/Prefabs";
        private const string ArchitectureRoot = PrefabRoot + "/Architecture";
        private const string VfxRoot = PrefabRoot + "/VFX";
        private const string DressingPrefabPath = PrefabRoot + "/RedBay_500_DetailPass.prefab";
        private const string DressingRootName = "RED BAY | 500-point Environmental Detail Pass";
        private const int TextureSize = 1024;
        private const int DetailTarget = 500;

        private struct DetailClearance
        {
            public Vector2 Position;
            public float Radius;
            public DetailClearance(Vector2 position, float radius)
            { Position = position; Radius = radius; }
        }

        private static readonly List<DetailClearance> MissionClearancePoints =
            new List<DetailClearance>(1800);
        // Keep the 500-point deterministic dressing pass out of both playable flank corridors.
        private static readonly Vector2[] WesternForestFlankRoute =
        {
            new Vector2(-30f,105f), new Vector2(-52f,130f),
            new Vector2(-45f,158f), new Vector2(-18f,180f)
        };
        private static readonly Vector2[] EasternUtilityFlankRoute =
        {
            new Vector2(18f,105f), new Vector2(38f,126f),
            new Vector2(42f,153f), new Vector2(22f,178f)
        };
        private const float SectorSize = 24f;
        private const float TerrainOriginX = -512f;
        private const float TerrainOriginZ = -60f;
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly Dictionary<PrimitiveType, Mesh> PrimitiveMeshes = new Dictionary<PrimitiveType, Mesh>();

        private enum RoofKind { Terracotta, Corrugated, Flat }

        private sealed class BuildingSpec
        {
            public string Id;
            public string Label;
            public float Width, Depth, WallHeight;
            public RoofKind Roof;
            public string WallMaterial;
            public string RoofMaterial;
            public bool Enterable;
            public bool TimberCladding;
            public bool IndustrialDetails;
        }

        private sealed class VfxSpec
        {
            public string Id;
            public bool Loop;
            public int BurstMin, BurstMax, MaxParticles;
            public float Duration, Lifetime, Speed, Size, Rate, Gravity;
            public Color Start, End;
            public float ConeAngle, ConeRadius;
            public bool UseNoise;
            public bool Stretched;
        }

        private struct DetailZone
        {
            public string Name;
            public int Count;
            public float MinX, MaxX, MinZ, MaxZ;
            public int Biome;
        }

        private static readonly BuildingSpec[] Buildings =
        {
            new BuildingSpec { Id="CaspianFisherHouse", Label="Caspian Fisher Family House", Width=8.6f, Depth=7.2f, WallHeight=2.8f, Roof=RoofKind.Terracotta, WallMaterial="SaltPlaster", RoofMaterial="TerracottaTile", Enterable=true, TimberCladding=true },
            new BuildingSpec { Id="FishingNetShed", Label="Fishing Net and Boat Shed", Width=7.4f, Depth=5.8f, WallHeight=2.65f, Roof=RoofKind.Corrugated, WallMaterial="WeatheredTimber", RoofMaterial="OxideSteel", Enterable=false, TimberCladding=true },
            new BuildingSpec { Id="QuarantineCheckpointOffice", Label="Quarantine Checkpoint Office", Width=12.5f, Depth=8.4f, WallHeight=3.2f, Roof=RoofKind.Flat, WallMaterial="SaltConcrete", RoofMaterial="SaltConcrete", Enterable=false, IndustrialDetails=true },
            new BuildingSpec { Id="RelayServiceHut", Label="Coastal Relay Service Hut", Width=8.2f, Depth=6.4f, WallHeight=2.9f, Roof=RoofKind.Corrugated, WallMaterial="SaltConcrete", RoofMaterial="OxideSteel", Enterable=true, IndustrialDetails=true },
            new BuildingSpec { Id="FieldClinic", Label="Field Clinic and Triage Room", Width=13.2f, Depth=9.4f, WallHeight=3.15f, Roof=RoofKind.Flat, WallMaterial="SaltPlaster", RoofMaterial="SaltConcrete", Enterable=true },
            new BuildingSpec { Id="ForestRangerShelter", Label="Hyrcanian Forest Ranger Shelter", Width=7.8f, Depth=6.8f, WallHeight=2.75f, Roof=RoofKind.Terracotta, WallMaterial="WeatheredTimber", RoofMaterial="TerracottaTile", Enterable=true, TimberCladding=true },
            new BuildingSpec { Id="CoastalMaintenanceWarehouse", Label="Coastal Maintenance Warehouse", Width=18.4f, Depth=12.4f, WallHeight=4.4f, Roof=RoofKind.Corrugated, WallMaterial="SaltConcrete", RoofMaterial="OxideSteel", Enterable=false, IndustrialDetails=true },
            new BuildingSpec { Id="WaterPumpHouse", Label="Floodplain Water Pump House", Width=9.4f, Depth=7.8f, WallHeight=3.0f, Roof=RoofKind.Flat, WallMaterial="SaltConcrete", RoofMaterial="OxideSteel", Enterable=false, IndustrialDetails=true }
        };

        private static readonly DetailZone[] Zones =
        {
            new DetailZone { Name="WesternShore", Count=110, MinX=-505f, MaxX=-270f, MinZ=-48f, MaxZ=82f, Biome=0 },
            new DetailZone { Name="FishingCove", Count=90, MinX=-445f, MaxX=-265f, MinZ=92f, MaxZ=248f, Biome=1 },
            new DetailZone { Name="HyrcanianForest", Count=150, MinX=-245f, MaxX=230f, MinZ=310f, MaxZ=780f, Biome=2 },
            new DetailZone { Name="PineRidge", Count=65, MinX=245f, MaxX=455f, MinZ=700f, MaxZ=960f, Biome=3 },
            new DetailZone { Name="FloodplainBanks", Count=85, MinX=38f, MaxX=176f, MinZ=302f, MaxZ=660f, Biome=4 }
        };

        private static readonly string[] DetailFamilies =
        {
            "CaspianShale", "Driftwood", "SaltPlank", "ConcreteFragment", "Sandbag",
            "OxideDrum", "ReedStem", "FishingFloat", "TornCanvas", "NetWeight"
        };

        [MenuItem("DEAD-EARTH/Production/Build Red Bay Realism Kit")]
        public static void BuildAll()
        {
            if (AssetDatabase.IsValidFolder(Root) &&
                !EditorDestructiveOperationGuard.Confirm(
                    "Rebuild generated Red Bay architecture, shared PBR materials, textures, LODs and VFX assets.",
                    Root, TextureRoot, MaterialRoot, MeshRoot, PrefabRoot))
                return;
            BuildAllInternal(false, null);
        }

        /// <summary>Builds the complete Red Bay architecture/material/VFX library and deterministically refreshes the 500-point dressing pass for the supplied world Terrain.</summary>
        public static Material GetSurfaceMaterial(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return Materials.TryGetValue(id,out Material material) ? material : null;
        }

        public static void BuildForOpenWorld(Terrain terrain)
        {
            if (!terrain || !terrain.terrainData)
                throw new ArgumentException("A valid Red Bay Terrain is required for the open-world realism pass.", nameof(terrain));
            BuildAllInternal(true, terrain);
        }

        public static GameObject InstantiateOpenWorldDetailPass(Transform worldRoot)
        {
            if (!worldRoot) throw new ArgumentNullException(nameof(worldRoot));
            Transform existing = worldRoot.Find(DressingRootName);
            if (existing) return existing.gameObject;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DressingPrefabPath);
            if (!prefab)
                throw new InvalidOperationException("The 500-point Red Bay detail prefab is missing. Build the Realism Kit before installing the world.");
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, worldRoot.gameObject.scene) as GameObject;
            if (!instance) throw new InvalidOperationException("Unity could not instantiate the Red Bay 500-point detail prefab.");
            instance.transform.SetParent(worldRoot, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            return instance;
        }

        static void BuildAllInternal(bool forceDetailRebuild, Terrain terrainOverride)
        {
            Materials.Clear();
            EnsureFolder("Assets/Generated");
            EnsureFolder(Root);
            EnsureFolder(TextureRoot);
            EnsureFolder(TextureV2Root);
            EnsureFolder(LegacyBackupRoot);
            EnsureFolder(MaterialRoot);
            EnsureFolder(MeshRoot);
            EnsureFolder(PrefabRoot);
            EnsureFolder(ArchitectureRoot);
            EnsureFolder(VfxRoot);

            BuildSurfaceLibrary();
            BuildArchitectureKit();
            BuildArchitectureLODPass();
            BuildVfxLibrary();

            Terrain terrain = terrainOverride ? terrainOverride : Terrain.activeTerrain;
            if (terrain && terrain.terrainData)
                BuildEnvironmentalDetailPass(terrain, forceDetailRebuild);
            else
                Debug.LogWarning("Red Bay architecture and VFX assets were built. The 500-point world dressing pass was skipped because no active Terrain was supplied.");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("Red Bay Realism Kit authoring pass finished: eight architecture prefabs, ten shared PBR surface families, eleven bounded VFX prefabs and a deterministic 500-placement static detail prefab. No campaign or mission state was changed.");
        }

        [MenuItem("DEAD-EARTH/World/Install 500-point Detail Pass into Chapter 01")]
        public static void InstallDetailPassIntoChapter01()
        {
            const string scenePath = "Assets/Scenes/Chapter01.unity";
            const string worldPrefabPath = "Assets/Resources/World/RedBay/RedBay_OpenWorld.prefab";
            if (!File.Exists(scenePath))
                throw new FileNotFoundException("Chapter 01 scene is missing.", scenePath);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!EditorDestructiveOperationGuard.Confirm(
                "Install the reviewed 500-point visual detail prefab into Chapter 01 and update the generated Red Bay world prefab. Existing objectives, collisions, patrols and NavMesh are preserved.",
                scenePath, DressingPrefabPath, worldPrefabPath,
                "Assets/Resources/World/RedBay/" + DressingRootName))
                return;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DressingPrefabPath);
            if (!prefab)
                throw new InvalidOperationException("The 500-point detail prefab is missing. Open Chapter01 with Red Bay installed and run DEAD-EARTH > Production > Build Red Bay Realism Kit first.");

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new InvalidOperationException("Unity could not open Chapter 01.");

            GameObject world = GameObject.Find("RED BAY | 1 km Open World");
            if (!world)
                throw new InvalidOperationException("Chapter 01 does not contain RED BAY | 1 km Open World. Build/install the canonical Red Bay terrain first.");

            Transform existing = world.transform.Find(DressingRootName);
            if (existing)
                throw new InvalidOperationException("A detail pass is already installed. Remove/review it in the scene before installing another copy.");

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (!instance)
                throw new InvalidOperationException("Unity could not instantiate the detail prefab.");

            instance.transform.SetParent(world.transform, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            PrefabUtility.SaveAsPrefabAsset(world, worldPrefabPath);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Installed 500-point visual-only Red Bay dressing. Existing objective anchors, collision and NavMesh data were not changed; perform route clearance and Android rendering QA before release.");
        }

        private static void BuildSurfaceLibrary()
        {
            CreateSurface("SaltPlaster", new Color(0.43f,0.42f,0.35f), 0.02f, 0.18f, 101, 0.34f);
            CreateSurface("WeatheredTimber", new Color(0.27f,0.22f,0.15f), 0.01f, 0.14f, 207, 0.52f);
            CreateSurface("OxideSteel", new Color(0.19f,0.16f,0.12f), 0.72f, 0.38f, 311, 0.42f);
            CreateSurface("SaltConcrete", new Color(0.32f,0.34f,0.31f), 0.04f, 0.12f, 419, 0.28f);
            CreateSurface("TerracottaTile", new Color(0.36f,0.19f,0.12f), 0.02f, 0.23f, 523, 0.36f);
            CreateSurface("WetCanvas", new Color(0.29f,0.31f,0.24f), 0.01f, 0.20f, 631, 0.20f);
            CreateSurface("SmokedGlass", new Color(0.11f,0.19f,0.19f), 0.28f, 0.78f, 743, 0.06f);
            // Story-authored coastal/river surfaces; no external source package is promoted.
            CreateSurface("WetCaspianSilt", new Color(0.20f,0.18f,0.13f), 0.00f, 0.08f, 857, 0.44f);
            CreateSurface("SaltCrustEfflorescence", new Color(0.53f,0.51f,0.43f), 0.00f, 0.10f, 967, 0.32f);
            CreateSurface("RiverBiofilmStone", new Color(0.28f,0.30f,0.25f), 0.02f, 0.24f, 1081, 0.38f);
        }

        private static void CreateSurface(string id, Color tint, float metallic, float smoothness, int seed, float relief)
        {
            string basePath = TextureV2Root + "/" + id + "_Base.png";
            string normalPath = TextureV2Root + "/" + id + "_Normal.png";
            string maskPath = TextureV2Root + "/" + id + "_Mask.png";
            string aoPath = TextureV2Root + "/" + id + "_AO.png";
            bool hasBase = File.Exists(AbsoluteAssetPath(basePath));
            bool hasNormal = File.Exists(AbsoluteAssetPath(normalPath));
            bool hasMask = File.Exists(AbsoluteAssetPath(maskPath));
            bool hasAo = File.Exists(AbsoluteAssetPath(aoPath));

            if (!hasBase && !hasNormal && !hasMask && !hasAo)
                WriteSurfaceTextures(basePath, normalPath, maskPath, aoPath, id, tint, metallic, smoothness, seed, relief);
            else if (!(hasBase && hasNormal && hasMask && hasAo))
                throw new InvalidOperationException(
                    "Incomplete versioned PBR texture set for " + id +
                    ". Existing files were preserved; restore the missing maps before rebuilding.");

            Texture2D baseMap = ImportTexture(basePath, false, true);
            Texture2D normalMap = ImportTexture(normalPath, true, false);
            Texture2D maskMap = ImportTexture(maskPath, false, false);
            Texture2D aoMap = ImportTexture(aoPath, false, false);
            if (!baseMap || !normalMap || !maskMap || !aoMap)
                throw new InvalidOperationException("Unity failed to import the complete V2 PBR map set for " + id + ".");

            string materialPath = MaterialRoot + "/MAT_RB_" + id + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
                throw new InvalidOperationException("URP/Lit shader is unavailable while building Red Bay materials.");

            if (material)
            {
                if (material.shader != shader)
                    throw new InvalidOperationException(
                        "Refusing to replace non-URP material shader for " + materialPath +
                        ". Review the material manually before upgrading.");

                string currentBasePath = AssetDatabase.GetAssetPath(material.GetTexture("_BaseMap"));
                bool alreadyV2 = currentBasePath.Replace('\\', '/').Contains("/PBR_V2/");
                if (!alreadyV2)
                {
                    string backupPath = LegacyBackupRoot + "/MAT_RB_" + id + "_PrePBRV2.mat";
                    if (!File.Exists(AbsoluteAssetPath(backupPath)) &&
                        !AssetDatabase.CopyAsset(materialPath, backupPath))
                        throw new IOException("Could not create the one-time material backup for " + materialPath);
                }
            }
            else
            {
                material = new Material(shader) { name = "MAT_RB_" + id, enableInstancing = true };
                AssetDatabase.CreateAsset(material, materialPath);
            }

            // Preserve each material asset's GUID and all prefab references. Only its
            // physically authored map bindings and map-driven scalar multipliers change.
            material.SetTexture("_BaseMap", baseMap);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BumpMap", normalMap);
            material.SetTexture("_MetallicGlossMap", maskMap);
            material.SetTexture("_OcclusionMap", aoMap);
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_OcclusionStrength", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(material);
            Materials[id] = material;
        }

        private static void WriteSurfaceTextures(
            string basePath, string normalPath, string maskPath, string aoPath,
            string styleKey, Color tint, float metallic, float smoothness,
            int seed, float relief)
        {
            RedBaySurfaceTextureGenerator.SurfaceMaps maps =
                RedBaySurfaceTextureGenerator.Generate(styleKey, tint, metallic, smoothness, seed, relief, TextureSize);

            if (maps.MaxSeamRatio > 2.75f)
                Debug.LogWarning("[Red Bay PBR] Elevated measured edge/interior gradient ratio for " +
                    styleKey + ": " + maps.MaxSeamRatio.ToString("F3") +
                    ". The periodic sampler remains mathematically wrapped; inspect the texture in Unity.");

            WritePng(basePath, maps.BaseColor, false);
            WritePng(normalPath, maps.Normal, true);
            WritePng(maskPath, maps.Mask, true);
            WritePng(aoPath, maps.AmbientOcclusion, true);
        }

        private static void WritePng(string assetPath, Color32[] pixels, bool linear)
        {
            string absolute = AbsoluteAssetPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolute));
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true, linear);
            texture.name = Path.GetFileNameWithoutExtension(assetPath);
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            File.WriteAllBytes(absolute, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static Texture2D ImportTexture(string path, bool normalMap, bool srgb)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer)
                throw new InvalidOperationException("Unity could not create a TextureImporter for " + path);

            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = normalMap ? 8 : 4;
            importer.maxTextureSize = TextureSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void BuildArchitectureKit()
        {
            foreach (BuildingSpec spec in Buildings)
            {
                string path = ArchitectureRoot + "/DE_RB_" + spec.Id + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) continue;
                GameObject root = new GameObject("DE_RB_" + spec.Id);
                try
                {
                    BuildBuildingGeometry(root.transform, spec);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
        }

        private static void BuildBuildingGeometry(Transform root, BuildingSpec s)
        {
            Material wall = Materials[s.WallMaterial];
            Material roof = Materials[s.RoofMaterial];
            Material timber = Materials["WeatheredTimber"];
            Material steel = Materials["OxideSteel"];
            Material concrete = Materials["SaltConcrete"];
            Material glass = Materials["SmokedGlass"];
            Material canvas = Materials["WetCanvas"];

            // Visual plinth only: a full-footprint collider would seal the doorway.
            AddBox(root,"Foundation | salt-stained plinth",new Vector3(0,0.17f,0),
                new Vector3(s.Width+0.5f,0.34f,s.Depth+0.5f),concrete,false);
            AddBox(root,"Interior | raised floor slab",new Vector3(0,0.36f,0),
                new Vector3(s.Width-0.18f,0.16f,s.Depth-0.18f),s.TimberCladding?timber:concrete,true);

            float zFront = -s.Depth * 0.5f;
            if (s.Enterable)
            {
                AddBox(root,"Entry | lower stone step",new Vector3(0,0.12f,zFront-0.62f),
                    new Vector3(1.72f,0.24f,0.48f),concrete,true);
                AddBox(root,"Entry | upper stone step",new Vector3(0,0.29f,zFront-0.28f),
                    new Vector3(1.58f,0.26f,0.38f),concrete,true);
            }
            float zBack = s.Depth * 0.5f;
            float wallY = 0.42f + s.WallHeight * 0.5f;
            float frontPanel = (s.Width - 1.35f) * 0.5f;
            AddWallWithWindow(root,"Front | left bay",
                new Vector3(-1.35f*0.5f-frontPanel*0.5f,wallY,zFront),
                frontPanel,s.WallHeight,0.22f,0.82f,0.92f,1.48f,0f,wall,glass,steel);
            AddWallWithWindow(root,"Front | right bay",
                new Vector3(1.35f*0.5f+frontPanel*0.5f,wallY,zFront),
                frontPanel,s.WallHeight,0.22f,0.82f,0.92f,1.48f,0f,wall,glass,steel);
            AddBox(root,"Door frame | left jamb",new Vector3(-0.69f,0.42f+s.WallHeight*0.5f,zFront),
                new Vector3(0.13f,s.WallHeight,0.30f),steel,true);
            AddBox(root,"Door frame | right jamb",new Vector3(0.69f,0.42f+s.WallHeight*0.5f,zFront),
                new Vector3(0.13f,s.WallHeight,0.30f),steel,true);
            AddBox(root,"Door frame | lintel",new Vector3(0,0.42f+s.WallHeight-0.10f,zFront),
                new Vector3(1.42f,0.20f,0.30f),steel,true);
            AddBox(root,"Door leaf | ajar, visual only",new Vector3(0.62f,1.42f,zFront+0.14f),
                new Vector3(0.95f,2.04f,0.075f),s.TimberCladding?timber:steel,
                false,Quaternion.Euler(0f,-27f,0f));

            AddWallWithWindow(root,"Back facade",
                new Vector3(0,wallY,zBack),s.Width,s.WallHeight,0.22f,1.12f,0.95f,1.52f,0f,
                wall,glass,steel);
            AddWallWithWindow(root,"West facade",
                new Vector3(-s.Width*0.5f,wallY,0),s.Depth,s.WallHeight,0.22f,0.95f,0.92f,1.48f,90f,
                wall,glass,steel);
            AddWallWithWindow(root,"East facade",
                new Vector3(s.Width*0.5f,wallY,0),s.Depth,s.WallHeight,0.22f,0.95f,0.92f,1.48f,90f,
                wall,glass,steel);

            AddCornerTrim(root,s,steel,timber);
            AddExteriorUtilities(root,s,steel,concrete,canvas);
            BuildRoof(root,s,roof,steel);
            if (s.Enterable) BuildInterior(root,s,timber,steel,concrete,canvas);

            AddBox(root,"Rain gutter | front edge",new Vector3(0,s.WallHeight+0.55f,zFront-0.34f),
                new Vector3(s.Width+0.9f,0.075f,0.09f),steel);
            AddBox(root,"Rain gutter | rear edge",new Vector3(0,s.WallHeight+0.55f,zBack+0.34f),
                new Vector3(s.Width+0.9f,0.075f,0.09f),steel);
            AddCylinder(root,"Downpipe | southwest",new Vector3(-s.Width*0.5f-0.18f,1.55f,zFront+0.35f),
                0.045f,2.7f,steel);
            AddCylinder(root,"Downpipe | northeast",new Vector3(s.Width*0.5f+0.18f,1.55f,zBack-0.35f),
                0.045f,2.7f,steel);
            AddBox(root,"Exterior | weathered sign backing",new Vector3(0,s.WallHeight-0.34f,zFront-0.13f),
                new Vector3(1.25f,0.32f,0.045f),steel);
            AddBox(root,"Exterior | faded sign face",new Vector3(0,s.WallHeight-0.34f,zFront-0.16f),
                new Vector3(1.13f,0.22f,0.018f),canvas);
        }

        private static void AddWallWithWindow(Transform root,string name,Vector3 centre,float run,
            float height,float thickness,float windowWidth,float windowHeight,float windowCentreY,
            float yaw,Material wall,Material glass,Material trim)
        {
            windowWidth=Mathf.Min(windowWidth,run-0.35f);
            Vector3 right=Quaternion.Euler(0f,yaw,0f)*Vector3.right;
            Quaternion rotation=Quaternion.Euler(0f,yaw,0f);
            float leftWidth=(run-windowWidth)*0.5f;
            float below=Mathf.Max(0f,windowCentreY-windowHeight*0.5f);
            float above=Mathf.Max(0f,height-windowCentreY-windowHeight*0.5f);
            if(leftWidth>0.08f)
            {
                AddBox(root,name+" | left pier",centre-right*(windowWidth*0.5f+leftWidth*0.5f),
                    new Vector3(leftWidth,height,thickness),wall,true,rotation);
                AddBox(root,name+" | right pier",centre+right*(windowWidth*0.5f+leftWidth*0.5f),
                    new Vector3(leftWidth,height,thickness),wall,true,rotation);
            }
            if(below>0.08f)
                AddBox(root,name+" | sill wall",new Vector3(centre.x,0.42f+below*0.5f,centre.z),
                    new Vector3(windowWidth,below,thickness),wall,true,rotation);
            if(above>0.08f)
                AddBox(root,name+" | head wall",new Vector3(centre.x,0.42f+windowCentreY+windowHeight*0.5f+above*0.5f,centre.z),
                    new Vector3(windowWidth,above,thickness),wall,true,rotation);

            Vector3 normal=Quaternion.Euler(0f,yaw,0f)*Vector3.forward;
            Vector3 paneCentre=new Vector3(centre.x,0.42f+windowCentreY,centre.z)+normal*(thickness*0.5f+0.035f);
            AddBox(root,name+" | smoked insulated glazing",paneCentre,
                new Vector3(windowWidth-0.13f,windowHeight-0.13f,0.055f),glass,false,rotation);
            AddBox(root,name+" | steel head",paneCentre+Vector3.up*(windowHeight*0.5f),
                new Vector3(windowWidth+0.08f,0.075f,0.12f),trim,false,rotation);
            AddBox(root,name+" | steel sill",paneCentre-Vector3.up*(windowHeight*0.5f),
                new Vector3(windowWidth+0.08f,0.075f,0.12f),trim,false,rotation);
            AddBox(root,name+" | left frame",paneCentre-right*(windowWidth*0.5f),
                new Vector3(0.075f,windowHeight,0.12f),trim,false,rotation);
            AddBox(root,name+" | right frame",paneCentre+right*(windowWidth*0.5f),
                new Vector3(0.075f,windowHeight,0.12f),trim,false,rotation);
            AddBox(root,name+" | central mullion",paneCentre,
                new Vector3(0.035f,windowHeight-0.1f,0.13f),trim,false,rotation);
        }

        private static void AddCornerTrim(Transform root,BuildingSpec s,Material steel,Material timber)
        {
            Material trim=s.TimberCladding?timber:steel;
            foreach(float x in new[]{-s.Width*0.5f+0.12f,s.Width*0.5f-0.12f})
            foreach(float z in new[]{-s.Depth*0.5f+0.12f,s.Depth*0.5f-0.12f})
            {
                AddBox(root,"Facade | vertical corner board",new Vector3(x,0.42f+s.WallHeight*0.5f,z),
                    new Vector3(0.20f,s.WallHeight,0.20f),trim);
                AddBox(root,"Facade | lower kick plate",new Vector3(x,0.62f,z),
                    new Vector3(0.26f,0.22f,0.26f),steel);
            }

            if(s.TimberCladding)
            {
                int boards=Mathf.CeilToInt(s.Width/0.48f);
                for(int i=0;i<boards;i++)
                {
                    float x=-s.Width*0.5f+0.32f+i*0.48f;
                    AddBox(root,"Cladding | vertical salt-worn board "+i,
                        new Vector3(x,0.42f+s.WallHeight*0.5f,-s.Depth*0.5f-0.13f),
                        new Vector3(0.055f,s.WallHeight-0.12f,0.045f),timber);
                }
            }
        }

        private static void AddExteriorUtilities(Transform root,BuildingSpec s,Material steel,Material concrete,Material canvas)
        {
            float x=s.Width*0.5f+0.16f;
            float z=s.Depth*0.5f-0.65f;
            AddBox(root,"Utility | service cabinet",new Vector3(x,1.18f,z),
                new Vector3(0.48f,0.96f,0.74f),steel);
            AddBox(root,"Utility | cabinet inspection plate",new Vector3(x+0.25f,1.24f,z),
                new Vector3(0.018f,0.36f,0.34f),canvas);
            AddCylinder(root,"Utility | conduit vertical",new Vector3(x+0.31f,1.9f,z-0.55f),
                0.035f,1.6f,steel);
            AddCylinder(root,"Utility | conduit horizontal",new Vector3(x+0.17f,2.7f,z-0.28f),
                0.028f,0.75f,steel,Quaternion.Euler(90f,0f,0f));
            AddBox(root,"Utility | wall-mounted exterior lamp",new Vector3(0,s.WallHeight-0.05f,-s.Depth*0.5f-0.27f),
                new Vector3(0.24f,0.17f,0.18f),steel);
            AddBox(root,"Utility | lamp lens",new Vector3(0,s.WallHeight-0.11f,-s.Depth*0.5f-0.37f),
                new Vector3(0.13f,0.055f,0.025f),canvas);
            if(s.IndustrialDetails)
            {
                AddCylinder(root,"Industrial | ventilation exhaust",new Vector3(-s.Width*0.5f-0.26f,s.WallHeight+0.34f,0.65f),
                    0.13f,0.7f,steel);
                AddBox(root,"Industrial | louvre hood",new Vector3(s.Width*0.5f+0.12f,2.25f,-0.25f),
                    new Vector3(0.16f,0.78f,1.05f),concrete);
                for(int i=0;i<7;i++)
                    AddBox(root,"Industrial | louvre blade "+i,new Vector3(s.Width*0.5f+0.22f,1.98f+i*0.085f,-0.25f),
                        new Vector3(0.04f,0.035f,0.88f),steel);
            }
        }

        private static void BuildRoof(Transform root,BuildingSpec s,Material roof,Material steel)
        {
            if(s.Roof==RoofKind.Flat)
            {
                AddBox(root,"Roof | reinforced flat concrete slab",
                    new Vector3(0,s.WallHeight+0.18f,0),
                    new Vector3(s.Width+0.8f,0.36f,s.Depth+0.8f),roof);
                AddBox(root,"Roof | front parapet",new Vector3(0,s.WallHeight+0.46f,-s.Depth*0.5f-0.31f),
                    new Vector3(s.Width+0.8f,0.26f,0.18f),steel);
                AddBox(root,"Roof | rear parapet",new Vector3(0,s.WallHeight+0.46f,s.Depth*0.5f+0.31f),
                    new Vector3(s.Width+0.8f,0.26f,0.18f),steel);
                return;
            }

            float angle=s.Roof==RoofKind.Terracotta?29f:18f;
            float halfRun=s.Depth*0.5f+0.46f;
            float ridgeY=s.WallHeight+0.96f;
            float slopeLength=halfRun/Mathf.Cos(angle*Mathf.Deg2Rad);
            foreach(int side in new[]{-1,1})
            {
                float z=side*halfRun*0.5f;
                float y=ridgeY-halfRun*0.5f*Mathf.Tan(angle*Mathf.Deg2Rad);
                AddBox(root,"Roof | structural slope "+side,new Vector3(0,y,z),
                    new Vector3(s.Width+0.95f,0.18f,slopeLength),
                    s.Roof==RoofKind.Terracotta?steel:roof,
                    false,Quaternion.Euler(side*angle,0f,0f));
                if(s.Roof==RoofKind.Terracotta)
                    AddTerracottaTileField(root,s,side,ridgeY,halfRun,angle);
                else
                {
                    for(int rib=0;rib<19;rib++)
                    {
                        float rx=-s.Width*0.5f+rib*(s.Width/18f);
                        AddBox(root,"Roof | raised corrugation rib "+side+" "+rib,
                            new Vector3(rx,y+0.105f,z),
                            new Vector3(0.045f,0.07f,slopeLength),steel,
                            false,Quaternion.Euler(side*angle,0f,0f));
                    }
                }
            }
            AddBox(root,"Roof | ridge cap",new Vector3(0,ridgeY+0.035f,0),
                new Vector3(s.Width+1.05f,0.15f,0.32f),steel);
        }

        private static void AddTerracottaTileField(Transform root,BuildingSpec s,int side,
            float ridgeY,float halfRun,float angle)
        {
            string path=MeshRoot+"/RoofTiles_"+s.Id+"_"+side+".asset";
            Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh)
            {
                Mesh cube=GetPrimitiveMesh(PrimitiveType.Cube);
                var tiles=new List<CombineInstance>();
                int columns=Mathf.CeilToInt((s.Width+0.9f)/0.46f);
                int rows=Mathf.CeilToInt(halfRun/0.31f);
                for(int row=0;row<rows;row++)
                for(int col=0;col<columns;col++)
                {
                    float x=-(columns-1)*0.23f+col*0.46f+(row%2==0?0.08f:0f);
                    float distance=0.22f+row*0.31f;
                    float z=side*distance;
                    float y=ridgeY-distance*Mathf.Tan(angle*Mathf.Deg2Rad)+0.045f;
                    Quaternion rotation=Quaternion.Euler(side*angle,0f,0f);
                    tiles.Add(new CombineInstance
                    {
                        mesh=cube,
                        transform=Matrix4x4.TRS(new Vector3(x,y,z),rotation,new Vector3(0.45f,0.052f,0.32f))
                    });
                }
                mesh=new Mesh { name="RB_TerracottaTiles_"+s.Id+"_"+side };
                mesh.indexFormat=IndexFormat.UInt32;
                mesh.CombineMeshes(tiles.ToArray(),true,true,false);
                AssetDatabase.CreateAsset(mesh,path);
            }
            var tilesObject=new GameObject("Roof | individually profiled terracotta tiles "+side);
            tilesObject.transform.SetParent(root,false);
            tilesObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            tilesObject.AddComponent<MeshRenderer>().sharedMaterial=Materials["TerracottaTile"];
            GameObjectUtility.SetStaticEditorFlags(tilesObject,
                StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
        }

        private static void BuildInterior(Transform root,BuildingSpec s,Material timber,Material steel,Material concrete,Material canvas)
        {
            float innerZ=s.Depth*0.5f-0.55f;
            AddBox(root,"Interior | exposed ceiling beam A",new Vector3(-s.Width*0.28f,s.WallHeight-0.16f,0),
                new Vector3(0.14f,0.22f,s.Depth-0.55f),timber);
            AddBox(root,"Interior | exposed ceiling beam B",new Vector3(s.Width*0.28f,s.WallHeight-0.16f,0),
                new Vector3(0.14f,0.22f,s.Depth-0.55f),timber);
            AddBox(root,"Interior | cable tray",new Vector3(0,s.WallHeight-0.30f,innerZ),
                new Vector3(s.Width-0.9f,0.12f,0.14f),steel);
            AddBox(root,"Interior | partition return",new Vector3(s.Width*0.27f,1.55f,0.6f),
                new Vector3(0.12f,2.3f,s.Depth*0.42f),s.TimberCladding?timber:concrete);
            AddBox(root,"Interior | work surface",new Vector3(-s.Width*0.22f,0.92f,innerZ-1.0f),
                new Vector3(Mathf.Min(2.2f,s.Width*0.32f),0.12f,0.72f),timber);
            AddBox(root,"Interior | steel storage cabinet",new Vector3(s.Width*0.28f,1.05f,innerZ-0.85f),
                new Vector3(0.74f,1.35f,0.58f),steel);
            AddBox(root,"Interior | worn wall board",new Vector3(0,1.95f,-s.Depth*0.5f+0.25f),
                new Vector3(Mathf.Min(2.2f,s.Width*0.34f),0.92f,0.08f),canvas);
            if(s.Id=="FieldClinic")
            {
                AddBox(root,"Clinic | examination cot",new Vector3(-s.Width*0.24f,0.78f,0.15f),
                    new Vector3(2.0f,0.14f,0.78f),canvas);
                AddBox(root,"Clinic | cot frame",new Vector3(-s.Width*0.24f,0.47f,0.15f),
                    new Vector3(1.92f,0.52f,0.62f),steel);
                AddBox(root,"Clinic | privacy screen",new Vector3(s.Width*0.10f,1.25f,0.45f),
                    new Vector3(0.07f,1.65f,1.55f),canvas);
                AddBox(root,"Clinic | supply shelf",new Vector3(s.Width*0.34f,1.35f,-0.2f),
                    new Vector3(0.72f,1.7f,1.5f),steel);
            }
            else if(s.Id=="CaspianFisherHouse")
            {
                AddBox(root,"House | kitchen table",new Vector3(-s.Width*0.22f,0.82f,0.45f),
                    new Vector3(1.55f,0.12f,0.86f),timber);
                AddBox(root,"House | bench",new Vector3(s.Width*0.18f,0.55f,0.2f),
                    new Vector3(1.25f,0.12f,0.34f),timber);
                AddBox(root,"House | stove body",new Vector3(s.Width*0.33f,0.82f,-innerZ+0.35f),
                    new Vector3(0.56f,0.84f,0.54f),steel);
            }
            else if(s.Id=="RelayServiceHut")
            {
                AddBox(root,"Relay | instrument rack",new Vector3(s.Width*0.31f,1.5f,0.25f),
                    new Vector3(0.64f,2.0f,1.25f),steel);
                AddBox(root,"Relay | desk terminal",new Vector3(-s.Width*0.22f,1.18f,innerZ-0.9f),
                    new Vector3(0.72f,0.64f,0.56f),steel);
                AddBox(root,"Relay | wall patch panel",new Vector3(0,1.85f,innerZ),
                    new Vector3(1.45f,0.72f,0.10f),canvas);
            }
            else if(s.Id=="ForestRangerShelter")
            {
                AddBox(root,"Ranger | bunk base",new Vector3(-s.Width*0.25f,0.55f,0.1f),
                    new Vector3(1.9f,0.28f,0.84f),timber);
                AddBox(root,"Ranger | blanket",new Vector3(-s.Width*0.25f,0.72f,0.1f),
                    new Vector3(1.55f,0.10f,0.72f),canvas);
                AddBox(root,"Ranger | wall shelf",new Vector3(s.Width*0.30f,1.55f,innerZ),
                    new Vector3(0.82f,0.14f,1.2f),timber);
            }
        }

        private static void BuildArchitectureLODPass()
        {
            Material bodyMaterial = Materials.ContainsKey("SaltConcrete") ? Materials["SaltConcrete"] : null;
            Material roofMaterial = Materials.ContainsKey("OxideSteel") ? Materials["OxideSteel"] : bodyMaterial;
            int upgraded = 0;

            foreach (BuildingSpec spec in Buildings)
            {
                string path = ArchitectureRoot + "/DE_RB_" + spec.Id + ".prefab";
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(path)) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (root.GetComponent<LODGroup>()) continue;
                    Renderer[] lod0 = root.GetComponentsInChildren<Renderer>(true);
                    if (lod0.Length == 0) continue;

                    var proxy = new GameObject("LOD1 | silhouette proxy");
                    proxy.transform.SetParent(root.transform, false);
                    Material proxyBody = spec.TimberCladding && Materials.ContainsKey("WeatheredTimber")
                        ? Materials["WeatheredTimber"] : bodyMaterial;
                    Material proxyRoof = spec.TimberCladding && Materials.ContainsKey("TerracottaTile")
                        ? Materials["TerracottaTile"] : roofMaterial;

                    AddArchitectureProxyBox(proxy.transform,"LOD1 | body",
                        new Vector3(0f,spec.Height*.31f,0f),
                        new Vector3(spec.Width*.88f,spec.Height*.62f,spec.Depth*.88f),proxyBody);
                    AddArchitectureProxyBox(proxy.transform,"LOD1 | roof",
                        new Vector3(0f,spec.Height*.72f,0f),
                        new Vector3(spec.Width*1.02f,spec.Height*.16f,spec.Depth*1.02f),proxyRoof);

                    Renderer[] lod1 = proxy.GetComponentsInChildren<Renderer>(true);
                    if (lod1.Length == 0) continue;

                    LODGroup group = root.AddComponent<LODGroup>();
                    group.fadeMode = LODFadeMode.CrossFade;
                    group.animateCrossFading = true;
                    group.fadeTransitionWidth = .15f;
                    group.SetLODs(new[]
                    {
                        new LOD(.42f,lod0),
                        new LOD(.08f,lod1)
                    });
                    group.RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                    upgraded++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Debug.Log("Red Bay architecture LOD pass: " + upgraded +
                      " prefabs received an authored two-level LODGroup. LOD1 is a distant silhouette proxy; LOD0 remains the detailed source geometry.");
        }

        private static void AddArchitectureProxyBox(
            Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject proxy = GameObject.CreatePrimitive(PrimitiveType.Cube);
            proxy.name = name;
            proxy.transform.SetParent(parent,false);
            proxy.transform.localPosition = position;
            proxy.transform.localRotation = Quaternion.identity;
            proxy.transform.localScale = scale;
            Collider collider = proxy.GetComponent<Collider>();
            if (collider) UnityEngine.Object.DestroyImmediate(collider);
            MeshRenderer renderer = proxy.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(proxy,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }

        private static void BuildVfxLibrary()
        {
            Material particleMaterial=CreateParticleMaterial();
            VfxSpec[] specs =
            {
                new VfxSpec{Id="RainPuddleImpact",Loop=false,BurstMin=2,BurstMax=5,MaxParticles=24,Duration=.45f,Lifetime=.32f,Speed=.42f,Size=.075f,Start=new Color(.52f,.63f,.66f,.55f),End=new Color(.65f,.72f,.73f,0f),ConeAngle=18f,ConeRadius=.06f},
                new VfxSpec{Id="ShallowWaterSplash",Loop=false,BurstMin=7,BurstMax=12,MaxParticles=48,Duration=.7f,Lifetime=.5f,Speed=1.15f,Size=.11f,Start=new Color(.48f,.63f,.65f,.62f),End=new Color(.62f,.72f,.73f,0f),ConeAngle=32f,ConeRadius=.08f,UseNoise=true},
                new VfxSpec{Id="MudFootstepPuff",Loop=false,BurstMin=4,BurstMax=8,MaxParticles=32,Duration=.55f,Lifetime=.42f,Speed=.72f,Size=.095f,Gravity=.5f,Start=new Color(.25f,.20f,.14f,.58f),End=new Color(.32f,.27f,.19f,0f),ConeAngle=42f,ConeRadius=.05f,UseNoise=true},
                new VfxSpec{Id="WetLeafGust",Loop=true,BurstMin=0,BurstMax=0,MaxParticles=72,Duration=5f,Lifetime=2.9f,Speed=.56f,Size=.11f,Rate=12f,Start=new Color(.25f,.31f,.17f,.72f),End=new Color(.38f,.34f,.20f,0f),ConeAngle=38f,ConeRadius=1.1f,UseNoise=true},
                new VfxSpec{Id="CoastalDustPuff",Loop=false,BurstMin=8,BurstMax=14,MaxParticles=56,Duration=.8f,Lifetime=.7f,Speed=.45f,Size=.16f,Gravity=-.08f,Start=new Color(.41f,.37f,.28f,.52f),End=new Color(.46f,.41f,.31f,0f),ConeAngle=55f,ConeRadius=.08f,UseNoise=true},
                new VfxSpec{Id="ConcreteImpactDust",Loop=false,BurstMin=9,BurstMax=16,MaxParticles=64,Duration=.65f,Lifetime=.52f,Speed=1.0f,Size=.085f,Gravity=.25f,Start=new Color(.45f,.45f,.41f,.68f),End=new Color(.50f,.50f,.46f,0f),ConeAngle=58f,ConeRadius=.05f,UseNoise=true},
                new VfxSpec{Id="MetalImpactSparks",Loop=false,BurstMin=7,BurstMax=13,MaxParticles=48,Duration=.55f,Lifetime=.34f,Speed=2.7f,Size=.045f,Gravity=1.1f,Start=new Color(1f,.56f,.19f,1f),End=new Color(1f,.20f,.05f,0f),ConeAngle=66f,ConeRadius=.025f,Stretched=true},
                new VfxSpec{Id="RelayElectricalArc",Loop=false,BurstMin=5,BurstMax=9,MaxParticles=32,Duration=.4f,Lifetime=.19f,Speed=1.6f,Size=.035f,Start=new Color(.48f,.86f,.88f,1f),End=new Color(.35f,.72f,.82f,0f),ConeAngle=75f,ConeRadius=.025f,UseNoise=true,Stretched=true},
                new VfxSpec{Id="GeneratorSteamLeak",Loop=true,BurstMin=0,BurstMax=0,MaxParticles=84,Duration=7f,Lifetime=2.4f,Speed=.35f,Size=.16f,Rate=9f,Gravity=-.12f,Start=new Color(.57f,.61f,.58f,.27f),End=new Color(.66f,.68f,.64f,0f),ConeAngle=18f,ConeRadius=.12f,UseNoise=true},
                new VfxSpec{Id="SignalFlareSmoke",Loop=true,BurstMin=0,BurstMax=0,MaxParticles=120,Duration=8f,Lifetime=4.8f,Speed=.62f,Size=.24f,Rate=17f,Gravity=-.08f,Start=new Color(.30f,.24f,.20f,.38f),End=new Color(.39f,.32f,.25f,0f),ConeAngle=13f,ConeRadius=.07f,UseNoise=true},
                new VfxSpec{Id="WreckDistantSmoke",Loop=true,BurstMin=0,BurstMax=0,MaxParticles=160,Duration=12f,Lifetime=6.6f,Speed=.42f,Size=.42f,Rate=8f,Gravity=-.05f,Start=new Color(.20f,.21f,.19f,.35f),End=new Color(.27f,.27f,.24f,0f),ConeAngle=15f,ConeRadius=.18f,UseNoise=true}
            };
            foreach(VfxSpec spec in specs)
            {
                string path=VfxRoot+"/DE_VFX_"+spec.Id+".prefab";
                if(AssetDatabase.LoadAssetAtPath<GameObject>(path)) continue;
                GameObject root=new GameObject("DE_VFX_"+spec.Id);
                try
                {
                    ParticleSystem ps=root.AddComponent<ParticleSystem>();
                    var main=ps.main;
                    main.loop=spec.Loop;
                    main.playOnAwake=false;
                    main.duration=spec.Duration;
                    main.startLifetime=spec.Lifetime;
                    main.startSpeed=spec.Speed;
                    main.startSize=spec.Size;
                    main.startColor=spec.Start;
                    main.maxParticles=spec.MaxParticles;
                    main.simulationSpace=ParticleSystemSimulationSpace.World;
                    main.scalingMode=ParticleSystemScalingMode.Hierarchy;

                    var colorOverLifetime=ps.colorOverLifetime;
                    colorOverLifetime.enabled=true;
                    var colorGradient=new Gradient();
                    colorGradient.SetKeys(
                        new[]{new GradientColorKey(spec.Start,0f),new GradientColorKey(spec.End,1f)},
                        new[]{new GradientAlphaKey(spec.Start.a,0f),new GradientAlphaKey(spec.End.a,1f)});
                    colorOverLifetime.color=new ParticleSystem.MinMaxGradient(colorGradient);

                    var emission=ps.emission;
                    emission.enabled=true;
                    emission.rateOverTime=spec.Loop?spec.Rate:0f;
                    if(!spec.Loop)
                        emission.SetBursts(new[]{new ParticleSystem.Burst(0f,(short)spec.BurstMin,(short)spec.BurstMax)});

                    var shape=ps.shape;
                    shape.enabled=true;
                    shape.shapeType=ParticleSystemShapeType.Cone;
                    shape.angle=spec.ConeAngle;
                    shape.radius=spec.ConeRadius;

                    var velocity=ps.velocityOverLifetime;
                    velocity.enabled=true;
                    velocity.space=ParticleSystemSimulationSpace.Local;
                    velocity.y=spec.Gravity;
                    var noise=ps.noise;
                    noise.enabled=spec.UseNoise;
                    noise.strength=0.18f;
                    noise.frequency=0.32f;

                    var renderer=ps.GetComponent<ParticleSystemRenderer>();
                    renderer.renderMode=spec.Stretched?ParticleSystemRenderMode.Stretch:ParticleSystemRenderMode.Billboard;
                    renderer.lengthScale=spec.Stretched?2.8f:1f;
                    renderer.velocityScale=spec.Stretched?0.12f:0f;
                    renderer.sharedMaterial=particleMaterial;
                    renderer.sortingFudge=0.15f;
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{UnityEngine.Object.DestroyImmediate(root);}
            }
        }

        private static Material CreateParticleMaterial()
        {
            const string path=MaterialRoot+"/MAT_RB_TransientVFX.mat";
            Material existing=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(existing) return existing;
            Shader shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if(!shader) shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(!shader) throw new InvalidOperationException("No compatible URP particle shader was found.");
            Texture2D sprite=CreateSoftParticleTexture();
            var material=new Material(shader){name="MAT_RB_TransientVFX",enableInstancing=true};
            if(material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap",sprite);
            if(material.HasProperty("_MainTex")) material.SetTexture("_MainTex",sprite);
            if(material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",Color.white);
            if(material.HasProperty("_Color")) material.SetColor("_Color",Color.white);
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        private static Texture2D CreateSoftParticleTexture()
        {
            const string path=TextureRoot+"/VFX_SoftNoise.png";
            if(!File.Exists(AbsoluteAssetPath(path)))
            {
                const int size=128;
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++)
                for(int x=0;x<size;x++)
                {
                    float u=(x+0.5f)/size*2f-1f;
                    float v=(y+0.5f)/size*2f-1f;
                    float radius=Mathf.Sqrt(u*u+v*v);
                    float edge=1f-Mathf.SmoothStep(0.15f,1f,radius);
                    float noise=0.72f+0.28f*Mathf.PerlinNoise(x*0.055f+13f,y*0.055f+29f);
                    byte alpha=(byte)Mathf.RoundToInt(Mathf.Clamp01(edge*noise)*255f);
                    pixels[y*size+x]=new Color32(255,255,255,alpha);
                }
                string absolute=AbsoluteAssetPath(path);
                Directory.CreateDirectory(Path.GetDirectoryName(absolute));
                var texture=new Texture2D(size,size,TextureFormat.RGBA32,true,true);
                texture.SetPixels32(pixels);
                texture.Apply(true,false);
                File.WriteAllBytes(absolute,texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer)
            {
                importer.textureType=TextureImporterType.Default;
                importer.sRGBTexture=true;
                importer.alphaIsTransparency=true;
                importer.mipmapEnabled=true;
                importer.wrapMode=TextureWrapMode.Clamp;
                importer.filterMode=FilterMode.Bilinear;
                importer.textureCompression=TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void BuildEnvironmentalDetailPass(Terrain terrain, bool forceRebuild)
        {
            if(!forceRebuild && AssetDatabase.LoadAssetAtPath<GameObject>(DressingPrefabPath))
            {
                Debug.Log("The existing 500-point detail prefab was preserved. Use the open-world builder to force a deterministic refresh.");
                return;
            }
            if(forceRebuild)
            {
                AssetDatabase.DeleteAsset(DressingPrefabPath);
                string[] oldMeshes = AssetDatabase.FindAssets("Dressing_", new[] { MeshRoot });
                foreach (string guid in oldMeshes)
                    AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            }

            LoadMissionClearancePoints();
            var bySector=new Dictionary<int,Dictionary<string,List<CombineInstance>>>();
            var sectorOrigins=new Dictionary<int,Vector3>();
            var random=new System.Random(20261223);
            int placed=0;
            for(int zoneIndex=0;zoneIndex<Zones.Length;zoneIndex++)
            {
                DetailZone zone=Zones[zoneIndex];
                int accepted=0;
                int attempts=0;
                while(accepted<zone.Count && attempts<zone.Count*180)
                {
                    attempts++;
                    float x=Mathf.Lerp(zone.MinX,zone.MaxX,(float)random.NextDouble());
                    float z=Mathf.Lerp(zone.MinZ,zone.MaxZ,(float)random.NextDouble());
                    if(!IsClearDetailPoint(x,z)) continue;

                    string family=ChooseDetailFamily(zone.Biome,random);
                    Vector3 size=DetailScale(family,random);
                    float ground=terrain.SampleHeight(new Vector3(x,terrain.transform.position.y,z))+terrain.transform.position.y;
                    Vector3 worldPosition=new Vector3(x,ground+size.y*0.5f+0.015f,z);
                    Quaternion rotation=Quaternion.Euler(
                        RandomRange(random,-12f,12f),
                        RandomRange(random,0f,360f),
                        RandomRange(random,-12f,12f));

                    int sx=Mathf.FloorToInt((x-TerrainOriginX)/SectorSize);
                    int sz=Mathf.FloorToInt((z-TerrainOriginZ)/SectorSize);
                    int key=sx*10000+sz;
                    Vector3 sectorOrigin=new Vector3(TerrainOriginX+sx*SectorSize,0f,TerrainOriginZ+sz*SectorSize);
                    if(!bySector.TryGetValue(key,out var familyMap))
                    {
                        familyMap=new Dictionary<string,List<CombineInstance>>();
                        bySector.Add(key,familyMap);
                        sectorOrigins.Add(key,sectorOrigin);
                    }
                    if(!familyMap.TryGetValue(family,out var items))
                    {
                        items=new List<CombineInstance>();
                        familyMap.Add(family,items);
                    }
                    items.Add(new CombineInstance
                    {
                        mesh=GetPrimitiveMesh(PrimitiveForFamily(family)),
                        transform=Matrix4x4.TRS(worldPosition-sectorOrigin,rotation,size)
                    });
                    accepted++;
                    placed++;
                }
                if(accepted!=zone.Count)
                    throw new InvalidOperationException("Could not place the requested dressing count in zone "+zone.Name+". Accepted "+accepted+" of "+zone.Count+".");
            }
            if(placed!=DetailTarget)
                throw new InvalidOperationException("World dressing count mismatch. Expected "+DetailTarget+", created "+placed+".");

            GameObject root=new GameObject(DressingRootName);
            try
            {
                foreach(var sectorPair in bySector)
                {
                    int key=sectorPair.Key;
                    int sx=key/10000;
                    int sz=key%10000;
                    GameObject sector=new GameObject("Sector_"+sx+"_"+sz);
                    sector.transform.SetParent(root.transform,false);
                    sector.transform.localPosition=sectorOrigins[key];

                    foreach(var familyPair in sectorPair.Value)
                    {
                        string family=familyPair.Key;
                        string meshPath=MeshRoot+"/Dressing_"+sx+"_"+sz+"_"+family+".asset";
                        Mesh combined=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                        if(!combined)
                        {
                            combined=new Mesh{name="RB_Dressing_"+sx+"_"+sz+"_"+family};
                            combined.indexFormat=IndexFormat.UInt32;
                            combined.CombineMeshes(familyPair.Value.ToArray(),true,true,false);
                            AssetDatabase.CreateAsset(combined,meshPath);
                        }
                        GameObject batch=new GameObject("Static_"+family);
                        batch.transform.SetParent(sector.transform,false);
                        batch.AddComponent<MeshFilter>().sharedMesh=combined;
                        batch.AddComponent<MeshRenderer>().sharedMaterial=Materials[MaterialForFamily(family)];
                        GameObjectUtility.SetStaticEditorFlags(batch,
                            StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root,DressingPrefabPath);
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("Created exactly "+placed+" visual-only environmental placements across "+bySector.Count+" terrain sectors. Meshes are combined by family and sector; no gameplay collision, pathfinding data, objective triggers or live particle emitters are added.");
        }

        private static void LoadMissionClearancePoints()
        {
            MissionClearancePoints.Clear();
            TextAsset landingJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Landing.json");
            if (!landingJson)
            {
                Debug.LogWarning("Landing.json was unavailable; environmental detail placement will use landmark/path exclusions only.");
                return;
            }

            LandingData data = JsonUtility.FromJson<LandingData>(landingJson.text);
            if (data == null) return;
            if (data.targets != null)
                foreach (LandingData.Task target in data.targets)
                    if (target != null)
                        MissionClearancePoints.Add(new DetailClearance(new Vector2(target.x,target.z),9f));
            if (data.props != null)
                foreach (LandingData.Site prop in data.props)
                    if (prop != null)
                        MissionClearancePoints.Add(new DetailClearance(
                            new Vector2(prop.x,prop.z),Mathf.Max(2.2f,prop.r*1.08f)));
            if (data.enemies != null)
                foreach (LandingData.Patrol patrol in data.enemies)
                {
                    if (patrol == null) continue;
                    MissionClearancePoints.Add(new DetailClearance(new Vector2(patrol.x,patrol.z),8f));
                    MissionClearancePoints.Add(new DetailClearance(new Vector2(patrol.x2,patrol.z2),8f));
                }
        }

        private static bool IsClearDetailPoint(float x,float z)
        {
            // The former 36 m mission-floor clearance is retired. Keep a 23 m gameplay lane clear.
            if(Mathf.Abs(x)<=11.5f && z>=-5.25f && z<=283.25f) return false;
            if(Mathf.Abs(x-(118f+Mathf.Sin(z*0.008f)*55f+Mathf.Sin(z*0.021f)*13f))<12f && z>=292f) return false;
            if(Vector2.Distance(new Vector2(x,z),new Vector2(-350f,150f))<28f) return false;
            if(Vector2.Distance(new Vector2(x,z),new Vector2(365f,825f))<28f) return false;
            if(Vector2.Distance(new Vector2(x,z),new Vector2(90f,455f))<22f) return false;
            if(Vector2.Distance(new Vector2(x,z),new Vector2(285f,670f))<24f) return false;
            if(Vector2.Distance(new Vector2(x,z),new Vector2(-430f,-15f))<24f) return false;

            // Keep authored architecture, the communications compound and their access clear.
            Vector2 point = new Vector2(x,z);
            if (IsNearPolyline(point, WesternForestFlankRoute, 5.2f) ||
                IsNearPolyline(point, EasternUtilityFlankRoute, 6.0f)) return false;
            if(Vector2.Distance(point,new Vector2(-10f,130f))<34f) return false;
            if(Vector2.Distance(point,new Vector2(-330f,180f))<14f) return false;
            if(Vector2.Distance(point,new Vector2(42f,310f))<18f) return false;
            if(Vector2.Distance(point,new Vector2(-35f,95f))<15f) return false;
            if(Vector2.Distance(point,new Vector2(-48f,260f))<17f) return false;
            if(Vector2.Distance(point,new Vector2(-190f,560f))<15f) return false;
            if(Vector2.Distance(point,new Vector2(405f,850f))<22f) return false;
            if(Vector2.Distance(point,new Vector2(160f,510f))<17f) return false;

            // Never scatter new dressing on top of authored objectives, props or patrol spawn points.
            for (int i = 0; i < MissionClearancePoints.Count; i++)
            {
                DetailClearance clearance = MissionClearancePoints[i];
                if ((point - clearance.Position).sqrMagnitude < clearance.Radius * clearance.Radius)
                    return false;
            }
            return true;
        }

        private static bool IsNearPolyline(Vector2 point, Vector2[] route, float radius)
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

        private static string ChooseDetailFamily(int biome,System.Random rng)
        {
            string[][] tables=
            {
                new[]{"CaspianShale","Driftwood","SaltPlank","FishingFloat","NetWeight","TornCanvas"},
                new[]{"SaltPlank","NetWeight","FishingFloat","OxideDrum","Driftwood","TornCanvas"},
                new[]{"CaspianShale","Driftwood","ReedStem","ConcreteFragment","TornCanvas","SaltPlank"},
                new[]{"CaspianShale","ConcreteFragment","OxideDrum","Driftwood","NetWeight"},
                new[]{"ReedStem","CaspianShale","SaltPlank","OxideDrum","Sandbag","Driftwood"}
            };
            string[] table=tables[Mathf.Clamp(biome,0,tables.Length-1)];
            return table[rng.Next(table.Length)];
        }

        private static Vector3 DetailScale(string family,System.Random rng)
        {
            float a=(float)rng.NextDouble();
            switch(family)
            {
                case "CaspianShale": return new Vector3(.32f+a*.55f,.14f+a*.24f,.28f+a*.68f);
                case "Driftwood": return new Vector3(.055f+a*.035f,.065f+a*.035f,.72f+a*1.65f);
                case "SaltPlank": return new Vector3(.42f+a*.82f,.035f+a*.035f,.12f+a*.08f);
                case "ConcreteFragment": return new Vector3(.20f+a*.48f,.12f+a*.24f,.20f+a*.46f);
                case "Sandbag": return new Vector3(.42f+a*.20f,.14f+a*.08f,.25f+a*.16f);
                case "OxideDrum": return new Vector3(.22f+a*.12f,.42f+a*.25f,.22f+a*.12f);
                case "ReedStem": return new Vector3(.018f+a*.015f,.48f+a*.72f,.018f+a*.015f);
                case "FishingFloat": return new Vector3(.12f+a*.13f,.11f+a*.12f,.12f+a*.13f);
                case "TornCanvas": return new Vector3(.55f+a*.72f,.025f,.42f+a*.56f);
                default: return new Vector3(.07f+a*.05f,.06f+a*.06f,.07f+a*.05f);
            }
        }

        private static PrimitiveType PrimitiveForFamily(string family)
        {
            switch(family)
            {
                case "CaspianShale": case "FishingFloat": return PrimitiveType.Sphere;
                case "Driftwood": case "OxideDrum": case "ReedStem": case "NetWeight": return PrimitiveType.Cylinder;
                default: return PrimitiveType.Cube;
            }
        }

        private static string MaterialForFamily(string family)
        {
            switch(family)
            {
                case "CaspianShale": case "ConcreteFragment": return "SaltConcrete";
                case "Driftwood": case "SaltPlank": case "ReedStem": return "WeatheredTimber";
                case "Sandbag": case "TornCanvas": return "WetCanvas";
                case "OxideDrum": case "NetWeight": return "OxideSteel";
                default: return "SmokedGlass";
            }
        }

        private static Mesh GetPrimitiveMesh(PrimitiveType type)
        {
            if(PrimitiveMeshes.TryGetValue(type,out Mesh cached) && cached) return cached;
            GameObject primitive=GameObject.CreatePrimitive(type);
            Mesh mesh=primitive.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(primitive);
            PrimitiveMeshes[type]=mesh;
            return mesh;
        }

        private static GameObject AddBox(Transform parent,string name,Vector3 position,Vector3 size,
            Material material,bool collider=false,Quaternion rotation=default)
        {
            GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name;
            go.transform.SetParent(parent,false);
            go.transform.localPosition=position;
            go.transform.localRotation=rotation.Equals(default(Quaternion))?Quaternion.identity:rotation;
            go.transform.localScale=size;
            Collider shape=go.GetComponent<Collider>();
            if(!collider && shape) UnityEngine.Object.DestroyImmediate(shape);
            Renderer renderer=go.GetComponent<Renderer>();
            if(renderer)
            {
                renderer.sharedMaterial=material;
                renderer.receiveShadows=true;
            }
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
            return go;
        }

        private static GameObject AddCylinder(Transform parent,string name,Vector3 position,
            float radius,float height,Material material,Quaternion rotation=default)
        {
            GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name=name;
            go.transform.SetParent(parent,false);
            go.transform.localPosition=position;
            go.transform.localRotation=rotation.Equals(default(Quaternion))?Quaternion.identity:rotation;
            go.transform.localScale=new Vector3(radius*2f,height*0.5f,radius*2f);
            Collider shape=go.GetComponent<Collider>();
            if(shape) UnityEngine.Object.DestroyImmediate(shape);
            go.GetComponent<Renderer>().sharedMaterial=material;
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
            return go;
        }

        private static float RandomRange(System.Random random,float min,float max)
        {
            return Mathf.Lerp(min,max,(float)random.NextDouble());
        }

        private static string AbsoluteAssetPath(string assetPath)
        {
            return Path.Combine(Application.dataPath,assetPath.Substring("Assets/".Length));
        }

        private static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path)) return;
            string parent=Path.GetDirectoryName(path).Replace("\\","/");
            string leaf=Path.GetFileName(path);
            if(!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent,leaf);
        }
    }
}
#endif