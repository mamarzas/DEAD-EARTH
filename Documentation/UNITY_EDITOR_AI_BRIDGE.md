# DEAD-EARTH — Unity 6 Local Editor Bridge

The root project is pinned to **Unity 6000.7.1f1**. This optional Editor extension provides a small, authenticated, read-only inspection API and an MCP stdio adapter for compatible local desktop clients.

It is not a built-in ChatGPT-to-Unity connection. This repository change installs tooling inside the Unity project; the user must start it in the Editor and configure a local MCP host separately.

## What it can inspect

- Unity version, active build target, active scene and play/pause/compile state.
- A bounded hierarchy snapshot of the active scene (depth 0–6, at most 500 nodes).
- Selected GameObjects, hierarchy paths and component type names.
- Up to 200 recent Console entries from the current Editor session (500 are retained in memory).
- Active-scene GameObject and missing-script counts.
- The API's read-only capability contract.

The bridge does not read arbitrary project files, search the whole disk, run C# or shell commands, add/remove components, edit assets, save scenes, change settings, trigger builds, or control Play Mode.

## Start it in Unity

1. Open the repository root in **Unity 6000.7.1f1**.
2. Wait until script compilation finishes.
3. In the top menu, select **DEAD-EARTH → AI Bridge → Local Editor Bridge**.
4. Click **Start local bridge**.
5. Copy the session token with the **Copy** button. Keep it private.
6. Leave the Unity Editor open while the MCP client is connected.

The server is stopped by default. It binds only to IPv4 loopback at 127.0.0.1:43821. A new cryptographically random bearer token is generated for each start. The token exists only in Editor memory and is discarded when stopped or when the Editor domain reloads. Use **Rotate token** to revoke the previous token.

If the port is already in use, close the other process or change the Port constant in UnityEditorBridge.cs and update the Python adapter's fixed port allowlist to match.

## Connect an MCP-compatible local client

The adapter uses only Python's standard library. Python 3.10+ is recommended.

Set these environment variables in the MCP host process:

- DEAD_EARTH_UNITY_BRIDGE_TOKEN = the copied session token.
- DEAD_EARTH_UNITY_BRIDGE_URL = http://127.0.0.1:43821 (optional; any other host, port or scheme is rejected).

Register a stdio MCP server with this command and argument:

- command: python (or the absolute path to Python on your machine)
- args: ["<absolute-repository-path>/tools/unity_bridge_mcp.py"]

Example configuration shape (adapt the outer JSON to the MCP host you use):

~~~json
{
  "mcpServers": {
    "dead-earth-unity": {
      "command": "python",
      "args": ["C:/Projects/DEAD-EARTH/tools/unity_bridge_mcp.py"],
      "env": {
        "DEAD_EARTH_UNITY_BRIDGE_TOKEN": "PASTE_THE_SESSION_TOKEN_HERE",
        "DEAD_EARTH_UNITY_BRIDGE_URL": "http://127.0.0.1:43821"
      }
    }
  }
}
~~~

Restart the MCP host after changing its configuration. The token is a local credential: do not put it in Git, an issue, a pull request, screenshots, or chat messages. The included adapter intentionally refuses non-loopback URLs and exposes only the fixed GET endpoint allowlist.

## HTTP endpoints

All endpoints require this header:

~~~http
Authorization: Bearer <session-token>
~~~

| Method | Path | Purpose |
| --- | --- | --- |
| GET | /v1/health | Bridge health |
| GET | /v1/editor/state | Editor and active-scene state |
| GET | /v1/selection | Selected GameObjects and components |
| GET | /v1/scene/hierarchy?maxDepth=3&maxNodes=200 | Bounded scene hierarchy |
| GET | /v1/console?limit=80 | Recent in-memory Console entries |
| GET | /v1/scene/diagnostics | Object and missing-script counts |
| GET | /v1/capabilities | Read-only contract |

## Security model and limits

- Explicit user start; no automatic listener on project open.
- IPv4 loopback bind and remote-address loopback check.
- Random 256-bit bearer token, in-memory only, with constant-time comparison.
- GET-only API. Request bodies, Transfer-Encoding, CORS and arbitrary routes are not accepted.
- Maximum HTTP header block: 8 KiB. Bounded queue: 64 requests. One local client is served at a time.
- Hierarchy is capped at 500 nodes and depth 6; Console retention is capped at 500 messages and responses at 200 entries.
- No arbitrary command, code, shell, file-system or asset API exists.
- Stopping the bridge revokes the token and closes its socket.

This is a local developer convenience, not a hardened network service. Do not expose the port through a proxy, tunnel, LAN binding or port-forward. Do not use a token copied from someone else's machine.

## Validation boundary

The Python adapter has unit tests in scripts/tests. The Unity C# extension must still be compiled and exercised by the pinned Unity Editor. Repository CI can run the Unity EditMode/PlayMode job only when the repository's Unity license secrets are configured. A successful Python test run is not evidence that the Unity Editor assembly compiled or that an Editor session accepted a local connection.
