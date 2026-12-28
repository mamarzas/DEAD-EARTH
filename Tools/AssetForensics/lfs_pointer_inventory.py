#!/usr/bin/env python3
"""Inventory Git LFS pointer files and enforce the non-runtime quarantine boundary.

The root Unity project must remain buildable without externally sourced intake
packages. The only permitted pointer location is AssetStaging/SourceAssets.
This tool never hydrates, modifies, deletes, or fabricates asset payloads.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path
from typing import Any

VERSION = "version https://git-lfs.github.com/spec/v1"
OID_RE = re.compile(r"^oid sha256:([0-9a-f]{64})$")
SIZE_RE = re.compile(r"^size ([0-9]+)$")
DEFAULT_ALLOWED_PREFIX = "AssetStaging/SourceAssets/"


def parse_pointer(data: bytes) -> dict[str, Any] | None:
    """Return pointer metadata, None for non-pointer content, or raise on malformed pointers."""
    try:
        text = data.decode("ascii")
    except UnicodeDecodeError:
        return None
    lines = text.splitlines()
    if not lines or lines[0] != VERSION:
        return None
    oid_lines = [line for line in lines[1:] if line.startswith("oid ")]
    size_lines = [line for line in lines[1:] if line.startswith("size ")]
    if len(oid_lines) != 1 or len(size_lines) != 1:
        raise ValueError("pointer must contain exactly one oid and one size field")
    oid_match = OID_RE.fullmatch(oid_lines[0])
    size_match = SIZE_RE.fullmatch(size_lines[0])
    if not oid_match or not size_match:
        raise ValueError("pointer oid or size field is malformed")
    return {"oid_sha256": oid_match.group(1), "size_bytes": int(size_match.group(1))}


def collect_inventory(
    root: Path,
    allowed_prefix: str = DEFAULT_ALLOWED_PREFIX,
    require_hydrated: bool = False,
) -> dict[str, Any]:
    root = root.resolve()
    errors: list[str] = []
    pointers: list[dict[str, Any]] = []
    scanned_files = 0
    prefix = allowed_prefix.replace("\\", "/").lstrip("/")
    if not prefix.endswith("/"):
        prefix += "/"
    if not root.is_dir():
        return {
            "root": str(root), "scanned_files": 0, "pointer_count": 0,
            "pointers": [], "errors": [f"repository root does not exist: {root}"],
        }

    for path in sorted(root.rglob("*")):
        if not path.is_file() or ".git" in path.relative_to(root).parts:
            continue
        scanned_files += 1
        try:
            head = path.open("rb").read(512)
        except OSError as exc:
            errors.append(f"{path.relative_to(root).as_posix()}: unreadable ({exc})")
            continue
        if not head.startswith(VERSION.encode("ascii")):
            continue
        rel = path.relative_to(root).as_posix()
        try:
            metadata = parse_pointer(path.read_bytes())
        except (OSError, ValueError) as exc:
            errors.append(f"{rel}: malformed LFS pointer ({exc})")
            continue
        if metadata is None:
            errors.append(f"{rel}: pointer signature found but content is not parseable")
            continue
        in_quarantine = rel.startswith(prefix)
        record = {"path": rel, **metadata, "location": "quarantine" if in_quarantine else "runtime_or_unapproved"}
        pointers.append(record)
        if not in_quarantine:
            errors.append(f"{rel}: LFS pointer is outside the permitted quarantine {prefix}")
        if require_hydrated and in_quarantine:
            errors.append(f"{rel}: source package is still an LFS pointer, not a hydrated payload")

    return {
        "root": str(root),
        "allowed_prefix": prefix,
        "scanned_files": scanned_files,
        "pointer_count": len(pointers),
        "quarantined_pointer_count": sum(p["location"] == "quarantine" for p in pointers),
        "pointers": pointers,
        "errors": errors,
        "status": "blocked" if errors else ("quarantined_only" if pointers else "hydrated_or_no_lfs"),
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--allowed-prefix", default=DEFAULT_ALLOWED_PREFIX)
    parser.add_argument("--require-hydrated", action="store_true")
    parser.add_argument("--json-out", type=Path)
    args = parser.parse_args()

    result = collect_inventory(args.root, args.allowed_prefix, args.require_hydrated)
    rendered = json.dumps(result, indent=2, ensure_ascii=False) + "\n"
    if args.json_out:
        args.json_out.parent.mkdir(parents=True, exist_ok=True)
        args.json_out.write_text(rendered, encoding="utf-8")
    print(rendered, end="")
    if result["errors"]:
        return 1
    print(
        f"LFS inventory passed: {result['pointer_count']} pointer(s); "
        f"{result['quarantined_pointer_count']} remain in non-runtime quarantine."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
