from __future__ import annotations

import copy
import hashlib
import io
import json
import tempfile
import unittest
import warnings
import wave
import zipfile
from pathlib import Path

from scripts.materialize_physiological_audio_pack import materialize_archive

ARCHIVE_ROOT = "DEAD_EARTH_Physiological_Audio_v1_Package/"


def pcm24_silence(duration_seconds: float, salt: int = 1) -> bytes:
    frames = round(duration_seconds * 48000)
    marker = int(salt).to_bytes(3, "little", signed=True)
    samples = b"\x00\x00\x00" + marker * max(0, frames - 2) + b"\x00\x00\x00"
    buffer = io.BytesIO()
    with wave.open(buffer, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(3)
        wav.setframerate(48000)
        wav.writeframes(samples)
    return buffer.getvalue()


def pcm16_silence(duration_seconds: float) -> bytes:
    frames = round(duration_seconds * 48000)
    buffer = io.BytesIO()
    with wave.open(buffer, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(48000)
        wav.writeframes(b"\x00\x00" * frames)
    return buffer.getvalue()


def build_archive(contract: dict, tamper_name: str | None = None,
                  bad_format_name: str | None = None,
                  add_traversal: bool = False,
                  add_duplicate: bool = False,
                  bad_manifest_rate: int | None = None) -> tuple[bytes, dict, str, str]:
    test_contract = copy.deepcopy(contract)
    manifest = {
        "sample_rate_hz": bad_manifest_rate or 48000,
        "channels": 1,
        "format": "WAV PCM24",
        "entries": [],
    }
    payloads: list[tuple[str, bytes]] = []
    installer_hashes: list[str] = []
    runtime_keys: list[str] = []

    for index, clip in enumerate(test_contract["assets"]):
        duration = float(clip["durationSeconds"])
        data = pcm16_silence(duration) if clip["name"] == bad_format_name else pcm24_silence(duration, index + 1)
        if clip["name"] == tamper_name:
            data = data[:-1] + bytes([data[-1] ^ 0x01])
        digest = hashlib.sha256(data).hexdigest()
        clip["sha256"] = digest
        folder = "HEARTBEAT" if clip["category"] == "heartbeat" else "BREATHING"
        clip["resourcePath"] = (
            "Assets/Resources/Audio/DEAD-EARTH_AUDIO/PLAYER/"
            f"{folder}/{clip['name']}.wav"
        )
        clip["fileName"] = clip["name"] + ".wav"
        payloads.append((ARCHIVE_ROOT + clip["resourcePath"], data))
        installer_hashes.append(digest)
        runtime_keys.append(f'Load("PLAYER/{folder}", "{clip["name"]}")')
        target_bpm = clip.get("targetBpm") or 0
        manifest["entries"].append({
            "file": clip["resourcePath"],
            "category": clip["category"],
            "loop": bool(clip["loop"]),
            "sha256": digest,
            "duration_seconds": duration,
            "target_bpm": target_bpm,
            "beats_per_loop": 12 if clip["category"] == "heartbeat" else 0,
            "sample_rate_hz": 48000,
            "channels": 1,
            "subtype": "PCM_24",
        })

    output = io.BytesIO()
    with zipfile.ZipFile(output, "w", compression=zipfile.ZIP_STORED) as archive:
        archive.writestr(ARCHIVE_ROOT + "manifest.json", json.dumps(manifest))
        for name, data in payloads:
            archive.writestr(name, data)
        if add_traversal:
            archive.writestr(ARCHIVE_ROOT + "../../outside.wav", b"malicious")
        if add_duplicate:
            with warnings.catch_warnings():
                warnings.simplefilter("ignore", UserWarning)
                archive.writestr(payloads[0][0], payloads[0][1])
    installer_source = 'ArchiveRoot = "' + ARCHIVE_ROOT + '"\n' + "\n".join(installer_hashes)
    return output.getvalue(), test_contract, installer_source, "\n".join(runtime_keys)


def test_contract() -> dict:
    assets = [
        ("BR_Calm_Nasal_Loop", "breathing", 8.0, True, None),
        ("BR_PostRun_Loop", "breathing", 6.0, True, None),
        ("BR_Aiming_Loop", "breathing", 10.0, True, None),
        ("BR_Stealth_Loop", "breathing", 15.0, True, None),
        ("BR_Combat_Panting_Loop", "breathing", 6.0, True, None),
        ("BR_ChestWound_Loop", "breathing", 8.0, True, None),
        ("BR_EnvPressure_Loop", "breathing", 10.0, True, None),
        ("BR_DeepBreath", "breathing", 4.35, False, None),
        ("BR_SuddenGasp", "breathing", 1.05, False, None),
        ("BR_WaterExit_Gasp", "breathing", 2.05, False, None),
        ("BR_Cough_Short", "breathing", 0.92, False, None),
        ("BR_LiftHeavy_Exhale", "breathing", 1.55, False, None),
        ("HB_Resting_60_90BPM_Loop", "heartbeat", 9.6, True, 75),
        ("HB_Active_90_120BPM_Loop", "heartbeat", 720.0 / 105, True, 105),
        ("HB_HighStress_120_150BPM_Loop", "heartbeat", 720.0 / 135, True, 135),
        ("HB_Critical_150_180BPM_Loop", "heartbeat", 720.0 / 165, True, 165),
    ]
    contract_assets = []
    for name, category, duration, loop, bpm in assets:
        folder = "HEARTBEAT" if category == "heartbeat" else "BREATHING"
        contract_assets.append({
            "name": name,
            "fileName": name + ".wav",
            "category": category,
            "loop": loop,
            "durationSeconds": duration,
            "sha256": "0" * 64,
            "integratedLufs": -30.0,
            "truePeakDbtp": -12.0,
            "targetBpm": bpm,
            "beatsPerLoop": 12 if category == "heartbeat" else None,
            "resourcePath": (
                "Assets/Resources/Audio/DEAD-EARTH_AUDIO/PLAYER/"
                f"{folder}/{name}.wav"
            ),
        })
    return {
        "version": 1,
        "targetUnity": "6000.7.1f1",
        "sourceArchiveUrl": "https://example.invalid/test-fixture.zip",
        "sampleRateHz": 48000,
        "channels": 1,
        "encoding": "PCM signed 24-bit little-endian WAV",
        "assets": contract_assets,
    }


class PhysiologicalAudioMaterializerTests(unittest.TestCase):
    def test_unity_installer_configures_importers_when_all_wavs_are_already_materialized(self):
        installer = (
            Path(__file__).resolve().parents[2] /
            "Assets/Editor/PhysiologicalAudioPackInstaller.cs"
        ).read_text(encoding="utf-8")
        branch_start = installer.index("if (plan.ToInstall.Count == 0)")
        branch_end = installer.index("CommitPlan(plan, tempRoot, newlyWritten)", branch_start)
        already_installed_branch = installer[branch_start:branch_end]
        self.assertIn("ConfigureImporters();", already_installed_branch)
        self.assertLess(
            already_installed_branch.index("ConfigureImporters();"),
            already_installed_branch.index("ValidateImportedAssets();"),
        )
        self.assertGreaterEqual(
            already_installed_branch.count("AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);"),
            2,
        )


    def setUp(self) -> None:
        self.temp = tempfile.TemporaryDirectory()
        self.project_root = Path(self.temp.name)
        self.contract = test_contract()

    def tearDown(self) -> None:
        self.temp.cleanup()

    def build_and_materialize(self, **archive_options):
        archive_bytes, contract, installer_source, runtime_source = build_archive(
            self.contract, **archive_options
        )
        result = materialize_archive(
            archive_bytes=archive_bytes,
            project_root=self.project_root,
            contract=contract,
            installer_source=installer_source,
            runtime_source=runtime_source,
        )
        return result

    def test_materializes_all_sixteen_checksum_pinned_clips_to_exact_resources_keys(self):
        result = self.build_and_materialize()
        self.assertEqual(result["installed"], 16)
        self.assertEqual(result["alreadyCurrent"], 0)
        files = list(self.project_root.glob("Assets/Resources/Audio/DEAD-EARTH_AUDIO/PLAYER/**/*.wav"))
        self.assertEqual(len(files), 16)
        for file in files:
            with wave.open(str(file), "rb") as wav:
                self.assertEqual(
                    (wav.getnchannels(), wav.getframerate(), wav.getsampwidth()),
                    (1, 48000, 3),
                )
            asset = next(x for x in result["assets"] if x["resourcePath"].endswith(file.name))
            self.assertEqual(hashlib.sha256(file.read_bytes()).hexdigest(), asset["sha256"])

    def test_is_idempotent_when_all_sixteen_payloads_are_already_current(self):
        first = self.build_and_materialize()
        second = self.build_and_materialize()
        self.assertEqual(first["installed"], 16)
        self.assertEqual(second["installed"], 0)
        self.assertEqual(second["alreadyCurrent"], 16)

    def test_rejects_tampered_payload_before_writing_any_asset(self):
        with self.assertRaises(ValueError):
            self.build_and_materialize(tamper_name="BR_Calm_Nasal_Loop")
        self.assertEqual(list(self.project_root.rglob("*.wav")), [])

    def test_rejects_pcm16_payload_and_manifest_rate_mismatch(self):
        with self.assertRaises(ValueError):
            self.build_and_materialize(bad_format_name="BR_Calm_Nasal_Loop")
        self.assertEqual(list(self.project_root.rglob("*.wav")), [])
        with self.assertRaises(ValueError):
            self.build_and_materialize(bad_manifest_rate=44100)
        self.assertEqual(list(self.project_root.rglob("*.wav")), [])

    def test_rejects_existing_ogg_resources_key_without_partial_install(self):
        path = self.project_root / "Assets/Resources/Audio/DEAD-EARTH_AUDIO/PLAYER/BREATHING/BR_Calm_Nasal_Loop.ogg"
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(b"existing-ogg")
        with self.assertRaises(ValueError):
            self.build_and_materialize()
        self.assertEqual(list(self.project_root.rglob("*.wav")), [])
        self.assertEqual(path.read_bytes(), b"existing-ogg")

    def test_refuses_unknown_existing_wav_without_overwriting_or_partial_install(self):
        path = self.project_root / "Assets/Resources/Audio/DEAD-EARTH_AUDIO/PLAYER/BREATHING/BR_Calm_Nasal_Loop.wav"
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(b"artist-master")
        with self.assertRaises(ValueError):
            self.build_and_materialize()
        self.assertEqual(path.read_bytes(), b"artist-master")
        self.assertEqual(len(list(self.project_root.rglob("*.wav"))), 1)


    def test_refuses_symlinked_resource_directory_before_writing_outside_project(self):
        outside = tempfile.TemporaryDirectory()
        self.addCleanup(outside.cleanup)
        player_root = (
            self.project_root /
            "Assets/Resources/Audio/DEAD-EARTH_AUDIO/PLAYER"
        )
        player_root.mkdir(parents=True, exist_ok=True)
        breathing = player_root / "BREATHING"
        breathing.symlink_to(Path(outside.name), target_is_directory=True)

        with self.assertRaises(ValueError):
            self.build_and_materialize()

        self.assertEqual(list(Path(outside.name).rglob("*.wav")), [])

    def test_rejects_zip_path_traversal_and_duplicate_entries(self):
        with self.assertRaises(ValueError):
            self.build_and_materialize(add_traversal=True)
        self.assertEqual(list(self.project_root.rglob("*.wav")), [])
        with self.assertRaises(ValueError):
            self.build_and_materialize(add_duplicate=True)
        self.assertEqual(list(self.project_root.rglob("*.wav")), [])


if __name__ == "__main__":
    unittest.main()
