import { useEffect, useRef, useState, type PointerEvent as TouchEvent } from 'react'
import {
  AudioLines,
  Check,
  ChevronRight,
  ChevronsRight,
  Disc3,
  LifeBuoy,
  Pause,
  RotateCcw,
  Shield,
  Signal,
} from 'lucide-react'
import { Mission, type Action, type Signal as GameSignal } from '../game/mission'
import { Mark } from '../menu/Mark'
import { FieldView, type Projection } from '../game/view'
import { sound } from '../game/audio'
import {
  art,
  asset,
  choices,
  consequences,
  fmtTime,
  hasKit,
  localize,
  logEvidence,
  missionOf,
  missions,
  starts,
  targets,
  traceIds,
  type ChangeSettings,
  type Save,
  type Settings,
  type TextFn,
} from '../game/state'
import { Confirm, Controls, Frame, SettingsView, Tabs, useKeys } from '../menu/Common'
import { Archive } from '../menu/Menu'
import { Hud, type Panel } from './Hud'
import { Trace } from './Trace'
import { lines } from '../data/Comms.json'

const call = (id: string) => lines.find((l) => l.id === id)!
const sequences = {
  intro: [
    ['Approach', 'dlg.open.01'],
    ['Approach', 'check'],
    ['Approach', 'grid'],
    ['Mayday', 'loop'],
    ['Mayday', 'mayday'],
    ['Shore', 'dlg.open.02'],
  ],
  freed: [
    ['Station', 'dlg.eldraski.01'],
    ['Station', 'dlg.eldraski.02'],
    ['Station', 'dlg.eldraski.03'],
  ],
  evac: [
    ['Egress', 'evac'],
    ['Egress', 'proof'],
  ],
}

function Subtitle({ id, t }: { id: string; t: TextFn }) {
  const l = call(id)
  if (!l) return null
  const who = l.speaker.replace('Pilot', 'Airman').replace('Dr. ', '').replace('General ', '')
  return (
    <div className="subtitle enter" key={id} role="status">
      <div>
        {who !== 'Unknown recording' && (
          <img className="radio-face" src={asset(`Art/Portraits/${who}.png`)} alt="" />
        )}
        <b>{t(l.speaker, l.name)}</b>
        <span>{t(l.en, l.fa)}</span>
      </div>
    </div>
  )
}

function Film({
  kind,
  t,
  end,
  subs,
}: {
  kind: keyof typeof sequences
  t: TextFn
  end: () => void
  subs: boolean
}) {
  const [shot, cut] = useState(0)
  const finish = useRef(end)
  finish.current = end
  const seq = sequences[kind],
    [img, line] = seq[shot]
  useEffect(() => {
    sound.score(
      kind === 'intro'
        ? img === 'Shore'
          ? 'Shore'
          : img === 'Mayday'
            ? 'Mayday'
            : 'Insertion'
        : kind === 'freed'
          ? 'Reveal'
          : 'Ending',
      kind === 'intro' && shot <= 4 ? 'Rotor' : kind === 'freed' ? 'Jungle' : 'Coast',
    )
    if (line === 'loop') sound.fx('Interference')
    if (line === 'dlg.open.02') sound.fx('Crash')
    sound.speak(line)
    // AudioContext time stops on focus loss. Do not let a background timer skip dialogue.
    const endAt = sound.clock + call(line).seconds + 0.45
    const timer = window.setInterval(() => {
      if (sound.frozen || sound.clock < endAt) return
      window.clearInterval(timer)
      if (shot < seq.length - 1) cut(shot + 1)
      else finish.current()
    }, 65)
    return () => {
      window.clearInterval(timer)
      sound.speak()
    }
  }, [line, img, seq, shot, kind])
  return (
    <section
      className={'film ' + (img === 'Mayday' ? 'impact ' : '') + (line === 'loop' ? 'signal-break' : '')}
    >
      <div className="shot" key={img} style={{ backgroundImage: `url("${art(img)}")` }} />
      {line === 'dlg.open.02' && <div className="crash-glare" />}
      <div className="shot-mask" />
      {shot === 0 && (
        <div className="film-title enter">
          <p className="kicker">
            {t('Chapter 01', 'فصل اول')} / {kind === 'intro' ? '04:16' : kind === 'freed' ? '04:32' : '04:39'}
          </p>
          <h2>
            {kind === 'intro'
              ? t('The Quiet Landing', 'فرود خاموش')
              : kind === 'freed'
                ? t('Dr. Eldraski', 'دکتر الدراسکی')
                : t('Extraction', 'خروج')}
          </h2>
        </div>
      )}
      {subs && <Subtitle id={line} t={t} />}
      <button onClick={end} className="skip micro">
        {t('Skip', 'رد کردن')}
        <ChevronsRight />
      </button>
      <div className="shot-ticks" dir="ltr">
        {seq.map((s, i) => (
          <i key={s[1]} className={i <= shot ? 'active' : ''} />
        ))}
      </div>
    </section>
  )
}

