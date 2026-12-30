#!/usr/bin/env python3
"""Validate the canonical DEAD-EARTH Assembly graph and system ownership map.

This is a repository-level architecture contract. It intentionally does not
replace Unity's semantic compiler, Editor assembly resolution, or runtime tests.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path
from typing import Any

CONTRACT_RELATIVE = Path("Documentation/Architecture/OWNERSHIP_CONTRACT.json")
REQUIRED_ASSEMBLY_NAMES = frozenset({
    "DeadEarth.Runtime",
    "DeadEarth.Editor",
    "DeadEarth.EditTests",
    "DeadEarth.PlayTests",
})
REQUIRED_SYSTEM_IDS = frozenset({
    "application-flow",
    "settings-and-settings-persistence",
    "input-routing",
    "player-root-motion",
    "actor-action-routing",
    "actor-embodiment",
    "weapon-combat",
    "enemy-tactical-ai",
    "campaign-progression",
    "save-persistence",
    "world-consequences",
    "chapter01-world-streaming",
    "audio-routing-and-pooling",
})


def _read_json(path: Path, label: str, errors: list[str]) -> dict[str, Any] | None:
    if not path.is_file():
        errors.append(f"{label}: required file is missing: {path.as_posix()}")
        return None
    try:
        payload = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, UnicodeError, json.JSONDecodeError) as exc:
        errors.append(f"{label}: could not read valid JSON ({exc})")
        return None
    if not isinstance(payload, dict):
        errors.append(f"{label}: JSON root must be an object")
        return None
    return payload


def _as_string_list(value: Any, label: str, errors: list[str]) -> list[str]:
    if value is None:
        return []
    if not isinstance(value, list) or any(not isinstance(item, str) or not item for item in value):
        errors.append(f"{label}: expected an array of non-empty strings")
        return []
    return value


def _strip_comments(source: str) -> str:
    """Remove comments before declaration matching; strings are not declaration lines."""
    source = re.sub(r"/\*.*?\*/", "", source, flags=re.DOTALL)
    return re.sub(r"^\s*//.*?$", "", source, flags=re.MULTILINE)


def _class_declarations(source: str, class_name: str) -> int:
    declaration = re.compile(
        rf"^\s*(?:(?:public|internal|protected|private|static|abstract|sealed|partial|new|unsafe)\s+)*"
        rf"class\s+{re.escape(class_name)}\b",
        re.MULTILINE,
    )
    return len(declaration.findall(_strip_comments(source)))


def _declared_namespaces(source: str) -> set[str]:
    return set(re.findall(
        r"^\s*namespace\s+([A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z_][A-Za-z0-9_]*)*)",
        _strip_comments(source),
        flags=re.MULTILINE,
    ))


def _safe_repo_path(root: Path, relative: str, label: str, errors: list[str]) -> Path | None:
    if not isinstance(relative, str) or not relative.strip():
        errors.append(f"{label}: path must be a non-empty repository-relative string")
        return None
    candidate = (root / relative).resolve()
    root_resolved = root.resolve()
    try:
        candidate.relative_to(root_resolved)
    except ValueError:
        errors.append(f"{label}: path escapes the repository root: {relative}")
        return None
    return candidate


def _validate_assemblies(root: Path, contract: dict[str, Any], errors: list[str]) -> None:
    assemblies = contract.get("assemblies")
    if not isinstance(assemblies, list) or not assemblies:
        errors.append("contract: 'assemblies' must be a non-empty array")
        return

    contract_names = {
        entry.get("name") for entry in assemblies
        if isinstance(entry, dict) and isinstance(entry.get("name"), str)
    }
    for missing in sorted(REQUIRED_ASSEMBLY_NAMES - contract_names):
        errors.append(f"contract: missing required assembly contract '{missing}'")

    declared_names: dict[str, str] = {}
    for index, entry in enumerate(assemblies):
        label = f"assembly[{index}]"
        if not isinstance(entry, dict):
            errors.append(f"{label}: entry must be an object")
            continue
        name = entry.get("name")
        if not isinstance(name, str) or not name:
            errors.append(f"{label}: 'name' must be a non-empty string")
            continue
        if name in declared_names:
            errors.append(f"assembly name '{name}' is declared more than once in the contract")
        else:
            declared_names[name] = str(entry.get("path", ""))

        path = _safe_repo_path(root, entry.get("path"), f"{label} '{name}'", errors)
        if path is None:
            continue
        actual = _read_json(path, f"assembly '{name}'", errors)
        if actual is None:
            continue
        if actual.get("name") != name:
            errors.append(
                f"assembly '{name}': asmdef name mismatch; file declares {actual.get('name')!r}"
            )

        references = _as_string_list(actual.get("references", []), f"assembly '{name}'.references", errors)
        required = _as_string_list(entry.get("requiredReferences", []), f"contract assembly '{name}'.requiredReferences", errors)
        forbidden = _as_string_list(entry.get("forbiddenReferences", []), f"contract assembly '{name}'.forbiddenReferences", errors)
        allowed = _as_string_list(entry.get("allowedReferences", []), f"contract assembly '{name}'.allowedReferences", errors)
        if not set(required).issubset(set(allowed)):
            errors.append(f"contract assembly '{name}': required references must be included in allowedReferences")
        unreviewed = sorted(set(references) - set(allowed))
        if unreviewed:
            errors.append(f"assembly '{name}': unreviewed reference(s) not present in the architecture allowlist: {', '.join(unreviewed)}")
        missing = sorted(set(required) - set(references))
        if missing:
            errors.append(f"assembly '{name}': missing required reference(s): {', '.join(missing)}")
        illegal = sorted(set(forbidden).intersection(references))
        if illegal:
            errors.append(f"assembly '{name}': forbidden reference(s): {', '.join(illegal)}")

        expected_platforms = _as_string_list(
            entry.get("requiredIncludePlatforms", []),
            f"contract assembly '{name}'.requiredIncludePlatforms", errors,
        )
        actual_platforms = _as_string_list(
            actual.get("includePlatforms", []), f"assembly '{name}'.includePlatforms", errors,
        )
        if actual_platforms != expected_platforms:
            errors.append(
                f"assembly '{name}': includePlatforms must be exactly {expected_platforms!r}; "
                f"found {actual_platforms!r}"
            )

        expected_optional = _as_string_list(
            entry.get("requiredOptionalUnityReferences", []),
            f"contract assembly '{name}'.requiredOptionalUnityReferences", errors,
        )
        actual_optional = _as_string_list(
            actual.get("optionalUnityReferences", []),
            f"assembly '{name}'.optionalUnityReferences", errors,
        )
        missing_optional = sorted(set(expected_optional) - set(actual_optional))
        if missing_optional:
            errors.append(
                f"assembly '{name}': missing optional Unity reference(s): {', '.join(missing_optional)}"
            )

        expected_auto = entry.get("autoReferenced")
        if not isinstance(expected_auto, bool):
            errors.append(f"contract assembly '{name}': autoReferenced must be boolean")
        elif actual.get("autoReferenced", True) is not expected_auto:
            errors.append(
                f"assembly '{name}': autoReferenced must be {expected_auto}; "
                f"found {actual.get('autoReferenced', True)}"
            )

    # No two tracked asmdef files may publish the same assembly name.
    project_asmdefs = sorted((root / "Assets").rglob("*.asmdef"))
    actual_names: dict[str, list[str]] = {}
    for path in project_asmdefs:
        data = _read_json(path, "project asmdef", errors)
        if not data:
            continue
        name = data.get("name")
        if isinstance(name, str) and name:
            actual_names.setdefault(name, []).append(path.relative_to(root).as_posix())
    for name, paths in sorted(actual_names.items()):
        if len(paths) > 1:
            errors.append(f"assembly name '{name}' is duplicated by: {', '.join(paths)}")


def _validate_system_owners(root: Path, contract: dict[str, Any], errors: list[str]) -> None:
    systems = contract.get("systems")
    if not isinstance(systems, list) or not systems:
        errors.append("contract: 'systems' must be a non-empty array")
        return

    assets_root = root / "Assets"
    source_root = assets_root / "Scripts"
    sources = sorted(
        path for path in assets_root.rglob("*.cs")
        if not ({"test", "tests"} & {part.casefold() for part in path.relative_to(assets_root).parts})
    ) if assets_root.is_dir() else []
    contents: dict[Path, str] = {}
    for path in sources:
        try:
            contents[path] = path.read_text(encoding="utf-8")
        except (OSError, UnicodeError) as exc:
            errors.append(f"source scan: could not read {path.relative_to(root).as_posix()}: {exc}")

    seen_ids: set[str] = set()
    seen_owners: set[str] = set()
    for index, entry in enumerate(systems):
        label = f"system[{index}]"
        if not isinstance(entry, dict):
            errors.append(f"{label}: entry must be an object")
            continue
        system_id = entry.get("id")
        owner = entry.get("owner")
        if not isinstance(system_id, str) or not system_id:
            errors.append(f"{label}: 'id' must be a non-empty string")
            continue
        if system_id in seen_ids:
            errors.append(f"system id '{system_id}' is duplicated")
        seen_ids.add(system_id)
        if not isinstance(owner, str) or not owner:
            errors.append(f"system '{system_id}': 'owner' must be a fully qualified class name")
            continue
        if owner in seen_owners:
            errors.append(f"system owner '{owner}' is assigned to more than one domain")
        seen_owners.add(owner)

        class_name = owner.rsplit(".", 1)[-1]
        expected_namespace = owner.rsplit(".", 1)[0] if "." in owner else ""
        canonical = _safe_repo_path(root, entry.get("path"), f"system '{system_id}'", errors)
        if canonical is None:
            continue
        try:
            canonical.relative_to(source_root.resolve())
        except ValueError:
            errors.append(f"system '{system_id}': canonical owner must live under Assets/Scripts")
            continue

        declarations: list[tuple[Path, int, set[str]]] = []
        for path, source in contents.items():
            namespaces = _declared_namespaces(source)
            # Count the fully-qualified owner across all production assemblies,
            # including Editor tooling, but not unrelated types with the same
            # short name in another namespace or test-only fixtures.
            namespace_matches = expected_namespace in namespaces if expected_namespace else not namespaces
            if not namespace_matches:
                continue
            count = _class_declarations(source, class_name)
            if count:
                declarations.append((path, count, namespaces))
        total = sum(count for _, count, _ in declarations)
        if total != 1:
            locations = ", ".join(
                f"{path.relative_to(root).as_posix()} ({count})" for path, count, _ in declarations
            ) or "none"
            errors.append(
                f"system '{system_id}' owner '{owner}' must be declared exactly once in production source; "
                f"found {total}: {locations}"
            )
            continue

        actual_path, _, namespaces = declarations[0]
        if actual_path.resolve() != canonical.resolve():
            errors.append(
                f"system '{system_id}' owner '{owner}' must remain in {canonical.relative_to(root).as_posix()}; "
                f"found in {actual_path.relative_to(root).as_posix()}"
            )
        namespace_matches = expected_namespace in namespaces if expected_namespace else not namespaces
        if not namespace_matches:
            errors.append(
                f"system '{system_id}' owner '{owner}' must declare namespace {expected_namespace!r}; "
                f"found {sorted(namespaces)!r}"
            )

    for missing in sorted(REQUIRED_SYSTEM_IDS - seen_ids):
        errors.append(f"contract: missing required system owner '{missing}'")


def audit_repository(root: Path) -> list[str]:
    """Return every architecture-contract violation; an empty list means static pass."""
    root = Path(root)
    errors: list[str] = []
    contract_path = _safe_repo_path(root, CONTRACT_RELATIVE.as_posix(), "architecture contract", errors)
    if contract_path is None:
        return errors
    contract = _read_json(contract_path, "architecture contract", errors)
    if contract is None:
        return errors
    if contract.get("schemaVersion") != 1:
        errors.append("architecture contract: schemaVersion must be 1")
    _validate_assemblies(root, contract, errors)
    _validate_system_owners(root, contract, errors)
    return errors


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1],
                        help="Canonical repository root (defaults to this script's parent repository).")
    args = parser.parse_args(argv)
    errors = audit_repository(args.root)
    if errors:
        for error in errors:
            print(f"ERROR: {error}", file=sys.stderr)
        print(f"Architecture contract: FAIL ({len(errors)} violation(s))", file=sys.stderr)
        return 1
    print("Architecture contract: PASS")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
