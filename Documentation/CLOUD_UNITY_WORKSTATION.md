# DEAD-EARTH — Cloud Unity Workstation

**Status:** implementation package prepared on `feature/cloud-unity-workstation-2026-12-28`; a real Windows/GPU host has not yet been provisioned or exercised.

## Objective

Provide a real, interactive Unity Editor for DEAD-EARTH on a cloud Windows machine. The workstation must be able to open the canonical Unity project, import its assets, enter and exit Play Mode, verify that the game loop advances, capture the Game View, and stream the desktop to the user's phone. This is deliberately more than a CI test runner.

## Verified project contract

The canonical repository is `mamarzas/DEAD-EARTH`; `DEAD-EARTH-ASSET-STAGING` is not a source of truth. At the inspected main snapshot:

- `ProjectSettings/ProjectVersion.txt` pins Unity **6000.7.1f1**.
- `Packages/manifest.json` pins Universal Render Pipeline **17.7.0**.
- Pinned URP version is **URP 17.7.0**.
- The game is an offline, single-player third-person survival thriller for Android. The **Chapter 01 playable vertical slice** is the first runtime milestone; this workstation does not authorize changes to story canon or a claim that the full game is already playable.
- `Documentation/UNITY_EDITOR_AI_BRIDGE.md` describes an existing bearer-token, loopback-only, read-only bridge on port `43821`. It is useful for safe inspection, but it does not edit content, build, start/stop Play Mode, or drive runtime input. Keep it intact; do not treat it as the new live-control layer.
- Unity and Android Editor execution have not been independently proven by the current CI baseline. The latest main run checked during this work failed in GitHub Actions at Checkout, so Roslyn and repository invariant steps were skipped and the Unity/Android job was skipped. This is an infrastructure checkout failure, not evidence that the C# project compiles or fails to compile.

## Proposed host

**Recommended first host: Shadow PC Pro — Expert Pro (Europe).** The current official offer lists Windows 11, NVIDIA Quadro RTX 6000 with 24 GB VRAM, 12 vCPU Intel Xeon, 41 GB RAM, and a Pro-tier storage allocation that Shadow lists as 768 GB total; its separate hardware specification page describes 256 GB SSD plus 512 GB HDD, so confirm the exact SSD/HDD allocation at checkout before choosing where to place `Library/`. The live promotion displays €56.24/month equivalent on the one-year plan (regular listed price €74.99/month). Shadow states that subscription periods are paid in advance in one payment and auto-renew for the same duration at the then-current standard price unless cancelled. The current new-customer promotion is advertised through January 4, 2027 at 17:00 Paris time in eligible markets; confirm eligibility, full upfront total, VAT and renewal terms at checkout before accepting. This is a hardware recommendation, not a purchase or signup.

The 41 GB RAM tier is preferred over a 28 GB tier for heavy Unity imports, URP editor work and large environments. The bootstrap requires at least 120 GB free on the chosen project volume before cloning and importing. Keep the Git checkout, Unity Editor, Unity download cache and project `Library/` on SSD. Shadow Pro currently advertises 210 hours/month, an 8-hour maximum session and a 120-minute idle timeout; the separate Always On option changes the cost and usage model and is not included by default.

**Always On is optional and intentionally excluded from the initial setup.** Shadow advertises it as a 24/7 workstation feature, but it changes the recurring cost profile. Do not enable it until the exact add-on price, fair-use/session limits and billing terms are accepted. A persistent always-on machine is not the same thing as a reliable Agent scheduler; use a separate orchestrator only after the machine is stable.

## User access from a phone

Shadow PC supports its mobile app on Android/iOS and also offers browser access through `pc.shadow.tech` on Chromium browsers. The browser stream is currently early access and has limitations; use the official Android app for primary operation when possible. A Bluetooth keyboard/mouse or controller is strongly recommended for Editor work. Browser mode supports streaming up to 1440p/60Hz according to the current help page; network stability and H.264 hardware decoding affect the experience.

## Control architecture

```text
Codex CLI + official Unity Agent plugin
            (runs locally on the Shadow workstation)
                       │ local process / MCP stdio
                       ▼
             Unity CLI (official)
                       │ local 127.0.0.1 only
                       ▼
          Unity Pipeline package
                       │
                       ▼
         Unity Editor 6000.7.1f1
              │             │
              ▼             ▼
        Edit/Inspect      Play Mode
              │             │
              └──────┬──────┘
                     ▼
             Game View / Runtime
                     │
          local screenshot or stream
                     │
                     ▼
            Shadow stream to phone
```

Unity's current documentation uses Unity CLI + `com.unity.pipeline` as the supported replacement for the deprecated in-Editor AI Assistant MCP server. The CLI has direct Editor commands (`unity command ...`, including `unity command script eval`) and an MCP server (`unity mcp`). Keep the CLI, MCP client and Editor on the same Shadow machine. Do not expose Pipeline ports through a public endpoint, LAN binding, reverse proxy, Vercel tunnel, Railway tunnel, or SSH port forwarding. Current Pipeline versions bind to `127.0.0.1` and require an auth token; older versions before 0.8.0 could bind every interface, so accept only 0.8.0+ and verify the binding.

