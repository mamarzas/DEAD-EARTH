using DeadEarth.Audio;

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static void Near(double actual, double expected, string message, double tolerance = 0.0001d)
{
    Require(Math.Abs(actual - expected) <= tolerance,
        $"{message}: expected {expected:R}, received {actual:R}");
}

static int Run(string name, Action check)
{
    check();
    Console.WriteLine($"PASS {name}");
    return 1;
}

int passed = 0;

passed += Run("centisecond quantization and finite bounds", () =>
{
    Near(NaisTemporalMath.CentisecondSeconds, 0.01d, "centisecond constant");
    Near(NaisTemporalMath.QuantizeSeconds(1.236f), 1.24d, "1.236 -> 1.24");
    Near(NaisTemporalMath.QuantizeSeconds(0.004f), 0d, "sub-half-centisecond -> zero");
    Near(NaisTemporalMath.QuantizeSeconds(0.009f), 0.01d, "near-centisecond -> 0.01");
    Near(NaisTemporalMath.QuantizeSeconds(float.NaN), 0d, "NaN duration fails closed");
    Near(NaisTemporalMath.QuantizeSeconds(float.PositiveInfinity), 0d, "infinite duration fails closed");
    Near(NaisTemporalMath.QuantizeSeconds(-0.2f), 0d, "negative duration fails closed");
});

passed += Run("finite checks for both clock precisions", () =>
{
    Require(NaisTemporalMath.IsFinite(1.25f), "finite float rejected");
    Require(!NaisTemporalMath.IsFinite(float.NaN), "NaN float accepted");
    Require(!NaisTemporalMath.IsFinite(float.NegativeInfinity), "infinite float accepted");
    Require(NaisTemporalMath.IsFinite(123.456d), "finite double rejected");
    Require(!NaisTemporalMath.IsFinite(double.NaN), "NaN double accepted");
    Require(!NaisTemporalMath.IsFinite(double.PositiveInfinity), "infinite double accepted");
});

passed += Run("forward phase-crossing and exact-marker edge", () =>
{
    Require(NaisTemporalMath.CrossedPhase(0.01f, 0.03f, 0.02f),
        "forward marker crossing was missed");
    Require(!NaisTemporalMath.CrossedPhase(0.03f, 0.05f, 0.02f),
        "already-passed marker was counted again");
    Require(!NaisTemporalMath.CrossedPhase(0.02f, 0.03f, 0.02f),
        "marker at previous boundary was counted twice");
    Require(!NaisTemporalMath.CrossedPhase(0.03f, 0.01f, 0.02f),
        "reverse phase was treated as forward crossing");
});

passed += Run("phase-crossing handles a single loop wrap", () =>
{
    Require(NaisTemporalMath.CrossedPhase(0.99f, 1.03f, 0.02f),
        "marker after one wrap was missed");
    Require(!NaisTemporalMath.CrossedPhase(0.99f, 1.01f, 0.02f),
        "marker beyond current phase was reported early");
    Require(!NaisTemporalMath.CrossedPhase(float.NaN, 1.03f, 0.02f),
        "NaN phase was accepted");
});

passed += Run("loop-aware forward DSP marker prediction", () =>
{
    Require(NaisTemporalMath.TryPredictMarkerDspTime(0.1f, 1f, 0.3f, 50d, out double target),
        "forward marker prediction failed");
    Near(target, 50.2d, "forward DSP target");
    Require(NaisTemporalMath.TryPredictMarkerDspTime(0.9f, 1f, 0.1f, 50d, out double wrapped),
        "wrapped marker prediction failed");
    Near(wrapped, 50.2d, "wrapped DSP target");
});

passed += Run("loop-aware reverse DSP marker prediction", () =>
{
    Require(NaisTemporalMath.TryPredictMarkerDspTime(0.3f, -1f, 0.1f, 50d, out double reverse),
        "reverse marker prediction failed");
    Near(reverse, 50.2d, "reverse DSP target");
});

passed += Run("loop-aware predictor rejects zero and non-finite rates", () =>
{
    Require(!NaisTemporalMath.TryPredictMarkerDspTime(0.1f, 0f, 0.3f, 50d, out double zero),
        "zero rate accepted");
    Near(zero, 0d, "zero-rate output reset");
    Require(!NaisTemporalMath.TryPredictMarkerDspTime(0.1f, float.PositiveInfinity, 0.3f, 50d, out double infinity),
        "infinite rate accepted");
    Near(infinity, 0d, "infinite-rate output reset");
    Require(!NaisTemporalMath.TryPredictMarkerDspTime(0.1f, 1f, 0.3f, double.NaN, out double invalidNow),
        "NaN DSP now accepted");
    Near(invalidNow, 0d, "invalid-now output reset");
});

passed += Run("one-shot marker predicts inside the current clip only", () =>
{
    Require(NaisTemporalMath.TryPredictOneShotMarkerDspTime(0f, 1f, 0.02f, 50d, out double before),
        "one-shot before-marker prediction failed");
    Near(before, 50.02d, "one-shot before marker");
    Require(NaisTemporalMath.TryPredictOneShotMarkerDspTime(0.01f, 0.5f, 0.02f, 50d, out double slower),
        "slower playback prediction failed");
    Near(slower, 50.02d, "one-shot rate-scaled marker");
});

passed += Run("one-shot marker never wraps after the phase was passed", () =>
{
    Require(NaisTemporalMath.TryPredictOneShotMarkerDspTime(0.04f, 1f, 0.02f, 50d, out double passedMarker),
        "passed marker must safely choose the present DSP time");
    Near(passedMarker, 50d, "passed marker does not wrap to next cycle");
    Require(NaisTemporalMath.TryPredictOneShotMarkerDspTime(0.99f, 1f, 0.02f, 50d, out double completed),
        "completed clip must safely choose the present DSP time");
    Near(completed, 50d, "completed clip does not wrap");
});

passed += Run("one-shot marker clamps clip phase and marker bounds", () =>
{
    Require(NaisTemporalMath.TryPredictOneShotMarkerDspTime(-0.5f, 1f, 0.02f, 10d, out double negativePhase),
        "negative normalized phase should clamp");
    Near(negativePhase, 10.02d, "negative phase clamp");
    Require(NaisTemporalMath.TryPredictOneShotMarkerDspTime(0.4f, 1f, 1.5f, 10d, out double highMarker),
        "high marker should clamp");
    Near(highMarker, 10.6d, "high marker clamp");
});

passed += Run("one-shot predictor rejects reverse zero and malformed clock values", () =>
{
    Require(!NaisTemporalMath.TryPredictOneShotMarkerDspTime(0.1f, 0f, 0.02f, 50d, out double zero),
        "zero one-shot rate accepted");
    Near(zero, 0d, "zero-rate output reset");
    Require(!NaisTemporalMath.TryPredictOneShotMarkerDspTime(0.1f, -1f, 0.02f, 50d, out double reverse),
        "reverse one-shot rate accepted");
    Near(reverse, 0d, "reverse-rate output reset");
    Require(!NaisTemporalMath.TryPredictOneShotMarkerDspTime(float.NaN, 1f, 0.02f, 50d, out double nanPhase),
        "NaN normalized phase accepted");
    Near(nanPhase, 0d, "NaN-phase output reset");
    Require(!NaisTemporalMath.TryPredictOneShotMarkerDspTime(0.1f, 1f, 0.02f, double.PositiveInfinity, out double infiniteNow),
        "infinite DSP time accepted");
    Near(infiniteNow, 0d, "infinite-now output reset");
});

Console.WriteLine($"NAIS temporal math validation: {passed}/11 executable contracts passed.");
