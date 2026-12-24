using System;
using System.Collections.Generic;

namespace DeadEarth.Story
{
    /// <summary>
    /// A qualitative, deterministic view over observations the player has actually discovered.
    /// This evaluator never reads authored incident truth or hidden world events.
    /// </summary>
    public static class InvestigationHypothesisEvaluator
    {
        public enum ConfidenceBand { Unresolved = 0, Weak = 1, Corroborated = 2, Strong = 3 }

        [Serializable]
        public sealed class Observation
        {
            public string id;
            public string evidenceFamily;
            public float reliability = 1f;

            public Observation(string id, string evidenceFamily, float reliability = 1f)
            {
                this.id = id;
                this.evidenceFamily = evidenceFamily;
                this.reliability = IsFinite(reliability) ? Clamp01(reliability) : 0f;
            }
        }

        [Serializable]
        public sealed class Hypothesis
        {
            public string id;
            public string[] supports = Array.Empty<string>();
            public string[] contradicts = Array.Empty<string>();

            public Hypothesis(string id, string[] supports, string[] contradicts)
            {
                this.id = id;
                this.supports = supports ?? Array.Empty<string>();
                this.contradicts = contradicts ?? Array.Empty<string>();
            }
        }

        [Serializable]
        public sealed class Evaluation
        {
            public string hypothesisId;
            public ConfidenceBand confidence;
            public int supportingFamilies;
            public int contradictingFamilies;
            public int unseenReferences;
            public int ambiguousReferences;
            public float supportStrength;
            public float contradictionStrength;
            public string[] supportingObservationIds = Array.Empty<string>();
            public string[] contradictingObservationIds = Array.Empty<string>();
        }

        // Correlated observations are capped by family. If one family appears on both
        // sides, that family is treated as ambiguous and contributes to neither side.
        public static Evaluation Evaluate(Hypothesis hypothesis, IList<Observation> discovered)
        {
            if (hypothesis == null || string.IsNullOrWhiteSpace(hypothesis.id))
                throw new ArgumentException("A stable hypothesis ID is required.", nameof(hypothesis));

            var result = new Evaluation { hypothesisId = hypothesis.id };
            var observedById = new Dictionary<string, Observation>(StringComparer.Ordinal);
            if (discovered != null)
            {
                for (int i = 0; i < discovered.Count; i++)
                {
                    Observation item = discovered[i];
                    if (item == null || string.IsNullOrWhiteSpace(item.id) ||
                        string.IsNullOrWhiteSpace(item.evidenceFamily))
                        continue;
                    if (!observedById.ContainsKey(item.id))
                        observedById.Add(item.id, item);
                }
            }

            HashSet<string> supportRefs = ToSet(hypothesis.supports);
            HashSet<string> contradictionRefs = ToSet(hypothesis.contradicts);
            var sharedIds = new HashSet<string>(supportRefs, StringComparer.Ordinal);
            sharedIds.IntersectWith(contradictionRefs);

            var supportFamilies = new Dictionary<string, Observation>(StringComparer.Ordinal);
            var contradictionFamilies = new Dictionary<string, Observation>(StringComparer.Ordinal);
            var supportIds = new List<string>();
            var contradictionIds = new List<string>();

            Accumulate(supportRefs, sharedIds, observedById, supportFamilies, supportIds,
                ref result.unseenReferences, ref result.ambiguousReferences);
            Accumulate(contradictionRefs, sharedIds, observedById, contradictionFamilies, contradictionIds,
                ref result.unseenReferences, ref result.ambiguousReferences);

            var crossSideFamilies = new HashSet<string>(supportFamilies.Keys, StringComparer.Ordinal);
            crossSideFamilies.IntersectWith(contradictionFamilies.Keys);
            foreach (string family in crossSideFamilies)
            {
                supportFamilies.Remove(family);
                contradictionFamilies.Remove(family);
                result.ambiguousReferences++;
            }

            result.supportingFamilies = supportFamilies.Count;
            result.contradictingFamilies = contradictionFamilies.Count;
            result.supportStrength = MeanReliability(supportFamilies);
            result.contradictionStrength = MeanReliability(contradictionFamilies);
            result.supportingObservationIds = FilterByRemainingFamilies(supportIds, observedById, supportFamilies);
            result.contradictingObservationIds = FilterByRemainingFamilies(contradictionIds, observedById, contradictionFamilies);

            if (result.supportingFamilies == 0 && result.contradictingFamilies == 0)
                result.confidence = ConfidenceBand.Unresolved;
            else
            {
                float net = result.supportStrength - result.contradictionStrength;
                if (result.supportingFamilies >= 3 && net >= 0.55f &&
                    result.contradictionStrength <= 0.15f)
                    result.confidence = ConfidenceBand.Strong;
                else if (result.supportingFamilies >= 2 && net >= 0.25f)
                    result.confidence = ConfidenceBand.Corroborated;
                else
                    result.confidence = ConfidenceBand.Weak;
            }
            return result;
        }

        private static void Accumulate(
            HashSet<string> references,
            HashSet<string> sharedIds,
            Dictionary<string, Observation> observedById,
            Dictionary<string, Observation> byFamily,
            List<string> matchedIds,
            ref int unseen,
            ref int ambiguous)
        {
            foreach (string id in references)
            {
                if (sharedIds.Contains(id)) { ambiguous++; continue; }
                if (!observedById.TryGetValue(id, out Observation observation))
                { unseen++; continue; }

                float reliability = IsFinite(observation.reliability)
                    ? Clamp01(observation.reliability) : 0f;
                if (!byFamily.TryGetValue(observation.evidenceFamily, out Observation existing) ||
                    reliability > existing.reliability)
                    byFamily[observation.evidenceFamily] = observation;
                matchedIds.Add(id);
            }
        }

        private static string[] FilterByRemainingFamilies(
            List<string> ids,
            Dictionary<string, Observation> observedById,
            Dictionary<string, Observation> remainingFamilies)
        {
            var result = new List<string>();
            for (int i = 0; i < ids.Count; i++)
                if (observedById.TryGetValue(ids[i], out Observation item) &&
                    remainingFamilies.ContainsKey(item.evidenceFamily))
                    result.Add(ids[i]);
            return result.ToArray();
        }

        private static HashSet<string> ToSet(string[] values)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (values == null) return set;
            for (int i = 0; i < values.Length; i++)
                if (!string.IsNullOrWhiteSpace(values[i])) set.Add(values[i]);
            return set;
        }

        private static float MeanReliability(Dictionary<string, Observation> families)
        {
            if (families.Count == 0) return 0f;
            float total = 0f;
            foreach (Observation item in families.Values)
                total += IsFinite(item.reliability) ? Clamp01(item.reliability) : 0f;
            return total / families.Count;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
