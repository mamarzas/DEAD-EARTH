using System;

namespace DeadEarth.Characters
{
    public enum ActorInjuryRegion
    {
        Head,
        Torso,
        LeftArm,
        RightArm,
        LeftLeg,
        RightLeg
    }

    /// <summary>
    /// Immutable presentation snapshot. Values are gameplay estimates, not clinical measurements.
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
        public float HeadInjury { get; private set; }
        public float TorsoInjury { get; private set; }
        public float LeftArmInjury { get; private set; }
        public float RightArmInjury { get; private set; }
        public float LeftLegInjury { get; private set; }
        public float RightLegInjury { get; private set; }
        public float OverallInjury { get; private set; }
        public float SurfaceWetness { get; private set; }
        public float CarriedLoad { get; private set; }

        internal ActorPhysiologySnapshot(
            float heartRateBpm, float stress, float muscleFatigue,
            float bodyTemperatureC, float adrenaline, float balance,
            float breathingRatePerMinute, float headInjury, float torsoInjury,
            float leftArmInjury, float rightArmInjury, float leftLegInjury,
            float rightLegInjury, float overallInjury,
            float surfaceWetness, float carriedLoad)
        {
            HeartRateBpm = heartRateBpm;
            Stress = stress;
            MuscleFatigue = muscleFatigue;
            BodyTemperatureC = bodyTemperatureC;
            Adrenaline = adrenaline;
            Balance = balance;
            BreathingRatePerMinute = breathingRatePerMinute;
            HeadInjury = headInjury;
            TorsoInjury = torsoInjury;
            LeftArmInjury = leftArmInjury;
            RightArmInjury = rightArmInjury;
            LeftLegInjury = leftLegInjury;
            RightLegInjury = rightLegInjury;
            OverallInjury = overallInjury;
            SurfaceWetness = surfaceWetness;
            CarriedLoad = carriedLoad;
        }
    }

    /// <summary>
    /// Deterministic, bounded physiology-inspired model for character gameplay and motion.
    /// It is intentionally engine-independent so the exact production model can be validated
    /// in a lightweight .NET test runner without scene or rendering dependencies.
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

        private float headInjury;
        private float torsoInjury;
        private float leftArmInjury;
        private float rightArmInjury;
        private float leftLegInjury;
        private float rightLegInjury;
        private float surfaceWetness;
        private float carriedLoad;

        public ActorPhysiologySnapshot Snapshot
        {
            get
            {
                float overallInjury = Max(
                    headInjury * 0.8f, torsoInjury,
                    leftArmInjury * 0.72f, rightArmInjury * 0.72f,
                    leftLegInjury * 0.82f, rightLegInjury * 0.82f);
                return new ActorPhysiologySnapshot(
                    heartRateBpm, stress, muscleFatigue, bodyTemperatureC,
                    adrenaline, balance, breathingRatePerMinute, headInjury,
                    torsoInjury, leftArmInjury, rightArmInjury, leftLegInjury,
                    rightLegInjury, Clamp01(overallInjury), surfaceWetness, carriedLoad);
            }
        }

        public void AddStressImpulse(float amount)
        {
            float impulse = Clamp01(amount);
            stress = Clamp01(stress + impulse);
            adrenaline = Clamp01(adrenaline + impulse * 0.72f);
        }

        public void AddImpactImpulse(float severity)
        {
            float impulse = Clamp01(severity);
            AddStressImpulse(impulse * 0.42f);
            adrenaline = Clamp01(adrenaline + impulse * 0.48f);
            impactInstability = Max(impactInstability, impulse * 0.12f);
            balance = Clamp01(balance - impulse * 0.12f);
        }

        /// <summary>Accumulates a localized injury signal for the affected anatomical region.</summary>
        public void AddLocalizedInjury(ActorInjuryRegion region, float severity)
        {
            float impulse = Clamp01(severity);
            if (impulse <= 0f)
                return;

            float injuryGain = impulse * 0.42f;
            switch (region)
            {
                case ActorInjuryRegion.Head:
                    headInjury = Clamp01(headInjury + injuryGain);
                    break;
                case ActorInjuryRegion.Torso:
                    torsoInjury = Clamp01(torsoInjury + injuryGain);
                    break;
                case ActorInjuryRegion.LeftArm:
                    leftArmInjury = Clamp01(leftArmInjury + injuryGain);
                    break;
                case ActorInjuryRegion.RightArm:
                    rightArmInjury = Clamp01(rightArmInjury + injuryGain);
                    break;
                case ActorInjuryRegion.LeftLeg:
                    leftLegInjury = Clamp01(leftLegInjury + injuryGain);
                    break;
                case ActorInjuryRegion.RightLeg:
                    rightLegInjury = Clamp01(rightLegInjury + injuryGain);
                    break;
            }

            AddStressImpulse(0.08f + impulse * 0.2f);
            impactInstability = Max(impactInstability, impulse * 0.1f);
        }

        /// <summary>Applies explicit treatment recovery. A value of one clears all localized injuries.</summary>
        public void RecoverLocalizedInjuries(float amount)
        {
            float recovery = Clamp01(amount);
            headInjury = MoveTowards(headInjury, 0f, recovery);
            torsoInjury = MoveTowards(torsoInjury, 0f, recovery);
            leftArmInjury = MoveTowards(leftArmInjury, 0f, recovery);
            rightArmInjury = MoveTowards(rightArmInjury, 0f, recovery);
            leftLegInjury = MoveTowards(leftLegInjury, 0f, recovery);
            rightLegInjury = MoveTowards(rightLegInjury, 0f, recovery);
        }

        public void Step(
            float deltaTime,
            float exertion,
            float injury,
            float threat,
            float ambientTemperatureC,
            float wetness,
            float carriedLoad)
        {
            float dt = Clamp(deltaTime, 0f, 0.25f);
            if (dt <= 0f)
                return;

            exertion = Clamp01(exertion);
            injury = Clamp01(injury);
            threat = Clamp01(threat);
            wetness = Clamp01(wetness);
            carriedLoad = Clamp01(carriedLoad);
            this.surfaceWetness = wetness;
            this.carriedLoad = carriedLoad;
            ambientTemperatureC = Clamp(ambientTemperatureC, -40f, 55f);

            // Local injuries recover very slowly without treatment, and more slowly while active.
            float naturalRecovery = dt * (exertion < 0.15f ? 0.00012f : 0.000025f);
            RecoverLocalizedInjuries(naturalRecovery);

            float localizedInjury = Snapshot.OverallInjury;
            injury = Max(injury, localizedInjury);

            float stressTarget = Max(threat * 0.82f, injury * 0.16f);
            float stressRate = stressTarget > stress ? 0.72f : 0.045f;
            stress = MoveTowards(stress, stressTarget, dt * stressRate);

            float adrenalineTarget = Clamp01(stress * 0.58f + threat * 0.22f);
            adrenaline = MoveTowards(adrenaline, adrenalineTarget,
                dt * (adrenalineTarget > adrenaline ? 0.48f : 0.075f));

            float fatigueGain = exertion * (0.024f + carriedLoad * 0.026f) +
                injury * exertion * 0.0025f;
            float fatigueRecovery = (1f - exertion) * (1f - carriedLoad * 0.45f) * 0.012f;
            muscleFatigue = Clamp01(muscleFatigue +
                (fatigueGain - fatigueRecovery) * dt);

            impactInstability = MoveTowards(impactInstability, 0f, dt * 0.22f);

            float thermalTarget = 36.8f + (ambientTemperatureC - 18f) * 0.025f -
                wetness * 0.22f + exertion * 0.035f;
            thermalTarget = Clamp(thermalTarget, 34.5f, 38.2f);
            bodyTemperatureC = MoveTowards(bodyTemperatureC, thermalTarget, dt * 0.018f);

            float targetHeartRate = 68f + exertion * 78f + stress * 24f +
                adrenaline * 22f + injury * 9f + carriedLoad * 8f;
            targetHeartRate = Clamp(targetHeartRate, 48f, 190f);
            heartRateBpm = MoveTowards(heartRateBpm, targetHeartRate,
                dt * (targetHeartRate > heartRateBpm ? 42f : 17f));

            float targetBreathing = 12f + exertion * 24f + stress * 7f +
                adrenaline * 9f + injury * 3f + carriedLoad * 2f;
            targetBreathing = Clamp(targetBreathing, 8f, 48f);
            breathingRatePerMinute = MoveTowards(breathingRatePerMinute,
                targetBreathing, dt * (targetBreathing > breathingRatePerMinute ? 12f : 5f));

            float legInjury = Max(leftLegInjury, rightLegInjury);
            balance = Clamp01(1f - muscleFatigue * 0.24f - injury * 0.22f -
                legInjury * 0.22f - carriedLoad * 0.18f - wetness * 0.16f -
                stress * 0.07f - impactInstability);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value)) return min;
            if (value < min) return min;
            return value > max ? max : value;
        }

        private static float Clamp01(float value) => Clamp(value, 0f, 1f);

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Abs(target - current) <= maxDelta) return target;
            return current + (target > current ? maxDelta : -maxDelta);
        }

        private static float Abs(float value) => Math.Abs(value);

        private static float Max(float a, float b, float c, float d, float e, float f)
        {
            return Math.Max(Math.Max(Math.Max(a, b), Math.Max(c, d)), Math.Max(e, f));
        }

        private static float Max(float a, float b) => Math.Max(a, b);
    }
}
