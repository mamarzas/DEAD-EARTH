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

## Runtime art package — Red Bay screens and equipment

The field-console visual pass now includes page-specific environment plates and a shared inventory pictogram atlas:

- Home, Personnel Files, Credits and Exit use the Red Bay Caspian coast environment plate.
- Campaign Dossier and Armory use a separate Chapter 01 shore-landing environment plate.
- Echo Archive uses a separate abandoned coastal relay-room environment plate.
- Settings uses the Red Bay environment plate with the existing dark Ink scrim.
- Missing page art still falls back to the serialized legacy keyArt reference.

These are static 2D screen-space environment plates; they are not terrain, playable 3D scene content, or a substitute for Chapter 01 environment integration. Their composition keeps primary menu copy over a quieter dark area, while the damaged aircraft, mast and location landmarks sit away from the main button stack.

The inventory atlas is a transparent 640 × 512 PNG arranged as five columns by four rows, with 128 × 128 px logical cells and twenty semantic equipment symbols. The editable vector source lives in Documentation/Production/ArtSource/DEAD_EARTH_InventoryAtlas.svg. InventoryIconAtlas maps the existing item IDs to sprites; FieldInventoryPanel renders a 24-slot icon-first view and adds matching action-button pictograms. InventoryService remains the authority for item IDs, quantities, usage and persistence.

See Documentation/Production/RED_BAY_UI_ART_ASSET_MANIFEST.md for the full import settings, resource names, icon order, item mapping and verification boundary.

## Verification status

Source and art assets are integrated on the feature branch. GitHub Actions passed the repository static validation and 47 Python tests at commit `cb8cbc7`, including background JPEG signatures/uniqueness, PNG dimensions, Unity .meta presence, resource routing, atlas lookup and the earlier palette/glyph/settings contracts. The campaign validators and canonical Unity structure/GUID audit also passed. A later source-only refinement to inventory button icon spacing is awaiting its own CI result. The Unity test/build job was skipped because `UNITY_LICENSE` is not configured; Unity EditMode/PlayMode, Android packaging, Unity Editor texture import, visual screenshot review, phone safe-area touch QA and device performance remain **unverified**. Do not mark the art or UI as visually approved or AAA-finished until those checks are completed in Unity.
