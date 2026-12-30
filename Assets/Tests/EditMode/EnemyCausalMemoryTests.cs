using DeadEarth.Audio;
using DeadEarth.Combat;
using NUnit.Framework;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class EnemyCausalMemoryTests
    {
        [Test]
        public void UntrainedSignalReliabilityIsNeutral()
        {
            var memory = new EnemyCausalMemory();
            Assert.AreEqual(1f,
                memory.GetReliabilityScale(AcousticStimulusKind.Footstep, 0f),
                0.0001f);
        }

        [Test]
        public void AVisualConfirmationNearAnEarlierCueIncreasesThatCueReliability()
        {
            var memory = new EnemyCausalMemory();
            memory.ObserveCue(AcousticStimulusKind.Footstep, Vector3.zero, 30f, 1f, 71);

            Assert.IsTrue(memory.CorroborateVisual(
                new Vector3(1.5f, 0f, 0f), 2f));

            Assert.Greater(
                memory.GetReliabilityScale(AcousticStimulusKind.Footstep, 2f), 1f);
            Assert.AreEqual(0, memory.PendingCount);
        }

        [Test]
        public void ACompletedLocalSearchWithoutConfirmationSoftlyReducesCueReliability()
        {
            var memory = new EnemyCausalMemory();
            memory.ObserveCue(AcousticStimulusKind.Weapon, Vector3.zero, 25f, 1f, 12);

            Assert.AreEqual(1, memory.ResolveSearchMiss(Vector3.zero, 5f, 4f));
            Assert.Less(
                memory.GetReliabilityScale(AcousticStimulusKind.Weapon, 4f), 1f);
        }

        [Test]
        public void AVisualObservationOutsideTheCueRegionDoesNotCorroborateIt()
        {
            var memory = new EnemyCausalMemory();
            memory.ObserveCue(AcousticStimulusKind.Impact, Vector3.zero, 18f, 1f, 22);

            Assert.IsFalse(memory.CorroborateVisual(new Vector3(20f, 0f, 0f), 2f));
            Assert.AreEqual(1f,
                memory.GetReliabilityScale(AcousticStimulusKind.Impact, 2f),
                0.0001f);
        }

        [Test]
        public void PendingCuesRemainBoundedAndRepeatedEmissionsCoalesce()
        {
            var memory = new EnemyCausalMemory();
            memory.ObserveCue(AcousticStimulusKind.Footstep, Vector3.zero, 20f, 1f, 4);
            memory.ObserveCue(AcousticStimulusKind.Footstep, Vector3.right, 20f, 1.2f, 4);
            Assert.AreEqual(1, memory.PendingCount);

            for (int i = 0; i < 20; i++)
                memory.ObserveCue(AcousticStimulusKind.Impact,
                    new Vector3(i * 3f, 0f, 0f), 20f, 2f + i * 0.1f, i + 20);

            Assert.LessOrEqual(memory.PendingCount, EnemyCausalMemory.MaximumPendingCues);
        }

        [Test]
        public void NearbyCuesFromDifferentSourcesRemainDistinct()
        {
            var memory = new EnemyCausalMemory();
            memory.ObserveCue(AcousticStimulusKind.Footstep, Vector3.zero, 20f, 1f, 4);
            memory.ObserveCue(AcousticStimulusKind.Footstep, Vector3.right, 20f, 1.2f, 5);

            Assert.AreEqual(2, memory.PendingCount);
        }

        [Test]
        public void SearchMissInAnUnrelatedRegionDoesNotPenalizeCueKind()
        {
            var memory = new EnemyCausalMemory();
            memory.ObserveCue(AcousticStimulusKind.Landing, Vector3.zero, 20f, 1f, 90);

            Assert.AreEqual(0,
                memory.ResolveSearchMiss(new Vector3(30f, 0f, 0f), 4f, 4f));
            Assert.AreEqual(1f,
                memory.GetReliabilityScale(AcousticStimulusKind.Landing, 4f),
                0.0001f);
        }
    }
}