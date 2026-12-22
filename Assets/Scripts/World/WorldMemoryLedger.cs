using System;

namespace DeadEarth.World
{
    /// <summary>
    /// Campaign-persistent records only. Transient sound pulses and particles do not belong here.
    /// </summary>
    public enum WorldMemoryPersistenceTier
    {
        Transient = 0,
        Session = 1,
        Campaign = 2
    }

    [Serializable]
    public sealed class WorldMemorySaveData
    {
        public int schemaVersion = 1;
        public long nextTick = 1;
        public WorldMemoryEventData[] events = Array.Empty<WorldMemoryEventData>();
        public WorldPlayerObservationData[] playerObservations = Array.Empty<WorldPlayerObservationData>();
    }

    [Serializable]
    public sealed class WorldMemoryEventData
    {
        public string eventId;
        public string idempotencyKey;
        public string regionId;
        public string eventType;
        public string sourceId;
        public string detailCode;
        public string rulesetRevision = "cwm.runtime.v1";
        public string[] targetIds = Array.Empty<string>();
        public string[] parentEventIds = Array.Empty<string>();
        public long tick;
        public int sequence;
        public int persistenceTier = (int)WorldMemoryPersistenceTier.Campaign;
        public bool hasPosition;
        public float positionX;
        public float positionY;
        public float positionZ;
    }

    /// <summary>
    /// A player's explicitly acquired knowledge. This is not a copy of the world's hidden truth.
    /// </summary>
    [Serializable]
    public sealed class WorldPlayerObservationData
    {
        public string observationId;
        public string traceId;
        public string incidentId;
        public string regionId;
        public string sourceEventId;
        public string channel;
        public string observedFactCode;
        public long acquiredTick;
        // 0 = noticed, 1 = examined, 2 = reconstructed. No hidden incident answer is stored.
        public int interactionDepth = 1;
    }

    /// <summary>
    /// Small, deterministic, append-only campaign ledger for meaningful world events.
    /// Parent references may only point to already committed events, which makes the graph acyclic.
    /// </summary>
    public static class WorldMemoryLedger
    {
        public const int CurrentSchemaVersion = 1;
        public const int MaxCampaignEvents = 128;
        public const int MaxPlayerObservations = 32;
        public const int MaxParentsPerEvent = 8;
        public const int MaxTargetsPerEvent = 16;

        const int MaxStableIdLength = 128;
        const int MaxKeyLength = 192;

        public static WorldMemorySaveData CreateEmpty()
        {
            return new WorldMemorySaveData
            {
                schemaVersion = CurrentSchemaVersion,
                nextTick = 1,
                events = Array.Empty<WorldMemoryEventData>(),
                playerObservations = Array.Empty<WorldPlayerObservationData>()
            };
        }

        /// <summary>
        /// Records a first-time trace inspection as two linked records:
        /// a campaign event and a player observation. Existing observations are idempotent.
        /// </summary>
        public static bool TryRecordPlayerTraceObservation(
            WorldMemorySaveData state,
            string traceId,
            string regionId,
            string incidentId,
            string channel,
            out bool added,
            out string error)
        {
            added = false;
            error = string.Empty;

            if (state == null)
                return Fail("World-memory state is missing.", out error);
            if (!IsStableId(traceId))
                return Fail("Trace ID is empty, too long, or contains unsupported characters.", out error);
            if (!IsStableId(regionId))
                return Fail("Region ID is invalid.", out error);
            if (!string.IsNullOrEmpty(incidentId) && !IsStableId(incidentId))
                return Fail("Incident ID is invalid.", out error);
            if (!IsStableId(channel))
                return Fail("Observation channel is invalid.", out error);

            if (state.playerObservations == null)
                state.playerObservations = Array.Empty<WorldPlayerObservationData>();

            if (FindObservationByTrace(state, traceId) != null)
                return true;

            if (state.playerObservations.Length >= MaxPlayerObservations)
                return Fail("Player-observation budget is full; campaign discovery can still be retained.", out error);

            string eventId = "event.player.trace-discovered." + traceId;
            string observationId = "observation.player.trace." + traceId;
            string idempotencyKey = "player-trace-discovery:" + traceId;

            if (!IsStableKey(eventId) || !IsStableKey(observationId) || !IsStableKey(idempotencyKey))
                return Fail("Derived world-memory identifier exceeds the supported length.", out error);

            for (int i = 0; i < state.playerObservations.Length; i++)
            {
                WorldPlayerObservationData existing = state.playerObservations[i];
                if (existing != null && existing.observationId == observationId)
                    return Fail("Observation ID is already used by another trace.", out error);
            }

            long tick = GetNextTick(state);
            if (tick <= 0 || tick == long.MaxValue)
                return Fail("World-memory tick space is exhausted.", out error);

            WorldMemoryEventData proposed = new WorldMemoryEventData
            {
                eventId = eventId,
                idempotencyKey = idempotencyKey,
                regionId = regionId,
                eventType = "player.trace.discovered",
                sourceId = "ajax",
                detailCode = "echo-trace.first-discovery",
                rulesetRevision = "cwm.runtime.v1",
                targetIds = new[] { traceId },
                parentEventIds = Array.Empty<string>(),
                tick = tick,
                sequence = 0,
                persistenceTier = (int)WorldMemoryPersistenceTier.Campaign
            };

            WorldMemoryEventData committed;
            bool eventAdded;
            if (!TryAppendCampaignEvent(state, proposed, out committed, out eventAdded, out error))
                return false;

            // All observation validation and budget checks happen before the event append.
            // From here, the paired observation append cannot fail.
            WorldPlayerObservationData observation = new WorldPlayerObservationData
            {
                observationId = observationId,
                traceId = traceId,
                incidentId = incidentId ?? string.Empty,
                regionId = regionId,
                sourceEventId = committed.eventId,
                channel = channel,
                observedFactCode = "echo.fragment.presented",
                acquiredTick = committed.tick,
                interactionDepth = 1
            };
            state.playerObservations = Append(state.playerObservations, observation);
            added = true;
            return true;
        }

