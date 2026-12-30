using UnityEngine;

namespace DeadEarth.Combat
{
    /// <summary>
    /// Identifies acoustic stimuli emitted by the actual player actor. World props,
    /// unknown environmental emitters and other NPCs can still be heard and investigated,
    /// but must not train the player's actor-local acoustic behavior model.
    /// </summary>
    public static class EnemyAcousticSourceRules
    {
        public static bool IsPlayerSource(Transform source)
        {
            if (!source) return false;
            return source.GetComponentInParent<ThirdPersonExplorer>() != null;
        }
    }
}
