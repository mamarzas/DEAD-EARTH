using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Combat
{
    public enum EnemyEvidenceKind { Visual, Audio, Damage, SquadReport, CommandRelay, Environment }

    public readonly struct EnemyMemoryRecord
    {
        public readonly EnemyEvidenceKind Kind;
        public readonly EnemyEvidenceKind SourceKind;
        public readonly Vector3 Position;
        public readonly float Confidence;
        public readonly string SourceProfileId;
        public readonly int SourceRuntimeId;
        public readonly float ObservedAt;
        public readonly float ExpiresAt;
        public readonly bool IsRelay;

        public EnemyMemoryRecord(EnemyEvidenceKind kind, EnemyEvidenceKind sourceKind,
            Vector3 position, float confidence, string sourceProfileId, int sourceRuntimeId,
            float observedAt, float expiresAt, bool isRelay)
        {
            Kind = kind;
            SourceKind = sourceKind;
            Position = position;
            Confidence = Mathf.Clamp01(confidence);
            SourceProfileId = sourceProfileId ?? string.Empty;
            SourceRuntimeId = sourceRuntimeId;
            ObservedAt = observedAt;
            ExpiresAt = expiresAt;
            IsRelay = isRelay;
        }

        public float ConfidenceAt(float now)
        {
            if (now >= ExpiresAt || now < ObservedAt) return 0f;
            float age = Mathf.Max(0f, now - ObservedAt);
            float rate = Kind switch
            {
                EnemyEvidenceKind.Visual => 0.055f,
                EnemyEvidenceKind.Audio => 0.22f,
                EnemyEvidenceKind.Damage => 0.13f,
                EnemyEvidenceKind.SquadReport => 0.19f,
                EnemyEvidenceKind.CommandRelay => 0.29f,
                EnemyEvidenceKind.Environment => 0.16f,
                _ => 0.2f
            };
            return Mathf.Clamp01(Confidence * Mathf.Exp(-rate * age));
        }
    }

    /// <summary>Bounded provenance-aware evidence memory for one actor; never stores a live target Transform.</summary>
    public sealed class EnemyAgentMemory
    {
        public const int Capacity = 8;
        private const float MergeDistance = 2.25f;
        private readonly List<EnemyMemoryRecord> records = new List<EnemyMemoryRecord>(Capacity);
        public int Count => records.Count;
        public IReadOnlyList<EnemyMemoryRecord> Records => records;

        public void Remember(EnemyEvidenceKind kind, Vector3 position, float confidence,
            string sourceProfileId, int sourceRuntimeId, float observedAt, float expiresAt, bool isRelay = false)
        {
            Remember(kind, kind, position, confidence, sourceProfileId, sourceRuntimeId,
                observedAt, expiresAt, isRelay);
        }

        public void Remember(EnemyEvidenceKind kind, EnemyEvidenceKind sourceKind,
            Vector3 position, float confidence, string sourceProfileId, int sourceRuntimeId,
            float observedAt, float expiresAt, bool isRelay = false)
        {
            if (!IsFinite(position) || !IsFinite(confidence) || !IsFinite(observedAt) ||
                !IsFinite(expiresAt) || expiresAt <= observedAt) return;
            confidence = Mathf.Clamp01(confidence);
            if (confidence < 0.025f) return;

            // Repeated samples from one source and channel refresh a record, not a new witness.
            for (int i = 0; i < records.Count; i++)
            {
                EnemyMemoryRecord existing = records[i];
                if (existing.Kind != kind || existing.SourceKind != sourceKind ||
                    existing.SourceRuntimeId != sourceRuntimeId ||
                    (existing.Position - position).sqrMagnitude > MergeDistance * MergeDistance)
                    continue;

                if (observedAt >= existing.ObservedAt)
                    records[i] = new EnemyMemoryRecord(kind, sourceKind, position,
                        Mathf.Max(existing.ConfidenceAt(observedAt), confidence), sourceProfileId,
                        sourceRuntimeId, observedAt, expiresAt, isRelay);
                return;
            }

            if (records.Count >= Capacity)
            {
                int weakestIndex = 0;
                float weakestConfidence = float.PositiveInfinity;
                for (int i = 0; i < records.Count; i++)
                {
                    float value = records[i].ConfidenceAt(observedAt);
                    if (value < weakestConfidence) { weakestConfidence = value; weakestIndex = i; }
                }
                if (weakestConfidence >= confidence) return;
                records.RemoveAt(weakestIndex);
            }

            records.Add(new EnemyMemoryRecord(kind, sourceKind, position, confidence,
                sourceProfileId, sourceRuntimeId, observedAt, expiresAt, isRelay));
        }

        public bool TryGetBest(Vector3 around, float radius, float now, out EnemyMemoryRecord bestRecord)
        {
            bestRecord = default;
            if (!IsFinite(around) || !IsFinite(radius) || radius < 0f) return false;
            float radiusSquared = radius * radius, bestConfidence = 0f;
            bool found = false;
            for (int i = 0; i < records.Count; i++)
            {
                EnemyMemoryRecord record = records[i];
                if ((record.Position - around).sqrMagnitude > radiusSquared) continue;
                float confidence = record.ConfidenceAt(now);
                if (confidence <= bestConfidence) continue;
                bestConfidence = confidence; bestRecord = record; found = true;
            }
            return found;
        }

        public float ConfidenceAt(Vector3 around, float now, float radius) =>
            TryGetBest(around, radius, now, out EnemyMemoryRecord best) ? best.ConfidenceAt(now) : 0f;

        public bool TryGetBest(EnemyEvidenceKind kind, Vector3 around, float radius,
            float now, out EnemyMemoryRecord bestRecord)
        {
            bestRecord = default;
            if (!IsFinite(around) || !IsFinite(radius) || radius < 0f) return false;
            float radiusSquared = radius * radius, bestConfidence = 0f;
            bool found = false;
            for (int i = 0; i < records.Count; i++)
            {
                EnemyMemoryRecord record = records[i];
                if (record.Kind != kind || (record.Position - around).sqrMagnitude > radiusSquared) continue;
                float confidence = record.ConfidenceAt(now);
                if (confidence <= bestConfidence) continue;
                bestConfidence = confidence; bestRecord = record; found = true;
            }
            return found;
        }

        public int Prune(float now)
        {
            int removed = 0;
            for (int i = records.Count - 1; i >= 0; i--)
            {
                if (now >= records[i].ExpiresAt || records[i].ConfidenceAt(now) <= 0.015f)
                { records.RemoveAt(i); removed++; }
            }
            return removed;
        }

        public void Clear() => records.Clear();
        private static bool IsFinite(Vector3 v) => IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z);
        private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}