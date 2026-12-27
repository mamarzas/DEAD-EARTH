using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DeadEarth.Audio;
using DeadEarth.Story;

namespace DeadEarth.World
{
    /// <summary>
    /// Offline environmental AI director for Red Bay.
    ///
    /// Inputs are limited to player location, local time, recent acoustic stimuli
    /// and public campaign events. It does not read hidden objectives, alter mission
    /// progression, spawn enemies or call a remote model. A deterministic utility
    /// policy chooses an atmosphere pattern; continuous state is then eased into
    /// existing weather, shader, sky and URP volume systems.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-90)]
    public sealed class RedBayEnvironmentalDirector : MonoBehaviour
    {
        private const int StimulusCapacity = 16;
        private const float StimulusMemorySeconds = 34f;
        private const float StimulusMemoryRadius = 150f;

        private struct StimulusMemory
        {
            public Vector3 Position;
            public float Radius;
            public float Time;
            public float Energy;
        }

        private struct PatternState
        {
            public float Rain;
            public float Fog;
            public float Wind;
            public float Humidity;
            public float Cloud;
            public Color FogColor;
        }

        [Header("Authority references")]
        [SerializeField] private Transform player;
        [SerializeField] private RedBayWeatherController weatherController;
        [SerializeField] private RealityImperfectionController surfaceController;
        [SerializeField] private RedBayEnvironmentalParticles environmentParticles;
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private Volume postProcessVolume;
        [SerializeField] private Material hdrSkyboxMaterial;
        [SerializeField] private Renderer[] localFogRenderers;

        [Header("Utility AI cadence")]
        [SerializeField, Min(.25f)] private float decisionInterval = 5f;
        [SerializeField, Min(5f)] private float minimumPatternHoldSeconds = 42f;
        [SerializeField, Range(.02f, .5f)] private float switchUtilityMargin = .12f;
        [SerializeField, Min(1f)] private float weatherTransitionSeconds = 18f;
        [SerializeField] private int deterministicSeed = 481516;
        [SerializeField, Range(0f, 1f)] private float authoredMissionPressure = .18f;

        [Header("Atmosphere response")]
        [SerializeField, Range(.001f, .02f)] private float minimumFogDensity = .0025f;
        [SerializeField, Range(.001f, .02f)] private float maximumFogDensity = .0105f;
        [SerializeField, Min(0f)] private float wettingRatePerSecond = .045f;
        [SerializeField, Min(0f)] private float dryingRatePerSecond = .009f;
        [SerializeField] private Color coastFogColor = new Color(.37f, .45f, .49f);
        [SerializeField] private Color forestFogColor = new Color(.29f, .37f, .35f);
        [SerializeField] private Color outpostFogColor = new Color(.31f, .38f, .41f);
        [SerializeField] private Color riverFogColor = new Color(.34f, .43f, .45f);
        [SerializeField] private Color caveFogColor = new Color(.19f, .25f, .29f);
        [SerializeField] private Color ridgeFogColor = new Color(.43f, .48f, .50f);

        [Header("Performance")]
        [SerializeField, Min(0f)] private float motionBlurStartSpeed = 5.2f;
        [SerializeField, Min(1f)] private float motionBlurFullSpeed = 8.5f;
        [SerializeField, Range(0f, .25f)] private float maximumMotionBlur = .13f;
        [SerializeField, Range(0f, .3f)] private float maximumVignette = .11f;

        public static RedBayEnvironmentalDirector Active { get; private set; }
        public RedBayEnvironmentalZone CurrentZone { get; private set; } = RedBayEnvironmentalZone.Coast;
        public RedBayWeatherPattern CurrentPattern { get; private set; } = RedBayWeatherPattern.CoastalOvercast;
        public float SurfaceWetness => surfaceWetness;
        public float NarrativePressure => narrativePressure;
        public float AcousticDisturbance => acousticDisturbance;
        public float BirdActivity => Mathf.Clamp01(1f - acousticDisturbance);
        public Vector3 CurrentPlayerPosition => player ? player.position : transform.position;

