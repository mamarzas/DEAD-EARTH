from __future__ import annotations

import json
import math
import tempfile
import unittest
import wave
from pathlib import Path

from scripts.materialize_chapter01_score_cues import (
    CUES,
    FRAME_COUNT,
    MUSIC_ROOT,
    SAMPLE_RATE,
    materialize,
)


class Chapter01ScoreCueMaterializerTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        root = Path(__file__).resolve().parents[2]
        cls.manifest = json.loads(
            (root / "Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json").read_text(encoding="utf-8")
        )
        cls.builder_source = (
            root / "Assets/Editor/DeadEarthAssetBatchBuilder.cs"
        ).read_text(encoding="utf-8")

    def setUp(self) -> None:
        self.temp = tempfile.TemporaryDirectory()
        self.project_root = Path(self.temp.name)

    def tearDown(self) -> None:
        self.temp.cleanup()

    def materialize(self):
        return materialize(
            project_root=self.project_root,
            manifest=self.manifest,
            builder_source=self.builder_source,
        )

    def test_materializes_both_canonical_nonlooping_score_resources(self):
        result = self.materialize()
        self.assertEqual((result["expected"], result["installed"], result["alreadyCurrent"]), (2, 2, 0))
        self.assertEqual(set(x["name"] for x in result["assets"]), set(CUES))
        for cue_name, definition in CUES.items():
            path = self.project_root / MUSIC_ROOT / f"{cue_name}.wav"
            self.assertTrue(path.is_file())
            with wave.open(str(path), "rb") as wav:
                self.assertEqual(
                    (wav.getnchannels(), wav.getframerate(), wav.getsampwidth(), wav.getnframes()),
                    (2, SAMPLE_RATE, 2, FRAME_COUNT),
                )
            asset = next(x for x in result["assets"] if x["name"] == cue_name)
            self.assertEqual(asset["id"], definition["id"])
            self.assertFalse(asset["loop"])
            self.assertEqual(asset["durationSeconds"], 48.0)
            self.assertEqual(asset["windowRms"]["body"] > 0.001, True)
            self.assertGreater(asset["windowRms"]["outro"], 0.0001)
            self.assertLess(asset["windowRms"]["outro"], asset["windowRms"]["body"])
            self.assertLessEqual(asset["truePeakPcm16"], 31130)

    def test_generated_intro_and_outro_are_zero_bounded(self):
        self.materialize()
        for cue_name in CUES:
            path = self.project_root / MUSIC_ROOT / f"{cue_name}.wav"
            with wave.open(str(path), "rb") as wav:
                pcm = wav.readframes(wav.getnframes())
            self.assertEqual(pcm[:4], b"\x00\x00\x00\x00")
            self.assertEqual(pcm[-4:], b"\x00\x00\x00\x00")

    def test_idempotent_install_never_changes_existing_generated_score_files(self):
        first = self.materialize()
        before = {
            name: (self.project_root / MUSIC_ROOT / f"{name}.wav").read_bytes()
            for name in CUES
        }
        second = self.materialize()
        self.assertEqual((first["installed"], second["installed"], second["alreadyCurrent"]), (2, 0, 2))
        for name, payload in before.items():
            self.assertEqual((self.project_root / MUSIC_ROOT / f"{name}.wav").read_bytes(), payload)

    def test_refuses_unknown_artist_wav_and_ogg_collision_without_partial_install(self):
        existing = self.project_root / MUSIC_ROOT / "Three_Impulses.wav"
        existing.parent.mkdir(parents=True, exist_ok=True)
        existing.write_bytes(b"artist-master")
        with self.assertRaises(ValueError):
            self.materialize()
        self.assertEqual(existing.read_bytes(), b"artist-master")
        self.assertFalse((self.project_root / MUSIC_ROOT / "Blacktide_Pressure.wav").exists())

        existing.unlink()
        ogg = self.project_root / MUSIC_ROOT / "Blacktide_Pressure.ogg"
        ogg.write_bytes(b"existing-ogg-master")
        with self.assertRaises(ValueError):
            self.materialize()
        self.assertEqual(ogg.read_bytes(), b"existing-ogg-master")
        self.assertFalse((self.project_root / MUSIC_ROOT / "Three_Impulses.wav").exists())

    def test_manifest_runtime_schedule_and_unity_builder_fade_math_are_canonical(self):
        by_id = {entry["id"]: entry for entry in self.manifest["entries"]}
        for cue_name, definition in CUES.items():
            entry = by_id[definition["id"]]
            self.assertEqual(entry["resourcesPath"], f"Music/{cue_name}")
            self.assertEqual(entry["bus"], "MUSIC")
            self.assertFalse(entry["loop"])
            self.assertEqual(entry["startDelaySeconds"], 0.85)
            self.assertEqual(entry["transitionSeconds"], 9)
        self.assertIn("Mathf.Clamp01((t-(duration-9f))/9f)", self.builder_source)
        self.assertNotIn("Mathf.Clamp01((duration-t)/9f)", self.builder_source)
        self.assertIn("if (i == 0 || i == frames - 1)", self.builder_source)
        self.assertIn("if i == 0 or i == FRAME_COUNT - 1:", Path(__file__).resolve().parents[1].joinpath("materialize_chapter01_score_cues.py").read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
