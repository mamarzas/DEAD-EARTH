import { chromium } from 'playwright-core'
import { strict as assert } from 'node:assert'

const browser = await chromium.launch({
  executablePath: process.env.BROWSER || '/usr/bin/chromium',
  args: ['--no-sandbox', '--disable-dev-shm-usage', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'],
})
try {
  const page = await browser.newPage({ viewport: { width: 1440, height: 900 } })
  const errors = []
  page.setDefaultTimeout(15_000)
  page.on('pageerror', (error) => errors.push(error.message))
  page.on('response', (response) => {
    if (response.status() >= 400) errors.push(`${response.status()} ${response.url()}`)
  })
  await page.goto(process.env.ORIGIN || 'http://localhost:5173/', { waitUntil: 'networkidle' })
  await page.getByRole('button', { name: 'Chapter select', exact: true }).click()
  await page.locator('.campaign-archive').waitFor()

  for (const [label, keyart] of [
    ['The Quiet Landing', 'AjaxField.jpg'],
    ['The Fog Line', 'CoastToForest.jpg'],
    ['Black Site', 'Blacksite.jpg'],
    ['Broken Command', 'CypherRadio.jpg'],
    ['Last Signal', 'DispersalCore.jpg'],
  ]) {
    const tab = page.getByRole('tab', { name: new RegExp(label, 'i') })
    await tab.click()
    assert.equal(await tab.getAttribute('aria-selected'), 'true')
    await page.locator('.chapter-detail img').evaluate((image) => image.decode())
    assert.match(await page.locator('.chapter-detail img').getAttribute('src'), new RegExp(keyart))
    assert.equal(await page.locator('.mission-archive-list .mission-line').count(), 3)
  }
  await page.getByRole('tab', { name: /Last Signal/i }).click()
  for (const outcome of ['Truth protocol', 'Sacrifice protocol', 'Escape protocol']) {
    await page.getByText(outcome, { exact: false }).waitFor()
  }
  await page.getByText(/not playable in this build yet/i).waitFor()
  await page.screenshot({ path: 'proofs/CampaignArchiveDesktop.jpg', quality: 88 })

  await page.setViewportSize({ width: 390, height: 844 })
  await page.screenshot({ path: 'proofs/CampaignArchiveMobile.jpg', quality: 88 })
  const width = await page.evaluate(() => document.documentElement.scrollWidth)
  assert.ok(width <= 392, `archive should not overflow a portrait mobile screen (scrollWidth=${width})`)
  assert.deepEqual(errors, [], `browser console/network errors: ${errors.join('; ')}`)
  console.log('PASS: five chapter dossiers, 15 mission entries, all key art, finale routes, and mobile layout')
} finally {
  await browser.close()
}
