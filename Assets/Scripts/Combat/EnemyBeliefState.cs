using UnityEngine;

namespace DeadEarth.Combat
{
    /// <summary>
    /// A bounded, per-enemy belief about a target's horizontal position.
    /// The model is an isotropic 2D Gaussian in XZ with an alpha-beta velocity estimate.
    /// It is not a player Transform, world-query service, save owner, or shared squad state.
    /// </summary>
    public sealed class EnemyBeliefState
    {
        private const float MinimumVarianceM2 = 0.16f;
        private const float MaximumVarianceM2 = 225f;
        private const float ProcessVariancePerSecond = 1.15f;
        private const float MaximumObservationStdDev = 20f;
        private const float MinimumObservationStdDev = 0.35f;
        private const float MaximumPredictionHorizon = 1.25f;
        private const float MaximumElapsedStep = 600f;
        private const float MaximumTargetSpeed = 6f;
        private const float VelocityDampingPerSecond = 0.9f;
        private const float ReliableObservationConfidence = 0.65f;
        private const float MinimumVelocitySampleDelta = 0.10f;
        private const float MaximumVelocitySampleDelta = 0.75f;
        private const float VelocitySmoothingRate = 4f;
        private const float MinimumAcceptedConfidence = 0.025f;
        private const float GoldenAngleRadians = 2.39996323f;
        private const float TwoPi = 6.28318530f;
        private const float Radius95Scale = 2.44774683f;

        private Vector2 meanXZ;
        private Vector2 velocityXZ;
        private Vector2 lastReliablePositionXZ;
        private float height;
        private float varianceM2;
        private float confidence;
        private float confidenceDecayRate;
        private float lastUpdateTime;
        private float lastReliableObservationTime;
        private bool hasReliableObservation;
        private bool initialized;

        public bool IsInitialized => initialized;
        public Vector3 Position => new Vector3(meanXZ.x, height, meanXZ.y);
        public Vector2 VelocityXZ => velocityXZ;
        public float Confidence => initialized ? Mathf.Clamp01(confidence) : 0f;
        public float VarianceM2 => initialized ? varianceM2 : 0f;
        public float StandardDeviationMeters => initialized ? Mathf.Sqrt(varianceM2) : 0f;

        /// <summary>
        /// Radius containing 95 percent of an isotropic 2D Gaussian's probability
        /// mass. This is a geometric uncertainty radius, not a calibrated hit chance.
        /// </summary>
        public float UncertaintyRadius95 =>
            initialized ? Radius95Scale * Mathf.Sqrt(varianceM2) : 0f;

