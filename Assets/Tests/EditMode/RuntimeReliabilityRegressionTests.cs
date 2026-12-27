using NUnit.Framework;
using UnityEngine;
using DeadEarth.Characters;
using DeadEarth.Audio;

namespace DeadEarth.Tests
{
    public sealed class AcousticStimulusBusTests
    {
        [Test]
        public void PerceptionBusRejectsNonFiniteAndNonPositiveStimuli()
        {
            int received = 0;
            System.Action<PerceptionNoiseBus.Stimulus> handler = _ => received++;
            PerceptionNoiseBus.Emitted += handler;
            try
            {
                PerceptionNoiseBus.Emit(new Vector3(float.NaN, 0f, 0f), 20f, null);
                PerceptionNoiseBus.Emit(Vector3.zero, float.PositiveInfinity, null);
                PerceptionNoiseBus.Emit(Vector3.zero, 0f, null);
                PerceptionNoiseBus.Emit(Vector3.zero, -1f, null);
                Assert.AreEqual(0, received);
            }
            finally
            {
                PerceptionNoiseBus.Emitted -= handler;
            }
        }

        [Test]
        public void PerceptionBusClampsFiniteStimulusRadius()
        {
            PerceptionNoiseBus.Stimulus received = default;
            int count = 0;
            System.Action<PerceptionNoiseBus.Stimulus> handler = value =>
            {
                received = value;
                count++;
            };
            PerceptionNoiseBus.Emitted += handler;
            try
            {
                PerceptionNoiseBus.Emit(Vector3.one, 500f, null, AcousticStimulusKind.Impact);
                Assert.AreEqual(1, count);
                Assert.AreEqual(150f, received.Radius);
                Assert.IsFalse(received.IsCombatNoise);
                Assert.AreEqual(AcousticStimulusKind.Impact, received.Kind);
            }
            finally
            {
                PerceptionNoiseBus.Emitted -= handler;
            }
        }

        [Test]
        public void CombatCompatibilityFacadePublishesExactlyOneCanonicalCombatStimulus()
        {
            PerceptionNoiseBus.Stimulus received = default;
            int count = 0;
            System.Action<PerceptionNoiseBus.Stimulus> handler = value =>
            {
                received = value;
                count++;
            };
            PerceptionNoiseBus.Emitted += handler;
            try
            {
                CombatNoiseBus.Emit(Vector3.zero, 42f, null, AcousticStimulusKind.Weapon);
                Assert.AreEqual(1, count);
                Assert.AreEqual(42f, received.Radius);
                Assert.IsTrue(received.IsCombatNoise);
                Assert.AreEqual(AcousticStimulusKind.Weapon, received.Kind);
            }
            finally
            {
                PerceptionNoiseBus.Emitted -= handler;
            }
        }
    }

    public sealed class AdventureSaveMigrationTests
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void EverySupportedSchemaDecodesWithoutLosingStableCampaignAndInventoryData(int schemaVersion)
        {
            string json = "{\"schemaVersion\":" + schemaVersion +
                ",\"lastScene\":\"Chapter01\",\"campaignMissionId\":\"01-02\"" +
                ",\"campaignObjectiveIds\":[\"forest.map\"]" +
                ",\"clearedPatrolIds\":[\"patrol.alpha\"]" +
                ",\"inventoryItemIds\":[\"medkit\",\"bandage\"]" +
                ",\"inventoryQuantities\":[2,5]}";

            Assert.IsTrue(AdventureSaveSystem.TryDecode(json, out AdventureSaveData loaded));
            Assert.NotNull(loaded);
            Assert.AreEqual(6, loaded.schemaVersion);
            Assert.AreEqual("01-02", loaded.campaignMissionId);
            CollectionAssert.Contains(loaded.campaignObjectiveIds, "forest.map");
            CollectionAssert.Contains(loaded.clearedPatrolIds, "patrol.alpha");
            Assert.AreEqual(2, loaded.inventoryItemIds.Length);
            Assert.AreEqual(2, loaded.inventoryQuantities.Length);
            Assert.NotNull(loaded.worldConsequences);
            Assert.NotNull(loaded.worldMemory);
        }

        [Test]
        public void LegacyInventoryArraysAreSafelyTruncatedToMatchingLength()
        {
            const string json = "{\"schemaVersion\":6,\"inventoryItemIds\":[\"a\",\"b\"],\"inventoryQuantities\":[7]}";
            Assert.IsTrue(AdventureSaveSystem.TryDecode(json, out AdventureSaveData loaded));
            Assert.AreEqual(1, loaded.inventoryItemIds.Length);
            Assert.AreEqual(1, loaded.inventoryQuantities.Length);
            Assert.AreEqual("a", loaded.inventoryItemIds[0]);
            Assert.AreEqual(7, loaded.inventoryQuantities[0]);
        }

        [Test]
        public void PreSurvivalSchemasReceiveSafeSurvivalDefaults()
        {
            const string json = "{\"schemaVersion\":5,\"hasSurvivalState\":false}";
            Assert.IsTrue(AdventureSaveSystem.TryDecode(json, out AdventureSaveData loaded));
            Assert.IsTrue(loaded.hasSurvivalState);
            Assert.AreEqual(100f, loaded.survivalHydration);
            Assert.AreEqual(100f, loaded.survivalNutrition);
            Assert.AreEqual(0f, loaded.survivalFatigue);
            Assert.AreEqual(0f, loaded.survivalStress);
        }

        [Test]
        public void CurrentSchemaPreservesValidSurvivalValues()
        {
            const string json = "{\"schemaVersion\":6,\"hasSurvivalState\":true,\"survivalHydration\":63.5,\"survivalNutrition\":71.25,\"survivalFatigue\":14.0,\"survivalStress\":22.0}";
            Assert.IsTrue(AdventureSaveSystem.TryDecode(json, out AdventureSaveData loaded));
            Assert.AreEqual(63.5f, loaded.survivalHydration);
            Assert.AreEqual(71.25f, loaded.survivalNutrition);
            Assert.AreEqual(14f, loaded.survivalFatigue);
            Assert.AreEqual(22f, loaded.survivalStress);
        }

        [Test]
        public void FutureAndInvalidSchemasAreRejected()
        {
            Assert.IsFalse(AdventureSaveSystem.TryDecode("{\"schemaVersion\":7}", out _));
            Assert.IsFalse(AdventureSaveSystem.TryDecode("{\"schemaVersion\":0}", out _));
            Assert.IsFalse(AdventureSaveSystem.TryDecode("not-json", out _));
        }
    }
}
