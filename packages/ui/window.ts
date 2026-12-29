import type { PlatformAdapter } from '../platform'
import { $ } from './dom'
export function windowControls(platform: PlatformAdapter, toggleYarn: () => void) {
  const { mode } = platform
  const action = platform.windows.action
  for (const name of ['min', 'hide', 'show', 'quit'] as const) $(name).onclick = () => action(name)
  $('yarn').onclick = toggleYarn
  document.querySelector('header')!.onpointerdown = (e) => {
    if (e.target instanceof Element && !e.target.closest('button') && mode !== 'mobile') action('drag')
  }
  const aside = document.querySelector('aside')!
  $('prefs').onclick = () => {
    aside.hidden = !aside.hidden
    $('prefs').classList.toggle('active', !aside.hidden)
    if (mode !== 'mobile') action(aside.hidden ? 'narrow' : 'wide')
  }
  for (const id of ['pets', 'actions']) {
    const el = $(id)
    el.onwheel = (e) => {
      if (Math.abs(e.deltaY) > Math.abs(e.deltaX)) {
        e.preventDefault()
        el.scrollLeft += e.deltaY
      }
    }
    let down = false,
      x = 0,
      moved = false
    el.onpointerdown = (e) => {
      if (e.pointerType === 'mouse') {
        down = true
        x = e.clientX
      }
      moved = false
    }
    el.onpointermove = (e) => {
      if (!down || !e.buttons || el.scrollWidth <= el.clientWidth) return
      if (moved || Math.abs(e.clientX - x) > 4) {
        el.setPointerCapture(e.pointerId)
        moved = true
        el.scrollLeft += x - e.clientX
        x = e.clientX
      }
    }
    window.addEventListener('pointerup', () => (down = false))
    el.addEventListener(
      'click',
      (e) => {
        if (moved) e.stopPropagation()
      },
      true
    )
  }
}
