import { useEffect, useRef } from 'react'
import { art } from '../game/state'

export function Weather({ still }: { still: boolean }) {
  const canvas = useRef<HTMLCanvasElement>(null)
  useEffect(() => {
    const node = canvas.current!,
      ctx = node.getContext('2d')!
    if (still) {
      ctx.clearRect(0, 0, node.width, node.height)
      return
    }
    let w = 0,
      h = 0,
      raf = 0,
      last = 0
    const resize = () => {
      w = node.width = innerWidth
      h = node.height = innerHeight
    }
    resize()
    const drops = Array.from({ length: Math.floor(Math.min(190, w / 9)) }, () => ({
      x: Math.random(),
      y: Math.random(),
      k: 0.28 + Math.random(),
    }))
    const sparks = Array.from({ length: Math.min(103, Math.floor(w / 11)) }, () => ({
      x: Math.random(),
      y: 0.32 + Math.random() * 0.74,
      k: Math.random() ** 2,
      seed: Math.random() * 32,
    }))
    function draw(time: number) {
      raf = requestAnimationFrame(draw)
      if (time - last < 32) return
      const dt = Math.min(0.06, (time - last) / 1000)
      last = time
      ctx.clearRect(0, 0, w, h)
      ctx.lineCap = 'round'
      for (const d of drops) {
        d.y = (d.y + dt * d.k * 0.87) % 1
        d.x = (d.x + dt * d.k * 0.105) % 1
        const x = d.x * w,
          y = d.y * h
        ctx.beginPath()
        ctx.moveTo(x, y)
        ctx.lineTo(x + 2.7 * d.k, y + 15 * d.k)
        ctx.strokeStyle = `rgba(196,222,229,${d.k * 0.064})`
        ctx.lineWidth = d.k * 0.72
        ctx.stroke()
      }
      ctx.shadowColor = 'rgba(255,70,14,.92)'
      ctx.shadowBlur = 6
      for (const s of sparks) {
        const phase = time * 0.001 + s.seed
        s.y -= dt * (0.021 + 0.064 * s.k)
        s.x += dt * (Math.sin(phase) * 0.007 - 0.012 * s.k)
        if (s.y < 0.31 || s.x < 0) {
          s.y = 0.83 + Math.random() * 0.33
          s.x = Math.random()
        }
        const glow = (0.65 + 0.35 * Math.sin(phase * 2)) * Math.min(1, (s.y - 0.31) * 3) * (0.35 + 0.65 * s.k)
        ctx.strokeStyle = `rgba(255,${108 + s.k * 66},64,${glow})`
        ctx.lineWidth = 0.65 + s.k * 1.65
        const x = s.x * w,
          y = s.y * h
        ctx.beginPath()
        ctx.moveTo(x, y)
        ctx.lineTo(x + s.k * 2, y + s.k * 3.6)
        ctx.stroke()
      }
      ctx.shadowBlur = 0
    }
    raf = requestAnimationFrame(draw)
    window.addEventListener('resize', resize)
    return () => {
      cancelAnimationFrame(raf)
      window.removeEventListener('resize', resize)
    }
  }, [still])
  return (
    <div className="weather" aria-hidden="true">
      <img className="backdrop" src={art('Aftermath')} alt="" fetchPriority="high" draggable={false} />
      <div className="firelight" />
      <div className="vignette" />
      <canvas ref={canvas} />
    </div>
  )
}
