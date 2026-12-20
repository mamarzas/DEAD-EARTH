# DEAD-EARTH — Chapter 01 Art Direction & Asset Bible

Status: production brief / approval gate  
Target: Unity 6000.7.1f1, Android, offline single-player, URP mobile-first  
Scope: Chapter 01 vertical slice, 15–20 minutes. Ajax (the protagonist) is intentionally excluded from this asset batch.

## 1. Creative direction

**Identity:** grounded coastal-collapse survival, military tension, human-scale danger. The world is not neon sci-fi, generic zombie theme-park, or pristine military cosplay. It should feel like a place that was functioning recently and failed under pressure.

**Visual pillars**
1. **Salt has a memory:** salt bloom, tide marks, oxidized fasteners, wet fabric hems, sand abrasion, mineral deposits and water-stained paint.
2. **Field repairs tell stories:** mismatched replacement buckles, taped cables, hand-written-but-unreadable tags, repaired seams, improvised splints, reused shipping material.
3. **Readable combat silhouettes:** enemies must read at mobile viewing distance by head/shoulder profile, weapon posture and value contrast—not by glowing outlines.
4. **Cinematic restraint:** muted slate, deep desaturated olive, cold sea-glass, charcoal, rust-orange rescue marker. Use warm amber only for navigational/story emphasis.
5. **Tactile materials:** every surface has a physical explanation; avoid uniform grunge overlays and procedural noise everywhere.

**Palette tokens**
- Deep ocean / UI base: #101B22
- Wet slate: #29383D
- Field olive: #59634D
- Weathered canvas: #9A967F
- Bone / readable text: #E5E0D2
- Rescue marker / critical accent: #D87942
- Threat / damage: #C65B4D
- Evidence / Echo Trace: #78A9A4

Color is never the only status signal; pair it with shape, icon and label.

## 2. Chapter 01 asset inventory (protagonist excluded)

### A. Hostile patrol — BLACKTIDE unit
**Enemy roles**
- BLACKTIDE Scout: light patrol, radio-equipped, fast repositioning, weaker protection.
- BLACKTIDE Rifleman: standard patrol, balanced health and fire cadence.
- BLACKTIDE Lookout: elevated/long-sightline observer; use sparingly and telegraph detection.

**Minimum unique 3D deliverables**
- 1 Scout humanoid master (rigged, Unity Humanoid-compatible); derive controlled variants by swapping modular gear/materials, not by generating three unrelated bodies.
- 1 Rifleman gear variant: alternate chest rig, shoulder silhouette, helmet/hood and pouch layout.
- 1 Lookout gear variant: optic/antenna and weather shell; no exaggerated sci-fi gear.
- 1 shared weapon family prop: primary rifle with separate magazine, optic, sling and muzzle device where practical.
- 1 radio handset + shoulder radio, 1 antenna, 1 binocular/optic prop, 1 utility knife sheath (visual prop only), 1 med pouch, 1 field pack.
- Hit reaction, idle-alert, walk patrol, jog/search, aim, fire, reload, investigate sound, take cover, death/fall animation clips. Prefer a shared humanoid skeleton and retargeted clips.

**Silhouette & materials**
- Body proportions realistic and readable; practical layered clothing.
- Uniform: dark slate ripstop with visible weave, seam reinforcement, damp darkening around hems.
- Plate carrier: faded olive Cordura, stitched MOLLE rows, worn polymer buckles, scratched ceramic inserts.
- Hard surfaces: matte blackened steel/polymer, edge wear only on exposed corners, controlled roughness variation.
- Identity motif: small broken-wave patch and one muted rescue-orange tab; no real-world flags, brands or readable faction text.
- Face obscured enough to keep identity anonymous; eyes/goggles must remain readable at gameplay scale.

**AI visual states (must be communicated in pose/animation)**
- Patrol: weapon low-ready, head scan independent from torso.
- Suspicious: torso turns first, head locks on stimulus, short pause.
- Investigate: weapon raised but not firing, controlled sweep, checks last-known position.
- Combat: shoulder weapon mount, short controlled bursts, uses cover, avoids sprinting while firing.
- Suppressed / wounded: flinch and reduced accuracy, not a long stun-lock.
- Search lost target: bounded search around last-known position, radio call, then return to patrol.
- Death: authored fall or ragdoll blend; no instant pop/disappear.

### B. Weapon and combat props
**Primary rifle family**
- Modular receiver, handguard, stock, sling, grip, optic, magazine, muzzle device.
- Separate magazine mesh for reload animation; bolt/charging handle motion only if supported by the rig.
- Materials: anodized aluminum, parkerized steel, polymer furniture, rubberized grip, fabric sling.
- No logos, no real manufacturer trademarks, no floating attachments, no impossible rails.

**Secondary / support props**
- Compact sidearm (optional for this slice; not required for first playable).
- Loose magazines, ammo box, medical pouch, radio battery, flashlight, flare, utility pouch, field notebook, evidence cassette/radio recorder.
- Each pickup must have a distinct silhouette and readable interaction affordance.

