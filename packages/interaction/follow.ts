import type { Point } from '../platform'
import type { Trigger } from '../core/behavior'
export class Pointer {
  private last = 0
  private position?: Point
  buttons(buttons: number, paws: boolean, events: Trigger[]) {
    if ((buttons ^ this.last) & 4) events.push(buttons & 4 ? 'grab' : 'drop')
    if (paws && (buttons & 3) !== (this.last & 3) && buttons & 3)
      events.push((['left', 'left', 'right', 'both'] as const)[buttons & 3])
    this.last = buttons
  }
  follow(target: Point, dt: number, delay: number, speed: number, immediate: boolean) {
    const point = (this.position ??= { ...target })
    const dx = target.x - point.x,
      dy = target.y - point.y
    const distance = Math.hypot(dx, dy)
    const factor =
      immediate || distance < 1
        ? 1
        : Math.min(1, dt / Math.max(1, delay), (speed * dt) / 1000 / distance)
    point.x += dx * factor
    point.y += dy * factor
    return { ...point, distance }
  }
}
