# Causal World Memory reference model

This folder contains a deterministic, engine-independent reference model for the Causal World Memory design.

It is deliberately separate from the live game runtime. Its job is to make the data contract and core mathematics executable and testable before any gameplay integration is attempted.

## Requirements

- Python 3.10+
- Python standard library only

## Validate the Red Bay fixture

From the repository root:

```bash
python Tools/CausalWorldMemory/cwm_reference.py Documentation/DesignData/red_bay_medical_incident.json
```

Evaluate a hypothesis ranking using only observations explicitly supplied:

```bash
python Tools/CausalWorldMemory/cwm_reference.py Documentation/DesignData/red_bay_medical_incident.json \
  --discover obs.trolley-direction \
  --discover obs.transfer-sheet
```

The posterior values printed by the tool are internal diagnostic values for fixture tuning. They are not intended to be displayed as precise player-facing probabilities.

## Run tests

From the repository root:

```bash
python -m unittest discover -s Tools/CausalWorldMemory -p "test_*.py" -v
```

## Implemented reference behaviors

- Cross-reference and causal-DAG validation for incident content.
- Stable event IDs and producer idempotency conflict detection.
- Bayesian odds updates using likelihood ratios in log space.
- Evidence-family caps to prevent correlated clues from inflating confidence.
- Material-specific exponential trace degradation.
- Exponential actor-memory confidence decay.
- Squad relay penalties that reduce confidence and increase positional uncertainty.
- Deterministic hypothesis ranking from an explicitly supplied set of discovered observations.

This is not a full simulation engine, a production persistence layer, or an enemy AI replacement. It defines testable semantics for future integration.
