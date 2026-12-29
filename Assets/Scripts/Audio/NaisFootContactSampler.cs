using UnityEngine;
using DeadEarth.Characters;

namespace DeadEarth.Audio
{
    public struct NaisFootContactSample
    {
        public readonly Vector3 Position;
        public readonly Vector3 Normal;
        public readonly string SurfaceId;
        public readonly float LoudnessScale;
        public readonly float FootToSurfaceMeters;

        public NaisFootContactSample(
            Vector3 position, Vector3 normal, string surfaceId,
            float loudnessScale, float footToSurfaceMeters)
        {
            Position = position;
            Normal = normal;
            SurfaceId = surfaceId;
            LoudnessScale = Mathf.Clamp(loudnessScale, 0.25f, 2f);
            FootToSurfaceMeters = Mathf.Max(0f, footToSurfaceMeters);
        }
    }

    /// <summary>
    /// Samples an animated foot against world collision geometry. Ignores all colliders
    /// inside the actor hierarchy and rejects non-walkable slopes and feet still in swing.
    /// The static hit buffer is safe for the current single-threaded Unity physics pipeline.
    /// </summary>
    public static class NaisFootContactSampler
    {
        private const int HitCapacity = 16;
        private const float SphereRadiusMeters = 0.045f;
        private const float OriginLiftMeters = 0.16f;
        private const float MaxSlopeNormalY = 0.48f;
        private const float HumanoidMaxFootHeight = 0.31f;
        private const float QuadrupedMaxFootHeight = 0.24f;
        private static readonly RaycastHit[] Hits = new RaycastHit[HitCapacity];

        public static bool TrySample(
            Transform actorRoot,
            Transform foot,
            ActorSpecies species,
            out NaisFootContactSample sample)
        {
            sample = default;
            NaisAudioTelemetry.RecordFootContactQuery();
            if (!actorRoot || !foot || foot == actorRoot || foot.IsChildOf(actorRoot) == false)
            {
                NaisAudioTelemetry.RecordFootContactRejected();
                return false;
            }

            Vector3 origin = foot.position + Vector3.up * OriginLiftMeters;
            float maxDistance = species == ActorSpecies.Quadruped ? 0.48f : 0.54f;
            int count = Physics.SphereCastNonAlloc(
                origin, SphereRadiusMeters, Vector3.down, Hits, maxDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count >= Hits.Length)
                NaisAudioTelemetry.RecordFootContactBufferSaturated();

            int bestIndex = -1;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = Hits[i];
                Collider collider = candidate.collider;
                if (!collider || collider.isTrigger ||
                    collider.transform == actorRoot || collider.transform.IsChildOf(actorRoot))
                    continue;
                if (candidate.normal.y < MaxSlopeNormalY || candidate.distance >= bestDistance)
                    continue;

                float footHeight = Vector3.Dot(foot.position - candidate.point, candidate.normal);
                float maxFootHeight = species == ActorSpecies.Quadruped
                    ? QuadrupedMaxFootHeight : HumanoidMaxFootHeight;
                if (footHeight < -0.025f || footHeight > maxFootHeight)
                    continue;

                bestIndex = i;
                bestDistance = candidate.distance;
            }

            if (bestIndex < 0)
            {
                NaisAudioTelemetry.RecordFootContactRejected();
                return false;
            }

            RaycastHit hit = Hits[bestIndex];
            ResolveSurface(hit.collider, out string surfaceId, out float loudnessScale);
            sample = new NaisFootContactSample(
                hit.point + hit.normal * 0.012f,
                hit.normal,
                surfaceId,
                loudnessScale,
                Vector3.Dot(foot.position - hit.point, hit.normal));
            NaisAudioTelemetry.RecordFootContactAccepted();
            return true;
        }

        public static void ResolveSurface(Collider collider, out string surfaceId, out float loudnessScale)
        {
            surfaceId = "forest_soil";
            loudnessScale = 0.78f;
            if (!collider) return;

            AudioAcousticSurface authored = collider.GetComponent<AudioAcousticSurface>();
            if (!authored) authored = collider.GetComponentInParent<AudioAcousticSurface>();

            string material = collider.sharedMaterial ? collider.sharedMaterial.name : string.Empty;
            string key = (material + " " + collider.tag + " " + collider.name).ToLowerInvariant();
            if (authored && !string.IsNullOrWhiteSpace(authored.FootstepSurfaceId))
            {
                surfaceId = authored.FootstepSurfaceId.Trim().ToLowerInvariant();
                loudnessScale = SurfaceLoudness(surfaceId) * authored.FootstepLoudnessScale;
                loudnessScale = Mathf.Clamp(loudnessScale, 0.25f, 2f);
                return;
            }

            if (key.Contains("water")) surfaceId = "shallow_water";
            else if (key.Contains("snow")) surfaceId = "snow";
            else if (key.Contains("sand") || key.Contains("beach")) surfaceId = "sand";
            else if (key.Contains("mud") || key.Contains("wetsoil") || key.Contains("wet soil")) surfaceId = "mud";
            else if (key.Contains("wood") || key.Contains("timber") || key.Contains("plank")) surfaceId = "wood";
            else if (key.Contains("metal") || key.Contains("steel") || key.Contains("iron")) surfaceId = "metal";
            else if (key.Contains("concrete") || key.Contains("cement")) surfaceId = "concrete";
            else if (key.Contains("cave")) surfaceId = "cave";
            else if (key.Contains("leaf") || key.Contains("leaves")) surfaceId = key.Contains("wet") ? "leaves_wet" : "leaves_dry";
            else if (key.Contains("grass")) surfaceId = "grass";
            else if (key.Contains("stone") || key.Contains("rock") || key.Contains("basalt") || key.Contains("gravel")) surfaceId = "stone";
            else if (key.Contains("industrial") || key.Contains("factory")) surfaceId = "industrial";
            else if (key.Contains("soil") || key.Contains("dirt") || key.Contains("earth")) surfaceId = "forest_soil";

            loudnessScale = SurfaceLoudness(surfaceId);
            if (authored)
                loudnessScale = Mathf.Clamp(loudnessScale * authored.FootstepLoudnessScale, 0.25f, 2f);
        }

        private static float SurfaceLoudness(string surfaceId)
        {
            return (surfaceId ?? string.Empty).ToLowerInvariant() switch
            {
                "grass" or "leaves_dry" or "leaves_wet" => 0.66f,
                "mud" => 0.62f,
                "forest_soil" => 0.76f,
                "sand" => 0.82f,
                "snow" => 0.72f,
                "wood" => 0.92f,
                "metal" or "industrial" => 1.18f,
                "concrete" => 1.04f,
                "stone" or "cave" => 1.08f,
                "shallow_water" => 1.13f,
                _ => 0.82f
            };
        }
    }
}