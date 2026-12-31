using System;
using System.Collections.Generic;
using DeadEarth.Characters;
using UnityEngine;

namespace DeadEarth.Combat
{
    public readonly struct EnemyIntelReport
    {
        public readonly Vector3 Position;
        public readonly float Confidence;
        public readonly int OriginRuntimeId;
        public readonly string SourceProfileId;
        public readonly float ObservedAt;
        public readonly float DeliveredAt;
        public readonly float ExpiresAt;
        public readonly EnemyEvidenceKind Kind;
        public readonly bool IsCommandRelay;

        public EnemyIntelReport(Vector3 position, float confidence, int originRuntimeId,
            string sourceProfileId, float observedAt, float deliveredAt, float expiresAt,
            EnemyEvidenceKind kind, bool isCommandRelay)
        {
            Position = position;
            Confidence = Mathf.Clamp01(confidence);
            OriginRuntimeId = originRuntimeId;
            SourceProfileId = sourceProfileId ?? string.Empty;
            ObservedAt = observedAt;
            DeliveredAt = deliveredAt;
            ExpiresAt = expiresAt;
            Kind = kind;
            IsCommandRelay = isCommandRelay;
        }
    }

    /// <summary>
    /// Scene-local radio and spacing coordinator. Individual actors publish evidence;
    /// squads receive delayed local reports; only commanders relay to command peers.
    /// No member receives a live player Transform or omniscient target state.
    /// </summary>
    public sealed class EnemySquadCoordinator : MonoBehaviour
    {
        private const int MaxPendingMessages = 96;
        private const int MaxPendingMessagesPerRecipient = 8;

        private sealed class Member
        {
            public EnemyCombatBrain Brain;
            public string GroupId;
            public string CommandGroupId;
            public bool IsCommander;
            public EnemySquadRole Role;
            public Vector3 ThreatDirection;
            public bool HasThreatDirection;
        }

        private sealed class IntelMessage
        {
            public int RecipientId;
            public int SourceId;
            public int OriginId;
            public string SourceProfileId;
            public Vector3 Position;
            public float Confidence;
            public float ObservedAt;
            public float DeliverAt;
            public float ExpiresAt;
            public EnemyEvidenceKind Kind;
            public bool IsCommandRelay;
            public bool Delivered;
        }

        private struct CoverClaim
        {
            public EnemyCombatBrain Owner;
            public Vector3 Position;
            public float ExpiresAt;
        }

        [SerializeField, Min(5f)] private float communicationRange = 34f;
        [SerializeField, Min(10f)] private float commandRange = 76f;
        [SerializeField, Min(0.5f)] private float reportLifetime = 6.5f;
        [SerializeField, Min(0.5f)] private float coverClaimLifetime = 8f;
        [SerializeField, Min(0.1f)] private float commandRelayDelay = 0.48f;
        [SerializeField, Range(0.4f, 0.95f)] private float commandRelayConfidenceScale = 0.78f;

        private readonly List<Member> members = new List<Member>(12);
        private readonly List<IntelMessage> messages = new List<IntelMessage>(MaxPendingMessages);
        private readonly List<CoverClaim> coverClaims = new List<CoverClaim>(12);

        private float nextCalloutAt;
        private float nextSquadThreatSampleAt;
        public event Action<EnemyCallout> CalloutRaised;
        public int MemberCount => members.Count;
        public int StoredIntelCount => messages.Count;

        public int PendingIntelCountFor(EnemyCombatBrain recipient)
        {
            if (!recipient) return 0;
            int recipientId = recipient.GetInstanceID();
            int count = 0;
            for (int i = 0; i < messages.Count; i++)
            {
                IntelMessage message = messages[i];
                if (message.RecipientId == recipientId && !message.Delivered && Time.time < message.ExpiresAt)
                    count++;
            }
            return count;
        }

        public void RaiseCallout(EnemyCombatBrain source, EnemyCharacterProfile profile, EnemyCalloutKind kind)
        {
            if (!source || profile == null || Time.time < nextCalloutAt) return;
            EnemyCallout callout = new EnemyCallout(profile, kind, source.transform.position, 23f, 2.35f);
            if (string.IsNullOrWhiteSpace(callout.TextEn) && string.IsNullOrWhiteSpace(callout.TextFa)) return;
            nextCalloutAt = Time.time + 1.15f;
            CalloutRaised?.Invoke(callout);
        }

