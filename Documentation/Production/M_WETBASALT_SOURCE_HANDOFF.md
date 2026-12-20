# M_WetBasalt — source texture handoff

**Asset ID:** `MAT-WET-BASALT-SOURCE-002`  
**Status:** Generated source image only; not production-ready PBR.  
**Magnific source:** https://www.magnific.com/app/creation/u5X0GopQLD?utm_source=mcp&utm_medium=ai_connector  
**Resolution:** 1024 × 1024, square.  
**Generation cost:** 0 credits (Free plan daily image use).

## Intended use
Wet coastal basalt ground / rock material source for Chapter 01. The image brief specifies dark charcoal volcanic stone, subtle salt-weathering and pale grit, flat top-down diffuse source.

## Handoff result
- Magnific image generation completed successfully.
- Patina extraction was attempted for base color, normal, roughness, metalness and height, but the operation failed.
- No PBR maps were returned. This asset must not be treated as a complete PBR set.
- Unity import has not been performed.
- Seam continuity, tiling, texel scale, normal response, roughness range and Android shader performance remain unverified.

## Acceptance gates
1. Obtain a supported PBR extraction workflow and generate semantically correct maps.
2. Inspect seams and map channels; reject visible repeats, baked lighting and invalid normal orientation.
3. Create a Unity Material and texture importer settings in the Unity Editor.
4. Validate tiling and shader cost on the Chapter 01 greybox and target Android device.
5. Update the provenance manifest only when each gate is evidenced.

## Constraints
- Ajax is excluded from this asset batch.
- Keep this source quarantined as a reference until all acceptance gates pass.
- Do not use this image as a production material or claim it is seamless without a seam test.
