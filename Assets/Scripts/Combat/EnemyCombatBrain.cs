using UnityEngine;
using UnityEngine.AI;
using DeadEarth.Characters;
using DeadEarth.Audio;
using DeadEarth.Input;
using DeadEarth.Settings;
using DeadEarth.World;

namespace DeadEarth.Combat
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(HealthComponent))]
    public sealed class EnemyCombatBrain : MonoBehaviour
    {
        private enum BrainState { Patrol, Suspicious, Investigate, Search, Engage, Dead }

        [Header("Target & patrol")]
        [SerializeField] private Transform target;
        [SerializeField] private Transform[] patrolPoints;

        [Header("Evidence-based perception")]
        [SerializeField, Min(1f)] private float sightRange = 24f;
        [SerializeField, Range(10f, 180f)] private float fieldOfView = 104f;
        [SerializeField, Min(0.1f)] private float memorySeconds = 10f;
        [SerializeField, Min(0.25f)] private float detectionBuildSeconds = 1.05f;
        [SerializeField, Min(0.25f)] private float suspicionDecaySeconds = 2.2f;
        [SerializeField] private float eyeHeight = 1.55f;
        [SerializeField] private LayerMask lineOfSightMask = ~0;
        [SerializeField] private LayerMask audioOcclusionMask = Physics.DefaultRaycastLayers;

        [Header("Combat pacing")]
        [SerializeField, Min(1f)] private float attackRange = 19f;
        [SerializeField, Min(0.1f)] private float attackInterval = 1.25f;
        [SerializeField, Min(0f)] private float shotWindup = 0.48f;
        [SerializeField, Min(1f)] private float damage = 9f;
        [SerializeField, Range(0f, 12f)] private float shotSpreadDegrees = 2.2f;
        [SerializeField, Min(0.1f)] private float repathInterval = 0.35f;
        [SerializeField, Min(1f)] private float idealCombatRange = 11.5f;

        [Header("Investigation")]
        [SerializeField, Range(1, 8)] private int searchPointCount = 4;
        [SerializeField, Min(0.5f)] private float searchRadius = 5.5f;
        [SerializeField, Min(0.5f)] private float searchDuration = 7f;

        [Header("Tactical movement")]
        [SerializeField, Min(0.2f)] private float tacticalThinkInterval = 0.9f;
        [SerializeField, Range(8, 16)] private int coverSampleCount = 12;
        [SerializeField, Min(1f)] private float coverSearchRadius = 6f;
        [SerializeField, Min(2f)] private float flankSearchRadius = 9.5f;
        [SerializeField, Min(0.5f)] private float stuckTimeout = 2.1f;

        [Header("Enemy durability")]
        [SerializeField, Range(1f, 3f)] private float healthMultiplier = 1.6f;

        [Header("Weapon feedback")]
        [SerializeField] private Transform muzzle;
        [SerializeField] private ParticleSystem muzzleFlash;
        [SerializeField] private ParticleSystem attackChargeEffect;
        [SerializeField] private AudioSource chargeAudio;
        [SerializeField] private AudioSource shotAudio;
        private CharacterAudioEmitter audioEmitter;
        private AudioSource routedChargeVoice;
        private AudioClip routedChargeClip;
        [SerializeField] private LineRenderer tracer;
        [SerializeField, Min(0.01f)] private float tracerDuration = 0.05f;

        private readonly RaycastHit[] perceptionHits = new RaycastHit[48];
        private readonly NavMeshPath tacticalPath = new NavMeshPath();

        private NavMeshAgent agent;
        private HealthComponent health;
        private EnemySquadCoordinator squad;
        private BrainState state;
        private EnemySquadRole role = EnemySquadRole.Anchor;
        private EnemyTacticalAction activeAction = EnemyTacticalAction.HoldAndFire;
        private bool isHeavy;
        private bool coverMode, peeking, coverMoveTargetIsPeek;
        private Vector3 coverPosition, coverPeekPosition;
        private float nextCoverPeekAt, coverPeekEndAt;
        private EnemyCharacterProfile characterProfile;
        private float hearingMultiplier = 1f;
        private float communicationInterval = 1.25f;
        private float nextMemoryPruneAt;
        private float suppressedUntil;
        private bool routinePaused;
        private float routinePauseUntil;
        [SerializeField] private bool perceptionEnabled = true;
        private float nextRoutineLodUpdateAt;
        private readonly EnemyAgentMemory agentMemory = new EnemyAgentMemory();
        private readonly EnemyBeliefState beliefState = new EnemyBeliefState();
        private readonly EnemyPlayerPatternMemory playerPatternMemory = new EnemyPlayerPatternMemory();
        private readonly EnemyCausalMemory causalMemory = new EnemyCausalMemory();
        private bool hasEvidenceMemory;
        private float configuredAgentSpeed = 1.72f;
        private float legInjuryUntil;
        private float armInjuryUntil;

        private int patrolIndex;
        private int searchPointIndex;
        private float nextAttack;
        private float nextRepath;
        private float nextPerceptionCheck;
        private float lastPerceptionAt;
        private float lastKnownAt;
        private float lastSquadReportAt;
        private float nextIntelCheck;
        private float windupEndsAt;
        private float tracerHideAt;
        private float searchStartedAt;
        private float nextTacticalDecision;
        private float lastDamagedAt = -100f;
        private float lastProgressAt;
        private float awareness;
        private float lastKnownConfidence;
        private float baseSightRange;
        private float baseFieldOfView;
        private float baseMemorySeconds;
        private float baseDetectionBuildSeconds;
        private float baseSuspicionDecaySeconds;
        private float baseAttackInterval;
        private float baseDamage;
        private float baseHealthMultiplier;
        private float baseHealthMaximum;
        private bool difficultyBaselineCaptured;
        private bool difficultyConfigured;
        private bool windingUp;
        private bool hasVisualContact;
        private bool hadVisualContact;
        private bool repathAttempted;
        private Vector3 lastKnownPosition;
        private Vector3 lastReportedPosition;
        private Vector3 lastDirectObservationPosition;
        private Vector3 estimatedTargetVelocity;
        private float lastDirectObservationAt = -1f;
        private Vector3 activeDestination;
        private Vector3 activeSearchDestination;
        private bool hasActiveSearchDestination;
        private Vector3 lastProgressPosition;

        public bool Telegraphing => windingUp;
        public bool Alerted => state == BrainState.Engage;
        public bool Searching => state == BrainState.Search;
        public bool Investigating => state == BrainState.Investigate;
        public bool InCover => coverMode;
        public bool Peeking => coverMode && peeking;
        public EnemyCharacterProfile CharacterProfile => characterProfile;
        public int MemoryRecordCount => agentMemory.Count;
        public float BeliefUncertaintyRadius95 => beliefState.UncertaintyRadius95;
        public float BeliefConfidence => beliefState.Confidence;
        public bool RoutinePaused => routinePaused && state == BrainState.Patrol;
        public bool PerceptionEnabled => perceptionEnabled;
        public bool Suppressed => Time.time < suppressedUntil;
        public bool Wounded => health && health.Normalized < 0.65f;
        public string RoutineAnimation
        {
            get
            {
                string style = characterProfile != null ? characterProfile.routineStyle : string.Empty;
                if (string.IsNullOrWhiteSpace(style)) return "Look";
                style = style.ToLowerInvariant();
                return style.Contains("radio") || style.Contains("listen") || style.Contains("track") ||
                       style.Contains("signal") || style.Contains("relay") || style.Contains("audit") ||
                       style.Contains("evidence") || style.Contains("support") || style.Contains("deep")
                    ? "Listen" : "Look";
            }
        }
        public bool Suspicious => state == BrainState.Suspicious;
        public bool MovingTactically => activeAction != EnemyTacticalAction.HoldAndFire &&
                                        agent && agent.hasPath && agent.remainingDistance > agent.stoppingDistance + 0.35f;
        public float Awareness => awareness;
        public float PlayerDistance => target ? Vector3.Distance(transform.position, target.position) : float.PositiveInfinity;
        public EnemySquadRole SquadRole => role;
        public float Pan => target
            ? Vector3.Dot(target.right, (transform.position - target.position).normalized)
            : 0f;
        public event System.Action<Vector3> Shot;

        private void OnEnable()
        {
            AcousticStimulusBus.Emitted += OnAcousticNoiseHeard;
            if (GameSettingsService.Instance)
                GameSettingsService.Instance.Changed += OnSettingsChanged;
            if (difficultyConfigured) ApplyDifficulty();

            // Re-entry into the active encounter must not accumulate disabled time as free detection.
            lastPerceptionAt = Time.time;
            nextPerceptionCheck = Time.time + 0.05f;
            hasVisualContact = false;
            hadVisualContact = false;
            lastDirectObservationAt = -1f;
            estimatedTargetVelocity = Vector3.zero;
            routinePaused = false;

            if (state == BrainState.Engage)
            {
                state = BrainState.Investigate;
                lastKnownConfidence = Mathf.Max(lastKnownConfidence, 0.35f);
            }

            if (agent && agent.enabled && agent.isOnNavMesh && state != BrainState.Dead)
            {
                agent.isStopped = false;
                if (state == BrainState.Patrol) SetPatrolDestination();
                else if (state == BrainState.Investigate) agent.SetDestination(lastKnownPosition);
                else if (state == BrainState.Search) SetSearchDestination();
            }
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<HealthComponent>();
            audioEmitter = CharacterAudioEmitter.Ensure(gameObject);
            baseHealthMaximum = health ? health.MaximumHealth : 100f;

            if (health)
            {
                health.SetMaximumHealth(baseHealthMaximum * Mathf.Max(1f, healthMultiplier));
                health.Damaged += OnDamaged;
                health.Died += OnDeath;
            }

            lastKnownPosition = transform.position;
            lastReportedPosition = transform.position;
            lastKnownAt = Time.time;
            lastPerceptionAt = Time.time;
            lastProgressPosition = transform.position;
            state = BrainState.Patrol;
            if (tracer) tracer.enabled = false;
        }

        private void OnSettingsChanged(GameSettingsData settings)
        {
            if (difficultyConfigured) ApplyDifficulty();
        }

        private void ApplyDifficulty()
        {
            if (!difficultyBaselineCaptured)
            {
                baseSightRange = sightRange;
                baseFieldOfView = fieldOfView;
                baseMemorySeconds = memorySeconds;
                baseDetectionBuildSeconds = detectionBuildSeconds;
                baseSuspicionDecaySeconds = suspicionDecaySeconds;
                baseAttackInterval = attackInterval;
                baseDamage = damage;
                baseHealthMultiplier = healthMultiplier;
                difficultyBaselineCaptured = true;
            }

            sightRange = baseSightRange;
            fieldOfView = baseFieldOfView;
            memorySeconds = baseMemorySeconds;
            detectionBuildSeconds = baseDetectionBuildSeconds;
            suspicionDecaySeconds = baseSuspicionDecaySeconds;
            attackInterval = baseAttackInterval;
            damage = baseDamage;
            healthMultiplier = baseHealthMultiplier;

            GameSettingsService service = GameSettingsService.Instance;
            if (service)
            {
                switch (service.Current.difficulty)
                {
                    case GameDifficulty.Story:
                        sightRange *= 0.84f;
                        fieldOfView = Mathf.Max(10f, fieldOfView - 10f);
                        memorySeconds *= 0.82f;
                        detectionBuildSeconds *= 1.28f;
                        suspicionDecaySeconds *= 0.82f;
                        attackInterval *= 1.22f;
                        damage *= 0.78f;
                        healthMultiplier *= 0.92f;
                        break;

                    case GameDifficulty.Tactical:
                        sightRange *= 1.10f;
                        fieldOfView = Mathf.Min(180f, fieldOfView + 8f);
                        memorySeconds *= 1.18f;
                        detectionBuildSeconds *= 0.82f;
                        suspicionDecaySeconds *= 1.18f;
                        attackInterval *= 0.90f;
                        damage *= 1.12f;
                        healthMultiplier *= 1.12f;
                        break;
                }
            }

            if (health && baseHealthMaximum > 0f)
                health.SetMaximumHealth(baseHealthMaximum * Mathf.Max(1f, healthMultiplier), false);
        }

        /// <summary>
        /// Toggles player perception without stopping the patrol simulation.
        /// Locked or distant patrols continue their authored routines, but cannot
        /// acquire the player, react to player noise, or consume squad intel until
        /// their encounter sector is activated.
        /// </summary>
        public void SetPerceptionEnabled(bool value)
        {
            if (perceptionEnabled == value) return;

            perceptionEnabled = value;
            nextRoutineLodUpdateAt = Time.time;
            lastPerceptionAt = Time.time;
            nextPerceptionCheck = Time.time + 0.11f;
            nextIntelCheck = Time.time + 0.22f;

            if (!value)
            {
                hasVisualContact = false;
                hadVisualContact = false;
                lastDirectObservationAt = -1f;
                estimatedTargetVelocity = Vector3.zero;

                // Leaving a perception sector must not erase evidence already
                // acquired. A suspicious or engaged guard transitions into a
                // memory-driven investigation; Search/Investigate finish naturally.
                if (state == BrainState.Suspicious || state == BrainState.Engage)
                {
                    if (hasEvidenceMemory || lastKnownConfidence > 0.05f)
                        SetInvestigatePoint(lastKnownPosition,
                            Mathf.Max(0.25f, CurrentMemoryConfidence()));
                    else
                        ReturnToPatrol();
                }
            }
        }

        private void Update()
        {
            if (state == BrainState.Dead || !agent || !agent.enabled || !agent.isOnNavMesh)
                return;

            agent.speed = Time.time < legInjuryUntil ? configuredAgentSpeed * 0.62f : configuredAgentSpeed;
            beliefState.AdvanceTo(Time.time);
            if (Time.time >= nextMemoryPruneAt)
            {
                agentMemory.Prune(Time.time);
                nextMemoryPruneAt = Time.time + 0.5f;
            }

            if (tracer && tracer.enabled && Time.time >= tracerHideAt)
                tracer.enabled = false;

            if (perceptionEnabled && Time.time >= nextPerceptionCheck)
            {
                float elapsed = Mathf.Max(0.01f, Time.time - lastPerceptionAt);
                lastPerceptionAt = Time.time;
                nextPerceptionCheck = Time.time + 0.11f;
                UpdatePerception(elapsed);
            }

            if (perceptionEnabled && Time.time >= nextIntelCheck)
            {
                nextIntelCheck = Time.time + 0.22f;
                ConsumeSquadIntel();
            }

            // Distant 01-01 patrols retain real NavMesh movement, but their
            // low-level waypoint/pause bookkeeping runs at 5 Hz until they
            // become perceptive. NavigationAgent integration remains continuous.
            if (!perceptionEnabled && state == BrainState.Patrol)
            {
                if (Time.time < nextRoutineLodUpdateAt) return;
                nextRoutineLodUpdateAt = Time.time + 0.2f;
            }

            switch (state)
            {
                case BrainState.Patrol:
                    UpdatePatrol();
                    break;
                case BrainState.Suspicious:
                    UpdateSuspicious();
                    break;
                case BrainState.Investigate:
                    UpdateInvestigation();
                    break;
                case BrainState.Search:
                    UpdateSearch();
                    break;
                case BrainState.Engage:
                    UpdateEngagement();
                    break;
            }
        }

        private void UpdatePerception(float elapsed)
        {
            float distance;
            bool seesTargetNow = CanSeeTarget(out distance);
            if (seesTargetNow && !hadVisualContact)
                WorldConsequenceRuntime.ReportSignal(
                    WorldConsequenceSignalKind.EnemySighted,
                    "enemy-" + GetInstanceID().ToString(),
                    0.18f,
                    false);
            hadVisualContact = seesTargetNow;
            hasVisualContact = seesTargetNow;

            if (hasVisualContact)
            {
                Vector3 observedPosition = target.position;
                beliefState.Observe(observedPosition, 1f, 0.55f, Time.time, 0.055f);
                playerPatternMemory.ObserveDirectPosition(observedPosition, Time.time);
                causalMemory.CorroborateVisual(observedPosition, Time.time);
                agentMemory.Remember(EnemyEvidenceKind.Visual, observedPosition, 1f,
                    characterProfile != null ? characterProfile.id : string.Empty,
                    GetInstanceID(), Time.time, Time.time + memorySeconds);
                hasEvidenceMemory = true;
                if (lastDirectObservationAt >= 0f)
                {
                    float sampleDelta = Time.time - lastDirectObservationAt;
                    if (sampleDelta >= 0.05f && sampleDelta <= 0.75f)
                    {
                        Vector3 sampledVelocity = (observedPosition - lastDirectObservationPosition) / sampleDelta;
                        sampledVelocity.y = 0f;
                        sampledVelocity = Vector3.ClampMagnitude(sampledVelocity, 6f);
                        estimatedTargetVelocity = Vector3.Lerp(
                            estimatedTargetVelocity, sampledVelocity,
                            1f - Mathf.Exp(-4f * sampleDelta));
                    }
                    else if (sampleDelta > 0.75f)
                    {
                        estimatedTargetVelocity = Vector3.zero;
                    }
                }
                lastDirectObservationPosition = observedPosition;
                lastDirectObservationAt = Time.time;

                bool crouched = MobileInputService.Instance && MobileInputService.Instance.Crouch;
                float effectiveSightRange = GetEffectiveSightRange();
                float distanceFactor = Mathf.Lerp(1.35f, 0.72f,
                    Mathf.Clamp01(distance / Mathf.Max(1f, effectiveSightRange)));
                if (crouched) distanceFactor *= 0.62f;

                awareness = Mathf.Min(1f,
                    awareness + elapsed * distanceFactor / Mathf.Max(0.25f, detectionBuildSeconds));

                if (EnemyCombatDecisionRules.HasConfirmedVisualContact(awareness))
                {
                    bool newlyAcquired = state != BrainState.Engage;
                    state = BrainState.Engage;
                    lastKnownPosition = target.position;
                    lastKnownAt = Time.time;
                    lastKnownConfidence = 1f;

                    if (newlyAcquired)
                    {
                        RaiseCallout(EnemyCalloutKind.Contact);
                        CancelWindup();
                        activeAction = EnemyTacticalAction.HoldAndFire;
                        nextAttack = Time.time + 0.35f;
                        nextTacticalDecision = Time.time + 0.45f;
                    }

                    if (squad && (newlyAcquired ||
                        Time.time - lastSquadReportAt >= communicationInterval ||
                        (lastKnownPosition - lastReportedPosition).sqrMagnitude >= 3f * 3f))
                    {
                        squad.PublishObservation(this, lastKnownPosition, 1f, EnemyEvidenceKind.Visual);
                        lastSquadReportAt = Time.time;
                        lastReportedPosition = lastKnownPosition;
                    }
                }
                else if (EnemyCombatDecisionRules.ShouldEnterSuspicious(
                    state == BrainState.Patrol, hasVisualContact, awareness))
                {
                    state = BrainState.Suspicious;
                    RaiseCallout(EnemyCalloutKind.Suspicion);
                }

                FaceTarget();
                return;
            }

            awareness = Mathf.Max(0f,
                awareness - elapsed / Mathf.Max(0.25f, suspicionDecaySeconds));

            if (state == BrainState.Engage)
            {
                Vector3 predictedPosition = beliefState.IsInitialized
                    ? beliefState.Position
                    : lastKnownPosition + estimatedTargetVelocity * 0.45f;
                if (NavMesh.SamplePosition(predictedPosition, out NavMeshHit predictedSample, 2.2f,
                    NavMesh.AllAreas))
                    lastKnownPosition = predictedSample.position;
                lastKnownConfidence = Mathf.Min(Mathf.Max(lastKnownConfidence, 0.48f), 0.78f);
                CancelWindup();

                // Do not cancel a committed flank/cover/reposition route just because its
                // destination temporarily blocks sight. Keep the last-known evidence.
                if (!MovingTactically && !coverMode)
                {
                    RaiseCallout(EnemyCalloutKind.Lost);
                    state = BrainState.Investigate;
                    activeAction = EnemyTacticalAction.HoldAndFire;
                    if (squad) squad.ReleaseCover(this);
                    if (agent && agent.enabled && agent.isOnNavMesh)
                    {
                        agent.isStopped = false;
                        agent.SetDestination(lastKnownPosition);
                    }
                }
                else if (coverMode && Time.time - lastKnownAt >= memorySeconds)
                {
                    coverMode = peeking = false;
                    state = BrainState.Investigate;
                    activeAction = EnemyTacticalAction.HoldAndFire;
                    if (squad) squad.ReleaseCover(this);
                }
            }
            else if (EnemyCombatDecisionRules.ShouldReturnToPatrolFromSuspicion(
                state == BrainState.Suspicious, awareness))
            {
                ReturnToPatrol();
            }
        }

        private void UpdateSuspicious()
        {
            if (hasVisualContact) FaceTarget();
            else if (EnemyCombatDecisionRules.ShouldReturnToPatrolFromSuspicion(true, awareness))
                ReturnToPatrol();
        }

        private float GetEffectiveSightRange()
        {
            float consequenceMultiplier = WorldConsequenceRuntime.EnemyPerceptionMultiplier;
            float atmosphereMultiplier = RedBayEnvironmentalDirector.Active
                ? RedBayEnvironmentalDirector.Active.GetVisibilityMultiplier(transform.position)
                : 1f;

            // Both multipliers are independently bounded. Atmosphere can reduce
            // visual acquisition distance, but cannot reveal targets through cover,
            // bypass FOV or modify the enemy's last-known evidence.
            return sightRange *
                   Mathf.Clamp(consequenceMultiplier, .35f, 1.5f) *
                   Mathf.Clamp(atmosphereMultiplier, .62f, 1f);
        }

        private bool CanSeeTarget(out float distance)
        {
            distance = float.PositiveInfinity;
            if (!target) return false;

            Vector3 origin = transform.position + Vector3.up * eyeHeight;
            Vector3 destination = target.position + Vector3.up * 1.1f;
            Vector3 toTarget = destination - origin;
            distance = toTarget.magnitude;

            float effectiveSightRange = GetEffectiveSightRange();
            if (distance > effectiveSightRange || distance <= 0.001f) return false;
            if (Vector3.Angle(transform.forward, toTarget) > fieldOfView * 0.5f) return false;

            return TryGetFirstNonSelfHit(origin, toTarget / distance, distance, out RaycastHit hit) &&
                   IsTargetCollider(hit.transform);
        }

        private bool TryGetFirstNonSelfHit(
            Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest)
        {
            return TryGetFirstNonSelfHit(origin, direction, distance, out nearest, out _);
        }

        private bool TryGetFirstNonSelfHit(
            Vector3 origin,
            Vector3 direction,
            float distance,
            out RaycastHit nearest,
            out bool bufferSaturated)
        {
            nearest = default;
            bufferSaturated = false;
            int count = Physics.RaycastNonAlloc(
                origin, direction, perceptionHits, distance, lineOfSightMask,
                QueryTriggerInteraction.Ignore);

            // A saturated non-alloc buffer is ambiguous; callers must not interpret it
            // as an unobstructed ray when evaluating a cover peek or a flank lane.
            if (count >= perceptionHits.Length)
            {
                bufferSaturated = true;
                return false;
            }

            float nearestDistance = float.PositiveInfinity;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = perceptionHits[i];
                if (!candidate.collider || candidate.transform == transform ||
                    candidate.transform.IsChildOf(transform) || candidate.distance >= nearestDistance)
                    continue;

                nearestDistance = candidate.distance;
                nearest = candidate;
                found = true;
            }

            return found;
        }

        private bool IsTargetCollider(Transform hitTransform) =>
            target && (hitTransform == target || hitTransform.IsChildOf(target));

        private bool IsSquadCollider(Transform hitTransform)
        {
            EnemyCombatBrain owner = hitTransform ? hitTransform.GetComponentInParent<EnemyCombatBrain>() : null;
            return owner && owner != this;
        }

        private void OnAcousticNoiseHeard(AcousticStimulusBus.Stimulus stimulus)
        {
            if (!perceptionEnabled) return;
            InvestigateNoise(
                stimulus.Position, stimulus.Radius, stimulus.Source, stimulus.Kind);
        }

        private void InvestigateNoise(
            Vector3 position,
            float radius,
            Transform source,
            AcousticStimulusKind kind)
        {
            bool announceSuspicion = state == BrainState.Patrol || state == BrainState.Suspicious;
            if (state == BrainState.Dead || !agent || !agent.enabled || !agent.isOnNavMesh)
                return;
            if (!IsFinite(position) || float.IsNaN(radius) || float.IsInfinity(radius) || radius <= 0f)
                return;
            if (source && (source == transform || source.IsChildOf(transform)))
                return;
            if (state == BrainState.Engage && hasVisualContact)
                return;

            radius *= Mathf.Clamp(hearingMultiplier, 0.5f, 1.8f);
            Vector3 origin = transform.position + Vector3.up * 1.15f;
            Vector3 toNoise = position - origin;
            float distance = toNoise.magnitude;
            if (distance <= 0.05f || distance > radius) return;

            float strength = Mathf.Clamp01(1f - distance / radius);
            AudioAcousticSample acoustic = AudioAcousticPropagation.Evaluate(
                origin,
                position + Vector3.up * 0.75f,
                transform,
                source,
                audioOcclusionMask);

            float transmission = acoustic.Transmission;
            // Gunfire carries more low-frequency energy through hard barriers; footsteps
            // are more easily masked by walls, foliage and doors.
            switch (kind)
            {
                case AcousticStimulusKind.Weapon:
                    transmission = Mathf.Pow(transmission, 0.74f);
                    break;
                case AcousticStimulusKind.Footstep:
                    transmission = Mathf.Pow(transmission, 1.22f);
                    break;
                case AcousticStimulusKind.Landing:
                    transmission = Mathf.Pow(transmission, 1.12f);
                    break;
                case AcousticStimulusKind.Impact:
                    transmission = Mathf.Pow(transmission, 0.9f);
                    break;
            }
            strength *= transmission;

            float confidence = Mathf.Clamp01(0.18f + strength * 0.72f);
            confidence *= causalMemory.GetReliabilityScale(kind, Time.time);
            if (confidence < 0.22f) return;

            EnemyCombatBrain sourceBrain = source
                ? source.GetComponentInParent<EnemyCombatBrain>()
                : null;
            // Friendly BLACKTIDE weapon/impact emissions remain valid tactical audio,
            // but they are not evidence about the player's acoustic behavior.
            // Only a stimulus emitted by the actual player actor can train the
            // player's acoustic signature. World props and null/unknown emitters remain
            // valid investigation evidence but are not player-behavior observations.
            if (!sourceBrain && EnemyAcousticSourceRules.IsPlayerSource(source))
                causalMemory.ObserveCue(
                    kind, position, radius, Time.time, source.GetInstanceID());

            float measurementStdDev = Mathf.Clamp(
                2f + (1f - strength) * 3.2f + (1f - transmission) * 2.5f,
                1.8f,
                8.5f);
            beliefState.Observe(position, confidence, measurementStdDev, Time.time, 0.22f);
            Vector3 believedPosition = beliefState.IsInitialized ? beliefState.Position : position;

            string sourceProfileId = sourceBrain && sourceBrain.CharacterProfile != null
                ? sourceBrain.CharacterProfile.id
                : source ? source.name : "environment";
            agentMemory.Remember(EnemyEvidenceKind.Audio, position, confidence,
                sourceProfileId, source ? source.GetInstanceID() : 0,
                Time.time, Time.time + memorySeconds);
            hasEvidenceMemory = true;

            if (state != BrainState.Engage || !hasVisualContact)
                SetInvestigatePoint(believedPosition, confidence);
            if (announceSuspicion) RaiseCallout(EnemyCalloutKind.Suspicion);

            if (squad) squad.PublishObservation(this, position, confidence, EnemyEvidenceKind.Audio);
        }

        private void OnDamaged(float current, float maximum, DamageInfo info)
        {
            lastDamagedAt = Time.time;
            suppressedUntil = Time.time + 0.62f;
            EnemyHitZone hitZone = GetComponent<EnemyHitZone>();
            if (hitZone)
            {
                switch (hitZone.LastHitRegion)
                {
                    case EnemyHitRegion.Head:
                        CancelWindup();
                        nextAttack = Mathf.Max(nextAttack, Time.time + 0.42f);
                        break;
                    case EnemyHitRegion.Leg:
                        legInjuryUntil = Time.time + 3.2f;
                        break;
                    case EnemyHitRegion.Arm:
                        armInjuryUntil = Time.time + 2.8f;
                        break;
                }
                RaiseCallout(EnemyCalloutKind.Wounded);
            }
            Vector3 evidence = info.Instigator
                ? info.Instigator.transform.position
                : info.Point;

            if (!IsFinite(evidence)) evidence = transform.position;
            if (state == BrainState.Dead) return;

            beliefState.Observe(evidence, 0.78f, info.Instigator ? 1.1f : 3.2f,
                Time.time, 0.13f);
            Vector3 believedEvidence = beliefState.IsInitialized ? beliefState.Position : evidence;

            int sourceRuntimeId = info.Instigator ? info.Instigator.GetInstanceID() : 0;
            agentMemory.Remember(EnemyEvidenceKind.Damage, evidence, 0.78f,
                info.Instigator ? "player" : "unknown", sourceRuntimeId,
                Time.time, Time.time + memorySeconds);
            hasEvidenceMemory = true;

            awareness = Mathf.Max(awareness, 0.45f);
            if (state != BrainState.Engage || !hasVisualContact)
                SetInvestigatePoint(believedEvidence, 0.78f);
            else
                RefreshLastKnown(believedEvidence, 0.78f);

            if (squad) squad.PublishObservation(this, evidence, 0.78f, EnemyEvidenceKind.Damage);
        }

        private void RefreshLastKnown(Vector3 position, float confidence)
        {
            float previousConfidence = CurrentMemoryConfidence();
            bool sameArea = (position - lastKnownPosition).sqrMagnitude <= 4f * 4f;
            lastKnownPosition = position;
            lastKnownAt = Time.time;
            float freshConfidence = Mathf.Clamp01(confidence);
            lastKnownConfidence = sameArea
                ? Mathf.Max(previousConfidence, freshConfidence)
                : freshConfidence;
        }

        private void SetInvestigatePoint(Vector3 position, float confidence)
        {
            RefreshLastKnown(position, confidence);

            if (state == BrainState.Patrol || state == BrainState.Suspicious ||
                state == BrainState.Search || (state == BrainState.Engage && !hasVisualContact))
                state = BrainState.Investigate;

            CancelWindup();
            activeAction = EnemyTacticalAction.HoldAndFire;
            coverMode = peeking = false;
            if (squad) squad.ReleaseCover(this);

            if (agent && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                if (Time.time >= nextRepath)
                {
                    agent.SetDestination(lastKnownPosition);
                    nextRepath = Time.time + repathInterval;
                }
            }
        }

        private void ConsumeSquadIntel()
        {
            // Direct visual contact is stronger than delayed radio knowledge. Do not let
            // an out-of-date squad report cancel a committed attack windup or cover action.
            if (!squad ||
                !EnemyCombatDecisionRules.ShouldConsumeSquadIntel(
                    state == BrainState.Dead, state == BrainState.Engage, hasVisualContact) ||
                !squad.TryConsumeIntel(this, out EnemyIntelReport report))
                return;

            EnemyEvidenceKind memoryKind = report.IsCommandRelay
                ? EnemyEvidenceKind.CommandRelay
                : EnemyEvidenceKind.SquadReport;
            agentMemory.Remember(memoryKind, report.Kind, report.Position, report.Confidence,
                report.SourceProfileId, report.OriginRuntimeId, report.ObservedAt,
                report.ExpiresAt, report.IsCommandRelay);
            float reportDecayRate = report.IsCommandRelay ? 0.29f : 0.19f;
            float reportAge = Mathf.Max(0f, Time.time - report.ObservedAt);
            float effectiveReportConfidence = report.Confidence * Mathf.Exp(-reportDecayRate * reportAge);
            float reportStdDev = (report.IsCommandRelay ? 7f : 4.5f) + reportAge * 0.65f;
            beliefState.Observe(report.Position, effectiveReportConfidence, reportStdDev,
                Time.time, reportDecayRate);
            Vector3 believedReportPosition = beliefState.IsInitialized
                ? beliefState.Position
                : report.Position;
            hasEvidenceMemory = true;

            // A squad commander may relay one local report to command peers.
            // A command relay is terminal and cannot be forwarded again.
            if (characterProfile != null && characterProfile.isCommander && !report.IsCommandRelay)
                squad.PublishCommandRelay(this, report);

            bool sameArea = (believedReportPosition - lastKnownPosition).sqrMagnitude <= 4f * 4f;
            if (sameArea && effectiveReportConfidence <= CurrentMemoryConfidence() * 0.72f)
                return;

            SetInvestigatePoint(believedReportPosition, effectiveReportConfidence);
        }

        private float CurrentMemoryConfidence()
        {
            float age = Mathf.Max(0f, Time.time - lastKnownAt);
            float legacyConfidence = Mathf.Clamp01(lastKnownConfidence *
                (1f - age / Mathf.Max(0.5f, memorySeconds)));
            float beliefConfidence = beliefState.IsInitialized ? beliefState.Confidence : 1f;
            float boundedConfidence = Mathf.Min(legacyConfidence, beliefConfidence);
            if (!hasEvidenceMemory)
                return boundedConfidence;

            // Belief fusion can place the mean between multiple noisy observations.
            // Expand the lookup window only with bounded model uncertainty; this never
            // creates a new memory record or extends an expired record's lifetime.
            float evidenceRadius = Mathf.Clamp(
                6f + beliefState.UncertaintyRadius95 * 0.20f,
                6f,
                12f);
            return Mathf.Min(
                boundedConfidence,
                agentMemory.ConfidenceAt(lastKnownPosition, Time.time, evidenceRadius));
        }

        private void UpdateInvestigation()
        {
            if (EnemyCombatDecisionRules.ShouldBeginSearch(
                Time.time - lastKnownAt >= memorySeconds, CurrentMemoryConfidence()))
            {
                BeginSearch();
                return;
            }

            if (!agent.pathPending && (!agent.hasPath ||
                agent.remainingDistance <= agent.stoppingDistance + 0.25f))
            {
                BeginSearch();
            }
        }

        private void BeginSearch()
        {
            state = BrainState.Search;
            searchStartedAt = Time.time;
            searchPointIndex = 0;
            hasActiveSearchDestination = false;
            CancelWindup();
            if (!SetSearchDestination()) ReturnToPatrol();
        }

        private void UpdateSearch()
        {
            if (EnemyCombatDecisionRules.ShouldFinishSearch(
                Time.time - searchStartedAt >= searchDuration, CurrentMemoryConfidence()))
            {
                // A timeout or decayed confidence is not proof that the whole search
                // region was covered; only exhausting all authored points may train a miss.
                ReturnToPatrol();
                return;
            }

            if (!hasActiveSearchDestination ||
                !EnemySearchProgressRules.HasReachedDestination(
                    agent.pathPending,
                    agent.hasPath,
                    transform.position,
                    activeSearchDestination,
                    agent.remainingDistance,
                    agent.stoppingDistance,
                    agent.radius))
                return;

            hasActiveSearchDestination = false;
            searchPointIndex++;
            if (searchPointIndex >= searchPointCount)
            {
                CompleteLocalSearch();
                ReturnToPatrol();
                return;
            }

            if (!SetSearchDestination())
                ReturnToPatrol();
        }

        private void CompleteLocalSearch()
        {
            Vector3 center = beliefState.IsInitialized ? beliefState.Position : lastKnownPosition;
            float coverageRadius = Mathf.Clamp(
                searchRadius + beliefState.UncertaintyRadius95 * 0.20f,
                searchRadius,
                20f);
            causalMemory.ResolveSearchMiss(center, coverageRadius, Time.time);
        }

        private bool SetSearchDestination()
        {
            hasActiveSearchDestination = false;
            if (!agent || !agent.enabled || !agent.isOnNavMesh) return false;

            // Use belief radial probability quantiles when evidence exists. Keep the
            // previous deterministic spiral as a bounded fallback for legacy actors.
            Vector2 preferredDirection = Vector2.zero;
            float preferenceStrength = 0f;
            playerPatternMemory.TryGetPreferredSearchDirection(
                Time.time, out preferredDirection, out preferenceStrength);

            Vector3 candidate;
            if (!beliefState.TryGetSearchPoint(
                    searchPointIndex, searchPointCount, searchRadius, ProfileStableSeed(),
                    preferredDirection, preferenceStrength, out candidate))
            {
                float angle = searchPointIndex * 2.39996323f;
                float radius = Mathf.Lerp(1.1f, searchRadius,
                    (searchPointIndex + 1f) / Mathf.Max(1f, searchPointCount));
                candidate = lastKnownPosition +
                    new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit sample, searchRadius, NavMesh.AllAreas))
                return false;
            if (!agent.CalculatePath(sample.position, tacticalPath) ||
                tacticalPath.status != NavMeshPathStatus.PathComplete)
                return false;

            agent.isStopped = false;
            if (!agent.SetDestination(sample.position))
                return false;

            activeSearchDestination = sample.position;
            hasActiveSearchDestination = true;
            nextRepath = Time.time + repathInterval;
            return true;
        }

        private void UpdatePatrol()
        {
            if (patrolPoints == null || patrolPoints.Length == 0 || agent.pathPending)
                return;

            if (routinePaused)
            {
                if (Time.time < routinePauseUntil)
                {
                    agent.isStopped = true;
                    return;
                }

                routinePaused = false;
                patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                SetPatrolDestination();
                return;
            }

            if (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.25f)
            {
                routinePaused = true;
                routinePauseUntil = Time.time + RoutinePauseDuration();
                agent.isStopped = true;
            }
        }

        private int ProfileStableSeed()
        {
            string id = characterProfile != null ? characterProfile.id : string.Empty;
            int hash = 17;
            for (int i = 0; i < id.Length; i++)
                hash = unchecked(hash * 31 + id[i]);
            return hash & 0x7fffffff;
        }

        private float RoutinePauseDuration()
        {
            float minimum = characterProfile != null
                ? Mathf.Clamp(characterProfile.routinePauseMin, 0f, 8f)
                : 0.9f;
            float maximum = characterProfile != null
                ? Mathf.Clamp(characterProfile.routinePauseMax, minimum, 10f)
                : 2.2f;

            // Stable per-profile/per-waypoint variation: no per-frame randomness or allocation.
            int seed = (ProfileStableSeed() + patrolIndex * 97) & 0x7fffffff;
            float blend = (seed % 997) / 996f;
            return Mathf.Lerp(minimum, maximum, blend);
        }

        private void ReturnToPatrol()
        {
            state = BrainState.Patrol;
            hasActiveSearchDestination = false;
            routinePaused = false;
            awareness = 0f;
            lastKnownConfidence = 0f;
            estimatedTargetVelocity = Vector3.zero;
            lastDirectObservationAt = -1f;
            beliefState.Reset();
            causalMemory.ClearPending();
            activeAction = EnemyTacticalAction.HoldAndFire;
            coverMode = peeking = false;
            CancelWindup();
            if (squad) squad.ReleaseCover(this);
            SetPatrolDestination();
        }

        private void UpdateEngagement()
        {
            if (!target)
            {
                state = BrainState.Investigate;
                CancelWindup();
                return;
            }

            if (coverMode && !MovingTactically)
            {
                if (!peeking && Time.time >= nextCoverPeekAt)
                {
                    coverMoveTargetIsPeek = true;
                    peeking = true;
                    BeginTacticalMove(EnemyTacticalAction.MoveToCover, coverPeekPosition);
                    return;
                }
                if (peeking && Time.time >= coverPeekEndAt)
                {
                    peeking = false;
                    coverMoveTargetIsPeek = false;
                    BeginTacticalMove(EnemyTacticalAction.MoveToCover, coverPosition);
                    return;
                }
                if (!peeking)
                {
                    agent.isStopped = true;
                    FaceThreat();
                    return;
                }
            }

            if (MovingTactically)
            {
                UpdateTacticalMovement();
                FaceThreat();
                return;
            }

            float distanceToThreat = Vector3.Distance(transform.position, lastKnownPosition);
            if (!coverMode && Time.time >= nextTacticalDecision)
                ChooseTacticalAction(distanceToThreat);

            if (MovingTactically)
            {
                UpdateTacticalMovement();
                FaceThreat();
                return;
            }

            if (hasVisualContact) FaceTarget();
            else FaceThreat();

            float playerDistance = PlayerDistance;
            if (!hasVisualContact || playerDistance > attackRange)
            {
                CancelWindup();
                if (!coverMode && agent.isStopped && Time.time >= nextRepath)
                {
                    agent.isStopped = false;
                    agent.SetDestination(lastKnownPosition);
                    nextRepath = Time.time + repathInterval;
                }
                return;
            }

            agent.isStopped = true;
            if (windingUp)
            {
                if (Time.time >= windupEndsAt)
                {
                    windingUp = false;
                    if (CanSeeTarget(out _) && PlayerDistance <= attackRange)
                    {
                        FireAtTarget();
                        nextAttack = Time.time + attackInterval;
                    }
                    else
                    {
                        CancelWindup();
                    }
                }
            }
            else if (Time.time >= nextAttack)
            {
                windingUp = true;
                windupEndsAt = Time.time + shotWindup;
                if (attackChargeEffect) attackChargeEffect.Play();
                StartChargeAudio();
            }
        }

        private void ChooseTacticalAction(float distanceToThreat)
        {
            nextTacticalDecision = Time.time + tacticalThinkInterval;

            bool hasCover = TryFindCoverPosition(out Vector3 coverPosition, out Vector3 peekPosition);
            Vector3 flankPosition = Vector3.zero;
            bool hasFlank = role == EnemySquadRole.Flanker &&
                            TryFindFlankPosition(out flankPosition);
            Vector3 retreatPosition = Vector3.zero;
            bool hasRetreat = health && health.Normalized < 0.35f &&
                              TryFindRetreatPosition(out retreatPosition);
            Vector3 advancePosition = Vector3.zero;
            bool hasAdvanceDestination = distanceToThreat > idealCombatRange + 1.5f &&
                                         TryFindAdvancePosition(out advancePosition);

            // These estimates use only the last-known belief and already evaluated
            // candidate viewpoints. NavMesh/path feasibility remains a separate gate.
            float coverInformationGain = hasCover
                ? EnemyInformationUtility.ForViewpoint(
                    peekPosition, lastKnownPosition, beliefState.VarianceM2,
                    2.4f, sightRange, true)
                : 0f;
            float flankInformationGain = hasFlank
                ? EnemyInformationUtility.ForViewpoint(
                    flankPosition + Vector3.up * eyeHeight, lastKnownPosition,
                    beliefState.VarianceM2, 2.4f, sightRange, true)
                : 0f;
            bool advanceCanObserveBelief = hasAdvanceDestination && IsClearShotFrom(
                advancePosition + Vector3.up * eyeHeight,
                lastKnownPosition + Vector3.up * 1.05f);
            float advanceInformationGain = hasAdvanceDestination
                ? EnemyInformationUtility.ForViewpoint(
                    advancePosition + Vector3.up * eyeHeight, lastKnownPosition,
                    beliefState.VarianceM2, 2.8f, sightRange, advanceCanObserveBelief)
                : 0f;

            EnemyTacticalContext context = new EnemyTacticalContext
            {
                Role = role,
                Health01 = health ? health.Normalized : 1f,
                DistanceToThreat = distanceToThreat,
                PreferredRange = idealCombatRange,
                IntelConfidence = CurrentMemoryConfidence(),
                HasVisualContact = hasVisualContact,
                UnderFire = Time.time - lastDamagedAt < 2.4f,
                HasCoverOption = hasCover,
                HasFlankOption = hasFlank,
                HasRetreatOption = hasRetreat,
                IsHeavy = isHeavy,
                CoverBias = characterProfile != null ? characterProfile.coverBias : 0f,
                FlankBias = characterProfile != null ? characterProfile.flankBias : 0f,
                AdvanceBias = characterProfile != null ? characterProfile.advanceBias : 0f,
                RetreatBias = characterProfile != null ? characterProfile.retreatBias : 0f,
                RiskTolerance = characterProfile != null ? characterProfile.riskTolerance : 0.5f,
                CoverInformationGain = coverInformationGain,
                FlankInformationGain = flankInformationGain,
                AdvanceInformationGain = advanceInformationGain
            };

            EnemyTacticalAction selected = EnemyTacticalUtility.Choose(context, activeAction);

            switch (selected)
            {
                case EnemyTacticalAction.Retreat:
                    if (hasCover && ReserveCover(coverPosition))
                        CommitCover(coverPosition, peekPosition);
                    else if (hasRetreat)
                        BeginTacticalMove(EnemyTacticalAction.Retreat, retreatPosition);
                    else
                        HoldPosition();
                    break;

                case EnemyTacticalAction.MoveToCover:
                    if (hasCover && ReserveCover(coverPosition))
                        CommitCover(coverPosition, peekPosition);
                    else
                        HoldPosition();
                    break;

                case EnemyTacticalAction.Flank:
                    if (hasFlank)
                        BeginTacticalMove(EnemyTacticalAction.Flank, flankPosition);
                    else
                        HoldPosition();
                    break;

                case EnemyTacticalAction.Advance:
                    if (hasAdvanceDestination)
                        BeginTacticalMove(EnemyTacticalAction.Advance, advancePosition);
                    else
                        HoldPosition();
                    break;

                default:
                    HoldPosition();
                    break;
            }
        }

        private void CommitCover(Vector3 position, Vector3 peek)
        {
            coverPosition = position;
            coverPeekPosition = peek;
            coverMode = true;
            peeking = false;
            coverMoveTargetIsPeek = false;
            BeginTacticalMove(EnemyTacticalAction.MoveToCover, position);
        }

        private bool ReserveCover(Vector3 position) =>
            !squad || squad.TryReserveCover(this, position);

        private void HoldPosition()
        {
            activeAction = EnemyTacticalAction.HoldAndFire;
            if (agent && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }

        private void BeginTacticalMove(EnemyTacticalAction action, Vector3 destination)
        {
            if (!agent || !agent.enabled || !agent.isOnNavMesh) return;
            if (action != EnemyTacticalAction.MoveToCover)
            {
                coverMode = peeking = false;
                if (squad) squad.ReleaseCover(this);
            }

            CancelWindup();
            activeAction = action;
            activeDestination = destination;
            agent.isStopped = false;
            if (!agent.SetDestination(destination))
            {
                activeAction = EnemyTacticalAction.HoldAndFire;
                agent.isStopped = true;
                if (action == EnemyTacticalAction.MoveToCover)
                {
                    coverMode = peeking = false;
                    if (squad) squad.ReleaseCover(this);
                }
                return;
            }

            nextRepath = Time.time + repathInterval;
            lastProgressPosition = transform.position;
            lastProgressAt = Time.time;
            repathAttempted = false;
        }

        private void UpdateTacticalMovement()
        {
            if (!agent || !agent.enabled || !agent.isOnNavMesh || agent.pathPending)
                return;

            if (agent.hasPath && agent.remainingDistance > agent.stoppingDistance + 0.35f)
            {
                if (Vector3.Distance(transform.position, lastProgressPosition) >= 0.35f)
                {
                    lastProgressPosition = transform.position;
                    lastProgressAt = Time.time;
                    repathAttempted = false;
                }
                else if (Time.time - lastProgressAt >= stuckTimeout)
                {
                    if (!repathAttempted)
                    {
                        repathAttempted = true;
                        lastProgressAt = Time.time;
                        if (agent.CalculatePath(activeDestination, tacticalPath) &&
                            tacticalPath.status == NavMeshPathStatus.PathComplete)
                            agent.SetDestination(activeDestination);
                        else
                            AbortTacticalMove();
                    }
                    else
                    {
                        AbortTacticalMove();
                    }
                }

                return;
            }

            EnemyTacticalAction completedAction = activeAction;
            activeAction = EnemyTacticalAction.HoldAndFire;
            agent.isStopped = true;
            if (coverMode && completedAction == EnemyTacticalAction.MoveToCover)
            {
                if (coverMoveTargetIsPeek)
                    coverPeekEndAt = Time.time + Random.Range(0.62f, 0.95f);
                else
                    nextCoverPeekAt = Time.time + Random.Range(0.85f, 1.45f);
            }
            nextAttack = Mathf.Min(nextAttack, Time.time + 0.2f);
            nextTacticalDecision = Time.time + 1.65f;
            lastProgressAt = Time.time;
        }

        private void AbortTacticalMove()
        {
            if (agent && agent.enabled && agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.isStopped = true;
            }
            activeAction = EnemyTacticalAction.HoldAndFire;
            coverMode = peeking = false;
            nextTacticalDecision = Time.time + 0.5f;
            if (squad) squad.ReleaseCover(this);
        }

        private bool TryFindCoverPosition(out Vector3 bestPosition, out Vector3 bestPeekPosition)
        {
            bestPosition = Vector3.zero;
            bestPeekPosition = Vector3.zero;
            if (!agent || !agent.enabled || !agent.isOnNavMesh) return false;

            Vector3 threat = lastKnownPosition + Vector3.up * 1.05f;
            Vector3 directionToThreat = threat - (transform.position + Vector3.up * eyeHeight);
            if (directionToThreat.sqrMagnitude < 0.1f) return false;
            directionToThreat.Normalize();

            float bestScore = float.NegativeInfinity;
            int samples = Mathf.Clamp(coverSampleCount, 8, 16);
            float phase = (GetInstanceID() & 1023) * 0.0017f;

            for (int i = 0; i < samples; i++)
            {
                float angle = (i / (float)samples) * Mathf.PI * 2f + phase;
                Vector3 radial = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Vector3 candidate = transform.position + radial * coverSearchRadius;

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit sample, 2.2f, NavMesh.AllAreas))
                    continue;
                if ((sample.position - transform.position).sqrMagnitude < 2.5f * 2.5f)
                    continue;
                if (!agent.CalculatePath(sample.position, tacticalPath) ||
                    tacticalPath.status != NavMeshPathStatus.PathComplete)
                    continue;

                Vector3 eye = sample.position + Vector3.up * eyeHeight;
                Vector3 toThreat = threat - eye;
                float distance = toThreat.magnitude;
                if (distance <= 1f) continue;

                if (!TryGetFirstNonSelfHit(eye, toThreat / distance, distance, out RaycastHit blocker) ||
                    IsTargetCollider(blocker.transform) || IsSquadCollider(blocker.transform) ||
                    blocker.distance < 0.35f || blocker.distance > 3.6f)
                    continue;

                Vector3 lateral = Vector3.Cross(Vector3.up, toThreat.normalized).normalized;
                Vector3 peekLeft = eye + lateral * 0.88f + toThreat.normalized * 0.22f;
                Vector3 peekRight = eye - lateral * 0.88f + toThreat.normalized * 0.22f;
                bool leftClear = IsClearShotFrom(peekLeft, threat);
                bool rightClear = IsClearShotFrom(peekRight, threat);
                if (!leftClear && !rightClear) continue;
                Vector3 rawPeek = (leftClear ? peekLeft : peekRight) - Vector3.up * eyeHeight;
                if (!NavMesh.SamplePosition(rawPeek, out NavMeshHit peekSample, 1.1f, NavMesh.AllAreas))
                    continue;
                if (!agent.CalculatePath(peekSample.position, tacticalPath) ||
                    tacticalPath.status != NavMeshPathStatus.PathComplete)
                    continue;

                float travel = Vector3.Distance(transform.position, sample.position);
                float rangeError = Mathf.Abs(Vector3.Distance(sample.position, lastKnownPosition) - idealCombatRange);
                float spacing = squad ? squad.SeparationPenalty(this, sample.position) : 0f;
                float score = 2.5f - travel * 0.11f - rangeError * 0.055f - spacing * 1.2f;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestPosition = sample.position;
                    bestPeekPosition = peekSample.position;
                }
            }

            return bestScore > float.NegativeInfinity;
        }

        private bool TryFindFlankPosition(out Vector3 bestPosition)
        {
            bestPosition = Vector3.zero;
            if (!agent || !agent.enabled || !agent.isOnNavMesh) return false;

            Vector3 threat = lastKnownPosition + Vector3.up * 1.05f;
            Vector3 currentSide = transform.position - lastKnownPosition;
            currentSide.y = 0f;
            if (currentSide.sqrMagnitude < 0.1f) currentSide = -transform.forward;
            currentSide.Normalize();

            float bestScore = float.NegativeInfinity;
            const int samples = 12;
            float phase = (GetInstanceID() & 511) * 0.004f;

            for (int i = 0; i < samples; i++)
            {
                float angle = (i / (float)samples) * Mathf.PI * 2f + phase;
                Vector3 radial = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Vector3 candidate = lastKnownPosition + radial * flankSearchRadius;

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit sample, 2.4f, NavMesh.AllAreas))
                    continue;
                if (!agent.CalculatePath(sample.position, tacticalPath) ||
                    tacticalPath.status != NavMeshPathStatus.PathComplete)
                    continue;
                if (!IsClearShotFrom(sample.position + Vector3.up * eyeHeight, threat))
                    continue;

                Vector3 newSide = sample.position - lastKnownPosition;
                newSide.y = 0f;
                if (newSide.sqrMagnitude < 0.1f) continue;
                newSide.Normalize();

                float lateral = 1f - Mathf.Abs(Vector3.Dot(currentSide, newSide));
                float travel = Vector3.Distance(transform.position, sample.position);
                float spacing = squad ? squad.SeparationPenalty(this, sample.position) : 0f;
                float score = lateral * 1.7f - travel * 0.045f - spacing * 1.3f;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestPosition = sample.position;
                }
            }

            return bestScore > float.NegativeInfinity;
        }

        private bool TryFindAdvancePosition(out Vector3 position)
        {
            position = Vector3.zero;
            Vector3 away = transform.position - lastKnownPosition;
            away.y = 0f;
            if (away.sqrMagnitude < 0.1f) away = -transform.forward;
            away.Normalize();

            Vector3 candidate = lastKnownPosition + away * idealCombatRange;
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit sample, 3.5f, NavMesh.AllAreas))
                return false;
            if (!agent.CalculatePath(sample.position, tacticalPath) ||
                tacticalPath.status != NavMeshPathStatus.PathComplete)
                return false;

            position = sample.position;
            return true;
        }

        private bool TryFindRetreatPosition(out Vector3 position)
        {
            position = Vector3.zero;
            Vector3 away = transform.position - lastKnownPosition;
            away.y = 0f;
            if (away.sqrMagnitude < 0.1f) away = -transform.forward;
            away.Normalize();

            Vector3 candidate = transform.position + away * 8.5f;
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit sample, 4f, NavMesh.AllAreas))
                return false;
            if (!agent.CalculatePath(sample.position, tacticalPath) ||
                tacticalPath.status != NavMeshPathStatus.PathComplete)
                return false;

            position = sample.position;
            return true;
        }

        private bool IsClearShotFrom(Vector3 origin, Vector3 targetPoint)
        {
            Vector3 direction = targetPoint - origin;
            float distance = direction.magnitude;
            if (distance <= 0.1f) return true;

            bool foundHit = TryGetFirstNonSelfHit(
                origin, direction / distance, distance, out RaycastHit hit, out bool bufferSaturated);
            bool hitBelongsToTarget = foundHit && IsTargetCollider(hit.transform);
            return EnemyCombatDecisionRules.IsLineOfSightClear(
                bufferSaturated, foundHit, hitBelongsToTarget);
        }

        private void FaceThreat()
        {
            Vector3 direction = lastKnownPosition - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                RotateToward(direction);
        }

        private void FaceTarget()
        {
            if (!target) return;
            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                RotateToward(direction);
        }

        private void RotateToward(Vector3 direction)
        {
            Quaternion desired = Quaternion.LookRotation(direction.normalized);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, desired, 1f - Mathf.Exp(-7.5f * Time.deltaTime));
        }

        private void FireAtTarget()
        {
            if (attackChargeEffect)
                attackChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            StopChargeAudio();
            if (!target || !CanSeeTarget(out _)) return;

            Vector3 origin = muzzle ? muzzle.position : transform.position + Vector3.up * eyeHeight;
            Vector3 aimPoint = target.position + Vector3.up * 1.1f;
            Vector3 direction = (aimPoint - origin).normalized;
            direction = Quaternion.Euler(
                Random.Range(-shotSpreadDegrees * (Time.time < armInjuryUntil ? 1.65f : 1f), shotSpreadDegrees * (Time.time < armInjuryUntil ? 1.65f : 1f)),
                Random.Range(-shotSpreadDegrees * (Time.time < armInjuryUntil ? 1.65f : 1f), shotSpreadDegrees * (Time.time < armInjuryUntil ? 1.65f : 1f)), 0f) * direction;

            Vector3 endPoint = origin + direction * attackRange;
            if (TryGetFirstNonSelfHit(origin, direction, attackRange, out RaycastHit hit))
            {
                endPoint = hit.point;
                if (IsTargetCollider(hit.transform))
                {
                    IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                    if (damageable != null && damageable.IsAlive)
                        damageable.ApplyDamage(new DamageInfo(damage, hit.point, direction, gameObject));
                }
            }

            if (muzzleFlash) muzzleFlash.Play();
            if (!RouteShotAudio(origin))
            {
                AudioClip legacyShot = shotAudio ? shotAudio.clip : null;
                if (legacyShot && shotAudio) shotAudio.Play();
            }
            if (tracer && muzzle)
            {
                tracer.enabled = true;
                tracer.positionCount = 2;
                tracer.SetPosition(0, muzzle.position);
                tracer.SetPosition(1, endPoint);
                tracerHideAt = Time.time + tracerDuration;
            }
            CombatNoiseBus.Emit(origin, isHeavy ? 52f : 38f, gameObject, AcousticStimulusKind.Weapon);
            Shot?.Invoke(endPoint);
        }

        private void SetPatrolDestination()
        {
            if (patrolPoints == null || patrolPoints.Length == 0 ||
                !agent || !agent.enabled || !agent.isOnNavMesh)
                return;

            routinePaused = false;
            agent.isStopped = false;
            if (patrolPoints[patrolIndex])
                agent.SetDestination(patrolPoints[patrolIndex].position);
        }

        public void SetTarget(Transform value)
        {
            target = value;
            CancelWindup();
            hasVisualContact = false;
            awareness = 0f;
            lastKnownConfidence = 0f;
            estimatedTargetVelocity = Vector3.zero;
            lastDirectObservationAt = -1f;
            beliefState.Reset();
            playerPatternMemory.Reset();
            causalMemory.Reset();
            activeAction = EnemyTacticalAction.HoldAndFire;
        }

        public void Configure(
            Transform player, Transform[] points, Transform barrel, bool heavy,
            EnemySquadCoordinator coordinator = null,
            string squadGroupId = null,
            EnemyCharacterProfile profile = null,
            int missionStage = 1)
        {
            bool profileChanged = characterProfile != profile;
            SetTarget(player);
            patrolPoints = points;
            muzzle = barrel;
            isHeavy = heavy;
            squad = coordinator;
            characterProfile = profile;
            if (profileChanged)
            {
                agentMemory.Clear();
                hasEvidenceMemory = false;
                suppressedUntil = 0f;
                routinePaused = false;
            }
            EnemyCampaignTuning campaign = EnemyCampaignScaling.ForStage(missionStage, profile != null && profile.isBoss);

            shotWindup = heavy ? 0.72f : 0.48f;
            damage = heavy ? 15f : 10f;
            attackInterval = heavy ? 1.20f : 1.48f;
            sightRange = heavy ? 23f : 20f;
            fieldOfView = heavy ? 102f : 96f;
            memorySeconds = heavy ? 11f : 9f;
            detectionBuildSeconds = heavy ? 0.86f : 1.05f;
            idealCombatRange = heavy ? 10f : 12f;
            healthMultiplier = (heavy ? 2f : 1.45f) * campaign.Health * (profile != null ? profile.healthScale : 1f);
            damage *= campaign.Damage * (profile != null ? profile.damageScale : 1f);
            attackInterval *= campaign.AttackInterval * (profile != null ? profile.attackIntervalScale : 1f);
            sightRange *= campaign.Sight * (profile != null ? profile.sightScale : 1f);
            float vigilance = profile != null ? Mathf.Clamp(profile.vigilanceScale, 0.75f, 1.35f) : 1f;
            float patience = profile != null ? Mathf.Clamp(profile.patienceScale, 0.75f, 1.4f) : 1f;
            float memoryScale = profile != null ? Mathf.Clamp(profile.memoryScale, 0.75f, 1.4f) : 1f;
            float listening = profile != null ? Mathf.Clamp(profile.listeningScale, 0.75f, 1.4f) : 1f;
            float communication = profile != null ? Mathf.Clamp(profile.communicationBias, 0.65f, 1.5f) : 1f;

            memorySeconds *= campaign.Memory * memoryScale * patience;
            detectionBuildSeconds *= campaign.DetectionBuild / vigilance;
            suspicionDecaySeconds *= patience;
            shotSpreadDegrees *= campaign.Spread * (profile != null ? profile.spreadScale : 1f);
            hearingMultiplier = campaign.Hearing *
                (profile != null ? profile.hearingScale : 1f) * listening;
            communicationInterval = 1.25f / communication;
            difficultyConfigured = true;

            if (squad)
            {
                string resolvedSquadId = profile != null && !string.IsNullOrWhiteSpace(profile.squadId)
                    ? profile.squadId
                    : squadGroupId;
                string commandGroupId = profile != null ? profile.commandGroupId : string.Empty;
                bool isCommander = profile != null && profile.isCommander;
                squad.Register(this, resolvedSquadId, commandGroupId, isCommander, heavy);
                role = squad.RoleFor(this, heavy);
            }
            else
            {
                role = heavy ? EnemySquadRole.Heavy : EnemySquadRole.Anchor;
            }

            if (agent)
            {
                agent.speed = (heavy ? 1.52f : 1.72f) * campaign.Speed * (profile != null ? profile.speedScale : 1f);
                configuredAgentSpeed = agent.speed;
                agent.acceleration = (heavy ? 5.5f : 7f) * campaign.Speed;
                agent.angularSpeed = heavy ? 260f : 320f;
                agent.stoppingDistance = 0.55f;
            }

            ApplyDifficulty();
            SetPatrolDestination();
        }

        private void RaiseCallout(EnemyCalloutKind kind)
        {
            if (squad && characterProfile != null)
                squad.RaiseCallout(this, characterProfile, kind);
        }

        private void StartChargeAudio()
        {
            StopChargeAudio();
            if (!chargeAudio) return;

            if (!audioEmitter) audioEmitter = CharacterAudioEmitter.Ensure(gameObject);
            if (chargeAudio.clip && audioEmitter)
                routedChargeVoice = audioEmitter.PlaySource(
                    chargeAudio, AudioBusId.ENEMY, AudioSoundProfile.Generic, 58f,
                    transform.position + Vector3.up * 1.2f, true);
            if (routedChargeVoice) routedChargeClip = chargeAudio.clip;

            if (!routedChargeVoice && !chargeAudio.isPlaying)
                chargeAudio.Play();
        }

        private void StopChargeAudio()
        {
            if (routedChargeVoice && routedChargeClip && audioEmitter)
                audioEmitter.StopRouted(routedChargeVoice, routedChargeClip);
            routedChargeVoice = null;
            routedChargeClip = null;
            if (chargeAudio && chargeAudio.isPlaying)
                chargeAudio.Stop();
        }

        private bool RouteShotAudio(Vector3 origin)
        {
            if (!audioEmitter) audioEmitter = CharacterAudioEmitter.Ensure(gameObject);

            if (shotAudio && shotAudio.clip && audioEmitter)
            {
                AudioSource routed = audioEmitter.PlaySource(
                    shotAudio, AudioBusId.WEAPONS, AudioSoundProfile.Weapon,
                    isHeavy ? 230f : 170f, origin);
                if (routed) return true;
            }

            DeadEarthAudioDirector director = DeadEarthAudioDirector.EnsureInstance();
            if (!director) return false;

            if (director.PlayManifest3D(
                "w_enemy_shot",
                origin,
                AudioBusId.WEAPONS,
                isHeavy ? 1f : 0.88f,
                8f,
                isHeavy ? 230f : 170f,
                transform,
                AudioSoundProfile.Weapon))
                return true;

            // The AudioForge manifest is a companion import and may be absent.
            // Enemy prefabs in the greybox do not carry authored AudioSources, so
            // without this resource fallback every enemy shot would be silent.
            AudioClip fallback = Resources.Load<AudioClip>("Audio/SFX/Rifle");
            return fallback && director.PlayClip3D(
                fallback,
                origin,
                AudioBusId.WEAPONS,
                isHeavy ? 1f : 0.88f,
                8f,
                isHeavy ? 230f : 170f,
                AudioSoundProfile.Weapon,
                transform,
                isHeavy ? 0.92f : 1f) != null;
        }

        private void CancelWindup()
        {
            windingUp = false;
            if (attackChargeEffect)
                attackChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            StopChargeAudio();
        }

        private void OnDeath()
        {
            state = BrainState.Dead;
            CancelWindup();
            activeAction = EnemyTacticalAction.HoldAndFire;
            if (agent && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
            if (tracer) tracer.enabled = false;
            if (squad) squad.Unregister(this);
            enabled = false;
        }

        private void OnDisable()
        {
            AcousticStimulusBus.Emitted -= OnAcousticNoiseHeard;
            if (GameSettingsService.Instance)
                GameSettingsService.Instance.Changed -= OnSettingsChanged;
            CancelWindup();
            routinePaused = false;

            // Missions using component-level patrol LOD must stop the NavMesh agent
            // as well; 01-01 keeps patrol brains enabled and gates perception instead.
            if (state != BrainState.Dead && agent && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
                hasVisualContact = false;
            }
            if (squad) squad.ReleaseCover(this);
        }

        private void OnDestroy()
        {
            if (health)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDeath;
            }
            if (squad) squad.Unregister(this);
        }

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}