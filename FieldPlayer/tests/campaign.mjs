// Instrument the dev module only, using ordinary stick/sprint input. No save injection,
// teleportation, invulnerability, enemy suppression, objective or time overrides.
import { chromium } from 'playwright-core'
import { strict as assert } from 'node:assert'
import { via } from './route.mjs'
import { mkdirSync } from 'node:fs'

const folder = process.env.CAPTURE || 'proofs'
mkdirSync(folder, { recursive: true })
const browser = await chromium.launch({
  executablePath: process.env.BROWSER || '/usr/bin/chromium',
  args: [
    '--no-sandbox',
    '--enable-unsafe-swiftshader',
    '--use-gl=angle',
    '--use-angle=swiftshader',
    '--disable-dev-shm-usage',
  ],
})
const p = await browser.newPage({ viewport: { width: 880, height: 520 } })
p.setDefaultTimeout(38000)
const button = (name) => p.getByRole('button', { name, exact: true }).first()
const errors = []
p.on('pageerror', (e) => errors.push(e.message))
p.on('response', (r) => {
  if (r.status() >= 400) errors.push(r.url().slice(0, 130))
})
const capture = async (name) => {
  await p.waitForTimeout(500)
  await p.screenshot({ path: `${folder}/${name}.jpg`, quality: 91 })
}
const state = () => p.evaluate(() => JSON.parse(localStorage.getItem('de.field.campaign.v2')))
try {
  await p.goto(process.env.ORIGIN || 'http://localhost:5173/')
  await p.locator('.title-screen').waitFor()
  await p.evaluate(async (routes) => {
    const source = performance
      .getEntriesByType('resource')
      .filter((e) => e.name.includes('/game/mission.ts'))
      .pop().name
    const { Mission, turn } = await import(source)
    const tick = Mission.prototype.tick
    let next = -1,
      waypoint = 0
    Mission.prototype.tick = function (dt) {
      const s = this.save,
        stage = s.step
      if (this.paused) return
      if (next !== stage) {
        next = stage
        waypoint = 0
      }
      const path = routes[stage] || []
      const goal = path[waypoint] || [this.target.x, this.target.z]
      const range = Math.hypot(goal[0] - s.x, goal[1] - s.z)
      if (waypoint < path.length && range < 1) waypoint++
      const stop = waypoint >= path.length && this.close && range < 1.05
      const dir = Math.atan2(goal[0] - s.x, goal[1] - s.z)
      if (!stop) this.look(turn(dir - s.yaw) / 0.0031, 0)
      this.stick.z = stop ? 0 : 1
      this.input.run = !stop
      tick.call(this, dt)
      window.pos = { x: s.x, z: s.z, hp: s.hp, stage, stop, goal }
    }
  }, via)
  await button('New game').click()
  await button('Skip').click()
  let deaths = 0
  // Local smoke leaves other patrols active. Use the same checkpoint action as a human player.
  async function recover(i) {
    assert.ok(++deaths <= 4, 'route repeatedly failed after respawn')
    const before = await state()
    assert.equal(before.step, i)
    await capture('Recovery')
    await button('Restart checkpoint').click()
    await p.waitForFunction(() => window.pos.hp > 0)
    const after = await state()
    assert.equal(after.step, i)
    assert.deepEqual(after.decisions, before.decisions)
    assert.deepEqual(after.evidence, before.evidence)
    assert.equal(after.hp, 100)
    console.log('PASS recovery at', i, 'health', after.hp, 'decisions and evidence preserved')
  }
  for (let i = 0; i < 13; i++) {
    await p.waitForFunction((idx) => window.pos?.stage === idx && (window.pos?.stop || window.pos?.hp <= 0), i)
    await p.locator('.interact, .confirm').first().waitFor()
    if (await p.evaluate(() => window.pos.hp <= 0)) {
      await recover(i)
      i--
      continue
    }
    const pos = await p.evaluate(() => window.pos)
    if ([2, 3, 6, 8, 10, 12].includes(i))
      await capture(
        ['', '', 'Cache', 'Relay', 'Map', 'Intercept', 'Jammer', '', 'Forest', '', 'Cave', '', 'River'][i],
      )
    if (await p.evaluate(() => window.pos.hp <= 0)) {
      await recover(i)
      i--
      continue
    }
    await p.keyboard.press('e')
    if (await p.evaluate(() => window.pos.hp <= 0)) {
      await recover(i)
      i--
      continue
    }
    if (i === 3 || i === 8) {
      if (i === 3) {
        await p.locator('.tuner').waitFor()
        await capture('Scanner')
        await p.keyboard.press('Escape')
        await p.locator('.interact').waitFor()
        await p.keyboard.press('e')
      }
      await p.locator('.tuner input').fill(i === 3 ? '66' : '37')
      await button('Log evidence').waitFor()
      await capture(i === 3 ? 'Reconstruct' : 'Dispersal')
      await button('Log evidence').click()
      await p
        .locator('.branch')
        .nth(i === 3 ? 0 : 1)
        .click()
      await capture(i === 3 ? 'PilotChoice' : 'FileChoice')
      await button('Confirm choice').click()
      await button('Next mission').waitFor()
      await capture(i === 3 ? 'Debrief1' : 'Debrief2')
      await button('Next mission').click()
    }
    if (i === 7) await button('Skip').click()
    await p.waitForFunction(
      (idx) => JSON.parse(localStorage.getItem('de.field.campaign.v2'))?.step === idx + 1,
      i,
    )
    const v = await state()
    assert.equal(v.step, i + 1)
    console.log('PASS', i + 1, 'hp', pos.hp, 'time', Math.round(v.time), 'evidence', v.evidence.length)
  }
  await button('Skip').click()
  await button('Main menu').waitFor()
  await capture('Extraction')
  await button('Main menu').click()
  await button('Echo archive').click()
  await p.locator('.signal-line').first().click()
  await button('Replay').click()
  await p.waitForTimeout(250)
  const v = await state()
  assert.equal(v.evidence.length, 2)
  assert.equal(v.decisions['choice.medkit'], 'A')
  assert.equal(v.decisions['choice.eldraski'], 'B')
  assert.deepEqual(errors, [])
  console.log('PASS chapter exit and archived evidence replay; no page or HTTP errors')
} catch (e) {
  console.log(await p.evaluate(() => window.pos), await state(), errors)
  await capture('Interrupted')
  throw e
} finally {
  await browser.close()
}
