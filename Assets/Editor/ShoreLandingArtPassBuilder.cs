#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Adds a mission-authored art pass to the continuous 01-01 coastal terrain.
    /// Gameplay targets, patrol routes and mission IDs remain owned by Landing.json/LandingIsland;
    /// this builder adds non-interactive visual dressing.
    /// </summary>
    public static class ShoreLandingArtPassBuilder
    {
        const string RootName = "RED BAY | 01-01 Shore Landing Art Pass";
        const string AssetRoot = "Assets/Resources/World/RedBay/ArtPass";
        const string GlbSourcePath = "Assets/ArtSource/RedBay/RedBay_ShoreLanding.glb";
        const string GlbInstanceName = "RED BAY | 01-01 3D Jutsu Authored Environment";
        const int Seed = 17012026;

        static readonly Color WetSand = new Color(.105f, .13f, .12f);
        static readonly Color SaltTimber = new Color(.29f, .23f, .15f);
        static readonly Color Oxide = new Color(.22f, .105f, .055f);
        static readonly Color RescueOlive = new Color(.17f, .20f, .14f);
        static readonly Color Canvas = new Color(.14f, .16f, .13f);
        static readonly Color SignalRed = new Color(.43f, .085f, .045f);
        static readonly Color Shale = new Color(.13f, .16f, .155f);
        static readonly Color PaleRock = new Color(.31f, .31f, .27f);
        static readonly Color Foam = new Color(.46f, .55f, .51f);

        [MenuItem("DEAD-EARTH/World/Build 01-01 Shore Landing Art Pass")]
        public static void BuildIntoChapter01()
        {
            const string scenePath = "Assets/Scenes/Chapter01.unity";
            if (!System.IO.File.Exists(scenePath))
                throw new System.IO.FileNotFoundException("Chapter 01 scene is missing.", scenePath);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!EditorDestructiveOperationGuard.Confirm(
                "Replace the generated 01-01 shore-landing art pass and update the Chapter 01 world prefab.",
                scenePath, AssetRoot, "Assets/Resources/World/RedBay/RedBay_OpenWorld.prefab"))
                return;

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new InvalidOperationException("Unity could not open Chapter 01.");

            var world = GameObject.Find("RED BAY | 1 km Open World");
            if (!world)
                throw new InvalidOperationException(
                    "Build the Red Bay 1 km world first. The art pass is aligned to the opening coastal approach.");

            Build(world.transform);
            const string worldPrefabPath = "Assets/Resources/World/RedBay/RedBay_OpenWorld.prefab";
            PrefabUtility.SaveAsPrefabAsset(world, worldPrefabPath);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("01-01 Shore Landing art pass installed. Existing mission targets and patrol data were not modified.");
        }

        public static void Build(Transform worldRoot)
        {
            if (!worldRoot) throw new ArgumentNullException(nameof(worldRoot));
            var previous = worldRoot.Find(RootName);
            if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);

            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/World");
            EnsureFolder("Assets/Resources/World/RedBay");
            EnsureFolder(AssetRoot);
            var root = new GameObject(RootName);
            root.transform.SetParent(worldRoot, false);

            var materials = new Dictionary<string, Material>
            {
                ["timber"] = CreateMaterial("Shore_SaltTimber", SaltTimber, .88f, 0f),
                ["oxide"] = CreateMaterial("Shore_OxidisedSteel", Oxide, .72f, .58f),
                ["olive"] = CreateMaterial("Shore_RescueOlive", RescueOlive, .68f, .22f),
                ["canvas"] = CreateMaterial("Shore_SoakedCanvas", Canvas, .94f, 0f),
                ["red"] = CreateMaterial("Shore_FadedSignalRed", SignalRed, .72f, .05f),
                ["rock"] = CreateMaterial("Shore_CaspianShale", Shale, .9f, 0f),
                ["pale"] = CreateMaterial("Shore_Limestone", PaleRock, .9f, 0f),
                ["foam"] = CreateMaterial("Shore_SeaFoam", Foam, .48f, 0f),
                ["wet"] = CreateMaterial("Shore_WetSand", WetSand, .38f, 0f)
            };

            var random = new System.Random(Seed);
            AddCrashSiteDressing(root.transform, materials, random);
            AddFishingTraces(root.transform, materials, random);
            AddRelayEvidenceAndSignal(root.transform, materials);
            AddTideLine(root.transform, materials, random);
            CombineStaticMeshes(root.transform);
            InstallGeneratedGlb(root.transform);

            var prefabPath = AssetRoot + "/ShoreLanding_ArtPass.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (!prefab) throw new InvalidOperationException("Unity could not save the Shore Landing art-pass prefab.");
            Selection.activeObject = prefab;
            EditorUtility.SetDirty(root);
        }

        static void AddCrashSiteDressing(Transform parent, Dictionary<string, Material> m, System.Random rng)
        {
            // The authored Wreck at (-5.3, 0, 12) remains the single crash focal point.
            // These secondary parts make its rotor, skids and torn skin read as a damaged aircraft.
            Beam(parent, "Wreck | snapped rotor spar", new Vector3(-5.3f, 2.45f, 12f),
                new Vector3(-12.2f, 2.1f, 8.8f), .17f, m["oxide"]);
            Beam(parent, "Wreck | bent rotor blade", new Vector3(-5.3f, 2.55f, 12f),
                new Vector3(3.2f, 2.2f, 8.5f), .105f, m["olive"]);
            Beam(parent, "Wreck | broken tail spar", new Vector3(-6.2f, 1.15f, 14.5f),
                new Vector3(-10.5f, .48f, 19.8f), .22f, m["oxide"]);
            Box(parent, "Wreck | torn alloy panel A", new Vector3(-10.4f, .28f, 13.6f),
                new Vector3(1.7f, .12f, .72f), m["oxide"], new Vector3(.1f, .3f, .7f));
            Box(parent, "Wreck | torn alloy panel B", new Vector3(-1.6f, .22f, 18.1f),
                new Vector3(1.15f, .09f, .55f), m["olive"], new Vector3(.2f, .1f, -.55f));
            for (int i = 0; i < 10; i++)
            {
                float x = -11.5f + (float)rng.NextDouble() * 12f;
                float z = 7.5f + (float)rng.NextDouble() * 15f;
                float s = .22f + (float)rng.NextDouble() * .52f;
                Box(parent, "Wreck | scattered rotor fragment " + i,
                    new Vector3(x, .12f + s * .12f, z), new Vector3(s * 1.5f, .07f, s),
                    i % 3 == 0 ? m["oxide"] : m["olive"],
                    new Vector3(0, (float)rng.NextDouble() * 6.28f, (float)rng.NextDouble() * .35f));
            }

            // Shallow, dark fuel wash: visual only, never a gameplay hazard collider.
            Ellipsoid(parent, "Wreck | fuel sheen", new Vector3(-3.2f, .035f, 17.5f),
                new Vector3(3.4f, .025f, 5.2f), m["wet"]);
        }

        static void AddFishingTraces(Transform parent, Dictionary<string, Material> m, System.Random rng)
        {
            // Torn net is placed on the edge of the crash debris, not across the objective lane.
            var net = new GameObject("Story | torn fishing net");
            net.transform.SetParent(parent, false);
            var mesh = BuildNetMesh();
            net.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = net.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = m["canvas"];
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = true;

            Beam(parent, "Fishing | wet net rope", new Vector3(-15f, .42f, 8f),
                new Vector3(-7f, .38f, 7.4f), .045f, m["timber"]);
            for (int i = 0; i < 12; i++)
            {
                float x = i % 2 == 0
                    ? -15.5f + (float)rng.NextDouble() * 3.5f
                    : 11.5f + (float)rng.NextDouble() * 3.5f;
                float z = 3f + (float)rng.NextDouble() * 36f;
                float length = .7f + (float)rng.NextDouble() * 2.2f;
                Beam(parent, "Fishing | salt-bleached driftwood " + i,
                    new Vector3(x, .12f, z),
                    new Vector3(x + (float)rng.NextDouble() * length - length * .5f,
                        .2f, z + length * .35f),
                    .055f + (float)rng.NextDouble() * .07f, m["timber"]);
            }

            // Environmental narrative clues: small, optional, and deliberately off the
            // critical interaction anchors (radio, medkit and weapon cache).
            Ellipsoid(parent, "Story | child's abandoned shoe",
                new Vector3(11.2f, .12f, 22.8f), new Vector3(.16f, .12f, .34f), m["wet"]);
            Box(parent, "Story | open ration tin", new Vector3(-11.4f, .16f, 19.4f),
                new Vector3(.24f, .18f, .24f), m["oxide"], new Vector3(.15f, .2f, .3f));
            Beam(parent, "Story | cut mooring rope", new Vector3(11f, .12f, 32f),
                new Vector3(13.2f, .14f, 33.2f), .035f, m["timber"]);
            Ellipsoid(parent, "Story | cracked fishing float",
                new Vector3(13.3f, .18f, 33.5f), new Vector3(.22f, .19f, .22f), m["red"]);
        }

        static void AddRelayEvidenceAndSignal(Transform parent, Dictionary<string, Material> m)
        {
            // The injured airman objective at (3,73) stays unobstructed. Relay dressing
            // sits on the eastern shoulder and gives the player a readable destination.
            Box(parent, "Relay | weathered footing", new Vector3(13.2f, .16f, 72f),
                new Vector3(4.6f, .28f, 4.2f), m["rock"], Vector3.zero);
            Beam(parent, "Relay | bent antenna mast", new Vector3(14.8f, .3f, 70.5f),
                new Vector3(15.2f, 8.6f, 71.4f), .075f, m["oxide"]);
            Beam(parent, "Relay | mast crossbar", new Vector3(14.2f, 6.5f, 71.2f),
                new Vector3(16.2f, 6.5f, 71.2f), .045f, m["oxide"]);
            Ellipsoid(parent, "Relay | amber signal lens", new Vector3(15.2f, 8.75f, 71.4f),
                new Vector3(.16f, .18f, .16f), m["red"]);
            Box(parent, "Relay | damaged field cabinet", new Vector3(11.8f, .72f, 69.1f),
                new Vector3(.85f, 1.3f, .62f), m["olive"], new Vector3(0, .08f, 0));
            Box(parent, "Story | incomplete evacuation ledger", new Vector3(-12.1f, .12f, 69.5f),
                new Vector3(.48f, .08f, .62f), m["canvas"], new Vector3(.03f, .1f, .25f));
            Box(parent, "Story | blank delivery receipt", new Vector3(-12.1f, .17f, 69.5f),
                new Vector3(.35f, .012f, .46f), m["foam"], new Vector3(.03f, .1f, .25f));
            Box(parent, "Story | three knock marker", new Vector3(-14.2f, .42f, 74f),
                new Vector3(.7f, .48f, .09f), m["oxide"], new Vector3(.04f, .05f, .12f));
            for (int i = 0; i < 3; i++)
                Ellipsoid(parent, "Story | three impact mark " + i,
                    new Vector3(-14.42f + i * .22f, .43f, 73.94f),
                    new Vector3(.045f, .045f, .018f), m["wet"]);
        }

        static void AddTideLine(Transform parent, Dictionary<string, Material> m, System.Random rng)
        {
            // Decorative tide rocks and sea wrack stay outside the central objective and movement lanes.
            for (int i = 0; i < 26; i++)
            {
                float x = -21.5f - (float)rng.NextDouble() * 4.2f;
                float z = -4f + (float)rng.NextDouble() * 68f;
                float s = .35f + (float)rng.NextDouble() * 1.2f;
                Ellipsoid(parent, "Tide | fractured Caspian shale " + i,
                    new Vector3(x, -.1f + s * .2f, z), new Vector3(s, s * .48f, s * .82f),
                    i % 4 == 0 ? m["pale"] : m["rock"]);
            }
            for (int i = 0; i < 8; i++)
            {
                float x = 14f + (float)rng.NextDouble() * 3f;
                float z = 8f + i * 7.5f;
                Beam(parent, "Tide | reed cluster stem " + i,
                    new Vector3(x, .12f, z), new Vector3(x + .2f, .75f + (float)rng.NextDouble() * .4f, z + .15f),
                    .025f, m["canvas"]);
            }
        }

        static Mesh BuildNetMesh()
        {
            const int rows = 9, columns = 15;
            var vertices = new List<Vector3>(rows * columns);
            var triangles = new List<int>((rows - 1) * (columns - 1) * 6);
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                float x = -14.8f + c * .56f;
                float z = 6.8f + r * .38f;
                float y = .55f + Mathf.Sin(c * .42f + r * .31f) * .17f;
                vertices.Add(new Vector3(x, y, z));
                if (r == 0 || c == 0) continue;
                int a = r * columns + c;
                if ((r + c) % 2 == 0)
                {
                    triangles.Add(a - columns - 1); triangles.Add(a - 1); triangles.Add(a);
                    triangles.Add(a - columns - 1); triangles.Add(a); triangles.Add(a - columns);
                }
            }
            var mesh = new Mesh { name = "ShoreLanding_TornFishingNet" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Box(Transform parent, string name, Vector3 position, Vector3 size,
            Material material, Vector3 rotation)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            go.transform.localEulerAngles = rotation;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static void Ellipsoid(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static void Beam(Transform parent, string name, Vector3 a, Vector3 b, float radius, Material material)
        {
            var delta = b - a;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (a + b) * .5f;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            go.transform.localScale = new Vector3(radius * 2f, delta.magnitude * .5f, radius * 2f);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        [MenuItem("DEAD-EARTH/World/Install Shore Landing GLB into Chapter 01")]
        public static void InstallGlbIntoChapter01()
        {
            const string scenePath = "Assets/Scenes/Chapter01.unity";
            if (!System.IO.File.Exists(scenePath))
                throw new System.IO.FileNotFoundException("Chapter 01 scene is missing.", scenePath);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!EditorDestructiveOperationGuard.Confirm(
                "Install or refresh the authored shore-landing GLB instance in Chapter 01 and update the world prefab.",
                scenePath, AssetRoot, GlbSourcePath,
                "Assets/Resources/World/RedBay/RedBay_OpenWorld.prefab"))
                return;

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new InvalidOperationException("Unity could not open Chapter 01.");

            var world = GameObject.Find("RED BAY | 1 km Open World");
            if (!world)
                throw new InvalidOperationException("Build + Install Red Bay into Chapter 01 before installing the authored GLB.");

            var artRoot = world.transform.Find(RootName);
            if (!artRoot)
            {
                Build(world.transform);
                artRoot = world.transform.Find(RootName);
            }
            else
            {
                InstallGeneratedGlb(artRoot);
            }

            const string worldPrefabPath = "Assets/Resources/World/RedBay/RedBay_OpenWorld.prefab";
            PrefabUtility.SaveAsPrefabAsset(world, worldPrefabPath);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Shore Landing GLB installation pass finished. Verify the four 01-01 objective anchors and Android rendering before release.");
        }

        static void InstallGeneratedGlb(Transform artRoot)
        {
            if (!artRoot) throw new ArgumentNullException(nameof(artRoot));

            var existing = artRoot.Find(GlbInstanceName);
            if (existing) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            if (!System.IO.File.Exists(GlbSourcePath))
            {
                Debug.LogWarning(
                    "Authored Shore Landing GLB was not found at " + GlbSourcePath +
                    ". The procedural art pass remains installed. Copy the exported GLB to this path and run " +
                    "DEAD-EARTH/World/Install Shore Landing GLB into Chapter 01.");
                return;
            }

            AssetDatabase.ImportAsset(GlbSourcePath, ImportAssetOptions.ForceUpdate);
            var imported = AssetDatabase.LoadAssetAtPath<GameObject>(GlbSourcePath);
            if (!imported)
            {
                Debug.LogError(
                    "glTFast did not expose a GameObject main asset for " + GlbSourcePath +
                    ". Check the GLB import result in the Project window before retrying.");
                return;
            }

            var instance = PrefabUtility.InstantiatePrefab(imported, artRoot.gameObject.scene) as GameObject;
            if (!instance)
                throw new InvalidOperationException("Unity could not instantiate the imported Shore Landing GLB.");

            instance.name = GlbInstanceName;
            instance.transform.SetParent(artRoot, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            // Reuse the GLB's shared meshes/materials. Enable GPU instancing where possible;
            // keep animated water, flag and canopy nodes out of static batching.
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in renderers)
            {
                if (!renderer) continue;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbes;
                foreach (var material in renderer.sharedMaterials)
                    if (material) material.enableInstancing = true;

                bool animated = renderer.GetComponentInParent<Animator>() ||
                                renderer.GetComponentInParent<Animation>();
                if (!animated)
                {
                    GameObjectUtility.SetStaticEditorFlags(
                        renderer.gameObject,
                        StaticEditorFlags.BatchingStatic |
                        StaticEditorFlags.OccludeeStatic |
                        StaticEditorFlags.OccluderStatic);
                }

                if (renderer.gameObject.name.IndexOf("Caspian tide", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    renderer.gameObject.name.IndexOf("foam", StringComparison.OrdinalIgnoreCase) >= 0)
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            EditorSceneManager.MarkSceneDirty(artRoot.gameObject.scene);
            Debug.Log("Installed authored 01-01 GLB (" + renderers.Length +
                      " renderers). No gameplay colliders, objectives, or AI navigation geometry were added.");
        }

        static void CombineStaticMeshes(Transform root)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var sourceObjects = new HashSet<GameObject>();
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            foreach (var filter in filters)
            {
                if (!filter || !filter.sharedMesh) continue;
                sourceObjects.Add(filter.gameObject);
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!renderer || renderer.sharedMaterials.Length != 1 || !renderer.sharedMaterial) continue;
                if (!groups.TryGetValue(renderer.sharedMaterial, out var list))
                {
                    list = new List<CombineInstance>();
                    groups.Add(renderer.sharedMaterial, list);
                }
                list.Add(new CombineInstance
                {
                    mesh = filter.sharedMesh,
                    transform = root.worldToLocalMatrix * filter.transform.localToWorldMatrix
                });
            }

            foreach (var pair in groups)
            {
                var combined = new Mesh { name = "ShoreLanding | " + pair.Key.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                combined.CombineMeshes(pair.Value.ToArray(), true, true, false);
                string meshPath = AssetRoot + "/ShoreLanding_Combined_" + pair.Key.name.Replace(" ", "_") + ".asset";
                AssetDatabase.DeleteAsset(meshPath);
                AssetDatabase.CreateAsset(combined, meshPath);
                var go = new GameObject("Combined | " + pair.Key.name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = combined;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = pair.Key;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            // Remove only source renderers; keep the newly-created combined batches.
            foreach (var source in sourceObjects)
                if (source) UnityEngine.Object.DestroyImmediate(source);
        }

        static Material CreateMaterial(string name, Color color, float smoothness, float metallic)
        {
            string path = AssetRoot + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
            {
                material.color = color;
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 1f - smoothness);
                EditorUtility.SetDirty(material);
                return material;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            material = new Material(shader) { name = name, color = color, enableInstancing = true };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 1f - smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
