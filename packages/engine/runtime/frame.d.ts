export interface Frame {
  left: number
  top: number
  yaw: number
  state: string
  index: number
  step: boolean
  strike: boolean
  hit?: { x: number; y: number; side: 'left' | 'right' | 'both' }
}
export default function createRenderer(
  canvas: HTMLCanvasElement,
  girl: unknown
): (input: string) => Frame
