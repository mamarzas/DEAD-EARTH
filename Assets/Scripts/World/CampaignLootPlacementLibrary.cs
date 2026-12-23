using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.World
{
    [Serializable] public sealed class CampaignLootPlacementCatalog
    {
        public int schemaVersion;
        public CampaignLootPlacementRules placementRules;
        public CampaignLootItemArchetype[] itemArchetypes = Array.Empty<CampaignLootItemArchetype>();
        public CampaignMissionLoot[] missions = Array.Empty<CampaignMissionLoot>();
    }

    [Serializable] public sealed class CampaignLootPlacementRules
    {
        public float minEnemyPatrolClearanceM;
        public float minObjectiveClearanceM;
        public float minLootSpacingM;
        public bool avoidNavMeshBlocker;
        public bool avoidSpawnAndExtraction;
        public bool deterministicByPickupId;
        public string respawnPolicy;
        public int maxPickupsPerMission;
        public bool noMandatoryPickupForCriticalPath;
        public bool storyEvidenceRequiresIndependentCorroboration;
    }

    [Serializable] public sealed class CampaignLootItemArchetype
    {
        public string itemId;
        public string category;
        public string rarity;
        public int stack;
        public float unitMassKg;
        public float[] dimensionsM;
        public string container;
        public string silhouette;
        public string material;
        public string pickupAnimation;
    }

    [Serializable] public sealed class CampaignMissionLoot
    {
        public string missionId;
        public string environment;
        public CampaignLootPlacement[] placements = Array.Empty<CampaignLootPlacement>();
    }

    [Serializable] public sealed class CampaignLootPlacement
    {
        public string pickupId;
        public string itemId;
        public int quantity;
        public float x;
        public float z;
        public float yOffset;
        public float yaw;
        public string placement;
        public string visibility;
        public string enemyRisk;
        public string rewardRole;
        public float[] containerDimensionsM;
        public string animation;
    }

    /// <summary>Loads stable contextual loot placements and spawns pickups through the existing inventory/save path.</summary>
    public static class CampaignLootPlacementLibrary
    {
        private const string ResourcePath = "Campaign/LootPlacementCatalog";
        private static CampaignLootPlacementCatalog cached;
        private static bool loadAttempted;
        private static Dictionary<string, CampaignLootItemArchetype> archetypes;

        public static CampaignLootPlacementCatalog Content
        {
            get
            {
                if (loadAttempted) return cached;
                loadAttempted = true;
                TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
                if (!asset)
                {
                    Debug.LogWarning("Campaign loot catalogue is missing. Existing authored pickups remain available.");
                    return null;
                }

                try
                {
                    cached = JsonUtility.FromJson<CampaignLootPlacementCatalog>(asset.text);
                    if (cached == null || cached.schemaVersion != 1) cached = null;
                    if (cached != null) BuildArchetypeIndex();
                }
                catch (Exception exception)
                {
                    cached = null;
                    Debug.LogError("Campaign loot catalogue could not be parsed: " + exception.Message);
                }
                return cached;
            }
        }

        public static int SpawnForMission(Transform parent, string missionId, Func<Vector3, Vector3> mapPosition)
        {
            if (!parent || string.IsNullOrWhiteSpace(missionId)) return 0;
            CampaignLootPlacementCatalog catalog = Content;
            if (catalog == null || catalog.missions == null || archetypes == null) return 0;

            CampaignMissionLoot mission = null;
            for (int i = 0; i < catalog.missions.Length; i++)
            {
                if (catalog.missions[i] != null &&
                    string.Equals(catalog.missions[i].missionId, missionId, StringComparison.Ordinal))
                {
                    mission = catalog.missions[i];
                    break;
                }
            }
            if (mission == null || mission.placements == null) return 0;

            int budget = catalog.placementRules != null
                ? Mathf.Clamp(catalog.placementRules.maxPickupsPerMission, 1, 24)
                : 8;
            int spawned = 0;
            var stableIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < mission.placements.Length && spawned < budget; i++)
            {
                CampaignLootPlacement placement = mission.placements[i];
                if (placement == null || string.IsNullOrWhiteSpace(placement.pickupId) ||
                    string.IsNullOrWhiteSpace(placement.itemId) || placement.quantity < 1 ||
                    !stableIds.Add(placement.pickupId) ||
                    !archetypes.TryGetValue(placement.itemId, out CampaignLootItemArchetype archetype))
                    continue;

                Vector3 local = new Vector3(placement.x, 0f, placement.z);
                Vector3 position = mapPosition != null ? mapPosition(local) : local;
                position.y += Mathf.Clamp(placement.yOffset, 0f, 2f);
                float[] dimensions = placement.containerDimensionsM != null &&
                    placement.containerDimensionsM.Length == 3
                    ? placement.containerDimensionsM
                    : archetype.dimensionsM;

                RuntimeLootFactory.CreateCatalogPickup(parent, position, placement.yaw,
                    placement.pickupId, archetype.itemId, placement.quantity, dimensions, placement.animation);
                spawned++;
            }
            return spawned;
        }

        private static void BuildArchetypeIndex()
        {
            archetypes = new Dictionary<string, CampaignLootItemArchetype>(StringComparer.Ordinal);
            if (cached == null || cached.itemArchetypes == null) return;
            for (int i = 0; i < cached.itemArchetypes.Length; i++)
            {
                CampaignLootItemArchetype item = cached.itemArchetypes[i];
                if (item == null || string.IsNullOrWhiteSpace(item.itemId) ||
                    archetypes.ContainsKey(item.itemId)) continue;
                archetypes.Add(item.itemId, item);
            }
        }
    }
}
