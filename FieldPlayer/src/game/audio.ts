import { asset, defaults, type Settings } from './state'

type Track = 'music' | 'ambience' | 'voice' | 'effects'

  private prefs = defaults
  private buffers = new Map<string, Promise<AudioBuffer | null>>()
  private active = new Set<Live>()
  private channels = { music: '', ambience: '', voice: '' }
  private started = false
  private hidden = false

  unlock = () => {
    if (!window.AudioContext) return

    if (this.started) return
    this.started = true
    const { music, ambience, voice } = this.channels
    this.channels = { music: '', ambience: '', voice: '' }
    this.score(music, ambience)
    if (voice) this.speak(voice)
  }

  visibility = (off: boolean) => {
    this.hidden = off

  }

  apply(s: Settings) {
    this.prefs = s

      this.buffers.set(path, req)
    }
    return this.buffers.get(path)!
  }


    const node = ctx.createBufferSource(),
      gain = ctx.createGain()
    node.buffer = buffer
    node.loop = kind === 'music' || kind === 'ambience'
    node.playbackRate.value = rate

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

  }
}
export const sound = new Mixer()
