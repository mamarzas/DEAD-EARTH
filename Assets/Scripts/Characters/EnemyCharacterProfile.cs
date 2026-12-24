using System;
using UnityEngine;

namespace DeadEarth.Characters
{
    public enum EnemyCalloutKind { Suspicion, Contact, Wounded, Lost }

    [Serializable]
    public sealed class EnemyCharacterProfile
    {
        public string id, callSign, displayNameEn, displayNameFa;
        public string biographyEn, biographyFa, taskEn, taskFa, behaviorStyle, portraitResource;

        // Narrative and organizational identity. Archetype is a role/visual template;
        // this profile is the individual actor instance.
        public string archetypeId, squadId, commandGroupId, knowledgeTier;
        public string experienceBand, routineStyle, relationshipGroup;
        public bool isBoss, isCommander;

        // Existing combat and tactical tuning.
        public float healthScale = 1f, damageScale = 1f, speedScale = 1f;
        public float sightScale = 1f, hearingScale = 1f, attackIntervalScale = 1f, spreadScale = 1f;
        public float coverBias, flankBias, advanceBias, retreatBias;

        // Bounded personality inputs. Values are clamped by the runtime brain.
        public float vigilanceScale = 1f;
        public float patienceScale = 1f;
        public float memoryScale = 1f;
        public float listeningScale = 1f;
        public float communicationBias = 1f;
        public float riskTolerance = 0.5f;
        public float teamTrust = 0.8f;

        // Deterministic patrol micro-routine pauses use existing Look/Listen clips.
        public float routinePauseMin = 1.1f;
        public float routinePauseMax = 2.8f;

        public string suspiciousEn, suspiciousFa, contactEn, contactFa;
        public string woundedEn, woundedFa, lostEn, lostFa;

        public string DisplayName(bool fa) =>
            fa
                ? (string.IsNullOrWhiteSpace(displayNameFa) ? callSign : displayNameFa)
                : (string.IsNullOrWhiteSpace(displayNameEn) ? callSign : displayNameEn);

        public string Callout(EnemyCalloutKind kind, bool fa) => kind switch
        {
            EnemyCalloutKind.Suspicion => fa ? suspiciousFa : suspiciousEn,
            EnemyCalloutKind.Contact => fa ? contactFa : contactEn,
            EnemyCalloutKind.Wounded => fa ? woundedFa : woundedEn,
            EnemyCalloutKind.Lost => fa ? lostFa : lostEn,
            _ => string.Empty
        };
    }

    [Serializable]
    public sealed class EnemyCharacterProfileBook
    {
        public int version = 1;
        public EnemyCharacterProfile[] profiles = Array.Empty<EnemyCharacterProfile>();

        public static EnemyCharacterProfileBook Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new EnemyCharacterProfileBook();

            EnemyCharacterProfileBook book = JsonUtility.FromJson<EnemyCharacterProfileBook>(json);
            return book == null || book.profiles == null
                ? new EnemyCharacterProfileBook()
                : book;
        }

        public EnemyCharacterProfile Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || profiles == null)
                return null;

            for (int i = 0; i < profiles.Length; i++)
            {
                if (profiles[i] != null && profiles[i].id == id)
                    return profiles[i];
            }
            return null;
        }
    }

    public readonly struct EnemyCallout
    {
        public readonly string ProfileId, SpeakerEn, SpeakerFa, PortraitResource, TextEn, TextFa;
        public readonly Vector3 Position;
        public readonly float AudibleRange, Duration;
        public readonly EnemyCalloutKind Kind;

        public EnemyCallout(EnemyCharacterProfile profile, EnemyCalloutKind kind,
            Vector3 position, float range, float duration)
        {
            ProfileId = profile != null ? profile.id : string.Empty;
            SpeakerEn = profile != null ? profile.displayNameEn : "Blacktide";
            SpeakerFa = profile != null ? profile.displayNameFa : "بلک‌تاید";
            PortraitResource = profile != null ? profile.portraitResource : "Sentry";
            TextEn = profile != null ? profile.Callout(kind, false) : string.Empty;
            TextFa = profile != null ? profile.Callout(kind, true) : string.Empty;
            Position = position;
            AudibleRange = Mathf.Max(0f, range);
            Duration = Mathf.Clamp(duration, 1f, 5f);
            Kind = kind;
        }
    }
}