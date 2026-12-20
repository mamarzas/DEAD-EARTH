import * as T from 'three'
import { GLTFLoader, type GLTF } from 'three/examples/jsm/loaders/GLTFLoader.js'
import { bearing, turn, Mission, type Site } from './mission'
import { asset, art, clamp, dist, targets, type Point } from './state'
import { stride } from './gait'

type Cast = {
  root: T.Group
  mixer: T.AnimationMixer
  actions: Record<string, T.AnimationAction>
  now: string
  rifle?: T.Object3D
  pistol?: T.Object3D
  shadow: T.Mesh
  detail: { mesh: T.Mesh; high: T.BufferGeometry; low: T.BufferGeometry }[]
  low: boolean
  mount?: T.Object3D
}
export type Pin = { x: number; y: number; behind: boolean; d: number }
export type Projection = {
  pin: Pin
  locals: { p: Pin; alert: number; hot: boolean; winding: boolean; hp: number }[]
}
const unit = new T.Vector3()
const pose = new T.Object3D()
const skyTint = new T.Color('#9cabad')
const forestTint = new T.Color('#738984')
const caveTint = new T.Color('#23323a')

function spriteTexture(smoke: boolean) {
  const c = document.createElement('canvas')
  c.width = c.height = 96
  const ctx = c.getContext('2d')!,
    g = ctx.createRadialGradient(48, 48, 0, 48, 48, 48)
  g.addColorStop(0, '#fff')
  g.addColorStop(0.37, smoke ? '#ffffffa2' : '#ffffff6b')
  g.addColorStop(1, '#fff0')
  ctx.fillStyle = g
  ctx.fillRect(0, 0, 96, 96)
  return new T.CanvasTexture(c)
}

function ground(map: T.Texture, normalMap: T.Texture, orm: T.Texture, sites: Site[]) {
  const plane = new T.PlaneGeometry(108, 332, 105, 324)
  plane.rotateX(-Math.PI / 2)
  plane.translate(0, -0.017, -138)
  const { position: pos, uv } = plane.attributes,
    rgb = new Float32Array(pos.count * 3)
  const shore = new T.Color('#bab9b1'),
    wet = new T.Color('#736b61'),
    mud = new T.Color('#826650'),
    moss = new T.Color('#475d49')
  const color = new T.Color()
  // Only nearby occluders can shade this row. Avoid scanning the whole level per vertex.
  const blobs = sites.filter((o) => o.y < 1 && (o.r > 0 || o.kind === 'Palm' || o.kind === 'Kapok'))
  const rows = new Map<number, Site[]>()
  for (const o of blobs) {
    const r = Math.max(0.7, o.r) * 2 + 6
    for (let y = Math.floor(o.z - r); y <= o.z + r; y++) {
      const row = rows.get(y) ?? []
      row.push(o)
      rows.set(y, row)
    }
  }
  const paths = [{ x: 0, z: -3 }, ...targets, { x: -4, z: 292 }]
  map.wrapS = map.wrapT = normalMap.wrapS = normalMap.wrapT = T.RepeatWrapping
  map.anisotropy = 2
  for (let i = 0; i < pos.count; i++) {
    const x = pos.getX(i),
      z = -pos.getZ(i)
    const f = Math.sin(0.55 * x + 0.16 * z) * Math.cos(0.83 * z) + Math.cos(x * 1.21 + z * 0.42) * 0.42
    const waterline = -8.9 - Math.max(0, z - 41) * 0.84 + Math.sin(z * 0.3) * 0.8
    let y = -0.02
    if (x < waterline || z < -2) y = Math.min(0, (x - waterline) * 0.097, (z + 2) * 0.143)
    else if (Math.abs(x) > 17.5) y += Math.min(8, (Math.abs(x) - 17.5) * (0.74 + f * 0.1))
    pos.setY(i, y)
    const next = Math.max(
        1,
        paths.findIndex((p) => p.z > z),
      ),
      p = paths[next - 1],
      q = paths[next]
    const path = p.x + (q.x - p.x) * clamp((z - p.z) / (q.z - p.z), 0, 1)
    const grass = clamp((z - 34 + f * 6) / 35, 0, 1)
    const border = clamp((Math.abs(x - path) + f - 1.3) / 2.7, 0, 1)
    color
      .copy(wet)
      .lerp(shore, clamp((x - waterline) / 6, 0, 1))
      .lerp(mud, grass)
      .lerp(moss, border * Math.max(grass, clamp((x - 5 + f) / 7, 0, 1)))
    let brightness = 1 + f * 0.14 + Math.sin(0.33 * z + 0.7 * x) * 0.07
    if (z > 209 && z < 238) {
      color.copy(wet)
      brightness *= 0.54
    }
    // Soft, baked contact and cast shadows keep mobile render costs independent of prop count.
    for (const o of rows.get(Math.floor(z)) ?? []) {
      if (Math.abs(z - o.z) > o.r * 2 + 5 || Math.abs(x - o.x) > o.r * 2 + 8) continue
      const r = Math.max(0.5, o.r),
        len = o.h * 1.32
      const d = Math.hypot(
        (x - o.x + 0.6 * len) / (r * 1.45 + len * 0.73),
        (z - o.z + 0.24 * len) / (r * 1.4 + len * 0.23),
      )
      brightness *= 0.45 + 0.55 * clamp(d, 0, 1)
      if (Math.hypot(x - o.x, z - o.z) < r * 1.16) brightness *= 0.54
    }
    color.multiplyScalar(brightness)
    color.toArray(rgb, i * 3)
    uv.setXY(i, x * 0.26, z * 0.26)
  }
  plane.setAttribute('color', new T.BufferAttribute(rgb, 3))
  plane.computeVertexNormals()
  return new T.Mesh(
    plane,
    new T.MeshStandardMaterial({
      vertexColors: true,
      map,
      normalMap,
      normalScale: new T.Vector2(0.63, 0.63),
      aoMap: orm,
      roughnessMap: orm,
      roughness: 1,
    }),
  )
}

