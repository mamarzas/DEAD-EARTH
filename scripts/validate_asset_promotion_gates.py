#!/usr/bin/env python3
"""Fail-closed validation for quarantined DEAD-EARTH external asset intake.

The normal Unity CI checkout intentionally leaves AssetStaging/SourceAssets as
Git LFS pointer files. This validator compares pointer OIDs/sizes to the
intake manifest and SHA256SUMS; the forensic workflow separately verifies
hydrated payload bytes and archive contents.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MANIFEST_PATH = ROOT / "Documentation/Production/ASSET_INTAKE_29_SKETCHFAB_2026-12-27.json"
SUMS_PATH = ROOT / "AssetStaging/SHA256SUMS.txt"
SOURCE_ROOT = ROOT / "AssetStaging/SourceAssets"
EXPECTED_BYTES = 1_642_106_429
REQUIRED_GATES = (
    "provenanceAndLicense",
    "visualDccReview",
    "technicalValidation",
    "unityImportAndOptimization",
    "unityMetadata",
    "runtimeIntegration",
    "unityAndAndroidValidation",
)

class PromotionGateError(RuntimeError):
    pass

def load_checksums() -> dict[str, str]:
    if not SUMS_PATH.is_file():
        raise PromotionGateError(f"Missing SHA-256 manifest: {SUMS_PATH}")
    result: dict[str, str] = {}
    for line_no, line in enumerate(SUMS_PATH.read_text(encoding="utf-8").splitlines(), 1):
        if not line.strip():
            continue
        match = re.fullmatch(r"([0-9a-f]{64})  SourceAssets/(.+)", line.strip())
        if not match:
            raise PromotionGateError(f"Malformed SHA256SUMS line {line_no}: {line}")
        digest, filename = match.groups()
        if filename in result:
            raise PromotionGateError(f"Duplicate checksum record: {filename}")
        result[filename] = digest
    return result

def validate() -> list[str]:
    manifest = json.loads(MANIFEST_PATH.read_text(encoding="utf-8"))
    assets = manifest.get("assets", [])
    if len(assets) != 29:
        raise PromotionGateError(f"Expected 29 source packages, found {len(assets)}")
    if manifest.get("sourcePath") != "AssetStaging/SourceAssets/":
        raise PromotionGateError("Manifest sourcePath does not point at canonical quarantine")
    if manifest.get("transferStatus") != "DESTINATION_LFS_TRANSFER_VERIFIED; 29_OF_29_OBJECTS_HYDRATE_AND_SHA256_MATCH":
        raise PromotionGateError("Destination LFS transfer is not marked verified")
    audit = manifest.get("forensicAudit", {})
    if not (audit.get("conclusion") == "success" and
            audit.get("modelPreviewsRendered") == 29 and
            audit.get("modelPreviewFailures") == 0):
        raise PromotionGateError("Final forensic run #4 evidence is missing or incomplete")
    transfer = manifest.get("destinationLfsVerification", {})
    if not (transfer.get("objectsHydrated") == 29 and transfer.get("sha256Pass") == 29 and
            transfer.get("sha256Fail") == 0 and transfer.get("sha256Missing") == 0):
        raise PromotionGateError("29/29 destination LFS checksum evidence is required")

    checksums = load_checksums()
    names = [item.get("file") for item in assets]
    if len(set(names)) != 29:
        raise PromotionGateError("Source package names are not unique")
    if set(names) != set(checksums):
        raise PromotionGateError("Package list and SHA256SUMS records differ")
    total_bytes = sum(int(item.get("bytes", -1)) for item in assets)
    if total_bytes != EXPECTED_BYTES:
        raise PromotionGateError(f"Expected {EXPECTED_BYTES} bytes, found {total_bytes}")

    for item in assets:
        name = item["file"]
        if item.get("sha256") != checksums[name]:
            raise PromotionGateError(f"Manifest/SHA256SUMS mismatch: {name}")
        if not re.fullmatch(r"[0-9a-f]{64}", item["sha256"]):
            raise PromotionGateError(f"Malformed SHA-256: {name}")
        if item.get("promotionBlocked") is not True:
            raise PromotionGateError(f"External package must remain blocked: {name}")
        if item.get("recommendedDisposition", "").startswith("APPROVED"):
            raise PromotionGateError(f"Quarantined package was incorrectly approved: {name}")
        gates = item.get("productionGates", {})
        missing = [key for key in REQUIRED_GATES if key not in gates]
        if missing:
            raise PromotionGateError(f"Missing production gates for {name}: {missing}")
        for key in REQUIRED_GATES:
            gate = gates[key]
            if not isinstance(gate, dict) or not gate.get("status") or not gate.get("evidence"):
                raise PromotionGateError(f"Incomplete {key} evidence record: {name}")
        expected_states = {
            "unityImportAndOptimization": "NOT_IMPORTED_IN_UNITY",
            "unityMetadata": "NOT_GENERATED_BY_UNITY",
            "runtimeIntegration": "QUARANTINED_NOT_INTEGRATED",
            "unityAndAndroidValidation": "NOT_TESTED",
        }
        for key, expected in expected_states.items():
            if gates[key]["status"] != expected:
                raise PromotionGateError(f"Unexpected {key} state for {name}: {gates[key]['status']}")

    # Standard Unity CI intentionally uses lfs:false for quarantined packages.
    for item in assets:
        path = SOURCE_ROOT / item["file"]
        if not path.is_file():
            raise PromotionGateError(f"Missing quarantined LFS entry: {item['file']}")
        content = path.read_text(encoding="utf-8")
        match = re.fullmatch(
            r"version https://git-lfs\.github\.com/spec/v1\n"
            r"oid sha256:([0-9a-f]{64})\nsize ([0-9]+)\n?",
            content,
        )
        if not match:
            raise PromotionGateError(
                f"Expected an LFS pointer for {item['file']}; source packages must stay quarantined in normal CI"
            )
        oid, size = match.groups()
        if oid != item["sha256"] or int(size) != int(item["bytes"]):
            raise PromotionGateError(f"LFS pointer OID/size mismatch: {item['file']}")

    return [
        "PASS: 29 unique package records; 1,642,106,429 source bytes accounted for.",
        "PASS: SHA256SUMS, intake manifest and all 29 quarantined LFS pointer OIDs/sizes agree.",
        "PASS: forensic run #4 records 29/29 diagnostic previews and successful extraction/checksum gates.",
        "PASS: all 29 assets have seven explicit production-gate records and remain blocked from runtime.",
        "LIMIT: pointer identity is checked here; hydrated bytes were verified by forensic workflow #52431329154.",
        "LIMIT: no package has been Unity-imported, GUID-generated, runtime-integrated or Android-verified.",
    ]

def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--verify-lfs-pointers", action="store_true",
                        help="Require quarantined SourceAssets to remain LFS pointers in standard CI.")
    args = parser.parse_args()
    try:
        if not args.verify_lfs_pointers:
            raise PromotionGateError("Use --verify-lfs-pointers in the standard Unity CI checkout.")
        for line in validate():
            print(line)
    except (OSError, ValueError, KeyError, TypeError, PromotionGateError) as exc:
        print(f"ASSET PROMOTION GATE FAIL: {exc}", file=sys.stderr)
        return 1
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
