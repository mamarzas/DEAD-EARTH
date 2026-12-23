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

            // A restrained, slow fog drift gives the coast atmosphere without a
            // per-pixel post effect or a full-map weather simulation.
            float drift = Mathf.Sin(Time.time * 0.075f) * 0.00035f;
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