// Batch vegetation by 34 m sectors. Props beyond the fog plane are never submitted.
export class FieldView {
  private renderer: T.WebGLRenderer
  private scene = new T.Scene()
  private camera = new T.PerspectiveCamera(56, 1, 0.042, 370)
  private sky = new T.Mesh(
    new T.SphereGeometry(290, 48, 25),
    new T.MeshBasicMaterial({ side: T.BackSide, fog: false }),
  )
  private fog = new T.FogExp2(skyTint, 0.019)
  private assets = new Map<string, GLTF>()
  private textures: T.Texture[] = []
  private batches: { core: T.InstancedMesh; z: number; kind: string }[] = []
  private player!: Cast
  private enemies = new Map<string, Cast>()
  private people: Cast[] = []
  private person?: Cast
  private objectives: T.Object3D[] = []
  private helper = new T.PointLight(0xff6620, 8, 6)
  private sun = new T.DirectionalLight(0xffe5c2, 2.48)
  private fill = new T.HemisphereLight(0xc0d8ed, 0x928374, 1.99)
  private torch = new T.PointLight(0xffeaca, 0, 14)
  private rain!: T.LineSegments<T.BufferGeometry, T.LineBasicMaterial>
  private flash: T.Sprite[] = []
  private vapor: T.Sprite[] = []
  private flames: T.Sprite[] = []
  private sea!: T.Mesh<T.PlaneGeometry, T.MeshStandardMaterial>
  private targetLight = new T.PointLight(0xff854b, 4.5, 3.7)
  private dots!: T.Texture
  private streaks: T.Line[] = []
  private impacts: T.Sprite[] = []
  private focusHeight = 1.6
  private boom = 3.26
  private fogRange = 1
  private zoom = 0
  private w = 0
  private h = 0
  private quality = -1
  private aimSprite!: T.Sprite
  private lamp!: T.Sprite
  private enemyFlash!: T.Sprite
  private tmp = new T.Vector3()
  readonly canvas: HTMLCanvasElement
  private disposed = false
  private budget = 1
  private frameCost = 0
  private game: Mission
  constructor(canvas: HTMLCanvasElement, game: Mission) {
    this.game = game
    this.canvas = canvas
    this.renderer = new T.WebGLRenderer({
      canvas,
      antialias: false,
      powerPreference: 'high-performance',
      alpha: false,
    })
    this.renderer.setClearColor('#1d2b32')
    this.sun.position.set(27, 25, -29)
    this.scene.fog = this.fog
    this.scene.add(this.fill, this.sun, this.helper, this.targetLight, this.torch)
    this.helper.position.set(-4.1, 2, -11)
  }