        /// <summary>
        /// Returns the bounded sight-range response for an observer at a world
        /// position. Enemy perception uses the same fog/rain state rendered for the
        /// player, so atmosphere never acts as an invisible AI-only wall.
        /// </summary>
        /// <summary>
        /// Estimates ambient air temperature from the current biome, solar elevation
        /// and live rain/wind/humidity. This is a bounded presentation input to actor
        /// physiology, not a medical or survival simulation measurement.
        /// </summary>
        public float GetAmbientTemperatureC(Vector3 worldPosition)
        {
            float daylight = dayNightCycle
                ? Mathf.Clamp01(Mathf.Sin(
                    (dayNightCycle.TimeOfDay - .25f) * Mathf.PI * 2f) * .5f + .5f)
                : .5f;

            RedBayEnvironmentalZone zone = ResolveZone(worldPosition);
            float temperature = 15f + (daylight - .5f) * 8f
                - currentRain * 1.8f
                - currentHumidity * 1.15f
                - currentWind * 1.25f;

            if (zone == RedBayEnvironmentalZone.Cave)
                temperature -= 2.2f;
            else if (zone == RedBayEnvironmentalZone.Ridge)
                temperature -= 2.8f;
            else if (zone == RedBayEnvironmentalZone.Coast)
                temperature -= .7f;

            return Mathf.Clamp(temperature, -8f, 32f);
        }

        public float GetVisibilityMultiplier(Vector3 observerPosition)
        {
            RedBayEnvironmentalZone zone = ResolveZone(observerPosition);
            return RedBayEnvironmentalPolicy.EvaluateVisibilityMultiplier(
                currentFog, currentRain, zone);
        }

        private readonly StimulusMemory[] stimulusMemory = new StimulusMemory[StimulusCapacity];
        private int stimulusWriteIndex;
        private int stimulusCount;
        private float nextDecisionTime;
        private float lastPatternChangeTime;
        private float nextPlayerSearchTime;
        private float narrativePressure;
        private float narrativePressureTarget;
        private float acousticDisturbance;
        private float surfaceWetness = .42f;
        private float currentRain;
        private float currentFog;
        private float currentWind;
        private float currentHumidity;
        private float currentCloud;
        private float targetRain;
        private float targetFog;
        private float targetWind;
        private float targetHumidity;
        private float targetCloud;
        private Vector2 currentWindDirection = new Vector2(.8f, .6f);
        private Color currentFogColor;
        private Color targetFogColor;
        private Vector3 previousPlayerPosition;
        private float playerSpeed;
        private float motionBlurPulseUntil;
        private float motionBlurPulse;
        private bool hasInitialState;
        private bool previousFog;
        private bool capturedFog;
        private Material runtimeSkyboxMaterial;
        private Material previousSkyboxMaterial;
        private VolumeProfile runtimeVolumeProfile;
        private ColorAdjustments colorAdjustments;
        private WhiteBalance whiteBalance;
        private MotionBlur motionBlur;
        private Vignette vignette;
        private CampaignDirector campaignDirector;
        private Camera configuredPostProcessCamera;
        private bool isPrimaryInstance;

        private static readonly int EnvironmentRainId = Shader.PropertyToID("_DE_EnvironmentRain");
        private static readonly int EnvironmentWetnessId = Shader.PropertyToID("_DE_EnvironmentWetness");
        private static readonly int EnvironmentWindId = Shader.PropertyToID("_DE_EnvironmentWind");
        private static readonly int EnvironmentFogId = Shader.PropertyToID("_DE_EnvironmentFog");
        private static readonly int EnvironmentDisturbanceId = Shader.PropertyToID("_DE_EnvironmentalDisturbance");
        private static readonly int EnvironmentBirdActivityId = Shader.PropertyToID("_DE_EnvironmentalBirdActivity");
        private static readonly int EnvironmentWindDirectionId = Shader.PropertyToID("_DE_EnvironmentWindDirection");
        private static readonly int EnvironmentCloudId = Shader.PropertyToID("_DE_EnvironmentCloud");
        private static readonly int EnvironmentDaylightId = Shader.PropertyToID("_DE_EnvironmentDaylight");
        private static readonly int EnvironmentFogColorId = Shader.PropertyToID("_DE_EnvironmentFogColor");

