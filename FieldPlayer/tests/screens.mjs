import { chromium } from 'playwright-core'
import { mkdirSync } from 'node:fs'
import assert from 'node:assert/strict'

const folder = process.env.CAPTURE || 'proofs/new'
mkdirSync(folder, { recursive: true })
const b = await chromium.launch({
  executablePath: process.env.BROWSER || '/usr/bin/chromium',
  args: ['--no-sandbox', '--disable-dev-shm-usage', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'],
})
try {
  const page = await b.newPage({ viewport: { width: 1440, height: 900 } })
  const errors = []
  page.setDefaultTimeout(17000)
  page.on('pageerror', (e) => errors.push(e.message))
  page.on('console', (m) => {
    if (m.type() === 'error') errors.push(m.text().slice(0, 220))
  })
  await page.goto(process.env.ORIGIN || 'http://localhost:5173/')
  const btn = (text) => page.getByRole('button', { name: text, exact: true }).first()
  const shot = async (name) => {
    await page.waitForTimeout(690)
    await page.screenshot({ path: `${folder}/${name}.jpg`, quality: 94 })
  }
  const size = async (width, height) => {
    await page.setViewportSize({ width, height })
    await page.waitForTimeout(240)
  }
  await page.locator('.navline').first().waitFor()
  await shot('Desktop')
  const save = () => page.evaluate(() => localStorage.getItem('de.field.campaign.v2'))
  const saved = await save()
  await btn('ONLINE MULTIPLAYER').click()
  await page.getByText('COMING SOON').waitFor()
  await shot('Online')
  await btn('Main menu').click()
  assert.equal(await save(), saved)
  await size(390, 844)
  await shot('Portrait')
  await size(844, 390)
  await shot('Landscape')
  await btn('Settings').click()
  await btn('Controls').click()
  await shot('TouchControls')
  await size(1230, 742)
  await shot('Camera')
  await btn('Audio').click()
  await shot('Audio')
  await page.keyboard.press('Escape')
  await page.waitForTimeout(730)
  await btn('New game').click()
  await btn('Skip').click()
  await page.locator('.task').waitFor()
  await shot('Field')
  console.log('Start, unavailable online page without write, settings and WebGL level loaded')
  assert.deepEqual(errors, [])
} finally {
  await b.close()
}
