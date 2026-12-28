using System;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using DeadEarth.Audio;
using DeadEarth.Characters;
using DeadEarth.Combat;
using DeadEarth.World;
using DeadEarth.EditorTools;

namespace DeadEarth.Tests
{
    public sealed class EditorDestructiveOperationGuardTests
    {
        [Test]
        public void ExplicitDisableEnvironmentVariableBlocksDestructiveOperation()
        {
            const string variable = "DEAD_EARTH_DISABLE_DESTRUCTIVE_EDITOR_OPERATIONS";
            string previous = Environment.GetEnvironmentVariable(variable);
            try
            {
                Environment.SetEnvironmentVariable(variable, "1");
                Assert.IsFalse(EditorDestructiveOperationGuard.Confirm(
                    "Regression test operation", "Assets/Test/Protected.asset"));
            }
            finally
            {
                Environment.SetEnvironmentVariable(variable, previous);
            }
        }
    }

    public sealed class EnemyCombatDecisionRulesTests
    {
        [TestCase(0.994f, false)]
        [TestCase(0.995f, true)]
        [TestCase(1f, true)]
        [TestCase(float.NaN, false)]
        [TestCase(float.PositiveInfinity, false)]
        public void VisualEngagementUsesFiniteConfirmedAwareness(float awareness, bool expected)
        {
            Assert.AreEqual(expected,
                EnemyCombatDecisionRules.HasConfirmedVisualContact(awareness));
        }

