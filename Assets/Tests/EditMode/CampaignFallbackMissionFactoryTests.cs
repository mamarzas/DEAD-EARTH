using System.Collections.Generic;
using System.Reflection;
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

            Assert.AreEqual("Mission0102", resolved,
                "When a checkpoint scene is unavailable, the live active scene must own the current player coordinates.");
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
        public void ObjectiveValidatorAcceptsEveryCanonicalMissionFallback()
        {
            foreach (CampaignMission mission in CampaignContent.Missions)
            {
                LandingData.Task[] targets = CampaignFallbackMissionFactory.BuildTargets(mission);
                bool valid = ValidateObjectiveRecords(mission, targets, out string error);
                Assert.IsTrue(valid, mission.id + ": " + error);
            }
        }

        [Test]
        public void ObjectiveValidatorRejectsNullDuplicateBlankAndModelLessTargets()
        {
            CampaignMission mission = CampaignContent.Missions[1];
            LandingData.Task[] valid = CampaignFallbackMissionFactory.BuildTargets(mission);

            LandingData.Task[] nullRecord = (LandingData.Task[])valid.Clone();
            nullRecord[0] = null;
            Assert.IsFalse(ValidateObjectiveRecords(mission, nullRecord, out _));

            LandingData.Task[] duplicate = (LandingData.Task[])valid.Clone();
            duplicate[1] = new LandingData.Task
            {
                id = duplicate[0].id,
                model = duplicate[1].model
            };
            Assert.IsFalse(ValidateObjectiveRecords(mission, duplicate, out _));

            LandingData.Task[] blankId = (LandingData.Task[])valid.Clone();
            blankId[0] = new LandingData.Task { id = " ", model = "Map" };
            Assert.IsFalse(ValidateObjectiveRecords(mission, blankId, out _));

            LandingData.Task[] blankModel = (LandingData.Task[])valid.Clone();
            blankModel[0] = new LandingData.Task { id = blankModel[0].id, model = "" };
            Assert.IsFalse(ValidateObjectiveRecords(mission, blankModel, out _));
        }

        [Test]
        public void ObjectiveValidatorRejectsMissingAndDuplicateCampaignObjectiveIds()
        {
            CampaignMission source = CampaignContent.Missions[1];
            LandingData.Task[] targets = CampaignFallbackMissionFactory.BuildTargets(source);

            var missing = new CampaignMission(
                source.id, source.chapter, source.title, source.premise, source.location,
                new[] { "objective.does_not_exist" }, source.unlock);
            Assert.IsFalse(ValidateObjectiveRecords(missing, targets, out _));

            var duplicate = new CampaignMission(
                source.id, source.chapter, source.title, source.premise, source.location,
                new[] { source.objectiveIds[0], source.objectiveIds[0] }, source.unlock);
            Assert.IsFalse(ValidateObjectiveRecords(duplicate, targets, out _));
        }

        private static bool ValidateObjectiveRecords(
            CampaignMission mission,
            LandingData.Task[] targets,
            out string error)
        {
            MethodInfo validator = typeof(QuietLanding).GetMethod(
                "ValidateMissionObjectiveRecords",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(validator, "QuietLanding's startup validator must remain available.");
            object[] arguments = { mission, targets, null };
            bool result = (bool)validator.Invoke(null, arguments);
            error = arguments[2] as string;
            return result;
        }

        [Test]
        public void MissingMissionDataProducesAnEmptyArray()
        {
            Assert.IsEmpty(CampaignFallbackMissionFactory.BuildTargets(null));
            Assert.IsEmpty(CampaignFallbackMissionFactory.BuildTargets(
                new CampaignMission("test", 1, "test", "test", "test", null, "test")));
        }

        [Test]
        public void MissingObjectiveModelsResolveToExistingRuntimePayloads()
        {
            foreach (CampaignMission mission in CampaignContent.Missions)
            {
                LandingData.Task[] targets = CampaignFallbackMissionFactory.BuildTargets(mission);
                foreach (LandingData.Task target in targets)
                {
                    Assert.IsNotEmpty(target.model, mission.id + " / " + target.id);
                    Assert.IsNotNull(Resources.Load<TextAsset>("Models/" + target.model),
                        mission.id + " / " + target.id + " references missing runtime model " + target.model);
                }
            }
        }
    }
}
