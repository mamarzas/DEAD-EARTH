import { useEffect, useState, type ReactNode } from 'react'
import {
  ArrowLeft,
  Check,
  ChevronLeft,
  ChevronRight,
  Crosshair,
  Eye,
  Languages,
  Monitor,
  Volume2,
} from 'lucide-react'
import { localize, type Settings, type ChangeSettings, type TextFn } from '../game/state'
import { sound } from '../game/audio'

export function Patch() {
  return (
    <svg aria-hidden="true" viewBox="0 0 46 49" className="patch" fill="none">
      <path
        fill="currentColor"
        d="M2 5 23 1l21 4v10l-3 14c-1 4-9 11-18 18C14 40 6 34 5 29L2 15zm3 2v8l3 13q.8 4 15 15 14-11 15-15l3-13V7L23 4z"
        fillRule="evenodd"
      />
      <path d="m9 20 14-9 14 9-1 5-13-8-13 8zM11 28l12-7 12 7-3 4-9-5-9 5z" fill="currentColor" />
      <path d="m18 35 5-4 5 4-5 4z" fill="var(--orange)" />
    </svg>
  )
}

export function Frame({
  title,
  eyebrow,
  children,
  back,
  t,
  small = false,
}: {
  title: string
  eyebrow?: string
  children: ReactNode
  back: () => void
  t: TextFn
  small?: boolean
}) {
  return (
    <section className={`screen enter ${small ? 'narrow' : ''}`} aria-label={title}>
      <div className="screen-content">
        <button onClick={back} className="back micro">
          <ArrowLeft size={17} />
          {t('Back', 'بازگشت')}
        </button>
        {eyebrow && <p className="kicker">{eyebrow}</p>}
        <h2 className="heading">{title}</h2>
        {children}
      </div>
    </section>
  )
}

export function Tabs({
  items,
  tab,
  select,
}: {
  items: [ReactNode, string][]
  tab: number
  select: (v: number) => void
}) {
  return (
    <div className="tabs">
      {items.map(([ico, text], i) => (
        <button
          key={text}
          className={tab === i ? 'picked' : ''}
          aria-pressed={tab === i}
          onClick={() => select(i)}
        >
          {ico}
          {text}
        </button>
      ))}
    </div>
  )
}

function Toggle({
  value,
  onChange,
  label,
  t,
}: {
  label: string
  t: TextFn
  value: boolean
  onChange: () => void
}) {
  return (
    <button className="setting-row" role="switch" aria-checked={value} onClick={onChange}>
      <span>{label}</span>
      <span className="switch-label micro">
        {value ? t('On', 'روشن') : t('Off', 'خاموش')}
        <i className={value ? 'switch on' : 'switch'} />
      </span>
    </button>
  )
}

function Slider({
  label,
  value,
  onChange,
  min = 0,
}: {
  label: string
  value: number
  onChange: (v: number) => void
  min?: number
}) {
  return (
    <label className="setting-row">
      <span>{label}</span>
      <span className="slider-control" dir="ltr">
        <input
          type="range"
          min={min}
          max={100}
          value={value}
          style={{ background: `linear-gradient(to right,var(--orange) ${value}%,#50585b ${value}%)` }}
          onChange={(e) => onChange(+e.target.value)}
        />
        <b>{value}</b>
      </span>
    </label>
  )
}

function Option({
  label,
  value,
  items,
  onChange,
}: {
  label: string
  value: number
  items: string[]
  onChange: (n: number) => void
}) {
  const next = (n: number) => onChange((value + n + items.length) % items.length)
  return (
    <div className="setting-row">
      <span>{label}</span>
      <div className="opt" dir="ltr">
        <button aria-label={label + ' -'} onClick={() => next(-1)}>
          <ChevronLeft />
        </button>
        <button onClick={() => next(1)}>{items[value]}</button>
        <button aria-label={label + ' +'} onClick={() => next(1)}>
          <ChevronRight />
        </button>
      </div>
    </div>
  )
}

