using UnityEngine;

namespace DeadEarth.World
{
    /// <summary>
    /// Chapter 01 storm presentation. Rain is emitted only around the active camera
    /// so the effect remains bounded on Android instead of simulating the whole map.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RedBayWeatherController : MonoBehaviour
    {
        [SerializeField] private ParticleSystem rain;
        [SerializeField] private Transform followTarget;
        [SerializeField, Range(0.001f, 0.02f)] private float baseFogDensity = 0.0048f;
        [SerializeField] private Color stormFogColor = new Color(0.31f, 0.40f, 0.43f);
        [SerializeField, Min(2f)] private float rainHeight = 14f;

        private Transform cachedTarget;
        private bool previousFog;
        private FogMode previousFogMode;
        private Color previousFogColor;
        private float previousFogDensity;

        private bool capturedRenderSettings;
        private float adaptiveRainIntensity = 0.74f;
        private float adaptiveWindSpeed = 0.42f;
        private Vector2 adaptiveWindDirection = new Vector2(0.8f, 0.6f);

        /// <summary>
        /// Receives the authoritative offline environmental-AI output. This updates
        /// the existing local rain emitter and global fog without allocating materials
        /// or running a second per-particle simulation over the whole map.
        /// </summary>
        public void SetAdaptiveState(
            float rain01,
            float fogDensity,
            Color fogColor,
            float windSpeed01,
            Vector2 windDirection)
        {
            adaptiveRainIntensity = Safe01(rain01);
            adaptiveWindSpeed = Safe01(windSpeed01);
            baseFogDensity = Mathf.Clamp(IsFinite(fogDensity) ? fogDensity : 0.0048f,
                0.001f, 0.02f);
            stormFogColor = fogColor;

            if (windDirection.sqrMagnitude > 0.0001f)
                adaptiveWindDirection = windDirection.normalized;

            if (!rain)
                return;

            var emission = rain.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(
                Mathf.Lerp(0f, 420f, adaptiveRainIntensity));

            var velocity = rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(
                adaptiveWindDirection.x * adaptiveWindSpeed * 4.5f);
            velocity.y = new ParticleSystem.MinMaxCurve(-Mathf.Lerp(14f, 19f, adaptiveRainIntensity));
            velocity.z = new ParticleSystem.MinMaxCurve(
                adaptiveWindDirection.y * adaptiveWindSpeed * 4.5f);
        }

        private static float Safe01(float value) =>
            !IsFinite(value) ? 0f : Mathf.Clamp01(value);

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);

        private void OnEnable()
        {
            previousFog = RenderSettings.fog;
            previousFogMode = RenderSettings.fogMode;
            previousFogColor = RenderSettings.fogColor;
            previousFogDensity = RenderSettings.fogDensity;
            capturedRenderSettings = true;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = stormFogColor;
            RenderSettings.fogDensity = baseFogDensity;
        }

        private void LateUpdate()
        {
            if (cachedTarget == null)
            {
                cachedTarget = followTarget;
                if (cachedTarget == null && Camera.main != null)
                    cachedTarget = Camera.main.transform;
            }

            if (rain != null)
            {
                if (cachedTarget != null)
                    rain.transform.position = cachedTarget.position + Vector3.up * rainHeight;

                if (!rain.isPlaying)
                    rain.Play();
            }

            // Keep the visual fog colour and density synchronized with the current
            // biome profile. The slow density drift is deliberately small so the
            // environmental AI remains the authority rather than a competing weather
            // oscillator.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = stormFogColor;
            float drift = Mathf.Sin(Time.time * 0.075f) * 0.00012f;
            RenderSettings.fogDensity = Mathf.Clamp(baseFogDensity + drift, 0.001f, 0.02f);
        }

        private void OnDisable()
        {
            if (!capturedRenderSettings)
                return;

            RenderSettings.fog = previousFog;
            RenderSettings.fogMode = previousFogMode;
            RenderSettings.fogColor = previousFogColor;
            RenderSettings.fogDensity = previousFogDensity;
            capturedRenderSettings = false;
        }
    }
}