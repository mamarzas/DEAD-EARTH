# Online mode boundary

**Status: COMING SOON.** Neither player has a configured provider. Opening the menu is a local presentation action. It loads the bundled relay artwork and a short availability notice, and offers a return to the title. No network access, login, matchmaking, ready check or connection simulation is initiated. Nothing writes to the offline campaign. The test WebView manifest intentionally has no Internet permission.

## Native assembly

`Assets/Online/DeadEarth.Online.asmdef` has no engine or campaign references and is not auto-referenced. `DeadEarth.Runtime` only uses its availability strings for `TitleConsole`. All session state is in memory. There are no player IDs derived from Ajax, offline checkpoints, files or PlayerPrefs.

| Directory | Implemented responsibility |
|---|---|
| Core | Connection and failure states, protocol revision and bounded ID validation. |
| Players | Immutable display identities, bounded input intentions and server-provided poses. No client damage or score submission. |
| Lobby | Read-only roster snapshot, revision and membership checks. |
| Sessions | In-memory lifecycle reducer. Epoch invalidates callbacks after loss, close or retry. Older roster revisions and non-increasing ticks are rejected. A disabled session cannot begin. |
| Networking | Ports only: connection and leave, lobby membership, ready request, cancellable assignment request, upstream input and authoritative snapshots. No implementation, URL, SDK or transport included. |
| UI | Unavailable-state copy, no player interaction beyond back navigation. |
| Tests | Engine-independent contract cases. Synthetic inbound data in tests does not represent an active match. |

## Field edition

`FieldPlayer/src/online/contract.ts` contains an unavailable constant and independent typed interfaces for future integration. `Online.tsx` presents it. The offline menu passes no save, route or account data. This is a UI boundary, not an online implementation. The Field edition does not call the native assembly. There is no online save key.

## Future adapter requirements

Implement transport and backend separately. Authenticate players and authorize every lobby and match operation on the server. Bind each server-generated identity to its connection and match membership. Treat input, local time, camera, health and hit claims from the device as untrusted. Validate message shape, request rates, order, session membership and supported protocol before dispatch. The server must enforce movement constraints, simulation ticks, weapon cadence, hit tests, inventory, rewards and progression. Local validation serves consistency only; it is not anti-cheat.

Never bundle private credentials. Use a platform-protected identity store separate from campaign storage. Clear identity on leave/loss, dispose event subscriptions and cancel in-flight operations. Losing a connection must return to a disconnected state, never silently fall back to a locally won match. Only enable the online UI after integration tests with a real server, device network transitions and privacy review. This delivery makes no connectivity claim.