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
    /// Builds three Chapter 01 hero assets from authored mesh topology:
    /// the Holding Annex, the River Cave Mouth, and the Echo Trace recorder.
    /// This is an Editor-only asset baker; it does not edit scenes, mission data,
    /// objectives, patrols, save keys, or player spawn data.
    /// </summary>
    public static class RedBayChapter01HeroAssetBuilder
    {
        private const string Root = "Assets/Generated/RedBayChapter01Hero";
        private const string MeshRoot = Root + "/Meshes";
        private const string MaterialRoot = Root + "/Materials";
        private const string TextureRoot = Root + "/Textures";
        private const string PrefabRoot = Root + "/Prefabs";
        private const int TextureSize = 512;
        private static int meshSerial;

        private sealed class Opening
        {
            public float Center;
            public float Width;
            public float Bottom;
            public float Top;
        }

        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        [MenuItem("DEAD-EARTH/Production/Build Chapter 01 Hero Assets")]
        public static void BuildAll()
        {
            if (AssetDatabase.IsValidFolder(Root) &&
                !EditorDestructiveOperationGuard.Confirm(
                    "Rebuild generated Chapter 01 hero source assets. Existing textures, meshes, materials and prefabs may be replaced.",
                    Root, MeshRoot, MaterialRoot, TextureRoot, PrefabRoot))
                return;

            EnsureFolders();
            meshSerial = 0;
            Materials.Clear();
            BuildMaterials();

            BuildHoldingAnnex();
            BuildRiverCaveMouth();
            BuildEchoTraceRecorder();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Red Bay Hero Assets] Source bake completed. Three prefab assets were authored; run Validate Chapter 01 Hero Assets before scene installation. No scene or mission data was changed.");
        }

        [MenuItem("DEAD-EARTH/Production/Rebuild Chapter 01 Hero Assets")]
        public static void RebuildAll()
        {
            if (!AssetDatabase.IsValidFolder(Root))
            {
                BuildAll();
                return;
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Delete and fully rebuild the generated Chapter 01 hero asset folder. This replaces three prefabs, their meshes, materials and textures. No campaign scene is changed.",
                Root, MeshRoot, MaterialRoot, TextureRoot, PrefabRoot))
                return;

            if (!AssetDatabase.DeleteAsset(Root))
                throw new InvalidOperationException("Could not remove the generated hero asset folder: " + Root);

            // BuildAll does not need a second prompt because the output folder has been
            // deliberately removed after the exact destructive path was confirmed above.
            BuildAll();
        }

        [MenuItem("DEAD-EARTH/Production/Validate Chapter 01 Hero Assets")]
        public static void ValidateAll()
        {
            string[] ids = { "DE_RB_HoldingAnnex_PF", "DE_RB_RiverCaveMouth_PF", "DE_RB_EchoTraceRecorder_PF" };
            int valid = 0, missing = 0, invalid = 0;
            foreach (string id in ids)
            {
                string path = PrefabRoot + "/" + id + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogError("[Red Bay Hero Assets] Missing prefab: " + path);
                    missing++;
                    continue;
                }

                MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
                Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
                LODGroup lod = prefab.GetComponent<LODGroup>();
                Collider[] colliders = prefab.GetComponentsInChildren<Collider>(true);
                int triangles = 0, badUv = 0, badNormals = 0, missingMaterials = 0;
                foreach (MeshFilter filter in filters)
                {
                    Mesh mesh = filter.sharedMesh;
                    if (mesh == null) { invalid++; continue; }
                    for (int s = 0; s < mesh.subMeshCount; s++)
                        triangles += (int)(mesh.GetIndexCount(s) / 3);
                    if (mesh.uv == null || mesh.uv.Length != mesh.vertexCount) badUv++;
                    if (mesh.normals == null || mesh.normals.Length != mesh.vertexCount) badNormals++;
                }
                foreach (Renderer renderer in renderers)
                    foreach (Material material in renderer.sharedMaterials)
                        if (material == null) missingMaterials++;

                bool ok = filters.Length > 0 && renderers.Length > 0 &&
                          lod != null && lod.GetLODs().Length >= 2 &&
                          colliders.Length > 0 && badUv == 0 &&
                          badNormals == 0 && missingMaterials == 0;
                if (ok)
                {
                    valid++;
                    Debug.Log("[Red Bay Hero Assets] STRUCTURAL PASS " + id +
                              " | meshes=" + filters.Length + " | renderers=" + renderers.Length +
                              " | triangles=" + triangles + " | colliders=" + colliders.Length);
                }
                else
                {
                    invalid++;
                    Debug.LogError("[Red Bay Hero Assets] STRUCTURAL FAIL " + id +
                                   " | meshes=" + filters.Length + " | renderers=" + renderers.Length +
                                   " | lods=" + (lod == null ? 0 : lod.GetLODs().Length) +
                                   " | colliders=" + colliders.Length + " | badUV=" + badUv +
                                   " | badNormals=" + badNormals + " | missingMaterials=" + missingMaterials);
                }
            }

            if (missing == 0 && invalid == 0)
                Debug.Log("[Red Bay Hero Assets] PASS: " + valid + " prefabs passed structural checks. Visual review, opening clearance, collision traversal, lighting, NavMesh and device profiling remain separate gates.");
            else
                Debug.LogError("[Red Bay Hero Assets] FAIL: valid=" + valid + ", missing=" + missing + ", invalid=" + invalid);
        }

        private static void BuildMaterials()
        {
            Materials["Concrete"] = CreatePbrMaterial("MAT_RB_Hero_SaltConcrete", new Color(.43f,.45f,.43f), .05f, .28f, 17, .045f);
            Materials["Plaster"] = CreatePbrMaterial("MAT_RB_Hero_DampPlaster", new Color(.57f,.57f,.51f), .02f, .24f, 29, .035f);
            Materials["Steel"] = CreatePbrMaterial("MAT_RB_Hero_OxideSteel", new Color(.19f,.22f,.21f), .78f, .34f, 41, .055f);
            Materials["Galvanized"] = CreatePbrMaterial("MAT_RB_Hero_GalvanizedSteel", new Color(.38f,.42f,.41f), .82f, .48f, 53, .025f);
            Materials["Olive"] = CreatePbrMaterial("MAT_RB_Hero_FadedOlive", new Color(.27f,.30f,.22f), .32f, .30f, 67, .035f);
            Materials["Rubber"] = CreatePbrMaterial("MAT_RB_Hero_Rubber", new Color(.055f,.062f,.058f), .0f, .20f, 79, .025f);
            Materials["Glass"] = CreatePbrMaterial("MAT_RB_Hero_SmokedGlass", new Color(.075f,.095f,.10f), .18f, .78f, 83, .012f);
            Materials["Screen"] = CreatePbrMaterial("MAT_RB_Hero_RecorderScreen", new Color(.035f,.075f,.066f), .05f, .82f, 97, .008f);
            Materials["Limestone"] = CreatePbrMaterial("MAT_RB_Hero_HyrcanianLimestone", new Color(.36f,.39f,.37f), .02f, .25f, 109, .065f);
            Materials["WetRock"] = CreatePbrMaterial("MAT_RB_Hero_WetLimestone", new Color(.20f,.25f,.24f), .03f, .42f, 127, .045f);
            Materials["Moss"] = CreatePbrMaterial("MAT_RB_Hero_RockMoss", new Color(.12f,.18f,.12f), .0f, .18f, 139, .07f);
        }

        private static Material CreatePbrMaterial(string id, Color tint, float metallic, float smoothness, int seed, float relief)
        {
            string materialPath = MaterialRoot + "/" + id + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null) throw new InvalidOperationException("No compatible Lit shader was found for " + id);
                material = new Material(shader) { name = id, enableInstancing = true };
                AssetDatabase.CreateAsset(material, materialPath);
            }

            Texture2D albedo = CreateNoiseTexture(id + "_Base", tint, seed, relief, false);
            Texture2D normal = CreateNoiseTexture(id + "_Normal", tint, seed + 31, relief, true);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
            if (material.HasProperty("_BumpMap")) material.SetTexture("_BumpMap", normal);
            if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", .32f);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D CreateNoiseTexture(string id, Color tint, int seed, float relief, bool normalMap)
        {
            string suffix = normalMap ? "_N.png" : "_BC.png";
            string path = TextureRoot + "/" + id + suffix;
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);

            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true, normalMap);
            texture.name = id + (normalMap ? "_Normal" : "_BaseColor");
            var heights = new float[TextureSize * TextureSize];
            var pixels = new Color32[TextureSize * TextureSize];

            for (int y = 0; y < TextureSize; y++)
            for (int x = 0; x < TextureSize; x++)
            {
                float u = x / (float)TextureSize;
                float v = y / (float)TextureSize;
                float broad = Mathf.PerlinNoise(u * 7f + seed, v * 7f + seed);
                float fine = Mathf.PerlinNoise(u * 53f + seed * .17f, v * 53f + seed * .13f);
                float grain = Mathf.PerlinNoise(u * 131f + seed * .07f, v * 131f + seed * .11f);
                float h = .62f * broad + .27f * fine + .11f * grain;
                heights[y * TextureSize + x] = h;
                float variation = 1f + (h - .5f) * .18f;
                Color c = tint * variation;
                c.a = 1f;
                pixels[y * TextureSize + x] = c;
            }

            if (normalMap)
            {
                for (int y = 0; y < TextureSize; y++)
                for (int x = 0; x < TextureSize; x++)
                {
                    int xm = (x + TextureSize - 1) % TextureSize;
                    int xp = (x + 1) % TextureSize;
                    int ym = (y + TextureSize - 1) % TextureSize;
                    int yp = (y + 1) % TextureSize;
                    float dx = heights[y * TextureSize + xp] - heights[y * TextureSize + xm];
                    float dy = heights[yp * TextureSize + x] - heights[ym * TextureSize + x];
                    Vector3 n = new Vector3(-dx * relief * 7f, -dy * relief * 7f, 1f).normalized;
                    pixels[y * TextureSize + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1f);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normalMap;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void BuildHoldingAnnex()
        {
            string path = PrefabRoot + "/DE_RB_HoldingAnnex_PF.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;

            GameObject root = new GameObject("DE_RB_HoldingAnnex_PF");
            try
            {
                Transform high = Child(root.transform, "LOD0_ArchitecturalDetail");
                Transform low = Child(root.transform, "LOD1_Silhouette");

                AddBox(high, "RaisedConcreteFoundation", new Vector3(0,.16f,0), new Vector3(16,.32f,10), Materials["Concrete"], true);
                BuildWallWithOpenings(high, "SouthFacade", new Vector3(0,.32f,-4.82f), 16f, 3.9f, .34f,
                    new[] {
                        new Opening { Center=-4.3f, Width=1.35f, Bottom=1.0f, Top=2.55f },
                        new Opening { Center=-1.0f, Width=1.35f, Bottom=1.0f, Top=2.55f },
                        new Opening { Center=4.55f, Width=1.25f, Bottom=0f, Top=2.35f }
                    }, Materials["Plaster"], true);
                AddBox(high, "NorthFacade", new Vector3(0,2.27f,4.82f), new Vector3(16,3.9f,.34f), Materials["Plaster"], true);
                AddBox(high, "WestFacade", new Vector3(-7.82f,2.27f,0), new Vector3(.34f,3.9f,9.65f), Materials["Plaster"], true);
                AddBox(high, "EastFacade", new Vector3(7.82f,2.27f,0), new Vector3(.34f,3.9f,9.65f), Materials["Plaster"], true);
                AddBox(high, "FlatRoofSlab", new Vector3(0,4.22f,0), new Vector3(16.25f,.28f,10.25f), Materials["Concrete"], true);
                AddBox(high, "RoofParapetSouth", new Vector3(0,4.48f,-4.95f), new Vector3(16.2f,.34f,.22f), Materials["Concrete"], false);
                AddBox(high, "RoofParapetNorth", new Vector3(0,4.48f,4.95f), new Vector3(16.2f,.34f,.22f), Materials["Concrete"], false);

                AddWindowBars(high, -4.3f, -4.83f, 1.32f, 2.87f);
                AddWindowBars(high, -1.0f, -4.83f, 1.32f, 2.87f);
                AddSecurityDoor(high, 4.55f, -4.84f, 2.35f, .32f);
                AddServiceHatch(high, new Vector3(0,2.32f,4.64f));
                AddExternalConduit(high, -7.52f, -3.8f, 3.85f);
                AddDrainPipe(high, 7.45f, 4.0f, -4.7f);

                // Attached detention cage: physically modeled posts, bars, gate and rails.
                float cageX = 10.25f, cageHalfZ = 2.7f, cageHeight = 3.1f;
                AddBox(high, "CageConcretePad", new Vector3(cageX, .08f, 0), new Vector3(4.8f,.16f,5.8f), Materials["Concrete"], true);
                AddTube(high, "CageTopRailSouth", new Vector3(8.0f,cageHeight,-2.7f), new Vector3(12.5f,cageHeight,-2.7f), .055f, Materials["Steel"], 10);
                AddTube(high, "CageTopRailNorth", new Vector3(8.0f,cageHeight,2.7f), new Vector3(12.5f,cageHeight,2.7f), .055f, Materials["Steel"], 10);
                AddTube(high, "CageBottomRailSouth", new Vector3(8.0f,.22f,-2.7f), new Vector3(12.5f,.22f,-2.7f), .045f, Materials["Steel"], 8);
                AddTube(high, "CageBottomRailNorth", new Vector3(8.0f,.22f,2.7f), new Vector3(12.5f,.22f,2.7f), .045f, Materials["Steel"], 8);
                for (int i=0;i<=28;i++)
                {
                    float z = Mathf.Lerp(-2.7f,2.7f,i/28f);
                    AddTube(high, "CageRearBar_" + i, new Vector3(12.5f,.2f,z), new Vector3(12.5f,cageHeight,z), .018f, Materials["Galvanized"], 6);
                }
                for (int i=0;i<=22;i++)
                {
                    float x = Mathf.Lerp(8.0f,12.5f,i/22f);
                    AddTube(high, "CageSideBar_" + i, new Vector3(x,.2f,-2.7f), new Vector3(x,cageHeight,-2.7f), .018f, Materials["Galvanized"], 6);
                    AddTube(high, "CageSideBarN_" + i, new Vector3(x,.2f,2.7f), new Vector3(x,cageHeight,2.7f), .018f, Materials["Galvanized"], 6);
                }
                // The annex-facing cage wall is barred, with a separate narrow gate opening.
                for (int i=0;i<=28;i++)
                {
                    float z = Mathf.Lerp(-2.7f,2.7f,i/28f);
                    if (Mathf.Abs(z) < .82f) continue;
                    AddTube(high, "CageFrontBar_" + i, new Vector3(8.0f,.2f,z), new Vector3(8.0f,cageHeight,z), .018f, Materials["Galvanized"], 6);
                }
                AddTube(high, "CageGateHinge", new Vector3(8.05f,.25f,-.82f), new Vector3(8.05f,2.9f,-.82f), .065f, Materials["Steel"], 10);
                AddTube(high, "CageGateFrameTop", new Vector3(8.04f,2.9f,-.82f), new Vector3(8.04f,2.9f,.82f), .045f, Materials["Steel"], 8);
                AddTube(high, "CageGateFrameBottom", new Vector3(8.04f,.2f,-.82f), new Vector3(8.04f,.2f,.82f), .045f, Materials["Steel"], 8);
                for (int i=0;i<=8;i++)
                {
                    float z = Mathf.Lerp(-.72f,.72f,i/8f);
                    AddTube(high, "CageGateBar_" + i, new Vector3(8.04f,.2f,z), new Vector3(8.04f,2.9f,z), .018f, Materials["Galvanized"], 6);
                }

                AddBox(low, "AnnexMassProxy", new Vector3(0,2.2f,0), new Vector3(16,4.4f,10), Materials["Plaster"], false);
                AddBox(low, "CageMassProxy", new Vector3(10.2f,1.5f,0), new Vector3(4.6f,3f,5.4f), Materials["Steel"], false);
                AddLod(root, high, low);
                root.transform.position = Vector3.zero;
                SavePrefab(root, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildWallWithOpenings(Transform parent, string name, Vector3 center,
            float length, float height, float thickness, Opening[] openings, Material material, bool colliders)
        {
            Array.Sort(openings, (a,b) => a.Center.CompareTo(b.Center));
            float cursor = -length * .5f;
            foreach (Opening opening in openings)
            {
                float left = opening.Center - opening.Width * .5f;
                float right = opening.Center + opening.Width * .5f;
                float leftWidth = left - cursor;
                if (leftWidth > .01f)
                    AddBox(parent, name + "_Panel_" + cursor.ToString("F2"), center + new Vector3((cursor+left)*.5f,height*.5f,0),
                        new Vector3(leftWidth,height,thickness), material, colliders);
                if (opening.Bottom > .01f)
                    AddBox(parent, name + "_Sill_" + opening.Center, center + new Vector3(opening.Center,opening.Bottom*.5f,0),
                        new Vector3(opening.Width,opening.Bottom,thickness), material, colliders);
                if (opening.Top < height-.01f)
                    AddBox(parent, name + "_Lintel_" + opening.Center, center + new Vector3(opening.Center,(opening.Top+height)*.5f,0),
                        new Vector3(opening.Width,height-opening.Top,thickness), material, colliders);
                cursor = right;
            }
            float tail = length*.5f-cursor;
            if (tail > .01f)
                AddBox(parent, name + "_EndPanel", center + new Vector3((cursor+length*.5f)*.5f,height*.5f,0),
                    new Vector3(tail,height,thickness), material, colliders);
        }

        private static void AddWindowBars(Transform parent, float x, float z, float bottom, float top)
        {
            float half = .675f;
            AddTube(parent, "WindowFrame_L", new Vector3(x-half,bottom,z-.2f), new Vector3(x-half,top,z-.2f), .045f, Materials["Steel"], 8);
            AddTube(parent, "WindowFrame_R", new Vector3(x+half,bottom,z-.2f), new Vector3(x+half,top,z-.2f), .045f, Materials["Steel"], 8);
            AddTube(parent, "WindowFrame_T", new Vector3(x-half,top,z-.2f), new Vector3(x+half,top,z-.2f), .045f, Materials["Steel"], 8);
            AddTube(parent, "WindowFrame_B", new Vector3(x-half,bottom,z-.2f), new Vector3(x+half,bottom,z-.2f), .045f, Materials["Steel"], 8);
            for (int i=-2;i<=2;i++)
            {
                float bx=x+i*.22f;
                AddTube(parent, "WindowBar_" + x + "_" + i, new Vector3(bx,bottom+.05f,z-.22f), new Vector3(bx,top-.05f,z-.22f), .018f, Materials["Galvanized"], 6);
            }
        }

        private static void AddSecurityDoor(Transform parent, float x, float z, float height, float baseY)
        {
            AddBox(parent, "RecessedSteelDoor", new Vector3(x, baseY + height*.5f, z-.04f), new Vector3(1.12f,height-.08f,.08f), Materials["Olive"], false);
            AddBox(parent, "DoorKickPlate", new Vector3(x,baseY+.22f,z-.09f), new Vector3(.88f,.36f,.025f), Materials["Steel"], false);
            AddBox(parent, "DoorVisionSlit", new Vector3(x,baseY+1.78f,z-.095f), new Vector3(.38f,.12f,.02f), Materials["Glass"], false);
            AddTube(parent, "DoorHandle", new Vector3(x+.38f,baseY+1.05f,z-.13f), new Vector3(x+.38f,baseY+1.38f,z-.13f), .025f, Materials["Steel"], 8);
            for (int i=0;i<4;i++)
                AddCylinder(parent, "DoorHinge_" + i, new Vector3(x-.52f,baseY+.35f+i*.58f,z-.11f), .045f,.13f, Materials["Steel"], Quaternion.Euler(0,0,90), 10);
        }

        private static void AddServiceHatch(Transform parent, Vector3 center)
        {
            AddBox(parent, "ServiceHatchFrame", center, new Vector3(1.1f,.9f,.08f), Materials["Steel"], false);
            AddBox(parent, "ServiceHatchInset", center + new Vector3(0,0,-.05f), new Vector3(.86f,.66f,.035f), Materials["Olive"], false);
            for (int i=0;i<3;i++)
                AddTube(parent, "HatchVent_" + i, center + new Vector3(-.24f,-.16f+i*.16f,-.08f), center + new Vector3(.24f,-.16f+i*.16f,-.08f), .012f, Materials["Steel"], 6);
        }

        private static void AddExternalConduit(Transform parent, float x, float z, float height)
        {
            AddTube(parent, "ExternalConduitVertical", new Vector3(x,.25f,z), new Vector3(x,height,z), .045f, Materials["Galvanized"], 8);
            AddTube(parent, "ConduitElbowA", new Vector3(x,.25f,z), new Vector3(x+.25f,.25f,z), .04f, Materials["Galvanized"], 8);
            for (int i=0;i<5;i++)
                AddBox(parent, "ConduitClamp_" + i, new Vector3(x,.45f+i*.68f,z), new Vector3(.12f,.045f,.12f), Materials["Steel"], false);
        }

        private static void AddDrainPipe(Transform parent, float x, float y, float z)
        {
            AddTube(parent, "RoofDrainVertical", new Vector3(x,y,z), new Vector3(x,.2f,z), .065f, Materials["Steel"], 10);
            AddTube(parent, "RoofDrainOutlet", new Vector3(x,.2f,z), new Vector3(x,.2f,z-.45f), .065f, Materials["Steel"], 10);
            for (int i=0;i<4;i++)
                AddBox(parent, "DrainStrap_" + i, new Vector3(x,y-i*.9f,z), new Vector3(.16f,.06f,.16f), Materials["Galvanized"], false);
        }

        private static void BuildRiverCaveMouth()
        {
            string path = PrefabRoot + "/DE_RB_RiverCaveMouth_PF.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            GameObject root = new GameObject("DE_RB_RiverCaveMouth_PF");
            try
            {
                Transform high = Child(root.transform, "LOD0_RockFormation");
                Transform low = Child(root.transform, "LOD1_RockSilhouette");
                Mesh highMesh = BuildArchRingMesh("DE_RB_RiverCaveMouth_LOD0", 22f, 8f, 6.4f, 4.1f, 12f, 96);
                AddMeshObject(high, "WalkThroughLimestoneArch", highMesh, Materials["Limestone"], true, false);
                AddTube(high, "EmbeddedRoot_A", new Vector3(-8f,5.7f,-4.5f), new Vector3(-5.5f,6.3f,-2.4f), .11f, Materials["Moss"], 8);
                AddTube(high, "EmbeddedRoot_B", new Vector3(7.4f,5.9f,4.2f), new Vector3(5.2f,6.2f,1.2f), .09f, Materials["Moss"], 8);
                AddBox(high, "WetMineralShelf_L", new Vector3(-8.6f,.38f,-.4f), new Vector3(2.2f,.55f,4.8f), Materials["WetRock"], false);
                AddBox(high, "WetMineralShelf_R", new Vector3(8.8f,.32f,.8f), new Vector3(1.8f,.48f,3.8f), Materials["WetRock"], false);

                Mesh lowMesh = BuildArchRingMesh("DE_RB_RiverCaveMouth_LOD1", 22f, 8f, 6.4f, 4.1f, 12f, 24);
                AddMeshObject(low, "CaveArchProxy", lowMesh, Materials["Limestone"], false, false);
                AddLod(root, high, low);
                // The arch mesh itself owns the non-convex collision surface; no envelope collider may block the tunnel opening.
                root.transform.position = Vector3.zero;
                SavePrefab(root, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static Mesh BuildArchRingMesh(string name, float outerWidth, float outerHeight,
            float innerWidth, float innerHeight, float depth, int segments)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            var outerFront = new Vector3[segments+1];
            var innerFront = new Vector3[segments+1];
            var outerBack = new Vector3[segments+1];
            var innerBack = new Vector3[segments+1];
            for (int i=0;i<=segments;i++)
            {
                float t = Mathf.PI*i/segments;
                float noise = 1f + .018f*Mathf.Sin(t*9f) + .012f*Mathf.Sin(t*19f+1.7f);
                float c = Mathf.Cos(t), s = Mathf.Sin(t);
                outerFront[i] = new Vector3(c*outerWidth*.5f*noise, s*outerHeight*noise, -depth*.5f);
                outerBack[i] = new Vector3(c*outerWidth*.5f*noise, s*outerHeight*noise, depth*.5f);
                float innerNoise = 1f + .025f*Mathf.Sin(t*11f+.8f) + .012f*Mathf.Sin(t*23f);
                innerFront[i] = new Vector3(c*innerWidth*.5f*innerNoise, s*innerHeight*innerNoise, -depth*.5f);
                innerBack[i] = new Vector3(c*innerWidth*.5f*innerNoise, s*innerHeight*innerNoise, depth*.5f);
            }

            for (int i=0;i<segments;i++)
            {
                AddQuad(vertices,uv,triangles,outerFront[i],innerFront[i],innerFront[i+1],outerFront[i+1]);
                AddQuad(vertices,uv,triangles,outerBack[i+1],innerBack[i+1],innerBack[i],outerBack[i]);
                AddQuad(vertices,uv,triangles,outerFront[i],outerFront[i+1],outerBack[i+1],outerBack[i]);
                AddQuad(vertices,uv,triangles,innerFront[i+1],innerFront[i],innerBack[i],innerBack[i+1]);
            }
            AddQuad(vertices,uv,triangles,outerFront[0],innerFront[0],innerBack[0],outerBack[0]);
            AddQuad(vertices,uv,triangles,outerFront[segments],outerBack[segments],innerBack[segments],innerFront[segments]);

            Mesh mesh = CreateMeshAsset(name, vertices, uv, triangles);
            return mesh;
        }

        private static void BuildEchoTraceRecorder()
        {
            string path = PrefabRoot + "/DE_RB_EchoTraceRecorder_PF.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            GameObject root = new GameObject("DE_RB_EchoTraceRecorder_PF");
            try
            {
                Transform high = Child(root.transform, "LOD0_RecorderDetail");
                Transform low = Child(root.transform, "LOD1_RecorderSilhouette");

                AddBox(high, "OliveMetalChassis", new Vector3(0,.09f,0), new Vector3(.11f,.18f,.04f), Materials["Olive"], false);
                AddBox(high, "RubberCorner_TL", new Vector3(-.048f,.166f,-.018f), new Vector3(.018f,.026f,.012f), Materials["Rubber"], false);
                AddBox(high, "RubberCorner_TR", new Vector3(.048f,.166f,-.018f), new Vector3(.018f,.026f,.012f), Materials["Rubber"], false);
                AddBox(high, "RubberCorner_BL", new Vector3(-.048f,.014f,-.018f), new Vector3(.018f,.026f,.012f), Materials["Rubber"], false);
                AddBox(high, "RubberCorner_BR", new Vector3(.048f,.014f,-.018f), new Vector3(.018f,.026f,.012f), Materials["Rubber"], false);
                AddBox(high, "SmokedDisplayGlass", new Vector3(0,.128f,-.022f), new Vector3(.067f,.041f,.004f), Materials["Glass"], false);
                AddBox(high, "DisplayInnerScreen", new Vector3(0,.128f,-.025f), new Vector3(.056f,.031f,.002f), Materials["Screen"], false);
                AddCylinder(high, "RotarySelector", new Vector3(-.033f,.073f,-.025f), .012f,.008f, Materials["Steel"], Quaternion.Euler(90,0,0), 16);
                AddCylinder(high, "RecordButton", new Vector3(.027f,.075f,-.026f), .008f,.006f, Materials["WetRock"], Quaternion.Euler(90,0,0), 12);
                AddCylinder(high, "FunctionButton", new Vector3(.027f,.052f,-.026f), .006f,.006f, Materials["Steel"], Quaternion.Euler(90,0,0), 12);
                for (int row=0;row<3;row++)
                for (int col=0;col<7;col++)
                    AddCylinder(high, "SpeakerPort_" + row + "_" + col,
                        new Vector3(-.03f+col*.01f,.027f+row*.006f,-.023f), .0014f,.002f, Materials["Rubber"], Quaternion.Euler(90,0,0), 6);
                AddCylinder(high, "AntennaBase", new Vector3(.036f,.185f,.005f), .006f,.012f, Materials["Steel"], Quaternion.identity, 10);
                AddTube(high, "ShortAntenna", new Vector3(.036f,.19f,.005f), new Vector3(.04f,.235f,.006f), .0025f, Materials["Steel"], 6);
                AddBox(high, "BatteryDoor", new Vector3(0,.09f,.021f), new Vector3(.075f,.105f,.003f), Materials["Steel"], false);
                for (int i=0;i<4;i++)
                {
                    float sx = (i%2==0)?-.047f:.047f;
                    float sy = (i<2)?.16f:.02f;
                    AddCylinder(high, "ChassisScrew_" + i, new Vector3(sx,sy,-.023f), .0025f,.0015f, Materials["Galvanized"], Quaternion.Euler(90,0,0), 8);
                }

                AddBox(low, "RecorderLowProxy", new Vector3(0,.09f,0), new Vector3(.11f,.18f,.04f), Materials["Olive"], false);
                AddBox(low, "RecorderScreenProxy", new Vector3(0,.128f,-.022f), new Vector3(.067f,.041f,.004f), Materials["Glass"], false);
                root.AddComponent<BoxCollider>().size = new Vector3(.12f,.19f,.05f);
                AddLod(root, high, low);
                root.transform.position = Vector3.zero;
                SavePrefab(root, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void AddLod(GameObject root, Transform high, Transform low)
        {
            Renderer[] highRenderers = high.GetComponentsInChildren<Renderer>(true);
            Renderer[] lowRenderers = low.GetComponentsInChildren<Renderer>(true);
            if (highRenderers.Length == 0 || lowRenderers.Length == 0)
                throw new InvalidOperationException("Both LOD0 and LOD1 need renderers for " + root.name);
            LODGroup group = root.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = false;
            group.SetLODs(new[] { new LOD(.42f,highRenderers), new LOD(.08f,lowRenderers) });
            group.RecalculateBounds();
        }

        private static void AddBox(Transform parent, string name, Vector3 center, Vector3 size, Material material, bool collider)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            Vector3 h = size*.5f;
            AddQuad(vertices,uv,triangles,new Vector3(-h.x,-h.y,-h.z),new Vector3(-h.x,h.y,-h.z),new Vector3(h.x,h.y,-h.z),new Vector3(h.x,-h.y,-h.z));
            AddQuad(vertices,uv,triangles,new Vector3(h.x,-h.y,h.z),new Vector3(h.x,h.y,h.z),new Vector3(-h.x,h.y,h.z),new Vector3(-h.x,-h.y,h.z));
            AddQuad(vertices,uv,triangles,new Vector3(-h.x,-h.y,h.z),new Vector3(-h.x,h.y,h.z),new Vector3(-h.x,h.y,-h.z),new Vector3(-h.x,-h.y,-h.z));
            AddQuad(vertices,uv,triangles,new Vector3(h.x,-h.y,-h.z),new Vector3(h.x,h.y,-h.z),new Vector3(h.x,h.y,h.z),new Vector3(h.x,-h.y,h.z));
            AddQuad(vertices,uv,triangles,new Vector3(-h.x,h.y,-h.z),new Vector3(-h.x,h.y,h.z),new Vector3(h.x,h.y,h.z),new Vector3(h.x,h.y,-h.z));
            AddQuad(vertices,uv,triangles,new Vector3(-h.x,-h.y,h.z),new Vector3(-h.x,-h.y,-h.z),new Vector3(h.x,-h.y,-h.z),new Vector3(h.x,-h.y,h.z));
            Mesh mesh = CreateMeshAsset("DE_RB_" + Safe(name),vertices,uv,triangles);
            GameObject go = AddMeshObject(parent,name,mesh,material,false,false);
            go.transform.localPosition = center;
            if (collider) go.AddComponent<BoxCollider>().size = size;
        }

        private static void AddTube(Transform parent, string name, Vector3 a, Vector3 b, float radius, Material material, int sides)
        {
            Vector3 axis = b-a;
            float length = axis.magnitude;
            if (length < .0001f) return;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up,axis.normalized);
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int ring=0;ring<2;ring++)
            for (int i=0;i<sides;i++)
            {
                float angle = Mathf.PI*2f*i/sides;
                Vector3 p = new Vector3(Mathf.Cos(angle)*radius,ring==0?0:length,Mathf.Sin(angle)*radius);
                vertices.Add(rotation*p+a);
                uv.Add(new Vector2(i/(float)sides,ring));
            }
            for (int i=0;i<sides;i++)
            {
                int n=(i+1)%sides;
                AddTriangle(triangles,i,n,sides+n);
                AddTriangle(triangles,i,sides+n,sides+i);
            }
            Mesh mesh=CreateMeshAsset("DE_RB_" + Safe(name),vertices,uv,triangles);
            AddMeshObject(parent,name,mesh,material,false,false);
        }

        private static void AddCylinder(Transform parent, string name, Vector3 center, float radius, float height,
            Material material, Quaternion rotation, int sides)
        {
            Vector3 a = center + rotation * Vector3.down * (height*.5f);
            Vector3 b = center + rotation * Vector3.up * (height*.5f);
            AddTube(parent,name,a,b,radius,material,sides);
            AddBoxlessCap(parent,name+"_CapA",a,radius,material,sides,rotation,true);
            AddBoxlessCap(parent,name+"_CapB",b,radius,material,sides,rotation,false);
        }

        private static void AddBoxlessCap(Transform parent, string name, Vector3 center, float radius, Material material, int sides, Quaternion rotation, bool reverse)
        {
            var vertices=new List<Vector3>{center};
            var uv=new List<Vector2>{new Vector2(.5f,.5f)};
            var triangles=new List<int>();
            for(int i=0;i<sides;i++)
            {
                float a=Mathf.PI*2f*i/sides;
                vertices.Add(center+rotation*new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));
                uv.Add(new Vector2(.5f+.5f*Mathf.Cos(a),.5f+.5f*Mathf.Sin(a)));
            }
            for(int i=0;i<sides;i++)
            {
                if(reverse) AddTriangle(triangles,0,1+(i+1)%sides,1+i);
                else AddTriangle(triangles,0,1+i,1+(i+1)%sides);
            }
            Mesh mesh=CreateMeshAsset("DE_RB_" + Safe(name),vertices,uv,triangles);
            AddMeshObject(parent,name,mesh,material,false,false);
        }

        private static GameObject AddMeshObject(Transform parent, string name, Mesh mesh, Material material, bool meshCollider, bool convex)
        {
            GameObject go=new GameObject(name);
            go.transform.SetParent(parent,false);
            MeshFilter filter=go.AddComponent<MeshFilter>();
            filter.sharedMesh=mesh;
            MeshRenderer renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.On;
            renderer.receiveShadows=true;
            if(meshCollider)
            {
                MeshCollider collider=go.AddComponent<MeshCollider>();
                collider.sharedMesh=mesh;
                collider.convex=convex;
            }
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
            return go;
        }

        private static Mesh CreateMeshAsset(string name, List<Vector3> vertices, List<Vector2> uv, List<int> triangles)
        {
            Mesh mesh=new Mesh { name=name };
            if(vertices.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0,true);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            string path=MeshRoot+"/"+name+"_"+(meshSerial++)+".asset";
            Mesh existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing!=null) { UnityEngine.Object.DestroyImmediate(mesh); return existing; }
            AssetDatabase.CreateAsset(mesh,path);
            return mesh;
        }

        private static void AddQuad(List<Vector3> vertices,List<Vector2> uv,List<int> triangles,
            Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int start=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            uv.Add(new Vector2(0,0)); uv.Add(new Vector2(0,1)); uv.Add(new Vector2(1,1)); uv.Add(new Vector2(1,0));
            AddTriangle(triangles,start,start+1,start+2);
            AddTriangle(triangles,start,start+2,start+3);
        }

        private static void AddTriangle(List<int> triangles,int a,int b,int c)
        { triangles.Add(a); triangles.Add(b); triangles.Add(c); }

        private static Transform Child(Transform parent,string name)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            return go.transform;
        }

        private static void SavePrefab(GameObject root,string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }

        private static string Safe(string value)
        {
            foreach(char c in Path.GetInvalidFileNameChars()) value=value.Replace(c,'_');
            return value.Replace(' ','_').Replace('/','_').Replace('\\','_');
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Generated");
            EnsureFolder(Root);
            EnsureFolder(MeshRoot);
            EnsureFolder(MaterialRoot);
            EnsureFolder(TextureRoot);
            EnsureFolder(PrefabRoot);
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
