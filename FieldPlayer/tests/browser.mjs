import { chromium } from 'playwright-core'
import { strict as assert } from 'node:assert'
import { mkdirSync } from 'node:fs'

const url = process.env.ORIGIN || 'http://localhost:5173/'
const browser = await chromium.launch({
  executablePath: process.env.BROWSER || '/usr/bin/chromium',
  headless: true,
  args: [
    '--no-sandbox',
    '--use-gl=angle',
    '--use-angle=swiftshader',
    '--enable-unsafe-swiftshader',
    '--disable-dev-shm-usage',
  ],
})
const errors = []
const folder = process.env.CAPTURE || 'proofs'
mkdirSync(folder, { recursive: true })
async function visit(width, height, hasTouch = false) {
  const page = await browser.newPage({ viewport: { width, height }, hasTouch, isMobile: hasTouch })
  page.setDefaultTimeout(22000)
  page.on('pageerror', (e) => errors.push(e.message))
  page.on('response', (r) => {
    if (r.status() >= 400) errors.push(r.url().slice(0, 200))
  })
  await page.goto(url, { waitUntil: 'load', timeout: 45000 })
  await page.waitForTimeout(1150)
  return page
}
async function shot(p, name) {
  await p.waitForTimeout(460)
  await p.screenshot({ path: `${folder}/${name}.jpg`, quality: 90 })
}
const btn = (p, name) => p.getByRole('button', { name, exact: true }).first()
const stored = async (p) => p.evaluate(() => JSON.parse(localStorage.getItem('de.field.campaign.v2')))
try {
  const p = await visit(1366, 768)
  await shot(p, 'MainMenu')
  await p.locator('.profile').click()
  await p.locator('.model-stage canvas').waitFor()
  await p.waitForTimeout(2900)
  await shot(p, 'Operator')
  await p.keyboard.press('ArrowRight')
  await p.locator('select').selectOption('3')
  await p.getByTitle('Zoom').click()
  await btn(p, 'Reference sheet').click()
  await p.locator('.sheet').waitFor()
  await btn(p, 'Back').click()
  console.log('PASS roster, pose selection, zoom and model sheet')
  await p.keyboard.press('ArrowDown')
  await p.keyboard.press('Enter')
  await p.locator('.chapters').waitFor()
  await shot(p, 'ChapterSelect')
  await p.keyboard.press('Escape')
  await btn(p, 'Settings').click()
  await btn(p, 'Controls').click()
  await p.getByRole('switch').nth(1).click()
  await btn(p, 'Language').click()
  await btn(p, 'فارسی').click()
  await shot(p, 'Persian')
  assert.equal(await p.locator('html').getAttribute('dir'), 'rtl')
  await p.keyboard.press('Escape')
  await p.waitForTimeout(600)
  await shot(p, 'PersianMenu')
  await btn(p, 'زبان').click()
  await btn(p, 'English').click()
  await btn(p, 'New game').click()
  await p.locator('.film').waitFor()
  await shot(p, 'Approach')
  await btn(p, 'Skip').click()
  await p.locator('.task').waitFor()
  await shot(p, 'ShoreLanding')
  await p.keyboard.down('w')
  await p.locator('.interact').waitFor()
  await p.keyboard.up('w')
  await p.keyboard.press('e')
  await p.waitForTimeout(600)
  assert.equal((await stored(p)).step, 1)
  console.log('PASS desktop menu, language switch, intro, WebGL movement and interaction')
  await p.keyboard.press('Escape')
  await btn(p, 'Resume').waitFor()
  await shot(p, 'Pause')
  const before = await stored(p)
  await p.keyboard.press('w')
  await p.waitForTimeout(220)
  assert.equal((await stored(p)).z, before.z)
  await btn(p, 'Resume').click()
  await p.locator('.task').waitFor()
  await p.keyboard.press('j')
  await p.locator('.journal').waitFor()
  await p.keyboard.press('Escape')
  await p.keyboard.press('p')
  await btn(p, 'Save & exit to menu').click()
  await btn(p, 'Main menu').click()
  await btn(p, 'Continue').waitFor()
  await p.reload()
  await btn(p, 'Continue').click()
  await p.getByText('Find the trauma kit', { exact: true }).waitFor()
  await p.close()
  console.log('PASS pause, journal, reload and resume from local save')
  const mobile = await visit(844, 390, true)
  await shot(mobile, 'TouchMenu')
  await btn(mobile, 'New game').tap()
  await btn(mobile, 'Skip').tap()
  await mobile.locator('.joystick').waitFor()
  await shot(mobile, 'TouchHUD')
  const stick = await mobile.locator('.joystick').boundingBox(),
    cx = stick.x + stick.width / 2,
    cy = stick.y + stick.height / 2
  const session = await mobile.context().newCDPSession(mobile)
  const touch = (type, touchPoints = []) => session.send('Input.dispatchTouchEvent', { type, touchPoints })
  await touch('touchStart', [{ x: cx, y: cy, id: 1 }])
  await touch('touchMove', [{ x: cx, y: cy - 60, id: 1 }])
  await mobile.locator('.interact').waitFor()
  await touch('touchEnd')
  await mobile.locator('.interact').tap()
  assert.equal((await stored(mobile)).step, 1)
  await mobile.locator('[aria-label="Pause"]').tap()
  await btn(mobile, 'Resume').waitFor()
  await mobile.close()
  console.log('PASS emulated touch joystick, pickup, and pause')
  assert.deepEqual(errors, [])
  console.log('PASS no HTTP or page errors')
} finally {
  await browser.close()
}
