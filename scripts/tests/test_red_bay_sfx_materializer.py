from __future__ import annotations

import hashlib
import io
import json
import tempfile
import unittest
import warnings
import wave
import zipfile
from pathlib import Path

from scripts.materialize_red_bay_generated_sfx_pack import materialize_archive

ARCHIVE_ROOT = "DEAD_EARTH_RedBay_Generated_Audio_v1_Package/SFX/Generated/"
SOURCE_RAW_ROOT = "DEAD_EARTH_RedBay_Generated_Audio_v1_Package/Source_Raw/"
RUNTIME_ROOT = "Assets/Resources/Audio/SFX/Generated/"
FILES = [
    ("et_echo_trace_pulse", "DE_EchoTrace_Pulse.wav", "ECHO_TRACE", 1.90),
    ("et_three_impulse", "DE_ThreeImpulse_Signal.wav", "ECHO_TRACE", 2.30),
    ("et_radio_carrier_lost", "DE_Radio_CarrierLost.wav", "ECHO_TRACE", 1.55),
    ("int_evidence_seal", "DE_Evidence_Seal.wav", "INTERACTION", 1.25),
    ("m_quarantine_gate", "DE_Quarantine_Gate.wav", "MACHINERY", 3.10),
    ("m_relay_power_on", "DE_Relay_PowerOn.wav", "MACHINERY", 2.80),
]


def pcm16_stereo(duration_seconds: float, salt: int) -> bytes:
    frames = round(duration_seconds * 48000)
    left = int(salt).to_bytes(2, "little", signed=True)
    right = int(salt + 100).to_bytes(2, "little", signed=True)
    frame = left + right
    pcm = b"\x00\x00\x00\x00" + frame * max(0, frames - 2) + b"\x00\x00\x00\x00"
    buffer = io.BytesIO()
    with wave.open(buffer, "wb") as wav:
        wav.setnchannels(2)
        wav.setsampwidth(2)
        wav.setframerate(48000)
        wav.writeframes(pcm)
    return buffer.getvalue()


def build_archive(tamper_name: str | None = None,
                  bad_format_name: str | None = None,
                  add_traversal: bool = False,
                  add_duplicate: bool = False):
    contract_events = []
    runtime_entries = []
    installer_hashes = []
    payloads = []
    for index, (event_id, file_name, bus, fallback_duration) in enumerate(FILES):
        data = pcm16_stereo(4.000229, index + 1)
        if file_name == bad_format_name:
            # Replace with mono PCM16 data; it must not pass the stereo pack contract.
            temp = io.BytesIO()
            with wave.open(temp, "wb") as wav:
                wav.setnchannels(1)
                wav.setsampwidth(2)
                wav.setframerate(48000)
                wav.writeframes(b"\x00\x00" * round(4.000229 * 48000))
            data = temp.getvalue()
        if file_name == tamper_name:
            data = data[:-1] + bytes([data[-1] ^ 1])
        digest = hashlib.sha256(data).hexdigest()
        resources_path = "SFX/Generated/" + file_name[:-4]
        contract_events.append({
            "id": event_id,
            "file": file_name,
            "resourcesPath": resources_path,
            "bus": bus,
            "sha256": digest,
            "integratedLufs": -20.0,
            "truePeakDbfs": -3.0,
        })
        runtime_entries.append({
            "id": event_id,
            "resourcesPath": resources_path,
            "bus": bus,
            "loop": False,
        })
        installer_hashes.append(digest)
        payloads.append((ARCHIVE_ROOT + file_name, data))

    contract = {
        "pack": "Red Bay Generated SFX Pack v1",
        "project": "DEAD-EARTH",
        "chapter": "01-RED-BAY",
        "sampleRateHz": 48000,
        "channels": 2,
        "bitsPerSample": 16,
        "durationSeconds": 4.000229,
        "runtimeRoot": "Assets/Resources/Audio/SFX/Generated",
        "archiveUrl": "https://example.invalid/redbay-sfx.zip",
        "events": contract_events,
    }
    runtime_manifest = {
        "version": 1,
        "sampleRate": 48000,
        "entries": runtime_entries,
    }
    installer_source = (
        'ArchiveRoot = "' + ARCHIVE_ROOT + '"\n'
        'ResourceRoot = "Assets/Resources/Audio/SFX/Generated"\n'
        + "\n".join(installer_hashes)
        + "\n"
        + "\n".join(
            '"' + event_id + '" "' + file_name + '" "SFX/Generated/' + file_name[:-4] + '"'
            for event_id, file_name, _bus, _duration in FILES
        )
    )
    output = io.BytesIO()
    with zipfile.ZipFile(output, "w", compression=zipfile.ZIP_STORED) as archive:
        for path, data in payloads:
            archive.writestr(path, data)
            archive.writestr(SOURCE_RAW_ROOT + Path(path).name, data)
        if add_traversal:
            archive.writestr(ARCHIVE_ROOT + "../../outside.wav", b"malicious")
        if add_duplicate:
            with warnings.catch_warnings():
                warnings.simplefilter("ignore", UserWarning)
                archive.writestr(payloads[0][0], payloads[0][1])
    return output.getvalue(), contract, runtime_manifest, installer_source


