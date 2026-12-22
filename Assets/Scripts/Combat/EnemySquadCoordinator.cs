using System;
using System.Collections.Generic;
using DeadEarth.Characters;
using UnityEngine;

namespace DeadEarth.Combat
{
    /// <summary>
    /// Scene-local radio and spacing coordinator. Patrol groups share delayed evidence,
    /// not a live player Transform or omniscient target state.
    /// </summary>
    public sealed class EnemySquadCoordinator : MonoBehaviour
    {
        private const int MaxPendingMessages = 96;
        private const int MaxPendingMessagesPerRecipient = 8;
        private sealed class Member
        {
            public EnemyCombatBrain Brain;
            public string GroupId;
            public EnemySquadRole Role;
        }

        private sealed class IntelMessage
        {
            public int RecipientId;
            public int SourceId;
            public Vector3 Position;
            public float Confidence;
            public float DeliverAt;
            public float ExpiresAt;
            public bool Delivered;
        }

        private struct CoverClaim
        {
            public EnemyCombatBrain Owner;
            public Vector3 Position;
            public float ExpiresAt;
        }

        [SerializeField, Min(5f)] private float communicationRange = 34f;
        [SerializeField, Min(0.5f)] private float reportLifetime = 6.5f;
        [SerializeField, Min(0.5f)] private float coverClaimLifetime = 8f;

        private readonly List<Member> members = new List<Member>(12);
        private readonly List<IntelMessage> messages = new List<IntelMessage>(MaxPendingMessages);
        private readonly List<CoverClaim> coverClaims = new List<CoverClaim>(12);

        private float nextCalloutAt;
        public event Action<EnemyCallout> CalloutRaised;
        public int MemberCount => members.Count;
        public int StoredIntelCount => messages.Count;

        public void RaiseCallout(EnemyCombatBrain source, EnemyCharacterProfile profile, EnemyCalloutKind kind)
        {
            if (!source || profile == null || Time.time < nextCalloutAt) return;
            EnemyCallout callout = new EnemyCallout(profile, kind, source.transform.position, 23f, 2.35f);
            if (string.IsNullOrWhiteSpace(callout.TextEn) && string.IsNullOrWhiteSpace(callout.TextFa)) return;
            nextCalloutAt = Time.time + 1.15f;
            CalloutRaised?.Invoke(callout);
        }

        public void Register(EnemyCombatBrain brain, string groupId, bool isHeavy)
        {
            if (!brain) return;

            string normalizedGroup = NormalizeGroup(groupId);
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
                existing.Role = assignedRole;
            }
            else
            {
                members.Add(new Member
                {
                    Brain = brain,
                    GroupId = normalizedGroup,
                    Role = assignedRole
                });
            }
        }

        public void Unregister(EnemyCombatBrain brain)
        {
            if (!brain) return;

            for (int i = members.Count - 1; i >= 0; i--)
            {
                if (!members[i].Brain || members[i].Brain == brain)
                    members.RemoveAt(i);
            }

            for (int i = messages.Count - 1; i >= 0; i--)
            {
                if (messages[i].RecipientId == brain.GetInstanceID() ||
                    messages[i].SourceId == brain.GetInstanceID())
                    messages.RemoveAt(i);
            }

            ReleaseCover(brain);
        }

        public EnemySquadRole RoleFor(EnemyCombatBrain brain, bool isHeavy)
        {
            if (isHeavy) return EnemySquadRole.Heavy;
            Member member = FindMember(brain);
            return member != null ? member.Role : EnemySquadRole.Reserve;
        }

        public void PublishObservation(EnemyCombatBrain source, Vector3 position, float confidence)
        {
            if (!source || !IsFinite(position) || !IsFinite(confidence)) return;
            Member sourceMember = FindMember(source);
            if (sourceMember == null) return;

            confidence = Mathf.Clamp01(confidence);
            if (confidence < 0.12f) return;

            float now = Time.time;
            PruneExpiredMessages(now);
            int sourceId = source.GetInstanceID();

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
                    Position = position,
                    Confidence = confidence,
                    DeliverAt = now + 0.10f + distance * 0.014f,
                    ExpiresAt = now + reportLifetime,
                    Delivered = false
                }, now);
            }
        }

        private void EnqueueIntel(IntelMessage incoming, float now)
        {
            // Coalesce repeated reports from the same observer to the same recipient.
            // This preserves the newest evidence without allowing radio spam to grow memory.
            for (int i = 0; i < messages.Count; i++)
            {
                IntelMessage existing = messages[i];
                if (existing.RecipientId != incoming.RecipientId ||
                    existing.SourceId != incoming.SourceId || existing.Delivered)
                    continue;

                existing.Position = incoming.Position;
                existing.Confidence = incoming.Confidence;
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
                if (weakestRecipientIndex < 0 ||
                    weakestRecipientConfidence >= incoming.Confidence)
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

        public bool TryConsumeIntel(
            EnemyCombatBrain recipient, out Vector3 position, out float confidence)
        {
            position = Vector3.zero;
            confidence = 0f;
            if (!recipient) return false;

            int recipientId = recipient.GetInstanceID();
            float now = Time.time;
            int bestIndex = -1;
            float bestConfidence = 0f;

            for (int i = 0; i < messages.Count; i++)
            {
                IntelMessage message = messages[i];
                if (message.RecipientId != recipientId || message.Delivered ||
                    now < message.DeliverAt || now >= message.ExpiresAt)
                    continue;

                float lifetime = Mathf.Max(0.1f, message.ExpiresAt - message.DeliverAt);
                float age = Mathf.Max(0f, now - message.DeliverAt);
                float remaining = Mathf.Clamp01(1f - age / lifetime);
                float value = message.Confidence * remaining;

                if (value > bestConfidence)
                {
                    bestConfidence = value;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0 || bestConfidence < 0.12f) return false;

            IntelMessage selected = messages[bestIndex];
            selected.Delivered = true;
            position = selected.Position;
            confidence = bestConfidence;
            return true;
        }

        public bool TryReserveCover(EnemyCombatBrain owner, Vector3 position)
        {
            if (!owner || !IsFinite(position)) return false;

            float now = Time.time;
            for (int i = coverClaims.Count - 1; i >= 0; i--)
            {
                CoverClaim claim = coverClaims[i];
                if (!claim.Owner || now >= claim.ExpiresAt)
                {
                    coverClaims.RemoveAt(i);
                    continue;
                }

                if (claim.Owner == owner)
                {
                    claim.Position = position;
                    claim.ExpiresAt = now + coverClaimLifetime;
                    coverClaims[i] = claim;
                    return true;
                }

                if ((claim.Position - position).sqrMagnitude < 2.6f * 2.6f)
                    return false;
            }

            coverClaims.Add(new CoverClaim
            {
                Owner = owner,
                Position = position,
                ExpiresAt = now + coverClaimLifetime
            });
            return true;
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