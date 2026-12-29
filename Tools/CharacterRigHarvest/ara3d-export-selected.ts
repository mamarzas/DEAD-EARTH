#!/usr/bin/env tsx
/**
 * DEAD-EARTH deterministic Ara3D exporter.
 *
 * The stock CLI export entry point exports the generator's entire clip inventory and
 * its --new-face flag is not an implemented CLI option in the pinned source commit.
 * This adapter instead calls Ara's public internal APIs directly, explicitly runs
 * newFace(params, faceSeed, catalog), and exports only the selected game-relevant clips.
 *
 * Usage (from the pinned Ara source checkout):
 *   pnpm exec tsx scripts/dead-earth-export.ts --params /path/params.json
 *     --new-face 3101 --detail medium --out /path/out
 */
import { createHash } from 'node:crypto';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { dirname, join, resolve } from 'node:path';
import { nodeLibrary } from './node-assets';
import { buildHuman } from '../src/core/human';
import { DEFAULT_PARAMS, newFace, type HumanParams } from '../src/core/params';
import { CLIPS, clipById } from '../src/core/anim/clips';
import { neededTargets } from '../src/core/morph';
import { DEFAULT_EXPORT, planExport, runExport } from '../src/export';

const SELECTED_CLIPS = [
  'idle', 'crouch',
  'walk', 'run', 'walk_back', 'strafe_left', 'strafe_right',
  'rifle_idle', 'rifle_aim', 'rifle_fire', 'rifle_fire_auto', 'rifle_reload',
  'rifle_walk', 'rifle_walk_back', 'rifle_strafe_left', 'rifle_strafe_right',
  'rifle_run', 'rifle_sprint', 'rifle_crouch_aim', 'rifle_crouch_walk',
  'throw_grenade',
  'take_cover', 'cover_idle', 'cover_fire',
  'fall', 'jump_start', 'jump_air', 'jump_land', 'jump_running', 'punch', 'hit',
  'knockdown', 'death_backward', 'death_forward', 'get_up_face_up', 'get_up_face_down',
  'pick_up', 'use_press', 'open_door', 'push', 'put_down',
];

function parseArgs(argv: string[]) {
  const values: Record<string, string> = {};
  for (let i = 0; i < argv.length; i++) {
    const key = argv[i];
    if (!key.startsWith('--')) throw new Error(`Unexpected argument: ${key}`);
    const value = argv[++i];
    if (!value || value.startsWith('--')) throw new Error(`Missing value for ${key}`);
    values[key.slice(2)] = value;
  }
  for (const required of ['params', 'new-face', 'detail', 'out']) {
    if (!values[required]) throw new Error(`Missing required --${required}`);
  }
  if (!['low', 'medium', 'high'].includes(values.detail)) throw new Error('detail must be low, medium or high');
  const faceSeed = Number(values['new-face']);
  if (!Number.isSafeInteger(faceSeed) || faceSeed < 0 || faceSeed > 1_000_000_000) {
    throw new Error('--new-face must be an integer from 0 to 1,000,000,000');
  }
  return {
    paramsPath: resolve(values.params),
    faceSeed,
    detail: values.detail as 'low' | 'medium' | 'high',
    outDir: resolve(values.out),
  };
}

function stableJson(value: unknown): string {
  if (Array.isArray(value)) return `[${value.map(stableJson).join(',')}]`;
  if (value && typeof value === 'object') {
    const object = value as Record<string, unknown>;
    return `{${Object.keys(object).sort().map(key => `${JSON.stringify(key)}:${stableJson(object[key])}`).join(',')}}`;
  }
  return JSON.stringify(value);
}

