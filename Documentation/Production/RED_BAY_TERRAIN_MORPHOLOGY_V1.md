# Red Bay Chapter 01 — Terrain Morphology v1

**Status:** Source implementation and static validation passed. Unity-generated TerrainData, composite collision, NavMesh and in-game traversal remain unverified until the pinned Editor build is run.  
**World:** canonical Chapter 01 Terrain, 1,024 m × 1,024 m.  
**Single source of truth:** `Documentation/Production/RED_BAY_TERRAIN_MORPHOLOGY_V1.json`.

## 1. Why this change exists

The previous Unity builder used one longitudinal height shelf for the main Chapter 01 route: a linear blend from 2.35 m to 30 m across northings 288–825 m. That left nearly the full 0–288 m playable mission spine at almost one elevation. The new source replaces that shelf with mission-aware elevation profiles, structured foothills, curved ridge systems and incised forest drainage.

Red Bay remains a fictional quarantined island sector using southern Caspian / Hyrcanian physiography as visual and ecological reference. It is not a literal recreation of mainland Mazandaran. Existing campaign canon, mission/objective IDs, objective coordinates, patrol data and save-facing identifiers remain unchanged.

## 2. Coordinate and height convention

- World-root local X increases east; Z increases north.
- Terrain bounds: X = [-512, 512] m; Z = [-60, 964] m.
- TerrainData heights are local metres before the Terrain transform Y offset.
- Terrain transform Y = -0.30 m.
- Sea world Y = 1.75 m; equivalent TerrainData-local sea height = 2.05 m.
- The future 1,600 m master-island target is not changed.

## 3. Mathematical height-field

The existing deterministic macro field is retained:

```text
H_base(x,z) = 3.5 + E_e(x) * (8 + 86*N_b + 16*N_d + 42*N_r)
E_e(x)      = S(x; -95, 410)
```

Here N_b, N_d and N_r are the pre-existing Unity Perlin-noise fields. They are not replaced by a new random-noise field.

Clamped cubic smoothstep:

```text
u = clamp((t - a) / (b - a), 0, 1)
S(t; a,b) = u^2 * (3 - 2*u)
```

Every landform uses a smooth longitudinal envelope:

```text
E(z) = S(z; z_start, z_full_start)
       * (1 - S(z; z_full_end, z_end))
```

### 3.1 Hyrcanian foothills

Two anisotropic Gaussian masses create broad, separate west/east foothill shoulders:

```text
dx = (x - x_center) / sigma_x
dz = (z - z_center) / sigma_z
H_hill(x,z) = amplitude * exp(-0.5*(dx^2 + dz^2)) * E(z)
```

Separate sigma_x and sigma_z values control the horizontal and longitudinal footprint. The northing envelope prevents the hills from becoming a full-map plateau.

### 3.2 Black Ridge spines

Each ridge centreline bends with northing:

```text
X_ridge(z) = x_intercept
             + slope_x*(z - z_reference)
             + sine_amplitude*sin(sine_frequency*z + phase)
```

Its cross-section combines a narrow crest core and a broad shoulder:

```text
R(x,z) = E(z) * (
    core_amplitude     * exp(-0.5*((x-X_ridge)/core_sigma)^2)
  + shoulder_amplitude * exp(-0.5*((x-X_ridge)/shoulder_sigma)^2)
)
```

This produces a ridge crest and shoulder at different spatial scales rather than isotropic noise or scattered spikes. The Watchtower and Radar Station anchors sit in the influence zone of distinct ridge forms.

### 3.3 Incised forest gullies

For a curved drainage centreline:

```text
X_gully(z) = x_intercept
             + slope_x*(z - z_reference)
             + sine_amplitude*sin(sine_frequency*z)

dX_dz = slope_x
        + sine_amplitude*sine_frequency*cos(sine_frequency*z)

d_perp = (x - X_gully(z)) / sqrt(1 + dX_dz^2)

G(x,z) = depth * exp(-0.5*(d_perp/width)^2) * E(z)
```

The perpendicular distance keeps the gully width approximately constant as its centreline bends. Both drainage cuts are smoothly faded, bounded, and tested against all 13 mandatory objectives and the Chapter 01 primary route.

### 3.4 Composition and generation order

```text
H_landform = H_base
             + sum(H_hill_i)
             + sum(R_ridge_j)
             - sum(G_gully_k)
```

The existing river incision, west/south coast blending, route grading and landmark-pad blending remain in the established builder order. The new relief term is applied before the existing river and coast shaping.

## 4. Route-specific height field

The builder computes the shortest distance from a sample point to each route segment. A route segment with grading width W contributes:

```text
w_r(x,z) = 1 - S(distance_to_segment; 0.55*W, 1.55*W)
```

The exact segment geometry and widths mirror `RedBayOpenWorldBuilder.BaseTerrainHeight`. Each route has a separate vertical profile p_r(z). For overlapping route masks:

```text
H_target(x,z) = sum(w_r * p_r(z)) / sum(w_r)
w_max         = max(w_r)
H_graded      = lerp(H_landform, H_target, w_max)
```

When every route influence is zero, the ungraded terrain height is retained. The implementation only samples route profiles when their route mask exceeds 0.0001.

### 4.1 Monotone cubic Hermite interpolation

Between adjacent profile keys (z_i,h_i) and (z_(i+1),h_(i+1)):

