using System;
using System.IO;
using System.Text;
using DeadEarth.Settings;
using UnityEngine;

namespace DeadEarth.Performance
{
    /// <summary>Allocation-bounded math shared by the runtime budget governor and EditMode tests.</summary>
    public static class MobileRuntimeBudgetMath
    {
        public static bool IsValidFrameSample(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value) && value > 0.01 && value < 1000.0;

        public static float Percentile(float[] values, int count, float percentile, float[] scratch)
        {
            if (values == null || scratch == null || count <= 0 ||
                count > values.Length || count > scratch.Length)
                return -1f;

            Array.Copy(values, scratch, count);
            Array.Sort(scratch, 0, count);
            float p = Mathf.Clamp01(percentile);
            int index = Mathf.Clamp(Mathf.CeilToInt(p * count) - 1, 0, count - 1);
            return scratch[index];
        }

        public static int EvaluateNextTier(
            int currentTier, bool sustainedPressure, bool criticalThermal, bool recoveryHoldComplete)
        {
            int tier = Mathf.Clamp(currentTier, 0, 3);
            if (criticalThermal)
                return Mathf.Min(3, tier + 2);
            if (sustainedPressure)
                return Mathf.Min(3, tier + 1);
            if (recoveryHoldComplete)
                return Mathf.Max(0, tier - 1);
            return tier;
        }
    }

    /// <summary>
    /// Runtime-only mobile quality adaptation. It uses captured engine/device evidence,
    /// keeps a bounded timing window, applies reversible quality overrides, and never
    /// writes adaptive state into the user's persisted GraphicsPreset.
    /// </summary>
    [DefaultExecutionOrder(900)]
    [DisallowMultipleComponent]
    public sealed class MobileRuntimeBudgetGovernor : MonoBehaviour
    {
        public const int SampleCapacity = 120;
        private const int TimingBatchCapacity = 32;
        private const int ThermalNotAvailable = -1;
        private const float FrameTimingReadInterval = 0.50f;
        private const float TimingSampleFreshnessSeconds = 2.50f;
        private const float ThermalPollInterval = 10f;
        private const float EvaluationInterval = 5f;

        private static readonly float[] LodBiasScale = { 1f, 0.86f, 0.72f, 0.56f };
        private static readonly float[] ShadowDistanceScale = { 1f, 0.86f, 0.70f, 0.50f };

        [Header("Sampling")]
        [SerializeField, Min(8)] private int minimumSamplesForDecision = 24;
        [SerializeField, Range(0.65f, 0.99f)] private float pressureThreshold = 0.90f;
        [SerializeField, Range(0.35f, 0.85f)] private float recoveryThreshold = 0.68f;
        [SerializeField, Min(1f)] private float degradeHoldSeconds = 5f;
        [SerializeField, Min(10f)] private float recoveryHoldSeconds = 30f;
        [SerializeField, Min(5f)] private float reportWriteIntervalSeconds = 30f;

        private readonly FrameTiming[] frameTimings = new FrameTiming[TimingBatchCapacity];
        private readonly float[] cpuSamples = new float[SampleCapacity];
        private readonly float[] gpuSamples = new float[SampleCapacity];
        private readonly float[] cpuScratch = new float[SampleCapacity];
        private readonly float[] gpuScratch = new float[SampleCapacity];

        private int cpuWriteIndex;
        private int gpuWriteIndex;
        private int cpuSampleCount;
        private int gpuSampleCount;
        private int currentTier;
        private int thermalStatus = ThermalNotAvailable;
        private float lastCpuSampleAt = -1f;
        private float lastGpuSampleAt = -1f;
        private double lastFrameStartTimestamp = -1d;
        private float nextTimingReadAt;
        private float nextThermalPollAt;
        private float nextEvaluationAt;
        private float nextReportAt;
        private float pressureSince = -1f;
        private float stableSince = -1f;
        private bool frameTimingAvailable;
        private bool baselineCaptured;
        private bool reportWriteInProgress;
        private float baselineLodBias;
        private float baselineShadowDistance;
        private ShadowQuality baselineShadowQuality;
        private GraphicsPreset baselineGraphicsPreset;
        private int baselineTargetFrameRate;