async function main() {
  const args = parseArgs(process.argv.slice(2));
  const raw = JSON.parse(await readFile(args.paramsPath, 'utf8')) as Record<string, unknown>;
  const params = {
    ...DEFAULT_PARAMS,
    ...raw,
    name: String(raw.name ?? 'DEAD_EARTH_Humanoid'),
    seed: args.faceSeed,
    detail: args.detail,
    rig: 'game',
    restPose: 'T',
    faceBones: true,
    animations: true,
    weapon: 'none',
    vehicle: 'none',
    carry: 'backpack',
  } as HumanParams;

  const missing = SELECTED_CLIPS.filter(id => !clipById.has(id));
  if (missing.length) throw new Error(`Pinned Ara source is missing required clips: ${missing.join(', ')}`);
  if (new Set(SELECTED_CLIPS).size !== SELECTED_CLIPS.length) throw new Error('Duplicate clip IDs in export selection');

  console.log(`Loading Ara CC0 character data for ${params.name}...`);
  const lib = await nodeLibrary();
  await lib.loadTargets(neededTargets(lib, params));

  // Generate deterministic face morphology from the per-archetype seed, not a cosmetic CLI option.
  const faced = newFace(params, args.faceSeed, lib.catalog);
  const faceModifierJson = stableJson(faced.modifiers);
  const faceModifierSha256 = createHash('sha256').update(faceModifierJson).digest('hex');
  if (faced.seed !== args.faceSeed) throw new Error('Ara newFace did not preserve the requested deterministic seed');
  if (!Object.keys(faced.modifiers).length) throw new Error('Ara newFace produced no facial morphology modifiers');

  console.log(`Building ${params.name} (${args.detail}) with ${SELECTED_CLIPS.length} curated clips...`);
  const character = await buildHuman(lib, faced, {
    onStage: stage => console.log(`[build] ${stage}`),
  });
  if (!character.rig || character.rig.bones.length > 90) {
    throw new Error(`Invalid game rig: bones=${character.rig?.bones.length ?? 0}`);
  }
  if (character.rig.restPose !== 'T') throw new Error(`Expected T-pose, got ${character.rig.restPose}`);
  if (character.weapon) throw new Error('Weapon geometry must stay external to preserve project weapon mounting');
  if (character.height < 1.50 || character.height > 2.05) {
    throw new Error(`Generated standing height is outside human intake bounds: ${character.height.toFixed(3)} m`);
  }

  await mkdir(args.outDir, { recursive: true });
  const baseSettings = {
    mode: 'animated' as const,
    clips: SELECTED_CLIPS,
    packaging: 'embedded' as const,
    clipMesh: false,
    rootMotion: false,
    loopSuffix: false,
    weaponFile: 'held' as const,
    vehicleFile: false,
    stageProps: false,
  };

  const outputs: Array<{ name: string; path: string; bytes: number; sha256: string }> = [];
  for (const format of ['glb', 'fbx'] as const) {
    const plan = planExport(character, { ...DEFAULT_EXPORT, ...baseSettings, format });
    if (plan.zipped || plan.files.length !== 1) {
      throw new Error(`Unexpected ${format} export plan: ${plan.files.length} files, zipped=${plan.zipped}`);
    }
    const result = await runExport(lib, character, plan, {
      smallTextures: args.detail !== 'high',
      onProgress: label => console.log(`[${format}] ${label}`),
    });
    if (!(result.data instanceof Uint8Array)) throw new Error(`Ara exporter did not return a single ${format} file`);
    const outPath = join(args.outDir, `${params.name}.${format}`);
    await mkdir(dirname(outPath), { recursive: true });
    await writeFile(outPath, result.data);
    const digest = createHash('sha256').update(result.data).digest('hex');
    outputs.push({ name: result.name, path: `${params.name}.${format}`, bytes: result.data.byteLength, sha256: digest });
  }

  const metadata = {
    schemaVersion: 1,
    generator: 'Ara 3D Gen',
    sourceCommit: '82fbaaa689d6b94fea5c05fda8edea6372c523be',
    name: params.name,
    detail: args.detail,
    faceSeed: args.faceSeed,
    faceModifierSha256: faceModifierSha256,
    heightMetres: Number(character.height.toFixed(5)),
    rigType: character.rig.type,
    restPose: character.rig.restPose,
    boneCount: character.rig.bones.length,
    clips: SELECTED_CLIPS,
    clipCount: SELECTED_CLIPS.length,
    weaponEmbedded: false,
    files: outputs,
    productionApproval: false,
  };
  await writeFile(join(args.outDir, 'ARA3D-EXPORT-METADATA.json'), JSON.stringify(metadata, null, 2) + '\n');
  console.log(JSON.stringify(metadata, null, 2));
}

main().catch(error => {
  console.error(error instanceof Error ? error.stack ?? error.message : String(error));
  process.exitCode = 1;
});
