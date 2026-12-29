using System;
using NUnit.Framework;
using DeadEarth.Characters;

namespace DeadEarth.Tests
{
    public sealed class CharacterAnimationTuningTests
    {
        [Test]
        public void ReferenceSpeedsMatchAuthoredLocomotionStates()
        {
            Assert.AreEqual(2.2f, CharacterAnimationTuning.ReferenceSpeedForState("Walk"), 0.0001f);
            Assert.AreEqual(3.8f, CharacterAnimationTuning.ReferenceSpeedForState("Run"), 0.0001f);
            Assert.AreEqual(5.0f, CharacterAnimationTuning.ReferenceSpeedForState("Sprint"), 0.0001f);
            Assert.AreEqual(5.0f, CharacterAnimationTuning.ReferenceSpeedForState("Sprint"), 0.0001f);
            Assert.AreEqual(1.35f, CharacterAnimationTuning.ReferenceSpeedForState("Stalk"), 0.0001f);
            Assert.AreEqual(2.2f, CharacterAnimationTuning.ReferenceSpeedForState("Listen"), 0.0001f);
        }

        [TestCase("Walk")]
        [TestCase("Run")]
        [TestCase("Sprint")]
        [TestCase("Stalk")]
        [TestCase("Strafe")]
        public void LocomotionStatesAreRecognized(string state)
        {
            Assert.IsTrue(CharacterAnimationTuning.IsLocomotionState(state));
        }

        [TestCase("Idle")]
        [TestCase("Aim")]
        [TestCase("Reload")]
        [TestCase("Hit")]
        [TestCase("Fall")]
        public void ActionStatesDoNotReceiveLocomotionRateScaling(string state)
        {
            Assert.IsFalse(CharacterAnimationTuning.IsLocomotionState(state));
        }

        [Test]
        public void PlaybackRateUsesGroundSpeedOverReferenceSpeed()
        {
            Assert.AreEqual(1f,
                CharacterAnimationTuning.CalculatePlaybackRate(2.2f, 2.2f), 0.0001f);
            Assert.AreEqual(0.5f,
                CharacterAnimationTuning.CalculatePlaybackRate(1.1f, 2.2f, 0.1f, 2f), 0.0001f);
            Assert.AreEqual(1.5f,
                CharacterAnimationTuning.CalculatePlaybackRate(3.3f, 2.2f, 0.1f, 2f), 0.0001f);
        }

        [Test]
        public void PlaybackRateClampsBothExtremes()
        {
            Assert.AreEqual(CharacterAnimationTuning.MinimumPlaybackRate,
                CharacterAnimationTuning.CalculatePlaybackRate(0f, 2.2f), 0.0001f);
            Assert.AreEqual(CharacterAnimationTuning.MaximumPlaybackRate,
                CharacterAnimationTuning.CalculatePlaybackRate(100f, 2.2f), 0.0001f);
        }

        [Test]
        public void PlaybackRateRejectsNanInfinityAndInvalidCalibration()
        {
            Assert.AreEqual(1f, CharacterAnimationTuning.CalculatePlaybackRate(float.NaN, 2.2f));
            Assert.AreEqual(1f, CharacterAnimationTuning.CalculatePlaybackRate(2.2f, float.PositiveInfinity));
            Assert.AreEqual(1f, CharacterAnimationTuning.CalculatePlaybackRate(2.2f, 0f));
            Assert.AreEqual(1f, CharacterAnimationTuning.CalculatePlaybackRate(2.2f, 2.2f, 1.2f, 0.8f));
        }

        [Test]
        public void PlaybackRateIsDeterministicForIdenticalInputs()
        {
            float first = CharacterAnimationTuning.CalculatePlaybackRate(3.4f, 3.8f);
            float second = CharacterAnimationTuning.CalculatePlaybackRate(3.4f, 3.8f);
            Assert.AreEqual(first, second, 0f);
        }
    }
}
