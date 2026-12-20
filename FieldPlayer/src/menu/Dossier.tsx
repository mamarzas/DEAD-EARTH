import { useEffect, useRef, useState } from 'react'
import * as T from 'three'
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js'
import { ArrowLeft, ChevronLeft, ChevronRight, Rotate3D, ScanFace, View } from 'lucide-react'
import { art, asset, type Settings, type TextFn } from '../game/state'
import { sound } from '../game/audio'

const cast = [
  [
    'Ajax',
    'آژاکس',
    'Field operative',
    'مأمور عملیات',
    'Recover the data core. Find the missing team. Decide which orders to follow.',
    'هسته داده را بازیابی کن، تیم گمشده را پیدا کن و خودت تصمیم بگیر به کدام دستور عمل کنی.',
  ],
  [
    'Shadow',
    'سایه',
    'Reconnaissance',
    'دیده‌بانی',
    'Scouts the treeline. His knowledge of enemy routes keeps the squad out of the open.',
    'دیده‌بان تیم است. شناخت او از مسیر دشمن، تیم را از میدان دید دور نگه می‌دارد.',
  ],
  [
    'Medix',
    'مدیکس',
    'Combat medic',
    'پزشک رزمی',
    'Manages the field kits. A rescue on the beach will cost him time, but earn his trust.',
    'مسئول کیت‌های درمانی است. نجات در ساحل برای او زمان می‌برد، اما اعتمادش را به دست می‌آورد.',
  ],
  [
    'Blaze',
    'بلیز',
    'Breaching specialist',
    'متخصص نفوذ',
    'Finds a way through locked doors. He knows how to isolate power to the holding cells.',
    'برای عبور از درهای قفل‌شده راهی پیدا می‌کند. می‌داند چگونه برق سلول‌ها را قطع کند.',
  ],
  [
    'Cypher',
    'سایفر',
    'Command officer',
    'افسر فرماندهی',
    'Coordinates the operation by radio. Not every transmission matches the mission log.',
    'از طریق رادیو عملیات را هماهنگ می‌کند. همه پیام‌ها با گزارش مأموریت همخوانی ندارند.',
  ],
  [
    'Eldraski',
    'دکتر الدراسکی',
    'Research scientist',
    'دانشمند پژوهشگر',
    'A witness to the containment tests. His testimony must be checked against the raw data.',
    'شاهد آزمایش‌های مهار است. شهادت او باید با داده‌های خام سنجیده شود.',
  ],
  [
    'Airman',
    'خلبان',
    'Flight crew',
    'خدمه پرواز',
    'Survived the crash. Last heard near the coastal relay.',
    'از سقوط جان سالم به در برده است. آخرین پیامش از رله ساحلی بود.',
  ],
  [
    'Sentry',
    'نگهبان',
    'Patrol rifleman',
    'تفنگدار گشت',
    'Watches open ground. Lose his line of sight and move quietly to break contact.',
    'زمین باز را زیر نظر دارد. از میدان دید او دور شو و بی‌صدا حرکت کن.',
  ],
  [
    'Warden',
    'زندانبان',
    'Heavy infantry',
    'پیاده‌نظام سنگین',
    'Assigned to the outpost and river crossings. He can take more hits than a sentry.',
    'محافظ پایگاه و گذرگاه رودخانه است. مقاومت او از نگهبان عادی بیشتر است.',
  ],
  [
    'Crow',
    'ژنرال کرو',
    'Military commander',
    'فرمانده نظامی',
    'The public face of the operation. His troops secure the island perimeter.',
    'چهره علنی عملیات است. نیروهایش از مرز جزیره محافظت می‌کنند.',
  ],
  [
    'Marlowe',
    'دکتر مارلو',
    'Project director',
    'مدیر پروژه',
    'Directs the research behind the island network. Absent from the official field briefing.',
    'مدیر پژوهش‌های شبکه جزیره است. در گزارش رسمی عملیات نامی از او نیست.',
  ],
]
const poses = [
  'Idle',
  'Walk',
  'Run',
  'Aim',
  'Reload',
  'Low',
  'Radio',
  'Look',
  'Jog',
  'Jump',
  'Land',
  'Fire',
  'Swap',
  'Stalk',
  'Use',
]
const faPoses = [
  'ایستادن',
  'راه رفتن',
  'دویدن',
  'هدف',
  'خشاب‌گذاری',
  'نشستن',
  'بی‌سیم',
  'نگاه',
  'دویدن آرام',
  'پرش',
  'فرود',
  'شلیک',
  'تعویض',
  'حرکت خمیده',
  'تعامل',
]