        /// <summary>
        /// Incorporates one sensor observation. Measurement standard deviation is in
        /// metres; confidence is a bounded quality weight, not a player-facing probability.
        /// Lower confidence increases measurement variance quadratically.
        /// </summary>
        public bool Observe(
            Vector3 observedPosition,
            float observationConfidence,
            float measurementStdDevMeters,
            float observationTime,
            float sourceConfidenceDecayRate)
        {
            if (!IsFinite(observedPosition) ||
                !IsFinite(observationConfidence) ||
                !IsFinite(measurementStdDevMeters) ||
                !IsFinite(observationTime) ||
                !IsFinite(sourceConfidenceDecayRate))
                return false;

            float measuredConfidence = Mathf.Clamp01(observationConfidence);
            if (measuredConfidence < MinimumAcceptedConfidence)
                return false;

            if (initialized && observationTime < lastUpdateTime)
                return false;

            float standardDeviation = Mathf.Clamp(
                measurementStdDevMeters,
                MinimumObservationStdDev,
                MaximumObservationStdDev);
            float confidenceSquared = Mathf.Max(0.0025f, measuredConfidence * measuredConfidence);
            float measurementVariance = Mathf.Clamp(
                standardDeviation * standardDeviation / confidenceSquared,
                MinimumVarianceM2,
                MaximumVarianceM2);

            float boundedDecayRate = Mathf.Clamp(sourceConfidenceDecayRate, 0f, 2f);
            Vector2 measurementXZ = new Vector2(observedPosition.x, observedPosition.z);

            if (!initialized)
            {
                meanXZ = measurementXZ;
                velocityXZ = Vector2.zero;
                lastReliablePositionXZ = measurementXZ;
                height = observedPosition.y;
                varianceM2 = measurementVariance;
                confidence = measuredConfidence;
                confidenceDecayRate = boundedDecayRate;
                lastUpdateTime = observationTime;
                lastReliableObservationTime = observationTime;
                hasReliableObservation = measuredConfidence >= ReliableObservationConfidence;
                initialized = true;
                return true;
            }

            AdvanceTo(observationTime);

            Vector2 innovation = measurementXZ - meanXZ;
            float innovationVariance = Mathf.Max(0.0001f, varianceM2 + measurementVariance);
            float kalmanGain = Mathf.Clamp01(varianceM2 / innovationVariance);
            meanXZ += innovation * kalmanGain;
            height = observedPosition.y;

            // Low-quality audio and relayed reports can move the belief, but cannot
            // create a chase velocity from an uncertain point estimate.
            if (measuredConfidence >= ReliableObservationConfidence)
                UpdateReliableVelocity(measurementXZ, observationTime);

            varianceM2 = Mathf.Clamp(
                (1f - kalmanGain) * varianceM2,
                MinimumVarianceM2,
                MaximumVarianceM2);

            // Confidence follows the strongest still-relevant source rather than
            // summing repeated packets as independent witnesses.
            if (measuredConfidence >= confidence)
            {
                confidence = measuredConfidence;
                confidenceDecayRate = boundedDecayRate;
            }

            return true;
        }

        /// <summary>
        /// Predicts the belief to the supplied simulation time. Motion extrapolation is
        /// deliberately capped; uncertainty continues to grow after the cap.
        /// </summary>
        public bool AdvanceTo(float simulationTime)
        {
            if (!initialized || !IsFinite(simulationTime) || simulationTime <= lastUpdateTime)
                return false;

            float elapsed = Mathf.Clamp(simulationTime - lastUpdateTime, 0f, MaximumElapsedStep);
            float elapsedSinceReliableObservation = hasReliableObservation
                ? Mathf.Max(0f, lastUpdateTime - lastReliableObservationTime)
                : MaximumPredictionHorizon;
            float remainingMotionHorizon = Mathf.Max(
                0f,
                MaximumPredictionHorizon - elapsedSinceReliableObservation);
            float motionDelta = Mathf.Min(elapsed, remainingMotionHorizon);

            meanXZ += velocityXZ * motionDelta;
            velocityXZ *= Mathf.Exp(-VelocityDampingPerSecond * elapsed);
            varianceM2 = Mathf.Clamp(
                varianceM2 + ProcessVariancePerSecond * elapsed,
                MinimumVarianceM2,
                MaximumVarianceM2);
            confidence = Mathf.Clamp01(
                confidence * Mathf.Exp(-confidenceDecayRate * elapsed));
            lastUpdateTime = simulationTime;
            return true;
        }

        /// <summary>
        /// Produces a deterministic radial-quantile search sample around the current
        /// belief. A golden-angle sequence avoids random allocation and repeatable
        /// clustering; callers must still validate NavMesh reachability.
        /// </summary>
        public bool TryGetSearchPoint(
            int pointIndex,
            int pointCount,
            float maximumRadiusMeters,
            int stableSeed,
            out Vector3 searchPoint)
        {
            return TryGetSearchPoint(
                pointIndex, pointCount, maximumRadiusMeters, stableSeed,
                Vector2.zero, 0f, out searchPoint);
        }

