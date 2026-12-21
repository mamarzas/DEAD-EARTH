"""Deterministic, engine-independent reference model for Causal World Memory.

This package validates authored incident graphs and provides small, pure functions
for evidence inference, material exposure, and bounded actor-memory decay. It is
a domain reference and content-validation tool, not a game runtime.
"""
from __future__ import annotations

import argparse
import json
import math
from dataclasses import dataclass
from pathlib import Path
from typing import Any, Iterable, Mapping, Sequence


class IncidentValidationError(ValueError):
    """Raised when an incident fixture violates the CWM domain contract."""


@dataclass(frozen=True)
class Exposure:
    channel: str
    intensity: float
    duration: float


@dataclass(frozen=True)
class ActorMemory:
    confidence: float
    uncertainty_radius: float
    remaining_hops: int


@dataclass(frozen=True)
class HypothesisResult:
    hypothesis_id: str
    posterior: float
    confidence_band: str
    log_odds: float


def _require(condition: bool, message: str) -> None:
    if not condition:
        raise IncidentValidationError(message)


def _finite_number(value: Any, label: str, minimum: float | None = None) -> float:
    _require(isinstance(value, (int, float)) and not isinstance(value, bool), f"{label} must be numeric")
    number = float(value)
    _require(math.isfinite(number), f"{label} must be finite")
    if minimum is not None:
        _require(number >= minimum, f"{label} must be >= {minimum}")
    return number


