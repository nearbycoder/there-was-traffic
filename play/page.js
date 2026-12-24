'use strict'
const $ = id => document.getElementById(id)
const canvas = $('canvas'), boot = $('boot'), road = $('road'), message = $('message')
const lines = [[0, 'Loading. A snail is carrying it.'], [.3, 'Thank you for holding.'], [.6, 'Estimated wait: yes.'], [.88, 'He is nearly at the button.']]
let game = null, goal = 0, shown = 0, over = false

// As sharp as the screen, but never more pixels than a graphics chip can paint sixty times a second.
const phone = matchMedia('(pointer: coarse)').matches
const sharp = () => Math.min(devicePixelRatio || 1, phone ? 2.5 : 2, Math.max(1, Math.sqrt((phone ? 3.0e6 : 3.9e6) / Math.max(1, innerWidth * innerHeight))))

function crawl() {
  if (over) return
  shown += (goal - shown) * .06
  road.style.setProperty('--at', shown.toFixed(4))
  road.setAttribute('aria-valuenow', Math.round(shown * 100))
  const line = lines.findLast(l => shown >= l[0])[1]
  if (message.textContent !== line) message.textContent = line
  requestAnimationFrame(crawl)
}

function failed(reason) {
  console.error(reason); over = true; boot.classList.remove('gone'); boot.classList.add('failed'); boot.hidden = false; $('retry').hidden = false
  message.textContent = typeof reason === 'string' && reason.length < 180 ? reason : 'The game got stuck in traffic. Check the connection and try again.'
}

// The game draws under notches and rounded corners, but keeps its buttons away from them. They need the same size in inches on every screen,
// so it also has to know how many of its points make one.
function insets() {
  if (!game) return
  const s = getComputedStyle($('probe')), k = sharp()
  game.Module.devicePixelRatio = k
  game.SendMessage('App', 'Insets', [s.paddingLeft, s.paddingTop, s.paddingRight, s.paddingBottom].map(v => Math.round((parseFloat(v) || 0) * k)).concat(Math.round(96 * k)).join(' '))
}

// A browser may say no to full screen. The game notices that by itself, but Unity would make an error message of it.
const fill = Element.prototype.requestFullscreen
if (fill) Element.prototype.requestFullscreen = function (how) { const answer = fill.call(this, how); return answer?.catch ? answer.catch(() => {}) : answer }

// Full screen, browsers take the Esc key for themselves. Those that can do without it give it to the game, which opens its settings with it.
// Held down it still ends full screen.
document.addEventListener('fullscreenchange', () => {
  const keys = navigator.keyboard
  if (document.fullscreenElement) keys?.lock?.(['Escape'])?.catch?.(() => {}); else keys?.unlock?.()
})

// Browsers stay silent until somebody does something. Unity asks for the sound when a finger or a mouse button goes down. Safari on phones
// wants to see the finger go up again, a key should do, too, and after a phone call it has to be asked once more.
let sound = null
const Speaker = window.AudioContext || window.webkitAudioContext
if (Speaker) window.AudioContext = class extends Speaker { constructor(...how) { super(...how); sound = this } }
for (const kind of ['pointerup', 'touchend', 'click', 'keydown']) addEventListener(kind, () => {
  if (sound && sound.state !== 'running' && sound.state !== 'closed') sound.resume().catch(() => {})
}, { capture: true, passive: true })

const save = () => { if (game) game.SendMessage('App', 'Write') }

// Unity 7000.0.0b1 fails on every touch in browsers that can suspend WebAssembly: its touch handler enters the game loop without
// being allowed to wait there. Only WebGPU needs that ability, so Unity is told that this browser does not have it.
if (window.WebAssembly) WebAssembly.promising = WebAssembly.Suspending = undefined

// Web hosts pack the program while they send it, but not the pictures and sounds. Those lie on the host packed, and are unpacked here as they arrive.
const get = window.fetch
window.fetch = async (url, how) => {
  if (!build.size || !String(url).endsWith(build.config.dataUrl)) return get(url, how)
  const r = await get(url + '.pack', how)
  if (!r.ok || !r.body) return r
  const head = new Headers(r.headers); head.delete('Content-Encoding'); head.set('Content-Length', build.size)
  return new Response(r.body.pipeThrough(new DecompressionStream('gzip')), { headers: head })
}

async function start() {
  if (location.protocol === 'file:') return failed('Browsers do not run this from a file. Put the folder on a web server, for example with: python3 -m http.server')
  if (!window.WebAssembly || !window.WebGL2RenderingContext || !window.DecompressionStream) return failed('This game needs a newer browser.')
  crawl()
  await new Promise((yes, no) => { const s = document.createElement('script'); s.src = build.loader; s.onload = yes; s.onerror = () => no('The game could not be loaded. Check the connection and try again.'); document.body.append(s) })
  // Everything is painted from back to front, so there are no depth and stencil buffers: some Android drivers lose the picture on rotation when
  // there are. The price: in browsers the interface cannot clip things to round corners (overflow: hidden together with border-radius).
  const gl = canvas.getContext('webgl2', { alpha: true, antialias: false, depth: false, stencil: false, premultipliedAlpha: false, powerPreference: 'high-performance' })
  if (!gl) return failed('This game needs WebGL 2. It may be switched off in this browser.')
  // The data carries its checksum in its name. Once a browser has it, it never has to ask for it again.
  game = await createUnityInstance(canvas, { ...build.config, autoSyncPersistentDataPath: true, cacheControl: url => url.endsWith(build.config.dataUrl) ? 'immutable' : 'no-store', devicePixelRatio: sharp(), fullscreenElementID: 'game', showBanner: (text, kind) => { if (kind === 'error') failed(text); else console.info(text) } }, p => { goal = Math.max(goal, p) })
  window.game = game
  insets(); goal = 1; canvas.focus({ preventScroll: true })
  setTimeout(() => { over = true; boot.classList.add('gone'); setTimeout(() => { boot.hidden = true }, 500) }, 350)
}

$('retry').addEventListener('click', () => location.reload())
canvas.addEventListener('contextmenu', e => e.preventDefault())
addEventListener('resize', () => { insets(); setTimeout(insets, 350) })
addEventListener('orientationchange', () => setTimeout(insets, 350))
document.addEventListener('visibilitychange', () => { if (document.hidden) save() })
addEventListener('pagehide', save)
start().catch(failed)
