using System;
using System.Collections.Generic;
using DeadEarth.Characters;
using UnityEngine;

namespace DeadEarth.Encounters
{
    [Serializable]
    public sealed class QuarantineDocksEncounterPoint
    {
        public float x;
        public float y;
        public float z;

        public Vector3 Position => new Vector3(x, y, z);

        public bool IsFinite =>
            !float.IsNaN(x) && !float.IsInfinity(x) &&
            !float.IsNaN(y) && !float.IsInfinity(y) &&
            !float.IsNaN(z) && !float.IsInfinity(z);
    }

    [Serializable]
    public sealed class QuarantineDocksEncounterHostileSpawn
    {
        public string patrolId;
        public string profileId;
        public string model;
        public QuarantineDocksEncounterPoint spawn;
        public QuarantineDocksEncounterPoint patrolEnd;
    }

    [Serializable]
    public sealed class QuarantineDocksEncounterWave
    {
        public string id;
        public string trigger;
        public QuarantineDocksEncounterHostileSpawn[] hostiles =
            Array.Empty<QuarantineDocksEncounterHostileSpawn>();
    }

    /// <summary>
    /// Versioned, Resource-backed authoring data for the non-campaign Quarantine Docks encounter.
    /// Profiles retain individual identity while squad and command-group membership is shared.
    /// </summary>
    [Serializable]
    public sealed class QuarantineDocksEncounterScenario
    {
        public int schemaVersion;
        public string scenarioId;
        public float highAlertThreshold;
        public float highAlertHoldSeconds;
        public QuarantineDocksEncounterPoint playerSpawn;
        public QuarantineDocksEncounterPoint signalRelay;
        public QuarantineDocksEncounterPoint detainee;
        public QuarantineDocksEncounterPoint extraction;
        public EnemyCharacterProfile[] profiles = Array.Empty<EnemyCharacterProfile>();
        public QuarantineDocksEncounterWave[] waves = Array.Empty<QuarantineDocksEncounterWave>();

        public static QuarantineDocksEncounterScenario Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("Encounter scenario JSON is empty.", nameof(json));

            QuarantineDocksEncounterScenario scenario =
                JsonUtility.FromJson<QuarantineDocksEncounterScenario>(json);
            if (scenario == null)
                throw new InvalidOperationException("Unity could not deserialize the Quarantine Docks scenario.");

            string error = scenario.Validate();
            if (!string.IsNullOrEmpty(error))
                throw new InvalidOperationException("Invalid Quarantine Docks scenario: " + error);

            return scenario;
        }

