// Run after the WebKit regression suite has generated the expanded settings screenshot.
const fs = require('node:fs')
const { createCanvas, loadImage } = require('@napi-rs/canvas')
const theme = require('../resources/themes/classic.json').tokens
const pets = fs
  .readdirSync('resources/pets')
  .map((id) => require('../resources/pets/' + id + '/manifest.json'))
  .sort((a, b) => a.sheetRow - b.sheetRow)
function sheet(width, height, name) {
  const canvas = createCanvas(width, height),
    g = canvas.getContext('2d')
  g.fillStyle = theme.mist
  g.fillRect(0, 0, width, height)
  function label(text, x, y, size = 18) {
    g.fillStyle = theme.ink
    g.font = 'bold ' + size + 'px sans-serif'
    g.fillText(text, x, y)
  }
  return {
    g,
    label,
    save: () => fs.writeFileSync('docs/images/' + name + '.png', canvas.toBuffer('image/png')),
  }
}
async function main() {
  fs.mkdirSync('docs/images', { recursive: true })
  const portraits = await loadImage('dist/portraits.png')
  const { g, label, save } = sheet(1120, 506, 'portraits')
  label('01    PORTRAIT CROP     /     128 px source   →   48 px canvas   →   24 px display', 28, 38, 21)
  for (const {
    sheetRow: i,
    crop: [x, y, d],
    id,
  } of pets) {
    const a = 18 + (i % 4) * 274,
      b = 60 + Math.floor(i / 4) * 220
    g.fillStyle = '#fff'
    g.fillRect(a, b, 262, 206)
    g.drawImage(portraits, i * 128, 0, 128, 128, a + 12, b + 10, 128, 128)
    g.strokeStyle = theme.amber
    g.lineWidth = 2
    g.strokeRect(a + 12 + x, b + 10 + y, d, d)
    g.drawImage(portraits, i * 128 + x, y, d, d, a + 154, b + 46, 48, 48)
    g.drawImage(portraits, i * 128 + x, y, d, d, a + 220, b + 58, 24, 24)
    label(i + '   ' + id, a + 14, b + 161)
    label('x ' + x + '     y ' + y + '     size ' + d, a + 14, b + 187, 15)
  }
  save()
  const ui = await loadImage('build/desktop.png')
  if (ui.width !== 1000 || ui.height !== 640) throw Error('Expected the expanded desktop screenshot')
  const layout = sheet(1200, 830, 'desktop')
  layout.label('02    DESKTOP     /     560 × 640', 24, 37, 22)
  layout.label('SETTINGS    + 440 px', 584, 37, 22)
  layout.g.drawImage(ui, 24, 62)
  layout.g.fillStyle = theme.amber
  layout.g.fillRect(24, 51, 558, 4)
  layout.g.fillRect(586, 51, 438, 4)
  for (const [y, name] of [
    [100, 'Header'],
    [162, 'Pets'],
    [384, 'Preview'],
    [607, 'Actions'],
  ]) {
    layout.g.fillStyle = theme.amber
    layout.g.fillRect(1024, y, 24, 3)
    layout.label(name, 1060, y + 7)
  }
  for (const [i, key] of ['amber', 'mist', 'ink'].entries()) {
    const x = 24 + 300 * i
    layout.g.fillStyle = theme[key]
    layout.g.fillRect(x, 742, 60, 48)
    layout.g.strokeStyle = '#ccc'
    layout.g.strokeRect(x, 742, 60, 48)
    layout.label(key, x + 76, 758)
    layout.label(theme[key], x + 76, 785)
  }
  layout.label(theme.font, 924, 772, 24)
  layout.save()
  fs.copyFileSync('dist/actions.png', 'docs/images/actions.png')
}
main().catch((e) => {
  console.error(e)
  process.exitCode = 1
})
