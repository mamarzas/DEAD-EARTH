#!/usr/bin/env python3
"""Acquire the pinned Quaternius Universal Animation Library (CC0) FBX into quarantine.

The downloaded archive is hash-pinned to the byte-identical upstream archive recorded
by WaviestSun/atelier-packs. Only the named Unity FBX and its licence/readme are staged.
No content is copied into Assets or made runtime-visible by this script.
"""
from __future__ import annotations

import hashlib
import json
import shutil
import tempfile
import urllib.request
import zipfile
from datetime import datetime, timezone
from pathlib import Path

ARCHIVE_URL = (
    "https://github.com/WaviestSun/atelier-packs/releases/download/"
    "characters-1/Universal-Animation-Library-Standard.zip"
)
ARCHIVE_SHA256 = "cc73fc4e495b82958207316596317a3f40b9fa38065bde1027937452da537724"
UPSTREAM_EVIDENCE_URL = "https://raw.githubusercontent.com/WaviestSun/atelier-packs/main/README.md"
EXPECTED_ARCHIVE_BYTES = 15_904_933
TARGET_ROOT = Path("AssetStaging/CharacterAnimations/Quaternius")
TARGET_FBX = TARGET_ROOT / "UAL1_Standard.fbx"
LICENSE_NAME = "LICENSE.txt"
README_NAME = "README.txt"
MANIFEST_NAME = "source-manifest.json"
FBX_MAGIC = b"Kaydara FBX Binary  \x00\x1a\x00"


def sha256_bytes(payload: bytes) -> str:
    return hashlib.sha256(payload).hexdigest()


def read_zip_member(archive: zipfile.ZipFile, suffix: str) -> bytes:
    matches = [
        item for item in archive.infolist()
        if not item.is_dir() and item.filename.replace("\\", "/").casefold().endswith(suffix.casefold())
    ]
    if len(matches) != 1:
        raise ValueError(f"Expected exactly one {suffix} member; found {[m.filename for m in matches]}")
    return archive.read(matches[0])


def main() -> None:
    TARGET_ROOT.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="dead-earth-quaternius-") as temp:
        archive_path = Path(temp) / "Universal-Animation-Library-Standard.zip"
        request = urllib.request.Request(
            ARCHIVE_URL,
            headers={"User-Agent": "DEAD-EARTH-Ajax-Animation-Intake/1.0"},
        )
        with urllib.request.urlopen(request, timeout=90) as response, archive_path.open("wb") as target:
            shutil.copyfileobj(response, target)

        archive_data = archive_path.read_bytes()
        archive_hash = sha256_bytes(archive_data)
        if len(archive_data) != EXPECTED_ARCHIVE_BYTES:
            raise ValueError(
                f"Archive byte count changed: expected {EXPECTED_ARCHIVE_BYTES}, got {len(archive_data)}"
            )
        if archive_hash != ARCHIVE_SHA256:
            raise ValueError(
                f"Archive SHA-256 mismatch: expected {ARCHIVE_SHA256}, got {archive_hash}"
            )

        with zipfile.ZipFile(archive_path) as archive:
            corrupt = archive.testzip()
            if corrupt:
                raise ValueError(f"ZIP CRC failure in {corrupt}")

            fbx = read_zip_member(archive, "Unity/UAL1_Standard.fbx")
            license_text = read_zip_member(archive, "License.txt").decode("utf-8-sig", errors="replace")
            readme_text = read_zip_member(archive, "README.txt").decode("utf-8-sig", errors="replace")

        if len(fbx) < 1_000_000 or not fbx.startswith(FBX_MAGIC):
            raise ValueError("UAL1 FBX is not the expected non-trivial binary FBX payload.")
        evidence_request = urllib.request.Request(
            UPSTREAM_EVIDENCE_URL,
            headers={"User-Agent": "DEAD-EARTH-Ajax-Animation-Intake/1.0"},
        )
        with urllib.request.urlopen(evidence_request, timeout=30) as response:
            upstream_evidence = response.read().decode("utf-8-sig", errors="replace")

        # The archive's original License.txt is preserved verbatim. The pack's
        # explicit CC0 grant and checksum are declared in the pinned mirror's
        # source README; validate both there rather than guessing from the
        # archive's short attribution/usage note.
        if "CC0 1.0" not in upstream_evidence or ARCHIVE_SHA256 not in upstream_evidence:
            raise ValueError("Pinned source README does not verify CC0 1.0 and the archive SHA-256.")
        if "Universal Animation Library" not in readme_text:
            raise ValueError("The archive README does not identify the expected animation library.")

        fbx_hash = sha256_bytes(fbx)
        TARGET_FBX.write_bytes(fbx)
        (TARGET_ROOT / LICENSE_NAME).write_text(license_text, encoding="utf-8", newline="\n")
        (TARGET_ROOT / README_NAME).write_text(readme_text, encoding="utf-8", newline="\n")

        (TARGET_ROOT / "UPSTREAM_README_EVIDENCE.md").write_text(
            upstream_evidence, encoding="utf-8", newline="\\n"
        )

        manifest = {
            "schema": "dead-earth.ajax-animation-source.v1",
            "characterConsumer": "Ajax",
            "sourcePack": "Quaternius Universal Animation Library [Standard]",
            "sourceRepository": "https://github.com/WaviestSun/atelier-packs",
            "sourceRelease": "characters-1",
            "originalPublisher": "Quaternius",
            "originalSource": "https://quaternius.itch.io/universal-animation-library",
            "license": "CC0-1.0",
            "licenseEvidence": [
                str(TARGET_ROOT / LICENSE_NAME),
                str(TARGET_ROOT / "UPSTREAM_README_EVIDENCE.md"),
            ],
            "archiveUrl": ARCHIVE_URL,
            "archiveSha256": archive_hash,
            "archiveBytes": len(archive_data),
            "asset": str(TARGET_FBX),
            "assetSha256": fbx_hash,
            "assetBytes": len(fbx),
            "expectedAnimationTracks": 43,
            "rootMotionVariant": False,
            "status": "STAGED_QUARANTINED_NOT_IMPORTED_NOT_RUNTIME",
            "restrictions": [
                "Use the FBX only as an animation source; never use its mannequin mesh as Ajax.",
                "Import with Unity Humanoid Create From This Model, then retarget to the approved Ajax Humanoid Avatar.",
                "Do not replace, remesh, retopologize, decimate or modify Ajax source geometry or appearance.",
                "Do not promote the controller until animation, weapon alignment, visual and Android QA pass."
            ],
            "acquiredAtUtc": datetime.now(timezone.utc).isoformat(),
        }
        (TARGET_ROOT / MANIFEST_NAME).write_text(
            json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
        )

        print(json.dumps({
            "status": manifest["status"],
            "asset": manifest["asset"],
            "assetBytes": manifest["assetBytes"],
            "assetSha256": manifest["assetSha256"],
            "archiveSha256": manifest["archiveSha256"],
            "license": manifest["license"],
            "expectedAnimationTracks": manifest["expectedAnimationTracks"],
        }, indent=2))


if __name__ == "__main__":
    main()
