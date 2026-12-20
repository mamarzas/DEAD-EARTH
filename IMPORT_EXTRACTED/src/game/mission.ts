import {
  clamp,
  dist,
  enemies,
  finishObjective,
  guns,
  hasKit,
  restore,
  store,
  targets,
  type Point,
  type Save,
  type Settings,
} from './state'
import { sound } from './audio'

export type Site = Point & { kind: string; r: number; h: number; a: number; y: number; s: number }
export type Threat = ReturnType<typeof patrol>
export type Action =
  | 'interact'
  | 'jump'
  | 'aim'
  | 'sprint'
  | 'crouch'
  | 'reload'
  | 'switch'
  | 'heal'
  | 'pistol'
  | 'rifle'
  | 'fire'
  | 'center'
export type Signal =
  | 'lost'
  | 'trace'
  | 'freed'
  | 'end'
  | 'briefing'
  | 'checkpoint'
  | 'healed'
  | 'extra'
  | 'positions'
  | 'savedFailed'
export type Shot = { from: Point; to: Point; altitude: number; impact: number; friendly: boolean; life: number }
export const optional = { x: -6, z: 25 }
export const turn = (angle: number) => Math.atan2(Math.sin(angle), Math.cos(angle))
export const bearing = (a: Point, b: Point) => Math.atan2(b.x - a.x, b.z - a.z)
function patrol(initial: (typeof enemies)[number]) {
  return {
    ...initial,
    home: { x: initial.x, z: initial.z },
    last: { x: initial.x, z: initial.z },
    hp: initial.model === 'Warden' ? 134 : 80,
    yaw: Math.atan2(initial.x2 - initial.x, initial.z2 - initial.z),
    forward: true,
    alert: 0,
    memory: 0,
    windup: 0,
    cooldown: 0,
    moved: false,
    hit: 0,
    fall: 0,
    flash: 0,
    tracking: false,
    visible: false,
    stuck: 0,
  }
}

export class Mission {
  sites: Site[] = []
  obstacles: Site[] = []
  mob = enemies.map(patrol)
  keys = new Set<string>()
  stick = { x: 0, z: 0 }
  input = { run: false, fire: false, aim: false }
  height = 0
  vy = 0
  run = false
  moving = false
  crouch = false
  aim = false
  aimToggle = false
  sprintToggle = false
  pitch = 0.105
  body = 0
  vx = 0
  vz = 0
  stepClock = 0
  hurt = 0
  reload = 0
  cooldown = 0
  kick = 0
  hit = 0
  hitKind = 0
  flash = 0
  recoil = 0
  grace = 3
  smoke = 0
  use = 0
  combat = 0
  damageAngle = 0
  shotLines: Shot[] = []
  guided = false
  paused = true
  nextRadio: string[] = []
  lastAuto = 0
  available = true
  readonly save: Save
  prefs: Settings
  message: (signal: Signal) => void
  constructor(save: Save, prefs: Settings, message: (signal: Signal) => void) {
    this.save = save
    this.prefs = prefs
    this.message = message
    this.body = save.yaw
    this.lastAuto = save.time
    this.mob = this.mob.filter((a) => !save.killed.includes(a.id))
  }

  get armed() {
    return this.save.step >= 3
  }
  get target() {
    return targets[this.save.step] ?? targets[targets.length - 1]
  }
  get close() {
    return dist(this.save, this.target) < 3.25
  }
  get cache() {
    return !this.save.extra && this.save.step >= 2 && dist(this.save, optional) < 2.7 && !this.close
  }
  get weapon() {
    return guns[this.save.gun]
  }
  get alert() {
    return this.combat > 0
  }
  get sight() {
    return this.crouch ? 0.89 : 1.47
  }
  get cave() {
    return this.save.z > 209 && this.save.z < 239
  }
  get inCover() {
    return this.crouch && this.obstacles.some((p) => p.h >= 0.8 && dist(this.save, p) < p.r + 1.1)
  }
  setTerrain(data: Site[]) {
    this.sites = data
    this.obstacles = data.filter((p) => p.r > 0)
  }
  suspend(stop: boolean) {
    this.paused = stop
    this.keys.clear()
    this.stick.x = this.stick.z = 0
    this.input = { run: false, aim: false, fire: false }
    this.aim = this.aimToggle = this.sprintToggle = false
    this.vx = this.vz = 0
  }
  commit(replace = false) {
    if (this.save.hp <= 0) return
    if (!store(this.save, replace) && this.available) {
      this.available = false
      this.message('savedFailed')
    }
    this.lastAuto = this.save.time
  }
  restart() {
    restore(this.save)
    this.suspend(false)
    this.pitch = 0.105
    this.body = this.save.yaw
    this.vy = this.height = this.hurt = this.reload = this.recoil = this.combat = this.hit = 0
    this.grace = 6
    this.crouch = false
    this.shotLines = []
    for (const a of this.mob) if (a.hp > 0) Object.assign(a, patrol(enemies.find((e) => e.id === a.id)!))
    this.commit()
  }
  look(dx: number, dy: number) {
    if (this.paused) return
    const speed = (0.00075 + this.prefs.sensitivity * 0.000047) * (this.aim ? 0.67 : 1)
    this.save.yaw = turn(this.save.yaw + dx * speed)
    this.pitch = clamp(this.pitch + dy * speed * (this.prefs.invert ? -1 : 1), -0.57, 1.02)
  }

