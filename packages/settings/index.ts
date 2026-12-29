import { coats, cursors, pets } from '../resources'
export interface SettingDefinition<T> {
  id: string
  category: 'Appearance' | 'Actions' | 'Sound' | 'Internal'
  scope: 'global' | 'pet' | 'platform'
  defaultValue: T
  validate: (value: unknown) => boolean
  control: 'checkbox' | 'number' | 'range' | 'select' | 'hidden'
  min?: number
  max?: number
  choices?: string[]
  requires?: string
  platforms?: string[]
}
type Value = string | boolean | number
function define<T extends Value>(
  category: SettingDefinition<T>['category'],
  defaultValue: T,
  control: SettingDefinition<T>['control'],
  min?: number,
  max?: number,
  choices?: string[]
) {
  return {
    category,
    defaultValue,
    control,
    min,
    max,
    choices,
    validate: (v: unknown) =>
      typeof v === typeof defaultValue &&
      (typeof v !== 'number' || (Number.isInteger(v) && v >= min! && v <= max!)) &&
      (!choices || choices.includes(String(v))),
  }
}
const schema = {
  coat: define('Internal', 'black', 'hidden', undefined, undefined, coats),
  Size: define('Appearance', 100, 'range', 40, 400),
  Opacity: define('Appearance', 100, 'range', 10, 100),
  Cursor: define('Appearance', 'System', 'select', undefined, undefined, cursors),
  'Use web motion': define('Appearance', false, 'checkbox'),
  'Max speed': define('Appearance', 1050, 'number', 0, 9999),
  'Delay (ms)': define('Appearance', 115, 'number', 0, 1500),
  'FPS limit (0 = auto)': define('Appearance', 0, 'number', 0, 1000),
  Paws: define('Actions', true, 'checkbox'),
  Shake: define('Actions', true, 'checkbox'),
  'Yarn ball': define('Actions', true, 'checkbox'),
  'Sit after (s)': define('Actions', 1, 'number', 0, 1000),
  'Sleep after (s)': define('Actions', 5, 'number', 0, 1000),
  Sound: define('Sound', true, 'checkbox'),
  Volume: define('Sound', 35, 'range', 0, 100),
  Walk: define('Sound', true, 'checkbox'),
  Run: define('Sound', true, 'checkbox'),
  Left: define('Sound', true, 'checkbox'),
  Right: define('Sound', true, 'checkbox'),
  Both: define('Sound', true, 'checkbox'),
}
export type Key = keyof typeof schema
export type Prefs = {
  [K in Key]: (typeof schema)[K]['defaultValue'] extends number
    ? number
    : (typeof schema)[K]['defaultValue'] extends string
      ? string
      : boolean
}
const keys = Object.keys(schema) as Key[]
export const definitions = keys.map((id): SettingDefinition<Value> & { id: Key } => ({
  id,
  ...schema[id],
  scope: id === 'Cursor' ? 'platform' : id === 'coat' ? 'global' : 'pet',
  platforms: id === 'Cursor' ? ['macos', 'windows', 'browser'] : undefined,
  requires: ['Max speed', 'Delay (ms)'].includes(id) ? 'Use web motion' : undefined,
}))
const defaults = Object.fromEntries(definitions.map((d) => [d.id, d.defaultValue])) as Prefs
function valid(raw: unknown, pet = false): Partial<Prefs> {
  if (!raw || typeof raw !== 'object') return {}
  const obj = raw as Record<string, unknown>
  return Object.fromEntries(
    definitions
      .filter((d) => (!pet || d.scope === 'pet') && d.validate(obj[d.id]))
      .map((d) => [d.id, obj[d.id]])
  )
}
type Data = { version: 2; global: Partial<Prefs>; pets: Record<string, Partial<Prefs>> }
export const storageKey = 'catcursor.v2'
type StoragePort = {
  getItem: (key: string) => string | null
  setItem: (key: string, value: string) => void
}
function decode(text: string | null): Data | undefined {
  if (!text) return
  try {
    const raw = JSON.parse(text)
    if (
      raw?.version !== 2 ||
      !raw.global ||
      typeof raw.global !== 'object' ||
      !raw.pets ||
      typeof raw.pets !== 'object'
    )
      return
    return {
      version: 2,
      global: valid(raw.global),
      pets: Object.fromEntries(Object.entries(raw.pets).map(([id, o]) => [id, valid(o, true)])),
    }
  } catch {
    return
  }
}
export class Settings {
  private data: Data = { version: 2, global: {}, pets: {} }
  private temporary: Partial<Prefs> = {}
  readonly values = { ...defaults }
  constructor(private storage: StoragePort) {
    try {
      const existing = storage.getItem(storageKey)
      const saved = decode(existing) ?? decode(storage.getItem(storageKey + '.backup'))
      if (saved) this.data = saved
      else if (!existing) {
        const old = storage.getItem('catcursor.v1')
        if (old) {
          this.data.global = valid(JSON.parse(old))
          storage.setItem('catcursor.v1.backup', old)
          this.persist()
        }
      }
    } catch (error) {
      console.warn('Settings recovery', error)
    }
    this.refresh()
  }
  private refresh() {
    const id = this.temporary.coat ?? this.data.global.coat ?? defaults.coat
    const pack = pets.resolve(id, 'black')
    Object.assign(
      this.values,
      defaults,
      valid(pack.defaults, true),
      this.data.global,
      this.data.pets[id],
      this.temporary
    )
  }
  private persist() {
    try {
      const old = this.storage.getItem(storageKey)
      if (old && !decode(old)) {
        let version = 0
        try {
          version = JSON.parse(old)?.version
        } catch {}
        if (version > 2) throw Error('Newer settings version')
        this.storage.setItem(storageKey + '.invalid', old)
      }
      if (old && decode(old)) this.storage.setItem(storageKey + '.backup', old)
      this.storage.setItem(storageKey, JSON.stringify(this.data))
    } catch (error) {
      console.warn('Preferences are in memory only', error)
    }
  }
  sync(text: string | null) {
    const data = decode(text)
    if (data) {
      this.data = data
      this.refresh()
    }
  }
  set<K extends Key>(key: K, value: Prefs[K], layer: 'global' | 'pet' | 'temporary' = 'global') {
    const patch = valid({ [key]: value }, layer === 'pet')
    if (!(key in patch)) throw Error('Invalid setting ' + key)
    if (layer === 'temporary') Object.assign(this.temporary, patch)
    else {
      const target = layer === 'pet' ? (this.data.pets[this.values.coat] ??= {}) : this.data.global
      Object.assign(target, patch)
      this.persist()
    }
    this.refresh()
  }
  reset(layer: 'global' | 'pet' | 'temporary') {
    if (layer === 'temporary') this.temporary = {}
    else if (layer === 'pet') delete this.data.pets[this.values.coat]
    else this.data.global = {}
    this.refresh()
    if (layer !== 'temporary') this.persist()
  }
}
