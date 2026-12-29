using System;
using System.Collections.Generic;
using UnityEngine;
using DeadEarth.Audio;

namespace DeadEarth.Combat
{
    [DisallowMultipleComponent]
    public sealed class WeaponMechanicsAudioRuntime : MonoBehaviour
    {
        private const double ExternalProgressTimeoutSeconds = 0.30d;
        private const double ScheduleReplanToleranceSeconds = 0.012d;
        private const double MaximumScheduleLookaheadSeconds = 0.25d;

        private struct MovingPart
        {
            public Transform Transform;
            public Vector3 RestLocalPosition;
            public Vector3 LocalAxis;
            public float TravelLocalUnits;
            public bool IsValid => Transform;
        }

        private struct CueState
        {
            public WeaponMechanicCue Kind;
            public float Phase;
            public AudioClip Clip;
            public AudioSource Voice;
            public double TargetDspTime;
            public double RetryAfterDspTime;
            public bool Scheduled;
        }

        private Transform weaponRoot;
        private Transform muzzle;
        private MovingPart magazine;
        private MovingPart bolt;
        private MovingPart chargingHandle;
        private CueState[] cues = new CueState[0];
        private string weaponId = string.Empty;
        private float reloadDuration;
        private float reloadStartGameTime;
        private double lastExternalDspTime;
        private bool hasExternalProgress;
        private bool reloadActive;

        public bool HasDedicatedAudio { get; private set; }
        public bool HasMagazineMotion => magazine.IsValid;
        public bool HasBoltMotion => bolt.IsValid;
        public bool HasChargingHandleMotion => chargingHandle.IsValid;
        public int CueCount => cues != null ? cues.Length : 0;
        public string BoundWeaponId => weaponId;
        public float MagazineTravelMeters => WorldTravel(magazine);
        public float BoltTravelMeters => WorldTravel(bolt);
        public float ChargingHandleTravelMeters => WorldTravel(chargingHandle);

        private static float WorldTravel(MovingPart part)
        {
            if (!part.IsValid || !part.Transform.parent) return 0f;
            return part.Transform.parent.TransformVector(
                part.LocalAxis * part.TravelLocalUnits).magnitude;
        }

        public void Configure(Transform root, string stableWeaponId)
        {
            string id = stableWeaponId ?? string.Empty;
            if (weaponRoot == root && string.Equals(weaponId, id, StringComparison.Ordinal) &&
                (cues.Length > 0 || !string.IsNullOrEmpty(id)))
                return;

            CancelAndReset();
            weaponRoot = root;
            weaponId = id;
            magazine = default;
            bolt = default;
            chargingHandle = default;
            muzzle = null;
            HasDedicatedAudio = false;

            if (!weaponRoot || string.IsNullOrWhiteSpace(weaponId))
                return;

            Transform[] nodes = weaponRoot.GetComponentsInChildren<Transform>(true);
            muzzle = FindExact(nodes, "muzzle", "barrelend", "barreltip");

            // Names match the independent mesh nodes in the imported weapon catalog.
            // Breach12 intentionally has no detachable-magazine node.
            Transform magNode = FindExact(nodes, "magazine", "mag");
            Transform boltNode = FindExact(nodes, "bolt", "boltcarrier", "slide");
            Transform handleNode = FindExact(nodes, "charginghandle", "charginghandlelever");

            magazine = BindPart(magNode, weaponRoot.TransformDirection(Vector3.down),
                0.018f, 0.052f, 0.28f);
            Vector3 muzzleDirection = muzzle
                ? (muzzle.position - weaponRoot.position).normalized
                : weaponRoot.forward;
            Vector3 rearward = -muzzleDirection;
            bolt = BindPart(boltNode, rearward, 0.008f, 0.031f, 0.22f);
            chargingHandle = BindPart(handleNode, rearward, 0.006f, 0.022f, 0.20f);

            BuildCueTimeline();
        }