  perform(act: Action) {
    if (this.paused) return
    const s = this.save
    switch (act) {
      case 'center':
        s.yaw = bearing(s, this.target)
        this.pitch = 0.08
        return
      case 'jump':
        if (this.height === 0) {
          this.vy = 5.6
          this.crouch = false
          sound.fx('Jump', 0.47)
        }
        return
      case 'crouch':
        this.crouch = !this.crouch
        this.sprintToggle = false
        return
      case 'sprint':
        this.sprintToggle = !this.sprintToggle
        this.crouch = false
        return
      case 'interact':
        this.interact()
        return
      case 'heal':
        this.heal()
        return
    }
    if (!this.armed) return
    if (act === 'aim') {
      this.aimToggle = !this.aimToggle
      return
    }
    if (act === 'fire') {
      this.fire()
      return
    }
    if (act === 'reload') {
      if (!this.reload && s.mag[s.gun] < this.weapon.magazineSize && s.stock[s.gun] > 0) {
        this.reload = this.weapon.reloadSeconds
        sound.fx('Reload', 0.8, 0, s.gun ? 1 : 1.3)
      }
      return
    }
    const next = act === 'switch' ? 1 - s.gun : act === 'pistol' ? 0 : 1
    if (next !== s.gun) {
      s.gun = next
      this.reload = 0
      this.use = 0.28
      this.cooldown = 0.31
      sound.fx('Equip', 0.8)
    }
  }
  heal() {
    if (hasKit(this.save) && this.save.hp < 100) {
      this.save.medUsed = true
      this.save.hp = 100
      this.use = 0.85
      this.commit()
      sound.fx('Health')
      this.message('healed')
    }
  }
  private interact() {
    if (this.cache) {
      this.save.extra = true
      this.save.stock[1] += 45
      this.save.hp = 100
      sound.fx('Equip')
      this.commit()
      this.message('extra')
      return
    }
    if (!this.close) {
      this.perform('center')
      this.message('positions')
      return
    }
    if (this.save.step === 3 || this.save.step === 8) {
      this.message('trace')
      return
    }
    if (this.save.step === 7) {
      this.message('freed')
      return
    }
    this.advance()
  }
  advance(choice?: 'A' | 'B') {
    const s = this.save
    if (!this.close || !finishObjective(s, this.target.id, choice)) return
    this.use = 0.62
    this.grace = Math.max(2, this.grace)
    this.commit()
    const step = s.step
    this.nextRadio.length = 0
    if (step === 1) this.cue('dlg.shore.01')
    if (step === 2) this.cue('kit')
    if (step === 3) this.cue('dlg.contact.01')
    if (step === 4) this.cue(choice === 'A' ? 'rescue' : 'leave')
    if (step === 5) this.cue('forest')
    if (step === 6) this.cue('patrol')
    if (step === 7) this.cue('breach')
    if (step === 9) this.cue('dlg.escape.01')
    if (step === 10) {
      this.smoke = 15
      sound.fx('Smoke')
      this.cue('early')
    }
    if (step === 11) this.cue('locator')
    if (step === 12) this.cue('exit')
    sound.fx(step === 2 ? 'Health' : step === 3 ? 'Equip' : 'Checkpoint', 0.7)
    if (step === 4 || step === 9) this.message('briefing')
    else if (step === targets.length) this.message('end')
    else this.message('checkpoint')
  }
  cue(key: string) {
    if (!this.save.seen.includes(key) && !this.nextRadio.includes(key)) this.nextRadio.push(key)
  }

