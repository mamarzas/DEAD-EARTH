using DeadEarth.Audio;
using UnityEngine;

namespace DeadEarth.Combat
{
    /// <summary>
    /// Per-agent, transient causal cue calibration. An acoustic cue is linked to a later
    /// direct visual confirmation or a completed local search miss. It never reads the
    /// campaign WorldMemoryLedger or any hidden world-state service.
    /// </summary>
    public sealed class EnemyCausalMemory
    {
        public const int MaximumPendingCues = 6;
        private const float MaximumCueAgeSeconds = 12f;
        private const float MaximumVisualCorroborationAgeSeconds = 8f;
        private const float MinimumSearchMissAgeSeconds = 1.2f;
        private const float EvidenceHalfLifeSeconds = 90f;
        private const float MaximumOutcomeEvidence = 8f;
        private const float PriorSuccess = 2f;
        private const float PriorFailure = 2f;
        private const int SignalKindCount = 5;

        private struct PendingCue
        {
            public AcousticStimulusKind Kind;
            public Vector3 Position;
            public float Radius;
            public float ObservedAt;
            public int SourceRuntimeId;
            public bool Active;
        }

        private readonly PendingCue[] pending = new PendingCue[MaximumPendingCues];
        private readonly float[] corroboratedEvidence = new float[SignalKindCount];
        private readonly float[] uncorroboratedEvidence = new float[SignalKindCount];
        private readonly float[] evidenceUpdatedAt = new float[SignalKindCount];

        private int pendingCount;
        public int PendingCount => pendingCount;

        /// <summary>Stores an acoustic event that this actor actually heard.</summary>
        public bool ObserveCue(
            AcousticStimulusKind kind,
            Vector3 position,
            float audibleRadius,
            float observedAt,
            int sourceRuntimeId)
        {
            if (!IsValidKind(kind) || !IsFinite(position) ||
                !IsFinite(audibleRadius) || audibleRadius <= 0f ||
                !IsFinite(observedAt))
                return false;

            PrunePending(observedAt);
            for (int i = 0; i < pendingCount; i++)
            {
                PendingCue existing = pending[i];
                if (existing.Kind != kind ||
                    existing.SourceRuntimeId != sourceRuntimeId ||
                    observedAt < existing.ObservedAt ||
                    observedAt - existing.ObservedAt > 0.45f ||
                    (existing.Position - position).sqrMagnitude > 1.5f * 1.5f)
                    continue;

                existing.Position = position;
                existing.Radius = Mathf.Max(existing.Radius, audibleRadius);
                existing.ObservedAt = observedAt;
                pending[i] = existing;
                return true;
            }

            if (pendingCount >= MaximumPendingCues)
            {
                int oldest = 0;
                for (int i = 1; i < pendingCount; i++)
                    if (pending[i].ObservedAt < pending[oldest].ObservedAt)
                        oldest = i;
                RemovePendingAt(oldest);
            }

            pending[pendingCount++] = new PendingCue
            {
                Kind = kind,
                Position = position,
                Radius = Mathf.Clamp(audibleRadius, 0f, 150f),
                ObservedAt = observedAt,
                SourceRuntimeId = sourceRuntimeId,
                Active = true
            };
            return true;
        }

        /// <summary>
        /// Corroborates only the nearest pending cue whose location and time agree with
        /// a direct visual observation. A single sighting resolves at most one cue.
        /// </summary>
        public bool CorroborateVisual(Vector3 directlyObservedTargetPosition, float observedAt)
        {
            if (!IsFinite(directlyObservedTargetPosition) || !IsFinite(observedAt))
                return false;

            int bestIndex = -1;
            float bestDistanceSquared = float.PositiveInfinity;
            for (int i = 0; i < pendingCount; i++)
            {
                PendingCue cue = pending[i];
                float age = observedAt - cue.ObservedAt;
                if (!cue.Active || age < 0f || age > MaximumVisualCorroborationAgeSeconds)
                    continue;

                float radius = Mathf.Clamp(cue.Radius * 0.20f, 2.5f, 6f);
                float distanceSquared = (cue.Position - directlyObservedTargetPosition).sqrMagnitude;
                if (distanceSquared > radius * radius || distanceSquared >= bestDistanceSquared)
                    continue;

                bestDistanceSquared = distanceSquared;
                bestIndex = i;
            }

            if (bestIndex < 0)
                return false;

            PendingCue resolved = pending[bestIndex];
            AddOutcome(resolved.Kind, true, 1f, observedAt);
            RemovePendingAt(bestIndex);
            return true;
        }

