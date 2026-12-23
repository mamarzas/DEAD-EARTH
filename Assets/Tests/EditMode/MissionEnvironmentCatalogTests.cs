using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using DeadEarth.Story;
using DeadEarth.World;

namespace DeadEarth.Tests
{
    public sealed class MissionEnvironmentCatalogTests
    {
        [Test]
        public void EnvironmentCatalogueMatchesAllCampaignMissions()
        {
            MissionEnvironmentLayoutCollection catalog = CampaignMissionEnvironmentBlockout.Content;
            Assert.IsNotNull(catalog);
            Assert.AreEqual(1, catalog.schemaVersion);
            Assert.AreEqual(15, catalog.missions.Length);
            Assert.AreEqual(CampaignContent.Missions.Length, catalog.missions.Length);

            for (int i = 0; i < CampaignContent.Missions.Length; i++)
            {
                Assert.AreEqual(CampaignContent.Missions[i].id, catalog.missions[i].missionId);
                Assert.AreEqual(5, catalog.missions[i].zones.Length);
            }
        }

        [Test]
        public void EveryEnvironmentPlacementResolvesToAnArchetype()
        {
            MissionEnvironmentLayoutCollection catalog = CampaignMissionEnvironmentBlockout.Content;
            var buildings = new HashSet<string>();
            var vehicles = new HashSet<string>();
            var props = new HashSet<string>();
            foreach (MissionEnvironmentBuildingArchetype item in catalog.buildingArchetypes)
                buildings.Add(item.id);
            foreach (MissionEnvironmentVehicleArchetype item in catalog.vehicleArchetypes)
                vehicles.Add(item.id);
            foreach (MissionEnvironmentPropArchetype item in catalog.propArchetypes)
                props.Add(item.id);

            foreach (MissionEnvironmentMission mission in catalog.missions)
            foreach (MissionEnvironmentZone zone in mission.zones)
            {
                Assert.IsNotNull(zone.narrativeBeat);
                Assert.GreaterOrEqual(zone.humanTraces.Length, 2);
                foreach (MissionEnvironmentBuildingPlacement placement in zone.buildingPlacements)
                    Assert.IsTrue(buildings.Contains(placement.archetypeId), mission.missionId + "/" + placement.archetypeId);
                foreach (MissionEnvironmentVehiclePlacement placement in zone.vehiclePlacements)
                    Assert.IsTrue(vehicles.Contains(placement.archetypeId), mission.missionId + "/" + placement.archetypeId);
                foreach (MissionEnvironmentPropGroup group in zone.propGroups)
                    Assert.IsTrue(props.Contains(group.archetypeId), mission.missionId + "/" + group.archetypeId);
            }
        }

        [Test]
        public void LootCatalogueCoversAllMissionsWithUniquePersistentPickupIds()
        {
            CampaignLootPlacementCatalog catalog = CampaignLootPlacementLibrary.Content;
            Assert.IsNotNull(catalog);
            Assert.AreEqual(15, catalog.missions.Length);
            var ids = new HashSet<string>();
            for (int i = 0; i < catalog.missions.Length; i++)
            {
                CampaignMissionLoot mission = catalog.missions[i];
                Assert.AreEqual(CampaignContent.Missions[i].id, mission.missionId);
                Assert.GreaterOrEqual(mission.placements.Length, 3);
                foreach (CampaignLootPlacement placement in mission.placements)
                    Assert.IsTrue(ids.Add(placement.pickupId), "Duplicate pickup ID: " + placement.pickupId);
            }
            Assert.GreaterOrEqual(ids.Count, 45);
        }

        [Test]
        public void RuntimeBlockoutBuildsColliderAndNavMeshSourceForEveryMission()
        {
            var root = new GameObject("Mission environment integration test");
            var sources = new List<UnityEngine.AI.NavMeshBuildSource>();
            try
            {
                foreach (CampaignMission mission in CampaignContent.Missions)
                {
                    CampaignMissionWorldProfile profile = CampaignMissionWorldProfileLibrary.Find(mission.id);
                    CampaignMissionEnvironmentBlockout.Build(root.transform, null, mission.id, profile, sources);
                }

                Assert.AreEqual(CampaignContent.Missions.Length, root.transform.childCount);
                Assert.AreEqual(CampaignContent.Missions.Length, sources.Count);
                foreach (Transform missionRoot in root.transform)
                {
                    MeshFilter filter = missionRoot.GetComponentInChildren<MeshFilter>();
                    MeshCollider collider = missionRoot.GetComponentInChildren<MeshCollider>();
                    Assert.IsNotNull(filter, missionRoot.name + " must have a visual mesh.");
                    Assert.IsNotNull(filter.sharedMesh);
                    Assert.IsNotNull(collider, missionRoot.name + " must have a static collision mesh.");
                    Assert.IsNotNull(collider.sharedMesh);
                    Assert.IsNotNull(missionRoot.GetComponentInChildren<MissionEnvironmentMeshLifetime>());
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RuntimeLootSpawnerCreatesInteractablePickupsForEveryMission()
        {
            var root = new GameObject("Mission loot integration test");
            try
            {
                CampaignLootPlacementCatalog catalog = CampaignLootPlacementLibrary.Content;
                foreach (CampaignMissionLoot mission in catalog.missions)
                {
                    int spawned = CampaignLootPlacementLibrary.SpawnForMission(root.transform, mission.missionId, p => p);
                    Assert.AreEqual(mission.placements.Length, spawned, mission.missionId + " spawn count.");
                }

                WorldLootPickup[] pickups = root.GetComponentsInChildren<WorldLootPickup>(true);
                int expected = 0;
                foreach (CampaignMissionLoot mission in catalog.missions) expected += mission.placements.Length;
                Assert.AreEqual(expected, pickups.Length);
                foreach (WorldLootPickup pickup in pickups)
                {
                    Assert.IsNotNull(pickup.GetComponent<BoxCollider>(), pickup.PickupId + " must be interactable by physics probes.");
                    Assert.IsTrue(pickup.GetComponent<BoxCollider>().enabled);
                    Assert.IsNotEmpty(pickup.PickupId);
                    Assert.IsNotEmpty(pickup.ItemId);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void GreyboxContractDoesNotClaimFunctionalInteriorsOrVehicles()
        {
            MissionEnvironmentLayoutCollection catalog = CampaignMissionEnvironmentBlockout.Content;
            Assert.IsTrue(catalog.runtimeContract.collisionEnabled);
            Assert.IsFalse(catalog.runtimeContract.enterableInteriors);
            Assert.IsFalse(catalog.runtimeContract.drivableVehicles);
            Assert.IsFalse(catalog.runtimeContract.gameplayInteractions);
            StringAssert.Contains("building wall shells", catalog.runtimeContract.collisionScope);
        }
    }
}
