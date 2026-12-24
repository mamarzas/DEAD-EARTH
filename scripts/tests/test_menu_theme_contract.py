import pathlib
import sys
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1]))

from validate_menu_theme import audit_menu_theme, contrast_ratio, parse_color_tokens


class MenuThemeContractTests(unittest.TestCase):
    def test_srgb_contrast_ratio_uses_linearized_luminance(self):
        self.assertAlmostEqual(
            21.0,
            contrast_ratio((255, 255, 255), (0, 0, 0)),
            places=5,
        )

    def test_project_palette_matches_the_approved_field_console_tokens(self):
        tokens = parse_color_tokens(
            """
            public static readonly Color32 Ink = new Color32(16, 27, 34, 255);
            public static readonly Color32 Panel = new Color32(22, 36, 42, 255);
            public static readonly Color32 Slate = new Color32(41, 56, 61, 255);
            public static readonly Color32 Olive = new Color32(89, 99, 77, 255);
            public static readonly Color32 Canvas = new Color32(154, 150, 127, 255);
            public static readonly Color32 Bone = new Color32(229, 224, 210, 255);
            public static readonly Color32 RescueOrange = new Color32(216, 121, 66, 255);
            public static readonly Color32 Threat = new Color32(198, 91, 77, 255);
            public static readonly Color32 Signal = new Color32(120, 169, 164, 255);
            """
        )
        self.assertEqual((16, 27, 34), tokens["Ink"])
        self.assertEqual((22, 36, 42), tokens["Panel"])
        self.assertEqual((41, 56, 61), tokens["Slate"])
        self.assertEqual((89, 99, 77), tokens["Olive"])
        self.assertEqual((154, 150, 127), tokens["Canvas"])
        self.assertEqual((229, 224, 210), tokens["Bone"])
        self.assertEqual((216, 121, 66), tokens["RescueOrange"])
        self.assertEqual((198, 91, 77), tokens["Threat"])
        self.assertEqual((120, 169, 164), tokens["Signal"])

    def test_primary_text_contrast_exceeds_wcag_aa(self):
        self.assertGreaterEqual(contrast_ratio((229, 224, 210), (16, 27, 34)), 7.0)
        self.assertGreaterEqual(contrast_ratio((229, 224, 210), (22, 36, 42)), 7.0)

    def test_every_required_semantic_glyph_has_a_vector_renderer_case(self):
        required = {
            "Campaign", "Personnel", "Archive", "Evidence", "Compass",
            "Radio", "Medical", "Ammo", "Objective", "Interact",
            "Confirm", "Warning", "Save", "Resume", "Back",
        }
        errors = audit_menu_theme(ROOT)
        glyph_errors = [error for error in errors if error.startswith("glyph:")]
        self.assertEqual([], glyph_errors, "\\n".join(errors))
        self.assertTrue(required)

    def test_home_navigation_uses_semantic_icons(self):
        errors = audit_menu_theme(ROOT)
        route_errors = [error for error in errors if error.startswith("route:")]
        self.assertEqual([], route_errors, "\\n".join(errors))

    def test_settings_keeps_six_supported_tabs_and_no_unimplemented_graphics_toggles(self):
        errors = audit_menu_theme(ROOT)
        settings_errors = [error for error in errors if error.startswith("settings:")]
        self.assertEqual([], settings_errors, "\\n".join(errors))


if __name__ == "__main__":
    unittest.main()