        private void OnEnable()
        {
            if (Active != null && Active != this)
            {
                Debug.LogWarning("Only one RedBayEnvironmentalDirector may own the world atmosphere.", this);
                enabled = false;
                return;
            }

            Active = this;
            isPrimaryInstance = true;
            previousFog = RenderSettings.fog;
            capturedFog = true;
            previousSkyboxMaterial = RenderSettings.skybox;
            AcousticStimulusBus.Emitted += OnAcousticStimulus;
        }

        private void Start()
        {
            ResolveReferences();
            BindCampaignDirector();
            currentFogColor = ZoneFogColor(CurrentZone);
            targetFogColor = currentFogColor;

            PatternState initial = GetPatternState(CurrentPattern, CurrentZone);
            currentRain = targetRain = initial.Rain;
            currentFog = targetFog = initial.Fog;
            currentWind = targetWind = initial.Wind;
            currentHumidity = targetHumidity = initial.Humidity;
            currentCloud = targetCloud = initial.Cloud;
            surfaceWetness = Mathf.Clamp01(Mathf.Max(.30f, initial.Humidity * .48f));
            narrativePressure = narrativePressureTarget =
                RedBayEnvironmentalPolicy.Sanitize01(authoredMissionPressure);
            previousPlayerPosition = CurrentPlayerPosition;
            hasInitialState = true;

            InstallRuntimeSkybox();
            InstallRuntimeVolumeProfile();
            ApplyFrame(0f);
            nextDecisionTime = Time.time + .5f;
            lastPatternChangeTime = Time.time;
        }

        private void Update()
        {
            ResolveReferences();
            BindCampaignDirector();

            float delta = Mathf.Clamp(Time.deltaTime, 0f, .1f);
            UpdatePlayerSpeed(delta);
            UpdateAcousticMemory();
            UpdateNarrativePressure(delta);

            if (Time.time >= nextDecisionTime)
            {
                nextDecisionTime = Time.time + Mathf.Max(.25f, decisionInterval);
                EvaluateEnvironmentPolicy();
            }

            if (!hasInitialState)
                return;

            float blend = 1f - Mathf.Exp(-delta / Mathf.Max(1f, weatherTransitionSeconds));
            currentRain = Mathf.Lerp(currentRain, targetRain, blend);
            currentFog = Mathf.Lerp(currentFog, targetFog, blend);
            currentWind = Mathf.Lerp(currentWind, targetWind, blend);
            currentHumidity = Mathf.Lerp(currentHumidity, targetHumidity, blend);
            currentCloud = Mathf.Lerp(currentCloud, targetCloud, blend);
            currentFogColor = Color.Lerp(currentFogColor, targetFogColor, blend);
            currentWindDirection = ResolveWindDirection(CurrentZone, Time.time);

            float wetTarget = Mathf.Clamp01(Mathf.Max(currentRain * .92f, currentHumidity * .56f));
            float wetRate = wetTarget > surfaceWetness ? wettingRatePerSecond : dryingRatePerSecond;
            surfaceWetness = Mathf.MoveTowards(surfaceWetness, wetTarget, wetRate * delta);

            ApplyFrame(delta);
            ApplyPostProcessing();
        }

        private void ConfigureCameraPostProcessing()
        {
            Camera mainCamera = Camera.main;
            if (!mainCamera || configuredPostProcessCamera == mainCamera)
                return;

            UniversalAdditionalCameraData cameraData =
                mainCamera.GetComponent<UniversalAdditionalCameraData>();
            if (!cameraData)
                cameraData = mainCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();

            cameraData.renderPostProcessing = true;
            cameraData.volumeTrigger = mainCamera.transform;
            bool supportsLocalFog =
                SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null &&
                SystemInfo.graphicsShaderLevel >= 30 &&
                (SystemInfo.graphicsMemorySize >= 1024 || SystemInfo.systemMemorySize >= 6144);
            cameraData.requiresDepthOption = supportsLocalFog
                ? CameraOverrideOption.On : CameraOverrideOption.Off;
            if (localFogRenderers != null)
            {
                for (int i = 0; i < localFogRenderers.Length; i++)
                    if (localFogRenderers[i])
                        localFogRenderers[i].enabled = supportsLocalFog;
            }
            configuredPostProcessCamera = mainCamera;
        }

