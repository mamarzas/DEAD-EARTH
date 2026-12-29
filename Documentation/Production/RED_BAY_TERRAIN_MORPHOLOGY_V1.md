# Red Bay Chapter 01 — Terrain Morphology v1

**Status:** source-authored mathematical terrain upgrade; Unity-generated TerrainData and in-game traversal remain unverified until the Editor build/audit is run.  
**Applies to:** the canonical 1,024 m × 1,024 m Red Bay Chapter 01 Terrain only.  
**Source of truth:** `Documentation/Production/RED_BAY_TERRAIN_MORPHOLOGY_V1.json`. The Unity Editor evaluator and Python numerical reference both consume this profile.

## 1. Design intent

Revision 64 of the hosted authoring scene is not the final Unity terrain. The Unity builder is the canonical terrain-generation path. Its prior primary route grading interpolated from 2.35 m to 30 m over northing 288–825 m; this left the entire 0–288 m Chapter 01 mission spine at almost one constant elevation. The new profile replaces that constant shelf with mission-aware, route-specific vertical curves and adds coherent foothill, ridge and gully terms to the existing deterministic macro height field.

The target is not a literal recreation of mainland Mazandaran. Red Bay remains a fictional quarantined island sector with southern Caspian / Hyrcanian physiographic cues. Existing mission IDs, objective IDs, patrols, route coordinates, save data and story beats are unchanged.

## 2. Coordinate and height convention

- World-root local X increases east; Z increases north.
- The active Terrain remains 1,024 m × 1,024 m with bounds X=[-512,512], Z=[-60,964].
- `TerrainData` heights are local metres before the Terrain transform Y offset of -0.3 m.
- Sea world Y is 1.75 m, therefore its TerrainData-local equivalent is 2.05 m.
- The future 1,600 m master-island target is not changed by this profile.

## 3. Height-field composition

Let (S(t;a,b)) be clamped cubic smoothstep:

[
u=operatorname{clamp}left(\frac{t-a}{b-a},0,1\right),\qquad
S(t;a,b)=u^2(3-2u)
]

The existing Editor builder supplies the macro-noise field:

[
H_b(x,z)=3.5+E_e(x)left(8+86N_b(x,z)+16N_d(x,z)+42N_r(x,z)ight)
]

[
E_e(x)=S(x;-95,410)
]

where (N_b,N_d,N_r) are the existing deterministic Unity Perlin-noise fields at their existing spatial frequencies and offsets. These terms are preserved rather than silently replaced.

### 3.1 Hyrcanian foothill masses

Each broad landform is an anisotropic Gaussian with a northing envelope:

[
E_i(z)=S(z;z_{0,i},z_{1,i})\
\cdotleft[1-S(z;z_{2,i},z_{3,i})ight]
]

[
H_i(x,z)=A_i
expleft[-\frac12left(
\frac{(x-x_i)^2}{\sigma_{x,i}^2}
+
\frac{(z-z_i)^2}{\sigma_{z,i}^2}
ight)ight]E_i(z)
]

The two profile-defined masses produce separate west/east foothill shoulders rather than a uniform raised forest plateau.

### 3.2 Black Ridge spines

Each ridge centreline is a gently curved function:

[
X_j(z)=x_{0,j}+m_j(z-z_{0,j})+
a_jsin(k_jz+\phi_j)
]

Its cross-section combines a narrow core and a broad shoulder:

[
R_j(x,z)=E_j(z)left[
A_{c,j}e^{-\frac12((x-X_j)/\sigma_{c,j})^2}
+
A_{s,j}e^{-\frac12((x-X_j)/\sigma_{s,j})^2}
ight]
]

This creates a readable ridge crest and broad shoulder. It is not isotropic noise and does not add random spikes around landmarks. The watchtower and radar anchors are intentionally close to distinct ridge forms.

### 3.3 Incised forest gullies

For each drainage centreline:

[
X_k(z)=x_{0,k}+m_k(z-z_{0,k})+
a_ksin(k_kz)
]

The local cross-section uses the perpendicular distance to the curved centreline, not raw horizontal X distance:

[
X'_k(z)=m_k+a_kk_kcos(k_kz)
]

