using System;

namespace DeadEarth.Combat
{
    public enum Mission0101Phase
    {
        Awakening = 0,
        Survival = 1,
        Preparation = 2,
        FirstContact = 3,
        NorthApproach = 4,
        Relay = 5
    }

    /// <summary>
    /// Spatial encounter gates for the Red Bay opening mission.
    /// These rules keep the shoreline readable while making each patrol group
    /// perceptive only when the player reaches its authored sector.
    /// </summary>
    public static class Mission0101EncounterRules
    {
        public static Mission0101Phase ResolvePhase(
            bool radioComplete,
            bool medicalObjectiveComplete,
            bool cacheComplete,
            bool relayComplete,
            float playerZ,
            float distanceToRelay)
        {
            if (!radioComplete) return Mission0101Phase.Awakening;
            if (!medicalObjectiveComplete) return Mission0101Phase.Survival;
            if (!cacheComplete) return Mission0101Phase.Preparation;

            if (relayComplete || distanceToRelay <= 8f)
                return Mission0101Phase.Relay;
            if (playerZ >= 56f)
                return Mission0101Phase.NorthApproach;
            if (playerZ >= 33f)
                return Mission0101Phase.FirstContact;

            return Mission0101Phase.Preparation;
        }

        public static bool IsPatrolEligible(
            string patrolId,
            float playerZ,
            float distanceSquared,
            bool shorelineCacheSecured,
            bool coastalRelayResolved,
            bool previouslyEligible = false)
        {
            if (string.IsNullOrWhiteSpace(patrolId) ||
                float.IsNaN(playerZ) || float.IsInfinity(playerZ) ||
                float.IsNaN(distanceSquared) || float.IsInfinity(distanceSquared) ||
                distanceSquared < 0f)
                return false;

            float minimumPlayerZ;
            float maximumDistance;
            bool requiresCache;
            bool requiresRelay;
            if (!TryGetGate(patrolId, out minimumPlayerZ, out maximumDistance,
                out requiresCache, out requiresRelay))
                return false;

            if (requiresCache && !shorelineCacheSecured) return false;
            if (requiresRelay && !coastalRelayResolved) return false;

            // Use a wider release boundary than the acquisition boundary. This
            // avoids rapid enable/disable oscillation when the player rides the
            // edge of a patrol's sight sector or steps around a terrain contour.
            float hysteresis = previouslyEligible ? 4f : 0f;
            if (playerZ < minimumPlayerZ - hysteresis) return false;
            float effectiveRadius = maximumDistance + hysteresis;
            return distanceSquared <= effectiveRadius * effectiveRadius;
        }

        public static bool TryGetGate(
            string patrolId,
            out float minimumPlayerZ,
            out float maximumDistance,
            out bool requiresCache,
            out bool requiresRelay)
        {
            minimumPlayerZ = 0f;
            maximumDistance = 0f;
            requiresCache = false;
            requiresRelay = false;

            switch (patrolId)
            {
                // Southern shoreline sweep: deliberately held back until the
                // player has recovered the cache and has a meaningful route choice.
                case "beach.c":
                case "beach.d":
                    minimumPlayerZ = 33f;
                    maximumDistance = 26f;
                    requiresCache = true;
                    return true;

                // Wreck-line observers enter the encounter in a second beat.
                case "beach.a":
                    minimumPlayerZ = 42f;
                    maximumDistance = 31f;
                    requiresCache = true;
                    return true;
                case "beach.b":
                    minimumPlayerZ = 53f;
                    maximumDistance = 34f;
                    requiresCache = true;
                    return true;

                // Ridge trackers watch the transition from shore to forest.
                case "ridge.b":
                    minimumPlayerZ = 75f;
                    maximumDistance = 33f;
                    requiresCache = true;
                    return true;
                case "ridge.a":
                    minimumPlayerZ = 96f;
                    maximumDistance = 35f;
                    requiresCache = true;
                    return true;

                // These units are behind the coastal story reveal. Reaching their
                // sector is not sufficient until the relay evidence is archived.
                case "forest.a":
                    minimumPlayerZ = 108f;
                    maximumDistance = 34f;
                    requiresRelay = true;
                    return true;
                case "station.d":
                    minimumPlayerZ = 126f;
                    maximumDistance = 31f;
                    requiresRelay = true;
                    return true;
                case "station.a":
                    minimumPlayerZ = 132f;
                    maximumDistance = 32f;
                    requiresRelay = true;
                    return true;
                case "station.b":
                    minimumPlayerZ = 145f;
                    maximumDistance = 32f;
                    requiresRelay = true;
                    return true;
                case "station.c":
                    minimumPlayerZ = 155f;
                    maximumDistance = 32f;
                    requiresRelay = true;
                    return true;
                case "forest.b":
                    minimumPlayerZ = 172f;
                    maximumDistance = 34f;
                    requiresRelay = true;
                    return true;

                // River interdiction is staged by actual downstream approach,
                // rather than waking the entire five-agent group at once.
                case "river.a":
                    minimumPlayerZ = 192f;
                    maximumDistance = 34f;
                    requiresRelay = true;
                    return true;
                case "river.e":
                    minimumPlayerZ = 207f;
                    maximumDistance = 33f;
                    requiresRelay = true;
                    return true;
                case "river.b":
                    minimumPlayerZ = 224f;
                    maximumDistance = 34f;
                    requiresRelay = true;
                    return true;
                case "river.c":
                    minimumPlayerZ = 246f;
                    maximumDistance = 35f;
                    requiresRelay = true;
                    return true;
                case "river.d":
                    minimumPlayerZ = 258f;
                    maximumDistance = 35f;
                    requiresRelay = true;
                    return true;
                default:
                    return false;
            }
        }
    }
}
