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
        readonly HashSet<string> warnedQualityFallbacks = new HashSet<string>();
        static readonly string[] OptionalQualitySuffixes = { "Mobile", "Low", "Medium" };
        bool disposed;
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
            if (disposed)
                throw new System.ObjectDisposedException(nameof(FieldModels),
                    "A disposed field-model library cannot create new instances.");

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
                // Quality suffixes are optional: use an exact derivative when present, otherwise
                // resolve the canonical full-detail payload instead of silently substituting a cube
                // or capsule. This is especially important for future actor families that do not
                // yet have a separately approved Mobile/Low/Medium derivative.
                if (!prefab)
                {
                    string resolvedPayloadName;
                    TextAsset source = LoadLegacyModelPayload(name, out resolvedPayloadName);
                    if (source)
                    {
                        if (!string.Equals(resolvedPayloadName, name, StringComparison.Ordinal) &&
                            warnedQualityFallbacks.Add(name))
                        {
                            Debug.Log("[FieldModels] Optional quality payload '" + name +
                                "' is not bundled. Using canonical full-detail payload '" +
                                resolvedPayloadName + "' to preserve the authored character/object.");
                        }

                        try { prefab = Read(source.bytes); }
                        catch (System.Exception exception)
                        {
                            Debug.LogWarning("Model payload '" + resolvedPayloadName +
                                "' requested as '" + name +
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
            if (disposed)
            {
                if (Application.isPlaying) Object.Destroy(instance);
                else Object.DestroyImmediate(instance);
                return;
            }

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

        private static TextAsset LoadLegacyModelPayload(string requestedName, out string resolvedName)
        {
            resolvedName = requestedName;
            if (string.IsNullOrWhiteSpace(requestedName))
                return null;

            TextAsset exact = Resources.Load<TextAsset>("Models/" + requestedName);
            if (exact) return exact;

            // Optional render tiers are additive content. Absence of a derivative must
            // never turn an otherwise valid authored character into a primitive fallback.
            // Full-detail geometry is preferred over an unapproved decimation or silhouette change.
            string baseName = requestedName;
            for (int i = 0; i < OptionalQualitySuffixes.Length; i++)
            {
                string suffix = OptionalQualitySuffixes[i];
                if (!requestedName.EndsWith(suffix, StringComparison.Ordinal) ||
                    requestedName.Length <= suffix.Length)
                    continue;

                baseName = requestedName.Substring(0, requestedName.Length - suffix.Length);
                break;
            }

            if (string.Equals(baseName, requestedName, StringComparison.Ordinal))
                return null;

            TextAsset fullDetail = Resources.Load<TextAsset>("Models/" + baseName);
            if (!fullDetail) return null;

            resolvedName = baseName;
            return fullDetail;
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
            if (bytes == null || bytes.Length < 28)
                throw new System.InvalidOperationException("Model payload is empty or truncated.");
            if (bytes[0] != (byte)'g' || bytes[1] != (byte)'l' ||
                bytes[2] != (byte)'T' || bytes[3] != (byte)'F')
                throw new System.InvalidOperationException("Model payload does not contain a GLB magic header.");
            if (BitConverter.ToInt32(bytes, 4) != 2)
                throw new System.InvalidOperationException("Only GLB version 2 model payloads are supported.");

            int declaredLength = BitConverter.ToInt32(bytes, 8);
            if (declaredLength < 28 || declaredLength > bytes.Length)
                throw new System.InvalidOperationException("GLB header declares an invalid total payload length.");

            int jsonLength = BitConverter.ToInt32(bytes, 12);
            if (jsonLength <= 0 || jsonLength > declaredLength - 28 ||
                BitConverter.ToInt32(bytes, 16) != unchecked((int)0x4E4F534A))
                throw new System.InvalidOperationException("Model payload contains an invalid JSON chunk.");

            int binaryHeader = checked(20 + jsonLength);
            if (binaryHeader > declaredLength - 8)
                throw new System.InvalidOperationException("Model payload is missing its binary chunk header.");
            int binaryLength = BitConverter.ToInt32(bytes, binaryHeader);
            if (binaryLength < 0 ||
                BitConverter.ToInt32(bytes, binaryHeader + 4) != unchecked((int)0x004E4942))
                throw new System.InvalidOperationException("Model payload contains an invalid binary chunk.");

            int binaryStart = checked(binaryHeader + 8);
            long binaryEnd = (long)binaryStart + binaryLength;
            if (binaryEnd < binaryStart || binaryEnd > declaredLength)
                throw new System.InvalidOperationException("Model binary chunk exceeds the declared GLB boundary.");

            var doc = JsonUtility.FromJson<FileData>(
                System.Text.Encoding.UTF8.GetString(bytes, 20, jsonLength));
            if (doc == null || doc.nodes == null || doc.nodes.Length == 0)
                throw new System.InvalidOperationException("Model payload has no node hierarchy.");
            if (doc.bufferViews == null || doc.bufferViews.Length == 0)
                throw new System.InvalidOperationException("Model payload has no buffer-view table.");

            void ValidateBufferView(int index)
            {
                if (index < 0 || index >= doc.bufferViews.Length)
                    throw new System.InvalidOperationException("Model payload references an unknown buffer view.");

                View view = doc.bufferViews[index];
                if (view == null || view.byteOffset < 0 || view.byteLength <= 0 ||
                    view.byteLength % sizeof(float) != 0)
                    throw new System.InvalidOperationException("Model payload contains an invalid float buffer view.");

                long offset = (long)binaryStart + view.byteOffset;
                long end = offset + view.byteLength;
                if (offset < binaryStart || end < offset || end > binaryEnd)
                    throw new System.InvalidOperationException("Model payload buffer view exceeds the binary payload boundary.");
            }

            // Decode each unique float buffer once. Validation and object creation both
            // consume these immutable arrays, avoiding duplicate large allocations/GC spikes.
            var decodedBuffers = new Dictionary<int, float[]>();
            float[] Buffer(int index)
            {
                if (decodedBuffers.TryGetValue(index, out float[] cached))
                    return cached;

                ValidateBufferView(index);
                View view = doc.bufferViews[index];
                var values = new float[view.byteLength / sizeof(float)];
                int offset = checked(binaryStart + view.byteOffset);
                System.Buffer.BlockCopy(bytes, offset, values, 0, view.byteLength);
                for (int i = 0; i < values.Length; i++)
                    if (float.IsNaN(values[i]) || float.IsInfinity(values[i]))
                        throw new System.InvalidOperationException("Model payload contains a non-finite numeric value.");

                decodedBuffers.Add(index, values);
                return values;
            }

            var parentIndices = new int[doc.nodes.Length];
            for (int i = 0; i < parentIndices.Length; i++) parentIndices[i] = -1;

            // Validate nodes, mesh data and hierarchy before allocating Unity objects.
            for (int i = 0; i < doc.nodes.Length; i++)
            {
                Node node = doc.nodes[i];
                if (node == null)
                    throw new System.InvalidOperationException("Model payload contains a null node.");
                if (node.translation != null)
                {
                    if (node.translation.Length < 3)
                        throw new System.InvalidOperationException("Model node translation has fewer than three components.");
                    for (int axis = 0; axis < 3; axis++)
                        if (float.IsNaN(node.translation[axis]) || float.IsInfinity(node.translation[axis]))
                            throw new System.InvalidOperationException("Model node translation is not finite.");
                }
                if (node.mesh < -1)
                    throw new System.InvalidOperationException("Model node contains an invalid mesh index.");

                // Preserve the established helper-node convention: Mount/Arms and
                // a transform root with children are hierarchy-only nodes, even when
                // JsonUtility supplies a default mesh index for an omitted field.
                bool hierarchyOnlyNode = node.name == "Mount" || node.name == "Arms" ||
                    node.mesh < 0 || (i == 0 && node.children != null && node.children.Length > 0);
                if (node.mesh >= 0 && !hierarchyOnlyNode)
                {
                    if (doc.meshes == null || node.mesh >= doc.meshes.Length)
                        throw new System.InvalidOperationException("Model node references an unknown mesh.");
                    MeshData mesh = doc.meshes[node.mesh];
                    if (mesh == null || mesh.primitives == null || mesh.primitives.Length == 0 ||
                        mesh.primitives[0] == null || mesh.primitives[0].attributes == null)
                        throw new System.InvalidOperationException("Model mesh has no supported primitive attributes.");
                    Attributes attributes = mesh.primitives[0].attributes;
                    float[] positions = Buffer(attributes.POSITION);
                    float[] colors = Buffer(attributes.COLOR_0);
                    if (positions.Length == 0 || positions.Length % 9 != 0 || colors.Length != positions.Length)
                        throw new System.InvalidOperationException("Unindexed triangle position/color buffers have inconsistent lengths.");
                }

                if (node.children == null) continue;
                foreach (int child in node.children)
                {
                    if (child < 0 || child >= doc.nodes.Length || child == i)
                        throw new System.InvalidOperationException("Model node contains an invalid child index.");
                    if (parentIndices[child] >= 0)
                        throw new System.InvalidOperationException("Model node hierarchy assigns a child to multiple parents.");
                    parentIndices[child] = i;
                }
            }

            if (parentIndices[0] >= 0)
                throw new System.InvalidOperationException("Model node zero must be the single hierarchy root.");
            for (int i = 1; i < parentIndices.Length; i++)
                if (parentIndices[i] < 0)
                    throw new System.InvalidOperationException("Model hierarchy contains a disconnected node.");
            for (int i = 1; i < parentIndices.Length; i++)
            {
                int cursor = i;
                for (int steps = 0; parentIndices[cursor] >= 0; steps++)
                {
                    if (steps >= parentIndices.Length)
                        throw new System.InvalidOperationException("Model node hierarchy contains a cycle.");
                    cursor = parentIndices[cursor];
                }
                if (cursor != 0)
                    throw new System.InvalidOperationException("Model node hierarchy does not terminate at node zero.");
            }

            // Animation references share the same untrusted node and buffer indices.
            if (doc.animations != null)
            {
                foreach (Clip stream in doc.animations)
                {
                    if (stream == null || stream.channels == null || stream.samplers == null)
                        throw new System.InvalidOperationException("Model animation is incomplete.");
                    foreach (Channel channel in stream.channels)
                    {
                        if (channel == null || channel.target == null ||
                            channel.target.node < 0 || channel.target.node >= doc.nodes.Length ||
                            channel.sampler < 0 || channel.sampler >= stream.samplers.Length)
                            throw new System.InvalidOperationException("Model animation contains an invalid channel reference.");
                        Sampler sampler = stream.samplers[channel.sampler];
                        if (sampler == null)
                            throw new System.InvalidOperationException("Model animation contains a null sampler.");

                        bool position = channel.target.path == "translation";
                        bool rotation = channel.target.path == "rotation";
                        bool scale = channel.target.path == "scale";
                        if (!position && !rotation && !scale)
                            throw new System.InvalidOperationException("Model animation uses an unsupported target path.");
                        float[] times = Buffer(sampler.input);
                        float[] values = Buffer(sampler.output);
                        int axes = rotation ? 4 : 3;
                        if (times.Length == 0 || values.Length != times.Length * axes)
                            throw new System.InvalidOperationException("Model animation key buffers have incompatible lengths.");
                        for (int key = 1; key < times.Length; key++)
                            if (times[key] < times[key - 1])
                                throw new System.InvalidOperationException("Model animation key times are not ordered.");
                    }
                }
            }

            var nodes = new Transform[doc.nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                Node node = doc.nodes[i];
                var go = new GameObject(node.name);
                nodes[i] = go.transform;
                float[] translation = node.translation;
                if (translation == null) translation = new float[3];
                go.transform.localPosition = new Vector3(-translation[0], translation[1], translation[2]);

                bool rootWithChildren = i == 0 && node.children != null && node.children.Length > 0;
                if (node.name == "Mount" || node.name == "Arms" || node.mesh < 0 || rootWithChildren)
                    continue;

                Attributes attributes = doc.meshes[node.mesh].primitives[0].attributes;
                float[] xyz = Buffer(attributes.POSITION);
                float[] rgb = Buffer(attributes.COLOR_0);
                var vertices = new Vector3[xyz.Length / 3];
                var colors = new Color[vertices.Length];
                var indices = new int[vertices.Length];
                for (int vertex = 0; vertex < vertices.Length; vertex++)
                {
                    int component = vertex * 3;
                    vertices[vertex] = new Vector3(-xyz[component], xyz[component + 1], xyz[component + 2]);
                    colors[vertex] = new Color(rgb[component], rgb[component + 1], rgb[component + 2]);
                    indices[vertex] = vertices.Length - vertex - 1;
                }
                Mesh mesh = new Mesh { name = node.name, vertices = vertices, colors = colors, triangles = indices };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                owned.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = Surface;
            }

            for (int i = 0; i < nodes.Length; i++)
                if (doc.nodes[i].children != null)
                    foreach (int child in doc.nodes[i].children)
                        nodes[child].SetParent(nodes[i], false);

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
                    string path = string.Empty;
                    for (var bone = nodes[channel.target.node]; bone != nodes[0]; bone = bone.parent)
                        path = bone.name + (path.Length > 0 ? "/" + path : string.Empty);
                    bool position = channel.target.path == "translation";
                    bool rotation = channel.target.path == "rotation";
                    int axes = rotation ? 4 : 3;
                    string property = position ? "localPosition." : rotation ? "localRotation." : "localScale.";
                    for (int axis = 0; axis < axes; axis++)
                    {
                        var keys = new Keyframe[times.Length];
                        float sign = position && axis == 0 || rotation && (axis == 1 || axis == 2) ? -1f : 1f;
                        for (int frame = 0; frame < times.Length; frame++)
                            keys[frame] = new Keyframe(times[frame], values[frame * axes + axis] * sign);
                        clip.SetCurve(path, typeof(Transform), property + "xyzw"[axis], new AnimationCurve(keys));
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
            if (disposed) return;
            disposed = true;

            if (Application.isPlaying)
            {
                Object.Destroy(library);
                foreach (var item in owned) Object.Destroy(item);
            }
            else
            {
                Object.DestroyImmediate(library);
                foreach (var item in owned) Object.DestroyImmediate(item);
            }
            templates.Clear();
            instancePools.Clear();
            owned.Clear();
            warnedFallbacks.Clear();
            warnedQualityFallbacks.Clear();
        }
    }
}