import type { renderer as createRenderer } from '../engine'
import type { Prefs } from '../settings'
import type { PlatformAdapter, Placement } from '../platform'
import type { sound as createSound } from '../audio'
import { ToyController } from '../interaction/yarn'
import { replace } from '../renderer/artwork'
import { FrameClock, restFrameLimit } from '../renderer/clock'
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
  if (mode !== 'mobile' && mode !== 'pet') return
  const desktop = mode === 'pet'
  const sprite = document.createElement('canvas')
  sprite.width = sprite.height = 512
  const draw = renderer(sprite),
    ctx = stage.getContext('2d')!
  const clock = new FrameClock()
  let quietSince = 0,
    sent: Placement | null = null,
    state = ''
  let last = 0,
    buttons = 0,
    pos: Placement | null = null,
    scale = 1,
    next = 0,
    tx = 130,
    ty = 160,
    x: number | undefined,
    y: number | undefined
  let center = [130, 130],
    touch: { id: number; a: number; b: number; kind: string; cancelled?: boolean } | null = null,
    queue: Trigger[] = [],
    ball = { x: 60, y: 80, a: 0 }
  const moveBall = (a: number, b: number) => {
    ball.a += (a - ball.x) / 16
    ball.x = a
    ball.y = b
  }
  const toys = new ToyController(platform.display)
  if (!desktop) {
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
  }
  return async function tick(t: number) {
    const fps = p['FPS limit (0 = auto)']
    if (!desktop && fps && last && t - last < 1000 / fps - 1) return
    const dt = Math.min(80, t - last)
    last = t
    const offset = desktop ? 50000 : 0
    let w = desktop ? 100000 : stage.clientWidth,
      h = desktop ? 100000 : stage.clientHeight
    if (!w || !h) return
    let draggingBall = false
    if (desktop) {
      const sample = await platform.input.sample(pos !== sent ? pos : null, toys.placement())
      sent = pos
      const { x: mx, y: my, buttons: b, dragging } = toys.sample(sample, dt / 1000, p.Paws, queue)
      draggingBall = dragging
      if (mx + offset !== tx || my + offset !== ty || buttons !== b || queue.length) quietSince = t
      scale = sample.dpi
      tx = mx + offset
      ty = my + offset
      if ((b ^ buttons) & 4) queue.push(b & 4 ? 'grab' : 'drop')
      if (p.Paws && (b & 3) !== (buttons & 3) && b & 3)
        queue.push((['left', 'left', 'right', 'both'] as const)[b & 3])
      buttons = b
    } else {
      if (!touch && t > next) {
        tx = 50 + Math.random() * Math.max(1, w - 100)
        ty = 75 + Math.random() * Math.max(1, h - 125)
        next = t + 2200 + Math.random() * 8200
      }
      if (stage.width !== w * 2 || stage.height !== h * 2) {
        stage.width = w * 2
        stage.height = h * 2
      }
    }
    x ??= tx
    y ??= ty
    const dist = Math.hypot(tx - x, ty - y)
    const k =
      draggingBall || p['Use web motion'] || touch?.kind === 'drag'
        ? 1
        : Math.min(
            1,
            dt / Math.max(1, p['Delay (ms)']),
            (p['Max speed'] * dt) / 1000 / Math.max(0.01, dist)
          )
    x += dist < 1 ? tx - x : (tx - x) * k
    y += dist < 1 ? ty - y : (ty - y) * k
    const size = Math.round((256 * p.Size * scale) / 100)
    if (desktop) {
      const limit = t - quietSince > 1800 && dist < 1 ? restFrameLimit(state, fps) : fps
      if (!clock.ready(t, limit, queue.length > 0)) return
    }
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
    state = frame.state
    replace(sprite, p.coat, frame.state, t)
    queue = []
    if (desktop && frame.hit && !draggingBall) {
      toys.kick(
        { x: frame.hit.x - offset, y: frame.hit.y - offset },
        frame.yaw,
        frame.hit.side || 'left',
        p.Size * 0.0116
      )
    }
    if (frame.step) sound(cues[frame.state] || 'Walk')
    if (frame.strike && frame.hit) sound(cues[frame.state])
    ctx.clearRect(0, 0, stage.width, stage.height)
    if (desktop) {
      if (pos?.x !== frame.left - offset || pos?.y !== frame.top - offset || size !== pos?.size)
        pos = { x: frame.left - offset, y: frame.top - offset, size }
      ctx.globalAlpha = p.Opacity / 100
      ctx.drawImage(sprite, 0, 0, 512, 512)
    } else {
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
}
