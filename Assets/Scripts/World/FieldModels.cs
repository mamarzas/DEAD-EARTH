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
        [Serializable] class Attributes { public int POSITION, COLOR_0; }
        [Serializable] class View { public int byteOffset, byteLength; }
        [Serializable] class Clip { public string name; public Channel[] channels; public Sampler[] samplers; }
        [Serializable] class Channel { public int sampler; public Target target; }
        [Serializable] class Target { public int node; public string path; }
        [Serializable] class Sampler { public int input, output; }
#pragma warning restore CS0649

        readonly GameObject library = new GameObject("Mesh library");
        readonly Dictionary<string, GameObject> templates = new Dictionary<string, GameObject>();
        readonly Dictionary<string, Stack<GameObject>> instancePools = new Dictionary<string, Stack<GameObject>>();
        const int MaxPooledInstancesPerModel = 32;
        readonly List<Object> owned = new List<Object>();
        readonly HashSet<string> warnedFallbacks = new HashSet<string>();
        public readonly Material Surface;

        public FieldModels()
        {
            library.SetActive(false);
            Shader shader = Resources.Load<Shader>("Field");
            if (!shader) shader = Shader.Find("DeadEarth/Field");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader) shader = Shader.Find("Hidden/InternalErrorShader");

            if (shader)
            {
                Surface = new Material(shader) { enableInstancing = true };
                Texture2D grain = Resources.Load<Texture2D>("Textures/Weave");
                if (grain) Surface.SetTexture("_Grain", grain);
                owned.Add(Surface);
            }
            else
            {
                Debug.LogError("No compatible shader is available for field models.");
                Surface = null;
            }
        }

        public GameObject Spawn(string name, Transform parent = null)
        {
            if (instancePools.TryGetValue(name, out var pool) && pool.Count > 0)
            {
                GameObject reused = pool.Pop();
                reused.transform.SetParent(parent, false);
                reused.SetActive(true);
                return reused;
            }

            if (!templates.TryGetValue(name, out var prefab))
            {
                // Imported weapon GLBs are converted to native Unity prefabs by glTFast's
                // Editor ScriptedImporter. Keep these out of the legacy custom .bytes reader.
                prefab = Resources.Load<GameObject>("Models/Imported/Weapons/" + name);

                // Additive native character-prefab path. Existing .bytes assets remain untouched.
                if (!prefab)
                    prefab = Resources.Load<GameObject>("Models/Imported/Characters/" + name);

                // Ajax derivatives are optional. If a tier has not been imported yet,
                // fall back to the existing full-detail character rather than a procedural stand-in.
                if (!prefab && name.EndsWith("Low", StringComparison.Ordinal))
                {
                    string baseName = name.Substring(0, name.Length - "Low".Length);
                    prefab = Resources.Load<GameObject>("Models/Imported/Characters/" + baseName + "Mobile");
                    if (!prefab)
                        prefab = Resources.Load<GameObject>("Models/Imported/Characters/" + baseName);
                }

                if (!prefab && name.EndsWith("Medium", StringComparison.Ordinal))
                {
                    string baseName = name.Substring(0, name.Length - "Medium".Length);
                    prefab = Resources.Load<GameObject>("Models/Imported/Characters/" + baseName);
                }

                // Reuse the full-detail character on mobile until a separately approved derivative exists.
                if (!prefab && name.EndsWith("Mobile", StringComparison.Ordinal))
                    prefab = Resources.Load<GameObject>("Models/Imported/Characters/" +
                        name.Substring(0, name.Length - "Mobile".Length));

                // Preserve the original lightweight .bytes pipeline for all existing world assets.
                if (!prefab)
                {
                    TextAsset source = Resources.Load<TextAsset>("Models/" + name);
                    if (source)
                    {
                        try { prefab = Read(source.bytes); }
                        catch (System.Exception exception)
                        {
                            Debug.LogWarning("Model payload '" + name +
                                "' could not be decoded; using a safe procedural stand-in. " + exception.Message);
                        }
                    }
                }

                if (!prefab)
                {
                    if (warnedFallbacks.Add(name))
                        Debug.LogWarning("Model payload 'Resources/Models/" + name +
                            ".bytes' is missing. A procedural stand-in is being used until the original asset is restored.");
                    prefab = CreateFallback(name);
                }

                templates.Add(name, prefab);
            }
            var instance = Object.Instantiate(prefab, parent, false);
            instance.name = name;
            return instance;
        }

        public void Despawn(GameObject instance)
        {
            if (!instance) return;
            string key = instance.name;
            instance.SetActive(false);
            instance.transform.SetParent(library.transform, false);

            if (!instancePools.TryGetValue(key, out var pool))
            {
                pool = new Stack<GameObject>();
                instancePools.Add(key, pool);
            }

            if (pool.Count >= MaxPooledInstancesPerModel)
            {
                Object.Destroy(instance);
                return;
            }

            pool.Push(instance);
        }

        private GameObject CreateFallback(string name)
        {
            string key = name.EndsWith("Mobile", System.StringComparison.Ordinal)
                ? name.Substring(0, name.Length - "Mobile".Length)
                : name;
            bool character = key == "Ajax" || key == "Airman" || key == "Eldraski" ||
                key == "Sentry" || key == "Warden" || key == "Blaze" || key == "Crow" ||
                key == "Cypher" || key == "Marlowe" || key == "Medix" || key == "Shadow";

            GameObject root = new GameObject(name);
            if (character)
            {
                root.AddComponent<Animation>();

                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Fallback body";
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.93f, 0f);
                body.transform.localScale = new Vector3(0.58f, 0.92f, 0.42f);
                RemovePrimitiveCollider(body);

                GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.name = "Fallback head";
                head.transform.SetParent(root.transform, false);
                head.transform.localPosition = new Vector3(0f, 1.92f, 0f);
                head.transform.localScale = Vector3.one * 0.34f;
                RemovePrimitiveCollider(head);

                Transform hips = CreateChild(root.transform, "Hips");
                Transform spine = CreateChild(hips, "Spine");
                Transform arms = CreateChild(spine, "Arms");
                Transform mount = CreateChild(arms, "Mount");
                mount.localPosition = new Vector3(0.2f, 1.35f, 0.3f);
            }
            else
            {
                PrimitiveType shape = key == "Palm" ? PrimitiveType.Cylinder :
                    key == "Flare" ? PrimitiveType.Capsule :
                    key == "Debris" || key == "Basalt" ? PrimitiveType.Sphere :
                    PrimitiveType.Cube;

                GameObject meshObject = GameObject.CreatePrimitive(shape);
                meshObject.name = name + " stand-in";
                meshObject.transform.SetParent(root.transform, false);
                if (key == "AR4")
                    meshObject.transform.localScale = new Vector3(0.14f, 0.12f, 0.72f);
                else if (key == "K9")
                    meshObject.transform.localScale = new Vector3(0.13f, 0.13f, 0.36f);
                else if (key == "Palm")
                    meshObject.transform.localScale = new Vector3(0.42f, 1.7f, 0.42f);
                else if (key == "Wreck")
                    meshObject.transform.localScale = new Vector3(1.8f, 0.55f, 1.15f);
                else if (key == "Debris" || key == "Basalt")
                    meshObject.transform.localScale = Vector3.one * 0.8f;
                else
                    meshObject.transform.localScale = Vector3.one * 0.9f;
                RemovePrimitiveCollider(meshObject);
            }

            if (Surface)
            {
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.sharedMaterial = Surface;
            }

            root.transform.SetParent(library.transform, false);
            return root;
        }

        private static Transform CreateChild(Transform parent, string name)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static void RemovePrimitiveCollider(GameObject instance)
        {
            Collider collider = instance.GetComponent<Collider>();
            if (collider) Object.Destroy(collider);
        }

        GameObject Read(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 20)
                throw new System.InvalidOperationException("Model payload is empty or truncated.");

            int size = BitConverter.ToInt32(bytes, 12);
            if (size <= 0 || size > bytes.Length - 20)
                throw new System.InvalidOperationException("Model payload contains an invalid JSON block length.");

            var doc = JsonUtility.FromJson<FileData>(System.Text.Encoding.UTF8.GetString(bytes, 20, size));
            if (doc == null || doc.nodes == null || doc.nodes.Length == 0)
                throw new System.InvalidOperationException("Model payload has no node hierarchy.");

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
                if (t == null || t.Length < 3) t = new float[3];
                go.transform.localPosition = new Vector3(-t[0], t[1], t[2]);
                // A missing integer can deserialize as zero in JsonUtility.
                if (n.name == "Mount" || n.name == "Arms" || n.mesh < 0 ||
                    (i == 0 && n.children != null && n.children.Length > 0)) continue;
                Attributes a = doc.meshes[n.mesh].primitives[0].attributes;
                float[] xyz = Buffer(a.POSITION), rgb = Buffer(a.COLOR_0);
                var vertices = new Vector3[xyz.Length / 3];
                var colors = new Color[vertices.Length];
                var indices = new int[vertices.Length];
                for (int v = 0; v < vertices.Length; v++)
                {
                    int j = v * 3;
                    vertices[v] = new Vector3(-xyz[j], xyz[j+1], xyz[j+2]);
                    colors[v] = new Color(rgb[j], rgb[j+1], rgb[j+2]);
                    indices[v] = vertices.Length - v - 1;
                }
                Mesh mesh = new Mesh { name = n.name, vertices = vertices, colors = colors, triangles = indices };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                owned.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = Surface;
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
                clip.wrapMode = stream.name == "Fall" ? WrapMode.ClampForever : WrapMode.Loop;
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