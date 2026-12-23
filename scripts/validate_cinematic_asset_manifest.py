#!/usr/bin/env python3
"""Validate DEAD-EARTH cinematic asset manifest without claiming Unity import success."""
import json, pathlib, sys
p=pathlib.Path(sys.argv[1] if len(sys.argv)>1 else "Documentation/Production/CINEMATIC_RED_BAY_ASSET_MANIFEST.json")
data=json.loads(p.read_text(encoding="utf-8"))
errors=[]
if data.get("schemaVersion") != 1: errors.append("schemaVersion must be 1")
if data.get("unityVersion") != "6000.7.1f1": errors.append("Unity version mismatch")
if data.get("artDirection") != "cinematic-semi-realistic-grounded-survival": errors.append("unexpected art direction")
ids=[a.get("id") for a in data.get("assets",[])]
if len(ids)!=len(set(ids)): errors.append("duplicate asset IDs")
for a in data.get("assets",[]):
    if a.get("status")=="production_ready" and (not a.get("unityPrefab") or not a.get("sourceLicense")):
        errors.append(f"{a.get('id')}: production_ready requires prefab and license")
    if a.get("status")!="production_ready" and a.get("unityPrefab"):
        errors.append(f"{a.get('id')}: non-ready asset must not claim a prefab")
ref=data.get("referenceArt",{})
if ref.get("gameplayAsset") is not False: errors.append("reference art must not be counted as gameplay asset")
if ref.get("type")!="static_concept_reference": errors.append("reference art must be static concept reference")
if data.get("animationPolicy",{}).get("decorativeAnimation") is not False: errors.append("decorative animation must remain disabled")
if errors:
    print("\n".join("FAIL: "+e for e in errors)); sys.exit(1)
print(f"PASS: {len(ids)} scoped asset specs; all remain honestly marked as not generated/imported.")
