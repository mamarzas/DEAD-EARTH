using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using DeadEarth.Settings;
using DeadEarth.Story;
using Object = UnityEngine.Object;

namespace DeadEarth.World
{
    public sealed class LandingIsland : IDisposable
    {
        public readonly FieldModels Models = new FieldModels();
        readonly List<NavMeshBuildSource> sources=new List<NavMeshBuildSource>();
        readonly Dictionary<int,Transform> sectors=new Dictionary<int,Transform>();
        readonly Dictionary<int,List<LandingData.Site>> propsBySector=new Dictionary<int,List<LandingData.Site>>();
        readonly Dictionary<int,List<GameObject>> activePropsBySector=new Dictionary<int,List<GameObject>>();
        readonly List<Mesh> surfaces = new List<Mesh>();
        readonly List<Material> outpostMaterials = new List<Material>();
        GameObject industrialOutpost;
        bool ownsIndustrialOutpost;
        const string OutpostResourcePath = "Environment/RedBay";
        static readonly Vector3 OutpostOrigin = new Vector3(-10f, .02f, 130f);
        [Serializable] sealed class OutpostLayout { public OutpostPiece[] placements; }
        [Serializable] sealed class OutpostPiece
        {
            public string asset;
            public float x, y, z, yaw, scale = 1f;
        }
        readonly Transform root;
        readonly CampaignMissionWorldProfile worldProfile;
        readonly bool scaledMission;
        readonly bool usesBakedOpenWorldNavigation;
        RedBayNavMeshBootstrap openWorldNavigation;
        readonly float worldWidth;
        readonly float worldLength;
        readonly float scaleX;
        readonly float scaleZ;
        public float WorldWidthMeters => worldWidth;
        public float WorldLengthMeters => worldLength;
        NavMeshData navigation;
        AsyncOperation navigationBuild;
        NavMeshDataInstance active;
        int current=-100;
        const int Span=24;
        public int TotalPropCount { get; private set; }
        public int ActivePropCount { get; private set; }
        public int ActiveSectorCount => activePropsBySector.Count;
        public bool NavigationReady => usesBakedOpenWorldNavigation
            ? openWorldNavigation && openWorldNavigation.HasNavMeshData
            : navigationBuild == null || navigationBuild.isDone;
        public bool NavigationAvailable => (openWorldNavigation && openWorldNavigation.IsActive) || active.valid;
        public bool OutpostLoaded { get; private set; }
        public bool OutpostFallbackUsed { get; private set; }
        public int OutpostPlacementCount { get; private set; }
        public int OutpostMeshCount { get; private set; }
        public int OutpostColliderCount { get; private set; }