### C. Coastal crash site
- Broken aircraft fuselage sections (large landmark pieces, not a complete aircraft).
- Torn seat fabric, bent frame ribs, scattered luggage, cracked instrument panel, rescue raft fragments.
- Wet sand, tide pools, dark rocks, driftwood, kelp, foam edge, sea spray.
- Debris placement follows plausible impact direction; avoid random prop scatter.
- 3 landmark beats: crash debris silhouette, stranded radio/evidence point, route marker toward treeline.

### D. Forest escape corridor
- Three tree families with controlled variation; deadfall, roots, ferns, coastal scrub, moss, damp soil, puddles.
- Ground cover grouped in clusters; no thousands of independent high-poly plants.
- Fallen logs and rocks create readable cover and flank routes.
- Fog is layered and art-directed; do not hide navigation-critical geometry.
- 3 landmark beats: narrow rock cut, abandoned field marker, forest exit/checkpoint.

### E. Abandoned outpost
- Modular container wall, corrugated metal shelter, sandbags, folding table, radio mast, generator, cable spools, barricade, warning lamp.
- Material breakup by construction logic: galvanized steel, painted steel, wet plywood, canvas, rubber, oxidized bolts.
- Keep interior dressing sparse enough for combat readability and mobile overdraw budget.

### F. Interactive story props
- Damaged field radio with antenna and rotary/tactile controls.
- Evidence recorder / signal source for Echo Trace.
- Survivor cache, torn map, supply crate, checkpoint marker.
- Interaction state variants: idle, highlighted, in-use, completed/disabled.
- No critical story clue may depend on tiny text; use audio, icon, shape and short readable subtitle.

## 3. PBR texture standard

**Authoring target**
- Hero/close-read props: 2K textures; 4K only for a demonstrably close, unique hero prop after profiling.
- Standard character materials: 2K shared atlases where possible; avoid one unique 2K map per pouch.
- Environment modular kit: 1K–2K tiling materials with trim sheets and vertex color blending.
- Small clutter: 512–1K atlases; reuse materials aggressively.
- Android default: ASTC where supported; fallback format validated on target devices.

**Required maps**
- Base Color: color only; no baked lighting, ambient occlusion or directional shadows.
- Normal: tangent-space normal, correct green-channel convention documented per source.
- Metallic: mostly 0 for fabric/wood/stone; metalness only for actual metal.
- Roughness or Smoothness: consistent project convention; Unity Standard/URP smoothness mapping documented and converted at import.
- Ambient Occlusion: optional, subtle and not used to fake contact shadows.
- Height: only where parallax/displacement is actually used; do not ship unused maps.

**Material identity**
- Fabric: high roughness, fine weave at close range, broad color variation, seams and abrasion localized to stress points.
- Polymer: mid-high roughness, molded microtexture, edge polish on contact areas.
- Painted metal: metallic substrate with chipped paint exposing metal; do not paint metallic values into base color.
- Bare steel/aluminum: metallic 0.7–1.0, roughness varied by oxidation and wear.
- Wet sand/rock: roughness breakup with darkened wet zones, not a uniform glossy coat.
- Foliage: alpha clip only where needed; avoid translucent overdraw-heavy leaf cards.

**Seamless tiling quality gate**
- Test 3×3 repetition at 100% and 400% zoom.
- Check all four edges, corner continuity, obvious repeating motifs, directional lighting baked into color, and stretched microdetail.
- Create normal/roughness/height from a controlled material workflow (Substance, Material Maker, or Blender nodes); do not label a generated RGB image as a complete PBR set.
- Record source, license, author, resolution, color space, channel packing, Unity import settings and attribution.

**Unity import defaults (provisional; verify against pinned URP/editor)**
- Base color: sRGB on.
- Normal: Texture Type = Normal map, sRGB off.
- Metallic/roughness/AO packed maps: sRGB off.
- Mipmaps on for world textures; anisotropic filtering 2–4 for ground surfaces.
- Compression and max size set per platform profile; never force all assets to 4K.
- Keep alpha clipping and double-sided rendering limited to where necessary.

## 4. Geometry and mobile budgets

These are initial budgets to profile, not claims of final performance:
- Rigged enemy LOD0: target 12k–20k triangles; LOD1 6k–10k; LOD2 2k–4k.
- Standard weapon: 8k–18k triangles; magazine and moving parts separated only when animated.
- Large modular environment piece: 1k–8k triangles according to silhouette.
- Small clutter: 100–1.5k triangles.
- Use LODGroup, occlusion culling where scene layout supports it, GPU instancing for repeated foliage/props, static batching selectively, and object pooling for frequently reused effects.
- Avoid real-time per-pixel lights and excessive transparent particle layers on Android.
- Profile draw calls, overdraw, texture memory, CPU main thread, GPU frame time and thermal throttling on named devices before locking budgets.

## 5. Asset acceptance gate

