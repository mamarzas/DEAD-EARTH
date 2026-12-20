import { useEffect, useState } from 'react'
import {
  AudioLines,
  Check,
  ChevronDown,
  ChevronsRight,
  CircleHelp,
  CornerDownLeft,
  Download,
  FileArchive,
  Globe,
  LockKeyhole,
  Maximize,
  Minimize,
  Play,
  Radio,
  ShieldCheck,
  Smartphone,
  UsersRound,
  Volume2,
  VolumeX,
  ArrowDown,
  ArrowUp,
  ArrowRight,
} from 'lucide-react'
import { Mark, type Glyph } from './Mark'
import { Online } from '../online/Online'
import {
  art,
  asset,
  fresh,
  localize,
  missionOf,
  missions,
  native,
  newerSlot,
  resume,
  starts,
  targets,
  traceIds,
  traceNames,
  type ChangeSettings,
  type Save,
  type Settings,
  type TextFn,
} from '../game/state'
import { sound } from '../game/audio'
import { Weather } from './Weather'
import { Confirm, Controls, Frame, hoverSound, Patch, SettingsView, useKeys } from './Common'
import { Trace } from '../play/Trace'
import { Dossier } from './Dossier'

type Page =
  | 'menu'
  | 'online'
  | 'chapters'
  | 'archive'
  | 'settings'
  | 'controls'
  | 'credits'
  | 'files'
  | 'quit'
  | 'sleep'
  | 'new'
  | 'continue'
  | 'dossier'
type Props = { prefs: Settings; change: ChangeSettings; launch: (save: Save, intro: boolean) => void }
type Route = [Page, Glyph, string]

function Header({
  prefs,
  change,
  t,
  inspect,
}: {
  prefs: Settings
  change: ChangeSettings
  t: TextFn
  inspect: () => void
}) {
  const [dropdown, show] = useState(false)
  const [max, setMax] = useState(!!document.fullscreenElement)
  const [error, setError] = useState(false)
  useEffect(() => {
    const sync = () => setMax(!!document.fullscreenElement)
    document.addEventListener('fullscreenchange', sync)
    return () => document.removeEventListener('fullscreenchange', sync)
  }, [])
  async function fullscreen() {
    try {
      if (!document.fullscreenElement) await document.documentElement.requestFullscreen()
      else await document.exitFullscreen()
    } catch {
      setError(true)
      setTimeout(() => setError(false), 2800)
    }
  }
  const speaker = prefs.muted ? t('Enable sound', 'وصل صدا') : t('Mute sound', 'قطع صدا')
  const view = max ? t('Exit fullscreen', 'خروج از تمام‌صفحه') : t('Fullscreen', 'تمام‌صفحه')
  return (
    <header className="chrome" dir="ltr">
      <button className="profile" title={t('Operator files', 'پرونده مأموران')} onClick={inspect}>
        <Patch />
        <div>
          <div className="micro">{t('Operator', 'مأمور')}</div>
          <div className="operator">AJAX</div>
        </div>
        <ChevronDown className="profile-arrow" />
      </button>
      <div className="quick flex items-center">
        <div
          className="lang-wrap"
          onBlur={(e) => {
            if (!e.currentTarget.contains(e.relatedTarget)) show(false)
          }}
        >
          <button
            className="locale"
            aria-expanded={dropdown}
            title={t('Language', 'زبان')}
            aria-label={t('Language', 'زبان')}
            onClick={() => show(!dropdown)}
          >
            <Globe />
            <span>{prefs.fa ? 'FA' : 'EN'}</span>
            <ChevronDown className="carat" />
          </button>
          {dropdown && (
            <div className="lang-pop enter">
              {['English', 'فارسی'].map((name, i) => (
                <button
                  lang={i ? 'fa' : 'en'}
                  onClick={() => {
                    change({ fa: !!i })
                    show(false)
                  }}
                  key={i}
                >
                  {name}
                  {prefs.fa === !!i && <Check size={16} />}
                </button>
              ))}
            </div>
          )}
        </div>
        <i />
        <button aria-label={speaker} title={speaker} onClick={() => change({ muted: !prefs.muted })}>
          {prefs.muted ? <VolumeX /> : <Volume2 />}
        </button>
        {!native && document.fullscreenEnabled && (
          <>
            <i />
            <button aria-label={view} title={view} onClick={fullscreen}>
              {max ? <Minimize /> : <Maximize />}
            </button>
          </>
        )}
        {error && (
          <p className="lang-pop text-sm p-3">
            {t('Fullscreen is unavailable in this window.', 'نمایش تمام‌صفحه در این پنجره ممکن نیست.')}
          </p>
        )}
      </div>
    </header>
  )
}

