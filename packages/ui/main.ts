import { sidebar } from './sidebar'
import { windowControls } from './window'
import { choose, tile, $ } from './dom'
import { connect } from '../platform'
import { Settings, storageKey } from '../settings'
import { coats, names, labels, clips, themes } from '../resources'
import { gallery, windowKeys } from './gallery'
import { yarn } from './yarn'
import { previewScene } from './preview'
import { renderer } from '../engine'
import { sound } from '../audio'
import { game } from './play'
const platform = connect()
const { mode } = platform
document.body.className = mode
const desktopSettings = mode === 'desktop'
let updateGallery: undefined | (() => void)
if (desktopSettings) windowKeys()
const action = platform.windows.action
const customCursor = platform.capabilities.customCursor
const settings = new Settings(platform.storage)
const prefs = settings.values
for (const [key, value] of Object.entries(themes.resolve('classic', 'classic').tokens))
  document.documentElement.style.setProperty('--' + key, value)
const stage = $('stage') as HTMLCanvasElement
const play = sound(prefs)
let selected = desktopSettings ? 'run' : 'idle',
  yaw = 0,
  start = 0,
  preview = mode !== 'mobile'
function save() {
  if (mode === 'desktop' || mode === 'menu') action(prefs['Yarn ball'] ? 'ball-on' : 'ball-off')
}
const panel = sidebar(settings, platform, save, () => selected)
function poster(c: HTMLCanvasElement, coat: string, i: number) {
  renderer(c).preview(300, coat, clips[i])
}
function refresh() {
  choose('pets', coats.indexOf(prefs.coat))
  $('yarn').classList.toggle('active', prefs['Yarn ball'])
  if (updateGallery) updateGallery()
  else
    $('actions')
      .querySelectorAll('canvas')
      .forEach((c, i) => poster(c, prefs.coat, i))
  panel.refreshLibrary()
  if (mode === 'menu') document.querySelector('b')!.textContent = names[coats.indexOf(prefs.coat)]
}
window.onstorage = (e) => {
  if (e.key === storageKey) {
    settings.sync(e.newValue)
    if (!['pet', 'yarn', 'float'].includes(mode)) {
      refresh()
      panel.refresh()
    }
  }
}
if (mode === 'yarn') {
  yarn(stage)
} else if (mode === 'float') {
  document.body.className = 'pet'
  settings.set(
    'coat',
    coats.includes(location.hash.slice(1)) ? location.hash.slice(1) : 'black',
    'temporary'
  )
  window.pose = (name: string) => {
    selected = clips.includes(name) ? name : 'idle'
    start = performance.now()
  }
  settings.set('Sound', false, 'temporary')
} else if (mode !== 'pet') {
  coats.forEach((coat, i) =>
    poster(
      tile('pets', names[i], () => {
        settings.set('coat', coat)
        save()
        refresh()
      }),
      coat,
      0
    )
  )
  if (mode !== 'menu')
    labels.forEach((name, i) =>
      tile('actions', name, () => {
        selected = clips[i]
        preview = true
        start = performance.now()
        choose('actions', i)
        panel.refreshLibrary()
      })
    )
  if (desktopSettings) updateGallery = gallery(() => coats.indexOf(prefs.coat))
  choose('actions', clips.indexOf(selected))
  refresh()
  windowControls(platform, () => {
    settings.set('Yarn ball', !prefs['Yarn ball'])
    save()
    refresh()
  })
  panel.mount()
  if (mode === 'desktop') {
    stage.onpointerdown = (e) => stage.setPointerCapture(e.pointerId)
    stage.onpointermove = (e) => {
      if (stage.hasPointerCapture(e.pointerId)) yaw += (e.movementX * Math.PI) / 160
    }
  }
}
if (mode === 'desktop') {
  if (customCursor)
    window.addEventListener('cursorchange', (event) => {
      const style = (event as CustomEvent).detail
      if (style === 'System' || style === 'Black Dot') {
        settings.set('Cursor', style)
        panel.refresh()
      }
    })
  if (customCursor && prefs.Cursor !== 'System')
    platform.cursor.set(prefs.Cursor).catch(() => {
      settings.set('Cursor', 'System')
      save()
      panel.refresh()
    })

  action(prefs['Yarn ball'] ? 'ball-on' : 'ball-off')
}
if (mode !== 'yarn') {
  const drawPreview = previewScene(stage, mode, prefs, play)
  const live = game(mode, stage, prefs, renderer, platform, play, () => {
    preview = false
    choose('actions', -1)
  })
  async function tick(t: number) {
    try {
      if ((mode === 'desktop' || mode === 'menu') && document.hidden) {
        setTimeout(() => requestAnimationFrame(tick), 350)
        return
      }
      if (mode === 'pet' || !preview) await live?.(t)
      else drawPreview(t, selected, start, yaw)
    } catch (error) {
      console.error('Frame failed', error)
      setTimeout(() => requestAnimationFrame(tick), 250)
      return
    }
    requestAnimationFrame(tick)
  }
  requestAnimationFrame(tick)
}
