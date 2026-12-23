using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.AI;
using DeadEarth.Story;
using Object = UnityEngine.Object;

namespace DeadEarth.World
{
    [Serializable] public sealed class MissionEnvironmentLayoutCollection
    {
        public int schemaVersion;
        public string status;
        public MissionEnvironmentRuntimeContract runtimeContract;
        public MissionEnvironmentBuildingArchetype[] buildingArchetypes = Array.Empty<MissionEnvironmentBuildingArchetype>();
        public MissionEnvironmentVehicleArchetype[] vehicleArchetypes = Array.Empty<MissionEnvironmentVehicleArchetype>();
        public MissionEnvironmentPropArchetype[] propArchetypes = Array.Empty<MissionEnvironmentPropArchetype>();
        public MissionEnvironmentMission[] missions = Array.Empty<MissionEnvironmentMission>();
    }

    [Serializable] public sealed class MissionEnvironmentRuntimeContract
    {
        public bool collisionEnabled;
        public bool enterableInteriors;
        public bool drivableVehicles;
        public bool gameplayInteractions;
        public string implementation;
        public string note;
        public string collisionScope;
        public MissionEnvironmentObjectBudget objectBudget;
    }

    [Serializable] public sealed class MissionEnvironmentObjectBudget
    {
        public int maxBuildingPlacementsPerMission;
        public int maxVehiclePlacementsPerMission;
        public int maxPropInstancesPerMission;
        public int maxCombinedMeshVertices;
    }

    [Serializable] public sealed class MissionEnvironmentBuildingArchetype
    {
        public string id;
        public string displayName;
        public float[] footprintMeters;
        public float heightMeters;
        public int floors;
        public string roofStyle;
        public string facadeFamily;
        public string[] roomPlan;
        public string[] signatureDetails;
        public string collisionPolicy;
        public string interiorStatus;
    }

    [Serializable] public sealed class MissionEnvironmentVehicleArchetype
    {
        public string id;
        public string displayName;
        public float[] dimensionsMeters;
        public string role;
        public string silhouette;
        public string[] conditionVariants;
        public string runtimeModelStatus;
        public bool drivable;
        public bool interactable;
        public string collisionPolicy;
    }

    [Serializable] public sealed class MissionEnvironmentPropArchetype
    {
        public string id;
        public string category;
        public string materialFamily;
        public float[] dimensionsMeters;
        public string narrativeFunction;
        public bool collision;
        public string placementMode;
    }

    [Serializable] public sealed class MissionEnvironmentMission
    {
        public string missionId;
        public string displayName;
        public string designIntent;
        public int zoneCount;
        public MissionEnvironmentZone[] zones = Array.Empty<MissionEnvironmentZone>();
    }

    [Serializable] public sealed class MissionEnvironmentZone
    {
        public string zoneId;
        public string titleFa;
        public MissionEnvironmentNormalizedPoint centerNormalized;
        public float radiusMeters;
        public string density;
        public string traversalRole;
        public string tacticalRole;
        public string narrativeBeat;
        public MissionEnvironmentBuildingPlacement[] buildingPlacements = Array.Empty<MissionEnvironmentBuildingPlacement>();
        public MissionEnvironmentVehiclePlacement[] vehiclePlacements = Array.Empty<MissionEnvironmentVehiclePlacement>();
        public MissionEnvironmentPropGroup[] propGroups = Array.Empty<MissionEnvironmentPropGroup>();
        public string[] humanTraces = Array.Empty<string>();
        public string[] combatTraces = Array.Empty<string>();
        public string[] utilitySystems = Array.Empty<string>();
        public string lightingProfile;
        public string audioProfile;
        public string[] routeLinks = Array.Empty<string>();
    }

    [Serializable] public sealed class MissionEnvironmentNormalizedPoint
    {
        public float u;
        public float v;
    }

    [Serializable] public sealed class MissionEnvironmentBuildingPlacement
    {
        public string archetypeId;
        public float u;
        public float v;
        public float yaw;
        public string condition;
        public string accessIntent;
        public string[] roomPlan = Array.Empty<string>();
        public string[] interiorStoryDetails = Array.Empty<string>();
    }

    [Serializable] public sealed class MissionEnvironmentVehiclePlacement
    {
        public string archetypeId;
        public float u;
        public float v;
        public float yaw;
        public string condition;
        public string accessIntent;
        public bool drivable;
    }

