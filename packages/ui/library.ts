import { updateArtwork } from '../resources/artwork'
export function library(root: HTMLElement, coat: string, index: string, label: string) {
  const key = coat + '/' + index
  root.replaceChildren()
  const heading = document.createElement('h3')
  heading.textContent = label
  const pick = document.createElement('input')
  pick.type = 'file'
  pick.multiple = true
  pick.accept = 'image/png,image/gif'
  const reset = document.createElement('button')
  reset.textContent = 'Restore original'
  const note = document.createElement('p')
  note.textContent = 'Choose a GIF or a PNG sequence (16 fps).'
  async function update(files: File[]) {
    try {
      await updateArtwork(key, coat, index, files)
      note.textContent = files.length ? 'Applied' : 'Restored'
    } catch (e) {
      note.textContent = String(e)
    }
  }
  pick.onchange = () => {
    if (pick.files?.length)
      update(
        Array.from(pick.files).sort((a, b) => a.name.localeCompare(b.name, 'en', { numeric: true }))
      )
  }
  reset.onclick = () => update([])
  root.append(heading, note, pick, document.createElement('hr'), reset)
}
