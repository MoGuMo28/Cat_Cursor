export const $ = (id: string) => document.getElementById(id)!
export function choose(group: string, i: number) {
  Array.from($(group).children).forEach((b, k) => b.classList.toggle('active', i === k))
}
export function tile(group: string, name: string, click: () => void) {
  const b = document.createElement('button')
  b.title = name
  b.onclick = click
  b.setAttribute('aria-label', name)
  const c = document.createElement('canvas')
  c.width = c.height = 160
  b.append(c)
  if (group === 'actions') b.append(name)
  $(group).append(b)
  return c
}
