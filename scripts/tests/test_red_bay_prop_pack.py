from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BUILDER = ROOT / "Assets/Editor/RedBayPropPackBuilder.cs"
DOC = ROOT / "Documentation/Production/RED_BAY_PROP_PACK_2026-12-23_FA.md"
MANIFEST = ROOT / "Documentation/Production/RED_BAY_PROP_PACK_MANIFEST_2026-12-23.json"

EXPECTED_PROPS = {
    "CaspianFishCrate", "NetDryingFrame", "WeatheredBuoy", "HempRopeCoil",
    "DieselGenerator", "CoastalCableReel", "OxideFuelDrum", "MilitarySandbagCover",
    "ConcreteRoadBarrier", "WreckFuselageFragment", "WreckedSeatFrame", "FieldSupplyChest",
}


class RedBayPropPackTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER.read_text(encoding="utf-8")
        cls.manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))

    def test_delivery_sources_exist(self):
        self.assertTrue(DOC.is_file())
        self.assertTrue(MANIFEST.is_file())

    def test_builder_declares_exact_twelve_prefab_families(self):
        declared = set(re.findall(r'Id="([A-Za-z0-9]+)"', self.builder))
        self.assertEqual(EXPECTED_PROPS, declared)

    def test_every_prop_has_dedicated_geometry_dispatch(self):
        for prop_id in EXPECTED_PROPS:
            self.assertIn(f'case "{prop_id}": Build', self.builder)

    def test_builder_has_lod_and_simplified_root_collision(self):
        self.assertIn("LODGroup", self.builder)
        self.assertIn("new LOD(0.58f", self.builder)
        self.assertIn("new LOD(0.12f", self.builder)
        self.assertIn("BoxCollider collider = root.AddComponent<BoxCollider>()", self.builder)
        self.assertIn("Validate Red Bay Prop Pack", self.builder)
        self.assertIn("lod.GetLODs()", self.builder)
        self.assertIn("renderer.sharedMaterial == null", self.builder)

    def test_builder_reuses_existing_red_bay_pbr_materials(self):
        for material in (
            "MAT_RB_WeatheredTimber", "MAT_RB_OxideSteel",
            "MAT_RB_SaltConcrete", "MAT_RB_WetCanvas",
        ):
            self.assertIn(material, self.builder)
        self.assertIn("new Material(source)", self.builder)
        self.assertIn("enableInstancing = true", self.builder)
        self.assertIn("Bounds=new Vector3(1.00f,0.16f,0.72f)", self.builder)
        self.assertIn("Bounds=new Vector3(2.45f,0.92f,0.68f)", self.builder)
        self.assertIn("Bounds=new Vector3(1.35f,1.35f,3.00f)", self.builder)

    def test_build_is_non_destructive_and_does_not_touch_scenes(self):
        self.assertIn("if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)", self.builder)
        self.assertIn("Preserved existing prefab", self.builder)
        self.assertNotIn("EditorSceneManager", self.builder)
        self.assertNotIn("OpenScene(", self.builder)
        self.assertNotIn("SaveScene(", self.builder)
        self.assertNotIn("Landing.json", self.builder)

    def test_mesh_tubes_and_net_geometry_are_built_as_mesh_assets(self):
        self.assertIn("private static void AddTube", self.builder)
        self.assertIn("mesh.SetVertices(vertices)", self.builder)
        self.assertIn("mesh.SetTriangles(triangles,0)", self.builder)
        self.assertIn("Net vertical strand", self.builder)
        self.assertIn("Net horizontal strand", self.builder)
        self.assertIn("AssetDatabase.CreateAsset(mesh,meshPath)", self.builder)

    def test_manifest_marks_editor_build_as_pending_not_generated(self):
        self.assertFalse(self.manifest["unity_editor_build_completed"])
        self.assertEqual(12, len(self.manifest["props"]))
        self.assertTrue(all(not item["prefab_built"] for item in self.manifest["props"]))


if __name__ == "__main__":
    unittest.main()
