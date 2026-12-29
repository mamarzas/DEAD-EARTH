"""Numerical reference for the canonical Red Bay terrain morphology profile.

The Unity Editor builder evaluates the same JSON profile through
Assets/Editor/RedBayTerrainMorphology.cs. Keep this module mathematically equivalent.
"""
from __future__ import annotations

import json
import math
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parents[1]
PROFILE_PATH = ROOT / "Documentation/Production/RED_BAY_TERRAIN_MORPHOLOGY_V1.json"


def load_profile() -> dict[str, Any]:
    with PROFILE_PATH.open("r", encoding="utf-8") as handle:
        return json.load(handle)


PROFILE = load_profile()


def smooth01(value: float) -> float:
    t = min(1.0, max(0.0, value))
    return t * t * (3.0 - 2.0 * t)


def envelope(item: dict[str, float], z_m: float) -> float:
    fade_in = smooth01(
        (z_m - item["z_start_m"])
        / (item["z_full_start_m"] - item["z_start_m"])
    )
    fade_out = 1.0 - smooth01(
        (z_m - item["z_full_end_m"])
        / (item["z_end_m"] - item["z_full_end_m"])
    )
    return fade_in * fade_out


def _secant(a: dict[str, float], b: dict[str, float]) -> float:
    return (b["height_m"] - a["height_m"]) / (b["z_m"] - a["z_m"])


def _tangent(points: list[dict[str, float]], index: int) -> float:
    last = len(points) - 1
    if index == 0:
        return _secant(points[0], points[1])
    if index == last:
        return _secant(points[-2], points[-1])

    previous, current, following = points[index - 1:index + 2]
    d0 = _secant(previous, current)
    d1 = _secant(current, following)
    if d0 * d1 <= 0.0:
        return 0.0

    h0 = current["z_m"] - previous["z_m"]
    h1 = following["z_m"] - current["z_m"]
    w0 = 2.0 * h1 + h0
    w1 = h1 + 2.0 * h0
    return (w0 + w1) / (w0 / d0 + w1 / d1)


def sample_profile(points: list[dict[str, float]], z_m: float) -> float:
    if z_m <= points[0]["z_m"]:
        return points[0]["height_m"]
    if z_m >= points[-1]["z_m"]:
        return points[-1]["height_m"]

    lo, hi = 0, len(points) - 1
    while hi - lo > 1:
        mid = (lo + hi) // 2
        if z_m < points[mid]["z_m"]:
            hi = mid
        else:
            lo = mid

    a, b = points[lo], points[hi]
    dx = b["z_m"] - a["z_m"]
    t = min(1.0, max(0.0, (z_m - a["z_m"]) / dx))
    t2, t3 = t * t, t * t * t
    m0, m1 = _tangent(points, lo), _tangent(points, hi)
    h00 = 2.0 * t3 - 3.0 * t2 + 1.0
    h10 = t3 - 2.0 * t2 + t
    h01 = -2.0 * t3 + 3.0 * t2
    h11 = t3 - t2
    return (
        h00 * a["height_m"]
        + h10 * dx * m0
        + h01 * b["height_m"]
        + h11 * dx * m1
    )


def max_grade_ratio(points: list[dict[str, float]], sample_step_m: float = 0.25) -> float:
    start, end = points[0]["z_m"], points[-1]["z_m"]
    count = max(1, math.ceil((end - start) / sample_step_m))
    previous_z = start
    previous_h = sample_profile(points, previous_z)
    maximum = 0.0
    for i in range(1, count + 1):
        z = start + (end - start) * i / count
        h = sample_profile(points, z)
        maximum = max(maximum, abs(h - previous_h) / (z - previous_z))
        previous_z, previous_h = z, h
    return maximum


def evaluate_hill(hill: dict[str, float], x_m: float, z_m: float) -> float:
    dx = (x_m - hill["x_center_m"]) / hill["sigma_x_m"]
    dz = (z_m - hill["z_center_m"]) / hill["sigma_z_m"]
    return (
        hill["amplitude_m"]
        * math.exp(-0.5 * (dx * dx + dz * dz))
        * envelope(hill, z_m)
    )


def evaluate_ridge(ridge: dict[str, float], x_m: float, z_m: float) -> float:
    axis_x = (
        ridge["x_intercept_m"]
        + ridge["x_slope_per_m"] * (z_m - ridge["z_reference_m"])
        + ridge["sine_amplitude_m"]
        * math.sin(z_m * ridge["sine_frequency_per_m"] + ridge["phase_rad"])
    )
    distance = x_m - axis_x
    core = ridge["core_amplitude_m"] * math.exp(
        -0.5 * (distance / ridge["core_sigma_m"]) ** 2
    )
    shoulder = ridge["shoulder_amplitude_m"] * math.exp(
        -0.5 * (distance / ridge["shoulder_sigma_m"]) ** 2
    )
    return (core + shoulder) * envelope(ridge, z_m)


def evaluate_gully(gully: dict[str, float], x_m: float, z_m: float) -> float:
    angle = z_m * gully["sine_frequency_per_m"]
    axis_x = (
        gully["x_intercept_m"]
        + gully["x_slope_per_m"] * (z_m - gully["z_reference_m"])
        + gully["sine_amplitude_m"] * math.sin(angle)
    )
    derivative = (
        gully["x_slope_per_m"]
        + gully["sine_amplitude_m"]
        * gully["sine_frequency_per_m"]
        * math.cos(angle)
    )
    normal_distance = (x_m - axis_x) / math.sqrt(1.0 + derivative * derivative)
    return (
        gully["depth_m"]
        * math.exp(-0.5 * (normal_distance / gully["width_m"]) ** 2)
        * envelope(gully, z_m)
    )


def evaluate_gully_cut(x_m: float, z_m: float) -> float:
    return sum(
        evaluate_gully(gully, x_m, z_m)
        for gully in PROFILE["landforms"]["gullies"]
    )


def evaluate_landform_relief(x_m: float, z_m: float) -> float:
    landforms = PROFILE["landforms"]
    positive = sum(
        evaluate_hill(hill, x_m, z_m) for hill in landforms["hills"]
    )
    positive += sum(
        evaluate_ridge(ridge, x_m, z_m) for ridge in landforms["ridges"]
    )
    return positive - evaluate_gully_cut(x_m, z_m)


def route_height(route_name: str, z_m: float) -> float:
    return sample_profile(PROFILE["route_profiles"][route_name], z_m)


def sample_route_profile_error(route_name: str, sample_step_m: float = 2.0) -> float:
    points = PROFILE["route_profiles"][route_name]
    start, end = points[0]["z_m"], points[-1]["z_m"]
    count = max(1, math.ceil((end - start) / sample_step_m))
    return max(
        abs(route_height(route_name, start + (end - start) * i / count)
            - sample_profile(points, start + (end - start) * i / count))
        for i in range(count + 1)
    )
