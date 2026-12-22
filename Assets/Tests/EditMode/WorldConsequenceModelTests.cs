using NUnit.Framework;
using DeadEarth.World;

public sealed class WorldConsequenceModelTests
{
    [Test]
    public void CreateStartsWithBoundedAndPredictableRegionalState()
    {
        WorldConsequenceState state = WorldConsequenceModel.Create("redbay");

        Assert.AreEqual(1, state.schemaVersion);
        Assert.AreEqual("redbay", state.regionId);
        Assert.AreEqual(1f, state.powerIntegrity);
        Assert.AreEqual(0.5f, state.supplyLevel);
        Assert.AreEqual(0, state.processedSignalIds.Length);
    }

    [Test]
    public void ReplayedSignalIsIdempotent()
    {
        WorldConsequenceState state = WorldConsequenceModel.Create("redbay");
        var signal = new WorldConsequenceSignal
        {
            signalId = "generator-west-destroyed",
            kind = WorldConsequenceSignalKind.GeneratorDestroyed,
            strength = 1f
        };

        Assert.IsTrue(WorldConsequenceModel.TryApply(state, signal, out bool firstApplied, out string firstError), firstError);
        float powerAfterFirst = state.powerIntegrity;
        Assert.IsTrue(WorldConsequenceModel.TryApply(state, signal, out bool secondApplied, out string secondError), secondError);

        Assert.IsTrue(firstApplied);
        Assert.IsFalse(secondApplied);
        Assert.AreEqual(powerAfterFirst, state.powerIntegrity);
        Assert.AreEqual(1, state.processedSignalIds.Length);
    }

    [Test]
    public void InvalidSignalDoesNotMutateState()
    {
        WorldConsequenceState state = WorldConsequenceModel.Create("redbay");
        var signal = new WorldConsequenceSignal
        {
            signalId = "../outside",
            kind = WorldConsequenceSignalKind.NoiseHeard,
            strength = 1f
        };

        Assert.IsFalse(WorldConsequenceModel.TryApply(state, signal, out bool applied, out string error));
        Assert.IsFalse(applied);
        Assert.IsNotEmpty(error);
        Assert.AreEqual(0f, state.enemyAlert);
        Assert.AreEqual(0, state.processedSignalIds.Length);
    }

    [Test]
    public void EffectsAreClampedAndTickAdvanceIsDeterministic()
    {
        WorldConsequenceState state = WorldConsequenceModel.Create("redbay");
        var noise = new WorldConsequenceSignal
        {
            signalId = "noise-east-alley",
            kind = WorldConsequenceSignalKind.NoiseHeard,
            strength = 1f
        };

        Assert.IsTrue(WorldConsequenceModel.TryApply(state, noise, out _, out string applyError), applyError);
        Assert.AreEqual(0.14f, state.enemyAlert, 0.0001f);
        Assert.IsTrue(WorldConsequenceModel.Advance(state, 4, out string advanceError), advanceError);
        Assert.AreEqual(4, state.simulationTick);
        Assert.AreEqual(0.04f, state.enemyAlert, 0.0001f);
        Assert.AreEqual(0.494f, state.supplyLevel, 0.0001f);
    }

    [Test]
    public void DarkRegionsAccumulateMoreInfectionPressure()
    {
        WorldConsequenceState powered = WorldConsequenceModel.Create("powered");
        WorldConsequenceState dark = WorldConsequenceModel.Create("dark");
        powered.powerIntegrity = 1f;
        dark.powerIntegrity = 0f;

        Assert.IsTrue(WorldConsequenceModel.Advance(powered, 10, out _));
        Assert.IsTrue(WorldConsequenceModel.Advance(dark, 10, out _));

        Assert.Greater(dark.infectionPressure, powered.infectionPressure);
        Assert.AreEqual(0.04f, dark.infectionPressure, 0.0001f);
    }

    [Test]
    public void SignalBudgetRejectsOverflowWithoutChangingState()
    {
        WorldConsequenceState state = WorldConsequenceModel.Create("redbay");
        for (int i = 0; i < WorldConsequenceModel.MaxProcessedSignals; i++)
        {
            var signal = new WorldConsequenceSignal
            {
                signalId = "signal-" + i,
                kind = WorldConsequenceSignalKind.NoiseHeard,
                strength = 0.1f
            };
            Assert.IsTrue(WorldConsequenceModel.TryApply(state, signal, out _, out string error), error);
        }

        float alertBefore = state.enemyAlert;
        var overflow = new WorldConsequenceSignal
        {
            signalId = "signal-overflow",
            kind = WorldConsequenceSignalKind.NoiseHeard,
            strength = 1f
        };

        Assert.IsFalse(WorldConsequenceModel.TryApply(state, overflow, out bool applied, out _));
        Assert.IsFalse(applied);
        Assert.AreEqual(alertBefore, state.enemyAlert);
        Assert.AreEqual(WorldConsequenceModel.MaxProcessedSignals, state.processedSignalIds.Length);
    }
}