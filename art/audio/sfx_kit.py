"""
sfx_kit - toy-sized instruments for the sound effects. Everything is computed; there are no samples.

    from sfx_kit import *

    def knock():
        t = Tape()                                                  # grows as you put sounds on it
        t.put(0, drop(240, 175, .012, .10))                         # a body that is hit and settles
        t.put(0, ring(force(1.5), [(620, .04, 1), (980, .02, .5)], .08), -8)   # wood, 8 dB below the body
        return t.x

Time is in seconds (contact times in milliseconds), pitch in Hz or as a note name, level in dB. Sounds are float arrays
at 44.1 kHz: shape (n,) for mono, (2, n) for stereo. `dice` is the only source of chance and is seeded with the name of
the sound, so a render is the same every time.

TIME       n_(sec)  tt(sec)  curve(sec, (t, v)...)  glide(sec, (t, "F4")...)  bump(sec, attack, hold, release)  fall(sec, t60, rise)
           wander(sec, rate) slow random drift, about -1..1     fade(x, in, out)     within(x, sec)     Tape().put(at, x, db, pan)
AIR        noise(sec, lo, hi, tilt)    breath(sec, notes) a chord of air    crinkle(sec, rate, lo, hi) paper    debris(sec, rate, lo, hi) grains, stones
BODIES     force(ms) the push of a mallet     ring(push, [(hz, t60, gain)...], sec, beat)     struck(f, VIBES, t60) tuned bars and bells
           panel(name, lo, hi, q) the modes of a housing or lid     hit(panel, push, sec) knocks on it
           drop(f0, f1, fall, t60) thump     bubble(f, rise, t60)     pulses(rate, sec) a train of slips, for creaks and ratchets
STRINGS    pluck(f, sec, t60, dull, at)      keys(f, sec, t60) electric piano
WIND       reed(f, sec, bright) horns and engines     brass(f, sec, amp)     pipe(f, sec, amp, air) whistles, flutes
           voice(f0, sec, [(formant, width, db)...])  throats
FILTERS    lp hp bp (Butterworth)   bell_eq   reson   sweep(x, f, q, mode) moving filter   eq(x, fn) exact, seamless
SPACE      room(x, size, db, wide)   cone(x, lo, hi, drive) a small loudspeaker    sat(x, drive)    warp(x, speed)
"""
import zlib
import numpy as np
from scipy import signal
from scipy.interpolate import PchipInterpolator, CubicSpline
from scipy.special import ive

SR = 44100
TAU = 2 * np.pi


# ---------------------------------------------------------------- chance

class _Dice:
    def __init__(self): self.seed("dice")
    def seed(self, name): self.g = np.random.default_rng(zlib.crc32(name.encode()))
    def __call__(self, lo=0.0, hi=1.0, n=None): return self.g.uniform(lo, hi, n)
    def log(self, lo, hi, n=None): return np.exp(self.g.uniform(np.log(lo), np.log(hi), n))
    def gauss(self, n=None): return self.g.standard_normal(n)
    def pick(self, seq): return seq[int(self.g.integers(len(seq)))]
    def near(self, v, part): return v * (1 + self.g.uniform(-part, part))

dice = _Dice()


# ---------------------------------------------------------------- time and pitch

_STEP = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}

def hz(p):
    """Hz of a note name; numbers pass through."""
    if not isinstance(p, str): return float(p)
    s = _STEP[p[0]]; rest = p[1:]
    while rest[0] in "#b": s += 1 if rest[0] == "#" else -1; rest = rest[1:]
    return 440.0 * 2 ** ((s - 9) / 12 + int(rest) - 4)

def n_(sec): return max(1, int(round(sec * SR)))
def tt(sec): return np.arange(n_(sec)) / SR
def amp(db): return 10 ** (db / 20)

def curve(sec, *pts, log=False):
    """A smooth line through (time, value) points without overshoot, flat before the first and after the last."""
    xs = np.array([p[0] for p in pts], float); ys = np.array([hz(p[1]) for p in pts], float)
    if len(xs) == 1: return np.full(n_(sec), ys[0])
    y = PchipInterpolator(xs, np.log(ys) if log else ys)(np.clip(tt(sec), xs[0], xs[-1]))
    return np.exp(y) if log else y

def glide(sec, *pts): return curve(sec, *pts, log=True)

