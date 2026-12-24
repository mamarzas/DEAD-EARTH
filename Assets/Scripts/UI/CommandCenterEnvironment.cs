using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.UI
{
    /// <summary>
    /// Lightweight, runtime-built operations room for the MainMenu camera.
    /// Uses primitive meshes and one generated tactical-map texture so no external
    /// art dependency or network request is required for the menu to render.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CommandCenterEnvironment : MonoBehaviour
    {
        readonly List<Material> ownedMaterials = new List<Material>();
        readonly List<Mesh> ownedMeshes = new List<Mesh>();
        Material dark, metal, trim, screen, glass, ember, mapScreen;
        Texture2D mapTexture;
        Transform hologram;
        Transform sceneRoot;
        Light keyLight;
        Light beaconLight;
        Vector3 cameraHomePosition;
        Quaternion cameraHomeRotation;
        bool transitionActive;
        public int GeneratedRendererCount => sceneRoot ? sceneRoot.GetComponentsInChildren<Renderer>(true).Length : 0;
        Color previousAmbient;
        Camera menuCamera;

        void Awake()
        {
            menuCamera = GetComponent<Camera>();
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = new Color(.008f, .018f, .027f, 1f);
            menuCamera.fieldOfView = 48f;
            menuCamera.nearClipPlane = .1f;
            menuCamera.farClipPlane = 80f;

            dark = MakeMaterial(new Color(.018f, .032f, .041f), .16f);
            metal = MakeMaterial(new Color(.055f, .078f, .086f), .42f);
            trim = MakeMaterial(new Color(.16f, .22f, .22f), .32f);
            screen = MakeMaterial(new Color(.025f, .12f, .14f), .08f, new Color(.02f, .28f, .32f));
            glass = MakeMaterial(new Color(.012f, .045f, .052f), .08f, new Color(.01f, .12f, .15f));
            ember = MakeMaterial(new Color(.42f, .075f, .035f), .08f, new Color(.8f, .12f, .035f));

            transform.position = new Vector3(0f, 3.1f, -10.8f);
            transform.rotation = Quaternion.LookRotation(new Vector3(0f, 2.15f, 2.4f) - transform.position);
            cameraHomePosition = transform.position;
            cameraHomeRotation = transform.rotation;
            sceneRoot = new GameObject("Command center world").transform;
            sceneRoot.position = Vector3.zero;
            sceneRoot.rotation = Quaternion.identity;

            BuildRoom();
            BuildOperationsTable();
            BuildWallDisplays();
            BuildLighting();
        }

        Material MakeMaterial(Color color, float metallic, Color emission = default(Color))
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            Material material = new Material(shader);
            material.color = color;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .34f);
            if (emission.maxColorComponent > 0f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
            }
            ownedMaterials.Add(material);
            return material;
        }

        void BuildRoom()
        {
            Box("Command deck", new Vector3(0f, -.28f, 2.2f), new Vector3(19f, .55f, 25f), dark);
            Box("Rear bulkhead", new Vector3(0f, 4.2f, 10.2f), new Vector3(19f, 8.5f, .5f), dark);
            Box("Left bulkhead", new Vector3(-9.3f, 3.6f, 2.5f), new Vector3(.45f, 7.4f, 17f), dark);
            Box("Right bulkhead", new Vector3(9.3f, 3.6f, 2.5f), new Vector3(.45f, 7.4f, 17f), dark);
            Box("Ceiling beam", new Vector3(0f, 7.1f, 3.5f), new Vector3(18f, .28f, 13f), metal);

            // Narrow observation panes imply the Red Bay shoreline without inventing geography.
            for (int i = 0; i < 5; i++)
            {
                float x = -6.8f + i * 3.4f;
                Box("Observation pane frame " + i, new Vector3(x, 4.3f, 9.88f),
                    new Vector3(3.05f, 3.7f, .12f), trim);
                Box("Observation glass " + i, new Vector3(x, 4.3f, 9.79f),
                    new Vector3(2.82f, 3.45f, .04f), glass);
                Box("Shoreline horizon " + i, new Vector3(x, 2.85f, 9.74f),
                    new Vector3(2.8f, .055f, .03f), screen);
            }

            for (int i = 0; i < 8; i++)
            {
                float x = -7.8f + i * 2.22f;
                Box("Deck guide " + i, new Vector3(x, .012f, 1.8f),
                    new Vector3(.025f, .018f, 16f), trim);
            }
            Box("Front command console", new Vector3(0f, 1.02f, -1.4f),
                new Vector3(8.8f, .8f, 1.25f), metal);
            Box("Console edge", new Vector3(0f, 1.44f, -1.4f),
                new Vector3(8.9f, .055f, 1.3f), ember);
        }

        void BuildOperationsTable()
        {
            Box("Holographic table base", new Vector3(0f, 1.02f, 2.25f),
                new Vector3(4.7f, .52f, 3.15f), metal);
            Box("Holographic table lip", new Vector3(0f, 1.31f, 2.25f),
                new Vector3(4.85f, .07f, 3.28f), trim);

            mapTexture = BuildTacticalMap();
            mapScreen = MakeMaterial(Color.white, 0f);
            mapScreen.mainTexture = mapTexture;
            mapScreen.color = new Color(.72f, .92f, .86f, 1f);
            CreateQuad("Red Bay tactical projection", new Vector3(0f, 1.355f, 2.25f),
                4.55f, 2.98f, mapScreen, Quaternion.Euler(90f, 0f, 0f));

            hologram = new GameObject("Holographic scan ring").transform;
            hologram.SetParent(sceneRoot, false);
            hologram.position = new Vector3(0f, 1.39f, 2.25f);
            CreateTorus("Scan ring outer", hologram, Vector3.zero, 1.08f, .018f, screen);
            CreateTorus("Scan ring inner", hologram, new Vector3(0f, .008f, 0f),
                .69f, .012f, ember);
        }

        void BuildWallDisplays()
        {
            CreateMonitor("Operations monitor left", new Vector3(-5.6f, 3.55f, 7.95f),
                2.9f, 1.85f, metal, mapScreen, Quaternion.Euler(0f, 18f, 0f));
            CreateMonitor("Signal monitor center", new Vector3(0f, 5.55f, 8.0f),
                3.6f, 1.55f, metal, screen, Quaternion.identity);
            CreateMonitor("Operations monitor right", new Vector3(5.6f, 3.55f, 7.95f),
                2.9f, 1.85f, metal, mapScreen, Quaternion.Euler(0f, -18f, 0f));

            for (int i = 0; i < 3; i++)
            {
                float x = -5.7f + i * 5.7f;
                Box("Status pedestal " + i, new Vector3(x, 1.45f, 5.8f),
                    new Vector3(1.25f, 2.1f, .45f), metal);
                Box("Status light " + i, new Vector3(x, 2.55f, 5.55f),
                    new Vector3(.55f, .06f, .035f), i == 1 ? ember : screen);
            }
        }

        void CreateMonitor(string name, Vector3 position, float width, float height,
            Material frameMaterial, Material displayMaterial, Quaternion rotation)
        {
            GameObject frame = Box(name + " frame", position,
                new Vector3(width + .18f, height + .18f, .18f), frameMaterial);
            frame.transform.rotation = rotation;
            Vector3 forward = rotation * Vector3.forward;
            Vector3 panelPosition = position - forward * .105f;
            CreateQuad(name + " display", panelPosition, width, height,
                displayMaterial, Quaternion.LookRotation(transform.position - panelPosition));
        }

        void BuildLighting()
        {
            previousAmbient = RenderSettings.ambientLight;
            RenderSettings.ambientLight = new Color(.12f, .16f, .17f);
            GameObject lightObject = new GameObject("Command center key light");
            lightObject.transform.SetParent(sceneRoot, false);
            lightObject.transform.position = new Vector3(-2f, 6f, -1f);
            keyLight = lightObject.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = .48f;
            keyLight.color = new Color(.63f, .78f, .79f);
            keyLight.shadows = LightShadows.None;
            keyLight.transform.rotation = Quaternion.Euler(38f, -22f, 0f);

            GameObject beacon = new GameObject("Emergency beacon");
            beacon.transform.SetParent(sceneRoot, false);
            beacon.transform.position = new Vector3(4.4f, 2.6f, 5.5f);
            beaconLight = beacon.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.range = 4.5f;
            beaconLight.intensity = .65f;
            beaconLight.color = new Color(1f, .12f, .045f);
            beaconLight.shadows = LightShadows.None;
        }

        Texture2D BuildTacticalMap()
        {
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, false);
            texture.name = "Generated Red Bay tactical map";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = x / (float)(size - 1);
                float ny = y / (float)(size - 1);
                float coast = .31f + .09f * Mathf.Sin(nx * 8.2f) + .035f * Mathf.Sin(nx * 21f);
                bool water = ny < coast;
                float contour = Mathf.Abs(Mathf.Sin((nx * 8f + ny * 5f) * Mathf.PI));
                Color color = water
                    ? new Color(.018f, .105f, .13f)
                    : new Color(.075f + contour * .035f, .17f + contour * .045f, .145f + contour * .025f);
                if (Mathf.Abs(ny - coast) < .012f) color = new Color(.76f, .39f, .18f);
                if (x % 32 == 0 || y % 32 == 0) color = Color.Lerp(color, new Color(.4f, .66f, .61f), .24f);
                float dx = nx - .66f;
                float dy = ny - .64f;
                if (Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - .045f) < .007f)
                    color = new Color(.96f, .24f, .08f);
                pixels[y * size + x] = color;
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        GameObject Box(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.SetParent(sceneRoot, false);
            item.transform.position = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = item.GetComponent<Collider>();
            if (collider) Destroy(collider);
            return item;
        }

        void CreateTorus(string name, Transform parent, Vector3 localPosition,
            float majorRadius, float minorRadius, Material material)
        {
            const int segments = 64;
            const int sides = 8;
            Vector3[] vertices = new Vector3[segments * sides];
            int[] triangles = new int[segments * sides * 6];
            for (int i = 0; i < segments; i++)
            {
                float around = i * Mathf.PI * 2f / segments;
                float cosAround = Mathf.Cos(around);
                float sinAround = Mathf.Sin(around);
                for (int j = 0; j < sides; j++)
                {
                    float tube = j * Mathf.PI * 2f / sides;
                    float cosTube = Mathf.Cos(tube);
                    float sinTube = Mathf.Sin(tube);
                    int index = i * sides + j;
                    vertices[index] = new Vector3(
                        (majorRadius + minorRadius * cosTube) * cosAround,
                        minorRadius * sinTube,
                        (majorRadius + minorRadius * cosTube) * sinAround);
                    int nextI = (i + 1) % segments;
                    int nextJ = (j + 1) % sides;
                    int a = index;
                    int b = nextI * sides + j;
                    int d = i * sides + nextJ;
                    int e = nextI * sides + nextJ;
                    int tri = index * 6;
                    triangles[tri] = a;
                    triangles[tri + 1] = d;
                    triangles[tri + 2] = e;
                    triangles[tri + 3] = a;
                    triangles[tri + 4] = e;
                    triangles[tri + 5] = b;
                }
            }

            Mesh mesh = new Mesh { name = name + " mesh" };
            ownedMeshes.Add(mesh);
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = localPosition;
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        void CreateQuad(string name, Vector3 position, float width, float height,
            Material material, Quaternion rotation)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Quad);
            item.name = name;
            item.transform.SetParent(sceneRoot, false);
            item.transform.position = position;
            item.transform.rotation = rotation;
            item.transform.localScale = new Vector3(width, height, 1f);
            item.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = item.GetComponent<Collider>();
            if (collider) Destroy(collider);
        }


        public IEnumerator EnterFromVista(float duration)
        {
            duration = Mathf.Max(.1f, duration);
            Vector3 startPosition = cameraHomePosition + new Vector3(0f, .9f, -8.5f);
            Quaternion startRotation = cameraHomeRotation * Quaternion.Euler(-1.2f, 0f, 0f);
            transform.position = startPosition;
            transform.rotation = startRotation;
            transitionActive = true;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t * (3f - 2f * t);
                transform.position = Vector3.Lerp(startPosition, cameraHomePosition, eased);
                transform.rotation = Quaternion.Slerp(startRotation, cameraHomeRotation, eased);
                yield return null;
            }

            transform.position = cameraHomePosition;
            transform.rotation = cameraHomeRotation;
            transitionActive = false;
        }

        public void SnapToHome()
        {
            transitionActive = false;
            transform.position = cameraHomePosition;
            transform.rotation = cameraHomeRotation;
        }

        void Update()
        {
            float time = Time.unscaledTime;
            float pulse = .55f + .35f * Mathf.Sin(time * 1.7f);
            if (!transitionActive)
            {
                transform.position = cameraHomePosition +
                    new Vector3(Mathf.Sin(time * .17f) * .075f, Mathf.Sin(time * .23f) * .025f, 0f);
                transform.rotation = cameraHomeRotation *
                    Quaternion.Euler(Mathf.Sin(time * .11f) * .2f, Mathf.Sin(time * .14f) * .28f, 0f);
            }
            if (ember != null && ember.HasProperty("_EmissionColor"))
                ember.SetColor("_EmissionColor", new Color(.8f, .1f, .025f) * pulse);
            if (hologram != null) hologram.Rotate(Vector3.up, 2.5f * Time.unscaledDeltaTime, Space.World);
            if (keyLight != null) keyLight.intensity = .42f + .05f * pulse;
            if (beaconLight != null) beaconLight.intensity = .42f + .38f * pulse;
        }

        void OnDestroy()
        {
            for (int i = 0; i < ownedMaterials.Count; i++)
                if (ownedMaterials[i] != null) Destroy(ownedMaterials[i]);
            for (int i = 0; i < ownedMeshes.Count; i++)
                if (ownedMeshes[i] != null) Destroy(ownedMeshes[i]);
            if (mapTexture != null) Destroy(mapTexture);
            RenderSettings.ambientLight = previousAmbient;
            if (sceneRoot != null) Destroy(sceneRoot.gameObject);
        }
    }
}
