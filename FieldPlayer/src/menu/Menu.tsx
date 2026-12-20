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
  ChevronRight,
} from 'lucide-react'
import { Mark, type Glyph } from './Mark'
import { Online } from '../online/Online'
import {
  asset,
  fresh,
  localize,
  missions,
  native,
  newerSlot,
  resume,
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
  | 'phone'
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
type InstallPromptEvent = Event & {
  prompt: () => Promise<void>
  userChoice: Promise<{ outcome: 'accepted' | 'dismissed'; platform: string }>
}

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
  const chapters = [
    { en: 'The Quiet Landing', fa: 'فرود خاموش', art: 'AjaxField', arcEn: 'A storm, a broken radio, and a mission that does not match the evidence.', arcFa: 'طوفان، رادیویی شکسته و مأموریتی که با شواهد هم‌خوان نیست.' },
    { en: 'The Fog Line', fa: 'خط مه', art: 'CoastToForest', arcEn: 'The scattered squad regroups. A silent convoy and an old relay certificate make Shadow’s story harder to trust.', arcFa: 'گروه پراکنده دوباره متحد می‌شود. کاروانی خاموش و گواهی قدیمی رله، اعتماد به روایت سایه را دشوارتر می‌کند.' },
    { en: 'Black Site', fa: 'پایگاه سیاه', art: 'Blacksite', arcEn: 'Inside the archive, the team learns Dead Earth is a network built to make entire regions uninhabitable—and to disguise the cause.', arcFa: 'تیم در آرشیو می‌فهمد Dead Earth شبکه‌ای برای غیرقابل‌سکونت‌کردن مناطق و پنهان‌کردن علت آن است.' },
    { en: 'Broken Command', fa: 'فرمان شکسته', art: 'CypherRadio', arcEn: 'A forged command fractures the chain of trust. Shadow must answer for the route she exposed, while Crow and Marlowe close in.', arcFa: 'فرمان جعلی زنجیره اعتماد را می‌شکند. سایه باید درباره مسیری که افشا کرده پاسخ دهد؛ کرو و مارلو نزدیک می‌شوند.' },
    { en: 'Last Signal', fa: 'آخرین سیگنال', art: 'DispersalCore', arcEn: 'At the dispersal core, Ajax chooses what survives: the truth, the people, or the chance to escape.', arcFa: 'آژاکس در هسته انتشار تصمیم می‌گیرد چه چیزی باقی بماند: حقیقت، جان آدم‌ها یا فرصت فرار.' },
  ]
  const [idx, set] = useState(0)
  const [missionIndex, setMissionIndex] = useState(0)
  const chapterMissions = missions.filter((m) => m.chapter === idx + 1)
  const selectedMission = chapterMissions[Math.min(missionIndex, Math.max(0, chapterMissions.length - 1))]
  const finale = idx === 4
  const brief: [string, string][][] = [
    [
      ['Ajax wakes among the wreckage at Red Bay. Recover a radio, medical supplies and a route through the patrols.', 'آژاکس میان لاشه‌های خلیج سرخ به هوش می‌آید؛ رادیو و تجهیزات درمان را پیدا کن و از گشت‌ها بگذر.'],
      ['A signal leads to a captive scientist. The recovered transmission contradicts Cypher’s official mission brief.', 'سیگنال به دانشمندی اسیر می‌رسد؛ پیام بازیابی‌شده با گزارش رسمی سایفر تناقض دارد.'],
      ['The island begins an automated purge. Escort Eldraski through the caves to the river extraction point.', 'پاکسازی خودکار جزیره آغاز می‌شود؛ الدراسکی را از غارها تا نقطه خروج کنار رودخانه همراهی کن.'],
    ],
    [
      ['The scattered team rallies on the ridge. Shadow’s patrol report contains its first unexplained gap.', 'گروه پراکنده در خط‌الرأس جمع می‌شود؛ گزارش گشت سایه نخستین تناقض بی‌پاسخ را دارد.'],
      ['A supply convoy carries dispersal hardware and a prisoner. Divert it quietly or force a way through.', 'کاروان تجهیزات انتشار و یک اسیر را حمل می‌کند؛ بی‌صدا منحرفش کن یا با درگیری متوقفش کن.'],
      ['Infiltrate the repeater and copy command traffic. A certificate tied to Shadow appears in the logs.', 'به تکرارگر نفوذ کن و ارتباطات فرماندهی را بردار؛ گواهی‌ای به نام سایه در گزارش‌ها پیدا می‌شود.'],
    ],
    [
      ['Choose a service tunnel, high route or guarded gate. Each approach changes the alarm and supplies.', 'از تونل خدمات، مسیر مرتفع یا دروازه نگهبانی‌شده وارد شو؛ هر راه هشدار و منابع را تغییر می‌دهد.'],
      ['Pair physical ledgers with Echo Traces. Eldraski admits the network was repurposed by Marlowe.', 'دفترهای فیزیکی را با پژواک‌ها تطبیق بده؛ الدراسکی اعتراف می‌کند مارلو شبکه را به ابزار دیگری بدل کرده است.'],
      ['Keep the scientist alive through Crow’s recovery assault. Earned trust reveals more of the shutdown key.', 'در یورش نیروهای کرو از دانشمند محافظت کن؛ اعتماد به‌دست‌آمده بخش بیشتری از کلید توقف را آشکار می‌کند.'],
    ],
    [
      ['A signed order demands the archive’s destruction. Cross-check Cypher’s live voice, key log and Echo Trace.', 'فرمانی امضاشده نابودی آرشیو را می‌خواهد؛ صدای زنده سایفر، گزارش کلید و پژواک را مقایسه کن.'],
      ['Follow the hidden transmitter. Shadow confesses she traded a route to save hostages—and the enemy went further.', 'فرستنده پنهان را دنبال کن؛ سایه می‌گوید برای نجات گروگان‌ها مسیر را داده، اما دشمن از آن فراتر رفته است.'],
      ['Confront Crow at the coastal fortress while Marlowe retreats to the core. Cut the command chain.', 'در دژ ساحلی با کرو روبه‌رو شو؛ مارلو به هسته می‌گریزد. زنجیره فرماندهی را قطع کن.'],
    ],
    [
      ['Descend into the dispersal core. Use verified signals to open the pressure doors as purge warnings intensify.', 'به هسته انتشار فرود برو؛ با سیگنال‌های تأییدشده دریچه‌ها را باز کن و هشدارهای پاکسازی را تاب بیاور.'],
      ['Encrypt the archive and choose an uplink while the squad prepares an extraction route.', 'آرشیو را رمزگذاری و مسیر ارسال را انتخاب کن؛ هم‌زمان گروه راه خروج را آماده می‌کند.'],
      ['Decide between public truth, a final sacrifice that destroys the core, or escape with an uncertain future.', 'میان افشای حقیقت، فداکاری برای نابودی هسته یا فرار با آینده‌ای نامعلوم تصمیم بگیر.'],
    ],
  ]
  return (
    <Frame t={t} title={t('Campaign archive', 'آرشیو عملیات')} back={back}>
      <div className="chapters campaign-archive">
        <div className="chapter-list" role="tablist" aria-label={t('Campaign chapters', 'فصل‌های کمپین')}>
          {chapters.map((chapter, i) => (
            <button
              key={chapter.en}
              role="tab"
              aria-selected={idx === i}
              className={idx === i ? 'picked' : ''}
              onClick={() => { set(i); setMissionIndex(0) }}
            >
              <span className="mono">0{i + 1}</span>
              {t(chapter.en, chapter.fa)}
              {i === 0 && save?.step ? <Check aria-label={t('Played', 'بازی شده')} /> : <ChevronRight />}
            </button>
          ))}
          <p className="chapter-availability">
            <Radio size={15} />
            {t('15 missions · five-chapter story', '۱۵ مأموریت · داستان پنج‌فصلی')}
          </p>
        </div>
        <div className="chapter-detail enter" key={idx} role="tabpanel">
          <img src={asset(`Art/Campaign/${chapters[idx].art}.jpg`)} alt={t(`${chapters[idx].en} campaign key art`, `تصویر فصل ${idx + 1}`)} />
          <p className="kicker">{t(`Chapter 0${idx + 1} / Campaign dossier`, `فصل ۰${idx + 1} / پرونده کمپین`)}</p>
          <p className="campaign-arc">{t(chapters[idx].arcEn, chapters[idx].arcFa)}</p>
          <div className="mission-archive-list" role="tablist" aria-label={t('Missions in chapter', 'مأموریت‌های فصل')}>
            {chapterMissions.map((mission, i) => (
              <button
                key={mission.id}
                className={'mission-line ' + (missionIndex === i ? 'active' : '')}
                role="tab"
                aria-selected={missionIndex === i}
                onClick={() => setMissionIndex(i)}
              >
                <span className="mono" dir="ltr">{mission.id}</span>
                <span>{t(mission.en, mission.fa)}</span>
                {idx === 0 && save && mission.chapter === 1 && save.step >= (i === 0 ? 4 : i === 1 ? 9 : 13) && <Check />}
              </button>
            ))}
          </div>
          {selectedMission && <div className="mission-brief enter" key={selectedMission.id}>
            <span className="micro">{t(selectedMission.location, selectedMission.location)}</span>
            <p>{t(...brief[idx][missionIndex])}</p>
          </div>}
          {finale && <div className="finale-brief">
            <p className="kicker">{t('Three authored outcomes', 'سه پیامد داستانی')}</p>
            <p><b>{t('Truth protocol', 'پروتکل حقیقت')}</b> — {t('Transmit the verified archive and stop the network remotely.', 'آرشیو تأییدشده را منتشر کن و شبکه را از راه دور متوقف کن.')}</p>
            <p><b>{t('Sacrifice protocol', 'پروتکل فداکاری')}</b> — {t('If Eldraski is alive and the squad still trusts Ajax, destroy the core from inside.', 'اگر الدراسکی زنده باشد و گروه هنوز به آژاکس اعتماد کند، هسته را از داخل نابود کن.')}</p>
            <p><b>{t('Escape protocol', 'پروتکل فرار')}</b> — {t('Leave with the survivors; the fate of the island and the project remains uncertain.', 'با بازماندگان خارج شو؛ سرنوشت جزیره و پروژه نامعلوم می‌ماند.')}</p>
          </div>}
          <div className="chapter-action-row">
            {idx === 0 ? <button className="solid" onClick={play}>
              <Play fill="currentColor" />
              {save && save.step < 13 ? t('Continue chapter 01', 'ادامه فصل اول') : save ? t('Replay chapter 01', 'تکرار فصل اول') : t('Play chapter 01', 'شروع فصل اول')}
            </button> : <p className="note">
              <LockKeyhole size={15} className="inline me-2" />
              {t('Story dossier is complete. Chapters 02–05 are not playable in this build yet.', 'پرونده داستانی کامل است؛ فصل‌های ۰۲ تا ۰۵ هنوز در این نسخه قابل‌بازی نیستند.')}
            </p>}
          </div>
        </div>
      </div>
    </Frame>
  )
}