export function SettingsView({
  prefs: p,
  change,
  back,
}: {
  prefs: Settings
  change: ChangeSettings
  back: () => void
}) {
  const t = localize(p.fa)
  const [tab, setTab] = useState(0)
  const toggle = (k: keyof Settings, label: string) => (
    <Toggle label={label} t={t} value={!!p[k]} onChange={() => change({ [k]: !p[k] })} />
  )
  const slider = (k: keyof Settings, label: string) => (
    <Slider
      label={label}
      min={k === 'sensitivity' ? 1 : 0}
      value={Number(p[k])}
      onChange={(n) => change({ [k]: n })}
    />
  )
  return (
    <Frame title={t('Settings', 'تنظیمات')} back={back} t={t}>
      <Tabs
        tab={tab}
        select={setTab}
        items={[
          [<Volume2 />, t('Audio', 'صدا')],
          [<Monitor />, t('Graphics', 'تصویر')],
          [<Crosshair />, t('Controls', 'کنترل')],
          [<Languages />, t('Language', 'زبان')],
          [<Eye />, t('Accessibility', 'دسترسی')],
        ]}
      />
      <div className="tab-content enter" key={tab}>
        {tab === 0 && (
          <>
            {toggle('muted', t('Mute all', 'قطع همه صداها'))}
            {slider('volume', t('Master volume', 'صدای اصلی'))}
            {slider('music', t('Music', 'موسیقی'))}
            {slider('effects', t('Sound effects', 'جلوه‌های صوتی'))}
            {slider('voice', t('Dialogue', 'گفتگو'))}
          </>
        )}
        {tab === 1 && (
          <>
            <Option
              label={t('Graphics quality', 'کیفیت تصویر')}
              value={p.quality}
              items={[t('Low', 'پایین'), t('Medium', 'متوسط'), t('High', 'بالا')]}
              onChange={(n) => change({ quality: n })}
            />
            <Option
              label={t('Frame rate limit', 'سقف نرخ فریم')}
              value={p.fps === 60 ? 1 : 0}
              items={['30 FPS', '60 FPS']}
              onChange={(n) => change({ fps: n ? 60 : 30 })}
            />
            <p className="note">
              {t(
                'Quality changes render resolution and foliage density. Use 30 FPS for longer battery life.',
                'کیفیت روی وضوح تصویر و تراکم گیاهان اثر دارد. برای عمر باتری بیشتر نرخ ۳۰ فریم را انتخاب کنید.',
              )}
            </p>
          </>
        )}
        {tab === 2 && (
          <>
            {slider('sensitivity', t('Look sensitivity', 'حساسیت دوربین'))}
            {toggle('invert', t('Invert vertical look', 'معکوس کردن محور عمودی'))}
            {toggle('assist', t('Aim assist', 'کمک به نشانه‌گیری'))}
            {toggle('touch', t('Touch controls', 'کنترل لمسی'))}
            {toggle('lefty', t('Left-handed layout', 'چیدمان چپ‌دست'))}
          </>
        )}
        {tab === 3 && (
          <>
            <p className="kicker mt-6">{t('Interface & subtitles', 'رابط کاربری و زیرنویس')}</p>
            {['English', 'فارسی'].map((n, i) => (
              <button className="setting-row" key={i} onClick={() => change({ fa: !!i })}>
                <span lang={i ? 'fa' : 'en'}>{n}</span>
                {p.fa === !!i && <Check color="var(--orange)" />}
              </button>
            ))}
          </>
        )}
        {tab === 4 && (
          <>
            {toggle('reduced', t('Reduce motion & camera shake', 'کاهش حرکت و لرزش دوربین'))}
            {toggle('subtitles', t('Radio subtitles', 'زیرنویس رادیو'))}
            <Option
              label={t('Subtitle size', 'اندازه زیرنویس')}
              items={[t('Small', 'کوچک'), t('Medium', 'متوسط'), t('Large', 'بزرگ')]}
              value={p.subtitleSize}
              onChange={(n) => change({ subtitleSize: n })}
            />
            <div className="sample sub" style={{ fontSize: [15, 18, 23][p.subtitleSize] }}>
              {t('Cypher: Ajax, signal check.', 'سایفر: آژاکس، صدای من رو داری؟')}
            </div>
          </>
        )}
      </div>
      <p className="save-hint micro">
        <Check size={14} />
        {t('Preferences save automatically', 'تنظیمات خودکار ذخیره می‌شود')}
      </p>
    </Frame>
  )
}