        private void ResolveReferences()
        {
            ConfigureCameraPostProcessing();
            if (!weatherController)
                weatherController = GetComponent<RedBayWeatherController>();
            if (!surfaceController)
                surfaceController = GetComponent<RealityImperfectionController>();
            if (!environmentParticles)
                environmentParticles = GetComponent<RedBayEnvironmentalParticles>();
            if (!dayNightCycle)
                dayNightCycle = FindObjectOfType<DayNightCycle>();
            if (!postProcessVolume)
                postProcessVolume = GetComponentInChildren<Volume>(true);

            if (!player && Time.time >= nextPlayerSearchTime)
            {
                nextPlayerSearchTime = Time.time + 2f;
                GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
                if (playerObject)
                    player = playerObject.transform;
                else if (Camera.main)
                    player = Camera.main.transform;
            }
        }

        private void BindCampaignDirector()
        {
            CampaignDirector candidate = CampaignDirector.Instance;
            if (candidate == campaignDirector)
                return;

            UnbindCampaignDirector();
            campaignDirector = candidate;
            if (!campaignDirector)
                return;

            campaignDirector.MissionChanged += OnMissionChanged;
            campaignDirector.ObjectiveCompleted += OnObjectiveCompleted;
            campaignDirector.ChoiceResolved += OnChoiceResolved;
            campaignDirector.EndingResolved += OnEndingResolved;
            if (campaignDirector.CurrentMission != null)
                OnMissionChanged(campaignDirector.CurrentMission);
        }

        private void UnbindCampaignDirector()
        {
            if (!campaignDirector)
                return;
            campaignDirector.MissionChanged -= OnMissionChanged;
            campaignDirector.ObjectiveCompleted -= OnObjectiveCompleted;
            campaignDirector.ChoiceResolved -= OnChoiceResolved;
            campaignDirector.EndingResolved -= OnEndingResolved;
            campaignDirector = null;
        }

        private void OnMissionChanged(CampaignMission mission)
        {
            if (mission == null || string.IsNullOrEmpty(mission.id))
                return;

            switch (mission.id)
            {
                case "01-01": narrativePressureTarget = .18f; break;
                case "01-02": narrativePressureTarget = .36f; break;
                case "01-03": narrativePressureTarget = .58f; break;
                default: narrativePressureTarget = .42f; break;
            }
            narrativePressureTarget = Mathf.Max(narrativePressureTarget,
                RedBayEnvironmentalPolicy.Sanitize01(authoredMissionPressure));
        }

        private void OnObjectiveCompleted(string objectiveId)
        {
            if (string.IsNullOrEmpty(objectiveId))
                return;

            float pulse = .12f;
            if (objectiveId.IndexOf("disruptor", StringComparison.OrdinalIgnoreCase) >= 0)
                pulse = .46f;
            else if (objectiveId.IndexOf("eldraski", StringComparison.OrdinalIgnoreCase) >= 0)
                pulse = .38f;
            else if (objectiveId.IndexOf("trace", StringComparison.OrdinalIgnoreCase) >= 0)
                pulse = .34f;
            else if (objectiveId.IndexOf("escape", StringComparison.OrdinalIgnoreCase) >= 0)
                pulse = .52f;

            narrativePressureTarget = Mathf.Clamp01(Mathf.Max(narrativePressureTarget, pulse));
            motionBlurPulse = Mathf.Max(motionBlurPulse, .055f);
            motionBlurPulseUntil = Time.time + 1.4f;
        }

        private void OnChoiceResolved(string choiceId, bool chooseA)
        {
            narrativePressureTarget = Mathf.Clamp01(narrativePressureTarget + (chooseA ? .035f : .065f));
        }

