#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Creates an authored Unity TerrainData asset for Red Bay and places a Terrain
    /// with a matching TerrainCollider in the active scene. This is an editor-time
    /// authoring tool; it never creates terrain during mobile gameplay startup.
    /// </summary>
    public static class RedBayTerrainBuilder
    {
        const string Root = "Assets/Resources/World/RedBay";
        const int Resolution = 513;
        const int AlphaResolution = 512;
        const float Width = 360f;
        const float Length = 420f;
        const float Height = 96f;
        const float OriginZ = -60f;

        [MenuItem("DEAD-EARTH/World/Build Red Bay Terrain")]
        public static void Build()
        {
            EnsureFolder("Assets/Resources/World");
            EnsureFolder(Root);
            EnsureFolder(Root + "/Layers");

            var data = new TerrainData
            {
                heightmapResolution = Resolution,
                alphamapResolution = AlphaResolution,
                size = new Vector3(Width, Height, Length)
            };
            data.SetHeights(0, 0, BuildHeights());
            data.terrainLayers = BuildLayers();
            data.SetAlphamaps(0, 0, BuildSplatmap(data));
            data.baseMapResolution = 1024;
            data.SetDetailResolution(512, 16);

            string dataPath = Root + "/RedBay_TerrainData.asset";
            AssetDatabase.DeleteAsset(dataPath);
            AssetDatabase.CreateAsset(data, dataPath);

            var terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = "Red Bay - authored terrain";
            terrainObject.transform.position = new Vector3(-Width * .5f, 0f, OriginZ);
            var terrain = terrainObject.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 8f;
            terrain.basemapDistance = 800f;
            terrain.detailObjectDistance = 0f;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            terrain.allowAutoConnect = false;

            var collider = terrainObject.GetComponent<TerrainCollider>();
            collider.terrainData = data;

            string prefabPath = Root + "/RedBay_Terrain.prefab";
            PrefabUtility.SaveAsPrefabAsset(terrainObject, prefabPath);
            Undo.RegisterCreatedObjectUndo(terrainObject, "Create Red Bay terrain");
            Selection.activeGameObject = terrainObject;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Red Bay Terrain created: 360 x 420 m, 513 heightmap, TerrainCollider, four terrain layers. Review the central flat corridor and bake/update NavMesh before enabling expanded traversal.");
        }

        static float[,] BuildHeights()
        {
            var heights = new float[Resolution, Resolution];
            for (int z = 0; z < Resolution; z++)
            {
                float worldZ = OriginZ + Length * z / (Resolution - 1f);
                for (int x = 0; x < Resolution; x++)
                {
                    float worldX = -Width * .5f + Width * x / (Resolution - 1f);
                    float broad = Mathf.PerlinNoise((worldX + 310f) * .0065f, (worldZ + 80f) * .0065f);
                    float detail = Mathf.PerlinNoise((worldX + 73f) * .028f, (worldZ - 41f) * .028f);
                    float ridgeNoise = Mathf.PerlinNoise((worldX + 90f) * .012f, (worldZ + 11f) * .012f);
                    float east = Mathf.InverseLerp(-38f, 155f, worldX);
                    float height = 1.5f + east * (9f + broad * 54f + detail * 9f + ridgeNoise * 17f);

                    float riverX = 68f + Mathf.Sin(worldZ * .022f) * 17f;
                    float riverDistance = Mathf.Abs(worldX - riverX);
                    float riverCarve = 1f - Mathf.SmoothStep(5f, 28f, riverDistance);
                    height -= riverCarve * 10f;

                    // Preserve a broad, level starter route matching the current authored mission corridor.
                    float corridorX = 1f - Mathf.SmoothStep(17f, 28f, Mathf.Abs(worldX));
                    float corridorZ = Mathf.SmoothStep(-12f, 8f, worldZ) *
                                      (1f - Mathf.SmoothStep(286f, 310f, worldZ));
                    float corridor = corridorX * corridorZ;
                    height = Mathf.Lerp(height, 0.18f, corridor);

                    // A low coastal bench transitions toward the sea-facing western escarpment.
                    float coastal = 1f - Mathf.SmoothStep(-142f, -55f, worldX);
                    height = Mathf.Lerp(height, 2.2f + detail * 1.2f, coastal * .78f);
                    heights[z, x] = Mathf.Clamp01(height / Height);
                }
            }
            return heights;
        }

        static TerrainLayer[] BuildLayers()
        {
            string[] names = { "Pebble_Sand", "Packed_Soil", "Hyrcanian_Grass", "Exposed_Rock" };
            Color[] bases = {
                new Color(.40f, .35f, .27f), new Color(.25f, .22f, .16f),
                new Color(.20f, .27f, .13f), new Color(.34f, .33f, .29f)
            };
            var layers = new TerrainLayer[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string texturePath = Root + "/Layers/" + names[i] + ".png";
                File.WriteAllBytes(texturePath, MakeTile(bases[i], i).EncodeToPNG());
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                var layer = new TerrainLayer
                {
                    diffuseTexture = texture,
                    tileSize = i == 0 ? new Vector2(12f, 12f) : new Vector2(18f, 18f),
                    tileOffset = Vector2.zero
                };
                string layerPath = Root + "/Layers/" + names[i] + ".terrainlayer";
                AssetDatabase.DeleteAsset(layerPath);
                AssetDatabase.CreateAsset(layer, layerPath);
                layers[i] = layer;
            }
            return layers;
        }

        static Texture2D MakeTile(Color baseColor, int seed)
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            texture.name = "Red Bay procedural terrain tile";
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise((x + seed * 31f) * .055f, (y - seed * 17f) * .055f);
                float fine = Mathf.PerlinNoise((x + seed * 7f) * .19f, (y + seed * 13f) * .19f);
                float value = .78f + n * .28f + fine * .12f;
                pixels[y * size + x] = new Color(
                    Mathf.Clamp01(baseColor.r * value),
                    Mathf.Clamp01(baseColor.g * value),
                    Mathf.Clamp01(baseColor.b * value), 1f);
            }
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        static float[,,] BuildSplatmap(TerrainData data)
        {
            var map = new float[AlphaResolution, AlphaResolution, 4];
            for (int z = 0; z < AlphaResolution; z++)
            for (int x = 0; x < AlphaResolution; x++)
            {
                float worldX = -Width * .5f + Width * x / (AlphaResolution - 1f);
                float worldZ = OriginZ + Length * z / (AlphaResolution - 1f);
                float h = data.GetInterpolatedHeight(x / (AlphaResolution - 1f), z / (AlphaResolution - 1f));
                float slope = data.GetSteepness(x / (AlphaResolution - 1f), z / (AlphaResolution - 1f));
                float beach = 1f - Mathf.SmoothStep(-150f, -45f, worldX);
                float road = 1f - Mathf.SmoothStep(14f, 25f, Mathf.Abs(worldX));
                float forest = Mathf.SmoothStep(-5f, 42f, worldX) * (1f - Mathf.SmoothStep(160f, 205f, worldX));
                float rock = Mathf.SmoothStep(28f, 52f, h) * .65f + Mathf.SmoothStep(27f, 48f, slope) * .8f;
                float[] weights = { beach * .88f, road * .9f + .12f, forest * .82f, Mathf.Clamp01(rock) };
                float total = weights[0] + weights[1] + weights[2] + weights[3];
                if (total < .0001f) { weights[2] = 1f; total = 1f; }
                for (int layer = 0; layer < 4; layer++) map[z, x, layer] = weights[layer] / total;
            }
            return map;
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
