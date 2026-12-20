using UnityEngine;
using UnityEngine.AI;

namespace DeadEarth.Combat
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(HealthComponent))]
    public sealed class EnemyCombatBrain : MonoBehaviour
    {
        private enum BrainState { Patrol, Investigate, Engage, Search, Dead }
        [Header("Target & patrol")]
        [SerializeField] private Transform target;
        [SerializeField] private Transform[] patrolPoints;
        [Header("Perception")]
        [SerializeField, Min(1f)] private float sightRange = 24f;
        [SerializeField, Range(10f, 180f)] private float fieldOfView = 110f;
        [SerializeField, Min(0.1f)] private float memorySeconds = 5f;
        [SerializeField] private float eyeHeight = 1.55f;
        [SerializeField] private LayerMask lineOfSightMask = ~0;
        [Header("Combat pacing")]
        [SerializeField, Min(1f)] private float attackRange = 17f;
        [SerializeField, Min(0.1f)] private float attackInterval = 1.35f;
        [SerializeField, Min(0f)] private float shotWindup = 0.32f;
        [SerializeField, Min(1f)] private float damage = 8f;
        [SerializeField, Range(0f, 12f)] private float shotSpreadDegrees = 2.4f;
        [SerializeField, Min(0.1f)] private float repathInterval = 0.3f;
        [Header("Weapon feedback")]
        [SerializeField] private Transform muzzle;
        [SerializeField] private ParticleSystem muzzleFlash;
        [SerializeField] private ParticleSystem attackChargeEffect;
        [SerializeField] private AudioSource chargeAudio;
        [SerializeField] private AudioSource shotAudio;
        [SerializeField] private LineRenderer tracer;
        [SerializeField, Min(0.01f)] private float tracerDuration = 0.05f;

        private NavMeshAgent agent;
        private HealthComponent health;
        private BrainState state;
        private int patrolIndex;
        private float nextAttack, nextRepath, lastSeenTime, windupEndsAt, tracerHideAt;
        private bool windingUp;
        public bool Telegraphing => windingUp;
        public bool Alerted => state == BrainState.Engage;
        public float PlayerDistance => target ? Vector3.Distance(transform.position,target.position) : float.PositiveInfinity;
        public float Pan => target ? Vector3.Dot(target.right,(transform.position-target.position).normalized):0;
        public float SmokeUntil {get;set;}
        float suspicion,searchEnds;
        Quaternion searchForward;
        int volley;
        public event System.Action<Vector3> Shot;
        private Vector3 lastKnownPosition;

        private void OnEnable()
        {
            CombatNoiseBus.NoiseEmitted += OnNoiseEmitted;
            if (agent && agent.enabled && agent.isOnNavMesh && state!=BrainState.Dead)
            {
                if(state==BrainState.Patrol)SetPatrolDestination();
                else if(state==BrainState.Investigate)agent.isStopped=false;
            }
        }

        private void OnDisable()
        {
            CombatNoiseBus.NoiseEmitted -= OnNoiseEmitted;
            CancelWindup();
            if(agent&&agent.enabled&&agent.isOnNavMesh)agent.isStopped=true;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<HealthComponent>();
            health.Died += OnDeath;
            if (tracer) tracer.enabled = false;
            if (patrolPoints != null && patrolPoints.Length > 0) SetPatrolDestination();
        }

        private void OnNoiseEmitted(Vector3 position, float audibleRadius, GameObject source)
        {
            if (Time.timeScale==0 || state == BrainState.Dead || (source && (source == gameObject || source.transform.IsChildOf(transform))))
                return;
            if (state == BrainState.Engage && target && CanSeeTarget()) return;
            if (!agent || !agent.enabled || !agent.isOnNavMesh) return;

            Vector3 origin = transform.position + Vector3.up * eyeHeight;
            float distance = Vector3.Distance(origin, position);
            float effectiveRadius = audibleRadius;
            Vector3 direction = position - origin;
            if (distance > 0.01f && Physics.Raycast(origin, direction.normalized, out RaycastHit obstruction,
                distance, lineOfSightMask, QueryTriggerInteraction.Ignore))
            {
                bool sourceHit = source && (obstruction.transform == source.transform ||
                    obstruction.transform.IsChildOf(source.transform));
                if (!sourceHit) effectiveRadius *= 0.55f;
            }
            if (distance > effectiveRadius) return;

            lastKnownPosition = position;
            lastSeenTime = Time.time;
            state = BrainState.Investigate;
            CancelWindup();
            agent.isStopped = false;
            agent.SetDestination(lastKnownPosition);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (state == BrainState.Dead || !agent.enabled || !agent.isOnNavMesh) return;
            if (tracer && tracer.enabled && Time.time >= tracerHideAt) tracer.enabled = false;

            bool seesTarget = CanSeeTarget();
            suspicion=Mathf.MoveTowards(suspicion,seesTarget?1:0,Time.deltaTime*(seesTarget?(PlayerDistance<6?2.4f:1.28f):.56f));
            if(seesTarget && suspicion<1f && state!=BrainState.Engage)
            {
                agent.isStopped=true;
                FaceTarget();
                return;
            }
            if(state==BrainState.Patrol||state==BrainState.Investigate)agent.isStopped=false;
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
            else if (state==BrainState.Search)
            {
                transform.rotation=searchForward*Quaternion.Euler(0,Mathf.Sin((searchEnds-Time.time)*3.4f)*53,0);
                if(Time.time>=searchEnds){state=BrainState.Patrol;SetPatrolDestination();}
            }
            else if (state == BrainState.Patrol) UpdatePatrol();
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
                    nextAttack = Time.time + (++volley%3==0?2.25f:attackInterval);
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
            if (Time.time - lastSeenTime > memorySeconds ||
                (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.25f))
            {
                state=BrainState.Search;
                agent.isStopped=true;
                searchForward=transform.rotation;
                searchEnds=Time.time+2.35f;
                CancelWindup();
            }
        }

        private void UpdatePatrol()
        {
            if (patrolPoints == null || patrolPoints.Length == 0 || agent.pathPending) return;
            if (agent.remainingDistance <= agent.stoppingDistance + 0.25f)
            {
                patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                SetPatrolDestination();
            }
        }

        private bool CanSeeTarget()
        {
            if (!target) return false;
            Vector3 origin = transform.position + Vector3.up * eyeHeight;
            bool low=DeadEarth.Input.MobileInputService.Instance&&DeadEarth.Input.MobileInputService.Instance.Crouch;
            Vector3 destination = target.position + Vector3.up * (low?.79f:1.19f);
            Vector3 toTarget = destination - origin;
            if (toTarget.sqrMagnitude > sightRange * sightRange * (low?.5f:1f)) return false;
            if(Time.time<SmokeUntil)
            {
                Vector3 center=new Vector3(-4,1.5f,201);
                float u=Mathf.Clamp01(Vector3.Dot(center-origin,toTarget)/Mathf.Max(.001f,toTarget.sqrMagnitude));
                if((origin+toTarget*u-center).sqrMagnitude<72)return false;
            }
            if (Vector3.Angle(transform.forward, toTarget) > fieldOfView * 0.5f) return false;
            if (Physics.Raycast(origin, toTarget.normalized, out RaycastHit hit, sightRange,
                lineOfSightMask, QueryTriggerInteraction.Ignore))
                return hit.transform == target || hit.transform.IsChildOf(target);
            return false;
        }

        private void FireAtTarget()
        {
            if (attackChargeEffect) attackChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (chargeAudio && chargeAudio.isPlaying) chargeAudio.Stop();
            if (!target || !CanSeeTarget()) return;
            Vector3 origin = muzzle ? muzzle.position : transform.position + Vector3.up * eyeHeight;
            Vector3 aimPoint = target.position + Vector3.up * 1.1f;
            Vector3 direction = (aimPoint - origin).normalized;
            direction = Quaternion.Euler(Random.Range(-shotSpreadDegrees, shotSpreadDegrees),
                Random.Range(-shotSpreadDegrees, shotSpreadDegrees), 0f) * direction;
            Vector3 endPoint = origin + direction * attackRange;
            if (Physics.Raycast(origin, direction, out RaycastHit hit, attackRange,
                lineOfSightMask, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;
                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null && damageable.IsAlive &&
                    (hit.transform == target || hit.transform.IsChildOf(target)))
                    damageable.ApplyDamage(new DamageInfo(damage, hit.point, direction, gameObject));
            }
            Shot?.Invoke(endPoint);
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
        }

        private void FaceTarget()
        {
            if (!target) return;
            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(direction), 10f * Time.deltaTime);
        }

        private void SetPatrolDestination()
        {
            if (patrolPoints == null || patrolPoints.Length == 0 || !agent.isOnNavMesh) return;
            agent.isStopped = false;
            if (patrolPoints[patrolIndex]) agent.SetDestination(patrolPoints[patrolIndex].position);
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
            shotWindup = .72f;
            damage = heavy ? 15f : 10f;
            attackInterval = heavy ? 1.05f : 1.45f;
            sightRange = 20f;
            fieldOfView = 94f;
            SetPatrolDestination();
        }

        private void CancelWindup()
        {
            windingUp = false;
            if (attackChargeEffect) attackChargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (chargeAudio && chargeAudio.isPlaying) chargeAudio.Stop();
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

        private void OnDestroy()
        {
            if (health) health.Died -= OnDeath;
        }
    }
}