        /// <summary>
        /// Optional learned direction biases only the angular phase of a search sample.
        /// Belief mean, covariance, radius quantile and NavMesh feasibility are unchanged.
        /// </summary>
        public bool TryGetSearchPoint(
            int pointIndex,
            int pointCount,
            float maximumRadiusMeters,
            int stableSeed,
            Vector2 preferredDirection,
            float preferenceStrength,
            out Vector3 searchPoint)
        {
            searchPoint = default;
            if (!initialized || !IsFinite(maximumRadiusMeters) ||
                maximumRadiusMeters <= 0f)
                return false;

            int boundedCount = Mathf.Clamp(pointCount, 1, 8);
            int boundedIndex = Mathf.Clamp(pointIndex, 0, boundedCount - 1);
            float maximumRadius = Mathf.Clamp(maximumRadiusMeters, 0.1f, 50f);
            float minimumRadius = Mathf.Min(1.1f, maximumRadius);

            // For an isotropic 2D Gaussian, F(r)=1-exp(-r^2/(2*sigma^2)).
            // Sampling evenly spaced CDF quantiles gives predictable coverage.
            float quantile = (boundedIndex + 1f) / (boundedCount + 1f);
            float radialDistance = Mathf.Sqrt(
                -2f * Mathf.Log(Mathf.Max(0.0001f, 1f - quantile))) *
                Mathf.Sqrt(varianceM2);
            float radius = Mathf.Clamp(radialDistance, minimumRadius, maximumRadius);

            int normalizedSeed = stableSeed & 0x7fffffff;
            float phase = (normalizedSeed % 1024) / 1024f * TwoPi;
            float angle = phase + boundedIndex * GoldenAngleRadians;
            if (IsFinite(preferredDirection) && preferredDirection.sqrMagnitude > 0.0001f &&
                IsFinite(preferenceStrength) && preferenceStrength > 0f)
            {
                float preferredAngle = Mathf.Atan2(preferredDirection.y, preferredDirection.x);
                float blend = Mathf.Clamp01(preferenceStrength) * 0.22f;
                angle = Mathf.LerpAngle(
                    angle * Mathf.Rad2Deg,
                    preferredAngle * Mathf.Rad2Deg,
                    blend) * Mathf.Deg2Rad;
            }

            searchPoint = Position + new Vector3(
                Mathf.Cos(angle) * radius,
                0f,
                Mathf.Sin(angle) * radius);
            return IsFinite(searchPoint);
        }

        public void Reset()
        {
            meanXZ = Vector2.zero;
            velocityXZ = Vector2.zero;
            lastReliablePositionXZ = Vector2.zero;
            height = 0f;
            varianceM2 = 0f;
            confidence = 0f;
            confidenceDecayRate = 0f;
            lastUpdateTime = 0f;
            lastReliableObservationTime = 0f;
            hasReliableObservation = false;
            initialized = false;
        }

        private void UpdateReliableVelocity(Vector2 measurementXZ, float observationTime)
        {
            if (!hasReliableObservation)
            {
                lastReliablePositionXZ = measurementXZ;
                lastReliableObservationTime = observationTime;
                hasReliableObservation = true;
                return;
            }

            float sampleDelta = observationTime - lastReliableObservationTime;
            if (sampleDelta < MinimumVelocitySampleDelta)
                return;

            if (sampleDelta > MaximumVelocitySampleDelta)
            {
                velocityXZ = Vector2.zero;
                lastReliablePositionXZ = measurementXZ;
                lastReliableObservationTime = observationTime;
                return;
            }

            Vector2 sampledVelocity = (measurementXZ - lastReliablePositionXZ) / sampleDelta;
            sampledVelocity = Vector2.ClampMagnitude(sampledVelocity, MaximumTargetSpeed);
            float blend = 1f - Mathf.Exp(-VelocitySmoothingRate * sampleDelta);
            velocityXZ = Vector2.Lerp(velocityXZ, sampledVelocity, blend);
            velocityXZ = Vector2.ClampMagnitude(velocityXZ, MaximumTargetSpeed);
            lastReliablePositionXZ = measurementXZ;
            lastReliableObservationTime = observationTime;
        }

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        private static bool IsFinite(Vector2 value) =>
            IsFinite(value.x) && IsFinite(value.y);

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}