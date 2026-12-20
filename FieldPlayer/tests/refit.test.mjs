import assert from 'node:assert/strict'
import { test } from 'node:test'
import { readFileSync } from 'node:fs'
import { DragCamera } from '../src/game/look.ts'
import { Footfalls, surface, Variants } from '../src/game/gait.ts'
import { Mission, crossesSmoke } from '../src/game/mission.ts'
import {
  defaults,
  finishObjective,
  fresh,
  logEvidence,
  newerSlot,
  prefs,
  restore,
  resume,
  savePrefs,
  store,
  targets,
  valid,
} from '../src/game/state.ts'
import { availability } from '../src/online/contract.ts'

const disk = new Map()
globalThis.localStorage = { getItem: (key) => disk.get(key) ?? null, setItem: (key, v) => disk.set(key, v) }
function run() {
  disk.clear()
  const m = new Mission(fresh(), defaults, () => {})
  m.suspend(false)
  return m
}

test('normal look, independent ADS, vertical ratio, damping, screen-normalized touch and cancel', () => {
  function flick(aim, height, rate, config = defaults) {
    const lens = new DragCamera()
    let x = 0,
      y = 0
    lens.begin()
    lens.sample(0.25, 0.25, true, height, config, aim)
    lens.follow(1, config.smoothing, () => assert.fail('touch jitter leaked'))
    lens.sample(height * 0.48, height * 0.16, true, height, config, aim)
    for (let i = 0; i < rate; i++)
      lens.follow(1 / rate, config.smoothing, (dx, dy) => {
        x += dx
        y += dy
      })
    lens.sample(42, 16, true, height, config, aim)
    lens.clear()
    lens.follow(1 / 30, config.smoothing, () => assert.fail('cancelled drag leaked'))
    return { x, y }
  }
  const a = flick(false, 390, 30),
    b = flick(false, 780, 60),
    c = flick(true, 390, 60),
    d = flick(true, 390, 30, { ...defaults, ads: 75, invert: true })
  assert.ok(a.x > 1.5 && a.x < 2.4)
  assert.ok(Math.abs(a.x - b.x) < 0.001)
  assert.ok(c.x < a.x && d.x > a.x)
  assert.ok(d.y < 0)
  assert.ok(Math.abs((a.y * 3) / a.x - 0.74) < 0.0002)
})
test('volume, look, handedness and accessibility settings survive cold read and invalid JSON', () => {
  disk.clear()
  const settings = {
    ...defaults,
    volume: 45,
    voice: 92,
    effects: 48,
    ambience: 7,
    music: 19,
    sensitivity: 84,
    vertical: 48,
    ads: 14,
    smoothing: 0,
    lefty: true,
    fa: true,
  }
  assert.ok(savePrefs(settings))
  assert.deepEqual(prefs(), settings)
  disk.set('de.field.preferences', '{xxx')
  assert.deepEqual(prefs(), settings)
  disk.set(
    'de.field.preferences',
    JSON.stringify({
      volume: -1,
      music: 'loud',
      sensitivity: 10000,
      quality: 99,
      ads: 'NaN',
      fps: 900,
      lefty: 1,
    }),
  )
  const clean = prefs()
  assert.equal(clean.volume, defaults.volume)
  assert.equal(clean.music, defaults.music)
  assert.equal(clean.sensitivity, defaults.sensitivity)
  assert.equal(clean.ads, defaults.ads)
  assert.equal(clean.fps, 30)
  assert.equal(clean.quality, 2)
  assert.equal(clean.lefty, false)
})
test('contact bank covers each material and never repeats a take at shuffle boundaries', () => {
  const v = new Variants()
  for (const [x, z, id] of [
    [-7, 7, 'Wash'],
    [0, 26, 'Dune'],
    [-5, 80, 'Brush'],
    [8, 163, 'Plank'],
    [0, 218, 'Shale'],
  ]) {
    assert.equal(surface({ x, z }), id)
    const seq = Array.from({ length: 64 }, () => v.take(id))
    for (let i = 0; i < seq.length; i += 4) assert.equal(new Set(seq.slice(i, i + 4)).size, 4)
    assert.ok(seq.every((val, i) => !i || val !== seq[i - 1]))
    for (const name of new Set(seq))
      assert.equal(readFileSync('public/game/Audio/SFX/' + name + '.ogg').toString('ascii', 0, 4), 'OggS')
  }
})
test('footsteps are distance driven, change with pace, and stop against solid geometry', () => {
  function walk(hz, speed) {
    const foot = new Footfalls(),
      steps = []
    for (let i = 0; i < hz * 5; i++) {
      const hit = foot.step({ x: 0, z: 24 }, speed / hz, speed, false)
      if (hit) steps.push(hit)
    }
    return steps
  }
  assert.equal(walk(30, 3.2).length, walk(60, 3.2).length)
  assert.ok(walk(30, 5.8).length > walk(30, 3.2).length)
  assert.ok(walk(30, 5.8).some((c) => c.gear))
  assert.equal(walk(60, 0).length, 0)
  const m = run()
  m.setTerrain([{ x: 0, z: 2, r: 0.8, h: 3 }])
  m.keys.add('KeyW')
  for (let i = 0; i < 120; i++) m.tick(1 / 60)
  assert.equal(m.moving, false)
  assert.ok(m.save.z < 0.9)
  assert.ok(m.save.z > 0.75)
})
test('smoke tests the sight segment instead of blinding every guard', () => {
  assert.equal(crossesSmoke({ x: -6, z: 192 }, { x: 2, z: 206 }), true)
  assert.equal(crossesSmoke({ x: 3, z: 213 }, { x: 1, z: 228 }), false)
  assert.equal(crossesSmoke({ x: 8, z: 195 }, { x: 8, z: 204 }), false)
})
test('first and duplicate trigger attempts keep the same checkpoint, evidence and ammo on disk', () => {
  const s = fresh()
  s.mag = [4, 17]
  s.stock = [9, 22]
  s.pitch = 0.21
  s.yaw = 2.04
  for (let i = 0; i < 4; i++) {
    assert.ok(finishObjective(s, targets[i].id, 'B'))
    assert.ok(!finishObjective(s, targets[i].id, 'B'))
  }
  assert.equal(logEvidence(s, 0), false)
  store(s, true)
  const saved = resume()
  saved.mag[1] = 0
  saved.stock[1] = 0
  saved.yaw = 0
  restore(saved)
  assert.deepEqual(saved.mag, [4, 17])
  assert.deepEqual(saved.stock, [9, 22])
  assert.equal(saved.pitch, 0.21)
  assert.equal(saved.yaw, 2.04)
  assert.deepEqual(saved.decisions, { 'choice.medkit': 'B' })
  assert.ok(!valid({ ...s, evidence: [] }))
  assert.ok(!valid({ ...s, decisions: { 'choice.medkit': 'X' } }))
})
test('unsupported revisions in either slot prevent overwriting campaign history', () => {
  const m = run()
  m.commit(true)
  disk.set('de.field.campaign.v2.prev', '{"version":5}')
  assert.equal(newerSlot(), true)
  assert.equal(resume(), null)
  assert.ok(!store(fresh(), true))
  assert.equal(disk.get('de.field.campaign.v2.prev'), '{"version":5}')
})
test('jump buffer and landing transition remain bounded; pausing cancels the look tail and fire', () => {
  const m = run()
  m.perform('jump')
  for (let i = 0; i < 12; i++) m.tick(1 / 60)
  assert.ok(m.height > 0.5)
  for (let i = 0; i < 39; i++) m.tick(1 / 60)
  assert.equal(m.height, 0)
  assert.ok(m.landing > 0)
  m.cameraDrag.sample(141, 40, true, 390, defaults, false)
  m.input.fire = true
  m.suspend(true)
  m.suspend(false)
  m.tick(0.016)
  assert.equal(m.save.yaw, 0)
  assert.equal(m.input.fire, false)
})
test('journaling an interaction does not replay the same voice after resume', () => {
  const m = run()
  m.save.z = 6
  m.perform('interact')
  const s = resume()
  assert.equal(s.step, 1)
  assert.deepEqual(s.pendingRadio, ['dlg.shore.01'])
  s.seen.push('dlg.shore.01')
  const restored = new Mission(s, defaults, () => {})
  assert.deepEqual(restored.nextRadio, [])
  restored.cue('dlg.shore.01')
  assert.equal(restored.nextRadio.length, 0)
})
test('online availability has no endpoint, account, storage write or success state', () => {
  const backup = new Map(disk)
  assert.deepEqual(availability, { state: 'unavailable', label: 'COMING SOON' })
  assert.ok(Object.isFrozen(availability))
  assert.deepEqual(backup, disk)
})
