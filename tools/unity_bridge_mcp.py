#!/usr/bin/env python3
"""Read-only MCP stdio adapter for the DEAD-EARTH Unity Editor bridge."""
from __future__ import annotations

import json
import os
import sys
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode, urlsplit
from urllib.request import Request, urlopen

SERVER_NAME = "dead-earth-unity-editor"
SERVER_VERSION = "1.0.0"
DEFAULT_BASE_URL = "http://127.0.0.1:43821"

TOOLS = [
    {"name": "unity_editor_state", "description": "Read Unity version, active scene, play/pause state, compile state and render pipeline.",
     "inputSchema": {"type": "object", "properties": {}, "additionalProperties": False}},
    {"name": "unity_scene_hierarchy", "description": "Read a bounded hierarchy snapshot of the active Unity scene.",
     "inputSchema": {"type": "object", "properties": {
         "maxDepth": {"type": "integer", "minimum": 0, "maximum": 6, "default": 3},
         "maxNodes": {"type": "integer", "minimum": 1, "maximum": 500, "default": 200}},
         "additionalProperties": False}},
    {"name": "unity_selected_objects", "description": "Read selected GameObjects, hierarchy paths and component type names.",
     "inputSchema": {"type": "object", "properties": {}, "additionalProperties": False}},
    {"name": "unity_recent_console", "description": "Read recent in-memory Unity Console log entries captured during this Editor session.",
     "inputSchema": {"type": "object", "properties": {
         "limit": {"type": "integer", "minimum": 1, "maximum": 200, "default": 80}},
         "additionalProperties": False}},
    {"name": "unity_scene_diagnostics", "description": "Count active-scene GameObjects and missing MonoBehaviour scripts without modifying the scene.",
     "inputSchema": {"type": "object", "properties": {}, "additionalProperties": False}},
    {"name": "unity_bridge_capabilities", "description": "Describe bridge endpoints and security boundaries.",
     "inputSchema": {"type": "object", "properties": {}, "additionalProperties": False}},
]

TOOL_ROUTES = {
    "unity_editor_state": ("/v1/editor/state", ()),
    "unity_scene_hierarchy": ("/v1/scene/hierarchy", ("maxDepth", "maxNodes")),
    "unity_selected_objects": ("/v1/selection", ()),
    "unity_recent_console": ("/v1/console", ("limit",)),
    "unity_scene_diagnostics": ("/v1/scene/diagnostics", ()),
    "unity_bridge_capabilities": ("/v1/capabilities", ()),
}


def configured_base_url() -> str:
    """Accept only the bridge's fixed IPv4 loopback address and port."""
    base_url = os.environ.get("DEAD_EARTH_UNITY_BRIDGE_URL", DEFAULT_BASE_URL).rstrip("/")
    parsed = urlsplit(base_url)
    try:
        valid_port = parsed.port == 43821
    except ValueError:
        valid_port = False
    if (parsed.scheme != "http" or parsed.hostname != "127.0.0.1" or not valid_port
            or parsed.username is not None or parsed.password is not None
            or parsed.path not in ("", "/") or parsed.query or parsed.fragment):
        raise ValueError("Bridge URL must be exactly http://127.0.0.1:43821")
    return DEFAULT_BASE_URL


def bridge_get(path: str, query: dict | None = None, opener=None) -> dict:
    token = os.environ.get("DEAD_EARTH_UNITY_BRIDGE_TOKEN", "")
    if not token:
        raise RuntimeError("DEAD_EARTH_UNITY_BRIDGE_TOKEN is not set")
    if path not in {
        "/v1/health", "/v1/editor/state", "/v1/scene/hierarchy",
        "/v1/selection", "/v1/console", "/v1/scene/diagnostics",
        "/v1/capabilities",
    }:
        raise ValueError("Endpoint is not in the local read-only allowlist")

    base_url = configured_base_url()
    suffix = "?" + urlencode(query) if query else ""
    request = Request(
        base_url + path + suffix,
        headers={"Authorization": "Bearer " + token, "Accept": "application/json", "Connection": "close"},
        method="GET",
    )
    open_request = opener or urlopen
    try:
        with open_request(request, timeout=5) as response:
            payload = response.read(2_000_001)
            if len(payload) > 2_000_000:
                raise RuntimeError("Unity bridge response exceeded the 2 MB safety limit")
            decoded = json.loads(payload.decode("utf-8"))
    except HTTPError as exc:
        raise RuntimeError("Unity bridge returned HTTP " + str(exc.code)) from None
    except URLError:
        raise RuntimeError(
            "Cannot reach Unity Editor. Open the project, start the Local Editor Bridge, "
            "and check that the session token is current."
        ) from None
    except (UnicodeDecodeError, json.JSONDecodeError):
        raise RuntimeError("Unity bridge returned invalid JSON") from None

    if not isinstance(decoded, dict) or decoded.get("ok") is False:
        code = decoded.get("error", "unknown_error") if isinstance(decoded, dict) else "invalid_response"
        raise RuntimeError("Unity bridge error: " + str(code))
    return decoded


