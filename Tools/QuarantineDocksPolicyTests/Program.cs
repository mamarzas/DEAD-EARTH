using DeadEarth.Encounters;

static class Program
{
    private const float Threshold = 66f;
    private const float HoldSeconds = 3f;
    private static int assertions;

    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition)
            throw new InvalidOperationException("Encounter alert policy assertion failed: " + message);
    }

    private static void PhaseGateAndExactContinuousHold()
    {
        QuarantineDocksAlertDirectorState state = QuarantineDocksAlertDirectorState.CreateInitial();
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 1, 100f, Threshold, HoldSeconds, 10f),
            "phase 1 must not arm the high-alert wave");
        Check(!state.IsHolding, "phase 1 must not retain an alert hold");

        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 65.99f, Threshold, HoldSeconds, 10f),
            "alert below threshold must not arm");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 66f, Threshold, HoldSeconds, 10f),
            "first qualifying sample starts, but does not complete, the hold");
        Check(state.IsHolding, "qualifying sample must expose a hold state");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 75f, Threshold, HoldSeconds, 12.99f),
            "2.99 seconds is insufficient");
        Check(QuarantineDocksAlertDirector.Tick(ref state, 2, 66f, Threshold, HoldSeconds, 13f),
            "exactly 3.00 continuous seconds must qualify");
        Check(state.HighAlertReady, "hold completion must stage dispatch");
        Check(!state.HighAlertDispatched, "Tick must not commit dispatch before wave spawn succeeds");
        QuarantineDocksAlertDirector.MarkDispatched(ref state);
        Check(state.HighAlertDispatched, "successful spawn commit must mark dispatch");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 100f, Threshold, HoldSeconds, 30f),
            "dispatched wave must remain one-shot");
    }

    private static void ThresholdDropResetsInsteadOfAccumulatingSpikes()
    {
        QuarantineDocksAlertDirectorState state = QuarantineDocksAlertDirectorState.CreateInitial();
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 80f, Threshold, HoldSeconds, 1f),
            "first spike starts the hold");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 65.99f, Threshold, HoldSeconds, 2.99f),
            "a sub-threshold sample resets the hold");
        Check(!state.IsHolding, "hold UI state clears after the threshold drop");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 90f, Threshold, HoldSeconds, 3f),
            "a new spike starts a new hold rather than accumulating with the previous one");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 90f, Threshold, HoldSeconds, 5.99f),
            "new hold still requires the full duration");
        Check(QuarantineDocksAlertDirector.Tick(ref state, 2, 90f, Threshold, HoldSeconds, 6f),
            "new continuous interval qualifies at 3.00 seconds");
    }

    private static void InvalidSamplesAndClockRewindFailClosed()
    {
        QuarantineDocksAlertDirectorState state = QuarantineDocksAlertDirectorState.CreateInitial();
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, float.NaN, Threshold, HoldSeconds, 1f),
            "NaN alert must not arm");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, -0.01f, Threshold, HoldSeconds, 1.5f),
            "alert below zero must fail closed");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 100.01f, Threshold, HoldSeconds, 1.75f),
            "alert above 100 must fail closed");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 90f, float.PositiveInfinity, HoldSeconds, 2f),
            "infinite threshold must not arm");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 90f, Threshold, float.NaN, 3f),
            "NaN hold duration must not arm");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 90f, Threshold, HoldSeconds, float.PositiveInfinity),
            "infinite clock must not arm");
        state.HighAlertSince = float.NaN;
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 90f, Threshold, HoldSeconds, 19.5f),
            "corrupted internal hold timestamp must reset instead of dispatching");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 90f, Threshold, HoldSeconds, 20f),
            "first valid sample after invalid data starts a fresh interval");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 90f, Threshold, HoldSeconds, 19f),
            "clock rewind must reset the hold start");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 90f, Threshold, HoldSeconds, 21.99f),
            "clock rewind recovery cannot reuse prior elapsed time");
        Check(QuarantineDocksAlertDirector.Tick(ref state, 2, 90f, Threshold, HoldSeconds, 22f),
            "clock rewind recovery qualifies only after a new full hold");
    }

    private static void InvalidThresholdAndHoldAreRejected()
    {
        QuarantineDocksAlertDirectorState state = QuarantineDocksAlertDirectorState.CreateInitial();
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 100f, 95.01f, HoldSeconds, 10f),
            "threshold above supported domain must fail closed");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 100f, 49.99f, HoldSeconds, 11f),
            "threshold below supported domain must fail closed");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 100f, Threshold, 0.99f, 12f),
            "hold below supported domain must fail closed");
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 100f, Threshold, 10.01f, 13f),
            "hold above supported domain must fail closed");
    }

    private static void HundredHertzBoundarySweep()
    {
        QuarantineDocksAlertDirectorState state = QuarantineDocksAlertDirectorState.CreateInitial();
        Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 70f, Threshold, HoldSeconds, 10f),
            "100 Hz sweep starts at t=10.00");
        for (int sample = 1; sample < 300; sample++)
        {
            float now = (float)(10.0 + sample / 100.0);
            Check(!QuarantineDocksAlertDirector.Tick(ref state, 2, 70f, Threshold, HoldSeconds, now),
                "100 Hz sample " + sample + " must remain below the exact 3.00-second boundary");
        }
        Check(QuarantineDocksAlertDirector.Tick(ref state, 2, 70f, Threshold, HoldSeconds, 13f),
            "100 Hz sweep must qualify at t=13.00 exactly");
    }

    public static void Main()
    {
        PhaseGateAndExactContinuousHold();
        ThresholdDropResetsInsteadOfAccumulatingSpikes();
        InvalidSamplesAndClockRewindFailClosed();
        InvalidThresholdAndHoldAreRejected();
        HundredHertzBoundarySweep();
        Console.WriteLine("Encounter alert policy tests: PASS (" + assertions + " assertions, production C# source linked directly).");
    }
}
