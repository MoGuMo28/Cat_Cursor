const fs = require('node:fs')
const path = require('node:path')
const { execFileSync } = require('node:child_process')
const root = path.resolve(__dirname, '..')
process.chdir(root)
require('esbuild').buildSync({
  entryPoints: ['packages/ui/main.ts'],
  bundle: true,
  outfile: 'dist/main.js',
  alias: { '@napi-rs/canvas': './packages/ui/native.ts' },
})
for (const file of ['index.html', 'style.css', 'desktop.css'])
  fs.copyFileSync('packages/ui/' + file, 'dist/' + file)
for (const file of ['Fredoka-Regular.ttf', 'Fredoka-Bold.ttf', 'Fredoka-OFL.txt'])
  fs.copyFileSync('assets/' + file, 'dist/' + file)
fs.copyFileSync('packages/engine/runtime/rig.js', 'dist/rig.js')
const cwd = path.resolve('build/art')
fs.mkdirSync(cwd + '/assets', { recursive: true })
fs.copyFileSync('assets/pets.png', cwd + '/assets/pets.png')
execFileSync(process.execPath, [path.resolve('scripts/thumbnails.js')], { cwd })
for (const file of ['actions.png', 'portraits.png'])
  fs.copyFileSync(cwd + '/assets/' + file, 'dist/' + file)
