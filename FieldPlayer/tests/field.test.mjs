import assert from 'node:assert/strict'
import { test } from 'node:test'
import { readFileSync, readdirSync } from 'node:fs'
import { via } from './route.mjs'
import { AnimationMixer } from 'three'
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js'
import { Mission, bearing } from '../src/game/mission.ts'
import {
  fresh,
  defaults,
  targets,
  missions,
  finishObjective,
  choices,
  valid,
  store,
  resume,
  dist,
  hasKit,
  restore,
  traceIds,
  logEvidence,
  consequences,
} from '../src/game/state.ts'
const memory = new Map()
globalThis.localStorage = { getItem: (k) => memory.get(k), setItem: (k, v) => memory.set(k, v) }
const world = JSON.parse(readFileSync('public/game/World.json', 'utf8'))

test('catalog has fifteen unique missions and Chapter 01 matches every authored objective', () => {
  assert.equal(new Set(missions.map((v) => v.id)).size, 15)
  assert.deepEqual(
    targets.map((o) => o.id),
    missions.slice(0, 3).flatMap((m) => m.ids),
  )
  assert.equal(new Set(choices.map((c) => c.id)).size, 6)
  assert.ok(targets.every((o) => o.en && o.fa && o.command && o.action))
})
test('all imported meshes have finite positions and the animated rigs expose clips and sockets', async () => {
  const folder = 'public/game/Models/',
    files = readdirSync(folder)
  assert.ok(
    [...world.map((p) => p.kind), ...targets.map((p) => p.model)].every((model) =>
      files.includes(`${model}.glb`),
    ),
  )
  for (const path of files) {
    const source = Uint8Array.from(readFileSync(folder + path))
    const glb = await new GLTFLoader().parseAsync(source.buffer, '')
    glb.scene.traverse((mesh) => {
      if (mesh.isMesh) assert.ok(mesh.geometry.attributes.position.array.every(Number.isFinite))
    })
    if (glb.animations.length) {
      assert.ok(glb.scene.getObjectByName('Mount'))
      assert.ok(glb.animations.length >= 14)
      const mixer = new AnimationMixer(glb.scene)
      for (const clip of glb.animations) {
        assert.ok(clip.validate())
        mixer.clipAction(clip).play()
        mixer.update(0.13)
        mixer.stopAllAction()
      }
    }
  }
})
test('v2 saves reject invalid coordinates, ammo, and future revisions, and recover from backup', () => {
  memory.clear()
  const s = fresh()
  assert.equal(valid({ ...s, step: 15 }), false)
  assert.equal(valid({ ...s, x: NaN }), false)
  assert.equal(valid({ ...s, mag: [44, 30] }), false)
  assert.equal(valid({ ...s, version: 3 }), false)
  assert.ok(store(s, true))
  s.x = 5
  assert.ok(store(s))
  assert.equal(resume().x, 5)
  memory.set('de.field.campaign.v2', '{')
  assert.equal(resume().x, 0)
  memory.set('de.field.campaign.v2', '{"version":4}')
  assert.equal(store(s), false)
  memory.clear()
})
test('both decisions, evidence and the earned kit persist without repeating rewards', () => {
  for (const choice of ['A', 'B']) {
    const s = fresh()
    for (let i = 0; i < 9; i++) {
      if (i === 3 || i === 8) assert.equal(finishObjective(s, targets[i].id), false)
      assert.ok(finishObjective(s, targets[i].id, choice))
      assert.equal(finishObjective(s, targets[i].id, choice), false)
    }
    store(s, true)
    const v = resume()
    assert.deepEqual(v.evidence, traceIds)
    assert.equal(hasKit(v), choice === 'B')
    assert.equal(v.decisions['choice.eldraski'], choice)
    assert.equal(consequences(v).trust, choice === 'A' ? 2 : -1)
    assert.equal(consequences(v).evidence, choice === 'A' ? 4 : 2)
  }
})
test('trace archive commits independently of making or canceling a choice', () => {
  const s = fresh()
  s.step = 3
  assert.ok(!logEvidence(s, 1))
  assert.ok(logEvidence(s, 0))
  assert.ok(!logEvidence(s, 0))
  store(s)
  const loaded = resume()
  assert.equal(loaded.step, 3)
  assert.equal(loaded.evidence.length, 1)
  assert.equal(Object.keys(loaded.decisions).length, 0)
  assert.ok(finishObjective(loaded, targets[3].id, 'B'))
  assert.equal(loaded.evidence.length, 1)
})
function setup() {
  const s = fresh(),
    signals = [],
    m = new Mission(s, defaults, (sig) => signals.push(sig))
  m.suspend(false)
  return { m, s, signals }
}
test('pause clears held touch and keyboard actions; recovery returns to the saved checkpoint', () => {
  const { s, m } = setup()
  m.keys.add('KeyW')
  m.stick.x = 0.5
  m.input.fire = true
  for (let j = 0; j < 30; j++) m.tick(1 / 60)
  assert.ok(s.z > 1)
  assert.ok(s.x > 0.3)
  m.suspend(true)
  const pos = { ...s }
  m.tick(0.1)
  assert.deepEqual(pos, s)
  assert.equal(m.keys.size, 0)
  assert.equal(m.stick.x, 0)
  assert.ok(!m.input.fire)
  s.checkpoint = { x: 5, z: 17 }
  s.hp = 0
  restore(s)
  assert.equal(s.hp, 100)
  assert.equal(s.z, 17)
})
test('magazine, reserve and reload are independent across weapon changes', () => {
  const { m, s } = setup()
  m.perform('fire')
  assert.equal(s.shots, 0)
  s.step = 3
  m.perform('fire')
  m.perform('fire')
  assert.equal(s.mag[1], 29)
  m.perform('reload')
  for (let j = 0; j < 117; j++) m.tick(1 / 60)
  assert.equal(s.stock[1], 119)
  assert.equal(s.mag[1], 30)
  m.perform('switch')
  assert.equal(s.gun, 0)
  assert.equal(s.stock[0], 48)
})
test('a close rifle engagement kills one guard once and persists it', () => {
  const { s, m } = setup()
  s.step = 3
  s.x = -4
  s.z = 40
  s.yaw = 0
  m.mob = m.mob.slice(0, 1)
  m.pitch = 0
  m.input.fire = true
  for (let j = 0; j < 30; j++) m.tick(1 / 60)
  assert.deepEqual(s.killed, ['beach.a'])
  assert.ok(!new Mission(resume(), defaults, () => {}).mob.some((a) => a.id === 'beach.a'))
})
test('patrol, loud shots, occlusion, wind-up, injury, death and restart', () => {
  const { m, s, signals } = setup()
  s.step = 3
  const a = m.mob[0]
  m.mob = [a]
  s.z = 37
  s.x = -4
  s.yaw = 0
  m.grace = 0
  m.setTerrain([{ r: 1, h: 3, x: -4, z: 41 }])
  m.perform('fire')
  assert.ok(a.memory > 0)
  assert.equal(a.hp, 80)
  m.setTerrain([])
  a.yaw = Math.PI
  let windup = false
  for (let j = 0; j < 60 * 110 && s.hp > 0; j++) {
    m.tick(1 / 60)
    if (a.windup > 0) windup = true
    if (s.hp < 100) assert.ok(windup)
  }
  assert.equal(s.hp, 0)
  assert.deepEqual(signals, ['lost'])
  assert.ok(m.paused)
  m.restart()
  assert.equal(s.hp, 100)
  assert.ok(!m.paused)
})
test('Crouching behind cover blocks sight. Alerted guards search then lose the player.', () => {
  const { m, s } = setup()
  s.step = 3
  s.z = 38
  s.x = -4
  const a = m.mob[0]
  a.yaw = Math.PI
  m.mob = [a]
  m.perform('crouch')
  m.setTerrain([{ x: -4, z: 39, r: 0.4, h: 1.13 }])
  m.tick(0.01)
  assert.equal(a.visible, false)
  m.perform('crouch')
  m.tick(0.01)
  assert.equal(a.visible, true)
  s.z = 12
  for (let i = 0; i < 500; i++) m.tick(1 / 60)
  assert.equal(a.memory, 0)
  assert.equal(a.alert, 0)
})
test('walk the complete island using movement and interaction; process both traces and extract', () => {
  const { m, s, signals } = setup()
  m.setTerrain(world)
  // Traverse the centre path and detour around the authored sandbag cover.
  let restores = 0
  m.keys.add('ShiftLeft')
  m.keys.add('KeyW')
  for (let i = 0; i < targets.length; i++) {
    for (const [x, z] of [...(via[i] ?? []), [targets[i].x, targets[i].z]]) {
      const point = { x, z }
      for (let j = 0; dist(s, point) > 1.01 && j < 1200; j++) {
        s.yaw = bearing(s, point)
        m.tick(1 / 60)
        if (s.hp === 0) {
          restores++
          m.restart()
          m.keys.add('ShiftLeft')
          m.keys.add('KeyW')
        }
      }
      assert.ok(
        dist(s, point) < 1.02,
        `blocked at target ${i} via ${x},${z} near ${s.x.toFixed(1)},${s.z.toFixed(1)}`,
      )
    }
    m.perform('interact')
    if (i === 3 || i === 8) {
      assert.equal(signals.at(-1), 'trace')
      m.advance(i === 3 ? 'A' : 'B')
    }
    if (i === 7) {
      assert.equal(signals.at(-1), 'freed')
      m.advance()
    }
    assert.equal(s.step, i + 1)
  }
  assert.equal(signals.at(-1), 'end')
  assert.equal(resume().step, 13)
  assert.ok(restores < 5)
})