        public string Validate()
        {
            if (schemaVersion != 2)
                return "Unsupported schemaVersion " + schemaVersion + "; expected 2.";
            if (!string.Equals(scenarioId, "qd-encounter-lab-v3", StringComparison.Ordinal))
                return "scenarioId must be qd-encounter-lab-v3.";
            if (!IsFinite(highAlertThreshold) || highAlertThreshold < 50f || highAlertThreshold > 95f)
                return "highAlertThreshold must be finite and between 50 and 95.";
            if (!IsFinite(highAlertHoldSeconds) || highAlertHoldSeconds < 1f || highAlertHoldSeconds > 10f)
                return "highAlertHoldSeconds must be finite and between 1 and 10 seconds.";
            if (!IsValidPoint(playerSpawn) || !IsValidPoint(signalRelay) ||
                !IsValidPoint(detainee) || !IsValidPoint(extraction))
                return "Player spawn and all three objective points must contain finite coordinates.";
            if (profiles == null || profiles.Length < 2)
                return "At least two tactical character profiles are required.";
            if (waves == null || waves.Length < 3)
                return "At least three encounter waves are required, including high-alert interdiction.";

            HashSet<string> profileIds = new HashSet<string>(StringComparer.Ordinal);
            string sharedSquadId = null;
            string sharedCommandGroupId = null;
            int commanderCount = 0;
            for (int i = 0; i < profiles.Length; i++)
            {
                EnemyCharacterProfile profile = profiles[i];
                if (profile == null || string.IsNullOrWhiteSpace(profile.id) ||
                    string.IsNullOrWhiteSpace(profile.callSign) ||
                    string.IsNullOrWhiteSpace(profile.squadId) ||
                    string.IsNullOrWhiteSpace(profile.commandGroupId))
                    return "Every profile needs a unique id, callSign, squadId and commandGroupId.";
                if (!profileIds.Add(profile.id))
                    return "Duplicate enemy profile ID: " + profile.id + ".";
                if (sharedSquadId == null)
                {
                    sharedSquadId = profile.squadId;
                    sharedCommandGroupId = profile.commandGroupId;
                }
                else if (!string.Equals(sharedSquadId, profile.squadId, StringComparison.Ordinal) ||
                         !string.Equals(sharedCommandGroupId, profile.commandGroupId, StringComparison.Ordinal))
                {
                    return "Encounter profiles must share one squadId and one commandGroupId.";
                }
                if (profile.isCommander) commanderCount++;
                if (string.IsNullOrWhiteSpace(profile.displayNameEn) ||
                    string.IsNullOrWhiteSpace(profile.displayNameFa) ||
                    string.IsNullOrWhiteSpace(profile.contactEn) ||
                    string.IsNullOrWhiteSpace(profile.contactFa) ||
                    string.IsNullOrWhiteSpace(profile.suspiciousEn) ||
                    string.IsNullOrWhiteSpace(profile.suspiciousFa))
                    return "Profile " + profile.id + " is missing bilingual identity or callout text.";
                if (!IsFinite01(profile.riskTolerance) || !IsFinite01(profile.teamTrust))
                    return "Profile " + profile.id + " has non-finite/out-of-range risk or team-trust values.";
            }

            HashSet<string> waveIds = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> triggers = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> patrolIds = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> usedProfileIds = new HashSet<string>(StringComparer.Ordinal);
            bool hasStart = false;
            bool hasDetaineeRelease = false;
            bool hasHighAlert = false;

            for (int i = 0; i < waves.Length; i++)
            {
                QuarantineDocksEncounterWave wave = waves[i];
                if (wave == null || string.IsNullOrWhiteSpace(wave.id) ||
                    string.IsNullOrWhiteSpace(wave.trigger) ||
                    wave.hostiles == null || wave.hostiles.Length == 0)
                    return "Every wave needs an id, trigger and at least one hostile.";
                if (!waveIds.Add(wave.id))
                    return "Duplicate wave ID: " + wave.id + ".";
                if (!triggers.Add(wave.trigger))
                    return "Duplicate wave trigger: " + wave.trigger + ".";
                hasStart |= wave.trigger == "on_start";
                hasDetaineeRelease |= wave.trigger == "detainee_released";
                hasHighAlert |= wave.trigger == "high_alert";
                if (wave.trigger != "on_start" &&
                    wave.trigger != "detainee_released" &&
                    wave.trigger != "high_alert")
                    return "Unsupported wave trigger: " + wave.trigger + ".";

                for (int hostileIndex = 0; hostileIndex < wave.hostiles.Length; hostileIndex++)
                {
                    QuarantineDocksEncounterHostileSpawn hostile = wave.hostiles[hostileIndex];
                    if (hostile == null || string.IsNullOrWhiteSpace(hostile.patrolId) ||
                        string.IsNullOrWhiteSpace(hostile.profileId))
                        return "Every hostile needs a patrolId and profileId.";
                    if (!patrolIds.Add(hostile.patrolId))
                        return "Duplicate patrol ID: " + hostile.patrolId + ".";
                    if (!usedProfileIds.Add(hostile.profileId))
                        return "A profile may identify only one spawned actor: " + hostile.profileId + ".";
                    if (FindProfile(hostile.profileId) == null)
                        return "Missing profile " + hostile.profileId + " for patrol " + hostile.patrolId + ".";
                    if (hostile.model != "Sentry" && hostile.model != "Warden")
                        return "Unsupported runtime model " + hostile.model + " for patrol " + hostile.patrolId + ".";
                    if (!IsValidPoint(hostile.spawn) || !IsValidPoint(hostile.patrolEnd))
                        return "Patrol " + hostile.patrolId + " has invalid spawn or patrol-end coordinates.";
                }
            }

            if (!hasStart || !hasDetaineeRelease || !hasHighAlert)
                return "Scenario must contain on_start, detainee_released and high_alert waves.";
            if (commanderCount != 1)
                return "The encounter squad must declare exactly one commander profile.";
            if (usedProfileIds.Count != profiles.Length)
                return "Every profile must be assigned to exactly one hostile actor.";
            return string.Empty;
        }

        public EnemyCharacterProfile FindProfile(string id)
        {
            if (profiles == null || string.IsNullOrWhiteSpace(id))
                return null;

            for (int i = 0; i < profiles.Length; i++)
            {
                if (profiles[i] != null && string.Equals(profiles[i].id, id, StringComparison.Ordinal))
                    return profiles[i];
            }
            return null;
        }

        public QuarantineDocksEncounterWave FindWave(string trigger)
        {
            if (waves == null || string.IsNullOrWhiteSpace(trigger))
                return null;

            for (int i = 0; i < waves.Length; i++)
            {
                if (waves[i] != null && string.Equals(waves[i].trigger, trigger, StringComparison.Ordinal))
                    return waves[i];
            }
            return null;
        }

        private static bool IsValidPoint(QuarantineDocksEncounterPoint point) =>
            point != null && point.IsFinite;

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool IsFinite01(float value) =>
            IsFinite(value) && value >= 0f && value <= 1f;
    }
}