function Choice({ m, t, onSelect }: { m: Mission; t: TextFn; onSelect: (a: 'A' | 'B') => void }) {
  const kit = m.save.step === 3,
    c = choices[kit ? 0 : 1]
  const [select, choose] = useState<'A' | 'B' | null>(null)
  const line = kit ? 'wounded' : 'dlg.trace.02'
  useEffect(() => {
    sound.score('Trust', 'Jungle')
    sound.speak(line)
    return () => sound.speak()
  }, [line])
  return (
    <section className="decision screen enter">
      <div className="screen-content">
        <p className="kicker">
          {t('Command decision', 'تصمیم فرماندهی')} / {kit ? '01' : '02'}
        </p>
        <h2 className="heading">
          {kit ? t('One field kit', 'یک کیت درمان') : t('The raw file', 'پرونده خام')}
        </h2>
        <p className="note">
          {t(
            kit
              ? 'The pilot has a deep wound. You have one trauma kit left.'
              : 'Eldraski wants to keep the test data. The voice on Cypher’s channel orders you to surrender it.',
            c.question,
          )}
        </p>
        <div className="transcript">
          <span>{t(call(line).speaker, call(line).name)} / </span>
          {t(call(line).en, call(line).fa)}
        </div>
        {(['A', 'B'] as const).map((k) => {
          const first = k === 'A'
          const label = kit
            ? first
              ? 'Treat the pilot'
              : 'Keep the kit'
            : first
              ? 'Keep a copy with Eldraski'
              : 'Hand over the data'
          const hint = kit
            ? first
              ? t('Save a survivor and earn the squad’s trust.', 'نجات بازمانده و افزایش اعتماد گروه')
              : t(
                  'Carry one full heal into the forest. The pilot stays behind.',
                  'یک درمان کامل همراهت می‌ماند. خلبان جا می‌ماند.',
                )
            : first
              ? t('Preserve the evidence and gain Eldraski’s trust.', 'نگهداری مدرک و جلب اعتماد الدراسکی')
              : t(
                  'Follow command. The scientist will not share his copy.',
                  'اطاعت از فرماندهی. دانشمند نسخه‌اش را به تو نمی‌دهد.',
                )
          return (
            <button className="branch" aria-pressed={k === select} key={k} onClick={() => choose(k)}>
              <span>{k}</span>
              <div>
                <strong>{t(label, first ? c.a : c.b)}</strong>
                <small>{hint}</small>
              </div>
              {k === select && <Check />}
            </button>
          )
        })}
        <button disabled={!select} className="solid mt-6" onClick={() => select && onSelect(select)}>
          {t('Confirm choice', 'ثبت تصمیم')}
          <ChevronRight />
        </button>
      </div>
    </section>
  )
}

