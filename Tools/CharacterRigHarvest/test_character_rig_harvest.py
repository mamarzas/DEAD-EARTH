#!/usr/bin/env python3
"""Regression tests for the pinned rig-source intake and 1,000 seed catalogue."""
from __future__ import annotations

import json
import struct
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from acquire_pinned_glb_sources import AcquisitionError, acquire, git_blob_sha
from generate_variant_seed_manifest import build_manifest
from validate_rig_source_catalog import inspect_glb, validate_seed_manifest


def make_glb(*, skinned: bool = True, extra_influences: bool = False) -> bytes:
    attrs = {"POSITION":0}
    accessors = [{"count":3,"type":"VEC3"}]
    if skinned:
        attrs.update({"JOINTS_0":1,"WEIGHTS_0":2})
        accessors += [{"count":3,"type":"VEC4"},{"count":3,"type":"VEC4"}]
    if extra_influences:
        attrs.update({"JOINTS_1":3,"WEIGHTS_1":4})
        accessors += [{"count":3,"type":"VEC4"},{"count":3,"type":"VEC4"}]
    accessors.append({"count":3,"type":"SCALAR"})
    document = {
        "asset":{"version":"2.0"},
        "nodes":[{"mesh":0,"skin":0},{"name":"Hips"}] if skinned else [{"mesh":0}],
        "meshes":[{"primitives":[{"attributes":attrs,"indices":len(accessors)-1}]}],
        "accessors":accessors,
        "skins":[{"joints":[1]}] if skinned else [],
        "animations":[{"name":"Idle","samplers":[],"channels":[]}],
        "materials":[{"name":"Test"}],
    }
    encoded = json.dumps(document,separators=(",",":")).encode("utf-8")
    encoded += b" " * ((4-len(encoded)%4)%4)
    chunk = struct.pack("<II",len(encoded),0x4E4F534A) + encoded
    total = 12 + len(chunk)
    return b"glTF" + struct.pack("<II",2,total) + chunk


class RigSourceValidationTests(unittest.TestCase):
    def inspect(self, data: bytes) -> dict:
        with tempfile.TemporaryDirectory() as temp:
            path=Path(temp)/"fixture.glb"
            path.write_bytes(data)
            return inspect_glb(path)

    def test_skinned_glb_passes_static_gate_but_not_production(self):
        report=self.inspect(make_glb())
        self.assertTrue(report["meetsStaticRigGate"])
        self.assertFalse(report["productionApproved"])
        self.assertEqual(report["maxSkinJointCount"],1)
        self.assertEqual(report["triangleCount"],1)

    def test_skinless_animated_asset_is_not_rigged(self):
        report=self.inspect(make_glb(skinned=False))
        self.assertFalse(report["meetsStaticRigGate"])
        self.assertIn("no_skin",report["structuralErrors"])
        self.assertIn("no_skin_weights",report["structuralErrors"])

    def test_more_than_four_influence_channels_fail_static_gate(self):
        report=self.inspect(make_glb(extra_influences=True))
        self.assertFalse(report["meetsStaticRigGate"])
        self.assertIn("more_than_four_influence_channels",report["structuralErrors"])

    def test_glb_declared_length_mismatch_is_rejected(self):
        data=bytearray(make_glb())
        struct.pack_into("<I",data,8,len(data)+1)
        with tempfile.TemporaryDirectory() as temp:
            path=Path(temp)/"bad.glb"
            path.write_bytes(data)
            with self.assertRaisesRegex(ValueError,"declared length"):
                inspect_glb(path)

    def test_one_thousand_seed_recipes_are_unique_reproducible_and_balanced(self):
        first=build_manifest(1000)
        second=build_manifest(1000)
        seeds=[row[1] for row in first["entries"]]
        self.assertEqual(first,second)
        self.assertEqual(len(seeds),1000)
        self.assertEqual(len(set(seeds)),1000)
        self.assertEqual(first["factionDistribution"]["BLACKTIDE"],740)
        self.assertEqual(first["factionDistribution"]["SURVIVORS"],260)
        self.assertEqual(first["generatedModelCount"],0)
        self.assertEqual(validate_seed_manifest(first),[])

    def test_seed_generator_is_bounded(self):
        with self.assertRaises(ValueError):
            build_manifest(10001)

    def test_acquisition_checks_hash_and_writes_only_quarantine(self):
        data=make_glb()
        catalog={
            "catalogId":"test",
            "sources":[{
                "id":"test-source",
                "repository":{"fullName":"owner/repo","commit":"1"*40},
                "assetLicense":{"state":"verified_cc0","redistributionAllowed":True,"asset":"CC0-1.0"}
            }],
            "binaryAudits":[{
                "id":"test-model","sourceId":"test-source","sourcePath":"characters/test.glb",
                "sourceBlobSha":git_blob_sha(data),"rigged":True,
                "metrics":{"bytes":len(data),"triangles":1,"skinJointCount":1,"skinnedPrimitiveCount":1},
                "productionApproval":False,"classification":"prototype_only"
            }]
        }
        with tempfile.TemporaryDirectory() as temp, patch("acquire_pinned_glb_sources.download",return_value=data):
            result=acquire(catalog,Path(temp))
            self.assertEqual(result["acquiredCount"],1)
            self.assertEqual(result["riggedCandidateCount"],1)
            self.assertEqual(result["productionApprovedCount"],0)
            path=Path(temp)/"test-source"/"test.glb"
            self.assertTrue(path.is_file())
            self.assertEqual(result["assets"][0]["status"],"quarantined_candidate_not_runtime_approved")
            self.assertFalse(result["assets"][0]["productionApproval"])

    def test_acquisition_rejects_hash_mismatch(self):
        data=make_glb()
        catalog={
            "sources":[{"id":"test-source","repository":{"fullName":"owner/repo","commit":"1"*40},"assetLicense":{"redistributionAllowed":True}}],
            "binaryAudits":[{"id":"x","sourceId":"test-source","sourcePath":"x.glb","sourceBlobSha":"0"*40,"rigged":True,"metrics":{}}]
        }
        with tempfile.TemporaryDirectory() as temp, patch("acquire_pinned_glb_sources.download",return_value=data):
            with self.assertRaisesRegex(AcquisitionError,"Git blob SHA mismatch"):
                acquire(catalog,Path(temp))

    def test_skinless_negative_control_is_skipped_by_default(self):
        catalog={
            "sources":[{"id":"test-source","repository":{"fullName":"owner/repo","commit":"1"*40},"assetLicense":{"redistributionAllowed":True}}],
            "binaryAudits":[{"id":"not-rigged","sourceId":"test-source","sourcePath":"x.glb","sourceBlobSha":"0"*40,"rigged":False,"metrics":{}}]
        }
        with tempfile.TemporaryDirectory() as temp:
            with self.assertRaisesRegex(AcquisitionError,"no eligible model binaries"):
                acquire(catalog,Path(temp))


if __name__ == "__main__":
    unittest.main(verbosity=2)
