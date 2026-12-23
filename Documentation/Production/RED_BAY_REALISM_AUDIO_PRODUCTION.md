# RED BAY — Semi-Realistic Environment and Audio Production Pass

**Target:** DEAD-EARTH / Chapter 01 / Red Bay  
**Visual target:** grounded semi-realism, tactile coastal decay, restrained cinematic lighting  
**Runtime target:** Unity 6000.7, URP 17, Android  
**Scope:** replace the primitive landmark language, establish a coherent architecture kit, prepare weapon-specific audio routing, and define the production-ready sound pack.

## 1. Art direction — what the level must feel like

Red Bay is not a generic post-apocalyptic arena. It is a small southern-Caspian fishing settlement and a quarantined military service corridor. Architecture should feel locally built, repaired many times, then abandoned under sudden military control.

Reject:
- low-poly toy silhouettes, rounded primitive-only buildings, saturated orange/teal grading, neon sci-fi, oversized fantasy props;
- random clutter that does not explain who used the space;
- clean, undamaged military equipment and perfectly repeated modular buildings;
- tiny text as the only source of narrative information.

Required visual language:
- coastal timber houses raised on damp masonry or short stilts;
- fish-drying racks, net sheds, patched corrugated roofs, swollen plywood, salt-stained lime plaster;
- concrete quarantine infrastructure added later: inspection booth, chain-link fencing, steel barrier, warning lamps, cable runs and portable generator;
- relay cabin and radar outpost with practical antennae, weather hoods, photovoltaic panels, cabinets and visible service cabling;
- damage with a plausible cause: salt corrosion, water ingress, impact direction, missing roof sheets, cracked glazing, sagging cables and accumulated sediment.

## 2. Architecture rebuild now present in source

The new Editor builder is `Assets/Editor/RedBayArchitectureOverhaulBuilder.cs`. The Red Bay world assembly calls it after the five POI blockouts have been created and before weather/NavMesh authoring.

The pass replaces the primitive buildings at:
1. Fisherman's Cove — stilt fisher house, net-drying shed and fish store.
2. Black Pine Radar Station — reinforced concrete station and generator shed.
3. Flooded River Crossing — detailed bridge deck, expansion joints, guard rails, culvert and damage.
4. Ridge Watchtower — braced steel legs, deck, enclosed observation cabin, ladder, antenna and floodlights.
5. The Salt Wreck — corroded hull, exposed ribs, damaged cargo container, antenna and service cable.

It also places five additional architectural silhouettes outside the preserved 37 m Chapter 01 objective corridor:
- stilt fisher house at the western shoulder;
- quarantine checkpoint at the eastern shoulder;
- generator shed at the western shoulder;
- fish-processing shed at the eastern shoulder;
- relay cabin at the western shoulder.

All new corridor placements sample the existing Terrain height. The mission floor, Landing.json targets, patrol data and mission IDs are not edited. Decorative architecture is collider-free by design in this pass; do not assume these buildings are enterable or gameplay cover until dedicated collision, door and NavMesh work is authored.

### Current implementation boundary

The builder creates deterministic modular geometry and procedural material maps in the Unity Editor. It is a meaningful blockout-to-art upgrade, not a claim that bespoke photogrammetry-quality hero assets or a fully modelled interior set have been delivered. The current material generator writes 512 px albedo, normal and metallic/smoothness maps. For final close-up assets, replace these with authored 1K–2K texture sets, add a real AO map and decal atlas, and create hand-authored LOD0/LOD1/LOD2 meshes.

## 3. PBR and modelling acceptance criteria

For final production assets, the following are acceptance gates, not optional polish:

| Asset class | LOD0 target | Texture target | Required maps |
|---|---:|---:|---|
| Landmark building | 12k–30k triangles | 2K | Base Color, Normal, Metallic, Roughness/Smoothness, AO |
| Small shed / checkpoint | 6k–16k triangles | 1K–2K | Base Color, Normal, Metallic, Roughness, AO |
| Large industrial prop | 2k–10k triangles | 1K | Base Color, Normal, Metallic, Roughness |
| Repeated clutter | 300–2k triangles | shared 512–1K atlas | Base Color, Normal, packed mask |

