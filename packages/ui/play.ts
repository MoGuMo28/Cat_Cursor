import type { renderer as createRenderer } from '../engine'
import type { Prefs } from '../settings'
import type { PlatformAdapter } from '../platform'
import { desktopScene } from './desktop'
import type { sound as createSound } from '../audio'
import { Pointer } from '../interaction/follow'
import { replace } from '../renderer/artwork'

import type { Trigger } from '../core/behavior'
import { cues } from '../audio'
export function game(
  mode: string,
  stage: HTMLCanvasElement,
  p: Prefs,
  renderer: typeof createRenderer,
  platform: PlatformAdapter,
  sound: ReturnType<typeof createSound>,
  resume: () => void
) {
  if (mode === 'pet') return desktopScene(stage, p, renderer, platform, sound)
  if (mode !== 'mobile') return
  const sprite = document.createElement('canvas')
  sprite.width = sprite.height = 512
  const draw = renderer(sprite),
    ctx = stage.getContext('2d')!
  const pointer = new Pointer()
  let last = 0,
    next = 0,
    tx = 130,
    ty = 160
  let center = [130, 130],
    touch: { id: number; a: number; b: number; kind: string; cancelled?: boolean } | null = null,
    queue: Trigger[] = [],
    ball = { x: 60, y: 80, a: 0 }
  const moveBall = (a: number, b: number) => {
    ball.a += (a - ball.x) / 16
    ball.x = a
    ball.y = b
  }

  stage.onpointerdown = (e) => {
    if (touch) return
    resume()
    const a = e.offsetX,
      b = e.offsetY
    const kind =
      p['Yarn ball'] && Math.hypot(a - ball.x, b - ball.y) < 27
        ? 'ball'
        : Math.hypot(a - center[0], b - center[1]) < 68
          ? 'pet'
          : 'chase'
    touch = { id: e.pointerId, a, b, kind }
    stage.setPointerCapture(e.pointerId)
    if (kind === 'chase') {
      tx = a
      ty = b
    }
  }
  stage.onpointermove = (e) => {
    if (e.pointerId !== touch?.id) return
    const a = e.offsetX,
      b = e.offsetY
    if (touch.kind === 'ball') moveBall(a, b)
    if (touch.kind === 'pet' && Math.hypot(a - touch.a, b - touch.b) > 7) {
      touch.kind = 'drag'
      queue.push('grab')
    }
    if (touch.kind !== 'pet') {
      tx = a
      ty = b
    }
  }
  stage.onlostpointercapture = (e) => {
    if (e.pointerId !== touch?.id) return
    if (touch.kind === 'drag') queue.push('drop')
    if (touch.kind === 'pet' && p.Paws && !touch.cancelled) queue.push('left')
    touch = null
    next = performance.now() + 1500
  }
  stage.onpointercancel = () => {
    if (touch) touch.cancelled = true
  }
  return async function tick(t: number) {
    const fps = p['FPS limit (0 = auto)']
    if (fps && last && t - last < 1000 / fps - 1) return
    const dt = Math.min(80, t - last)
    last = t
    const w = stage.clientWidth,
      h = stage.clientHeight
    if (!w || !h) return
    if (!touch && t > next) {
      tx = 50 + Math.random() * Math.max(1, w - 100)
      ty = 75 + Math.random() * Math.max(1, h - 125)
      next = t + 2200 + Math.random() * 8200
    }
    if (stage.width !== w * 2 || stage.height !== h * 2) {
      stage.width = w * 2
      stage.height = h * 2
    }
    const { x, y } = pointer.follow(
      { x: tx, y: ty },
      dt,
      p['Delay (ms)'],
      p['Max speed'],
      p['Use web motion'] || touch?.kind === 'drag'
    )
    const size = Math.round((256 * p.Size) / 100)
    const frame = draw.live({
      time: t,
      x,
      y,
      width: w,
      height: h,
      percent: size / 2.56,
      coat: p.coat,
      sit: p['Sit after (s)'],
      sleep: p['Sleep after (s)'],
      shake: p.Shake,
      events: queue,
    })
    replace(sprite, p.coat, frame.state, t)
    queue = []
    if (frame.step) sound(cues[frame.state] || 'Walk')
    if (frame.strike && frame.hit) sound(cues[frame.state])
    ctx.clearRect(0, 0, stage.width, stage.height)
    center = [frame.left + size / 2, frame.top + size * 0.37]
    ctx.save()
    ctx.scale(2, 2)
    if (p['Yarn ball']) {
      ctx.save()
      ctx.translate(ball.x, ball.y)
      ctx.rotate(ball.a)
      ctx.beginPath()
      ctx.arc(0, 0, 17, 0, 2 * Math.PI)
      ctx.fillStyle = '#eeaf30'
      ctx.fill()
      ctx.clip()
      ctx.strokeStyle = '#bb7316'
      ctx.lineWidth = 1.8
      for (let i = -3; i <= 3; i++) {
        ctx.beginPath()
        ctx.arc(-18, 0, 20 + 4 * i, 0, 7)
        ctx.stroke()
      }
      ctx.restore()
    }
    ctx.globalAlpha = p.Opacity / 100
    ctx.drawImage(sprite, frame.left, frame.top, size, size)
    ctx.restore()
  }
}
