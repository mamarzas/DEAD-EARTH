using UnityEngine;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Authored support-hand anchors on a weapon prefab. Values must be calibrated
    /// per weapon; no transform offsets are generated from weapon bounds.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActorWeaponGripTargets : MonoBehaviour
    {
        [SerializeField] private Transform leftSupportHand;
        [SerializeField] private Transform leftElbowHint;

        public Transform LeftSupportHand => leftSupportHand;
        public Transform LeftElbowHint => leftElbowHint;
    }
}