Modelling requirements:
- bevel major hard-surface edges; never leave every edge mathematically razor-sharp;
- model wall thickness around windows, doors, roof eaves and broken openings;
- use actual corrugation geometry or a well-authored normal map for sheet metal;
- separate moving or replaceable components: doors, shutters, gate arm, fans, antenna dishes and hanging cloth;
- use trim sheets for roof edges, window frames, gutters, cable clamps and metal profiles;
- use decals for vertical rain streaks, salt bloom, rust runs, chipped paint, warning stencils and waterline deposits;
- keep UV density consistent; avoid stretching on gable roofs and cylindrical pipes;
- use real scale: door height around 2.0–2.2 m, window sill around 0.8–1.0 m, practical stair rise around 0.16–0.20 m;
- use shared materials and atlases; no unique 4K map for every crate or bolt.

Lighting and presentation:
- cloudy Caspian daylight with broad soft sky fill, low sun only when story timing supports it;
- wet surfaces are selectively darkened, not uniformly mirror-shiny;
- use reflection probes only where they materially improve the result;
- avoid strong bloom on ordinary lamps; preserve readable black levels in fog;
- use volumetric fog sparingly and profile it on the target Android device.

## 4. Map dressing — density with a reason

Do not solve the map by scattering hundreds of unrelated particle systems. Build a readable density hierarchy:

**Primary landmarks:** wreck silhouette, fisher settlement, checkpoint, relay mast, ridge radar, river crossing.  
**Secondary architecture:** net shed, generator room, roadside relay cabin, storage lean-to, guard post, damaged culvert.  
**Tertiary evidence:** wet boot tracks, torn net, fuel sheen, broken float, ration tin, abandoned shoe, cable cut, displaced sandbags, empty shell casings and water-damaged paperwork.  
**Micro-detail:** rust flakes, peeling paint, roof fasteners, broken glass, cable clamps, gutter outlets, puddle edges, mud splashes, leaf litter and small wind-driven debris.

Each prop must answer at least one question: who used it, what happened, what route was taken, what failed, or what danger remains. Keep objective sightlines and traversal lanes clear.

### Chapter 01 ambience and VFX budget

| System | Suggested local budget | Notes |
|---|---:|---|
| Rain emitter | 250–600 particles | camera-local, short lifetime, GPU only if supported |
| Wind-driven leaf cards | 30–80 | pooled, low opacity, no continuous full-screen noise |
| Shore foam strips | 4–8 mesh strips | animated shader, no shadow casting |
| Dust / grit bursts | 3–8 active bursts | event-driven, not always-on |
| Fire / electrical sparks | 1–2 local emitters | only where the story supports it |
| Drips / runoff | 8–20 visible points | static mesh plus occasional particle |
| Floating debris | 8–16 objects | slow movement, pooled |
| Birds / insects | audio-first | visual silhouettes only when visible and meaningful |

The “500 effects” interpretation is not 500 permanent particle systems. The target is a controlled library of roughly 30–50 reusable effect prefabs and audio cues, with pooling, distance culling, quality tiers and event-driven activation.

## 5. Weapon catalogue audit

The repository contains **six authored weapon definitions**:

| Weapon ID | Display / role | Fire behaviour | Existing legacy sound |
|---|---|---|---|
| K9 | Service pistol | Semi-automatic sidearm | Pistol.ogg |
| AR4 | Field rifle | Automatic service rifle | Rifle.ogg |
| ViperSMG | Compact SMG | High-rate automatic | Rifle.ogg fallback |
| Breach12 | Breaching shotgun | Single-shot / pump-style shotgun | Rifle.ogg fallback |
| SentinelAR | Refined assault rifle | Automatic service rifle | Rifle.ogg fallback |
| Longwatch | Precision rifle | Bolt-action / deliberate single shot | Rifle.ogg fallback |

The old runtime used generic serialized AudioSources for most weapons. The new `WeaponController` resolves a per-weapon manifest event first, then falls back to those legacy AudioSources. This preserves current playability while individual assets are produced.

## 6. Sound design — mandatory rules for every weapon