  async load() {
    const images = new T.TextureLoader(),
      loader = new GLTFLoader()
    const sites: Site[] = await fetch(asset('World.json')).then((r) => r.json())
    if (this.disposed) return
    this.game.setTerrain(sites)
    const names = [
      ...new Set([
        ...sites.map((p) => p.kind),
        ...targets.map((p) => p.model),
        'Sentry',
        'Warden',
        'Ajax',
        'AR4',
        'K9',
      ]),
    ]
    names.push(...['Ajax', 'Sentry', 'Warden', 'Eldraski', 'Airman'].map((name) => name + 'Mobile'))
    const [
      sky,
      trail,
      grit,
      weave,
      fibre,
      rough,
      tidal,
      sandNormal,
      sandPack,
      paint,
      metalNormal,
      metalPack,
      rock,
      rockNormal,
      rockPack,
      sparks,
    ] = await Promise.all(
      [
        art('Storm'),
        ...['Trail', 'Grit', 'Weave', 'Fibre', 'Roughness'].map((k) => asset(`Textures/${k}.png`)),
        ...['Tidal', 'Alloy', 'Basalt'].flatMap((n) =>
          ['.jpg', 'N.png', 'ORM.png'].map((t) => asset(`Textures/${n}${t}`)),
        ),
        asset('Textures/Sparks.png'),
      ].map((p) => images.loadAsync(p)),
    )
    if (this.disposed) return
    this.textures.push(
      sky,
      trail,
      grit,
      weave,
      fibre,
      rough,
      tidal,
      sandNormal,
      sandPack,
      paint,
      metalNormal,
      metalPack,
      rock,
      rockNormal,
      rockPack,
      sparks,
    )
    for (const tex of this.textures) if (tex !== sky && tex !== sparks) tex.wrapT = tex.wrapS = T.RepeatWrapping
    for (const color of [tidal, paint, rock, sparks]) color.colorSpace = T.SRGBColorSpace
    sky.colorSpace = T.SRGBColorSpace
    sky.offset.y = -0.258
    this.sky.material.map = sky
    this.scene.add(this.sky)
    this.scene.add(ground(tidal, sandNormal, sandPack, sites))
    this.sea = new T.Mesh(
      new T.PlaneGeometry(184, 373),
      new T.MeshStandardMaterial({
        color: '#325461',
        roughness: 0.26,
        normalMap: grit,
        normalScale: new T.Vector2(0.46, 0.4),
      }),
    )
    this.sea.rotation.x = -Math.PI / 2
    this.sea.position.set(-46, -0.096, -120)
    this.scene.add(this.sea)
    const waterNormal = grit.clone()
    waterNormal.repeat.set(19, 62)
    waterNormal.needsUpdate = true
    this.textures.push(waterNormal)
    this.sea.material.normalMap = waterNormal
    for (const tex of [weave, fibre, rough]) tex.wrapS = tex.wrapT = T.RepeatWrapping
    this.dots = spriteTexture(false)
    this.textures.push(this.dots)
    const fabric = new T.MeshStandardMaterial({
      vertexColors: true,
      map: weave,
      roughnessMap: rough,
      roughness: 0.99,
      normalMap: fibre,
      normalScale: new T.Vector2(0.22, 0.22),
      metalness: 0.08,
    })
    const surface = new T.MeshLambertMaterial({ vertexColors: true, map: trail })
    const alloy = new T.MeshStandardMaterial({
      vertexColors: true,
      map: paint,
      normalMap: metalNormal,
      aoMap: metalPack,
      metalnessMap: metalPack,
      roughnessMap: metalPack,
      roughness: 0.93,
      metalness: 0.4,
    })
    const stone = new T.MeshStandardMaterial({
      vertexColors: true,
      map: rock,
      normalMap: rockNormal,
      aoMap: rockPack,
      roughnessMap: rockPack,
      roughness: 1,
    })
    const steel = new Set([
      'AR4',
      'K9',
      'Mast',
      'Rack',
      'Watch',
      'Cabin',
      'Wreck',
      'Flood',
      'Crate',
      'Barrels',
      'Diesel',
      'Medic',
      'Cache',
      'Jammer',
      'Tracker',
      'Radio',
    ])
    const cliffs = new Set(['Portal', 'Rib', 'Basalt', 'Reef', 'Granite'])
    await Promise.all(
      names.map(async (name) => {
        const file = await loader.loadAsync(asset(`Models/${name}.glb`))
        if (this.disposed) return
        file.scene.traverse((o) => {
          if (!(o instanceof T.Mesh)) return
          o.material.dispose()
          o.material = file.animations.length
            ? fabric
            : steel.has(name)
              ? alloy
              : cliffs.has(name)
                ? stone
                : surface
        })
        this.assets.set(name, file)
      }),
    )
    if (this.disposed) {
      fabric.dispose()
      surface.dispose()
      alloy.dispose()
      stone.dispose()
      return
    }
    const groups = new Map<string, Site[]>()
    for (const o of sites) {
      const tag = o.kind + Math.floor(o.z / 34)
      if (!groups.has(tag)) groups.set(tag, [])
      groups.get(tag)!.push(o)
    }
    for (const group of groups.values()) {
      const { kind, z } = group[0]
      const obj = this.assets.get(kind)!.scene.children[0] as T.Mesh
      const batch = new T.InstancedMesh(obj.geometry, obj.material, group.length)
      group.forEach((o, i) => {
        pose.position.set(o.x, o.y, -o.z)
        pose.rotation.y = Math.PI - (o.a * Math.PI) / 180
        pose.scale.setScalar(o.s)
        pose.updateMatrix()
        batch.setMatrixAt(i, pose.matrix)
        batch.setColorAt(i, new T.Color().setScalar(0.84 + Math.sin(i * 1.34) * 0.16))
      })
      batch.computeBoundingSphere()
      this.scene.add(batch)
      this.batches.push({ core: batch, z: Math.floor(z / 34) * 34 + 17, kind })
    }
    this.player = this.actor('Ajax', true)
    for (const a of this.game.mob) this.enemies.set(a.id, this.actor(a.model, true))
    targets.forEach((t) => {
      let obj: T.Object3D
      if (t.model === 'Airman' || t.model === 'Eldraski') {
        const person = this.actor(t.model, false)
        this.people.push(person)
        obj = person.root
        if (t.model === 'Eldraski') this.person = person
      } else {
        obj = this.copy(t.model)
        this.scene.add(obj)
      }
      obj.position.set(t.x, 0, -t.z)
      this.objectives.push(obj)
    })
    this.effects(sparks)
  }
  adapt(ms: number) {
    this.frameCost = this.frameCost * 0.91 + Math.min(280, ms) * 0.09
    // Reduce fill and foliage if the device repeatedly misses the selected frame budget.
    if (this.frameCost > Math.max(52, 1670 / this.game.prefs.fps) && this.budget > 0.44) {
      this.budget = Math.max(0.44, this.budget - 0.21)
      this.quality = -1
      this.frameCost = 0
    }
  }
  private copy(name: string) {
    return this.assets.get(name)!.scene.clone()
  }
  private actor(name: string, armed: boolean) {
    const gltf = this.assets.get(name)!,
      root = this.copy(name),
      mixer = new T.AnimationMixer(root)
    const shadow = new T.Mesh(
      new T.PlaneGeometry(2, 1.43),
      new T.MeshBasicMaterial({
        map: this.dots,
        color: 0x100906,
        depthWrite: false,
        transparent: true,
        opacity: 0.85,
      }),
    )
    shadow.rotation.x = -Math.PI / 2
    const actor: Cast = { root, mixer, shadow, actions: {}, now: '', detail: [], low: false }
    const reduced = this.assets.get(name + 'Mobile')!.scene
    root.traverse((mesh) => {
      if (!(mesh instanceof T.Mesh)) return
      const part = reduced.getObjectByName(mesh.name)
      if (part instanceof T.Mesh) actor.detail.push({ mesh, high: mesh.geometry, low: part.geometry })
    })
    for (const clip of gltf.animations) {
      const action = mixer.clipAction(clip)
      if (['Fall', 'Use', 'Land', 'Jump', 'Hit', 'Reload', 'Swap'].includes(clip.name)) {
        action.setLoop(T.LoopOnce, 1)
        action.clampWhenFinished = true
      }
      actor.actions[clip.name] = action
    }
    if (armed) {
      const mount = root.getObjectByName('Mount')!
      actor.mount = mount
      actor.rifle = this.copy('AR4')
      actor.pistol = this.copy('K9')
      mount.add(actor.rifle, actor.pistol)
    }
    this.scene.add(root, shadow)
    return actor
  }
  private animate(actor: Cast, anim: string, dt: number, x: number, z: number, yaw: number, gun = -1, y = 0) {
    const { root, mixer, shadow } = actor
    const low =
      this.game.prefs.quality === 0 ||
      Math.hypot(x - this.game.save.x, z - this.game.save.z) > (actor.low ? 13 : 16)
    if (actor.low !== low) {
      for (const part of actor.detail) part.mesh.geometry = low ? part.low : part.high
      actor.low = low
    }
    if (actor.now !== anim) {
      const transition = ['Land', 'Swap', 'Hit', 'Fire'].includes(anim) ? 0.06 : 0.14
      actor.actions[actor.now]?.fadeOut(transition)
      actor.now = anim
      actor.actions[anim].reset().fadeIn(transition).play()
    }
    const rate = actor.actions[anim]
    if (['Walk', 'Run', 'Jog', 'Stalk', 'Strafe'].includes(anim)) {
      const speed =
        actor === this.player
          ? this.game.speed
          : Math.hypot(x - root.position.x, z + root.position.z) / Math.max(dt, 0.001)
      rate.timeScale = clamp(
        (rate.getClip().duration * speed) / (2 * stride(speed, anim === 'Stalk')),
        0.52,
        1.55,
      )
    } else if (anim === 'Reload') rate.timeScale = rate.getClip().duration / this.game.weapon.reloadSeconds
    mixer.update(dt)
    root.position.set(x, y, -z)
    root.rotation.y = Math.PI - yaw
    shadow.position.set(x, 0.035, -z)
    shadow.visible = root.visible
    if (actor.rifle) actor.rifle.visible = gun === 1
    if (actor.pistol) actor.pistol.visible = gun === 0
  }
  private effects(sparks: T.Texture) {
    const haze = spriteTexture(true)
    this.textures.push(haze)
    const sprite = (color: number, add: boolean) => {
      const obj = new T.Sprite(
        new T.SpriteMaterial({
          map: add ? this.dots : haze,
          color,
          transparent: true,
          opacity: 0.55,
          depthWrite: false,
          blending: add ? T.AdditiveBlending : T.NormalBlending,
        }),
      )
      this.scene.add(obj)
      return obj
    }
    for (let i = 0; i < 24; i++) this.vapor.push(sprite(i < 14 ? 0x22212a : 0xcedada, false))
    for (let i = 0; i < 21; i++) this.flames.push(sprite(i % 3 ? 0xff5508 : 0xffbc43, true))
    for (let i = 0; i < 8; i++) this.flash.push(sprite(0xff4517, true))
    this.aimSprite = sprite(0xffdf86, true)
    this.lamp = sprite(0xff9a47, true)
    this.enemyFlash = sprite(0xff8437, true)
    for (let i = 0; i < 6; i++) {
      const line = new T.Line(
        new T.BufferGeometry().setAttribute('position', new T.BufferAttribute(new Float32Array(6), 3)),
        new T.LineBasicMaterial({ color: 0xffc685, transparent: true, opacity: 0.68, depthWrite: false }),
      )
      line.frustumCulled = false
      this.scene.add(line)
      this.streaks.push(line)
      const burst = sprite(0xffaf49, true)
      burst.material.map = sparks
      this.impacts.push(burst)
    }
    const vertices = []
    for (let i = 0; i < 342; i++) {
      const x = Math.random() * 27 - 13,
        y = Math.random() * 15,
        z = Math.random() * 37 - 25
      vertices.push(x, y, z, x + 0.042, y - 0.28, z)
    }
    this.rain = new T.LineSegments(
      new T.BufferGeometry().setAttribute('position', new T.Float32BufferAttribute(vertices, 3)),
      new T.LineBasicMaterial({ color: 0xd1eefc, opacity: 0.19, transparent: true, depthWrite: false }),
    )
    this.rain.frustumCulled = false
    this.scene.add(this.rain)
  }
  private vfx() {
    const g = this.game,
      s = g.save,
      time = s.time
    const rain = this.rain.geometry.attributes.position
    this.rain.visible = !g.cave && g.prefs.quality !== 0 && !g.prefs.reduced
    this.rain.position.set(s.x, 0, -s.z)
    if (this.rain.visible) {
      for (let j = 0; j < rain.count; j += 2) {
        const h = (90 + j * 17.1 - ((time * 13.2) % 15)) % 15
        rain.setY(j, h)
        rain.setY(j + 1, h - 0.28)
      }
      rain.needsUpdate = true
    }
    for (let i = 0; i < this.vapor.length; i++) {
      const particle = this.vapor[i],
        fire = i < 14,
        phase = (i * 0.31 + time * 0.137) % 1
      particle.visible = fire ? s.z < 70 : g.smoke > 0
      if (!particle.visible) continue
      particle.position.set(
        (fire ? -5 : -5) + Math.sin(14 * i) * 1.4 + phase * 4,
        fire ? 1.4 + phase * 9 : 0.75 + phase * 3,
        fire ? -11.2 + Math.cos(i) : -201 + Math.cos(i) * 3,
      )
      particle.scale.setScalar((fire ? 2 : 6) + phase * 6)
      particle.material.opacity = (1 - phase) * 0.58 * (fire ? 1 : Math.min(g.smoke, 1))
    }
    this.flames.forEach((p, i) => {
      p.visible = s.z < 61
      if (!p.visible) return
      const f = (i * 0.276 + time * 0.72) % 1
      p.position.set(
        -4.18 + Math.sin(i * 3.42) * 1.26 + f * 0.36,
        1 + 3.3 * f,
        -10.35 + Math.cos(i * 2.71) * 1.3,
      )
      p.scale.set(1.36 - f * 0.56, 2.36 - f, 1)
      p.material.opacity = 0.95 * (1 - f)
    })
    this.helper.intensity = 15 + Math.sin(time * 22) * 4
    this.lamp.position.set(g.target.x, 0.98 + Math.sin(time * 3) * 0.047, -g.target.z)
    this.lamp.scale.setScalar(0.92)
    this.targetLight.position.copy(this.lamp.position)
    this.aimSprite.visible = g.flash > 0
    if (g.flash > 0) {
      const source = this.player.mount!
      this.aimSprite.position.copy(source.localToWorld(unit.set(0, 0.09, s.gun ? 0.78 : 0.19)))
      this.aimSprite.scale.setScalar(0.63)
    }
    let n = 0
    this.enemyFlash.visible = false
    for (const a of g.mob) {
      if (a.flash > 0) {
        this.enemyFlash.visible = true
        this.enemyFlash.position.set(a.x, 1.45, -a.z)
        this.enemyFlash.scale.setScalar(1.12)
      }
      if (a.windup <= 0 || n >= 8) continue
      const light = this.flash[n++]
      light.visible = true
      light.position.set(a.x, 1.5, -a.z)
      light.scale.setScalar(1.3 - a.windup)
    }
    for (; n < this.flash.length; n++) this.flash[n].visible = false
    this.streaks.forEach((line, i) => {
      const trace = g.shotLines[i]
      const burst = this.impacts[i]
      burst.visible = !!trace && trace.friendly
      line.visible = !!trace
      if (!trace) return
      if (burst.visible) {
        burst.position.set(trace.to.x, trace.impact, -trace.to.z)
        burst.scale.setScalar(0.72 + (0.1 - trace.life) * 4)
        burst.material.rotation = s.shots * 1.6
        burst.material.opacity = Math.min(0.92, trace.life * 16)
      }
      const attr = line.geometry.attributes.position
      attr.setXYZ(0, trace.from.x, trace.altitude, -trace.from.z)
      attr.setXYZ(1, trace.to.x, trace.impact, -trace.to.z)
      attr.needsUpdate = true
    })
  }
  private pin(p: Point, height: number): Pin {
    const s = this.game.save
    const v = this.tmp.set(p.x, height, -p.z).project(this.camera)
    const behind = v.z > 1,
      theta = turn(bearing(s, p) - s.yaw)
    return {
      behind,
      x: behind ? (theta > 0 ? 0.93 : 0.07) : clamp(0.5 + v.x * 0.5, 0.06, 0.94),
      y: behind ? 0.53 : clamp(0.5 - v.y * 0.5, 0.17, 0.77),
      d: dist(s, p),
    }
  }
  frame(dt: number): Projection {
    const g = this.game,
      s = g.save,
      q = g.prefs.quality
    const w = Math.max(1, this.canvas.clientWidth),
      h = Math.max(1, this.canvas.clientHeight)
    if (w !== this.w || h !== this.h || q !== this.quality) {
      this.renderer.setPixelRatio(
        Math.min(
          devicePixelRatio,
          [1, 1.38, 2][q],
          Math.max(540, [860, 1330, 1800][q] * this.budget) / Math.max(w, h),
        ),
      )
      this.renderer.setSize(w, h, false)
      this.w = w
      this.h = h
      this.quality = q
    }
    const zoom = (this.zoom += ((g.aim ? 1 : 0) - this.zoom) * (1 - Math.exp(-dt * 17)))
    const shake = g.prefs.reduced ? 0 : g.hurt * 0.014 + g.kick * (s.gun ? 0.18 : 0.25) + g.landing * 0.015
    const yaw = s.yaw,
      pitch = g.pitch - shake,
      cam = this.camera
    cam.aspect = w / h
    cam.fov = 55 + (w < h ? 12 : 0) - zoom * 14
    cam.updateProjectionMatrix()
    const shoulder = (w < h ? 0.34 : 0.58) - 0.08 * zoom
    this.focusHeight += (g.sight + 0.13 + g.height - this.focusHeight) * (1 - Math.exp(-dt * 19))
    const eye = this.focusHeight
    const pivot = { x: s.x + shoulder * Math.cos(yaw), z: s.z - shoulder * Math.sin(yaw) }
    const len = g.ray(pivot, yaw + Math.PI, 3.36 - zoom * 1.88, eye, Math.tan(pitch), 0.18)
    const safe = Math.max(0.33, len - 0.1)
    this.boom = safe < this.boom ? safe : this.boom + (safe - this.boom) * (1 - Math.exp(-dt * 13))
    const gap = this.boom
    cam.position.set(
      s.x - Math.sin(yaw) * gap + shoulder * Math.cos(yaw),
      Math.max(0.38, eye + gap * Math.tan(pitch)),
      -s.z + Math.cos(yaw) * gap + shoulder * Math.sin(yaw),
    )
    cam.rotation.order = 'YXZ'
    cam.rotation.set(-pitch, -yaw, shake * Math.sin(s.time * 79), 'YXZ')
    cam.updateMatrixWorld()
    this.sky.position.copy(cam.position)
    const canopy = clamp((s.z - 56) / 33, 0, 1),
      inside = clamp(Math.min(s.z - 207, 240 - s.z) / 4, 0, 1)
    this.fog.color.copy(skyTint).lerp(forestTint, canopy).lerp(caveTint, inside)
    this.fogRange += (Number(q === 0) - this.fogRange) * (1 - Math.exp(-dt * 4))
    this.fog.density = 0.018 + 0.011 * canopy + 0.043 * inside + 0.005 * this.fogRange
    this.fill.intensity = 2.03 - 0.27 * canopy - inside * 1.27
    this.sun.intensity = 3.1 - 2.59 * inside
    this.torch.position.set(s.x + Math.sin(yaw) * 1.1, 1.63, -s.z - Math.cos(yaw) * 1.1)
    this.torch.intensity = 1.12 + inside * 37
    this.sea.material.normalMap!.offset.set(s.time * 0.014, s.time * 0.025)
    for (const b of this.batches) {
      const small = b.kind === 'Reeds' || b.kind === 'Fern' || b.kind === 'Bromeliad'
      const foliage = small || b.kind === 'Fan' || b.kind === 'Palm' || b.kind === 'Kapok'
      b.core.visible = Math.abs(b.z - s.z) < (small ? 49 : foliage ? 60 : 87)
      // Never cull collidable trunks and leave invisible movement blockers.
      if (small)
        b.core.count = Math.ceil(
          b.core.instanceMatrix.count * (q === 0 ? 0.49 : q === 1 ? 0.83 : 1) * (this.budget < 0.65 ? 0.77 : 1),
        )
      if (b.core.visible && small && !g.prefs.reduced) b.core.position.x = Math.sin(s.time * 2.45 + b.z) * 0.033
    }
    let anim = g.aim || g.cooldown > 0 ? 'Aim' : 'Idle'
    if (g.moving) anim = g.aim || g.cooldown > 0 ? 'Strafe' : g.run ? 'Run' : g.speed > 2.4 ? 'Jog' : 'Walk'
    if (g.crouch) anim = g.moving ? 'Stalk' : 'Low'
    if (g.kick && !g.moving && !g.crouch) anim = 'Fire'
    if (g.hurt > 0.46) anim = 'Hit'
    if (g.landing) anim = 'Land'
    if (g.height) anim = 'Jump'
    if (g.use) anim = 'Use'
    if (g.swap) anim = 'Swap'
    if (g.reload) anim = 'Reload'
    if (s.hp <= 0) anim = 'Fall'
    this.animate(this.player, anim, dt, s.x, s.z, g.body, g.armed ? s.gun : -1, g.height)
    this.player.root.visible = gap > 0.69
    this.player.mount!.position.z = 0.291 - g.flash * 0.7
    const locals: Projection['locals'] = []
    for (const a of g.mob) {
      const actor = this.enemies.get(a.id)!
      actor.root.visible = actor.shadow.visible = dist(s, a) < 45 && a.fall < 8
      if (!actor.root.visible) continue
      this.animate(
        actor,
        a.hp <= 0
          ? 'Fall'
          : a.hit > 0
            ? 'Hit'
            : a.tracking
              ? a.flash
                ? 'Fire'
                : a.moved
                  ? 'Strafe'
                  : 'Aim'
              : a.moved
                ? 'Walk'
                : a.memory
                  ? 'Look'
                  : 'Idle',
        dt,
        a.x,
        a.z,
        a.yaw,
        1,
      )
      if (a.hp > 0 && a.alert > 0.15) {
        const p = this.pin(a, 2.22)
        if (!p.behind) locals.push({ p, alert: a.alert, hot: a.tracking, winding: a.windup > 0, hp: a.hp })
      }
    }
    this.objectives.forEach((obj, i) => {
      if (i === 7 && s.step > 7) return
      obj.visible = (i >= s.step || i === 3) && dist(s, targets[i]) < 56
    })
    this.animate(this.people[0], s.decisions['choice.medkit'] === 'A' ? 'Radio' : 'Low', dt, 3, 73, 0.54)
    const doc = this.person!
    if (s.step > 7) {
      doc.root.visible = true
      const destX = s.x - 1.68 * Math.sin(yaw) - 1.14 * Math.cos(yaw),
        destZ = s.z - 1.68 * Math.cos(yaw) + 1.14 * Math.sin(yaw)
      const pos = doc.root.position,
        walking = Math.hypot(pos.x - destX, pos.z + destZ) > 0.66
      pos.lerp(unit.set(destX, 0, -destZ), Math.min(1, dt * 3.75))
      this.animate(doc, walking ? 'Walk' : 'Idle', dt, pos.x, -pos.z, g.body)
    } else this.animate(doc, 'Low', dt, 8, 164, 0.45)
    this.vfx()
    this.renderer.render(this.scene, cam)
    return { pin: this.pin(g.target, 2.24), locals }
  }
  dispose() {
    this.disposed = true
    const dispose = (o: T.Object3D) => {
      if (o instanceof T.Mesh || o instanceof T.Line || o instanceof T.Sprite) {
        if (o instanceof T.InstancedMesh) o.dispose()
        o.geometry.dispose()
        for (const m of Array.isArray(o.material) ? o.material : [o.material]) m.dispose()
      }
    }
    this.scene.traverse(dispose)
    for (const asset of this.assets.values()) asset.scene.traverse(dispose)
    for (const texture of this.textures) texture.dispose()
    this.renderer.dispose()
  }
}
