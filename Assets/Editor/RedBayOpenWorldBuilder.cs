#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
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
        const int TreeCount = 1450;

        static readonly string[] LayerNames =
            { "Caspian_Pebble", "Wet_Sand", "Forest_Soil", "Hyrcanian_Grass", "Exposed_Limestone" };
        static readonly Color[] LayerColors =
        {
            new Color(.36f,.32f,.25f), new Color(.48f,.40f,.28f),
            new Color(.22f,.19f,.13f), new Color(.20f,.27f,.13f), new Color(.34f,.34f,.31f)
        };

        [MenuItem("DEAD-EARTH/World/Assemble Red Bay Open World (1 km)")]
        public static void Build()
        {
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
            terrain.treeDistance = 560f;
            terrain.treeBillboardDistance = 150f;
            terrain.treeCrossFadeLength = 35f;
            terrain.treeMaximumFullLODCount = 180;
            terrain.detailObjectDistance = 0f;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            terrain.allowAutoConnect = false;

            var collider = terrainObject.GetComponent<TerrainCollider>();
            collider.terrainData = data;

            AddTerrainTrees(data, terrain);
            AddWaterAndRoutes(root.transform, data);
            AddLandmarks(root.transform, data);

            Mesh navMeshSource = BuildNavigationSource(data);
            string navMeshSourcePath = Root + "/RedBay_NavMeshSource.asset";
            AssetDatabase.DeleteAsset(navMeshSourcePath);
            AssetDatabase.CreateAsset(navMeshSource, navMeshSourcePath);
            NavMeshData navData = BakeNavMesh(data, navMeshSource);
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

            Debug.Log("RED BAY assembled: 1,024 x 1,024 m Terrain, 1,450 broadleaf tree instances, five terrain layers, four landmark zones, water, route network and baked NavMesh. Inspect scene placement, collision and mobile performance before release.");
        }

        static float[,] BuildHeights()
        {
            var heights = new float[HeightResolution, HeightResolution];
            for (int z = 0; z < HeightResolution; z++)
            {
                float wz = OriginZ + Length * z / (HeightResolution - 1f);
                for (int x = 0; x < HeightResolution; x++)
                {
                    float wx = OriginX + Width * x / (HeightResolution - 1f);
                    float broad = Noise(wx, wz, .0028f, 130f);
                    float detail = Noise(wx, wz, .012f, 17f);
                    float ridge = Noise(wx, wz, .0065f, 73f);
                    float east = Mathf.SmoothStep(-95f, 410f, wx);
                    float h = 3.5f + east * (8f + broad * 86f + detail * 16f + ridge * 42f);

                    // A broad river valley cuts through the eastern forest foothills.
                    float riverX = 82f + Mathf.Sin(wz * .008f) * 55f + Mathf.Sin(wz * .021f) * 13f;
                    float riverDistance = Mathf.Abs(wx - riverX);
                    h -= (1f - Mathf.SmoothStep(9f, 62f, riverDistance)) * 18f;

                    // Western lowland opens toward the Caspian shore.
                    float coast = 1f - Mathf.SmoothStep(-430f, -300f, wx);
                    h = Mathf.Lerp(h, 2.2f + detail * 1.8f, coast * .92f);

                    // Authored route network. The original Chapter 01 corridor remains level.
                    float route = Mathf.Max(
                        RouteInfluence(wx, wz, new Vector2(0f, -15f), new Vector2(0f, 288f), 19f),
                        RouteInfluence(wx, wz, new Vector2(0f, 250f), new Vector2(-155f, 355f), 15f));
                    route = Mathf.Max(route, RouteInfluence(wx, wz, new Vector2(-155f, 355f), new Vector2(-350f, 150f), 14f));
                    route = Mathf.Max(route, RouteInfluence(wx, wz, new Vector2(0f, 288f), new Vector2(115f, 465f), 16f));
                    route = Mathf.Max(route, RouteInfluence(wx, wz, new Vector2(115f, 465f), new Vector2(290f, 670f), 13f));
                    route = Mathf.Max(route, RouteInfluence(wx, wz, new Vector2(290f, 670f), new Vector2(365f, 825f), 12f));
                    float routeHeight = Mathf.Lerp(4.0f, 30f, Mathf.InverseLerp(288f, 825f, wz));
                    h = Mathf.Lerp(h, routeHeight, route);

                    // Carve a lower marsh crossing at the river and a ridge saddle.
                    float saddle = RouteInfluence(wx, wz, new Vector2(290f, 670f), new Vector2(365f, 825f), 28f);
                    h = Mathf.Lerp(h, Mathf.Min(h, routeHeight + 1.5f), saddle * .45f);
                    heights[z, x] = Mathf.Clamp01(h / Height);
                }
            }
            return heights;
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

        static TerrainLayer[] BuildLayers()
        {
            var result = new TerrainLayer[LayerNames.Length];
            for (int i = 0; i < LayerNames.Length; i++)
            {
                string texturePath = Layers + "/" + LayerNames[i] + ".png";
                File.WriteAllBytes(texturePath, MakeTile(LayerColors[i], i).EncodeToPNG());
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                var layer = new TerrainLayer
                {
                    diffuseTexture = texture,
                    tileSize = i < 2 ? new Vector2(14f, 14f) : new Vector2(24f, 24f),
                    tileOffset = Vector2.zero
                };
                string layerPath = Layers + "/" + LayerNames[i] + ".terrainlayer";
                AssetDatabase.DeleteAsset(layerPath);
                AssetDatabase.CreateAsset(layer, layerPath);
                result[i] = layer;
            }
            return result;
        }

        static Texture2D MakeTile(Color baseColor, int seed)
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Noise(x, y, .045f, seed * 31f);
                float fine = Noise(x, y, .17f, seed * 13f);
                float grain = .76f + n * .30f + fine * .12f;
                pixels[y * size + x] = new Color(
                    Mathf.Clamp01(baseColor.r * grain),
                    Mathf.Clamp01(baseColor.g * grain),
                    Mathf.Clamp01(baseColor.b * grain), 1f);
            }
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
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
                float beach = 1f - Mathf.SmoothStep(-420f, -285f, wx);
                float wet = beach * (1f - Mathf.SmoothStep(2f, 11f, h));
                float forest = Mathf.SmoothStep(-20f, 65f, wx) * (1f - Mathf.SmoothStep(390f, 470f, wx));
                float grass = Mathf.SmoothStep(18f, 52f, h) * (1f - Mathf.SmoothStep(105f, 145f, slope));
                float rock = Mathf.SmoothStep(92f, 150f, h) * .8f + Mathf.SmoothStep(30f, 52f, slope);
                float w0 = beach * .57f;
                float w1 = wet * .95f + .035f;
                float w2 = forest * .72f;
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
            GameObject treePrefab = CreateTreePrefab();
            data.treePrototypes = new[] { new TreePrototype { prefab = treePrefab, bendFactor = .12f } };
            var trees = new List<TreeInstance>(TreeCount);
            var random = new System.Random(481516);
            int attempts = 0;
            while (trees.Count < TreeCount && attempts < TreeCount * 8)
            {
                attempts++;
                float u = (float)random.NextDouble();
                float v = (float)random.NextDouble();
                float wx = OriginX + u * Width;
                float wz = OriginZ + v * Length;
                if (wx < -35f || wx > 430f || wz < 30f) continue;
                float density = Noise(wx, wz, .003f, 91f);
                if (density < .29f) continue;
                if (Mathf.Abs(wx - (82f + Mathf.Sin(wz * .008f) * 55f)) < 34f) continue;
                if (RouteInfluence(wx, wz, new Vector2(0f, -15f), new Vector2(0f, 288f), 25f) > .05f) continue;
                float normalizedY = data.GetInterpolatedHeight(u, v) / Height;
                float scale = Mathf.Lerp(.78f, 1.38f, (float)random.NextDouble());
                trees.Add(new TreeInstance
                {
                    position = new Vector3(u, normalizedY, v),
                    prototypeIndex = 0,
                    widthScale = scale,
                    heightScale = scale * Mathf.Lerp(.86f, 1.24f, (float)random.NextDouble()),
                    color = Color.white,
                    lightmapColor = Color.white
                });
            }
            data.SetTreeInstances(trees.ToArray(), true);
            terrain.Flush();
            if (trees.Count < TreeCount)
                Debug.LogWarning("Red Bay vegetation placement reached " + trees.Count + "/" + TreeCount + " trees.");
        }

        static GameObject CreateTreePrefab()
        {
            string path = Vegetation + "/SM_Hyrcanian_Broadleaf_Tree.prefab";
            AssetDatabase.DeleteAsset(path);
            Material bark = CreateMaterial("Bark", new Color(.20f,.13f,.075f), .02f);
            Material leaves = CreateMaterial("Broadleaf Canopy", new Color(.12f,.22f,.075f), .02f);
            var root = new GameObject("SM_Hyrcanian_Broadleaf_Tree");
            AddPrimitive(root.transform, PrimitiveType.Cylinder, "Trunk", new Vector3(0f, 2.1f, 0f),
                new Vector3(.20f, 2.1f, .20f), bark);
            AddPrimitive(root.transform, PrimitiveType.Sphere, "Main crown", new Vector3(0f, 4.4f, 0f),
                new Vector3(3.0f, 2.25f, 2.7f), leaves);
            AddPrimitive(root.transform, PrimitiveType.Sphere, "Crown lobe A", new Vector3(-1.0f, 4.0f, .7f),
                new Vector3(1.9f, 1.65f, 1.9f), leaves);
            AddPrimitive(root.transform, PrimitiveType.Sphere, "Crown lobe B", new Vector3(1.0f, 4.2f, -.6f),
                new Vector3(2.0f, 1.7f, 1.8f), leaves);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static void AddWaterAndRoutes(Transform root, TerrainData data)
        {
            Material water = CreateMaterial("Caspian Water", new Color(.025f,.12f,.16f), .58f);
            var sea = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sea.name = "Caspian Sea | western water shelf";
            sea.transform.SetParent(root, false);
            sea.transform.localPosition = new Vector3(-490f, 1.75f, 440f);
            sea.transform.localScale = new Vector3(420f, .3f, 1050f);
            sea.GetComponent<MeshRenderer>().sharedMaterial = water;
            sea.GetComponent<Collider>().enabled = false;

            Material road = CreateMaterial("Packed Forest Track", new Color(.25f,.22f,.16f), .01f);
            CreateTrail(root, data, road, new Vector2(0f, -15f), new Vector2(0f, 288f), 7f);
            CreateTrail(root, data, road, new Vector2(0f, 250f), new Vector2(-155f, 355f), 5f);
            CreateTrail(root, data, road, new Vector2(-155f, 355f), new Vector2(-350f, 150f), 4.5f);
            CreateTrail(root, data, road, new Vector2(0f, 288f), new Vector2(115f, 465f), 5f);
            CreateTrail(root, data, road, new Vector2(115f, 465f), new Vector2(290f, 670f), 4f);
            CreateTrail(root, data, road, new Vector2(290f, 670f), new Vector2(365f, 825f), 3.5f);
        }

        static void CreateTrail(Transform root, TerrainData data, Material material, Vector2 a, Vector2 b, float width)
        {
            const int steps = 80;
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
            var mesh = new Mesh { name = "Red Bay | packed earth trail" };
            mesh.vertices = vertices; mesh.triangles = triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Trail | " + a + " to " + b);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
        }

        static void AddLandmarks(Transform root, TerrainData data)
        {
            Material concrete = CreateMaterial("Salt Stained Concrete", new Color(.31f,.33f,.31f), .12f);
            Material rust = CreateMaterial("Oxidized Steel", new Color(.19f,.13f,.09f), .62f);
            Material timber = CreateMaterial("Weathered Timber", new Color(.31f,.22f,.13f), .02f);
            Material warning = CreateMaterial("Faded Signal Paint", new Color(.48f,.34f,.12f), .08f);

            // 1. Fisherman's cove: stilt huts, jetty, net racks and beached boats.
            Vector3 cove = TerrainPoint(data, -350f, 150f);
            var village = new GameObject("POI 01 | Fisherman's Cove");
            village.transform.SetParent(root, false);
            village.transform.localPosition = cove;
            BuildHut(village.transform, new Vector3(0,0,0), timber, rust);
            BuildHut(village.transform, new Vector3(16,0,12), timber, rust);
            BuildHut(village.transform, new Vector3(-19,0,18), timber, rust);
            AddBox(village.transform, "Jetty", new Vector3(-30,1.1f,5), new Vector3(42,1.2f,5), timber);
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
            AddBox(bridge.transform, "Broken span", new Vector3(17,1.5f,3), new Vector3(8,.8f,7), rust);
            AddBox(bridge.transform, "Guard rail A", new Vector3(0,3.0f,-4), new Vector3(24,.45f,.45f), rust);
            AddBox(bridge.transform, "Guard rail B", new Vector3(0,3.0f,4), new Vector3(24,.45f,.45f), rust);
            AddCylinder(bridge.transform, "Culvert pipe", new Vector3(-10,.2f,0), new Vector3(2.2f,4f,2.2f), rust);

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
            AddBox(ship.transform, "Broken hull", Vector3.up * 1.2f, new Vector3(30,2.4f,8), rust);
            AddBox(ship.transform, "Raised bow", new Vector3(-12,3.2f,0), new Vector3(7,4f,8), concrete);
            AddBox(ship.transform, "Cargo container", new Vector3(7,2.1f,2), new Vector3(8,4.2f,5), warning);
            AddCylinder(ship.transform, "Mast", new Vector3(0,7,-2), new Vector3(.25f,5f,.25f), rust);
        }

        static void BuildHut(Transform parent, Vector3 position, Material timber, Material roof)
        {
            var hut = new GameObject("Stilt fishing hut");
            hut.transform.SetParent(parent, false);
            hut.transform.localPosition = position;
            AddBox(hut.transform, "Raised floor", new Vector3(0,2.2f,0), new Vector3(9,.5f,7), timber);
            AddBox(hut.transform, "Hut body", new Vector3(0,4.3f,0), new Vector3(8,4f,6), timber);
            AddBox(hut.transform, "Roof", new Vector3(0,6.6f,0), new Vector3(9,.8f,7), roof);
            for (int x=-1; x<=1; x+=2)
            for (int z=-1; z<=1; z+=2)
                AddBox(hut.transform, "Stilt", new Vector3(x*3.2f,1.1f,z*2.2f), new Vector3(.35f,2.2f,.35f), roof);
        }

        static Vector3 TerrainPoint(TerrainData data, float x, float z)
        {
            float u = Mathf.InverseLerp(OriginX, OriginX + Width, x);
            float v = Mathf.InverseLerp(OriginZ, OriginZ + Length, z);
            return new Vector3(x, TerrainY + data.GetInterpolatedHeight(u, v), z);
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

        static Mesh BuildNavigationSource(TerrainData data)
        {
            const int stride = 4;
            int side = (HeightResolution - 1) / stride + 1;
            var vertices = new Vector3[side * side];
            var triangles = new int[(side - 1) * (side - 1) * 6];
            int t = 0;
            for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                float u = x * stride / (HeightResolution - 1f);
                float v = z * stride / (HeightResolution - 1f);
                vertices[z * side + x] = new Vector3(u * Width, data.GetInterpolatedHeight(u, v), v * Length);
                if (x == 0 || z == 0) continue;
                int i = z * side + x;
                triangles[t++] = i - side - 1; triangles[t++] = i - 1; triangles[t++] = i;
                triangles[t++] = i; triangles[t++] = i - side; triangles[t++] = i - side - 1;
            }
            var mesh = new Mesh { name = "Red Bay | coarse navigation terrain" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static NavMeshData BakeNavMesh(TerrainData terrain, Mesh sourceMesh)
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
