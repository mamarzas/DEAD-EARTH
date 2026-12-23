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

## Runtime UI refinement — field-console pass

The current implementation extends the existing Unity UI owners rather than replacing them:

- `MenuThemeTokens` centralizes the nine approved colors, 8 px base spacing, 6 px control radius and contrast calculation.
- `MenuGlyph` now includes semantic Campaign, Personnel, Archive, Evidence, Compass, Radio, Medical, Ammo, Objective, Interact, Confirm, Warning, Save, Resume and Back vectors in the same authored outline family.
- `TitleConsole` uses semantic glyphs for the seven home navigation destinations and retains the Red Bay operation panel, Ajax dossier, save gate, campaign progress and Echo Trace story motif.
- `FieldUI.Settings` retains all six functional tabs and the existing settings-service callbacks; its tab labels, card scale, selected edge and spacing adapt to narrower landscape safe areas.
- `MenuAtmosphere` now draws from the shared palette. No third-party icon pack, remote font, new package, network call or runtime texture was introduced.

Graphics settings remain limited to the supported Performance/Balanced/Quality preset and frame-rate selector. The implementation does not invent shadow, anti-aliasing, motion-blur or resolution controls that the runtime settings service does not currently expose.

## Verification status

Source-level UI refinement is committed on the feature branch. GitHub Actions passed the repository static validation and all 43 Python tests at commit `8b2952a`, including the new menu palette, contrast, icon and settings contract tests. Three later C#-only refinements (optical icon stroke scaling, compact-tab label allocation and per-setting semantic icon mapping), plus a corresponding validator expansion, were committed after that successful run. The current source was rechecked against the palette, glyph, route, settings, graphics and reset contracts, but has not received a fresh GitHub Actions run. The Unity test/build job was skipped because `UNITY_LICENSE` is not configured. Unity Editor import/compilation, EditMode/PlayMode execution, visual review at 16:9 and phone safe-area sizes, touch interaction, Android performance and screenshot QA remain **unverified**. Do not mark the menu as visually approved or AAA-finished until those checks are performed in Unity.
