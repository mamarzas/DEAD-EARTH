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

## Connect ChatGPT Desktop / Codex on the same computer

The adapter uses only Python's standard library. Python 3.10+ is recommended.

**This integration must run on the computer that is running the Unity Editor.** The bridge is bound to that computer's loopback interface; it is not reachable from an Android phone or another computer.

### Project configuration included in this branch

This branch includes `.codex/config.toml`. A supported ChatGPT Desktop app / Codex host can load this project-scoped MCP entry when the repository is opened as a trusted project. It launches the adapter from the repository root and forwards only the token environment variable. The six read-only tools are explicitly allowlisted and calls use prompt approval.

1. Open the repository root in a supported ChatGPT Desktop app, Codex CLI, or IDE extension.
2. Mark/trust this repository if the client asks.
3. In the Unity Editor, start the Local Editor Bridge and copy its session token.
4. Set `DEAD_EARTH_UNITY_BRIDGE_TOKEN` in the local environment used to launch the MCP host. Do not write the token into `.codex/config.toml`.
5. Restart the ChatGPT Desktop app / Codex host so it reads the project config and the environment variable.
6. Confirm the MCP server appears in Settings → MCP servers (or use `/mcp` in a supported ChatGPT Desktop app composer / Codex TUI). Try the `unity_editor_state` tool first.

If the command `python` is not available on PATH, edit the local project MCP entry or add the server manually using the full path to Python. On some systems the executable is named `python3` or `py`.

### Manual setup in ChatGPT Desktop

The official desktop setup path is Settings → MCP servers → Add server. Choose **STDIO**, set the command to `python`, and the argument to the absolute path `<absolute-repository-path>/scripts/bridge/unity_bridge_mcp.py`. Add environment variable `DEAD_EARTH_UNITY_BRIDGE_TOKEN` with the current token shown by the Unity Editor window, save, then restart the app. Use the same computer for Unity and the MCP host.

### Codex CLI alternative

From the repository root, after setting `DEAD_EARTH_UNITY_BRIDGE_TOKEN` in the shell environment, the project-scoped config is loaded by trusted Codex projects. Check it with `codex mcp list`; in the TUI use `/mcp`.

### Important ChatGPT surface limitation

This does **not** make this Android ChatGPT conversation control the Unity Editor. OpenAI's current documentation says custom MCP connections in ChatGPT web are configured as remote HTTPS servers / supported tunnels, and custom MCP connections are not supported on ChatGPT mobile. The local STDIO route in this repository is for supported desktop/Codex clients on the same computer. A separate remote deployment/tunnel would be required for ChatGPT web, and this project intentionally does not expose its local editor port to the internet. See the [official MCP guide](https://learn.chatgpt.com/docs/extend/mcp) and [ChatGPT custom MCP availability](https://help.openai.com/en/articles/12584461-connecting-custom-mcp-servers-in-chatgpt).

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