        private void OnEndingResolved(string endingId)
        {
            narrativePressureTarget = Mathf.Max(narrativePressureTarget, .72f);
        }

        /// <summary>
        /// Optional explicit narrative hook for authored scene beats. This influences
        /// presentation only; CampaignDirector remains the only progression authority.
        /// </summary>
        public void ReportNarrativePressure(float pressure01)
        {
            narrativePressureTarget = Mathf.Clamp01(Mathf.Max(
                narrativePressureTarget, RedBayEnvironmentalPolicy.Sanitize01(pressure01)));
        }

        private void UpdateNarrativePressure(float delta)
        {
            float rate = narrativePressureTarget > narrativePressure ? .24f : .0065f;
            narrativePressure = Mathf.MoveTowards(narrativePressure, narrativePressureTarget, rate * delta);
            if (motionBlurPulseUntil < Time.time)
                motionBlurPulse = Mathf.MoveTowards(motionBlurPulse, 0f, delta * .12f);
        }

        private void UpdatePlayerSpeed(float delta)
        {
            if (!player || delta <= .0001f)
            {
                playerSpeed = 0f;
                return;
            }

            Vector3 position = player.position;
            playerSpeed = Vector3.Distance(position, previousPlayerPosition) / delta;
            previousPlayerPosition = position;
            if (float.IsNaN(playerSpeed) || float.IsInfinity(playerSpeed))
                playerSpeed = 0f;
            playerSpeed = Mathf.Clamp(playerSpeed, 0f, 25f);
        }

        private void UpdateAcousticMemory()
        {
            if (!player)
            {
                acousticDisturbance = 0f;
                return;
            }

            float total = 0f;
            for (int i = 0; i < stimulusCount; i++)
            {
                StimulusMemory memory = stimulusMemory[i];
                float age = Time.time - memory.Time;
                if (age < 0f || age > StimulusMemorySeconds)
                    continue;

                float distance = Vector3.Distance(player.position, memory.Position);
                if (distance >= Mathf.Min(StimulusMemoryRadius, memory.Radius))
                    continue;

                float proximity = 1f - distance / Mathf.Max(1f, memory.Radius);
                float decay = Mathf.Exp(-age / 11.5f);
                total += memory.Energy * proximity * decay;
            }
            acousticDisturbance = Mathf.Clamp01(total);
        }

        private void OnAcousticStimulus(AcousticStimulusBus.Stimulus stimulus)
        {
            if (!isPrimaryInstance || !enabled || stimulus.Radius <= 0f)
                return;
            if (player && stimulus.Source && stimulus.Source.root == player.root)
                return;
            if (player && Vector3.Distance(player.position, stimulus.Position) >
                Mathf.Max(StimulusMemoryRadius, stimulus.Radius))
                return;

            stimulusMemory[stimulusWriteIndex] = new StimulusMemory
            {
                Position = stimulus.Position,
                Radius = Mathf.Clamp(stimulus.Radius, 8f, StimulusMemoryRadius),
                Time = Time.time,
                Energy = Mathf.Clamp01(stimulus.Radius / 85f) * .58f
            };
            stimulusWriteIndex = (stimulusWriteIndex + 1) % StimulusCapacity;
            stimulusCount = Mathf.Min(StimulusCapacity, stimulusCount + 1);
        }