function Report({ s, t, back, finish }: { s: Save; t: TextFn; back: () => void; finish: boolean }) {
  const i = missionOf(s.step - 1),
    mission = missions[i]
  const rescued = s.decisions['choice.medkit'] === 'A',
    proof = s.decisions['choice.eldraski'] === 'A'
  useEffect(() => {
    sound.score(finish ? 'Ending' : 'Transition')
    sound.fx('Found', 0.8)
  }, [finish])
  return (
    <section
      className="report screen enter"
      style={{
        backgroundImage: `linear-gradient(90deg,#050b10f5,#081116c7 49%,#060b1055),url("${art(['Shore', 'Station', 'Egress'][i])}")`,
      }}
    >
      <div className="screen-content">
        <p className="kicker flex items-center gap-2">
          <Check size={17} />
          {finish ? t('Chapter complete', 'پایان فصل') : t('Mission complete', 'پایان مأموریت')} / {mission.id}
        </p>
        <h2 className="heading">{finish ? t('The Quiet Landing', 'فرود خاموش') : t(mission.en, mission.fa)}</h2>
        <div className="report-lines">
          <p>
            <LifeBuoy />
            {rescued
              ? t('Medix has the injured pilot.', 'خلبان نزد مدیکس است.')
              : t('The pilot was left at the relay.', 'خلبان در رله باقی ماند.')}
          </p>
          {i > 0 && (
            <p>
              <Shield />
              {proof
                ? t('Eldraski trusts you with the test data.', 'الدراسکی حفظ داده‌ها را به تو سپرد.')
                : t('You handed the test data to command.', 'داده‌ها را تحویل فرماندهی دادی.')}
            </p>
          )}
          <p>
            <AudioLines />
            {t('Signals recovered', 'سیگنال‌های بازیابی شده')}: {s.evidence.length} / 2
          </p>
          <p>
            <Disc3 />
            {t('Field time', 'زمان عملیات')}: <b dir="ltr">{fmtTime(s.time)}</b>
          </p>
        </div>
        <p className="note">
          {finish
            ? t(
                'The squad is heading north. The next chapter is not included in this build.',
                'گروه راهی شمال است. فصل بعدی در این نسخه موجود نیست.',
              )
            : t('Checkpoint reached. Next mission: ', 'نقطه ذخیره. مأموریت بعدی: ') +
              t(missions[i + 1].en, missions[i + 1].fa)}
        </p>
        <button className="solid" onClick={back}>
          {finish ? t('Main menu', 'منوی اصلی') : t('Next mission', 'مأموریت بعدی')}
          <ChevronsRight />
        </button>
      </div>
    </section>
  )
}

function Journal({
  m,
  gear,
  t,
  back,
  replay,
}: {
  m: Mission
  gear: boolean
  t: TextFn
  back: () => void
  replay: (n: number) => void
}) {
  const [tab, set] = useState(gear ? 2 : 0),
    s = m.save,
    idx = missionOf(s.step)
  const mission = missions[idx]
  return (
    <Frame t={t} title={t('Field journal', 'دفتر عملیات')} back={back}>
      <Tabs
        items={[
          [<Mark name="Journal" />, t('Objectives', 'اهداف')],
          [<Mark name="Echo" />, t('Evidence', 'مدارک')],
          [<Mark name="Kit" />, t('Inventory', 'تجهیزات')],
          [<Mark name="Radio" />, t('Radio', 'رادیو')],
        ]}
        tab={tab}
        select={set}
      />
      <div key={tab} className="tab-content journal enter">
        {tab === 0 && (
          <>
            <p className="kicker">
              {mission.id} / {t(mission.en, mission.fa)}
            </p>
            {targets.slice(starts[idx], starts[idx + 1]).map((o, i) => (
              <div key={o.id} className={'mission-line ' + (i + starts[idx] === s.step ? 'active' : '')}>
                <span className="mono">0{i + 1}</span>
                {t(o.en, o.fa)}
                {s.step > i + starts[idx] ? <Check /> : s.step === i + starts[idx] ? <ChevronRight /> : null}
              </div>
            ))}
            {s.decisions['choice.medkit'] && (
              <p className="note">
                {s.decisions['choice.medkit'] === 'A'
                  ? t('You gave your kit to the pilot.', 'کیت را به خلبان دادی.')
                  : t('You left the pilot at the relay.', 'خلبان را در رله جا گذاشتی.')}
              </p>
            )}
            {s.decisions['choice.eldraski'] && (
              <p className="note">
                {s.decisions['choice.eldraski'] === 'A'
                  ? t('Eldraski’s copy is safe.', 'نسخه الدراسکی محفوظ است.')
                  : t('Command took the file.', 'فرماندهی فایل را دریافت کرد.')}
              </p>
            )}
            <p className="micro">
              {t('Squad trust', 'اعتماد گروه')} {consequences(s).trust} / {t('Evidence value', 'ارزش شواهد')}{' '}
              {consequences(s).evidence}
            </p>
          </>
        )}
        {tab === 1 && <Archive t={t} save={s} replay={replay} />}
        {tab === 2 && (
          <>
            {s.step < 1 ? (
              <p className="note">
                {t('Your gear is scattered across the shore.', 'تجهیزاتت در ساحل پراکنده شده است.')}
              </p>
            ) : (
              <p className="mission-line">
                <Mark name="Radio" />
                {t('Field radio', 'رادیوی صحرایی')}
              </p>
            )}
            {s.step > 1 && (
              <p className="mission-line">
                <Mark name="Medic" />
                {t('Trauma kit', 'کیت درمان')} / {s.step <= 3 || hasKit(s) ? 1 : 0}
              </p>
            )}
            {s.step > 1 && s.step <= 3 && (
              <p className="note">
                {t('Reserved for triage at the relay.', 'برای امدادرسانی در ایستگاه نگه داشته شده است.')}
              </p>
            )}
            {hasKit(s) && (
              <button
                className="solid mt-4"
                disabled={s.hp === 100}
                onClick={() => {
                  m.heal()
                  back()
                }}
              >
                {t('Heal', 'درمان')} / {s.hp} HP
              </button>
            )}
            {m.armed &&
              ['K-9', 'AR-4'].map((gun, i) => (
                <button
                  key={gun}
                  className="setting-row"
                  onClick={() => {
                    m.equipFromInventory(i)
                    back()
                  }}
                >
                  <img className="gun-icon" alt="" src={asset(`Art/Portraits/${i ? 'AR4' : 'K9'}.png`)} />
                  <span dir="ltr">
                    {gun} / {s.mag[i]} + {s.stock[i]}
                  </span>
                  {s.gun === i ? <Check /> : t('Equip', 'انتخاب')}
                </button>
              ))}
            {s.step >= 5 && (
              <p className="mission-line">
                <Mark name="Chapters" />
                {t('River route map', 'نقشه مسیر رودخانه')}
              </p>
            )}
          </>
        )}
        {tab === 3 && (
          <>
            {s.seen.length === 0 && (
              <p className="note">{t('No radio traffic logged.', 'هنوز پیامی ثبت نشده.')}</p>
            )}
            {s.seen
              .slice()
              .reverse()
              .map((id) => {
                const v = call(id)
                return v ? (
                  <button key={id} onClick={() => sound.speak(id)} className="log-entry">
                    <Signal size={17} />
                    <span>
                      <b>{t(v.speaker, v.name)}</b> {t(v.en, v.fa)}
                    </span>
                  </button>
                ) : null
              })}
          </>
        )}
      </div>
    </Frame>
  )
}

