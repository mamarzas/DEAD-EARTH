import { ArrowLeft, RadioTower } from 'lucide-react'
import { availability } from './contract'
import { art, type TextFn } from '../game/state'

export function Online({ t, back }: { t: TextFn; back: () => void }) {
  return (
    <section
      className="online enter"
      aria-label={t('Online multiplayer', 'چندنفره آنلاین')}
      style={{ backgroundImage: `url("${art('Blackout')}")` }}
    >
      <div>
        <button type="button" className="back micro" onClick={back}>
          <ArrowLeft />
          {t('Main menu', 'منوی اصلی')}
        </button>
        <div className="online-status micro">
          <RadioTower />
          {t(availability.label, 'به زودی')}
        </div>
        <h2>
          {t('Online', 'بازی')}
          <br />
          {t('Multiplayer', 'چندنفره آنلاین')}
        </h2>
        <p className="note">
          {t(
            'Online play is not available in this build. You can play the campaign offline, with no account or connection.',
            'بازی آنلاین در این نسخه فعال نیست. بخش داستانی بدون حساب کاربری و اینترنت قابل بازی است.',
          )}
        </p>
      </div>
    </section>
  )
}
