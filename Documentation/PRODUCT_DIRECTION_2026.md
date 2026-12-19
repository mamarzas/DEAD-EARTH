# DEAD-EARTH — Product Direction 2026

# Product direction — Next-gen vertical slice

## Product thesis
Build an offline-first, third-person mobile survival shooter where the island itself is the interface: the player reads danger through sound, weather, light, physical objects and a restrained adaptive HUD. The signature system is **Echo Trace** — an in-world signal reconstruction mechanic that turns environmental evidence into narrative choices.

## Chosen 2026-relevant design direction
- **Hybrid diegetic + adaptive HUD:** essential combat facts remain instantly legible; secondary information appears contextually. Never hide critical health/ammo/threat state behind immersion.
- **Touch-native, thumb-first combat:** contextual action zones, adjustable controls, large targets, aim assistance options, low simultaneous control count.
- **Audio-first situational awareness:** directional sound, threat cues and Echo Trace audio reconstruction, with equivalent subtitles/visual cues.
- **Atmospheric, authored art direction:** grounded cinematic island realism; fog, wet surfaces, restrained signal-cyan accents, ember/warm practical lights; distinctive silhouettes, not generic neon sci-fi.
- **Accessibility as architecture:** scalable text, subtitle backgrounds, color-independent cues, remappable/resizable controls, reduced motion/camera shake, hold/toggle options.
- **Performance-aware motion:** purposeful transitions and haptics, bounded effects, adaptive quality and a sustained 30fps baseline on target mid-range Android hardware.

## Vertical-slice promise
A polished 10–15 minute playable chapter: coastal landing → investigate signal → scavenge → stealth/combat encounter → Echo Trace reconstruction → meaningful choice → compact boss encounter → checkpoint/save. One biome, one hero, two enemy archetypes, three weapons, one signature story interaction.

## Quality gates
1. Unity 6 project imports and compiles with zero errors.
2. Touch controls and HUD validated on real Android hardware.
3. Save/load survives app pause/force-close and malformed/backup recovery.
4. No critical UI overlaps at supported aspect ratios; Persian RTL and English fallback.
5. Sustained performance measured on target device; no claim of 60fps until profiled.
6. Every VFX/audio/UI element has a performance and accessibility fallback.

## Explicit non-goals for this slice
No multiplayer, live service, login/network gate, battle pass, loot-box economy, procedural open world, runtime generative AI, or fake production claims.

## Reference-backed rationale
- Epic's mobile design guidance emphasizes touch-native controls, thumb reach, contextual HUDs, minimal active controls, readable targets and avoiding pixel-perfect combat input.
- Current game UI direction favors contextual information, customization/accessibility, purposeful feedback and hybrid diegetic/non-diegetic interfaces rather than hiding every essential signal in-world.
- These are design directions, not a claim that a trend guarantees retention or market success. Validate through playtests.

## Source links
- https://dev.epicgames.com/documentation/fortnite/designing-for-mobile-in-fortnite
- https://www.toptal.com/designers/ui/game-ui
- https://www.jstage.jst.go.jp/article/jsd/10/1/10_1_31/_article/-char/en