        /// <summary>
        /// Adds one campaign event. A repeated idempotency key is accepted only when its
        /// semantic payload matches; conflicting reuse is rejected.
        /// </summary>
        public static bool TryAppendCampaignEvent(
            WorldMemorySaveData state,
            WorldMemoryEventData proposed,
            out WorldMemoryEventData committed,
            out bool added,
            out string error)
        {
            committed = null;
            added = false;
            error = string.Empty;

            if (state == null || proposed == null)
                return Fail("World-memory state or event is missing.", out error);
            if (state.schemaVersion != CurrentSchemaVersion)
                return Fail("Unsupported world-memory schema version.", out error);
            if (!IsStableKey(proposed.eventId) || !IsStableKey(proposed.idempotencyKey) ||
                !IsStableId(proposed.regionId) || !IsStableId(proposed.eventType))
                return Fail("Event identifiers, region, or event type are invalid.", out error);
            if (!string.IsNullOrEmpty(proposed.sourceId) && !IsStableId(proposed.sourceId))
                return Fail("Event source ID is invalid.", out error);
            if (!string.IsNullOrEmpty(proposed.detailCode) && !IsStableId(proposed.detailCode))
                return Fail("Event detail code is invalid.", out error);
            if (string.IsNullOrEmpty(proposed.rulesetRevision) || proposed.rulesetRevision.Length > 64)
                return Fail("Ruleset revision is invalid.", out error);
            if (proposed.persistenceTier != (int)WorldMemoryPersistenceTier.Campaign)
                return Fail("Only campaign-persistent events may enter this save ledger.", out error);
            if (proposed.tick <= 0 || proposed.tick == long.MaxValue || proposed.sequence < 0)
                return Fail("Event ordering values are invalid.", out error);
            if (proposed.hasPosition &&
                (!IsFinite(proposed.positionX) || !IsFinite(proposed.positionY) || !IsFinite(proposed.positionZ)))
                return Fail("Event position contains a non-finite value.", out error);

            string[] targets = proposed.targetIds ?? Array.Empty<string>();
            string[] parents = proposed.parentEventIds ?? Array.Empty<string>();
            if (targets.Length > MaxTargetsPerEvent || parents.Length > MaxParentsPerEvent)
                return Fail("Event target or parent count exceeds its bound.", out error);
            for (int i = 0; i < targets.Length; i++)
            {
                if (!IsStableId(targets[i]))
                    return Fail("Event contains an invalid target ID.", out error);
                for (int j = 0; j < i; j++)
                    if (targets[i] == targets[j])
                        return Fail("Event contains a duplicate target ID.", out error);
            }
            for (int i = 0; i < parents.Length; i++)
            {
                if (!IsStableKey(parents[i]))
                    return Fail("Event contains an invalid parent event ID.", out error);
                for (int j = 0; j < i; j++)
                    if (parents[i] == parents[j])
                        return Fail("Event contains a duplicate parent event ID.", out error);
            }

            if (state.events == null)
                state.events = Array.Empty<WorldMemoryEventData>();

            // Idempotency lookup precedes ordering checks: a replay can return the original
            // event even though the next campaign tick has advanced.
            for (int i = 0; i < state.events.Length; i++)
            {
                WorldMemoryEventData existing = state.events[i];
                if (existing == null) continue;
                if (existing.eventId == proposed.eventId)
                {
                    if (existing.idempotencyKey != proposed.idempotencyKey || !Equivalent(existing, proposed))
                        return Fail("Event ID was reused with a conflicting payload.", out error);
                    committed = existing;
                    return true;
                }
                if (existing.idempotencyKey == proposed.idempotencyKey)
                {
                    if (!Equivalent(existing, proposed))
                        return Fail("Idempotency key was reused with a conflicting payload.", out error);
                    committed = existing;
                    return true;
                }
            }

            if (state.events.Length >= MaxCampaignEvents)
                return Fail("Campaign event budget is full.", out error);

            if (state.events.Length > 0)
            {
                WorldMemoryEventData previous = state.events[state.events.Length - 1];
                if (previous == null || proposed.tick < previous.tick ||
                    (proposed.tick == previous.tick && proposed.sequence <= previous.sequence))
                    return Fail("Event order must be strictly increasing.", out error);
            }

            for (int i = 0; i < parents.Length; i++)
            {
                WorldMemoryEventData parent = FindEvent(state, parents[i]);
                if (parent == null)
                    return Fail("A causal parent must exist before its child is committed.", out error);
                if (parent.tick > proposed.tick ||
                    (parent.tick == proposed.tick && parent.sequence >= proposed.sequence))
                    return Fail("A causal parent must precede its child.", out error);
            }

            committed = Clone(proposed);
            committed.targetIds = CloneArray(targets);
            committed.parentEventIds = CloneArray(parents);
            state.events = Append(state.events, committed);
            state.nextTick = Math.Max(state.nextTick, proposed.tick + 1);
            added = true;
            return true;
        }

