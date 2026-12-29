using NUnit.Framework;

namespace DeadEarth.Tests
{
    public sealed class NaisTemporalMathTests
    {
        [Test]
        public void QuantizeSeconds_UsesCentisecondStepsAndFailsClosedOnInvalidInput()
        {
            Assert.That(DeadEarth.Audio.NaisTemporalMath.QuantizeSeconds(1.236f), Is.EqualTo(1.24f).Within(0.0001f));
            Assert.AreEqual(0f, DeadEarth.Audio.NaisTemporalMath.QuantizeSeconds(float.NaN));
            Assert.AreEqual(0f, DeadEarth.Audio.NaisTemporalMath.QuantizeSeconds(float.PositiveInfinity));
            Assert.AreEqual(0f, DeadEarth.Audio.NaisTemporalMath.QuantizeSeconds(-0.2f));
        }

        [Test]
        public void CrossedPhase_DetectsForwardCrossingAndSingleWrap()
        {
            Assert.IsTrue(DeadEarth.Audio.NaisTemporalMath.CrossedPhase(0.01f, 0.03f, 0.02f));
            Assert.IsFalse(DeadEarth.Audio.NaisTemporalMath.CrossedPhase(0.03f, 0.05f, 0.02f));
            Assert.IsTrue(DeadEarth.Audio.NaisTemporalMath.CrossedPhase(0.99f, 1.03f, 0.02f));
            Assert.IsFalse(DeadEarth.Audio.NaisTemporalMath.CrossedPhase(0.03f, 0.01f, 0.02f));
        }

        [Test]
        public void TryPredictMarkerDspTime_HandlesForwardAndReversePlayback()
        {
            Assert.IsTrue(DeadEarth.Audio.NaisTemporalMath.TryPredictMarkerDspTime(0.1f, 1f, 0.3f, 50d, out double forward));
            Assert.That(forward, Is.EqualTo(50.2d).Within(0.0001d));
            Assert.IsTrue(DeadEarth.Audio.NaisTemporalMath.TryPredictMarkerDspTime(0.3f, -1f, 0.1f, 50d, out double reverse));
            Assert.That(reverse, Is.EqualTo(50.2d).Within(0.0001d));
        }


        [Test]
        public void TryPredictOneShotMarkerDspTime_DoesNotWrapWhenTheMarkerHasPassed()
        {
            Assert.IsTrue(DeadEarth.Audio.NaisTemporalMath.TryPredictOneShotMarkerDspTime(
                0f, 1f, 0.02f, 50d, out double beforeMarker));
            Assert.That(beforeMarker, Is.EqualTo(50.02d).Within(0.0001d));

            Assert.IsTrue(DeadEarth.Audio.NaisTemporalMath.TryPredictOneShotMarkerDspTime(
                0.04f, 1f, 0.02f, 50d, out double afterMarker));
            Assert.That(afterMarker, Is.EqualTo(50d).Within(0.0001d));

            Assert.IsTrue(DeadEarth.Audio.NaisTemporalMath.TryPredictOneShotMarkerDspTime(
                0.99f, 1f, 0.02f, 50d, out double completedClip));
            Assert.That(completedClip, Is.EqualTo(50d).Within(0.0001d));
        }

        [Test]
        public void TryPredictOneShotMarkerDspTime_RejectsInvalidAndReversePlaybackRates()
        {
            Assert.IsFalse(DeadEarth.Audio.NaisTemporalMath.TryPredictOneShotMarkerDspTime(
                0.1f, 0f, 0.02f, 50d, out double zeroRate));
            Assert.IsFalse(DeadEarth.Audio.NaisTemporalMath.TryPredictOneShotMarkerDspTime(
                0.1f, -1f, 0.02f, 50d, out double reverseRate));
            Assert.IsFalse(DeadEarth.Audio.NaisTemporalMath.TryPredictOneShotMarkerDspTime(
                float.NaN, 1f, 0.02f, 50d, out double invalidPhase));
            Assert.AreEqual(0d, zeroRate);
            Assert.AreEqual(0d, reverseRate);
            Assert.AreEqual(0d, invalidPhase);
        }

        [Test]
        public void TryPredictMarkerDspTime_RejectsZeroAndNonFiniteRates()
        {
            Assert.IsFalse(DeadEarth.Audio.NaisTemporalMath.TryPredictMarkerDspTime(0.1f, 0f, 0.3f, 50d, out double zeroRate));
            Assert.AreEqual(0d, zeroRate);
            Assert.IsFalse(DeadEarth.Audio.NaisTemporalMath.TryPredictMarkerDspTime(0.1f, float.PositiveInfinity, 0.3f, 50d, out double infiniteRate));
            Assert.AreEqual(0d, infiniteRate);
        }
    }
}
