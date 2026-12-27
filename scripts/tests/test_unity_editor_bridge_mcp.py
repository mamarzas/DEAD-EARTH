import importlib.util
import json
import os
import pathlib
import tomllib
import unittest
from unittest import mock

SCRIPT = pathlib.Path(__file__).resolve().parents[2] / "scripts" / "bridge" / "unity_bridge_mcp.py"
SPEC = importlib.util.spec_from_file_location("unity_bridge_mcp", SCRIPT)
MODULE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(MODULE)


class FakeResponse:
    def __init__(self, value):
        self.payload = json.dumps(value).encode("utf-8")

    def __enter__(self):
        return self

    def __exit__(self, exc_type, exc, tb):
        return False

    def read(self, amount=-1):
        return self.payload[:amount]


class UnityBridgeMcpTests(unittest.TestCase):
    def setUp(self):
        self.env = mock.patch.dict(
            os.environ,
            {
                "DEAD_EARTH_UNITY_BRIDGE_TOKEN": "test-token-not-a-real-credential",
                "DEAD_EARTH_UNITY_BRIDGE_URL": MODULE.DEFAULT_BASE_URL,
            },
        )
        self.env.start()

    def tearDown(self):
        self.env.stop()

    def test_only_expected_tools_are_exposed(self):
        names = {tool["name"] for tool in MODULE.TOOLS}
        self.assertEqual(
            names,
            {
                "unity_editor_state",
                "unity_scene_hierarchy",
                "unity_selected_objects",
                "unity_recent_console",
                "unity_scene_diagnostics",
                "unity_bridge_capabilities",
            },
        )

    def test_adapter_path_does_not_collide_with_case_sensitive_tools_directory(self):
        repository_root = SCRIPT.parents[2]
        self.assertTrue(SCRIPT.is_file())
        self.assertFalse((repository_root / "tools").exists())
        self.assertTrue((repository_root / "Tools").is_dir())

    def test_project_codex_config_allows_only_the_six_read_only_tools(self):
        config_path = SCRIPT.parents[2] / ".codex" / "config.toml"
        with config_path.open("rb") as stream:
            config = tomllib.load(stream)

        server = config["mcp_servers"]["dead_earth_unity"]
        self.assertEqual(server["command"], "python")
        self.assertEqual(server["args"], ["scripts/bridge/unity_bridge_mcp.py"])
        self.assertEqual(server["env_vars"], ["DEAD_EARTH_UNITY_BRIDGE_TOKEN"])
        self.assertEqual(set(server["enabled_tools"]), {tool["name"] for tool in MODULE.TOOLS})
        self.assertEqual(server["default_tools_approval_mode"], "prompt")

    def test_rejects_non_loopback_bridge_url(self):
        with mock.patch.dict(
            os.environ,
            {"DEAD_EARTH_UNITY_BRIDGE_URL": "http://192.168.1.20:43821"},
        ):
            with self.assertRaisesRegex(ValueError, "exactly"):
                MODULE.configured_base_url()

    def test_rejects_unknown_route_even_with_valid_token(self):
        with self.assertRaisesRegex(ValueError, "allowlist"):
            MODULE.bridge_get("/v1/execute")

    def test_hierarchy_bounds_are_validated_before_network_access(self):
        opener = mock.Mock()
        with self.assertRaisesRegex(ValueError, "maxDepth"):
            MODULE.call_tool("unity_scene_hierarchy", {"maxDepth": 100}, opener=opener)
        opener.assert_not_called()

    def test_tool_call_sends_bearer_header_to_loopback(self):
        captured = {}

        def opener(request, timeout):
            captured["url"] = request.full_url
            captured["authorization"] = request.get_header("Authorization")
            captured["method"] = request.get_method()
            captured["timeout"] = timeout
            return FakeResponse({"ok": True, "isPlaying": False})

        result = MODULE.call_tool(
            "unity_scene_hierarchy",
            {"maxDepth": 2, "maxNodes": 50},
            opener=opener,
        )
        self.assertTrue(result["ok"])
        self.assertEqual(captured["authorization"], "Bearer test-token-not-a-real-credential")
        self.assertEqual(captured["method"], "GET")
        self.assertIn("maxDepth=2", captured["url"])
        self.assertEqual(captured["timeout"], 5)

    def test_mcp_initialize_and_tools_list(self):
        initialized = MODULE.handle_message(
            {"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {}}
        )
        self.assertEqual(initialized["result"]["serverInfo"]["name"], MODULE.SERVER_NAME)

        tools = MODULE.handle_message(
            {"jsonrpc": "2.0", "id": 2, "method": "tools/list"}
        )
        self.assertEqual(len(tools["result"]["tools"]), 6)

    def test_mcp_notification_has_no_response(self):
        result = MODULE.handle_message(
            {"jsonrpc": "2.0", "method": "notifications/initialized"}
        )
        self.assertIsNone(result)


if __name__ == "__main__":
    unittest.main()
