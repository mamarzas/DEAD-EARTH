#!/usr/bin/env python3
"""Acquire immutable, license-cleared GLB candidates into DEAD-EARTH quarantine.

Never writes under Assets/ and never grants runtime approval. Downloads are
pinned to upstream commit SHAs and verified against Git blob SHA-1, SHA-256,
GLB structure and metrics captured in the source catalog.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import re
import tempfile
import urllib.parse
import urllib.request
from pathlib import Path, PurePosixPath
from typing import Any

from validate_rig_source_catalog import inspect_glb

MAX_BYTES = 32 * 1024 * 1024
HEX40 = re.compile(r"^[0-9a-f]{40}$")
METRIC_MAP = {
    "bytes": "bytes", "vertices": "vertexCount", "triangles": "triangleCount",
    "skinJointCount": "maxSkinJointCount", "skinnedPrimitiveCount": "skinnedPrimitiveCount",
    "animationCount": "animationCount", "materialCount": "materialCount",
    "imageCount": "imageCount", "textureCount": "textureCount",
}


class AcquisitionError(RuntimeError):
    pass


def git_blob_sha(data: bytes) -> str:
    return hashlib.sha1(f"blob {len(data)}\0".encode("ascii") + data).hexdigest()


def safe_source_path(value: Any) -> str:
    if not isinstance(value, str) or not value or "\\" in value:
        raise AcquisitionError("unsafe or empty sourcePath")
    path = PurePosixPath(value)
    if path.is_absolute() or any(part in {"", ".", ".."} for part in path.parts) or path.suffix.lower() != ".glb":
        raise AcquisitionError(f"sourcePath must be a safe relative .glb path: {value}")
    return path.as_posix()


def download(url: str) -> bytes:
    request = urllib.request.Request(url, headers={"User-Agent":"DEAD-EARTH-Rig-Harvest/1.0"})
    with urllib.request.urlopen(request, timeout=45) as response:
        if urllib.parse.urlparse(response.geturl()).hostname != "raw.githubusercontent.com":
            raise AcquisitionError("download redirected outside raw.githubusercontent.com")
        length = response.headers.get("Content-Length")
        if length and int(length) > MAX_BYTES:
            raise AcquisitionError("download exceeds the 32 MiB safety limit")
        data = response.read(MAX_BYTES + 1)
    if len(data) > MAX_BYTES:
        raise AcquisitionError("download exceeds the 32 MiB safety limit")
    return data


def acquire(catalog: dict[str, Any], out_dir: Path, *, include_rejected: bool = False) -> dict[str, Any]:
    source_map = {s["id"]: s for s in catalog.get("sources", [])}
    acquired: list[dict[str, Any]] = []
    skipped: list[dict[str, str]] = []
    for model in catalog.get("binaryAudits", []):
        rigged = model.get("rigged") is True
        if not rigged and not include_rejected:
            skipped.append({"id":str(model.get("id","unknown")),"reason":"skinless_or_non-rigged_negative_control"})
            continue
        source_id = model.get("sourceId")
        if not isinstance(source_id,str) or not re.fullmatch(r"[A-Za-z0-9._-]+",source_id) or source_id in {".",".."}:
            raise AcquisitionError(f"{model.get('id')}: unsafe sourceId")
        source = source_map.get(source_id)
        if source is None:
            raise AcquisitionError(f"{model.get('id')}: sourceId not found in catalog")
        license_info = source.get("assetLicense", {})
        if license_info.get("redistributionAllowed") is not True:
            raise AcquisitionError(f"{model.get('id')}: redistribution is not explicitly permitted")
        repository = source.get("repository", {})
        owner_repo, commit = repository.get("fullName"), repository.get("commit")
        if not isinstance(owner_repo,str) or not re.fullmatch(r"[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+",owner_repo):
            raise AcquisitionError(f"{model.get('id')}: invalid repository name")
        if not isinstance(commit,str) or not HEX40.fullmatch(commit):
            raise AcquisitionError(f"{model.get('id')}: repository commit is not pinned")
        source_path = safe_source_path(model.get("sourcePath"))
        expected_git_sha = model.get("sourceBlobSha")
        if not isinstance(expected_git_sha,str) or not HEX40.fullmatch(expected_git_sha):
            raise AcquisitionError(f"{model.get('id')}: invalid expected Git blob SHA")
        encoded = urllib.parse.quote(source_path, safe="/")
        url = f"https://raw.githubusercontent.com/{owner_repo}/{commit}/{encoded}"
        data = download(url)
        actual_git_sha = git_blob_sha(data)
        if actual_git_sha != expected_git_sha:
            raise AcquisitionError(f"{model.get('id')}: Git blob SHA mismatch: expected {expected_git_sha}, got {actual_git_sha}")

        relative = Path(source_id) / Path(source_path).name
        if relative.is_absolute() or ".." in relative.parts:
            raise AcquisitionError(f"{model.get('id')}: output escaped the quarantine folder")
        destination = out_dir / relative
        destination.parent.mkdir(parents=True, exist_ok=True)
        reused = False
        if destination.exists():
            existing = destination.read_bytes()
            if git_blob_sha(existing) != expected_git_sha:
                raise AcquisitionError(f"refusing to overwrite changed file: {destination}")
            data, reused = existing, True

        with tempfile.NamedTemporaryFile(prefix=".rig-source-", suffix=".glb", dir=destination.parent, delete=False) as handle:
            temp = Path(handle.name)
            handle.write(data)
        try:
            report = inspect_glb(temp, max_bones=100, max_triangles=100000, max_materials=64)
            for key, actual_key in METRIC_MAP.items():
                expected = model.get("metrics", {}).get(key)
                if expected is not None and expected != report.get(actual_key):
                    raise AcquisitionError(f"{model['id']}: {key} mismatch: catalog={expected}, downloaded={report.get(actual_key)}")
            if report["meetsStaticRigGate"] != rigged:
                raise AcquisitionError(f"{model['id']}: catalog rigged flag disagrees with GLB skin/weight structure")
            if not destination.exists():
                os.replace(temp, destination)
        finally:
            if temp.exists():
                temp.unlink()

        acquired.append({
            "id":model["id"],"sourceId":source_id,"repository":owner_repo,"commit":commit,
            "sourcePath":source_path,"sourceUrl":url,"sourceBlobSha":expected_git_sha,
            "sha256":hashlib.sha256(data).hexdigest(),"quarantinePath":relative.as_posix(),
            "rigged":rigged,"classification":model.get("classification","unclassified"),
            "metrics":report,"assetLicense":license_info,"productionApproval":False,
            "status":"quarantined_candidate_not_runtime_approved","reusedExistingFile":reused,
        })

    if not acquired:
        raise AcquisitionError("no eligible model binaries were acquired")
    manifest = {
        "schemaVersion":1,"manifestId":"dead-earth-character-rig-source-acquisition-v1",
        "projectBaseline":catalog.get("projectBaseline",{}),"catalogId":catalog.get("catalogId"),
        "acquiredCount":len(acquired),"riggedCandidateCount":sum(1 for x in acquired if x["rigged"]),
        "nonRiggedInspectionCount":sum(1 for x in acquired if not x["rigged"]),
        "productionApprovedCount":0,"skipped":skipped,"assets":acquired,
        "warning":"Quarantine only. Static GLB skin/weight structure is not Unity Humanoid, deformation, animation quality, visual, legal release, PlayMode or Android approval.",
    }
    out_dir.mkdir(parents=True,exist_ok=True)
    (out_dir / "ACQUIRED-MANIFEST.v1.json").write_text(json.dumps(manifest,indent=2,ensure_ascii=False)+"\n",encoding="utf-8")
    return manifest


def main() -> int:
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--catalog",type=Path,default=Path(__file__).with_name("rig-source-catalog.v1.json"))
    parser.add_argument("--out",type=Path,required=True)
    parser.add_argument("--include-rejected",action="store_true",help="also retain the skinless negative-control GLB")
    args=parser.parse_args()
    catalog=json.loads(args.catalog.read_text(encoding="utf-8"))
    try:
        result=acquire(catalog,args.out,include_rejected=args.include_rejected)
    except (OSError,ValueError,AcquisitionError) as exc:
        parser.error(str(exc))
    print(json.dumps({k:result[k] for k in ("acquiredCount","riggedCandidateCount","nonRiggedInspectionCount","productionApprovedCount","skipped")},indent=2))
    print(f"Quarantine manifest: {args.out / 'ACQUIRED-MANIFEST.v1.json'}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
