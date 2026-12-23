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
- Test: `Assets/Tests/EditMode/MenuThemeTokensTests.cs`
- Create: `Assets/Tests/EditMode/MenuThemeTokensTests.cs.meta`

**Interfaces:**
- Produces: `MenuThemeTokens` constants for the nine palette colors, base spacing (8f) and control radius (6f).
- Produces: additional `MenuGlyphKind` values and vector geometry for semantic navigation/evidence/survival/system icons.
- Consumes: existing `MenuGlyph` rendering and Unity EditMode test assembly.

- [ ] **Step 1: Write failing tests** named `PaletteMatchesApprovedFieldConsoleTokens`, `CoreTextColorsMeetContrastTarget` and `RequiredSemanticGlyphsAreDefined`. Assert exact palette hex values, Bone-on-Ink contrast >= 7:1, Bone-on-Panel contrast >= 7:1, and all required enum values exist.
- [ ] **Step 2: Run the focused EditMode tests** in Unity Test Runner; record the expected missing-type / missing-enum failure.
- [ ] **Step 3: Implement MenuThemeTokens** with exact palette values and deterministic contrast calculation; add missing vector glyphs using the existing 64-unit drawing coordinate system while preserving existing glyph behavior.
- [ ] **Step 4: Run focused EditMode tests** and the existing EditMode suite; compare exact test counts and failures.
- [ ] **Step 5: Commit** as `feat(ui): add shared field-console tokens and semantic glyphs`.

### Task 2: Settings presentation and responsive tab behavior

**Files:**
- Modify: `Assets/Scripts/UI/FieldUI.cs`
- Test: `Assets/Tests/EditMode/MenuSettingsLayoutContractTests.cs`
- Create: `Assets/Tests/EditMode/MenuSettingsLayoutContractTests.cs.meta`

**Interfaces:**
- Consumes: `MenuThemeTokens` and the extended `MenuGlyphKind` from Task 1.
- Preserves: `FieldUI.Settings(Action redraw, Action back, Action editHud = null)`, six existing tabs, all current setting callbacks and `GameSettingsService` APIs.

- [ ] **Step 1: Write failing tests** named `SettingsContractRetainsSixCategories`, `GraphicsContractDoesNotExposeUnsupportedToggles` and `SettingsResetRequiresSecondConfirmation`. Assert the six tab identifiers and existing graphics options; assert two-step reset remains present.
- [ ] **Step 2: Run focused tests** and confirm failure against the missing explicit contract.
- [ ] **Step 3: Refine settings presentation**: shared colors, selected-tab edge/state, semantic per-setting glyphs, compact-width tab labels/spacing, consistent value pills and safe footer clearance. Do not change setting fields, defaults, service calls or schema version.
- [ ] **Step 4: Run focused and full EditMode tests**; verify existing callbacks remain wired.
- [ ] **Step 5: Commit** as `feat(ui): refine responsive field-console settings`.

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

- [ ] **Step 1: Write failing static regression checks** for semantic navigation mapping and story-truth labels; assert that the home destinations map to Campaign, Rifle, Personnel, Archive, Settings, Dossier and Exit glyphs and that later chapters remain preview-only.
- [ ] **Step 2: Run the focused static checks** and confirm expected failures.
- [ ] **Step 3: Integrate semantic glyphs and shared tokens** into home navigation/atmosphere; improve status hierarchy without altering navigation callbacks or save logic.
- [ ] **Step 4: Update documentation** with the actual implementation boundary and explicitly pending Unity visual/device QA.
- [ ] **Step 5: Run repository static validation and all available tests**, inspect the complete diff, and commit as `feat(ui): polish Red Bay field-console navigation`.

## Final verification

- Run repository invariant validation and Python tests.
- Run all available Unity EditMode tests if a licensed Unity Editor is available.
- Inspect GitHub Actions results; do not treat skipped Unity steps as passing.
- Confirm no nested historical project files changed, no GUID churn, no save-schema change, no new dependencies and no gameplay input changes.
- Create a draft PR against `main`; do not merge automatically.
