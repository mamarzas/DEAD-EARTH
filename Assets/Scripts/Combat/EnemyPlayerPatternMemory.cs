using UnityEngine;

namespace DeadEarth.Combat
{
    /// <summary>
    /// Learns a bounded turning preference from spaced, direct visual position samples only.
    /// No audio, squad report, hidden transform or extrapolated position can train this model.
    /// </summary>
    public sealed class EnemyPlayerPatternMemory
    {
        private const float MinimumTravelMeters = 0.55f;
        private const float MinimumSampleSeconds = 0.18f;
        private const float MaximumSampleGapSeconds = 1.15f;
        private const float MinimumTurnDegrees = 14f;
        private const float MaximumTurnDegrees = 118f;
        private const float EvidenceHalfLifeSeconds = 90f;
        private const float MaximumEvidence = 8f;
        private const float MinimumEvidenceToUse = 3f;
        private const float MinimumPosteriorToUse = 0.68f;
        private const float PreferredTurnDegrees = 27f;
        private const float TwoPi = 6.28318530f;

        private Vector2 sampleOrigin;
        private Vector2 previousDirection;
        private bool hasSampleOrigin;
        private bool hasPreviousDirection;
        private float sampleOriginAt = -1f;
        private float evidenceUpdatedAt;
        private float leftEvidence;
        private float rightEvidence;

        /// <summary>Consumes a position only when EnemyCombatBrain has direct visual contact.</summary>
        public bool ObserveDirectPosition(Vector3 worldPosition, float observedAt)
        {
            if (!IsFinite(worldPosition) || !IsFinite(observedAt))
                return false;

            Vector2 current = new Vector2(worldPosition.x, worldPosition.z);
            if (!hasSampleOrigin)
            {
                sampleOrigin = current;
                sampleOriginAt = observedAt;
                hasSampleOrigin = true;
                DecayEvidence(observedAt);
                return true;
            }

            if (observedAt <= sampleOriginAt)
                return false;

            float elapsed = observedAt - sampleOriginAt;
            if (elapsed < MinimumSampleSeconds)
                return true;

            Vector2 displacement = current - sampleOrigin;
            float distance = displacement.magnitude;
            if (elapsed > MaximumSampleGapSeconds)
            {
                sampleOrigin = current;
                sampleOriginAt = observedAt;
                hasPreviousDirection = false;
                DecayEvidence(observedAt);
                return true;
            }

            if (distance < MinimumTravelMeters)
                return true;

            Vector2 direction = displacement / distance;
            DecayEvidence(observedAt);

            if (hasPreviousDirection)
            {
                float cross = previousDirection.x * direction.y -
                              previousDirection.y * direction.x;
                float dot = Mathf.Clamp(Vector2.Dot(previousDirection, direction), -1f, 1f);
                float signedDegrees = Mathf.Atan2(cross, dot) * Mathf.Rad2Deg;
                float absoluteDegrees = Mathf.Abs(signedDegrees);

                if (absoluteDegrees >= MinimumTurnDegrees &&
                    absoluteDegrees <= MaximumTurnDegrees)
                {
                    float weight = Mathf.Clamp(absoluteDegrees / 45f, 0.35f, 1.25f);
                    if (signedDegrees > 0f)
                        leftEvidence += weight;
                    else
                        rightEvidence += weight;

                    BoundEvidence();
                }
            }

            previousDirection = direction;
            hasPreviousDirection = true;
            sampleOrigin = current;
            sampleOriginAt = observedAt;
            return true;
        }

        /// <summary>
        /// Returns a softly rotated expected travel direction only after repeated,
        /// statistically asymmetric direct observations. Strength is always [0,1].
        /// </summary>
        public bool TryGetPreferredSearchDirection(
            float now,
            out Vector2 preferredDirection,
            out float strength)
        {
            preferredDirection = Vector2.zero;
            strength = 0f;
            if (!IsFinite(now) || !hasPreviousDirection)
                return false;

            DecayEvidence(now);
            float totalEvidence = leftEvidence + rightEvidence;
            if (totalEvidence < MinimumEvidenceToUse)
                return false;

            float leftPosterior = (2f + leftEvidence) / (4f + totalEvidence);
            float rightPosterior = (2f + rightEvidence) / (4f + totalEvidence);
            float posterior = Mathf.Max(leftPosterior, rightPosterior);
            if (posterior < MinimumPosteriorToUse)
                return false;

            float sign = leftPosterior >= rightPosterior ? 1f : -1f;
            float radians = sign * PreferredTurnDegrees * Mathf.Deg2Rad;
            float cosine = Mathf.Cos(radians);
            float sine = Mathf.Sin(radians);
            preferredDirection = new Vector2(
                previousDirection.x * cosine - previousDirection.y * sine,
                previousDirection.x * sine + previousDirection.y * cosine);

            strength = Mathf.Clamp01(
                (posterior - MinimumPosteriorToUse) / (0.92f - MinimumPosteriorToUse));
            return preferredDirection.sqrMagnitude > 0.99f &&
                   IsFinite(preferredDirection.x) && IsFinite(preferredDirection.y);
        }

        public void Reset()
        {
            sampleOrigin = Vector2.zero;
            previousDirection = Vector2.zero;
            hasSampleOrigin = false;
            hasPreviousDirection = false;
            sampleOriginAt = -1f;
            evidenceUpdatedAt = 0f;
            leftEvidence = 0f;
            rightEvidence = 0f;
        }

        private void DecayEvidence(float now)
        {
            if (now <= evidenceUpdatedAt)
                return;

            float elapsed = now - evidenceUpdatedAt;
            float decay = Mathf.Exp(-0.69314718f * elapsed / EvidenceHalfLifeSeconds);
            leftEvidence *= decay;
            rightEvidence *= decay;
            evidenceUpdatedAt = now;
        }

        private void BoundEvidence()
        {
            float total = leftEvidence + rightEvidence;
            if (total <= MaximumEvidence)
                return;

            float scale = MaximumEvidence / total;
            leftEvidence *= scale;
            rightEvidence *= scale;
        }

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}