export function Dossier({ t, back, prefs }: { t: TextFn; back: () => void; prefs: Settings }) {
  const [index, set] = useState(0),
    [pose, changePose] = useState(0),
    [sheet, toggle] = useState(false),
    [face, zoom] = useState(false)
  const [name, fa, role, title, bio, translation] = cast[index]
  const canvas = useRef<HTMLCanvasElement>(null),
    state = useRef({ yaw: -0.5, drag: false, last: 0, pose: 0, face: false })
  state.current.pose = pose
  state.current.face = face
  function cycle(by: number) {
    set((i) => (i + by + cast.length) % cast.length)
    sound.fx('Select')
    state.current.yaw = -0.5
  }
  useEffect(() => {
    const key = (e: KeyboardEvent) => {
      if (e.key === 'ArrowLeft') cycle(-1)
      if (e.key === 'ArrowRight') cycle(1)
    }
    window.addEventListener('keydown', key)
    return () => window.removeEventListener('keydown', key)
  }, [])
  useEffect(() => {
    if (sheet) return
    const viewport = canvas.current!,
      loader = new GLTFLoader(),
      scene = new T.Scene(),
      cam = new T.PerspectiveCamera(24, 1, 0.1, 12)
    let stop = false,
      frame = 0,
      renderer: T.WebGLRenderer | undefined
    async function render() {
      const glb = await loader.loadAsync(asset(`Models/${name}.glb`))
      if (stop) return
      const model = glb.scene
      if (!['Eldraski', 'Airman', 'Crow', 'Marlowe'].includes(name)) {
        const gun = await loader.loadAsync(asset('Models/AR4.glb'))
        model.getObjectByName('Mount')!.add(gun.scene)
      }
      if (stop) return
      renderer = new T.WebGLRenderer({ canvas: viewport, alpha: true, antialias: true })
      renderer.setPixelRatio(Math.min(devicePixelRatio, 1.7))
      scene.add(model, new T.HemisphereLight(0xe0f1ff, 0xceba97, 1.5))
      for (const [color, lum, x, y, z] of [
        [0xf5f9ff, 2.1, -4, 3, 4],
        [0xff8a55, 3.9, 3, 2, -3],
        [0xccecff, 1.4, -1, 3, -4],
      ]) {
        const light = new T.DirectionalLight(color, lum)
        light.position.set(x, y, z)
        scene.add(light)
      }
      const mixer = new T.AnimationMixer(model),
        loop = glb.animations.map((clip) => mixer.clipAction(clip))
      let last = 0,
        at = -1
      function draw(time: number) {
        if (stop || !renderer) return
        frame = requestAnimationFrame(draw)
        if (time - last < 31) return
        const input = state.current,
          w = viewport.clientWidth,
          h = viewport.clientHeight,
          dt = Math.min(0.09, (time - last) / 1000)
        last = time
        if (at !== input.pose) {
          if (at >= 0) loop.find((a) => a.getClip().name === poses[at])!.fadeOut(0.22)
          at = input.pose
          loop
            .find((a) => a.getClip().name === poses[at])!
            .reset()
            .fadeIn(0.21)
            .play()
        }
        mixer.update(dt)
        model.rotation.y = input.yaw
        cam.aspect = w / h
        cam.position.set(0, input.face ? 1.62 : 0.97, input.face ? 1.7 : 5.5)
        cam.updateProjectionMatrix()
        if (
          viewport.width !== Math.floor(w * renderer.getPixelRatio()) ||
          viewport.height !== Math.floor(h * renderer.getPixelRatio())
        )
          renderer.setSize(w, h, false)
        renderer.render(scene, cam)
      }
      frame = requestAnimationFrame(draw)
    }
    void render().catch(() => {
      if (!stop) toggle(true)
    })
    return () => {
      stop = true
      cancelAnimationFrame(frame)
      scene.traverse((o) => {
        if (o instanceof T.Mesh) {
          o.geometry.dispose()
          o.material.dispose()
        }
      })
      renderer?.dispose()
    }
  }, [name, sheet])
  return (
    <section className="dossier enter">
      <div className="bio">
        <button className="back micro" onClick={back}>
          <ArrowLeft size={16} />
          {t('Back', 'بازگشت')}
        </button>
        <div className="kicker">
          {t('Personnel', 'پرونده افراد')} / {String(index + 1).padStart(2, '0')}
        </div>
        <h2 className="heading">{t(name, fa)}</h2>
        <h3>{t(role, title)}</h3>
        <p className="note">{t(bio, translation)}</p>
        <button className="ghost" onClick={() => toggle(!sheet)}>
          <View />
          {sheet ? t('View 3D model', 'نمایش مدل سه‌بعدی') : t('Reference sheet', 'برگه مرجع')}
        </button>
        <div className="cycle" dir="ltr">
          <button title={t('Previous', 'قبلی')} onClick={() => cycle(-1)}>
            <ChevronLeft />
          </button>
          <div>
            <img src={asset(`Art/Portraits/${name}.png`)} alt="" />
            {index + 1} / {cast.length}
          </div>
          <button title={t('Next', 'بعدی')} onClick={() => cycle(1)}>
            <ChevronRight />
          </button>
        </div>
      </div>
      <div className="model-stage">
        {sheet ? (
          <img src={art(`Dossiers/${name}`)} className="sheet" alt={t('Turnaround', 'نمای اطراف')} />
        ) : (
          <>
            <canvas
              ref={canvas}
              aria-label={name}
              onPointerDown={(e) => {
                e.currentTarget.setPointerCapture(e.pointerId)
                state.current.drag = true
                state.current.last = e.clientX
              }}
              onPointerMove={(e) => {
                const s = state.current
                if (s.drag) {
                  s.yaw += (e.clientX - s.last) * 0.013
                  s.last = e.clientX
                }
              }}
              onLostPointerCapture={() => (state.current.drag = false)}
            />
            <div className="model-tools">
              <span className="micro">
                <Rotate3D />
                {t('Drag to rotate', 'برای چرخش بکشید')}
              </span>
              <button onClick={() => zoom(!face)} title={t('Zoom', 'بزرگنمایی')} aria-pressed={face}>
                <ScanFace />
              </button>
              <select
                value={pose}
                aria-label={t('Animation', 'حرکت')}
                onChange={(e) => changePose(+e.target.value)}
              >
                {(prefs.fa ? faPoses : poses).map((v, i) => (
                  <option key={i} value={i}>
                    {v}
                  </option>
                ))}
              </select>
            </div>
          </>
        )}
      </div>
    </section>
  )
}