export function Controls({ t, back, mobile }: { t: TextFn; back: () => void; mobile: boolean }) {
  const [tab, select] = useState(mobile ? 1 : 0)
  const rows = tab
    ? [
        [t('Move', 'حرکت'), t('Drag the stick', 'حرکت دسته')],
        [t('Look', 'دوربین'), t('Swipe the scene', 'کشیدن روی محیط')],
        [t('Aim', 'هدف'), t('Tap the crosshair', 'لمس نشانه')],
        [t('Shoot', 'تیراندازی'), t('Hold fire', 'نگه داشتن شلیک')],
        [t('Switch weapon', 'تغییر سلاح'), t('Tap the ammo counter', 'لمس تعداد مهمات')],
        [t('Interact', 'تعامل'), t('Tap the orange prompt', 'لمس پیام نارنجی')],
      ]
    : [
        [t('Move', 'حرکت'), 'W A S D'],
        [t('Look', 'دوربین'), t('Drag / Arrow keys', 'کشیدن / کلیدهای جهت')],
        [t('Interact / scan', 'تعامل / اسکن'), 'E'],
        [t('Sprint / crouch / jump', 'دویدن / خم شدن / پرش'), 'Shift / C / Space'],
        [t('Aim / fire', 'هدف / شلیک'), t('Right / left click or Q / F', 'راست / چپ یا Q / F')],
        [t('Reload / switch', 'خشاب / تغییر سلاح'), 'R / 1 / 2'],
        [t('Heal / journal / gear', 'درمان / دفتر / تجهیزات'), 'H / J / I'],
        [t('Pause', 'مکث'), 'Esc / P'],
      ]
  return (
    <Frame title={t('Field controls', 'راهنمای کنترل')} t={t} back={back}>
      <Tabs
        items={[
          [null, t('Keyboard & mouse', 'ماوس و صفحه‌کلید')],
          [null, t('Touch', 'لمسی')],
        ]}
        tab={tab}
        select={select}
      />
      {rows.map(([a, b]) => (
        <div className="setting-row btn-help" key={a}>
          <span>{a}</span>
          <strong dir="auto">{b}</strong>
        </div>
      ))}
    </Frame>
  )
}

export function useKeys(handle: (key: string) => void) {
  useEffect(() => {
    function press(e: KeyboardEvent) {
      if (e.altKey || e.metaKey || e.ctrlKey || e.defaultPrevented) return
      if (e.key === 'Escape') e.preventDefault()
      if (e.key === 'Enter' && (e.target as HTMLElement).matches('button,a,input')) return
      handle(e.key)
    }
    window.nativeBack = () => handle('Escape')
    window.addEventListener('keydown', press)
    return () => {
      window.removeEventListener('keydown', press)
      delete window.nativeBack
    }
  }, [handle])
}

export function Confirm({
  t,
  heading,
  detail,
  ok,
  accept,
  back,
}: {
  t: TextFn
  heading: string
  detail: string
  ok: string
  accept: () => void
  back: () => void
}) {
  return (
    <div className="confirm enter" role="alertdialog" aria-modal aria-label={heading}>
      <section>
        <i className="slash-mark" />
        <h2 className="heading">{heading}</h2>
        <p>{detail}</p>
        <div className="flex flex-wrap gap-4">
          <button className="solid" onClick={accept}>
            {ok}
          </button>
          <button className="ghost" onClick={back}>
            {t('Cancel', 'انصراف')}
          </button>
        </div>
      </section>
    </div>
  )
}

export function hoverSound() {
  sound.fx('Select', 0.42)
}
