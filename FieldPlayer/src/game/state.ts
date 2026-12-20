import catalog from '../data/Campaign.json'
import weapons from '../data/Weapons.json'

declare global {
  interface Window {
    DE_ASSETS?: Record<string, string>
    nativeBack?: () => void
  }
}

export const native = globalThis.location?.hostname === 'appassets.androidplatform.net'
export const asset = (path: string) => window.DE_ASSETS?.[path] ?? `./game/${path}`
export const art = (name: string) => asset(`Art/${name}.jpg`)
export const { targets, missions, choices, enemies } = catalog
export const guns = [weapons.K9, weapons.AR4]
export const traceIds = ['trace.coastal', 'trace.perimeter']
export const traceNames = [
  ['Deleted channel', 'کانال حذف‌شده'],
  ['Dispersal boundary', 'مرز انتشار'],
]
export const starts = [0, 4, 9]
export const missionOf = (step: number) => (step < 4 ? 0 : step < 9 ? 1 : 2)
export const clamp = (n: number, min: number, max: number) => Math.min(max, Math.max(min, n))
export type Point = { x: number; z: number }
export const dist = (p: Point, q: Point) => Math.hypot(p.x - q.x, p.z - q.z)
export type TextFn = (en: string, fa: string) => string
export const localize =
  (fa: boolean): TextFn =>
  (en, per) =>
    fa ? per : en
export const touchDevice = () =>
  globalThis.navigator?.maxTouchPoints > 0 || !!globalThis.matchMedia?.('(pointer:coarse)').matches
export const defaults = {
  fa: false,
  muted: false,
  volume: 80,
  music: 55,
  effects: 76,
  voice: 94,
  ambience: 68,
  sensitivity: 50,
  ads: 36,
  vertical: 74,
  smoothing: 38,
  invert: false,
  lefty: false,
  assist: true,
  touch: touchDevice(),
  quality: 1,
  fps: 30,
  subtitles: true,
  subtitleSize: 1,
  reduced: !!globalThis.matchMedia?.('(prefers-reduced-motion: reduce)').matches,
}
export type Settings = typeof defaults
export type ChangeSettings = (patch: Partial<Settings>) => void
export type Save = Point & {
  version: 2
  step: number
  hp: number
  gun: number
  mag: number[]
  stock: number[]
  yaw: number
  killed: string[]
  evidence: string[]
  decisions: Record<string, 'A' | 'B'>
  medUsed: boolean
  time: number
  shots: number
  checkpoint: Point
  savedAt: number
  seen: string[]
  extra: boolean
  pitch?: number
  recovery?: { gun: number; mag: number[]; stock: number[]; yaw: number; pitch: number; smoke: number }
  pendingRadio?: string[]
  smoke?: number
}
const slot = 'de.field.campaign.v2'
const options = 'de.field.preferences'
const knownEnemies = new Set(enemies.map(({ id }) => id))
const inRange = (n: number, lo: number, hi: number) => Number.isFinite(n) && n >= lo && n <= hi
const unique = (values: unknown, accept: (s: string) => boolean) =>
  Array.isArray(values) &&
  values.length <= 128 &&
  new Set(values).size === values.length &&
  values.every((v) => typeof v === 'string' && accept(v))
function loadout(v: Pick<Save, 'mag' | 'stock' | 'gun' | 'yaw'>) {
  return (
    [0, 1].includes(v.gun) &&
    Number.isFinite(v.yaw) &&
    [v.mag, v.stock].every(
      (a) => Array.isArray(a) && a.length === 2 && a.every((n) => Number.isInteger(n) && inRange(n, 0, 9999)),
    ) &&
    v.mag.every((n, i) => n <= guns[i].magazineSize)
  )
}
const read = (k: string) => {
  try {
    return JSON.parse(localStorage.getItem(k) ?? 'null')
  } catch {
    return null
  }
}
const write = (k: string, v: unknown) => {
  try {
    localStorage.setItem(k, JSON.stringify(v))
    return true
  } catch {
    return false
  }
}

export function fresh(): Save {
  return {
    version: 2,
    step: 0,
    x: 0,
    z: 0,
    hp: 100,
    gun: 1,
    mag: [12, 30],
    stock: [48, 120],
    yaw: 0,
    killed: [],
    evidence: [],
    decisions: {},
    medUsed: false,
    time: 0,
    shots: 0,
    checkpoint: { x: 0, z: 0 },
    savedAt: 0,
    seen: [],
    extra: false,
  }
}