Do not make every weapon a pitch-shifted copy of one gunshot. Each weapon needs a recognisable transient envelope and mechanical signature.

For every close fire recording:
1. Generate one isolated shot, not a burst.
2. Keep the first transient crisp and physically plausible; avoid a cinematic explosion.
3. Give the sound a real low-mid body without clipping or sub-bass exaggeration.
4. Include only the mechanical details that belong to the weapon; do not add random metallic impacts.
5. Keep the close recording mostly dry. Let Unity spatialisation, obstruction and environmental acoustics supply the world response.
6. Do not add music, voices, radio chatter, ambience, ricochets or multiple gunshots.
7. Create three genuinely different takes for each unsuppressed shot and two for each suppressed shot.
8. Do not normalize all weapons to the same perceived loudness. Preserve the shotgun and precision-rifle weight while controlling peak level.

### Exact generation briefs — unsuppressed fire

Use the following prompt text verbatim for each initial generation. Set 3 variations per weapon. Export isolated mono WAV at 48 kHz, 24-bit.

**K9 — compact service pistol**
> One isolated close-miked shot from a fictional compact service pistol. A sharp, dry transient with a tight low-mid body, a short metallic slide-return clack and one subtle brass-case tick. Realistic outdoor recording, natural decay under one second. Keep it punchy but not explosive. No burst, no voice, no music, no ambience, no ricochet and no artificial cinematic reverb.

**AR4 — standard field rifle**
> One isolated close-miked shot from a fictional modern field rifle. Crisp high-mid crack over a compact chesty low-mid thump, followed by a brief receiver movement and a light brass-case tick. The report must feel heavier than a pistol but controlled and practical. Natural outdoor decay, mostly dry. No burst, no voice, no music, no ambience, no ricochet or Hollywood explosion.

**ViperSMG — compact submachine gun**
> One isolated close-miked shot from a fictional compact submachine gun. Fast, tight and slightly brighter than the field rifle, with a sharp transient, compact body and a short mechanical reciprocation sound. This is exactly one shot, not a burst. Natural outdoor decay, no exaggerated bass. No voice, music, ambience, ricochet, explosion or synthetic arcade laser sound.

**Breach12 — heavy breaching shotgun**
> One isolated close-miked shot from a fictional 12-gauge-style breaching shotgun. Broad, forceful broadband crack with a deep short pressure body and a rough mechanical action tail. It must sound like a real heavy shotgun report, not a grenade or cannon. Keep the transient clean and the tail natural. One shot only; no voice, music, ambience, ricochet or cinematic explosion.

**SentinelAR — refined assault rifle**
> One isolated close-miked shot from a fictional refined assault rifle. A disciplined, slightly denser report than the standard field rifle: crisp crack, firm low-mid body, controlled mechanical clack and subtle brass-case tick. Keep the tone distinct from the AR4 without making it louder or futuristic. Mostly dry outdoor recording. No burst, voice, music, ambience, ricochet or explosion.

**Longwatch — precision rifle**
> One isolated close-miked shot from a fictional precision rifle. A very crisp high-pressure crack with a solid low-frequency body and a longer natural outdoor report tail than the assault rifles. Keep the first transient sharp, not clipped; do not add a dramatic explosion. One shot only, no bolt action in this file, no voice, music, ambience or ricochet.

### Suppressed fire

Generate two takes per weapon. Keep the same weapon identity, but remove the large muzzle blast. A suppressor must not sound like a cartoon “pfft” or a silent laser.

- K9: compact, dry suppressed pistol report; muted low-mid punch, subtle slide movement.
- AR4: restrained suppressed rifle crack; short low-mid impulse, slight gas/mechanical texture, no large open-air blast.
- ViperSMG: fast, compact suppressed transient; crisp mechanical cycle remains audible.
- Breach12: heavy but damped suppressed shotgun report; still substantial low-frequency body, not silent.
- SentinelAR: controlled suppressed assault-rifle transient; tighter and slightly lower than the AR4.
- Longwatch: sharp suppressed precision-rifle impulse with a short natural tail; preserve the heavy mechanism.

