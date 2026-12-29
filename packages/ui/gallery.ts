import { pets as catalog, actions as poses, clips } from '../resources'
export function gallery(currentPet: () => number) {
  const pets = document.querySelectorAll<HTMLCanvasElement>('#pets canvas')
  const strip = document.getElementById('actions')!
  const tiles = Array.from(strip.querySelectorAll('button'))
  const portraits = new Image(),
    actions = new Image()
  portraits.onload = () =>
    pets.forEach((c, i) => {
      const {
        crop: [x, y, d],
        sheetRow,
      } = catalog.list()[i]
      c.width = c.height = 48
      c.getContext('2d')!.drawImage(portraits, 128 * sheetRow + x, y, d, d, 0, 0, 48, 48)
    })
  portraits.src = 'portraits.png'
  function refresh() {
    if (!actions.naturalWidth) return
    const pet = catalog.list()[currentPet()].sheetRow
    tiles.forEach((b, i) => {
      const c = b.querySelector('canvas')!
      c.width = c.height = 96
      c.getContext('2d')!.drawImage(actions, 96 * poses[i].legacyIndex, 96 * pet, 96, 96, 0, 0, 96, 96)
    })
  }
  actions.onload = refresh
  actions.src = 'actions.png'
  // Keep a single focusable button per action. Move offscreen items across the ends.
  const pitch = 88,
    mid = tiles.length / 2
  let center = clips.indexOf('run')
  function arrange(offset: number) {
    tiles.forEach((b, i) => (b.style.order = String((i - center + mid + tiles.length) % tiles.length)))
    strip.scrollLeft = (mid + 0.5) * pitch - strip.clientWidth / 2 + offset
  }
  arrange(0)
  window.addEventListener('load', () => arrange(0), { once: true })
  strip.onscroll = () => {
    const offset = strip.scrollLeft + strip.clientWidth / 2 - (mid + 0.5) * pitch
    const delta = Math.round(offset / pitch)
    if (!delta) return
    center = (center + delta + tiles.length) % tiles.length
    arrange(offset - delta * pitch)
  }
  tiles.forEach((b, i) =>
    b.addEventListener('click', () => {
      center = i
      arrange(0)
    })
  )
  return refresh
}

export function windowKeys() {
  const paths = {
    prefs:
      '<path d="M4 7h16M4 17h16"/><circle fill="white" cx="9" cy="7" r="3"/><circle fill="white" cx="15" cy="17" r="3"/>',
    min: '<path d="M5 16h14"/>',
    hide: '<path d="M5 5l14 14M19 5L5 19"/>',
  }
  for (const [id, path] of Object.entries(paths)) {
    const button = document.getElementById(id)!
    button.title = { prefs: 'Toggle sidebar', min: 'Minimize', hide: 'Close' }[id]!
    button.innerHTML =
      '<svg width="20" height="20" viewBox="0 0 24 24" stroke="#35312b" stroke-width="2" stroke-linecap="round">' +
      path +
      '</svg>'
  }
  window.addEventListener('keydown', (e) => {
    if (e.key === 'Escape')
      document.getElementById(document.querySelector('aside')!.hidden ? 'hide' : 'prefs')!.click()
  })
}

export function styleOption(row: HTMLLabelElement, key: string, input: HTMLInputElement) {
  const names: Record<string, string> = {
    'Max speed': 'Max speed (px/s)',
    Paws: 'Paw on click',
    Shake: 'React to shaking',
    'Yarn ball': 'Show yarn ball',
    'Sleep after (s)': 'Lie down after (s, 0 = off)',
    Sound: 'Sound effects',
    Left: 'Left paw',
    Right: 'Right paw',
    Both: 'Both paws',
  }
  row.firstChild!.textContent = names[key] || key
  const heading = { Paws: 'Mouse', 'Sit after (s)': 'Rest', Walk: 'Movement', Left: 'Paws' }[key]
  if (heading) {
    const h = document.createElement('h3')
    h.textContent = heading
    row.before(h)
  }
  if (input.type === 'range') {
    const progress = () =>
      input.style.setProperty(
        '--progress',
        (100 * (+input.value - Number(input.min))) / (+input.max - Number(input.min)) + '%'
      )
    input.addEventListener('input', progress)
    progress()
  }
  if (input.type === 'number') {
    const wrap = document.createElement('span')
    wrap.className = 'stepper'
    row.append(wrap)
    for (const sign of [-1, 1]) {
      const b = document.createElement('button')
      b.textContent = sign < 0 ? '−' : '+'
      b.setAttribute('aria-label', (sign < 0 ? 'Decrease ' : 'Increase ') + key)
      b.onclick = (e) => {
        e.preventDefault()
        input.stepUp(sign)
        input.dispatchEvent(new Event('input'))
      }
      wrap.append(b)
      if (sign < 0) wrap.append(input)
    }
  }
}
