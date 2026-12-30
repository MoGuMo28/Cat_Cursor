export interface Point {
  x: number
  y: number
}
export interface Area extends Point {
  width: number
  height: number
}
export interface Placement extends Point {
  size: number
  dpi: number
}
export interface InputFrame extends Point {
  buttons: number
  dpi: number
  area: Area
  ballVisible: boolean
  edges: { down: boolean; x: number; y: number }[]
}
type Action = 'ball-on' | 'ball-off' | 'hide' | 'min' | 'drag' | 'show' | 'quit' | 'wide' | 'narrow'
type Mode = 'desktop' | 'menu' | 'pet' | 'yarn' | 'float' | 'mobile'
interface Commands {
  input: {
    request: { x: number | null; y: number | null; size: number; dpi?: number; ball: BallPosition | null }
    response: InputFrame
  }
  action: { request: { name: Action }; response: void }
  cursor: { request: { style: string }; response: void }
  overlay: { request: { coat: string }; response: void }
}
type Invoke = <K extends keyof Commands>(
  cmd: K,
  args: Commands[K]['request']
) => Promise<Commands[K]['response']>
declare global {
  interface Window {
    __TAURI__?: { core: { invoke: Invoke } }
    catHost?: { invoke: Invoke; customCursor?: boolean }
    pose?: (action: string) => void
  }
}
export interface WindowService {
  action(name: Action): Promise<void>
}
export interface BallPosition extends Point {
  dpi: number
}
export interface InputService {
  sample(p: Placement | null, ball: BallPosition | null): Promise<InputFrame>
}
export interface DisplayService {
  logical(p: Point, scale: number): Point
  physical(p: Point, scale: number): Point
}
export interface TrayService {
  show(): Promise<void>
  quit(): Promise<void>
}
export interface CursorService {
  set(style: string): Promise<void>
}
export interface SystemService {
  overlay(coat: string): Promise<void>
  dispose(): void
}
export type StorageService = Pick<Storage, 'getItem' | 'setItem'>
export interface PlatformAdapter {
  mode: Mode
  capabilities: { customCursor: boolean; overlay: boolean; desktop: boolean }
  windows: WindowService
  input: InputService
  display: DisplayService
  tray: TrayService
  storage: StorageService
  cursor: CursorService
  system: SystemService
}
export function connect(): PlatformAdapter {
  const invoke = window.catHost?.invoke ?? window.__TAURI__?.core.invoke
  const android = /Android/i.test(navigator.userAgent)
  const mobile = android || /iPhone|iPad|Mobile/i.test(navigator.userAgent)
  const query = location.search.slice(1)
  const mode = (
    ['menu', 'pet', 'desktop', 'yarn', 'float', 'mobile'].includes(query)
      ? query
      : mobile
        ? 'mobile'
        : 'desktop'
  ) as Mode
  const action = async (name: Action) => {
    await invoke?.('action', { name })
  }
  return {
    mode,
    capabilities: {
      customCursor: window.catHost ? window.catHost.customCursor === true : !!invoke && /Windows/i.test(navigator.userAgent),
      overlay: android && !!invoke,
      desktop: mode === 'desktop',
    },
    windows: { action },
    input: {
      async sample(pos, ball) {
        if (!invoke) throw Error('Desktop input requires a native host')
        const frame = await invoke('input', { ...(pos ?? { x: null, y: null, size: 0 }), ball })
        if (
          !Number.isFinite(frame.x) ||
          !Number.isFinite(frame.y) ||
          !(frame.dpi > 0) ||
          !frame.area ||
          !Array.isArray(frame.edges)
        )
          throw Error('Invalid input frame')
        return frame
      },
    },
    display: {
      logical: ({ x, y }, scale) => ({ x: x / scale, y: y / scale }),
      physical: ({ x, y }, scale) => ({ x: Math.round(x * scale), y: Math.round(y * scale) }),
    },
    tray: { show: () => action('show'), quit: () => action('quit') },
    storage: localStorage,
    cursor: {
      async set(style) {
        await invoke?.('cursor', { style })
      },
    },
    system: {
      async overlay(coat) {
        await invoke?.('overlay', { coat })
      },
      dispose() {
        window.onstorage = null
      },
    },
  }
}
