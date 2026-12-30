import { choose, $ } from './dom'
import { definitions, type Settings } from '../settings'
import { names, coats, labels, clips } from '../resources'
import { library } from './library'
import { styleOption } from './gallery'
import type { PlatformAdapter } from '../platform'
export function sidebar(
  settings: Settings,
  platform: PlatformAdapter,
  save: () => void,
  selection: () => string
) {
  const { mode } = platform
  const desktopSettings = mode === 'desktop'
  const customCursor = platform.capabilities.customCursor
  const prefs = settings.values
  let tab = 0
  const tabs = ['Appearance', 'Actions', 'Library', 'Sound']
  function options() {
    const selected = clips.indexOf(selection())
    choose('tabs', tab)
    if (tab === 2)
      return library(
        $('options'),
        prefs.coat,
        clips[selected],
        names[coats.indexOf(prefs.coat)] + ' / ' + labels[selected]
      )
    $('options').replaceChildren()
    if (tab === 1 && platform.capabilities.overlay) {
      const note = document.createElement('p')
      for (const title of ['Start overlay', 'Stop overlay']) {
        const b = document.createElement('button')
        b.textContent = title
        b.onclick = async () => {
          try {
            await platform.system.overlay(title === 'Start overlay' ? prefs.coat : '')
            note.textContent = 'Done'
          } catch (e) {
            note.textContent = String(e)
          }
        }
        $('options').append(b)
      }
      $('options').append(note)
    }
    for (const def of definitions) {
      if (def.platforms && mode === 'mobile') continue
      if (def.category !== tabs[tab] || (def.requires && prefs['Use web motion'])) continue
      const key = def.id
      const row = document.createElement('label'),
        input = document.createElement('input')
      row.append(key)
      if (key === 'Cursor') {
        if (mode === 'mobile') continue
        const select = document.createElement('select')
        for (const style of def.choices!) {
          const option = new Option(style, style)
          option.disabled = !customCursor && style !== 'System'
          select.add(option)
        }
        select.value = customCursor ? prefs.Cursor : 'System'
        select.onchange = async () => {
          const style = select.value
          select.disabled = true
          try {
            await platform.cursor.set(style)
            settings.set('Cursor', style)
          } catch {
            select.value = prefs.Cursor
          } finally {
            select.disabled = false
          }
          save()
        }
        row.append(select)
        $('options').append(row)
        continue
      }
      if (typeof prefs[key] === 'boolean') {
        input.type = 'checkbox'
        input.checked = !!prefs[key]
        input.onchange = () => {
          settings.set(key, input.checked)
          save()
          if (key === 'Use web motion') options()
        }
      } else {
        const slider = def.control === 'range'
        input.type = def.control
        input.min = String(def.min)
        input.max = String(def.max)
        input.value = String(prefs[key])
        const value = document.createElement('strong')
        if (slider) {
          value.textContent = input.value + '%'
          row.append(value)
        }
        input.oninput = () => {
          if (!input.validity.valid || input.value === '') return
          settings.set(key, +input.value)
          value.textContent = input.value + '%'
          save()
        }
      }
      row.append(input)
      $('options').append(row)
      if (desktopSettings) styleOption(row, key, input)
    }
  }

  return {
    refresh: options,
    refreshLibrary() {
      if (tab === 2) options()
    },
    mount() {
      tabs.forEach((name, i) => {
        const b = document.createElement('button')
        b.textContent = name
        b.onclick = () => {
          tab = i
          options()
        }
        $('tabs').append(b)
      })
      options()
    },
  }
}
