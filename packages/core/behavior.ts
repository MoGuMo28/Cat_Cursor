export type Trigger = 'grab' | 'yarn' | 'drop' | 'left' | 'right' | 'both'
export type MotionEvent = { kind: 'start' | 'complete' | 'loop' | 'interrupt'; action: string }
// The rig owns pose interpolation and recovery. Grabs preempt strikes until released.
export class Behavior {
  private held = false
  private state = ''
  private started = 0
  private cycles = 0
  constructor(private emit: (event: MotionEvent) => void = () => {}) {}
  arbitrate(events: Trigger[]) {
    const accepted: Trigger[] = []
    for (const event of events) {
      if (event === 'grab' || event === 'yarn') {
        if (this.held) continue
        this.held = true
        accepted.length = 0
      } else if (event === 'drop') {
        if (!this.held) continue
        this.held = false
      } else if (this.held) continue
      accepted.push(event)
    }
    return accepted
  }
  observe(action: string, time: number, duration: number, loop: boolean) {
    if (action !== this.state) {
      if (this.state && this.cycles === 0) this.emit({ kind: 'interrupt', action: this.state })
      this.state = action
      this.started = time
      this.cycles = 0
      this.emit({ kind: 'start', action })
    }
    const count = Math.floor((time - this.started) / duration)
    if (count > this.cycles && (loop || !this.cycles)) {
      this.cycles = count
      this.emit({ kind: loop ? 'loop' : 'complete', action })
    }
  }
}
