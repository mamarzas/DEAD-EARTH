using UnityEngine;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Optional authored hand-contact anchors on an interaction prop or socket.
    /// Runtime IK does not infer hand positions from mesh bounds or pivots.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActorInteractionIKTarget : MonoBehaviour
    {
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;
        [SerializeField] private Transform leftElbowHint;
        [SerializeField] private Transform rightElbowHint;

        public Transform LeftHand => leftHand;
        public Transform RightHand => rightHand;
        public Transform LeftElbowHint => leftElbowHint;
        public Transform RightElbowHint => rightElbowHint;
    }
}