Append this instruction to each prompt: **“One isolated shot only; no voice, music, ambience, ricochet, shell impact or artificial reverb. Do not make it sound like a laser or a cartoon.”**

### Reload / handling — one unique take family per weapon

Generate two variations per weapon. Duration 2–3 seconds, close Foley, no speech or music.

- **K9:** hand removes the empty magazine, seats a fresh magazine with a firm polymer/metal click, then a short slide release; no firing.
- **AR4:** magazine release, empty magazine drops, fresh magazine seats with a solid lock, charging handle / bolt release clacks; no firing.
- **ViperSMG:** compact magazine release and insertion, short spring/bolt movement, tighter and lighter than the AR4; no firing.
- **Breach12:** deliberate shell-loading sequence with several distinct shell-to-carrier clicks and one final pump/action close; do not use a rifle magazine sound.
- **SentinelAR:** controlled magazine change, firm magazine lock and crisp charging-handle return; slightly heavier mechanical tone than the AR4.
- **Longwatch:** deliberate magazine seating followed by a distinct bolt lift, rearward draw and forward lock; no firing.

### Shared weapon Foley

- Empty chamber: three short dry mechanical clicks, each slightly different; no firing, no voice.
- Brass on wet concrete: one small metallic casing bounce with two diminishing ticks.
- Brass on wet timber: softer, slightly hollow casing bounce.
- Brass in mud: dull short drop with almost no ring.
- Sling / weapon handling: close fabric tension, buckle movement and polymer contact; no footsteps or speech.
- Weapon equip: cloth shift, sling tension and a restrained metal/polymer contact; no UI beep.

## 7. Environment audio briefs

Create each ambience as a seamless loop where stated. Use stereo for environmental beds, mono for close Foley and weapon transients. Do not combine music with environmental recordings.

**Caspian shoreline — 30 s seamless stereo loop**
> Realistic southern Caspian shoreline during overcast weather. Small uneven waves wash over wet pebbles and dark sand, retreat with granular hiss, with a low steady sea wind and very distant seabirds. Close natural detail, restrained level, no tropical surf, no music, no voices, no dramatic storm crash. Seamless loop with no obvious start or end.

**Hyrcanian forest — 30 s seamless stereo loop**
> Dense humid broadleaf forest in northern Iran after rain. Layered leaf movement, a few distant small birds, subtle insects, occasional water drips from canopy and low wind moving through tall trees. Natural depth and restrained stereo width. No jungle monkeys, no tropical rainforest clichés, no music, no human voices. Seamless loop.

**Rain on corrugated roof — 20 s seamless stereo loop**
> Close realistic rain striking an old corrugated galvanized-metal roof, with irregular droplets, small changes in intensity, occasional heavier drops into a metal gutter and soft runoff. No thunder, no music, no voices, no indoor dialogue. Natural roof resonance, not a rhythmic pattern. Seamless loop.

**Abandoned jetty — 12 s loop**
> Old wet timber fishing jetty flexing gently in small waves. Low wood creaks, rope tension, soft water slap against posts and occasional net movement in wind. No footsteps, voices, music or large ship sounds. Natural close outdoor Foley, seamless loop.

**Portable generator — 15 s loop**
> Weathered portable diesel generator idling unevenly inside a small coastal utility shed. Low mechanical rumble, restrained engine vibration, subtle exhaust pulse and occasional casing rattle. No startup, no shutdown, no voices, no music. Stable seamless loop.

**Quarantine fence / gate — 5 s one-shot**
> A heavy weathered chain-link quarantine gate rattles once in a gust, metal latch taps the post, wire mesh vibrates and decays naturally. Close outdoor Foley, no voices, music or cinematic impact.

**Relay power-up — 6 s one-shot**
> Old field communications relay energises after a long outage: relay switch clunks, transformer hum rises, a short electrical buzz stabilises and one small status lamp relay clicks. Practical analogue equipment, no sci-fi laser, no voice, no music.

**Radio carrier loss — 5 s one-shot**
> Rugged military field radio loses its carrier: narrow-band static swells, signal tears into brief crackles, then drops to a low noisy hiss. Real analogue radio texture, no intelligible speech, no music, no synthetic sci-fi chirp.

