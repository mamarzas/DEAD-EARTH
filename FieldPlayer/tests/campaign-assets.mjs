import { strict as assert } from 'node:assert'
import { readFileSync, statSync } from 'node:fs'
import { resolve, dirname } from 'node:path'
import { fileURLToPath } from 'node:url'
import { transformSync } from 'esbuild'

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..')
const manifest = JSON.parse(readFileSync(resolve(root, 'Documentation/Production/CAMPAIGN_ART_MANIFEST.json'), 'utf8'))
const campaign = JSON.parse(readFileSync(resolve(root, 'FieldPlayer/src/data/Campaign.json'), 'utf8'))
const source = readFileSync(resolve(root, 'FieldPlayer/src/menu/Menu.tsx'), 'utf8')
const appSource = readFileSync(resolve(root, 'FieldPlayer/src/App.tsx'), 'utf8')
const css = readFileSync(resolve(root, 'FieldPlayer/src/index-menu.css'), 'utf8')
const pwa = JSON.parse(readFileSync(resolve(root, 'FieldPlayer/public/manifest.webmanifest'), 'utf8'))
const worker = readFileSync(resolve(root, 'FieldPlayer/public/sw.js'), 'utf8')

assert.equal(manifest.assets.length, 9, 'all nine owner-supplied campaign images should be registered')
const unityGuids = new Set()
for (const asset of manifest.assets) {
  const unity = resolve(root, 'Assets/Resources/Art/Campaign', asset.runtime_file)
  const web = resolve(root, 'FieldPlayer/public/game/Art/Campaign', asset.runtime_file)
  assert.ok(statSync(unity).size > 20_000, `${asset.runtime_file}: Unity image missing or unexpectedly small`)
  assert.ok(statSync(web).size > 20_000, `${asset.runtime_file}: offline web image missing or unexpectedly small`)
  const imageBytes = readFileSync(unity)
  assert.deepEqual(imageBytes, readFileSync(web), `${asset.runtime_file}: Unity/web copies differ`)
  assert.deepEqual(imageBytes.subarray(0, 2), Buffer.from([0xff, 0xd8]), `${asset.runtime_file}: expected JPEG data`)
  const meta = readFileSync(`${unity}.meta`, 'utf8')
  const guid = meta.match(/^guid: ([a-f0-9]{32})$/m)?.[1]
  assert.ok(guid, `${asset.runtime_file}: Unity importer GUID missing`)
  assert.ok(!unityGuids.has(guid), `${asset.runtime_file}: duplicate Unity importer GUID`)
  unityGuids.add(guid)
  assert.equal(asset.is_3d_model, false, 'concept art must not be represented as a rigged 3D model')
}
assert.equal(campaign.missions.length, 15, 'campaign archive should list the complete 15-mission narrative')
for (let chapter = 1; chapter <= 5; chapter++) {
  assert.equal(campaign.missions.filter((m) => m.chapter === chapter).length, 3, `chapter ${chapter} needs three authored missions`)
}
assert.match(source, /Campaign archive/)
assert.match(source, /Chapters 02–05 are not playable in this build yet/)
assert.match(source, /Truth protocol/)
assert.match(source, /Sacrifice protocol/)
assert.match(source, /Escape protocol/)
assert.match(css, /@media \(max-width: 700px\)/)
assert.equal(pwa.display, 'standalone')
for (const icon of pwa.icons) {
  const iconFile = resolve(root, 'FieldPlayer/public', icon.src.slice(1))
  const bytes = readFileSync(iconFile)
  assert.deepEqual(bytes.subarray(0, 8), Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), `${icon.src}: expected PNG icon`)
}
assert.match(appSource, /serviceWorker\.register\('\/sw\.js'/)
assert.match(source, /beforeinstallprompt/)
assert.match(source, /Phone test/)
assert.match(worker, /RUNTIME_CACHE/)
assert.match(worker, /caches\.match\('\/index\.html'\)/)

// Parse/transform the archive component in addition to the full TypeScript build.
const start = source.indexOf('function Chapters({')
const end = source.indexOf('\nexport function Archive(', start)
assert.ok(start >= 0 && end > start, 'chapter archive component boundaries should remain present')
transformSync(source.slice(start, end), { loader: 'tsx', jsx: 'automatic', target: 'es2022' })
console.log(`PASS: ${manifest.assets.length} synchronized concept assets, 5×3 mission dossier, finale routes, and JSX parse`)