export function valid(v: Save | null): v is Save {
  return (
    !!v &&
    v.version === 2 &&
    Number.isInteger(v.step) &&
    v.step >= 0 &&
    v.step <= targets.length &&
    [v, v.checkpoint].every(
      (p) =>
        p && Number.isFinite(p.x) && Number.isFinite(p.z) && Math.abs(p.x) <= 19 && p.z >= -5 && p.z <= 285,
    ) &&
    v.hp > 0 &&
    v.hp <= 100 &&
    [v.hp, v.time, v.shots, v.yaw, v.savedAt].every(Number.isFinite) &&
    v.time >= 0 &&
    v.shots >= 0 &&
    Number.isInteger(v.shots) &&
    loadout(v) &&
    (v.recovery === undefined ||
      (!!v.recovery &&
        loadout(v.recovery) &&
        inRange(v.recovery.pitch, -0.57, 1.02) &&
        inRange(v.recovery.smoke, 0, 15))) &&
    (v.pitch === undefined || inRange(v.pitch, -0.57, 1.02)) &&
    (v.smoke === undefined || inRange(v.smoke, 0, 15)) &&
    typeof v.extra === 'boolean' &&
    typeof v.medUsed === 'boolean' &&
    unique(v.killed, (id) => knownEnemies.has(id)) &&
    unique(v.evidence, (id) => traceIds.includes(id)) &&
    unique(v.seen, (id) => id.length > 0 && id.length <= 72) &&
    (v.pendingRadio === undefined || unique(v.pendingRadio, (id) => id.length > 0 && id.length <= 72)) &&
    v.decisions != null &&
    typeof v.decisions === 'object' &&
    !Array.isArray(v.decisions) &&
    Object.keys(v.decisions).every((id) => choices.slice(0, 2).some((c) => c.id === id)) &&
    Object.values(v.decisions).every((n) => n === 'A' || n === 'B') &&
    [3, 8].every(
      (step, i) =>
        !!v.decisions[choices[i].id] === v.step > step &&
        (v.step === step || v.evidence.includes(traceIds[i]) === v.step > step),
    )
  )
}
export const newerSlot = () => read(slot)?.version > 2 || read(slot + '.prev')?.version > 2
export function resume(): Save | null {
  if (newerSlot()) return null
  const v = read(slot),
    backup = read(slot + '.prev')
  return valid(v) ? v : valid(backup) ? backup : null
}
export function store(s: Save, reset = false) {
  if (!valid(s) || newerSlot()) return false
  const prev = read(slot)
  if (!reset && valid(prev)) write(slot + '.prev', prev)
  s.savedAt = Date.now()
  const ok = write(slot, s)
  if (reset && ok) write(slot + '.prev', s)
  return ok
}
export function prefs(): Settings {
  const primary = read(options)
  const v =
      primary && typeof primary === 'object' && !Array.isArray(primary) ? primary : read(options + '.prev'),
    out = { ...defaults }
  if (v)
    for (const [k, d] of Object.entries(defaults)) {
      if (
        typeof d === 'boolean' ? typeof v[k] === 'boolean' : Number.isFinite(v[k]) && v[k] >= 0 && v[k] <= 100
      )
        Object.assign(out, { [k]: v[k] })
    }
  out.quality = clamp(Math.round(out.quality), 0, 2)
  out.subtitleSize = clamp(Math.round(out.subtitleSize), 0, 2)
  out.fps = out.fps === 60 ? 60 : 30
  for (const k of ['sensitivity', 'ads', 'vertical'] as const) out[k] = Math.max(1, out[k])
  return out
}
export function savePrefs(s: Settings) {
  if (!write(options, s)) return false
  write(options + '.prev', s)
  return true
}
export const fmtTime = (t: number) =>
  `${String(Math.floor(t / 60)).padStart(2, '0')}:${String(Math.floor(t) % 60).padStart(2, '0')}`
export const hasKit = (s: Save) => s.decisions['choice.medkit'] === 'B' && !s.medUsed
export function logEvidence(s: Save, index: number) {
  const id = traceIds[index]
  if (!id || s.evidence.includes(id) || s.step !== (index ? 8 : 3)) return false
  s.evidence.push(id)
  return true
}
export function consequences(s: Save) {
  let trust = 0,
    survivors = 0,
    evidence = s.evidence.length
  for (const def of choices) {
    const option = s.decisions[def.id]
    if (!option) continue
    trust += option === 'A' ? def.trustA : def.trustB
    survivors += option === 'A' ? def.survivorA : def.survivorB
    evidence += option === 'A' ? def.evidenceA : def.evidenceB
  }
  return { trust, survivors, evidence }
}
export function finishObjective(s: Save, id: string, choice?: 'A' | 'B') {
  if (targets[s.step]?.id !== id) return false
  const branch = s.step === 3 ? 0 : s.step === 8 ? 1 : -1
  if (branch !== -1) {
    if (!choice || s.decisions[choices[branch].id]) return false
    s.decisions[choices[branch].id] = choice
    logEvidence(s, branch)
  }
  if (s.step === 1 || (s.step === 3 && choice === 'A')) s.hp = 100
  if (s.step === 6) {
    s.stock[1] += 30
    s.stock[0] += 12
  }
  s.checkpoint = { x: s.x, z: s.z }
  s.recovery = {
    mag: [...s.mag],
    stock: [...s.stock],
    gun: s.gun,
    yaw: s.yaw,
    pitch: s.pitch ?? 0.105,
    smoke: s.smoke ?? 0,
  }
  s.step++
  return true
}

export function restore(s: Save) {
  Object.assign(s, s.checkpoint, { hp: 100, yaw: 0 })
  const snap = s.recovery
  if (snap) {
    s.mag = [...snap.mag]
    s.stock = [...snap.stock]
    s.gun = snap.gun
    s.yaw = snap.yaw
    s.pitch = snap.pitch
    s.smoke = snap.smoke
  }
}
