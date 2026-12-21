using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadEarth.World
{
    /// <summary>
    /// Lightweight, non-colliding Caspian coastal vista around the existing Red Bay
    /// gameplay corridor. All geometry is deterministic and combined into a few meshes.
    /// The authored Landing.json route, mission targets and NavMesh remain authoritative.
    /// </summary>
    internal static class RedBayVista
    {
        static readonly Color SeaDeep = new Color(.035f, .105f, .145f);
        static readonly Color SeaShallow = new Color(.10f, .22f, .24f);
        static readonly Color RockDark = new Color(.16f, .19f, .17f);
        static readonly Color RockLight = new Color(.31f, .32f, .27f);
        static readonly Color ForestDark = new Color(.035f, .095f, .055f);
        static readonly Color ForestLight = new Color(.13f, .19f, .085f);
        static readonly Color MountainFar = new Color(.23f, .29f, .29f);

        sealed class MeshData
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Color> colors = new List<Color>();
            public readonly List<int> triangles = new List<int>();

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                colors.Add(color); colors.Add(color); colors.Add(color);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0, true);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        public static List<Mesh> Build(Transform parent, Material material)
        {
            var owned = new List<Mesh>(4);
            if (!parent || !material) return owned;

            MeshData coast = new MeshData();
            BuildCoastalRidge(coast);
            owned.Add(Attach(parent, material, coast.Build("Red Bay - Caspian coastal escarpment")));

            MeshData hills = new MeshData();
            BuildForestHills(hills);
            owned.Add(Attach(parent, material, hills.Build("Red Bay - Hyrcanian mountain backdrop")));

            MeshData trees = new MeshData();
            BuildTreeLine(trees);
            owned.Add(Attach(parent, material, trees.Build("Red Bay - distant Hyrcanian canopy")));

            MeshData water = new MeshData();
            BuildSea(water);
            BuildRiver(water);
            owned.Add(Attach(parent, material, water.Build("Red Bay - Caspian water and ravine river")));

            return owned;
        }

        static Mesh Attach(Transform parent, Material material, Mesh mesh)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return mesh;
        }

        static float Noise(float x, float z, float scale, float seed)
        {
            return Mathf.PerlinNoise((x + seed) * scale, (z - seed) * scale);
        }

        static void BuildCoastalRidge(MeshData mesh)
        {
            const int rows = 90, cols = 12;
            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? -1f : 1f;
                for (int zIndex = 0; zIndex <= rows; zIndex++)
                {
                    float z = -36f + zIndex * 4.1f;
                    float coastX = side == 0
                        ? -18f - 4f * Mathf.Sin(z * .035f) - 2f * Noise(0, z, .045f, 4)
                        : 18f + 3f * Mathf.Sin(z * .027f + 1f);
                    for (int xIndex = 0; xIndex <= cols; xIndex++)
                    {
                        float t = xIndex / (float)cols;
                        float distance = t * (side == 0 ? 46f : 66f);
                        float x = coastX + sign * distance;
                        float n = Noise(x, z, .032f, 12f);
                        float ridge = side == 0
                            ? 1.8f + t * (7f + n * 18f)
                            : 2f + t * (13f + n * 26f);
                        if (side == 1) ridge += Mathf.Max(0, Noise(x, z, .012f, 51f) - .42f) * 55f;
                        float y = ridge + Mathf.Sin(z * .018f + t * 5f) * (1f + t * 3f);
                        if (zIndex == 0 || xIndex == 0) continue;

                        Vector3 a = RidgePoint(side, zIndex - 1, xIndex - 1, rows, cols);
                        Vector3 b = RidgePoint(side, zIndex, xIndex - 1, rows, cols);
                        Vector3 c = new Vector3(x, y, z);
                        Vector3 d = RidgePoint(side, zIndex - 1, xIndex, rows, cols);
                        Color color = Color.Lerp(RockDark, RockLight, n * .7f + t * .2f);
                        if (side == 1) color = Color.Lerp(ForestDark, ForestLight, n * .75f);
                        if (side == 0)
                        {
                            mesh.Triangle(a, c, b, color);
                            mesh.Triangle(a, d, c, color);
                        }
                        else
                        {
                            mesh.Triangle(a, b, c, color);
                            mesh.Triangle(a, c, d, color);
                        }
                    }
                }
            }
        }

        static Vector3 RidgePoint(int side, int row, int col, int rows, int cols)
        {
            float z = -36f + row * 4.1f;
            float t = col / (float)cols;
            float sign = side == 0 ? -1f : 1f;
            float coastX = side == 0
                ? -18f - 4f * Mathf.Sin(z * .035f) - 2f * Noise(0, z, .045f, 4)
                : 18f + 3f * Mathf.Sin(z * .027f + 1f);
            float x = coastX + sign * t * (side == 0 ? 46f : 66f);
            float n = Noise(x, z, .032f, 12f);
            float y = side == 0
                ? 1.8f + t * (7f + n * 18f)
                : 2f + t * (13f + n * 26f) + Mathf.Max(0, Noise(x, z, .012f, 51f) - .42f) * 55f;
            return new Vector3(x, y + Mathf.Sin(z * .018f + t * 5f) * (1f + t * 3f), z);
        }

        static void BuildForestHills(MeshData mesh)
        {
            const int rows = 96, cols = 48;
            for (int zIndex = 1; zIndex <= rows; zIndex++)
            {
                float z0 = -60f + (zIndex - 1) * 4.5f;
                float z1 = -60f + zIndex * 4.5f;
                for (int xIndex = 1; xIndex <= cols; xIndex++)
                {
                    float x0 = 78f + (xIndex - 1) * 5.2f;
                    float x1 = 78f + xIndex * 5.2f;
                    Vector3 a = HillPoint(x0, z0);
                    Vector3 b = HillPoint(x0, z1);
                    Vector3 c = HillPoint(x1, z1);
                    Vector3 d = HillPoint(x1, z0);
                    float n = Noise((x0 + x1) * .5f, (z0 + z1) * .5f, .026f, 91f);
                    Color color = Color.Lerp(ForestDark, new Color(.19f,.24f,.13f), n);
                    mesh.Triangle(a, b, c, color);
                    mesh.Triangle(a, c, d, color);
                }
            }

            // Three distant ridge crests create atmospheric depth without a skybox dependency.
            for (int ridge = 0; ridge < 3; ridge++)
            {
                float xBase = 250f + ridge * 42f;
                for (int i = 0; i < 80; i++)
                {
                    float z0 = -90f + i * 5.4f;
                    float z1 = z0 + 5.4f;
                    float y0 = 58f + ridge * 18f + Noise(xBase, z0, .018f, ridge * 23f) * 55f;
                    float y1 = 58f + ridge * 18f + Noise(xBase, z1, .018f, ridge * 23f) * 55f;
                    mesh.Triangle(new Vector3(xBase, 0, z0), new Vector3(xBase, y0, z0),
                        new Vector3(xBase + 48, y1, z1), MountainFar);
                    mesh.Triangle(new Vector3(xBase, 0, z0), new Vector3(xBase + 48, y1, z1),
                        new Vector3(xBase + 48, 0, z1), MountainFar * .86f);
                }
            }
        }

        static Vector3 HillPoint(float x, float z)
        {
            float broad = Noise(x, z, .0065f, 33f);
            float detail = Noise(x, z, .028f, 17f);
            float valley = Mathf.Abs(x - (60f + 13f * Mathf.Sin(z * .014f)));
            float y = 8f + broad * 54f + detail * 12f - Mathf.Max(0, 30f - valley) * .52f;
            return new Vector3(x, y, z);
        }

        static void BuildTreeLine(MeshData mesh)
        {
            // Deterministic clustered canopy, merged into one mesh to avoid hundreds of renderers.
            for (int i = 0; i < 240; i++)
            {
                float u = Noise(i * 1.73f, i * .37f, .19f, 8f);
                float v = Noise(i * .61f, i * 2.11f, .17f, 42f);
                float x = 26f + u * 112f;
                float z = -42f + v * 395f;
                float ground = HillPoint(x, z).y + .8f;
                float height = 5.5f + Noise(x, z, .12f, 4f) * 8f;
                float radius = .8f + Noise(x, z, .15f, 19f) * 1.5f;
                AddTree(mesh, new Vector3(x, ground, z), height, radius, i);
            }
        }

        static void AddTree(MeshData mesh, Vector3 origin, float height, float radius, int seed)
        {
            const int sides = 6;
            float lean = Noise(seed, 4, .11f, 12f) * .45f - .22f;
            Vector3 top = origin + new Vector3(lean, height, .1f);
            float trunk = radius * .12f;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p0 = origin + new Vector3(Mathf.Cos(a0) * trunk, .2f, Mathf.Sin(a0) * trunk);
                Vector3 p1 = origin + new Vector3(Mathf.Cos(a1) * trunk, .2f, Mathf.Sin(a1) * trunk);
                mesh.Triangle(p0, top, p1, new Color(.18f,.12f,.075f));
            }

            // Hyrcanian references are humid temperate broadleaf forests, not pine plantations:
            // use rounded, irregular crowns with overlapping lobes instead of pointed cones.
            Vector3 crown = origin + new Vector3(lean, height * .63f, .05f);
            Color leaf = Color.Lerp(ForestDark, ForestLight, Noise(seed, 11, .13f, 5f));
            AddBroadleafCrown(mesh, crown, radius * 1.08f, height * .36f, leaf, seed);
            for (int lobe = 0; lobe < 3; lobe++)
            {
                float angle = lobe * Mathf.PI * 2f / 3f + Noise(seed, lobe, .2f, 8f);
                Vector3 offset = new Vector3(Mathf.Cos(angle), .12f, Mathf.Sin(angle)) * radius * .48f;
                AddBroadleafCrown(mesh, crown + offset, radius * .66f, height * .25f,
                    Color.Lerp(leaf, ForestLight, .12f + lobe * .04f), seed + lobe + 1);
            }
        }

        static void AddBroadleafCrown(MeshData mesh, Vector3 center, float radius,
            float height, Color color, int seed)
        {
            const int sides = 8;
            Vector3 top = center + Vector3.up * height;
            Vector3 bottom = center - Vector3.up * (height * .72f);
            Vector3[] ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                float variation = .82f + Noise(seed + i * 7, seed - i * 3, .17f, 9f) * .36f;
                ring[i] = center + new Vector3(Mathf.Cos(angle) * radius * variation,
                    (Noise(seed, i, .12f, 2f) - .5f) * height * .18f,
                    Mathf.Sin(angle) * radius * variation);
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Color facet = Color.Lerp(color, ForestLight, (i % 3) * .055f);
                // Winding faces away from the crown centre so the low-poly canopy is visible outside.
                mesh.Triangle(ring[i], top, ring[next], facet);
                mesh.Triangle(ring[i], ring[next], bottom, facet * .92f);
            }
        }

        static void BuildSea(MeshData mesh)
        {
            Vector3 a = new Vector3(-330f, -1.3f, -90f);
            Vector3 b = new Vector3(-16f, -1.3f, -90f);
            Vector3 c = new Vector3(-16f, -1.3f, 390f);
            Vector3 d = new Vector3(-330f, -1.3f, 390f);
            mesh.Triangle(a, c, b, SeaShallow);
            mesh.Triangle(a, d, c, SeaDeep);
        }

        static void BuildRiver(MeshData mesh)
        {
            const int segments = 72;
            for (int i = 0; i < segments; i++)
            {
                float z0 = -15f + i * 5f;
                float z1 = z0 + 5f;
                float x0 = 61f + Mathf.Sin(z0 * .022f) * 17f;
                float x1 = 61f + Mathf.Sin(z1 * .022f) * 17f;
                Vector3 a = new Vector3(x0 - 4f, 1.4f, z0);
                Vector3 b = new Vector3(x0 + 4f, 1.4f, z0);
                Vector3 c = new Vector3(x1 + 4f, 1.4f, z1);
                Vector3 d = new Vector3(x1 - 4f, 1.4f, z1);
                mesh.Triangle(a, c, b, SeaShallow);
                mesh.Triangle(a, d, c, SeaDeep);
            }
        }
    }
}
