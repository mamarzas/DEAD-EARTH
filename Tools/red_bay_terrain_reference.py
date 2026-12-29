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


# These route influence segments exactly mirror RedBayOpenWorldBuilder.BaseTerrainHeight.
# Centerline geometry itself is versioned in the morphology JSON.
ROUTE_INFLUENCE_SEGMENTS = {
    "main_mission": [((0.0, -15.0), (0.0, 288.0), 19.0)],
    "west_cove": [
        ((0.0, 250.0), (-155.0, 355.0), 15.0),
        ((-155.0, 355.0), (-350.0, 150.0), 14.0),
        ((-9.0, 91.0), (-155.0, 125.0), 13.0),
        ((-155.0, 125.0), (-350.0, 150.0), 12.0),
    ],
    "western_flank": [
        ((-30.0, 105.0), (-52.0, 130.0), 13.0),
        ((-52.0, 130.0), (-45.0, 158.0), 13.0),
        ((-45.0, 158.0), (-18.0, 180.0), 13.0),
    ],
    "eastern_flank": [
        ((18.0, 105.0), (38.0, 126.0), 13.0),
        ((38.0, 126.0), (42.0, 153.0), 13.0),
        ((42.0, 153.0), (22.0, 178.0), 13.0),
    ],
    "north_ridge": [
        ((0.0, 288.0), (115.0, 465.0), 16.0),
        ((115.0, 465.0), (290.0, 670.0), 13.0),
        ((290.0, 670.0), (365.0, 825.0), 12.0),
    ],
}


def _route_influence(
    x_m: float,
    z_m: float,
    start: tuple[float, float],
    end: tuple[float, float],
    width_m: float,
) -> float:
    ax, az = start
    bx, bz = end
    abx, abz = bx - ax, bz - az
    denominator = max(0.001, abx * abx + abz * abz)
    t = min(1.0, max(0.0, ((x_m - ax) * abx + (z_m - az) * abz) / denominator))
    dx = x_m - (ax + abx * t)
    dz = z_m - (az + abz * t)
    distance = math.hypot(dx, dz)
    return 1.0 - smooth01((distance - width_m * 0.55) / (width_m * 1.0))


def route_influences(x_m: float, z_m: float) -> dict[str, float]:
    return {
        name: max(
            _route_influence(x_m, z_m, start, end, width)
            for start, end, width in segments
        )
        for name, segments in ROUTE_INFLUENCE_SEGMENTS.items()
    }


def blended_route_height(x_m: float, z_m: float) -> float | None:
    weights = route_influences(x_m, z_m)
    active = {
        name: weight for name, weight in weights.items()
        if weight > 0.0001
    }
    if not active:
        return None
    total_weight = sum(active.values())
    return sum(
        weight * route_height(name, z_m)
        for name, weight in active.items()
    ) / total_weight


def max_blended_centerline_grade(
    route_name: str,
    sample_spacing_m: float = 0.5,
) -> float:
    centerline = PROFILE["route_centerlines"][route_name]
    if len(centerline) < 2:
        raise ValueError(f"Route centerline {route_name!r} requires at least two points.")

    previous_point: tuple[float, float] | None = None
    previous_height: float | None = None
    maximum = 0.0
    for segment_index in range(len(centerline) - 1):
        a, b = centerline[segment_index:segment_index + 2]
        ax, az = a["x_m"], a["z_m"]
        bx, bz = b["x_m"], b["z_m"]
        segment_length = math.hypot(bx - ax, bz - az)
        count = max(1, math.ceil(segment_length / sample_spacing_m))

        for sample_index in range(count + 1):
            if segment_index > 0 and sample_index == 0:
                continue
            t = sample_index / count
            point = (ax + (bx - ax) * t, az + (bz - az) * t)
            height = blended_route_height(*point)
            if height is None:
                raise ValueError(
                    f"Route centerline {route_name!r} leaves all route influence masks at {point}."
                )
            if previous_point is not None and previous_height is not None:
                distance = math.hypot(
                    point[0] - previous_point[0],
                    point[1] - previous_point[1],
                )
                if distance > 1e-8:
                    maximum = max(maximum, abs(height - previous_height) / distance)
            previous_point, previous_height = point, height
    return maximum
