using UnityEngine;
using UnityEngine.AI;
using DeadEarth.Combat;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Drives the imported one-clip zombie walk cycle from a NavMeshAgent.
    /// It deliberately does not pretend that a walk-only source contains idle,
    /// attack, hit-reaction or death animation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ZombieWalkAnimatorDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private NavMeshAgent agent;
        [SerializeField, Min(0.1f)] private float authoredWalkMetersPerSecond = 1.35f;
        [SerializeField, Min(0.1f)] private float previewSpeed = 1f;
        [SerializeField] private bool previewWalkInPlace;
        [SerializeField] private string walkStateName = "Walk";

        private int walkStateHash;
        private int walkShortHash;
        private bool wasMoving;
        private EnemyCombatBrain combatBrain;

        private void Awake()
        {
            ResolveReferences();
            ResolveWalkStateHash();
            if (animator && animator.runtimeAnimatorController && walkStateHash != 0)
            {
                animator.applyRootMotion = false;
                animator.Play(walkStateHash, 0, 0f);
                animator.speed = 0f;
            }
        }

        private void OnValidate()
        {
            authoredWalkMetersPerSecond = Mathf.Max(0.1f, authoredWalkMetersPerSecond);
            previewSpeed = Mathf.Clamp(previewSpeed, 0.1f, 2f);
            if (string.IsNullOrWhiteSpace(walkStateName))
                walkStateName = "Walk";
        }

        private void Update()
        {
            if (!combatBrain) combatBrain = GetComponent<EnemyCombatBrain>();
            if (combatBrain) return;
            if (!animator || !animator.runtimeAnimatorController)
                return;
            if (walkStateHash == 0) ResolveWalkStateHash();
            if (walkStateHash == 0) return;

            if (previewWalkInPlace)
            {
                AnimatorStateInfo previewState = animator.GetCurrentAnimatorStateInfo(0);
                if (previewState.shortNameHash != walkShortHash &&
                    previewState.fullPathHash != walkStateHash)
                    animator.Play(walkStateHash, 0, 0f);
                animator.speed = Mathf.Clamp(previewSpeed, 0.1f, 2f);
                wasMoving = true;
                return;
            }

            float velocity = agent && agent.enabled && agent.isOnNavMesh
                ? agent.velocity.magnitude
                : 0f;
            float playbackSpeed = CalculatePlaybackSpeed(
                velocity, authoredWalkMetersPerSecond);

            if (playbackSpeed <= 0f)
            {
                if (wasMoving)
                    animator.Play(walkStateHash, 0, 0f);
                animator.speed = 0f;
                wasMoving = false;
                return;
            }

            if (!wasMoving)
                animator.Play(walkStateHash, 0, 0f);

            animator.speed = playbackSpeed;
            wasMoving = true;
        }

        public void Configure(Animator targetAnimator, NavMeshAgent targetAgent)
        {
            animator = targetAnimator;
            agent = targetAgent;
            ResolveWalkStateHash();
        }

        public void SetPreviewWalkInPlace(bool enabled, float speed = 1f)
        {
            previewWalkInPlace = enabled;
            previewSpeed = Mathf.Clamp(speed, 0.1f, 2f);
        }

        /// <summary>Maps world velocity to animation playback speed without NaN propagation.</summary>
        public static float CalculatePlaybackSpeed(float velocity, float authoredSpeed)
        {
            if (float.IsNaN(velocity) || float.IsInfinity(velocity) ||
                float.IsNaN(authoredSpeed) || float.IsInfinity(authoredSpeed) ||
                velocity <= 0.05f || authoredSpeed < 0.1f)
                return 0f;

            return Mathf.Clamp(velocity / authoredSpeed, 0.45f, 1.65f);
        }

        private void ResolveWalkStateHash()
        {
            walkShortHash = Animator.StringToHash(walkStateName);
            int fullPathHash = Animator.StringToHash("Base Layer." + walkStateName);
            walkStateHash = 0;
            if (!animator || !animator.runtimeAnimatorController) return;
            if (animator.HasState(0, fullPathHash)) walkStateHash = fullPathHash;
            else if (animator.HasState(0, walkShortHash)) walkStateHash = walkShortHash;
        }

        private void ResolveReferences()
        {
            if (!animator) animator = GetComponentInChildren<Animator>(true);
            if (!agent) agent = GetComponent<NavMeshAgent>();
        }
    }
}