// Deterministically render dossiers from the exact glTF mesh, rig and clips used in play.
import { chromium } from 'playwright-core'
import { writeFileSync, mkdirSync } from 'node:fs'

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
const page = await browser.newPage({ viewport: { width: 800, height: 600 } })
const path = process.env.RESOURCES || 'DEAD-EARTH/Assets/Resources/Art'
mkdirSync(path + '/Dossiers', { recursive: true })
mkdirSync(path + '/Portraits', { recursive: true })
await page.goto(process.env.ORIGIN || 'http://localhost:5173/')
await page.exposeFunction('storePortrait', (name, url) => {
  console.log(name)
  writeFileSync(`${path}/${name}`, Buffer.from(url.split(',')[1], 'base64'))
})
try {
  await page.evaluate(async () => {
    const T = await import('/node_modules/three/build/three.module.js')
    const { GLTFLoader } = await import('/node_modules/three/examples/jsm/loaders/GLTFLoader.js')
    const loader = new GLTFLoader()
    const r = new T.WebGLRenderer({ antialias: true, alpha: true, preserveDrawingBuffer: true })
    const scene = new T.Scene(),
      cam = new T.OrthographicCamera(-1, 1, 1, -1, 0.1, 15)
    const sky = new T.HemisphereLight(0xf0faff, 0xb9ae9c, 1.53)
    scene.add(sky)
    for (const [color, k, x, y, z] of [
      [0xceebff, 2.2, -4, 4, 4],
      [0xff9269, 3.86, 4, 1, -3],
      [0xf2fafa, 1, 0, 3, -4],
    ]) {
      const light = new T.DirectionalLight(color, k)
      light.position.set(x, y, z)
      scene.add(light)
    }
    const draw = (width, height, span, eye, a, model) => {
      const ratio = width / height
      r.setSize(width, height)
      cam.left = (-ratio * span) / 2
      cam.right = (ratio * span) / 2
      cam.top = span / 2
      cam.bottom = -span / 2
      cam.position.set(0, eye, 5)
      cam.updateProjectionMatrix()
      model.rotation.y = a
      scene.updateMatrixWorld()
      r.render(scene, cam)
      return r.domElement
    }
    for (const name of [
      'Ajax',
      'Cypher',
      'Medix',
      'Blaze',
      'Shadow',
      'Crow',
      'Marlowe',
      'Sentry',
      'Warden',
      'Eldraski',
      'Airman',
      'AR4',
      'K9',
    ]) {
      const { scene: model } = await loader.loadAsync(`/game/Models/${name}.glb`)
      scene.add(model)
      model.traverse((o) => {
        if (o.isMesh) {
          if (!o.geometry.getAttribute('normal')) o.geometry.computeVertexNormals()
          o.material.roughness = 0.8
          o.material.metalness = 0.115
        }
      })
      if (['AR4', 'K9'].includes(name)) {
        const holder = new T.Group()
        scene.add(holder)
        holder.add(model)
        model.position.z = name === 'AR4' ? -0.211 : -0.06
        const gun = draw(480, 184, name === 'AR4' ? 0.49 : 0.249, name === 'AR4' ? 0.052 : 0.029, -1.57, holder)
        await window.storePortrait(`Portraits/${name}.png`, gun.toDataURL('image/png'))
        scene.remove(holder)
        continue
      }
      if (!['Eldraski', 'Crow', 'Marlowe', 'Airman'].includes(name)) {
        const gun = await loader.loadAsync('/game/Models/AR4.glb')
        model.getObjectByName('Mount').add(gun.scene)
      }
      model.getObjectByName('Arms').rotation.x = 0.4
      model.getObjectByName('UpperR').rotation.x = 0.02
      const board = document.createElement('canvas')
      board.width = 1600
      board.height = 820
      const c = board.getContext('2d')
      const bg = c.createLinearGradient(0, 0, 1600, 720)
      bg.addColorStop(0, '#343f45')
      bg.addColorStop(0.65, '#738288')
      bg.addColorStop(1, '#333e48')
      c.fillStyle = bg
      c.fillRect(0, 0, 1600, 820)
      c.fillStyle = '#bcdedd22'
      for (let y = 0; y < 820; y += 40) c.fillRect(0, y, 1600, 1)
      c.font = "600 23px 'IBM Plex Mono'"
      c.fillStyle = '#e5edf0'
      c.fillText(`DEAD-EARTH   /   ${name.toUpperCase()}`, 30, 47)
      for (const [i, angle] of [0, -1.571, 3.142, -0.69].entries()) {
        const image = draw(895, 1074, 2.14, 0.95, angle, model)
        c.drawImage(image, [-109, 372, 713, 1157][i], 63, 589, 707)
        c.fillText(['FRONT', 'PROFILE', 'BACK', '3/4'][i], [145, 600, 950, 1375][i], 792)
      }
      await window.storePortrait(`Dossiers/${name}.jpg`, board.toDataURL('image/jpeg', 0.93))
      const portrait = draw(384, 384, 0.535, 1.649, -0.44, model)
      await window.storePortrait(`Portraits/${name}.png`, portrait.toDataURL('image/png'))
      scene.remove(model)
    }
    r.dispose()
  })
} finally {
  await browser.close()
}