Unity CLI is free and separate from Unity AI. The Unity Editor still requires the user's own valid Unity sign-in/license for their usage tier. Codex CLI authenticates with the user's ChatGPT account; it runs on the same Shadow machine as Unity, so its local Pipeline connection is available without exposing an Editor port. Never commit Unity credentials, tokens, license files, or Cloud session state to this repository.

## Bootstrap workflow

The bootstrap is intentionally separate from cloud subscription creation. It provisions software only after the user has created and signed into the Windows workstation.

1. Create a Shadow PC Pro workstation in the EU. Expert Pro is the recommended option for the 41 GB RAM / 24 GB VRAM envelope. Verify the actual GPU, RAM, free disk and plan limits in the Shadow console before importing the project. Do not buy extra storage or Always On automatically.
2. Open the Shadow desktop from the official Android app. Attach a Bluetooth keyboard and mouse if available. In Windows, open **PowerShell** as the normal user (administrator elevation is requested by winget only when necessary).
3. Download the bootstrap from this feature branch. Save it first, inspect it, and verify its SHA-256 against the value recorded in this document after this branch commit. Then execute it once with all desired switches. Do not clone the project first; the script clones the exact branch itself.

   ```powershell
   $uri = 'https://raw.githubusercontent.com/mamarzas/DEAD-EARTH/feature/cloud-unity-workstation-2026-12-28/Tools/CloudUnityWorkstation/Initialize-CloudUnityWorkstation.ps1'
   $bootstrap = Join-Path $env:TEMP 'Initialize-CloudUnityWorkstation.ps1'
   Invoke-WebRequest -Uri $uri -OutFile $bootstrap
   Get-FileHash -LiteralPath $bootstrap -Algorithm SHA256
   # Compare the hash with the SHA-256 recorded below before running.
   & $bootstrap -InstallAndroidModule -InstallPipeline -InstallCodex
   ```

4. The bootstrap checks Windows, RAM, GPU and disk; installs Git, Git LFS and Unity CLI; clones only `feature/cloud-unity-workstation-2026-12-28`; fetches LFS only beneath `Assets/**`; verifies the pinned Unity `6000.7.1f1` and URP `17.7.0`; installs the Editor plus Android build support; opens the project; waits for readiness; signs into Unity; installs `com.unity.pipeline`; and installs Codex CLI plus the official Unity agent plugin. It then requests ChatGPT sign-in for Codex. Both sign-in steps are interactive and must be completed by the user in the Shadow session.
5. The initial Unity import may take several minutes. Resolve only dialogs that arise from the actual project. If Unity opens in Safe Mode, shows compile errors, or asks to upgrade the project/packages, stop and inspect before proceeding. Do not upgrade Unity, URP, packages or render settings merely to silence a prompt.
6. After setup, review `git status --short` and `git diff -- Packages/manifest.json Packages/packages-lock.json`. The Pipeline installer updates the project manifest/lock locally. Review that precise package change and commit it on this feature branch only after the first Editor import and package load are clean. The bootstrap deliberately does not commit or push anything. Do not rerun the initializer after Pipeline has changed the worktree; it refuses dirty trees as a safety measure.
7. Start Codex from the repository root in PowerShell (`codex`). The official Unity plugin and Unity Pipeline skill are installed on the same machine as the Editor. Start with `Documentation/CLOUD_UNITY_AGENT_FIRST_RUN.md`; this instructs the agent to inspect the real Chapter 01 startup flow before starting the game and to preserve all authored content. Keep approval prompts enabled. Do not use `--full-auto` or unrestricted/dangerous mode.
8. The `Tools/CloudUnityWorkstation/Start-PlayMode.ps1` helper is a guarded smoke-start tool for the *currently open* scene. It refuses to take over another user's Play Mode session, checks Safe Mode, stores the original `autoTick`, turns it on if needed, enters Play Mode, waits for `Time.frameCount` to advance and captures the Game View under ignored `Temp/CloudPlayMode/`. It leaves the game running for the user to play through the Shadow stream. It does not choose or invent the game's startup scene.
9. When finished, run `Tools/CloudUnityWorkstation/Stop-PlayMode.ps1`. It stops only the managed session and restores the previous `autoTick` value. If an Editor dialog or domain reload blocks a command, inspect the Editor first; never repeat a mutating command blindly after a timeout.

**Important limitation:** this ChatGPT mobile conversation does not itself get a network route into the Shadow machine's `127.0.0.1` Unity Pipeline endpoint. Codex is the local Unity operator on Shadow; the Shadow app streams the Editor/game to the phone. Do not attempt to turn the loopback API into a public chat endpoint.

### Bootstrap SHA-256

`Initialize-CloudUnityWorkstation.ps1`: `46c2956c4d8c4bffb4d0f3f38ac7f29321c556d080cbc7d3d9d412d72d27b2cb` (SHA-256). Recompute with `Get-FileHash` after downloading; do not execute if it differs.

