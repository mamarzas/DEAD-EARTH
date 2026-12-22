using System;

namespace DeadEarth.World
{
    /// <summary>
    /// Deterministic, bounded regional consequence model. It deliberately has no Unity
    /// dependencies so campaign rules can be tested without loading a scene.
    /// One state instance represents one region, not the entire world.
    /// </summary>
    [Serializable]
    public sealed class WorldConsequenceState
    {
        public int schemaVersion = WorldConsequenceModel.CurrentSchemaVersion;
        public string regionId = "redbay";
        public long simulationTick;
        public float infectionPressure;
        public float enemyAlert;
        public float powerIntegrity = 1f;
        public float supplyLevel = 0.5f;
        public float survivorMorale = 0.5f;
        public float evidenceQuality;
        public string[] processedSignalIds = Array.Empty<string>();
    }

    public enum WorldConsequenceSignalKind
    {
        NoiseHeard = 0,
        EnemySighted = 1,
        GeneratorDestroyed = 2,
        SuppliesRecovered = 3,
        SurvivorRescued = 4,
        InfectionNestDestroyed = 5,
        AlarmDisabled = 6,
        SafehouseSecured = 7,
        EvidenceDocumented = 8,
        GeneratorRestored = 9,
        AlarmTriggered = 10
    }

    [Serializable]
    public sealed class WorldConsequenceSignal
    {
        public string signalId;
        public WorldConsequenceSignalKind kind;
        // Normalized to [0,1], never a raw damage or world-unit value.
        public float strength = 1f;
    }

    /// <summary>
    /// Pure deterministic rules for persistent regional consequences.
    /// Call Advance once per chosen simulation interval, not once per rendered frame.
    /// Replayed signal IDs are ignored, making save/load retries safe.
    /// </summary>
    public static class WorldConsequenceModel
    {
        public const int CurrentSchemaVersion = 1;
        public const int MaxProcessedSignals = 128;
        const int MaxSignalIdLength = 96;

        public static WorldConsequenceState Create(string regionId)
        {
            if (!IsValidId(regionId))
                throw new ArgumentException("A stable region ID is required.", nameof(regionId));

            return new WorldConsequenceState
            {
                schemaVersion = CurrentSchemaVersion,
                regionId = regionId,
                simulationTick = 0,
                infectionPressure = 0f,
                enemyAlert = 0f,
                powerIntegrity = 1f,
                supplyLevel = 0.5f,
                survivorMorale = 0.5f,
                evidenceQuality = 0f,
                processedSignalIds = Array.Empty<string>()
            };
        }

        public static bool TryApply(
            WorldConsequenceState state,
            WorldConsequenceSignal signal,
            out bool applied,
            out string error)
        {
            applied = false;
            error = string.Empty;

            if (state == null || signal == null)
                return Fail("State and signal are required.", out error);
            if (state.schemaVersion != CurrentSchemaVersion)
                return Fail("Unsupported consequence-state schema.", out error);
            if (!IsValidId(state.regionId) || !IsValidId(signal.signalId))
                return Fail("Region and signal IDs must be stable ASCII identifiers.", out error);
            if (!IsFinite(signal.strength) || signal.strength < 0f || signal.strength > 1f)
                return Fail("Signal strength must be finite and between zero and one.", out error);
            if (!Enum.IsDefined(typeof(WorldConsequenceSignalKind), signal.kind))
                return Fail("Unknown consequence signal kind.", out error);

            if (state.processedSignalIds == null)
                state.processedSignalIds = Array.Empty<string>();

            for (int i = 0; i < state.processedSignalIds.Length; i++)
            {
                if (state.processedSignalIds[i] == signal.signalId)
                    return true;
            }

            if (state.processedSignalIds.Length >= MaxProcessedSignals)
                return Fail("Regional signal budget is full; compact or archive the state before accepting more signals.", out error);

            float s = signal.strength;
            switch (signal.kind)
            {
                case WorldConsequenceSignalKind.NoiseHeard:
                    state.enemyAlert += 0.14f * s;
                    break;
                case WorldConsequenceSignalKind.EnemySighted:
                    state.enemyAlert += 0.22f * s;
                    state.survivorMorale -= 0.035f * s;
                    break;
                case WorldConsequenceSignalKind.GeneratorDestroyed:
                    state.powerIntegrity -= 0.35f * s;
                    state.infectionPressure += 0.08f * s;
                    state.enemyAlert += 0.08f * s;
                    break;
                case WorldConsequenceSignalKind.SuppliesRecovered:
                    state.supplyLevel += 0.20f * s;
                    state.survivorMorale += 0.04f * s;
                    break;
                case WorldConsequenceSignalKind.SurvivorRescued:
                    state.survivorMorale += 0.15f * s;
                    state.supplyLevel -= 0.025f * s;
                    break;
                case WorldConsequenceSignalKind.InfectionNestDestroyed:
                    state.infectionPressure -= 0.28f * s;
                    state.enemyAlert += 0.05f * s;
                    break;
                case WorldConsequenceSignalKind.AlarmDisabled:
                    state.enemyAlert -= 0.24f * s;
                    break;
                case WorldConsequenceSignalKind.SafehouseSecured:
                    state.survivorMorale += 0.10f * s;
                    state.enemyAlert -= 0.08f * s;
                    state.powerIntegrity += 0.03f * s;
                    break;
                case WorldConsequenceSignalKind.EvidenceDocumented:
                    state.evidenceQuality += 0.16f * s;
                    break;
                case WorldConsequenceSignalKind.GeneratorRestored:
                    state.powerIntegrity += 0.35f * s;
                    state.infectionPressure -= 0.02f * s;
                    break;
                case WorldConsequenceSignalKind.AlarmTriggered:
                    state.enemyAlert += 0.28f * s;
                    state.survivorMorale -= 0.025f * s;
                    break;
            }

            ClampState(state);
            string[] previous = state.processedSignalIds;
            string[] next = new string[previous.Length + 1];
            Array.Copy(previous, next, previous.Length);
            next[next.Length - 1] = signal.signalId;
            state.processedSignalIds = next;
            applied = true;
            return true;
        }