    [Serializable] public sealed class MissionEnvironmentPropGroup
    {
        public string archetypeId;
        public int count;
        public string distribution;
        public float spreadMeters;
        public string condition;
        public string placementNote;
    }

    /// <summary>Releases runtime-generated combined geometry when its owning mission scene unloads.</summary>
    public sealed class MissionEnvironmentMeshLifetime : MonoBehaviour
    {
        private Mesh ownedMesh;
        private Mesh ownedCollisionMesh;

        public void Bind(Mesh mesh, Mesh collisionMesh)
        {
            ownedMesh = mesh;
            ownedCollisionMesh = collisionMesh;
        }

        private void OnDestroy()
        {
            if (ownedMesh) Object.Destroy(ownedMesh);
            if (ownedCollisionMesh) Object.Destroy(ownedCollisionMesh);
            ownedMesh = null;
            ownedCollisionMesh = null;
        }
    }

    /// <summary>
    /// Builds a bounded, deterministic environment blockout from authored mission data.
    /// Render geometry is combined into one renderer; structural walls and parked vehicles share
    /// one static MeshCollider/NavMesh source. Props remain visual-only. Multi-floor access and
    /// gameplay interactions are still gated by final prefab production.
    /// </summary>
    public static class CampaignMissionEnvironmentBlockout
    {
        private const string ResourcePath = "Campaign/MissionEnvironmentLayouts";
        private static MissionEnvironmentLayoutCollection cached;
        private static bool loadAttempted;
        private static Mesh unitCube;

        public static MissionEnvironmentLayoutCollection Content
        {
            get
            {
                if (loadAttempted) return cached;
                loadAttempted = true;
                TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
                if (!asset)
                {
                    Debug.LogWarning("Mission environment layouts are missing. Existing mission blockouts remain active.");
                    return null;
                }

                try
                {
                    cached = JsonUtility.FromJson<MissionEnvironmentLayoutCollection>(asset.text);
                    if (cached == null || cached.schemaVersion != 1)
                        cached = null;
                }
                catch (Exception exception)
                {
                    Debug.LogError("Mission environment layouts could not be parsed: " + exception.Message);
                    cached = null;
                }
                return cached;
            }
        }

        public static MissionEnvironmentMission Find(string missionId)
        {
            MissionEnvironmentLayoutCollection content = Content;
            if (content == null || content.missions == null || string.IsNullOrWhiteSpace(missionId))
                return null;
            for (int i = 0; i < content.missions.Length; i++)
            {
                MissionEnvironmentMission mission = content.missions[i];
                if (mission != null && string.Equals(mission.missionId, missionId, StringComparison.Ordinal))
                    return mission;
            }
            return null;
        }

