using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using DeadEarth.Audio;
using DeadEarth.Characters;

namespace DeadEarth.Tests
{
    public sealed class PerceptionNoiseBusTests
    {
        [Test]
        public void NonFiniteAndNonPositiveStimuliAreRejected()
        {
            int received = 0;
            Action<PerceptionNoiseBus.Stimulus> handler = _ => received++;
            PerceptionNoiseBus.Emitted += handler;
            try
            {
                PerceptionNoiseBus.Emit(new Vector3(float.NaN, 0f, 0f), 20f, null);
                PerceptionNoiseBus.Emit(new Vector3(0f, float.PositiveInfinity, 0f), 20f, null);
                PerceptionNoiseBus.Emit(Vector3.zero, float.PositiveInfinity, null);
                PerceptionNoiseBus.Emit(Vector3.zero, float.NaN, null);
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
        public void FiniteStimuliAreClampedToTheSharedHearingBudget()
        {
            PerceptionNoiseBus.Stimulus received = default;
            int count = 0;
            Action<PerceptionNoiseBus.Stimulus> handler = value =>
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
                Assert.AreEqual(Vector3.one, received.Position);
                Assert.AreEqual(AcousticStimulusKind.Impact, received.Kind);
            }
            finally
            {
                PerceptionNoiseBus.Emitted -= handler;
            }
        }
    }

    public sealed class MobileHudLayoutValidationTests
    {
        [Test]
        public void NonFiniteSavedAndAppliedValuesCannotPoisonRectTransform()
        {
            const string id = "hud-element";
            const string positionKey = "DE_HUD_" + id + "_POS";
            const string scaleKey = "DE_HUD_" + id + "_SCALE";
            const string opacityKey = "DE_HUD_" + id + "_OPACITY";

            bool hadPosition = PlayerPrefs.HasKey(positionKey);
            bool hadScale = PlayerPrefs.HasKey(scaleKey);
            bool hadOpacity = PlayerPrefs.HasKey(opacityKey);
            string oldPosition = PlayerPrefs.GetString(positionKey, string.Empty);
            float oldScale = PlayerPrefs.GetFloat(scaleKey, 1f);
            float oldOpacity = PlayerPrefs.GetFloat(opacityKey, 1f);
            GameObject owner = null;

            try
            {
                PlayerPrefs.SetString(positionKey, "NaN,Infinity");
                PlayerPrefs.SetFloat(scaleKey, float.NaN);
                PlayerPrefs.SetFloat(opacityKey, float.PositiveInfinity);

                owner = new GameObject("HUD layout validation test", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                MobileHudLayoutItem item = owner.AddComponent<MobileHudLayoutItem>();
                RectTransform rect = owner.GetComponent<RectTransform>();
                CanvasGroup group = owner.GetComponent<CanvasGroup>();

                Assert.AreEqual(Vector2.zero, rect.anchoredPosition,
                    "Invalid stored coordinates must leave the authored default position intact.");
                Assert.AreEqual(Vector3.one, rect.localScale,
                    "Invalid stored scale must fall back to the authored default.");
                Assert.AreEqual(1f, group.alpha,
                    "Invalid stored opacity must fall back to fully visible.");

                Vector2 beforePosition = rect.anchoredPosition;
                Vector3 beforeScale = rect.localScale;
                float beforeOpacity = group.alpha;

                Assert.IsFalse(item.ApplyLayout(float.NaN, 20f, 1f, 1f));
                Assert.IsFalse(item.ApplyLayout(20f, float.PositiveInfinity, 1f, 1f));
                Assert.IsFalse(item.ApplyLayout(20f, 20f, float.NaN, 1f));
                Assert.IsFalse(item.ApplyLayout(20f, 20f, 1f, float.NegativeInfinity));

                Assert.AreEqual(beforePosition, rect.anchoredPosition);
                Assert.AreEqual(beforeScale, rect.localScale);
                Assert.AreEqual(beforeOpacity, group.alpha);
            }
            finally
            {
                if (owner) UnityEngine.Object.DestroyImmediate(owner);
                RestorePreference(positionKey, hadPosition, oldPosition);
                RestorePreference(scaleKey, hadScale, oldScale);
                RestorePreference(opacityKey, hadOpacity, oldOpacity);
                PlayerPrefs.Save();
            }
        }

        private static void RestorePreference(string key, bool existed, string value)
        {
            if (existed) PlayerPrefs.SetString(key, value);
            else PlayerPrefs.DeleteKey(key);
        }

        private static void RestorePreference(string key, bool existed, float value)
        {
            if (existed) PlayerPrefs.SetFloat(key, value);
            else PlayerPrefs.DeleteKey(key);
        }
    }

    public sealed class AdventureSaveDecodeRegressionTests
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void SupportedSchemaVersionsRetainCampaignAndInventoryProgress(int version)
        {
            string json = "{\"schemaVersion\":" + version +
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
        public void MismatchedInventoryArraysAreSafelyTruncatedToTheCommonLength()
        {
            const string json =
                "{\"schemaVersion\":6,\"inventoryItemIds\":[\"a\",\"b\"],\"inventoryQuantities\":[7]}";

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
        public void FutureAndInvalidSchemasAreRejected()
        {
            Assert.IsFalse(AdventureSaveSystem.TryDecode("{\"schemaVersion\":7}", out _));
            Assert.IsFalse(AdventureSaveSystem.TryDecode("{\"schemaVersion\":0}", out _));
            Assert.IsFalse(AdventureSaveSystem.TryDecode("not-json", out _));
        }
    }
}
