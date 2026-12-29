using System;
using System.Linq;
using UnityEngine;

namespace DeadEarth.Characters
{
    [Serializable]
    public sealed class MotionMatchingClipRecord
    {
        public AnimationClip clip;
        public string stateName;
        public int actionTag;
        public float durationSeconds;
        public int firstSample;
        public int sampleCount;
    }

    [Serializable]
    public struct MotionMatchingSampleRecord
    {
        public int clipIndex;
        public float timeSeconds;
        public float clipDurationSeconds;
        public int actionTag;
        public MotionContactMask contacts;

        public MotionMatchingSampleRecord(
            int clipIndex, float timeSeconds, float clipDurationSeconds,
            int actionTag, MotionContactMask contacts)
        {
            this.clipIndex = clipIndex;
            this.timeSeconds = timeSeconds;
            this.clipDurationSeconds = clipDurationSeconds;
            this.actionTag = actionTag;
            this.contacts = contacts;
        }

        public MotionMatchingCandidate ToCandidate()
        {
            return new MotionMatchingCandidate(
                clipIndex, timeSeconds, clipDurationSeconds, actionTag, contacts);
        }
    }

    /// <summary>
    /// Offline-baked, normalized feature database for the DEAD-EARTH humanoid
    /// locomotion search. The asset contains only references to authored clips
    /// and sampled values; no animation source is synthesized by the runtime.
    /// </summary>
    [CreateAssetMenu(
        fileName = "MotionMatchingDatabase",
        menuName = "DEAD-EARTH/Animation/Motion Matching Database")]
    public sealed class MotionMatchingDatabase : ScriptableObject
    {
        [SerializeField] private string rigSignature = string.Empty;
        [SerializeField, Min(1f)] private float sampleRateHz = 30f;
        [SerializeField] private HumanBodyBones[] poseBones = Array.Empty<HumanBodyBones>();
        [SerializeField] private MotionMatchingClipRecord[] clips = Array.Empty<MotionMatchingClipRecord>();
        [SerializeField] private MotionMatchingSampleRecord[] samples = Array.Empty<MotionMatchingSampleRecord>();

        [SerializeField] private int poseDimension;
        [SerializeField] private int velocityDimension;
        [SerializeField] private int trajectoryDimension;

        [SerializeField] private float[] poseFeatures = Array.Empty<float>();
        [SerializeField] private float[] velocityFeatures = Array.Empty<float>();
        [SerializeField] private float[] trajectoryFeatures = Array.Empty<float>();

        [SerializeField] private float[] poseMean = Array.Empty<float>();
        [SerializeField] private float[] poseScale = Array.Empty<float>();
        [SerializeField] private float[] velocityMean = Array.Empty<float>();
        [SerializeField] private float[] velocityScale = Array.Empty<float>();
        [SerializeField] private float[] trajectoryMean = Array.Empty<float>();
        [SerializeField] private float[] trajectoryScale = Array.Empty<float>();

        public string RigSignature => rigSignature;
        public float SampleRateHz => sampleRateHz;
        public HumanBodyBones[] PoseBones => poseBones;
        public MotionMatchingClipRecord[] Clips => clips;
        public MotionMatchingSampleRecord[] Samples => samples;
        public int PoseDimension => poseDimension;
        public int VelocityDimension => velocityDimension;
        public int TrajectoryDimension => trajectoryDimension;
        public float[] PoseFeatures => poseFeatures;
        public float[] VelocityFeatures => velocityFeatures;
        public float[] TrajectoryFeatures => trajectoryFeatures;

        public void SetBakedData(
            string sourceRigSignature,
            float bakedSampleRateHz,
            HumanBodyBones[] bakedPoseBones,
            MotionMatchingClipRecord[] bakedClips,
            MotionMatchingSampleRecord[] bakedSamples,
            int bakedPoseDimension,
            int bakedVelocityDimension,
            int bakedTrajectoryDimension,
            float[] bakedPoseFeatures,
            float[] bakedVelocityFeatures,
            float[] bakedTrajectoryFeatures,
            float[] bakedPoseMean,
            float[] bakedPoseScale,
            float[] bakedVelocityMean,
            float[] bakedVelocityScale,
            float[] bakedTrajectoryMean,
            float[] bakedTrajectoryScale)
        {
            rigSignature = sourceRigSignature ?? string.Empty;
            sampleRateHz = bakedSampleRateHz;
            poseBones = bakedPoseBones ?? Array.Empty<HumanBodyBones>();
            clips = bakedClips ?? Array.Empty<MotionMatchingClipRecord>();
            samples = bakedSamples ?? Array.Empty<MotionMatchingSampleRecord>();
            poseDimension = bakedPoseDimension;
            velocityDimension = bakedVelocityDimension;
            trajectoryDimension = bakedTrajectoryDimension;
            poseFeatures = bakedPoseFeatures ?? Array.Empty<float>();
            velocityFeatures = bakedVelocityFeatures ?? Array.Empty<float>();
            trajectoryFeatures = bakedTrajectoryFeatures ?? Array.Empty<float>();
            poseMean = bakedPoseMean ?? Array.Empty<float>();
            poseScale = bakedPoseScale ?? Array.Empty<float>();
            velocityMean = bakedVelocityMean ?? Array.Empty<float>();
            velocityScale = bakedVelocityScale ?? Array.Empty<float>();
            trajectoryMean = bakedTrajectoryMean ?? Array.Empty<float>();
            trajectoryScale = bakedTrajectoryScale ?? Array.Empty<float>();
        }