        public LandingIsland(Transform parent,LandingData level)
        {
            root=parent;
            worldProfile = CampaignMissionWorldProfileLibrary.Find(level != null ? level.missionId : string.Empty);
            scaledMission = worldProfile != null && worldProfile.applyRuntimeScale &&
                !string.Equals(level.missionId, "01-01", StringComparison.Ordinal);

            // The open-world Terrain is now the authoritative 01-01 playable footprint.
            // Keep Landing.json prop/objective coordinates local to the original coastal route,
            // but expose the true world bounds to camera, traversal and out-of-bounds systems.
            GameObject openWorldRoot = GameObject.Find("RED BAY | 1 km Open World");
            bool expandedRedBayWorld = !scaledMission && openWorldRoot != null;
            worldWidth = scaledMission ? worldProfile.widthMeters : expandedRedBayWorld ? 1024f : 36f;
            worldLength = scaledMission ? worldProfile.lengthMeters : expandedRedBayWorld ? 1024f : 288f;
            scaleX = worldWidth / 36f;
            scaleZ = worldLength / 288f;
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(.42f,.53f,.59f);
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=scaledMission ? Mathf.Clamp(0.021f * (288f / worldLength), .0025f, .021f) : .0065f;

            openWorldNavigation = expandedRedBayWorld
                ? openWorldRoot.GetComponent<RedBayNavMeshBootstrap>()
                : null;
            usesBakedOpenWorldNavigation = openWorldNavigation && openWorldNavigation.HasNavMeshData;

            // 01-01 no longer creates the 36 x 288 m legacy floor or the low-poly vista.
            // The continuous 1 km Terrain owns ground, shoreline and traversal. Later
            // scaled campaign missions retain their mission-specific procedural floors.
            if (scaledMission) FloorScaled(level);
            else if (!expandedRedBayWorld)
                Debug.LogError("Red Bay 1 km world is missing. Run DEAD-EARTH/World/Build + Install Red Bay into Chapter 01 before Play Mode.");

            if (scaledMission)
            {
                Box(new Vector3(0,-.25f,worldLength*.5f),new Vector3(worldWidth,.5f,worldLength),0);
                Box(new Vector3(-worldWidth*.5f-.4f,2,worldLength*.5f),new Vector3(.8f,5,worldLength+2));
                Box(new Vector3(worldWidth*.5f+.4f,2,worldLength*.5f),new Vector3(.8f,5,worldLength+2));
                Box(new Vector3(0,2,-.5f),new Vector3(worldWidth+1,5,1));
                Box(new Vector3(0,2,worldLength+.5f),new Vector3(worldWidth+1,5,1));
            }
            // For 01-01, no legacy floor, perimeter wall or interior cover is spawned.
            // The authored Terrain and its baked NavMesh are the single source of truth.
            TotalPropCount = 0;
            if (level.props != null)
            {
                foreach (var p in level.props)
                {
                    // Clear the imported outpost footprint so legacy foliage and camp props
                    // cannot intersect the modular structures or their collision meshes.
                    if ((string.IsNullOrEmpty(level.missionId) || level.missionId == "01-01") &&
                        InsideOutpostClearance(p)) continue;
                    TotalPropCount++;
                    int sectorIndex = Mathf.FloorToInt(MapPosition(p.Location).z / Span);
                    Sector(sectorIndex);
                    if (!propsBySector.TryGetValue(sectorIndex, out var sectorProps))
                    {
                        sectorProps = new List<LandingData.Site>();
                        propsBySector.Add(sectorIndex, sectorProps);
                    }
                    sectorProps.Add(p);

                    if (p.r > 0)
                    {
                        float width = p.r * 1.62f;
                        Box(MapPosition(p.Location) + Vector3.up * p.h * .5f, new Vector3(width, p.h, width));
                    }
                }
            }
            if (string.IsNullOrEmpty(level.missionId) || level.missionId == "01-01")
            {
                if (expandedRedBayWorld)
                {
                    Transform authoredOutpost = openWorldRoot.transform.Find("Red Bay - Abandoned Communications Outpost");
                    industrialOutpost = authoredOutpost ? authoredOutpost.gameObject : null;
                    if (industrialOutpost)
                    {
                        OutpostPlacementCount = 0;
                        foreach (Transform child in industrialOutpost.transform)
                            if (!child.name.StartsWith("LOD1 |", StringComparison.Ordinal))
                                OutpostPlacementCount++;
                        MeshFilter[] outpostFilters = industrialOutpost.GetComponentsInChildren<MeshFilter>(true);
                        MeshCollider[] outpostMeshColliders = industrialOutpost.GetComponentsInChildren<MeshCollider>(true);
                        OutpostMeshCount = 0;
                        foreach (MeshFilter filter in outpostFilters)
                            if (filter && !filter.gameObject.name.StartsWith("LOD1 |", StringComparison.Ordinal))
                                OutpostMeshCount++;
                        OutpostColliderCount = outpostMeshColliders.Length;
                        OutpostLoaded = OutpostMeshCount > 0 && OutpostColliderCount >= OutpostMeshCount;
                    }
                    else
                        Debug.LogError("The installed Red Bay world is missing its authored communications outpost.");
                }
                else if (string.IsNullOrEmpty(level.missionId))
                    BuildIndustrialOutpost();
            }
            else
            {
                CampaignMissionWorldBlockout.Build(root, Models.Surface, level.missionId, worldProfile);

                // 01-02/01-03 are separate scaled scenes. Their physical hero assets must
                // be installed here at the active mission objectives, not only in the
                // Chapter01 1 km scene, or the real gameplay targets would have no geometry.
                if (scaledMission)
                    RedBayChapter01MissionHeroAssets.Install(root, level, worldProfile, sources);
            }

            if (usesBakedOpenWorldNavigation)
                return; // RedBayNavMeshBootstrap already activated the full-world baked NavMesh.

            if (NavMesh.GetSettingsCount() == 0)
            {
                Debug.LogWarning("No NavMesh agent settings are configured. Red Bay will remain playable as a static greybox; enemy navigation is disabled.");
                return;
            }

            var settings = NavMesh.GetSettingsByIndex(0);
            navigation = new NavMeshData(settings.agentTypeID);
            Vector3 navCenter = scaledMission
                ? new Vector3(0f, 2f, worldLength * .5f)
                : new Vector3(0f, 2f, 139f);
            Vector3 navSize = scaledMission
                ? new Vector3(worldWidth + 4f, Mathf.Max(24f, worldProfile.terrainReliefMeters + 12f), worldLength + 4f)
                : new Vector3(40f, 12f, 294f);
            navigationBuild = NavMeshBuilder.UpdateNavMeshDataAsync(
                navigation, settings, sources, new Bounds(navCenter, navSize));
            if (navigationBuild == null)
            {
                Object.Destroy(navigation);
                navigation = null;
                Debug.LogWarning("Red Bay runtime NavMesh build could not start. Continuing without navigation data.");
            }
        }