class RedBaySfxMaterializerTests(unittest.TestCase):
    def test_audio_workflow_writes_only_on_branch_push_and_skips_quarantined_lfs_hook(self):
        workflow = (
            Path(__file__).resolve().parents[2] /
            ".github/workflows/physiological-audio-pack.yml"
        ).read_text(encoding="utf-8")
        self.assertIn(
            "if: github.event_name == 'push' && github.ref == 'refs/heads/feature/physiological-audio-pack-v1-materialization'",
            workflow,
        )
        self.assertIn(
            "git -c core.hooksPath=/dev/null push origin HEAD:feature/physiological-audio-pack-v1-materialization",
            workflow,
        )
        self.assertNotIn(
            "github.event.pull_request.head.ref == 'feature/physiological-audio-pack-v1-materialization' && github.event.pull_request.head.repo.full_name == github.repository",
            workflow,
        )

    def test_production_contract_hashes_are_valid_and_match_manifest_and_installer(self):
        root = Path(__file__).resolve().parents[2]
        contract = json.loads((root / "Documentation/Production/RED_BAY_GENERATED_SFX_PACK_V1.json").read_text())
        manifest = json.loads((root / "Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json").read_text())
        installer = (root / "Assets/Editor/RedBayGeneratedSfxInstaller.cs").read_text()
        self.assertEqual(len(contract["events"]), 6)
        manifest_entries = {entry["id"]: entry for entry in manifest["entries"]}
        for event in contract["events"]:
            digest = event["sha256"]
            self.assertEqual(len(digest), 64, event["id"])
            self.assertRegex(digest, r"^[0-9a-f]{64}$", event["id"])
            self.assertIn(digest, installer, event["id"])
            runtime = manifest_entries[event["id"]]
            self.assertEqual(runtime["resourcesPath"], event["resourcesPath"])
            self.assertEqual(runtime["bus"], event["bus"])
            self.assertFalse(runtime["loop"])


    def setUp(self) -> None:
        self.temp = tempfile.TemporaryDirectory()
        self.project_root = Path(self.temp.name)

    def tearDown(self) -> None:
        self.temp.cleanup()

    def materialize(self, **archive_options):
        archive_bytes, contract, runtime_manifest, installer = build_archive(**archive_options)
        return materialize_archive(
            archive_bytes=archive_bytes,
            project_root=self.project_root,
            contract=contract,
            runtime_manifest=runtime_manifest,
            installer_source=installer,
        )

    def test_materializes_all_six_checksum_pinned_stereo_pcm16_cues(self):
        result = self.materialize()
        self.assertEqual((result["installed"], result["alreadyCurrent"]), (6, 0))
        files = list((self.project_root / RUNTIME_ROOT).glob("*.wav"))
        self.assertEqual(len(files), 6)
        self.assertEqual(len(result["sourceRaw"]), 6)
        self.assertTrue(all(item["installedToRuntime"] is False for item in result["sourceRaw"]))
        for file in files:
            with wave.open(str(file), "rb") as wav:
                self.assertEqual((wav.getnchannels(), wav.getframerate(), wav.getsampwidth()),
                                 (2, 48000, 2))
                self.assertAlmostEqual(wav.getnframes() / 48000, 4.000229, delta=0.00004)

    def test_is_idempotent_for_all_current_checksum_matched_cues(self):
        first = self.materialize()
        second = self.materialize()
        self.assertEqual(first["installed"], 6)
        self.assertEqual((second["installed"], second["alreadyCurrent"]), (0, 6))

    def test_rejects_tampered_hash_and_wrong_channel_count_before_writing(self):
        with self.assertRaises(ValueError):
            self.materialize(tamper_name="DE_EchoTrace_Pulse.wav")
        self.assertEqual(list(self.project_root.rglob("*.wav")), [])
        with self.assertRaises(ValueError):
            self.materialize(bad_format_name="DE_EchoTrace_Pulse.wav")
        self.assertEqual(list(self.project_root.rglob("*.wav")), [])

    def test_rejects_ogg_collision_and_never_overwrites_unknown_wav(self):
        ogg = self.project_root / RUNTIME_ROOT / "DE_EchoTrace_Pulse.ogg"
        ogg.parent.mkdir(parents=True, exist_ok=True)
        ogg.write_bytes(b"existing-ogg")
        with self.assertRaises(ValueError):
            self.materialize()
        self.assertEqual(list(self.project_root.rglob("*.wav")), [])
        ogg.unlink()

        wav = self.project_root / RUNTIME_ROOT / "DE_EchoTrace_Pulse.wav"
        wav.write_bytes(b"artist-master")
        with self.assertRaises(ValueError):
            self.materialize()
        self.assertEqual(wav.read_bytes(), b"artist-master")
        self.assertEqual(len(list(self.project_root.rglob("*.wav"))), 1)

    def test_rejects_zip_traversal_and_duplicate_entries(self):
        with self.assertRaises(ValueError):
            self.materialize(add_traversal=True)
        self.assertEqual(list(self.project_root.rglob("*.wav")), [])
        with self.assertRaises(ValueError):
            self.materialize(add_duplicate=True)
        self.assertEqual(list(self.project_root.rglob("*.wav")), [])


if __name__ == "__main__":
    unittest.main()