def validate_incident(document: Mapping[str, Any]) -> None:
    """Validate cross-references and invariants not expressible in JSON Schema."""
    _require(document.get("schemaVersion") == 1, "unsupported incident schemaVersion")
    for key in ("incidentId", "regionId", "rulesetRevision"):
        _require(isinstance(document.get(key), str) and document[key], f"missing {key}")

    events = document.get("eventGraph")
    traces = document.get("traces")
    observations = document.get("observationDefinitions")
    hypotheses = document.get("hypotheses")
    profiles = document.get("environmentProfiles", [])
    _require(isinstance(events, list) and events, "eventGraph must be a non-empty array")
    _require(isinstance(traces, list) and traces, "traces must be a non-empty array")
    _require(isinstance(observations, list), "observationDefinitions must be an array")
    _require(isinstance(hypotheses, list) and len(hypotheses) >= 2, "at least two hypotheses are required")

    event_by_id: dict[str, Mapping[str, Any]] = {}
    idempotency_ids: set[str] = set()
    for event in events:
        event_id = event.get("eventId")
        _require(isinstance(event_id, str) and event_id, "event has no eventId")
        _require(event_id not in event_by_id, f"duplicate eventId: {event_id}")
        event_by_id[event_id] = event
        _require(isinstance(event.get("tick"), int) and event["tick"] >= 0, f"invalid tick: {event_id}")
        _require(isinstance(event.get("sequence"), int) and event["sequence"] >= 0, f"invalid sequence: {event_id}")
        _require(isinstance(event.get("parentEventIds"), list), f"invalid parents: {event_id}")
        _require(len(event["parentEventIds"]) == len(set(event["parentEventIds"])),
                 f"duplicate causal parent: {event_id}")
        _require(isinstance(event.get("targetIds", []), list), f"invalid targetIds: {event_id}")
        _require(isinstance(event.get("payload", {}), dict), f"invalid payload: {event_id}")
        _require(event.get("persistence") in {"transient", "session", "campaign"}, f"invalid persistence: {event_id}")
        if "position" in event and event["position"] is not None:
            _require(
                isinstance(event["position"], list)
                and len(event["position"]) == 3
                and all(math.isfinite(float(v)) for v in event["position"]),
                f"invalid position: {event_id}",
            )

    for event_id, event in event_by_id.items():
        for parent_id in event["parentEventIds"]:
            _require(parent_id in event_by_id, f"missing parent {parent_id} referenced by {event_id}")
            parent = event_by_id[parent_id]
            parent_order = (parent["tick"], parent["sequence"])
            child_order = (event["tick"], event["sequence"])
            _require(parent_order <= child_order, f"causal parent {parent_id} occurs after child {event_id}")

    # Three-colour DFS rejects causal cycles and remains deterministic for authored order.
    unvisited, visiting, visited = 0, 1, 2
    marks = {event_id: unvisited for event_id in event_by_id}

    def visit(event_id: str) -> None:
        if marks[event_id] == visiting:
            raise IncidentValidationError(f"causal cycle detected at {event_id}")
        if marks[event_id] == visited:
            return
        marks[event_id] = visiting
        for parent_id in event_by_id[event_id]["parentEventIds"]:
            visit(parent_id)
        marks[event_id] = visited

    for event_id in event_by_id:
        visit(event_id)

    trace_by_id: dict[str, Mapping[str, Any]] = {}
    for trace in traces:
        trace_id = trace.get("traceId")
        _require(isinstance(trace_id, str) and trace_id, "trace has no traceId")
        _require(trace_id not in trace_by_id, f"duplicate traceId: {trace_id}")
        trace_by_id[trace_id] = trace
        creation_ids = trace.get("creationEventIds")
        _require(isinstance(creation_ids, list) and creation_ids, f"trace {trace_id} has no creation events")
        for event_id in creation_ids:
            _require(event_id in event_by_id, f"trace {trace_id} references missing event {event_id}")
        integrity = _finite_number(trace.get("initialIntegrity", 1.0), f"{trace_id}.initialIntegrity", 0)
        _require(integrity <= 1, f"{trace_id}.initialIntegrity must be <= 1")
        _require(trace.get("criticality") in {"mission", "optional", "ambient"}, f"invalid criticality: {trace_id}")

    observation_by_id: dict[str, Mapping[str, Any]] = {}
    for observation in observations:
        observation_id = observation.get("observationId")
        _require(isinstance(observation_id, str) and observation_id, "observation has no observationId")
        _require(observation_id not in observation_by_id, f"duplicate observationId: {observation_id}")
        observation_by_id[observation_id] = observation
        _require(observation.get("traceId") in trace_by_id, f"observation {observation_id} references missing trace")
        _require(observation.get("interactionDepth") in {"noticed", "examined", "reconstructed"},
                 f"invalid interactionDepth: {observation_id}")
        quality = _finite_number(observation.get("quality", 1.0), f"{observation_id}.quality", 0)
        _require(quality <= 1, f"{observation_id}.quality must be <= 1")

    hypothesis_ids: set[str] = set()
    for hypothesis in hypotheses:
        hypothesis_id = hypothesis.get("hypothesisId")
        _require(isinstance(hypothesis_id, str) and hypothesis_id, "hypothesis has no hypothesisId")
        _require(hypothesis_id not in hypothesis_ids, f"duplicate hypothesisId: {hypothesis_id}")
        hypothesis_ids.add(hypothesis_id)
        _finite_number(hypothesis.get("priorOdds"), f"{hypothesis_id}.priorOdds", 0.000001)
        families = hypothesis.get("evidenceFamilies")
        _require(isinstance(families, list), f"invalid evidenceFamilies: {hypothesis_id}")
        family_ids: set[str] = set()
        for family in families:
            family_id = family.get("familyId")
            _require(isinstance(family_id, str) and family_id not in family_ids,
                     f"duplicate/invalid evidence family in {hypothesis_id}")
            family_ids.add(family_id)
            ratios = family.get("likelihoodRatios")
            _require(isinstance(ratios, dict), f"invalid likelihoodRatios: {family_id}")
            for observation_id, ratio in ratios.items():
                _require(observation_id in observation_by_id,
                         f"{family_id} references missing observation {observation_id}")
                _finite_number(ratio, f"{family_id}.{observation_id}", 0.000001)
            _finite_number(family.get("contributionCap"), f"{family_id}.contributionCap", 0.000001)

    profile_ids: set[str] = set()
    for profile in profiles:
        profile_id = profile.get("profileId")
        _require(isinstance(profile_id, str) and profile_id not in profile_ids,
                 f"duplicate/invalid material profile: {profile_id}")
        profile_ids.add(profile_id)
        susceptibility = profile.get("susceptibility")
        _require(isinstance(susceptibility, dict), f"invalid susceptibility: {profile_id}")
        for channel, coefficient in susceptibility.items():
            _finite_number(coefficient, f"{profile_id}.{channel}", 0)

    for trace in traces:
        _require(trace.get("materialProfile") in profile_ids,
                 f"trace {trace['traceId']} references missing material profile {trace.get('materialProfile')}")


