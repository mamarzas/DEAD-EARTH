import hashlib
import json
import tempfile
import unittest
from pathlib import Path

from materialize_polyhaven_props import (
    EXPECTED_PROP_IDS,
    EXPECTED_SOURCE_COMMIT,
    EXPECTED_SOURCE_REPOSITORY,
    MaterializationError,
    git_blob_sha1,
    materialize,
)


def make_catalog(folder: Path, payload: bytes) -> Path:
    folder.mkdir(parents=True, exist_ok=True)
    props = []
    for asset_id in EXPECTED_PROP_IDS:
        props.append({
            "id": asset_id,
            "modelPath": f"public/assets/props/{asset_id}/model.glb",
            "sourceBlobSha1": git_blob_sha1(payload),
            "sourceBytes": len(payload),
            "destination": f"{asset_id}/model.glb",
            "license": "CC0-1.0",
            "sourceUrl": "https://polyhaven.com/a/portable_generator",
        })
    catalog = {
        "schemaVersion": 1,
        "id": "dead-earth-polyhaven-cc0-prop-intake-v1",
        "project": "DEAD-EARTH",
        "sourceRepository": EXPECTED_SOURCE_REPOSITORY,
        "sourceCommit": EXPECTED_SOURCE_COMMIT,
        "sourceManifestPath": "public/assets/props/manifest.json",
        "sourceManifestBlobSha1": "8836d152669ab7e894e2d746bccd4e621e042e57",
        "sourceLicense": "CC0-1.0",
        "intakeRoot": "AssetStaging/Community/PolyHaven-CC0-Props",
        "props": props,
    }
    path = folder / "catalog.json"
    path.write_text(json.dumps(catalog), encoding="utf-8")
    return path


class PolyHavenMaterializerTests(unittest.TestCase):
    def test_materializes_only_hash_and_length_verified_glb(self):
        payload = b"glTF" + (2).to_bytes(4, "little") + (20).to_bytes(4, "little") + b"\x00" * 8
        with tempfile.TemporaryDirectory() as temp:
            base = Path(temp)
            catalog = make_catalog(base / "tools", payload)
            destination = base / "AssetStaging/Community/PolyHaven-CC0-Props"
            report = materialize(catalog, destination, fetcher=lambda url, expected: payload)
            self.assertEqual((destination / "generator/model.glb").read_bytes(), payload)
            self.assertEqual(report["installed"], 18)
            self.assertEqual(report["alreadyCurrent"], 0)
            self.assertEqual(report["assets"][0]["sha256"], hashlib.sha256(payload).hexdigest())

    def test_existing_identical_asset_is_idempotent_without_network(self):
        payload = b"glTF" + (2).to_bytes(4, "little") + (20).to_bytes(4, "little") + b"\x00" * 8
        with tempfile.TemporaryDirectory() as temp:
            base = Path(temp)
            catalog = make_catalog(base / "tools", payload)
            destination = base / "AssetStaging/Community/PolyHaven-CC0-Props"
            for asset_id in EXPECTED_PROP_IDS:
                item = destination / asset_id / "model.glb"
                item.parent.mkdir(parents=True, exist_ok=True)
                item.write_bytes(payload)

            def fail_fetch(url, expected):
                raise AssertionError("network used")

            report = materialize(catalog, destination, fetcher=fail_fetch)
            self.assertEqual(report["installed"], 0)
            self.assertEqual(report["alreadyCurrent"], 18)

    def test_existing_mismatched_asset_fails_closed_and_is_not_overwritten(self):
        payload = b"glTF" + (2).to_bytes(4, "little") + (20).to_bytes(4, "little") + b"\x00" * 8
        with tempfile.TemporaryDirectory() as temp:
            base = Path(temp)
            catalog = make_catalog(base / "tools", payload)
            destination = base / "AssetStaging/Community/PolyHaven-CC0-Props"
            target = destination / "generator/model.glb"
            target.parent.mkdir(parents=True)
            target.write_bytes(b"not-the-pinned-source")
            with self.assertRaises(MaterializationError):
                materialize(catalog, destination)
            self.assertEqual(target.read_bytes(), b"not-the-pinned-source")

    def test_rejects_unpinned_repository_commit_and_path_traversal(self):
        payload = b"glTF" + (2).to_bytes(4, "little") + (20).to_bytes(4, "little") + b"\x00" * 8
        with tempfile.TemporaryDirectory() as temp:
            base = Path(temp)
            catalog = make_catalog(base / "tools", payload)
            data = json.loads(catalog.read_text(encoding="utf-8"))
            data["sourceCommit"] = "main"
            catalog.write_text(json.dumps(data), encoding="utf-8")
            with self.assertRaises(MaterializationError):
                materialize(catalog, base / "destination")

            data["sourceCommit"] = EXPECTED_SOURCE_COMMIT
            data["props"][0]["modelPath"] = "../../outside.glb"
            catalog.write_text(json.dumps(data), encoding="utf-8")
            with self.assertRaises(MaterializationError):
                materialize(catalog, base / "destination")

    def test_rejects_invalid_glb_header_even_if_hash_matches(self):
        payload = b"not-a-glb"
        with tempfile.TemporaryDirectory() as temp:
            base = Path(temp)
            catalog = make_catalog(base / "tools", payload)
            destination = base / "AssetStaging/Community/PolyHaven-CC0-Props"
            with self.assertRaises(MaterializationError):
                materialize(catalog, destination, fetcher=lambda url, expected: payload)
            self.assertFalse((destination / "generator/model.glb").exists())


if __name__ == "__main__":
    unittest.main()