        /// <summary>
        /// Sanitizes optional world-memory save data without invalidating the surrounding campaign save.
        /// Invalid/future optional records are dropped; the primary campaign arrays remain untouched.
        /// </summary>
        public static WorldMemorySaveData Sanitize(WorldMemorySaveData source)
        {
            if (source == null || source.schemaVersion != CurrentSchemaVersion)
                return CreateEmpty();

            WorldMemorySaveData clean = CreateEmpty();
            WorldMemoryEventData[] sourceEvents = source.events ?? Array.Empty<WorldMemoryEventData>();
            int eventCount = Math.Min(sourceEvents.Length, MaxCampaignEvents);
            for (int i = 0; i < eventCount; i++)
            {
                WorldMemoryEventData item = sourceEvents[i];
                if (item == null) continue;
                WorldMemoryEventData ignored;
                bool added;
                string ignoredError;
                TryAppendCampaignEvent(clean, item, out ignored, out added, out ignoredError);
            }

            WorldPlayerObservationData[] sourceObservations =
                source.playerObservations ?? Array.Empty<WorldPlayerObservationData>();
            int observationCount = Math.Min(sourceObservations.Length, MaxPlayerObservations);
            for (int i = 0; i < observationCount; i++)
            {
                WorldPlayerObservationData item = sourceObservations[i];
                if (!IsValidObservation(clean, item) || HasObservationId(clean, item.observationId) ||
                    FindObservationByTrace(clean, item.traceId) != null)
                    continue;
                clean.playerObservations = Append(clean.playerObservations, Clone(item));
            }

            long minimumNextTick = clean.events.Length == 0 ? 1 : clean.events[clean.events.Length - 1].tick + 1;
            clean.nextTick = source.nextTick >= minimumNextTick && source.nextTick > 0
                ? source.nextTick
                : minimumNextTick;
            return clean;
        }

        static bool IsValidObservation(WorldMemorySaveData state, WorldPlayerObservationData item)
        {
            if (item == null || !IsStableKey(item.observationId) || !IsStableId(item.traceId) ||
                !IsStableId(item.regionId) || !IsStableId(item.channel) ||
                !IsStableId(item.observedFactCode) || item.acquiredTick <= 0 ||
                item.interactionDepth < 0 || item.interactionDepth > 2)
                return false;
            if (!string.IsNullOrEmpty(item.incidentId) && !IsStableId(item.incidentId))
                return false;

            WorldMemoryEventData source = FindEvent(state, item.sourceEventId);
            return source != null && source.regionId == item.regionId && source.tick <= item.acquiredTick &&
                   Contains(source.targetIds, item.traceId);
        }