type Props = { save: Save; intro: boolean; prefs: Settings; change: ChangeSettings; leave: () => void }

export function FieldPlayer({ save, intro, prefs, change, leave }: Props) {
  const t = localize(prefs.fa)
  const [panel, setPanel] = useState<Panel>(intro ? 'intro' : 'loading')
  const [fail, setFail] = useState(false)
  const canvas = useRef<HTMLCanvasElement>(null)
  const active = useRef(panel),
    ready = useRef(false),
    previous = useRef<Panel>('play')
  const [echo, replay] = useState(-1)
  const [line, showLine] = useState(''),
    radio = useRef({ id: '', until: 0 })
  const [pins, setPins] = useState<Projection | null>(null)
  const [notice, setNotice] = useState(''),
    clear = useRef<number>(0)
  const [m] = useState(() => new Mission(save, prefs, () => {}))
  m.prefs = prefs
  const drag = useRef<{
    id: number
    x: number
    y: number
    distance: number
    button: number
    mouse: boolean
  } | null>(null)

  function say(text: string) {
    setNotice(text)
    clearTimeout(clear.current)
    clear.current = window.setTimeout(() => setNotice(''), 2400)
  }
  function open(next: Panel) {
    if (next === 'play' && !ready.current) next = 'loading'
    if (next !== active.current) previous.current = active.current
    active.current = next
    m.suspend(next !== 'play')
    drag.current = null
    sound.speak()
    setPanel(next)
    if (next === 'play') {
      radio.current.id = ''
      radio.current.until = 0
      showLine('')
      score()
    } else if (next === 'pause' || next === 'journal' || next === 'gear') {
      sound.score('Suspense')
      m.commit()
    }
  }
  function score() {
    sound.score(
      m.alert ? 'Combat' : m.crouch ? 'Stealth' : save.step > 8 ? 'Escape' : save.z < 60 ? 'Shore' : 'Canopy',
      m.cave ? 'Cave' : save.z < 58 ? 'Coast' : 'Jungle',
    )
  }
  function restart() {
    m.restart()
    open('play')
    say(t('Checkpoint restored', 'بازگشت به نقطه ذخیره'))
  }
  function quit() {
    if (save.hp > 0 && ready.current) m.commit()
    sound.speak()
    leave()
  }
  function notify(event: GameSignal) {
    switch (event) {
      case 'lost':
        open('lost')
        sound.fx('Down')
        sound.score('Trust')
        break
      case 'trace': {
        const site = save.step === 3 ? 0 : 1
        replay(site)
        open(save.evidence.includes(traceIds[site]) ? 'choice' : 'echo')
        break
      }
      case 'end':
        open('evac')
        break
      case 'freed':
      case 'briefing':
        open(event)
        break
      case 'checkpoint':
        say(t('Checkpoint saved', 'ذخیره شد'))
        break
      case 'healed':
        say(t('Health restored', 'سلامتی بازیابی شد'))
        break
      case 'positions':
        say(t('Move closer to the marker', 'به نشانگر نزدیک شوید'))
        break
      case 'extra':
        say(t('Supply crate  /  +45 AR   + Health', 'جعبه تدارکات / ۴۵ فشنگ و درمان'))
        break
      case 'savedFailed':
        say(t('Saving unavailable', 'ذخیره امکان‌پذیر نیست'))
        break
    }
  }
  m.message = notify
  function back() {
    switch (active.current) {
      case 'intro':
        open('play')
        break
      case 'play':
        open('pause')
        break
      case 'loading':
        if (fail) leave()
        break
      case 'leave':
      case 'settings':
      case 'controls':
        open('pause')
        break
      case 'choice':
        open('play')
        break
      case 'recording':
        open('journal')
        break
      case 'gear':
      case 'journal':
        open(previous.current === 'pause' ? 'pause' : 'play')
        break
      case 'lost':
        restart()
        break
      case 'freed':
        m.advance()
        open('play')
        break
      case 'evac':
        open('end')
        break
      case 'end':
        quit()
        break
      default:
        open('play')
    }
  }
  useKeys((k) => {
    if (
      k === 'Escape' ||
      (k === 'Enter' && ['intro', 'freed', 'briefing', 'lost', 'end', 'evac'].includes(panel))
    ) {
      back()
      return
    }
    if (k.toLowerCase() === 'p' && ['pause', 'play'].includes(panel)) back()
    if ((k.toLowerCase() === 'j' && panel === 'journal') || (k.toLowerCase() === 'i' && panel === 'gear'))
      back()
  })
  useEffect(() => {
    let disposed = false,
      raf = 0,
      view: FieldView | undefined,
      last = 0,
      lastHud = 0
    function render(ms: number) {
      if (disposed || !view) return
      const elapsed = ms - last,
        target = 1000 / m.prefs.fps
      if (elapsed > target - 0.6) {
        last = ms - Math.max(0, elapsed - target * 2 < 0 ? elapsed - target : 0)
        const dt = Math.min(0.25, elapsed * 0.001)
        if (active.current === 'play') {
          if (lastHud) view.adapt(elapsed)
          const count = Math.ceil(dt * 60)
          for (let n = 0; n < count; n++) m.tick(dt / count)
          const projection = view.frame(dt)
          if (ms - lastHud > 65) {
            setPins(projection)
            lastHud = ms
            if (!m.paused) score()
            const current = radio.current
            if ((!current.id || current.until < save.time) && !m.paused) {
              const next = m.nextRadio.shift() ?? ''
              if (next !== current.id) {
                current.id = next
                showLine(next)
                if (next) {
                  if (!save.seen.includes(next)) save.seen.push(next)
                  m.commit()
                  sound.fx('Radio', 0.49)
                  sound.speak(next)
                  current.until = save.time + call(next).seconds + 0.34
                }
              }
            }
          }
        }
      }
      raf = requestAnimationFrame(render)
    }
    async function mount() {
      // Allow StrictMode's first setup/cleanup to finish before allocating a GL context.
      await Promise.resolve()
      if (disposed) return
      try {
        view = new FieldView(canvas.current!, m)
        await view.load()
        if (disposed) return
        setPins(view.frame(0.15))
        ready.current = true
        if (intro) {
          save.seen = ['dlg.open.01', 'check', 'grid', 'loop', 'mayday', 'dlg.open.02']
          m.commit(true)
        }
        if (active.current === 'loading') open('play')
        raf = requestAnimationFrame(render)
      } catch (err) {
        if (!disposed) {
          console.error(err)
          setFail(true)
          open('loading')
        }
      }
    }
    void mount()
    const keyDown = (e: KeyboardEvent) => {
      if (m.paused || e.ctrlKey || e.altKey || e.metaKey) return
      if (e.code === 'Space' || e.code.startsWith('Arrow')) e.preventDefault()
      if (e.repeat) return
      m.keys.add(e.code)
      if (e.code === 'KeyJ' || e.code === 'KeyI') {
        open(e.code === 'KeyJ' ? 'journal' : 'gear')
        return
      }
      const actions: Record<string, Action> = {
        KeyE: 'interact',
        Space: 'jump',
        KeyC: 'crouch',
        KeyR: 'reload',
        KeyQ: 'aim',
        KeyH: 'heal',
        Digit1: 'pistol',
        Digit2: 'rifle',
        KeyF: 'fire',
        KeyX: 'center',
      }
      if (actions[e.code]) m.perform(actions[e.code])
    }
    const keyUp = (e: KeyboardEvent) => {
      m.keys.delete(e.code)
    }
    function stop() {
      if (active.current === 'play') open('pause')
    }
    function visibility() {
      if (document.hidden) stop()
    }
    window.addEventListener('keydown', keyDown)
    window.addEventListener('keyup', keyUp)
    window.addEventListener('blur', stop)
    window.addEventListener('pagehide', stop)
    document.addEventListener('visibilitychange', visibility)
    return () => {
      disposed = true
      cancelAnimationFrame(raf)
      clearTimeout(clear.current)
      view?.dispose()
      window.removeEventListener('keydown', keyDown)
      window.removeEventListener('keyup', keyUp)
      window.removeEventListener('blur', stop)
      window.removeEventListener('pagehide', stop)
      document.removeEventListener('visibilitychange', visibility)
    }
  }, [m, save, intro])

  function begin(e: TouchEvent) {
    if (drag.current || m.paused) return
    e.currentTarget.setPointerCapture(e.pointerId)
    const mouse = e.pointerType === 'mouse'
    m.cameraDrag.begin()
    drag.current = { id: e.pointerId, x: e.clientX, y: e.clientY, distance: 0, button: e.button, mouse }
    if (mouse && e.button === 2) m.input.aim = true
    if (mouse && e.button === 0 && m.aim) {
      m.input.fire = true
      m.perform('fire')
    }
  }
  function move(e: TouchEvent) {
    const d = drag.current
    if (!d) {
      if (m.aimToggle && e.pointerType === 'mouse' && !m.paused)
        m.cameraDrag.sample(e.movementX, e.movementY, false, innerHeight, prefs, true)
      return
    }
    if (d.id !== e.pointerId) return
    const x = e.clientX - d.x,
      y = e.clientY - d.y
    d.x = e.clientX
    d.y = e.clientY
    d.distance += Math.abs(x) + Math.abs(y)
    m.cameraDrag.sample(x, y, !d.mouse, Math.min(innerWidth, innerHeight), prefs, m.aim)
    if (d.mouse && e.buttons === 3 && !m.input.fire) {
      m.perform('fire')
      m.input.fire = true
    }
    if (d.mouse) {
      m.input.aim = !!(e.buttons & 2)
      if (!(e.buttons & 1)) m.input.fire = false
    }
  }
  function release(e: TouchEvent) {
    const d = drag.current
    if (!d || d.id !== e.pointerId) return
    if (e.type === 'pointerup' && d.mouse && d.distance < 6 && d.button === 0 && !m.input.fire)
      m.perform('fire')
    m.input.aim = false
    if (d.mouse) m.input.fire = false
    drag.current = null
  }
  return (
    <div className="field">
      <canvas
        className="viewport"
        ref={canvas}
        onPointerDown={begin}
        onPointerMove={move}
        onPointerUp={release}
        onPointerCancel={release}
        onLostPointerCapture={release}
      />
      {panel === 'loading' && (
        <section
          className="loading"
          style={{ backgroundImage: `linear-gradient(#02060a40,#02070ce6),url("${art('Shore')}")` }}
        >
          {fail ? (
            <>
              <p>
                {t(
                  'The 3D scene could not start. This build requires WebGL 2.',
                  'جهان سه‌بعدی اجرا نشد. این نسخه به WebGL 2 نیاز دارد.',
                )}
              </p>
              <button className="ghost" onClick={leave}>
                {t('Main menu', 'منوی اصلی')}
              </button>
            </>
          ) : (
            <>
              <p className="kicker">{t('Chapter 01', 'فصل اول')}</p>
              <h2 className="heading">{t('The Quiet Landing', 'فرود خاموش')}</h2>
              <div className="load-line" />
            </>
          )}
        </section>
      )}
      {(panel === 'intro' || panel === 'freed' || panel === 'evac') && (
        <Film kind={panel} end={back} t={t} subs={prefs.subtitles} />
      )}
      {panel === 'play' && (
        <>
          <Hud
            m={m}
            pins={pins}
            t={t}
            notice={m.available ? notice : t('Storage unavailable', 'ذخیره ممکن نیست')}
            open={open}
            voice={!!line && prefs.subtitles}
          />
          {line && prefs.subtitles && <Subtitle id={line} t={t} />}
        </>
      )}
      {panel === 'pause' && (
        <Frame title={t('Paused', 'توقف بازی')} back={back} t={t} small>
          <p className="kicker flex items-center gap-2">
            <Pause size={16} />
            {t('The Quiet Landing', 'فرود خاموش')} / {fmtTime(save.time)}
          </p>
          <div className="pause-nav">
            <button className="solid" onClick={back}>
              <Mark name="Resume" />
              {t('Resume', 'ادامه')}
            </button>
            <button onClick={() => open('journal')}>{t('Mission journal', 'دفتر مأموریت')}</button>
            <button onClick={() => open('gear')}>{t('Inventory', 'تجهیزات')}</button>
            <button onClick={restart}>{t('Restart checkpoint', 'بازگشت به نقطه ذخیره')}</button>
            <button onClick={() => open('settings')}>{t('Settings', 'تنظیمات')}</button>
            <button onClick={() => open('controls')}>{t('Controls', 'کنترل')}</button>
            <button onClick={() => open('leave')}>{t('Save & exit to menu', 'ذخیره و خروج')}</button>
          </div>
        </Frame>
      )}
      {panel === 'controls' && <Controls t={t} back={back} mobile={prefs.touch} />}
      {panel === 'settings' && <SettingsView prefs={prefs} change={change} back={back} />}
      {panel === 'leave' && (
        <Confirm
          t={t}
          heading={t('Return to menu?', 'بازگشت به منو؟')}
          detail={
            m.available
              ? t(
                  'Your position, equipment and evidence are saved locally.',
                  'موقعیت، تجهیزات و شواهد روی دستگاه ذخیره شدند.',
                )
              : t(
                  'Storage unavailable. Unsaved progress will be lost.',
                  'فضای ذخیره در دسترس نیست. پیشرفت ذخیره نشده از دست می‌رود.',
                )
          }
          ok={t('Main menu', 'منوی اصلی')}
          accept={quit}
          back={back}
        />
      )}
      {(panel === 'gear' || panel === 'journal') && (
        <Journal
          gear={panel === 'gear'}
          t={t}
          m={m}
          back={back}
          replay={(n) => {
            replay(n)
            open('recording')
          }}
        />
      )}
      {(panel === 'echo' || panel === 'recording') && (
        <Trace
          index={echo}
          t={t}
          cancel={back}
          complete={
            panel === 'echo'
              ? () => {
                  logEvidence(save, echo)
                  m.commit()
                  open('choice')
                }
              : undefined
          }
        />
      )}
      {panel === 'choice' && (
        <Choice
          t={t}
          m={m}
          onSelect={(a) => {
            const key = echo ? 'dlg.trace.01' : 'tape'
            if (!save.seen.includes(key)) save.seen.push(key)
            m.advance(a)
          }}
        />
      )}
      {(panel === 'briefing' || panel === 'end') && (
        <Report s={save} finish={panel === 'end'} back={back} t={t} />
      )}
      {panel === 'lost' && (
        <div className="confirm enter">
          <section>
            <p className="kicker">{t('Signal lost', 'قطع سیگنال')}</p>
            <h2 className="heading">{t('Operator down', 'مأمور از پا درآمد')}</h2>
            <div className="flex flex-wrap gap-3">
              <button className="solid" onClick={restart}>
                <RotateCcw />
                {t('Restart checkpoint', 'بازگشت به نقطه ذخیره')}
              </button>
              <button className="ghost" onClick={quit}>
                {t('Main menu', 'منوی اصلی')}
              </button>
            </div>
          </section>
        </div>
      )}
    </div>
  )
}