        public static bool PreferMobileCharacterTiers { get; private set; }
        public bool FrameTimingAvailable => frameTimingAvailable;
        public int ThermalStatus => thermalStatus;
        public int CurrentTier => currentTier;
        public int CpuSampleCount => cpuSampleCount;
        public int GpuSampleCount => gpuSampleCount;
        public float CpuP50Milliseconds => Percentile(cpuSamples, cpuSampleCount, 0.50f, cpuScratch);
        public float CpuP95Milliseconds => Percentile(cpuSamples, cpuSampleCount, 0.95f, cpuScratch);
        public float CpuP99Milliseconds => Percentile(cpuSamples, cpuSampleCount, 0.99f, cpuScratch);
        public float GpuP50Milliseconds => Percentile(gpuSamples, gpuSampleCount, 0.50f, gpuScratch);
        public float GpuP95Milliseconds => Percentile(gpuSamples, gpuSampleCount, 0.95f, gpuScratch);
        public float GpuP99Milliseconds => Percentile(gpuSamples, gpuSampleCount, 0.99f, gpuScratch);
        public float TargetFrameBudgetMilliseconds
        {
            get
            {
                GameSettingsService service = GameSettingsService.Instance;
                int target = service ? service.Current.targetFrameRate : Application.targetFrameRate;
                if (target <= 0) target = 30;
                return 1000f / Mathf.Clamp(target, 15, 120);
            }
        }

        private string ReportPath => Path.Combine(
            Application.persistentDataPath, "DEAD-EARTH", "mobile-runtime-budget.json");

        private void Start()
        {
            CaptureBaseline();
            frameTimingAvailable = FrameTimingManager.IsFeatureEnabled();
            float now = Time.unscaledTime;
            nextTimingReadAt = now + FrameTimingReadInterval;
            nextThermalPollAt = now;
            nextEvaluationAt = now + EvaluationInterval;
            nextReportAt = now + reportWriteIntervalSeconds;

            GameSettingsService settings = GameSettingsService.Instance;
            if (settings)
                settings.Changed += OnSettingsChanged;

            PollThermalStatus();
            SaveReport();
            Debug.Log(
                "[DEAD-EARTH MobileBudget] initialized | frame timing: " +
                (frameTimingAvailable ? "available" : "NOT_AVAILABLE") +
                " | thermal: " + ThermalStatusName(thermalStatus) +
                " | user preset preserved.", this);
        }

        private void Update()
        {
            if (frameTimingAvailable)
            {
                FrameTimingManager.CaptureFrameTimings();
                if (Time.unscaledTime >= nextTimingReadAt)
                {
                    nextTimingReadAt = Time.unscaledTime + FrameTimingReadInterval;
                    ReadFrameTimingBatch();
                }
            }

            if (Time.unscaledTime >= nextThermalPollAt)
            {
                nextThermalPollAt = Time.unscaledTime + ThermalPollInterval;
                PollThermalStatus();
            }

            if (Time.unscaledTime >= nextEvaluationAt)
            {
                nextEvaluationAt = Time.unscaledTime + EvaluationInterval;
                EvaluateBudget();
            }

            if (Time.unscaledTime >= nextReportAt)
            {
                nextReportAt = Time.unscaledTime + Mathf.Max(5f, reportWriteIntervalSeconds);
                SaveReport();
            }
        }

        private void CaptureBaseline()
        {
            baselineLodBias = Mathf.Max(0.01f, QualitySettings.lodBias);
            baselineShadowDistance = Mathf.Max(0f, QualitySettings.shadowDistance);
            baselineShadowQuality = QualitySettings.shadows;
            GameSettingsService service = GameSettingsService.Instance;
            baselineGraphicsPreset = service ? service.Current.graphicsPreset : GraphicsPreset.Balanced;
            baselineTargetFrameRate = Application.targetFrameRate;
            baselineCaptured = true;
            ApplyTier(currentTier);
        }

        private void OnSettingsChanged(GameSettingsData settings)
        {
            if (settings == null || settings.graphicsPreset == baselineGraphicsPreset)
                return;

            // GameSettingsService applies the newly selected baseline before raising Changed.
            // Re-capture that new user choice, then reapply only the current transient tier.
            CaptureBaseline();
        }

        private void ReadFrameTimingBatch()
        {
            uint received = FrameTimingManager.GetLatestTimings(
                (uint)frameTimings.Length, frameTimings);
            if (received == 0)
                return;

            // The API returns newest first. Process oldest to newest and reject duplicate stamps.
            for (int i = (int)received - 1; i >= 0; i--)
            {
                FrameTiming timing = frameTimings[i];
                double stamp = timing.frameStartTimestamp;
                if (double.IsNaN(stamp) || double.IsInfinity(stamp) ||
                    stamp <= lastFrameStartTimestamp)
                    continue;

                lastFrameStartTimestamp = stamp;
                if (MobileRuntimeBudgetMath.IsValidFrameSample(timing.cpuMainThreadFrameTime))
                    AddCpuSample((float)timing.cpuMainThreadFrameTime);
                if (MobileRuntimeBudgetMath.IsValidFrameSample(timing.gpuFrameTime))
                    AddGpuSample((float)timing.gpuFrameTime);
            }
        }

