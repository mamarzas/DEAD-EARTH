# Mobile Character LOD Regeneration

This workflow is deliberately **manual-dispatch only** and refuses to write to
`main`. Dispatch it on a reviewed feature branch only, with
`confirm_regeneration=true`. It hydrates canonical LFS model sources outside
the quarantined third-party source-package archive, runs the pinned Blender
4.5.16 generator, reruns the current-runtime asset contract tests, and commits
only the six Mobile payloads, deterministic importer sidecars and measured
per-family manifest/report files.

It does not change the canonical campaign scene, Ajax, source master files,
weapon assets, AssetStaging quarantine, Unity package locks or project settings.
The generator/audit evidence is source-pipeline evidence; Unity import,
EditMode/PlayMode and Android device validation remain separate production gates.