function Chapters({
  t,
  back,
  save,
  play,
}: {
  t: TextFn
  back: () => void
  save: Save | null
  play: () => void
}) {
  const ch = ['The Quiet Landing', 'The Fog Line', 'Black Site', 'Broken Command', 'Last Signal']
  const fa = ['فرود خاموش', 'خط مه', 'پایگاه سیاه', 'فرمان شکسته', 'آخرین سیگنال']
  const [idx, set] = useState(0)
  const index = save ? missionOf(save.step) : 0
  return (
    <Frame t={t} title={t('Chapter select', 'انتخاب فصل')} back={back}>
      <div className="chapters">
        <div className="chapter-list">
          {ch.map((title, i) => (
            <button key={title} className={idx === i ? 'picked' : ''} onClick={() => set(i)}>
              <span className="mono">0{i + 1}</span>
              {t(title, fa[i])}
              {i !== 0 ? <LockKeyhole /> : <ChevronDown className="-rotate-90" />}
            </button>
          ))}
        </div>
        <div className="chapter-detail enter" key={idx}>
          {!idx && <img src={art(['Shore', 'Station', 'Egress'][index])} alt="" />}
          <p className="kicker">{t(`Chapter 0${idx + 1}`, `فصل ۰${idx + 1}`)}</p>
          {missions.slice(idx * 3, idx * 3 + 3).map((m, i) => (
            <div key={m.id} className="mission-line">
              <span className="mono" dir="ltr">
                {m.id}
              </span>
              {t(m.en, m.fa)}
              {!idx && (save?.step ?? 0) >= (starts[i + 1] ?? 13) ? (
                <Check />
              ) : !idx && index === i ? (
                <Radio />
              ) : null}
            </div>
          ))}
          {idx === 0 ? (
            <button className="solid" onClick={play}>
              <Play fill="currentColor" />
              {save && save.step < 13
                ? t('Continue', 'ادامه')
                : save
                  ? t('Replay chapter', 'تکرار فصل')
                  : t('New game', 'بازی جدید')}
            </button>
          ) : (
            <p className="note">
              <LockKeyhole size={15} className="inline me-2" />
              {t('Not included in this build.', 'در این نسخه قابل بازی نیست.')}
            </p>
          )}
        </div>
      </div>
    </Frame>
  )
}

export function Archive({ t, save, replay }: { t: TextFn; save: Save | null; replay: (id: number) => void }) {
  const count = save?.evidence.length ?? 0
  return (
    <>
      <p className="kicker flex items-center gap-3">
        <AudioLines size={20} />
        {t('Recovered signals', 'سیگنال‌های بازیابی شده')} <span dir="ltr">0{count} / 02</span>
      </p>
      <div className="mt-5">
        {traceIds.map((id, i) => {
          const ok = save?.evidence.includes(id)
          return (
            <button className="setting-row signal-line" key={id} disabled={!ok} onClick={() => replay(i)}>
              <span className="flex items-center gap-4">
                <span className="mono">0{i + 1}</span>
                {ok
                  ? t(traceNames[i][0], traceNames[i][1])
                  : i === 0
                    ? t('Coastal relay', 'رله ساحل')
                    : t('Forest station', 'ایستگاه جنگل')}
              </span>
              {ok ? <Play size={18} /> : <LockKeyhole size={18} />}
            </button>
          )
        })}
      </div>
      <p className="note">
        {count
          ? t('Select an archived signal to replay it.', 'یک سیگنال ذخیره شده را برای پخش دوباره انتخاب کنید.')
          : t(
              'Reconstruct damaged transmissions with Echo Trace during the mission to save them here.',
              'با پژواک پیام‌های مخدوش را در مأموریت بازسازی کنید تا در اینجا ذخیره شوند.',
            )}
      </p>
    </>
  )
}

