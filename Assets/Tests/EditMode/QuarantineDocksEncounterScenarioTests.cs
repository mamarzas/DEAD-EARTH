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
        public void CanonicalScenarioHasThreeWavesAndOneSharedTacticalNetwork()
        {
            QuarantineDocksEncounterScenario scenario = LoadScenario();
            Assert.AreEqual(string.Empty, scenario.Validate());
            Assert.AreEqual(3, scenario.waves.Length);
            Assert.AreEqual("on_start", scenario.FindWave("on_start").trigger);
            Assert.AreEqual("detainee_released", scenario.FindWave("detainee_released").trigger);
            Assert.AreEqual("high_alert", scenario.FindWave("high_alert").trigger);
            Assert.AreEqual(66f, scenario.highAlertThreshold, 0.001f);
            Assert.AreEqual(3f, scenario.highAlertHoldSeconds, 0.001f);
            Assert.AreEqual(1, System.Array.FindAll(scenario.profiles, profile => profile.isCommander).Length);
            Assert.AreEqual("qd-perimeter", scenario.profiles[0].squadId);
            Assert.AreEqual("quarantine-ops", scenario.profiles[0].commandGroupId);
        }

        [Test]
        public void ScenarioRejectsHighAlertThresholdOutsideTheBoundedPercentDomain()
        {
            QuarantineDocksEncounterScenario scenario = LoadScenario();
            scenario.highAlertThreshold = 96f;
            StringAssert.Contains("highAlertThreshold", scenario.Validate());
        }

        [Test]
        public void ScenarioRejectsAnUnboundedHighAlertHoldDuration()
        {
            QuarantineDocksEncounterScenario scenario = LoadScenario();
            scenario.highAlertHoldSeconds = 10.01f;
            StringAssert.Contains("highAlertHoldSeconds", scenario.Validate());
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
