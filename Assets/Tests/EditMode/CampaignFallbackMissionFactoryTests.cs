using System.Collections.Generic;
using NUnit.Framework;
using DeadEarth.Story;
using DeadEarth.App;
using DeadEarth.World;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class CampaignFallbackMissionFactoryTests
    {
        [Test]
        public void EveryCatalogMissionReceivesExactlyItsAuthoredObjectiveIds()
        {
            foreach (CampaignMission mission in CampaignContent.Missions)
            {
                LandingData.Task[] targets = CampaignFallbackMissionFactory.BuildTargets(mission);
                Assert.AreEqual(mission.objectiveIds.Length, targets.Length, mission.id);

                for (int i = 0; i < targets.Length; i++)
                {
                    Assert.AreEqual(mission.objectiveIds[i], targets[i].id, mission.id);
                    Assert.IsNotEmpty(targets[i].model, mission.id + " / " + targets[i].id);
                    Assert.IsNotEmpty(targets[i].en, mission.id + " / " + targets[i].id);
                    Assert.IsNotEmpty(targets[i].fa, mission.id + " / " + targets[i].id);
                    Assert.IsFalse(float.IsNaN(targets[i].x) || float.IsInfinity(targets[i].x));
                    Assert.IsFalse(float.IsNaN(targets[i].z) || float.IsInfinity(targets[i].z));
                    Assert.That(targets[i].x, Is.InRange(-18f, 18f));
                    Assert.That(targets[i].z, Is.InRange(0f, 283f));
                }
            }
        }


        [Test]
        public void MissingChapterScenesReuseTheFirstPlayableChapter()
        {
            string resolved = GameFlowController.ResolveSceneOrFallback(
                "Chapter04", "Chapter01", scene => scene == "Chapter01");
            Assert.AreEqual("Chapter01", resolved);
        }

        [Test]
        public void ExistingChapterSceneIsNeverReplaced()
        {
            string resolved = GameFlowController.ResolveSceneOrFallback(
                "Chapter03", "Chapter01", scene => scene == "Chapter03" || scene == "Chapter01");
            Assert.AreEqual("Chapter03", resolved);
        }

        [Test]
        public void UnknownNonChapterSceneDoesNotSilentlyLoadGameplay()
        {
            string resolved = GameFlowController.ResolveSceneOrFallback(
                "Credits", "Chapter01", scene => scene == "Chapter01");
            Assert.IsEmpty(resolved);
        }

        [Test]
        public void CheckpointSceneTakesPrecedenceOverStaleResumeMetadata()
        {
            string resolved = GameFlowController.ResolveCheckpointScene(
                "Mission0102",
                "Chapter01",
                "Mission0103",
                "Chapter01",
                scene => scene == "Mission0102" || scene == "Mission0103" || scene == "Chapter01");

            Assert.AreEqual("Mission0102", resolved);
        }

        [Test]
        public void MissingCheckpointFallsBackToTheActuallyLoadedCampaignScene()
        {
            string resolved = GameFlowController.ResolveCheckpointScene(
                "Mission0503",
                "Chapter01",
                "Mission0102",
                "Chapter01",
                scene => scene == "Chapter01" || scene == "Mission0102");

            Assert.AreEqual("Chapter01", resolved,
                "A checkpoint from an unavailable scene must not teleport its coordinates into a different loaded mission.");
        }

        [Test]
        public void NonCampaignSceneCannotBeUsedAsACheckpointDestination()
        {
            string resolved = GameFlowController.ResolveCheckpointScene(
                "MainMenu",
                "Credits",
                "Intro",
                "Chapter01",
                scene => scene == "MainMenu" || scene == "Credits" ||
                    scene == "Intro" || scene == "Chapter01");

            Assert.AreEqual("Chapter01", resolved);
        }

        [Test]
        public void EveryMissionMapsToAUniqueBuildableScene()
        {
            var sceneNames = new HashSet<string>();
            Assert.AreEqual(15, CampaignContent.Missions.Length);
            foreach (CampaignMission mission in CampaignContent.Missions)
            {
                string sceneName = CampaignMissionSceneCatalog.SceneNameFor(mission);
                Assert.IsNotEmpty(sceneName, mission.id);
                Assert.IsTrue(sceneNames.Add(sceneName), "Duplicate scene mapping: " + sceneName);
                Assert.IsTrue(Application.CanStreamedLevelBeLoaded(sceneName),
                    "Mission scene must be included in Build Settings: " + sceneName);
            }
            Assert.AreEqual("Chapter01", CampaignMissionSceneCatalog.SceneNameForId("01-01"));
            Assert.IsEmpty(CampaignMissionSceneCatalog.SceneNameForId("not-a-mission"));
        }

        [Test]
        public void EveryLaterMissionHasItsOwnLayoutAndCanonicalObjectiveOrder()
        {
            string error;
            Assert.IsTrue(CampaignMissionLayoutLibrary.ValidateAgainstCampaign(out error), error);
            for (int i = 1; i < CampaignContent.Missions.Length; i++)
            {
                CampaignMission mission = CampaignContent.Missions[i];
                LandingData layout = CampaignMissionLayoutLibrary.Find(mission.id);
                Assert.IsNotNull(layout, mission.id);
                Assert.AreEqual(mission.id, layout.missionId, "Layout mission identity must be retained.");
                Assert.AreEqual(mission.objectiveIds.Length, layout.targets.Length, mission.id);
                Assert.GreaterOrEqual(layout.props.Length, 8, mission.id);
                Assert.GreaterOrEqual(layout.enemies.Length, 2, mission.id);
                for (int j = 0; j < mission.objectiveIds.Length; j++)
                    Assert.AreEqual(mission.objectiveIds[j], layout.targets[j].id, mission.id);
            }
        }

        [Test]
        public void MissingMissionSceneFallsBackToTheFirstPlayableCampaignScene()
        {
            string resolved = GameFlowController.ResolveSceneOrFallback(
                "Mission0503", "Chapter01", scene => scene == "Chapter01");
            Assert.AreEqual("Chapter01", resolved);
        }

        [Test]
        public void MissingMissionDataProducesAnEmptyArray()
        {
            Assert.IsEmpty(CampaignFallbackMissionFactory.BuildTargets(null));
            Assert.IsEmpty(CampaignFallbackMissionFactory.BuildTargets(
                new CampaignMission("test", 1, "test", "test", "test", null, "test")));
        }

        [Test]
        public void MissingObjectiveModelsResolveToKnownProceduralModelKeys()
        {
            foreach (CampaignMission mission in CampaignContent.Missions)
                foreach (string id in mission.objectiveIds)
                    Assert.IsNotEmpty(CampaignFallbackMissionFactory.ModelForObjective(id));
        }
    }
}
