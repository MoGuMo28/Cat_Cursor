import type { Point, Area, InputFrame, PlatformAdapter } from '../platform'
import type { Trigger } from '../core/behavior'
import { yarn as config } from '../resources'
export interface Toy {
  center: Point
  place(p: Point, area: Area): void
  hit(p: Point): boolean
  step(p: Point, area: Area, seconds: number): void
  kick(p: Point, yaw: number, side: string, scale: number): void
  release(): Trigger | 'tap' | undefined
}
export class Yarn implements Toy {
  center = { x: 0, y: 0 }
  velocity = { x: 0, y: 0 }
  private area: Area = { x: 0, y: 0, width: 0, height: 0 }
  private offset = { x: 0, y: 0 }
  origin?: Point
  dragging = false
  place(p: Point, area: Area) {
    this.release()
    this.area = area
    this.center = { x: p.x + (p.x < area.x + area.width / 2 ? 95 : -95), y: p.y }
    this.velocity = { x: 0, y: 0 }
    this.step(p, area, 0)
  }
  hit(p: Point) {
    return Math.hypot(this.center.x - p.x, this.center.y - p.y) <= config.radius
  }
  begin(p: Point) {
    if (this.origin || !this.hit(p)) return
    this.origin = p
    this.offset = { x: this.center.x - p.x, y: this.center.y - p.y }
    this.velocity = { x: 0, y: 0 }
  }
  release() {
    if (!this.origin) return
    const wasDragging = this.dragging
    this.dragging = false
    this.origin = undefined
    return wasDragging ? 'drop' : 'tap'
  }
  step(p: Point, area: Area, seconds: number) {
    const dt = Math.min(0.05, Math.max(0, seconds))
    if (this.origin && Math.hypot(p.x - this.origin.x, p.y - this.origin.y) > config.dragThreshold)
      this.dragging = true
    if (this.dragging) this.area = area
    for (const axis of ['x', 'y'] as const) {
      if (this.dragging) {
        const target = p[axis] + this.offset[axis]
        if (dt > 0)
          this.velocity[axis] +=
            (1 - Math.exp(-20 * dt)) *
            (Math.max(-1100, Math.min(1100, (target - this.center[axis]) / dt)) - this.velocity[axis])
        this.center[axis] = target
      } else {
        this.center[axis] += this.velocity[axis] * dt
        this.velocity[axis] *= Math.exp(-config.friction * dt)
      }
      const min = this.area[axis] + 22,
        max = this.area[axis] + (axis === 'x' ? this.area.width : this.area.height) - 22
      if (this.center[axis] < min || this.center[axis] > max) this.velocity[axis] *= -config.bounce
      this.center[axis] = Math.max(min, Math.min(max, this.center[axis]))
    }
    if (Math.hypot(this.velocity.x, this.velocity.y) < 0.5) this.velocity = { x: 0, y: 0 }
  }
  kick(hit: Point, yaw = 0, side = 'left', scale = 1.16) {
    if (this.origin) return
    const dx = this.center.x - hit.x,
      dz = (this.center.y - hit.y) / 0.6,
      d = Math.hypot(dx, dz)
    if (d > 22 + 26 * scale) return
    const angle = yaw + (side === 'both' ? 0 : side === 'left' ? -0.22 : 0.22)
    const f = d > 4 ? 0.45 / d : 0,
      ax = Math.sin(angle) + dx * f,
      az = Math.cos(angle) + dz * f
    const speed =
      ((760 + 160 * scale) * (side === 'both' ? 1.4 : 1)) / Math.max(0.01, Math.hypot(ax, az))
    this.velocity = {
      x: this.velocity.x * 0.2 + ax * speed,
      y: this.velocity.y * 0.2 + az * speed * 0.6,
    }
  }
}
export class ToyController {
  readonly toy = new Yarn()
  private scale = 1
  private visible = false
  private pressed = false
  private last?: Point
  constructor(private display: PlatformAdapter['display']) {}
  placement() {
    if (!this.visible) return null
    const next = this.display.physical(this.toy.center, this.scale)
    if (next.x === this.last?.x && next.y === this.last.y) return null
    this.last = next
    return { ...next, dpi: this.scale }
  }
  kick(hit: Point, yaw: number, side: string, scale: number) {
    if (this.visible) this.toy.kick(this.display.logical(hit, this.scale), yaw, side, scale)
  }
  sample(frame: InputFrame, seconds: number, paws: boolean, queue: Trigger[]) {
    const down = !!(frame.buttons & 1)
    const { dpi, area, edges } = frame
    const p = this.display.logical(frame, dpi)
    const bounds = {
      ...this.display.logical(area, dpi),
      width: area.width / dpi,
      height: area.height / dpi,
    }
    const ball = this.toy
    if (!frame.ballVisible) {
      if (ball.release() === 'drop') queue.push('drop')
      this.visible = false
      this.last = undefined
      this.pressed = down
      return { ...frame, dragging: false }
    }
    if (!this.visible) {
      ball.place(p, bounds)
      this.scale = dpi
      this.visible = true
    }
    let consumed = !!ball.origin
    let stepped = false
    const step = (point: Point) => {
      const held = ball.dragging
      ball.step(point, bounds, stepped ? 0 : seconds)
      if (!held && ball.dragging) queue.push('yarn')
      if (ball.dragging) this.scale = dpi
      stepped = true
    }
    const transition = (pressed: boolean, point: Point) => {
      if (pressed) ball.begin(point)
      else if (ball.origin) {
        step(point)
        if (ball.release() === 'drop') queue.push('drop')
        else if (paws) queue.push('left')
        else ball.kick(point)
      }
      consumed ||= !!ball.origin
      this.pressed = pressed
    }
    for (const edge of edges) transition(edge.down, this.display.logical(edge, dpi))
    if (down !== this.pressed) transition(down, p)
    if (!stepped) step(p)
    const target = ball.origin ? this.display.physical(ball.center, this.scale) : frame
    return {
      x: target.x,
      y: target.y,
      buttons: consumed ? frame.buttons & ~5 : frame.buttons,
      dragging: ball.dragging,
    }
  }
}