        [Test]
        public void SuspicionOnlyBeginsForPatrollingVisibleTargetsBelowEngagementThreshold()
        {
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldEnterSuspicious(true, true, 0.4f));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldEnterSuspicious(false, true, 0.4f));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldEnterSuspicious(true, false, 0.4f));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldEnterSuspicious(true, true, 1f));
        }

        [Test]
        public void DirectVisualEngagementAndDeadAgentsCannotConsumeDelayedSquadIntel()
        {
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldConsumeSquadIntel(true, false, false));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldConsumeSquadIntel(false, true, true));
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldConsumeSquadIntel(false, true, false));
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldConsumeSquadIntel(false, false, true));
        }

        [Test]
        public void SuspicionReturnsToPatrolOnlyBelowTheConfiguredThreshold()
        {
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldReturnToPatrolFromSuspicion(true, 0.02f));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldReturnToPatrolFromSuspicion(true, 0.021f));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldReturnToPatrolFromSuspicion(false, 0f));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldReturnToPatrolFromSuspicion(true, float.NaN));
        }

        [Test]
        public void InvestigationAndSearchRespectMemoryExpiryAndConfidenceThresholds()
        {
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldBeginSearch(true, 1f));
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldBeginSearch(false, 0.05f));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldBeginSearch(false, 0.051f));
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldBeginSearch(false, float.NaN));

            Assert.IsTrue(EnemyCombatDecisionRules.ShouldFinishSearch(true, 1f));
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldFinishSearch(false, 0.035f));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldFinishSearch(false, 0.036f));
        }

        [Test]
        public void SaturatedOrObstructedSightRayNeverCountsAsClear()
        {
            Assert.IsFalse(EnemyCombatDecisionRules.IsLineOfSightClear(true, false, false));
            Assert.IsFalse(EnemyCombatDecisionRules.IsLineOfSightClear(true, true, true));
            Assert.IsFalse(EnemyCombatDecisionRules.IsLineOfSightClear(false, true, false));
            Assert.IsTrue(EnemyCombatDecisionRules.IsLineOfSightClear(false, false, false));
            Assert.IsTrue(EnemyCombatDecisionRules.IsLineOfSightClear(false, true, true));
        }
    }

    public sealed class HealthScalingRegressionTests
    {
        [Test]
        public void NonRefillMaximumHealthChangesPreserveNormalizedHealth()
        {
            GameObject owner = new GameObject("Health scaling test");
            try
            {
                HealthComponent health = owner.AddComponent<HealthComponent>();
                health.ApplyDamage(new DamageInfo(25f, Vector3.zero, Vector3.forward, null));
                Assert.AreEqual(75f, health.CurrentHealth, 0.001f);
                Assert.AreEqual(0.75f, health.Normalized, 0.001f);

                health.SetMaximumHealth(200f, false);
                Assert.AreEqual(150f, health.CurrentHealth, 0.001f);
                Assert.AreEqual(0.75f, health.Normalized, 0.001f);

                health.SetMaximumHealth(100f, false);
                Assert.AreEqual(75f, health.CurrentHealth, 0.001f);
                Assert.AreEqual(0.75f, health.Normalized, 0.001f);

                health.SetMaximumHealth(50f, true);
                Assert.AreEqual(50f, health.CurrentHealth, 0.001f);
                Assert.AreEqual(1f, health.Normalized, 0.001f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }
    }

    public sealed class AcousticStimulusBusTests
    {
        [Test]
        public void CanonicalBusRejectsNonFiniteAndNonPositiveStimuli()
        {
            int received = 0;
            Action<AcousticStimulusBus.Stimulus> handler = _ => received++;
            AcousticStimulusBus.Emitted += handler;
            try
            {
                AcousticStimulusBus.TryEmit(new Vector3(float.NaN, 0f, 0f), 20f, null,
                    AcousticStimulusKind.Generic, AcousticStimulusOrigin.CharacterPerception, out _);
                AcousticStimulusBus.TryEmit(new Vector3(0f, float.PositiveInfinity, 0f), 20f, null,
                    AcousticStimulusKind.Generic, AcousticStimulusOrigin.CharacterPerception, out _);
                AcousticStimulusBus.TryEmit(Vector3.zero, float.PositiveInfinity, null,
                    AcousticStimulusKind.Generic, AcousticStimulusOrigin.CharacterPerception, out _);
                AcousticStimulusBus.TryEmit(Vector3.zero, float.NaN, null,
                    AcousticStimulusKind.Generic, AcousticStimulusOrigin.CharacterPerception, out _);
                AcousticStimulusBus.TryEmit(Vector3.zero, 0f, null,
                    AcousticStimulusKind.Generic, AcousticStimulusOrigin.CharacterPerception, out _);
                AcousticStimulusBus.TryEmit(Vector3.zero, -1f, null,
                    AcousticStimulusKind.Generic, AcousticStimulusOrigin.CharacterPerception, out _);

                Assert.AreEqual(0, received);
            }
            finally
            {
                AcousticStimulusBus.Emitted -= handler;
            }
        }

        [Test]
        public void CanonicalBusClampsEveryValidStimulusToTheSharedHearingBudget()
        {
            AcousticStimulusBus.Stimulus received = default;
            int count = 0;
            Action<AcousticStimulusBus.Stimulus> handler = value =>
            {
                received = value;
                count++;
            };
            AcousticStimulusBus.Emitted += handler;
            try
            {
                Assert.IsTrue(AcousticStimulusBus.TryEmit(Vector3.one, 500f, null,
                    AcousticStimulusKind.Impact, AcousticStimulusOrigin.CharacterPerception, out AcousticStimulusBus.Stimulus emitted));

                Assert.AreEqual(1, count);
                Assert.AreEqual(150f, emitted.Radius);
                Assert.AreEqual(150f, received.Radius);
                Assert.AreEqual(Vector3.one, received.Position);
                Assert.AreEqual(AcousticStimulusKind.Impact, received.Kind);
                Assert.AreEqual(AcousticStimulusOrigin.CharacterPerception, received.Origin);
            }
            finally
            {
                AcousticStimulusBus.Emitted -= handler;
            }
        }

        [Test]
        public void LegacyPerceptionAndCombatAdaptersPublishExactlyOneCanonicalStimulus()
        {
            GameObject source = new GameObject("Acoustic adapter test source");
            int canonical = 0;
            int perceptionLegacy = 0;
            int combatLegacy = 0;
            int combatAcousticLegacy = 0;
            AcousticStimulusBus.Stimulus last = default;
            Action<AcousticStimulusBus.Stimulus> canonicalHandler = value =>
            {
                canonical++;
                last = value;
            };
            Action<PerceptionNoiseBus.Stimulus> perceptionHandler = _ => perceptionLegacy++;
            Action<Vector3, float, GameObject> combatHandler = (_, __, ___) => combatLegacy++;
            Action<CombatNoiseBus.Stimulus> combatAcousticHandler = _ => combatAcousticLegacy++;

            AcousticStimulusBus.Emitted += canonicalHandler;
            PerceptionNoiseBus.Emitted += perceptionHandler;
            CombatNoiseBus.NoiseEmitted += combatHandler;
            CombatNoiseBus.AcousticEmitted += combatAcousticHandler;
            try
            {
                PerceptionNoiseBus.Emit(Vector3.one, 25f, source.transform, AcousticStimulusKind.Impact);
                Assert.AreEqual(1, canonical);
                Assert.AreEqual(1, perceptionLegacy);
                Assert.AreEqual(0, combatLegacy);
                Assert.AreEqual(0, combatAcousticLegacy);
                Assert.AreEqual(source.transform, last.Source);
                Assert.AreEqual(AcousticStimulusOrigin.CharacterPerception, last.Origin);

                CombatNoiseBus.Emit(Vector3.right, 42f, source, AcousticStimulusKind.Weapon);
                Assert.AreEqual(2, canonical,
                    "One combat facade call must produce one canonical event, not one per legacy adapter.");
                Assert.AreEqual(1, perceptionLegacy);
                Assert.AreEqual(1, combatLegacy);
                Assert.AreEqual(1, combatAcousticLegacy);
                Assert.AreEqual(source.transform, last.Source);
                Assert.AreEqual(AcousticStimulusKind.Weapon, last.Kind);
                Assert.AreEqual(AcousticStimulusOrigin.Combat, last.Origin);
            }
            finally
            {
                AcousticStimulusBus.Emitted -= canonicalHandler;
                PerceptionNoiseBus.Emitted -= perceptionHandler;
                CombatNoiseBus.NoiseEmitted -= combatHandler;
                CombatNoiseBus.AcousticEmitted -= combatAcousticHandler;
                UnityEngine.Object.DestroyImmediate(source);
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

                owner = new GameObject("HUD layout validation test", typeof(RectTransform));
                MobileHudLayoutItem item = owner.AddComponent<MobileHudLayoutItem>();
                RectTransform rect = owner.GetComponent<RectTransform>();
                CanvasGroup group = owner.GetComponent<CanvasGroup>();
                if (!group) group = owner.AddComponent<CanvasGroup>();

                // EditMode lifecycle callbacks are not guaranteed to run in every Unity
                // editor version. Seed the exact private runtime references explicitly.
                SetPrivateField(item, "rect", rect);
                SetPrivateField(item, "defaultPosition", rect.anchoredPosition);
                SetPrivateField(item, "defaultScale", rect.localScale);
                SetPrivateField(item, "opacityGroup", group);
                typeof(MobileHudLayoutItem).GetMethod("RestoreSavedLayout",
                    BindingFlags.Instance | BindingFlags.NonPublic).Invoke(item, null);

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

        private static void SetPrivateField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing private test seam: " + name);
            field.SetValue(target, value);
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

    public sealed class FieldModelPayloadValidationTests
    {
        private const string ModelJson =
            "{\"nodes\":[" +
            "{\"name\":\"Root\",\"translation\":[0,0,0],\"children\":[1]}," +
            "{\"name\":\"Triangle\",\"translation\":[0,0,0],\"mesh\":0}]," +
            "\"meshes\":[{\"primitives\":[{\"attributes\":{\"POSITION\":0,\"COLOR_0\":1}}]}]," +
            "\"bufferViews\":[{\"byteOffset\":0,\"byteLength\":36},{\"byteOffset\":36,\"byteLength\":36}]," +
            "\"animations\":[]}";

        [Test]
        public void ValidUnindexedTrianglePayloadBuildsItsExpectedHierarchyAndMesh()
        {
            using (var models = new FieldModels())
            {
                MethodInfo read = typeof(FieldModels).GetMethod("Read",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(read);
                GameObject root = (GameObject)read.Invoke(models, new object[] { BuildPayload(false) });
                Assert.IsNotNull(root);
                Assert.AreEqual("Root", root.name);
                Assert.AreEqual(1, root.transform.childCount);
                MeshFilter filter = root.GetComponentInChildren<MeshFilter>(true);
                Assert.IsNotNull(filter);
                Assert.AreEqual(3, filter.sharedMesh.vertexCount);
                Assert.IsTrue(filter.sharedMesh.isReadable == false,
                    "Runtime model meshes should release their CPU copy after upload.");
            }
        }

        [Test]
        public void DisposedModelLibraryRejectsSpawnAndSafelyDestroysLateDespawn()
        {
            var models = new FieldModels();
            var lateInstance = new GameObject("Late despawn after model library disposal");

            models.Dispose();
            Assert.DoesNotThrow(() => models.Dispose(),
                "Repeated disposal must remain idempotent.");
            Assert.Throws<ObjectDisposedException>(() => models.Spawn("Debris"),
                "A disposed model library must fail fast instead of creating orphan objects.");
            Assert.DoesNotThrow(() => models.Despawn(lateInstance),
                "A late owner callback must safely destroy instances after library disposal.");
            Assert.IsTrue(lateInstance == null);
        }

        [Test]
        public void OutOfRangeBufferViewIsRejectedBeforeUnityObjectAllocation()
        {
            using (var models = new FieldModels())
            {
                MethodInfo read = typeof(FieldModels).GetMethod("Read",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(read);
                TargetInvocationException exception = Assert.Throws<TargetInvocationException>(() =>
                    read.Invoke(models, new object[] { BuildPayload(true) }));
                Assert.IsInstanceOf<InvalidOperationException>(exception.InnerException);
            }
        }

        private static byte[] BuildPayload(bool corruptFirstBufferView)
        {
            string json = corruptFirstBufferView
                ? ModelJson.Replace("\"byteOffset\":0", "\"byteOffset\":2147483647")
                : ModelJson;
            byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
            int jsonPadding = (4 - jsonBytes.Length % 4) % 4;
            Array.Resize(ref jsonBytes, jsonBytes.Length + jsonPadding);
            for (int i = jsonBytes.Length - jsonPadding; i < jsonBytes.Length; i++)
                if (jsonPadding > 0) jsonBytes[i] = 0x20;

            float[] positions = { 0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f, 0f };
            float[] colors = { 1f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f };
            const int binaryLength = 72;
            int binaryHeader = 20 + jsonBytes.Length;
            int binaryStart = binaryHeader + 8;
            byte[] payload = new byte[binaryStart + binaryLength];

            WriteInt(payload, 0, unchecked((int)0x46546C67)); // glTF magic
            WriteInt(payload, 4, 2);
            WriteInt(payload, 8, payload.Length);
            WriteInt(payload, 12, jsonBytes.Length);
            WriteInt(payload, 16, unchecked((int)0x4E4F534A)); // JSON chunk
            Buffer.BlockCopy(jsonBytes, 0, payload, 20, jsonBytes.Length);
            WriteInt(payload, binaryHeader, binaryLength);
            WriteInt(payload, binaryHeader + 4, unchecked((int)0x004E4942)); // BIN chunk
            Buffer.BlockCopy(positions, 0, payload, binaryStart, 36);
            Buffer.BlockCopy(colors, 0, payload, binaryStart + 36, 36);
            return payload;
        }

        private static void WriteInt(byte[] bytes, int offset, int value)
        {
            byte[] encoded = BitConverter.GetBytes(value);
            Buffer.BlockCopy(encoded, 0, bytes, offset, encoded.Length);
        }
    }

    public sealed class FieldModelsQualityTierFallbackTests
    {
        private static int CountVertices(GameObject root)
        {
            int total = 0;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter && filter.sharedMesh)
                    total += filter.sharedMesh.vertexCount;
            return total;
        }

        private static void DespawnSafely(FieldModels models, GameObject instance)
        {
            if (instance) models.Despawn(instance);
        }

        [TestCase("Blaze")]
        [TestCase("Crow")]
        [TestCase("Cypher")]
        [TestCase("Marlowe")]
        [TestCase("Medix")]
        [TestCase("Shadow")]
        public void GeneratedMobileDerivativeRetainsReducedGeometryAndAnimationLibrary(string modelName)
        {
            using (var models = new FieldModels())
            {
                GameObject full = null;
                GameObject mobile = null;
                try
                {
                    full = models.Spawn(modelName);
                    mobile = models.Spawn(modelName + "Mobile");

                    int fullVertices = CountVertices(full);
                    int mobileVertices = CountVertices(mobile);
                    Assert.Greater(fullVertices, 0,
                        "The canonical .bytes model must produce real geometry.");
                    Assert.Greater(mobileVertices, 0,
                        "The generated Mobile .bytes derivative must resolve to real geometry.");
                    Assert.Less(mobileVertices, fullVertices,
                        "The generated Mobile derivative must reduce vertex work without replacing the authored model.");
                    Assert.That(mobileVertices / (float)fullVertices, Is.InRange(0.30f, 0.65f),
                        "The measured generated Mobile vertex retention must stay within the approved quality/performance envelope.");

                    Assert.AreEqual(
                        full.GetComponentsInChildren<MeshFilter>(true).Length,
                        mobile.GetComponentsInChildren<MeshFilter>(true).Length,
                        "All authored mesh sections must remain present in the Mobile derivative.");

                    Animation fullAnimation = full.GetComponentInChildren<Animation>(true);
                    Animation mobileAnimation = mobile.GetComponentInChildren<Animation>(true);
                    Assert.IsNotNull(fullAnimation);
                    Assert.IsNotNull(mobileAnimation);
                    Assert.AreEqual(18, fullAnimation.GetClipCount(),
                        "The source model must expose all authored animation clips.");
                    Assert.AreEqual(fullAnimation.GetClipCount(), mobileAnimation.GetClipCount(),
                        "Mobile must preserve the complete animation library.");
                }
                finally
                {
                    DespawnSafely(models, mobile);
                    DespawnSafely(models, full);
                }
            }
        }

        [TestCase("Airman")]
        [TestCase("Eldraski")]
        [TestCase("Sentry")]
        [TestCase("Warden")]
        public void ExistingMobileDerivativeRetainsItsReducedGeometryAndAnimationLibrary(string modelName)
        {
            using (var models = new FieldModels())
            {
                GameObject full = null;
                GameObject mobile = null;
                try
                {
                    full = models.Spawn(modelName);
                    mobile = models.Spawn(modelName + "Mobile");

                    int fullVertices = CountVertices(full);
                    int mobileVertices = CountVertices(mobile);
                    Assert.Greater(fullVertices, 0);
                    Assert.Greater(mobileVertices, 0);

                    float vertexRatio = mobileVertices / (float)fullVertices;
                    Assert.That(vertexRatio, Is.InRange(0.30f, 0.45f),
                        "The approved Mobile mesh should retain its authored coarse silhouette while materially reducing vertex processing.");
                    Assert.AreEqual(
                        full.GetComponentsInChildren<MeshFilter>(true).Length,
                        mobile.GetComponentsInChildren<MeshFilter>(true).Length,
                        "The mobile derivative must preserve all character mesh sections.");
                    
                    Animation fullAnimation = full.GetComponentInChildren<Animation>(true);
                    Animation mobileAnimation = mobile.GetComponentInChildren<Animation>(true);
                    Assert.IsNotNull(fullAnimation);
                    Assert.IsNotNull(mobileAnimation);
                    Assert.AreEqual(18, fullAnimation.GetClipCount());
                    Assert.AreEqual(fullAnimation.GetClipCount(), mobileAnimation.GetClipCount(),
                        "The mobile derivative must preserve the full authored motion library.");
                }
                finally
                {
                    DespawnSafely(models, mobile);
                    DespawnSafely(models, full);
                }
            }
        }

        [TestCase("Airman")]
        [TestCase("Warden")]
        public void OptionalLowAndMediumRequestsResolveToTheCanonicalModelWhenNoTierPayloadExists(string modelName)
        {
            using (var models = new FieldModels())
            {
                GameObject full = null;
                GameObject low = null;
                GameObject medium = null;
                try
                {
                    full = models.Spawn(modelName);
                    low = models.Spawn(modelName + "Low");
                    medium = models.Spawn(modelName + "Medium");

                    int expectedVertices = CountVertices(full);
                    Assert.Greater(expectedVertices, 0);
                    Assert.AreEqual(expectedVertices, CountVertices(low));
                    Assert.AreEqual(expectedVertices, CountVertices(medium));
                }
                finally
                {
                    DespawnSafely(models, medium);
                    DespawnSafely(models, low);
                    DespawnSafely(models, full);
                }
            }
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
        public void GoldenSchemaFixturesMigrateToCurrentVersionWithoutLosingExistingProgress(int version)
        {
            string fixturePath = System.IO.Path.Combine(
                Application.dataPath, "Tests", "Fixtures", "SaveSchema", "v" + version + ".json");
            Assert.IsTrue(System.IO.File.Exists(fixturePath),
                "Committed golden fixture is missing: " + fixturePath);
            string json = System.IO.File.ReadAllText(fixturePath);

            Assert.IsTrue(AdventureSaveSystem.TryDecode(json, out AdventureSaveData loaded),
                "Schema v" + version + " must decode.");
            Assert.NotNull(loaded);
            Assert.AreEqual(6, loaded.schemaVersion);
            Assert.AreEqual("Chapter01", loaded.lastScene, "Legacy Island scene names must migrate.");
            Assert.AreEqual("01-02", loaded.campaignMissionId);
            CollectionAssert.Contains(loaded.campaignObjectiveIds, "forest.map");
            CollectionAssert.Contains(loaded.clearedPatrolIds, "patrol.alpha");
            Assert.AreEqual(1, loaded.inventoryItemIds.Length);
            Assert.AreEqual(2, loaded.inventoryQuantities[0]);

            if (version < 3)
            {
                CollectionAssert.Contains(loaded.unlockedWeaponIds, "K9");
                CollectionAssert.Contains(loaded.unlockedWeaponIds, "AR4");
            }
            else
            {
                CollectionAssert.AreEqual(new[] { "K9" }, loaded.unlockedWeaponIds);
                Assert.AreEqual("K9", loaded.selectedPrimaryWeaponId);
            }

            Assert.NotNull(loaded.worldMemory);
            Assert.NotNull(loaded.worldConsequences);
            if (version < 4)
                Assert.AreEqual(0, loaded.worldMemory.events.Length,
                    "Pre-v4 saves receive an empty world-memory ledger.");
            else
                Assert.AreEqual(2L, loaded.worldMemory.nextTick,
                    "The v4 world-memory sequence metadata must survive migration.");

            if (version < 5)
                Assert.AreEqual(0, loaded.worldConsequences.regions.Length,
                    "Pre-v5 saves receive an empty regional consequence ledger.");
            else
            {
                Assert.AreEqual(1, loaded.worldConsequences.regions.Length);
                Assert.AreEqual(0.4f, loaded.worldConsequences.regions[0].infectionPressure, 0.001f);
                Assert.AreEqual(9L, loaded.worldConsequences.regions[0].simulationTick);
            }

            if (version < 6)
            {
                Assert.IsTrue(loaded.hasSurvivalState);
                Assert.AreEqual(100f, loaded.survivalHydration);
                Assert.AreEqual(100f, loaded.survivalNutrition);
                Assert.AreEqual(0f, loaded.survivalFatigue);
                Assert.AreEqual(0f, loaded.survivalStress);
            }
            else
            {
                Assert.IsTrue(loaded.hasSurvivalState);
                Assert.AreEqual(72f, loaded.survivalHydration);
                Assert.AreEqual(64f, loaded.survivalNutrition);
                Assert.AreEqual(14f, loaded.survivalFatigue);
                Assert.AreEqual(8f, loaded.survivalStress);
            }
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
