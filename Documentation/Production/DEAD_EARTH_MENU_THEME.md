# DEAD-EARTH — Menu visual direction

**Scope:** Unity title console, campaign dossier, personnel files, armory, Echo Archive and settings presentation.  
**Narrative source:** Campaign Master Narrative (FA), Director's Bible v2 and the canonical campaign runtime integration.

## Visual premise

The menu is an in-world field console recovered by Ajax on the Red Bay quarantine island. It should feel like an operational instrument, not a generic military game launcher. The interface communicates incomplete information, damaged communications and human evidence.

## Narrative motifs translated into UI

- **Three knocks:** the recurring three-impact signal appears as a restrained three-bar signature and the phrase “THREE IMPULSES / SOURCE UNKNOWN”. It begins as an unidentified signal, not a decorative loading indicator.
- **Red Bay quarantine:** location and quarantine status are visible on the title screen.
- **Incomplete official record:** the campaign dossier explicitly tells players to verify each trace. Chapters remain honest about their state: Chapter 01 is playable; Chapters 02–05 are authored previews.
- **Echo Trace:** the archive is framed as recovered evidence. A trace is a clue to compare, not an unquestionable truth.
- **Ajax and the squad:** personnel files remain dossier-like and retain the established Ajax model and identity.
- **Field armory:** equipment progression remains tied to campaign unlocks rather than a disconnected cosmetic shop.

## Shared visual system

The implementation follows the established DEAD-EARTH tokens from the editable Figma source:

| Token | Value | Use |
|---|---|---|
| Ink | #101B22 | Deep field-console background |
| Panel | #16242A | Information panels |
| Slate | #29383D | Secondary surfaces |
| Olive | #59634D | Environmental / tactical notes |
| Canvas | #9A967F | Muted field-document tone |
| Bone | #E5E0D2 | Primary readable text |
| Rescue orange | #D87942 | Primary action and signal emphasis |
| Threat | #C65B4D | Danger / quarantine warnings |
| Signal | #78A9A4 | Telemetry and secondary indicators |

Typography remains Rajdhani for headings/actions, IBM Plex Sans for explanatory text and IBM Plex Mono for telemetry where those project fonts are available. The runtime keeps its existing language-aware type loading and Persian shaping.

## Screen intent

1. **Title / Home:** Ajax, current operation, local offline status, quarantine theatre and the unverified three-knock signal. Primary action remains Resume or Deploy.
2. **Campaign Dossier:** five authored chapter files and fifteen mission entries. Only Chapter 01 is labelled playable; later chapters remain preview-only.
3. **Personnel Files:** character records, not a generic hero gallery. Ajax's approved identity and appearance are immutable.
4. **Armory:** campaign-gated weapon catalogue and current loadout.
5. **Echo Archive:** recovered audio/evidence with undiscovered traces kept unavailable.
6. **Settings:** functional field-console settings, safe-area aware and readable on landscape mobile displays.

## Implementation notes

- The shared atmosphere layer uses a bounded number of low-opacity uGUI quads. It creates a sparse coordinate grid, registration marks and a three-impact signature without adding textures, shaders, network calls or per-frame animation.
- The layer is drawn through the existing FieldUI, so safe-area scaling, language selection, UI opacity and existing navigation behavior remain authoritative.
- Existing menu routes, save identifiers, mission identifiers, weapon progression, Ajax assets and offline behavior are unchanged.
- The title screen's “three knocks” wording reflects the story's current mystery; it does not reveal the later human origin of the signal.

## Verification status

Source changes are committed. Unity Editor import/compilation, visual review at 16:9 and phone safe-area sizes, touch interaction, Android performance and screenshot QA have **not** been run in this environment. Do not mark the menu as visually approved until those checks are performed in Unity.
