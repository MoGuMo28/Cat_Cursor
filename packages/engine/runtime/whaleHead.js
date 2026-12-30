'use strict'

const { Path2D } = require('@napi-rs/canvas')
const ink = '#101441'
const paths = new Map()
function path(d) {
  if (!paths.has(d)) paths.set(d, new Path2D(d))
  return paths.get(d)
}

const hood = 'M0 -22C15 -22 24 -11 26 2C30 19 20 20 0 22C-20 20 -30 19 -26 2C-24 -11 -15 -22 0 -22Z'
const fin = 'M-2 -1C4 -3 14 2 16 10Q16.6 12 14 12.5C5 14 -1 10 -3 4'
const spray = 'M0 0C-12 -7 -3 -18 6 -15C13 -12 10 -5 5 -6Q3 -7 5 -8C8 -11 1 -14 -2 -9Q-4 -6 0 0Z M-7 -9C-8 -12 -12 -12 -11 -14Q-10 -16 -8 -15Q-5 -14 -7 -9Z M-8 -8C-11 -9 -15 -7 -15 -10C-15 -12 -11 -13 -8 -8Z'

module.exports = function head(ctx, yaw = 0, state = 'idle', phase = 0) {
  const turn = Math.abs(Math.sin(yaw))
  const front = Math.cos(yaw)
  const wave = Math.sin(phase * Math.PI * 2)
  const running = state === 'run'
  const asleep = state === 'sleep' || (state === 'lieDown' && phase > .55) ||
    (state === 'wake' && phase < .24)
  const dizzy = state === 'spinFall'
  const happy = state === 'purr360' || state === 'stretch'
  const blink = (state === 'idle' || state === 'sit') && Math.abs(phase - .77) < .022

  function draw(d, fill, width = 0, stroke = ink) {
    const p = path(d)
    if (fill) { ctx.fillStyle = fill; ctx.fill(p) }
    if (width) { ctx.strokeStyle = stroke; ctx.lineWidth = width; ctx.stroke(p) }
  }
  function oval(x, y, w, h, color, angle = 0) {
    ctx.beginPath()
    ctx.ellipse(x, y, w, h, angle, 0, Math.PI * 2)
    ctx.fillStyle = color
    ctx.fill()
  }
  function shade(top, bottom, a, b) {
    const g = ctx.createLinearGradient(0, top, 0, bottom)
    g.addColorStop(0, a)
    g.addColorStop(1, b)
    return g
  }
  function flipper(side, rim) {
    ctx.save()
    ctx.translate(side * 21 * Math.abs(front) - 3 * turn, -8 + turn * 2)
    ctx.scale(side, 1)
    ctx.rotate((running ? .16 : .045) * wave + (asleep ? .24 : 0))
    if (rim) draw(fin, null, 3, '#fff')
    else {
      draw(fin, shade(-2, 11, '#697fff', '#384cc8'), .72)
      draw('M-2 6C3 11 10 5 15.6 11.6C13 13.7 2 13.7 -2 6Z', '#eef0ff', .45)
      draw('M4 9L7 12.5M8 9L11 12.6', null, .52, '#bcc3ee')
      draw('M1 -.6Q9 -.5 13 6Q8 1 1 -.6', '#98abff')
    }
    ctx.restore()
  }
  function splash(rim) {
    ctx.save()
    ctx.translate(10 * turn, -18 + 3 * front)
    ctx.rotate(wave * (running ? .13 : .04) - turn * .22)
    if (rim) draw(spray, null, 2.8, '#fff')
    else draw(spray, shade(-14, 0, '#fff', '#dbe7ff'), .62)
    ctx.restore()
  }

  ctx.save()
  ctx.lineCap = ctx.lineJoin = 'round'
  if (Math.sin(yaw) < 0) ctx.scale(-1, 1)
  draw(hood, null, 3.2, '#fff')
  flipper(1, true)
  flipper(-1, true)
  splash(true)
  flipper(1, false)
  if (front < 0) splash(false)
  draw(hood, shade(-22, 19, '#6177ff', '#344ac6'), .82)
  ctx.save()
  ctx.clip(path(hood))
  draw('M-28 0Q-24 14 -8 15Q-14 12 -15 9Q-2 21 19 13L28 5V24H-29Z', '#293996')
  draw('M-23 -5Q-15 -23 6 -21Q-13 -20 -23 -5', '#90a3ff')
  if (front < 0) {
    ctx.save()
    ctx.translate(-turn * 21, 0)
    draw('M0 -22Q-4 -5 0 16', null, .45, '#3546b3')
    ctx.restore()
  }
  // The hood opening follows the turn while the far cheek slips behind the silhouette.
  if (front > -.68) {
    ctx.save()
    ctx.translate(16 * turn + 31 * Math.max(0, -front), 0)
    ctx.scale(.65 + .35 * front, 1)
    draw('M-21 4C-18 -24 16 -24 21 3Q25 17 6 18L0 21L-6 18Q-25 17 -21 4Z', '#171c50', .7)
    draw('M-4 14L-3 20Q0 23 4 20L5 14Z', '#ffc1a6', .5)
    draw('M-15 3C-15 -14 14 -15 15 2C19 20 -17 21 -15 3Z', shade(-6, 14, '#ffc3a8', '#fff0de'), .55)
    ctx.save()
    ctx.translate(turn * 6, turn * .45)
    for (const side of [-1, 1]) {
      const size = side > 0 ? Math.min(1, Math.max(0, (front - .22) * 2)) : 1
      if (!size) continue
      ctx.save()
      ctx.translate(side * 6.6, 6)
      ctx.scale(side * size, 1)
      oval(1, 3.9, 3.2, 1.55, '#ffac998c')
      draw('M0 3.4L.6 4.5M1.2 3.3L1.8 4.4M2.4 3.3L3 4.4', null, .33, '#ed857d')
      if (asleep || blink || happy) {
        draw(happy ? 'M-3 1Q0 -4 3 1' : 'M-3 0Q0 2.5 3 -.5L4 -.7', null, 1)
      } else if (dizzy) {
        oval(0, 0, 3.65, 3.65, '#253579')
        oval(0, 0, 2.85, 2.85, '#fff')
        oval(wave * .52, 0, 1.55, 1.55, '#304bb6')
        oval(wave * .52, 0, .77, .77, '#fff')
      } else {
        oval(0, 0, 3.9, 3.15, '#fffcff')
        const x = -.65 + side * turn * .7
        oval(x, 0, 2.5, 3.25, '#101e63')
        oval(x, .18, 2.16, 2.91, shade(-2, 3, '#17247c', '#49aaff'))
        oval(x, -.35, 1.1, 1.95, '#192679')
        oval(x, 2.05, 1.24, .67, '#88dfff')
        oval(x - side * .83, -1.2, .79, .96, '#fff')
        oval(x + side * 1.25, .64, .42, .46, '#fff')
        draw('M-4 -1Q-1 -4 4 -1L4 1Q5 0 5.7 -3L4 -2.5Q0 -5.6 -4 -1', '#121334')
        draw('M-3 -4.1Q0 -6 2 -5.7', null, .52)
      }
      ctx.restore()
    }
    ctx.translate(0, 10.5)
    if (dizzy) draw('M-2.5 1Q-2 -2 0 -1Q2 -2 2.5 1Q2 2 0 1Q-2 2 -2.5 1Z', '#ff9884', .4, '#a34552')
    else if (asleep) oval(0, .6, 1, .65, '#b75e61')
    else if (running || happy || state.startsWith('paw') || state === 'meow') {
      ctx.scale(1, state === 'meow' ? 1 + wave * .4 : .85)
      draw('M-3 -.6Q0 .1 3 -.6C3 4.4 -3 4.4 -3 -.6Z', '#df6062', .45, '#992d44')
      oval(0, 1.85, 1.83, .84, '#ffb19f')
      draw('M-2.6 -.3L-1.6 1L-.9 0Z', '#fff')
    } else draw('M-2 0Q0 2 2 0', null, .56, '#a44554')
    ctx.restore()

    const hair = shade(-16, 15, '#28306b', '#414e9d')
    for (const side of [-1, 1]) {
      ctx.save()
      ctx.scale(side, 1)
      draw('M0 -16C15 -18 16 0 22 -2Q21 1 17 1Q21 9 22 6Q22 13 16 13Q17 15 13 17Q14 15 9 14Q14 13 15 10Q11 12 9 9C16 8 11 -5 6 -8L0 -10', hair, .56)
      draw('M17 3Q18 10 21 9Q19 12 15 12Q16 14 14 15Q13 13 11 14Q17 11 17 3', '#3264ea', .36)
      draw('M10 -8Q18 3 12 9Q17 6 16 1Q20 2 21 -.6Q16 1 10 -8', '#23295e')
      draw('M12 -7Q17 -2 17 0Q14 -2 12 -7', '#6977c5')
      ctx.restore()
    }
    ctx.translate(turn * 2, -turn * 1.7)
    draw('M-17 2C-17 -9 -8 -17 0 -16Q11 -16 16 -5Q10 -7 7 -11Q10 1 0 4Q1 1 -3 -6Q-8 3 -13 4L-11 0Q-18 5 -22 0Q-19 1 -17 2Z', hair, .53)
    draw('M-13 2Q-11 -9 -4 -13Q-9 -9 -13 2M-3 -6Q-3 0 0 3Q-1 -1 -3 -6', '#191e50')
    draw('M1 -15C6 -11 4 -6 1 -4C8 -4 9 -11 1 -15Z', '#377cf9', .45)
    oval(-10, -8, 1, 2.45, '#6471bf', .7)
    oval(-7.8, -6.9, .57, 1.36, '#5968b6', .52)
    oval(-.4, -8, .87, 1.34, '#5968b6', .25)
    ctx.restore()
  }
  ctx.restore()
  flipper(-1, false)
  if (front >= 0) splash(false)
  ctx.restore()
}

