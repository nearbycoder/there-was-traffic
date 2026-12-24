/* There Was Traffic, the page. Otto crawls down while you scroll, the traffic waits for him, and the button is connected.
   Nothing in here is needed to read the page: without this file everything is still there, it just stands still. */
(() => {
'use strict'

const doc = document.documentElement, $ = (q, e = document) => e.querySelector(q), all = (q, e = document) => [...e.querySelectorAll(q)]
const TAU = Math.PI * 2, clamp = (v, a, b) => Math.min(b, Math.max(a, v)), mix = (a, b, k) => a + (b - a) * k, rnd = (a, b) => a + Math.random() * (b - a), pick = l => l[Math.random() * l.length | 0]
const calm = matchMedia('(prefers-reduced-motion: reduce)').matches
const later = (s, f) => setTimeout(f, s * 1000), many = n => Math.round(n).toLocaleString('en')
const loaded = new Promise(f => document.readyState === 'complete' ? f() : addEventListener('load', f, { once: true }))         // what nobody sees yet waits for this
const clock = { t: 0, k: 1 }; let halted = false                                                // the time of everything that moves by itself, and whether somebody is holding up the paddle
doc.classList.add('live'); if (calm) doc.classList.add('calm')

const el = (cls, host, tag = 'i') => { const e = document.createElement(tag); if (cls) e.className = cls; if (host) host.append(e); return e }
const picture = (name, host, cls, first) => { const i = new Image(); i.alt = ''; i.decoding = 'async'; i.draggable = false; if (first) i.fetchPriority = 'high'; if (cls) i.className = cls; i.src = `pictures/${name}.webp`; if (host) host.append(i); return i }
/* Everything that is drawn in game units: x to the right, y up, the size of a unit comes from the style sheet. */
const put = (e, unit, left, top, w, h) => { e.style.left = `calc(var(--${unit})*${left})`; e.style.top = `calc(var(--${unit})*${-top})`; if (w) e.style.width = `calc(var(--${unit})*${w})`; if (h) e.style.height = `calc(var(--${unit})*${h})`; return e }
const part = (host, unit, name, left, top, w, h, first) => put(picture(name, host, '', first), unit, left, top, w, h)
const joint = (host, unit, x, y) => put(el('joint', host), unit, x, y)

/** A damped spring in closed form, the one the game uses. */
class Spring {
  constructor(x = 0) { this.x = x; this.v = 0 }
  to(target, f, z, dt) {
    const w = f * TAU, x = this.x - target, wd = w * Math.sqrt(1 - z * z), e = Math.exp(-z * w * dt), c = Math.cos(wd * dt), s = Math.sin(wd * dt), k = (this.v + z * w * x) / wd
    this.v = e * ((k * wd - z * w * x) * c - (x * wd + z * w * k) * s); this.x = target + e * (x * c + k * s); return this.x
  }
}


// ---- where things are ----
const road = $('#road'), across = $('#across'), hero = $('#here'), cafe = $('#there'), walk = $('#walk'), ottoBox = $('#otto'), table = $('#table'), slick = el('slick', null, 'div')
const at = { w: 0, h: 0, u: 90, o: 90, s: 90, grow: 1, mid: 0, start: 0, stick: 0, end: 1e6, tall: 0, table: 0, seat: 0, way: 0 }       // measured, in pixels
const me = { y: scrollY, v: 0, top: 0, foot: 0, far: 0, most: 0, sat: 0, down: 0, z: 0 }                // Otto and the scroll position
const lanes = [], SEAT = [1.66, .9]                                                              // where a snail sits, seen from the foot of the table, in units of a snail

function measure() {
  at.w = doc.clientWidth; at.h = innerHeight; const from = across.offsetTop                       // where the near pavement ends
  for (const l of lanes) { l.top = from + l.el.offsetTop; l.h = l.el.offsetHeight }
  at.u = lanes[0].h / 1.95; at.road = road.offsetHeight
  const w = walk.offsetWidth, left = walk.offsetLeft, css = getComputedStyle(table); at.o = w * .5 + 4; at.mid = left + w / 2; at.tall = at.o * 1.7
  at.grow = +css.getPropertyValue('--grow') || 1; at.s = at.o * at.grow; at.table = table.offsetLeft; at.seat = parseFloat(css.bottom) - at.u * .5 + at.s * SEAT[1]
  for (const l of lanes) { l.w = at.w / at.u; l.in = left / at.u; l.out = (left + w) / at.u }
  const rest = calm ? cafe.offsetHeight + at.u * .35 : at.u * .5; if (calm) walk.style.bottom = rest + 'px'
  at.start = from - at.u * .5 - at.tall; at.end = at.road - rest - at.tall; at.stick = parseFloat(getComputedStyle(ottoBox).top) || 0
  const way = trail.offsetHeight; if (at.way && way !== at.way) me.far *= way / at.way; at.way = way; me.drawn = -1
  scenes.forEach(s => { s.top = s.el === hero ? 0 : from + s.el.offsetTop; s.h = s.el.offsetHeight })
}


// ---- what is on the screen ----
const wet = $('.wet'), trail = $('.trail'), scenes = all('.scene').map(e => ({ el: e, par: all('.par', e).map(p => ({ el: p, k: +p.style.getPropertyValue('--p') })) }))
const near = new IntersectionObserver(list => { for (const e of list) if (e.isIntersecting) { e.target.classList.add('near'); near.unobserve(e.target); e.target.dispatchEvent(new Event('near')) } }, { rootMargin: '120% 0px' })
const seen = new IntersectionObserver(list => { for (const e of list) e.target.classList.toggle('on', e.isIntersecting) }, { rootMargin: '10% 0px' })
const said = new IntersectionObserver(list => { for (const e of list) if (e.isIntersecting) { e.target.classList.add('said'); said.unobserve(e.target) } }, { rootMargin: '0px 0px -12% 0px' })
for (const e of all('.scene, .lane, .deck.pave, .kerbside')) { near.observe(e); seen.observe(e) }
for (const e of all('.top .talk')) said.observe(e)
const visible = e => e.classList.contains('on')
const whenNear = (e, f) => e.classList.contains('near') ? f() : e.addEventListener('near', f, { once: true })


// ---- snails, with the parts and the springs they have in the game ----
class Snail {
  constructor(who, host) {
    this.who = who; this.size = 1; this.root = el('rig', host, 'div'); const skin = this.skin = joint(this.root, 'o', 0, 0), wide = who === 'otto' ? .41 : .49
    part(skin, 'o', who + '_body', -1.175, 1.229, 2.335, 1.355)
    this.eyes = [[.66, -.01, -.273], [.86, .05, -.213]].map(([x, ball, l], i) => {
      const stalk = joint(skin, 'o', x, 1); part(stalk, 'o', `${who}_eye${i}`, l, ...(who === 'otto' ? [.673, .53, .87] : [.742, .6, .94])); const b = joint(stalk, 'o', ball, .4)
      return { stalk, pupil: part(b, 'o', `${who}_pupil${i}`, -.122, .138, .245, .28), shut: part(b, 'o', who + '_lid_shut', -.205, .215, wide, .43), joy: part(b, 'o', who + '_lid_joy', -.205, .215, wide, .43), lid: '' }
    })
    this.face = joint(skin, 'o', .76, 1); this.mouth = joint(skin, 'o', .9, .7); part(this.mouth, 'o', who + '_mouth', -.146, .086, .27, .17)
    this.shell = joint(this.root, 'o', -.16, .34); part(this.shell, 'o', who + '_shell', -.7, 1.001, 1.375, 1.2)
    this.hand = joint(this.root, 'o', 0, 0)
    for (const e of this.eyes) e.shut.hidden = e.joy.hidden = true
    this.hop = new Spring; this.squash = new Spring; this.bulge = new Spring; this.tuck = new Spring; this.a = new Spring; this.b = new Spring
    this.t = rnd(0, 9); this.blink = 2; this.blinking = 0; this.stare = 0; this.gx = this.gy = 0; this.happy = 0; this.tucked = 0; this.roll = 0; this.tilt = 0; this.creep = 0; this.x = this.y = 0; this.flip = false; this.look = [1, 0]
    this.ready = Promise.all(all('img', this.root).map(i => i.decode().catch(() => 0)))
  }

  jump(p = 1) { this.hop.v = Math.max(this.hop.v, 3.2 * p); this.squash.v -= 2.4 * p; this.a.v += rnd(-240, 240) * p; this.b.v += rnd(-240, 240) * p }
  gulp(p = 1) { this.bulge.v += Math.min(3.2, 1.5 * p); this.happy = 1; this.squash.v += .8 }

  /** What he has gone back for so far. */
  wear(run) {
    for (const e of all('.worn', this.root)) e.remove()
    const on = (host, name, x, y, l, t, w, h, under) => { const i = part(host, 'o', name, x + l, y + t, w, h); i.className = 'worn'; if (under) host.prepend(i); return i }, o = 'otto'
    if (run >= 2) on(this.skin, o + '_bow', .83, .47, -.292, .197, .585, .395)
    if (run >= 4) on(this.face, 'item_glasses', 0, .4, -.575, .31, 1.03, .625)
    if (run >= 5) on(this.shell, 'item_umbrella', -.04, .86, -.879, .338, 1.605, .555)
    if (run >= 6) on(this.skin, 'item_mitt', -1.06, .05, -.529, .545, .995, .72)
    if (run >= 7) on(this.shell, 'item_cake', -.04, 1.06, -.44, .85, .88, 1.005)
    if (run >= 8) on(this.skin, 'item_mints', -1.34, .3, -.285, .421, .57, .525)
    if (run >= 3) run >= 9 ? on(this.hand, 'item_bouquet_big', 1.02, .4, -.244, 1.449, 1.38, 1.715) : on(this.hand, 'item_bouquet_small', 1.02, .4, -.22, .757, .87, .985)
  }

  step(dt) {
    this.t += dt * clock.k; this.happy *= Math.exp(-1.1 * dt); this.hop.to(0, 2.3, .42, dt); if (this.hop.x < 0) { this.hop.x = 0; if (this.hop.v < -1) this.squash.v -= this.hop.v * .6; this.hop.v = 0 }
    this.squash.to(0, 3.6, .28, dt); this.bulge.to(0, 4.2, .26, dt); this.tuck.to(this.tucked, 3.2, .55, dt)
    const k = 1 - Math.exp(-9 * dt), [x, y] = this.look; this.gx += (x - this.gx) * k; this.gy += (y - this.gy) * k
    this.a.to(this.gx * 13, 2.5, .3, dt); this.b.to(this.gx * 15, 2.1, .28, dt)
    this.stare -= dt; this.blink -= dt * clock.k; this.blinking -= dt; if (this.blink < 0) { this.blinking = .13; this.blink = Math.random() < .2 ? .22 : rnd(1.6, 4.8) }
  }

  draw(o = at.o) {
    const t = this.t, k = this.size, breath = Math.sin(t * 2.1) * .012, sq = clamp(this.squash.x * .14, -.16, .18), tuck = clamp(this.tuck.x, 0, 1.15), c = this.creep
    const move = (x, y) => `translate(${(x * o).toFixed(2)}px,${(-y * o).toFixed(2)}px)`
    this.root.style.transform = `translate3d(${this.x.toFixed(1)}px,${(-this.y - this.hop.x * .42 * o * k).toFixed(1)}px,0) rotate(${this.tilt.toFixed(2)}deg) scale(${((this.flip ? -1 : 1) * (1 + sq * .6 + c) * k).toFixed(4)},${((1 - sq + breath - c) * k).toFixed(4)})` + (this.roll ? move(-.1, .72) + ` rotate(${this.roll.toFixed(1)}deg)` + move(.1, -.72) : '')
    this.skin.style.transform = tuck > .01 ? move(-.16 * tuck, .1 * tuck) + ` scale(${Math.max(.02, 1 - tuck * .92).toFixed(3)},${Math.max(.02, 1 - tuck * .8).toFixed(3)})` : ''; this.skin.style.visibility = tuck > .95 ? 'hidden' : ''; this.hand.style.visibility = tuck > .4 ? 'hidden' : ''
    const wide = this.stare > 0 ? 1.1 : 1, glad = this.happy > .35 && this.stare <= 0, shut = this.blinking > 0 && this.stare <= 0, size = this.stare > 0 ? .72 : 1 + this.happy * .12
    this.eyes.forEach((e, i) => {
      e.stalk.style.transform = `rotate(${((i ? this.b.x : this.a.x) * .8).toFixed(2)}deg) scale(${wide})`
      const lid = glad ? 'joy' : shut ? 'shut' : ''; if (lid !== e.lid) { e.lid = lid; e.joy.hidden = lid !== 'joy'; e.shut.hidden = lid !== 'shut'; e.pupil.hidden = !!lid }
      if (!lid) e.pupil.style.transform = move(this.gx * .062, this.gy * .066) + ` scale(${size.toFixed(3)})`
    })
    this.face.style.transform = `rotate(${((this.a.x + this.b.x) * .4).toFixed(2)}deg)`; this.mouth.style.transform = `scale(${(1 + this.happy * .55).toFixed(3)},${(1 + this.happy * 1.1).toFixed(3)})`
    const b = clamp(this.bulge.x * .13, -.1, .16); this.shell.style.transform = `rotate(${(-Math.sin(t * 1.3) * .8 - sq * 20).toFixed(2)}deg) scale(${(1 + b).toFixed(4)},${(1 + b * .7 - breath * .5).toFixed(4)})`
    this.hand.style.transform = `rotate(${(-Math.sin(t * 1.7) * 1.2).toFixed(2)}deg)`
  }
}

const otto = new Snail('otto', ottoBox)
otto.root.hidden = true; otto.ready.then(() => { const s = $('img:not(.rig *)', ottoBox); if (s) s.remove(); otto.root.hidden = false })

/** Somewhere between a glance and a stare, in the direction of a point on the screen. */
function glance(s, x, y, px, py) { const dx = px - x, dy = y - py, d = Math.hypot(dx, dy) || 1, m = Math.max(d, 1.6 * at.o); return [dx / m * (s.flip ? -1 : 1), dy / m] }
const mouse = { x: 0, y: 0, t: -9 }; addEventListener('pointermove', e => { if (e.pointerType !== 'touch') { mouse.x = e.clientX; mouse.y = e.clientY; mouse.t = performance.now() / 1000 } }, { passive: true })


// ---- Otto on his way ----
const go = { phase: 0, rolling: 0, idle: 0, look: [.8, .1], foot: null, mood: 0 }

function follow(dt, now) {
  const y = scrollY, v = dt ? (y - me.y) / dt : 0; me.y = y; me.v += (v - me.v) * (1 - Math.exp(-dt * 12)); if (Math.abs(me.v) < 2) me.v = 0
  me.top = Math.min(Math.max(at.start - y, at.stick), at.end - y); me.foot = y + me.top + at.tall; if (go.foot === null) go.foot = me.foot
  const d = me.foot - go.foot; go.foot = me.foot; const s = d / (dt || 1), fast = Math.abs(s)
  // a snail in a real hurry stops crawling
  if (fast > 2500) go.rolling += dt; else if (fast < 900) go.rolling = Math.min(go.rolling, .12) - dt; go.rolling = clamp(go.rolling, 0, .5)
  const roll = go.rolling > .1; otto.tucked = roll ? 1 : 0
  if (roll) otto.roll += clamp(d / (at.o * .72) * 57.3, -50, 50); else if (otto.roll) { otto.roll = otto.roll % 360; const k = Math.exp(-9 * dt); otto.roll = Math.abs(otto.roll) > 180 ? otto.roll + (otto.roll > 0 ? 1 : -1) * 500 * dt : otto.roll * k; if (Math.abs(otto.roll) < .6 || Math.abs(otto.roll) >= 360) { otto.roll = 0; otto.jump(.5) } }
  go.phase += Math.min(Math.abs(d) / (at.o * .95) * TAU, dt * 20); go.mood += ((fast > 12 && !roll ? .085 : 0) - go.mood) * (1 - Math.exp(-dt * 7))
  otto.creep = Math.sin(go.phase) * go.mood; const lean = roll ? 0 : clamp(s / 700, -1, 1) * 11; otto.tilt += (lean - otto.tilt) * (1 - Math.exp(-dt * 8))
  // the eyes: you, the way, the traffic
  const hx = at.mid + otto.x + at.o * .76, hy = me.top + at.tall - otto.y - at.o * 1.4
  if (halted) otto.look = [.8, .1]; else if (now - mouse.t < 2.5) otto.look = glance(otto, hx, hy, mouse.x, mouse.y); else if (fast > 30) otto.look = [.45, s > 0 ? -.95 : .95]; else { go.idle -= dt; if (go.idle < 0) { go.idle = rnd(1.2, 3.4); go.look = Math.random() < .55 ? [rnd(.6, 1), rnd(-.5, .2)] : [rnd(-.6, .9), rnd(-.9, .8)] } otto.look = go.look }
  wetter(); layer()
}

/** What he leaves behind stays on the ground: down the pier, around the corner, up to the table. */
function wetter(all) {
  const end = at.way + at.o * .4, far = all ? end : clamp(me.foot + me.down - at.start - at.tall + 3, 0, end); me.far = Math.min(end, Math.max(me.far, far)); if (me.far === me.drawn) return
  me.drawn = me.far; const d = me.far - at.way; wet.style.transform = `translate3d(0,${d.toFixed(1)}px,0)`; wet.firstElementChild.style.transform = `translate3d(0,${(-d).toFixed(1)}px,0)`
}
/** Who is nearer covers who is farther away. On the pier above a lane he stands behind the heads of the riders, in the middle of it between the two rows. */
function layer() {
  const y = me.foot + me.down; let z = 5; for (const l of lanes) { const d = (y - l.top) / at.u; if (d > -1.7 && d < 1.78) z = d < .89 ? 1 : 3 }
  if (z !== me.z) { me.z = z; walk.style.zIndex = z }
}


// ---- traffic. Where the wheels sit and where the cargo falls out, from the drawings (art/web_scene.py) ----
const AIR = { rail: .5, water: .5, runway: .5, stars: .5 }                                       // who drives with the lights on has that much room around him in his picture
const CARS = {
  cargo_bike: { r: [-1.255, 2.12, 2.48, 2.04], l: [-1.225, 2.12, 2.48, 2.04], s: [['wheel', 1, 'w', -.465, .465, .93, .93, [[-.71, .355]], 1], ['wheel_small', 1, 'w', -.31, .31, .62, .62, [[.97, .21]], 1]], out: [.51, 1.1], says: 'ding', name: 'cargo bike', tap: 'TAP THE BIKE' },
  scooter: { r: [-1.185, 2.275, 2.285, 2.2], l: [-1.1, 2.275, 2.285, 2.2], s: [['wheel', 1, 'w', -.316, .316, .635, .635, [[-.56, .22], [.74, .22]], 0]], out: [-.71, 1.56], says: 'beep', name: 'scooter', tap: 'TAP THE SCOOTER' },
  bike_trailer: { r: [-1.295, 2.065, 2.335, 1.985], l: [-1.04, 2.065, 2.335, 1.985], s: [['wheel', 1, 'w', -.339, .339, .68, .68, [[.24, .235], [.91, .235]], 1], ['wheel_wagon', 1, 'w', -.362, .362, .725, .725, [[-.665, .255]], 0]], out: [-.66, 1.15], says: 'meep', name: 'bike with a trailer', tap: 'TAP THE TRAILER' },
  taxi: { r: [-1.195, 1.55, 2.41, 1.415], l: [-1.215, 1.55, 2.41, 1.415], s: [['wheel', 1, 'w', -.344, .344, .69, .69, [[-.62, .245], [.62, .245]], 0]], out: [-.84, .92], says: 'honk' },
  hatchback: { r: [-1.09, 1.71, 2.165, 1.62], l: [-1.075, 1.71, 2.165, 1.62], s: [['wheel', 1, 'w', -.321, .321, .645, .645, [[-.53, .22], [.53, .22]], 0]], out: [-.84, .92], says: 'beep' },
  van: { r: [-1.23, 2.16, 2.47, 2.04], l: [-1.24, 2.16, 2.47, 2.04], s: [['wheel', 1, 'w', -.344, .344, .69, .69, [[-.62, .245], [.58, .245]], 0]], out: [-.53, 1.7], says: 'honk' },
  steam_engine: { r: [-1.205, 1.79, 2.37, 1.805], l: [-1.165, 1.79, 2.37, 1.805], s: [['wheel', 1, 'w', -.39, .39, .78, .78, [[-.665, .285], [-.01, .285]], 0], ['wheel_small', 1, 'w', -.242, .242, .485, .485, [[.49, .155]], 0], ['rod', 2, 'rod', -.155, .155, .97, .31, [[-.565, .195]], 0]], out: [.07, 1.38], smoke: [.59, 1.7], crank: [.1, -.09], says: 'choo' },
  tram: { r: [-1.145, 1.865, 2.31, 1.85], l: [-1.165, 1.865, 2.31, 1.85], s: [['wheel', 1, 'w', -.268, .268, .535, .535, [[-.33, .165], [.33, .165]], 0]], out: [-.53, 1.48], says: 'ding' },
  mine_cart: { r: [-.92, 1.7, 2.16, 1.6], l: [-1.24, 1.7, 2.16, 1.6], s: [['wheel', 1, 'w', -.273, .273, .55, .55, [[-.33, .17], [.33, .17]], 0]], out: [-.48, 1.06], says: 'bonk' },
  tugboat: { r: [-1.175, 1.675, 2.38, 1.865], l: [-1.205, 1.675, 2.38, 1.865], s: [], out: [-.77, .8], smoke: [-.48, 1.68], says: 'toot' },
  swan_boat: { r: [-1.155, 1.66, 2.44, 1.86], l: [-1.285, 1.66, 2.44, 1.86], s: [], out: [-.16, .42], says: 'quack' },
  barge: { r: [-1.265, 1.32, 2.53, 1.52], l: [-1.265, 1.32, 2.53, 1.52], s: [], out: [-.16, .74], says: 'splash' },
  prop_plane: { r: [-1.26, 1.655, 2.48, 1.61], l: [-1.22, 1.655, 2.48, 1.61], s: [['prop', 2, 'prop', -.219, .727, .43, 1.455, [[1.032, .931]], 1], ['wheel', 1, 'w', -.321, .321, .645, .645, [[.42, .225]], 0], ['tailwheel', 1, 'w', -.199, .199, .4, .4, [[-.82, .115]], 0]], out: [-.62, 1.02], says: 'whirr' },
  jet: { r: [-1.25, 1.75, 2.5, 1.695], l: [-1.25, 1.75, 2.5, 1.695], s: [['wheel', 1, 'w', -.263, .263, .53, .53, [[-.52, .175], [.8, .175]], 0]], out: [-.76, .9], says: 'nyoom' },
  blimp: { r: [-1.245, 1.8, 2.495, 1.805], l: [-1.25, 1.8, 2.495, 1.805], s: [['prop', 2, 'prop', -.145, .339, .295, .68, [[-.63, .52]], 0]], out: [-.22, .56], says: 'pop' },
  rocket: { r: [-1.025, 1.72, 2.22, 1.575], l: [-1.195, 1.72, 2.22, 1.575], s: [['flame', 2, 'bob', -.454, .26, .635, .525, [[-.9, .76]], 1]], out: [.02, .36], says: 'vroom' },
  ufo: { r: [-1.26, 1.94, 2.625, 1.775], l: [-1.365, 1.94, 2.625, 1.775], s: [], out: [0, 1.05], says: 'boop' },
  moon_buggy: { r: [-1.145, 1.745, 2.315, 1.39], l: [-1.17, 1.745, 2.315, 1.39], s: [['wheel', 1, 'w', -.425, .425, .855, .855, [[-.66, .33], [.66, .33]], 0]], out: [-.72, 1.05], says: 'meep' }
}
const THINGS = {
  baguette: ['Baguette', 'One end is missing. Nobody saw anything.'], bike_bell: ['Bike Bell', 'Ding. That’s the whole item.'], newspaper: ['Newspaper', 'Headline: ROAD STILL THERE.'], lunchbox: ['Lunchbox', 'Contains one olive. Somebody was looking forward to it.'], helmet: ['Helmet', 'Fits a melon perfectly. Ask the melon.'],
  traffic_cone: ['Traffic Cone', 'Technically, you’re the one blocking the road now.'], fuzzy_dice: ['Fuzzy Dice', 'You rolled soft.'], spare_tire: ['Spare Tire', 'It was spare. Now somebody’s walking.'], coffee: ['Takeaway Coffee', 'Somebody called “Kriss” wants this back.'], air_freshener: ['Air Freshener', 'Scent: New Snail.'],
  suitcase: ['Suitcase', 'Stickers from eleven places, all with better traffic.'], pocket_watch: ['Pocket Watch', 'Runs slow. We like it.'], whistle: ['Conductor’s Whistle', 'Extremely loud. Nobody moved.'], coal: ['Lump of Coal', 'Either fuel or feedback.'], ticket: ['Return Ticket', 'Valid yesterday.'],
  anchor: ['Anchor', 'Explains the speed.'], rubber_duck: ['Rubber Duck', 'He’s the captain. Don’t make it weird.'], bottle: ['Message in a Bottle', '“Running late. Strong current. Start without me.”'], life_ring: ['Life Ring', 'A doughnut for emergencies.'], crab: ['Crab', 'Not cargo. This is just his stop.'],
  peanuts: ['Bag of Peanuts', 'Contains one (1) peanut.'], neck_pillow: ['Neck Pillow', 'Snails don’t have necks. He loves it.'], black_box: ['Black Box', 'It’s orange. Don’t ask.'], pilot_hat: ['Pilot’s Hat', 'Confidence, in hat form.'], perfume: ['Duty-Free Perfume', 'Notes of kerosene and hope.'],
  moon_rock: ['Moon Rock', 'A rock with a very good story.'], space_helmet: ['Space Helmet', 'Please breathe on the inside only.'], alien_ticket: ['Alien Parking Ticket', 'Issued 4,000 years ago. Still unpaid.'], star_jar: ['Jar of Stars', 'Don’t shake it. They were asleep.'], tiny_planet: ['Tiny Planet', 'Somebody lives there. They’re late too.']
}
const SHELVES = Object.keys(THINGS), WAYS = {
  bike: { v: [1.5, 2.3], worth: 1, bob: (t, c) => [Math.abs(Math.sin(t * 5)) * .022 * c.go, 0] },
  road: { v: [2.3, 3.3], worth: 12, bob: (t, c) => [Math.sin(t * 19) * .008 * (.4 + c.go), 0] },
  rail: { v: [2.2, 3.0], worth: 150, bob: (t, c) => [Math.abs(Math.sin(c.x * 2.1)) * .02 * c.go, 0] },
  water: { v: [1.0, 1.6], worth: 2400, bob: t => [Math.sin(t * 1.7) * .05 - .04, Math.sin(t * 1.3 + 1) * 2.2] },
  runway: { v: [2.8, 4.4], worth: 36000, bob: (t, c) => c.name === 'blimp' ? [Math.sin(t * 1.5) * .06 + .06, Math.sin(t * 1.1) * 1.6] : [Math.sin(t * 23) * .008 * c.go, 0] },
  stars: { v: [2.1, 3.4], worth: 500000, bob: (t, c) => c.name === 'moon_buggy' ? [Math.abs(Math.sin(t * 2.2)) * .12 * c.go, Math.sin(t * 2.2) * 2 * c.go] : [Math.sin(t * 1.9) * .08 + .08, Math.sin(t * 1.4) * 2.4] }
}
const ROWS = [{ y: .17, dir: -1 }, { y: 1.06, dir: 1 }]                                        // the near row drives left, towards the crossing

class Car {
  constructor(lane, name, row, n) {
    const spec = CARS[name], left = row.dir < 0, box = left ? spec.l : spec.r, air = AIR[lane.name] || 0; this.sheet = [box[0] - air, box[1] + air, box[2] + air * 2, box[3] + air * 2]; Object.assign(this, { lane, name, row, n, spec, dir: row.dir, half: box[2] / 2 - .12, v: 0, go: 0, wow: 0, waits: 0, sulk: rnd(3, 6) }); this.v0 = rnd(...lane.way.v); this.fill()
    this.hop = new Spring; this.squash = new Spring; this.lean = new Spring
    const e = this.el = el('car ' + (left ? 'front' : 'back'), lane.box, 'div'); e.style.setProperty('--row', row.y)
    if (!'water stars'.includes(lane.name) && name !== 'blimp') { const s = el('shade', e); put(s, 'u', box[0] + .16, .09, box[2] - .3, .2) }
    const b = this.body = el('joint', e), side = left ? 'l' : 'r'; this.turning = []
    const sprite = ([p, both, kind, l, t, w, h, places]) => places.forEach(([x, y]) => { const i = part(b, 'u', `part_${name}_${p}${left && both > 1 ? '_l' : ''}`, left ? -(x + l + w) : x + l, y + t, w, h); i.style.transformOrigin = `${(left ? (l + w) / w : -l / w) * 100}% ${t / h * 100}%`; this.turning.push({ i, kind, r: w / 2 }) })
    spec.s.filter(s => s[8]).forEach(sprite)
    this.still = part(b, 'u', `car_${name}_${side}`, ...this.sheet); this.still.className = 'calm'; this.side = side
    this.out = [left ? -spec.out[0] : spec.out[0], spec.out[1]]; this.top = box[1]; this.box = box; this.left = left
    this.wowed = el('', b, 'span')
    spec.s.filter(s => !s[8]).forEach(sprite)
    const hit = this.hit = el('hit', e, lane.open ? 'button' : 'div'); put(hit, 'u', box[0] + .08, box[1] - .05, box[2] - .16, box[3] - .05); if (lane.open) { hit.type = 'button'; hit.tabIndex = -1; hit.setAttribute('aria-hidden', 'true') }
    hit.addEventListener('click', ev => this.startle(ev.detail === 0))
    e.style.visibility = 'hidden'                                                             // no wheels without a vehicle
    this.still.decode().catch(() => 0).then(() => { e.style.visibility = ''; return loaded }).then(() => this.face())
  }
  /** The startled picture. It arrives after everything that can be seen already. */
  face() { if (!this.surprise) { this.surprise = part(this.wowed, 'u', `car_${this.name}_${this.side}_wow`, ...this.sheet); this.surprise.className = 'wow' } return this.surprise.decode().catch(() => 0) }
  get x() { return this.s * this.dir }
  fill() { this.cargo = this.lane.name === 'bike' ? 2 : 4 }

  startle(byKey) {
    if (this.wow > .25) return
    const l = this.lane, first = this.called; this.wow = 1.3; this.face().then(() => { if (this.wow > 0) this.el.classList.add('startled') }); this.hop.v = 3.4; this.squash.v -= 2; l.wake(); word(l, this, CARS[this.name].says)
    if (first) { l.leave(this); this.hold = 1.4; if (!this.cargo) this.cargo = 1 }                  // whoever was called has brought something
    const n = Math.min(this.cargo, first || l.name === 'bike' ? 1 : 1 + (Math.random() * 2.4 | 0)); this.cargo -= n; for (let i = 0; i < n; i++) l.toss(this, i, n, first)
    if (first) toy.opened(byKey); if (calm) later(1.2, () => { this.wow = 0; this.el.classList.remove('startled') })
  }

  draw(t) {
    const u = at.u, [y, turn] = calm ? [0, 0] : this.lane.way.bob(t + this.n * 1.9, this), sq = clamp(this.squash.x * .12, -.14, .16), px = this.x * u
    this.el.style.transform = `translate3d(${px.toFixed(1)}px,0,0)`
    this.body.style.transform = `translate3d(0,${(-(y + Math.max(0, this.hop.x) * .42) * u).toFixed(2)}px,0) rotate(${(turn + this.lean.x).toFixed(2)}deg) scale(${(1 + sq * .7).toFixed(3)},${(1 - sq).toFixed(3)})`
    for (const p of this.turning) {
      if (p.kind === 'w') { const a = this.x / p.r * 57.3; if (a !== p.a) { p.a = a; p.i.style.transform = `rotate(${a.toFixed(1)}deg)` } }
      else if (p.kind === 'rod') { const a = Math.abs(this.x) / .39, [cx, cy] = this.spec.crank, c = Math.cos(a), s = Math.sin(a); p.i.style.transform = `translate(${((cx * c + cy * s - cx) * this.dir * u).toFixed(2)}px,${(-(cy * c - cx * s - cy) * u).toFixed(2)}px)` }
      else if (p.kind === 'prop') p.i.style.transform = `scaleY(${Math.cos(t * 31 + this.n).toFixed(3)})`
      else p.i.style.transform = `scale(${(.9 + Math.sin(t * 37 + this.n) * .13).toFixed(3)},${(.96 + Math.sin(t * 23) * .08).toFixed(3)})`
    }
  }
}

class Lane {
  constructor(e, n) {
    this.el = e; this.n = n; this.name = e.dataset.lane; this.way = WAYS[this.name]; this.open = n === 0; this.loot = []; this.things = SHELVES.slice(n * 5, n * 5 + 5); this.calmed = 0; this.names = Object.keys(CARS).slice(n * 3, n * 3 + 3)
    lanes.push(this); whenNear(e, () => this.build())
  }

  build() {
    this.box = el('traffic', this.el, 'div'); if (!this.w) measure()
    this.rows = ROWS.map((r, k) => {
      const n = Math.max(3, Math.round((this.w + 4) / (k ? 6.4 : 5.6))), a = r.dir > 0 ? -1.7 : -(this.w + 1.7), b = r.dir > 0 ? this.w + 1.7 : 1.7, row = { ...r, a, b, cars: [] }
      for (let i = 0; i < n; i++) { const c = new Car(this, this.names[(i + k * 2 + this.n) % 3], r, i + k * 3); c.s = b - (i + .35 + (k ? .3 : 0)) * (b - a) / n; row.cars.push(c) }
      return row
    })
    if (calm) this.park()
    for (const c of this.rows.flatMap(r => r.cars)) c.draw(0)
  }

  /** With reduced motion the traffic has simply stopped, which is also true to life. */
  park() {
    let x = this.out + .35; for (const c of this.rows[0].cars) { c.s = -(x + c.half); x += c.half * 2 + .55; c.el.hidden = c.x - c.half > this.w + .5 }
    x = this.w * .62; for (const c of this.rows[1].cars) { c.s = x; x += c.half * 2 + .8; c.el.hidden = c.x - c.half > this.w + .5 }
  }

  step(dt, t) {
    if (halted && this.calmed > 2) return                                                       // everybody stands, nothing is in the air any more
    const foot = me.foot - this.top, u = at.u, down = me.v > 0 ? me.v * .4 : 0, up = me.v < 0 ? -me.v * .4 : 0, cross = this.out - this.in + .5; let moves = this.loot.some(l => !l.down)
    this.closed = foot > -(u * .3 + down) && foot < this.h + u * .2 + up && !(me.sat && this.n === 5); this.inside = foot > 0 && foot < this.h
    for (const r of this.rows) {
      const w = this.w; if (r.dir > 0) r.b = w + 1.7; else r.a = -(w + 1.7)
      const line = r.dir > 0 ? this.in - .2 : -(this.out + .24), on = c => c.s + c.half > line + .15 && c.s - c.half < line + cross, busy = halted && r.cars.some(on); let ahead = 1e9
      for (const c of r.cars) {
        const nose = c.s + c.half; let gap = ahead - nose; const stops = (this.closed || c.called || halted) && nose < line + .15; if (stops) gap = Math.min(gap, line - nose); if (c.hold > 0) { c.hold -= dt; gap = 0 }
        const free = c.called ? 7.5 : (this.closed || halted) && nose > line && c.s - c.half < line + cross ? Math.max(c.v0, 4.5) : c.v0, want = halted && !c.called && (stops || !busy) ? 0 : Math.min(free, Math.sqrt(18 * Math.max(0, gap - .01)))       // at STOP they brake, except on the crossing
        const dv = clamp(want - c.v, -26 * dt, 4.2 * dt); c.v = Math.max(0, c.v + dv); if (c.v < .03 && want < .06) c.v = 0
        c.lean.to(clamp(-dv / (dt || 1) * .14, -2.4, 2.8) * -r.dir * (this.name === 'water' ? .3 : 1), 3, .4, dt); c.go = clamp(c.v / 1.5, 0, 1); c.s += c.v * dt; ahead = c.s - c.half - .3; if (c.v || c.wow > 0 || c.called && !c.waiting) moves = true
        if (c.wow > 0) { c.wow -= dt; if (c.wow <= 0) c.el.classList.remove('startled') }
        c.hop.to(0, 2.3, .42, dt); if (c.hop.x < 0) { c.hop.x = 0; if (c.hop.v < -1) c.squash.v -= c.hop.v * .5; c.hop.v = 0 } c.squash.to(0, 3.6, .28, dt)
        if (c.called && c.v === 0 && !c.waiting && gap < .3) { c.waiting = true; toy.waits(c) }
        // whoever is first in the queue has something to say after a while
        if (stops && !halted && c.v === 0 && !c.called && c === r.cars.find(q => q.s + q.half < line + .15) && c.x < w) { c.sulk -= dt; if (c.sulk < 0) { c.sulk = rnd(5, 9); c.hop.v = 1.2; word(this, c, c.spec.says, .8); if (this.inside) otto.stare = .5 } }
        c.draw(t)
      }
      const f = r.cars[0]; if (f.s - f.half > r.b && r.cars.length > 1) { r.cars.shift(); const last = r.cars[r.cars.length - 1]; f.s = Math.min(r.a, last.s - last.half - f.half - rnd(.9, 3.2)); f.v = f.v0 = rnd(...this.way.v); f.fill(); r.cars.push(f) }
    }
    for (const l of this.loot) if (!l.down) this.fall(l, dt)
    if (this.hand) { const c = this.handFor; this.hand.style.transform = `translate3d(${((c.x + .1) * u).toFixed(1)}px,${(-(1.15 + Math.abs(Math.sin(t * 4)) * .16) * u).toFixed(1)}px,0)` }
    this.calmed = halted && !moves ? this.calmed + dt : 0; if (!halted) this.smoke(dt)
  }
  wake() { this.calmed = 0 }

  /** The hand over the one who has been called, and the end of that. */
  beckon(c) { if (this.hand) this.hand.remove(); this.hand = picture('ic_hand', this.box, 'pointer'); this.handFor = c; const h = c.hit; h.tabIndex = 0; h.removeAttribute('aria-hidden'); h.setAttribute('aria-label', `A ${c.spec.name} is waiting. Open it.`) }
  leave(c) { c.called = c.waiting = false; if (this.hand) this.hand.remove(); this.hand = null; const h = c.hit; if (h.tabIndex === 0) { h.tabIndex = -1; h.setAttribute('aria-hidden', 'true'); h.removeAttribute('aria-label') } }

  /** The engine smokes. So does the tugboat, but less. */
  smoke(dt) {
    this.puff = (this.puff || 0) - dt; if (this.puff > 0) return; this.puff = .42
    for (const r of this.rows) for (const c of r.cars) if (c.spec.smoke && c.x > -1 && c.x < this.w + 1 && (c.v > .1 || Math.random() < .3)) {
      const i = picture('fx_puff_' + pick('abc'), this.box, 'puff ' + (r.dir < 0 ? 'front' : 'back')), x = (c.x + c.spec.smoke[0] * r.dir) * at.u, y = -(r.y + c.spec.smoke[1]) * at.u, d = -r.dir * rnd(.2, .5) * at.u, s = rnd(.8, 1.15)
      i.animate([{ transform: `translate(${x}px,${y}px) scale(.2)`, opacity: .95 }, { transform: `translate(${x + d}px,${y - at.u * .5}px) scale(${s * .8})`, opacity: .9, offset: .5 }, { transform: `translate(${x + d * 2.2}px,${y - at.u * .95}px) scale(${s})`, opacity: 0 }], { duration: 1500, easing: 'ease-out' }).onfinish = () => i.remove()
    }
  }

  toss(car, i, n, first) {
    const id = pick(this.things), l = { id, x: car.x + car.out[0], y: car.row.y + car.out[1], vx: (i - (n - 1) / 2) * .9 + rnd(-.5, .5) + (first ? 1.7 : 0), vy: rnd(3.6, 4.9), turn: rnd(-30, 30), spin: rnd(-260, 260), floor: rnd(.02, .24), jumps: 0 }
    if (l.x < this.out + 1) l.vx = Math.abs(l.vx) + .5; if (l.x > this.w - 1) l.vx = -Math.abs(l.vx) - .5
    const e = l.el = el('loot', this.box, this.open ? 'button' : 'div'); picture(id, e); if (this.open) { e.type = 'button'; e.setAttribute('aria-label', `Pick up: ${THINGS[id][0]}`) }
    e.addEventListener('click', ev => this.take(l, ev.detail === 0)); e.addEventListener('pointerenter', ev => { if (ev.pointerType === 'mouse' && (l.down || l.jumps) && l !== this.first) this.take(l) }); this.loot.push(l); if (this.loot.length > 14) this.drop(this.loot.find(q => q !== this.first && q !== l))
    if (first) { this.first = l; news(`${THINGS[id][0]} on the road. Pick it up.`) }
    if (calm) { l.x = clamp(l.x + rnd(-.5, .9), this.out + .5, this.w - .5); l.y = l.floor; l.turn = rnd(-20, 20); l.down = true; this.lay(l) }
  }

  fall(l, dt) {
    l.vy -= 15 * dt; l.y += l.vy * dt; l.x = clamp(l.x + l.vx * dt, .45, this.w - .45); l.turn += l.spin * dt
    if (l.y < l.floor && l.vy < 0) { l.y = l.floor; l.jumps++; if (l.jumps > 2) { l.down = true; l.el.classList.add('down') } else { l.vy *= -.36; l.vx *= .5; const rest = clamp((l.turn % 360 + 540) % 360 - 180, -34, 34); l.spin = (rest - ((l.turn % 360 + 540) % 360 - 180)) / Math.max(.12, l.vy / 7.5); if (l.jumps === 2) l.vy = Math.max(l.vy, .8) } }
    if (l.down) l.turn = clamp((l.turn % 360 + 540) % 360 - 180, -34, 34); this.lay(l)
  }
  lay(l) { l.el.style.transform = `translate3d(${(l.x * at.u).toFixed(1)}px,${(-l.y * at.u).toFixed(1)}px,0) rotate(${l.turn.toFixed(1)}deg)` }
  drop(l) { l.el.remove(); this.loot = this.loot.filter(q => q !== l) }

  take(l, byKey) {
    if (l.taken) return; l.taken = true; const b = l.el.getBoundingClientRect(), pay = Math.max(1, Math.round(this.way.worth * (1 + .02 * fined.size))), first = l === this.first, total = lettuce + pay; if (first) this.first = null; this.drop(l); this.wake()
    worth(b.left + b.width / 2, b.top, pay); fly(l.id, b, () => earn(pay)); if (first) toy.picked(byKey, total)
  }
}

/** HONK. */
function word(lane, car, name, size = 1) {
  if (!name) return; const w = picture('w_' + name, lane.box, 'word'), x = car.x * at.u, y = -(car.row.y + car.top + .02) * at.u, r = rnd(-9, 9), to = (dy, s, q) => `translate(${x.toFixed(0)}px,${(y - dy * at.u).toFixed(0)}px) scale(${s * size}) rotate(${q}deg)`
  if (calm) { w.style.transform = to(.1, 1, 0); later(1.1, () => w.remove()); return }
  w.animate([{ transform: to(-.3, .1, r * 2), opacity: 0, easing: 'cubic-bezier(.2,.9,.4,1)' }, { transform: to(.16, 1.18, r), opacity: 1, offset: .18, easing: 'ease-out' }, { transform: to(.1, 1, r), opacity: 1, offset: .32 }, { transform: to(.18, 1, r), opacity: 1, offset: .75 }, { transform: to(.5, .9, r), opacity: 0 }], { duration: 1150 }).onfinish = () => w.remove()
}


// ---- lettuce ----
const air = el('air', document.body, 'div'), purse = $('#purse'), count = $('#purse b'), news = t => { $('#news').textContent = t }; let lettuce = 0, shown = 0
air.setAttribute('aria-hidden', 'true')
function fly(id, b, done) {
  if (calm) return done()
  const g = picture(id, air, 'ghost'), x0 = b.left + b.width / 2, y0 = b.top + b.height / 2, x1 = at.mid + otto.x - at.o * .16, y1 = me.top + at.tall - otto.y - at.o * .8, up = Math.min(150, 50 + Math.abs(x1 - x0) * .3), K = [], s = Math.min(b.width, at.u); g.style.width = g.style.height = s + 'px'
  for (let i = 0; i <= 10; i++) { const k = i / 10, e = k * k * (1.6 - .6 * k); K.push({ transform: `translate(${(mix(x0, x1, e) - s / 2).toFixed(1)}px,${(mix(y0, y1, e) - Math.sin(k * Math.PI) * up - s / 2).toFixed(1)}px) scale(${(k < .25 ? 1 + k : mix(1.25, .2, (k - .25) / .75)).toFixed(3)}) rotate(${(k * 200).toFixed(0)}deg)` }) }
  g.animate(K, { duration: 380 + Math.min(380, Math.hypot(x1 - x0, y1 - y0) * .45) }).onfinish = () => { g.remove(); otto.gulp(); done() }
}
function worth(x, y, n) {
  const w = el('worth', air, 'b'); w.textContent = '+' + many(n); const p = dy => `translate(${x.toFixed(0)}px,${(y + dy).toFixed(0)}px) translateX(-50%)`
  if (calm) { w.style.transform = p(-10); later(1, () => w.remove()); return }
  w.animate([{ transform: p(10) + ' scale(.4)', opacity: 0 }, { transform: p(-16) + ' scale(1.15)', opacity: 1, offset: .2 }, { transform: p(-30) + ' scale(1)', opacity: 1, offset: .65 }, { transform: p(-56), opacity: 0 }], { duration: 1000, easing: 'ease-out' }).onfinish = () => w.remove()
}
function earn(n) {
  lettuce += n; purse.hidden = false; if (!calm) purse.animate([{ transform: 'scale(1)' }, { transform: 'scale(1.16) rotate(-2deg)' }, { transform: 'scale(1)' }], { duration: 260, easing: 'ease-out' })
  if (calm || shown === lettuce - n && n < 3) { shown = lettuce; count.textContent = many(lettuce); return }
  const from = shown, t0 = performance.now(), f = t => { const k = clamp((t - t0) / 420, 0, 1); shown = Math.round(mix(from, lettuce, k * (2 - k))); count.textContent = many(shown); if (k < 1) requestAnimationFrame(f) }; requestAnimationFrame(f)
}


// ---- the button ----
const FONT = Object.fromEntries('A ehhvhhh B uhhuhhu C ehggghe D uhhhhhu E vgguggv F vgguggg G ehgnhhf H hhhvhhh I e44444e J 72222ic K hikokih L ggggggv M hrllhhh N hhpljhh O ehhhhhe P uhhuggg Q ehhhlid R uhhukih S fgge11u T v444444 U hhhhhhe V hhhhha4 W hhhllla X hha4ahh Y hhha444 Z v1248gv 0 ehjlphe 1 4c4444e 2 eh1248v 3 v2421he 4 26aiv22 5 vgu11he 6 68guhhe 7 v124888 8 ehhehhe 9 ehhf12c . 00000cc , 0000c48 ! 4444404 ? eh12404 : 0cc0cc0 \' c480000 ( 2488842 ) 8422248 - 000v000'.split(' ').reduce((l, s, i, a) => (i % 2 || l.push([s, [...a[i + 1]].map(c => parseInt(c, 32))]), l), []))
const IDLE = ['WAIT', 'WAIT, BUT NICELY', 'YOUR PRESS HAS BEEN NOTED', 'PRESSING HARDER DOES NOT HELP', '(IT HELPS)', 'THANK YOU FOR HOLDING', 'YOU ARE NUMBER 1 IN THE QUEUE', 'THE QUEUE IS YOU', 'THIS BUTTON IS CONNECTED', 'WE CHECKED', 'LOOK BOTH WAYS. THEN LOOK AGAIN', 'A SNAIL IS NOT A VEHICLE', 'ESTIMATED WAIT: YES', 'PLEASE DO NOT FEED THE PIGEONS', 'THE PIGEONS WORK HERE']
const GREEN = ['GREEN! SORT OF', 'TRAFFIC!', 'HERE THEY COME', 'NOT YET THOUGH'], TEMPT = ['THE REAL ONE IS BIGGER', 'THE REAL ONE HAS SIX LANES', 'THIS IS THE SMALL ONE', 'THE REAL ONE HAS A TORTOISE', 'THERE IS A YELLOW BUTTON FOR THAT']

const toy = (() => {
  const host = $('#toy'), old = $('.still', host), box = el('bt', host, 'div'), P = (n, l, t, w, h) => part(box, 'b', n, l, t, w, h, true)
  P('bt_pole', -.4125, -.7775, .8267, 2.7467); P('bt_box', -1.3625, 1.9225, 2.7267, 3.3067)
  const face = put(el('face', box, 'canvas'), 'b', -1, 1.6, 2, 2.56), g = face.getContext('2d'), walls = {}, domes = {}
  for (const c of ['red', 'amber', 'green']) { walls[c] = P('bt_wall_' + c, -.71, .65, 1.42, 1.31); walls[c].className = 'light' }
  const knob = put(el('knob', box, 'button'), 'b', -.71, .755, 1.42, 1.29); knob.type = 'button'; knob.setAttribute('aria-label', 'Crosswalk button. Press it until the light turns green.')
  for (const c of ['red', 'amber', 'green']) { domes[c] = picture('bt_dome_' + c, knob, 'light', true) }
  const hand = picture('ic_hand', box, 'tapper', true); put(hand, 'b', .30, -.16, .66); hand.hidden = true
  box.hidden = true; let shownLight = ''
  const light = c => { if (c === shownLight) return; shownLight = c; for (const k in walls) { walls[k].classList.toggle('lit', k === c); domes[k].classList.toggle('lit', k === c) } }; light('red')

  const T = { fill: 0, ring: 0, presses: 0, greens: 0, sold: 0, state: 'fill', since: 0, last: -9, leaves: 0 }, down = new Spring, sq = new Spring, tilt = new Spring
  const turn = s => { T.state = s; T.since = performance.now() }                                // fill: press. green, called: somebody is coming. wait: open it. loot: pick it up
  const led = { text: '', off: 0, still: true, queue: [], age: 0, seen: null, blink: 0 }
  const wide = s => s.length * 6 - 1
  const show = (text, blink = 0) => { led.queue = []; set(text, blink) }, then = text => led.queue.push(text)
  const set = (text, blink = 0) => { led.text = text; led.age = 0; led.blink = blink; led.still = wide(text) <= 42; led.off = led.still ? Math.round((42 - wide(text)) / 2) : 0; led.seen = null; if (calm) led.words = text.split(' ') }

  // ---- the display and the ring are drawn ----
  let b = 0, ratio = 1, unlit = null
  function fit() { const w = face.offsetWidth / 2; if (!w) return; const r = Math.min(devicePixelRatio || 1, 2.5); if (Math.abs(w - b) < .5 && r === ratio) return; b = w; ratio = r; face.width = Math.round(b * 2 * r); face.height = Math.round(b * 2.56 * r); unlit = null; led.seen = null }
  const X = x => (x + 1) * b * ratio, Y = y => (1.6 - y) * b * ratio, D = 1.74 / 42
  const dots = (ctx, f, color) => { const r = D * b * ratio * .42; ctx.fillStyle = color; ctx.beginPath(); for (let c = 0; c < 42; c++) for (let j = 0; j < 7; j++) if (f(c, j)) { const x = X(-.87 + (c + .5) * D), y = Y(1.25 + (3 - j) * D); ctx.moveTo(x + r, y); ctx.arc(x, y, r, 0, TAU) } ctx.fill() }
  const bit = (s, c, j) => { if (c < 0 || c >= s.length * 6) return 0; const f = FONT[s[c / 6 | 0]], k = c % 6; return f && k < 5 ? f[j] >> (4 - k) & 1 : 0 }
  function paint(t) {
    if (!b) fit(); if (!b) return
    const off = Math.round(led.off), dark = led.blink && led.age * led.blink % 2 > 1.3, chase = T.state === 'green' ? t * 2.2 : 0, key = [led.text, off, dark, T.ring.toFixed(2), chase.toFixed(2)].join(); if (key === led.seen) return; led.seen = key
    if (!unlit) { unlit = document.createElement('canvas'); unlit.width = face.width; unlit.height = face.height; dots(unlit.getContext('2d'), () => 1, 'rgba(255,183,43,.11)') }
    g.clearRect(0, 0, face.width, face.height); g.drawImage(unlit, 0, 0); if (!dark) dots(g, (c, j) => bit(led.text, c - off, j), '#ffb72b')
    const n = 36, r = Math.min(.060, 2.45 / n * .78)
    for (let i = 0; i < n; i++) {
      const a = (90 - 360 * (i + .5) / n) / 360 * TAU, x = X(Math.cos(a) * .832), y = Y(.03 + Math.sin(a) * .784), k = r * b * ratio, up = i < T.ring * n - .01, on = T.state === 'green' ? ((t * 2.2 - i / n) % .34 + .34) % .34 < .22 : up
      g.fillStyle = '#2b1a3f'; g.beginPath(); g.arc(x, y + k * .2, k * 1.36, 0, TAU); g.fill(); g.fillStyle = on ? T.state === 'green' ? '#7be86a' : '#ffd24a' : '#3a3c66'; g.beginPath(); g.arc(x, y, k, 0, TAU); g.fill()
      g.fillStyle = on ? 'rgba(255,255,255,.9)' : 'rgba(255,255,255,.18)'; g.beginPath(); g.arc(x - k * .3, y - k * .34, k * .28, 0, TAU); g.fill()
    }
  }

  // ---- what it does ----
  const need = () => 10 + Math.min(T.greens, 3) * 2
  function press() {
    down.v += 16; sq.v += 1.5; tilt.v += rnd(-16, 16); hand.hidden = true; if (halted) { if (led.text !== 'STOPPED') show('STOPPED'); if (calm) paint(0); return }
    T.presses++; T.last = clock.t; if (T.presses === 60) cite('Button Abuse', 'Sixty presses, on a display model.')
    if (T.state !== 'fill') { if (T.state === 'wait' && led.still) show(led.text, 6); return }
    T.fill = Math.min(1, T.fill + 1 / need()); light('amber')
    if (T.greens === 0) { if (T.presses === 1) show('AGAIN'); if (T.presses === 3) show('GOOD. MORE.') } else if (T.presses % 5 === 0 && led.queue.length < 1) (led.still ? show : then)(pick(IDLE))
    if (T.fill >= .999) green()
  }
  function green() {
    turn('green'); T.greens++; light('green'); show(T.greens === 1 ? 'GREEN!' : pick(GREEN)); spark(); tilt.v += 30; if (calm) T.ring = 1
    later(1.3, () => { if (T.state === 'fill') return; if (T.state === 'green') turn('called'); T.fill = 0; light('red') })
    const l = lanes[0], r = l.rows && l.rows[0]; if (!r) return
    if (l.el.getBoundingClientRect().bottom > innerHeight) l.el.scrollIntoView({ block: 'nearest' })                       // in a low window the road lies below the edge. Nobody would see who comes, and far enough down nobody would come
    const line = l.out + .24; let c = r.cars.filter(q => q.x - q.half > line + .4).sort((p, q) => p.x - q.x)[0]
    if (calm) { c = r.cars[0]; c.called = true; later(.6, () => waits(c)); return }
    if (!c) { c = r.cars[r.cars.length - 1]; c.s = -(l.w + 1.5) } if (c.x > l.w + 1.6) c.s = -(l.w + 1.6); c.called = true; c.v = Math.max(c.v, 3.5); l.wake()
  }
  function waits(c) {
    if (!c.called) return; turn('wait'); const l = c.lane; T.greens === 1 ? show('TAP IT') : (calm ? show : then)(c.spec.tap); c.squash.v += 1
    l.beckon(c); news(`Green. A ${c.spec.name} has pulled up.`); if (calm) l.hand.style.transform = `translate(${((c.x + .1) * at.u).toFixed(1)}px,${(-1.2 * at.u).toFixed(1)}px)`
    clearTimeout(T.leaves); const off = () => { if (!c.called) return; if (halted) { T.leaves = later(10, off); return } l.leave(c); turn('fill'); show('IT LEFT. THEY DO THAT') }; T.leaves = later(40, off)
  }
  function opened(byKey) { clearTimeout(T.leaves); turn('loot'); show('PICK UP'); if (byKey) later(calm ? .1 : .9, () => { const l = lanes[0].first; l && l.el.focus() }) }
  function picked(byKey, total) {
    turn('fill'); T.fill = 0; T.sold++; light('red'); news(`Lettuce: ${many(total)}.`); if (byKey) knob.focus()
    show(T.sold === 1 ? 'NOW SPEND IT' : pick(['GOOD', 'AGAIN', 'LETTUCE'])); then(TEMPT[(T.sold - 1) % TEMPT.length]); if (T.sold > 1) then('PRESS')
    if (!calm && !halted) later(1.6, () => $('#play').animate([{ transform: 'none' }, { transform: 'rotate(-2.5deg) scale(1.04)' }, { transform: 'rotate(2deg) scale(1.05)' }, { transform: 'rotate(-1.2deg) scale(1.03)' }, { transform: 'none' }], { duration: 700, easing: 'ease-in-out' }))
  }
  /** Whatever happens out there: the button never waits for something that will not come. */
  function mind() {
    const l = lanes[0], s = T.state, old = (performance.now() - T.since) / 1000; if (s === 'fill' || old < 1) return
    if (s === 'loot' ? l.first && l.loot.includes(l.first) : s === 'wait' ? l.hand && l.handFor.called : old < 15) return
    if (l.rows) for (const c of l.rows[0].cars) if (c.called) l.leave(c); l.first = null; clearTimeout(T.leaves); turn('fill'); T.fill = 0; light('red'); show('IT LEFT. THEY DO THAT')
  }
  function spark() {
    if (calm) return; for (let i = 0; i < 9; i++) { const a = i / 9 * TAU + rnd(0, .5), s = picture(i % 2 ? 'fx_spark' : 'fx_star', box, 'spark'), r = rnd(1.3, 1.9) * b; s.animate([{ transform: 'translate(-50%,-50%) scale(.1)', opacity: 1 }, { transform: `translate(calc(-50% + ${(Math.cos(a) * r).toFixed(0)}px),calc(-50% + ${(Math.sin(a) * r).toFixed(0)}px)) scale(1) rotate(${rnd(-90, 90).toFixed(0)}deg)`, opacity: 1, offset: .6 }, { transform: `translate(calc(-50% + ${(Math.cos(a) * r * 1.15).toFixed(0)}px),calc(-50% + ${(Math.sin(a) * r * 1.15 + 20).toFixed(0)}px)) scale(.1)`, opacity: 0 }], { duration: 750, easing: 'cubic-bezier(.1,.8,.4,1)' }).onfinish = () => s.remove() }
  }
  let holding = 0; const stop = () => { clearTimeout(holding); holding = 0 }, hold = () => { press(); holding = setTimeout(hold, 210) }
  knob.addEventListener('pointerdown', e => { if (e.button) return; press(); stop(); holding = setTimeout(hold, 420) }); for (const n of ['pointerup', 'pointercancel', 'pointerleave', 'blur']) knob.addEventListener(n, stop); addEventListener('pointerup', stop)
  knob.addEventListener('click', e => { if (e.detail === 0) press() }); knob.addEventListener('contextmenu', e => e.preventDefault())

  Promise.all(all('img', box).map(i => i.decode().catch(() => 0))).then(() => {
    box.hidden = false; if (old) old.remove(); fit(); halted ? set('STOPPED') : set('PRESS', calm ? 0 : 1.6); hand.hidden = calm || halted; if (calm || halted) paint(0)
    host.removeEventListener('pointerdown', host.wait); for (let i = 0; i < Math.min(host.early || 0, 9); i++) later(.05 + i * .13, press)          // see the few words of script next to it in index.html
  })

  let rest = 0
  function words(dt) {
    mind(); if (!led.still) { if (led.age > .45) led.off -= 40 * dt; if (led.off < -wide(led.text)) { if (led.queue.length) set(led.queue.shift()); else { set(''); rest = .4 } } } else if (led.queue.length && led.age > 1.5) set(led.queue.shift())
    if (led.text === '' && (rest -= dt) < 0) T.state === 'wait' ? set(lanes[0].handFor.spec.tap) : T.state === 'loot' ? set('PICK UP') : set(T.presses ? pick(IDLE) : 'PRESS', T.presses ? 0 : 1.6)
    if (led.still && led.age > (T.presses ? 5 : 8) && T.state === 'fill') set(T.presses ? Math.random() < .4 ? 'PRESS' : pick(Math.random() < .5 && T.sold ? TEMPT : IDLE) : led.text === 'PRESS' ? pick(IDLE.slice(0, 2)) : 'PRESS', T.presses ? 0 : 1.6)
  }
  return {
    opened, picked, waits, fit,
    /** After he has gone back for something, the display knows. */
    tell: text => { show(text); then('PRESS') },
    halt(on) { show(on ? 'STOPPED' : 'GO ON'); if (on) hand.hidden = true; T.since = performance.now(); T.last = clock.t },
    step(dt, t) {
      if (box.hidden) return; led.age += dt; if (!halted) words(dt)
      T.ring += (T.fill - T.ring) * (1 - Math.exp(-16 * dt)); if (!halted && T.state === 'fill' && t - T.last > 9 && T.fill > 0) { T.fill = Math.max(0, T.fill - dt * .12); if (!T.fill) light('red') }
      down.to(0, 4.4, .42, dt); sq.to(0, 3.4, .3, dt); tilt.to(0, 2.6, .3, dt); const d = clamp(down.x, -.1, .5) * .22, s = clamp(sq.x * .1, -.07, .07)
      knob.style.transform = `translateY(${(d * b).toFixed(1)}px)`; box.style.transform = `rotate(${clamp(tilt.x * .12, -1.6, 1.6).toFixed(2)}deg) scale(${(1 + s * .7).toFixed(4)},${(1 - s).toFixed(4)})`
      if (!hand.hidden) { const k = t * 1.15 % 1; hand.style.transform = `translateY(${(-Math.sin(clamp(k * 2.2, 0, 1) * Math.PI) * .12 * b).toFixed(1)}px) rotate(-8deg)` }
      paint(t)
    },
    /** Without motion the display turns pages instead of scrolling. */
    page() { if (box.hidden || !led.words) return; mind(); if (led.still && led.age === 0) { led.age = 1; paint(0); return } if (led.still) { T.ring = T.fill; paint(0); return } const w = led.words.shift(); if (w === undefined) { led.queue.length ? set(led.queue.shift()) : set(T.state === 'wait' ? 'TAP IT' : T.state === 'loot' ? 'PICK UP' : 'PRESS'); return } const s = led.text; led.text = w.slice(0, 7); led.off = Math.round((42 - wide(led.text)) / 2); T.ring = T.fill; paint(0); led.text = s },
    paint
  }
})()


// ---- citations, for things people do on web pages ----
const fined = new Set
function cite(title, text) {
  if (fined.has(title)) return; fined.add(title); for (const e of all('.cite')) e.remove()
  const c = el('ticket cite', document.body, 'aside'), p = el('', null, 'p'); c.setAttribute('aria-hidden', 'true'); el('', c, 'h3').textContent = title; c.append(p); picture('seal', c, 'seal')
  p.textContent = text; el('', p, 'small').textContent = fined.size === 1 ? 'Your lettuce is now worth 2% more.' : `Fines so far: ${fined.size}. Lettuce: +${fined.size * 2}%.`
  aside(); later(6.5, () => { c.classList.add('gone'); later(.5, () => c.remove()) })
}
/** A ticket hangs in the lower corner. If it covers a key, a link or the two at the table, and covers less in the upper corner, it hangs there. What the two say counts most. */
function aside() {
  const c = $('.cite:not(.gone)'); if (!c) return; const s = at.s, t = table.getBoundingClientRect(), x = c.offsetLeft, y = c.offsetTop, w = c.offsetWidth, h = c.offsetHeight
  const covered = (y, r) => Math.max(0, Math.min(x + w, r.right) - Math.max(x, r.left)) * Math.max(0, Math.min(y + h, r.bottom) - Math.max(y, r.top)), of = q => all(q).map(e => e.getBoundingClientRect())
  const dear = [{ left: t.left - s * 2.9, right: t.left + s * 2.9, top: t.top - s * 3.2, bottom: t.top }, ...of('.talk.end p')], other = of('.gantry .key, .arrived .key, .links')
  const covers = y => dear.reduce((sum, r) => sum + covered(y, r) * 9, 0) + other.reduce((sum, r) => sum + covered(y, r), 0)
  if (covers(y) > covers(at.h - h - y)) c.classList.toggle('up')
}
let rush = 0, loiter = 0
function police(dt) {
  if (me.v > 4200) { rush += dt; if (rush > .35) cite('Speeding', 'In a snail zone.') } else rush = 0
  const l = lanes.find(q => q.inside); if (l && me.v === 0) { loiter += dt; if (loiter > 14) cite('Loitering', `In the middle of the ${{ bike: 'Bikeway', road: 'Highway', rail: 'Railway', water: 'Waterway', runway: 'Runway', stars: 'Milky Way' }[l.name]}.`) } else loiter = 0
  me.most = Math.max(me.most, me.y); if (me.most - me.y > at.h * 3.5 && me.v < -200 && !me.sat) cite('Illegal U-Turn', 'Did he forget something?')
}


// ---- the meeting ----
const meet = { go: 0, up: 0, still: false, t: 0, rhoda: null, r: 0, q: .2, pace: .4, way: 0 }, flat = el('', slick); walk.before(slick); slick.hidden = true
if (!calm) whenNear(cafe, () => {
  table.classList.add('empty'); const r = meet.rhoda = new Snail('rhoda', el('rhoda', table, 'div')); r.flip = true; r.ready.then(() => { const s = $('.seated'); if (s) s.remove() }); meet.r = 1; place()
})
const ease = k => k * k * (3 - 2 * k)
function place() {
  const r = meet.rhoda, s = at.s, far = at.w - at.table + s * 1.6, k = clamp(meet.r / .86, 0, 1), h = clamp((meet.r - .86) / .14, 0, 1); if (!r) return
  r.x = mix(s * (SEAT[0] + .5), far, 1 - k) - s * .5 * ease(h); r.y = s * SEAT[1] * ease(h) + Math.sin(h * Math.PI) * s * .42
}
/** The trail around the corner. meet.way is how much of the way to the table he has ever made. */
function slide() { const a = at.o * 1.0267, to = at.table - at.s * SEAT[0] - at.mid, w = Math.max(0, to - a), x = to * meet.way; slick.hidden = false; flat.style.width = w + 'px'; flat.style.clipPath = `inset(0 ${(w - clamp(x - a, 0, w)).toFixed(1)}px 0 0 round 0 ${(at.o * .2).toFixed(1)}px ${(at.o * .2).toFixed(1)}px 0)` }
/** He sets off as soon as the whole café can be seen: down the rest of the pier, across the pavement, onto the chair. */
function meeting(dt) {
  const u = at.u, left = Math.max(0, at.end - me.y - me.top), to = at.table - at.s * SEAT[0] - at.mid, going = meet.go > 0, there = me.top + at.tall > 0 && (left < u * (going ? 2.6 : 1.25) || at.road - me.y < at.h + u * (going ? 2 : .7))
  if (me.v) meet.still = false; else if (!meet.still) { meet.still = true; aside() }
  if (!going) { meet.q = clamp(left / (left + to), .12, .6); meet.pace = 1 / clamp((left + to) / (at.o * 2.7), .5, 3.4) }
  if (there && halted) meet.go = meet.up = meet.r = 1
  else if (there) { if (meet.go < 1) { meet.go = Math.min(1, meet.go + dt * meet.pace); otto.creep = Math.sin(meet.go * (left + to) / at.o * 4.6) * .06; otto.look = meet.go < meet.q ? [.5, -.9] : [1, -.1] } else if (meet.up < 1) meet.up = Math.min(1, meet.up + dt * 2.6) }
  else if (meet.up > 0) meet.up = Math.max(0, meet.up - dt * 5); else if (meet.go > 0) { meet.go = Math.max(0, meet.go - dt * meet.pace * 2.4); otto.creep = Math.sin(meet.go * (left + to) / at.o * 6) * .07 }
  const over = ease(clamp((meet.go - meet.q * .8) / (1 - meet.q * .8), 0, 1)); me.down = left * ease(Math.min(1, meet.go / meet.q)); otto.x = over * to; otto.size = mix(1, at.grow, over); otto.y = ease(meet.up) * at.seat + Math.sin(meet.up * Math.PI) * at.s * .45 - me.down
  if (meet.go >= meet.q && over > meet.way) { meet.way = over; slide() }
  if (meet.up === 1 && !me.sat) arrive(); me.sat = meet.up === 1 ? 1 : 0
  const r = meet.rhoda; if (!r || !visible(cafe)) return
  // she is late too, and in a hurry
  const come = meet.go > .25 || meet.up > 0; if (!(halted && me.sat)) meet.r = clamp(meet.r + (come ? dt * .42 : -dt * .9), 0, 1); r.creep = meet.r > 0 && meet.r < .86 ? Math.sin(meet.r * 46) * .06 : 0; place()
  r.look = me.sat || meet.go > .4 ? [1, .05] : [.9, -.1]; if (me.sat) otto.look = [1, .05]
  const both = me.sat && meet.r === 1, before = meet.t; meet.t = both ? meet.t + dt : me.sat ? meet.t : 0; const passed = s => before < s && meet.t >= s
  if (halted) { if (both) table.classList.add('one', 'two') }
  else if (passed(.35)) { table.classList.add('one'); r.squash.v += 1 } else if (passed(2)) { table.classList.add('two'); otto.squash.v += 1 } else if (passed(3)) { hearts(); otto.happy = r.happy = 1.6; later(at.h < 480 ? 5 : 0, () => cite('Jaywalking', 'Worth it.')) } else if (meet.t > 3.2 && Math.random() < dt * .35) { hearts(1); otto.happy = r.happy = 1.4 }
  if (!me.sat) table.classList.remove('one', 'two')
  r.step(dt); r.draw(at.s)
}
function hearts(n = 6) {
  for (let i = 0; i < n; i++) { const h = picture('fx_heart', table, 'heart'), x = rnd(-.9, .9) * at.s, d = rnd(-.5, .5) * at.s, y = -at.s * 2; h.animate([{ transform: `translate(${x}px,${y}px) scale(.1)`, opacity: 0 }, { transform: `translate(${x + d * .4}px,${y - at.s * .5}px) scale(1)`, opacity: 1, offset: .25 }, { transform: `translate(${x + d}px,${y - at.s * 2}px) scale(.8) rotate(${rnd(-25, 25)}deg)`, opacity: 0 }], { duration: rnd(1500, 2300), delay: i * 130, fill: 'backwards', easing: 'ease-out' }).onfinish = () => h.remove() }
}

// The sign knows when he is there, and how long it took. It keeps room for its longest sentence, so that nothing jumps.
const sign = $('#arrived'), since = s => { const m = Math.round(s / 60); return `He made it. That took you ${s < 3 ? 'no time at all' : s < 75 ? s + ' seconds' : m === 1 ? 'a minute' : many(m) + ' minutes'}. In the game it takes about an hour.` }
let began = 0; addEventListener('scroll', () => { if (!began && scrollY > 40) began = performance.now() }, { passive: true })
{ const g = $('.done', sign).cloneNode(true); g.className = 'room'; g.setAttribute('aria-hidden', 'true'); for (const e of g.children) e.removeAttribute('id'); g.lastElementChild.textContent = since(0); $('.both', sign).append(g) }
function arrive() {
  if (sign.classList.contains('sits')) return; sign.classList.add('sits'); $('#took').textContent = since(began ? Math.round((performance.now() - began) / 1000) : 0)
  if (!calm && !halted) $('.done', sign).animate([{ transform: 'scale(.7)' }, { transform: 'scale(1.06)', offset: .55 }, { transform: 'none' }], { duration: 420, easing: 'ease-out' })
}


// ---- going back for it ----
const TRIPS = [['his bow tie', ['Quick question. Is it a bow tie sort of place', 'It’s a soup sort of place']], ['flowers for her', ['Back in a second. Don’t look out the window', 'I can’t see a window from here']], ['his glasses', ['I’ve been waving at you for ten minutes. It’s a bollard', 'Did it wave back']], ['an umbrella, in case', ['It might rain', 'It might']], ['to check the oven. It was off', ['Had to check the oven', 'Was it off', 'It was off']],
  ['the cake. Since the oven was on now', ['It was off, so I turned it on and made a cake', 'That’s the best reason anyone’s ever been late']], ['breath mints (garlic lettuce)', ['Unrelated question. How do you feel about garlic', 'Two minutes, I have to go back for something too']], ['new flowers. The old ones wilted', ['The flowers wilted. Getting new flowers', 'You got me flowers?', 'No']], ['nothing. He just needed a minute', ['I didn’t forget anything this time. I just went home for a minute', 'I know. Me too']]]
let run = 1
$('#goback').addEventListener('click', e => {
  e.preventDefault(); const [what, talk] = TRIPS[(run - 1) % TRIPS.length]; run = Math.min(10, run + 1); scrollTo({ top: 0, behavior: calm ? 'instant' : 'smooth' })
  const t = $('.hero .talk'); t.textContent = ''; talk.forEach((s, i) => { const p = el((i % 2 ? 'her' : 'him') + ' f', t, 'p'); el('vh', p, 'b').textContent = i % 2 ? 'Rhoda: ' : 'Otto, by text message: '; p.append(s) })
  otto.wear(run); const why = (what.startsWith('to ') ? 'went back ' : 'went back for ') + what; toy.tell(why.toUpperCase()); news(`Otto ${why}.`); const f = $('#title'); f.tabIndex = -1; f.focus({ preventScroll: true }); snug()
  later(calm ? 0 : 1.5, () => { began = 0; sign.classList.remove('sits') })                       // he is not there any more
})


// ---- the shelf ----
{
  const list = $('.things'), label = $('.label'), pic = $('.thing', label), h = $('h3', label), p = $('p', label); let now = null
  const read = (id, b) => { if (now === b) return; if (now) { now.removeAttribute('aria-current'); now.tabIndex = -1 } now = b; b.tabIndex = 0; b.setAttribute('aria-current', 'true'); pic.src = `pictures/${id}.webp`; h.textContent = THINGS[id][0]; p.textContent = THINGS[id][1]; if (!calm) label.animate([{ transform: 'rotate(0)' }, { transform: 'rotate(3deg)' }, { transform: 'rotate(-2deg)' }, { transform: 'rotate(1deg)' }, { transform: 'rotate(0)' }], { duration: 620, easing: 'ease-in-out' }) }
  const slots = SHELVES.map((id, i) => {
    const li = el('', list, 'li'), b = el('', li, 'button'); li.setAttribute('role', 'none'); b.type = 'button'; b.tabIndex = i ? -1 : 0; b.setAttribute('aria-label', THINGS[id][0]); if (!i) { now = b; b.setAttribute('aria-current', 'true') }
    b.addEventListener('pointerenter', e => { if (e.pointerType === 'mouse') read(id, b) }); b.addEventListener('focus', () => read(id, b)); b.addEventListener('click', () => read(id, b)); return b
  })
  whenNear($('#lost'), () => slots.forEach((b, i) => picture(SHELVES[i], b)))                    // the shelf has its size from the start
  // one stop for the tab key, the arrow keys walk along the shelf
  list.setAttribute('role', 'toolbar'); list.setAttribute('aria-label', 'Thirty things on a shelf. Use the arrow keys.')
  list.addEventListener('keydown', e => { const b = all('button', list), i = b.indexOf(document.activeElement), n = getComputedStyle(list).gridTemplateColumns.split(' ').length, to = { ArrowLeft: i - 1, ArrowRight: i + 1, ArrowUp: i - n, ArrowDown: i + n, Home: 0, End: b.length - 1 }[e.key]; if (to === undefined || i < 0) return; e.preventDefault(); if (b[to]) b[to].focus() })
}


// ---- the daisy ----
whenNear($('#flowers'), () => {
  const host = $('#daisy'), stem = joint(host, 'u', 0, 0), old = $('img', host), says = $('#mabel'); let left = [], total = 0, busy = false, loves = false
  const back = part(stem, 'u', 'pot_back', -.659, .224, 1.32, .45), plant = joint(stem, 'u', 0, 0); part(plant, 'u', 'daisy_stem', -.621, 1.758, 1.205, 1.9); const head = joint(plant, 'u', .02, 1.6), petals = joint(head, 'u', 0, 0); part(head, 'u', 'daisy_centre', -.297, .287, .595, .575); part(stem, 'u', 'pot_front', -.687, .127, 1.375, 1.115)
  const b = el('pluck', host, 'button'); b.type = 'button'; plant.className += ' sways'; const hand = picture('ic_hand', host, 'picker')
  const grow = () => { total = 7 + (Math.random() * 6 | 0); left = []; for (let i = 0; i < total; i++) { const a = i * 360 / total, p = joint(petals, 'u', 0, 0); p.style.setProperty('--a', a + 'deg'); p.className += ' petal'; p.style.animationDelay = i * .05 + 's'; part(p, 'u', 'daisy_petal', -.201, .645, .405, .745); left.push(p) } loves = false; name() }
  const name = () => b.setAttribute('aria-label', left.length ? `Pluck a petal of the daisy. ${left.length} left.` : 'The daisy has no petals left.')
  b.addEventListener('click', () => {
    if (busy || !left.length) return; hand.remove(); const p = left.splice(left.length * Math.random() | 0, 1)[0]; loves = !loves; name(); const a = parseFloat(p.style.getPropertyValue('--a')) / 57.3, u = at.u; news(loves ? 'Loves me.' : 'Loves me not.')
    if (calm) p.remove(); else { p.style.animation = 'none'; p.animate([{ transform: `rotate(${a * 57.3}deg)`, opacity: 1 }, { transform: `translate(${Math.sin(a) * u * .5}px,${-Math.cos(a) * u * .3 + u * .2}px) rotate(${a * 57.3 + 40}deg)`, opacity: 1, offset: .35 }, { transform: `translate(${Math.sin(a) * u * .5 + rnd(-.6, .6) * u}px,${u * 2.1}px) rotate(${a * 57.3 + rnd(-200, 200)}deg)`, opacity: 0 }], { duration: 1500, easing: 'ease-in' }).onfinish = () => p.remove() }
    const w = picture(loves ? 'w_loves' : 'w_lovesnot', host, 'verdict'); calm ? later(.9, () => w.remove()) : w.animate([{ transform: 'translate(-50%,0) scale(.3)', opacity: 0 }, { transform: 'translate(-50%,-30%) scale(1.1)', opacity: 1, offset: .2 }, { transform: 'translate(-50%,-34%) scale(1)', opacity: 1, offset: .7 }, { transform: 'translate(-50%,-80%) scale(.95)', opacity: 0 }], { duration: 1000, easing: 'ease-out' }).onfinish = () => w.remove()
    if (left.length) return
    busy = true; says.textContent = loves ? `${total} petals. She loves him, dear.` : `${total} petals, dear. You could have counted.`; snug(); $('.c-mabel').src = loves ? 'pictures/mabel_happy.webp' : 'pictures/mabel_idle.webp'; news(says.textContent)
    if (loves) { const f = picture('w_bloom', host, 'verdict big'); calm ? later(2, () => f.remove()) : f.animate([{ transform: 'translate(-50%,10%) scale(.2)', opacity: 0 }, { transform: 'translate(-50%,-20%) scale(1.15)', opacity: 1, offset: .15 }, { transform: 'translate(-50%,-20%) scale(1)', opacity: 1, offset: .8 }, { transform: 'translate(-50%,-50%) scale(.9)', opacity: 0 }], { duration: 2400, delay: 500, fill: 'backwards', easing: 'ease-out' }).onfinish = () => f.remove(); earn(14) }
    later(4.5, () => { busy = false; grow() })
  })
  Promise.all([back, ...all('img', stem)].map(i => i.decode().catch(() => 0))).then(() => { old.remove(); stem.hidden = false }); stem.hidden = true; grow()
})


// ---- the film ----
{
  const film = $('#film'), note = $('#filmnote'), start = $('#filmplay')
  const sorry = () => { note.hidden = false; start.hidden = true; film.controls = false; film.removeAttribute('src'); film.load() }
  start.hidden = false; film.controls = false
  start.addEventListener('click', () => { start.hidden = true; film.controls = true; const p = film.play(); if (p) p.catch(() => { if (film.error || film.networkState === 3) sorry() }); film.focus() })
  film.addEventListener('error', () => { if (film.getAttribute('src')) sorry() })
  film.addEventListener('ended', () => { const here = document.activeElement === film; if (document.fullscreenElement) document.exitFullscreen(); film.controls = false; film.load(); start.hidden = false; if (here) start.focus({ preventScroll: true }) })
}


// ---- pictures from the game, as large as the window ----
{
  const box = el('look', document.body, 'dialog'), img = el('', el('sheet', box, 'div'), 'img'), shut = el('f key white', box, 'button'), links = all('a.zoom'); let now = 0
  shut.type = 'button'; shut.autofocus = true; shut.textContent = 'Close'; box.setAttribute('aria-label', 'A picture from the game. The arrow keys show the others.')
  const show = i => {
    now = (i + links.length) % links.length; const a = links[now], small = $('img', a); box.classList.toggle('tall', small.offsetHeight > small.offsetWidth); img.alt = small.alt; img.src = small.currentSrc || a.href
    const all = new Image(); all.src = a.href; all.decode().then(() => { if (links[now] === a) img.src = a.href }).catch(() => 0); box.scrollLeft = (box.scrollWidth - box.clientWidth) / 2
  }
  if (box.showModal) links.forEach((a, i) => { a.setAttribute('aria-haspopup', 'dialog'); a.addEventListener('click', e => { if (e.metaKey || e.ctrlKey || e.shiftKey) return; e.preventDefault(); box.showModal(); show(i) }) })
  box.addEventListener('click', () => box.close()); box.addEventListener('keydown', e => { const d = { ArrowLeft: -1, ArrowRight: 1 }[e.key]; if (d) { e.preventDefault(); show(now + d) } })
  box.addEventListener('wheel', e => { if (box.scrollWidth <= box.clientWidth) e.preventDefault() }, { passive: false })
}


// ---- the post ----
{
  const ua = navigator.userAgent, os = /iPhone|iPad|iPod/.test(ua) || /Mac/.test(ua) && navigator.maxTouchPoints > 1 ? 'ios' : /Android/.test(ua) ? 'android' : /Windows/.test(ua) ? 'windows' : /Macintosh|Mac OS/.test(ua) ? 'mac' : /CrOS/.test(ua) ? 'web' : /Linux|X11/.test(ua) ? 'linux' : 'web'
  const list = $('#mail'), mine = $(`[data-os="${os}"]`, list), old = $('.first', list)
  if (os === 'ios') $('p', old).textContent = 'Nothing to install. Tap Share, then Add to Home Screen, and it sits there like an app.'
  else if (os !== 'web') { old.classList.remove('first'); $('.key', old).classList.replace('yellow', 'white'); mine.classList.add('first'); $('.key', mine).classList.replace('white', 'yellow'); list.prepend(mine); const y = el('yours', mine, 'p'); y.textContent = 'This one looks like\u00a0yours.'; $('h3', mine).before(y) }
}


// ---- petals, leaves and snow ----
for (const f of all('.fall')) whenNear(f.closest('.scene'), () => { if (calm) return; const what = f.classList.contains('snow') ? ['flake'] : f.classList.contains('leaves') ? ['leaf_a', 'leaf_b'] : ['petal'], n = at.w < 700 ? 8 : 15; for (let i = 0; i < n; i++) { const d = rnd(11, 21), p = picture(what[i % what.length], f); p.style.cssText = `left:${((i + rnd(0, 1)) / n * 104 - 2).toFixed(1)}%;--d:${d.toFixed(1)}s;--wait:${(-rnd(0, d)).toFixed(1)}s;--sway:${rnd(24, 80).toFixed(0)}px;--turn:${rnd(-420, 420).toFixed(0)}deg;--size:${rnd(.7, 1.15).toFixed(2)}` } })


// ---- pigeons and moles ----
for (const p of all('.bird')) p.addEventListener('click', () => {
  if (p.gone) return; p.gone = true; cite('Feeding the Pigeons', 'It looked hungry. It always does.'); if (calm) { p.gone = false; return }
  for (let i = 0; i < 5; i++) { const f = picture('fx_feather', p, 'feather'); f.animate([{ transform: 'translate(-50%,-50%) scale(.3)', opacity: 1 }, { transform: `translate(${rnd(-160, 160)}%,${rnd(-260, -60)}%) rotate(${rnd(-200, 200)}deg) scale(1)`, opacity: 1, offset: .4 }, { transform: `translate(${rnd(-200, 200)}%,${rnd(100, 260)}%) rotate(${rnd(-300, 300)}deg)`, opacity: 0 }], { duration: rnd(1300, 1900), easing: 'ease-out' }).onfinish = () => f.remove() }
  $('.pg', p).animate([{ transform: 'none' }, { transform: 'translateY(-38%) rotate(-9deg)', easing: 'ease-in' }, { transform: 'none' }, { transform: 'translateY(-12%) rotate(5deg)' }, { transform: 'none' }], { duration: 720, easing: 'ease-out' }).onfinish = () => { p.gone = false }
})
for (const m of all('.manhole')) m.addEventListener('click', () => { m.classList.add('shy'); later(5, () => m.classList.remove('shy')) })


// ---- the bar at the top, and what is behind the page when somebody pulls it up ----
const dash = $('#dash'), paddle = $('.paddle'), stopper = $('.stopper'), view = { play: true, kerb: false, foot: false }, bar = () => { dash.hidden = view.play || view.kerb; paddle.classList.toggle('away', view.foot || view.play && at.h - 86 < hero.offsetHeight - at.u * .5) }
new IntersectionObserver(l => { view.play = l[0].isIntersecting || l[0].boundingClientRect.top > 0; bar() }).observe($('#play'))
new IntersectionObserver(l => { view.kerb = l[0].isIntersecting; doc.style.backgroundColor = view.kerb ? '#6e4636' : ''; bar() }).observe($('.kerbside'))
new IntersectionObserver(l => { view.foot = l[0].isIntersecting; bar() }, { rootMargin: '0px 0px 160px 0px' }).observe($('.kerbside'))                                // the paddle leaves the corner to Otto, at the café and in a low window also at the start. There is another one in the footer


// ---- stop ----
const MEMO = 'there-was-traffic-site-stopped', kept = () => { try { return !!localStorage.getItem(MEMO) } catch { return false } }
function halt(on, byHand) {
  if (on === halted) return; halted = on; doc.classList.toggle('halt', on); toy.halt(on); for (const l of lanes) l.wake(); stopper.textContent = on ? 'Let the traffic go' : 'Stop the traffic'
  if (byHand) { news(on ? 'The traffic has stopped.' : 'The traffic moves again.'); try { on ? localStorage.setItem(MEMO, 1) : localStorage.removeItem(MEMO) } catch { } }
  const swap = () => paddle.setAttribute('aria-pressed', on); if (!byHand) return swap(); paddle.animate([{ scale: '1 1' }, { scale: '0 1' }], { duration: 110, easing: 'ease-in' }).onfinish = () => { swap(); paddle.animate([{ scale: '0 1' }, { scale: '1 1' }], { duration: 160, easing: 'ease-out' }) }
}
if (!calm) {
  paddle.hidden = stopper.hidden = false; for (const b of [paddle, stopper]) b.addEventListener('click', () => halt(!halted, true))
  matchMedia('(prefers-reduced-motion: reduce)').addEventListener('change', e => halt(e.matches || kept()))
}


// ---- a link to the other end of the road does not drag everybody through all of it ----
addEventListener('click', e => {
  const a = e.target.closest && e.target.closest('a[href^="#"]'), to = a && document.getElementById(a.hash.slice(1)); if (!to || calm || e.defaultPrevented || e.metaKey || e.ctrlKey || e.shiftKey) return
  const far = to.getBoundingClientRect().top; if (Math.abs(far) <= at.h * 2.5) return
  history.pushState(null, '', a.hash); e.preventDefault()                                       // before the jump, so that the browser remembers the place to go back to
  scrollTo({ top: scrollY + far - Math.sign(far) * at.h * .8, behavior: 'instant' }); to.scrollIntoView(); to.focus({ preventScroll: true })
})


/** A bubble is as wide as its longest line, not as wide as it might have been. */
function snug() {
  const P = all('.talk p, .mabel-says, .clerk span'); for (const p of P) p.style.width = ''
  const W = P.map(p => { const k = p.getBoundingClientRect().width / p.offsetWidth || 1, r = document.createRange(), s = getComputedStyle(p); let a = 1e9, b = -1e9; for (const n of p.childNodes) if (n.nodeType === 3) { r.selectNode(n); for (const q of r.getClientRects()) if (q.width > 1) { a = Math.min(a, q.left); b = Math.max(b, q.right) } } return b > a ? Math.ceil((b - a) / k + parseFloat(s.paddingLeft) + parseFloat(s.paddingRight)) + 3 : 0 })
  P.forEach((p, i) => { if (W[i] && W[i] < p.offsetWidth) p.style.width = W[i] + 'px' })
  // the two at the table: the tails over the eyes, as far as the screen allows
  const [a, b] = all('.talk.end p'), x = at.table, d = at.s * .98, w = a.offsetWidth; a.style.left = 'auto'; a.style.right = Math.min(d, x - w - 6) + 'px'; b.style.left = Math.min(d, at.w - 6 - x - b.offsetWidth) + 'px'
  // and at the start there is room for the newest messages only, if the older ones would leave the window
  const t = $('.hero .talk'), g = $('.gantry').getBoundingClientRect(), M = [...t.children]; for (const p of M) p.hidden = false
  for (let i = 0; i < M.length - 1; i++) { const q = t.getBoundingClientRect(); if (q.top > (g.left < q.right ? g.bottom : -scrollY) + 3) break; M[i].hidden = true }
}


// ---- all together ----
all('.lane').forEach((e, i) => new Lane(e, i))
measure()
const phones = $('.phones'), resized = () => { measure(); bar(); toy.fit(); if (at.w !== at.was) { at.was = at.w; snug() } if (meet.way) slide(); phones.scrollWidth > phones.clientWidth + 2 ? phones.tabIndex = 0 : phones.removeAttribute('tabindex'); if (calm) { for (const l of lanes) if (l.rows) { l.park(); l.rows.flatMap(r => r.cars).forEach(c => c.draw(0)); l.loot.forEach(q => l.lay(q)) } quiet() } else for (const l of lanes) l.loot.forEach(q => l.lay(q)) }
new ResizeObserver(resized).observe(road); addEventListener('resize', resized); if (document.fonts) document.fonts.ready.then(() => { at.was = 0; resized() })

const slow = !CSS.supports('animation-timeline: view()')                                       // then the parallax is ours to do
function parallax() { for (const s of scenes) if (s.par.length && visible(s.el)) { const k = clamp((me.y + at.h - s.top) / (at.h + s.h), 0, 1) * 2 - 1; for (const p of s.par) p.el.style.transform = `translate3d(0,${(k * p.k).toFixed(1)}px,0)` } }

function quiet() { me.y = scrollY; me.top = Math.min(Math.max(at.start - me.y, at.stick), at.end - me.y); me.foot = me.y + me.top + at.tall; wetter(); layer() }
if (calm) {
  quiet(); otto.look = [.8, .1]; otto.gx = .8; otto.draw(); addEventListener('scroll', quiet, { passive: true }); setInterval(() => toy.page(), 750)
  // he does not crawl across the last pavement, he is simply sitting there once you look
  const sits = picture('otto_bare', null, 'seated left'); sits.alt = 'Otto is sitting opposite her.'; $('.seated').before(sits)
  new IntersectionObserver(l => { const on = l[0].isIntersecting; walk.style.visibility = on ? 'hidden' : ''; if (on) { wetter(true); meet.way = 1; slide() } }).observe($('.chairs')); new IntersectionObserver(l => { if (l[0].isIntersecting) arrive() }).observe(sign)
}
else {
  if (kept()) halt(true)
  let last = performance.now()
  const frame = now => {
    const dt = clamp((now - last) / 1000, 0, .05); last = now; clock.k += ((halted ? 0 : 1) - clock.k) * (1 - Math.exp(-7 * dt)); if (halted && clock.k < .02) clock.k = 0; clock.t += dt * clock.k
    follow(dt, now / 1000); meeting(dt); otto.step(dt); otto.draw()
    for (const l of lanes) if (l.rows && visible(l.el)) l.step(dt, clock.t); else l.inside = false
    if (visible(hero)) toy.step(dt, clock.t); if (slow) parallax(); if (!halted) police(dt); requestAnimationFrame(frame)
  }
  requestAnimationFrame(frame)
}
})()
