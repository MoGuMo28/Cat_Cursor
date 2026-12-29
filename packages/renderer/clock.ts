export function restFrameLimit(state: string, cap: number) {
  const target = ['lieDown', 'sleep', 'wake'].includes(state) ? 60 : 12
  return Math.min(target, cap || target)
}
export class FrameClock {
  private due = 0
  private previous = -1
  ready(time: number, limit: number, force = false) {
    if (force || limit !== this.previous) this.due = time
    this.previous = limit
    if (limit && time < this.due - 1) return false
    if (limit) this.due = Math.max(time + 500 / limit, this.due + 1000 / limit)
    return true
  }
}