### Commands useful for investigation

```powershell
unity --version
unity editors --installed
unity auth status
unity wait ready --project-path C:\DEAD-EARTH
unity pipeline editors --json
unity command --detail full --format json --project-path C:\DEAD-EARTH
unity command console status --project-path C:\DEAD-EARTH
unity command editor.playmode start --project-path C:\DEAD-EARTH
unity status --format json --project-path C:\DEAD-EARTH
unity command capture game_view --project-path C:\DEAD-EARTH --output-path Temp/CloudPlayMode/manual.png
unity command console get --project-path C:\DEAD-EARTH --tail 50 --level error
```

Use the exact flags published by `unity command <group>` for the installed Pipeline version. Do not blindly replay a command after a timeout: a timed-out Editor command may already have run.

## Git LFS / checkout risk

The repository currently has an observed GitHub Actions checkout failure; downstream validation was skipped. The bootstrap avoids reproducing the entire failed checkout path:

- `GIT_LFS_SKIP_SMUDGE=1` is active only during clone.
- LFS fetch is constrained to `Assets/**`, the actual Unity project tree.
- `AssetStaging/` and its quarantined sources are not fetched or reintroduced as project assets.
- The script scans `.bytes`, `.fbx` and `.glb` files under `Assets/` for remaining LFS pointer text and stops before Unity opens if any are unresolved.

Do not broaden this fetch to `**` just to make the clone quiet. Diagnose missing objects individually, preserve quarantine boundaries, and use only canonical runtime asset files.

## Agent trust and repository guardrails

- Use one isolated checkout on `feature/cloud-unity-workstation-2026-12-28`; never run an agent against `main` or a sibling worktree's open Editor.
- Ensure the worktree is clean before starting an agent. The initializer refuses dirty or mismatched checkouts, and it never runs `git reset`, `git clean`, commits, pushes or branch switches.
- The agent's Unity Pipeline access is privileged: it can run arbitrary C# and modify project assets. Use approval prompts, review diffs, and never permit direct pushes to protected branches.
- Preserve `.meta` GUIDs, asset IDs, saved scene data, Ajax visual data, model bytes, campaign lore and persistent world/save identifiers.
- Preserve the existing read-only bridge on port 43821. It remains separate; do not tunnel it.
- Start with read-only scene inventory, active scene and Console inspection. Only then carry out a bounded Chapter 01 runtime smoke session. Do not create a new gameplay scene or change narrative canon as part of workstation setup.
- Do not commit generated screenshots, `Library/`, `Temp/`, local CLI auth, LFS caches, logs, or machine-specific state.

## Acceptance gates

| Gate | Required evidence | Current state |
|---|---|---|
| Windows GPU host | Windows 11, RTX adapter, RAM ≥32 GB, ≥120 GB free SSD | Not provisioned |
| Exact Editor | `unity editors --installed` reports 6000.7.1f1 | Not run |
| Canonical root | `Assets/`, manifest, ProjectVersion all present and versions match | Verified in GitHub; not imported on a host |
| LFS assets | `Assets/**/*.bytes/.fbx/.glb` are actual payloads, not LFS pointers | Not run on host |
| Pipeline local service | `unity pipeline editors --json` reports installed and ready | Not installed |
| Play Mode entry | Editor state proves Play Mode entered | Not run |
| Game loop | `Time.frameCount` changes via `job wait` | Not run |
| Visual output | Game View capture exists and is inspected | Not run |
| Runtime health | Console errors inspected; FPS/frame time, memory and GPU validated against Chapter 01 target | Not run |
| Phone access | User can connect through Shadow app/browser and see/control stream | Not provisioned |

A successful static script-contract test is not a Unity build, import, Play Mode, runtime, or performance validation. No such Unity runtime result is claimed by this branch.

## Costs and blockers

The preparation PR must not be merged until the live workstation gates (Editor import, Pipeline connection, Play Mode, frame advancement and inspected Game View) have been proven. The setup files can be reviewed and iterated on safely before then.

The current Shadow EU promotion is a one-year commercial commitment; this repository work has not purchased or provisioned it. The exact checkout subtotal and any Always On add-on must be checked before the user authorizes the transaction. Once the Shadow account exists, the branch scripts prepare the Windows workstation; Unity login/license acceptance remains the user's own interactive step. No persistent Agent loop is active until an AI client is installed and an orchestrator is separately configured.

## References

- [Unity CLI: install and open projects](https://docs.unity.com/en-us/unity-cli/use-unity-cli)
- [Unity Pipeline package installation](https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package)
- [Unity CLI replacing the deprecated in-Editor MCP server](https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli)
- [Unity CLI security and best practices](https://docs.unity.com/en-us/unity-cli/unity-cli-security)
- [Shadow Pro EU offers](https://shadow.tech/eu/pro/offers/)
- [Shadow mobile/browser support](https://support.shadow.tech/hc/en-us/articles/32731806257297-How-to-use-Shadow-PC-in-your-browser)
