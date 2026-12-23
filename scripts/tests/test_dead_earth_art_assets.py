import hashlib
import pathlib
import struct
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
ART = ROOT / "Assets" / "Resources" / "Art"


class DeadEarthArtAssetTests(unittest.TestCase):
    def test_three_red_bay_backgrounds_are_distinct_jpeg_assets_with_meta(self):
        names = (
            "RedBay_MainMenu_Background",
            "RedBay_ShoreLanding_Background",
            "RedBay_EchoArchive_Background",
        )
        digests = []
        for name in names:
            image = ART / "Environments" / (name + ".jpg")
            meta = pathlib.Path(str(image) + ".meta")
            self.assertTrue(image.is_file(), str(image))
            self.assertTrue(meta.is_file(), str(meta))
            data = image.read_bytes()
            self.assertEqual(b"\xff\xd8", data[:2], name + " is not a JPEG")
            self.assertGreater(len(data), 40_000, name + " appears unexpectedly small")
            digests.append(hashlib.sha256(data).hexdigest())
        self.assertEqual(3, len(set(digests)), "Background pages must not share duplicate image bytes.")

    def test_inventory_atlas_matches_runtime_five_by_four_128px_contract(self):
        image = ART / "Inventory" / "DEAD_EARTH_InventoryAtlas.png"
        meta = pathlib.Path(str(image) + ".meta")
        self.assertTrue(image.is_file(), str(image))
        self.assertTrue(meta.is_file(), str(meta))
        data = image.read_bytes()
        self.assertEqual(b"\x89PNG\r\n\x1a\n", data[:8])
        self.assertEqual(b"IHDR", data[12:16])
        width, height = struct.unpack(">II", data[16:24])
        self.assertEqual((640, 512), (width, height))

    def test_background_pages_are_routed_to_matching_menu_screens(self):
        title = (ROOT / "Assets" / "Scripts" / "UI" / "TitleConsole.cs").read_text(encoding="utf-8")
        self.assertIn("ui.Cover(ResolvePageBackground(page));", title)
        self.assertIn('case "files":', title)
        self.assertIn('case "credits":', title)
        self.assertIn('case "exit":', title)
        self.assertIn('resource = "Art/Environments/RedBay_MainMenu_Background";', title)
        self.assertIn('resource = "Art/Environments/RedBay_ShoreLanding_Background";', title)
        self.assertIn('resource = "Art/Environments/RedBay_EchoArchive_Background";', title)
        self.assertIn("return pageArt ? pageArt : keyArt;", title)
        field_ui = (ROOT / "Assets" / "Scripts" / "UI" / "FieldUI.cs").read_text(encoding="utf-8")
        self.assertIn('"Art/Environments/RedBay_MainMenu_Background"', field_ui)
        self.assertIn("Cover(settingsBackdrop);", field_ui)

    def test_inventory_runtime_loader_and_field_panel_consume_the_atlas(self):
        loader = (ROOT / "Assets" / "Scripts" / "UI" / "InventoryIconAtlas.cs").read_text(encoding="utf-8")
        panel = (ROOT / "Assets" / "Scripts" / "Survival" / "FieldInventoryPanel.cs").read_text(encoding="utf-8")
        self.assertIn('Resources.Load<Texture2D>("Art/Inventory/DEAD_EARTH_InventoryAtlas")', loader)
        self.assertIn("rows-1-index/Columns", loader)
        self.assertIn("CellSize = 128", loader)
        self.assertIn("InventoryIconAtlas.LoadForItem(slot.itemId)", panel)
        self.assertIn('InventoryIconAtlas.Load(iconId)', panel)
        self.assertIn("WaterJerrycan", panel)
        self.assertIn("MedicalCase", panel)
        self.assertIn("BatteryPack", panel)
        self.assertIn("layout.constraintCount = 6", panel)
        self.assertIn("new Vector2(582, 180)", panel)
        self.assertIn("new Vector2(.66f, .5f)", panel)
        self.assertIn("size.x * .60f", panel)
        self.assertIn("for (int i = 0; i < 24; i++)", panel)


if __name__ == "__main__":
    unittest.main()