[
d_{perp,k}=\frac{x-X_k(z)}{\sqrt{1+(X'_k(z))^2}}
]

[
G_k(x,z)=D_k
expleft[-\frac12\left(\frac{d_{perp,k}}{w_k}\right)^2\right]
E_k(z)
]

This keeps the gully width approximately constant when the centreline bends. Gully depth is explicitly bounded and fades in/out smoothly. The current gullies are kept clear of the 13 mandatory Chapter 01 objective anchors and the primary mission route.

### 3.4 Structural-relief sum and existing river/coast operations

The new landform layer is:

[
H_1=H_b+sum_iH_i+sum_jR_j-sum_kG_k
]

The builder then preserves its current sequence for the principal river incision, western coastal blend and southern beach/sea-level blend. These pre-existing operations remain in place. The new ridge/gully profile is applied before those masks, so the authored south shore continues to meet the local 2.05 m sea surface.

## 4. Route-specific elevation field

A route segment with centreline distance (d_r) and grading width (W_r) contributes:

[
w_r(x,z)=1-S(d_r;0.55W_r,1.55W_r)
]

Each route has a separate vertical profile (p_r(z)). When route masks overlap, target elevation is blended by normalized influence:

[
H_{routeTarget}(x,z)=
\frac{\sum_rw_r(x,z)p_r(z)}
{\sum_rw_r(x,z)}
]

[
H_{graded}=operatorname{lerp}
left(H_1,H_{routeTarget},max_rw_right)
]

A route with no influence leaves the existing terrain height unchanged.

### 4.1 Monotone cubic interpolation

The profile uses cubic Hermite interpolation to avoid linear grade kinks without allowing spline overshoot. For each adjacent pair ((z_i,h_i)), ((z_{i+1},h_{i+1})):

[
t=\frac{z-z_i}{z_{i+1}-z_i}
]

[
h(t)=h_{00}h_i+h_{10}\Delta z,m_i+
h_{01}h_{i+1}+h_{11}\Delta z,m_{i+1}
]

where:

[
h_{00}=2t^3-3t^2+1,quad
h_{10}=t^3-2t^2+t
]

[
h_{01}=-2t^3+3t^2,quad
h_{11}=t^3-t^2
]

The interior tangents use the Fritsch–Butland weighted harmonic mean when neighbouring secants have the same sign; the tangent is zero at a sign change. This preserves local monotonicity and avoids overshoot around the ascent/descent crest.

### 4.2 Authored grade envelope

[
g=\frac{|\Delta h|}{\Delta s}
]

The profile contract limits every authored route profile to (g\le0.12), approximately 6.84° on a constant grade. The current numerical reference model reports:

| Route profile | Maximum sampled grade |
|---|---:|
| Main mission spine | 6.67% |
| North ridge continuation | 8.66% |
| West cove | 4.80% |
| Western forest flank | 4.48% |
| Eastern utility flank | 7.19% |

These are profile calculations, not measured Unity TerrainData or player-capsule results. The Editor audit checks the generated centreline against the configured grade and height-error limits.

## 5. Profile parameters and acceptance limits

All exact coordinates, coefficients, envelopes and route control points are in the versioned JSON profile. Do not duplicate or silently hand-edit a second copy in C#.

- Maximum authored route grade: 12%.
- Maximum main-route profile deviation in generated TerrainData: 1.5 m.
- Maximum gully incision at a mandatory objective anchor: 0.35 m.
- Existing objective IDs and X/Z coordinates: exact match required.
- Existing story route and save-facing identifiers: unchanged.
- Terrain profile must be loaded and validated before the builder deletes/replaces the previously generated world.

## 6. Runtime and authoring integration

The Editor-time `RedBayTerrainMorphology` evaluator reads the JSON profile from the repository root, validates schema/version, finite values, profile ordering, envelope ordering, and positive widths before a destructive build begins. `RedBayOpenWorldBuilder.BaseTerrainHeight` adds the analytic landforms and grades the main mission, cove, both forest flanks and ridge continuation separately.

`RedBayOpenWorldAudit` now records:
- whether the versioned profile loads and validates;
- maximum Terrain-only main-route grade;
- maximum absolute deviation from the main-route profile;
- P50/P90/P95/maximum Terrain-only slope from a 65 × 65 uniform sample grid.

The slope distribution intentionally excludes separate geology, trail meshes, pads, hardstands, colliders and other overlay geometry. It is not a composite final-ground audit.

## 7. Validation

Run:

```bash
python -m unittest discover -s Tools/tests -p "test_red_bay_terrain_morphology.py" -v
python -m unittest discover -s Tools/tests -p "test_red_bay_map_expansion.py" -v
python -m unittest discover -s scripts/tests -p "test_red_bay_world_builder.py" -v
```

The Python reference uses the same JSON parameters and mathematically mirrors the C# envelope, Gaussian, ridge, gully and monotone Hermite calculations. It checks grade, objective/gully clearance, ridge prominence, finite/bounded relief, profile loading order and unchanged mission/objective anchors.

Passing source-side tests does **not** prove Unity Editor import, TerrainData serialization, Mesh/Terrain collider continuity, NavMesh connectivity, Play Mode, visual quality or Android performance. Those still require opening Unity 6000.7.1f1, running the canonical Chapter 01 world build, the production audit, Play Mode walkthroughs and representative Android profiling.

## 8. Reference basis and limitations

The visual/ecological cues are grounded in the UNESCO description of the Hyrcanian broadleaf forest and its Caspian-facing Alborz slopes. Copernicus DEM GLO-30 is a 30 m Digital Surface Model and is useful only for broad relief/landform reference at this scale; it is not a 1 m walkable-ground source. HydroSHEDS flow products are basin-scale references, not a substitute for the designed local channel and bank geometry.

Red Bay remains fictional. These references inform landform vocabulary and ecological plausibility; they are not permission to claim geographic accuracy or to clone a real settlement.

- UNESCO Hyrcanian Forests: https://whc.unesco.org/en/list/1584/
- Copernicus DEM: https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM
- HydroSHEDS core products: https://www.hydrosheds.org/hydrosheds-core-downloads