function Credits({
  t,
  back,
  files,
  inspect,
}: {
  t: TextFn
  back: () => void
  files?: () => void
  inspect: () => void
}) {
  const names = [
    [t('Original project & story', 'پروژه و روایت اصلی'), 'mamarzas / DEAD-EARTH'],
    [t('Field adaptation', 'نسخه آزمایشی'), 'OpenAI Codex'],
    [t('3D & original score', 'طراحی سه‌بعدی و موسیقی'), 'Red Bay Atelier'],
    [t('Synthetic voices', 'صداهای مصنوعی'), 'Kokoro-82M'],
    [t('Rendering & interface', 'رندر و رابط'), 'Three.js / React / Lucide'],
    [t('Typography', 'قلم‌ها'), 'Anton / Barlow / IBM Plex Mono / Vazirmatn'],
  ]
  return (
    <Frame title={t('Credits', 'عوامل')} t={t} back={back}>
      <div className="credit-list">
        {names.map(([a, b]) => (
          <div className="setting-row" key={a}>
            <span>{a}</span>
            <b dir="ltr">{b}</b>
          </div>
        ))}
      </div>
      <p className="note">
        {t(
          'The Quiet Landing. An offline, single-player field build.',
          'فرود خاموش. نسخه آزمایشی تک‌نفره و آفلاین.',
        )}
      </p>
      <div className="flex gap-3 flex-wrap mt-6">
        <button className="solid" onClick={inspect}>
          <UsersRound />
          {t('Operator files', 'پرونده مأموران')}
        </button>
        {files && (
          <button className="ghost" onClick={files}>
            <FileArchive />
            {t('Game files', 'فایل‌های بازی')}
          </button>
        )}
      </div>
    </Frame>
  )
}

function Files({ t, back }: { t: TextFn; back: () => void }) {
  return (
    <Frame title={t('Game files', 'فایل‌های بازی')} eyebrow="DEAD-EARTH  /  0.2.0" back={back} t={t}>
      <p className="note mt-0">
        {t(
          'Chapter 01 field build. The Android test package runs this offline WebGL edition in a WebView, not the Unity player. No physical device test has been run.',
          'نسخه آزمایشی فصل اول. بسته اندروید همین بازی آفلاین را با WebGL در WebView اجرا می‌کند، نه در یونیتی. هنوز روی دستگاه واقعی تست نشده است.',
        )}
      </p>
      <div className="files">
        <a href="./downloads/DEAD-EARTH.zip" download>
          <FileArchive />
          <span>
            {t('Download project ZIP', 'دانلود آرشیو کامل پروژه')}
            <small>
              {t(
                'Unity source, field player, assets, APK and QA',
                'سورس یونیتی، بازی وب، دارایی‌ها، APK و آزمون‌ها',
              )}
            </small>
          </span>
          <Download />
        </a>
        <a href="./downloads/DEAD-EARTH-field.apk" download>
          <Smartphone />
          <span>
            {t('Android test build', 'نسخه آزمایشی اندروید')}
            <small>APK / WebView / Android 8+</small>
          </span>
          <Download />
        </a>
        <a href="./downloads/Validation.txt" target="_blank" rel="noreferrer">
          <ShieldCheck />
          <span>
            {t('Test record', 'گزارش آزمون')}
            <small>{t('Build results and open checks', 'نتایج ساخت و موارد بررسی‌نشده')}</small>
          </span>
          <ArrowRight />
        </a>
      </div>
      <p className="note">
        {t(
          'The Unity source is unverified in the Editor. Chapters 02 to 05 remain story data.',
          'سورس یونیتی در ویرایشگر تأیید نشده است. فصل‌های دوم تا پنجم هنوز فقط داده‌های داستانی هستند.',
        )}
      </p>
    </Frame>
  )
}

