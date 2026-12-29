import { artwork } from '../resources/artwork'
export function replace(canvas: HTMLCanvasElement, coat: string, index: string, t: number) {
  const imgs = artwork(coat + '/' + index)
  if (!imgs?.length) return
  const image = imgs[Math.floor((t * 16) / 1000) % imgs.length]
  if (!image.naturalWidth) return
  const ctx = canvas.getContext('2d')!,
    s = canvas.width
  const factor = s / Math.max(image.naturalWidth, image.naturalHeight)
  const w = image.naturalWidth * factor,
    h = image.naturalHeight * factor
  ctx.clearRect(0, 0, s, s)
  ctx.drawImage(image, (s - w) / 2, (s - h) / 2, w, h)
}
