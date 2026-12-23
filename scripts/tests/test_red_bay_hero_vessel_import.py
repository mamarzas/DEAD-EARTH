from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
IMPORTER = ROOT / "Assets/Editor/RedBayHeroVesselImporter.cs"
RUNTIME_METADATA = ROOT / "Assets/Scripts/Art/RedBayHeroVesselMetadata.cs"
RUNTIME_META = ROOT / "Assets/Scripts/Art/RedBayHeroVesselMetadata.cs.meta"
DOC = ROOT / "Documentation/Production/RED_BAY_CASPIAN_HERO_VESSEL_R08_FA.md"
MANIFEST = ROOT / "Documentation/Production/RED_BAY_CASPIAN_HERO_VESSEL_R08.json"
WORKFLOW = ROOT / ".github/workflows/vendor-redbay-r08-hero-asset.yml"
SOURCE_FOLDER_META = ROOT / "Assets/ArtSource/RedBay/HeroVessel.meta"
SCRIPTS_FOLDER_META = ROOT / "Assets/Scripts/Art.meta"


class RedBayHeroVesselImportTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.importer = IMPORTER.read_text(encoding="utf-8")
        cls.metadata = RUNTIME_METADATA.read_text(encoding="utf-8")
        cls.manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))

    def test_delivery_sources_exist(self):
        for path in (IMPORTER, RUNTIME_METADATA, RUNTIME_META, DOC, MANIFEST, WORKFLOW, SOURCE_FOLDER_META, SCRIPTS_FOLDER_META):
            self.assertTrue(path.is_file(), f"Missing delivery source: {path}")

    def test_importer_has_explicit_glb_and_prefab_paths(self):
        self.assertIn("Assets/ArtSource/RedBay/HeroVessel/DE_RB_Caspian_Fishing_Vessel_Hero.glb", self.importer)
        self.assertIn("Assets/Generated/RedBayHeroVessel/Prefabs/DE_RB_Caspian_Fishing_Vessel_Hero.prefab", self.importer)

    def test_importer_builds_lod_groups_and_handles_unique_blender_node_suffixes(self):
        self.assertIn("BuildLodGroups", self.importer)
        self.assertIn('FindDirectChild(node, "LOD0")', self.importer)
        self.assertIn('FindDirectChild(node, "LOD1")', self.importer)
        self.assertIn('FindDirectChild(node, "LOD2")', self.importer)
        self.assertIn('child.name.StartsWith(childName + ".", StringComparison.Ordinal)', self.importer)
        self.assertIn("group.SetLODs(levels.ToArray())", self.importer)
        self.assertIn("Lod0Height = 0.60f", self.importer)
        self.assertIn("Lod1Height = 0.24f", self.importer)
        self.assertIn("Lod2Height = 0.08f", self.importer)

    def test_importer_uses_bounded_colliders_not_mesh_colliders(self):
        self.assertIn("BuildCollisionProxies", self.importer)
        self.assertIn("AddBoxCollider", self.importer)
        self.assertIn("AddComponent<BoxCollider>", self.importer)
        self.assertNotIn("AddComponent<MeshCollider>", self.importer)

    def test_importer_is_non_destructive_and_does_not_open_mission_scenes(self):
        self.assertIn("Existing prefab preserved", self.importer)
        self.assertNotIn("EditorSceneManager", self.importer)
        self.assertNotIn("OpenScene(", self.importer)
        self.assertNotIn("SaveScene(", self.importer)
        self.assertIn("Create Red Bay Hero Vessel Prefab", self.importer)
        self.assertIn("Validate Red Bay Hero Vessel Prefab", self.importer)

    def test_metadata_is_in_runtime_assembly_not_editor_only(self):
        self.assertIn("namespace DeadEarth.Art", self.metadata)
        self.assertNotIn("#if UNITY_EDITOR", self.metadata)
        self.assertIn("RED_BAY_CASPIAN_FISHING_VESSEL_R08", self.metadata)

    def test_manifest_has_nineteen_lod_groups_and_truthful_validation_state(self):
        self.assertEqual(19, self.manifest["lod"]["assembly_groups"])
        self.assertEqual([0.60, 0.24, 0.08], self.manifest["lod"]["screen_relative_transition_heights"])
        self.assertEqual(215014, self.manifest["geometry"]["triangles"]["LOD0"])
        self.assertEqual(63141, self.manifest["geometry"]["triangles"]["LOD1"])
        self.assertEqual(21214, self.manifest["geometry"]["triangles"]["LOD2"])
        self.assertFalse(self.manifest["unity_delivery"]["unity_prefab_built"])
        self.assertFalse(self.manifest["unity_delivery"]["unity_validated"])
        self.assertFalse(self.manifest["unity_delivery"]["runtime_ready"])

    def test_manifest_preserves_art_boundary(self):
        self.assertEqual(36, self.manifest["materials"]["packed_texture_images"])
        self.assertEqual(12, self.manifest["materials"]["shared_material_families"])
        self.assertFalse(self.manifest["unity_delivery"]["scene_mutation"])
        self.assertIn("not photogrammetry", " ".join(self.manifest["constraints"]).lower())
        self.assertIn("https://media.makemancer.com/makemancer/assets/b182abcf-c503-46d2-a4a0-9d3149cf7791.glb", self.manifest["source_glb_download_url"])

    def test_vendor_workflow_downloads_and_checks_the_same_r08_source(self):
        workflow = WORKFLOW.read_text(encoding="utf-8")
        self.assertIn("DE_RB_Caspian_Fishing_Vessel_Hero.glb", workflow)
        self.assertIn("storage_asset_id", workflow)
        self.assertIn("LOD0", workflow)
        self.assertIn("LOD1", workflow)
        self.assertIn("LOD2", workflow)
        self.assertIn("sha256", workflow)



if __name__ == "__main__":
    unittest.main()
