// This is a browser QA fixture, not an Android device or a measured game frame rate.
import { chromium } from 'playwright-core'
import { mkdirSync } from 'node:fs'
import { strict as assert } from 'node:assert'
import { fresh, finishObjective, targets } from '../src/game/state.ts'

const base = process.env.ORIGIN || 'http://localhost:5173/'
const out = process.env.CAPTURE || 'proofs/new'
mkdirSync(out, { recursive: true })
const app = await chromium.launch({
  executablePath: process.env.BROWSER || '/usr/bin/chromium',
  args: ['--no-sandbox', '--disable-dev-shm-usage', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'],
})
const p = await app.newPage({ viewport: { width: 915, height: 412 }, hasTouch: true, isMobile: true })
const errors = []
p.on('pageerror', (e) => errors.push(e.message))
p.on('response', (r) => {
  if (r.status() >= 400) errors.push(r.url().slice(0, 96))
})
p.setDefaultTimeout(26000)
const btn = (name) => p.getByRole('button', { name, exact: true }).first()
const shot = async (name) => {
  await p.waitForTimeout(490)
  await p.screenshot({ path: `${out}/${name}.jpg`, quality: 94 })
}
const store = () => p.evaluate(() => JSON.parse(localStorage.getItem('de.field.campaign.v2')))
const preferences = () => p.evaluate(() => JSON.parse(localStorage.getItem('de.field.preferences')))
const value = async (name, n) => p.getByLabel(name, { exact: false }).first().fill(String(n))
try {
  await p.addInitScript(() => {
    const metrics = {
      frames: 0,
      calls: 0,
      peak: 0,
      start: performance.now(),
      stamps: [],
      decode: 0,
      starts: 0,
      errors: 0,
    }
    window.metrics = metrics
    const record = () => {
      if (metrics.calls) {
        metrics.frames++
        metrics.peak = Math.max(metrics.peak, metrics.calls)
        metrics.calls = 0
        metrics.stamps.push(performance.now())
      }
      requestAnimationFrame(record)
    }
    requestAnimationFrame(record)
    for (const k of ['drawElements', 'drawArrays', 'drawElementsInstanced', 'drawArraysInstanced']) {
      const prototype = WebGL2RenderingContext.prototype,
        original = prototype[k]
      prototype[k] = function (...args) {
        metrics.calls++
        return original.apply(this, args)
      }
    }
    const decode = AudioContext.prototype.decodeAudioData
    AudioContext.prototype.decodeAudioData = function (...args) {
      return decode.apply(this, args).then(
        (buffer) => {
          metrics.decode++
          return buffer
        },
        (e) => {
          metrics.errors++
          throw e
        },
      )
    }
    const start = AudioBufferSourceNode.prototype.start
    AudioBufferSourceNode.prototype.start = function (...args) {
      metrics.starts++
      return start.apply(this, args)
    }
  })
  await p.goto(base, { waitUntil: 'load' })
  await btn('New game').waitFor()
  const s = fresh()
  for (let i = 0; i < 3; i++) assert.ok(finishObjective(s, targets[i].id))
  s.x = 0
  s.z = 27
  s.checkpoint = { x: 0, z: 27 }
  s.savedAt = Date.now()
  await p.evaluate((save) => localStorage.setItem('de.field.campaign.v2', JSON.stringify(save)), s)
  await p.reload()
  await btn('Continue').waitFor()
  await shot('ResumeMenu')
  await btn('ONLINE MULTIPLAYER').tap()
  await p.getByText('COMING SOON').waitFor()
  await shot('TouchOnline')
  await p.evaluate(() => window.nativeBack())
  await btn('Continue').waitFor()
  assert.deepEqual(await store(), s)
  await btn('Continue').tap()
  await p.locator('.round.fire').waitFor()
  await shot('Combat')
  const client = await p.context().newCDPSession(p)
  async function point(selector, id) {
    const r = await p.locator(selector).boundingBox()
    return { id, x: r.x + r.width * 0.5, y: r.y + r.height * 0.5 }
  }
  const touch = async (type, ...touchPoints) => client.send('Input.dispatchTouchEvent', { type, touchPoints })
  await p.locator('.round.aim').tap()
  await p.waitForSelector('.reticle.aimed')
  const stick = await point('.joystick', 1),
    fire = await point('.round.fire', 3)
  const move = { ...stick, y: stick.y - 32 },
    look = { id: 2, x: 571, y: 163 }
  await touch('touchStart', stick)
  await touch('touchMove', move)
  await touch('touchStart', move, look)
  await touch('touchMove', move, { ...look, x: 648, y: 146 })
  await touch('touchStart', move, { ...look, x: 648, y: 146 }, fire)
  await p.waitForTimeout(640)
  await touch('touchEnd')
  await p.waitForTimeout(1050)
  await shot('Aim')
  const remaining = Number(await p.locator('.ammo strong').innerText())
  assert.ok(remaining < 30)
  await p.waitForTimeout(430)
  assert.equal(Number(await p.locator('.ammo strong').innerText()), remaining)
  await p.locator('.round.load').tap()
  await p.waitForFunction(() => document.querySelector('.ammo strong')?.textContent === '30')
  await p.locator('.ammo').tap()
  await p.waitForFunction(() => document.querySelector('.ammo strong')?.textContent === '12')
  await btn('Pause').tap()
  const paused = await store()
  assert.ok(paused.z > 27 && paused.yaw > 0.1 && paused.shots > 0 && paused.gun === 0)
  console.log(
    'PASS armed web fixture: 3 touch pointers, ADS pan, move, fire, releases, reload and switch; shots',
    paused.shots,
  )
  await btn('Settings').tap()
  await value('Master volume', 61)
  await value('Ambient volume', 31)
  await value('Voice', 74)
  await value('Music', 29)
  await value('Sound effects', 46)
  await shot('Mixer')
  await btn('Controls').tap()
  await value('Camera sensitivity', 82)
  await value('ADS sensitivity', 24)
  await value('Vertical response', 65)
  await value('Camera smoothing', 52)
  await p.getByRole('switch', { name: /Left-handed/ }).click()
  await btn('Back').tap()
  await btn('Resume').tap()
  await p.locator('.lefty').waitFor()
  await shot('LeftHanded')
  assert.ok((await point('.joystick', 0)).x > 457)
  const v = await preferences()
  assert.deepEqual(
    [v.sensitivity, v.ads, v.vertical, v.smoothing, v.volume, v.music, v.effects, v.voice, v.ambience],
    [82, 24, 65, 52, 61, 29, 46, 74, 31],
  )
  assert.ok(v.lefty)
  await p.evaluate(() => window.dispatchEvent(new Event('field-blur')))
  await btn('Resume').waitFor()
  const metrics = await p.evaluate(() => window.metrics)
  console.log(
    'Browser instrumentation only: rendered frames',
    metrics.frames,
    'peak GL draw invocations between animation callbacks',
    metrics.peak,
    'decoded buffers',
    metrics.decode,
    'started sources',
    metrics.starts,
    'decode errors',
    metrics.errors,
  )
  assert.ok(
    metrics.frames > 0 && metrics.peak > 0 && metrics.decode > 0 && metrics.starts > 0 && !metrics.errors,
  )
  const before = await store()
  await p.reload()
  await btn('Continue').waitFor()
  assert.deepEqual(await preferences(), v)
  await btn('Continue').tap()
  await p.locator('.hud.lefty').waitFor()
  assert.equal(await p.locator('.film').count(), 0)
  assert.equal(await p.locator('.ammo strong').innerText(), '12')
  assert.equal((await store()).step, before.step)
  await btn('Pause').tap()
  await btn('Inventory').tap()
  await shot('Inventory')
  await p.locator('.journal button').filter({ hasText: 'AR-4' }).first().tap()
  await btn('Resume').tap()
  await p.waitForFunction(() => document.querySelector('.ammo strong')?.textContent === '30')
  console.log(
    'PASS five mix gains, four camera controls, left-handed mode, pause, inventory equip, cold reload, no repeated intro',
  )
  assert.deepEqual(errors, [])
} catch (err) {
  console.log(errors)
  await shot('DeviceIssue')
  throw err
} finally {
  await app.close()
}
