# AAA Field Console UI Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Refine DEAD-EARTH's existing title/navigation/settings interface into a cohesive, story-authentic field console while preserving all gameplay, save and mobile-input contracts.

**Architecture:** Extend the existing `TitleConsole`, `FieldUI`, `MenuGlyph` and `MenuAtmosphere` owners in place. Add a small shared theme-token class and focused EditMode tests; do not introduce another UI manager or icon package.

**Tech Stack:** Unity 6000.7.1f1, C#, uGUI, existing MenuGlyph vector renderer, NUnit Unity EditMode tests, GitHub Actions static validation.

**Spec:** `Documentation/Production/AAA_FIELD_CONSOLE_UI_V2_DESIGN.md`

## Global Constraints

- Canonical Unity project is the repository root.
- Preserve stable Unity GUIDs, asset metadata, save identifiers, mission/objective/evidence IDs and user-approved asset payloads.
- Preserve Ajax's approved identity and appearance.
- Keep one authoritative GameSettingsService and CampaignDirector.
- No new third-party dependencies, network calls, font downloads or UI frameworks.
- Keep Android gameplay landscape-first, safe-area aware and accessible.
- Do not claim Unity compilation, PlayMode, Android or device QA without actual evidence.

## Review Focus

- Compact landscape safe areas: settings tabs and cards remain inside the safe root without clipping.
- Persian locale: labels preserve current shaping, direction and readable alignment.
- Newer/corrupt save state: title-screen protection and Continue/Deploy decisions remain unchanged.
- Reduced-motion/high-contrast state: the visual treatment respects current settings and does not rely on color alone.
- Missing optional fonts/art/audio: existing fallback behavior remains intact.

---

### Task 1: Shared visual tokens and semantic icon family

**Files:**
- Create: `Assets/Scripts/UI/MenuThemeTokens.cs`
- Create: `Assets/Scripts/UI/MenuThemeTokens.cs.meta`
- Modify: `Assets/Scripts/UI/MenuGlyph.cs`
- Create: `Assets/Tests/EditMode/MenuThemeTokensTests.cs`
- Create: `Assets/Tests/EditMode/MenuThemeTokensTests.cs.meta`
- Create: `scripts/validate_menu_theme.py`
- Create: `scripts/tests/test_menu_theme_contract.py`

**Interfaces:**
- Produces: `MenuThemeTokens` constants for the nine palette colors, base spacing (8f) and control radius (6f).
- Produces: additional `MenuGlyphKind` values and vector geometry for semantic navigation/evidence/survival/system icons.
- Consumes: existing `MenuGlyph` rendering and Unity EditMode test assembly.

- [x] **Step 1: Write regression tests** named `PaletteMatchesTheApprovedDeadEarthTokens`, `PrimaryTextPaletteRemainsReadableOnFieldConsoleSurfaces` and `RequiredSemanticGlyphsAreAvailable`; add Python contract tests for exact palette values, WCAG contrast math and renderer-case coverage.
- [x] **Step 2: Implement MenuThemeTokens** with exact palette values and deterministic contrast calculation; add missing vector glyphs using the existing 64-unit drawing coordinate system and optical stroke scaling.
- [x] **Step 3: Verify static contract tests** in GitHub Actions (6 new Python tests passed as part of the 43-test scripts suite). Unity EditMode tests are present but were skipped because the runner has no UNITY_LICENSE.
- [x] **Step 4: Commit** as `feat(ui): add shared field-console tokens and semantic glyphs`.

### Task 2: Settings presentation and responsive tab behavior

**Files:**
- Modify: `Assets/Scripts/UI/FieldUI.cs`
- Test: `scripts/tests/test_menu_theme_contract.py` (settings contract cases)

**Interfaces:**
- Consumes: `MenuThemeTokens` and the extended `MenuGlyphKind` from Task 1.
- Preserves: `FieldUI.Settings(Action redraw, Action back, Action editHud = null)`, six existing tabs, all current setting callbacks and `GameSettingsService` APIs.

- [x] **Step 1: Add settings contract coverage** for six tabs, supported graphics controls and two-step reset.
- [x] **Step 2: Refine settings presentation**: shared colors, selected-tab edge/state, semantic per-setting glyphs, compact-width tab labels/spacing, consistent value pills and safe footer clearance. No setting fields, defaults, service calls or schema versions changed.
- [x] **Step 3: Verify Python contract tests** in GitHub Actions; the settings contract test passed. Unity EditMode execution remains gated by UNITY_LICENSE.
- [x] **Step 4: Commit** as `feat(ui): refine responsive field-console settings`.

### Task 3: Title navigation and production documentation

**Files:**
- Modify: `Assets/Scripts/UI/TitleConsole.cs`
- Modify: `Assets/Scripts/UI/MenuAtmosphere.cs`
- Modify: `Documentation/Production/DEAD_EARTH_MENU_THEME.md`
- Modify: `Documentation/Production/FIGMA_UI_DESIGN.md`
- Modify: `README.md`

**Interfaces:**
- Consumes: shared tokens and semantic glyphs from Task 1; settings presentation from Task 2.
- Preserves: all existing menu routes, save gates, campaign state, weapon unlocks, discovered-trace checks, audio bus and scene wiring.

- [x] **Step 1: Add route contract coverage** for Campaign, Rifle, Personnel, Archive, Settings, Dossier and Exit glyph mappings.
- [x] **Step 2: Integrate semantic glyphs and shared tokens** into home navigation/atmosphere; preserve navigation callbacks, save logic and story availability labels.
- [x] **Step 3: Update documentation** with implemented behavior and pending Unity visual/device QA.
- [x] **Step 4: Run repository CI**: the corrected static suite passed 43 Python tests plus repository invariants at commit `8b2952a`; Unity test/build job was skipped. Two later C#-only polish edits have not had a fresh CI run.
- [x] **Step 5: Inspect the source diff** and commit as `feat(ui): polish Red Bay field-console navigation`.

## Final verification

- Repository CI passed static invariants and all 43 Python tests at commit `8b2952a`; the new palette/glyph/route/settings contract tests passed.
- A pre-existing false-positive assertion in `test_shore_landing_art_pass.py` treated a diagnostic comment containing “NavMesh” as an actual navigation API dependency. It was narrowed to check Unity navigation API references; the full static suite then passed.
- Unity EditMode/PlayMode and Android build were skipped because `UNITY_LICENSE` is not configured.
- The last two C#-only polish changes (optical icon stroke scale and compact-tab label allocation) were committed after the successful CI run and remain unverified by a fresh workflow run.
- Confirm no nested historical project files changed, no GUID churn, no save-schema change, no new dependencies and no gameplay input changes.
- Create a draft PR against `main`; do not merge automatically.
