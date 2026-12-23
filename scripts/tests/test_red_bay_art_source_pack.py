from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = ROOT / "Documentation/Production/RED_BAY_AAA_ASSET_DELIVERY_MANIFEST_2026-12-23.json"
PACK = ROOT / "Documentation/Production/RED_BAY_AAA_ASSET_PRODUCTION_PACK_2026-12-23_FA.md"
AUDIT = ROOT / "Assets/Editor/RedBayArtSourceAudit.cs"
GALLERY = ROOT / "Assets/Editor/RedBayConceptReferenceGallery.cs"


class RedBayArtSourcePackTests(unittest.TestCase):
    def test_manifest_prompt_pack_and_editor_tools_exist(self):
        for path in (MANIFEST, PACK, AUDIT, GALLERY):
            self.assertTrue(path.is_file(), f"Missing delivery artifact: {path.relative_to(ROOT)}")

    def test_ten_reference_images_are_present(self):
        manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
        self.assertEqual(len(manifest["assets"]), 10)
        for asset in manifest["assets"]:
            path = ROOT / asset["path"]
            self.assertTrue(path.is_file(), f"Missing generated art source: {asset['path']}")
            self.assertEqual(asset["role"], "concept_orthographic_reference")
            self.assertFalse(asset["runtimeReady"])
            self.assertGreater(path.stat().st_size, 10_000)
            self.assertGreater(len(asset["prompt"]), 300)

    def test_manifest_explicitly_marks_non_runtime_delivery(self):
        manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
        self.assertFalse(manifest["runtime_ready"])
        self.assertEqual(manifest["mesh_count"], 0)
        self.assertEqual(manifest["prefab_count"], 0)
        self.assertEqual(manifest["audio_asset_count"], 0)

    def test_editor_tools_are_read_only_and_keep_sources_out_of_resources(self):
        audit = AUDIT.read_text(encoding="utf-8")
        gallery = GALLERY.read_text(encoding="utf-8")
        self.assertIn("Validate Red Bay Art Sources", audit)
        self.assertIn("Open Red Bay Concept Gallery", gallery)
        self.assertIn("Assets/ArtSource/RedBay/ConceptSheets", audit)
        self.assertIn("not 3D meshes", gallery)
        self.assertNotIn("EditorSceneManager", audit)
        self.assertNotIn("SaveScene", gallery)

    def test_project_integration_guardrails_are_documented(self):
        pack = PACK.read_text(encoding="utf-8")
        for token in (
            "Landing.json",
            "ShoreLandingArtPassBuilder",
            "FieldModels.cs",
            "G0",
            "G5",
            "Assets/Resources",
        ):
            self.assertIn(token, pack)


if __name__ == "__main__":
    unittest.main()