def confidence_band(posterior: float) -> str:
    """Return a readable band; deliberately avoids false precision in player UI."""
    if posterior < 0.35:
        return "weakly-supported"
    if posterior < 0.70:
        return "supported"
    return "strongly-supported"


def evaluate_hypothesis(
    hypothesis: Mapping[str, Any],
    observation_qualities: Mapping[str, float],
) -> HypothesisResult:
    """Evaluate one hypothesis while capping each correlated evidence family.

    Likelihood ratios are combined in log-odds space. Observations in the same
    family share one contribution cap so correlated clues cannot multiply
    confidence without bound.
    """
    prior_odds = _finite_number(hypothesis["priorOdds"], "priorOdds", 0.000001)
    log_odds = math.log(prior_odds)
    for family in hypothesis.get("evidenceFamilies", []):
        raw_contribution = 0.0
        for observation_id, ratio in family["likelihoodRatios"].items():
            quality = min(1.0, max(0.0, float(observation_qualities.get(observation_id, 0.0))))
            raw_contribution += quality * math.log(float(ratio))
        cap = float(family["contributionCap"])
        contribution = min(cap, max(-cap, raw_contribution))
        log_odds += contribution

    # Numerically stable logistic transform.
    if log_odds >= 0:
        posterior = 1.0 / (1.0 + math.exp(-min(log_odds, 700.0)))
    else:
        exp_value = math.exp(max(log_odds, -700.0))
        posterior = exp_value / (1.0 + exp_value)
    return HypothesisResult(
        hypothesis_id=str(hypothesis["hypothesisId"]),
        posterior=posterior,
        confidence_band=confidence_band(posterior),
        log_odds=log_odds,
    )


def evaluate_incident_hypotheses(
    incident: Mapping[str, Any],
    discovered_observation_ids: Iterable[str],
    trace_integrity: Mapping[str, float] | None = None,
) -> list[HypothesisResult]:
    """Evaluate discovered observations, discounted by their current trace integrity."""
    integrity = trace_integrity or {}
    traces = {item["traceId"]: float(item.get("initialIntegrity", 1.0))
              for item in incident["traces"]}
    observations = {
        item["observationId"]: float(item.get("quality", 1.0)) * min(
            1.0, max(0.0, float(integrity.get(item["traceId"], traces[item["traceId"]])))
        )
        for item in incident["observationDefinitions"]
    }
    discovered = set(discovered_observation_ids)
    qualities = {key: value for key, value in observations.items() if key in discovered}
    results = [evaluate_hypothesis(hypothesis, qualities) for hypothesis in incident["hypotheses"]]
    return sorted(results, key=lambda result: (-result.posterior, result.hypothesis_id))


def degrade_trace(
    initial_integrity: float,
    susceptibility: Mapping[str, float],
    exposures: Sequence[Exposure],
) -> float:
    """Apply material-specific exponential exposure decay; integrity remains [0,1]."""
    integrity = _finite_number(initial_integrity, "initial_integrity", 0)
    _require(integrity <= 1, "initial_integrity must be <= 1")
    dose = 0.0
    for exposure in exposures:
        intensity = _finite_number(exposure.intensity, "exposure.intensity", 0)
        duration = _finite_number(exposure.duration, "exposure.duration", 0)
        coefficient = _finite_number(susceptibility.get(exposure.channel, 0.0),
                                     f"susceptibility.{exposure.channel}", 0)
        dose += intensity * duration * coefficient
    return min(1.0, max(0.0, integrity * math.exp(-dose)))


