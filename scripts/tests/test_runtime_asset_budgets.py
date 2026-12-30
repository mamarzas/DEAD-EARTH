"""Regression tests for the read-only Unity model/texture budget audit.

Run from repository root:
    python -m unittest discover -s scripts/tests -p "test_runtime_asset_budgets.py" -v
"""
from __future__ import annotations

import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))

from audit_runtime_asset_budgets import (  # noqa: E402
    AssetAuditError,
    EXPECTED_MOBILE,
    GENERATED_MOBILE_EXPECTED,
    NO_MOBILE_EXPECTED,
    compare_mobile_pair,
    parse_custom_glb,
    run_audit,
)


class RuntimeAssetBudgetTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.audit = run_audit()

    def test_all_canonical_model_payloads_are_parseable_glb_v2(self):
        model_dir = ROOT / "Assets/Resources/Models"
        files = sorted(model_dir.glob("*.bytes"))
        self.assertGreaterEqual(len(files), 30)
        for path in files:
            with self.subTest(model=path.name):
                facts = parse_custom_glb(path)
                self.assertGreater(facts.nodes, 0)
                self.assertGreater(facts.meshes, 0)
                self.assertGreater(facts.vertices, 0)

    def test_approved_mobile_variants_reduce_vertex_and_storage_budgets(self):
        pairs = self.audit["mobile_pairs"]
        self.assertTrue(EXPECTED_MOBILE.issubset(set(pairs)))
        for family in EXPECTED_MOBILE:
            metrics = pairs[family]
            with self.subTest(family=family):
                self.assertGreater(metrics["vertex_reduction_percent"], 45.0)
                self.assertGreater(metrics["storage_savings_percent"], 35.0)
                self.assertGreater(metrics["node_count"], 0)
                self.assertGreater(metrics["mesh_sections"], 0)
                self.assertEqual(metrics["animation_clips"], 18)
                self.assertEqual(metrics["animation_channels"], 216)

    def test_mobile_variants_preserve_animation_and_node_contract(self):
        for family in EXPECTED_MOBILE | GENERATED_MOBILE_EXPECTED:
            with self.subTest(family=family):
                full = parse_custom_glb(ROOT / "Assets/Resources/Models" / (family + ".bytes"))
                mobile = parse_custom_glb(ROOT / "Assets/Resources/Models" / (family + "Mobile.bytes"))
                metrics = compare_mobile_pair(full, mobile)
                self.assertEqual(mobile.node_names[0], full.node_names[0] + "Mobile")
                self.assertEqual(full.node_names[1:], mobile.node_names[1:])
                self.assertEqual(full.node_children, mobile.node_children)
                self.assertEqual(full.animation_names, mobile.animation_names)
                self.assertEqual(full.animation_channel_signature, mobile.animation_channel_signature)
                self.assertGreater(metrics["vertex_reduction_percent"], 0)

    def test_generated_mobile_variants_reduce_geometry_and_storage_budgets(self):
        self.assertEqual(set(self.audit["generated_mobile_families"]), GENERATED_MOBILE_EXPECTED)
        for family in GENERATED_MOBILE_EXPECTED:
            with self.subTest(family=family):
                pair = self.audit["mobile_pairs"][family]
                self.assertGreater(pair["vertex_reduction_percent"], 35.0)
                self.assertGreater(pair["storage_savings_percent"], 30.0)
                self.assertEqual(pair["animation_clips"], 18)
                self.assertEqual(pair["animation_channels"], 216)
                self.assertTrue((ROOT / "Assets/Resources/Models" / (family + "Mobile.bytes.meta")).is_file())

    def test_mobile_tier_selection_uses_an_explicit_allowlist_and_safe_base_fallback(self):
        self.assertEqual(set(self.audit["missing_mobile_fallback_families"]), NO_MOBILE_EXPECTED)
        source = (ROOT / "Assets/Scripts/World/FieldModels.cs").read_text(encoding="utf-8")
        self.assertIn("private string ResolveMobileVariant(string modelName)", source)
        for family in ("Airman", "Eldraski", "Sentry", "Warden",
                       "Blaze", "Crow", "Cypher", "Marlowe", "Medix", "Shadow"):
            with self.subTest(family=family):
                self.assertIn(f'case "{family}":', source)
        self.assertIn('Resources.Load<GameObject>("Models/Imported/Characters/" + mobileName)', source)
        self.assertIn('Resources.Load<TextAsset>("Models/" + mobileName)', source)
        self.assertIn("return resolved;", source)
        actor = (ROOT / "Assets/Scripts/Characters/FieldActor.cs").read_text(encoding="utf-8")
        self.assertIn('source = modelName + "Mobile"', actor)
        # Ajax remains on its separate identity-preserving Low/Medium/full path.
        self.assertIn('string.Equals(modelName, "Ajax", StringComparison.OrdinalIgnoreCase)', actor)
        self.assertIn('source = qualityLevel <= 0 ? modelName + "Low"', actor)
        self.assertIn('qualityLevel == 1 ? modelName + "Medium" : modelName', actor)

    def test_ui_art_and_tiled_surface_maps_keep_opposite_mipmap_policies(self):
        textures = self.audit["textures"]
        art = [item for item in textures if "/Art/" in item["path"]]
        tiled = [item for item in textures
                 if item["path"].startswith("Assets/Resources/Textures/")]
        self.assertGreater(len(art), 0)
        self.assertGreater(len(tiled), 0)
        self.assertTrue(all(item["mipmaps"] is False for item in art))
        self.assertTrue(all(item["mipmaps"] is True for item in tiled))
        self.assertTrue(all(item["meta_present"] for item in textures))

    def test_red_bay_outpost_has_complete_sources_and_bounded_runtime_activation(self):
        outpost = self.audit["outpost"]
        self.assertEqual(outpost["placement_count"], 67)
        self.assertEqual(outpost["unique_fbx_count"], 17)
        self.assertEqual(outpost["placement_counts"]["SM_Floor_4m"], 30)
        self.assertTrue(outpost["gpu_instancing_enabled"])
        self.assertTrue(outpost["mesh_collider_per_filter"])
        self.assertEqual(outpost["approach_activation_window_z_m"], [72, 204])
        # Missing FBX .meta sidecars are recorded as a reproducibility warning,
        # not repaired by fabricating GUIDs or changing imported source geometry.
        self.assertEqual(len(outpost["missing_fbx_meta"]), 17)

    def test_weapon_glb_sources_are_resolved_by_the_native_import_pipeline(self):
        weapons = self.audit["weapon_imports"]
        self.assertEqual(weapons["count"], 10)
        self.assertEqual(weapons["gltfast_version"], "6.21.0")
        self.assertTrue(weapons["runtime_resources_lookup"])
        self.assertEqual(len(weapons["missing_meta"]), 10)
        for item in weapons["assets"]:
            with self.subTest(weapon=item["name"]):
                self.assertGreater(item["source_bytes"], 10_000)
                self.assertFalse(item["meta_present"])

    def test_unreferenced_surface_texture_candidates_are_not_deleted(self):
        references = self.audit["texture_resource_references"]
        self.assertEqual(set(references), {"Grit", "Trail", "Fibre", "Weave", "Roughness"})
        self.assertEqual(len(references["Weave"]), 1)
        for candidate in ("Grit", "Trail", "Fibre", "Roughness"):
            with self.subTest(texture=candidate):
                self.assertEqual(references[candidate], [])
                self.assertTrue((ROOT / "Assets/Resources/Textures" / (candidate + ".png")).is_file())

    def test_ajax_mobile_reduction_remains_explicitly_locked(self):
        integration = (ROOT / "Documentation/CHARACTERS/AJAX_HUMANOID_INTEGRATION.md").read_text(
            encoding="utf-8"
        )
        prefab = (ROOT / "Assets/Prefabs/Player/Ajax.prefab").read_text(encoding="utf-8")
        self.assertIn("lod reduction or removal of any mesh/material/texture/mark is authorized", integration.lower())
        self.assertIn("modelName: Ajax", prefab)
        self.assertTrue(self.audit["ajax_runtime_asset_blocker"],
                        "Missing Ajax runtime source should remain visible as a blocker, not be hidden by an invented substitute.")


if __name__ == "__main__":
    unittest.main()