        /// <summary>
        /// Records a weak negative outcome only after this actor has completed a search
        /// covering the cue region. Missing a cue elsewhere cannot penalize its signal kind.
        /// </summary>
        public int ResolveSearchMiss(Vector3 searchedCenter, float searchedRadius, float now)
        {
            if (!IsFinite(searchedCenter) || !IsFinite(searchedRadius) ||
                !IsFinite(now) || searchedRadius <= 0f)
                return 0;

            float radius = Mathf.Clamp(searchedRadius, 0.5f, 40f);
            float radiusSquared = radius * radius;
            int resolved = 0;
            for (int i = pendingCount - 1; i >= 0; i--)
            {
                PendingCue cue = pending[i];
                float age = now - cue.ObservedAt;
                if (!cue.Active || age < MinimumSearchMissAgeSeconds ||
                    age > MaximumCueAgeSeconds ||
                    (cue.Position - searchedCenter).sqrMagnitude > radiusSquared)
                    continue;

                // Absence after one bounded search is weak negative evidence, not proof.
                AddOutcome(cue.Kind, false, 0.55f, now);
                RemovePendingAt(i);
                resolved++;
            }
            return resolved;
        }

        /// <summary>
        /// Neutral prior maps to 1.0. Repeated local outcomes can only scale the
        /// corresponding cue class between 0.75 and 1.10.
        /// </summary>
        public float GetReliabilityScale(AcousticStimulusKind kind, float now)
        {
            if (!IsValidKind(kind) || !IsFinite(now))
                return 1f;

            int index = (int)kind;
            DecayEvidence(index, now);
            float success = corroboratedEvidence[index];
            float failure = uncorroboratedEvidence[index];
            float posterior = (PriorSuccess + success) /
                              (PriorSuccess + PriorFailure + success + failure);
            return Mathf.Clamp(0.75f + posterior * 0.5f, 0.75f, 1.10f);
        }

        /// <summary>Drops unresolved cues without erasing learned per-kind outcomes.</summary>
        public void ClearPending()
        {
            for (int i = 0; i < pendingCount; i++)
                pending[i] = default;
            pendingCount = 0;
        }

        public void Reset()
        {
            ClearPending();
            for (int i = 0; i < SignalKindCount; i++)
            {
                corroboratedEvidence[i] = 0f;
                uncorroboratedEvidence[i] = 0f;
                evidenceUpdatedAt[i] = 0f;
            }
        }

        private void AddOutcome(AcousticStimulusKind kind, bool corroborated, float weight, float now)
        {
            int index = (int)kind;
            DecayEvidence(index, now);
            if (corroborated)
                corroboratedEvidence[index] += weight;
            else
                uncorroboratedEvidence[index] += weight;

            float total = corroboratedEvidence[index] + uncorroboratedEvidence[index];
            if (total > MaximumOutcomeEvidence)
            {
                float scale = MaximumOutcomeEvidence / total;
                corroboratedEvidence[index] *= scale;
                uncorroboratedEvidence[index] *= scale;
            }
        }

        private void DecayEvidence(int index, float now)
        {
            if (now <= evidenceUpdatedAt[index])
                return;

            float decay = Mathf.Exp(-0.69314718f *
                (now - evidenceUpdatedAt[index]) / EvidenceHalfLifeSeconds);
            corroboratedEvidence[index] *= decay;
            uncorroboratedEvidence[index] *= decay;
            evidenceUpdatedAt[index] = now;
        }

        private void PrunePending(float now)
        {
            for (int i = pendingCount - 1; i >= 0; i--)
            {
                if (now < pending[i].ObservedAt ||
                    now - pending[i].ObservedAt > MaximumCueAgeSeconds)
                    RemovePendingAt(i);
            }
        }

        private void RemovePendingAt(int index)
        {
            if (index < 0 || index >= pendingCount)
                return;

            for (int i = index; i < pendingCount - 1; i++)
                pending[i] = pending[i + 1];

            pending[pendingCount - 1] = default;
            pendingCount--;
        }

        private static bool IsValidKind(AcousticStimulusKind kind) =>
            (int)kind >= 0 && (int)kind < SignalKindCount;

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}