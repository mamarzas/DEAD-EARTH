import { useRef, useState, type PointerEvent as ReactPointerEvent } from 'react'
import {
  ArrowUp,
  ArrowUpFromLine,
  Backpack,
  BookOpen,
  ChevronsUp,
  Crosshair,
  Focus,
  HeartPulse,
  Pause,
  PersonStanding,
  Plus,
  Radio,
  RefreshCw,
  ShieldHalf,
  TriangleAlert,
} from 'lucide-react'
import { missionOf, missions, type TextFn, hasKit } from '../game/state'
import type { Mission } from '../game/mission'
import type { Projection } from '../game/view'

export type Panel =
  | 'play'
  | 'intro'
  | 'loading'
  | 'pause'
  | 'settings'
  | 'controls'
  | 'journal'
  | 'gear'
  | 'echo'
  | 'recording'
  | 'choice'
  | 'freed'
  | 'briefing'
  | 'lost'
  | 'evac'
  | 'end'
  | 'leave'

function Joystick({ m, t }: { m: Mission; t: TextFn }) {
  const thumb = useRef<HTMLDivElement>(null)
  const pointer = useRef<number | null>(null)
  function move(e: ReactPointerEvent<HTMLDivElement>) {
    if (pointer.current !== e.pointerId) return
    const b = e.currentTarget.getBoundingClientRect(),
      radius = b.width * 0.35
    const x = e.clientX - b.x - b.width / 2,
      y = e.clientY - b.y - b.height / 2
    const len = Math.max(radius, Math.hypot(x, y))
    m.stick.x = x / len
    m.stick.z = -y / len
    thumb.current!.style.transform = `translate(${(x / len) * radius}px,${(y / len) * radius}px)`
  }
  function release(e: ReactPointerEvent<HTMLDivElement>) {
    if (pointer.current !== e.pointerId) return
    pointer.current = null
    m.stick.x = m.stick.z = 0
    if (thumb.current) thumb.current.style.transform = ''
  }
  return (
    <div
      className="joystick"
      aria-label={t('Move', 'حرکت')}
      onPointerDown={(e) => {
        if (pointer.current !== null) return
        pointer.current = e.pointerId
        e.currentTarget.setPointerCapture(e.pointerId)
        move(e)
      }}
      onPointerMove={move}
      onPointerUp={release}
      onLostPointerCapture={release}
      onPointerCancel={release}
    >
      <div ref={thumb} />
    </div>
  )
}

function Mobile({ m, t }: { m: Mission; t: TextFn }) {
  const release = () => {
    m.input.fire = false
  }
  return (
    <>
      <div className="move-zone">
        <Joystick m={m} t={t} />
        <button
          title={t('Sprint', 'دویدن')}
          aria-pressed={m.sprintToggle}
          className="round run"
          onClick={() => m.perform('sprint')}
        >
          <ChevronsUp />
        </button>
      </div>
      <div className="action-zone">
        {m.armed && (
          <>
            <button
              title={t('Fire', 'شلیک')}
              className="round fire"
              onPointerDown={(e) => {
                e.currentTarget.setPointerCapture(e.pointerId)
                m.input.fire = true
                m.perform('fire')
              }}
              onLostPointerCapture={release}
              onPointerUp={release}
              onPointerCancel={release}
            >
              <Focus />
            </button>
            <button
              title={t('Aim', 'هدف')}
              className="round aim"
              aria-pressed={m.aim}
              onClick={() => m.perform('aim')}
            >
              <Crosshair />
            </button>
            <button
              title={t('Reload', 'خشاب‌گذاری')}
              className="round load"
              onClick={() => m.perform('reload')}
            >
              <RefreshCw />
            </button>
          </>
        )}
        <button title={t('Jump', 'پرش')} className="round jump" onClick={() => m.perform('jump')}>
          <ArrowUpFromLine />
        </button>
        <button
          title={t('Crouch', 'خم شدن')}
          className="round crouch"
          aria-pressed={m.crouch}
          onClick={() => m.perform('crouch')}
        >
          <PersonStanding />
        </button>
      </div>
    </>
  )
}

function Tutorial({ m, t }: { m: Mission; t: TextFn }) {
  const mobile = m.prefs.touch
  const [hidden, hide] = useState(false)
  if (hidden) return null
  const text = [
    mobile
      ? t('Move with the stick. Swipe to look around.', 'با دسته حرکت کنید و با کشیدن، اطراف را ببینید.')
      : t('W A S D   Move     /     Drag to look around', 'حرکت با WASD و چرخش دوربین با کشیدن'),
    mobile
      ? t('Tap the arrows above the stick to sprint.', 'برای دویدن فلش بالای دسته را لمس کنید.')
      : t('Shift   Sprint     /     Space   Jump', 'دویدن با Shift و پرش با فاصله'),
    t('An extra supply crate washed up near the water.', 'نزدیک آب یک جعبه تدارکات اضافه هست.'),
    mobile
      ? t('Crouch to slip past patrols. Tap the sight to aim.', 'برای عبور از گشت خم شوید. نشانه را لمس کنید.')
      : t(
          'C   Crouch     /     Q   Aim     /     Click   Fire     /     R   Reload',
          'خم شدن C، نشانه‌گیری Q، شلیک کلیک، خشاب R',
        ),
    t('Tap the objective to face the next waypoint.', 'برای چرخش به سمت مقصد، هدف را لمس کنید.'),
  ][m.save.step]
  if (!text || m.close || m.cache || m.alert) return null
  return (
    <button className="tutorial" onClick={() => hide(true)}>
      {text}
      <span>&times;</span>
    </button>
  )
}

