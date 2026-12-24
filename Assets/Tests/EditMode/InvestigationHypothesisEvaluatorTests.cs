using System;
using System.Collections.Generic;
using DeadEarth.Story;
using NUnit.Framework;

namespace DeadEarth.Tests
{
    public sealed class InvestigationHypothesisEvaluatorTests
    {
        [Test]
        public void NoDiscoveredEvidenceLeavesHypothesisUnresolved()
        {
            var hypothesis = new InvestigationHypothesisEvaluator.Hypothesis(
                "hypothesis.transfer", new[] { "obs.paper", "obs.audio" }, Array.Empty<string>());

            var result = InvestigationHypothesisEvaluator.Evaluate(
                hypothesis, new List<InvestigationHypothesisEvaluator.Observation>());

            Assert.AreEqual(InvestigationHypothesisEvaluator.ConfidenceBand.Unresolved, result.confidence);
            Assert.AreEqual(2, result.unseenReferences);
        }

        [Test]
        public void CorrelatedObservationsCannotCreateIndependentCorroboration()
        {
            var hypothesis = new InvestigationHypothesisEvaluator.Hypothesis(
                "hypothesis.transfer", new[] { "obs.radio.a", "obs.radio.b", "obs.radio.c" }, Array.Empty<string>());
            var discovered = new List<InvestigationHypothesisEvaluator.Observation>
            {
                new InvestigationHypothesisEvaluator.Observation("obs.radio.a", "family.radio", 1f),
                new InvestigationHypothesisEvaluator.Observation("obs.radio.b", "family.radio", .9f),
                new InvestigationHypothesisEvaluator.Observation("obs.radio.c", "family.radio", .8f)
            };

            var result = InvestigationHypothesisEvaluator.Evaluate(hypothesis, discovered);

            Assert.AreEqual(1, result.supportingFamilies);
            Assert.AreEqual(InvestigationHypothesisEvaluator.ConfidenceBand.Weak, result.confidence);
            Assert.That(result.supportStrength, Is.EqualTo(1f).Within(.001f));
        }

        [Test]
        public void ThreeIndependentFamiliesCanProduceStrongConfidence()
        {
            var hypothesis = new InvestigationHypothesisEvaluator.Hypothesis(
                "hypothesis.transfer", new[] { "obs.paper", "obs.witness", "obs.signal" }, Array.Empty<string>());
            var discovered = new List<InvestigationHypothesisEvaluator.Observation>
            {
                new InvestigationHypothesisEvaluator.Observation("obs.paper", "family.paper", .9f),
                new InvestigationHypothesisEvaluator.Observation("obs.witness", "family.witness", .9f),
                new InvestigationHypothesisEvaluator.Observation("obs.signal", "family.signal", .9f)
            };

            var result = InvestigationHypothesisEvaluator.Evaluate(hypothesis, discovered);

            Assert.AreEqual(InvestigationHypothesisEvaluator.ConfidenceBand.Strong, result.confidence);
            Assert.AreEqual(3, result.supportingFamilies);
        }

        [Test]
        public void ContradictingEvidenceReducesConfidence()
        {
            var hypothesis = new InvestigationHypothesisEvaluator.Hypothesis(
                "hypothesis.transfer", new[] { "obs.paper", "obs.witness", "obs.signal" },
                new[] { "obs.door", "obs.log" });
            var discovered = new List<InvestigationHypothesisEvaluator.Observation>
            {
                new InvestigationHypothesisEvaluator.Observation("obs.paper", "family.paper", .9f),
                new InvestigationHypothesisEvaluator.Observation("obs.witness", "family.witness", .9f),
                new InvestigationHypothesisEvaluator.Observation("obs.signal", "family.signal", .9f),
                new InvestigationHypothesisEvaluator.Observation("obs.door", "family.door", .8f),
                new InvestigationHypothesisEvaluator.Observation("obs.log", "family.log", .8f)
            };

            var result = InvestigationHypothesisEvaluator.Evaluate(hypothesis, discovered);

            Assert.AreEqual(InvestigationHypothesisEvaluator.ConfidenceBand.Corroborated, result.confidence);
            Assert.Greater(result.contradictionStrength, 0f);
        }

        [Test]
        public void SameEvidenceFamilyOnBothSidesIsMarkedAmbiguousAndExcluded()
        {
            var hypothesis = new InvestigationHypothesisEvaluator.Hypothesis(
                "hypothesis.transfer", new[] { "obs.radio.support" }, new[] { "obs.radio.contra" });
            var discovered = new List<InvestigationHypothesisEvaluator.Observation>
            {
                new InvestigationHypothesisEvaluator.Observation("obs.radio.support", "family.radio", .9f),
                new InvestigationHypothesisEvaluator.Observation("obs.radio.contra", "family.radio", .9f)
            };

            var result = InvestigationHypothesisEvaluator.Evaluate(hypothesis, discovered);

            Assert.AreEqual(1, result.ambiguousReferences);
            Assert.AreEqual(0, result.supportingFamilies);
            Assert.AreEqual(0, result.contradictingFamilies);
            Assert.AreEqual(InvestigationHypothesisEvaluator.ConfidenceBand.Unresolved, result.confidence);
        }
    }
}
