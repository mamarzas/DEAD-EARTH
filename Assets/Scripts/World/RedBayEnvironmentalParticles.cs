using UnityEngine;

namespace DeadEarth.World
{
    /// <summary>
    /// Small, camera-local environmental particle budgets. Only the emitter for the
    /// current biome is active; all particles are bounded and follow the player rather
    /// than simulating weather across the entire 1 km terrain.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RedBayEnvironmentalParticles : MonoBehaviour
    {
        [SerializeField] private Transform followTarget;
        [SerializeField] private ParticleSystem coastalMist;
        [SerializeField] private ParticleSystem forestMotes;
        [SerializeField] private ParticleSystem fallingLeaves;
        [SerializeField] private ParticleSystem outpostSteam;
        [SerializeField] private ParticleSystem riverSpray;

        private Vector3 outpostSteamAnchor;
        private bool hasOutpostAnchor;
        private RedBayEnvironmentalZone currentZone = RedBayEnvironmentalZone.Coast;

        private void Awake()
        {
            if (!followTarget && Camera.main)
                followTarget = Camera.main.transform;
            if (outpostSteam)
            {
                outpostSteamAnchor = outpostSteam.transform.position;
                hasOutpostAnchor = true;
            }
        }

        private void LateUpdate()
        {
            if (!followTarget && Camera.main)
                followTarget = Camera.main.transform;
            if (!followTarget)
                return;

            Vector3 position = followTarget.position;
            if (coastalMist) coastalMist.transform.position = position + Vector3.up * 1.2f;
            if (forestMotes) forestMotes.transform.position = position + Vector3.up * 1.4f;
            if (fallingLeaves) fallingLeaves.transform.position = position + Vector3.up * 2.0f;
            if (riverSpray) riverSpray.transform.position = position + Vector3.up * .5f;
            if (outpostSteam && hasOutpostAnchor)
                outpostSteam.transform.position = outpostSteamAnchor;
        }

        /// <summary>
        /// Applies bounded, biome-specific particle rates from the environmental AI.
        /// This method changes module values only; it creates no particle systems,
        /// materials, arrays or per-particle objects at runtime.
        /// </summary>
        public void SetEnvironmentalState(
            RedBayEnvironmentalZone zone,
            float rain01,
            float wind01,
            float humidity01,
            float birdActivity01)
        {
            currentZone = zone;
            float rain = Safe01(rain01);
            float wind = Safe01(wind01);
            float humidity = Safe01(humidity01);
            float birds = Safe01(birdActivity01);

            bool coast = zone == RedBayEnvironmentalZone.Coast;
            bool forest = zone == RedBayEnvironmentalZone.Forest ||
                          zone == RedBayEnvironmentalZone.Ridge;
            bool outpost = zone == RedBayEnvironmentalZone.Outpost;
            bool river = zone == RedBayEnvironmentalZone.River;

            SetRate(coastalMist, coast ? Mathf.Lerp(2f, 15f, humidity) : 0f,
                new Vector3(wind * 1.5f, .05f, wind * .8f));
            SetRate(forestMotes, forest ? Mathf.Lerp(2f, 10f, birds) * humidity : 0f,
                new Vector3(wind * 1.1f, .08f, wind * .6f));
            SetRate(fallingLeaves, forest ? Mathf.Lerp(0f, 7f, wind) : 0f,
                new Vector3(wind * 2.8f, -0.22f, wind * 1.5f));
            SetRate(outpostSteam, outpost ? Mathf.Lerp(2f, 5f, rain) : 0f,
                new Vector3(.1f, .75f, .15f));
            SetRate(riverSpray, river ? Mathf.Lerp(3f, 12f, rain + humidity * .35f) : 0f,
                new Vector3(wind * 1.8f, .25f, wind * .8f));
        }

        private static void SetRate(ParticleSystem system, float rate, Vector3 velocity)
        {
            if (!system)
                return;

            rate = Mathf.Clamp(IsFinite(rate) ? rate : 0f, 0f, 24f);
            var emission = system.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(rate);

            var movement = system.velocityOverLifetime;
            movement.enabled = true;
            movement.x = new ParticleSystem.MinMaxCurve(velocity.x);
            movement.y = new ParticleSystem.MinMaxCurve(velocity.y);
            movement.z = new ParticleSystem.MinMaxCurve(velocity.z);

            if (rate > .05f)
            {
                if (!system.isPlaying)
                    system.Play(true);
            }
            else if (system.isPlaying)
            {
                system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private static float Safe01(float value) =>
            !IsFinite(value) ? 0f : Mathf.Clamp01(value);

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);

        private void OnDisable()
        {
            StopEmitter(coastalMist);
            StopEmitter(forestMotes);
            StopEmitter(fallingLeaves);
            StopEmitter(outpostSteam);
            StopEmitter(riverSpray);
        }

        private static void StopEmitter(ParticleSystem system)
        {
            if (system)
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}