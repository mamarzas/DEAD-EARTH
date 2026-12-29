using System;

namespace DeadEarth.Characters
{
    [Flags]
    public enum MotionContactMask : byte
    {
        None = 0,
        LeftFoot = 1 << 0,
        RightFoot = 1 << 1,
        LeftHand = 1 << 2,
        RightHand = 1 << 3
    }

    /// <summary>
    /// Cost weights for normalized motion-matching feature channels.
    /// Input features must be normalized by the offline database baker.
    /// </summary>
    public readonly struct MotionMatchingWeights
    {
        public readonly float Pose;
        public readonly float Velocity;
        public readonly float Trajectory;
        public readonly float Contact;
        public readonly float Continuity;

        public MotionMatchingWeights(
            float pose, float velocity, float trajectory, float contact, float continuity)
        {
            Pose = NonNegativeFinite(pose);
            Velocity = NonNegativeFinite(velocity);
            Trajectory = NonNegativeFinite(trajectory);
            Contact = NonNegativeFinite(contact);
            Continuity = NonNegativeFinite(continuity);
        }

        private static float NonNegativeFinite(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) || value < 0f
                ? 0f
                : value;
        }
    }

    /// <summary>
    /// Metadata for one fixed-stride row in the offline feature arrays.
    /// Sample index is the row index in all three feature matrices.
    /// </summary>
    public readonly struct MotionMatchingCandidate
    {
        public readonly int ClipIndex;
        public readonly float TimeSeconds;
        public readonly float ClipDurationSeconds;
        public readonly int ActionTag;
        public readonly MotionContactMask Contacts;

        public MotionMatchingCandidate(
            int clipIndex,
            float timeSeconds,
            float clipDurationSeconds,
            int actionTag,
            MotionContactMask contacts)
        {
            ClipIndex = clipIndex;
            TimeSeconds = timeSeconds;
            ClipDurationSeconds = clipDurationSeconds;
            ActionTag = actionTag;
            Contacts = contacts;
        }
    }

    public readonly struct MotionMatchingMatch
    {
        public readonly int SampleIndex;
        public readonly int ClipIndex;
        public readonly float TimeSeconds;
        public readonly MotionContactMask Contacts;
        public readonly float Cost;

        public MotionMatchingMatch(
            int sampleIndex,
            int clipIndex,
            float timeSeconds,
            MotionContactMask contacts,
            float cost)
        {
            SampleIndex = sampleIndex;
            ClipIndex = clipIndex;
            TimeSeconds = timeSeconds;
            Contacts = contacts;
            Cost = cost;
        }
    }

    /// <summary>
    /// Allocation-free, deterministic nearest-neighbour search over an offline-baked
    /// pose/velocity/trajectory database. It does not own Animator, root motion or
    /// locomotion input; those remain the responsibility of the character runtime.
    /// </summary>
    public static class MotionMatchingSearchCore
    {
        private const float CostTieEpsilon = 0.000001f;

        public static bool TryFindBestMatch(
            ReadOnlySpan<float> queryPose,
            ReadOnlySpan<float> queryVelocity,
            ReadOnlySpan<float> queryTrajectory,
            MotionContactMask queryContacts,
            ReadOnlySpan<float> samplePose,
            ReadOnlySpan<float> sampleVelocity,
            ReadOnlySpan<float> sampleTrajectory,
            ReadOnlySpan<MotionMatchingCandidate> candidates,
            int poseDimension,
            int velocityDimension,
            int trajectoryDimension,
            int requiredActionTag,
            int currentClipIndex,
            float currentTimeSeconds,
            float minimumSameClipTimeSeparationSeconds,
            in MotionMatchingWeights weights,
            out MotionMatchingMatch match)
        {
            match = default;
            int sampleCount = candidates.Length;
            if (sampleCount == 0 || poseDimension <= 0 ||
                velocityDimension < 0 || trajectoryDimension < 0 ||
                queryPose.Length != poseDimension ||
                queryVelocity.Length != velocityDimension ||
                queryTrajectory.Length != trajectoryDimension ||
                samplePose.Length != sampleCount * poseDimension ||
                sampleVelocity.Length != sampleCount * velocityDimension ||
                sampleTrajectory.Length != sampleCount * trajectoryDimension ||
                !IsFinite(queryPose) || !IsFinite(queryVelocity) ||
                !IsFinite(queryTrajectory))
                return false;

            float minimumSeparation = IsFinite(minimumSameClipTimeSeparationSeconds)
                ? Math.Max(0f, minimumSameClipTimeSeparationSeconds)
                : 0f;
            float bestCost = float.PositiveInfinity;
            int bestIndex = -1;

            for (int i = 0; i < sampleCount; i++)
            {
                MotionMatchingCandidate candidate = candidates[i];
                if (candidate.ClipIndex < 0 ||
                    !IsFinite(candidate.TimeSeconds) || candidate.TimeSeconds < 0f ||
                    !IsFinite(candidate.ClipDurationSeconds) ||
                    candidate.ClipDurationSeconds <= 0f ||
                    candidate.TimeSeconds > candidate.ClipDurationSeconds ||
                    (requiredActionTag >= 0 && candidate.ActionTag != requiredActionTag))
                    continue;

                float continuityCost = 0f;
                if (candidate.ClipIndex == currentClipIndex &&
                    IsFinite(currentTimeSeconds) && currentTimeSeconds >= 0f)
                {
                    float delta = Math.Abs(candidate.TimeSeconds - currentTimeSeconds);
                    delta = Math.Min(delta, Math.Max(0f, candidate.ClipDurationSeconds - delta));
                    if (delta < minimumSeparation)
                        continue;
                    continuityCost = delta / candidate.ClipDurationSeconds;
                }

                int poseOffset = i * poseDimension;
                int velocityOffset = i * velocityDimension;
                int trajectoryOffset = i * trajectoryDimension;
                float poseCost = MeanSquared(
                    queryPose, samplePose.Slice(poseOffset, poseDimension));
                float velocityCost = velocityDimension == 0
                    ? 0f
                    : MeanSquared(queryVelocity, sampleVelocity.Slice(
                        velocityOffset, velocityDimension));
                float trajectoryCost = trajectoryDimension == 0
                    ? 0f
                    : MeanSquared(queryTrajectory, sampleTrajectory.Slice(
                        trajectoryOffset, trajectoryDimension));

                if (!IsFinite(poseCost) || !IsFinite(velocityCost) ||
                    !IsFinite(trajectoryCost))
                    continue;

                int contactDifference = CountBits(
                    (byte)(candidate.Contacts ^ queryContacts));
                float cost = weights.Pose * poseCost +
                    weights.Velocity * velocityCost +
                    weights.Trajectory * trajectoryCost +
                    weights.Contact * contactDifference +
                    weights.Continuity * continuityCost;
                if (!IsFinite(cost))
                    continue;

                // Strict improvement preserves source-order tie breaking, making
                // the same baked database deterministic across runs and platforms.
                if (cost < bestCost - CostTieEpsilon)
                {
                    bestCost = cost;
                    bestIndex = i;
                }
            }

            // Exactness guard: a sparse ranking is not, by itself, a proof that
            // every discarded sample is worse. The second pass computes a true lower
            // bound: sampled squared feature error is divided by the FULL dimension,
            // while trajectory/contact/continuity channels are evaluated exactly.
            // Every discarded candidate whose lower bound can beat the current exact
            // winner receives full-dimensional evaluation. This preserves the exhaustive
            // global optimum while keeping expensive pose scoring bounded in normal data.
            for (int i = 0; i < sampleCount; i++)
            {
                MotionMatchingCandidate candidate = candidates[i];
                if (!IsValidCandidate(candidate, requiredActionTag) ||
                    !TryGetContinuityCost(
                        candidate, currentClipIndex, currentTimeSeconds,
                        minimumSeparation, out float continuityCost))
                    continue;

                int poseOffset = i * poseDimension;
                int velocityOffset = i * velocityDimension;
                int trajectoryOffset = i * trajectoryDimension;

                float poseLowerBound = MeanSquaredSparseLowerBound(
                    queryPose, samplePose.Slice(poseOffset, poseDimension), 12);
                float velocityLowerBound = velocityDimension == 0
                    ? 0f
                    : MeanSquaredSparseLowerBound(
                        queryVelocity,
                        sampleVelocity.Slice(velocityOffset, velocityDimension), 8);
                float trajectoryCost = trajectoryDimension == 0
                    ? 0f
                    : MeanSquared(
                        queryTrajectory,
                        sampleTrajectory.Slice(trajectoryOffset, trajectoryDimension));

                if (!IsFinite(poseLowerBound) || !IsFinite(velocityLowerBound) ||
                    !IsFinite(trajectoryCost))
                    continue;

                int contactDifference = CountBits(
                    (byte)(candidate.Contacts ^ queryContacts));
                float lowerBound = weights.Pose * poseLowerBound +
                    weights.Velocity * velocityLowerBound +
                    weights.Trajectory * trajectoryCost +
                    weights.Contact * contactDifference +
                    weights.Continuity * continuityCost;
                if (!IsFinite(lowerBound) ||
                    lowerBound >= bestCost - CostTieEpsilon)
                    continue;

                float exactPoseCost = MeanSquared(
                    queryPose, samplePose.Slice(poseOffset, poseDimension));
                float exactVelocityCost = velocityDimension == 0
                    ? 0f
                    : MeanSquared(
                        queryVelocity, sampleVelocity.Slice(
                            velocityOffset, velocityDimension));
                if (!IsFinite(exactPoseCost) || !IsFinite(exactVelocityCost))
                    continue;

                float exactCost = weights.Pose * exactPoseCost +
                    weights.Velocity * exactVelocityCost +
                    weights.Trajectory * trajectoryCost +
                    weights.Contact * contactDifference +
                    weights.Continuity * continuityCost;
                if (IsFinite(exactCost) &&
                    exactCost < bestCost - CostTieEpsilon)
                {
                    bestCost = exactCost;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
                return false;

            MotionMatchingCandidate best = candidates[bestIndex];
            match = new MotionMatchingMatch(
                bestIndex, best.ClipIndex, best.TimeSeconds, best.Contacts, bestCost);
            return true;
        }

        /// <summary>
        /// Two-stage bounded search for mobile runtime use. The first pass evaluates
        /// a sparse pose/velocity subset plus full trajectory/contact/continuity and
        /// retains only the best K sample indices in caller-owned scratch memory.
        /// The second pass computes the exact full feature cost for that shortlist.
        /// This avoids per-query allocations and bounds expensive full-pose evaluation.
        /// </summary>
        public static bool TryFindBestMatchCoarse(
            ReadOnlySpan<float> queryPose,
            ReadOnlySpan<float> queryVelocity,
            ReadOnlySpan<float> queryTrajectory,
            MotionContactMask queryContacts,
            ReadOnlySpan<float> samplePose,
            ReadOnlySpan<float> sampleVelocity,
            ReadOnlySpan<float> sampleTrajectory,
            ReadOnlySpan<MotionMatchingCandidate> candidates,
            int poseDimension,
            int velocityDimension,
            int trajectoryDimension,
            int requiredActionTag,
            int currentClipIndex,
            float currentTimeSeconds,
            float minimumSameClipTimeSeparationSeconds,
            in MotionMatchingWeights weights,
            Span<int> shortlistIndices,
            Span<float> shortlistCosts,
            out MotionMatchingMatch match)
        {
            match = default;
            int sampleCount = candidates.Length;
            int shortlistCapacity = Math.Min(shortlistIndices.Length, shortlistCosts.Length);
            if (sampleCount == 0 || shortlistCapacity == 0 || poseDimension <= 0 ||
                velocityDimension < 0 || trajectoryDimension < 0 ||
                queryPose.Length != poseDimension ||
                queryVelocity.Length != velocityDimension ||
                queryTrajectory.Length != trajectoryDimension ||
                samplePose.Length != sampleCount * poseDimension ||
                sampleVelocity.Length != sampleCount * velocityDimension ||
                sampleTrajectory.Length != sampleCount * trajectoryDimension ||
                !IsFinite(queryPose) || !IsFinite(queryVelocity) ||
                !IsFinite(queryTrajectory))
                return false;

            float minimumSeparation = IsFinite(minimumSameClipTimeSeparationSeconds)
                ? Math.Max(0f, minimumSameClipTimeSeparationSeconds)
                : 0f;
            int shortlistCount = 0;

            for (int i = 0; i < sampleCount; i++)
            {
                MotionMatchingCandidate candidate = candidates[i];
                if (!IsValidCandidate(candidate, requiredActionTag))
                    continue;

                if (!TryGetContinuityCost(
                    candidate, currentClipIndex, currentTimeSeconds,
                    minimumSeparation, out float continuityCost))
                    continue;

                int poseOffset = i * poseDimension;
                int velocityOffset = i * velocityDimension;
                int trajectoryOffset = i * trajectoryDimension;

                float coarsePoseCost = MeanSquaredSparse(
                    queryPose, samplePose.Slice(poseOffset, poseDimension), 12);
                float coarseVelocityCost = velocityDimension == 0
                    ? 0f
                    : MeanSquaredSparse(
                        queryVelocity,
                        sampleVelocity.Slice(velocityOffset, velocityDimension), 8);
                float trajectoryCost = trajectoryDimension == 0
                    ? 0f
                    : MeanSquared(
                        queryTrajectory,
                        sampleTrajectory.Slice(trajectoryOffset, trajectoryDimension));

                if (!IsFinite(coarsePoseCost) || !IsFinite(coarseVelocityCost) ||
                    !IsFinite(trajectoryCost))
                    continue;

                int contactDifference = CountBits(
                    (byte)(candidate.Contacts ^ queryContacts));
                float coarseCost = weights.Pose * coarsePoseCost +
                    weights.Velocity * coarseVelocityCost +
                    weights.Trajectory * trajectoryCost +
                    weights.Contact * contactDifference +
                    weights.Continuity * continuityCost;
                if (!IsFinite(coarseCost))
                    continue;

                int insertionIndex = shortlistCount;
                while (insertionIndex > 0 &&
                    coarseCost < shortlistCosts[insertionIndex - 1] - CostTieEpsilon)
                {
                    if (insertionIndex < shortlistCapacity)
                    {
                        shortlistIndices[insertionIndex] = shortlistIndices[insertionIndex - 1];
                        shortlistCosts[insertionIndex] = shortlistCosts[insertionIndex - 1];
                    }
                    insertionIndex--;
                }

                if (insertionIndex >= shortlistCapacity)
                    continue;

                shortlistIndices[insertionIndex] = i;
                shortlistCosts[insertionIndex] = coarseCost;
                if (shortlistCount < shortlistCapacity)
                    shortlistCount++;
            }

            float bestCost = float.PositiveInfinity;
            int bestIndex = -1;
            for (int entry = 0; entry < shortlistCount; entry++)
            {
                int i = shortlistIndices[entry];
                MotionMatchingCandidate candidate = candidates[i];
                if (!TryGetContinuityCost(
                    candidate, currentClipIndex, currentTimeSeconds,
                    minimumSeparation, out float continuityCost))
                    continue;

                int poseOffset = i * poseDimension;
                int velocityOffset = i * velocityDimension;
                int trajectoryOffset = i * trajectoryDimension;

                float poseCost = MeanSquared(
                    queryPose, samplePose.Slice(poseOffset, poseDimension));
                float velocityCost = velocityDimension == 0
                    ? 0f
                    : MeanSquared(
                        queryVelocity, sampleVelocity.Slice(velocityOffset, velocityDimension));
                float trajectoryCost = trajectoryDimension == 0
                    ? 0f
                    : MeanSquared(
                        queryTrajectory, sampleTrajectory.Slice(
                            trajectoryOffset, trajectoryDimension));

                if (!IsFinite(poseCost) || !IsFinite(velocityCost) ||
                    !IsFinite(trajectoryCost))
                    continue;

                int contactDifference = CountBits(
                    (byte)(candidate.Contacts ^ queryContacts));
                float cost = weights.Pose * poseCost +
                    weights.Velocity * velocityCost +
                    weights.Trajectory * trajectoryCost +
                    weights.Contact * contactDifference +
                    weights.Continuity * continuityCost;
                if (IsFinite(cost) && cost < bestCost - CostTieEpsilon)
                {
                    bestCost = cost;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
                return false;

            MotionMatchingCandidate best = candidates[bestIndex];
            match = new MotionMatchingMatch(
                bestIndex, best.ClipIndex, best.TimeSeconds, best.Contacts, bestCost);
            return true;
        }

        private static bool IsValidCandidate(
            in MotionMatchingCandidate candidate, int requiredActionTag)
        {
            return candidate.ClipIndex >= 0 &&
                IsFinite(candidate.TimeSeconds) && candidate.TimeSeconds >= 0f &&
                IsFinite(candidate.ClipDurationSeconds) &&
                candidate.ClipDurationSeconds > 0f &&
                candidate.TimeSeconds <= candidate.ClipDurationSeconds &&
                (requiredActionTag < 0 || candidate.ActionTag == requiredActionTag);
        }

        private static bool TryGetContinuityCost(
            in MotionMatchingCandidate candidate,
            int currentClipIndex,
            float currentTimeSeconds,
            float minimumSeparation,
            out float continuityCost)
        {
            continuityCost = 0f;
            if (candidate.ClipIndex != currentClipIndex ||
                !IsFinite(currentTimeSeconds) || currentTimeSeconds < 0f)
                return true;

            float delta = Math.Abs(candidate.TimeSeconds - currentTimeSeconds);
            delta = Math.Min(delta, Math.Max(0f, candidate.ClipDurationSeconds - delta));
            if (delta < minimumSeparation)
                return false;

            continuityCost = delta / candidate.ClipDurationSeconds;
            return true;
        }

        private static float MeanSquaredSparseLowerBound(
            ReadOnlySpan<float> query,
            ReadOnlySpan<float> sample,
            int maximumDimensions)
        {
            if (query.Length != sample.Length || maximumDimensions <= 0 ||
                query.Length == 0)
                return float.PositiveInfinity;

            int stride = Math.Max(1, query.Length / maximumDimensions);
            double squaredError = 0d;
            for (int i = 0; i < query.Length; i += stride)
            {
                float a = query[i];
                float b = sample[i];
                if (!IsFinite(a) || !IsFinite(b))
                    return float.PositiveInfinity;
                double difference = (double)a - b;
                squaredError += difference * difference;
            }

            // Omitted dimensions contribute non-negative squared error. Dividing by
            // the complete vector length therefore produces a mathematically valid
            // lower bound on the full mean-squared feature cost.
            return (float)(squaredError / query.Length);
        }

        private static float MeanSquaredSparse(
            ReadOnlySpan<float> query,
            ReadOnlySpan<float> sample,
            int maximumDimensions)
        {
            if (query.Length != sample.Length || maximumDimensions <= 0)
                return float.PositiveInfinity;

            int stride = Math.Max(1, query.Length / maximumDimensions);
            double total = 0d;
            int count = 0;
            for (int i = 0; i < query.Length; i += stride)
            {
                float a = query[i];
                float b = sample[i];
                if (!IsFinite(a) || !IsFinite(b))
                    return float.PositiveInfinity;
                double difference = (double)a - b;
                total += difference * difference;
                count++;
            }

            return count > 0 ? (float)(total / count) : 0f;
        }

        private static float MeanSquared(ReadOnlySpan<float> query, ReadOnlySpan<float> sample)
        {
            double total = 0d;
            for (int i = 0; i < query.Length; i++)
            {
                float a = query[i];
                float b = sample[i];
                if (!IsFinite(a) || !IsFinite(b))
                    return float.PositiveInfinity;
                double difference = (double)a - b;
                total += difference * difference;
            }

            return (float)(total / Math.Max(1, query.Length));
        }

        private static int CountBits(byte value)
        {
            int count = 0;
            while (value != 0)
            {
                count += value & 1;
                value >>= 1;
            }
            return count;
        }

        private static bool IsFinite(ReadOnlySpan<float> values)
        {
            for (int i = 0; i < values.Length; i++)
                if (!IsFinite(values[i]))
                    return false;
            return true;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    /// <summary>
    /// Exact critically-damped inertialization response for one scalar pose channel.
    /// For production bone transforms, evaluate this independently for translation
    /// and for a quaternion-log rotation vector, then reconstruct the local rotation.
    /// </summary>
    public static class MotionMatchingInertialization
    {
        private const float OnePercentDecayOmega = 6.638352067f;

        public static void EvaluateCriticalDampedOffset(
            float initialOffset,
            float initialVelocity,
            float elapsedSeconds,
            float settlingDurationSeconds,
            out float offset,
            out float velocity)
        {
            if (!IsFinite(initialOffset) || !IsFinite(initialVelocity) ||
                !IsFinite(elapsedSeconds) || !IsFinite(settlingDurationSeconds) ||
                elapsedSeconds < 0f || settlingDurationSeconds <= 0f)
            {
                offset = 0f;
                velocity = 0f;
                return;
            }

            float omega = OnePercentDecayOmega / settlingDurationSeconds;
            float omegaXPlusV = initialVelocity + omega * initialOffset;
            float exponential = (float)Math.Exp(-omega * elapsedSeconds);
            offset = (initialOffset + omegaXPlusV * elapsedSeconds) * exponential;
            velocity = (initialVelocity - omega * omegaXPlusV * elapsedSeconds) * exponential;

            if (!IsFinite(offset) || !IsFinite(velocity))
            {
                offset = 0f;
                velocity = 0f;
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
