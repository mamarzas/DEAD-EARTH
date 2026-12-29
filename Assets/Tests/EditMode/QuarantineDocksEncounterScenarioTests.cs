using DeadEarth.Encounters;
using NUnit.Framework;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class QuarantineDocksEncounterScenarioTests
    {
        private static QuarantineDocksEncounterScenario LoadScenario()
        {
            TextAsset asset = Resources.Load<TextAsset>("Encounters/QuarantineDocksEncounterLab");
            Assert.IsNotNull(asset, "The canonical encounter Resource must be included in the Unity project.");
            return QuarantineDocksEncounterScenario.Parse(asset.text);
        }

        [Test]
        public void CanonicalScenarioHasTwoWavesAndOneSharedTacticalNetwork()
        {
            QuarantineDocksEncounterScenario scenario = LoadScenario();
            Assert.AreEqual(string.Empty, scenario.Validate());
            Assert.AreEqual(2, scenario.waves.Length);
            Assert.AreEqual("on_start", scenario.waves[0].trigger);
            Assert.AreEqual("detainee_released", scenario.waves[1].trigger);
            Assert.AreEqual(1, System.Array.FindAll(scenario.profiles, profile => profile.isCommander).Length);
            Assert.AreEqual("qd-perimeter", scenario.profiles[0].squadId);
            Assert.AreEqual("quarantine-ops", scenario.profiles[0].commandGroupId);
        }

        [Test]
        public void ScenarioRejectsAProfileOutsideTheSharedCommandNetwork()
        {
            QuarantineDocksEncounterScenario scenario = LoadScenario();
            scenario.profiles[1].commandGroupId = "unrelated-command";
            StringAssert.Contains("share one squadId", scenario.Validate());
        }

        [Test]
        public void ScenarioRejectsDuplicateIndividualPatrolIdentity()
        {
            QuarantineDocksEncounterScenario scenario = LoadScenario();
            scenario.waves[1].hostiles[0].patrolId = scenario.waves[0].hostiles[0].patrolId;
            StringAssert.Contains("Duplicate patrol ID", scenario.Validate());
        }

        [Test]
        public void ScenarioRejectsNonFiniteObjectiveCoordinates()
        {
            QuarantineDocksEncounterScenario scenario = LoadScenario();
            scenario.signalRelay.x = float.NaN;
            StringAssert.Contains("finite coordinates", scenario.Validate());
        }

        [Test]
        public void DetaineeReleaseWaveIsAddressableWithoutCampaignServices()
        {
            QuarantineDocksEncounterScenario scenario = LoadScenario();
            QuarantineDocksEncounterWave wave = scenario.FindWave("detainee_released");
            Assert.IsNotNull(wave);
            Assert.AreEqual("wave-detainee-reinforcement", wave.id);
            Assert.AreEqual(2, wave.hostiles.Length);
            Assert.IsNotNull(scenario.FindProfile(wave.hostiles[0].profileId));
        }
    }
}
