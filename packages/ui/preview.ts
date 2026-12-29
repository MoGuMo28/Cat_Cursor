import { FrameClock, restFrameLimit } from '../renderer/clock'
import { renderer, duration } from '../engine'

import { replace } from '../renderer/artwork'
import { cues, type sound } from '../audio'
import type { Prefs } from '../settings'
export function previewScene(
  stage: HTMLCanvasElement,
  mode: string,
  prefs: Prefs,
  play: ReturnType<typeof sound>
) {
  const render = renderer(stage)
  const clock = new FrameClock()
  let lastSound = ''
  return (t: number, selected: string, start: number, yaw: number) => {
    const clip = mode === 'menu' ? 'idle' : selected
    const elapsed = Math.max(0, t - start)
    const cycle = Math.floor(elapsed / duration(clip))
    const key = clip + ':' + cycle + ':' + start
    if (key !== lastSound && cues[clip]) play(cues[clip])
    lastSound = key
    const cap = prefs['FPS limit (0 = auto)']
    const limit =
      mode === 'menu'
        ? 10
        : mode === 'float'
          ? 30
          : !document.hasFocus() && mode === 'desktop'
            ? restFrameLimit(clip, cap)
            : cap
    if (clock.ready(t, limit)) {
      render.preview(elapsed, prefs.coat, clip, yaw)
      replace(stage, prefs.coat, clip, elapsed)
    }
  }
}