        public bool MatchesRig(Animator animator)
        {
            if (!animator || !animator.avatar || !animator.avatar.isValid ||
                !animator.avatar.isHuman || poseBones == null)
                return false;

            string signature = animator.avatar.name + "|" +
                string.Join(",", poseBones.Select(bone => bone.ToString()));
            return string.Equals(signature, rigSignature, StringComparison.Ordinal);
        }

        public bool Validate(out string error)
        {
            if (string.IsNullOrWhiteSpace(rigSignature) ||
                !IsFinite(sampleRateHz) || sampleRateHz < 1f || sampleRateHz > 120f)
                return Fail("Rig signature or sample rate is invalid.", out error);
            if (poseBones == null || poseBones.Length < 8 ||
                clips == null || clips.Length == 0 ||
                samples == null || samples.Length == 0)
                return Fail("Database requires a mapped humanoid skeleton, clips and samples.", out error);
            if (poseDimension != poseBones.Length * 6 ||
                velocityDimension != poseDimension || trajectoryDimension != 9)
                return Fail("Feature dimensions do not match the baked feature schema.", out error);
            if (!HasLength(poseFeatures, samples.Length * poseDimension) ||
                !HasLength(velocityFeatures, samples.Length * velocityDimension) ||
                !HasLength(trajectoryFeatures, samples.Length * trajectoryDimension) ||
                !HasLength(poseMean, poseDimension) || !HasLength(poseScale, poseDimension) ||
                !HasLength(velocityMean, velocityDimension) || !HasLength(velocityScale, velocityDimension) ||
                !HasLength(trajectoryMean, trajectoryDimension) || !HasLength(trajectoryScale, trajectoryDimension))
                return Fail("Feature buffers or normalization arrays have an invalid length.", out error);

            for (int i = 0; i < clips.Length; i++)
            {
                MotionMatchingClipRecord clip = clips[i];
                if (clip == null || !clip.clip || string.IsNullOrWhiteSpace(clip.stateName) ||
                    clip.sampleCount <= 0 || clip.firstSample < 0 ||
                    clip.firstSample + clip.sampleCount > samples.Length ||
                    !IsFinite(clip.durationSeconds) || clip.durationSeconds <= 0f)
                    return Fail("Clip metadata is incomplete or outside the sample table at index " + i + ".", out error);
            }

            for (int i = 0; i < samples.Length; i++)
            {
                MotionMatchingSampleRecord sample = samples[i];
                if (sample.clipIndex < 0 || sample.clipIndex >= clips.Length ||
                    !IsFinite(sample.timeSeconds) || sample.timeSeconds < 0f ||
                    !IsFinite(sample.clipDurationSeconds) || sample.clipDurationSeconds <= 0f ||
                    sample.timeSeconds > sample.clipDurationSeconds ||
                    sample.actionTag != clips[sample.clipIndex].actionTag)
                    return Fail("Sample metadata is invalid at index " + i + ".", out error);
            }

            if (!AllFinite(poseFeatures) || !AllFinite(velocityFeatures) ||
                !AllFinite(trajectoryFeatures) || !AllFinite(poseMean) ||
                !AllPositiveFinite(poseScale) || !AllFinite(velocityMean) ||
                !AllPositiveFinite(velocityScale) || !AllFinite(trajectoryMean) ||
                !AllPositiveFinite(trajectoryScale))
                return Fail("Feature data contains non-finite values or non-positive normalization scales.", out error);

            error = string.Empty;
            return true;
        }

        public MotionMatchingCandidate[] CreateCandidateCache()
        {
            if (!Validate(out string error))
                throw new InvalidOperationException("Motion Matching database rejected: " + error);

            MotionMatchingCandidate[] result = new MotionMatchingCandidate[samples.Length];
            for (int i = 0; i < samples.Length; i++)
                result[i] = samples[i].ToCandidate();
            return result;
        }

        public void NormalizeQuery(
            float[] pose,
            float[] velocity,
            float[] trajectory)
        {
            Normalize(pose, poseMean, poseScale);
            Normalize(velocity, velocityMean, velocityScale);
            Normalize(trajectory, trajectoryMean, trajectoryScale);
        }

        private static void Normalize(float[] values, float[] means, float[] scales)
        {
            if (values == null || means == null || scales == null ||
                values.Length != means.Length || values.Length != scales.Length)
                throw new ArgumentException("Motion Matching query dimensions do not match the database.");

            for (int i = 0; i < values.Length; i++)
            {
                float value = values[i];
                if (!IsFinite(value))
                {
                    values[i] = 0f;
                    continue;
                }

                float normalized = (value - means[i]) / scales[i];
                values[i] = Mathf.Clamp(normalized, -6f, 6f);
            }
        }

        private static bool HasLength(float[] values, int expected)
        {
            return values != null && values.Length == expected;
        }

        private static bool AllFinite(float[] values)
        {
            for (int i = 0; i < values.Length; i++)
                if (!IsFinite(values[i]))
                    return false;
            return true;
        }

        private static bool AllPositiveFinite(float[] values)
        {
            for (int i = 0; i < values.Length; i++)
                if (!IsFinite(values[i]) || values[i] <= 0f)
                    return false;
            return true;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