  // Terrain uses metres on an X/Z plane. Resolve overlaps after each fixed movement step.
  private move(p: Point, x: number, z: number, height = 0) {
    p.x += x
    p.z += z
    const half = p.z > 208 && p.z < 239 ? 5 : 17
    p.x = clamp(p.x, p.z < 55 ? -8.7 : -half, half)
    p.z = clamp(p.z, -3, 282)
    for (const o of this.obstacles) {
      if (Math.abs(o.z - p.z) > o.r + 0.43 || height > o.h) continue
      const d = dist(p, o),
        gap = o.r + 0.37
      if (d < gap && d > 0) {
        p.x = o.x + ((p.x - o.x) * gap) / d
        p.z = o.z + ((p.z - o.z) * gap) / d
      }
    }
    p.x = clamp(p.x, -17, 17)
    p.z = clamp(p.z, -3, 282)
  }
  // A horizontal segment/cylinder query serves occlusion, cover and third-person camera collision.
  ray(origin: Point, angle: number, distance: number, h: number, pitch: number, radius = 0) {
    const x = Math.sin(angle),
      z = Math.cos(angle)
    let nearest = distance
    for (const o of this.obstacles) {
      const dx = o.x - origin.x,
        dz = o.z - origin.z,
        r = o.r + radius
      const along = dx * x + dz * z
      if (along < 0 || along > nearest + r) continue
      const side = dx * z - dz * x
      if (Math.abs(side) >= r) continue
      const at = Math.max(0.01, along - Math.sqrt(r * r - side * side))
      if (h + at * pitch <= o.h + radius) nearest = Math.min(nearest, at)
    }
    return nearest
  }
  private blocked(a: Point, b: Point, ha: number, hb: number) {
    const len = dist(a, b)
    return this.ray(a, bearing(a, b), len, ha, (hb - ha) / Math.max(len, 0.01)) < len - 0.01
  }
  private noise(range: number) {
    const s = this.save
    for (const a of this.mob) {
      if (a.hp <= 0 || dist(s, a) > range || a.tracking) continue
      const allowed = this.blocked(a, s, 1.3, 1) ? 0.62 * range : range
      if (dist(s, a) > allowed) continue
      a.memory = 4.8
      a.alert = Math.max(0.45, a.alert)
      a.last = { x: s.x, z: s.z }
    }
  }
  aimAt() {
    const s = this.save
    let best: Threat | undefined,
      weight = Infinity,
      head = false
    const assist = this.prefs.assist ? (this.prefs.touch ? 0.103 : 0.065) : 0.005
    for (const a of this.mob) {
      if (a.hp <= 0) continue
      const d = dist(s, a),
        diff = turn(bearing(s, a) - s.yaw)
      if (d > this.weapon.range || Math.abs(diff) > 1.15) continue
      const X = Math.abs(Math.sin(diff) * d - 0.51)
      const Y = this.sight + this.height + 0.08 - Math.tan(this.pitch) * (d + (this.aim ? 1.5 : 3.25))
      const error = Math.hypot(Math.max(0, X - 0.31), Math.max(0, Math.abs(Y - 0.98) - 0.82))
      if (error > 0.11 + assist * d || this.blocked(s, a, this.height + this.sight, clamp(Y, 0.77, 1.78)))
        continue
      const w = error + d * 0.03
      if (w < weight) {
        weight = w
        best = a
        head = Y >= 1.55 && X < 0.29
      }
    }
    return { best, head }
  }
  private fire() {
    if (!this.armed || this.cooldown > 0 || this.reload > 0) return
    const s = this.save,
      w = this.weapon
    if (!s.mag[s.gun]) {
      if (s.stock[s.gun]) this.perform('reload')
      else if (s.stock[1 - s.gun] || s.mag[1 - s.gun]) this.perform('switch')
      else {
        sound.fx('Empty')
        this.cooldown = 0.45
      }
      return
    }
    s.mag[s.gun]--
    s.shots++
    this.cooldown = 60 / w.roundsPerMinute
    this.flash = 0.087
    this.noise(w.noiseRadius)
    sound.fx(s.gun ? 'Rifle' : 'Pistol', 0.85, 0, 0.965 + Math.random() * 0.07)
    const { best, head } = this.aimAt()
    const spread = (this.aim ? w.aimSpreadDegrees : w.hipSpreadDegrees) + this.recoil * w.maximumSpreadBloom
    const d = best ? dist(s, best) : 80
    const connects =
      best && (d < 8 || Math.random() > Math.min(0.55, spread * d * (this.prefs.assist ? 0.003 : 0.006)))
    const start = { x: s.x + 0.21 * Math.cos(s.yaw), z: s.z - 0.21 * Math.sin(s.yaw) }
    const len = this.ray(s, s.yaw, 58, this.sight, -Math.tan(this.pitch))
    const end = connects ? best : { x: s.x + Math.sin(s.yaw) * len, z: s.z + Math.cos(s.yaw) * len }
    this.shotLines.push({
      from: start,
      to: end,
      altitude: this.sight,
      impact: connects ? 1.3 : Math.max(0.1, this.sight - Math.tan(this.pitch) * len),
      friendly: true,
      life: 0.095,
    })
    if (connects && best) {
      best.hp -= w.damage * (head ? 2 : 1)
      best.hit = 0.2
      best.memory = 6
      best.alert = 1
      best.last = { x: s.x, z: s.z }
      this.hit = 0.22
      this.hitKind = best.hp <= 0 ? 2 : 1
      sound.fx('Impact', 0.64)
      if (best.hp <= 0) {
        best.windup = 0
        s.killed.push(best.id)
        this.commit()
      }
    }
    this.recoil = Math.min(1, this.recoil + 0.32)
    this.kick = 0.09
    if (!this.prefs.reduced) this.pitch = Math.max(-0.57, this.pitch - 0.006 * w.recoilDegrees)
  }
  private attack(a: Threat, d: number) {
    a.windup = 0
    a.cooldown = a.model === 'Warden' ? 1.17 : 1.65
    a.flash = 0.09
    const s = this.save
    const diff = turn(bearing(s, a) - s.yaw)
    sound.fx('Hostile', Math.max(0.18, 0.84 - d * 0.028), Math.sin(diff))
    this.shotLines.push({
      from: { x: a.x, z: a.z },
      to: { x: s.x, z: s.z },
      altitude: 1.39,
      impact: this.sight - 0.26,
      friendly: false,
      life: 0.125,
    })
    if (this.grace > 0 || Math.random() < (this.run ? 0.4 : 0.12) + d * 0.009) return
    s.hp = Math.max(0, s.hp - (a.model === 'Warden' ? 16 : 11))
    this.damageAngle = diff
    this.hurt = 0.63
    sound.fx('Hurt', 0.61)
    if (s.hp <= 0) {
      this.paused = true
      this.message('lost')
    }
  }
  private think(a: Threat, dt: number) {
    const s = this.save
    a.flash = Math.max(0, a.flash - dt)
    a.hit = Math.max(0, a.hit - dt)
    if (a.hp <= 0) {
      a.fall += dt
      return
    }
    const d = dist(a, s)
    if (d > 52) return
    const bearingTo = bearing(a, s),
      angle = Math.abs(turn(bearingTo - a.yaw))
    const view = (a.alert > 0.82 ? 26 : 20) * (this.crouch ? 0.63 : 1)
    const sees =
      d < view &&
      (angle < (a.memory > 0 ? 1.33 : 0.89) || d < 2.9) &&
      this.smoke <= 0 &&
      !this.blocked(a, s, 1.55, this.height + this.sight - 0.1)
    a.visible = sees
    a.cooldown = Math.max(0, a.cooldown - dt)
    if (sees) {
      a.memory = 5.2
      a.last.x = s.x
      a.last.z = s.z
      a.alert = Math.min(1, a.alert + dt * (this.crouch ? 0.5 : 1.05) * (d < 7 ? 2 : 1))
    } else {
      a.memory = Math.max(0, a.memory - dt)
      a.alert = Math.max(0, a.alert - dt * (a.memory ? 0.11 : 0.48))
      a.windup = 0
    }
    const tracked = a.tracking
    a.tracking = sees && a.alert >= 0.98
    if (a.tracking && !tracked && this.combat <= 0) sound.fx('Alert', 0.6)
    if (a.tracking) this.combat = 3.4
    const goal = a.memory > 0 ? a.last : a.forward ? { x: a.x2, z: a.z2 } : a.home
    const left = dist(a, goal)
    a.moved = false
    const want = a.memory && left < 0.64 && !sees ? Math.sin(s.time * 1.8) * 2 : bearing(a, goal)
    a.yaw += turn(want - a.yaw) * Math.min(1, dt * 5.8)
    if (a.tracking && d < 17) {
      if (a.windup > 0) {
        a.windup -= dt
        if (a.windup <= 0) this.attack(a, d)
      } else if (!a.cooldown) a.windup = 0.79
    } else {
      a.windup = 0
      if (left > 0.55 && (!sees || a.tracking)) {
        const speed = dt * (a.memory ? 2.24 : 1.02),
          dir = want + (a.stuck > 0.32 ? 1.35 : 0)
        this.move(a, Math.sin(dir) * speed, Math.cos(dir) * speed)
        a.stuck = left - dist(a, goal) < speed * 0.23 ? a.stuck + dt : 0
        a.moved = true
        if (a.stuck > 1.8) {
          a.forward = !a.forward
          a.stuck = 0
        }
      } else if (!a.memory) a.forward = !a.forward
    }
  }
  tick(dt: number) {
    if (this.paused) return
    const s = this.save,
      held = (key: string) => Number(this.keys.has(key))
    s.time += dt
    if (s.time - this.lastAuto > 15) this.commit()
    this.look(
      550 * dt * (held('ArrowRight') - held('ArrowLeft')),
      350 * dt * (held('ArrowDown') - held('ArrowUp')),
    )
    this.aim = this.armed && (this.input.aim || this.aimToggle)
    this.run =
      !!(held('ShiftLeft') || held('ShiftRight') || this.input.run || this.sprintToggle) &&
      !this.crouch &&
      !this.aim
    const dx = held('KeyD') - held('KeyA') + this.stick.x,
      dz = held('KeyW') - held('KeyS') + this.stick.z
    const scale =
      (this.run ? 5.8 : this.crouch ? 1.38 : this.aim ? 1.83 : 3.26) / Math.max(1, Math.hypot(dx, dz))
    const x = (dx * Math.cos(s.yaw) + dz * Math.sin(s.yaw)) * scale,
      z = (dz * Math.cos(s.yaw) - dx * Math.sin(s.yaw)) * scale
    const acc = 1 - Math.exp(-17 * dt)
    this.vx += (x - this.vx) * acc
    this.vz += (z - this.vz) * acc
    this.moving = Math.hypot(this.vx, this.vz) > 0.25
    if (this.moving || this.aim || this.cooldown > 0) {
      const direction = this.aim || this.cooldown > 0 ? s.yaw : Math.atan2(this.vx, this.vz)
      this.body += turn(direction - this.body) * acc
    }
    this.vy -= 15 * dt
    this.height = Math.max(0, this.height + this.vy * dt)
    if (this.height === 0) {
      if (this.vy < -2) sound.fx('Land', 0.58)
      this.vy = 0
    }
    this.move(s, this.vx * dt, this.vz * dt, this.height)
    if (this.moving && this.height === 0) {
      this.stepClock -= dt
      if (this.stepClock <= 0) {
        this.stepClock = this.run ? 0.295 : this.crouch ? 0.59 : 0.46
        this.noise(this.run ? 15 : this.crouch ? 2 : 6)
        sound.fx(
          this.cave ? 'Stone' : s.z < 61 ? 'Sand' : 'Leaves',
          this.crouch ? 0.21 : 0.5,
          0,
          0.86 + Math.random() * 0.24,
        )
      }
    }
    this.hurt = Math.max(0, this.hurt - dt)
    this.kick = Math.max(0, this.kick - dt)
    this.flash = Math.max(0, this.flash - dt)
    this.hit = Math.max(0, this.hit - dt)
    this.grace = Math.max(0, this.grace - dt)
    this.smoke = Math.max(0, this.smoke - dt)
    this.combat = Math.max(0, this.combat - dt)
    this.use = Math.max(0, this.use - dt)
    this.cooldown = Math.max(0, this.cooldown - dt)
    this.recoil = Math.max(0, this.recoil - dt * 1.85)
    if (this.reload > 0) {
      this.reload = Math.max(0, this.reload - dt)
      if (!this.reload) {
        const count = Math.min(this.weapon.magazineSize - s.mag[s.gun], s.stock[s.gun])
        s.stock[s.gun] -= count
        s.mag[s.gun] += count
        sound.fx('Equip', 0.55)
      }
    }
    if (this.weapon.fireMode === 1 && (this.input.fire || held('KeyF'))) this.fire()
    if (s.step >= 3 && s.z > 39) this.cue('dlg.contact.02')
    for (const a of this.mob) {
      this.think(a, dt)
      if (this.paused) break
    }
    this.guided = this.armed && !!this.aimAt().best
    for (const shot of this.shotLines) shot.life -= dt
    if (this.shotLines.length) this.shotLines = this.shotLines.filter((e) => e.life > 0)
  }
}
