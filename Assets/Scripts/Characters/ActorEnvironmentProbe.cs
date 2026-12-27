using UnityEngine;
using DeadEarth.Audio;
using DeadEarth.World;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Samples nearby world conditions at a low frequency and forwards them to NeuroBody.
    /// Weather systems can override the sampled climate through SetClimate.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActorEnvironmentProbe : MonoBehaviour
    {
        [Header("Climate")]
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private float baseTemperatureC = 18f;
        [SerializeField, Min(0f)] private float dayNightTemperatureSwingC = 4f;

        [Header("Surface sampling")]
        [SerializeField, Min(0.1f)] private float sampleInterval = 0.5f;
        [SerializeField, Min(0.1f)] private float groundProbeDistance = 1.8f;
        [SerializeField] private LayerMask groundLayers = ~0;

        [Header("Load")]
        [SerializeField, Min(1f)] private float maximumCarryWeightKg = 24f;

        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private ActorEmbodiment embodiment;
        private float carriedLoadKg;
        private float nextSampleTime;
        private bool hasClimateOverride;
        private float overriddenTemperatureC;
        private float overriddenWetness;
        private float resolvedAmbientTemperatureC = 18f;
        private float resolvedSurfaceWetness;

        public float CarriedLoadKg => carriedLoadKg;
        public float AmbientTemperatureC => resolvedAmbientTemperatureC;
        public float SurfaceWetness => resolvedSurfaceWetness;

        private void OnEnable()
        {
            AcousticStimulusBus.Emitted += OnAcousticStimulusHeard;
        }

        private void OnDisable()
        {
            AcousticStimulusBus.Emitted -= OnAcousticStimulusHeard;
        }

        public void Bind(ActorEmbodiment target)
        {
            embodiment = target;
            if (!dayNightCycle)
                dayNightCycle = FindObjectOfType<DayNightCycle>();
            SampleAndPublish();
        }

        public void SetCarriedLoadKg(float weightKg)
        {
            carriedLoadKg = Mathf.Clamp(IsFinite(weightKg) ? weightKg : 0f, 0f, 250f);
            SampleAndPublish();
        }

        /// <summary>Allows a live weather or climate system to provide authoritative values.</summary>
        public void SetClimate(float ambientTemperature, float wetness)
        {
            hasClimateOverride = true;
            overriddenTemperatureC = Mathf.Clamp(
                IsFinite(ambientTemperature) ? ambientTemperature : baseTemperatureC, -40f, 55f);
            overriddenWetness = Mathf.Clamp01(IsFinite(wetness) ? wetness : 0f);
            SampleAndPublish();
        }

        public void ClearClimateOverride()
        {
            hasClimateOverride = false;
            SampleAndPublish();
        }

        private void Update()
        {
            if (Time.time < nextSampleTime)
                return;

            nextSampleTime = Time.time + Mathf.Max(0.1f, sampleInterval);
            SampleAndPublish();
        }

        private void SampleAndPublish()
        {
            if (!embodiment)
                return;

            RedBayEnvironmentalDirector environmentalDirector =
                RedBayEnvironmentalDirector.Active;

            float temperature = hasClimateOverride
                ? overriddenTemperatureC
                : environmentalDirector
                    ? environmentalDirector.GetAmbientTemperatureC(transform.position)
                    : EstimateAmbientTemperature();

            float weatherWetness = !hasClimateOverride && environmentalDirector
                ? environmentalDirector.SurfaceWetness
                : 0f;
            float wetness = Mathf.Max(
                hasClimateOverride ? overriddenWetness : weatherWetness,
                SampleSurfaceWetness());

            resolvedAmbientTemperatureC = Mathf.Clamp(
                IsFinite(temperature) ? temperature : baseTemperatureC, -40f, 55f);
            resolvedSurfaceWetness = Mathf.Clamp01(IsFinite(wetness) ? wetness : 0f);

            float normalizedLoad = Mathf.Clamp01(
                carriedLoadKg / Mathf.Max(1f, maximumCarryWeightKg));

            embodiment.SetEnvironment(
                resolvedAmbientTemperatureC, resolvedSurfaceWetness, normalizedLoad);
        }

        private void OnAcousticStimulusHeard(AcousticStimulusBus.Stimulus stimulus)
        {
            Transform source = stimulus.Source;
            if (!embodiment || !source || source.root == transform.root ||
                stimulus.Radius < 10f)
                return;

            float distance = Vector3.Distance(transform.position, stimulus.Position);
            if (distance >= stimulus.Radius)
                return;

            float proximity = 1f - Mathf.Clamp01(distance / stimulus.Radius);
            float impulse = 0.035f + proximity * 0.16f;
            embodiment.AddStressImpulse(impulse);
            embodiment.SetThreatLevel(proximity * 0.82f,
                Mathf.Lerp(0.7f, 2.4f, proximity));
        }

        private float EstimateAmbientTemperature()
        {
            if (!dayNightCycle)
                dayNightCycle = FindObjectOfType<DayNightCycle>();

            float daylight = dayNightCycle
                ? Mathf.Sin((dayNightCycle.TimeOfDay - 0.25f) * Mathf.PI * 2f)
                : 0f;
            return Mathf.Clamp(baseTemperatureC + daylight * dayNightTemperatureSwingC,
                -40f, 55f);
        }

        private float SampleSurfaceWetness()
        {
            Vector3 origin = transform.position + Vector3.up * 0.35f;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits,
                groundProbeDistance, groundLayers, QueryTriggerInteraction.Ignore);

            float wetness = 0f;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = groundHits[i];
                if (!hit.collider || hit.collider.transform == transform ||
                    hit.collider.transform.IsChildOf(transform) ||
                    hit.distance >= nearestDistance)
                    continue;

                nearestDistance = hit.distance;
                wetness = ClassifySurface(hit.collider);
            }

            return wetness;
        }

        private static float ClassifySurface(Collider surface)
        {
            if (!surface)
                return 0f;

            string label = surface.tag + " " + surface.name;
            if (surface.sharedMaterial)
                label += " " + surface.sharedMaterial.name;

            string key = label.ToLowerInvariant();
            if (key.Contains("water") || key.Contains("flood") || key.Contains("puddle"))
                return 1f;
            if (key.Contains("wet") || key.Contains("rain") || key.Contains("soaked"))
                return 0.82f;
            if (key.Contains("mud") || key.Contains("marsh"))
                return 0.62f;
            if (key.Contains("snow") || key.Contains("ice"))
                return 0.38f;
            if (key.Contains("sand") || key.Contains("shore"))
                return 0.08f;
            return 0f;
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
