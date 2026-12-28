# Ajax Reference Images

This folder is the reserved repository location for the canonical Ajax visual references.

## Intake status

See [ReferenceManifest.json](ReferenceManifest.json). It records the four source attachments, their actual encoded formats, dimensions, byte sizes and SHA-256 fingerprints. **The image binaries are not yet present in this GitHub branch.** The manifest alone is not the images; upload the byte-identical source files here and verify every SHA-256 before using this folder as the shared source of truth.

The source extensions are misleading for three images: the files named `1000066293.webp`, `1000066297.webp` and `1000066287.png` decode as JPEG. Use the corrected target `.jpg` names from the manifest so GitHub and asset tools identify their real format.

## Model input order

Use the separate front, profile and rear photographs in this order for a 3-view model run:
1. `Ajax_Reference_Front.jpg`
2. `Ajax_Reference_Profile.jpg`
3. `Ajax_Reference_Back.jpg`

Keep `Ajax_Reference_Turnaround.jpg` for review only. It repeats a profile view and is not verified as four orthogonal cardinal views.

The source photographs represent one immutable Ajax identity. Preserve the face, beard, heart tattoo, neck and forearm tattoos, body proportions, camouflage uniform and all tactical equipment. Do not apply symmetry, retopology, decimation, remeshing, texture rebaking or LOD reduction without explicit approval.
