#!/usr/bin/env python3
"""Download the pinned Red Bay Tevy GLB LOD payloads and verify publisher bytes."""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REGISTRY = ROOT / "Documentation/Production/REDBAY_CC0_CANDIDATES_2026-12-30.json"
REPORT = ROOT / "Documentation/Reports/REDBAY_CC0_SOURCE_INGEST_2026-12-30.md"
USER_AGENT = "DEAD-EARTH-RedBay-CC0-Asset-Ingest/1.0 (GitHub Actions)"
CHUNK = 1024 * 1024

def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(CHUNK), b""):
            digest.update(chunk)
    return digest.hexdigest()

def download_verified(url: str, target: Path, expected_bytes: int, expected_sha: str) -> dict:
    if not url.startswith("https://tevy.dev/"):
        raise ValueError(f"Refusing unpinned publisher host: {url}")
    target.parent.mkdir(parents=True, exist_ok=True)
    if target.is_file() and target.stat().st_size == expected_bytes and sha256(target) == expected_sha:
        return {"path": target.relative_to(ROOT).as_posix(), "bytes": expected_bytes,
                "sha256": expected_sha, "state": "REUSED_VERIFIED"}
    last_error = None
    for attempt in range(1, 5):
        partial = target.with_suffix(target.suffix + ".part")
        try:
            request = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
            with urllib.request.urlopen(request, timeout=90) as response, partial.open("wb") as stream:
                final_url = response.geturl()
                if not final_url.startswith("https://"):
                    raise ValueError(f"TLS downgrade/redirect rejected: {final_url}")
                total = 0
                while True:
                    data = response.read(CHUNK)
                    if not data:
                        break
                    total += len(data)
                    if total > expected_bytes:
                        raise ValueError(f"Publisher payload exceeded pinned size for {url}")
                    stream.write(data)
                stream.flush()
                os.fsync(stream.fileno())
            if total != expected_bytes:
                raise ValueError(f"Byte length mismatch for {url}: {total} != {expected_bytes}")
            actual_sha = sha256(partial)
            if actual_sha != expected_sha:
                raise ValueError(f"SHA-256 mismatch for {url}: {actual_sha} != {expected_sha}")
            partial.replace(target)
            return {"path": target.relative_to(ROOT).as_posix(), "bytes": expected_bytes,
                    "sha256": actual_sha, "state": "DOWNLOADED_VERIFIED"}
        except (OSError, urllib.error.URLError, TimeoutError, ValueError) as error:
            last_error = error
            try:
                partial.unlink(missing_ok=True)
            except OSError:
                pass
            if attempt < 4:
                time.sleep(2 ** attempt)
    raise RuntimeError(f"Failed after four verified download attempts: {url}: {last_error}")

def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--download", action="store_true", help="Download and verify the pinned GLB files.")
    args = parser.parse_args()
    if not args.download:
        parser.error("Pass --download to make the explicit source download.")
    payload = json.loads(REGISTRY.read_text(encoding="utf-8"))
    assets = payload.get("assets", [])
    total_bytes = 0
    file_count = 0
    lines = [
        "# Red Bay CC0 source payload ingest",
        "",
        f"Verification time: {datetime.now(timezone.utc).isoformat()}",
        "",
        "| Candidate | LOD | Bytes | SHA-256 | Repository path |",
        "|---|---:|---:|---|---|"
    ]
    for asset in assets:
        if asset.get("format") != "GLB":
            continue
        if asset.get("license", {}).get("spdx") != "CC0-1.0":
            raise ValueError(f"Refusing non-CC0 model candidate: {asset.get('id')}")
        target_root = str(asset.get("integrationTarget", ""))
        if not target_root.startswith("Assets/ArtSource/RedBay/CC0/") or ".." in Path(target_root).parts:
            raise ValueError(f"Unsafe integrationTarget: {target_root}")
        files = asset.get("sourceIntegrity", {}).get("downloadFiles", [])
        lods = asset.get("lods", [])
        if len(files) != 3 or len(lods) != 3:
            raise ValueError(f"Expected three pinned LOD files for {asset.get('id')}")
        verified = []
        for source in files:
            lod = int(source["lod"])
            expected = next((x for x in lods if int(x["level"]) == lod), None)
            if expected is None:
                raise ValueError(f"LOD source does not map to expected inventory for {asset['id']}")
            size = int(source["bytes"])
            digest = str(source["sha256"])
            if size != int(expected["bytes"]) or digest != str(expected["sha256"]):
                raise ValueError(f"Publisher integrity record mismatch before download: {asset['id']} LOD{lod}")
            path = ROOT / target_root / f"LOD{lod}.glb"
            result = download_verified(str(source["url"]), path, size, digest)
            verified.append(result)
            total_bytes += size
            file_count += 1
            lines.append(f"| {asset['name']} | {lod} | {size:,} | `{digest}` | `{result['path']}` |")
        asset["status"] = "DOWNLOADED_SHA256_VERIFIED"
        asset["downloaded"] = True
        asset["imported"] = False
        asset["runtimePromotionAllowed"] = False
        asset["downloadedFiles"] = verified
    payload["sourceIngest"] = {
        "completedAtUtc": datetime.now(timezone.utc).isoformat(),
        "method": "pinned HTTPS publisher URLs; exact byte-length and SHA-256 verification before placement",
        "fileCount": file_count,
        "totalBytes": total_bytes,
        "unityImported": False,
        "runtimePromotionAllowed": False
    }
    REGISTRY.write_text(json.dumps(payload, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    lines += [
        "",
        f"- Verified model files: **{file_count}**",
        f"- Verified bytes: **{total_bytes:,}**",
        "- Rights: each source model is recorded as CC0-1.0 in the candidate registry.",
        "- These files are source payloads only. Unity import, metadata, generated prefabs and runtime promotion are separate Editor gates.",
        ""
    ]
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text("\n".join(lines), encoding="utf-8")
    print(f"PASS: {file_count} GLB LOD files verified ({total_bytes:,} bytes).")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
