using DeadEarth.Encounters;
using NUnit.Framework;

namespace DeadEarth.Tests
{
    public sealed class QuarantineDocksAlertDirectorTests
    {
        private const float Threshold = 66f;
        private const float HoldSeconds = 3f;

        [Test]
        public void InterdictionWaitsForPhaseTwoAndAContinuousHighAlertHold()
        {
            QuarantineDocksAlertDirectorState state =
                QuarantineDocksAlertDirectorState.CreateInitial();

            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 1, 80f, Threshold, HoldSeconds, 10f));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 11f));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 13.99f));
            Assert.IsTrue(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 14f));

            QuarantineDocksAlertDirector.MarkDispatched(ref state);
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 95f, Threshold, HoldSeconds, 30f));
        }

        [Test]
        public void AlertDropResetsTheHoldInsteadOfAccumulatingDisconnectedSpikes()
        {
            QuarantineDocksAlertDirectorState state =
                QuarantineDocksAlertDirectorState.CreateInitial();

            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 10f));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 65.99f, Threshold, HoldSeconds, 12f));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 13f));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 15.99f));
            Assert.IsTrue(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 16f));
        }

        [Test]
        public void InvalidSamplesAndClockRewindCannotDispatchTheInterdictionWave()
        {
            QuarantineDocksAlertDirectorState state =
                QuarantineDocksAlertDirectorState.CreateInitial();

            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, float.NaN, Threshold, HoldSeconds, 10f));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, -0.01f, Threshold, HoldSeconds, 10.5f));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 100.01f, Threshold, HoldSeconds, 10.75f));
            state.HighAlertSince = float.NaN;
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 10.875f));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, float.PositiveInfinity, HoldSeconds, 11f));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, float.NaN));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 20f));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 19f));
            Assert.IsFalse(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 21.99f));
            Assert.IsTrue(QuarantineDocksAlertDirector.Tick(
                ref state, 2, 70f, Threshold, HoldSeconds, 22f));
        }
    }
}
