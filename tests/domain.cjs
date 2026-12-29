const { test } = require('node:test')
const assert = require('node:assert/strict')
const { FrameClock, restFrameLimit } = require('../packages/renderer/clock')
const { Behavior } = require('../packages/core/behavior')
const { Yarn, ToyController } = require('../packages/interaction/yarn')
const { Catalog, coats, actions, pets } = require('../packages/resources')
const { Settings, storageKey } = require('../packages/settings')
const mock = () => {
  const data = new Map()
  return { getItem: (k) => data.get(k) ?? null, setItem: (k, v) => data.set(k, v) }
}
test('sleep and fractional frame deadlines at 60/90/120 Hz', () => {
  for (const hz of [60, 90, 120]) {
    for (const limit of [12, 24, 30, 60]) {
      const clock = new FrameClock()
      const count = Array.from({ length: hz * 5 }, (_, i) => clock.ready((i * 1000) / hz, limit)).filter(
        Boolean
      ).length
      assert.ok(Math.abs(count - limit * 5) <= 1, [hz, limit, count].join('/'))
    }
  }
  for (const state of ['lieDown', 'sleep', 'wake']) {
    assert.equal(restFrameLimit(state, 0), 60)
    assert.equal(restFrameLimit(state, 24), 24)
  }
  assert.equal(restFrameLimit('idle', 0), 12)
})
test('grab interrupts strikes and drop restores input', () => {
  const events = []
  const b = new Behavior((e) => events.push(e.kind))
  assert.deepEqual(b.arbitrate(['left', 'yarn', 'right']), ['yarn'])
  assert.deepEqual(b.arbitrate(['both']), [])
  assert.deepEqual(b.arbitrate(['drop', 'left']), ['drop', 'left'])
  b.observe('walk', 0, 100, true)
  b.observe('walk', 110, 100, true)
  b.observe('grab', 150, 100, false)
  b.observe('drop', 160, 100, false)
  b.observe('drop', 265, 100, false)
  assert.deepEqual(events, ['start', 'loop', 'start', 'interrupt', 'start', 'complete'])
})
test('v1 backup, preference layers, validation, sync and recovery', () => {
  const db = mock(),
    v1 = JSON.stringify({ coat: 'dog', Size: 125, Opacity: -1 })
  db.setItem('catcursor.v1', v1)
  const a = new Settings(db)
  assert.equal(db.getItem('catcursor.v1.backup'), v1)
  assert.equal(a.values.Size, 125)
  assert.equal(a.values.Opacity, 100)
  assert.throws(() => a.set('coat', 'unknown'))
  assert.throws(() => a.set('Size', 999))
  a.set('Size', 175, 'pet')
  a.set('Size', 180, 'temporary')
  assert.equal(a.values.Size, 180)
  a.reset('temporary')
  assert.equal(a.values.Size, 175)
  const b = new Settings(db)
  a.set('coat', 'black')
  b.sync(db.getItem(storageKey))
  assert.equal(b.values.Size, 125)
  b.set('coat', 'dog')
  assert.equal(b.values.Size, 175)
  b.reset('pet')
  assert.equal(b.values.Size, 125)
  db.setItem(storageKey, '{')
  assert.equal(new Settings(db).values.Size, 175)
  const broken = mock()
  broken.setItem(storageKey, 'bad')
  const recovered = new Settings(broken)
  recovered.set('Size', 120)
  assert.equal(new Settings(broken).values.Size, 120)
})
test('manifest validation, built-in fallback and stable clip IDs', () => {
  const catalog = new Catalog()
  catalog.register({ kind: 'sound', version: 1, id: 'default', files: ['paw.wav'] })
  assert.equal(catalog.resolve('missing', 'default').id, 'default')
  for (const file of ['../x.png', 'file.js', 'https://host/x.png']) {
    assert.throws(() => catalog.register({ kind: 'pet', id: 'bad', version: 1, files: [file] }))
  }
  assert.equal(coats.length, 8)
  assert.equal(pets.resolve('missing', 'black').id, 'black')
  require('../src/rig.js')
  assert.deepEqual(
    actions.map((a) => a.id),
    CatClips.names
  )
})
const area = { x: -1000, y: 0, width: 1000, height: 800 }
test('tap, drag threshold, offset, throw, friction, bounce, hit and stop', () => {
  const b = new Yarn()
  b.place({ x: -800, y: 200 }, area)
  const center = { ...b.center },
    p = { x: center.x + 12, y: center.y }
  b.begin(p)
  b.step({ ...p, x: p.x + 4 }, area, 0.05)
  assert.equal(b.release(), 'tap')
  b.begin(p)
  const target = { x: p.x + 50, y: p.y + 30 }
  b.step(target, area, 0.03)
  assert.equal(b.center.x, center.x + 50)
  assert.equal(b.release(), 'drop')
  const speed = b.velocity.x
  b.step(target, area, 0.02)
  assert.ok(b.velocity.x < speed && b.velocity.x > 0)
  b.center.x = -23
  b.step(target, area, 0.02)
  assert.equal(b.center.x, -22)
  assert.ok(b.velocity.x < 0)
  b.place(p, area)
  b.kick({ x: 0, y: 0 })
  assert.equal(b.velocity.x, 0)
  b.kick(b.center)
  assert.ok(b.velocity.x < 0 && b.velocity.y > 0)
  b.begin({ ...b.center })
  for (let i = 0; i < 20; i++) b.step(target, area, 0.05)
  b.release()
  assert.equal(b.velocity.x, 0)
})
test('Retina tap is consumed once and hide cancels an active grab', () => {
  const controller = new ToyController({
    logical: ({ x, y }, d) => ({ x: x / d, y: y / d }),
    physical: ({ x, y }, d) => ({ x: x * d, y: y * d }),
  })
  const input = {
    x: 100,
    y: 500,
    dpi: 2,
    area: { x: 0, y: 0, width: 2000, height: 1400 },
    ballVisible: true,
    buttons: 0,
    edges: [],
  }
  const events = []
  const tick = () => controller.sample(input, 0.016, true, events)
  tick()
  assert.equal(controller.placement().x, 290)
  input.x = 290
  input.buttons = 1
  assert.equal(tick().buttons, 0)
  input.buttons = 0
  tick()
  assert.deepEqual(events, ['left'])
  input.buttons = 1
  tick()
  input.x += 30
  tick()
  input.ballVisible = false
  tick()
  assert.deepEqual(events, ['left', 'yarn', 'drop'])
})
test('failed media decodes fall back without poisoning subsequent loads', async () => {
  const { MediaCache } = require('../packages/resources')
  let calls = 0
  const cache = new MediaCache(async () => {
    if (++calls === 1) throw Error('bad image')
    return 'loaded'
  })
  assert.equal(await cache.load('portrait', new Blob(), 'builtin'), 'builtin')
  assert.equal(await cache.load('portrait', new Blob(), 'builtin'), 'loaded')
  assert.equal(await cache.load('portrait', new Blob(), 'builtin'), 'loaded')
  assert.equal(calls, 2)
})
test('pointer keeps the speed cap, bypasses smoothing while held, and emits button edges once', () => {
  const { Pointer } = require('../packages/interaction/follow')
  const pointer = new Pointer()
  const events = []
  pointer.buttons(1, true, events)
  pointer.buttons(1, true, events)
  pointer.buttons(5, true, events)
  pointer.buttons(0, true, events)
  assert.deepEqual(events, ['left', 'grab', 'drop'])
  pointer.follow({ x: 0, y: 0 }, 16, 100, 250, false)
  assert.equal(pointer.follow({ x: 100, y: 0 }, 16, 100, 250, false).x, 4)
  assert.equal(pointer.follow({ x: 100, y: 0 }, 16, 100, 250, true).x, 100)
})