        /// <summary>
        /// Advances one abstract world interval. The caller chooses interval duration;
        /// never call this from Update without a fixed simulation cadence.
        /// </summary>
        public static bool Advance(WorldConsequenceState state, int intervals, out string error)
        {
            error = string.Empty;
            if (state == null || state.schemaVersion != CurrentSchemaVersion ||
                !IsValidId(state.regionId))
                return Fail("A valid current-schema regional state is required.", out error);
            if (intervals < 1 || intervals > 10000)
                return Fail("Advance interval must be between 1 and 10000.", out error);
            if (state.simulationTick > long.MaxValue - intervals)
                return Fail("Regional simulation tick is exhausted.", out error);

            for (int i = 0; i < intervals; i++)
            {
                state.infectionPressure += (1f - Clamp01(state.powerIntegrity)) * 0.004f;
                state.enemyAlert -= 0.025f;
                state.supplyLevel -= 0.0015f;
                if (state.supplyLevel > 0.35f)
                    state.survivorMorale += 0.001f;
                else
                    state.survivorMorale -= 0.0015f;
                state.simulationTick++;
            }

            ClampState(state);
            return true;
        }

        public static void Sanitize(WorldConsequenceState state)
        {
            if (state == null) return;
            if (state.schemaVersion != CurrentSchemaVersion)
            {
                string region = IsValidId(state.regionId) ? state.regionId : "redbay";
                WorldConsequenceState clean = Create(region);
                state.schemaVersion = clean.schemaVersion;
                state.simulationTick = clean.simulationTick;
                state.infectionPressure = clean.infectionPressure;
                state.enemyAlert = clean.enemyAlert;
                state.powerIntegrity = clean.powerIntegrity;
                state.supplyLevel = clean.supplyLevel;
                state.survivorMorale = clean.survivorMorale;
                state.evidenceQuality = clean.evidenceQuality;
                state.processedSignalIds = clean.processedSignalIds;
                return;
            }

            if (!IsValidId(state.regionId)) state.regionId = "redbay";
            if (state.simulationTick < 0) state.simulationTick = 0;
            state.processedSignalIds = SanitizeIds(state.processedSignalIds);
            ClampState(state);
        }

        static string[] SanitizeIds(string[] source)
        {
            if (source == null || source.Length == 0) return Array.Empty<string>();
            int count = Math.Min(source.Length, MaxProcessedSignals);
            string[] result = new string[count];
            int used = 0;
            for (int i = 0; i < source.Length && used < count; i++)
            {
                string id = source[i];
                if (!IsValidId(id)) continue;
                bool duplicate = false;
                for (int j = 0; j < used; j++)
                    if (result[j] == id) { duplicate = true; break; }
                if (!duplicate) result[used++] = id;
            }
            if (used == result.Length) return result;
            Array.Resize(ref result, used);
            return result;
        }

        static void ClampState(WorldConsequenceState state)
        {
            state.infectionPressure = Clamp01(state.infectionPressure);
            state.enemyAlert = Clamp01(state.enemyAlert);
            state.powerIntegrity = Clamp01(state.powerIntegrity);
            state.supplyLevel = Clamp01(state.supplyLevel);
            state.survivorMorale = Clamp01(state.survivorMorale);
            state.evidenceQuality = Clamp01(state.evidenceQuality);
        }

        static float Clamp01(float value)
        {
            if (!IsFinite(value)) return 0f;
            return value < 0f ? 0f : value > 1f ? 1f : value;
        }

        static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        static bool IsValidId(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > MaxSignalIdLength) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') &&
                    !(c >= '0' && c <= '9') && c != '.' && c != '_' && c != '-')
                    return false;
            }
            return true;
        }

        static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}