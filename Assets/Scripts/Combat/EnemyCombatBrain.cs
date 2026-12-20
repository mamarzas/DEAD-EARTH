using UnityEngine;
using UnityEngine.AI;
using DeadEarth.Characters;
using DeadEarth.Settings;

namespace DeadEarth.Combat
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(HealthComponent))]
    public sealed class EnemyCombatBrain : MonoBehaviour
    {
        private enum BrainState { Patrol, Investigate, Search, Engage, Dead }

        [Header("Target & patrol")]
        [SerializeField] private Transform target;
        [SerializeField] private Transform[] patrolPoints;

        [Header("Perception")]
        [SerializeField, Min(1f)] private float sightRange = 28f;
        [SerializeField, Range(10f, 180f)] private float fieldOfView = 110f;
        [SerializeField, Min(0.1f)] private float memorySeconds = 8f;
        [SerializeField] private float eyeHeight = 1.55f;
        [SerializeField] private LayerMask lineOfSightMask = ~0;

        [Header("Combat pacing")]
        [SerializeField, Min(1f)] private float attackRange = 19f;
        [SerializeField, Min(0.1f)] private float attackInterval = 1.2f;
        [SerializeField, Min(0f)] private float shotWindup = 0.32f;
        [SerializeField, Min(1f)] private float damage = 9f;
        [SerializeField, Range(0f, 12f)] private float shotSpreadDegrees = 2f;
        [SerializeField, Min(0.1f)] private float repathInterval = 0.3f;
        [SerializeField, Range(1, 6)] private int searchPointCount = 3;
        [SerializeField, Min(0.5f)] private float searchRadius = 4.5f;
        [SerializeField, Min(0.5f)] private float searchDuration = 6f;

        [Header("Enemy durability")]
        [SerializeField, Range(1f, 3f)] private float healthMultiplier = 1.6f;

        [Header("Weapon feedback")]
        [SerializeField] private Transform muzzle;
        [SerializeField] private ParticleSystem muzzleFlash;
        [SerializeField] private ParticleSystem attackChargeEffect;
        [SerializeField] private AudioSource chargeAudio;
        [SerializeField] private AudioSource shotAudio;
        [SerializeField] private LineRenderer tracer;
        [SerializeField, Min(0.01f)] private float tracerDuration = 0.05f;

        private readonly RaycastHit[] perceptionHits = new RaycastHit[32];
        private NavMeshAgent agent;
        private HealthComponent health;
        private BrainState state;
        private int patrolIndex;
        private float nextAttack, nextRepath, lastSeenTime, windupEndsAt, tracerHideAt, searchStartedAt;
        private int searchPointIndex;
        private float baseSightRange, baseFieldOfView, baseMemorySeconds, baseAttackInterval, baseDamage, baseHealthMultiplier, baseHealthMaximum;
        private bool difficultyBaselineCaptured, difficultyConfigured;
        private bool windingUp;
        private Vector3 lastKnownPosition;

        public bool Telegraphing => windingUp;
        public bool Alerted => state == BrainState.Engage;
        public float Pan => target ? Vector3.Dot(target.right, (transform.position - target.position).normalized) : 0f;
        public bool Searching => state == BrainState.Search;
        public event System.Action<Vector3> Shot;

        private void OnEnable()
        {
            PerceptionNoiseBus.Emitted += OnNoiseHeard;
            CombatNoiseBus.NoiseEmitted += OnCombatNoiseHeard;
            if (GameSettingsService.Instance) GameSettingsService.Instance.Changed += OnSettingsChanged;
            if (difficultyConfigured) ApplyDifficulty();
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<HealthComponent>();
            baseHealthMaximum = health ? health.MaximumHealth : 100f;
            if (health)
            {
                health.SetMaximumHealth(baseHealthMaximum * Mathf.Max(1f, healthMultiplier));
                health.Died += OnDeath;
            }

            lastKnownPosition = transform.position;
            state = BrainState.Patrol;
            if (tracer) tracer.enabled = false;
            if (patrolPoints != null && patrolPoints.Length > 0) SetPatrolDestination();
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
                baseAttackInterval = attackInterval;
                baseDamage = damage;
                baseHealthMultiplier = healthMultiplier;
                difficultyBaselineCaptured = true;
            }

            sightRange = baseSightRange;
            fieldOfView = baseFieldOfView;
            memorySeconds = baseMemorySeconds;
            attackInterval = baseAttackInterval;
            damage = baseDamage;
            healthMultiplier = baseHealthMultiplier;

            GameSettingsService service = GameSettingsService.Instance;
            if (service)
            {
                switch (service.Current.difficulty)
                {
                    case GameDifficulty.Story:
                        sightRange *= 0.82f;
                        fieldOfView = Mathf.Max(10f, fieldOfView - 10f);
                        memorySeconds *= 0.8f;
                        attackInterval *= 1.25f;
                        damage *= 0.75f;
                        healthMultiplier *= 0.9f;
                        break;
                    case GameDifficulty.Tactical:
                        sightRange *= 1.12f;
                        fieldOfView = Mathf.Min(180f, fieldOfView + 8f);
                        memorySeconds *= 1.25f;
                        attackInterval *= 0.88f;
                        damage *= 1.2f;
                        healthMultiplier *= 1.15f;
                        break;
                }
            }

            if (health && baseHealthMaximum > 0f)
                health.SetMaximumHealth(baseHealthMaximum * Mathf.Max(1f, healthMultiplier), false);
        }

        private void Update()
        {
            if (state == BrainState.Dead || !agent || !agent.enabled || !agent.isOnNavMesh)
                return;

            if (tracer && tracer.enabled && Time.time >= tracerHideAt)
                tracer.enabled = false;

            bool seesTarget = CanSeeTarget();
            if (seesTarget)
            {
                lastKnownPosition = target.position;
                lastSeenTime = Time.time;
                state = BrainState.Engage;
            }
            else if (state == BrainState.Engage)
            {
                state = BrainState.Investigate;
                CancelWindup();
                agent.isStopped = false;
                agent.SetDestination(lastKnownPosition);
            }

            if (state == BrainState.Engage && target) UpdateEngagement();
            else if (state == BrainState.Investigate) UpdateInvestigation();
            else if (state == BrainState.Search) UpdateSearch();
            else if (state == BrainState.Patrol) UpdatePatrol();
        }

        private void OnNoiseHeard(PerceptionNoiseBus.Stimulus stimulus)
        {
            InvestigateNoise(stimulus.Position, stimulus.Radius, stimulus.Source);
        }

        private void OnCombatNoiseHeard(Vector3 position, float radius, GameObject source)
        {
            InvestigateNoise(position, radius, source ? source.transform : null);
        }

        private void InvestigateNoise(Vector3 position, float radius, Transform source)
        {
            if (state == BrainState.Dead || !agent || !agent.enabled || !agent.isOnNavMesh)
                return;
            if (source && (source == transform || source.IsChildOf(transform)))
                return;
            if (state == BrainState.Engage && CanSeeTarget())
                return;
            if (Vector3.Distance(transform.position, position) > radius)
                return;

            lastKnownPosition = position;
            lastSeenTime = Time.time;
            if (state != BrainState.Engage) state = BrainState.Investigate;
            CancelWindup();
            agent.isStopped = false;
            agent.SetDestination(lastKnownPosition);
        }

        private void UpdateEngagement()
        {
            float distance = Vector3.Distance(transform.position, target.position);
            FaceTarget();

            if (distance > attackRange)
            {
                CancelWindup();
                agent.isStopped = false;
                if (Time.time >= nextRepath)
                {
                    agent.SetDestination(target.position);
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
                    FireAtTarget();
                    nextAttack = Time.time + attackInterval;
                }
            }
            else if (Time.time >= nextAttack)
            {
                windingUp = true;
                windupEndsAt = Time.time + shotWindup;
                if (attackChargeEffect) attackChargeEffect.Play();
                if (chargeAudio) chargeAudio.Play();
            }
        }

        private void UpdateInvestigation()
        {
            if (Time.time - lastSeenTime > memorySeconds)
            {
                ReturnToPatrol();
                return;
            }

            if (!agent.pathPending && (!agent.hasPath ||
                agent.remainingDistance <= agent.stoppingDistance + 0.25f))
            {
                state = BrainState.Search;
                searchStartedAt = Time.time;
                searchPointIndex = 0;
                if (!SetSearchDestination()) ReturnToPatrol();
            }
        }

        private void UpdateSearch()
        {
            if (Time.time - searchStartedAt >= searchDuration)
            {
                ReturnToPatrol();
                return;
            }

            if (agent.pathPending) return;
            if (agent.hasPath && agent.remainingDistance > agent.stoppingDistance + 0.25f)
                return;

            searchPointIndex++;
            if (searchPointIndex >= searchPointCount || !SetSearchDestination())
                ReturnToPatrol();
        }

        private bool SetSearchDestination()
        {
            if (!agent || !agent.enabled || !agent.isOnNavMesh) return false;

            for (int attempt = 0; attempt < 5; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * searchRadius;
                Vector3 candidate = lastKnownPosition + new Vector3(offset.x, 0f, offset.y);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit sample,
                    searchRadius, NavMesh.AllAreas))
                    continue;

                agent.isStopped = false;
                agent.SetDestination(sample.position);
                return true;
            }

            return false;
        }

        private void ReturnToPatrol()
        {
            state = BrainState.Patrol;
            CancelWindup();
            SetPatrolDestination();
        }

        private void UpdatePatrol()
        {
            if (patrolPoints == null || patrolPoints.Length == 0 || agent.pathPending)
                return;

            if (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.25f)
            {
                patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                SetPatrolDestination();
            }
        }

        private bool CanSeeTarget()
        {
            if (!target) return false;

            Vector3 origin = transform.position + Vector3.up * eyeHeight;
            Vector3 destination = target.position + Vector3.up * 1.1f;
            Vector3 toTarget = destination - origin;
            float distance = toTarget.magnitude;
            if (distance > sightRange || distance <= 0.001f) return false;
            if (Vector3.Angle(transform.forward, toTarget) > fieldOfView * 0.5f) return false;

            return TryGetFirstNonSelfHit(origin, toTarget / distance, distance, out RaycastHit hit) &&
                   IsTargetCollider(hit.transform);
        }

        private bool TryGetFirstNonSelfHit(
            Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest)
        {
            nearest = default;
            int count = Physics.RaycastNonAlloc(
                origin, direction, perceptionHits, distance, lineOfSightMask,
                QueryTriggerInteraction.Ignore);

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

        private void FireAtTarget()
        {
            if (attackChargeEffect)
                attackChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (chargeAudio && chargeAudio.isPlaying) chargeAudio.Stop();
            if (!target) return;

            Vector3 origin = muzzle ? muzzle.position : transform.position + Vector3.up * eyeHeight;
            Vector3 aimPoint = target.position + Vector3.up * 1.1f;
            Vector3 direction = (aimPoint - origin).normalized;
            direction = Quaternion.Euler(
                Random.Range(-shotSpreadDegrees, shotSpreadDegrees),
                Random.Range(-shotSpreadDegrees, shotSpreadDegrees), 0f) * direction;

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
            if (shotAudio) shotAudio.Play();
            if (tracer && muzzle)
            {
                tracer.enabled = true;
                tracer.positionCount = 2;
                tracer.SetPosition(0, muzzle.position);
                tracer.SetPosition(1, endPoint);
                tracerHideAt = Time.time + tracerDuration;
            }
            Shot?.Invoke(endPoint);
        }

        private void FaceTarget()
        {
            if (!target) return;
            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, Quaternion.LookRotation(direction),
                    1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        private void SetPatrolDestination()
        {
            if (patrolPoints == null || patrolPoints.Length == 0 ||
                !agent || !agent.enabled || !agent.isOnNavMesh)
                return;

            agent.isStopped = false;
            if (patrolPoints[patrolIndex])
                agent.SetDestination(patrolPoints[patrolIndex].position);
        }

        public void SetTarget(Transform value)
        {
            target = value;
            CancelWindup();
        }

        public void Configure(Transform player, Transform[] points, Transform barrel, bool heavy)
        {
            SetTarget(player);
            patrolPoints = points;
            muzzle = barrel;
            shotWindup = 0.72f;
            damage = heavy ? 15f : 10f;
            attackInterval = heavy ? 1.05f : 1.45f;
            sightRange = 20f;
            fieldOfView = 94f;
            difficultyConfigured = true;
            ApplyDifficulty();
            SetPatrolDestination();
        }

        private void CancelWindup()
        {
            windingUp = false;
            if (attackChargeEffect)
                attackChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (chargeAudio && chargeAudio.isPlaying)
                chargeAudio.Stop();
        }

        private void OnDeath()
        {
            state = BrainState.Dead;
            CancelWindup();
            if (agent && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
            if (tracer) tracer.enabled = false;
            enabled = false;
        }

        private void OnDisable()
        {
            PerceptionNoiseBus.Emitted -= OnNoiseHeard;
            CombatNoiseBus.NoiseEmitted -= OnCombatNoiseHeard;
            if (GameSettingsService.Instance) GameSettingsService.Instance.Changed -= OnSettingsChanged;
            CancelWindup();
        }

        private void OnDestroy()
        {
            if (health) health.Died -= OnDeath;
        }
    }
}