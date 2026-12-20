import { clamp, type Settings } from './state'

export function rotationGain(o: Settings, aim: boolean) {
  return 0.00075 + (aim ? o.ads : o.sensitivity) * 0.000047
}

// Pointer samples are displacement, not speed. Drain a fraction of the remaining
// displacement with exponential damping, so smoothing doesn't throw away the tail.
export class DragCamera {
  private x = 0
  private y = 0
  private active = false
  private travel = 0
  clear() {
    this.x = this.y = this.travel = 0
    this.active = false
  }
  begin() {
    this.travel = 0
    this.active = false
  }
  sample(dx: number, dy: number, touch: boolean, shortSide: number, opts: Settings, aim: boolean) {
    if (!Number.isFinite(dx + dy) || shortSide < 1) return
    if (!this.active) {
      this.travel += Math.hypot(dx, dy)
      if (this.travel < (touch ? 1.7 : 0.5)) return
      this.active = true
    }
    const sensitivity = rotationGain(opts, aim)
    const normalize = touch ? clamp(1260 / shortSide, 1.36, 4.15) : 1
    this.x += dx * normalize * sensitivity
    this.y += dy * normalize * sensitivity * (opts.vertical / 100) * (opts.invert ? -1 : 1)
  }
  follow(dt: number, smoothing: number, apply: (dx: number, dy: number) => void) {
    if (!this.x && !this.y) return
    const weight = smoothing === 0 ? 1 : 1 - Math.exp(-dt / (0.00082 * smoothing))
    const x = this.x * weight,
      y = this.y * weight
    this.x -= x
    this.y -= y
    if (Math.abs(this.x) + Math.abs(this.y) < 0.000018) this.x = this.y = 0
    apply(x, y)
  }
}
