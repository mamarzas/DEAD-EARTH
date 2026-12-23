using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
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

    /// <summary>
    /// Builds a bounded, deterministic visual environment blockout from authored mission data.
    /// Geometry is combined into one renderer and deliberately has no colliders or gameplay
    /// interactions. Authored room plans and access intent remain available for prefab production.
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
            CampaignMissionWorldProfile profile)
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

            float scaleX = profile != null && profile.applyRuntimeScale ? profile.ScaleX : 1f;
            float scaleZ = profile != null && profile.applyRuntimeScale ? profile.ScaleZ : 1f;
            var combine = new List<CombineInstance>(512);
            int buildingCount = 0, vehicleCount = 0, propCount = 0;

            for (int zoneIndex = 0; zoneIndex < mission.zones.Length; zoneIndex++)
            {
                MissionEnvironmentZone zone = mission.zones[zoneIndex];
                if (zone == null || zone.centerNormalized == null) continue;
                float centerX = (Mathf.Clamp01(zone.centerNormalized.u) - 0.5f) * 36f;
                float centerZ = Mathf.Clamp01(zone.centerNormalized.v) * 288f;
                int seed = StableHash(missionId + "|" + zone.zoneId);
                var random = new System.Random(seed);

                if (zone.buildingPlacements != null)
                {
                    for (int i = 0; i < zone.buildingPlacements.Length; i++)
                    {
                        MissionEnvironmentBuildingPlacement placement = zone.buildingPlacements[i];
                        if (placement == null || !buildings.TryGetValue(placement.archetypeId, out var archetype))
                            continue;
                        if (buildingCount >= catalog.runtimeContract.objectBudget.maxBuildingPlacementsPerMission)
                            break;
                        AddBuilding(combine, archetype, placement, scaleX, scaleZ);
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
                        if (vehicleCount >= catalog.runtimeContract.objectBudget.maxVehiclePlacementsPerMission)
                            break;
                        AddVehicle(combine, archetype, placement, scaleX, scaleZ);
                        vehicleCount++;
                    }
                }

                if (zone.propGroups == null) continue;
                for (int groupIndex = 0; groupIndex < zone.propGroups.Length; groupIndex++)
                {
                    MissionEnvironmentPropGroup group = zone.propGroups[groupIndex];
                    if (group == null || !props.TryGetValue(group.archetypeId, out var archetype)) continue;
                    int count = Mathf.Clamp(group.count, 0, 32);
                    for (int i = 0; i < count && propCount < catalog.runtimeContract.objectBudget.maxPropInstancesPerMission; i++)
                    {
                        float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                        float radius = Mathf.Sqrt((float)random.NextDouble()) * Mathf.Max(0f, group.spreadMeters);
                        float x = centerX + Mathf.Cos(angle) * radius / scaleX;
                        float z = centerZ + Mathf.Sin(angle) * radius / scaleZ;
                        float[] dims = archetype.dimensionsMeters;
                        if (dims == null || dims.Length != 3) continue;
                        AddBox(combine, new Vector3(x, dims[1] * 0.5f, z),
                            new Vector3(dims[0] / scaleX, dims[1], dims[2] / scaleZ), 0f);
                        propCount++;
                    }
                }
            }

            if (combine.Count == 0) return;
            Mesh mesh = new Mesh { name = "MissionEnvironment_" + missionId, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(combine.ToArray(), true, true, false);
            mesh.RecalculateBounds();
            int maxVertices = Mathf.Max(1024, catalog.runtimeContract.objectBudget.maxCombinedMeshVertices);
            if (mesh.vertexCount > maxVertices)
            {
                Debug.LogWarning("Mission environment blockout exceeded its authored vertex budget: " +
                    missionId + " (" + mesh.vertexCount + "/" + maxVertices + ").");
                Object.Destroy(mesh);
                return;
            }

            Transform root = new GameObject("Mission environment production blockout - " + missionId).transform;
            root.SetParent(parent, false);
            root.localScale = new Vector3(scaleX, 1f, scaleZ);
            GameObject combined = new GameObject("Combined static environment silhouettes");
            combined.transform.SetParent(root, false);
            MeshFilter filter = combined.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = combined.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Debug.Log("Mission environment blockout built for " + missionId + ": " +
                buildingCount + " building shells, " + vehicleCount + " vehicle silhouettes, " +
                propCount + " set-dressing silhouettes in one combined renderer. Interiors, collisions and interaction remain authored-only.");
        }

        private static void AddBuilding(List<CombineInstance> combine,
            MissionEnvironmentBuildingArchetype archetype, MissionEnvironmentBuildingPlacement placement,
            float scaleX, float scaleZ)
        {
            if (archetype.footprintMeters == null || archetype.footprintMeters.Length != 2 ||
                archetype.footprintMeters[0] <= 0f || archetype.footprintMeters[1] <= 0f ||
                archetype.heightMeters <= 0f) return;

            float width = archetype.footprintMeters[0], depth = archetype.footprintMeters[1];
            float height = archetype.heightMeters;
            float x = (Mathf.Clamp01(placement.u) - 0.5f) * 36f;
            float z = Mathf.Clamp01(placement.v) * 288f;
            float yaw = placement.yaw;
            AddBox(combine, new Vector3(x, 0.08f, z), new Vector3(width / scaleX, 0.16f, depth / scaleZ), yaw);
            AddBox(combine, new Vector3(x, height * 0.5f, z - depth * 0.5f + 0.09f / scaleZ),
                new Vector3(width / scaleX, height, 0.18f / scaleZ), yaw);
            AddBox(combine, new Vector3(x, height * 0.5f, z + depth * 0.5f - 0.09f / scaleZ),
                new Vector3(width / scaleX, height, 0.18f / scaleZ), yaw);
            AddBox(combine, new Vector3(x - width * 0.5f + 0.09f / scaleX, height * 0.5f, z),
                new Vector3(0.18f / scaleX, height, depth / scaleZ), yaw);
            AddBox(combine, new Vector3(x + width * 0.5f - 0.09f / scaleX, height * 0.5f, z),
                new Vector3(0.18f / scaleX, height, depth / scaleZ), yaw);

            // The front facade is split around a door opening so the building reads as a place,
            // not a solid cube. These are visual blockout meshes only, not walkable interiors.
            AddBox(combine, new Vector3(x - width * 0.29f, 1.15f, z - depth * 0.5f),
                new Vector3(width * 0.42f / scaleX, 2.3f, 0.18f / scaleZ), yaw);
            AddBox(combine, new Vector3(x + width * 0.29f, 1.15f, z - depth * 0.5f),
                new Vector3(width * 0.42f / scaleX, 2.3f, 0.18f / scaleZ), yaw);
            AddBox(combine, new Vector3(x, height - 0.12f, z),
                new Vector3(width * 1.06f / scaleX, 0.24f, depth * 1.06f / scaleZ), yaw);

            int interiorDividers = Mathf.Clamp(archetype.roomPlan != null ? archetype.roomPlan.Length - 1 : 0, 0, 3);
            for (int i = 0; i < interiorDividers; i++)
            {
                float offset = (i - (interiorDividers - 1) * 0.5f) * depth * 0.18f;
                AddBox(combine, new Vector3(x, Mathf.Min(2.1f, height * 0.48f), z + offset),
                    new Vector3(width * 0.68f / scaleX, 0.12f, 0.12f / scaleZ), yaw);
            }
        }

        private static void AddVehicle(List<CombineInstance> combine,
            MissionEnvironmentVehicleArchetype archetype, MissionEnvironmentVehiclePlacement placement,
            float scaleX, float scaleZ)
        {
            if (archetype.dimensionsMeters == null || archetype.dimensionsMeters.Length != 3) return;
            float length = archetype.dimensionsMeters[0];
            float width = archetype.dimensionsMeters[1];
            float height = archetype.dimensionsMeters[2];
            if (length <= 0f || width <= 0f || height <= 0f) return;
            float x = (Mathf.Clamp01(placement.u) - 0.5f) * 36f;
            float z = Mathf.Clamp01(placement.v) * 288f;
            float yaw = placement.yaw;
            AddBox(combine, new Vector3(x, height * 0.32f, z),
                new Vector3(width * 0.82f / scaleX, height * 0.46f, length * 0.88f / scaleZ), yaw);
            AddBox(combine, new Vector3(x, height * 0.72f, z + length * 0.08f / scaleZ),
                new Vector3(width * 0.76f / scaleX, height * 0.42f, length * 0.48f / scaleZ), yaw);
            AddBox(combine, new Vector3(x, height * 0.56f, z - length * 0.31f / scaleZ),
                new Vector3(width * 0.8f / scaleX, height * 0.28f, length * 0.22f / scaleZ), yaw);
            for (int side = -1; side <= 1; side += 2)
            for (int axle = -1; axle <= 1; axle += 2)
                AddBox(combine, new Vector3(x + side * width * 0.48f / scaleX, height * 0.22f,
                    z + axle * length * 0.29f / scaleZ),
                    new Vector3(0.24f / scaleX, height * 0.36f, length * 0.16f / scaleZ), yaw);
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

        private static Mesh UnitCube
        {
            get
            {
                if (unitCube) return unitCube;
                GameObject temporary = GameObject.CreatePrimitive(PrimitiveType.Cube);
                MeshFilter filter = temporary.GetComponent<MeshFilter>();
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
                if (value == null) continue;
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
