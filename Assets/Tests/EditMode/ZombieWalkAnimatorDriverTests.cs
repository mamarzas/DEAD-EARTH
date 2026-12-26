using DeadEarth.Characters;
using NUnit.Framework;

namespace DeadEarth.Tests
{
    public sealed class ZombieWalkAnimatorDriverTests
    {
        [Test]
        public void StationaryAgentStopsWalkCycle()
        {
            Assert.AreEqual(0f,
                ZombieWalkAnimatorDriver.CalculatePlaybackSpeed(0f, 1.35f), 0.0001f);
        }

        [Test]
        public void AuthoredWalkSpeedUsesOneToOnePlayback()
        {
            Assert.AreEqual(1f,
                ZombieWalkAnimatorDriver.CalculatePlaybackSpeed(1.35f, 1.35f), 0.0001f);
        }

        [Test]
        public void FasterAgentPlaybackIsClamped()
        {
            Assert.AreEqual(1.65f,
                ZombieWalkAnimatorDriver.CalculatePlaybackSpeed(20f, 1.35f), 0.0001f);
        }

        [Test]
        public void InvalidVelocityDoesNotPropagateNaN()
        {
            Assert.AreEqual(0f,
                ZombieWalkAnimatorDriver.CalculatePlaybackSpeed(float.NaN, 1.35f), 0.0001f);
            Assert.AreEqual(0f,
                ZombieWalkAnimatorDriver.CalculatePlaybackSpeed(float.PositiveInfinity, 1.35f), 0.0001f);
        }

        [Test]
        public void InvalidReferenceSpeedSafelyStopsAnimation()
        {
            Assert.AreEqual(0f,
                ZombieWalkAnimatorDriver.CalculatePlaybackSpeed(1f, 0f), 0.0001f);
        }
    }
}