        private static Transform FindExact(Transform[] nodes, params string[] aliases)
        {
            if (nodes == null || aliases == null) return null;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (!nodes[i]) continue;
                string name = Normalize(nodes[i].name);
                for (int j = 0; j < aliases.Length; j++)
                    if (name == aliases[j]) return nodes[i];
            }
            return null;
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            char[] chars = new char[value.Length];
            int count = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetterOrDigit(c))
                    chars[count++] = char.ToLowerInvariant(c);
            }
            return new string(chars, 0, count);
        }

        private static MovingPart BindPart(
            Transform node,
            Vector3 desiredWorldAxis,
            float minimumWorldTravel,
            float maximumWorldTravel,
            float boundsFraction)
        {
            if (!node || !node.parent) return default;

            Vector3 worldAxis = desiredWorldAxis.sqrMagnitude > 0.000001f
                ? desiredWorldAxis.normalized
                : Vector3.down;
            Vector3 localRaw = node.parent.InverseTransformVector(worldAxis);
            if (localRaw.sqrMagnitude < 0.000001f) return default;
            Vector3 localAxis = localRaw.normalized;
            float worldUnitsPerLocalUnit = node.parent.TransformVector(localAxis).magnitude;
            if (worldUnitsPerLocalUnit < 0.0001f) return default;

            float projectedBounds = ProjectedRendererSize(node, worldAxis);
            if (projectedBounds <= 0.0001f) return default;

            float worldTravel = Mathf.Clamp(
                projectedBounds * boundsFraction,
                minimumWorldTravel,
                maximumWorldTravel);

            return new MovingPart
            {
                Transform = node,
                RestLocalPosition = node.localPosition,
                LocalAxis = localAxis,
                TravelLocalUnits = worldTravel / worldUnitsPerLocalUnit
            };
        }

        private static float ProjectedRendererSize(Transform node, Vector3 worldAxis)
        {
            Renderer[] renderers = node.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0) return 0f;

            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                if (renderers[i]) combined.Encapsulate(renderers[i].bounds);

            Vector3 axis = new Vector3(
                Mathf.Abs(worldAxis.x),
                Mathf.Abs(worldAxis.y),
                Mathf.Abs(worldAxis.z));
            return 2f * Vector3.Dot(combined.extents, axis);
        }

        private void BuildCueTimeline()
        {
            List<CueState> built = new List<CueState>(5);

            // Emit magazine operations only when the imported model has that real node.
            // The current Breach12 mesh has no removable-magazine mesh, so these are omitted.
            if (magazine.IsValid)
            {
                AddCue(built, WeaponMechanicCue.MagazineLatch, 0.105f);
                AddCue(built, WeaponMechanicCue.MagazineRemove, 0.235f);
                AddCue(built, WeaponMechanicCue.MagazineSeat, 0.655f);
            }

            if (bolt.IsValid)
            {
                AddCue(built, WeaponMechanicCue.BoltRear, 0.815f);
                AddCue(built, WeaponMechanicCue.BoltReturn, 0.925f);
            }

            cues = built.ToArray();
            HasDedicatedAudio = cues.Length > 0;
        }

        private void AddCue(List<CueState> destination, WeaponMechanicCue kind, float phase)
        {
            AudioClip clip = WeaponMechanicsAudioBank.GetClip(weaponId, kind);
            if (!clip) return;
            destination.Add(new CueState
            {
                Kind = kind,
                Phase = Mathf.Clamp01(phase),
                Clip = clip,
                TargetDspTime = 0d,
                Scheduled = false
            });
        }

        public void BeginReload(float durationSeconds, float gameTime, double dspTime)
        {
            CancelPendingVoices();
            reloadDuration = Mathf.Max(0.01f, durationSeconds);
            reloadStartGameTime = gameTime;
            lastExternalDspTime = 0d;
            hasExternalProgress = false;
            reloadActive = true;
            for (int i = 0; i < cues.Length; i++)
            {
                cues[i].Voice = null;
                cues[i].TargetDspTime = 0d;
                cues[i].RetryAfterDspTime = 0d;
                cues[i].Scheduled = false;
            }
            ApplyPhase(0f);
        }

        public void ReportAnimationProgress(float normalizedPhase, float phaseRate, double dspTime)
        {
            if (!reloadActive || !IsFinite(normalizedPhase) || !IsFinite(phaseRate) ||
                !IsFinite(dspTime) || phaseRate <= 0.0001f)
                return;

            hasExternalProgress = true;
            lastExternalDspTime = dspTime;
            Advance(normalizedPhase, phaseRate, dspTime);
        }

        public void UpdateFallback(float gameTime, double dspTime)
        {
            if (!reloadActive || !IsFinite(gameTime) || !IsFinite(dspTime)) return;
            if (hasExternalProgress &&
                dspTime - lastExternalDspTime <= ExternalProgressTimeoutSeconds)
                return;

            float phase = Mathf.Clamp01((gameTime - reloadStartGameTime) / reloadDuration);
            Advance(phase, 1f / reloadDuration, dspTime);
        }

        private void Advance(float phase, float phaseRate, double dspTime)
        {
            float normalized = Mathf.Clamp01(phase);
            ApplyPhase(normalized);
            ScheduleCueEvents(normalized, phaseRate, dspTime);
        }

        private void ApplyPhase(float phase)
        {
            float magOffset = WeaponMechanicsTimelineMath.MagazineOffset(phase);
            float boltOffset = WeaponMechanicsTimelineMath.BoltOffset(phase);
            ApplyPart(magazine, magOffset);
            ApplyPart(bolt, boltOffset);
            ApplyPart(chargingHandle, boltOffset);
        }

        private static void ApplyPart(MovingPart part, float normalizedOffset)
        {
            if (!part.IsValid) return;
            part.Transform.localPosition = part.RestLocalPosition +
                part.LocalAxis * (part.TravelLocalUnits * Mathf.Clamp01(normalizedOffset));
        }

        private void ScheduleCueEvents(float phase, float phaseRate, double dspTime)
        {
            if (cues.Length == 0) return;

            double leadSeconds = NaisTemporalAudioScheduler.MinimumLeadSeconds;
            for (int i = 0; i < cues.Length; i++)
            {
                CueState cue = cues[i];
                if (!cue.Scheduled && dspTime < cue.RetryAfterDspTime)
                {
                    cues[i] = cue;
                    continue;
                }

                double predicted = phase >= cue.Phase
                    ? dspTime
                    : dspTime + (cue.Phase - phase) / Math.Max(0.0001f, phaseRate);

                if (cue.Scheduled)
                {
                    bool canReplan = cue.Voice && !cue.Voice.isPlaying &&
                        dspTime < cue.TargetDspTime - leadSeconds;
                    if (canReplan && Math.Abs(predicted - cue.TargetDspTime) >
                        ScheduleReplanToleranceSeconds)
                    {
                        NaisTemporalAudioScheduler.Cancel(cue.Voice, cue.Clip, weaponRoot);
                        NaisAudioTelemetry.RecordWeaponMechanicCueReplanned();
                        cue.Voice = null;
                        cue.RetryAfterDspTime = 0d;
                        cue.Scheduled = false;
                    }
                    else
                    {
                        cues[i] = cue;
                        continue;
                    }
                }

                // Submit before the marker whenever a full DSP lead is available.
                // A late animation frame is still moved to the scheduler's safe lead.
                if (phase < cue.Phase &&
                    predicted - dspTime > MaximumScheduleLookaheadSeconds)
                {
                    cues[i] = cue;
                    continue;
                }

                AudioSource voice = NaisTemporalAudioScheduler.ScheduleClip3D(
                    cue.Clip,
                    weaponRoot ? weaponRoot.position : transform.position,
                    AudioBusId.PLAYER_FOLEY,
                    CueVolume(cue.Kind),
                    0.20f,
                    11.5f,
                    AudioSoundProfile.Interaction,
                    weaponRoot,
                    1f,
                    predicted);

                if (voice)
                {
                    NaisAudioTelemetry.RecordWeaponMechanicCueScheduled();
                    double safeTargetDspTime = Math.Max(predicted, dspTime + leadSeconds);
                    double markerOvershootSeconds = phase >= cue.Phase
                        ? (phase - cue.Phase) / Math.Max(0.0001f, phaseRate)
                        : 0d;
                    double schedulingShiftSeconds = Math.Max(0d, safeTargetDspTime - predicted);
                    double totalAudioDelaySeconds = markerOvershootSeconds + schedulingShiftSeconds;
                    if (totalAudioDelaySeconds > 0.0005d)
                        NaisAudioTelemetry.RecordWeaponMechanicCueLate(totalAudioDelaySeconds);
                    cue.Voice = voice;
                    cue.TargetDspTime = safeTargetDspTime;
                    cue.RetryAfterDspTime = 0d;
                    cue.Scheduled = true;
                }
                else
                {
                    NaisAudioTelemetry.RecordWeaponMechanicCueScheduleRejected();
                    cue.RetryAfterDspTime = dspTime + Math.Max(0.025d, leadSeconds);
                }
                cues[i] = cue;
            }
        }

        private static float CueVolume(WeaponMechanicCue cue)
        {
            switch (cue)
            {
                case WeaponMechanicCue.MagazineRemove: return 0.58f;
                case WeaponMechanicCue.MagazineSeat: return 0.72f;
                case WeaponMechanicCue.BoltRear: return 0.62f;
                case WeaponMechanicCue.BoltReturn: return 0.78f;
                default: return 0.55f;
            }
        }

        public void CompleteReload()
        {
            if (!reloadActive) return;
            CancelFutureVoices();
            reloadActive = false;
            hasExternalProgress = false;
            ApplyRestPose();
        }

        public void CancelAndReset()
        {
            CancelPendingVoices();
            reloadActive = false;
            hasExternalProgress = false;
            reloadDuration = 0f;
            ApplyRestPose();
        }

        private void CancelFutureVoices()
        {
            double now = AudioSettings.dspTime;
            for (int i = 0; i < cues.Length; i++)
            {
                CueState cue = cues[i];
                if (cue.Voice && cue.Clip && !cue.Voice.isPlaying &&
                    cue.TargetDspTime > now)
                    NaisTemporalAudioScheduler.Cancel(cue.Voice, cue.Clip, weaponRoot);
                cue.Voice = null;
                cue.Scheduled = false;
                cue.TargetDspTime = 0d;
                cue.RetryAfterDspTime = 0d;
                cues[i] = cue;
            }
        }

        private void CancelPendingVoices()
        {
            for (int i = 0; i < cues.Length; i++)
            {
                CueState cue = cues[i];
                if (cue.Voice && cue.Clip)
                    NaisTemporalAudioScheduler.Cancel(cue.Voice, cue.Clip, weaponRoot);
                cue.Voice = null;
                cue.Scheduled = false;
                cue.TargetDspTime = 0d;
                cue.RetryAfterDspTime = 0d;
                cues[i] = cue;
            }
        }

        private void ApplyRestPose()
        {
            if (magazine.IsValid) magazine.Transform.localPosition = magazine.RestLocalPosition;
            if (bolt.IsValid) bolt.Transform.localPosition = bolt.RestLocalPosition;
            if (chargingHandle.IsValid)
                chargingHandle.Transform.localPosition = chargingHandle.RestLocalPosition;
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool IsFinite(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value);

        private void OnDisable()
        {
            CancelAndReset();
        }

        private void OnDestroy()
        {
            CancelAndReset();
        }
    }

    public static class WeaponMechanicsTimelineMath
    {
        public static float SmoothStep01(float value)
        {
            float t = Mathf.Clamp01(value);
            return t * t * (3f - 2f * t);
        }

        public static float MagazineOffset(float phase)
        {
            float p = Mathf.Clamp01(phase);
            if (p < 0.13f) return 0f;
            if (p < 0.25f) return SmoothStep01((p - 0.13f) / 0.12f);
            if (p < 0.58f) return 1f;
            if (p < 0.70f) return 1f - SmoothStep01((p - 0.58f) / 0.12f);
            return 0f;
        }

        public static float BoltOffset(float phase)
        {
            float p = Mathf.Clamp01(phase);
            if (p < 0.78f) return 0f;
            if (p < 0.855f) return SmoothStep01((p - 0.78f) / 0.075f);
            if (p < 0.88f) return 1f;
            if (p < 0.95f) return 1f - SmoothStep01((p - 0.88f) / 0.07f);
            return 0f;
        }
    }

    public enum WeaponMechanicCue
    {
        MagazineLatch,
        MagazineRemove,
        MagazineSeat,
        BoltRear,
        BoltReturn
    }

    public static class WeaponMechanicsAudioBank
    {
        private static readonly Dictionary<string, AudioClip> Cache =
            new Dictionary<string, AudioClip>(StringComparer.Ordinal);

        public static AudioClip GetClip(string weaponId, WeaponMechanicCue cue)
        {
            if (string.IsNullOrWhiteSpace(weaponId)) return null;
            int sampleRate = Mathf.Clamp(AudioSettings.outputSampleRate, 22050, 96000);
            string key = weaponId + "_" + cue + "_" + sampleRate;
            if (Cache.TryGetValue(key, out AudioClip cached) && cached) return cached;

            AudioClip generated = Generate(weaponId, cue, sampleRate);
            if (generated) Cache[key] = generated;
            return generated;
        }

        private static AudioClip Generate(string weaponId, WeaponMechanicCue cue, int sampleRate)
        {
            float duration = Duration(cue);
            int sampleCount = Mathf.Max(64, Mathf.CeilToInt(duration * sampleRate));
            float[] samples = new float[sampleCount];
            uint random = StableSeed(weaponId + ":" + cue);
            float baseHz = WeaponResonance(weaponId);
            float eventOffset = cue switch
            {
                WeaponMechanicCue.MagazineLatch => 430f,
                WeaponMechanicCue.MagazineRemove => 120f,
                WeaponMechanicCue.MagazineSeat => 260f,
                WeaponMechanicCue.BoltRear => 570f,
                WeaponMechanicCue.BoltReturn => 760f,
                _ => 0f
            };

            float f1 = Mathf.Clamp(baseHz + eventOffset, 110f, sampleRate * 0.20f);
            float f2 = Mathf.Min(sampleRate * 0.22f, f1 * 1.57f);
            float f3 = Mathf.Min(sampleRate * 0.24f, f1 * 2.31f);
            float tau1 = cue == WeaponMechanicCue.MagazineRemove ? 0.052f : 0.031f;
            float tau2 = cue == WeaponMechanicCue.MagazineSeat ? 0.026f : 0.019f;
            float tau3 = 0.012f;
            float noiseAlpha = Mathf.Clamp01(1f - Mathf.Exp(-2f * Mathf.PI * 4200f / sampleRate));
            float lowNoise = 0f;
            float previousInput = 0f;
            float previousOutput = 0f;
            const float dcPole = 0.995f;
            float peak = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                float noise = NextNoise(ref random);
                lowNoise += noiseAlpha * (noise - lowNoise);
                float highNoise = noise - lowNoise;

                float modal =
                    0.34f * Mathf.Sin(2f * Mathf.PI * f1 * t) * Mathf.Exp(-t / tau1) +
                    0.20f * Mathf.Sin(2f * Mathf.PI * f2 * t + 0.31f) * Mathf.Exp(-t / tau2) +
                    0.10f * Mathf.Sin(2f * Mathf.PI * f3 * t + 0.77f) * Mathf.Exp(-t / tau3);

                float friction = cue == WeaponMechanicCue.MagazineRemove
                    ? highNoise * 0.18f * Mathf.Exp(-t / 0.075f)
                    : cue == WeaponMechanicCue.MagazineSeat
                        ? (lowNoise * 0.12f + highNoise * 0.10f) * Mathf.Exp(-t / 0.045f)
                        : highNoise * 0.08f * Mathf.Exp(-t / 0.018f);

                float contact = ContactEnvelope(t, cue) *
                    (0.62f * NextNoise(ref random) +
                     0.38f * Mathf.Sin(2f * Mathf.PI * (f1 * 1.18f) * t));

                float attack = Mathf.Clamp01(t / 0.00055f);
                float tail = Mathf.Clamp01((duration - t) / 0.008f);
                float signal = (modal + friction + contact) * attack * tail;

                float output = signal - previousInput + dcPole * previousOutput;
                previousInput = signal;
                previousOutput = output;
                samples[i] = output;
                peak = Mathf.Max(peak, Mathf.Abs(output));
            }

            float normalization = peak > 0.00001f ? 0.70f / peak : 1f;
            for (int i = 0; i < samples.Length; i++)
                samples[i] = Mathf.Clamp(samples[i] * normalization, -0.70f, 0.70f);

            AudioClip clip = AudioClip.Create(
                "DE_Wpn_" + weaponId + "_" + cue,
                sampleCount,
                1,
                sampleRate,
                false);

            if (!clip || !clip.SetData(samples, 0))
            {
                if (clip) UnityEngine.Object.Destroy(clip);
                return null;
            }
            return clip;
        }

        private static float ContactEnvelope(float time, WeaponMechanicCue cue)
        {
            float first = Mathf.Exp(-Mathf.Pow((time - 0.0015f) / 0.0012f, 2f));
            switch (cue)
            {
                case WeaponMechanicCue.MagazineLatch:
                    return first;
                case WeaponMechanicCue.MagazineRemove:
                    return 0.34f * first +
                        0.65f * Mathf.Exp(-Mathf.Pow((time - 0.048f) / 0.0045f, 2f));
                case WeaponMechanicCue.MagazineSeat:
                    return 0.50f * first +
                        0.78f * Mathf.Exp(-Mathf.Pow((time - 0.033f) / 0.0028f, 2f));
                case WeaponMechanicCue.BoltRear:
                    return 0.75f * first +
                        0.30f * Mathf.Exp(-Mathf.Pow((time - 0.052f) / 0.003f, 2f));
                case WeaponMechanicCue.BoltReturn:
                    return first;
                default:
                    return first;
            }
        }

        private static float Duration(WeaponMechanicCue cue)
        {
            switch (cue)
            {
                case WeaponMechanicCue.MagazineRemove: return 0.155f;
                case WeaponMechanicCue.MagazineSeat: return 0.112f;
                case WeaponMechanicCue.BoltRear: return 0.128f;
                case WeaponMechanicCue.BoltReturn: return 0.092f;
                default: return 0.078f;
            }
        }

        private static float WeaponResonance(string weaponId)
        {
            switch (weaponId)
            {
                case "K9": return 690f;
                case "AR4": return 540f;
                case "SentinelAR": return 625f;
                case "ViperSMG": return 505f;
                case "Breach12": return 410f;
                case "Longwatch": return 585f;
                default: return 560f;
            }
        }

        private static uint StableSeed(string value)
        {
            uint hash = 2166136261u;
            for (int i = 0; i < value.Length; i++)
            {
                hash ^= value[i];
                hash *= 16777619u;
            }
            return hash == 0u ? 0x9E3779B9u : hash;
        }

        private static float NextNoise(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state / 2147483648f) - 1f;
        }
    }
}