def bump(sec, attack, hold, release):
    """Rises, holds, releases, with rounded corners."""
    t = tt(sec)
    up = .5 - .5 * np.cos(np.pi * np.clip(t / max(attack, 1e-4), 0, 1))
    dn = .5 + .5 * np.cos(np.pi * np.clip((t - attack - hold) / max(release, 1e-4), 0, 1))
    return up * dn

def fall(sec, t60, rise=.002):
    """Struck and dying away: 60 dB in t60 seconds."""
    t = tt(sec); return (1 - np.exp(-t / max(rise, 1e-5))) * 10 ** (-3 * t / t60)

def wander(sec, rate, loop=False):
    """Slow random drift with about `rate` turns a second, mostly within -1..1."""
    k = max(4, int(np.ceil(sec * rate)) + (0 if loop else 3)); v = np.clip(dice.gauss(k) * .55, -1.2, 1.2)
    if loop:
        xs = np.linspace(0, sec, k + 1); return CubicSpline(xs, np.r_[v, v[0]], bc_type="periodic")(tt(sec))
    return CubicSpline(np.arange(k) / rate, v)(tt(sec))

def fade(x, a=.001, b=.005):
    x = np.array(x, float); n = x.shape[-1]
    i, o = min(n, n_(a)), min(n, n_(b))
    if a: x[..., :i] *= .5 - .5 * np.cos(np.pi * np.arange(i) / i)
    if b: x[..., n - o:] *= .5 + .5 * np.cos(np.pi * (np.arange(o) + 1) / o)
    return x

def within(x, sec, tail=.3):
    """Whatever it is, it is over after sec."""
    n = n_(sec); return fade(x[..., :n], 0, min(sec, x.shape[-1] / SR) * tail)


# ---------------------------------------------------------------- mixing

def level(x):
    """Loudest 10 ms, as RMS. Layers are balanced with this, so dB numbers mean what they sound like."""
    x = np.atleast_2d(x); p = (x ** 2).mean(0); w = min(len(p), n_(.010)); c = np.cumsum(np.r_[0, p])
    return float(np.sqrt(max((c[w:] - c[:-w]).max() / n_(.010), 1e-30)))

def norm(x, db=0.0): return np.asarray(x) * (amp(db) / level(x))

class Tape:
    """put() lays a sound down at a time, at a level (its loudest 10 ms, in dB) and a place (-1 left, 1 right).
    raw=True keeps the level the sound already has. loop=True wraps long tails around to the start."""
    def __init__(self, sec=0.0, wide=False, loop=False):
        self.b = np.zeros((2 if wide else 1, int(round(sec * SR)))); self.wide, self.loop = wide, loop
    def put(self, at, x, db=0.0, pan=0.0, raw=False):
        x = np.atleast_2d(np.asarray(x, float)); long = x.shape[1] / SR; held = np.abs(x[:, -64:]).max() > .002 * np.abs(x).max()
        if not (self.loop and x.shape[1] == self.b.shape[1]): x = fade(x, 0, min(.12, .35 * long) if held else min(.005, .2 * long))
        g = amp(db) if raw else amp(db) / level(x)      # no layer ends abruptly
        if self.wide:
            a = (pan + 1) * np.pi / 4; lr = np.array([[np.cos(a)], [np.sin(a)]]) * np.sqrt(2)
            x = x * lr if x.shape[0] == 1 else x * np.minimum(lr, 1)
        elif x.shape[0] == 2: x = x.mean(0, keepdims=True)
        i = int(round(at * SR)); n = x.shape[1]
        if self.loop:
            k = (i + np.arange(n)) % self.b.shape[1]
            for c in range(self.b.shape[0]): np.add.at(self.b[c], k, g * x[c])
        else:
            if i + n > self.b.shape[1]: self.b = np.pad(self.b, ((0, 0), (0, i + n - self.b.shape[1])))
            self.b[:, i:i + n] += g * x
        return self
    @property
    def x(self): return self.b.copy() if self.wide else self.b[0].copy()


# ---------------------------------------------------------------- filters

def _sos(kind, f, order): return signal.butter(order, np.clip(np.atleast_1d(f) / (SR / 2), 1e-4, .995).squeeze(), kind, output="sos")
def lp(x, f, order=2): return signal.sosfilt(_sos("low", f, order), x)
def hp(x, f, order=2): return signal.sosfilt(_sos("high", f, order), x)
def bp(x, lo, hi, order=2): return hp(lp(x, hi, order), lo, order)

