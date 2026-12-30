"""Adversarial tests for Red Bay CC0 provenance and placement validation."""
from __future__ import annotations

import copy
import hashlib
import json
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))

import validate_redbay_cc0_placements as validator


class RedBayCc0PlacementValidatorTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.registry = json.loads(validator.REGISTRY.read_text(encoding="utf-8"))
        cls.spec = json.loads(validator.PLACEMENTS.read_text(encoding="utf-8"))

    def fresh(self):
        return copy.deepcopy(self.registry), copy.deepcopy(self.spec)

    def assert_contract_rejected(self, mutate):
        registry, spec = self.fresh()
        mutate(registry, spec)
        with self.assertRaises(validator.ValidationError):
            validator.validate_documents(registry, spec)

    def test_canonical_registry_and_placement_contract_pass(self):
        result = validator.validate_documents(*self.fresh())
        self.assertTrue(any("nine verified CC0 GLB model families" in line for line in result))
        self.assertTrue(any("35 deterministic placements" in line for line in result))
        self.assertTrue(any("undownloaded PBR texture candidates" in line for line in result))

    def test_rotated_scaled_footprints_use_the_separating_axis_theorem(self):
        broad_tree = {"dimensionsMeters": {"x": 10.0, "y": 12.0, "z": 8.0}}
        fern = {"dimensionsMeters": {"x": 0.74, "y": 0.33, "z": 0.79}}
        tree_placement = {"x": 0.0, "z": 0.0, "yaw": 12.0, "scale": 0.82}
        intersecting_fern = {"x": 4.5, "z": 0.0, "yaw": 90.0, "scale": 1.1}
        clear_fern = {"x": 12.0, "z": 0.0, "yaw": 90.0, "scale": 1.1}

        self.assertFalse(validator._obb_has_clearance(
            broad_tree, tree_placement, fern, intersecting_fern, required_clearance=0.25
        ))
        self.assertTrue(validator._obb_has_clearance(
            broad_tree, tree_placement, fern, clear_fern, required_clearance=0.25
        ))

    def test_missing_or_nonpositive_physical_dimensions_are_rejected(self):
        def missing_dimensions(registry, _):
            del registry["assets"][0]["dimensionsMeters"]
        self.assert_contract_rejected(missing_dimensions)

        def negative_width(registry, _):
            registry["assets"][0]["dimensionsMeters"]["x"] = -0.5
        self.assert_contract_rejected(negative_width)

    def test_two_unacquired_texture_sets_remain_catalog_only(self):
        def mutate(registry, _):
            candidate = next(x for x in registry["assets"] if x["format"] == "PBR texture set")
            candidate["downloaded"] = True
        self.assert_contract_rejected(mutate)

    def test_third_party_source_cannot_claim_runtime_promotion(self):
        def mutate(registry, _):
            registry["assets"][0]["runtimePromotionAllowed"] = True
        self.assert_contract_rejected(mutate)

    def test_non_cc0_license_is_rejected(self):
        def mutate(registry, _):
            registry["assets"][0]["license"]["spdx"] = "CC-BY-4.0"
        self.assert_contract_rejected(mutate)

    def test_path_traversal_in_source_target_is_rejected(self):
        def mutate(registry, _):
            registry["assets"][0]["integrationTarget"] = "Assets/ArtSource/RedBay/CC0/../../Outside/"
        self.assert_contract_rejected(mutate)

    def test_duplicate_lod_hash_mismatch_and_non_monotonic_budgets_are_rejected(self):
        def duplicate_lod(registry, _):
            registry["assets"][0]["lods"][1]["level"] = 0
        self.assert_contract_rejected(duplicate_lod)

        def mismatched_hash(registry, _):
            registry["assets"][0]["sourceIntegrity"]["downloadFiles"][0]["sha256"] = "0" * 64
        self.assert_contract_rejected(mismatched_hash)

        def triangle_budget_increases(registry, _):
            registry["assets"][0]["lods"][2]["triangles"] = registry["assets"][0]["lods"][1]["triangles"] + 1
        self.assert_contract_rejected(triangle_budget_increases)

        def byte_budget_increases(registry, _):
            registry["assets"][0]["lods"][1]["bytes"] = registry["assets"][0]["lods"][0]["bytes"] + 1
        self.assert_contract_rejected(byte_budget_increases)

    def test_downloaded_payload_path_must_match_manifest(self):
        def mutate(registry, _):
            registry["assets"][0]["downloadedFiles"][0]["path"] = "Assets/Resources/Models/evil.glb"
        self.assert_contract_rejected(mutate)

    def test_placed_models_and_review_only_models_must_cover_nine_families_once(self):
        def missing_review(registry, spec):
            spec["reviewOnly"].pop()
        self.assert_contract_rejected(missing_review)

        def duplicate_group(registry, spec):
            spec["placementSets"].append(copy.deepcopy(spec["placementSets"][0]))
        self.assert_contract_rejected(duplicate_group)

        def review_and_runtime(registry, spec):
            spec["reviewOnly"][0]["assetId"] = spec["placementSets"][0]["assetId"]
        self.assert_contract_rejected(review_and_runtime)

    def test_nonfinite_and_out_of_budget_placements_are_rejected(self):
        def nan_position(registry, spec):
            spec["placementSets"][0]["placements"][0]["x"] = float("nan")
        self.assert_contract_rejected(nan_position)

        def scale_outside_policy(registry, spec):
            spec["placementSets"][0]["placements"][0]["scale"] = 1.5001
        self.assert_contract_rejected(scale_outside_policy)

        def yaw_not_normalized(registry, spec):
            spec["placementSets"][0]["placements"][0]["yaw"] = 360
        self.assert_contract_rejected(yaw_not_normalized)

    def test_route_degeneracy_and_world_dimension_drift_are_rejected(self):
        def degenerate_route(registry, spec):
            spec["constraints"]["routes"][0]["points"][1] = copy.deepcopy(
                spec["constraints"]["routes"][0]["points"][0]
            )
        self.assert_contract_rejected(degenerate_route)

        def world_width_drift(registry, spec):
            spec["constraints"]["bounds"]["maxX"] += 1
        self.assert_contract_rejected(world_width_drift)

    def test_route_clearance_and_peer_spacing_are_enforced(self):
        def route_too_restrictive(registry, spec):
            spec["constraints"]["routes"][0]["clearanceM"] = 999
        self.assert_contract_rejected(route_too_restrictive)

        def peer_spacing_too_large(registry, spec):
            spec["minimumSupplementalInstanceSpacingM"] = 1000
        self.assert_contract_rejected(peer_spacing_too_large)

    def test_source_payload_verification_checks_bytes_hash_and_lfs_hydration(self):
        payload = b"small deterministic GLB test payload"
        digest = hashlib.sha256(payload).hexdigest()
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            path = "Assets/ArtSource/RedBay/CC0/Test/LOD0.glb"
            destination = root / path
            destination.parent.mkdir(parents=True)
            destination.write_bytes(payload)
            validator.verify_payload_file(root, path, len(payload), digest)

            with self.assertRaises(validator.ValidationError):
                validator.verify_payload_file(root, path, len(payload) + 1, digest)
            with self.assertRaises(validator.ValidationError):
                validator.verify_payload_file(root, path, len(payload), "0" * 64)

            destination.write_text(
                "version https://git-lfs.github.com/spec/v1\\n"
                "oid sha256:" + digest + "\\nsize " + str(len(payload)) + "\\n",
                encoding="utf-8",
            )
            with self.assertRaises(validator.ValidationError):
                validator.verify_payload_file(root, path, destination.stat().st_size, digest)

    def test_symlinked_source_payload_is_rejected(self):
        payload = b"trusted payload"
        digest = hashlib.sha256(payload).hexdigest()
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            external = root / "outside.glb"
            external.write_bytes(payload)
            target = root / "Assets/ArtSource/RedBay/CC0/Test/LOD0.glb"
            target.parent.mkdir(parents=True)
            target.symlink_to(external)
            with self.assertRaises(validator.ValidationError):
                validator.verify_payload_file(root, "Assets/ArtSource/RedBay/CC0/Test/LOD0.glb",
                                              len(payload), digest)


if __name__ == "__main__":
    unittest.main()
