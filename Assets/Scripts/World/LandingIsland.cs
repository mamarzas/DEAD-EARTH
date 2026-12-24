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
        const string OutpostResourcePath = "Environment/RedBay";
        static readonly Vector3 OutpostOrigin = new Vector3(-10f, .02f, 130f);
        [Serializable] sealed class OutpostLayout { public OutpostPiece[] placements; }
        [Serializable] sealed class OutpostPiece
        {
            public string asset;
            public float x, y, z, yaw, scale = 1f;
        }
        readonly Transform root;
        readonly LandingData levelData;
        readonly CampaignMissionWorldProfile worldProfile;
        readonly bool scaledMission;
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
        private GameObject approachRouteRoot;
        private bool approachRouteBuilt;
        private int approachRouteLane = 99;
        private int approachRouteCoverCount;
        private int approachRouteMarkerCount;
        private bool approachRouteUsesAuthoredTerrain;
        const int Span=24;
        public int TotalPropCount { get; private set; }
        public int ActivePropCount { get; private set; }
        public int ActiveSectorCount => activePropsBySector.Count;
        public bool NavigationReady => navigationBuild == null || navigationBuild.isDone;
        public bool NavigationAvailable => active.valid;
        public bool OutpostLoaded { get; private set; }
        public bool OutpostFallbackUsed { get; private set; }
        public int OutpostPlacementCount { get; private set; }
        public int OutpostMeshCount { get; private set; }
        public int OutpostColliderCount { get; private set; }
        public bool ApproachRouteBuilt => approachRouteBuilt;
        public int ApproachRouteLane => approachRouteLane;
        public int ApproachRouteCoverCount => approachRouteCoverCount;
        public int ApproachRouteMarkerCount => approachRouteMarkerCount;
        public bool ApproachRouteUsesAuthoredTerrain => approachRouteUsesAuthoredTerrain;

        public LandingIsland(Transform parent,LandingData level)
        {
            root=parent;
            levelData=level;
            worldProfile = CampaignMissionWorldProfileLibrary.Find(level != null ? level.missionId : string.Empty);
            scaledMission = worldProfile != null && worldProfile.applyRuntimeScale &&
                !string.Equals(level.missionId, "01-01", StringComparison.Ordinal);
            worldWidth = scaledMission ? worldProfile.widthMeters : 36f;
            worldLength = scaledMission ? worldProfile.lengthMeters : 288f;
            scaleX = worldWidth / 36f;
            scaleZ = worldLength / 288f;
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(.42f,.53f,.59f);
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=scaledMission ? Mathf.Clamp(0.021f * (288f / worldLength), .0025f, .021f) : .021f;
            Floor(level);
            bool expandedRedBayWorld = !scaledMission &&
                GameObject.Find("RED BAY | 1 km Open World") != null;
            if (!scaledMission) surfaces.AddRange(RedBayVista.Build(root, Models.Surface));
            if (scaledMission)
            {
                Box(new Vector3(0,-.25f,worldLength*.5f),new Vector3(worldWidth,.5f,worldLength),0);
                Box(new Vector3(-worldWidth*.5f-.4f,2,worldLength*.5f),new Vector3(.8f,5,worldLength+2));
                Box(new Vector3(worldWidth*.5f+.4f,2,worldLength*.5f),new Vector3(.8f,5,worldLength+2));
                Box(new Vector3(0,2,-.5f),new Vector3(worldWidth+1,5,1));
                Box(new Vector3(0,2,worldLength+.5f),new Vector3(worldWidth+1,5,1));
            }
            else
            {
                // Keep the legacy mission floor and interior cover, but remove its four
                // perimeter barriers when the 1 km Red Bay world is installed in Chapter 01.
                // The expanded Terrain hole sits under this floor, so the two surfaces do
                // not z-fight or double-collide.
                Box(new Vector3(0,-.25f,139),new Vector3(36,.5f,288),0);
                Box(new Vector3(-14,2,26),new Vector3(9,5,62));
                if (!expandedRedBayWorld)
                {
                    Box(new Vector3(-18.4f,2,139),new Vector3(.8f,5,290));
                    Box(new Vector3(18.4f,2,139),new Vector3(.8f,5,290));
                    Box(new Vector3(0,2,-5.5f),new Vector3(37,5,1));
                    Box(new Vector3(0,2,283.5f),new Vector3(37,5,1));
                }
            }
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
                BuildIndustrialOutpost();
            else
                CampaignMissionWorldBlockout.Build(root, Models.Surface, level.missionId, worldProfile);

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

        /// <summary>
        /// Builds one selected, collision-aware approach route. Cover dimensions are world
        /// metres and must never inherit the mission's coordinate scale.
        /// </summary>
        public bool BuildApproachRoute(int entryLane, string missionId)
        {
            if (approachRouteBuilt || string.IsNullOrWhiteSpace(missionId) ||
                levelData == null || !string.Equals(levelData.missionId, missionId, StringComparison.Ordinal))
                return false;

            entryLane = Mathf.Clamp(entryLane, -1, 1);
            approachRouteLane = entryLane;
            approachRouteBuilt = true;

            // The opening landing already contains a dense authored prop field and bespoke
            // cover. Adding generic cubes there would overlap its handcrafted encounter.
            if (missionId == "01-01")
            {
                approachRouteUsesAuthoredTerrain = true;
                return true;
            }

            var coverPositions = new List<Vector3>(5);
            if (!CampaignApproachSpatialPlanner.TryBuildCoverPositions(
                levelData, worldProfile, entryLane, worldWidth, worldLength, coverPositions))
            {
                approachRouteBuilt = false;
                Debug.LogWarning("No safe approach cover layout could be resolved for " + missionId +
                    ". The mission remains playable without generated route cover.");
                return false;
            }

            approachRouteRoot = new GameObject("Campaign Approach Route | " + missionId + " | " +
                (entryLane < 0 ? "LEFT" : entryLane > 0 ? "RIGHT" : "CENTRE"));
            approachRouteRoot.transform.SetParent(root, false);

            for (int i = 0; i < coverPositions.Count; i++)
            {
                Vector3 mapped = coverPositions[i];
                GameObject cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cover.name = "Route Cover " + (i + 1).ToString("00");
                cover.transform.SetParent(approachRouteRoot.transform, true);
                cover.transform.position = mapped + Vector3.up * (CampaignApproachSpatialPlanner.CoverHeightMeters * 0.5f);
                cover.transform.rotation = Quaternion.Euler(0f, (i % 2 == 0 ? 8f : -8f), 0f);
                cover.transform.localScale = new Vector3(
                    CampaignApproachSpatialPlanner.CoverWidthMeters,
                    CampaignApproachSpatialPlanner.CoverHeightMeters,
                    CampaignApproachSpatialPlanner.CoverDepthMeters);

                MeshRenderer renderer = cover.GetComponent<MeshRenderer>();
                if (renderer && Models.Surface) renderer.sharedMaterial = Models.Surface;

                NavMeshObstacle obstacle = cover.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.size = Vector3.one;
                obstacle.carving = true;
                obstacle.carveOnlyStationary = true;
                approachRouteCoverCount++;

                GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                marker.name = "Route Marker " + (i + 1).ToString("00");
                marker.transform.SetParent(approachRouteRoot.transform, true);
                marker.transform.position = mapped + Vector3.forward * 5.5f + Vector3.up * 0.055f;
                marker.transform.localScale = new Vector3(
                    CampaignApproachSpatialPlanner.MarkerDiameterMeters,
                    CampaignApproachSpatialPlanner.MarkerHeightScale,
                    CampaignApproachSpatialPlanner.MarkerDiameterMeters);
                Collider markerCollider = marker.GetComponent<Collider>();
                if (markerCollider) Object.Destroy(markerCollider);
                MeshRenderer markerRenderer = marker.GetComponent<MeshRenderer>();
                if (markerRenderer && Models.Surface) markerRenderer.sharedMaterial = Models.Surface;
                approachRouteMarkerCount++;
            }

            return true;
        }

        public bool TryFindApproachInsertionPosition(int entryLane, out Vector3 insertion)
        {
            insertion = Vector3.zero;
            if (levelData == null) return false;
            entryLane = Mathf.Clamp(entryLane, -1, 1);
            Vector3 preferred = MapPosition(new Vector3(entryLane * 10.5f, 0.02f, 8f));

            bool RuntimeClear(Vector3 candidate)
            {
                Vector3 sampled = candidate;
                if (active.valid)
                {
                    if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
                        return false;
                    if (Vector3.Distance(candidate, hit.position) > 1.5f) return false;
                    sampled = hit.position;
                }

                Vector3 bottom = sampled + Vector3.up * 0.32f;
                Vector3 top = sampled + Vector3.up * 1.56f;
                return !Physics.CheckCapsule(bottom, top, 0.32f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }

            if (!CampaignApproachSpatialPlanner.TryFindInsertionPosition(
                levelData, worldProfile, entryLane, preferred, worldWidth, worldLength,
                RuntimeClear, out insertion))
                return false;

            if (active.valid && NavMesh.SamplePosition(insertion, out NavMeshHit resolved, 2.5f, NavMesh.AllAreas))
                insertion = new Vector3(resolved.position.x, Mathf.Max(0.02f, resolved.position.y), resolved.position.z);
            return true;
        }

        public Vector3 MapPosition(Vector3 legacyPosition)
        {
            return scaledMission ? worldProfile.MapPosition(legacyPosition) : legacyPosition;
        }

        void Floor(LandingData map)
        {
            if (scaledMission)
            {
                FloorScaled(map);
                return;
            }
            FloorLegacy(map);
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
            int at = 0;
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                int i = r * cols + c;
                float z = r * worldLength / (rows - 1);
                float x = -worldWidth * .5f + c * worldWidth / (cols - 1);
                float noise = Mathf.PerlinNoise((x + 271f) * .018f, (z + 613f) * .018f);
                points[i] = new Vector3(x, (noise - .5f) * 1.4f, z);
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
                colors[i] = Color.Lerp(ground, Color.Lerp(light, new Color(.36f,.33f,.27f), noise), pathBlend * .38f);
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

        void FloorLegacy(LandingData map)
        {
            const int cols=86,rows=333;
            var points=new Vector3[cols*rows]; var colors=new Color[points.Length];
            var faces=new int[(cols-1)*(rows-1)*6]; int at=0;
            for(int r=0;r<rows;r++)for(int c=0;c<cols;c++)
            {
                int i=r*cols+c;float z=r-21,x=c-54;
                float shadow=Mathf.PerlinNoise(x*.21f,z*.21f);
                float coast=-9-Mathf.Max(0,z-47)*.81f+shadow;
                float height=x<coast||z< -4 ? -.12f : 0;
                points[i]=new Vector3(x,height,z);
                int k=1;
                while(k<map.targets.Length-1&&z>map.targets[k].z)k++;
                var a=map.targets[k-1];var b=map.targets[k];
                float trail=Mathf.Lerp(a.x,b.x,Mathf.InverseLerp(a.z,b.z,z));
                var vegetation=Color.Lerp(new Color(.18f,.129f,.09f),new Color(.08f,.1f,.047f),Mathf.Abs(x-trail)*.24f);
                var land=Color.Lerp(new Color(.44f,.375f,.26f),vegetation,Mathf.InverseLerp(47,70,z));
                colors[i]=height<0 ? new Color(.045f,.15f,.22f) : land*(.62f+shadow*.84f);
                if(c==0||r==0)continue;
                faces[at++]=i-cols-1;faces[at++]=i-1;faces[at++]=i;
                faces[at++]=i;faces[at++]=i-cols;faces[at++]=i-cols-1;
            }
            var mesh=new Mesh{name="Red Bay shore and trail",vertices=points,colors=colors,triangles=faces};
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);surfaces.Add(mesh);
            var go=new GameObject(mesh.name);go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=Models.Surface;
        }

        public void Dispose()
        {
            var loadedSectors = new List<int>(activePropsBySector.Keys);
            foreach (int sectorIndex in loadedSectors) UnloadSector(sectorIndex);
            if(active.valid)active.Remove();
            if(navigation)Object.Destroy(navigation);
            if(industrialOutpost)Object.Destroy(industrialOutpost);
            if(approachRouteRoot)Object.Destroy(approachRouteRoot);
            foreach(var material in outpostMaterials) if(material) Object.Destroy(material);
            foreach(var mesh in surfaces) Object.Destroy(mesh);
            Models.Dispose();
        }
    }
}