def reson(x, f, q):
    """One resonance with unity gain at its peak."""
    w = TAU * f / SR; a = np.sin(w) / (2 * q)
    return signal.lfilter([a / (1 + a), 0, -a / (1 + a)], [1, -2 * np.cos(w) / (1 + a), (1 - a) / (1 + a)], x)

def bell_eq(x, f, db, q=1.0):
    w = TAU * f / SR; A = 10 ** (db / 40); a = np.sin(w) / (2 * q); d = 1 + a / A
    return signal.lfilter([(1 + a * A) / d, -2 * np.cos(w) / d, (1 - a * A) / d], [1, -2 * np.cos(w) / d, (1 - a / A) / d], x)

def sweep(x, f, q=.7, mode="lp"):
    """A filter whose frequency may move sample by sample: lp, hp or bp (bp has unity gain at its peak)."""
    n = len(x); g = np.tan(np.pi * np.clip(np.broadcast_to(f, n), 10, SR * .45) / SR); k = 1 / np.broadcast_to(np.asarray(q, float), n)
    a1 = 1 / (1 + g * (g + k)); a2 = g * a1; a3 = g * a2
    s1 = s2 = 0.0; o1 = [0.0] * n; o2 = [0.0] * n; i = 0
    for v, p, r, s in zip(np.asarray(x, float).tolist(), a1.tolist(), a2.tolist(), a3.tolist()):
        h = v - s2; u = p * s1 + r * h; w = s2 + r * s1 + s * h
        s1 = 2 * u - s1; s2 = 2 * w - s2; o1[i] = u; o2[i] = w; i += 1
    b, l = np.array(o1), np.array(o2)
    return l if mode == "lp" else k * b if mode == "bp" else x - k * b - l

def _band(f, lo, hi, order=4):
    f = np.maximum(f, 1e-6); return 1 / np.sqrt((1 + (lo / f) ** (2 * order)) * (1 + (f / hi) ** (2 * order)))

def eq(x, fn):
    """Multiply the spectrum by fn(hz). No phase shift, and a seamless loop stays seamless."""
    n = x.shape[-1]; return np.fft.irfft(np.fft.rfft(x) * fn(np.fft.rfftfreq(n, 1 / SR)), n)

def sat(x, drive=1.0, lean=0.0):
    """Gentle warmth. drive 1 is barely there, 4 is obvious. lean adds even harmonics."""
    p = np.abs(x).max() + 1e-12; y = signal.resample_poly(x / p, 4, 1, axis=-1) * drive + lean
    y = signal.resample_poly(np.tanh(y) - np.tanh(lean), 1, 4, axis=-1)[..., :x.shape[-1]]
    return y * p / np.tanh(drive)

def warp(x, speed):
    """Play back at a changing speed (1 = as is)."""
    up = signal.resample_poly(x, 4, 1); pos = np.cumsum(np.broadcast_to(speed, len(x))) - 1
    return np.interp(pos * 4, np.arange(len(up)), up, right=0)


# ---------------------------------------------------------------- air and grains

def noise(sec, lo=30, hi=18000, tilt=0.0, order=4):
    """Steady air between lo and hi. tilt in dB per octave: -3 pink, -6 brown. Level about 1 RMS. Loops by itself."""
    n = max(n_(sec), 64); f = np.fft.rfftfreq(n, 1 / SR)
    m = _band(f, lo, hi, order) * (np.maximum(f, 20) / 1000) ** (tilt / 6.02); m[0] = 0
    x = np.fft.irfft(m * (dice.gauss(len(f)) + 1j * dice.gauss(len(f))), n)
    return (x / np.sqrt((x ** 2).mean()))[:n_(sec)]

def breath(sec, notes, width=1.2):
    """A chord made of air: noise squeezed into narrow bands around the notes [(pitch, dB)...]. Narrower breathes slower. Loops by itself."""
    n = n_(sec); f = np.fft.rfftfreq(n, 1 / SR); m = np.zeros(len(f))
    for p, db in notes: c = hz(p); w = width * (c / 440) ** .5; m += amp(db) * np.exp(-.5 * ((f - c) / w) ** 2) / np.sqrt(w)
    x = np.fft.irfft(m * (dice.gauss(len(f)) + 1j * dice.gauss(len(f))), n); return x / np.sqrt((x ** 2).mean())