        public void ActivateNavigation()
        {
            if (usesBakedOpenWorldNavigation)
            {
                openWorldNavigation.Activate();
                return;
            }
            if (!NavigationReady)
            {
                Debug.LogWarning("Red Bay navigation activation was requested before the build completed.");
                return;
            }
            if (!navigation)
            {
                Debug.LogWarning("Red Bay has no generated NavMesh data. Static traversal remains available.");
                return;
            }

            if (!active.valid) active = NavMesh.AddNavMeshData(navigation);
            if (!active.valid)
            {
                Debug.LogWarning("Red Bay NavMesh could not be activated. Continuing without enemy pathfinding.");
                return;
            }

            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            if (triangulation.vertices == null || triangulation.vertices.Length < 3)
            {
                active.Remove();
                Debug.LogWarning("Red Bay NavMesh contains no walkable polygons. Continuing without enemy pathfinding.");
            }
        }

        Transform Sector(int n)
        {
            if(!sectors.TryGetValue(n,out var item))
            {
                sectors[n]=item=new GameObject("Island sector "+n).transform;
                item.SetParent(root,false);
                if (scaledMission) item.localScale = new Vector3(scaleX, 1f, scaleZ);
            }
            return item;
        }

        public void Show(float z)
        {
            // The outpost is a single static landmark. Keep it inactive outside its
            // approach window so low-memory Android devices do not pay for its renderers
            // and MeshColliders throughout the whole island.
            if (industrialOutpost)
                industrialOutpost.SetActive(z >= 72f && z <= 204f);

            int n = Mathf.FloorToInt(z / Span);
            if (n == current) return;
            current = n;

            int sectorRadius = GameSettings.Current.qualityLevel <= 0 ? 2 : 3;
            foreach (var pair in propsBySector)
            {
                if (Mathf.Abs(pair.Key - current) <= sectorRadius)
                    LoadSector(pair.Key, pair.Value);
                else
                    UnloadSector(pair.Key);
            }
        }

        private void LoadSector(int sectorIndex, List<LandingData.Site> props)
        {
            if (activePropsBySector.ContainsKey(sectorIndex)) return;

            var instances = new List<GameObject>(props.Count);
            Transform parent = Sector(sectorIndex);
            foreach (var prop in props)
            {
                GameObject instance = Models.Spawn(prop.kind, parent);
                instance.transform.localPosition = new Vector3(prop.x, prop.y, prop.z);
                instance.transform.localRotation = Quaternion.Euler(0f, prop.a, 0f);
                instance.transform.localScale = scaledMission
                    ? new Vector3(prop.s / scaleX, prop.s, prop.s / scaleZ)
                    : Vector3.one * prop.s;
                instances.Add(instance);
            }

            activePropsBySector.Add(sectorIndex, instances);
            ActivePropCount += instances.Count;
        }

