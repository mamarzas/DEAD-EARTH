# Chapter 01 — non-hero asset production plan

**Scope lock:** create every Chapter 01 production asset except Ajax / the playable hero. Do not generate alternate hero faces, bodies, hands, first-person arms or hero wardrobe. Ajax remains one canonical character.

**Visual identity:** grounded coastal-collapse survival; military tension; tactile weathering; restrained cinematic contrast. Reject generic sci-fi, neon cyberpunk, zombie theme park, pristine military cosplay and random grunge.

## Production inventory

### BLACKTIDE hostile cast
- Scout: previously generated candidate; not accepted until rig, UV, material and scale inspection.
- Rifleman: reuse Scout's body proportions and skeleton; change chest rig, shoulder silhouette, helmet/hood and pouch layout.
- Lookout: same skeleton; weather shell, compact binocular/optic carrier and restrained antenna.
- Shared modular gear: plate carrier, chest harness, shoulder radio, coiled cable, backpack, med pouch, knee pads, gloves, boots, helmet/hood and goggles.
- Animation set: low-ready idle, patrol walk, jog-search, suspicion turn, investigate sweep, aim, controlled burst, reload, enter/peek/exit cover, suppressed flinch, wounded retreat, radio report, lost-target return and death/fall.

### Weapon family
- One service-rifle master for this slice: receiver, handguard, stock, grip, magazine, optic, sling and muzzle device. Separate only parts that animate or need variants.
- Spare magazines, ammo box, loose rounds and field cleaning kit.
- No real manufacturer marks, impossible rail placement, floating attachments or decorative sci-fi vents.
- Sidearm deferred unless the full animation, reload, ammo, UI and balance pipeline is approved.

### Story / interactive props
- Damaged field radio, shoulder handset, spare battery, coiled cable, Echo Trace recorder, evidence cassette, waterproof map case, field notebook, med pouch, flashlight, flare, supply cache, checkpoint beacon and survivor crate.
- State variants only where required: idle, active and completed. Tiny text must never carry a critical clue.

### Crash coast
- Fuselage fragments, seat frame, torn webbing, instrument panel fragment, luggage, rescue raft fragment, wet basalt, driftwood, kelp, tide pools, sand ripples and foam edge.
- Landmark sequence: impact scar → wreck silhouette → radio evidence point → rescue-orange route marker at treeline.
- Debris must follow one plausible impact vector.

### Forest escape
- Three compatible tree silhouettes, coastal scrub, fern clumps, root clusters, mossy deadfall, rock cut, puddles, mud, fallen branches and abandoned field marker.
- Cluster foliage and share materials. Landmarks: narrow rock cut → broken field marker → outpost/checkpoint exit.

### Outpost / cover
- Corrugated shelter, container wall, sandbag stack, folding table, radio mast, generator, cable spool, barricade, warning lamp, wet plywood and galvanized panels.
- Every cover object must be gameplay-authored and NavMesh-tested, not merely decorative.

## PBR material library

Required semantic maps: Base Color (sRGB, albedo only), tangent Normal (linear, channel convention documented), Metallic (linear), Roughness (linear) OR Smoothness with explicit conversion, optional subtle AO and optional Height only when consumed by a shader. Never pass a colorful texture sheet off as a complete PBR set.

Master materials:
1. M_WetBasalt — fractured charcoal volcanic stone, mineral flecks, tide-polished edges, localized dampness.
2. M_SaltRipstop — dark slate weave, salt bloom and stress-point abrasion.
3. M_FadedCordura — olive woven fabric, stitched seams and worn edges.
4. M_PaintedSteel — faded marine paint over metallic substrate; chips reveal metal.
5. M_OxidizedHardware — corroded fasteners and darkened steel.
6. M_WetPlywood — swollen grain, water stains and splintered edges.
7. M_WetSand — compacted grains, dark wet patches and low-frequency roughness breakup.
8. M_CoastalFoliage — restrained roughness; alpha-clip only where justified.
9. M_MattePolymer — molded polymer with edge polish and fine microtexture.
10. M_RescueCanvas — faded orange textile, dirty seams, low saturation.

Initial mobile budget (profile before locking): enemy shared atlas 2K; hero-close props 2K (4K only with documented close-up need); environment tilers/trim 1K–2K; clutter 512–1K. Mipmaps on. ASTC only after target-device compatibility check. Never give every pouch, bolt or leaf a unique 4K map.

## High-control generation prompts

### BLACKTIDE Rifleman — reference image before 3D
One full-body single-subject hostile patrol rifleman for DEAD-EARTH, sharing the approved BLACKTIDE Scout's exact body proportions, face-covering language, boots, gloves, slate ripstop fabric, faded olive Cordura and broken-wave identity. Distinguish the role only through a balanced chest rig, two clean magazine pouches, slightly heavier shoulder profile and weathered compact helmet. Three-quarter front view, full figure uncropped, neutral A-pose, 1.78 m human scale, arms separated from torso, plain neutral grey studio background, soft even lighting. Realistic material-specific wear: woven cloth, stitched seams, polymer buckles, scratched ceramic and oxidized fasteners. All equipment physically attached and rig-friendly. No hero/Ajax, no extra people, no weapon in hands, no real-world flags, no logos, no readable text, no watermark, no cinematic environment, no props touching the silhouette.

