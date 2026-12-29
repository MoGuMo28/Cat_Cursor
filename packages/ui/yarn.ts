export function yarn(stage: HTMLCanvasElement) {
  document.body.className = 'pet'
  const g = stage.getContext('2d')!
  stage.width = stage.height = 112
  let angle = 0,
    x = window.screenX,
    y = window.screenY
  function draw() {
    g.clearRect(0, 0, 112, 112)
    g.save()
    g.translate(56, 56)
    g.rotate(angle)
    g.beginPath()
    g.arc(0, 0, 45, 0, 7)
    g.fillStyle = '#f8bd42'
    g.fill()
    g.clip()
    g.lineWidth = 4
    g.strokeStyle = '#cc8216'
    for (let i = -4; i <= 4; i++) {
      g.beginPath()
      g.arc(-40, 0, 49 + 10 * i, 0, 7)
      g.stroke()
    }
    g.restore()
  }
  function tick() {
    const dx = window.screenX - x,
      dy = window.screenY - y
    if (dx || dy) {
      angle += (dx + dy) / 23
      x += dx
      y += dy
      draw()
    }
    requestAnimationFrame(tick)
  }
  draw()
  requestAnimationFrame(tick)
}