        // Backward-compatible registration for older patrol data and existing tests.
        public void Register(EnemyCombatBrain brain, string groupId, bool isHeavy)
        {
            Register(brain, groupId, string.Empty, false, isHeavy);
        }

        public void Register(EnemyCombatBrain brain, string squadId, string commandGroupId,
            bool isCommander, bool isHeavy)
        {
            if (!brain) return;

            string normalizedGroup = NormalizeGroup(squadId);
            string normalizedCommand = NormalizeGroup(commandGroupId);
            Member existing = FindMember(brain);
            int slot = 0;

            for (int i = 0; i < members.Count; i++)
            {
                Member member = members[i];
                if (!member.Brain || member.Brain == brain ||
                    member.GroupId != normalizedGroup || member.Role == EnemySquadRole.Heavy)
                    continue;
                slot++;
            }

            EnemySquadRole assignedRole = isHeavy
                ? EnemySquadRole.Heavy
                : slot == 0 ? EnemySquadRole.Anchor
                : slot == 1 ? EnemySquadRole.Flanker
                : slot == 2 ? EnemySquadRole.Support
                : EnemySquadRole.Reserve;

            if (existing != null)
            {
                existing.GroupId = normalizedGroup;
                existing.CommandGroupId = normalizedCommand;
                existing.IsCommander = isCommander;
                existing.Role = assignedRole;
            }
            else
            {
                members.Add(new Member
                {
                    Brain = brain,
                    GroupId = normalizedGroup,
                    CommandGroupId = normalizedCommand,
                    IsCommander = isCommander,
                    Role = assignedRole
                });
            }
        }

        public void Unregister(EnemyCombatBrain brain)
        {
            if (!brain) return;
            brain.HandleSquadUnregistered();

            int id = brain.GetInstanceID();
            for (int i = members.Count - 1; i >= 0; i--)
            {
                if (!members[i].Brain || members[i].Brain == brain)
                    members.RemoveAt(i);
            }

            for (int i = messages.Count - 1; i >= 0; i--)
            {
                IntelMessage message = messages[i];
                if (message.RecipientId == id || (message.SourceId == id && !message.IsCommandRelay))
                    messages.RemoveAt(i);
            }

            ReleaseCover(brain);
        }

        private void OnDisable()
        {
            for (int i = 0; i < members.Count; i++)
                if (members[i].Brain) members[i].Brain.HandleSquadCoordinatorDisabled();
            coverClaims.Clear();
            nextSquadThreatSampleAt = 0f;
            for (int i = 0; i < members.Count; i++)
            {
                members[i].HasThreatDirection = false;
                members[i].ThreatDirection = Vector3.zero;
            }
        }

        public EnemySquadRole RoleFor(EnemyCombatBrain brain, bool isHeavy)
        {
            if (isHeavy) return EnemySquadRole.Heavy;
            Member member = FindMember(brain);
            return member != null ? member.Role : EnemySquadRole.Reserve;
        }

        public void PublishObservation(EnemyCombatBrain source, Vector3 position, float confidence)
        {
            PublishObservation(source, position, confidence, EnemyEvidenceKind.Visual);
        }

        public void PublishObservation(EnemyCombatBrain source, Vector3 position, float confidence,
            EnemyEvidenceKind kind)
        {
            if (!source || !IsFinite(position) || !IsFinite(confidence)) return;
            Member sourceMember = FindMember(source);
            if (sourceMember == null) return;

            confidence = Mathf.Clamp01(confidence);
            if (confidence < 0.12f) return;

            float now = Time.time;
            PruneExpiredMessages(now);
            int sourceId = source.GetInstanceID();
            string sourceProfileId = source.CharacterProfile != null
                ? source.CharacterProfile.id
                : string.Empty;

            for (int i = 0; i < members.Count; i++)
            {
                Member member = members[i];
                EnemyCombatBrain recipient = member.Brain;
                if (!recipient || recipient == source || !recipient.isActiveAndEnabled ||
                    member.GroupId != sourceMember.GroupId)
                    continue;

                float distance = Vector3.Distance(source.transform.position, recipient.transform.position);
                if (distance > communicationRange) continue;

                EnqueueIntel(new IntelMessage
                {
                    RecipientId = recipient.GetInstanceID(),
                    SourceId = sourceId,
                    OriginId = sourceId,
                    SourceProfileId = sourceProfileId,
                    Position = position,
                    Confidence = confidence,
                    ObservedAt = now,
                    DeliverAt = now + 0.10f + distance * 0.014f,
                    ExpiresAt = now + reportLifetime,
                    Kind = kind,
                    IsCommandRelay = false,
                    Delivered = false
                }, now);
            }

            // A commander can report direct evidence to other command peers, but
            // ordinary members never receive island-wide knowledge directly.
            if (sourceMember.IsCommander && !string.IsNullOrWhiteSpace(sourceMember.CommandGroupId))
            {
                PublishCommandEvidence(sourceMember, sourceId, sourceId, sourceProfileId,
                    position, confidence, now, kind);
            }
        }