        private void EvaluateEnvironmentPolicy()
        {
            if (player)
                CurrentZone = ResolveZone(player.position);

            float time = dayNightCycle ? dayNightCycle.TimeOfDay : .38f;
            RedBayWeatherPattern best = RedBayEnvironmentalPolicy.SelectBest(
                CurrentZone, time, narrativePressure, surfaceWetness,
                CurrentPattern, deterministicSeed + Mathf.FloorToInt(Time.time / 30f));

            if (best != CurrentPattern)
            {
                float currentScore = RedBayEnvironmentalPolicy.EvaluateUtility(
                    CurrentPattern, CurrentZone, time, narrativePressure,
                    surfaceWetness, CurrentPattern, deterministicSeed + (int)CurrentPattern * 7919);
                float candidateScore = RedBayEnvironmentalPolicy.EvaluateUtility(
                    best, CurrentZone, time, narrativePressure,
                    surfaceWetness, CurrentPattern, deterministicSeed + (int)best * 7919);

                bool heldLongEnough = Time.time - lastPatternChangeTime >= minimumPatternHoldSeconds;
                bool meaningfulAdvantage = candidateScore > currentScore + switchUtilityMargin;
                if (heldLongEnough && meaningfulAdvantage)
                {
                    CurrentPattern = best;
                    lastPatternChangeTime = Time.time;
                }
            }

            PatternState state = GetPatternState(CurrentPattern, CurrentZone);
            targetRain = state.Rain;
            targetFog = Mathf.Clamp(state.Fog, minimumFogDensity, maximumFogDensity);
            targetWind = state.Wind;
            targetHumidity = state.Humidity;
            targetCloud = state.Cloud;
            targetFogColor = state.FogColor;
        }

        public static RedBayEnvironmentalZone ResolveZone(Vector3 worldPosition)
        {
            float x = worldPosition.x;
            float z = worldPosition.z;

            if (z >= 620f && x >= 210f)
                return RedBayEnvironmentalZone.Ridge;
            if (z >= 205f && z <= 242f && Mathf.Abs(x) <= 42f)
                return RedBayEnvironmentalZone.Cave;
            if (z >= 280f && z <= 640f)
                return RedBayEnvironmentalZone.River;
            if (z >= 98f && z <= 198f && x >= -72f && x <= 65f)
                return RedBayEnvironmentalZone.Outpost;
            if (z <= 82f || x <= -260f)
                return RedBayEnvironmentalZone.Coast;
            return RedBayEnvironmentalZone.Forest;
        }

        private PatternState GetPatternState(
            RedBayWeatherPattern pattern,
            RedBayEnvironmentalZone zone)
        {
            PatternState state;
            switch (pattern)
            {
                case RedBayWeatherPattern.SeaMist:
                    state = new PatternState
                    {
                        Rain = .08f, Fog = .0076f, Wind = .48f,
                        Humidity = .92f, Cloud = .91f
                    };
                    break;
                case RedBayWeatherPattern.ForestDrizzle:
                    state = new PatternState
                    {
                        Rain = .66f, Fog = .0064f, Wind = .29f,
                        Humidity = .96f, Cloud = .95f
                    };
                    break;
                case RedBayWeatherPattern.ValleyFog:
                    state = new PatternState
                    {
                        Rain = .16f, Fog = .0094f, Wind = .19f,
                        Humidity = .98f, Cloud = .94f
                    };
                    break;
                case RedBayWeatherPattern.PostStorm:
                    state = new PatternState
                    {
                        Rain = .035f, Fog = .0047f, Wind = .54f,
                        Humidity = .78f, Cloud = .82f
                    };
                    break;
                default:
                    state = new PatternState
                    {
                        Rain = .24f, Fog = .0043f, Wind = .34f,
                        Humidity = .78f, Cloud = .88f
                    };
                    break;
            }

            if (zone == RedBayEnvironmentalZone.Cave)
            {
                state.Rain *= .12f;
                state.Fog = Mathf.Max(state.Fog, .0084f);
                state.Wind *= .12f;
                state.Humidity = Mathf.Max(state.Humidity, .94f);
            }
            else if (zone == RedBayEnvironmentalZone.Ridge)
            {
                state.Wind = Mathf.Clamp01(state.Wind * 1.34f);
                state.Fog *= .82f;
            }
            else if (zone == RedBayEnvironmentalZone.Outpost)
            {
                state.Wind *= .72f;
                state.Fog *= .92f;
            }

            state.FogColor = ZoneFogColor(zone);
            return state;
        }

        private Color ZoneFogColor(RedBayEnvironmentalZone zone)
        {
            switch (zone)
            {
                case RedBayEnvironmentalZone.Forest: return forestFogColor;
                case RedBayEnvironmentalZone.Outpost: return outpostFogColor;
                case RedBayEnvironmentalZone.River: return riverFogColor;
                case RedBayEnvironmentalZone.Cave: return caveFogColor;
                case RedBayEnvironmentalZone.Ridge: return ridgeFogColor;
                default: return coastFogColor;
            }
        }

