#!/usr/bin/env python3
"""Static contract audit for the canonical DEAD-EARTH field-console UI."""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path
from typing import Dict, Iterable, Tuple

EXPECTED_TOKENS: Dict[str, Tuple[int, int, int]] = {
    "Ink": (16, 27, 34),
    "Panel": (22, 36, 42),
    "Slate": (41, 56, 61),
    "Olive": (89, 99, 77),
    "Canvas": (154, 150, 127),
    "Bone": (229, 224, 210),
    "RescueOrange": (216, 121, 66),
    "Threat": (198, 91, 77),
    "Signal": (120, 169, 164),
}

REQUIRED_GLYPHS = {
    "Campaign", "Personnel", "Archive", "Evidence", "Compass",
    "Radio", "Medical", "Ammo", "Objective", "Interact",
    "Confirm", "Warning", "Save", "Resume", "Back",
}

REQUIRED_HOME_ROUTES = {
    "CAMPAIGN DOSSIER": "Campaign",
    "WEAPON ARMORY": "Rifle",
    "SQUAD FILES": "Personnel",
    "ECHO ARCHIVE": "Archive",
    "SETTINGS": "Settings",
    "CREDITS": "Dossier",
    "EXIT GAME": "Exit",
}

REQUIRED_SETTINGS_TABS = ("AUDIO", "GRAPHICS", "CONTROLS", "INTERFACE", "ACCESSIBILITY", "GAMEPLAY")

REQUIRED_SETTING_GLYPHS = {
    "Dialogue volume": "Radio",
    "Camera look sensitivity": "Compass",
    "Joystick dead zone": "Target",
    "Invert vertical camera": "Compass",
    "Touch press feedback": "Interact",
    "Subtitles": "Archive",
    "Controller vibration": "Signal",
    "Tutorial hints": "Evidence",
}


def parse_color_tokens(source: str) -> Dict[str, Tuple[int, int, int]]:
    pattern = re.compile(
        r"Color32\s+(?P<name>\w+)\s*=\s*new\s+Color32\s*"
        r"\(\s*(?P<r>\d+)\s*,\s*(?P<g>\d+)\s*,"
        r"\s*(?P<b>\d+)\s*,\s*(?P<a>\d+)\s*\)"
    )
    return {
        match.group("name"): (
            int(match.group("r")),
            int(match.group("g")),
            int(match.group("b")),
        )
        for match in pattern.finditer(source)
    }


def _linear_channel(channel: int) -> float:
    value = max(0.0, min(255.0, float(channel))) / 255.0
    return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4


def _relative_luminance(rgb: Iterable[int]) -> float:
    red, green, blue = tuple(rgb)
    return (
        0.2126 * _linear_channel(red)
        + 0.7152 * _linear_channel(green)
        + 0.0722 * _linear_channel(blue)
    )


def contrast_ratio(foreground: Iterable[int], background: Iterable[int]) -> float:
    first = _relative_luminance(foreground)
    second = _relative_luminance(background)
    lighter, darker = max(first, second), min(first, second)
    return (lighter + 0.05) / (darker + 0.05)


def _read(root: Path, relative: str, errors: list[str]) -> str:
    path = root / relative
    if not path.is_file():
        errors.append(f"missing: {relative}")
        return ""
    return path.read_text(encoding="utf-8")


def audit_menu_theme(root: Path) -> list[str]:
    errors: list[str] = []
    theme = _read(root, "Assets/Scripts/UI/MenuThemeTokens.cs", errors)
    glyphs = _read(root, "Assets/Scripts/UI/MenuGlyph.cs", errors)
    title = _read(root, "Assets/Scripts/UI/TitleConsole.cs", errors)
    field_ui = _read(root, "Assets/Scripts/UI/FieldUI.cs", errors)

    tokens = parse_color_tokens(theme)
    for name, expected in EXPECTED_TOKENS.items():
        if tokens.get(name) != expected:
            errors.append(f"palette: {name} expected {expected}, found {tokens.get(name)}")

    if "Bone" in tokens and "Ink" in tokens:
        if contrast_ratio(tokens["Bone"], tokens["Ink"]) < 7.0:
            errors.append("contrast: Bone text on Ink must meet 7:1")
    if "Bone" in tokens and "Panel" in tokens:
        if contrast_ratio(tokens["Bone"], tokens["Panel"]) < 7.0:
            errors.append("contrast: Bone text on Panel must meet 7:1")

    enum_match = re.search(r"public\s+enum\s+MenuGlyphKind\s*\{([^}]*)\}", glyphs, re.S)
    enum_names = set(re.findall(r"\b[A-Z][A-Za-z0-9_]*\b", enum_match.group(1))) if enum_match else set()
    rendered_names = set(re.findall(r"case\s+MenuGlyphKind\.(\w+)\s*:", glyphs))
    for name in sorted(REQUIRED_GLYPHS):
        if name not in enum_names:
            errors.append(f"glyph: {name} is missing from MenuGlyphKind")
        if name not in rendered_names:
            errors.append(f"glyph: {name} has no vector-renderer case")

    for label, glyph in REQUIRED_HOME_ROUTES.items():
        route = re.search(
            re.escape(label) + r".{0,220}?MenuGlyphKind\." + re.escape(glyph),
            title,
            re.S,
        )
        if not route:
            errors.append(f"route: {label} must use MenuGlyphKind.{glyph}")

    settings_start = field_ui.find("public void Settings")
    settings_method = field_ui[settings_start:] if settings_start >= 0 else ""
    for tab in REQUIRED_SETTINGS_TABS:
        if 'Tab(' not in settings_method or f'"{tab}"' not in settings_method:
            errors.append(f"settings: missing {tab} tab")

    for label, glyph in REQUIRED_SETTING_GLYPHS.items():
        setting = re.search(
            re.escape(label) + r".{0,180}?MenuGlyphKind\." + re.escape(glyph),
            settings_method,
            re.S,
        )
        if not setting:
            errors.append(f"settings: {label} must use MenuGlyphKind.{glyph}")

    graphics_start = settings_method.find('case 1:')
    graphics_end = settings_method.find('case 2:', graphics_start + 1) if graphics_start >= 0 else -1
    graphics = settings_method[graphics_start:graphics_end] if graphics_start >= 0 and graphics_end > graphics_start else ""
    if graphics.count("AddChoiceCard(") != 2 or "Graphics preset" not in graphics or "Frame rate limit" not in graphics:
        errors.append("settings: graphics tab must expose only the supported preset and frame-rate choices")
    for unsupported in ("Motion blur", "Resolution scale", "Shadow quality", "Anti-aliasing"):
        if unsupported in graphics:
            errors.append(f"settings: unsupported graphics control exposed: {unsupported}")

    if "if (!confirmSettingsReset)" not in settings_method or "service.ResetToDefaults()" not in settings_method:
        errors.append("settings: reset must remain a two-step confirmation")

    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1])
    args = parser.parse_args()
    errors = audit_menu_theme(args.root)
    if errors:
        print("DEAD-EARTH menu theme contract: FAIL")
        for error in errors:
            print(f" - {error}")
        return 1
    print("DEAD-EARTH menu theme contract: PASS")
    return 0


if __name__ == "__main__":
    sys.exit(main())
