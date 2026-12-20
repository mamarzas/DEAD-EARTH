using UnityEngine;
using UnityEngine.AI;

namespace DeadEarth.Characters
{
    /// <summary>Abstract game AI state machine; requires an enabled agent on a baked NavMesh.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class AbstractEnemyBrain : MonoBehaviour
    {
        private enum State { Idle, Pursue, Return }
        [SerializeField] private Transform target;
        [SerializeField, Min(1f)] private float detectionRange = 12f;
        [SerializeField, Min(0.5f)] private float loseRange = 18f;
        [SerializeField, Min(0.1f)] private float repathInterval = 0.25f;
        private NavMeshAgent agent;
        private Vector3 home;
        private State state;
        private float nextPathTime;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            home = transform.position;
        }

        private void Update()
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

            if (target != null)
            {
                float distance = Vector3.Distance(transform.position, target.position);
                if (state != State.Pursue && distance <= detectionRange) SetState(State.Pursue);
                else if (state == State.Pursue && distance > Mathf.Max(detectionRange, loseRange))
                    SetState(State.Return);
            }
            else if (state == State.Pursue) SetState(State.Return);

            if (Time.time < nextPathTime) return;
            nextPathTime = Time.time + Mathf.Max(0.1f, repathInterval);

            if (state == State.Pursue && target != null)
                agent.SetDestination(target.position);
            else if (state == State.Return && !agent.pathPending &&
                (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.1f))
            {
                SetState(State.Idle);
                agent.ResetPath();
            }
        }

        public void SetTarget(Transform value)
        {
            target = value;
            if (target == null && state == State.Pursue) SetState(State.Return);
        }

        private void SetState(State next)
        {
            if (state == next) return;
            state = next;
            nextPathTime = Time.time + Mathf.Max(0.1f, repathInterval);
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            if (state == State.Return) agent.SetDestination(home);
            else if (state == State.Pursue && target != null) agent.SetDestination(target.position);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.DrawWireSphere(transform.position, Mathf.Max(detectionRange, loseRange));
        }
    }
}