def times(sec, rate):
    """Random moments, `rate` a second on average (a number or a curve)."""
    r = np.broadcast_to(np.asarray(rate, float), n_(sec)); c = np.cumsum(r) / SR; k = dice.g.poisson(c[-1])
    return np.sort(np.interp(dice(0, c[-1], k), c, tt(sec)))

def _tail(k, heavy): return np.minimum(dice.g.pareto(heavy, k) + 1, 12) - .9 if heavy else np.ones(k)

def after(x, ms, tail):
    """Give every impulse in x a shape: a push of `ms` and then an exponential tail of `tail` seconds (to 37%)."""
    k = np.exp(-np.arange(n_(tail * 7)) / (tail * SR)); return signal.fftconvolve(signal.fftconvolve(x, force(ms))[:len(x)], k / k.max())[:len(x)]

def crinkle(sec, rate, lo, hi, ms=1.2, heavy=1.8, floor=.04, tilt=0.0):
    """Paper, leaves, tape: noise that arrives in countless tiny snaps of very different sizes."""
    n = n_(sec); e = np.zeros(n); at = times(sec, rate)
    np.add.at(e, (at * SR).astype(int), _tail(len(at), heavy))
    k = np.exp(-np.arange(n_(ms * 6 / 1000)) / (ms / 1000 * SR)); k[:6] *= np.linspace(.2, 1, 6)
    e = signal.fftconvolve(e, k)[:n]
    return (np.minimum(e, 8) + floor * np.broadcast_to(rate, n) / (np.max(rate) + 1e-9)) * noise(sec, lo, hi, tilt)

def debris(sec, rate, lo, hi, t60=.02, voices=14, heavy=1.8, ms=.4):
    """Many small things hitting each other: gravel, sand, crumbs. Each grain rings at one of `voices` pitches."""
    n = n_(sec); at = times(sec, rate); who = dice.g.integers(0, voices, len(at)); size = _tail(len(at), heavy); y = np.zeros(n); p = force(ms)
    for v, f in enumerate(dice.log(lo, hi, voices)):
        e = np.zeros(n); m = who == v; np.add.at(e, np.minimum((at[m] * SR).astype(int), n - 1), size[m] * (lo / f) ** .25)
        y += ring(signal.fftconvolve(e, p)[:n], [(f, dice.near(t60, .4), 1)], sec)
    return y

def pulses(rate, sec, jitter=.0, shimmer=.0, limp=.0):
    """One impulse per cycle of `rate`, for anything that slips, ticks or turns. limp makes every second one weaker.
    Impulses may fall between samples, so a rising rate rises smoothly."""
    n = n_(sec); c = np.cumsum(np.broadcast_to(np.asarray(rate, float), n)) / SR; k = np.arange(int(c[-1]) + 1).astype(float)
    at = np.interp(k + jitter * dice(-.5, .5, len(k)), c, np.arange(n)); y = np.zeros(n + 2)
    i = np.clip(at.astype(int), 0, n); fr = at - i; a = np.maximum(1 + shimmer * dice.gauss(len(k)), .05) * (1 - limp * (k % 2))
    np.add.at(y, i, a * (1 - fr)); np.add.at(y, i + 1, a * fr)
    return y[:n]


# ---------------------------------------------------------------- struck bodies

def force(ms, shape=1.6):
    """The push a finger, mallet or hammer gives: .2 ms is steel, 1 ms wood, 5 ms felt. Unit area."""
    n = max(4, n_(ms / 1000)); p = np.sin(np.pi * (np.arange(n) + .5) / n) ** shape
    return p / p.sum()

def ring(push, modes, sec, beat=0.0, twin=.32):
    """Push a body and let it ring. modes: (Hz, seconds to fall 60 dB, gain). beat: no bell is perfectly round, so every mode
    has a weaker twin a few Hz higher, and the note shimmers. twin: its share; equal twins (.5) sit on both sides of the note, and it trembles."""
    low = -.5 if twin == .5 else 0; n = n_(sec); x = np.zeros(n); k = min(n, len(push)); x[:k] = push[:k]; y = np.zeros(n)
    for f, t60, g in modes:
        if f > SR * .45: continue
        for up, share in ((low, 1 - twin), (low + 1, twin)) if beat else ((0, 1),):
            w = TAU * (f + up * beat * (f / modes[0][0]) ** .5) / SR; r = 10 ** (-3 / (t60 * SR))
            y += g * share * signal.lfilter([np.sin(w)], [1, -2 * r * np.cos(w), r * r], x)
    return y

