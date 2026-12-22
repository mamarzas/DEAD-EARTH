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
