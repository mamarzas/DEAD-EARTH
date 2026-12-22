using System;
using DeadEarth.World;
using NUnit.Framework;

namespace DeadEarth.Tests
{
    public sealed class WorldMemoryLedgerTests
    {
        [Test]
        public void FirstTraceDiscoveryCreatesLinkedEventAndPlayerObservation()
        {
            WorldMemorySaveData state = WorldMemoryLedger.CreateEmpty();

            bool added;
            string error;
            Assert.IsTrue(WorldMemoryLedger.TryRecordPlayerTraceObservation(
                state, "trace.clinic-trolley", "redbay", "incident.medical",
                "echo-interaction", out added, out error), error);

            Assert.IsTrue(added);
            Assert.AreEqual(1, state.events.Length);
            Assert.AreEqual(1, state.playerObservations.Length);
            Assert.AreEqual("player.trace.discovered", state.events[0].eventType);
            Assert.AreEqual("ajax", state.events[0].sourceId);
            Assert.AreEqual(state.events[0].eventId, state.playerObservations[0].sourceEventId);
            Assert.AreEqual("trace.clinic-trolley", state.playerObservations[0].traceId);
            Assert.AreEqual("incident.medical", state.playerObservations[0].incidentId);
            Assert.AreEqual(1, state.playerObservations[0].interactionDepth);
        }

        [Test]
        public void RepeatedTraceDiscoveryIsIdempotent()
        {
            WorldMemorySaveData state = WorldMemoryLedger.CreateEmpty();
            bool added;
            string error;

            Assert.IsTrue(WorldMemoryLedger.TryRecordPlayerTraceObservation(
                state, "trace.radio", "redbay", string.Empty, "echo-interaction", out added, out error), error);
            Assert.IsTrue(added);

            Assert.IsTrue(WorldMemoryLedger.TryRecordPlayerTraceObservation(
                state, "trace.radio", "redbay", string.Empty, "echo-interaction", out added, out error), error);

            Assert.IsFalse(added);
            Assert.AreEqual(1, state.events.Length);
            Assert.AreEqual(1, state.playerObservations.Length);
        }

        [Test]
        public void CausalChildrenRequireAnEarlierCommittedParent()
        {
            WorldMemorySaveData state = WorldMemoryLedger.CreateEmpty();
            WorldMemoryEventData child = CreateEvent(
                "event.investigation", "key.investigation", "ai.investigated",
                2, new[] { "event.sound" });

            WorldMemoryEventData committed;
            bool added;
            string error;
            Assert.IsFalse(WorldMemoryLedger.TryAppendCampaignEvent(
                state, child, out committed, out added, out error));
            Assert.That(error, Does.Contain("parent"));

            WorldMemoryEventData parent = CreateEvent(
                "event.sound", "key.sound", "player.noise", 1, Array.Empty<string>());
            Assert.IsTrue(WorldMemoryLedger.TryAppendCampaignEvent(
                state, parent, out committed, out added, out error), error);
            Assert.IsTrue(added);

            Assert.IsTrue(WorldMemoryLedger.TryAppendCampaignEvent(
                state, child, out committed, out added, out error), error);
            Assert.IsTrue(added);
            Assert.AreEqual(2, state.events.Length);
        }

        [Test]
        public void IdempotencyKeyCannotBeReusedForDifferentMeaning()
        {
            WorldMemorySaveData state = WorldMemoryLedger.CreateEmpty();
            WorldMemoryEventData first = CreateEvent(
                "event.generator-off", "key.generator", "facility.power-lost",
                1, Array.Empty<string>());
            WorldMemoryEventData conflict = CreateEvent(
                "event.generator-on", "key.generator", "facility.power-restored",
                2, Array.Empty<string>());

            WorldMemoryEventData committed;
            bool added;
            string error;
            Assert.IsTrue(WorldMemoryLedger.TryAppendCampaignEvent(
                state, first, out committed, out added, out error), error);
            Assert.IsFalse(WorldMemoryLedger.TryAppendCampaignEvent(
                state, conflict, out committed, out added, out error));
            Assert.That(error, Does.Contain("conflicting"));
            Assert.AreEqual(1, state.events.Length);
        }

        [Test]
        public void NonFiniteWorldPositionsAreRejected()
        {
            WorldMemorySaveData state = WorldMemoryLedger.CreateEmpty();
            WorldMemoryEventData invalid = CreateEvent(
                "event.bad-position", "key.bad-position", "world.object-moved",
                1, Array.Empty<string>());
            invalid.hasPosition = true;
            invalid.positionX = float.NaN;

            WorldMemoryEventData committed;
            bool added;
            string error;
            Assert.IsFalse(WorldMemoryLedger.TryAppendCampaignEvent(
                state, invalid, out committed, out added, out error));
            Assert.That(error, Does.Contain("non-finite"));
            Assert.AreEqual(0, state.events.Length);
        }

