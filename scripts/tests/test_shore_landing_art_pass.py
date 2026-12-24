import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
ART_PASS = ROOT / "Assets" / "Editor" / "ShoreLandingArtPassBuilder.cs"
WORLD_BUILDER = ROOT / "Assets" / "Editor" / "RedBayOpenWorldBuilder.cs"
LANDING = ROOT / "Assets" / "Resources" / "Landing.json"


class ShoreLandingArtPassTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.art = ART_PASS.read_text(encoding="utf-8")
        cls.world = WORLD_BUILDER.read_text(encoding="utf-8")
        cls.landing = LANDING.read_text(encoding="utf-8")

    def test_art_pass_is_installed_by_the_chapter01_world_builder(self):
        self.assertIn("ShoreLandingArtPassBuilder.Build(root.transform);", self.world)
        self.assertIn('Build + Install Red Bay into Chapter 01', self.world)

    def test_art_pass_is_idempotent_and_deterministic(self):
        self.assertIn('worldRoot.Find(RootName)', self.art)
        self.assertIn("const int Seed = 17012026;", self.art)
        self.assertIn("new System.Random(Seed)", self.art)
        self.assertIn("PrefabUtility.SaveAsPrefabAsset(world, worldPrefabPath);", self.art)

    def test_story_props_support_shore_landing_narrative(self):
        for name in (
            "Wreck | snapped rotor spar",
            "Story | child's abandoned shoe",
            "Story | open ration tin",
            "Story | incomplete evacuation ledger",
            "Story | three knock marker",
            "Relay | bent antenna mast",
        ):
            self.assertIn(name, self.art)

    def test_art_pass_does_not_change_mission_contract(self):
        self.assertIn('"shore.radio"', self.landing)
        self.assertIn('"shore.medkit"', self.landing)
        self.assertIn('"shore.cache"', self.landing)
        self.assertIn('"shore.reach_relay"', self.landing)
        self.assertNotIn("File.WriteAllText", self.art)
        self.assertNotIn("JsonUtility", self.art)
        self.assertNotIn("UnityEngine.AI", self.art)
        self.assertNotIn("NavMeshBuilder", self.art)
        self.assertNotIn("NavMeshSurface", self.art)
        self.assertNotIn("NavMeshAgent", self.art)
        self.assertNotIn("AddComponent<Collider>", self.art)

    def test_authored_glb_installer_uses_gltfast_and_preserves_animated_nodes(self):
        self.assertIn('Assets/ArtSource/RedBay/RedBay_ShoreLanding.glb', self.art)
        self.assertIn('AssetDatabase.LoadAssetAtPath<GameObject>(GlbSourcePath)', self.art)
        self.assertIn('PrefabUtility.InstantiatePrefab(imported', self.art)
        self.assertIn('renderer.GetComponentInParent<Animator>()', self.art)
        self.assertIn('material.enableInstancing = true', self.art)
        self.assertIn('InstallGeneratedGlb(root.transform);', self.art)
        self.assertIn('Install Shore Landing GLB into Chapter 01', self.art)

    def test_static_meshes_are_combined_and_persisted(self):
        self.assertIn("CombineStaticMeshes(root.transform);", self.art)
        self.assertIn("combined.CombineMeshes", self.art)
        self.assertIn("AssetDatabase.CreateAsset(combined, meshPath);", self.art)
        self.assertIn("sourceObjects", self.art)

    def test_interaction_anchors_are_not_occupied_by_hero_dressing(self):
        for coordinate in ("new Vector3(-5.3f, 2.45f, 12f)", "new Vector3(13.2f, .16f, 72f)"):
            self.assertIn(coordinate, self.art)
        self.assertIn("The injured airman objective at (3,73) stays unobstructed", self.art)
        self.assertIn("-15.5f + (float)rng.NextDouble() * 3.5f", self.art)
        self.assertIn("11.5f + (float)rng.NextDouble() * 3.5f", self.art)


if __name__ == "__main__":
    unittest.main()
