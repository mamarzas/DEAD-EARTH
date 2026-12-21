using UnityEngine;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Read-only runtime values produced by the lightweight NeuroBody physiology model.
    /// These are gameplay presentation signals, not clinical measurements.
    /// </summary>
    public struct ActorPhysiologySnapshot
    {
        public float HeartRateBpm { get; private set; }
        public float Stress { get; private set; }
        public float MuscleFatigue { get; private set; }
        public float BodyTemperatureC { get; private set; }
        public float Adrenaline { get; private set; }
        public float Balance { get; private set; }
        public float BreathingRatePerMinute { get; private set; }

        internal ActorPhysiologySnapshot(
            float heartRateBpm,
            float stress,
            float muscleFatigue,
            float bodyTemperatureC,
            float adrenaline,
            float balance,
            float breathingRatePerMinute)
        {
            HeartRateBpm = heartRateBpm;
            Stress = stress;
            MuscleFatigue = muscleFatigue;
            BodyTemperatureC = bodyTemperatureC;
            Adrenaline = adrenaline;
            Balance = balance;
            BreathingRatePerMinute = breathingRatePerMinute;
        }
    }

    /// <summary>
    /// Deterministic, low-cost physiology-inspired state model for procedural character
    /// presentation. It deliberately avoids claiming biological or medical accuracy.
    /// </summary>
    public sealed class ActorPhysiologyModel
    {
        private float heartRateBpm = 72f;
        private float stress = 0.08f;
        private float muscleFatigue = 0.02f;
        private float bodyTemperatureC = 36.8f;
        private float adrenaline = 0.04f;
        private float balance = 1f;
        private float breathingRatePerMinute = 12f;
        private float impactInstability;

        public ActorPhysiologySnapshot Snapshot => new ActorPhysiologySnapshot(
            heartRateBpm, stress, muscleFatigue, bodyTemperatureC,
            adrenaline, balance, breathingRatePerMinute);

        /// <summary>Adds a short-lived psychological pressure impulse, normalized to 0..1.</summary>
        public void AddStressImpulse(float amount)
        {
            float impulse = Mathf.Clamp01(amount);
            stress = Mathf.Clamp01(stress + impulse);
            adrenaline = Mathf.Clamp01(adrenaline + impulse * 0.72f);
        }

        /// <summary>Adds a brief autonomic response to a physical impact.</summary>
        public void AddImpactImpulse(float severity)
        {
            float impulse = Mathf.Clamp01(severity);
            AddStressImpulse(impulse * 0.42f);
            adrenaline = Mathf.Clamp01(adrenaline + impulse * 0.48f);
            impactInstability = Mathf.Max(impactInstability, impulse * 0.12f);
            balance = Mathf.Clamp01(balance - impulse * 0.12f);
        }

        /// <summary>
        /// Advances the model. All normalized inputs are clamped, so callers may safely
        /// feed raw gameplay values without allowing invalid state to propagate.
        /// </summary>
        public void Step(
            float deltaTime,
            float exertion,
            float injury,
            float threat,
            float ambientTemperatureC,
            float wetness,
            float carriedLoad)
        {
            float dt = Mathf.Clamp(deltaTime, 0f, 0.25f);
            if (dt <= 0f)
                return;

            exertion = Mathf.Clamp01(exertion);
            injury = Mathf.Clamp01(injury);
            threat = Mathf.Clamp01(threat);
            wetness = Mathf.Clamp01(wetness);
            carriedLoad = Mathf.Clamp01(carriedLoad);
            ambientTemperatureC = Mathf.Clamp(ambientTemperatureC, -40f, 55f);

            float stressTarget = Mathf.Max(threat * 0.82f, injury * 0.16f);
            float stressRate = stressTarget > stress ? 0.72f : 0.045f;
            stress = Mathf.MoveTowards(stress, stressTarget, dt * stressRate);

            float adrenalineTarget = Mathf.Clamp01(stress * 0.58f + threat * 0.22f);
            adrenaline = Mathf.MoveTowards(adrenaline, adrenalineTarget,
                dt * (adrenalineTarget > adrenaline ? 0.48f : 0.075f));

            float fatigueGain = exertion * (0.024f + carriedLoad * 0.026f) +
                injury * exertion * 0.0025f;
            float fatigueRecovery = (1f - exertion) * (1f - carriedLoad * 0.45f) * 0.012f;
            muscleFatigue = Mathf.Clamp01(muscleFatigue +
                (fatigueGain - fatigueRecovery) * dt);

            impactInstability = Mathf.MoveTowards(impactInstability, 0f, dt * 0.22f);

            // Temperature is intentionally slow-moving. Wet clothing increases heat loss.
            float thermalTarget = 36.8f + (ambientTemperatureC - 18f) * 0.025f -
                wetness * 0.22f + exertion * 0.035f;
            thermalTarget = Mathf.Clamp(thermalTarget, 34.5f, 38.2f);
            bodyTemperatureC = Mathf.MoveTowards(bodyTemperatureC, thermalTarget, dt * 0.018f);

            float targetHeartRate = 68f + exertion * 78f + stress * 24f +
                adrenaline * 22f + injury * 9f + carriedLoad * 8f;
            targetHeartRate = Mathf.Clamp(targetHeartRate, 48f, 190f);
            heartRateBpm = Mathf.MoveTowards(heartRateBpm, targetHeartRate,
                dt * (targetHeartRate > heartRateBpm ? 42f : 17f));

            float targetBreathing = 12f + exertion * 24f + stress * 7f +
                adrenaline * 9f + injury * 3f + carriedLoad * 2f;
            targetBreathing = Mathf.Clamp(targetBreathing, 8f, 48f);
            breathingRatePerMinute = Mathf.MoveTowards(breathingRatePerMinute,
                targetBreathing, dt * (targetBreathing > breathingRatePerMinute ? 12f : 5f));

            balance = Mathf.Clamp01(1f - muscleFatigue * 0.24f - injury * 0.22f -
                carriedLoad * 0.18f - wetness * 0.16f - stress * 0.07f -
                impactInstability);
        }
    }
}