        [Test]
        public void ObservationBudgetDoesNotCreateAnOrphanEvent()
        {
            WorldMemorySaveData state = WorldMemoryLedger.CreateEmpty();
            bool added;
            string error;

            for (int i = 0; i < WorldMemoryLedger.MaxPlayerObservations; i++)
            {
                string traceId = "trace.fixture-" + i;
                Assert.IsTrue(WorldMemoryLedger.TryRecordPlayerTraceObservation(
                    state, traceId, "redbay", string.Empty, "echo-interaction", out added, out error), error);
                Assert.IsTrue(added);
            }

            Assert.IsFalse(WorldMemoryLedger.TryRecordPlayerTraceObservation(
                state, "trace.over-budget", "redbay", string.Empty, "echo-interaction", out added, out error));
            Assert.That(error, Does.Contain("budget"));
            Assert.AreEqual(WorldMemoryLedger.MaxPlayerObservations, state.playerObservations.Length);
            Assert.AreEqual(WorldMemoryLedger.MaxPlayerObservations, state.events.Length);
        }

        [Test]
        public void SanitizerDropsInvalidOptionalObservationButKeepsValidEvent()
        {
            WorldMemorySaveData source = WorldMemoryLedger.CreateEmpty();
            WorldMemoryEventData valid = CreateEvent(
                "event.valid", "key.valid", "world.fixture", 1, Array.Empty<string>());
            source.events = new[] { valid };
            source.playerObservations = new[]
            {
                new WorldPlayerObservationData
                {
                    observationId = "observation.bad",
                    traceId = "trace.bad",
                    regionId = "redbay",
                    sourceEventId = "event.missing",
                    channel = "visual",
                    observedFactCode = "trace.seen",
                    acquiredTick = 1,
                    interactionDepth = 1
                }
            };

            WorldMemorySaveData clean = WorldMemoryLedger.Sanitize(source);
            Assert.AreEqual(1, clean.events.Length);
            Assert.AreEqual(0, clean.playerObservations.Length);
        }

        [Test]
        public void VersionThreeSaveMigratesAndPreservesCampaignProgress()
        {
            const string json =
                "{\"schemaVersion\":3,\"campaignMissionId\":\"01-02\"," +
                "\"campaignObjectiveIds\":[\"shore.radio\"],\"discoveredTraceIds\":[\"trace.old\"]," +
                "\"campaignSquadTrust\":4}";

            AdventureSaveData loaded;
            Assert.IsTrue(AdventureSaveSystem.TryDecode(json, out loaded));
            Assert.AreEqual(4, loaded.schemaVersion);
            Assert.AreEqual("01-02", loaded.campaignMissionId);
            CollectionAssert.Contains(loaded.campaignObjectiveIds, "shore.radio");
            CollectionAssert.Contains(loaded.discoveredTraceIds, "trace.old");
            Assert.IsNotNull(loaded.worldMemory);
            Assert.AreEqual(0, loaded.worldMemory.events.Length);
            Assert.AreEqual(0, loaded.worldMemory.playerObservations.Length);
            Assert.AreEqual(4, loaded.campaignSquadTrust);
        }

        [Test]
        public void UnknownOptionalWorldMemoryVersionDoesNotInvalidateCampaignSave()
        {
            const string json =
                "{\"schemaVersion\":4,\"campaignMissionId\":\"01-03\"," +
                "\"discoveredTraceIds\":[\"trace.saved\"]," +
                "\"worldMemory\":{\"schemaVersion\":99,\"events\":[],\"playerObservations\":[]}}";

            AdventureSaveData loaded;
            Assert.IsTrue(AdventureSaveSystem.TryDecode(json, out loaded));
            Assert.AreEqual("01-03", loaded.campaignMissionId);
            CollectionAssert.Contains(loaded.discoveredTraceIds, "trace.saved");
            Assert.AreEqual(WorldMemoryLedger.CurrentSchemaVersion, loaded.worldMemory.schemaVersion);
            Assert.AreEqual(0, loaded.worldMemory.events.Length);
        }

        static WorldMemoryEventData CreateEvent(
            string eventId, string idempotencyKey, string eventType,
            long tick, string[] parents)
        {
            return new WorldMemoryEventData
            {
                eventId = eventId,
                idempotencyKey = idempotencyKey,
                regionId = "redbay",
                eventType = eventType,
                sourceId = "fixture",
                detailCode = "test.event",
                rulesetRevision = "cwm.runtime.v1",
                targetIds = Array.Empty<string>(),
                parentEventIds = parents,
                tick = tick,
                sequence = 0,
                persistenceTier = (int)WorldMemoryPersistenceTier.Campaign
            };
        }
    }
}
