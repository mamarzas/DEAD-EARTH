using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DeadEarth.World
{
    // Reader for the unindexed GLB subset written by scripts/atelier/geometry.py.
    // Only bundled assets are supported. A single reflected axis converts to Unity coordinates.
    public sealed class FieldModels : IDisposable
    {
#pragma warning disable CS0649
        [Serializable] class FileData
        {
            public Node[] nodes;
            public MeshData[] meshes;
            public View[] bufferViews;
            public Clip[] animations;
        }
        [Serializable] class Node { public string name; public float[] translation; public int[] children; public int mesh = -1; }
        [Serializable] class MeshData { public Primitive[] primitives; }
        [Serializable] class Primitive { public Attributes attributes; }
        [Serializable] class Attributes { public int POSITION, COLOR_0, NORMAL, TEXCOORD_0; }
        [Serializable] class View { public int byteOffset, byteLength; }
        [Serializable] class Clip { public string name; public Channel[] channels; public Sampler[] samplers; }
        [Serializable] class Channel { public int sampler; public Target target; }
        [Serializable] class Target { public int node; public string path; }
        [Serializable] class Sampler { public int input, output; }
#pragma warning restore CS0649

        readonly GameObject library = new GameObject("Mesh library");
        readonly Dictionary<string, GameObject> templates = new Dictionary<string, GameObject>();
        readonly List<Object> owned = new List<Object>();
        public readonly Material Surface;
        public readonly Material Sand;
        readonly Material stone, alloy;
        readonly HashSet<string> sheetMetal = new HashSet<string>{"AR4","K9","Mast","Rack","Watch","Cabin","Wreck","Flood","Crate","Barrels","Diesel","Medic","Cache","Jammer","Tracker","Radio"};
        readonly HashSet<string> cliffs = new HashSet<string>{"Portal","Rib","Granite","Basalt","Reef","Ridge"};

        public FieldModels()
        {
            library.SetActive(false);
            Surface = new Material(Resources.Load<Shader>("Field")) { enableInstancing = true };
            Surface.SetTexture("_Grain", Resources.Load<Texture2D>("Textures/Weave"));
            owned.Add(Surface);
            Sand=MaterialFor("Tidal");stone=MaterialFor("Basalt");alloy=MaterialFor("Alloy");
        }

        Material MaterialFor(string family)
        {
            var mat = new Material(Surface){name=family};
            string key="Textures/"+family;
            mat.SetTexture("_Grain",Resources.Load<Texture2D>(key));
            mat.SetTexture("_Packed",Resources.Load<Texture2D>(key+"ORM"));
            mat.SetTexture("_SurfaceN",Resources.Load<Texture2D>(key+"N"));
            mat.EnableKeyword("WEATHERED_SURFACE");
            owned.Add(mat);
            return mat;
        }

        public GameObject Spawn(string name, Transform parent = null)
        {
            if (!templates.TryGetValue(name, out var prefab))
            {
                prefab = Read(Resources.Load<TextAsset>("Models/" + name).bytes);
                templates.Add(name, prefab);
            }
            var instance = Object.Instantiate(prefab, parent, false);
            instance.name = name;
            return instance;
        }

        GameObject Read(byte[] bytes)
        {
            int size = BitConverter.ToInt32(bytes, 12);
            var doc = JsonUtility.FromJson<FileData>(System.Text.Encoding.UTF8.GetString(bytes, 20, size));
            string id=doc.nodes[0].name;
            Material material=cliffs.Contains(id)?stone:sheetMetal.Contains(id)?alloy:Surface;
            var nodes = new Transform[doc.nodes.Length];
            float[] Buffer(int i)
            {
                View view = doc.bufferViews[i];
                var values = new float[view.byteLength / sizeof(float)];
                System.Buffer.BlockCopy(bytes, size + 28 + view.byteOffset, values, 0, view.byteLength);
                return values;
            }

            for (int i = 0; i < nodes.Length; i++)
            {
                Node n = doc.nodes[i];
                var go = new GameObject(n.name);
                nodes[i] = go.transform;
                var t = n.translation;
                go.transform.localPosition = new Vector3(-t[0], t[1], t[2]);
                // A missing integer can deserialize as zero in JsonUtility.
                if (n.name == "Mount" || n.name == "Arms" || n.mesh < 0 ||
                    (i == 0 && n.children != null && n.children.Length > 0)) continue;
                Attributes a = doc.meshes[n.mesh].primitives[0].attributes;
                float[] xyz = Buffer(a.POSITION), rgb = Buffer(a.COLOR_0), normals=Buffer(a.NORMAL), coordinates=Buffer(a.TEXCOORD_0);
                var vertices = new Vector3[xyz.Length / 3];
                var colors = new Color[vertices.Length];
                var uv=new Vector2[vertices.Length];
                var directions=new Vector3[vertices.Length];
                var indices = new int[vertices.Length];
                for (int v = 0; v < vertices.Length; v++)
                {
                    int j = v * 3;
                    vertices[v] = new Vector3(-xyz[j], xyz[j+1], xyz[j+2]);
                    colors[v] = new Color(rgb[j], rgb[j+1], rgb[j+2]);
                    directions[v] = new Vector3(-normals[j],normals[j+1],normals[j+2]);
                    uv[v] = new Vector2(coordinates[v*2],coordinates[v*2+1]);
                    indices[v] = vertices.Length - v - 1;
                }
                Mesh mesh = new Mesh { name = n.name, vertices = vertices, colors = colors, triangles = indices };
                mesh.normals=directions;
                mesh.uv=uv;
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                owned.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            for (int i = 0; i < nodes.Length; i++)
                if (doc.nodes[i].children != null)
                    foreach (var child in doc.nodes[i].children) nodes[child].SetParent(nodes[i], false);
            var root = nodes[0].gameObject;
            root.transform.SetParent(library.transform, false);
            if (doc.animations == null || doc.animations.Length == 0) return root;
            var anim = root.AddComponent<Animation>();
            anim.playAutomatically = false;
            foreach (Clip stream in doc.animations)
            {
                var clip = new AnimationClip { name = stream.name, legacy = true };
                clip.wrapMode = Array.IndexOf(new[]{"Fall","Jump","Land","Reload","Use","Hit","Swap"},stream.name)>=0 ? WrapMode.ClampForever : WrapMode.Loop;
                foreach (Channel channel in stream.channels)
                {
                    Sampler sampler = stream.samplers[channel.sampler];
                    float[] times = Buffer(sampler.input), values = Buffer(sampler.output);
                    string path = "";
                    for (var bone = nodes[channel.target.node]; bone != nodes[0]; bone = bone.parent)
                        path = bone.name + (path.Length > 0 ? "/" + path : "");
                    bool pos = channel.target.path == "translation";
                    int axes = pos ? 3 : 4;
                    for (int k = 0; k < axes; k++)
                    {
                        var keys = new Keyframe[times.Length];
                        float sign = (pos ? k == 0 : k == 1 || k == 2) ? -1 : 1;
                        for (int f = 0; f < times.Length; f++) keys[f] = new Keyframe(times[f], values[f*axes+k]*sign);
                        clip.SetCurve(path, typeof(Transform), (pos ? "localPosition." : "localRotation.") + "xyzw"[k], new AnimationCurve(keys));
                    }
                }
                clip.EnsureQuaternionContinuity();
                owned.Add(clip);
                anim.AddClip(clip, stream.name);
            }
            return root;
        }

        public void Dispose()
        {
            Object.Destroy(library);
            foreach (var item in owned) Object.Destroy(item);
        }
    }
}