An asset is not accepted merely because a generation completed.
1. **Silhouette:** recognizable from front, side and gameplay camera distance.
2. **Geometry:** no fused fingers/limbs, holes, floating attachments, paper-thin solids, self-intersections or broken normals.
3. **UV/material:** no smeared islands, mirrored text, stretched patterns, inconsistent texel density or wrong material assignment.
4. **PBR:** maps are semantically correct, linear/sRGB flags documented, roughness response plausible.
5. **Rig:** humanoid mapping valid, bind pose sane, no shoulder/hip/elbow collapse, no root drift.
6. **Animation:** feet do not skate excessively, weapon remains attached, hands reach intended grips, no severe clipping.
7. **Unity:** scale, axis, pivot, materials, texture import and LODs verified in Editor.
8. **Android:** memory and frame-time measured; visual readability checked at native phone resolution.
9. **Provenance:** source/license/credit and generated-vs-authored status recorded.
10. **Failure policy:** reject or isolate bad outputs; do not merge placeholders as final art. Retry only after correcting source or prompt and reviewing cost.

## 6. Generation prompt template

Use this template for every single-subject 3D generation. Keep one subject per job and use 1–4 views of the exact same subject.

**Subject / role:** [exact asset and gameplay role]  
**Reference lock:** [same silhouette, proportions, attachments and material zones across views]  
**Geometry:** [clean watertight game mesh, correct scale, separated moving parts only when needed, no floating details]  
**Surface:** [material-specific wear, physically plausible roughness/metalness, microdetail scale]  
**Texture:** [PBR base color, tangent normal, metallic, roughness; target resolution; UV quality]  
**Topology:** [quad or triangle, target triangle budget, clean deformation loops for humanoids]  
**Rig / pose:** [Unity Humanoid, A-pose, exact height, neutral fingers; no rig for static props]  
**Engine:** Unity 6.7.1f1 / URP / Android, meter units, forward-facing axis documented  
**Quality exclusions:** no text, watermark, logos, extra objects, fused geometry, asymmetry errors, baked shadows, fake metallic fabric, noisy grunge overlay.

### BLACKTIDE Scout generation prompt
Create one realistic, production-ready BLACKTIDE Scout hostile patrol humanoid for a grounded cinematic tactical survival game. Preserve the approved source image's exact silhouette, head covering, body proportions, olive plate carrier, asymmetric shoulder radio, coiled cable, diagonal chest strap, medical pouch, radio battery pouch, knee pads, gloves, boots and small muted rescue-orange marker. Make a clean watertight full-body humanoid mesh in a neutral A-pose, 1.78 m tall, arms slightly away from torso, hands separated from thighs, feet flat and shoulder-width apart. Use clean deformation topology at shoulders, elbows, hips, knees and wrists; separate only the rifle sling/radio antenna/gear pieces that need independent motion. Create high-quality 4K PBR textures with detailed salt-weathered dark slate ripstop fabric, faded olive Cordura weave, individually legible MOLLE seams, scratched ceramic plates, matte polymer buckles, oxidized fasteners and controlled edge wear. Preserve realistic material response: cloth is non-metallic and rough, polymer is non-metallic, metal parts have physically plausible metalness, and wet/salt stains are localized. Unity Humanoid-compatible rig, stable bind pose, no weapon in hands, no text or real-world insignia. Deliver GLB plus texture maps and rig metadata. Target mobile-ready LOD0 of 12k–20k triangles and clean UVs; do not sacrifice silhouette or deformation loops for arbitrary low polygon count.

## 7. Reference research (patterns, not copied assets)

- Unity Third Person Shooter sample: use as a reference for separating camera, aim and weapon behavior; do not inherit its visual identity.
- GitHub mangelsr/ThirdPerson: useful reference for state-machine separation, Cinemachine and Input System boundaries; fantasy combat is not a visual reference.
- GitHub if-rizaldi/survival-shooter-project: useful reference for ScriptableObject-driven data and limiting per-frame work; its own README calls out Android UI scale and pause issues, so our acceptance must explicitly test safe areas, scale and pause responsiveness.
- GitHub Mishalbhasim/Zone-Zero: useful reference for mobile shooter control and NavMesh AI integration, but it is a work in progress, not a quality bar.
- GitHub Yrcrb/Unity-ARPG-Combat-Demo: useful reference for behavior-tree priority and pooling patterns; avoid adopting a global singleton/event bus without a measured need.

Research takeaway: combine a readable enemy state machine with utility-scored tactical decisions and bounded behavior-tree tasks; use NavMesh for navigation, perception events for stimulus, and deterministic state ownership. Keep AI data/configuration in ScriptableObjects only after the runtime contract is stable.

## 8. Provenance ledger

Every external or generated asset must have a row before entering production:
| Asset ID | File | Source / generator | License / terms | Maps | Poly / texture size | Review | Status |
|---|---|---|---|---|---|---|---|
| ENM-BT-SCOUT-001 | pending | Creative Claw / Meshy or Hyper3D | verify provider terms | pending | pending | pending | concept in progress |
| ENV-SAND-WET-001 | pending | pending | pending | pending | pending | pending | not started |
| ENV-ROCK-COAST-001 | pending | pending | pending | pending | pending | pending | not started |
| ENV-SOIL-FOREST-001 | pending | pending | pending | pending | pending | pending | not started |
| WPN-RIFLE-PRIMARY-001 | pending | pending | pending | pending | pending | pending | not started |

Do not mark any asset final until the acceptance gate has evidence.