        public static void Build(Transform parent, Material material, string missionId,
            CampaignMissionWorldProfile profile, List<NavMeshBuildSource> navMeshSources)
        {
            if (!parent || string.IsNullOrWhiteSpace(missionId)) return;
            MissionEnvironmentMission mission = Find(missionId);
            if (mission == null || mission.zones == null || mission.zones.Length == 0) return;

            MissionEnvironmentLayoutCollection catalog = Content;
            Dictionary<string, MissionEnvironmentBuildingArchetype> buildings =
                Index(catalog.buildingArchetypes, x => x.id);
            Dictionary<string, MissionEnvironmentVehicleArchetype> vehicles =
                Index(catalog.vehicleArchetypes, x => x.id);
            Dictionary<string, MissionEnvironmentPropArchetype> props =
                Index(catalog.propArchetypes, x => x.id);

            float worldWidth = profile != null && profile.applyRuntimeScale ? profile.widthMeters : 36f;
            float worldLength = profile != null && profile.applyRuntimeScale ? profile.lengthMeters : 288f;
            int maxBuildings = catalog.runtimeContract != null && catalog.runtimeContract.objectBudget != null
                ? Mathf.Max(1, catalog.runtimeContract.objectBudget.maxBuildingPlacementsPerMission) : 14;
            int maxVehicles = catalog.runtimeContract != null && catalog.runtimeContract.objectBudget != null
                ? Mathf.Max(0, catalog.runtimeContract.objectBudget.maxVehiclePlacementsPerMission) : 10;
            int maxProps = catalog.runtimeContract != null && catalog.runtimeContract.objectBudget != null
                ? Mathf.Max(0, catalog.runtimeContract.objectBudget.maxPropInstancesPerMission) : 220;
            var combine = new List<CombineInstance>(512);
            var collisionCombine = new List<CombineInstance>(256);
            int buildingCount = 0, vehicleCount = 0, propCount = 0;

            for (int zoneIndex = 0; zoneIndex < mission.zones.Length; zoneIndex++)
            {
                MissionEnvironmentZone zone = mission.zones[zoneIndex];
                if (zone == null || zone.centerNormalized == null) continue;
                float centerX = (Mathf.Clamp01(zone.centerNormalized.u) - 0.5f) * worldWidth;
                float centerZ = Mathf.Clamp01(zone.centerNormalized.v) * worldLength;
                int seed = StableHash(missionId + "|" + zone.zoneId);
                var random = new System.Random(seed);

                if (zone.buildingPlacements != null)
                {
                    for (int i = 0; i < zone.buildingPlacements.Length; i++)
                    {
                        MissionEnvironmentBuildingPlacement placement = zone.buildingPlacements[i];
                        if (placement == null || !buildings.TryGetValue(placement.archetypeId, out var archetype))
                            continue;
                        if (buildingCount >= maxBuildings) break;
                        AddBuilding(combine, collisionCombine, archetype, placement, worldWidth, worldLength);
                        buildingCount++;
                    }
                }

                if (zone.vehiclePlacements != null)
                {
                    for (int i = 0; i < zone.vehiclePlacements.Length; i++)
                    {
                        MissionEnvironmentVehiclePlacement placement = zone.vehiclePlacements[i];
                        if (placement == null || !vehicles.TryGetValue(placement.archetypeId, out var archetype))
                            continue;
                        if (vehicleCount >= maxVehicles) break;
                        AddVehicle(combine, collisionCombine, archetype, placement, worldWidth, worldLength);
                        vehicleCount++;
                    }
                }

                if (zone.propGroups == null) continue;
                for (int groupIndex = 0; groupIndex < zone.propGroups.Length; groupIndex++)
                {
                    MissionEnvironmentPropGroup group = zone.propGroups[groupIndex];
                    if (group == null || !props.TryGetValue(group.archetypeId, out var archetype)) continue;
                    int count = Mathf.Clamp(group.count, 0, 32);
                    for (int i = 0; i < count && propCount < maxProps; i++)
                    {
                        float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                        float radius = Mathf.Sqrt((float)random.NextDouble()) * Mathf.Max(0f, group.spreadMeters);
                        float x = Mathf.Clamp(centerX + Mathf.Cos(angle) * radius,
                            -worldWidth * 0.5f + 0.5f, worldWidth * 0.5f - 0.5f);
                        float z = Mathf.Clamp(centerZ + Mathf.Sin(angle) * radius,
                            0.5f, worldLength - 0.5f);
                        float[] dims = archetype.dimensionsMeters;
                        if (dims == null || dims.Length != 3) continue;
                        AddBox(combine, new Vector3(x, dims[1] * 0.5f, z),
                            new Vector3(dims[0], dims[1], dims[2]), 0f);
                        propCount++;
                    }
                }
            }

            if (combine.Count == 0) return;
            Mesh mesh = new Mesh { name = "MissionEnvironment_" + missionId, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(combine.ToArray(), true, true, false);
            mesh.RecalculateBounds();
            Mesh collisionMesh = null;
            if (collisionCombine.Count > 0)
            {
                collisionMesh = new Mesh { name = "MissionEnvironmentCollision_" + missionId, indexFormat = IndexFormat.UInt32 };
                collisionMesh.CombineMeshes(collisionCombine.ToArray(), true, true, false);
                collisionMesh.RecalculateBounds();
            }
            int maxVertices = catalog.runtimeContract != null && catalog.runtimeContract.objectBudget != null
                ? Mathf.Max(1024, catalog.runtimeContract.objectBudget.maxCombinedMeshVertices) : 60000;
            if (mesh.vertexCount > maxVertices || (collisionMesh && collisionMesh.vertexCount > maxVertices))
            {
                int collisionVertices = collisionMesh ? collisionMesh.vertexCount : 0;
                Debug.LogWarning("Mission environment blockout exceeded its authored vertex budget: " +
                    missionId + " (visual " + mesh.vertexCount + ", collision " + collisionVertices +
                    ", limit " + maxVertices + ").");
                Object.Destroy(mesh);
                if (collisionMesh) Object.Destroy(collisionMesh);
                return;
            }

            Transform root = new GameObject("Mission environment production blockout - " + missionId).transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one;
            GameObject combined = new GameObject("Combined static environment silhouettes");
            combined.transform.SetParent(root, false);
            MeshFilter filter = combined.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            combined.AddComponent<MissionEnvironmentMeshLifetime>().Bind(mesh, collisionMesh);
            if (collisionMesh)
            {
                MeshCollider meshCollider = combined.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = collisionMesh;
                meshCollider.convex = false;
                if (navMeshSources != null)
                    navMeshSources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Mesh,
                        sourceObject = collisionMesh,
                        transform = combined.transform.localToWorldMatrix,
                        area = 1 // Not Walkable: vehicle roofs and wall tops must never become AI navigation surfaces.
                    });
            }
            MeshRenderer renderer = combined.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Debug.Log("Mission environment blockout built for " + missionId + ": " +
                buildingCount + " building shells, " + vehicleCount + " vehicle silhouettes, " +
                propCount + " set-dressing silhouettes; structural walls and parked vehicles share one static mesh collider and NavMesh source. Multi-floor access and interactions remain authored-only.");
        }

