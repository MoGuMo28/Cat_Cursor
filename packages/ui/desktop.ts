import type { PlatformAdapter, Placement } from '../platform'
import type { Prefs } from '../settings'
import type { renderer } from '../engine'
import type { Trigger } from '../core/behavior'
import { Pointer } from '../interaction/follow'
import { ToyController } from '../interaction/yarn'
import { FrameClock } from '../renderer/clock'
import { replace } from '../renderer/artwork'
import { cues, type sound } from '../audio'

// The rig needs positive coordinates even for displays left of the primary screen.
const origin = 50000
export function desktopScene(
  stage: HTMLCanvasElement,
  p: Prefs,
  create: typeof renderer,
  platform: PlatformAdapter,
  play: ReturnType<typeof sound>
) {
  const draw = create(stage),
    clock = new FrameClock(),
    pointer = new Pointer()
  const toys = new ToyController(platform.display)
  let position: Placement | null = null,
    pending: Placement | null = null
  let last = 0
  return async (t: number) => {
    const input = await platform.input.sample(pending, toys.placement())
    pending = null
    const events: Trigger[] = []
    const dt = Math.min(80, t - last)
    last = t
    const target = toys.sample(input, dt / 1000, p.Paws, events)
    pointer.buttons(target.buttons, p.Paws, events)
    const { x, y } = pointer.follow(
      target,
      dt,
      p['Delay (ms)'],
      p['Max speed'],
      target.dragging || p['Use web motion']
    )
    const cap = p['FPS limit (0 = auto)']
    if (!clock.ready(t, cap, events.length > 0)) return
    const size = Math.round((256 * p.Size * input.dpi) / 100)
    const frame = draw.live({
      time: t,
      x: x + origin,
      y: y + origin,
      width: origin * 2,
      height: origin * 2,
      percent: size / 2.56,
      coat: p.coat,
      sit: p['Sit after (s)'],
      sleep: p['Sleep after (s)'],
      shake: p.Shake,
      events,
    })
    const state = frame.state
    replace(stage, p.coat, state, t)
    if (frame.hit && !target.dragging)
      toys.kick(
        { x: frame.hit.x - origin, y: frame.hit.y - origin },
        frame.yaw,
        frame.hit.side || 'left',
        p.Size * 0.0116
      )
    if (frame.step) play(cues[state] || 'Walk')
    if (frame.strike && cues[state]) play(cues[state])
    const left = frame.left - origin,
      top = frame.top - origin
    if (
      position?.x !== left ||
      position.y !== top ||
      position.size !== size ||
      position.dpi !== input.dpi
    )
      pending = position = { x: left, y: top, size, dpi: input.dpi }
    const opacity = String(p.Opacity / 100)
    if (stage.style.opacity !== opacity) stage.style.opacity = opacity
  }
}