        static bool HasObservationId(WorldMemorySaveData state, string observationId)
        {
            for (int i = 0; i < state.playerObservations.Length; i++)
                if (state.playerObservations[i].observationId == observationId) return true;
            return false;
        }

        static WorldPlayerObservationData FindObservationByTrace(WorldMemorySaveData state, string traceId)
        {
            if (state.playerObservations == null) return null;
            for (int i = 0; i < state.playerObservations.Length; i++)
            {
                WorldPlayerObservationData item = state.playerObservations[i];
                if (item != null && item.traceId == traceId) return item;
            }
            return null;
        }

        static WorldMemoryEventData FindEvent(WorldMemorySaveData state, string eventId)
        {
            if (state == null || state.events == null || string.IsNullOrEmpty(eventId)) return null;
            for (int i = 0; i < state.events.Length; i++)
            {
                WorldMemoryEventData item = state.events[i];
                if (item != null && item.eventId == eventId) return item;
            }
            return null;
        }

        static long GetNextTick(WorldMemorySaveData state)
        {
            long next = state.nextTick > 0 ? state.nextTick : 1;
            if (state.events != null)
            {
                for (int i = state.events.Length - 1; i >= 0; i--)
                {
                    WorldMemoryEventData last = state.events[i];
                    if (last == null) continue;
                    long afterLast = last.tick >= long.MaxValue - 1 ? long.MaxValue : last.tick + 1;
                    if (afterLast > next) next = afterLast;
                    break;
                }
            }
            return next;
        }

        static bool Equivalent(WorldMemoryEventData a, WorldMemoryEventData b)
        {
            return a.regionId == b.regionId && a.eventType == b.eventType &&
                   a.sourceId == b.sourceId && a.detailCode == b.detailCode &&
                   a.rulesetRevision == b.rulesetRevision &&
                   a.persistenceTier == b.persistenceTier && a.hasPosition == b.hasPosition &&
                   (!a.hasPosition || (a.positionX == b.positionX && a.positionY == b.positionY &&
                                       a.positionZ == b.positionZ)) &&
                   SameArray(a.targetIds, b.targetIds) && SameArray(a.parentEventIds, b.parentEventIds);
        }

        static bool SameArray(string[] a, string[] b)
        {
            a = a ?? Array.Empty<string>();
            b = b ?? Array.Empty<string>();
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        static bool Contains(string[] values, string value)
        {
            if (values == null || string.IsNullOrEmpty(value)) return false;
            for (int i = 0; i < values.Length; i++)
                if (values[i] == value) return true;
            return false;
        }

        static bool IsStableId(string value)
        {
            return IsStableKey(value) && value.Length <= MaxStableIdLength;
        }

        static bool IsStableKey(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > MaxKeyLength) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool allowed = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                               (c >= '0' && c <= '9') || c == '.' || c == '_' || c == '-' || c == ':';
                if (!allowed) return false;
            }
            return true;
        }

        static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }

        static T[] Append<T>(T[] values, T value)
        {
            values = values ?? Array.Empty<T>();
            T[] result = new T[values.Length + 1];
            Array.Copy(values, result, values.Length);
            result[result.Length - 1] = value;
            return result;
        }

        static string[] CloneArray(string[] source)
        {
            if (source == null || source.Length == 0) return Array.Empty<string>();
            string[] result = new string[source.Length];
            Array.Copy(source, result, source.Length);
            return result;
        }

        static WorldMemoryEventData Clone(WorldMemoryEventData source)
        {
            return new WorldMemoryEventData
            {
                eventId = source.eventId,
                idempotencyKey = source.idempotencyKey,
                regionId = source.regionId,
                eventType = source.eventType,
                sourceId = source.sourceId,
                detailCode = source.detailCode,
                rulesetRevision = source.rulesetRevision,
                targetIds = CloneArray(source.targetIds),
                parentEventIds = CloneArray(source.parentEventIds),
                tick = source.tick,
                sequence = source.sequence,
                persistenceTier = source.persistenceTier,
                hasPosition = source.hasPosition,
                positionX = source.positionX,
                positionY = source.positionY,
                positionZ = source.positionZ
            };
        }

        static WorldPlayerObservationData Clone(WorldPlayerObservationData source)
        {
            return new WorldPlayerObservationData
            {
                observationId = source.observationId,
                traceId = source.traceId,
                incidentId = source.incidentId,
                regionId = source.regionId,
                sourceEventId = source.sourceEventId,
                channel = source.channel,
                observedFactCode = source.observedFactCode,
                acquiredTick = source.acquiredTick,
                interactionDepth = source.interactionDepth
            };
        }
    }
}
