using UnityEngine;
using UnityEngine.AI;

namespace DeadEarth.Combat
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(HealthComponent))]
    public sealed class EnemyCombatBrain : MonoBehaviour
    {
        private enum BrainState { Patrol, Investigate, Engage, Dead }
        [SerializeField] private Transform target;
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField, Min(1f)] private float sightRange = 18f;
        [SerializeField, Range(10f, 180f)] private float fieldOfView = 105f;
        [SerializeField, Min(0.1f)] private float attackRange = 10f;
        [SerializeField, Min(0.1f)] private float attackInterval = 1.1f;
        [SerializeField, Min(1f)] private float damage = 8f;
        [SerializeField] private float eyeHeight = 1.55f;
        [SerializeField] private LayerMask lineOfSightMask = ~0;
        [SerializeField] private Transform muzzle;
        private NavMeshAgent agent;
        private HealthComponent health;
        private BrainState state;
        private int patrolIndex;
        private float nextAttack;
        private float nextRepath;
        private Vector3 lastKnownPosition;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<HealthComponent>();
            health.Died += OnDeath;
            if (patrolPoints != null && patrolPoints.Length > 0) SetPatrolDestination();
        }

        private void Update()
        {
            if (state == BrainState.Dead || !agent.enabled || !agent.isOnNavMesh) return;
            bool seesTarget = CanSeeTarget();
            if (seesTarget)
            {
                lastKnownPosition = target.position;
                state = BrainState.Engage;
            }
            else if (state == BrainState.Engage)
            {
                state = BrainState.Investigate;
                agent.isStopped = false;
                agent.SetDestination(lastKnownPosition);
            }

            if (state == BrainState.Engage && target)
            {
                float distance = Vector3.Distance(transform.position, target.position);
                if (distance > attackRange)
                {
                    agent.isStopped = false;
                    if (Time.time >= nextRepath) { agent.SetDestination(target.position); nextRepath = Time.time + 0.35f; }
                }
                else
                {
                    agent.isStopped = true;
                    FaceTarget();
                    if (Time.time >= nextAttack) Attack();
                }
            }
            else if (state == BrainState.Investigate && !agent.pathPending &&
                agent.remainingDistance <= agent.stoppingDistance + 0.2f)
            {
                state = BrainState.Patrol;
                SetPatrolDestination();
            }
            else if (state == BrainState.Patrol && patrolPoints != null && patrolPoints.Length > 0 &&
                !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
            {
                patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                SetPatrolDestination();
            }
        }

        private bool CanSeeTarget()
        {
            if (!target) return false;
            Vector3 origin = transform.position + Vector3.up * eyeHeight;
            Vector3 destination = target.position + Vector3.up;
            Vector3 toTarget = destination - origin;
            if (toTarget.sqrMagnitude > sightRange * sightRange) return false;
            if (Vector3.Angle(transform.forward, toTarget) > fieldOfView * 0.5f) return false;
            if (Physics.Raycast(origin, toTarget.normalized, out RaycastHit hit, sightRange,
                lineOfSightMask, QueryTriggerInteraction.Ignore))
                return hit.transform == target || hit.transform.IsChildOf(target);
            return false;
        }

        private void Attack()
        {
            nextAttack = Time.time + attackInterval;
            if (!target) return;
            IDamageable damageable = target.GetComponentInParent<IDamageable>();
            if (damageable != null && damageable.IsAlive)
            {
                Vector3 point = target.position + Vector3.up;
                Vector3 origin = muzzle ? muzzle.position : transform.position + Vector3.up * eyeHeight;
                damageable.ApplyDamage(new DamageInfo(damage, point, (point - origin).normalized, gameObject));
            }
        }

        private void FaceTarget()
        {
            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 8f * Time.deltaTime);
        }

        private void SetPatrolDestination()
        {
            if (patrolPoints == null || patrolPoints.Length == 0 || !agent.isOnNavMesh) return;
            agent.isStopped = false;
            if (patrolPoints[patrolIndex]) agent.SetDestination(patrolPoints[patrolIndex].position);
        }

        public void SetTarget(Transform value) => target = value;

        private void OnDeath()
        {
            state = BrainState.Dead;
            if (agent && agent.enabled && agent.isOnNavMesh) { agent.isStopped = true; agent.ResetPath(); }
            enabled = false;
        }

        private void OnDestroy()
        {
            if (health) health.Died -= OnDeath;
        }
    }
}