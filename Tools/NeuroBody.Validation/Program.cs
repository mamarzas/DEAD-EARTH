using DeadEarth.Characters;

internal static class Program
{
    private static int passed;

    private static void Main()
    {
        Run("resting state", RestingState);
        Run("exertion response", ExertionResponse);
        Run("recovery response", RecoveryResponse);
        Run("cold wet loaded environment", ColdWetLoadedEnvironment);
        Run("impact impulse", ImpactImpulse);
        Run("threat stress response", ThreatStressResponse);
        Run("localized limb injury", LocalizedLimbInjury);
        Run("injury recovery", InjuryRecovery);
        Run("localized injury raises demand", InjuryRaisesDemand);
        Run("input bounds and NaN safety", InputBounds);
        Console.WriteLine($"NeuroBody validation: {passed}/10 checks passed.");
    }

    private static void Run(string name, Action test)
    {
        test();
        passed++;
        Console.WriteLine($"PASS {name}");
    }

    private static void RestingState()
    {
        var model = new ActorPhysiologyModel();
        var state = model.Snapshot;
        Check(state.HeartRateBpm is >= 65f and <= 80f, "resting heart rate");
        Check(state.BreathingRatePerMinute is >= 10f and <= 15f, "resting respiration");
        Near(state.BodyTemperatureC, 36.8f, 0.001f, "baseline temperature");
        Near(state.Balance, 1f, 0.001f, "baseline balance");
    }

    private static void ExertionResponse()
    {
        var model = new ActorPhysiologyModel();
        var before = model.Snapshot;
        for (var i = 0; i < 80; i++)
            model.Step(0.1f, 1f, 0f, 0.35f, 18f, 0f, 0f);

        var after = model.Snapshot;
        Check(after.HeartRateBpm > before.HeartRateBpm + 35f, "heart rate rises");
        Check(after.BreathingRatePerMinute > before.BreathingRatePerMinute + 12f, "breathing rises");
        Check(after.MuscleFatigue > before.MuscleFatigue + 0.1f, "fatigue accumulates");
    }

    private static void RecoveryResponse()
    {
        var model = new ActorPhysiologyModel();
        for (var i = 0; i < 80; i++)
            model.Step(0.1f, 1f, 0f, 0.45f, 18f, 0f, 0f);
        var exerted = model.Snapshot;

        for (var i = 0; i < 250; i++)
            model.Step(0.1f, 0f, 0f, 0f, 18f, 0f, 0f);
        var rested = model.Snapshot;

        Check(rested.MuscleFatigue < exerted.MuscleFatigue, "fatigue recovers");
        Check(rested.HeartRateBpm < exerted.HeartRateBpm, "heart rate recovers");
        Check(rested.BreathingRatePerMinute < exerted.BreathingRatePerMinute, "respiration recovers");
    }

    private static void ColdWetLoadedEnvironment()
    {
        var model = new ActorPhysiologyModel();
        for (var i = 0; i < 400; i++)
            model.Step(0.1f, 0.2f, 0f, 0f, -5f, 1f, 1f);

        var state = model.Snapshot;
        Check(state.BodyTemperatureC < 36.8f, "cold and wet reduce temperature estimate");
        Check(state.Balance < 0.8f, "wet ground and load reduce balance");
        Near(state.SurfaceWetness, 1f, 0.001f, "wetness snapshot");
        Near(state.CarriedLoad, 1f, 0.001f, "carried-load snapshot");
    }

    private static void ImpactImpulse()
    {
        var model = new ActorPhysiologyModel();
        model.AddImpactImpulse(1f);
        var state = model.Snapshot;
        Check(state.Stress > 0f && state.Adrenaline > 0f, "impact autonomic response");
        Check(state.Balance < 1f, "impact destabilizes actor");
    }

    private static void ThreatStressResponse()
    {
        var model = new ActorPhysiologyModel();
        for (var i = 0; i < 80; i++)
            model.Step(0.1f, 0f, 0f, 0.9f, 18f, 0f, 0f);
        Check(model.Snapshot.Stress > 0.5f, "nearby threat raises stress");
        Check(model.Snapshot.Adrenaline > 0.2f, "threat raises adrenaline");
    }

    private static void LocalizedLimbInjury()
    {
        var model = new ActorPhysiologyModel();
        model.AddLocalizedInjury(ActorInjuryRegion.RightArm, 0.8f);
        var state = model.Snapshot;
        Check(state.RightArmInjury > 0f, "right arm injury recorded");
        Near(state.LeftArmInjury, 0f, 0.001f, "left arm remains unaffected");
        Check(state.OverallInjury > 0f, "overall injury aggregates regions");
    }

    private static void InjuryRecovery()
    {
        var model = new ActorPhysiologyModel();
        model.AddLocalizedInjury(ActorInjuryRegion.LeftLeg, 0.9f);
        model.Step(0.1f, 0f, 0f, 0f, 18f, 0f, 0f);
        var injured = model.Snapshot;
        Check(injured.LeftLegInjury > 0f && injured.Balance < 1f, "leg injury affects balance");
        model.RecoverLocalizedInjuries(1f);
        Near(model.Snapshot.LeftLegInjury, 0f, 0.001f, "treatment clears localized injury");
    }

    private static void InjuryRaisesDemand()
    {
        var healthy = new ActorPhysiologyModel();
        var injured = new ActorPhysiologyModel();
        injured.AddLocalizedInjury(ActorInjuryRegion.RightArm, 0.9f);
        for (var i = 0; i < 80; i++)
        {
            healthy.Step(0.1f, 0.2f, 0f, 0f, 18f, 0f, 0f);
            injured.Step(0.1f, 0.2f, 0f, 0f, 18f, 0f, 0f);
        }
        Check(injured.Snapshot.HeartRateBpm > healthy.Snapshot.HeartRateBpm,
            "localized injury increases demand");
    }

    private static void InputBounds()
    {
        var model = new ActorPhysiologyModel();
        model.AddStressImpulse(float.PositiveInfinity);
        model.AddLocalizedInjury(ActorInjuryRegion.Head, float.NaN);
        for (var i = 0; i < 100; i++)
            model.Step(1f, 100f, -10f, 100f, 100f, 100f, 100f);

        var state = model.Snapshot;
        Check(state.HeartRateBpm is >= 48f and <= 190f, "heart-rate bounds");
        Check(state.BreathingRatePerMinute is >= 8f and <= 48f, "respiration bounds");
        Check(state.Stress is >= 0f and <= 1f, "stress bounds");
        Check(state.MuscleFatigue is >= 0f and <= 1f, "fatigue bounds");
        Check(state.BodyTemperatureC is >= 34.5f and <= 38.2f, "temperature bounds");
        Check(state.Adrenaline is >= 0f and <= 1f, "adrenaline bounds");
        Check(state.Balance is >= 0f and <= 1f, "balance bounds");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("FAILED: " + message);
    }

    private static void Near(float actual, float expected, float tolerance, string message)
    {
        Check(Math.Abs(actual - expected) <= tolerance,
            $"{message}: expected {expected}, got {actual}");
    }
}
