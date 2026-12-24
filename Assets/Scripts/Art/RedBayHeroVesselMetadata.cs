using UnityEngine;

namespace DeadEarth.Art
{
    /// <summary>
    /// Runtime identity and scale metadata for the Red Bay Caspian hero vessel.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RedBayHeroVesselMetadata : MonoBehaviour
    {
        public string assetId = "RED_BAY_CASPIAN_FISHING_VESSEL_R08";
        public string artRevision = "R08";
        [Min(0.1f)] public float lengthMeters = 7.47f;
        [Min(0.1f)] public float beamMeters = 2.38f;
        [Min(0.1f)] public float maxHeightMeters = 4.9f;
        public string forwardAxis = "+X";
        public bool isStaticEnvironmentAsset = true;
    }
}
