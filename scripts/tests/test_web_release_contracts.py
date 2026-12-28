import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


class WebReleaseContractTests(unittest.TestCase):
    def test_web_build_uses_the_canonical_full_scene_catalogue(self):
        field_build = source("Assets/Editor/FieldBuild.cs")
        self.assertIn('MenuItem("DEAD-EARTH/Build Web release (WebGL)")', field_build)
        web_method = field_build[field_build.index("private static void BuildWebGL()"):]
        self.assertIn("GetValidatedBuildScenes()", web_method)
        self.assertIn("activeBuildTarget != BuildTarget.WebGL", web_method)
        self.assertNotIn("SwitchActiveBuildTarget(", web_method)
        self.assertIn("target = BuildTarget.WebGL", web_method)
        self.assertIn('PlayerSettings.WebGL.template = "PROJECT:DeadEarth"', web_method)
        settings = source("ProjectSettings/EditorBuildSettings.asset")
        scenes = re.findall(r"path:\s*(Assets/Scenes/[^\r\n]+\.unity)", settings)
        self.assertEqual(16, len(scenes))
        self.assertEqual(16, len(set(scenes)))
        self.assertIn("Assets/Scenes/MainMenu.unity", scenes)
        for mission in (
            "Chapter01", "Mission0102", "Mission0103", "Mission0201", "Mission0202",
            "Mission0203", "Mission0301", "Mission0302", "Mission0303", "Mission0401",
            "Mission0402", "Mission0403", "Mission0501", "Mission0502", "Mission0503",
        ):
            self.assertIn("Assets/Scenes/" + mission + ".unity", scenes)

    def test_web_player_settings_are_compressed_cached_and_single_managed_thread(self):
        field_build = source("Assets/Editor/FieldBuild.cs")
        web_method = field_build[field_build.index("private static void BuildWebGL()"):]
        for contract in (
            "WebGLCompressionFormat.Brotli",
            "decompressionFallback = false",
            "dataCaching = true",
            "nameFilesAsHashes = true",
            "threadsSupport = false",
            "maximumMemorySize = 2048",
        ):
            with self.subTest(contract=contract):
                self.assertIn(contract, web_method)

    def test_web_saves_do_not_schedule_managed_worker_threads(self):
        save = source("Assets/Scripts/Save/AdventureSaveSystem.cs")
        branch = save.index("#if UNITY_WEBGL && !UNITY_EDITOR")
        alternate = save.index("#else", branch)
        web_branch = save[branch:alternate]
        self.assertIn("WriteSavePayload(payload, savePath, recoverFromBackup)", web_branch)
        self.assertIn("DeadEarthWebStorageBridge.SyncPersistentData()", web_branch)
        self.assertNotIn("Task.Run(", web_branch)
        self.assertIn("Task.Run(", save)

    def test_unity_6000_7_automatically_persists_browser_saves_and_settings(self):
        template = source("Assets/WebGLTemplates/DeadEarth/index.html")
        save = source("Assets/Scripts/Save/AdventureSaveSystem.cs")
        settings = source("Assets/Scripts/Settings/GameSettingsService.cs")
        self.assertIn("autoSyncPersistentDataPath: true", template)
        self.assertIn("Application.persistentDataPath", save)
        self.assertIn("Application.persistentDataPath", settings)
        self.assertNotIn("Task.Run(", save[save.index("#if UNITY_WEBGL && !UNITY_EDITOR"):save.index("#else", save.index("#if UNITY_WEBGL && !UNITY_EDITOR"))])

    def test_webgl_supports_browser_keyboard_mouse_and_simultaneous_touch(self):
        inputs = source("Assets/Scripts/Input/MobileInputService.cs")
        self.assertIn("#if UNITY_EDITOR || UNITY_STANDALONE || UNITY_WEBGL", inputs)
        self.assertIn("UnityEngine.WebGLInput.captureAllKeyboardInput = false", inputs)
        self.assertGreaterEqual(inputs.count("touchCapable |= UnityEngine.Input.touchSupported"), 2)

    def test_template_waits_for_a_gesture_and_surfaces_build_failures(self):
        template = source("Assets/WebGLTemplates/DeadEarth/index.html")
        self.assertIn("INITIALIZE FIELD OPERATION", template)
        self.assertIn("initializeBrowserAudioGesture()", template)
        self.assertIn("createUnityInstance(canvas, config", template)
        self.assertIn("showError", template)
        self.assertIn('getContext("webgl2")', template)
        self.assertIn("SetFullscreen(1)", template)

    def test_hosting_and_local_preview_send_brotli_and_wasm_headers(self):
        vercel = json.loads(source("Web/vercel.json"))
        server = source("scripts/serve_webgl.py")
        serialized = json.dumps(vercel)
        self.assertIn("Content-Encoding", serialized)
        self.assertIn('"value": "br"', serialized)
        self.assertIn('"value": "application/wasm"', serialized)
        self.assertIn('self.send_header("Content-Encoding", "br")', server)
        self.assertIn("application/wasm", server)

    def test_release_docs_do_not_claim_a_prebuilt_or_verified_web_player(self):
        readme = source("Web/README.md")
        parity = source("Documentation/WEB_RELEASE_AND_PARITY.md")
        self.assertIn("A compiled Unity WebGL player is not included", readme)
        self.assertIn("not yet a compiled or verified browser release", parity)
        self.assertIn("only Chapter 01 missions 01-01, 01-02 and 01-03", readme)


if __name__ == "__main__":
    unittest.main()