        public void PublishCommandRelay(EnemyCombatBrain commander, EnemyIntelReport report)
        {
            if (!commander || report.IsCommandRelay || report.Confidence < 0.12f)
                return;

            Member sourceMember = FindMember(commander);
            if (sourceMember == null || !sourceMember.IsCommander ||
                string.IsNullOrWhiteSpace(sourceMember.CommandGroupId))
                return;

            PublishCommandEvidence(sourceMember, commander.GetInstanceID(), report.OriginRuntimeId,
                report.SourceProfileId, report.Position,
                report.Confidence * commandRelayConfidenceScale,
                report.ObservedAt, report.Kind);
        }

        private void PublishCommandEvidence(Member sourceMember, int relaySourceId, int originId,
            string sourceProfileId, Vector3 position, float confidence, float observedAt,
            EnemyEvidenceKind kind)
        {
            EnemyCombatBrain source = sourceMember.Brain;
            if (!source) return;

            float now = Time.time;
            for (int i = 0; i < members.Count; i++)
            {
                Member recipientMember = members[i];
                EnemyCombatBrain recipient = recipientMember.Brain;
                if (!recipient || recipient == source || !recipient.isActiveAndEnabled ||
                    !recipientMember.IsCommander ||
                    recipientMember.CommandGroupId != sourceMember.CommandGroupId ||
                    recipientMember.GroupId == sourceMember.GroupId)
                    continue;

                float distance = Vector3.Distance(source.transform.position, recipient.transform.position);
                if (distance > commandRange) continue;

                EnqueueIntel(new IntelMessage
                {
                    RecipientId = recipient.GetInstanceID(),
                    SourceId = relaySourceId,
                    OriginId = originId,
                    SourceProfileId = sourceProfileId,
                    Position = position,
                    Confidence = confidence,
                    ObservedAt = observedAt,
                    DeliverAt = now + commandRelayDelay + distance * 0.018f,
                    ExpiresAt = now + reportLifetime * 0.82f,
                    Kind = kind,
                    IsCommandRelay = true,
                    Delivered = false
                }, now);
            }
        }

        private void EnqueueIntel(IntelMessage incoming, float now)
        {
            // Same origin/evidence/recipient is one report, not multiple witnesses.
            for (int i = 0; i < messages.Count; i++)
            {
                IntelMessage existing = messages[i];
                if (existing.RecipientId != incoming.RecipientId ||
                    existing.OriginId != incoming.OriginId ||
                    existing.Kind != incoming.Kind ||
                    existing.IsCommandRelay != incoming.IsCommandRelay ||
                    existing.Delivered)
                    continue;

                existing.SourceId = incoming.SourceId;
                existing.SourceProfileId = incoming.SourceProfileId;
                existing.Position = incoming.Position;
                existing.Confidence = incoming.Confidence;
                existing.ObservedAt = incoming.ObservedAt;
                existing.DeliverAt = incoming.DeliverAt;
                existing.ExpiresAt = incoming.ExpiresAt;
                return;
            }

            int recipientCount = 0;
            int weakestRecipientIndex = -1;
            float weakestRecipientConfidence = float.PositiveInfinity;
            for (int i = 0; i < messages.Count; i++)
            {
                IntelMessage existing = messages[i];
                if (existing.RecipientId != incoming.RecipientId || existing.Delivered ||
                    now >= existing.ExpiresAt)
                    continue;

                recipientCount++;
                if (existing.Confidence < weakestRecipientConfidence)
                {
                    weakestRecipientConfidence = existing.Confidence;
                    weakestRecipientIndex = i;
                }
            }

            if (recipientCount >= MaxPendingMessagesPerRecipient)
            {
                if (weakestRecipientIndex < 0 || weakestRecipientConfidence >= incoming.Confidence)
                    return;
                messages.RemoveAt(weakestRecipientIndex);
            }

            if (messages.Count >= MaxPendingMessages)
            {
                int weakestIndex = -1;
                float weakestValue = float.PositiveInfinity;
                for (int i = 0; i < messages.Count; i++)
                {
                    IntelMessage existing = messages[i];
                    float remaining = Mathf.Clamp01(
                        (existing.ExpiresAt - now) / Mathf.Max(0.1f, reportLifetime));
                    float value = existing.Confidence * remaining;
                    if (existing.Delivered) value *= 0.25f;
                    if (value < weakestValue)
                    {
                        weakestValue = value;
                        weakestIndex = i;
                    }
                }

                if (weakestIndex < 0 || weakestValue >= incoming.Confidence)
                    return;
                messages.RemoveAt(weakestIndex);
            }

            messages.Add(incoming);
        }

