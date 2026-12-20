import { asset, defaults, type Settings } from './state'

type Track = 'music' | 'ambience' | 'voice' | 'effects'
type Live = { node: AudioBufferSourceNode; gain: GainNode; kind: Track; scale: number }

class Mixer {
  private ctx?: AudioContext
  private prefs = defaults
  private buffers = new Map<string, Promise<AudioBuffer | null>>()
  private active = new Set<Live>()
  private channels = { music: '', ambience: '', voice: '' }
  private started = false
  private hidden = false

  unlock = () => {
    if (!window.AudioContext) return
    if (!this.ctx) this.ctx = new AudioContext()
    if (this.ctx.state === 'suspended' && !this.hidden) void this.ctx.resume().catch(() => {})
    if (this.started) return
    this.started = true
    const { music, ambience, voice } = this.channels
    this.channels = { music: '', ambience: '', voice: '' }
    this.score(music, ambience)
    if (voice) this.speak(voice)
  }

  visibility = (off: boolean) => {
    this.hidden = off
    if (this.ctx) void (off ? this.ctx.suspend() : this.ctx.resume()).catch(() => {})
  }

  apply(s: Settings) {
    this.prefs = s
    for (const track of this.active) this.level(track)
  }

  private level(track: Live) {
    const p = this.prefs,
      channel = track.kind === 'ambience' ? 'effects' : track.kind
    const amt = p.muted ? 0 : (p.volume * p[channel] * track.scale) / 10000
    const gain = track.gain.gain,
      t = this.ctx!.currentTime
    gain.cancelScheduledValues(t)
    gain.setTargetAtTime(amt, t, track.kind === 'music' ? 0.32 : 0.025)
  }

  private buffer(path: string) {
    if (!this.buffers.has(path)) {
      const req = fetch(asset(`Audio/${path}.ogg`))
        .then((r) => r.arrayBuffer())
        .then((d) => this.ctx!.decodeAudioData(d))
        .catch(() => null)
      this.buffers.set(path, req)
    }
    return this.buffers.get(path)!
  }

  private async start(path: string, kind: Track, scale = 1, pan = 0, rate = 1) {
    const ctx = this.ctx
    if (!path || !ctx) return
    const part = { effects: 'SFX', music: 'Music', ambience: 'Ambience', voice: 'Voice' }[kind]
    const buffer = await this.buffer(`${part}/${path}`)
    if (!buffer || (kind !== 'effects' && path !== this.channels[kind])) return
    const node = ctx.createBufferSource(),
      gain = ctx.createGain()
    node.buffer = buffer
    node.loop = kind === 'music' || kind === 'ambience'
    node.playbackRate.value = rate
    const track = { node, gain, kind, scale }
    gain.gain.value = 0
    node.connect(gain)
    if (pan && ctx.createStereoPanner) {
      const spatial = ctx.createStereoPanner()
      spatial.pan.value = Math.max(-1, Math.min(1, pan))
      gain.connect(spatial).connect(ctx.destination)
    } else gain.connect(ctx.destination)
    this.active.add(track)
    this.level(track)
    node.onended = () => {
      this.active.delete(track)
      node.disconnect()
      gain.disconnect()
    }
    node.start()
  }

  private switch(kind: 'music' | 'ambience' | 'voice', path: string, scale = 1) {
    if (this.channels[kind] === path && kind !== 'voice') return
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
  fx = (file: string, level = 1, pan = 0, rate = 1) => {
    if (!this.prefs.muted) void this.start(file, 'effects', level, pan, rate)
  }
}
export const sound = new Mixer()
