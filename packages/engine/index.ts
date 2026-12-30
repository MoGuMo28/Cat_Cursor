import createRenderer from './runtime/frame'
import drawGirl from './runtime/whaleGirl'
import { Behavior, type MotionEvent, type Trigger } from '../core/behavior'
declare const CatClips: { names: string[]; clips: Record<string, { duration: number; loop: boolean }> }
export const clips = CatClips.names
export const duration = (id: string) => CatClips.clips[id].duration * 1000
export type Scene = {
  time: number
  x: number
  y: number
  width: number
  height: number
  percent: number
  coat: string
  sit: number
  sleep: number
  shake: boolean
  events: Trigger[]
}
export function renderer(canvas: HTMLCanvasElement, emit?: (e: MotionEvent) => void) {
  const draw = createRenderer(canvas, drawGirl)
  const behavior = new Behavior(emit)
  return {
    preview(time: number, coat: string, id: string, yaw = 0) {
      return draw([time, 128, 128, 500, 500, 100, coat, 1, 5, 0, 'preview=' + id + '=' + yaw].join(' '))
    },
    live(s: Scene) {
      const frame = draw(
        [
          s.time,
          s.x,
          s.y,
          s.width,
          s.height,
          s.percent,
          s.coat,
          s.sit,
          s.sleep,
          +s.shake,
          ...behavior.arbitrate(s.events),
        ].join(' ')
      )
      const clip = CatClips.clips[frame.state]
      if (clip) behavior.observe(frame.state, s.time, clip.duration * 1000, clip.loop)
      return frame
    },
  }
}