        private void AddCpuSample(float sample)
        {
            float now = Time.unscaledTime;
            if (MobileRuntimeBudgetPolicy.ShouldResetSampleWindow(
                    cpuSampleCount > 0, now, lastCpuSampleAt, TimingSampleFreshnessSeconds))
            {
                // A new sample must not make an old percentile window appear fresh again.
                cpuWriteIndex = 0;
                cpuSampleCount = 0;
            }

            cpuSamples[cpuWriteIndex] = sample;
            cpuWriteIndex = (cpuWriteIndex + 1) % SampleCapacity;
            cpuSampleCount = Mathf.Min(SampleCapacity, cpuSampleCount + 1);
            lastCpuSampleAt = now;
        }

        private void AddGpuSample(float sample)
        {
            float now = Time.unscaledTime;
            if (MobileRuntimeBudgetPolicy.ShouldResetSampleWindow(
                    gpuSampleCount > 0, now, lastGpuSampleAt, TimingSampleFreshnessSeconds))
            {
                // Keep CPU/GPU sample ages independent; one source may recover before the other.
                gpuWriteIndex = 0;
                gpuSampleCount = 0;
            }

            gpuSamples[gpuWriteIndex] = sample;
            gpuWriteIndex = (gpuWriteIndex + 1) % SampleCapacity;
            gpuSampleCount = Mathf.Min(SampleCapacity, gpuSampleCount + 1);
            lastGpuSampleAt = now;
        }

        private static float Percentile(float[] samples, int count, float percentile, float[] scratch)
        {
            return MobileRuntimeBudgetMath.Percentile(samples, count, percentile, scratch);
        }

        private void PollThermalStatus()
        {
            thermalStatus = ReadThermalStatus();
        }

        private static int ReadThermalStatus()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    if (version.GetStatic<int>("SDK_INT") < 29)
                        return ThermalNotAvailable;
                }

                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity == null)
                        return ThermalNotAvailable;
                    using (AndroidJavaObject power = activity.Call<AndroidJavaObject>(
                        "getSystemService", "power"))
                    {
                        return power != null
                            ? Mathf.Clamp(power.Call<int>("getCurrentThermalStatus"), 0, 6)
                            : ThermalNotAvailable;
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[DEAD-EARTH MobileBudget] Thermal API unavailable: " + exception.GetType().Name);
                return ThermalNotAvailable;
            }
#else
            return ThermalNotAvailable;