export function Menu({ prefs, change, launch }: Props) {
  const [page, setPage] = useState<Page>('menu')
  const [before, setBefore] = useState<Page>('menu')
  const [selected, select] = useState(0)
  const [save] = useState(resume)
  const [locked] = useState(newerSlot)
  const [echo, replay] = useState(-1)
  const t = localize(prefs.fa)
  const canPlay = !!save && save.step < targets.length
  const [canDownload, canOffer] = useState(false)
  useEffect(() => {
    if (native || window.DE_ASSETS) return
    const abort = new AbortController()
    fetch('./downloads/DEAD-EARTH.zip', { method: 'HEAD', signal: abort.signal })
      .then((r) => {
        canOffer(r.ok && !r.headers.get('content-type')?.includes('text/html'))
      })
      .catch(() => {})
    return () => abort.abort()
  }, [])
  const rows: Route[] = [
    ['new', 'Start', t('New game', 'بازی جدید')],
    ['chapters', 'Chapters', t('Chapter select', 'انتخاب فصل')],
    ['online', 'Online', t('ONLINE MULTIPLAYER', 'چندنفره آنلاین')],
    ['archive', 'Echo', t('Echo archive', 'آرشیو پژواک')],
    ['settings', 'Settings', t('Settings', 'تنظیمات')],
    ['credits', 'Credits', t('Credits', 'عوامل')],
    ['quit', 'Exit', t('Exit game', 'خروج از بازی')],
  ]
  if (canPlay) rows.unshift(['continue', 'Resume', t('Continue', 'ادامه')])
  useEffect(() => {
    if (echo === -1)
      sound.score(
        page === 'sleep' ? '' : page === 'online' ? 'Suspense' : 'Menu',
        page === 'sleep' ? '' : page === 'online' ? 'Static' : 'Coast',
      )
  }, [page, echo])
  const start = () => launch(fresh(), true)
  function go(to: Page) {
    if (to === 'new' && locked) {
      setPage('new')
      return
    }
    if (to === 'continue' && save) {
      launch(save, false)
      return
    }
    if (to === 'new' && !save) {
      start()
      return
    }
    setBefore(page)
    setPage(to)
  }
  function back() {
    if (echo >= 0) replay(-1)
    else if (page === 'new' || page === 'files' || page === 'dossier') setPage(before)
    else setPage('menu')
  }
  function exit() {
    if (native) {
      location.href = 'deadearth://exit'
      return
    }
    setPage('sleep')
    select(0)
  }
  useKeys((k) => {
    if (page === 'sleep') {
      back()
      return
    }
    if (k === 'Escape') {
      if (page === 'menu') go('quit')
      else back()
      return
    }
    if (page === 'quit' && k === 'Enter') exit()
    if (page === 'new' && k === 'Enter' && !locked) start()
    if (page !== 'menu') return
    if (['ArrowUp', 'ArrowDown', 'w', 's'].includes(k)) {
      if (document.activeElement instanceof HTMLElement) document.activeElement.blur()
      select((selected + (['ArrowUp', 'w'].includes(k) ? -1 : 1) + rows.length) % rows.length)
      hoverSound()
    } else if (k === 'Enter') {
      go(rows[selected][0])
      sound.fx('Confirm')
    } else if (k === '?' || k.toLowerCase() === 'h') go('controls')
  })
  if (page === 'sleep')
    return (
      <button className="sleep" onClick={back}>
        <Patch />
        <span className="micro">{t('Press any key or tap to return', 'برای بازگشت لمس کنید')}</span>
      </button>
    )
  return (
    <div className={'menu-root section-' + page}>
      <Weather still={prefs.reduced || page !== 'menu'} />
      {page === 'menu' && (
        <>
          <Header t={t} prefs={prefs} change={change} inspect={() => go('dossier')} />
          <main className={'title-screen' + (canPlay ? ' returning' : '')}>
            <div className="title-block">
              <h1 className="wordmark">
                <img src={asset('Art/DeadEarth.png')} draggable={false} alt="DEAD-EARTH" />
              </h1>
              <div className="chapter-caption">
                <span className="slashes" />
                <b>{t('Chapter 01', 'فصل اول')}</b>
                <i />
                {t('The Quiet Landing', 'فرود خاموش')}
              </div>
            </div>
            <nav aria-label={t('Main menu', 'منوی اصلی')}>
              {rows.map(([key, icon, name], i) => (
                <button
                  key={key}
                  className={'navline ' + (selected === i ? 'chosen' : '')}
                  onFocus={() => select(i)}
                  onMouseMove={() => {
                    if (selected !== i) {
                      select(i)
                      hoverSound()
                    }
                  }}
                  onClick={() => go(key)}
                >
                  <Mark name={icon} className="nav-icon" />
                  <span>{name}</span>
                  {key === 'online' && <LockKeyhole aria-hidden className="online-lock" />}
                  <ChevronsRight className="forward" strokeWidth={2.6} />
                </button>
              ))}
            </nav>
          </main>
          <footer className="menu-foot" dir="ltr">
            <div className="hints">
              <span className="keyhint">
                <kbd>
                  <ArrowUp />
                </kbd>
                <kbd>
                  <ArrowDown />
                </kbd>
                {t('Navigate', 'حرکت')}
              </span>
              <span className="keyhint">
                <kbd className="return">
                  <CornerDownLeft />
                </kbd>
                {t('Select', 'انتخاب')}
              </span>
              <button className="keyhint" onClick={() => go('controls')}>
                <kbd>H</kbd>
                <CircleHelp className="touch-help" />
                {t('Controls', 'کنترل')}
              </button>
            </div>
            <div className="foot-end">
              {canDownload && (
                <button className="keyhint" onClick={() => go('files')}>
                  <Download />
                  {t('Game files', 'فایل‌های بازی')}
                </button>
              )}
              <span className="status">
                <i />
                {t('Offline', 'آفلاین')}
              </span>
              <b>v0.2.0</b>
            </div>
          </footer>
        </>
      )}
      {page === 'online' && <Online t={t} back={back} />}
      {page === 'settings' && <SettingsView prefs={prefs} change={change} back={back} />}
      {page === 'chapters' && (
        <Chapters save={save} back={back} t={t} play={() => go(canPlay ? 'continue' : 'new')} />
      )}
      {page === 'archive' &&
        (echo < 0 ? (
          <Frame title={t('Echo archive', 'آرشیو پژواک')} back={back} t={t}>
            <Archive save={save} t={t} replay={replay} />
          </Frame>
        ) : (
          <Trace index={echo} t={t} cancel={back} />
        ))}
      {page === 'controls' && <Controls back={back} t={t} mobile={prefs.touch} />}
      {page === 'credits' && (
        <Credits
          t={t}
          back={back}
          inspect={() => go('dossier')}
          files={canDownload ? () => go('files') : undefined}
        />
      )}
      {page === 'dossier' && <Dossier t={t} back={back} prefs={prefs} />}
      {page === 'files' && <Files back={back} t={t} />}
      {page === 'new' && locked && (
        <Frame back={() => setPage('menu')} title={t('Newer save detected', 'نسخه ذخیره جدیدتر است')} t={t}>
          <p className="note">
            {t(
              'Open this campaign with the newer game version. No changes were made.',
              'بازی را با نسخه جدیدتر باز کنید. فایل ذخیره تغییر نکرد.',
            )}
          </p>
        </Frame>
      )}
      {page === 'new' && !locked && (
        <Confirm
          t={t}
          heading={t('New game?', 'بازی جدید؟')}
          detail={t(
            'Your current checkpoint, decisions and recovered signals will be replaced.',
            'ذخیره، تصمیم‌ها و سیگنال‌های بازی قبلی جایگزین می‌شوند.',
          )}
          accept={start}
          ok={t('Start over', 'از ابتدا')}
          back={back}
        />
      )}
      {page === 'quit' && (
        <Confirm
          t={t}
          heading={t('Exit game?', 'خروج از بازی؟')}
          detail={t(
            'End this session? Your saved progress will stay on this device.',
            'این جلسه را پایان می‌دهید؟ پیشرفت شما روی دستگاه حفظ می‌شود.',
          )}
          accept={exit}
          ok={t('Exit game', 'خروج از بازی')}
          back={back}
        />
      )}
    </div>
  )
}