### BLACKTIDE Lookout — reference image before 3D
One full-body single-subject BLACKTIDE Lookout, sharing the Scout's exact humanoid proportions, uniform materials, boots, gloves and faction identity. Distinguish role with a weather shell, compact binocular carrier, low-profile antenna and restrained hood/goggle silhouette; never a fantasy sniper, ghillie suit or sci-fi soldier. Neutral A-pose, 1.78 m, full body with clear negative space between arms and torso, three-quarter front view, plain neutral grey background, even studio lighting. Coastal salt exposure, damp dark slate fabric, faded olive equipment, practical seams and plausible load-bearing straps. Gear must be attached and rig-friendly. No weapon in hands, no hero/Ajax, no extra characters, no readable text, no brand, no flag, no watermark.

### Service rifle — isolated 3D prop
One isolated modular service rifle prop, left-side three-quarter view, whole object visible, mechanically plausible proportions, no hands or person. Restrained modern service rifle: matte blackened steel receiver, dark polymer stock/grip, practical handguard rail, compact non-branded optic, correctly seated magazine, fabric sling and modest muzzle device. Parts align to real attachment interfaces; no floating optic, impossible rail, duplicated trigger, warped barrel or decorative sci-fi vents. PBR materials: anodized aluminum, parkerized steel, polymer, rubber and woven sling with distinct roughness/metalness. Clean UV-ready topology, 8k–18k triangle target, meter scale, neutral studio background. No manufacturer logo, readable text, watermark or firing action.

### Damaged field radio
One isolated rugged field radio for a coastal military relay outpost, three-quarter front view, whole object visible on neutral background. Salt-weathered dark slate housing, faded olive protective frame, tactile rotary channel selector, push-to-talk side button, short flexible antenna, coiled cable, cracked but non-readable monochrome display, worn connector caps and a muted rescue-orange service tab. Physically plausible thickness and assembly, no floating knobs, no legible UI text, no brand or logos. 2K PBR, clean UVs, matte polymer and oxidized metal with distinct roughness. Mobile-game readable silhouette, pivot at base.

### Echo Trace recorder
One isolated palm-sized evidence recorder, rugged rectangular enclosure, tactile record/replay/cancel controls, subtle sea-glass cyan signal window, speaker grille, removable evidence cassette and worn serial plate with no readable text. Real field equipment, not a futuristic hologram. Neutral three-quarter studio view, whole object visible, physically connected details, 2K PBR, clean UVs. No hands, extra objects, logos or watermark.

### Wet basalt seamless PBR
Orthographic top-down seamless wet basalt material, no perspective, objects, horizon, cast shadows or directional baked lighting. Dark charcoal volcanic stone with varied fractured plates, fine mineral flecks, tide-polished edges and sparse salt deposits. Physical scale believable across a 2–4 metre terrain patch. Deliver separate Base Color, true tangent-space Normal, linear Roughness and optional Height plus a 3x3 tiling preview. Base Color is albedo only; roughness describes dampness, not brightness; Normal is not a painted RGB illustration. No obvious repeated motifs, fake AO, wet mirror gloss, text or watermark.

### Faded Cordura seamless PBR
Seamless faded olive Cordura fabric material. Macro weave visible close-up but not noisy at mobile camera distance; subtle directional fibers, separate stitched trim detail, abrasion localized to fold edges and salt bloom around lower hems. High roughness, zero metallic response. Deliver independent Base Color, tangent Normal, linear Roughness and optional Height, with consistent UV scale and 3x3 tile test. No baked shadows, AO in albedo, printed labels, logos, text or watermark.

## Acceptance and quarantine

A generation is not accepted because a job completed. Check silhouette at gameplay distance; watertight geometry; normals; UV stretching; material assignments; semantic PBR channels; texture color space; humanoid mapping/weights/bind pose; scale/pivot/axes; Unity import; LODs; Android memory and frame-time. Preserve exact prompt, model, settings, job ID, license/provenance and hashes. Failed outputs stay in Assets/Art/_Review and never replace approved art.

## Current blockers and truthful status

- Existing BLACKTIDE Scout concept and GLB are unapproved candidates; rig, weights, UVs and PBR channels remain uninspected.
- Blender Bridge currently returns a trial/subscription access gate, so no Blender inspection, normalization or export has been completed.
- fal previously returned insufficient account balance; no new PBR map generation has been claimed.
- This document is the approved production specification and prompt pack, not a claim that the listed assets have been generated or imported.