        private static Vector2 ResolveWindDirection(RedBayEnvironmentalZone zone, float time)
        {
            Vector2 baseDirection;
            switch (zone)
            {
                case RedBayEnvironmentalZone.Forest: baseDirection = new Vector2(.24f, .97f); break;
                case RedBayEnvironmentalZone.Outpost: baseDirection = new Vector2(.55f, .83f); break;
                case RedBayEnvironmentalZone.River: baseDirection = new Vector2(.72f, .34f); break;
                case RedBayEnvironmentalZone.Cave: baseDirection = new Vector2(.08f, .99f); break;
                case RedBayEnvironmentalZone.Ridge: baseDirection = new Vector2(.91f, -.40f); break;
                default: baseDirection = new Vector2(.82f, .57f); break;
            }

            float gust = Mathf.Sin(time * .071f) * .10f + Mathf.Sin(time * .019f + 1.3f) * .07f;
            Vector2 rotated = new Vector2(
                baseDirection.x * Mathf.Cos(gust) - baseDirection.y * Mathf.Sin(gust),
                baseDirection.x * Mathf.Sin(gust) + baseDirection.y * Mathf.Cos(gust));
            return rotated.sqrMagnitude > .0001f ? rotated.normalized : Vector2.right;
        }

        private void ApplyFrame(float delta)
        {
            if (weatherController)
                weatherController.SetAdaptiveState(currentRain, currentFog,
                    currentFogColor, currentWind, currentWindDirection);

            if (surfaceController)
                surfaceController.SetWeather(currentRain, surfaceWetness, currentWind,
                    new Vector3(currentWindDirection.x, 0f, currentWindDirection.y));
            if (environmentParticles)
                environmentParticles.SetEnvironmentalState(CurrentZone, currentRain,
                    currentWind, currentHumidity, BirdActivity);

            Shader.SetGlobalFloat(EnvironmentRainId, currentRain);
            Shader.SetGlobalFloat(EnvironmentWetnessId, surfaceWetness);
            Shader.SetGlobalFloat(EnvironmentWindId, currentWind);
            Shader.SetGlobalFloat(EnvironmentFogId, currentFog);
            Shader.SetGlobalColor(EnvironmentFogColorId, currentFogColor);
            Shader.SetGlobalFloat(EnvironmentCloudId, currentCloud);
            float daylight = dayNightCycle
                ? Mathf.Clamp01(Mathf.Sin((dayNightCycle.TimeOfDay - .25f) * Mathf.PI * 2f) * .5f + .5f)
                : .5f;
            Shader.SetGlobalFloat(EnvironmentDaylightId, daylight);
            Shader.SetGlobalFloat(EnvironmentDisturbanceId, acousticDisturbance);
            Shader.SetGlobalFloat(EnvironmentBirdActivityId, BirdActivity);
            Shader.SetGlobalVector(EnvironmentWindDirectionId,
                new Vector4(currentWindDirection.x, 0f, currentWindDirection.y, 0f));

            // The procedural HDR base remains authored and stable; the utility AI
            // modulates its tint/exposure smoothly as cloud cover changes instead of
            // rebuilding a cubemap or mutating the source asset at runtime.
            if (runtimeSkyboxMaterial)
            {
                Color cloudTint = Color.Lerp(Color.white,
                    new Color(.73f, .80f, .86f, 1f), currentCloud * .52f);
                runtimeSkyboxMaterial.SetColor("_Tint", cloudTint);
                runtimeSkyboxMaterial.SetFloat("_Exposure",
                    Mathf.Clamp(Mathf.Lerp(.94f, 1.06f, daylight) *
                        Mathf.Lerp(1f, .82f, currentCloud), .62f, 1.08f));
            }
        }