## 8. Delivery and Unity integration

**Required source master:** WAV, 48 kHz, 24-bit.  
**Weapon shots:** mono, 0.5–1.5 s plus natural tail, three takes each.  
**Suppressed shots:** mono, 0.5–1.5 s, two takes each.  
**Reload Foley:** mono, 2–3 s, two takes each.  
**Ambience:** stereo, 20–30 s seamless loops.  
**Peaks:** preserve transient shape; avoid hard clipping; target peak ceiling around -3 dBFS.  
**No baked-in global reverb** on weapon close sounds.

Place weapon files under:
`Assets/Resources/Audio/SFX/Weapons/<WeaponId>/`

Naming convention:
- `Fire_01.ogg` … `Fire_03.ogg`
- `Suppressed_01.ogg` … `Suppressed_02.ogg`
- `Reload_01.ogg` … `Reload_02.ogg`

The audio manifest now contains 45 per-weapon/shared event slots. The runtime first tries the weapon-specific event and randomly selects a take; if the clip is not installed yet, it falls back to the existing generic AudioSource. The manifest slots are not proof that the WAV/OGG binaries have been generated or imported.

## 9. QA gates before calling the pass finished

### Visual
- Capture shoreline, checkpoint, radar, watchtower, bridge and wreck from player eye height and a high overview.
- Inspect roof normals, wall thickness, texture tiling, scale, terrain contact and silhouette readability in fog.
- Confirm no building intrudes into the four objective lanes or hides the relay landmark.
- Confirm the five new corridor structures sit on the terrain, not floating or buried.
- Check shadow acne, light-probe response and reflection probe placement.
- Profile draw calls, batches, overdraw, texture memory and frame time on a mid-range Android device.

### Audio
- Audition all six weapons side by side at matched perceived loudness.
- Verify that AR4 and SentinelAR are distinguishable; ViperSMG is not a pitch-shifted rifle; Breach12 has a unique low-end transient; Longwatch has a longer report tail; K9 remains compact.
- Check unsuppressed vs suppressed delta without making suppressed shots silent.
- Verify three fire takes do not repeat obviously in sustained combat.
- Verify reload timing and mechanical actions align with the weapon animation.
- Test 3D attenuation, occlusion, indoor reflections, bus volume, low-memory behaviour and Android decoding.
- Keep the generic legacy sounds until every replacement clip is present and audited.

## 9A. Authored 3D scene output

The existing 3D Jutsu scene has also been rebuilt in place (not a second project):
- six architectural structures: the rebuilt stilt fisher house, net-drying shed, quarantine checkpoint, relay service cabin, generator compound and fish-processing shed;
- 12 material families with 36 packed, glTF-compatible image maps (base colour, normal and roughness);
- 59 static material batches after consolidating the high-detail modular parts for fewer draw calls;
- mission objective anchors remain at their original coordinates;
- final GLB export: approximately 43.5 MB; Blender source: approximately 38.5 MB.

**Stable scene workspace:** https://higgsfield.ai/3d-jutsu/8a6b82ab-7210-430e-b922-e6ab7f16096a

The GLB binary is not committed to GitHub by this pass. To use it in Unity, download the current GLB from that scene and place it at:
`Assets/ArtSource/RedBay/RedBay_ShoreLanding.glb`

Let glTFast finish importing, then run:
`DEAD-EARTH → World → Build + Install Red Bay into Chapter 01`

The world builder detects the imported GLB. When it is present, it upgrades the distant POI buildings but skips its duplicate Chapter 01 corridor buildings; the authored GLB supplies those. If the GLB is absent, the procedural architecture pass supplies the corridor buildings instead.

## 10. Honest completion boundary

This pass now includes a custom procedural architecture GLB, packed PBR texture maps, mobile-oriented static mesh batching, map-dressing structure and weapon-specific audio routing. It is not yet a final AAA art pass: sculpted hero assets, bespoke interior sets, authored decal atlases, LODs and on-device Unity profiling remain. No final weapon WAVs have been generated or imported in this pass; the 45 event slots, runtime fallbacks and exact per-weapon production briefs are ready, but the sound files still need to be produced and auditioned.