#endif
        }

        private void EvaluateBudget()
        {
            if (!baselineCaptured)
                return;

            float now = Time.unscaledTime;
            bool enoughCpu = cpuSampleCount >= Mathf.Max(8, minimumSamplesForDecision) &&
                MobileRuntimeBudgetPolicy.HasFreshSamples(
                    true, now, lastCpuSampleAt, TimingSampleFreshnessSeconds);
            bool enoughGpu = gpuSampleCount >= Mathf.Max(8, minimumSamplesForDecision / 2) &&
                MobileRuntimeBudgetPolicy.HasFreshSamples(
                    true, now, lastGpuSampleAt, TimingSampleFreshnessSeconds);
            bool thermalAvailable = thermalStatus != ThermalNotAvailable;
            if (!MobileRuntimeBudgetPolicy.CanEvaluateBudget(
                    enoughCpu, enoughGpu, thermalAvailable))
            {
                // A telemetry gap is not evidence that pressure or recovery is continuing.
                // Reset both hold clocks so stale elapsed time cannot trigger an instant tier change
                // when the provider resumes delivering fresh samples.
                pressureSince = -1f;
                stableSince = -1f;
                return;
            }

            float budget = TargetFrameBudgetMilliseconds;
            float cpu95 = enoughCpu ? CpuP95Milliseconds : -1f;
            float gpu95 = enoughGpu ? GpuP95Milliseconds : -1f;
            bool cpuPressure = enoughCpu && cpu95 > budget * pressureThreshold;
            bool gpuPressure = enoughGpu && gpu95 > budget * pressureThreshold;
            bool criticalThermal = thermalStatus >= 4;
            bool thermalPressure = thermalStatus >= 3;
            bool sustainedPressure = cpuPressure || gpuPressure || thermalPressure;

            bool stableFrameTime = MobileRuntimeBudgetPolicy.HasStableFrameTime(
                enoughCpu, cpu95, enoughGpu, gpu95, budget, recoveryThreshold);
            bool stableThermal = thermalStatus == ThermalNotAvailable || thermalStatus <= 1;

            if (sustainedPressure)
            {
                if (pressureSince < 0f)
                    pressureSince = now;
                stableSince = -1f;
            }
            else
            {
                pressureSince = -1f;
                if (stableFrameTime && stableThermal)
                {
                    if (stableSince < 0f)
                        stableSince = now;
                }
                else
                {
                    stableSince = -1f;
                }
            }

            bool degradeHeld = pressureSince >= 0f && now - pressureSince >= Mathf.Max(1f, degradeHoldSeconds);
            bool recoverHeld = stableSince >= 0f && now - stableSince >= Mathf.Max(10f, recoveryHoldSeconds);
            int nextTier = MobileRuntimeBudgetMath.EvaluateNextTier(
                currentTier, degradeHeld, criticalThermal, recoverHeld);

            if (nextTier != currentTier)
            {
                currentTier = nextTier;
                ApplyTier(currentTier);
                Debug.Log(
                    "[DEAD-EARTH MobileBudget] transient quality tier " + currentTier +
                    " | CPU p95 " + cpu95.ToString("0.0") + " ms" +
                    " | GPU p95 " + gpu95.ToString("0.0") + " ms" +
                    " | thermal " + ThermalStatusName(thermalStatus), this);
            }
        }

        private void ApplyTier(int tier)
        {
            if (!baselineCaptured)
                return;
            int clamped = Mathf.Clamp(tier, 0, 3);
            QualitySettings.lodBias = baselineLodBias * LodBiasScale[clamped];
            QualitySettings.shadowDistance = baselineShadowDistance * ShadowDistanceScale[clamped];
            QualitySettings.shadows = clamped >= 3
                ? ShadowQuality.Disable
                : baselineShadowQuality;
            GameSettingsService service = GameSettingsService.Instance;
            bool performancePreset = service
                ? service.Current.graphicsPreset == GraphicsPreset.Performance
                : baselineGraphicsPreset == GraphicsPreset.Performance;
            PreferMobileCharacterTiers = Application.isMobilePlatform && (clamped > 0 || performancePreset);
        }

        private void RestoreBaseline()
        {
            if (!baselineCaptured)
                return;
            QualitySettings.lodBias = baselineLodBias;
            QualitySettings.shadowDistance = baselineShadowDistance;
            QualitySettings.shadows = baselineShadowQuality;
            currentTier = 0;
            PreferMobileCharacterTiers = Application.isMobilePlatform &&
                baselineGraphicsPreset == GraphicsPreset.Performance;
        }

        private void SaveReport()
        {
            if (reportWriteInProgress)
                return;
            reportWriteInProgress = true;
            try
            {
                RuntimeBudgetReport report = new RuntimeBudgetReport
                {
                    generatedUtc = DateTime.UtcNow.ToString("O"),
                    deviceModel = SystemInfo.deviceModel,
                    operatingSystem = SystemInfo.operatingSystem,
                    graphicsDevice = SystemInfo.graphicsDeviceName,
                    graphicsMemoryMegabytes = SystemInfo.graphicsMemorySize,
                    systemMemoryMegabytes = SystemInfo.systemMemorySize,
                    processorCount = SystemInfo.processorCount,
                    targetFramesPerSecond = Mathf.Clamp(
                        GameSettingsService.Instance
                            ? GameSettingsService.Instance.Current.targetFrameRate
                            : (Application.targetFrameRate > 0 ? Application.targetFrameRate : 30), 15, 120),
                    frameTimingAvailable = frameTimingAvailable,
                    cpuSampleCount = cpuSampleCount,
                    gpuSampleCount = gpuSampleCount,
                    cpuSamplesFresh = MobileRuntimeBudgetPolicy.HasFreshSamples(
                        cpuSampleCount >= Mathf.Max(8, minimumSamplesForDecision),
                        Time.unscaledTime, lastCpuSampleAt, TimingSampleFreshnessSeconds),
                    gpuSamplesFresh = MobileRuntimeBudgetPolicy.HasFreshSamples(
                        gpuSampleCount >= Mathf.Max(8, minimumSamplesForDecision / 2),
                        Time.unscaledTime, lastGpuSampleAt, TimingSampleFreshnessSeconds),
                    cpuSampleAgeSeconds = MobileRuntimeBudgetPolicy.SampleAgeSeconds(
                        Time.unscaledTime, lastCpuSampleAt),
                    gpuSampleAgeSeconds = MobileRuntimeBudgetPolicy.SampleAgeSeconds(
                        Time.unscaledTime, lastGpuSampleAt),
                    sampleFreshnessWindowSeconds = TimingSampleFreshnessSeconds,
                    cpuP50Milliseconds = CpuP50Milliseconds,
                    cpuP95Milliseconds = CpuP95Milliseconds,
                    cpuP99Milliseconds = CpuP99Milliseconds,
                    gpuP50Milliseconds = GpuP50Milliseconds,
                    gpuP95Milliseconds = GpuP95Milliseconds,
                    gpuP99Milliseconds = GpuP99Milliseconds,
                    thermalStatus = thermalStatus,
                    thermalStatusName = ThermalStatusName(thermalStatus),
                    adaptiveTier = currentTier,
                    userGraphicsPreset = baselineGraphicsPreset.ToString(),
                    userTargetFrameRate = baselineTargetFrameRate,
                    limitations = "Runtime device telemetry. Retained CPU/GPU samples are excluded from adaptive decisions after the 2.50-second freshness window; unsupported timing/thermal APIs remain NOT_AVAILABLE. This report is not a GPU memory-residency or overdraw profiler."
                };

                string destination = ReportPath;
                string directory = Path.GetDirectoryName(destination);
                if (string.IsNullOrEmpty(directory))
                    return;
                Directory.CreateDirectory(directory);
                string temporary = destination + ".tmp";
                string payload = JsonUtility.ToJson(report, true);
                File.WriteAllText(temporary, payload, Encoding.UTF8);
                if (File.Exists(destination))
                {
                    string backup = destination + ".bak";
                    try
                    {
                        if (File.Exists(backup)) File.Delete(backup);
                        File.Replace(temporary, destination, backup);
                        if (File.Exists(backup)) File.Delete(backup);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        ReplaceWithMove(temporary, destination);
                    }
                    catch (IOException)
                    {
                        ReplaceWithMove(temporary, destination);
                    }
                }
                else
                {
                    File.Move(temporary, destination);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[DEAD-EARTH MobileBudget] Telemetry write failed: " + exception.GetType().Name);
            }
            finally
            {
                reportWriteInProgress = false;
            }
        }

        private static void ReplaceWithMove(string temporary, string destination)
        {
            if (File.Exists(destination))
                File.Delete(destination);
            File.Move(temporary, destination);
        }

        private static string ThermalStatusName(int status)
        {
            switch (status)
            {
                case 0: return "NONE";
                case 1: return "LIGHT";
                case 2: return "MODERATE";
                case 3: return "SEVERE";
                case 4: return "CRITICAL";
                case 5: return "EMERGENCY";
                case 6: return "SHUTDOWN";
                default: return "NOT_AVAILABLE";
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveReport();
        }

        private void OnApplicationQuit()
        {
            SaveReport();
        }

        private void OnDisable()
        {
            GameSettingsService settings = GameSettingsService.Instance;
            if (settings)
                settings.Changed -= OnSettingsChanged;
            RestoreBaseline();
        }

        [Serializable]
        private sealed class RuntimeBudgetReport
        {
            public string generatedUtc;
            public string deviceModel;
            public string operatingSystem;
            public string graphicsDevice;
            public int graphicsMemoryMegabytes;
            public int systemMemoryMegabytes;
            public int processorCount;
            public int targetFramesPerSecond;
            public bool frameTimingAvailable;
            public int cpuSampleCount;
            public int gpuSampleCount;
            public bool cpuSamplesFresh;
            public bool gpuSamplesFresh;
            public float cpuSampleAgeSeconds;
            public float gpuSampleAgeSeconds;
            public float sampleFreshnessWindowSeconds;
            public float cpuP50Milliseconds;
            public float cpuP95Milliseconds;
            public float cpuP99Milliseconds;
            public float gpuP50Milliseconds;
            public float gpuP95Milliseconds;
            public float gpuP99Milliseconds;
            public int thermalStatus;
            public string thermalStatusName;
            public int adaptiveTier;
            public string userGraphicsPreset;
            public int userTargetFrameRate;
            public string limitations;
        }
    }
}
