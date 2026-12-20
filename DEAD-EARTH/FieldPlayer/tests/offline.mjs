import { chromium } from 'playwright-core'
import { pathToFileURL } from 'node:url'
import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import assert from 'node:assert/strict'
const browser = await chromium.launch({
  executablePath: process.env.BROWSER || '/usr/bin/chromium',
  args: ['--no-sandbox', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'],
})
async function offline(file, apk) {
  const p = await browser.newPage({ viewport: { width: 844, height: 390 }, isMobile: true, hasTouch: true })
  const errors = []
  p.setDefaultTimeout(26000)
  p.on('pageerror', (e) => errors.push(e.message))
  p.on('response', (r) => {
    if (r.status() >= 400) errors.push(r.url().slice(0, 100))
  })
  const host = 'https://appassets.androidplatform.net/'
  await p.route('**/*', async (route) => {
    const url = route.request().url()
    if (apk && url.startsWith(host)) {
      const path = new URL(url).pathname
      try {
        readFileSync(join(file, path))
        await route.fulfill({ path: join(file, path) })
        return
      } catch {
        errors.push(path)
        return route.abort()
      }
    }
    if (url.startsWith('http')) {
      errors.push(url.slice(0, 80))
      return route.abort()
    }
    return route.continue()
  })
  await p.goto(apk ? host + 'index.html' : pathToFileURL(file).href, { waitUntil: 'load' })
  await p.getByText('New game', { exact: true }).tap()
  await p.getByText('Skip', { exact: true }).tap()
  await p.locator('.joystick').waitFor()
  assert.equal(await p.evaluate(() => document.querySelector('canvas').width > 100), true)
  await p.evaluate(() => window.dispatchEvent(new Event('field-blur')))
  await p.getByText('Resume', { exact: true }).waitFor()
  await p.evaluate(() => window.dispatchEvent(new Event('field-focus')))
  await p.getByText('Resume', { exact: true }).tap()
  await p.locator('.task').waitFor()
  assert.deepEqual(errors, [])
  console.log(
    'PASS',
    apk
      ? 'Extracted APK assets via intercepted secure origin in Chromium'
      : 'Embedded HTML via file:// in Chromium',
    'offline game start, focus pause, resume',
  )
  await p.close()
}
try {
  if (process.argv[2]) await offline(process.argv[2], false)
  if (process.argv[3]) await offline(process.argv[3], true)
} finally {
  await browser.close()
}
