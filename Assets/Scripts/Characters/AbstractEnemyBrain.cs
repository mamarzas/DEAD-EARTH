using UnityEngine;
using UnityEngine.AI;

namespace DeadEarth.Characters
{
    /// <summary>Simple game-facing perception and pursuit state machine; requires a baked NavMesh.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class AbstractEnemyBrain : MonoBehaviour
    {
        private enum State { Idle, Investigate, Pursue, Return }
        [SerializeField] private Transform target;
        [SerializeField, Min(1f)] private float detectionRange = 12f;
        [SerializeField, Min(0.5f)] private float loseRange = 18f;
        [SerializeField, Min(0.1f)] private float repathInterval = 0.25f;
        private NavMeshAgent agent;
        private Vector3 home;
        private State state;
        private float nextPathTime;

        private void Awake() { agent = GetComponent<NavMeshAgent>(); home = transform.position; }
        public void SetTarget(Transform value) { target = value; }

        private void Update()
        {
            if (target == null) { SetState(State.Return); }
            else
            {
                float distance = Vector3.Distance(transform.position, target.position);
                if (state != State.Pursue && distance <= detectionRange) SetState(State.Pursue);
                else if (state == State.Pursue && distance > loseRange) SetState(State.Return);
            }

            if (Time.time < nextPathTime) return;
            nextPathTime = Time.time + repathInterval;
            if (state == State.Pursue && target != null) agent.SetDestination(target.position);
            else if (state == State.Return) agent.SetDestination(home);
            if (state == State.Return && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f)
                SetState(State.Idle);
        }

        private void SetState(State next) { state = next; }
        private void OnDrawGizmosSelected() { Gizmos.DrawWireSphere(transform.position, detectionRange); }
    }
}