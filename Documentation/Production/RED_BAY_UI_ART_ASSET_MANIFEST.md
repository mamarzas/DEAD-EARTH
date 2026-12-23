# DEAD-EARTH — Red Bay UI Art Asset Manifest

**Status:** source assets integrated on feature/aaa-field-console-ui  
**Canonical target:** Unity 6000.7.1f1, project root  
**Visual continuity:** Red Bay, Caspian coast, northern Mazandaran, Hyrcanian broadleaf forest  
**Art direction:** grounded survival-thriller realism; wet slate, deep blue-green shadows, muted olive, bone mist and restrained rescue orange

## 1. Background plates

These are original generated 2D environment plates for menu presentation. They are not 3D terrain, runtime scene geometry, baked lighting, or gameplay spaces. The existing serialized keyArt field remains the fallback if a resource is missing.

| Resource path (without extension) | Intended screens | Visual brief |
|---|---|---|
| Art/Environments/RedBay_MainMenu_Background | Home, Settings, Personnel dossier backdrop, Credits and Exit | Wide Caspian establishing view, wet pebble coast, Hyrcanian ridge, distant coastal relay mast and damaged utility aircraft. Main landmark sits to the right; left/lower-center negative space protects menu readability. |
| Art/Environments/RedBay_ShoreLanding_Background | Campaign dossier and Armory | Shore insertion aftermath, damaged utility helicopter, rescue equipment, coastal signal mast and dense forest wall. |
| Art/Environments/RedBay_EchoArchive_Background | Echo Archive | Abandoned relay room, rugged radio receivers, coiled cables, damp maps without legible text, a rain-streaked view toward the Caspian shore. |

### Import settings

All three images live under Assets/Resources/Art/Environments/ with their own Unity .meta files.

- Format: JPEG, landscape 16:9.
- Mipmaps: disabled for static screen-space plates.
- Texture type: Default.
- Maximum imported size: 2048.
- Alpha: disabled.
- Runtime lookup: Resources.Load<Texture2D>.
- Composition: no title lettering, logo, buttons, panels, HUD, or watermark baked into the image. All typography and user interface remains editable uGUI.

### Runtime routing

TitleConsole.ResolvePageBackground(page) selects:
- home, files, credits, exit → MainMenu.
- chapters, armory → ShoreLanding.
- archive → EchoArchive.
- Other pages → existing serialized keyArt fallback.

The Settings page is owned by FieldUI.Settings and uses the MainMenu background plus an Ink scrim. Chapter dossier panels and the existing Ajax portrait remain foreground elements. No scene, save, campaign, mission, or combat input ownership was changed.

## 2. Inventory and field-equipment pictograms

Runtime texture: Assets/Resources/Art/Inventory/DEAD_EARTH_InventoryAtlas.png  
Editable vector source: Documentation/Production/ArtSource/DEAD_EARTH_InventoryAtlas.svg

| Property | Contract |
|---|---|
| Texture dimensions | 640 × 512 px |
| Atlas layout | 5 columns × 4 rows |
| Logical cell | 128 × 128 px |
| Count | 20 transparent-background icons |
| Palette | Bone #E5E0D2, Rescue Orange #D87942, Signal #78A9A4 |
| Sprite lookup | InventoryIconAtlas.Load(id) |
| Item lookup | InventoryIconAtlas.LoadForItem(itemId) |
| Texture import | mipmaps off, alpha transparency on, Default texture |

### Canonical sprite order

1. AmmoCrate
2. FieldCase
3. FuelDrum
4. Sandbag
5. Generator
6. RelayTerminal
7. RadioMast
8. WaterJerrycan
9. MedicalCase
10. FieldStretcher
11. RoadFlare
12. QuarantineSign
13. EvidenceLocker
14. CoastalBeacon
15. RadioHandset
16. Compass
17. AccessCard
18. Respirator
19. BatteryPack
20. FieldMap

The order is a runtime contract: keep the atlas row/column order synchronized with the Names array in InventoryIconAtlas.cs. The loader inverts row coordinates when constructing Unity sprites because the authored atlas is addressed top-to-bottom while Unity's texture rectangles use a bottom-left origin.

### Gameplay item mapping

The loader maps existing item identifiers to the closest authored symbol without changing the inventory's item IDs or persistence:
- water/canteen → WaterJerrycan
- food/ration → FieldCase
- medkit/bandage/painkiller → MedicalCase
- flare → RoadFlare
- ammo/magazine → AmmoCrate
- fuel → FuelDrum
- radio/signal → RadioHandset
- battery/energy → BatteryPack
- map/compass → FieldMap/Compass
- access card/key → AccessCard
- respirator/mask → Respirator
- evidence/trace → EvidenceLocker
- generator/relay → Generator/RelayTerminal
- unknown item → FieldCase fallback

FieldInventoryPanel now renders a 24-slot icon-first grid and uses the same sprites on relevant action buttons. The inventory service remains authoritative for quantities, stacking, item use and save data. The artwork does not alter item gameplay effects.

## 3. Asset creation and rights boundary

The backgrounds were generated through the connected Magnific image-generation service using the existing Red Bay concept as a location-continuity reference. The inventory atlas was authored as a compact, editable vector line-art sheet and rasterized for runtime use.

These source assets are integrated into the feature branch. This does not constitute a legal clearance opinion: review the applicable provider terms and any third-party source/reference rights before public or commercial distribution.

## 4. Validation

GitHub Actions passed at commit 563704c:
- 13 Causal World Memory reference-model tests.
- All 47 Python repository tests, including image signatures/dimensions, distinct background payloads, .meta presence, page routing, inventory atlas/resource path, item-to-icon mapping and inventory grid/action-label spacing.
- Campaign director, mission-scene, world-scale and canonical Unity structure/GUID audits.

Unity EditMode/PlayMode tests and Android packaging were skipped because UNITY_LICENSE is not configured in CI. The current environment has not produced a Unity Editor screenshot, tested the imported textures in a player build, or profiled physical-device memory/performance. The images should be treated as integrated source assets, not visually approved shipping screens, until those checks are completed.
