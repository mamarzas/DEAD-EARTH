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
        private const float FireBoltSpringAngularFrequencyRadiansPerSecond = 70f;
        private const int FireCueVoiceSlots = 12;
        private const double FireRearCueOffsetSeconds = 0.006d;
        private const double FireReturnCueOffsetSeconds = 0.038d;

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
        private bool chargingHandleFollowsBolt;
        private CueState[] cues = new CueState[0];
        private string weaponId = string.Empty;
        private float reloadDuration;
        private float reloadStartGameTime;
        private double lastExternalDspTime;
        private bool hasExternalProgress;
        private bool reloadActive;
        private float fireBoltOffset;
        private float fireBoltVelocity;
        private readonly AudioSource[] fireCueVoices = new AudioSource[FireCueVoiceSlots];
        private readonly AudioClip[] fireCueClips = new AudioClip[FireCueVoiceSlots];
        private readonly double[] fireCueReleaseDspTimes = new double[FireCueVoiceSlots];
        private int fireCueCursor;

        public bool HasDedicatedAudio { get; private set; }
        public bool HasFireCueAudio { get; private set; }
        public bool HasMagazineMotion => magazine.IsValid;
        public bool HasBoltMotion => bolt.IsValid;
        public bool HasChargingHandleMotion => chargingHandle.IsValid || chargingHandleFollowsBolt;
        public bool ChargingHandleFollowsBolt => chargingHandleFollowsBolt;
        public bool HasCompleteReloadSequence =>
            HasMagazineMotion && HasBoltMotion && cues != null && cues.Length == 5;
        public int CueCount => cues != null ? cues.Length : 0;
        public string BoundWeaponId => weaponId;
        public float MagazineTravelMeters => WorldTravel(magazine);
        public float BoltTravelMeters => WorldTravel(bolt);
        public float ChargingHandleTravelMeters => chargingHandle.IsValid
            ? WorldTravel(chargingHandle)
            : chargingHandleFollowsBolt ? WorldTravel(bolt) : 0f;
        public float FireBoltOffset => fireBoltOffset;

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
            chargingHandleFollowsBolt = false;
            muzzle = null;
            HasDedicatedAudio = false;
            HasFireCueAudio = false;

            if (!weaponRoot || string.IsNullOrWhiteSpace(weaponId))
                return;

            Transform[] nodes = weaponRoot.GetComponentsInChildren<Transform>(true);
            muzzle = FindExact(nodes, "muzzle", "barrelend", "barreltip");

            // Names match the independent mesh nodes in the imported weapon catalog.
            // Breach12 intentionally has no detachable-magazine node.
            Transform magNode = FindExact(nodes, "magazine", "mag");
            Transform boltNode = FindExact(nodes, "bolt", "boltcarrier", "slide");
            Transform handleNode = FindExact(nodes, "charginghandle", "charginghandlelever");

            // Some GLB authoring hierarchies attach the handle to the bolt (or the bolt
            // to the handle). In either case animate the parent assembly once; never apply
            // the same translation independently to an ancestor and its child.
            if (boltNode && handleNode)
            {
                if (handleNode.IsChildOf(boltNode))
                    chargingHandleFollowsBolt = true;
                else if (boltNode.IsChildOf(handleNode))
                {
                    boltNode = handleNode;
                    chargingHandleFollowsBolt = true;
                }
            }

            magazine = BindPart(magNode, weaponRoot.TransformDirection(Vector3.down),
                0.018f, 0.052f, 0.28f);
            Vector3 muzzleDirection = muzzle
                ? (muzzle.position - weaponRoot.position).normalized
                : weaponRoot.forward;
            Vector3 rearward = -muzzleDirection;
            bolt = BindPart(boltNode, rearward, 0.008f, 0.031f, 0.22f);
            chargingHandle = chargingHandleFollowsBolt
                ? default
                : BindPart(handleNode, rearward, 0.006f, 0.022f, 0.20f);

            BuildCueTimeline();
            HasFireCueAudio = bolt.IsValid &&
                WeaponMechanicsAudioBank.WarmFiringCues(weaponId);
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

            float minimum = float.PositiveInfinity;
            float maximum = float.NegativeInfinity;
            Vector3 axis = worldAxis.sqrMagnitude > 0.000001f
                ? worldAxis.normalized
                : Vector3.down;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (!renderer) continue;

                Bounds localBounds;
                bool hasMeshBounds = false;
                if (renderer is SkinnedMeshRenderer skinned)
                {
                    localBounds = skinned.localBounds;
                    hasMeshBounds = true;
                }
                else
                {
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (filter && filter.sharedMesh)
                    {
                        localBounds = filter.sharedMesh.bounds;
                        hasMeshBounds = true;
                    }
                    else
                    {
                        localBounds = renderer.bounds;
                    }
                }

                // Project the eight transformed mesh-local AABB corners onto the motion
                // axis. This avoids the additional overestimate introduced by projecting a
                // world-axis-aligned Renderer.bounds box for a rotated weapon.
                for (int cornerIndex = 0; cornerIndex < 8; cornerIndex++)
                {
                    Vector3 corner;
                    if (hasMeshBounds)
                    {
                        corner = new Vector3(
                            (cornerIndex & 1) == 0 ? localBounds.min.x : localBounds.max.x,
                            (cornerIndex & 2) == 0 ? localBounds.min.y : localBounds.max.y,
                            (cornerIndex & 4) == 0 ? localBounds.min.z : localBounds.max.z);
                        corner = renderer.transform.TransformPoint(corner);
                    }
                    else
                    {
                        corner = new Vector3(
                            (cornerIndex & 1) == 0 ? localBounds.min.x : localBounds.max.x,
                            (cornerIndex & 2) == 0 ? localBounds.min.y : localBounds.max.y,
                            (cornerIndex & 4) == 0 ? localBounds.min.z : localBounds.max.z);
                    }

                    float projection = Vector3.Dot(corner, axis);
                    minimum = Mathf.Min(minimum, projection);
                    maximum = Mathf.Max(maximum, projection);
                }
            }

            return minimum <= maximum ? Mathf.Max(0f, maximum - minimum) : 0f;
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
            fireBoltOffset = 0f;
            fireBoltVelocity = 0f;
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

        /// <summary>
        /// Applies one spring-driven firing impulse to the real bolt/slide assembly and
        /// schedules the two short mechanical transients on the shared NAIS DSP clock.
        /// Reload remains the sole owner while its normalized timeline is active.
        /// </summary>
        public void TriggerShotMotionImpulse()
        {
            if (reloadActive || !bolt.IsValid)
                return;
            fireBoltVelocity = Mathf.Clamp(fireBoltVelocity + 105f, -120f, 180f);
        }

        public void TriggerShotMechanics(double dspTime)
        {
            if (reloadActive || !bolt.IsValid || !IsFinite(dspTime))
                return;

            TriggerShotMotionImpulse();
            ScheduleFireCue(WeaponMechanicCue.BoltFireRear, FireRearCueOffsetSeconds, dspTime);
            ScheduleFireCue(WeaponMechanicCue.BoltFireReturn, FireReturnCueOffsetSeconds, dspTime);
        }

        public void UpdateMechanicsMotion(float deltaTime)
        {
            if (reloadActive || !bolt.IsValid || !IsFinite(deltaTime) || deltaTime <= 0f)
                return;

            WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
                fireBoltOffset, fireBoltVelocity, 0f, deltaTime,
                FireBoltSpringAngularFrequencyRadiansPerSecond, out fireBoltOffset, out fireBoltVelocity);
            fireBoltOffset = Mathf.Clamp01(fireBoltOffset);
            if (fireBoltOffset <= 0.00001f && fireBoltVelocity < 0f)
            {
                fireBoltOffset = 0f;
                fireBoltVelocity = 0f;
            }

            ApplyPart(bolt, fireBoltOffset);
            ApplyPart(chargingHandle, fireBoltOffset);
        }

        private void ScheduleFireCue(
            WeaponMechanicCue kind,
            double offsetSeconds,
            double sourceDspTime)
        {
            if (!HasFireCueAudio)
            {
                NaisAudioTelemetry.RecordWeaponMechanicCueScheduleRejected();
                return;
            }

            AudioClip clip = WeaponMechanicsAudioBank.GetClip(weaponId, kind);
            if (!clip)
            {
                NaisAudioTelemetry.RecordWeaponMechanicCueScheduleRejected();
                return;
            }

            double now = AudioSettings.dspTime;
            double lead = NaisTemporalAudioScheduler.MinimumLeadSeconds;
            double requested = Math.Max(sourceDspTime, now) + offsetSeconds;
            // Shift the event origin to a safe DSP base before applying each cue offset.
            // Applying the lead after the offset would collapse rear/return markers
            // together on devices whose buffer lead exceeds the earlier marker offset.
            double target = WeaponMechanicsTimelineMath.FireCueDspTime(
                sourceDspTime, now, lead, offsetSeconds);
            if (!IsFinite(target))
            {
                NaisAudioTelemetry.RecordWeaponMechanicCueScheduleRejected();
                return;
            }
            int slot = -1;

            for (int attempt = 0; attempt < FireCueVoiceSlots; attempt++)
            {
                int index = (fireCueCursor + attempt) % FireCueVoiceSlots;
                if (fireCueVoices[index] && now < fireCueReleaseDspTimes[index])
                    continue;
                slot = index;
                break;
            }

            if (slot < 0)
            {
                NaisAudioTelemetry.RecordWeaponMechanicCueScheduleRejected();
                return;
            }

            AudioSource voice = NaisTemporalAudioScheduler.ScheduleClip3D(
                clip,
                muzzle ? muzzle.position : weaponRoot ? weaponRoot.position : transform.position,
                AudioBusId.PLAYER_FOLEY,
                kind == WeaponMechanicCue.BoltFireRear ? 0.36f : 0.42f,
                0.28f,
                14f,
                AudioSoundProfile.Interaction,
                weaponRoot,
                1f,
                target);

            if (!voice)
            {
                NaisAudioTelemetry.RecordWeaponMechanicCueScheduleRejected();
                return;
            }

            fireCueVoices[slot] = voice;
            fireCueClips[slot] = clip;
            fireCueReleaseDspTimes[slot] = target + clip.length + 0.025d;
            fireCueCursor = (slot + 1) % FireCueVoiceSlots;
            NaisAudioTelemetry.RecordWeaponMechanicCueScheduled();
            if (target > requested + 0.0005d)
                NaisAudioTelemetry.RecordWeaponMechanicCueLate(target - requested);
        }

        private void CancelPendingFireCues()
        {
            double now = AudioSettings.dspTime;
            for (int i = 0; i < FireCueVoiceSlots; i++)
            {
                if (fireCueVoices[i] && fireCueClips[i] &&
                    now < fireCueReleaseDspTimes[i])
                    NaisTemporalAudioScheduler.Cancel(
                        fireCueVoices[i], fireCueClips[i], weaponRoot);
                fireCueVoices[i] = null;
                fireCueClips[i] = null;
                fireCueReleaseDspTimes[i] = 0d;
            }
            fireCueCursor = 0;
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
                case WeaponMechanicCue.BoltFireRear: return 0.36f;
                case WeaponMechanicCue.BoltFireReturn: return 0.43f;
                default: return 0.55f;
            }
        }

        public void CompleteReload()
        {
            if (!reloadActive) return;

            // At a normal completion all mechanical markers have crossed. Preserve cues
            // already reserved on the DSP clock; submit only genuinely missed/rejected
            // markers rather than cancelling valid voices that are still inside the DSP lead.
            ScheduleMissedCuesAtCompletion(AudioSettings.dspTime);
            reloadActive = false;
            hasExternalProgress = false;
            ApplyRestPose();
        }

        private void ScheduleMissedCuesAtCompletion(double dspTime)
        {
            double leadSeconds = NaisTemporalAudioScheduler.MinimumLeadSeconds;
            double targetDspTime = dspTime + leadSeconds;
            for (int i = 0; i < cues.Length; i++)
            {
                CueState cue = cues[i];
                if (cue.Scheduled || cue.Voice || !cue.Clip)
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
                    dspTime);

                if (voice)
                {
                    NaisAudioTelemetry.RecordWeaponMechanicCueScheduled();
                    NaisAudioTelemetry.RecordWeaponMechanicCueLate(
                        Math.Max(0d, targetDspTime - dspTime));
                    cue.Voice = voice;
                    cue.TargetDspTime = targetDspTime;
                    cue.RetryAfterDspTime = 0d;
                    cue.Scheduled = true;
                }
                else
                {
                    NaisAudioTelemetry.RecordWeaponMechanicCueScheduleRejected();
                }

                cues[i] = cue;
            }
        }

        public void CancelAndReset()
        {
            CancelPendingVoices();
            CancelPendingFireCues();
            fireBoltOffset = 0f;
            fireBoltVelocity = 0f;
            reloadActive = false;
            hasExternalProgress = false;
            reloadDuration = 0f;
            ApplyRestPose();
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

}
