import { asset, defaults, type Settings } from './state'

type Track = 'music' | 'ambience' | 'voice' | 'effects'
type Live = { node: AudioBufferSourceNode; gain: GainNode; kind: Track }

export class Mixer {
  private ctx?: AudioContext
  private buses = new Map<Track | 'volume', GainNode>()
  private generation = { music: 0, ambience: 0, effects: 0, voice: 0 }
  private decoded = new Map<string, number>()
  private bytes = 0
  private speaking = false
  private inactive = false
  private prefs = defaults
  private buffers = new Map<string, Promise<AudioBuffer | null>>()
  private active = new Set<Live>()
  private channels = { music: '', ambience: '', voice: '' }
  private started = false
  private hidden = false

  unlock = () => {
    if (!window.AudioContext) return
    if (!this.ctx) {
      this.ctx = new AudioContext()
      const master = this.ctx.createGain()
      master.connect(this.ctx.destination)
      this.buses.set('volume', master)
      for (const name of ['music', 'ambience', 'voice', 'effects'] as const) {
        const output = this.ctx.createGain()
        output.connect(master)
        this.buses.set(name, output)
      }
      this.mix(true)
    }
    if (this.ctx.state === 'suspended' && !this.hidden && !this.inactive) void this.ctx.resume().catch(() => {})
    if (this.started) return
    this.started = true
    const { music, ambience, voice } = this.channels
    this.channels = { music: '', ambience: '', voice: '' }
    this.score(music, ambience)
    if (voice) this.speak(voice)
  }

  visibility = (off: boolean) => {
    this.hidden = off
    this.focus()
  }
  hostFocus = (active: boolean) => {
    this.inactive = !active
    this.focus()
  }
  private focus() {
    if (this.ctx) void (this.hidden || this.inactive ? this.ctx.suspend() : this.ctx.resume()).catch(() => {})
  }
  get frozen() {
    return this.hidden || this.inactive
  }
  get clock() {
    return this.ctx?.currentTime ?? performance.now() * 0.001
  }

  apply(s: Settings) {
    this.prefs = s
    this.mix()
  }

  private mix(initial = false) {
    for (const [key, bus] of this.buses) {
      const { gain } = bus,
        now = this.ctx!.currentTime
      const base = this.prefs[key] / 100
      const duck = key === 'music' && this.speaking && this.prefs.voice > 0
      const amount = key === 'volume' && this.prefs.muted ? 0 : base * (duck ? 0.46 : 1)
      gain.cancelScheduledValues(now)
      if (initial) gain.value = amount
      else gain.setTargetAtTime(amount, now, key === 'music' ? 0.115 : 0.019)
    }
  }

  private buffer(path: string) {
    const current = this.buffers.get(path)
    if (current) {
      const size = this.decoded.get(path)
      if (size) {
        this.decoded.delete(path)
        this.decoded.set(path, size)
      }
      return current
    }
    if (!this.buffers.has(path)) {
      const req = fetch(asset(`Audio/${path}.ogg`))
        .then((r) => {
          if (!r.ok) throw new Error(`Missing cue ${path}`)
          return r.arrayBuffer()
        })
        .then((d) => this.ctx!.decodeAudioData(d))
        .then((buffer) => {
          const size = buffer.length * buffer.numberOfChannels * 4
          this.decoded.set(path, size)
          this.bytes += size
          // Playing sources hold their own buffer. Cache eviction cannot cut off a loop.
          for (const [old, n] of this.decoded) {
            if (this.bytes <= 32 * 1024 * 1024) break
            this.decoded.delete(old)
            this.buffers.delete(old)
            this.bytes -= n
          }
          return buffer
        })
        .catch(() => {
          this.buffers.delete(path)
          return null
        })
      this.buffers.set(path, req)
    }
    return this.buffers.get(path)!
  }

  private async start(path: string, kind: Track, scale = 1, pan = 0, rate = 1, delay = 0) {
    const ctx = this.ctx
    if (!path || !ctx) return
    const token = this.generation[kind]
    const part = { effects: 'SFX', music: 'Music', ambience: 'Ambience', voice: 'Voice' }[kind]
    const buffer = await this.buffer(`${part}/${path}`)
    if (!buffer || token !== this.generation[kind] || (this.frozen && kind === 'effects')) return
    if (kind === 'effects' && this.active.size >= 18) return
    const node = ctx.createBufferSource(),
      gain = ctx.createGain()
    node.buffer = buffer
    node.loop = kind === 'music' || kind === 'ambience'
    node.playbackRate.value = rate
    const track = { node, gain, kind }
    gain.gain.value = node.loop ? 0 : scale
    if (node.loop) gain.gain.setTargetAtTime(scale, ctx.currentTime, 0.19)
    node.connect(gain)
    const output = this.buses.get(kind)!
    if (pan && ctx.createStereoPanner) {
      const spatial = ctx.createStereoPanner()
      spatial.pan.value = Math.max(-1, Math.min(1, pan))
      gain.connect(spatial).connect(output)
    } else gain.connect(output)
    this.active.add(track)
    if (kind === 'voice') {
      this.speaking = true
      this.mix()
    }
    node.onended = () => {
      this.active.delete(track)
      if (kind === 'voice' && token === this.generation.voice) {
        this.speaking = false
        this.mix()
      }
      node.disconnect()
      gain.disconnect()
    }
    node.start(ctx.currentTime + delay)
  }

  private switch(kind: 'music' | 'ambience' | 'voice', path: string, scale = 1) {
    if (this.channels[kind] === path && kind !== 'voice') return
    this.generation[kind]++
    if (kind === 'voice' && this.speaking) {
      this.speaking = false
      this.mix()
    }
    this.channels[kind] = path
    if (!this.ctx) return
    for (const track of this.active) {
      if (track.kind !== kind) continue
      const t = this.ctx.currentTime,
        fade = kind === 'voice' ? 0.02 : 0.5
      track.gain.gain.cancelScheduledValues(t)
      track.gain.gain.setTargetAtTime(0, t, fade / 4)
      track.node.stop(t + fade)
      this.active.delete(track)
    }
    void this.start(path, kind, scale)
  }

  score(music: string, ambience = '') {
    this.switch('music', music, 0.68)
    this.switch('ambience', ambience, 0.58)
  }
  speak(line = '') {
    this.switch('voice', line)
  }
  fx = (file: string, level = 1, pan = 0, rate = 1, delay = 0) => {
    if (!this.prefs.muted) void this.start(file, 'effects', level, pan, rate, delay)
  }
}
export const sound = new Mixer()