def decay_memory(memory: ActorMemory, elapsed: float, decay_lambda: float) -> ActorMemory:
    """Decay actor confidence without improving information or precision."""
    elapsed = _finite_number(elapsed, "elapsed", 0)
    decay_lambda = _finite_number(decay_lambda, "decay_lambda", 0)
    confidence = _finite_number(memory.confidence, "memory.confidence", 0)
    radius = _finite_number(memory.uncertainty_radius, "memory.uncertainty_radius", 0)
    _require(confidence <= 1, "memory confidence must be <= 1")
    return ActorMemory(
        confidence=confidence * math.exp(-decay_lambda * elapsed),
        uncertainty_radius=radius,
        remaining_hops=memory.remaining_hops,
    )


def relay_memory(
    memory: ActorMemory,
    confidence_factor: float = 0.72,
    uncertainty_penalty: float = 2.5,
) -> ActorMemory | None:
    """Relay one report hop; a report cannot gain confidence or precision."""
    if memory.remaining_hops <= 0:
        return None
    factor = _finite_number(confidence_factor, "confidence_factor", 0)
    penalty = _finite_number(uncertainty_penalty, "uncertainty_penalty", 0)
    _require(factor <= 1, "relay confidence factor must be <= 1")
    return ActorMemory(
        confidence=memory.confidence * factor,
        uncertainty_radius=memory.uncertainty_radius + penalty,
        remaining_hops=memory.remaining_hops - 1,
    )


class EventLedger:
    """Small deterministic ledger with producer idempotency protection."""

    def __init__(self) -> None:
        self._events: dict[str, Mapping[str, Any]] = {}
        self._idempotency: dict[str, str] = {}

    @property
    def events(self) -> tuple[Mapping[str, Any], ...]:
        return tuple(self._events.values())

    def append(self, event: Mapping[str, Any], idempotency_key: str) -> Mapping[str, Any]:
        _require(bool(idempotency_key), "idempotency key is required")
        event_id = str(event.get("eventId", ""))
        _require(bool(event_id), "eventId is required")
        existing_id = self._idempotency.get(idempotency_key)
        if existing_id is not None:
            existing = self._events[existing_id]
            _require(dict(existing) == dict(event),
                     f"idempotency conflict for key {idempotency_key}")
            return existing
        _require(event_id not in self._events, f"duplicate eventId: {event_id}")
        tick = event.get("tick")
        sequence = event.get("sequence", 0)
        _require(isinstance(tick, int) and tick >= 0, "event tick must be a non-negative integer")
        _require(isinstance(sequence, int) and sequence >= 0, "event sequence must be a non-negative integer")
        for parent_id in event.get("parentEventIds", []):
            _require(parent_id in self._events, f"parent must be committed before child: {parent_id}")
            parent = self._events[parent_id]
            _require((parent.get("tick", 0), parent.get("sequence", 0)) <= (tick, sequence),
                     f"causal parent occurs after child: {parent_id}")
        self._events[event_id] = dict(event)
        self._idempotency[idempotency_key] = event_id
        return self._events[event_id]


def load_incident(path: Path) -> dict[str, Any]:
    with path.open("r", encoding="utf-8") as handle:
        document = json.load(handle)
    validate_incident(document)
    return document


def main() -> int:
    parser = argparse.ArgumentParser(description="Validate and inspect a DEAD-EARTH CWM incident fixture.")
    parser.add_argument("incident", type=Path, help="Path to incident JSON fixture")
    parser.add_argument("--discover", action="append", default=[],
                        help="Observation ID to include in inference (repeatable)")
    args = parser.parse_args()
    incident = load_incident(args.incident)
    results = evaluate_incident_hypotheses(incident, args.discover)
    print(f"VALID: {incident['incidentId']}")
    print(f"events={len(incident['eventGraph'])} traces={len(incident['traces'])} "
          f"observations={len(incident['observationDefinitions'])} hypotheses={len(results)}")
    if args.discover:
        print("Hypothesis ranking (internal diagnostic; not player-facing percentages):")
        for result in results:
            print(f"  {result.hypothesis_id}: {result.confidence_band} "
                  f"(posterior={result.posterior:.3f})")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
