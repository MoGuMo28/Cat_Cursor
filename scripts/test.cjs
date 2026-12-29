require('esbuild').buildSync({
  entryPoints: ['tests/domain.cjs'],
  external: ['../src/rig.js'],
  platform: 'node',
  bundle: true,
  outfile: 'build/domain.cjs',
})
require('../build/domain.cjs')
