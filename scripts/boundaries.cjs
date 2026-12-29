const fs = require('node:fs')
const path = require('node:path')
const ts = require('typescript')
const graph = {
  core: [],
  resources: [],
  renderer: ['resources'],
  platform: [],
  engine: ['core'],
  settings: ['resources'],
  audio: ['resources'],
  interaction: ['resources', 'platform', 'core'],
  ui: ['engine', 'renderer', 'interaction', 'audio', 'settings', 'platform', 'resources', 'core'],
}
for (const [name, allowed] of Object.entries(graph)) {
  const dir = 'packages/' + name
  for (const filename of fs.readdirSync(dir, { recursive: true }).filter((f) => f.endsWith('.ts'))) {
    const file = path.join(dir, filename)
    const text = fs.readFileSync(file, 'utf8')
    for (const { fileName: spec } of ts.preProcessFile(text, true, true).importedFiles) {
      const ref = path.relative('.', path.resolve(path.dirname(file), spec)).split(path.sep)
      if (ref[0] === 'packages' && (ref[1] === name || allowed.includes(ref[1]))) continue
      if (name === 'resources' && ref[0] === 'resources' && spec.endsWith('.json')) continue
      if (name === 'engine' && ['../../src/frame', '../../src/whaleGirl'].includes(spec)) continue
      throw Error(file + ' cannot import ' + spec)
    }
    if (
      file.split(path.sep).join('/') !== 'packages/resources/artwork.ts' &&
      ['core', 'settings', 'resources', 'interaction', 'renderer'].includes(name) &&
      /\b(window|document|localStorage|navigator)\b/.test(text)
    )
      throw Error('Platform dependency in ' + file)
  }
}
console.log('Workspace boundaries passed')