def scaled(f, table, t60, loss=1.0):
    """Turn (ratio, relative decay, gain) into modes at f. Higher notes die sooner."""
    return [(f * r, t60 * d * loss, g) for r, d, g in table]

# ratio to the lowest note, relative ring time, strength
MARIMBA = [(1, 1, 1), (3.93, .30, .30), (9.24, .10, .10)]
VIBES = [(1, 1, 1), (4.0, .38, .22), (10.1, .12, .05)]
GLOCK = [(1, 1, 1), (2.756, .55, .32), (5.404, .30, .16), (8.93, .16, .06)]
GLASS = [(1, 1, 1), (2.32, .6, .5), (4.25, .4, .28), (6.63, .25, .12)]

def panel(name, lo, hi, q, count=26, tilt=-4.0):
    """Modes of a housing, box, plate or lid: crowded and irregular, always the same for one name. q is the material:
    rubber 4, plastic 12, wood 35, tin 150. tilt: dB per octave towards the top."""
    g = np.random.default_rng(zlib.crc32(name.encode())); u = np.linspace(np.sqrt(lo), np.sqrt(hi), count); u = u + g.uniform(-.38, .38, count) * (u[1] - u[0])
    f = np.maximum(u, np.sqrt(lo)) ** 2; a = g.choice((-1, 1), count) * g.uniform(.45, 1.25, count) * 10 ** (tilt * np.log2(f / lo) / 20)
    return [(float(x), 2.2 * q / float(x), float(y)) for x, y in zip(f, a)]

def hit(modes, push, sec, tune=1.0, spot=.3):
    """Hit a panel somewhere else each time: spot is how much the balance of its modes changes."""
    return ring(push, [(f * tune, t60, g * (1 + spot * dice(-1, 1))) for f, t60, g in modes], sec)

def struck(f, table, t60, sec=None, ms=1.0, beat=0.0):
    f = hz(f); return ring(force(ms), scaled(f, table, t60), sec or t60, beat)

def drop(f0, f1, fall_=.012, t60=.12, sec=None, rise=.0012, over=((1.58, .35, .6), (2.3, .16, .45))):
    """A soft body that is hit: the pitch falls from f0 to f1. over: extra modes (ratio, gain, relative ring time)."""
    t = tt(sec or t60 * 1.15); f = f1 + (f0 - f1) * np.exp(-t / fall_); ph = TAU * np.cumsum(f) / SR
    y = np.sin(ph) * 10 ** (-3 * t / t60)
    for r, g, d in over: y += g * np.sin(r * ph) * 10 ** (-3 * t / (t60 * d))
    return y * (1 - np.exp(-t / rise))

def bubble(f, rise=1.35, t60=.09, sec=None, attack=.0025, bend=.5):
    """A round drop of water: the pitch rises to f * rise as it closes."""
    sec = sec or t60 * 1.2; t = tt(sec); u = np.clip(t / (t60 * bend), 0, 1); ph = TAU * np.cumsum(hz(f) * (1 + (rise - 1) * u ** 1.5)) / SR
    return (np.sin(ph) + .10 * np.sin(2 * ph) + .03 * np.sin(3 * ph)) * (1 - np.exp(-t / attack)) * 10 ** (-3 * t / t60)


# ---------------------------------------------------------------- strings and keys

def pluck(f, sec, t60=.9, dull=.35, at=.28, ms=.7, body=((196, 3, .5), (310, 4, .4), (520, 4, .25)), grit=.0):
    """A plucked string (Karplus-Strong). dull 0..5 halves the brightness per turn, at = where the finger is, ms = how soft it is."""
    f = hz(f); n = n_(sec); period = SR / f - dull; g = 10 ** (-3 / (f * t60)); N = int(period) - 1; d = period - N
    h = np.array([np.prod([(d - j) / (i - j) for j in range(4) if j != i]) for i in range(4)])          # third-order fractional delay
    loop = np.convolve(h, [1 - dull, dull]) * g; a = np.zeros(N + len(loop)); a[0] = 1; a[N:] -= loop
    e = np.zeros(n); p = force(ms); e[:len(p)] += p[:n]; k = int(at * SR / f); e[k:k + len(p)] -= p[:max(0, n - k)]
    if grit: m = n_(1 / f); e[:m] += grit * dice.gauss(m) * np.hanning(m) / 12
    y = signal.lfilter([1], a, e)
    return y + sum(g2 * reson(y, fb, q) for fb, q, g2 in body)

