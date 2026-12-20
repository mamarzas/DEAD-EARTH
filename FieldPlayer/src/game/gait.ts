import type { Point } from './state'

export type Ground = 'Dune' | 'Brush' | 'Wash' | 'Shale' | 'Plank'

export function surface(p: Point): Ground {
  if (p.z < 1.6 || (p.z < 51 && p.x < -6.1) || p.z > 273) return 'Wash'
  if (p.z > 209 && p.z < 239) return 'Shale'
  if ((p.z > 70 && p.z < 82 && Math.abs(p.x - 3) < 2.4) || (p.z > 159 && p.z < 171 && Math.abs(p.x - 8) < 2.4))
    return 'Plank'
  return p.z < 59 ? 'Dune' : 'Brush'
}

// A fresh permutation per material. Adjacent bags cannot repeat their boundary sound.
export class Variants {
  private clips = new Map<string, { pool: number[]; last: number }>()
  take(family: string) {
    const group = this.clips.get(family) ?? { pool: [], last: 0 }
    if (!group.pool.length) {
      group.pool = [1, 2, 3, 4]
      for (let i = 3; i > 0; i--) {
        const j = Math.floor(Math.random() * (i + 1))
        ;[group.pool[i], group.pool[j]] = [group.pool[j], group.pool[i]]
      }
      if (group.last === group.pool[3]) [group.pool[3], group.pool[0]] = [group.pool[0], group.pool[3]]
      this.clips.set(family, group)
    }
    group.last = group.pool.pop()!
    return family + group.last
  }
}

export const stride = (speed: number, crouch: boolean) =>
  crouch ? 0.64 : speed > 4 ? 1.46 : speed > 2.35 ? 1.09 : 0.78

export class Footfalls {
  private phase = 0.65
  private flank = 1
  private variants = new Variants()
  reset() {
    this.phase = 0.65
  }
  step(player: Point, distance: number, speed: number, crouch: boolean) {
    if (distance <= 0 || speed < 0.23) return null
    this.phase += distance / stride(speed, crouch)
    if (this.phase < 1) return null
    this.phase %= 1
    const ground = surface(player)
    const amp = crouch ? 0.3 : speed > 4 ? 0.81 : speed > 2.35 ? 0.61 : 0.45
    this.flank *= -1
    return {
      name: this.variants.take(ground),
      pan: this.flank * 0.16,
      gain: amp * (0.87 + 0.19 * Math.random()),
      rate: 0.915 + 0.084 * Math.random() + Math.min(speed, 6) * 0.012,
      gear: !crouch && this.flank > 0 && speed > 2.3 ? this.variants.take('Harness') : null,
    }
  }
}
