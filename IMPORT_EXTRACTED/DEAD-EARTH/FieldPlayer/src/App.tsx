import { useEffect, useState } from 'react'
import { Menu } from './menu/Menu'
import { FieldPlayer } from './play/FieldPlayer'
import { prefs, savePrefs, type Save, type Settings } from './game/state'
import { sound } from './game/audio'

export default function App() {
  const [opts, set] = useState(prefs)
  const [run, play] = useState<{ save: Save; intro: boolean } | null>(null)
  function change(patch: Partial<Settings>) {
    const next = { ...opts, ...patch }
    set(next)
    savePrefs(next)
    sound.apply(next)
  }
  useEffect(() => {
    const root = document.documentElement
    root.lang = opts.fa ? 'fa' : 'en'
    root.dir = opts.fa ? 'rtl' : 'ltr'
    root.classList.toggle('reduced', opts.reduced)
    root.style.setProperty('--subs', String([0.88, 1, 1.24][opts.subtitleSize]))
    sound.apply(opts)
  }, [opts])
  useEffect(() => {
    const visibility = () => sound.visibility(document.hidden)
    const suspend = () => {
      window.dispatchEvent(new Event('blur'))
      sound.visibility(true)
    }
    window.addEventListener('pointerdown', sound.unlock, true)
    window.addEventListener('keydown', sound.unlock, true)
    document.addEventListener('visibilitychange', visibility)
    window.addEventListener('field-blur', suspend)
    window.addEventListener('field-focus', visibility)
    return () => {
      window.removeEventListener('pointerdown', sound.unlock, true)
      window.removeEventListener('keydown', sound.unlock, true)
      document.removeEventListener('visibilitychange', visibility)
      window.removeEventListener('field-blur', suspend)
      window.removeEventListener('field-focus', visibility)
    }
  }, [])
  return (
    <div
      className="app"
      onContextMenu={(e) => e.preventDefault()}
      onClickCapture={(e) => {
        if ((e.target as HTMLElement).closest('button,a') && !(e.target as HTMLElement).closest('.hud'))
          sound.fx('Confirm', 0.42)
      }}
    >
      {run ? (
        <FieldPlayer {...run} prefs={opts} change={change} leave={() => play(null)} />
      ) : (
        <Menu prefs={opts} change={change} launch={(save, intro) => play({ save, intro })} />
      )}
    </div>
  )
}
