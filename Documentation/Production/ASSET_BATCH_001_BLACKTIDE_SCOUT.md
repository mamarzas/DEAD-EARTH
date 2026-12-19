# Asset Batch 001 — BLACKTIDE Scout

Status: generated source + 3D candidate; NOT YET ACCEPTED FOR PRODUCTION  
Target: Unity 6000.7.1f1 / Android / URP  
Protagonist: excluded.

## Source concept

- Asset ID: ENM-BT-SCOUT-001
- Role: first hostile patrol archetype; radio-equipped light patrol.
- Visual identity: salt-weathered dark slate ripstop, faded olive plate carrier, asymmetric shoulder radio, coiled cable, diagonal chest strap, scratched ceramic inserts, worn polymer, muted rescue-orange marker, anonymous face covering.
- Image model: Creative Claw / Nano Banana 3, 2K PNG.
- Generated source: https://cdn.creativeclaw.co/u/a2a2aea8/images/a20ed966-175b-4863-b325-0005a595d17c.png
- Source job: 6dcb6f2b-96d9-4700-89f1-fe4a48fb4374

## 3D candidate

- Model: Hyper3D Low Poly.
- Job: def37166-7d08-4b2a-a977-de90d942f417
- Primary GLB (rigged candidate): https://cdn.creativeclaw.co/u/a2a2aea8/3d-models/b15698e8-aab9-4ddc-b6a9-7f7cc1306b61.glb
- Additional unrigged GLB: https://cdn.creativeclaw.co/u/a2a2aea8/3d-models/665238f4-6b5a-49f1-9d83-a4aaa3763a5b.glb
- Generated output size: 4,873,584 bytes (primary); additional unrigged output 4,504,792 bytes.
- Requested settings: 10,000 faces, quad mesh, PBR, 4K texture tier, high texture detail, human rig, core skinning.
- Requested scale: 1.78 m, neutral A-pose.
- The generation service returned a primary GLB and a separate unrigged GLB. The primary is the rigged candidate; this must be verified by opening it in Blender/Unity and checking skeleton, skin weights and Humanoid mapping.

## Acceptance status

**Not accepted yet.** The 3D file could not be inspected from this chat runtime. Do not treat successful generation as proof of mesh quality.

Required review before import:
1. Open primary GLB in Blender and Unity; confirm skeleton and skin weights.
2. Check 1.78 m scale, forward axis, pivot, neutral A-pose and bind pose.
3. Inspect silhouette, fused geometry, hands, radio cable, pouches, boot soles and UV seams.
4. Verify 4K PBR texture set and channel semantics; ensure fabric/polymer are non-metallic.
5. Check shoulder/elbow/hip/knee deformation in a simple animation.
6. Confirm material slots and texture memory; generate LODs if absent.
7. Only then copy into Assets/_Project/Art/Characters/Enemies/BlacktideScout/ and commit the actual binary through Git LFS. Keep the two GLBs separate until the rigged primary is verified.

## Reusable identity prompt

Create one realistic, production-ready BLACKTIDE Scout hostile patrol humanoid for a grounded cinematic tactical survival game. Preserve the approved source image's exact silhouette, head covering, body proportions, olive plate carrier, asymmetric shoulder radio, coiled cable, diagonal chest strap, medical pouch, radio battery pouch, knee pads, gloves, boots and small muted rescue-orange marker. Make a clean watertight full-body humanoid mesh in a neutral A-pose, 1.78 m tall, arms slightly away from torso, hands separated from thighs, feet flat and shoulder-width apart. Use clean deformation topology at shoulders, elbows, hips, knees and wrists; separate only the rifle sling/radio antenna/gear pieces that need independent motion. Create high-quality 4K PBR textures with detailed salt-weathered dark slate ripstop fabric, faded olive Cordura weave, individually legible MOLLE seams, scratched ceramic plates, matte polymer buckles, oxidized fasteners and controlled edge wear. Preserve realistic material response: cloth is non-metallic and rough, polymer is non-metallic, metal parts have physically plausible metalness, and wet/salt stains are localized. Unity Humanoid-compatible rig, stable bind pose, no weapon in hands, no text or real-world insignia. Target mobile-ready 10k-face topology and clean UVs; do not sacrifice silhouette or deformation loops for arbitrary low polygon count.

## Next derived variants

Do not generate three new unrelated humanoids. Derive:
- BLACKTIDE Rifleman: swap helmet/hood, chest rig and one shoulder silhouette; keep base skeleton and body.
- BLACKTIDE Lookout: weather shell, compact optic and antenna variant; keep same shared skeleton.
- Add shared weapon family only after the Scout's hand/grip proportions are verified.
