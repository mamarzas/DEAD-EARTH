# Ajax 3D Pipeline — Hosted Model and Intake Update (2026-12-28)

## Hosted multi-view model found in the connected provider

A live model-catalog audit found **Hunyuan 3D v3.1 Image to 3D** in the connected Higgsfield provider. Unlike the local single-image Microsoft TRELLIS.2 path, this hosted model explicitly accepts **1–8 images** in this order: front, back, left, right, top, bottom, left-front, right-front. It advertises PBR maps and up to 1.5 million faces. This is the best currently executable *technical candidate* found for a new multi-view experiment, subject to visual QA and the provider's commercial-use/data terms.

The three individual source views have now been uploaded to the connected provider's media storage:
- Front media ID: `44cd9744-be77-4c0c-b5f3-6ae34f976931`
- Back media ID: `ff4617f8-ab32-4c03-81d4-e569c8f722b0`
- Profile media ID: `4ce92ad6-b7de-4cf5-b602-50f875be0062`

The composite turnaround is deliberately excluded from generation input because it repeats the profile and is a QA contact sheet, not a verified orthogonal view.

A real price preflight was completed for Hunyuan v3.1, with 1,500,000 requested faces and PBR enabled: **27 credits**. The selected Higgsfield workspace has **2 credits**, so this run is unaffordable. No model-generation job was submitted. Do not retry until credits or another authorized provider balance are available.

## Historical Ajax model recovery

The historical generation is not missing from the Higgsfield generation history. It was rediscovered via the completed-generation history:
- Original Tripo H3.1 job: `95371f91-1c40-4163-96c4-c6008ad8e949`
- Rigged Meshy/Higgsfield job: `5c51edd7-76bb-4fd3-945a-c14aa9a82321`
- Rigged result: `https://d8j0ntlcm91z4.cloudfront.net/user_3JtD94FKMKgTaCZUmE6EppR4DAv/hf_20261221_024901_5c51edd7-76bb-4fd3-945a-c14aa9a82321.glb`
- Recorded charge for the rigging job: 8 credits.
- Rig request settings: 1.71 m, humanoid rig, animation action 30 (walk).

The connected Makemancer workspace's search did not return this asset and its task lookup rejected the historical job ID; the Higgsfield generation history independently confirms it exists and is completed. This is a provider-account visibility issue, not evidence that the file does not exist. The GLB itself has not yet been downloaded, structurally inspected or Unity-validated.

## Current exact blockers

1. Hunyuan v3.1 quote is 27 credits; workspace balance is 2.
2. External model-host DNS resolution failed in the execution container, preventing direct download of the historical GLB.
3. The four reference binaries are not yet committed to this GitHub branch; only the SHA-256 manifest and intake instructions are committed.
4. Unity Editor, PlayMode and Android device validation are unavailable in the current connected environment.

The previously committed TRELLIS Studio research remains a useful self-hosted alternative, but its local GPU/runtime and third-party model-license requirements make it a separate deployment project. The hosted Hunyuan v3.1 route is a better direct fit for the current three-view intake once its cost and provider terms are cleared.
