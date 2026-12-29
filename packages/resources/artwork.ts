import { actions } from './index'
const stableKey = (key: string) =>
  key.replace(/\/(\d+)$/, (_, n) => '/' + (actions.find((a) => a.legacyIndex === Number(n))?.id ?? n))
// Store user artwork outside the executable, scoped to the current browser profile.
const db = new Promise<IDBDatabase>((resolve, reject) => {
  const req = indexedDB.open('cat.assets')
  req.onupgradeneeded = () => req.result.createObjectStore('clips')
  req.onsuccess = () => resolve(req.result)
  req.onerror = () => reject(req.error)
})
const frames = new Map<string, HTMLImageElement[]>()
async function load() {
  const database = await db
  const cursor = database.transaction('clips').objectStore('clips').openCursor()
  const fresh = new Map<string, HTMLImageElement[]>()
  cursor.onsuccess = () => {
    const row = cursor.result
    if (!row) {
      for (const imgs of frames.values()) for (const img of imgs) URL.revokeObjectURL(img.src)
      frames.clear()
      for (const [key, imgs] of fresh) frames.set(key, imgs)
      return
    }
    if (
      !Array.isArray(row.value) ||
      row.value.some(
        (v: unknown) =>
          !v ||
          typeof v !== 'object' ||
          !(v instanceof Blob || ('bytes' in v && v.bytes instanceof ArrayBuffer))
      )
    ) {
      row.continue()
      return
    }
    const id = stableKey(String(row.key))
    if (fresh.has(id) && row.key !== id) {
      row.continue()
      return
    }
    for (const image of fresh.get(id) ?? []) URL.revokeObjectURL(image.src)
    fresh.set(
      id,
      row.value.map((entry: Blob | { bytes: ArrayBuffer; type: string }) => {
        const file = entry instanceof Blob ? entry : new Blob([entry.bytes], { type: entry.type })
        const img = new Image()
        img.src = URL.createObjectURL(file)
        return img
      })
    )
    row.continue()
  }
}
load().catch(console.warn)
window.addEventListener('storage', (e) => {
  if (e.key === 'cat.asset.time') load().catch(console.warn)
})
export function artwork(key: string) {
  return frames.get(key)
}
export async function updateArtwork(key: string, coat: string, index: string, files: File[]) {
  if (files.length > 128 || files.reduce((a, f) => a + f.size, 0) > 24 * 1024 ** 2)
    throw Error('Limit: 128 frames or 24 MB.')
  const media = []
  for (const file of files) {
    const bytes = await file.arrayBuffer()
    const f = new Blob([bytes], { type: file.type })
    media.push({ bytes, type: file.type })
    if (!['image/png', 'image/gif'].includes(f.type)) throw Error('PNG or GIF only.')
    const image = new Image()
    image.src = URL.createObjectURL(f)
    try {
      await image.decode()
      if (Math.max(image.naturalWidth, image.naturalHeight) > 2048)
        throw Error('Maximum dimension: 2048 px.')
    } finally {
      URL.revokeObjectURL(image.src)
    }
  }
  const tx = (await db).transaction('clips', 'readwrite')
  const table = tx.objectStore('clips')
  const legacy = actions.find((a) => a.id === index)?.legacyIndex
  if (legacy !== undefined) table.delete(coat + '/' + legacy)
  if (files.length) table.put(media, key)
  else table.delete(key)
  await new Promise<void>((resolve, reject) => {
    tx.oncomplete = () => resolve()
    tx.onabort = () => reject(tx.error ?? Error('Unable to save this artwork.'))
  })
  await load()
  localStorage.setItem('cat.asset.time', String(Date.now()))
}