def _validated_args(name: str, arguments: dict) -> dict:
    if not isinstance(arguments, dict):
        raise ValueError("Tool arguments must be an object")
    if name not in TOOL_ROUTES:
        raise ValueError("Unknown tool")

    if name == "unity_scene_hierarchy":
        depth = arguments.get("maxDepth", 3)
        nodes = arguments.get("maxNodes", 200)
        if isinstance(depth, bool) or not isinstance(depth, int) or not 0 <= depth <= 6:
            raise ValueError("maxDepth must be an integer from 0 to 6")
        if isinstance(nodes, bool) or not isinstance(nodes, int) or not 1 <= nodes <= 500:
            raise ValueError("maxNodes must be an integer from 1 to 500")
        return {"maxDepth": depth, "maxNodes": nodes}

    if name == "unity_recent_console":
        limit = arguments.get("limit", 80)
        if isinstance(limit, bool) or not isinstance(limit, int) or not 1 <= limit <= 200:
            raise ValueError("limit must be an integer from 1 to 200")
        return {"limit": limit}

    if arguments:
        raise ValueError("This tool takes no arguments")
    return {}


def call_tool(name: str, arguments: dict, opener=None) -> dict:
    if name not in TOOL_ROUTES:
        raise ValueError("Unknown tool: " + str(name))
    safe_arguments = _validated_args(name, arguments)
    path, _ = TOOL_ROUTES[name]
    return bridge_get(path, safe_arguments, opener=opener)


def handle_message(message: dict, opener=None):
    """Handle one newline-delimited JSON-RPC/MCP message."""
    if not isinstance(message, dict) or message.get("jsonrpc") != "2.0":
        return {"jsonrpc": "2.0", "id": message.get("id") if isinstance(message, dict) else None,
                "error": {"code": -32600, "message": "Invalid JSON-RPC request"}}

    method = message.get("method")
    request_id = message.get("id")
    params = message.get("params") or {}

    if method == "notifications/initialized":
        return None
    if method == "initialize":
        requested = params.get("protocolVersion", "2024-11-05")
        return {"jsonrpc": "2.0", "id": request_id, "result": {
            "protocolVersion": requested, "capabilities": {"tools": {}},
            "serverInfo": {"name": SERVER_NAME, "version": SERVER_VERSION},
            "instructions": (
                "Read-only Unity Editor inspection. Start the bridge manually inside Unity. "
                "No scene or asset mutation, code execution, build, or play-mode controls are exposed."
            )}}
    if method == "ping":
        return {"jsonrpc": "2.0", "id": request_id, "result": {}}
    if method == "tools/list":
        return {"jsonrpc": "2.0", "id": request_id, "result": {"tools": TOOLS}}
    if method == "tools/call":
        name = params.get("name", "")
        arguments = params.get("arguments") or {}
        try:
            result = call_tool(name, arguments, opener=opener)
            return {"jsonrpc": "2.0", "id": request_id, "result": {
                "content": [{"type": "text", "text": json.dumps(result, ensure_ascii=False, indent=2)}],
                "isError": False}}
        except Exception as exc:
            return {"jsonrpc": "2.0", "id": request_id, "result": {
                "content": [{"type": "text", "text": str(exc)}], "isError": True}}

    if request_id is None:
        return None
    return {"jsonrpc": "2.0", "id": request_id,
            "error": {"code": -32601, "message": "Method not found"}}


def main() -> int:
    """Run MCP stdio transport. Stdout is reserved for protocol messages."""
    for raw_line in sys.stdin:
        line = raw_line.strip()
        if not line:
            continue
        try:
            response = handle_message(json.loads(line))
            if response is not None:
                sys.stdout.write(json.dumps(response, ensure_ascii=False, separators=(",", ":")) + "\n")
                sys.stdout.flush()
        except json.JSONDecodeError:
            response = {"jsonrpc": "2.0", "id": None,
                        "error": {"code": -32700, "message": "Parse error"}}
            sys.stdout.write(json.dumps(response, separators=(",", ":")) + "\n")
            sys.stdout.flush()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
