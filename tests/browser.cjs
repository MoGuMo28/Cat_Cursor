const { chromium, webkit } = require('playwright-core')
const assert = require('node:assert/strict')
const url = 'https://cat.test/index.html'
;(async () => {
  const browser =
    process.env.BROWSER === 'webkit'
      ? await webkit.launch()
      : await chromium.launch({ channel: process.env.BROWSER || 'msedge', headless: true })
  try {
    const p = await browser.newPage({ viewport: { width: 1000, height: 640 } })
    await p.route('https://cat.test/**', (route) => {
      const file = new URL(route.request().url()).pathname.slice(1)
      return /^[\w.-]+$/.test(file) && require('node:fs').existsSync('dist/' + file)
        ? route.fulfill({ path: 'dist/' + file })
        : route.abort()
    })
    const errors = []
    p.on('console', (m) => {
      if (m.type() === 'error' && m.text().includes('Frame failed')) errors.push(m.text())
    })
    p.on('pageerror', (e) => {
      errors.push(e.message)
      console.error(e.message)
    })
    await p.goto(url)
    await p.waitForTimeout(250)
    assert.deepEqual(errors, [])
    const selected = await p.locator('#actions .active').boundingBox()
    assert.equal(selected.x + selected.width / 2, 280)
    assert.equal(await p.locator('#actions .active').getAttribute('aria-label'), 'Run')
    await p.click('#prefs')
    assert.equal((await p.locator('aside').boundingBox()).width, 440)
    await p.screenshot({ path: 'build/desktop.png' })
    await p.click('#prefs')
    for (let i = 0; i < 8; i++) {
      await p.locator('#pets button').nth(i).click()
      assert.equal(
        await p.locator('#actions canvas').evaluateAll(
          (cs) =>
            cs.filter((c) =>
              c
                .getContext('2d')
                .getImageData(0, 0, c.width, c.height)
                .data.some((v) => v)
            ).length
        ),
        16
      )
    }
    await p.click('#prefs')
    await p.screenshot({ path: require('path').join(require('os').tmpdir(), 'cat-cross.png') })
    await p.getByText('Library', { exact: true }).click()
    await p.locator('input[type=file]').setInputFiles('assets/tray.png')
    await p.getByText('Applied', { exact: true }).waitFor({ timeout: 3000 })
    await p.reload()
    await p.click('#prefs')
    await p.getByText('Library', { exact: true }).click()
    assert.equal(await p.locator('#pets .active').getAttribute('aria-label'), 'Whale Girl')
    await p.waitForFunction(
      async () =>
        new Promise((resolve) => {
          const req = indexedDB.open('cat.assets')
          req.onsuccess = () => {
            const get = req.result.transaction('clips').objectStore('clips').get('whaleGirl/run')
            get.onsuccess = () => resolve(!!get.result?.length)
          }
        })
    )
    await p.getByText('Restore original').click()
    await p.getByText('Restored', { exact: true }).waitFor({ timeout: 3000 })
    await p.goto(url + '?menu')
    await p.click('#yarn')
    await p.goto(url + '?mobile')
    await p.setViewportSize({ width: 390, height: 760 })
    await p.mouse.move(140, 260)
    await p.mouse.down()
    await p.mouse.move(260, 290, { steps: 5 })
    await p.mouse.up()
    await p.waitForTimeout(300)
    const painted = () =>
      p.locator('#stage').evaluate((c) =>
        c
          .getContext('2d')
          .getImageData(0, 0, c.width, c.height)
          .data.some((v) => v)
      )
    assert(await painted())
    await p.goto(url + '?float#rabbit')
    await p.evaluate(() => window.pose('stretch'))
    await p.waitForTimeout(200)
    assert(await painted())
    await p.addInitScript(() => {
      window.framesSeen = []
      window.__TAURI__ = {
        core: {
          invoke: async (cmd, pos) => {
            if (cmd === 'input') {
              const i = window.framesSeen.push(pos)
              return {
                x: window.stationary ? 500 : 400 + i * 3,
                y: 200,
                buttons: window.stationary ? 0 : i < 5 ? 1 : i < 8 ? 5 : 0,
                dpi: 1,
                area: { x: 0, y: 0, width: 1280, height: 720 },
                ballVisible: false,
                edges: [],
              }
            }
          },
        },
      }
    })
    await p.goto(url + '?pet')
    await p.waitForFunction(() => window.framesSeen.length > 10, null, { timeout: 4000 })
    assert(await painted())
    assert.equal(await p.evaluate(() => window.framesSeen.find((v) => v.size)?.size), 256)
    // Drive the real scene at 60 Hz, independent of the CI host's refresh rate.
    await p.addInitScript(() => {
      Object.defineProperty(document, 'hasFocus', { value: () => false })
      const clear = CanvasRenderingContext2D.prototype.clearRect
      window.paintCount = 0
      CanvasRenderingContext2D.prototype.clearRect = function (...args) {
        if (this.canvas.id === 'stage') window.paintCount++
        return clear.apply(this, args)
      }
      let next,
        time = 0
      window.requestAnimationFrame = (callback) => {
        next = callback
        return 1
      }
      window.advance = async (count, jump = 0) => {
        time += jump
        window.paintCount = 0
        for (let i = 0; i < count; i++) await next((time += 1000 / 60))
        return window.paintCount
      }
    })
    await p.goto(url)
    const counts = await p.evaluate(async () => {
      const results = []
      for (const button of document.querySelectorAll('#actions button')) {
        button.click()
        results.push(await window.advance(6))
      }
      return results
    })
    assert.deepEqual(counts, Array(16).fill(6))
    await p.goto(url + '?pet')
    const stationary = await p.evaluate(async () => {
      window.stationary = true
      await window.advance(1)
      return window.advance(12, 2200)
    })
    assert.equal(stationary, 12)
    assert.deepEqual(errors, [])
    console.log('8 pets x 16 poses, settings, tray and mobile smoke passed')
  } finally {
    await browser.close()
  }
})().catch((e) => {
  console.error(e)
  process.exitCode = 1
})