        // Compatibility wrapper for callers that only need a location and confidence.
        public bool TryConsumeIntel(EnemyCombatBrain recipient, out Vector3 position, out float confidence)
        {
            position = Vector3.zero;
            confidence = 0f;
            if (!TryConsumeIntel(recipient, out EnemyIntelReport report))
                return false;
            position = report.Position;
            confidence = report.Confidence;
            return true;
        }

        public bool TryConsumeIntel(EnemyCombatBrain recipient, out EnemyIntelReport report)
        {
            report = default;
            if (!recipient) return false;

            int recipientId = recipient.GetInstanceID();
            float now = Time.time;
            int bestIndex = -1;
            float bestConfidence = 0f;
            float teamTrust = recipient.CharacterProfile != null
                ? Mathf.Clamp01(recipient.CharacterProfile.teamTrust)
                : 0.75f;
            float trustScale = Mathf.Lerp(0.78f, 1f, teamTrust);

            for (int i = 0; i < messages.Count; i++)
            {
                IntelMessage message = messages[i];
                if (message.RecipientId != recipientId || message.Delivered ||
                    now < message.DeliverAt || now >= message.ExpiresAt)
                    continue;

                // Memory applies evidence-channel decay from the original observation time.
                // The message queue only gates delivery/expiry; do not decay the same report twice.
                float value = message.Confidence * trustScale;

                if (value > bestConfidence)
                {
                    bestConfidence = value;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0 || bestConfidence < 0.12f)
                return false;

            IntelMessage selected = messages[bestIndex];
            selected.Delivered = true;
            report = new EnemyIntelReport(selected.Position, bestConfidence, selected.OriginId,
                selected.SourceProfileId, selected.ObservedAt, now, selected.ExpiresAt,
                selected.Kind, selected.IsCommandRelay);
            return true;
        }

        public bool TryReserveCover(EnemyCombatBrain owner, Vector3 position) =>
            TryReserveTacticalPosition(owner, position);

        public bool TryReserveTacticalPosition(EnemyCombatBrain owner, Vector3 position)
        {
            if (!isActiveAndEnabled || !owner || !IsFinite(position)) return false;
            float now = Time.time;

            for (int i = coverClaims.Count - 1; i >= 0; i--)
                if (!coverClaims[i].Owner || now >= coverClaims[i].ExpiresAt)
                    coverClaims.RemoveAt(i);

            int ownIndex = -1;
            for (int i = 0; i < coverClaims.Count; i++)
            {
                CoverClaim claim = coverClaims[i];
                if (claim.Owner == owner)
                {
                    ownIndex = i;
                    continue;
                }
                if ((claim.Position - position).sqrMagnitude < 2.6f * 2.6f)
                    return false;
            }

            if (ownIndex >= 0)
            {
                CoverClaim own = coverClaims[ownIndex];
                own.Position = position;
                own.ExpiresAt = now + coverClaimLifetime;
                coverClaims[ownIndex] = own;
                return true;
            }

            coverClaims.Add(new CoverClaim
            {
                Owner = owner,
                Position = position,
                ExpiresAt = now + coverClaimLifetime
            });
            return true;
        }

        public bool OwnsTacticalPosition(EnemyCombatBrain owner, Vector3 position)
        {
            if (!isActiveAndEnabled || !owner || !IsFinite(position)) return false;
            for (int i = 0; i < coverClaims.Count; i++)
            {
                CoverClaim claim = coverClaims[i];
                if (claim.Owner == owner && Time.time < claim.ExpiresAt &&
                    (claim.Position - position).sqrMagnitude <= 0.25f * 0.25f) return true;
            }
            return false;
        }

        public bool HasCommittedFlanker(EnemyCombatBrain observer)
        {
            if (!isActiveAndEnabled || !observer) return false;
            Member own = FindMember(observer);
            if (own == null) return false;
            for (int i = 0; i < members.Count; i++)
            {
                Member member = members[i];
                if (member.Brain && member.GroupId == own.GroupId &&
                    member.Brain.SquadRole == EnemySquadRole.Flanker && member.Brain.FlankCommitted) return true;
            }
            return false;
        }

        public bool TryGetSquadThreatDirection(EnemyCombatBrain observer, out Vector3 direction)
        {
            direction = Vector3.zero;
            if (!isActiveAndEnabled || !observer) return false;
            Member own = FindMember(observer);
            if (own == null) return false;
            if (Time.time >= nextSquadThreatSampleAt)
            {
                nextSquadThreatSampleAt = Time.time + 0.2f;
                for (int i = 0; i < members.Count; i++)
                {
                    Member member = members[i];
                    if (!member.Brain) { member.HasThreatDirection = false; continue; }
                    Vector3 sumPositions = Vector3.zero;
                    int count = 0;
                    for (int j = 0; j < members.Count; j++)
                    {
                        Member source = members[j];
                        if (!source.Brain || source.GroupId != member.GroupId ||
                            !source.Brain.TryGetThreatObservation(out Vector3 position, out float confidence) ||
                            confidence <= 0.35f) continue;
                        sumPositions += position;
                        count++;
                    }
                    Vector3 mean = count > 0 ? sumPositions / count : Vector3.zero;
                    Vector3 delta = mean - member.Brain.transform.position;
                    delta.y = 0f;
                    member.HasThreatDirection = count > 0 && delta.sqrMagnitude > 0.001f;
                    member.ThreatDirection = member.HasThreatDirection ? delta.normalized : Vector3.zero;
                }
            }
            direction = own.ThreatDirection;
            return own.HasThreatDirection;
        }

        public void ReleaseCover(EnemyCombatBrain owner)
        {
            for (int i = coverClaims.Count - 1; i >= 0; i--)
            {
                if (!coverClaims[i].Owner || coverClaims[i].Owner == owner)
                    coverClaims.RemoveAt(i);
            }
        }

        public float SeparationPenalty(EnemyCombatBrain owner, Vector3 candidate)
        {
            float penalty = 0f;
            for (int i = 0; i < members.Count; i++)
            {
                EnemyCombatBrain ally = members[i].Brain;
                if (!ally || ally == owner || !ally.isActiveAndEnabled) continue;

                float distance = Vector3.Distance(candidate, ally.transform.position);
                if (distance < 3.2f)
                    penalty = Mathf.Max(penalty, 1f - distance / 3.2f);
            }
            return penalty;
        }

        private Member FindMember(EnemyCombatBrain brain)
        {
            for (int i = 0; i < members.Count; i++)
            {
                if (members[i].Brain == brain)
                    return members[i];
            }
            return null;
        }

        private static string NormalizeGroup(string groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId)) return "default";
            string normalized = groupId.Trim();
            int separator = normalized.IndexOf('.');
            return separator > 0 ? normalized.Substring(0, separator) : normalized;
        }

        private void Update()
        {
            float now = Time.time;
            PruneExpiredMessages(now);

            for (int i = coverClaims.Count - 1; i >= 0; i--)
            {
                if (!coverClaims[i].Owner || now >= coverClaims[i].ExpiresAt)
                    coverClaims.RemoveAt(i);
            }

            for (int i = members.Count - 1; i >= 0; i--)
            {
                if (!members[i].Brain) members.RemoveAt(i);
            }
        }

        private void PruneExpiredMessages(float now)
        {
            for (int i = messages.Count - 1; i >= 0; i--)
            {
                if (now >= messages[i].ExpiresAt)
                    messages.RemoveAt(i);
            }
        }

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}