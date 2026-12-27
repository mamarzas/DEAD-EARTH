using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using DeadEarth.Characters;
using DeadEarth.Combat;

namespace DeadEarth.World
{
    [Serializable]
    public sealed class WorldConsequenceSaveData
    {
        public int schemaVersion = 1;
        public WorldConsequenceState[] regions = Array.Empty<WorldConsequenceState>();
    }

    /// <summary>
    /// Bridges deterministic regional rules to save data and gameplay events.
    /// One-minute simulation cadence is deliberate: this is not frame-rate dependent.
    /// </summary>
    public sealed class WorldConsequenceRuntime : MonoBehaviour
    {
        const float SimulationIntervalSeconds = 60f;
        const int RetainedSignalWindow = 64;
        static WorldConsequenceRuntime instance;
        float simulationAccumulator;
        long signalSequence;
        string activeRegionId = "redbay";

        public static WorldConsequenceRuntime Instance => instance;

        static WorldConsequenceState CurrentRegionState
        {
            get
            {
                return instance == null ? null : instance.GetOrCreateRegion(GetRegionId());
            }
        }

        public static float RegionalEnemyAlert
        {
            get { WorldConsequenceState s = CurrentRegionState; return s != null ? Mathf.Clamp01(s.enemyAlert) : 0f; }
        }
        public static float RegionalInfectionPressure
        {
            get { WorldConsequenceState s = CurrentRegionState; return s != null ? Mathf.Clamp01(s.infectionPressure) : 0f; }
        }
        public static float RegionalPowerIntegrity
        {
            get { WorldConsequenceState s = CurrentRegionState; return s != null ? Mathf.Clamp01(s.powerIntegrity) : 1f; }
        }
        public static float RegionalSupplyLevel
        {
            get { WorldConsequenceState s = CurrentRegionState; return s != null ? Mathf.Clamp01(s.supplyLevel) : 0.5f; }
        }
        public static float RegionalSurvivorMorale
        {
            get { WorldConsequenceState s = CurrentRegionState; return s != null ? Mathf.Clamp01(s.survivorMorale) : 0.5f; }
        }
        public static float RegionalEvidenceQuality
        {
            get { WorldConsequenceState s = CurrentRegionState; return s != null ? Mathf.Clamp01(s.evidenceQuality) : 0f; }
        }
        public static float EnemyPerceptionMultiplier => 1f + RegionalEnemyAlert * 0.30f;

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(this); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureSaveData();
            activeRegionId = GetRegionId();
        }

        void OnEnable()
        {
            PerceptionNoiseBus.Emitted += OnPerceptionNoise;
            CombatNoiseBus.AcousticEmitted += OnCombatNoise;
        }

        void OnDisable()
        {
            PerceptionNoiseBus.Emitted -= OnPerceptionNoise;
            CombatNoiseBus.AcousticEmitted -= OnCombatNoise;
        }

