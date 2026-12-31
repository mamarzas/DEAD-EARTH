using DeadEarth.Combat;
using NUnit.Framework;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class EnemyAgentMemoryTests
    {
        [Test]
        public void RepeatedEvidenceFromOneObserverMergesInsteadOfCreatingExtraWitnesses()
        {
            var memory = new EnemyAgentMemory();
            memory.Remember(EnemyEvidenceKind.Visual, Vector3.zero, 0.6f, "scout-01", 11, 0f, 10f);
            memory.Remember(EnemyEvidenceKind.Visual, Vector3.one, 0.8f, "scout-01", 11, 1f, 11f);

            Assert.AreEqual(1, memory.Count);
            Assert.IsTrue(memory.TryGetBest(Vector3.zero, 3f, 1f, out EnemyMemoryRecord record));
            Assert.AreEqual("scout-01", record.SourceProfileId);
            Assert.AreEqual(11, record.SourceRuntimeId);
            Assert.GreaterOrEqual(record.ConfidenceAt(1f), 0.79f);
        }

        [Test]
        public void MemoryRemainsBoundedAtEightRecords()
        {
            var memory = new EnemyAgentMemory();
            for (int i = 0; i < 20; i++)
                memory.Remember(EnemyEvidenceKind.Visual, new Vector3(i * 4f, 0f, 0f),
                    0.1f + i * 0.04f, "observer-" + i, i + 1, i, i + 20f);

            Assert.LessOrEqual(memory.Count, EnemyAgentMemory.Capacity);
            Assert.AreEqual(EnemyAgentMemory.Capacity, memory.Count);
        }

        [Test]
        public void AudioEvidenceDecaysFasterThanDirectVisualEvidence()
        {
            var memory = new EnemyAgentMemory();
            memory.Remember(EnemyEvidenceKind.Visual, Vector3.zero, 0.9f, "visual", 1, 0f, 20f);
            memory.Remember(EnemyEvidenceKind.Audio, Vector3.right, 0.9f, "audio", 2, 0f, 20f);

            float visual = memory.ConfidenceAt(Vector3.zero, 5f, 0.5f);
            float audio = memory.ConfidenceAt(Vector3.right, 5f, 0.5f);
            Assert.Greater(visual, audio);
        }

        [Test]
        public void SharedReportRetainsOriginalEvidenceKindAndProvenance()
        {
            var memory = new EnemyAgentMemory();
            memory.Remember(EnemyEvidenceKind.CommandRelay, EnemyEvidenceKind.Audio,
                new Vector3(3f, 0f, 4f), 0.65f, "coast-scout", 77, 1f, 8f, true);

            Assert.IsTrue(memory.TryGetBest(new Vector3(3f, 0f, 4f), 1f, 2f, out EnemyMemoryRecord record));
            Assert.AreEqual(EnemyEvidenceKind.CommandRelay, record.Kind);
            Assert.AreEqual(EnemyEvidenceKind.Audio, record.SourceKind);
            Assert.IsTrue(record.IsRelay);
            Assert.AreEqual("coast-scout", record.SourceProfileId);
            Assert.AreEqual(77, record.SourceRuntimeId);
        }

        [Test]
        public void TypedBestRecordLookupKeepsVisualAndAudioEvidenceSeparate()
        {
            var memory = new EnemyAgentMemory();
            memory.Remember(EnemyEvidenceKind.Visual, Vector3.zero, 0.8f, "visual", 1, 1f, 10f);
            memory.Remember(EnemyEvidenceKind.Audio, Vector3.right, 0.7f, "audio", 2, 1.5f, 10f);

            Assert.IsTrue(memory.TryGetBest(EnemyEvidenceKind.Visual, Vector3.zero, 4f, 2f, out EnemyMemoryRecord visual));
            Assert.IsTrue(memory.TryGetBest(EnemyEvidenceKind.Audio, Vector3.zero, 4f, 2f, out EnemyMemoryRecord audio));
            Assert.AreEqual(EnemyEvidenceKind.Visual, visual.Kind);
            Assert.AreEqual(EnemyEvidenceKind.Audio, audio.Kind);
        }

        [Test]
        public void ExpiredEvidenceIsPrunedAndCannotBeUsed()
        {
            var memory = new EnemyAgentMemory();
            memory.Remember(EnemyEvidenceKind.Visual, Vector3.zero, 0.9f, "scout", 1, 0f, 2f);

            Assert.AreEqual(1, memory.Prune(3f));
            Assert.AreEqual(0, memory.Count);
            Assert.AreEqual(0f, memory.ConfidenceAt(Vector3.zero, 3f, 1f));
        }

        [Test]
        public void EvidenceOutsideTheRequestedRadiusIsNotReturned()
        {
            var memory = new EnemyAgentMemory();
            memory.Remember(EnemyEvidenceKind.Visual, new Vector3(20f, 0f, 0f),
                0.9f, "scout", 1, 0f, 10f);

            Assert.IsFalse(memory.TryGetBest(Vector3.zero, 2f, 1f, out _));
        }
    }
}