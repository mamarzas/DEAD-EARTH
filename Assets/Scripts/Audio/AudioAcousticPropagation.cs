using UnityEngine;

namespace DeadEarth.Audio
{
    /// <summary>
    /// Optional per-collider acoustic material. Attach it to doors, walls, windows,
    /// foliage volumes or large props to author how much sound crosses that surface.
    /// Transmission is linear energy passed through the obstacle (0 = sealed, 1 = open).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioAcousticSurface : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float transmission = 0.22f;
        [SerializeField, Range(250f, 20000f)] private float lowPassHz = 1800f;

        public float Transmission => Mathf.Clamp01(transmission);
        public float LowPassHz => Mathf.Clamp(lowPassHz, 250f, 20000f);

        public void Configure(float newTransmission, float newLowPassHz)
        {
            transmission = Mathf.Clamp01(newTransmission);
            lowPassHz = Mathf.Clamp(newLowPassHz, 250f, 20000f);
        }
    }

    public enum AcousticStimulusKind
    {
        Generic, Footstep, Landing, Weapon, Impact
    }

    public struct AudioAcousticSample
    {
        public readonly float Transmission;
        public readonly float LowPassHz;
        public readonly int OccludedRays;

        public bool IsOccluded => OccludedRays > 0;

        public AudioAcousticSample(float transmission, float lowPassHz, int occludedRays)
        {
            Transmission = Mathf.Clamp01(transmission);
            LowPassHz = Mathf.Clamp(lowPassHz, 250f, 20000f);
            OccludedRays = Mathf.Max(0, occludedRays);
        }

        public static AudioAcousticSample Open => new AudioAcousticSample(1f, 20000f, 0);
    }

    /// <summary>
    /// Shared propagation query for rendering and AI hearing. Three short offset rays
    /// avoid treating a tiny pillar as a sealed wall, while the nearest two real blockers
    /// on each ray contribute material-specific transmission and spectral absorption.
    /// Uses a static NonAlloc hit buffer; callers run on Unity's main thread.
    /// </summary>
    public static class AudioAcousticPropagation
    {
        private const int RayCount = 3;
        private const int MaxBlockersPerRay = 2;
        private const float EndpointPadding = 0.12f;
        private static readonly RaycastHit[] Hits = new RaycastHit[24];

        public static AudioAcousticSample Evaluate(
            Vector3 listenerPosition,
            Vector3 sourcePosition,
            Transform listenerRoot,
            Transform sourceRoot,
            LayerMask obstructionMask,
            float raySpread = 0.075f)
        {
            return Evaluate(
                listenerPosition, sourcePosition, listenerRoot, listenerRoot,
                sourceRoot, obstructionMask, raySpread);
        }

        public static AudioAcousticSample Evaluate(
            Vector3 listenerPosition,
            Vector3 sourcePosition,
            Transform listenerOrientation,
            Transform listenerHierarchyRoot,
            Transform sourceRoot,
            LayerMask obstructionMask,
            float raySpread = 0.075f)
        {
            Vector3 mainDelta = sourcePosition - listenerPosition;
            float mainDistance = mainDelta.magnitude;
            if (mainDistance <= 0.25f)
                return AudioAcousticSample.Open;

            Vector3 direction = mainDelta / mainDistance;
            Vector3 right = listenerOrientation ? listenerOrientation.right : Vector3.Cross(Vector3.up, direction);
            right = Vector3.ProjectOnPlane(right, direction);
            if (right.sqrMagnitude < 0.0001f)
                right = Vector3.Cross(direction, Vector3.forward);
            if (right.sqrMagnitude < 0.0001f)
                right = Vector3.right;
            right.Normalize();

            float transmissionTotal = 0f;
            float cutoffTotal = 0f;
            int blockedRays = 0;
            float maxRayDistance = Mathf.Max(0.05f, mainDistance - EndpointPadding);

            for (int ray = 0; ray < RayCount; ray++)
            {
                Vector3 offset = ray == 0 ? Vector3.zero :
                    ray == 1 ? right * raySpread : -right * raySpread;
                Vector3 origin = listenerPosition + offset;
                Vector3 delta = sourcePosition - origin;
                float distance = delta.magnitude;
                if (distance <= 0.05f)
                {
                    transmissionTotal += 1f;
                    cutoffTotal += 20000f;
                    continue;
                }

                Vector3 rayDirection = delta / distance;
                int hitCount = Physics.RaycastNonAlloc(
                    origin,
                    rayDirection,
                    Hits,
                    Mathf.Min(maxRayDistance, distance - EndpointPadding),
                    obstructionMask,
                    QueryTriggerInteraction.Ignore);

                float pathTransmission = 1f;
                float pathCutoff = 20000f;
                float previousHitDistance = -1f;
                int pathBlockers = 0;

                for (int blocker = 0; blocker < MaxBlockersPerRay; blocker++)
                {
                    int nearestIndex = -1;
                    float nearestDistance = float.PositiveInfinity;

                    for (int i = 0; i < hitCount; i++)
                    {
                        Collider candidate = Hits[i].collider;
                        if (!candidate || candidate.isTrigger)
                            continue;
                        if (IsInside(candidate.transform, listenerHierarchyRoot) ||
                            IsInside(candidate.transform, sourceRoot))
                            continue;

                        float candidateDistance = Hits[i].distance;
                        if (candidateDistance <= previousHitDistance + 0.015f ||
                            candidateDistance >= nearestDistance)
                            continue;

                        nearestDistance = candidateDistance;
                        nearestIndex = i;
                    }

                    if (nearestIndex < 0)
                        break;

                    RaycastHit hit = Hits[nearestIndex];
                    previousHitDistance = hit.distance;
                    ResolveSurface(hit.collider, out float surfaceTransmission, out float surfaceCutoff);
                    pathTransmission *= surfaceTransmission;
                    pathCutoff = Mathf.Min(pathCutoff, surfaceCutoff);
                    pathBlockers++;
                }

                if (pathBlockers > 0)
                    blockedRays++;

                transmissionTotal += pathTransmission;
                cutoffTotal += pathCutoff;
            }

            return new AudioAcousticSample(
                transmissionTotal / RayCount,
                cutoffTotal / RayCount,
                blockedRays);
        }

        private static bool IsInside(Transform candidate, Transform root)
        {
            return root && candidate && (candidate == root || candidate.IsChildOf(root));
        }

        private static void ResolveSurface(Collider collider, out float transmission, out float lowPassHz)
        {
            AudioAcousticSurface authored = collider.GetComponent<AudioAcousticSurface>();
            if (!authored)
                authored = collider.GetComponentInParent<AudioAcousticSurface>();

            if (authored)
            {
                transmission = authored.Transmission;
                lowPassHz = authored.LowPassHz;
                return;
            }

            string material = collider.sharedMaterial ? collider.sharedMaterial.name : string.Empty;
            string key = (material + " " + collider.tag + " " + collider.name).ToLowerInvariant();

            // Conservative built-in material heuristics. A level artist can override
            // any of these values with AudioAcousticSurface on the collider or its parent.
            if (key.Contains("concrete") || key.Contains("cement") || key.Contains("brick") ||
                key.Contains("basalt") || key.Contains("stone") || key.Contains("rock"))
            {
                transmission = 0.075f;
                lowPassHz = 850f;
            }
            else if (key.Contains("metal") || key.Contains("steel") || key.Contains("iron"))
            {
                transmission = 0.09f;
                lowPassHz = 1050f;
            }
            else if (key.Contains("wood") || key.Contains("timber") || key.Contains("plywood"))
            {
                transmission = 0.24f;
                lowPassHz = 1750f;
            }
            else if (key.Contains("glass") || key.Contains("window"))
            {
                transmission = 0.38f;
                lowPassHz = 2850f;
            }
            else if (key.Contains("leaf") || key.Contains("leaves") || key.Contains("foliage") ||
                key.Contains("bush") || key.Contains("grass"))
            {
                transmission = 0.76f;
                lowPassHz = 6800f;
            }
            else if (key.Contains("fabric") || key.Contains("curtain") || key.Contains("canvas"))
            {
                transmission = 0.58f;
                lowPassHz = 4200f;
            }
            else
            {
                transmission = 0.34f;
                lowPassHz = 2450f;
            }
        }
    }
}