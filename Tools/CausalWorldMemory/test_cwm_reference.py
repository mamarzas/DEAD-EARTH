"""Unit tests for the standalone Causal World Memory reference model."""
from __future__ import annotations

import copy
import json
import math
import unittest
from pathlib import Path

from cwm_reference import (
    ActorMemory,
    EventLedger,
    Exposure,
    IncidentValidationError,
    decay_memory,
    degrade_trace,
    evaluate_hypothesis,
    evaluate_incident_hypotheses,
    load_incident,
    relay_memory,
    validate_incident,
)


ROOT = Path(__file__).resolve().parents[2]
FIXTURE = ROOT / "Documentation" / "DesignData" / "red_bay_medical_incident.json"


class CausalWorldMemoryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.incident = load_incident(FIXTURE)

    def test_reference_fixture_is_consistent(self) -> None:
        validate_incident(self.incident)

    def test_missing_causal_parent_is_rejected(self) -> None:
        broken = copy.deepcopy(self.incident)
        broken["eventGraph"][0]["parentEventIds"] = ["evt.does-not-exist"]
        with self.assertRaisesRegex(IncidentValidationError, "missing parent"):
            validate_incident(broken)

    def test_causal_cycle_is_rejected(self) -> None:
        broken = copy.deepcopy(self.incident)
        for event in broken["eventGraph"]:
            event["tick"] = 1
            event["sequence"] = 1
        broken["eventGraph"][0]["parentEventIds"] = ["evt.fire.smoke-change"]
        broken["eventGraph"][-1]["parentEventIds"] = ["evt.facility.power-instability"]
        with self.assertRaisesRegex(IncidentValidationError, "causal cycle"):
            validate_incident(broken)

    def test_trace_must_reference_existing_material_profile(self) -> None:
        broken = copy.deepcopy(self.incident)
        broken["traces"][0]["materialProfile"] = "material.not-authored"
        with self.assertRaisesRegex(IncidentValidationError, "missing material profile"):
            validate_incident(broken)

    def test_event_ledger_is_idempotent(self) -> None:
        ledger = EventLedger()
        event = {"eventId": "evt.test.root", "parentEventIds": [], "tick": 1}
        first = ledger.append(event, "producer.test.once")
        second = ledger.append(event, "producer.test.once")
        self.assertEqual(first, second)
        self.assertEqual(len(ledger.events), 1)

    def test_event_ledger_rejects_idempotency_payload_conflict(self) -> None:
        ledger = EventLedger()
        ledger.append({"eventId": "evt.test.root", "parentEventIds": [], "tick": 1},
                      "producer.test.once")
        with self.assertRaisesRegex(IncidentValidationError, "idempotency conflict"):
            ledger.append({"eventId": "evt.test.root", "parentEventIds": [], "tick": 2},
                          "producer.test.once")

    def test_correlated_evidence_family_is_capped(self) -> None:
        hypothesis = {
            "hypothesisId": "hypothesis.test",
            "priorOdds": 1.0,
            "evidenceFamilies": [{
                "familyId": "family.same-cause",
                "likelihoodRatios": {"obs.a": 100.0, "obs.b": 100.0},
                "contributionCap": 1.25,
            }],
        }
        result = evaluate_hypothesis(hypothesis, {"obs.a": 1.0, "obs.b": 1.0})
        self.assertAlmostEqual(result.log_odds, 1.25)
        self.assertAlmostEqual(result.posterior, 1.0 / (1.0 + math.exp(-1.25)))

    def test_weather_degrades_dust_more_than_steel(self) -> None:
        rain = [Exposure("rain", intensity=0.8, duration=2.0)]
        dust = degrade_trace(0.9, {"rain": 0.9}, rain)
        steel = degrade_trace(0.9, {"rain": 0.03}, rain)
        self.assertLess(dust, steel)

    def test_degraded_trace_reduces_evidence_weight(self) -> None:
        intact = evaluate_incident_hypotheses(
            self.incident, ["obs.transfer-sheet"], {"trace.transfer-sheet": 1.0}
        )
        degraded = evaluate_incident_hypotheses(
            self.incident, ["obs.transfer-sheet"], {"trace.transfer-sheet": 0.1}
        )
        intact_scores = {item.hypothesis_id: item.log_odds for item in intact}
        degraded_scores = {item.hypothesis_id: item.log_odds for item in degraded}
        self.assertNotEqual(intact_scores, degraded_scores)

    def test_event_ledger_rejects_parent_after_child(self) -> None:
        ledger = EventLedger()
        ledger.append({"eventId": "evt.test.parent", "parentEventIds": [], "tick": 5, "sequence": 0},
                      "producer.parent")
        with self.assertRaisesRegex(IncidentValidationError, "parent occurs after child"):
            ledger.append({"eventId": "evt.test.child", "parentEventIds": ["evt.test.parent"],
                           "tick": 4, "sequence": 0}, "producer.child")

    def test_actor_memory_decay_never_increases_confidence(self) -> None:
        original = ActorMemory(0.8, 4.0, 1)
        decayed = decay_memory(original, elapsed=5.0, decay_lambda=0.12)
        self.assertLess(decayed.confidence, original.confidence)
        self.assertEqual(decayed.uncertainty_radius, original.uncertainty_radius)

    def test_relay_loses_confidence_and_precision(self) -> None:
        original = ActorMemory(0.8, 4.0, 1)
        relayed = relay_memory(original)
        self.assertIsNotNone(relayed)
        self.assertLess(relayed.confidence, original.confidence)
        self.assertGreater(relayed.uncertainty_radius, original.uncertainty_radius)
        self.assertEqual(relayed.remaining_hops, 0)
        self.assertIsNone(relay_memory(relayed))

    def test_hypothesis_uses_only_discovered_observations(self) -> None:
        none = evaluate_incident_hypotheses(self.incident, [])
        some = evaluate_incident_hypotheses(self.incident, ["obs.trolley-direction"])
        self.assertEqual(len(none), 3)
        self.assertEqual(len(some), 3)
        self.assertNotEqual(
            {item.hypothesis_id: item.log_odds for item in none},
            {item.hypothesis_id: item.log_odds for item in some},
        )


if __name__ == "__main__":
    unittest.main()
