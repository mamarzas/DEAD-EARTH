# DEAD-EARTH — Product Experience

## Player experience goals
Deliver a cinematic third-person action experience that feels controlled on a phone: precise enough for combat, calm enough for investigation, and clear under pressure. The player should always understand the current objective, immediate threat, available interaction and consequences of a choice.

## Primary gameplay loop
Briefing / radio cue → traverse and observe → choose stealth or combat approach → fight / evade / interact → collect evidence → use Echo Trace when safe → make squad / survivor decisions → reach checkpoint → receive mission consequence.

## Control model
- Left thumb: movement stick / zone.
- Right thumb: camera look zone; explicit aim mode.
- Dedicated fire, reload, interact and Echo Trace controls with configurable layout.
- Pause and scanner/dialogue states own input and prevent accidental world actions.
- Adjustable sensitivity, aim assist, vibration, left-handed layout and touch opacity.
- No critical action depends on a tiny hit target or simultaneous multi-finger precision.

## HUD hierarchy
1. Persistent: health, current weapon/ammo, objective, pause.
2. Contextual: interaction, reload prompt, damage direction / threat cue only when justified.
3. Modal: Echo Trace scanner, dialogue choice, inventory or mission result.
Avoid permanent clutter and ensure subtitles never overlap fire/aim controls.

## Cinematic language
Use short playable camera beats, strong environmental framing, controlled camera shake and radio performance. Give control back clearly after each authored beat. All long cinematics are skippable on replay. Reduced motion and reduced shake options are mandatory.

## Narrative trust
Cypher's instructions, squad dialogue and Echo Trace evidence should sometimes disagree. The UI must not tell players which source is true; journal entries distinguish observed fact, reconstructed signal and character testimony.

## Accessibility and localization
Persian RTL and English must be designed, not patched: mirrored layout where appropriate, correct bidirectional punctuation, scalable text, subtitle background/size, color-independent threat cues, visual equivalents for critical audio and reduced motion.

## Acceptance
A first-time player can move, turn, aim, fire, reload, interact, pause and resume without touch-zone conflicts; can cancel/replay Echo Trace; can understand objective and damage feedback; and can complete the slice without reading optional logs. Validate on real Android aspect ratios and devices before claiming usability.
