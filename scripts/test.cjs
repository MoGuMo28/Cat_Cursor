require('esbuild').buildSync({
  entryPoints: ['tests/domain.cjs'],
  external: ['../packages/engine/runtime/rig.js'],
  platform: 'node',
  bundle: true,
  outfile: 'build/domain.cjs',
})
require('../build/domain.cjs')