        void Update()
        {
            if (AdventureSaveSystem.Instance == null || AdventureSaveSystem.Instance.NewerSavePresent ||
                SceneManager.GetActiveScene().name == "MainMenu" || Time.timeScale <= 0f)
                return;

            string region = GetRegionId();
            if (!string.Equals(region, activeRegionId, StringComparison.Ordinal))
            {
                activeRegionId = region;
                simulationAccumulator = 0f;
            }

            simulationAccumulator += Time.deltaTime;
            if (simulationAccumulator < SimulationIntervalSeconds) return;

            int intervals = Mathf.Min(10, Mathf.FloorToInt(simulationAccumulator / SimulationIntervalSeconds));
            simulationAccumulator -= intervals * SimulationIntervalSeconds;
            WorldConsequenceState state = GetOrCreateRegion(activeRegionId);
            string error;
            if (WorldConsequenceModel.Advance(state, intervals, out error))
                AdventureSaveSystem.SaveCurrent();
            else
                Debug.LogWarning("Regional simulation step skipped: " + error);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) AdventureSaveSystem.SaveCurrent();
        }

        void OnApplicationQuit() { AdventureSaveSystem.SaveCurrent(); }

        void OnPerceptionNoise(PerceptionNoiseBus.Stimulus stimulus)
        {
            float strength = Mathf.Clamp01(stimulus.Radius / 45f);
            ReportSignal(WorldConsequenceSignalKind.NoiseHeard, "noise", strength, false);
        }

        void OnCombatNoise(CombatNoiseBus.Stimulus stimulus)
        {
            float strength = Mathf.Clamp01(stimulus.Radius / 55f);
            ReportSignal(WorldConsequenceSignalKind.NoiseHeard, "combat-noise", strength, false);
        }

        public static bool ReportSignal(WorldConsequenceSignalKind kind, string sourceId, float strength = 1f, bool saveImmediately = true)
        {
            if (AdventureSaveSystem.Instance == null) return false;
            WorldConsequenceRuntime runtime = instance;
            if (runtime == null)
                runtime = AdventureSaveSystem.Instance.GetComponent<WorldConsequenceRuntime>();
            if (runtime == null) runtime = AdventureSaveSystem.Instance.gameObject.AddComponent<WorldConsequenceRuntime>();
            return runtime.ApplySignal(kind, sourceId, strength, saveImmediately, null);
        }

        public static bool ReportSignalOnce(WorldConsequenceSignalKind kind, string stableSignalId, float strength = 1f)
        {
            if (AdventureSaveSystem.Instance == null || string.IsNullOrWhiteSpace(stableSignalId))
                return false;
            WorldConsequenceRuntime runtime = instance;
            if (runtime == null)
                runtime = AdventureSaveSystem.Instance.GetComponent<WorldConsequenceRuntime>();
            if (runtime == null)
                runtime = AdventureSaveSystem.Instance.gameObject.AddComponent<WorldConsequenceRuntime>();
            string stableId = "action-" + SanitizeSource(stableSignalId, 80);
            // The interactable appends its provenance/memory event before its one durable
            // commit. Persisting here would split one action into two disk writes.
            return runtime.ApplySignal(kind, stableSignalId, strength, false, stableId);
        }

        bool ApplySignal(WorldConsequenceSignalKind kind, string sourceId, float strength, bool saveImmediately, string explicitSignalId)
        {
            WorldConsequenceState state = GetOrCreateRegion(GetRegionId());
            if (state.processedSignalIds == null) state.processedSignalIds = Array.Empty<string>();

            // Stable action retries are checked before window compaction.
            if (!string.IsNullOrEmpty(explicitSignalId))
            {
                for (int i = 0; i < state.processedSignalIds.Length; i++)
                    if (state.processedSignalIds[i] == explicitSignalId)
                        return true;
            }

            // Keep a bounded replay window. Runtime-generated IDs are monotonic and unique;
            // the last 64 are enough to protect retries without allowing an unbounded save.
            if (state.processedSignalIds.Length >= WorldConsequenceModel.MaxProcessedSignals)
            {
                int keep = Mathf.Min(RetainedSignalWindow, state.processedSignalIds.Length);
                string[] compacted = new string[keep];
                Array.Copy(state.processedSignalIds, state.processedSignalIds.Length - keep, compacted, 0, keep);
                state.processedSignalIds = compacted;
            }

            signalSequence++;
            string id = string.IsNullOrEmpty(explicitSignalId)
                ? "runtime-" + SanitizeSource(sourceId, 32) + "-" + DateTime.UtcNow.Ticks.ToString() + "-" + signalSequence.ToString()
                : explicitSignalId;
            WorldConsequenceSignal signal = new WorldConsequenceSignal
            {
                signalId = id,
                kind = kind,
                strength = Mathf.Clamp01(strength)
            };
            string error;
            bool applied;
            if (!WorldConsequenceModel.TryApply(state, signal, out applied, out error))
            {
                if (!string.IsNullOrEmpty(error)) Debug.LogWarning("Regional consequence ignored: " + error);
                return false;
            }
            if (saveImmediately) AdventureSaveSystem.SaveCurrentImmediate();
            return true;
        }

        WorldConsequenceState GetOrCreateRegion(string regionId)
        {
            EnsureSaveData();
            WorldConsequenceSaveData data = AdventureSaveSystem.Instance.Current.worldConsequences;
            for (int i = 0; i < data.regions.Length; i++)
            {
                WorldConsequenceState state = data.regions[i];
                if (state != null && state.regionId == regionId)
                    return state;
            }

            WorldConsequenceState created = WorldConsequenceModel.Create(regionId);
            WorldConsequenceState[] next = new WorldConsequenceState[data.regions.Length + 1];
            Array.Copy(data.regions, next, data.regions.Length);
            next[next.Length - 1] = created;
            data.regions = next;
            return created;
        }

        static void EnsureSaveData()
        {
            AdventureSaveSystem save = AdventureSaveSystem.Instance;
            if (save == null) return;
            if (save.Current.worldConsequences == null)
                save.Current.worldConsequences = new WorldConsequenceSaveData();
            WorldConsequenceSaveData data = save.Current.worldConsequences;
            if (data.schemaVersion != 1) data.schemaVersion = 1;
            if (data.regions == null) data.regions = Array.Empty<WorldConsequenceState>();
        }

        static string GetRegionId()
        {
            AdventureSaveSystem save = AdventureSaveSystem.Instance;
            int chapter = save != null && save.Current != null ? Mathf.Max(1, save.Current.campaignChapter) : 1;
            return chapter == 1 ? "redbay" : "chapter-" + chapter.ToString("00");
        }

        static string SanitizeSource(string source, int maxLength)
        {
            if (string.IsNullOrEmpty(source)) return "gameplay";
            System.Text.StringBuilder result = new System.Text.StringBuilder(maxLength);
            for (int i = 0; i < source.Length && result.Length < maxLength; i++)
            {
                char c = source[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                    (c >= '0' && c <= '9') || c == '.' || c == '_' || c == '-')
                    result.Append(c);
            }
            return result.Length == 0 ? "gameplay" : result.ToString();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}