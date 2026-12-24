# Red Bay terrain foundation — superseded

This document describes an earlier 360 × 420 m terrain prototype and its compatibility plan with the original LandingIsland floor. That design is no longer current.

The current implementation is documented in:

- [RED_BAY_OPEN_WORLD.md](RED_BAY_OPEN_WORLD.md)
- [RED_BAY_WORLD_PRODUCTION_SPEC.md](RED_BAY_WORLD_PRODUCTION_SPEC.md)

The production direction is a continuous 1,024 × 1,024 m Terrain with no 36 × 288 m legacy floor mesh, no matching Terrain hole and no duplicate floor collider. Chapter 01 mission objectives and patrol data remain in the existing data contract; the 01-01 ground surface, foliage, terrain materials, outpost and full-world navigation are now owned by the Editor-authored Red Bay world.

Do not use the earlier 360 × 420 m dimensions or the legacy floor-compatibility instructions when building or reviewing Chapter 01. The obsolete editor menu entry is now disabled and displays a migration notice; use only **DEAD-EARTH → World → Build + Install Red Bay into Chapter 01**.
