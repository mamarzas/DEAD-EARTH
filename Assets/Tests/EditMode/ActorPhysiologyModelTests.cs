using NUnit.Framework;
using DeadEarth.Characters;

namespace DeadEarth.Tests
{
    public sealed class ActorPhysiologyModelTests
    {
        [Test]
        public void RestingStateStartsWithinExpectedPresentationRanges()
        {
            var model = new ActorPhysiologyModel();
            ActorPhysiologySnapshot state = model.Snapshot;

            Assert.That(state.HeartRateBpm, Is.InRange(65f, 80f));
            Assert.That(state.BreathingRatePerMinute, Is.InRange(10f, 15f));
            Assert.That(state.BodyTemperatureC, Is.EqualTo(36.8f).Within(0.001f));
            Assert.That(state.Balance, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void SustainedExertionRaisesCardiorespiratoryLoadAndFatigue()
        {
            var model = new ActorPhysiologyModel();
            ActorPhysiologySnapshot before = model.Snapshot;

            for (int i = 0; i < 80; i++)
                model.Step(0.1f, 1f, 0f, 0.35f, 18f, 0f, 0f);

            ActorPhysiologySnapshot after = model.Snapshot;
            Assert.Greater(after.HeartRateBpm, before.HeartRateBpm + 35f);
            Assert.Greater(after.BreathingRatePerMinute, before.BreathingRatePerMinute + 12f);
            Assert.Greater(after.MuscleFatigue, before.MuscleFatigue + 0.1f);
            Assert.Greater(after.Stress, before.Stress);
        }

        [Test]
        public void RestingRecoveryReducesFatigueAndCardiorespiratoryLoad()
        {
            var model = new ActorPhysiologyModel();
            for (int i = 0; i < 80; i++)
                model.Step(0.1f, 1f, 0f, 0.45f, 18f, 0f, 0f);

            ActorPhysiologySnapshot exerted = model.Snapshot;
            for (int i = 0; i < 250; i++)
                model.Step(0.1f, 0f, 0f, 0f, 18f, 0f, 0f);

            ActorPhysiologySnapshot rested = model.Snapshot;
            Assert.Less(rested.MuscleFatigue, exerted.MuscleFatigue);
            Assert.Less(rested.HeartRateBpm, exerted.HeartRateBpm);
            Assert.Less(rested.BreathingRatePerMinute, exerted.BreathingRatePerMinute);
        }

        [Test]
        public void ColdWetEnvironmentAndCarriedLoadReduceThermalComfortAndBalance()
        {
            var model = new ActorPhysiologyModel();
            for (int i = 0; i < 400; i++)
                model.Step(0.1f, 0.2f, 0f, 0f, -5f, 1f, 1f);

            ActorPhysiologySnapshot state = model.Snapshot;
            Assert.Less(state.BodyTemperatureC, 36.8f);
            Assert.Less(state.Balance, 0.8f);
            Assert.That(state.SurfaceWetness, Is.EqualTo(1f).Within(0.001f));
            Assert.That(state.CarriedLoad, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void ImpactProducesBoundedStressAndAdrenalineResponse()
        {
            var model = new ActorPhysiologyModel();
            model.AddImpactImpulse(1f);
            ActorPhysiologySnapshot state = model.Snapshot;

            Assert.That(state.Stress, Is.InRange(0f, 1f));
            Assert.That(state.Adrenaline, Is.InRange(0f, 1f));
            Assert.Less(state.Balance, 1f);
        }

        [Test]
        public void InjuryRaisesCardiorespiratoryLoadAndReducesBalance()
        {
            var model = new ActorPhysiologyModel();
            for (int i = 0; i < 80; i++)
                model.Step(0.1f, 0f, 0.75f, 0.1f, 18f, 0f, 0f);

            ActorPhysiologySnapshot state = model.Snapshot;
            Assert.Greater(state.HeartRateBpm, 68f);
            Assert.Less(state.Balance, 0.9f);
        }

        [Test]
        public void ImpactInstabilityPersistsBrieflyAndThenRecovers()
        {
            var model = new ActorPhysiologyModel();
            model.AddImpactImpulse(1f);
            model.Step(0.1f, 0f, 0f, 0f, 18f, 0f, 0f);
            ActorPhysiologySnapshot impacted = model.Snapshot;

            for (int i = 0; i < 300; i++)
                model.Step(0.1f, 0f, 0f, 0f, 18f, 0f, 0f);

            ActorPhysiologySnapshot recovered = model.Snapshot;
            Assert.Less(impacted.Balance, 1f);
            Assert.Greater(recovered.Balance, impacted.Balance);
        }

        [Test]
        public void LocalizedArmInjuryIsTrackedIndependently()
        {
            var model = new ActorPhysiologyModel();
            model.AddLocalizedInjury(ActorInjuryRegion.RightArm, 0.8f);

            ActorPhysiologySnapshot state = model.Snapshot;
            Assert.Greater(state.RightArmInjury, 0f);
            Assert.That(state.LeftArmInjury, Is.EqualTo(0f).Within(0.001f));
            Assert.Greater(state.OverallInjury, 0f);
        }

        [Test]
        public void LocalizedLegInjuryReducesBalanceAndTreatmentClearsIt()
        {
            var model = new ActorPhysiologyModel();
            model.AddLocalizedInjury(ActorInjuryRegion.LeftLeg, 0.9f);
            model.Step(0.1f, 0f, 0f, 0f, 18f, 0f, 0f);
            ActorPhysiologySnapshot injured = model.Snapshot;

            Assert.Less(injured.Balance, 1f);
            Assert.Greater(injured.LeftLegInjury, 0f);

            model.RecoverLocalizedInjuries(1f);
            Assert.That(model.Snapshot.LeftLegInjury, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void LocalizedInjuryRaisesCardiorespiratoryDemand()
        {
            var healthy = new ActorPhysiologyModel();
            var injured = new ActorPhysiologyModel();
            injured.AddLocalizedInjury(ActorInjuryRegion.RightArm, 0.9f);

            for (int i = 0; i < 80; i++)
            {
                healthy.Step(0.1f, 0.2f, 0f, 0f, 18f, 0f, 0f);
                injured.Step(0.1f, 0.2f, 0f, 0f, 18f, 0f, 0f);
            }

            Assert.Greater(injured.Snapshot.HeartRateBpm, healthy.Snapshot.HeartRateBpm);
        }

        [Test]
        public void ExtremeInputsCannotPushStateOutsideSafeBounds()
        {
            var model = new ActorPhysiologyModel();
            model.AddStressImpulse(100f);
            for (int i = 0; i < 100; i++)
                model.Step(1f, 100f, -10f, 100f, 100f, 100f, 100f);

            ActorPhysiologySnapshot state = model.Snapshot;
            Assert.That(state.HeartRateBpm, Is.InRange(48f, 190f));
            Assert.That(state.BreathingRatePerMinute, Is.InRange(8f, 48f));
            Assert.That(state.Stress, Is.InRange(0f, 1f));
            Assert.That(state.MuscleFatigue, Is.InRange(0f, 1f));
            Assert.That(state.BodyTemperatureC, Is.InRange(34.5f, 38.2f));
            Assert.That(state.Adrenaline, Is.InRange(0f, 1f));
            Assert.That(state.Balance, Is.InRange(0f, 1f));
        }
    }
}