        private void UnloadSector(int sectorIndex)
        {
            if (!activePropsBySector.TryGetValue(sectorIndex, out var instances)) return;
            foreach (var instance in instances) Models.Despawn(instance);
            ActivePropCount = Mathf.Max(0, ActivePropCount - instances.Count);
            activePropsBySector.Remove(sectorIndex);
        }

        static bool InsideOutpostClearance(LandingData.Site prop)
        {
            return prop.x >= -16f && prop.x <= 12f &&
                   prop.z >= 124f && prop.z <= 148f;
        }

        void BuildIndustrialOutpost()
        {
            TextAsset layoutAsset = Resources.Load<TextAsset>(OutpostResourcePath + "/OutpostLayout");
            if (!layoutAsset)
            {
                Debug.LogWarning("Red Bay outpost layout is missing. Building a procedural industrial blockout instead.");
                BuildFallbackIndustrialOutpost();
                return;
            }

            OutpostLayout layout = JsonUtility.FromJson<OutpostLayout>(layoutAsset.text);
            if (layout == null || layout.placements == null || layout.placements.Length == 0)
            {
                Debug.LogWarning("Red Bay outpost layout is empty. Building a procedural industrial blockout instead.");
                BuildFallbackIndustrialOutpost();
                return;
            }

            Material concrete = CreateOutpostMaterial("Red Bay - Weathered Concrete",
                new Color(.31f, .34f, .32f, 1f), .06f, .24f);
            Material metal = CreateOutpostMaterial("Red Bay - Corroded Metal",
                new Color(.18f, .22f, .21f, 1f), .48f, .32f);
            Material timber = CreateOutpostMaterial("Red Bay - Aged Timber",
                new Color(.34f, .27f, .19f, 1f), .02f, .16f);
            Material rubble = CreateOutpostMaterial("Red Bay - Dark Rubble",
                new Color(.21f, .23f, .22f, 1f), .03f, .18f);

            industrialOutpost = new GameObject("Red Bay - Abandoned Communications Outpost");
            ownsIndustrialOutpost = true;
            industrialOutpost.transform.SetParent(root, false);
            industrialOutpost.transform.localPosition = OutpostOrigin;
            industrialOutpost.transform.localRotation = Quaternion.identity;

            int sourceStart = sources.Count;
            int missingAssets = 0;
            foreach (OutpostPiece placement in layout.placements)
            {
                if (placement == null || string.IsNullOrEmpty(placement.asset))
                {
                    missingAssets++;
                    continue;
                }

                GameObject prefab = Resources.Load<GameObject>(
                    OutpostResourcePath + "/Models/" + placement.asset);
                if (!prefab)
                {
                    Debug.LogError("Red Bay outpost model is missing: " + placement.asset);
                    missingAssets++;
                    continue;
                }

                GameObject piece = Object.Instantiate(prefab, industrialOutpost.transform, false);
                piece.name = placement.asset;
                piece.transform.localPosition = new Vector3(placement.x, placement.y, placement.z);
                piece.transform.localRotation = Quaternion.Euler(0f, placement.yaw, 0f);
                piece.transform.localScale = Vector3.one * Mathf.Max(.01f, placement.scale);
                OutpostPlacementCount++;

                MeshFilter[] filters = piece.GetComponentsInChildren<MeshFilter>(true);
                if (filters.Length == 0)
                {
                    missingAssets++;
                    Debug.LogError("Red Bay outpost model has no mesh filters: " + placement.asset);
                    continue;
                }

                Material pieceMaterial = placement.asset == "SM_Crate_Broken" ? timber :
                    placement.asset == "SM_Rubble_Pile" ? rubble :
                    placement.asset == "SM_Barrel_Dented" || placement.asset == "SM_Pipe_2m" ||
                    placement.asset == "SM_Vent_Wall" || placement.asset.StartsWith("SM_Roof_", StringComparison.Ordinal) ||
                    placement.asset == "SM_Wall_Reinforced_4m" ? metal : concrete;

                foreach (MeshFilter filter in filters)
                {
                    Mesh mesh = filter.sharedMesh;
                    MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
                    if (!mesh || !renderer) continue;

                    if (pieceMaterial)
                    {
                        Material[] slots = renderer.sharedMaterials;
                        if (slots.Length == 0) slots = new Material[mesh.subMeshCount];
                        for (int i = 0; i < slots.Length; i++) slots[i] = pieceMaterial;
                        renderer.sharedMaterials = slots;
                    }

                    OutpostMeshCount++;
                    MeshCollider collider = filter.GetComponent<MeshCollider>();
                    if (!collider)
                    {
                        collider = filter.gameObject.AddComponent<MeshCollider>();
                        collider.sharedMesh = mesh;
                    }
                    collider.convex = false;
                    if (!collider.sharedMesh) collider.sharedMesh = mesh;
                    OutpostColliderCount++;

                    if (placement.asset == "SM_Floor_4m") continue;
                    bool stairs = placement.asset == "SM_Stairs_4m";
                    sources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Mesh,
                        sourceObject = mesh,
                        transform = filter.transform.localToWorldMatrix,
                        area = stairs ? 0 : 1
                    });
                }
            }