        private void ApplyPostProcessing()
        {
            if (runtimeVolumeProfile == null)
                return;

            float pressure = Mathf.Clamp01(narrativePressure);
            if (colorAdjustments)
            {
                colorAdjustments.contrast.value = Mathf.Lerp(8f, 14f, pressure);
                colorAdjustments.saturation.value = Mathf.Lerp(-7f, -13f, pressure);
            }
            if (whiteBalance)
            {
                float zoneTemperature = CurrentZone == RedBayEnvironmentalZone.Cave ? -14f :
                    CurrentZone == RedBayEnvironmentalZone.Forest ? -8f : -5f;
                whiteBalance.temperature.value = zoneTemperature - pressure * 2f;
                whiteBalance.tint.value = CurrentZone == RedBayEnvironmentalZone.Outpost ? 2f : 0f;
            }
            if (vignette)
                vignette.intensity.value = Mathf.Clamp(
                    .045f + pressure * .045f + acousticDisturbance * .018f,
                    .035f, maximumVignette);

            if (motionBlur)
            {
                float speedFactor = Mathf.InverseLerp(
                    motionBlurStartSpeed, Mathf.Max(motionBlurStartSpeed + .1f, motionBlurFullSpeed),
                    playerSpeed);
                float pulse = motionBlurPulseUntil >= Time.time ? motionBlurPulse : 0f;
                float intensity = Mathf.Clamp(
                    Mathf.Max(speedFactor * maximumMotionBlur, pulse),
                    0f, maximumMotionBlur);
                bool supportedTier = SystemInfo.graphicsMemorySize >= 3000;
                motionBlur.active = supportedTier && intensity > .005f;
                motionBlur.intensity.value = intensity;
            }
        }

        private void InstallRuntimeSkybox()
        {
            if (!hdrSkyboxMaterial)
                return;

            runtimeSkyboxMaterial = new Material(hdrSkyboxMaterial)
            {
                name = hdrSkyboxMaterial.name + " (Red Bay Runtime)"
            };
            RenderSettings.skybox = runtimeSkyboxMaterial;
        }

        private void InstallRuntimeVolumeProfile()
        {
            if (!postProcessVolume || !postProcessVolume.sharedProfile)
                return;

            // Volume.profile creates an isolated runtime instance; changing grading
            // values here never dirties the authored profile asset.
            runtimeVolumeProfile = postProcessVolume.profile;
            runtimeVolumeProfile.TryGet(out colorAdjustments);
            runtimeVolumeProfile.TryGet(out whiteBalance);
            runtimeVolumeProfile.TryGet(out motionBlur);
            runtimeVolumeProfile.TryGet(out vignette);
        }

        private void OnDisable()
        {
            AcousticStimulusBus.Emitted -= OnAcousticStimulus;
            UnbindCampaignDirector();

            if (isPrimaryInstance)
            {
                if (capturedFog)
                {
                    RenderSettings.fog = previousFog;
                    capturedFog = false;
                }
                RenderSettings.skybox = previousSkyboxMaterial;
                Shader.SetGlobalFloat(EnvironmentRainId, 0f);
                Shader.SetGlobalFloat(EnvironmentWetnessId, 0f);
                Shader.SetGlobalFloat(EnvironmentWindId, 0f);
                Shader.SetGlobalFloat(EnvironmentFogId, 0f);
                Shader.SetGlobalFloat(EnvironmentCloudId, 0f);
                Shader.SetGlobalFloat(EnvironmentDaylightId, 0f);
                Shader.SetGlobalColor(EnvironmentFogColorId, Color.gray);
                Shader.SetGlobalFloat(EnvironmentDisturbanceId, 0f);
                Shader.SetGlobalFloat(EnvironmentBirdActivityId, 1f);
                Shader.SetGlobalVector(EnvironmentWindDirectionId, new Vector4(1f, 0f, 0f, 0f));
                if (Active == this) Active = null;
                isPrimaryInstance = false;
            }
        }

        private void OnDestroy()
        {
            if (runtimeSkyboxMaterial)
                Destroy(runtimeSkyboxMaterial);
            if (runtimeVolumeProfile)
                Destroy(runtimeVolumeProfile);
        }
    }
}