        private static void AddBuilding(List<CombineInstance> combine, List<CombineInstance> collisionCombine,
            MissionEnvironmentBuildingArchetype archetype, MissionEnvironmentBuildingPlacement placement,
            float worldWidth, float worldLength)
        {
            if (archetype.footprintMeters == null || archetype.footprintMeters.Length != 2 ||
                archetype.footprintMeters[0] <= 0f || archetype.footprintMeters[1] <= 0f ||
                archetype.heightMeters <= 0f) return;

            float width = archetype.footprintMeters[0], depth = archetype.footprintMeters[1];
            float height = archetype.heightMeters;
            float x = (Mathf.Clamp01(placement.u) - 0.5f) * worldWidth;
            float z = Mathf.Clamp01(placement.v) * worldLength;
            float yaw = placement.yaw;
            AddBox(combine, new Vector3(x, 0.08f, z), new Vector3(width, 0.16f, depth), yaw);
            AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.5f, z, 0f, 0f, -depth * 0.5f + 0.09f, yaw),
                new Vector3(width, height, 0.18f), yaw);
            AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.5f, z, 0f, 0f, depth * 0.5f - 0.09f, yaw),
                new Vector3(width, height, 0.18f), yaw);
            AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.5f, z, -width * 0.5f + 0.09f, 0f, 0f, yaw),
                new Vector3(0.18f, height, depth), yaw);
            AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.5f, z, width * 0.5f - 0.09f, 0f, 0f, yaw),
                new Vector3(0.18f, height, depth), yaw);

            // The front facade is split around a door opening; static wall collision and NavMesh
            // geometry preserve a traversable ground-level entry into the shell.
            AddBoxBoth(combine, collisionCombine, Offset(x, 1.15f, z, -width * 0.29f, 0f, -depth * 0.5f, yaw),
                new Vector3(width * 0.42f, 2.3f, 0.18f), yaw);
            AddBoxBoth(combine, collisionCombine, Offset(x, 1.15f, z, width * 0.29f, 0f, -depth * 0.5f, yaw),
                new Vector3(width * 0.42f, 2.3f, 0.18f), yaw);
            int floors = Mathf.Clamp(archetype.floors, 1, 5);
            for (int floor = 1; floor < floors; floor++)
            {
                float floorY = height * floor / floors;
                AddBox(combine, new Vector3(x, floorY, z),
                    new Vector3(width * 0.94f, 0.12f, depth * 0.94f), yaw);
            }

            if (string.Equals(archetype.roofStyle, "gable", StringComparison.Ordinal))
            {
                AddBox(combine, Offset(x, height + 0.18f, z, -width * 0.22f, 0f, 0f, yaw),
                    new Vector3(width * 0.62f, 0.18f, depth * 1.06f), yaw);
                AddBox(combine, Offset(x, height + 0.18f, z, width * 0.22f, 0f, 0f, yaw),
                    new Vector3(width * 0.62f, 0.18f, depth * 1.06f), yaw);
                AddBox(combine, new Vector3(x, height + 0.42f, z),
                    new Vector3(0.16f, 0.24f, depth * 1.08f), yaw);
            }
            else
            {
                AddBox(combine, new Vector3(x, height - 0.12f, z),
                    new Vector3(width * 1.06f, 0.24f, depth * 1.06f), yaw);
            }

            int interiorDividers = Mathf.Clamp(archetype.roomPlan != null ? archetype.roomPlan.Length - 1 : 0, 0, 3);
            for (int i = 0; i < interiorDividers; i++)
            {
                float offset = (i - (interiorDividers - 1) * 0.5f) * depth * 0.18f;
                float partitionY = height * 0.35f;
                float partitionHeight = height * 0.70f;
                // Two partition wings leave a deliberate central passage into the next room.
                AddBoxBoth(combine, collisionCombine,
                    Offset(x, partitionY, z, -width * 0.22f, 0f, offset, yaw),
                    new Vector3(width * 0.24f, partitionHeight, 0.12f), yaw);
                AddBoxBoth(combine, collisionCombine,
                    Offset(x, partitionY, z, width * 0.22f, 0f, offset, yaw),
                    new Vector3(width * 0.24f, partitionHeight, 0.12f), yaw);
            }
        }

        private static void AddVehicle(List<CombineInstance> combine, List<CombineInstance> collisionCombine,
            MissionEnvironmentVehicleArchetype archetype, MissionEnvironmentVehiclePlacement placement,
            float worldWidth, float worldLength)
        {
            if (archetype.dimensionsMeters == null || archetype.dimensionsMeters.Length != 3) return;
            float length = archetype.dimensionsMeters[0];
            float width = archetype.dimensionsMeters[1];
            float height = archetype.dimensionsMeters[2];
            if (length <= 0f || width <= 0f || height <= 0f) return;
            float x = (Mathf.Clamp01(placement.u) - 0.5f) * worldWidth;
            float z = Mathf.Clamp01(placement.v) * worldLength;
            float yaw = placement.yaw;
            string silhouette = archetype.silhouette ?? "truck";
            if (string.Equals(silhouette, "boat", StringComparison.Ordinal))
            {
                AddBoxBoth(combine, collisionCombine, new Vector3(x, height * 0.28f, z),
                    new Vector3(width * 0.82f, height * 0.38f, length * 0.94f), yaw);
                AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.56f, z, 0f, 0f, length * 0.12f, yaw),
                    new Vector3(width * 0.50f, height * 0.36f, length * 0.36f), yaw);
                AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.42f, z, 0f, 0f, -length * 0.34f, yaw),
                    new Vector3(width * 0.28f, height * 0.22f, length * 0.18f), yaw);
                AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.55f, z, 0f, 0f, length * 0.42f, yaw),
                    new Vector3(width * 0.10f, height * 0.55f, 0.10f), yaw);
            }
            else if (string.Equals(silhouette, "trailer", StringComparison.Ordinal))
            {
                AddBoxBoth(combine, collisionCombine, new Vector3(x, height * 0.42f, z),
                    new Vector3(width * 0.94f, height * 0.24f, length * 0.88f), yaw);
                AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.72f, z, 0f, 0f, -length * 0.08f, yaw),
                    new Vector3(width * 0.78f, height * 0.52f, length * 0.64f), yaw);
                AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.18f, z, 0f, 0f, length * 0.55f, yaw),
                    new Vector3(0.12f, 0.12f, length * 0.28f), yaw);
                for (int side = -1; side <= 1; side += 2)
                    AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.18f, z, side * width * 0.48f, 0f, 0f, yaw),
                        new Vector3(0.22f, height * 0.30f, length * 0.18f), yaw);
            }
            else if (string.Equals(silhouette, "forklift", StringComparison.Ordinal))
            {
                AddBoxBoth(combine, collisionCombine, new Vector3(x, height * 0.30f, z),
                    new Vector3(width * 0.88f, height * 0.44f, length * 0.74f), yaw);
                AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.67f, z, 0f, 0f, -length * 0.10f, yaw),
                    new Vector3(width * 0.72f, height * 0.44f, length * 0.42f), yaw);
                AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.63f, z, 0f, 0f, -length * 0.44f, yaw),
                    new Vector3(width * 0.10f, height * 0.88f, 0.12f), yaw);
                for (int side = -1; side <= 1; side += 2)
                    AddBoxBoth(combine, collisionCombine, Offset(x, 0.08f, z, side * width * 0.12f, 0f, -length * 0.62f, yaw),
                        new Vector3(width * 0.12f, 0.10f, length * 0.48f), yaw);
            }
            else if (string.Equals(silhouette, "crawler", StringComparison.Ordinal))
            {
                AddBoxBoth(combine, collisionCombine, new Vector3(x, height * 0.34f, z),
                    new Vector3(width * 0.68f, height * 0.46f, length * 0.86f), yaw);
                AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.68f, z, 0f, 0f, length * 0.08f, yaw),
                    new Vector3(width * 0.62f, height * 0.42f, length * 0.42f), yaw);
                for (int side = -1; side <= 1; side += 2)
                    AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.22f, z, side * width * 0.40f, 0f, 0f, yaw),
                        new Vector3(width * 0.18f, height * 0.42f, length * 0.90f), yaw);
            }
            else
            {
                AddBoxBoth(combine, collisionCombine, new Vector3(x, height * 0.32f, z),
                    new Vector3(width * 0.82f, height * 0.46f, length * 0.88f), yaw);
                AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.72f, z, 0f, 0f, length * 0.08f, yaw),
                    new Vector3(width * 0.76f, height * 0.42f, length * 0.48f), yaw);
                AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.56f, z, 0f, 0f, -length * 0.31f, yaw),
                    new Vector3(width * 0.8f, height * 0.28f, length * 0.22f), yaw);
                for (int side = -1; side <= 1; side += 2)
                for (int axle = -1; axle <= 1; axle += 2)
                    AddBoxBoth(combine, collisionCombine, Offset(x, height * 0.22f, z, side * width * 0.48f, 0f,
                        axle * length * 0.29f, yaw),
                        new Vector3(0.24f, height * 0.36f, length * 0.16f), yaw);
            }
        }

        private static Vector3 Offset(float x, float y, float z, float offsetX, float offsetY,
            float offsetZ, float yaw)
        {
            Vector3 rotated = Quaternion.Euler(0f, yaw, 0f) * new Vector3(offsetX, offsetY, offsetZ);
            return new Vector3(x + rotated.x, y + rotated.y, z + rotated.z);
        }

        private static void AddBox(List<CombineInstance> combine, Vector3 position,
            Vector3 scale, float yaw)
        {
            Mesh cube = UnitCube;
            if (!cube) return;
            combine.Add(new CombineInstance
            {
                mesh = cube,
                transform = Matrix4x4.TRS(position, Quaternion.Euler(0f, yaw, 0f), scale)
            });
        }

        private static void AddBoxBoth(List<CombineInstance> render, List<CombineInstance> collision,
            Vector3 position, Vector3 scale, float yaw)
        {
            AddBox(render, position, scale, yaw);
            AddBox(collision, position, scale, yaw);
        }

        private static Mesh UnitCube
        {
            get
            {
                if (unitCube) return unitCube;
                GameObject temporary = GameObject.CreatePrimitive(PrimitiveType.Cube);
                temporary.name = "Temporary unit-cube mesh source";
                temporary.hideFlags = HideFlags.HideAndDontSave;
                MeshFilter filter = temporary.GetComponent<MeshFilter>();
                MeshRenderer renderer = temporary.GetComponent<MeshRenderer>();
                Collider collider = temporary.GetComponent<Collider>();
                if (renderer) renderer.enabled = false;
                if (collider) collider.enabled = false;
                unitCube = filter ? filter.sharedMesh : null;
                Object.Destroy(temporary);
                return unitCube;
            }
        }

        private static Dictionary<string, T> Index<T>(T[] values, Func<T, string> keySelector)
        {
            var result = new Dictionary<string, T>(StringComparer.Ordinal);
            if (values == null) return result;
            for (int i = 0; i < values.Length; i++)
            {
                T value = values[i];
                if (ReferenceEquals(value, null)) continue;
                string key = keySelector(value);
                if (!string.IsNullOrWhiteSpace(key) && !result.ContainsKey(key))
                    result.Add(key, value);
            }
            return result;
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                uint hash = 2166136261;
                for (int i = 0; i < value.Length; i++)
                {
                    hash ^= value[i];
                    hash *= 16777619;
                }
                return (int)(hash & 0x7fffffff);
            }
        }
    }
}
