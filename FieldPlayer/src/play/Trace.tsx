import { useEffect, useState } from 'react'
import { ArrowLeft, AudioLines, ChevronLeft, ChevronRight, Headphones, Radio, ScanLine } from 'lucide-react'
import { sound } from '../game/audio'
import { clamp, traceNames, type TextFn } from '../game/state'

export function Trace({
  index,
  t,
  cancel,
  complete,
}: {
  index: number
  t: TextFn
  cancel: () => void
  complete?: () => void
}) {
  const [value, set] = useState(index ? 73 : 24)
  const [ready, lock] = useState(!complete)
  const target = index ? 37 : 66
  const delta = Math.abs(target - value)
  const stable = delta <= 3
  const fragment = index ? 'dlg.trace.01' : 'tape'
  useEffect(() => {
    sound.fx('Scanner')
    sound.score('Echo', 'Static')
    return () => sound.speak()
  }, [])
  useEffect(() => {
    if (!ready && stable) {
      const timer = setTimeout(() => {
        lock(true)
        sound.fx('Found')
      }, 700)
      return () => clearTimeout(timer)
    }
  }, [stable, ready])
  useEffect(() => {
    if (ready) sound.speak(fragment)
  }, [ready, fragment])
  function tune(n: number) {
    if (n % 3 === 0) sound.fx('Select', 0.28, 0, 1.5 - delta / 100)
    set(clamp(n, 0, 100))
  }
  return (
    <section className="trace enter">
      <div className="trace-core">
        <button onClick={cancel} className="back micro">
          <ArrowLeft size={18} />
          {t('Back', 'بازگشت')}
        </button>
        <div className="kicker flex items-center gap-3">
          <ScanLine />
          {t('Echo trace', 'پژواک')} / 0{index + 1}
        </div>
        <h2 className="heading">
          {ready ? t(traceNames[index][0], traceNames[index][1]) : t('Tune signal', 'تنظیم سیگنال')}
        </h2>
        <div className={'readout ' + (stable || ready ? 'stable' : '')} dir="ltr">
          <p>
            <Radio size={16} />
            {(88 + (ready ? target : value) * 0.2).toFixed(1)} MHz
          </p>
          <p>
            {ready
              ? 'REC  /  ' + (index ? '04:21:13' : '04:17:06')
              : `${Math.round(100 - (stable ? 0 : delta))}%`}
          </p>
        </div>
        <div className={'wave ' + (stable || ready ? 'stable' : '')} dir="ltr">
          {Array.from({ length: 95 }, (_, i) => {
            const a = i * 0.76,
              k = ready ? 0 : delta / 48
            return (
              <i
                key={i}
                style={{
                  height: `${5 + Math.abs(Math.sin(a + k * 0.7) * Math.cos(0.155 * a + k) + Math.cos(a * 2.2 + k) * 0.25) * 64}%`,
                  animationDelay: `-${Math.sin(a) * 1.5}s`,
                }}
              />
            )
          })}
        </div>
        {!ready ? (
          <>
            <div dir="ltr" className="tuner">
              <button onClick={() => tune(value - 2)} aria-label={t('Lower frequency', 'کاهش فرکانس')}>
                <ChevronLeft />
              </button>
              <input
                aria-label={t('Frequency', 'فرکانس')}
                type="range"
                value={value}
                onChange={(e) => tune(+e.target.value)}
              />
              <button aria-label={t('Raise frequency', 'افزایش فرکانس')} onClick={() => tune(value + 2)}>
                <ChevronRight />
              </button>
            </div>
            <p className="note">
              {stable
                ? t('Signal locked. Reconstructing…', 'سیگنال دریافت شد. بازسازی پیام…')
                : t(
                    'Match the frequency stamped on the receiver. Hold the signal at 100%.',
                    'فرکانس را با عدد روی گیرنده هماهنگ کنید و سیگنال را روی ۱۰۰٪ نگه دارید.',
                  )}
            </p>
            <span className="receiver mono" dir="ltr">
              RX / {(88 + target * 0.2).toFixed(1)} MHz
            </span>
          </>
        ) : (
          <div className="enter">
            <div className="evidence">
              <p className="micro">{t('Field log', 'دفتر عملیات')}</p>
              <p>
                {index
                  ? t(
                      'The coastal grid is marked as a defensive perimeter.',
                      'شبکه ساحلی به عنوان محیط دفاعی ثبت شده است.',
                    )
                  : t(
                      'Cypher ordered our beacon dark. The crash was logged at 04:19.',
                      'سایفر دستور خاموشی فرستنده را داد. زمان سقوط ۰۴:۱۹ ثبت شد.',
                    )}
              </p>
            </div>
            <div className="evidence">
              <p className="micro">{t('Recovered audio', 'صدای بازیابی شده')}</p>
              <p>
                {index
                  ? t(
                      'Containment test seven. The coastal grid is not a weapon perimeter. It is a dispersal boundary.',
                      'آزمایش مهار هفت. شبکه ساحلی محدوده سلاح نیست. این یک مرز انتشار است.',
                    )
                  : t(
                      'Beacon acquired. Mark the crash site. Send both patrols to the relay.',
                      'فرستنده پیدا شد. محل سقوط را علامت بزنید. هر دو گشت را به رله بفرستید.',
                    )}
              </p>
            </div>
            <p className="note">
              {index
                ? t(
                    'The test zone reaches the river. Follow the service trail to the cave.',
                    'محدوده آزمایش تا رودخانه است. مسیر خدمات را به سمت غار دنبال کن.',
                  )
                : t(
                    'The patrols were dispatched two minutes before impact. Who sent the signal?',
                    'گشت‌ها دو دقیقه پیش از سقوط اعزام شدند. چه کسی پیام را فرستاد؟',
                  )}
            </p>
            <div className="flex flex-wrap gap-3">
              <button className="solid" onClick={complete ?? cancel}>
                <AudioLines />
                {complete ? t('Log evidence', 'ثبت مدرک') : t('Return', 'بازگشت')}
              </button>
              <button className="ghost" onClick={() => sound.speak(fragment)}>
                <Headphones />
                {t('Replay', 'پخش مجدد')}
              </button>
            </div>
          </div>
        )}
      </div>
    </section>
  )
}