export function Hud({
  m,
  t,
  pins,
  open,
  notice,
  voice,
}: {
  m: Mission
  t: TextFn
  pins: Projection | null
  open: (page: Panel) => void
  notice: string
  voice: boolean
}) {
  const s = m.save,
    mark = m.target,
    mission = missions[missionOf(s.step)],
    pin = pins?.pin,
    mobile = m.prefs.touch
  return (
    <div
      className={
        'hud ' + (mobile ? 'touch ' : '') + (m.prefs.lefty ? 'lefty ' : '') + (voice ? 'receiving ' : '')
      }
    >
      <div className="hud-gradient" />
      {m.hurt > 0 && <div className="hurt" style={{ opacity: m.hurt * 1.48 }} />}
      <div className="top-hud">
        <button
          className="task"
          onClick={() => m.perform('center')}
          title={t('Face objective', 'چرخش به سوی هدف')}
        >
          <span className="micro flex items-center gap-2">
            <b className="small-diamond" /> <span dir="ltr">{mission.id}</span> / {t(mission.en, mission.fa)}
          </span>
          <strong>{t(mark.en, mark.fa)}</strong>
        </button>
        <div className="right-hud">
          <button title={t('Journal', 'دفتر')} onClick={() => open('journal')}>
            <BookOpen />
            {!mobile && <kbd>J</kbd>}
          </button>
          <button title={t('Inventory', 'تجهیزات')} onClick={() => open('gear')}>
            <Backpack />
            {!mobile && <kbd>I</kbd>}
          </button>
          <button aria-label={t('Pause', 'مکث')} onClick={() => open('pause')}>
            <Pause fill="currentColor" />
            {!mobile && <kbd>Esc</kbd>}
          </button>
        </div>
      </div>
      {pin && !m.close && (
        <div className="pin" style={{ left: pin.x * 100 + '%', top: pin.y * 100 + '%' }}>
          <span>
            {pin.behind || pin.x < 0.07 || pin.x > 0.93 ? (
              <ArrowUp style={{ transform: `rotate(${pin.x > 0.5 ? 90 : -90}deg)` }} />
            ) : (
              <i />
            )}
          </span>
          <b dir="ltr">{Math.ceil(pin.d)} m</b>
        </div>
      )}
      {pins?.locals.map(({ p, hot, winding }, i) => (
        <div
          key={i}
          className={'threat ' + (hot ? 'hot ' : '') + (winding ? 'charging' : '')}
          style={{ left: p.x * 100 + '%', top: p.y * 100 + '%' }}
        >
          {hot ? '!' : '?'}
        </div>
      ))}
      {m.alert && (
        <div className="warning micro">
          <TriangleAlert size={16} />
          {t('Detected', 'شناسایی شدید')}
        </div>
      )}
      {m.armed && (
        <div
          className={
            'reticle ' + (m.guided ? 'guided ' : '') + (m.hit ? 'confirmed ' : '') + (m.aim ? 'aimed' : '')
          }
        >
          <div />
          <div />
          <div />
          <div />
          <i />
        </div>
      )}
      {m.hurt > 0 && (
        <div className="bearing" style={{ transform: `translate(-50%,-50%) rotate(${m.damageAngle}rad)` }} />
      )}
      {(m.close || m.cache) && (
        <button className="interact" onClick={() => m.perform('interact')}>
          {mobile ? <Radio size={19} /> : <kbd>E</kbd>}
          {m.cache ? t('Take extra supplies', 'برداشتن تدارکات') : t(mark.action, mark.command)}
        </button>
      )}
      {notice && <div className="notice enter micro">{notice}</div>}
      {mobile && <Mobile m={m} t={t} />}
      {!voice && !notice && <Tutorial key={s.step} m={m} t={t} />}
      <div className="vitals" dir="ltr">
        <div className="life">
          <Plus fill="currentColor" />
          <b>{s.hp}</b>
          <i>
            <span style={{ width: s.hp + '%', background: s.hp < 36 ? '#ff502e' : undefined }} />
          </i>
          {m.inCover && <ShieldHalf />}
        </div>
        {hasKit(s) && (
          <button className="heal" onClick={() => m.perform('heal')} disabled={s.hp === 100}>
            <HeartPulse />
            {mobile ? '1' : t('Heal [H]', 'درمان [H]')}
          </button>
        )}
      </div>
      {m.armed && (
        <button
          className="ammo"
          dir="ltr"
          onClick={() => m.perform('switch')}
          title={t('Switch weapon', 'تغییر سلاح')}
        >
          <strong className={s.mag[s.gun] < 5 ? 'empty' : ''}>{String(s.mag[s.gun]).padStart(2, '0')}</strong>
          <div>
            <span>{s.gun ? 'AR-4' : 'K-9'}</span>
            <b>/ {s.stock[s.gun]}</b>
          </div>
        </button>
      )}
      {m.reload > 0 && (
        <div className="loading-gun micro">
          {t('Reloading', 'خشاب‌گذاری')}
          <i style={{ width: `${100 - (m.reload / m.weapon.reloadSeconds) * 100}%` }} />
        </div>
      )}
    </div>
  )
}
