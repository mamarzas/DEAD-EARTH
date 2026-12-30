"""Static architecture contracts for the Red Bay CC0 Unity Editor pipeline.

These tests do not pretend to execute Unity. They protect destructive-operation
ordering, source verification, deterministic placement guards and audit wiring.
"""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]
BUILDER = ROOT / "Assets/Editor/RedBayOpenWorldBuilder.cs"
PIPELINE = ROOT / "Assets/Editor/RedBayCC0AssetPipeline.cs"
AUDIT = ROOT / "Assets/Editor/RedBayOpenWorldAudit.cs"


class RedBayCc0AssetPipelineContracts(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER.read_text(encoding="utf-8")
        cls.pipeline = PIPELINE.read_text(encoding="utf-8")
        cls.audit = AUDIT.read_text(encoding="utf-8")

    def test_hash_and_prefab_preflight_precedes_world_replacement(self):
        verify = self.builder.index("RedBayCC0AssetPipeline.EnsurePrefabsBuilt();")
        destroy = self.builder.index('GameObject previousWorld = GameObject.Find("RED BAY | 1 km Open World");')
        self.assertLess(verify, destroy)

    def test_35_assets_install_before_navmesh_bake(self):
        install = self.builder.index("RedBayCC0AssetPipeline.InstallIntoWorld(root.transform, terrain)")
        bake = self.builder.index("NavMeshData navData = BakeNavMesh(data, navMeshSource, additionalNavSources);")
        self.assertLess(install, bake)
        self.assertIn("supplementalCc0Count", self.builder)

    def test_three_source_lods_and_explicit_cull_tail(self):
        self.assertIn("var lods = new LOD[4];", self.pipeline)
        self.assertIn("lods[3] = new LOD(0.004f, new Renderer[0]);", self.pipeline)
        self.assertIn("group.SetLODs(lods);", self.pipeline)
        self.assertIn("ValidateLodBounds(candidate.id, i, referenceBounds, bounds);", self.pipeline)

    def test_rebuild_preserves_existing_prefab_asset_guid(self):
        start = self.pipeline.index("private static void BuildLodPrefab(Candidate candidate)")
        end = self.pipeline.index("private static void ValidatePlacement(", start)
        method = self.pipeline[start:end]
        self.assertIn("PrefabUtility.SaveAsPrefabAsset(root, path)", method)
        self.assertNotIn("AssetDatabase.DeleteAsset(path)", method)

    def test_install_is_visual_only_and_fails_closed_on_clearance(self):
        self.assertIn("ComputeSha256(absolute)", self.pipeline)
        self.assertIn("DistanceToPolyline(placement, route.points)", self.pipeline)
        self.assertIn("RiverCenterX(placement.z)", self.pipeline)
        self.assertIn("SampleSlopeDegrees(terrain, placement.x, placement.z)", self.pipeline)
        self.assertIn("HasTerrainTreeClearance", self.pipeline)
        self.assertIn("GetComponentsInChildren<Collider>(true)", self.pipeline)
        self.assertIn("Collider[] cc0Colliders", self.audit)
        self.assertIn("cc0Instances == 35", self.audit)
        self.assertIn("cc0Colliders.Length == 0", self.audit)


if __name__ == "__main__":
    unittest.main()