            OutpostLoaded = missingAssets == 0 &&
                OutpostPlacementCount == layout.placements.Length &&
                OutpostMeshCount > 0 &&
                OutpostColliderCount == OutpostMeshCount;

            if (!OutpostLoaded)
            {
                Debug.LogWarning("Red Bay modular outpost is incomplete. Replacing it with a procedural blockout.");
                if (sources.Count > sourceStart)
                    sources.RemoveRange(sourceStart, sources.Count - sourceStart);
                if (industrialOutpost) Object.Destroy(industrialOutpost);
                industrialOutpost = null;
                OutpostPlacementCount = OutpostMeshCount = OutpostColliderCount = 0;
                BuildFallbackIndustrialOutpost();
            }
        }

        void BuildFallbackIndustrialOutpost()
        {
            Material concrete = CreateOutpostMaterial("Red Bay - Fallback Concrete",
                new Color(.29f, .32f, .30f, 1f), .04f, .2f);
            Material metal = CreateOutpostMaterial("Red Bay - Fallback Metal",
                new Color(.12f, .17f, .18f, 1f), .42f, .3f);

            industrialOutpost = new GameObject("Red Bay - Procedural Communications Outpost");
            ownsIndustrialOutpost = true;
            industrialOutpost.transform.SetParent(root, false);
            industrialOutpost.transform.localPosition = OutpostOrigin;
            industrialOutpost.transform.localRotation = Quaternion.identity;

            AddFallbackOutpostPiece("Walkable concrete apron",
                new Vector3(0f, .25f, 0f), new Vector3(18f, .5f, 15f), concrete, true);
            AddFallbackOutpostPiece("Main communications block",
                new Vector3(0f, 2.45f, -.6f), new Vector3(10f, 4.4f, 8f), concrete, false);
            AddFallbackOutpostPiece("Reinforced roof",
                new Vector3(0f, 4.8f, -.6f), new Vector3(11f, .4f, 9f), metal, false);
            AddFallbackOutpostPiece("North perimeter wall",
                new Vector3(0f, 1.15f, 7.1f), new Vector3(18f, 2.3f, .35f), metal, false);
            AddFallbackOutpostPiece("South perimeter wall",
                new Vector3(0f, 1.15f, -7.1f), new Vector3(18f, 2.3f, .35f), metal, false);
            AddFallbackOutpostPiece("East perimeter wall",
                new Vector3(8.8f, 1.15f, 0f), new Vector3(.35f, 2.3f, 14f), metal, false);
            AddFallbackOutpostPiece("West perimeter wall",
                new Vector3(-8.8f, 1.15f, 0f), new Vector3(.35f, 2.3f, 14f), metal, false);
            AddFallbackOutpostPiece("Relay mast",
                new Vector3(5.5f, 4.1f, 2.8f), new Vector3(.45f, 8.2f, .45f), metal, false);
            AddFallbackOutpostPiece("Field storage crate",
                new Vector3(-6.1f, .65f, 3.2f), new Vector3(1.3f, 1.3f, 1.3f), concrete, false);

            OutpostFallbackUsed = true;
            OutpostLoaded = OutpostMeshCount > 0 &&
                OutpostColliderCount == OutpostMeshCount;
        }

        void AddFallbackOutpostPiece(string pieceName, Vector3 position, Vector3 scale,
            Material material, bool walkable)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = pieceName;
            piece.transform.SetParent(industrialOutpost.transform, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = scale;

            MeshRenderer renderer = piece.GetComponent<MeshRenderer>();
            if (renderer && material) renderer.sharedMaterial = material;

            OutpostPlacementCount++;
            if (piece.GetComponent<MeshFilter>() && piece.GetComponent<MeshRenderer>())
                OutpostMeshCount++;
            if (piece.GetComponent<Collider>())
                OutpostColliderCount++;

            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = Vector3.one,
                transform = piece.transform.localToWorldMatrix,
                area = walkable ? 0 : 1
            });
        }

        Material CreateOutpostMaterial(string materialName, Color tint, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader)
            {
                Debug.LogWarning("No compatible lit shader was found for Red Bay outpost materials.");
                return null;
            }

            var material = new Material(shader)
            {
                name = materialName,
                enableInstancing = true
            };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            outpostMaterials.Add(material);
            return material;
        }

        void Box(Vector3 center, Vector3 size,int area=1)
        {
            var col=root.gameObject.AddComponent<BoxCollider>();col.size=size;col.center=center;
            sources.Add(new NavMeshBuildSource {shape=NavMeshBuildSourceShape.Box,size=size,area=area,
                transform=Matrix4x4.TRS(center,Quaternion.identity,Vector3.one)});
        }

        public Vector3 MapPosition(Vector3 legacyPosition)
        {
            return scaledMission ? worldProfile.MapPosition(legacyPosition) : legacyPosition;
        }

        void FloorScaled(LandingData map)
        {
            const float cellSize = 10f;
            int cols = Mathf.CeilToInt(worldWidth / cellSize) + 1;
            int rows = Mathf.CeilToInt(worldLength / cellSize) + 1;
            var points = new Vector3[cols * rows];
            var colors = new Color[points.Length];
            var faces = new int[(cols - 1) * (rows - 1) * 6];
            Color dark = new Color(.09f, .11f, .10f);
            Color light = new Color(.23f, .25f, .22f);
            switch (worldProfile.terrainClass)
            {
                case "river_gorge": dark = new Color(.08f,.13f,.15f); light = new Color(.25f,.29f,.27f); break;
                case "mountain_ridge": case "radar_valley": dark = new Color(.10f,.12f,.10f); light = new Color(.30f,.29f,.24f); break;
                case "forest_road_convoy": case "hyrcanian_forest": dark = new Color(.07f,.10f,.06f); light = new Color(.22f,.25f,.18f); break;
                case "blacksite_perimeter": case "command_complex": case "coastal_fortress": dark = new Color(.12f,.13f,.13f); light = new Color(.29f,.29f,.27f); break;
                case "underground_archive": case "isolation_laboratory": case "core_industrial": case "transmission_campus": case "final_core_platform":
                    dark = new Color(.10f,.11f,.13f); light = new Color(.25f,.26f,.27f); break;
                case "mountain_relay": dark = new Color(.10f,.12f,.12f); light = new Color(.26f,.28f,.25f); break;
            }
            Vector3 annexPad = FindObjectivePosition(map, "forest.free_eldraski");
            Vector3 tracePad = FindObjectivePosition(map, "forest.trace");
            Vector3 cavePad = FindObjectivePosition(map, "escape.cave");
            bool hasAnnexPad = map.missionId == "01-02" && annexPad.x > float.MinValue;
            bool hasTracePad = map.missionId == "01-02" && tracePad.x > float.MinValue;
            bool hasCavePad = map.missionId == "01-03" && cavePad.x > float.MinValue;

            int at = 0;
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                int i = r * cols + c;
                float z = r * worldLength / (rows - 1);
                float x = -worldWidth * .5f + c * worldWidth / (cols - 1);
                float noise = Mathf.PerlinNoise((x + 271f) * .018f, (z + 613f) * .018f);
                float padBlend = 0f;
                if (hasAnnexPad)
                    padBlend = Mathf.Max(padBlend, MissionPadBlend(x, z, annexPad, 16f, 12f, 10f));
                if (hasTracePad)
                    padBlend = Mathf.Max(padBlend, MissionPadBlend(x, z, tracePad, 5.5f, 4.5f, 5f));
                if (hasCavePad)
                    padBlend = Mathf.Max(padBlend, MissionPadBlend(x, z, cavePad, 22f, 18f, 12f));
                float terrainHeight = Mathf.Lerp((noise - .5f) * 1.4f, 0f, padBlend);
                points[i] = new Vector3(x, terrainHeight, z);
                float trailX = 0f;
                if (map.targets != null && map.targets.Length > 0)
                {
                    int segment = 0;
                    while (segment < map.targets.Length - 2 &&
                        z > MapPosition(map.targets[segment + 1].Location).z) segment++;
                    LandingData.Task a = map.targets[segment];
                    LandingData.Task b = map.targets[Mathf.Min(segment + 1, map.targets.Length - 1)];
                    float za = MapPosition(a.Location).z;
                    float zb = MapPosition(b.Location).z;
                    float t = Mathf.Abs(zb - za) < .001f ? 0f : Mathf.InverseLerp(za, zb, z);
                    trailX = Mathf.Lerp(MapPosition(a.Location).x, MapPosition(b.Location).x, t);
                }
                float pathBlend = 1f - Mathf.Clamp01(Mathf.Abs(x - trailX) / 42f);
                Color ground = Color.Lerp(dark, light, noise * .72f + .12f);
                Color trail = Color.Lerp(light, new Color(.36f,.33f,.27f), noise);
                Color surface = Color.Lerp(ground, trail, pathBlend * .38f);
                if (hasAnnexPad)
                    surface = Color.Lerp(surface, new Color(.28f,.29f,.27f), MissionPadBlend(x, z, annexPad, 16f, 12f, 10f) * .72f);
                if (hasTracePad)
                    surface = Color.Lerp(surface, new Color(.30f,.29f,.26f), MissionPadBlend(x, z, tracePad, 5.5f, 4.5f, 5f) * .55f);
                if (hasCavePad)
                    surface = Color.Lerp(surface, new Color(.31f,.32f,.30f), MissionPadBlend(x, z, cavePad, 22f, 18f, 12f) * .68f);
                colors[i] = surface;
                if (c == 0 || r == 0) continue;
                faces[at++] = i - cols - 1; faces[at++] = i - 1; faces[at++] = i;
                faces[at++] = i; faces[at++] = i - cols; faces[at++] = i - cols - 1;
            }
            var mesh = new Mesh { name = "Mission terrain - " + worldProfile.missionId, vertices = points, colors = colors, triangles = faces };
            mesh.indexFormat = points.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.UploadMeshData(true); surfaces.Add(mesh);
            var go = new GameObject(mesh.name); go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Models.Surface;
        }

        static Vector3 FindObjectivePosition(LandingData map, string objectiveId)
        {
            if (map != null && map.targets != null)
            {
                for (int i = 0; i < map.targets.Length; i++)
                {
                    LandingData.Task target = map.targets[i];
                    if (target != null && target.id == objectiveId)
                        return map.missionId == "01-01"
                            ? target.Location
                            : CampaignMissionWorldProfileLibrary.MapPosition(map.missionId, target.Location);
                }
            }
            return Vector3.one * float.MinValue;
        }

        static float MissionPadBlend(
            float x, float z, Vector3 center,
            float halfWidth, float halfDepth, float featherMeters)
        {
            float normalizedX = Mathf.Abs(x - center.x) / Mathf.Max(.01f, halfWidth);
            float normalizedZ = Mathf.Abs(z - center.z) / Mathf.Max(.01f, halfDepth);
            float edge = Mathf.Max(normalizedX, normalizedZ);
            float feather = featherMeters / Mathf.Max(halfWidth, halfDepth);
            return 1f - Mathf.SmoothStep(1f, 1f + feather, edge);
        }

        public void Dispose()
        {
            var loadedSectors = new List<int>(activePropsBySector.Keys);
            foreach (int sectorIndex in loadedSectors) UnloadSector(sectorIndex);
            if(active.valid)active.Remove();
            if(navigation)Object.Destroy(navigation);
            if(industrialOutpost && ownsIndustrialOutpost)Object.Destroy(industrialOutpost);
            foreach(var material in outpostMaterials) if(material) Object.Destroy(material);
            foreach(var mesh in surfaces) Object.Destroy(mesh);
            Models.Dispose();
        }
    }
}