def keys(f, sec, t60=1.6, glow=.9, tine=.06):
    """A soft electric piano: a tuning fork with a bell-like start."""
    f = hz(f); t = tt(sec); ph = TAU * f * t
    idx = glow * (.75 * np.exp(-t / .16) + .25 * np.exp(-t / .9))
    y = np.sin(ph + idx * np.sin(ph + .3)) + .35 * np.sin(ph * 1.0017) + tine * np.exp(-t / .045) * np.sin(7.02 * ph) + .12 * np.exp(-t / .25) * np.sin(2.003 * ph)
    return y * fall(sec, t60, .0028)


def glow(f, sec, power, tones=(1, .5, .22, .10, .05), spread=.0022, breathe=.25):
    """A soft held note of many slightly different voices, in stereo."""
    f = hz(f); t = tt(sec); y = np.zeros((2, len(t)))
    for v in range(5):
        ph = TAU * f * (1 + spread * (v - 2) / 2) * t + dice(0, TAU); a = 1 + breathe * np.sin(TAU * dice(.5, 1.3) * t + dice(0, TAU)); p = (v - 2) / 2.6
        x = a * sum(g * np.sin((k + 1) * ph + dice(0, TAU)) * np.maximum(power, 1e-5) ** (1 + .5 * k) for k, g in enumerate(tones)); y += np.stack([x * np.sqrt(.5 - p / 2), x * np.sqrt(.5 + p / 2)])
    return y


# ---------------------------------------------------------------- wind, horns, throats

def phase(f, sec): return TAU * np.cumsum(np.broadcast_to(np.asarray(f, float), n_(sec))) / SR

def reed(f, sec, bright=12.0, jitter=.003, flutter=.04):
    """A buzzing tongue, lip or piston: one smooth pulse per cycle. The harmonics reach to about f * sqrt(bright)."""
    n = n_(sec); f = np.broadcast_to(np.asarray(f, float), n) * (1 + jitter * wander(sec, 38)); k = np.broadcast_to(np.asarray(bright, float), n)
    y = np.exp(k * (np.cos(phase(f, sec)) - 1)) - ive(0, k)
    return y * np.sqrt(k + 1) * (1 + flutter * wander(sec, 27))

def formants(x, peaks, dry=.0):
    """Give a buzz its horn, pipe or mouth. peaks: (Hz or curve, width in Hz, dB)."""
    y = dry * np.asarray(x, float)
    for i, (f, w, db) in enumerate(peaks):
        s = -1 if i % 2 else 1
        y = y + s * amp(db) * (reson(x, f, f / w) if np.isscalar(f) else sweep(x, f, f / w, "bp"))
    return y

def brass(f, sec, power, bright=1.0, vib=.004, scoop=.03, rasp=.02):
    """Lips on a small tube: the harder it blows, the brighter it gets. power is a curve 0..1."""
    t = tt(sec); f = np.broadcast_to(np.asarray(f, float), len(t)); power = np.broadcast_to(power, len(t))
    f = f * (1 - scoop * np.exp(-t / .018)) * (1 + vib * np.clip((t - .18) / .25, 0, 1) * np.sin(TAU * 5.3 * t + dice(0, 6))) * (1 + .0014 * wander(sec, 14))
    ph = phase(f, sec); y = np.zeros(len(t)); p = np.maximum(power * (1 + .03 * wander(sec, 20)), 1e-4)
    for k in range(1, int(min(34, 11000 / f.max())) + 1):
        y += p ** (1 + .16 * (k - 1)) * k ** -.35 * np.exp(-k * f / (1500 * bright)) * np.sin(k * ph + .4 * k)
    return y + rasp * power * noise(sec, 500, 4500, -3)

def pipe(f, sec, power, air=.12, tones=(1, .14, .06, .015), wobble=.0025):
    """A whistle or flute: an almost pure tone that swims in its own breath."""
    t = tt(sec); f = np.broadcast_to(np.asarray(f, float), len(t)) * (1 + wobble * wander(sec, 11)); power = np.maximum(np.broadcast_to(power, len(t)), 0); ph = phase(f, sec)
    y = sum(g * np.sin((i + 1) * ph + i) * power ** (1 + .6 * i) for i, g in enumerate(tones)) * (1 + .05 * wander(sec, 23))
    w = noise(sec, 200, 12000, -2)
    return y + air * power * (2.2 * sweep(w, f, 9, "bp") + .9 * sweep(w, 2 * f, 7, "bp") + .12 * w)