```text
t  = (z - z_i) / (z_(i+1) - z_i)

h(t) = h00*h_i + h10*DeltaZ*m_i
     + h01*h_(i+1) + h11*DeltaZ*m_(i+1)

h00 =  2*t^3 - 3*t^2 + 1
h10 =      t^3 - 2*t^2 + t
h01 = -2*t^3 + 3*t^2
h11 =      t^3 -     t^2
```

Interior tangents use the Fritsch–Butland weighted harmonic mean when neighbouring secants have the same sign; at a sign change the tangent is zero. This preserves local monotonicity and suppresses spline overshoot around ascent/descent reversals.

### 4.2 Grade acceptance and measured source-model profiles

Grade is vertical change divided by horizontal route distance:

```text
g = abs(DeltaHeight) / DeltaHorizontalDistance
```

The authored route-profile contract is g <= 0.12 (12%, approximately 6.84 degrees on a constant grade). The Python reference reports the following maximum grades for the five raw profile curves:

| Raw profile | Maximum sampled grade |
|---|---:|
| Main mission spine | 6.67% |
| North ridge continuation | 8.66% |
| West cove | 4.80% |
| Western forest flank | 4.48% |
| Eastern utility flank | 7.19% |

A second test samples the route-mask-weighted height target every 0.5 m along the canonical route centreline polylines from the map JSON. This catches grade increases from overlapping route masks:

| Canonical route centreline | Maximum blended target grade |
|---|---:|
| Main mission | 9.55% |
| North ridge continuation | 7.80% |
| West cove | 3.32% |
| Western forest flank | 5.51% |
| Eastern utility flank | 6.03% |

These are analytical source-profile calculations, not measured Unity TerrainData or player-capsule grades. The Editor audit now resamples every canonical route polyline against the generated TerrainData at <=0.5 m spacing and fails the structural audit when a Terrain-only path grade exceeds 12%.

## 5. Versioned route and landform parameters

All route profile keys, canonical route centreline points, landform coefficients, envelope ranges, acceptance thresholds and coordinate units are stored in the JSON file. The C# evaluator does not maintain a second manually authored copy of those values.

Acceptance limits:

- Raw authored route-profile grade <= 12%.
- Route-mask-blended analytical centreline grade <= 12%.
- Generated TerrainData route grade <= 12% on every canonical path sampled by the Editor audit.
- Main x=0 profile deviation <= 1.5 m.
- Gully incision at every mandatory objective <= 0.35 m.
- Canonical map route centreline points must match the machine-readable Chapter 01 map layout.
- All route points, coefficients and landform envelopes must be finite and ordered.

## 6. Unity Editor integration and fail-closed behaviour

`RedBayTerrainMorphology` reads and validates the versioned profile from the repository root. Validation checks schema/version, route-profile order, route centreline coordinates, finite coefficients, envelope order, positive Gaussian sigmas, ridge radii and gully widths before the destructive build stage.

`RedBayOpenWorldBuilder.BuildInternal` calls `ReloadAndValidate()` before deleting the previous generated world. An invalid or missing morphology profile therefore aborts before world replacement.

`RedBayOpenWorldAudit` now records:

- Profile load/validation status.
- Terrain-only x=0 main-route grade and vertical-profile deviation.
- Terrain-only maximum grade along each canonical route polyline: main mission, north ridge, west cove, western flank and eastern flank.
- P50/P90/P95/maximum Terrain-only slope from a 65 × 65 uniform grid.

The regional slope distribution excludes separate geology, trail meshes, pads, hardstands, colliders and other overlay geometry. It is not a composite final-ground audit. The route checks are also Terrain-only; final walkable-ground acceptance still requires composite collider and NavMesh tests.

## 7. Validation

Run from the repository root:

```bash
python -m unittest discover -s Tools/tests -p "test_red_bay_terrain_morphology.py" -v
python -m unittest discover -s Tools/tests -p "test_red_bay_map_expansion.py" -v
python -m unittest discover -s scripts/tests -p "test_red_bay_world_builder.py" -v
```

The Python reference mirrors smoothstep, monotone Hermite tangents, Gaussian foothills, curved ridge cores/shoulders, perpendicular gully incision, route segment influence and normalized route-profile blending. Tests verify:

- All five raw route profiles remain below the 12% grade contract.
- All five canonical route polylines match the master map JSON exactly.
- The blended profile remains below 12% along all canonical route centrelines.
- Gully incision clears all mandatory objectives and the primary route.
- Ridge prominence, finite/bounded relief and unchanged objective IDs/coordinates.
- The profile is loaded before the previous generated world is destroyed.

Static checks do **not** prove Unity Editor import, TerrainData serialization, composite Terrain/Mesh collider continuity, NavMesh connectivity, Play Mode, visual quality or Android performance. Those still require opening Unity 6000.7.1f1, running the canonical Chapter 01 world build and production audit, traversing the missions, and profiling representative Android devices.

## 8. Reference basis and limitations

The visual/ecological cues use the UNESCO description of the Hyrcanian broadleaf forest and its Caspian-facing Alborz slopes. Copernicus DEM GLO-30 is a 30 m Digital Surface Model and is useful only for broad relief/landform reference at this scale; it is not a 1 m walkable-ground source. HydroSHEDS flow products are basin-scale references, not a substitute for designed local channel and bank geometry.

Red Bay remains fictional. These references inform landform vocabulary and ecological plausibility; they do not establish geographic accuracy or authorise cloning a real settlement.

- UNESCO Hyrcanian Forests: https://whc.unesco.org/en/list/1584/
- Copernicus DEM: https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM
- HydroSHEDS core products: https://www.hydrosheds.org/hydrosheds-core-downloads