function PhoneTest({
  t,
  back,
  canInstall,
  install,
}: {
  t: TextFn
  back: () => void
  canInstall: boolean
  install: () => void
}) {
  return (
    <Frame title={t('Test on your phone', 'آزمایش روی گوشی')} eyebrow="FIELD TEST / PWA" back={back} t={t}>
      <p className="note">{t(
        'Use the current secure Arena preview link on your phone. The Android package cannot be built in this sandbox because Android SDK/JDK tools are not installed.',
        'لینک امن پیش‌نمایش فعلی Arena را با گوشی باز کنید. در این محیط ابزارهای Android SDK و JDK نصب نیستند و APK ساخته نمی‌شود.',
      )}</p>
      <ol className="phone-steps">
        <li>{t('Open the preview in Chrome on Android or Safari on iPhone while online.', 'پیش‌نمایش را هنگام اتصال اینترنت در Chrome اندروید یا Safari آیفون باز کنید.')}</li>
        <li>{t('Android: browser menu → Install app / Add to Home screen. iPhone: Share → Add to Home Screen.', 'اندروید: منوی مرورگر ← نصب برنامه / افزودن به صفحه اصلی. آیفون: اشتراک‌گذاری ← افزودن به صفحه اصلی.')}</li>
        <li>{t('Launch once and let the 3D field finish loading. Assets are cached as they are used; no 35 MB bulk download occurs at install.', 'یک‌بار اجرا کنید و صبر کنید محیط سه‌بعدی کامل بارگذاری شود. دارایی‌ها هنگام استفاده ذخیره می‌شوند و هنگام نصب یک‌جا دانلود نمی‌شوند.')}</li>
        <li>{t('Reopen the home-screen icon and try airplane mode. Only content already loaded on this device is available offline.', 'برنامه را از آیکون صفحه اصلی دوباره باز کنید و حالت پرواز را امتحان کنید. در حالت آفلاین فقط محتوایی که قبلاً روی همین دستگاه بارگذاری شده در دسترس است.')}</li>
      </ol>
      <p className="phone-boundary">{t('Playable now: Chapter 01. Chapters 02–05 are campaign story dossiers, not playable missions yet.', 'در حال حاضر فصل اول قابل‌بازی است؛ فصل‌های ۰۲ تا ۰۵ پروندهٔ داستانی‌اند و هنوز مأموریت قابل‌بازی نیستند.')}</p>
      {canInstall && <button className="solid mt-6" onClick={install}><Smartphone />{t('Install on this device', 'نصب روی این دستگاه')}</button>}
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
  const [installEvent, setInstallEvent] = useState<InstallPromptEvent | null>(null)
  const t = localize(prefs.fa)
  const canPlay = !!save && save.step < targets.length
  const [canDownload, canOffer] = useState(false)
  useEffect(() => {
    const capture = (event: Event) => {
      event.preventDefault()
      setInstallEvent(event as InstallPromptEvent)
    }
    window.addEventListener('beforeinstallprompt', capture)
    return () => window.removeEventListener('beforeinstallprompt', capture)
  }, [])
  async function install() {
    if (!installEvent) return
    await installEvent.prompt()
    await installEvent.userChoice
    setInstallEvent(null)
  }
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
              <button className="keyhint" onClick={() => go('phone')}>
                <Smartphone />
                {t('Phone test', 'آزمون با گوشی')}
              </button>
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
      {page === 'phone' && <PhoneTest t={t} back={() => setPage('menu')} canInstall={!!installEvent} install={install} />}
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