def glottis(f0, sec, open_=.62, jitter=.010, shimmer=.07, breath=.05, double=0.0):
    """The raw buzz of a throat. double > 0 makes every second pulse weaker: hoarse, goose-like."""
    up, n = 4, n_(sec); f = np.broadcast_to(np.asarray(f0, float), n) * (1 + jitter * wander(sec, 40))
    ph = np.interp(np.arange(n * up) / up, np.arange(n), np.cumsum(f) / SR); c = ph.astype(int); u = ph - c
    tp = open_ * .66; flow = np.where(u < tp, .5 - .5 * np.cos(np.pi * u / tp), np.where(u < open_, np.cos(np.pi / 2 * (u - tp) / (open_ - tp)), 0))
    a = 1 + shimmer * np.clip(dice.gauss(c[-1] + 2), -2, 2) - double * (np.arange(c[-1] + 2) % 2)
    g = signal.resample_poly(flow * a[c], 1, up)[:n]; d = np.diff(g, prepend=0) * SR / np.maximum(f, 1) / 6
    return d + breath * noise(sec, 400, 9000, -2) * (.25 + g)

def voice(f0, sec, vowels, **k): return formants(glottis(f0, sec, **k), vowels)


# ---------------------------------------------------------------- space

_T = {  # seconds to fall 60 dB at low, middle and high frequencies; first reflections; how far away they are
    "box": (.05, .045, .02, 5, .0022), "shop": (.22, .20, .10, 8, .009), "street": (.42, .34, .14, 9, .022),
    "hall": (1.3, 1.15, .45, 10, .03), "space": (2.6, 2.6, 1.3, 6, .05), "shell": (.12, .10, .04, 7, .0035)}

def _impulse(size, side):
    lo, mid, hi, k, far = _T[size]; g = np.random.default_rng(zlib.crc32(f"{size}{side}".encode())); n = n_(max(lo, mid) * 1.05 + far); t = np.arange(n) / SR; y = np.zeros(n)
    w = np.fft.rfft(g.standard_normal(n)); f = np.fft.rfftfreq(n, 1 / SR)
    for c in (90, 180, 360, 720, 1440, 2880, 5760, 11520):
        x = np.log2(c / 720); t60 = np.interp(x, [-3, 0, 4], [lo, mid, hi])
        y += np.fft.irfft(w * np.exp(-.5 * (np.log2(np.maximum(f, 1) / c) / .42) ** 2), n) * 10 ** (-3 * t / t60) * (1 if c < 3000 else .6)
    y *= 1 - np.exp(-t / (far * .6)); y /= np.sqrt((y ** 2).sum())
    e = np.zeros(n); at = far * (.45 + 1.6 * np.sort(g.uniform(0, 1, k)))
    for i, s in enumerate(at): e[min(n - 1, int(s * SR))] += g.choice((-1, 1)) * .8 ** i
    y = .8 * y + .6 * lp(e, 5200, 1) / np.sqrt((e ** 2).sum())
    return hp(y / np.sqrt((y ** 2).sum()), 90)

def around(x, h):
    """Convolve in a circle, for loops."""
    k = np.zeros(len(x)); np.add.at(k, np.arange(len(h)) % len(x), h); return np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(k), len(x))

_irs = {}
def room(x, size="street", db=-16, wide=False, loop=False):
    """Put the sound somewhere. db is the level of the room against the sound itself. loop=True wraps the tail around."""
    out = []
    for c in range(2 if wide else 1):
        s = x if x.ndim == 1 else x[c]; h = _irs.setdefault((size, c), _impulse(size, c))
        if loop: out.append(s + amp(db) * around(s, h))
        else: w = signal.fftconvolve(s, h) * amp(db); w[:len(s)] += s; out.append(w)
    return np.stack(out) if wide else out[0]

def cone(x, lo=350, hi=4200, drive=1.6, q=1.4):
    """Through a small cheap loudspeaker."""
    y = bp(x, lo, hi, 2); y = bell_eq(y, lo * 2.3, 4, q); return lp(sat(y, drive, .12), hi * 1.15, 2)
