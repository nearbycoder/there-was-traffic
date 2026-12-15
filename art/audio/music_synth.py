"""
music_synth - the band and the studio behind the score. Everything is computed; there are no samples.

Each instrument is a function that returns one note or one phrase as a mono (n,) or stereo (n, 2) array at 44.1 kHz:

    plucked strings   nylon  upright                 every partial of the string with its own decay, through a wooden body
    struck bars       vibes  marimba  musicbox  glint  bikebell         modes of the bar, hit by a pulse as long as the mallet is soft
    skins and metal   kick  rim  shaker  brush_tap  brush_sweep  ride
    blown, sung       whistle  flugel  theremin                         whole phrases, so that notes can slide into each other
    sections          brass_stab  accordion  choir  strings
    keys              epiano                                            a tine in front of a pickup

The studio: room() and hall() are impulse responses built from mirrored walls and decaying noise, Loop and Take collect notes.
"""
import zlib
from functools import lru_cache

import numpy as np
from scipy import ndimage, signal
from scipy.fft import next_fast_len

SR = 44100
TAU = 2 * np.pi


# ---------------------------------------------------------------- small tools

def dice(*key):
    """A random generator that always rolls the same numbers for the same key."""
    return np.random.default_rng(zlib.crc32(repr(key).encode()))


def midi(name):
    """"Bb4" -> 70. Numbers pass through."""
    if not isinstance(name, str):
        return name
    step = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}[name[0]]
    step += name.count("#") - name[1:].count("b")
    return 12 * (int(name[-1]) + 1) + step


def hz(m):
    return 440. * 2 ** ((np.asarray(m, float) - 69) / 12)


def db(x):
    return 10 ** (x / 20)


def secs(n):
    return np.arange(n) / SR


def edges(x, a=.002, b=.01):
    """Cosine fades at both ends, so that nothing starts or stops with a click."""
    x = np.array(x, float)
    na, nb = min(len(x), int(a * SR)), min(len(x), int(b * SR))
    up, down = .5 - .5 * np.cos(np.pi * np.arange(na) / max(1, na)), .5 + .5 * np.cos(np.pi * np.arange(nb) / max(1, nb))
    s = (slice(None),) + (None,) * (x.ndim - 1)
    if na: x[:na] *= up[s]
    if nb: x[-nb:] *= down[s]
    return x


def wander(n, rate, r):
    """Slow random drift with about unit size: hands, lungs and bellows are never still."""
    k = int(n / SR * rate) + 5
    p = r.standard_normal(k)
    x = 1 + np.arange(n) * rate / SR
    i = x.astype(int)
    f = x - i
    a, b, c, d = p[i - 1], p[i], p[i + 1], p[np.minimum(i + 2, k - 1)]
    return b + .5 * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a)))


def lp(x, f, order=2):
    return signal.sosfilt(signal.butter(order, f, "low", fs=SR, output="sos"), x, axis=0)


def hp(x, f, order=2):
    return signal.sosfilt(signal.butter(order, f, "high", fs=SR, output="sos"), x, axis=0)


def bp(x, lo, hi, order=2):
    return signal.sosfilt(signal.butter(order, (lo, hi), "band", fs=SR, output="sos"), x, axis=0)


def bell(x, f, gain, q=1.):
    """Peaking equaliser."""
    A, w = db(gain / 2), TAU * f / SR
    al = np.sin(w) / (2 * q)
    b = np.array([1 + al * A, -2 * np.cos(w), 1 - al * A])
    a = np.array([1 + al / A, -2 * np.cos(w), 1 - al / A])
    return signal.lfilter(b / a[0], a / a[0], x, axis=0)


def shelf(x, f, gain, high=True, s=.8):
    A, w = db(gain / 2), TAU * f / SR
    c, al = np.cos(w), np.sin(w) / 2 * np.sqrt((A + 1 / A) * (1 / s - 1) + 2)
    k, g = 2 * np.sqrt(A) * al, 1 if high else -1
    b = np.array([A * ((A + 1) + g * (A - 1) * c + k), -2 * g * A * ((A - 1) + g * (A + 1) * c), A * ((A + 1) + g * (A - 1) * c - k)])
    a = np.array([(A + 1) - g * (A - 1) * c + k, 2 * g * ((A - 1) - g * (A + 1) * c), (A + 1) - g * (A - 1) * c - k])
    return signal.lfilter(b / a[0], a / a[0], x, axis=0)


def warmth(x, drive, bias=0.):
    """Gentle tape-like saturation, computed at 4x so that the new overtones do not fold back."""
    if drive <= 0:
        return x
    up = signal.resample_poly(x, 4, 1, axis=0)
    y = (np.tanh(drive * (up + bias)) - np.tanh(drive * bias)) / (drive * (1 - np.tanh(drive * bias) ** 2))
    return signal.resample_poly(y, 1, 4, axis=0)[:len(x)]


def tame(x, knee, top, ms=6.):
    """Hold the few tallest peaks below `top`; nothing under `knee` is touched. The gain looks ahead and moves smoothly, so no wave is bent."""
    m = np.abs(signal.resample_poly(x, 4, 1, axis=0)).reshape(len(x), -1).max(1)                 # also what happens between the samples
    g = np.where(m > knee, (knee + (top - knee) * np.tanh((m - knee) / (top - knee))) / np.maximum(m, 1e-12), 1.)
    k = int(ms / 1000 * SR) | 1
    w = np.hanning(k + 2)
    return (x.T * ndimage.convolve1d(ndimage.minimum_filter1d(g, k), w / w.sum())).T


def pan(x, p):
    """Equal power. p runs from -1 (left) to 1 (right)."""
    a = (np.clip(p, -1, 1) + 1) * np.pi / 4
    return np.stack([x * np.cos(a) * np.sqrt(2), x * np.sin(a) * np.sqrt(2)], 1)


def modes(f, t60, amp, n, phase=None):
    """Sum of decaying sines. Written as one matrix product, so a cymbal with 900 of them still takes milliseconds."""
    f, t60, amp = (np.broadcast_to(np.asarray(v, float), np.shape(f)) for v in (f, t60, amp))
    ok = (f > 15) & (f < SR * .46) & (np.abs(amp) > 1e-9)
    ph = np.zeros(len(f)) if phase is None else np.broadcast_to(phase, f.shape)
    f, t60, amp, ph = f[ok], t60[ok], amp[ok], ph[ok]
    if n <= 0 or not len(f):
        return np.zeros(max(n, 0))
    s = (-6.9078 / np.maximum(t60, 1e-4) + 1j * TAU * f) / SR
    B = int(np.sqrt(n)) + 1
    base = np.exp(np.outer(s, np.arange(B)))
    blocks = np.exp(np.outer(np.arange(-(-n // B)) * B, s)) * (amp * np.exp(1j * ph))
    return (blocks.real @ base.real - blocks.imag @ base.imag).reshape(-1)[:n]


def convolve(x, ir):
    if x.ndim == 1 and ir.ndim == 2: x = np.stack([x, x], 1)
    if x.ndim == 2 and ir.ndim == 1: ir = ir[:, None]
    return signal.oaconvolve(x, ir, axes=0)


# ---------------------------------------------------------------- the studio

@lru_cache(None)
def room(x=0., y=2.2, size=(7.4, 5.6, 3.1), seed=3):
    """Early reflections of a wood-panelled room for a player standing at (x, y) metres: mirror the room in its walls, keep 60 ms."""
    r = dice("room", x, y, seed)
    L, W, H = size
    src, ear = np.array([L / 2 + x, 1.3 + y, 1.2]), np.array([L / 2 + .13, 1.3, 1.5])
    n = int(.075 * SR)
    out = np.zeros((n, 2))
    d0 = np.linalg.norm(src - ear)
    for i in range(-3, 4):
        for j in range(-3, 4):
            for k in range(-2, 3):
                order = abs(i) + abs(j) + abs(k)
                if order == 0 or order > 4: continue
                p = np.array([i * L + (src[0] if i % 2 == 0 else L - src[0]), j * W + (src[1] if j % 2 == 0 else W - src[1]), k * H + (src[2] if k % 2 == 0 else H - src[2])])
                v = p - ear
                d = np.linalg.norm(v)
                t = (d - d0) / 343. * SR + r.uniform(0, 12)
                side = v[0] / d
                g = .74 ** order * d0 / d
                for c, sgn in ((0, -1), (1, 1)):
                    a = int(t + r.uniform(0, 14))
                    if a < n - 2:
                        out[a, c] += g * (.62 + .38 * sgn * side) * r.choice([1, 1, 1, -1])
    out = signal.lfilter([.42], [1, -.58], out, axis=0)                      # wood and curtains swallow the top
    out *= np.linspace(1, 0, n)[:, None] ** .7
    return hp(out, 160) * .5


@lru_cache(None)
def hall(low=1.5, mid=1.25, top=.6, pre=.018, seed=11, build=.03, lo=190., hi=7200.):
    """A diffuse tail: noise in eleven bands, each dying at its own pace (bass slowest, treble first), different in both ears."""
    n = int((pre + max(low, mid) * 1.15) * SR)
    r = dice("hall", seed)
    size = next_fast_len(n)
    f = np.fft.rfftfreq(size, 1 / SR)
    centres = np.geomspace(60, 14000, 11)
    t = secs(n)
    out = np.zeros((n, 2))
    common = np.fft.rfft(r.standard_normal(size))
    sides = [np.fft.rfft(r.standard_normal(size)) for _ in range(2)]
    for c in centres:
        w = np.exp(-.5 * (np.log2(np.maximum(f, 1) / c) / .36) ** 2)
        rt = np.interp(np.log2(c), np.log2([120, 900, 9000]), [low, mid, top])
        e = np.exp(-6.9078 * t / rt)
        for ch in range(2):
            out[:, ch] += np.fft.irfft((.7 * common + .7 * sides[ch]) * w, size)[:n] * e
    p = int(pre * SR)
    rise = np.clip(t / build, 0, 1) ** 1.5
    out = np.concatenate([np.zeros((p, 2)), out * rise[:, None]])[:n]
    out = lp(hp(out, lo), hi)
    return edges(out / np.sqrt((out ** 2).sum(0).mean()), 0, .12)


class Take:
    """A stretch of tape. Notes are laid down at a time in seconds."""

    def __init__(self, n):
        self.n = n
        self.dry = np.zeros((n, 2))
        self.wet = np.zeros((n, 2))

    def lay(self, x, at, gain=1., place=0., send=0.):
        """Add a note. `place` pans mono notes, `send` is how much goes to the hall."""
        if x.ndim == 1: x = pan(x, place)
        self._put(self.dry, x * gain, int(round(at * SR)))
        if send: self._put(self.wet, x * gain * send, int(round(at * SR)))

    def _put(self, bus, x, i):
        a, b = max(0, -i), min(len(x), self.n - i)
        if b > a: bus[i + a:i + b] += x[a:b]

    def reverb(self, x, ir):
        return convolve(x, ir)[:self.n]

    def through(self, x, fn):
        return fn(x)


class Loop(Take):
    """Tape glued into a ring: whatever rings past the end goes on at the beginning, so there is no seam to hide."""

    def _put(self, bus, x, i):
        i %= self.n
        while len(x):
            k = min(len(x), self.n - i)
            bus[i:i + k] += x[:k]
            x, i = x[k:], 0

    def reverb(self, x, ir):
        y = convolve(x, ir)
        out = np.zeros((self.n, 2))
        for i in range(0, len(y), self.n):
            out[:len(y[i:i + self.n])] += y[i:i + self.n]
        return out

    def through(self, x, fn, lead=1.5):
        """Run a filter that has already heard the end of the loop when the loop starts."""
        k = int(lead * SR)
        return fn(np.concatenate([x[-k:], x, x[:2048]]))[k:k + self.n]


# ---------------------------------------------------------------- plucked strings

@lru_cache(None)
def body(kind):
    """Impulse response of a wooden box: a few low modes everybody knows by ear, then a dense crowd of small ones."""
    r = dice("body", kind)
    if kind == "guitar":
        low = [(99, 18, .80), (196, 24, 1.), (231, 30, -.45), (284, 34, .42), (402, 36, -.5), (455, 36, .3), (540, 38, .42)]
        step, start, stop = 47, 600, 9000
        curve = ([400, 800, 1500, 2600, 4000, 6200, 9000], [-5.5, -7, -9, -12, -19, -31, -44])
        q0, dur = 34, .35
    elif kind == "bass":
        low = [(61, 11, .85), (98, 17, 1.), (134, 18, -.5), (168, 20, .62), (212, 22, -.5), (268, 24, .42), (335, 25, -.36)]
        step, start, stop = 41, 400, 4200
        curve = ([300, 600, 1000, 1800, 4200], [-7, -10, -13, -20, -36])
        q0, dur = 22, .4
    else:                                                                    # "box": the little case of the music box
        low = [(310, 9, .5), (520, 9, -.6), (810, 8, .5), (1180, 9, -.45)]         # broad, or single notes of the tune would shout
        step, start, stop = 160, 1400, 9000
        curve = ([1000, 2500, 5000, 9000], [-6, -9, -14, -24])
        q0, dur = 30, .12
    f, q, a = (list(v) for v in zip(*low))
    x = start
    while x < stop:
        f.append(x * r.uniform(.985, 1.015)); q.append(q0 * r.uniform(.75, 1.35))
        a.append(db(np.interp(x, *curve)) * r.uniform(.45, 1.5) * r.choice([-1, 1]))
        x += step * r.uniform(.6, 1.5) * (1 + x / 9000)
    f, q, a = map(np.array, (f, q, a))
    y = modes(f, 2.2 * q / f, a * f / 200 / (1 + f / 900), int(dur * SR))     # sines start at zero: a box answers, it does not jump
    return edges(y / np.sqrt((y ** 2).sum()), 0, .05)


def scratch(r, ms, lo, hi, tau):
    """A fingertip on a string, a mallet on wood: a few milliseconds of shaped noise."""
    n = int(ms / 1000 * SR)
    s = bp(r.standard_normal(n + 400), lo, hi, 1)[200:200 + n]
    return s * np.exp(-np.arange(n) / SR / tau) * np.minimum(1, np.arange(n) / 40)


def pluck(m, vel, dur, r, *, where, flesh, loss, bodykind, stiff, dry, release, skin, stop, second, glide, fmax=11000, tail=.28):
    """One string note. Each partial gets the strength of a pluck at `where`, dulled by the fingertip, and its own decay."""
    f0 = float(hz(m)) * 2 ** (r.normal(0, 1.2) / 1200)
    n = int((dur + tail) * SR)
    k = np.arange(1, max(2, int(fmax / f0)) + 1)
    f = k * f0 * np.sqrt(1 + stiff * k * k)
    fc = flesh * (.55 + .75 * vel) * r.uniform(.92, 1.08)
    a = np.sin(np.pi * k * where * r.uniform(.93, 1.07)) / k / (1 + (f / fc) ** 2) ** .9
    kHz = f / 1000
    sigma = (loss[0] + loss[1] * kHz + loss[2] * kHz ** 2) * (f0 / 200) ** .25 * r.uniform(.93, 1.07, len(k))
    t60 = 6.9078 / sigma
    # the string also swings parallel to the top: quieter, a hair sharp, and it outlives the rest
    y = modes(f, t60, a, n, np.pi / 2) + modes(f * 1.0004 + .12, t60 / .42, a * second * r.uniform(.7, 1.3, len(k)), n, np.pi / 2)
    if glide:                                                                # a plucked string is a little too tight at first
        y = np.interp(np.arange(n) + np.cumsum(glide * vel * np.exp(-secs(n) / .06)), np.arange(n), y, right=0)
    y = edges(y, .0004, 0)
    loud = np.abs(y[:400]).max()
    s = scratch(r, 16, 900, 7000, .0028)                                     # the fingertip leaves the string
    y[:len(s)] += s * skin * vel * loud
    off = int(dur * SR)
    if off < n:                                                              # and comes back to stop it: the "tk" of a bossa guitar
        y[off:] *= np.exp(-np.arange(n - off) / SR / release)
        s = scratch(r, 16, 500, 4500, .004)
        y[off:off + len(s)] += (s * stop * loud)[:n - off]
    w = signal.oaconvolve(y, body(bodykind))[:n]
    w *= np.sqrt((y[:SR // 2] ** 2).mean() / max((w[:SR // 2] ** 2).mean(), 1e-12))
    return edges((1 - dry) * w + dry * y, 0, .02) * vel ** 1.25


def nylon(m, vel, dur, r, thumb=False, stop=.85, sing=False):
    """Classical guitar, played with the flesh of the fingers near the sound hole. `sing` is for a tune on its own: the left hand rocks
    on the long notes and the box is heard underneath."""
    m = midi(m)
    if sing:
        y = nylon(m, vel, dur, r, stop=stop * .5)
        t = secs(len(y))
        rock = 13 * np.clip((t - .12) / .25, 0, 1) * np.sin(TAU * 5.1 * t + r.uniform(0, TAU)) * (dur > .4)
        y = np.interp(np.arange(len(y)) + np.cumsum(2 ** (rock / 1200) - 1), np.arange(len(y)), y, right=0)
        n = min(len(y), 9000)
        y[:n] += edges(modes([98, 196, 232, 402], [.16, .13, .1, .06], [.5, 1, .6, .3], n), .0008, .02) * vel ** 1.25 * .2
        return y
    return .9 * pluck(m, vel, dur, r, where=.25 if thumb else .23, flesh=2400 if thumb else 4600, loss=(1.2, 1.6, .8) if m >= 55 else (1.45, 3., 1.3),
                      bodykind="guitar", stiff=3e-5 if m > 58 else 7e-5, dry=.58, release=.03, skin=1.2, stop=stop, second=.95, glide=.004)


def upright(m, vel, dur, r, slide=0.):
    """Double bass, pizzicato: thump, then the note opens up ("mwah"), then it fades like a held breath."""
    m = midi(m)
    y = pluck(m, vel, dur, r, where=.19, flesh=800, loss=(1.5, 6., 7.), bodykind="bass", stiff=6e-5, dry=.4, release=.05, skin=.5, stop=.22, second=.5, glide=.006, fmax=4500, tail=.3)
    t = secs(len(y))
    y = y + 1.4 * bp(y, 260, 1000, 1) * (1 - np.exp(-t / .06)) * np.exp(-t / .5)
    y = warmth(y * 1.4, 1.1, .18) / 1.2                                      # the extra overtones are what a phone speaker can play of a bass
    if slide:                                                                # start `slide` semitones off and glide home
        y = np.interp(np.cumsum(2 ** (slide * np.exp(-t / .045) / 12)), np.arange(len(y)), y, right=0)
    return hp(y, 38)


# ---------------------------------------------------------------- struck bars

def strike(m, vel, dur, r, *, ratio, amp, t60, fall, contact, tok=0., tokband=(500, 2500), split=.25, release=.12, bloom=0.):
    """A bar, a tooth or a bell: its modes, hit by a half-sine push that lasts as long as the mallet stays in touch."""
    f0 = float(hz(m)) * 2 ** (r.normal(0, .8) / 1200)
    n = int((dur + release * 5) * SR)
    ratio, amp, t60 = (np.array(v, float) for v in (ratio, amp, t60))
    f = f0 * ratio * np.concatenate([[1], r.uniform(.997, 1.003, len(ratio) - 1)])
    T = t60 * (f0 / 440) ** -fall * r.uniform(.9, 1.1, len(ratio))
    a = amp * r.uniform(.85, 1.15, len(ratio))
    d = split * r.uniform(.5, 1.5, len(ratio)) / 2                           # no bar is perfectly even, so each mode is two, slowly beating
    y = modes(np.concatenate([f - d, f + d]), np.concatenate([T, T * .8]), np.concatenate([a * .6, a * .4]), n)
    c = max(4, int(contact * (1.25 - .45 * vel) * (440 / f0) ** .3 * SR))
    push = np.sin(np.pi * np.arange(c) / c)
    gain = np.abs((push * np.exp(-1j * TAU * f0 / SR * np.arange(c))).sum())
    y = signal.oaconvolve(y, push / gain)[:n]
    if bloom: y *= 1 - .55 * np.exp(-secs(n) / bloom)
    if tok:
        s = scratch(r, 30, *tokband, .006)
        y[:len(s)] += s * tok * vel
    off = int(dur * SR)
    y[off:] *= np.exp(-np.arange(n - off) / SR / release)
    return edges(y, .0005, .02) * vel ** 1.3


def vibes(m, vel, dur, r):
    """Vibraphone with soft cord mallets. The slowly turning discs are added on the bus, see motor()."""
    return strike(midi(m), vel, dur, r, ratio=[1, 3.98, 10.1, 17.9], amp=[1, .5, .16, .05], t60=[8, 1.6, .35, .12], fall=.6, contact=.0006, tok=.03, tokband=(300, 1800), split=.8, release=.15)


def motor(x, start=0, speed=5.2, depth=.35, spread=.8):
    """The discs in the resonator tubes of a vibraphone, or the tremolo of an electric piano (spread = pi): loudness goes round and round."""
    t = (start + np.arange(len(x))) / SR
    return x * (1 - depth * (.5 + .5 * np.sin(TAU * speed * t[:, None] + [0, spread])))


def marimba(m, vel, dur, r):
    return strike(midi(m), vel, dur, r, ratio=[1, 3.96, 9.5, 15.5], amp=[1, .6, .22, .07], t60=[1.5, .25, .07, .03], fall=.75, contact=.0006, tok=.14, tokband=(400, 1600), split=.5, bloom=.008, release=.06)


def musicbox(m, vel, dur, r):
    """A steel tooth, lifted and let go by a pin, in a small wooden case."""
    y = strike(midi(m), vel, dur, r, ratio=[1, 6.27, 17.5], amp=[1, .2, .05], t60=[2.6, .45, .1], fall=.55, contact=.00012, tok=.16, tokband=(1500, 7000), split=.7, release=.2)
    ir = body("box")
    turn = np.angle((ir * np.exp(-1j * TAU * float(hz(midi(m))) / SR * np.arange(len(ir)))).sum())
    box = np.real(signal.hilbert(signal.oaconvolve(y, ir)) * np.exp(-1j * turn))[:len(y)]  # in step with the tooth, or some notes would cancel out
    k = SR // 3
    return .6 * y + .6 * box * np.sqrt((y[:k] ** 2).mean() / (box[:k] ** 2).mean())        # all teeth equally loud, whatever the wood thinks of them


def glint(m, vel, dur, r):
    """Small glass: the modes of a wine glass, struck very softly."""
    return strike(midi(m), vel, dur, r, ratio=[1, 2.32, 4.25, 6.6], amp=[1, .5, .3, .15], t60=[3.4, 1.7, .8, .4], fall=.4, contact=.0001, tok=.12, tokband=(2000, 8000), split=1.5, release=.3)


def bikebell(vel, r, m="C7", rolls=7, laps=2, gap=.021):
    """Dring-dring. The lever spins a cog, the cog flicks a little clapper against a steel dome: a quick roll on the way in, one on the way back."""
    n = int(2.6 * SR)
    f0 = float(hz(midi(m)))
    ratio = np.array([1, 1.0026, 2.64, 2.655, 4.78, 4.80, 7.3])
    t60 = np.array([1.6, 1.45, .9, .8, .5, .45, .25])
    amp = np.array([1, .7, .7, .5, .28, .2, .12])
    out = np.zeros(n); at = 0.
    for lap in range(laps):
        for i in range(rolls):
            y = modes(f0 * ratio, t60, amp * r.uniform(.6, 1.4, 7), n, r.uniform(0, TAU, 7))
            s = scratch(r, 8, 2500, 9000, .0012); y[:len(s)] += s * .8
            k = int(at * SR)
            if at: out[k:] *= .62                                            # every touch also damps what is ringing
            out[k:] += (edges(y, .0002, 0) * vel * np.sin(np.pi * (i + 1) / (rolls + 1)) ** .5 * r.uniform(.8, 1.1))[:n - k]
            at += gap * r.uniform(.88, 1.12)
        at += .075
    return edges(out, .0003, .4) * .5


# ---------------------------------------------------------------- skins, wood, metal, seeds

def kick(vel, r):
    """A muffled bass drum, felt more than heard."""
    n = int(.42 * SR); t = secs(n)
    f = 53 + 58 * np.exp(-t / .02) + 8 * np.exp(-t / .1)
    y = np.sin(TAU * np.cumsum(f) / SR) * np.exp(-t / .085) + .3 * np.sin(TAU * np.cumsum(f * 1.593) / SR) * np.exp(-t / .035)
    s = lp(r.standard_normal(n), 900, 2) * np.exp(-t / .009) * np.minimum(1, t / .002)
    return hp(edges(y * np.minimum(1, t / .003) + .55 * s, .001, .08), 38) * vel ** 1.3


def rim(vel, r):
    """Cross-stick: the stick lies on the skin and its butt knocks on the hoop."""
    n = int(.16 * SR)
    f = np.array([338, 431, 870, 1245, 1690, 2240, 3120, 4300]) * r.uniform(.988, 1.012, 8)
    y = modes(f, [.085, .07, .05, .042, .036, .026, .018, .012], np.array([.35, .5, .45, 1., .8, .4, .25, .12]) * r.uniform(.8, 1.2, 8), n)
    push = np.hanning(int(.00075 * SR)); y = signal.oaconvolve(y, push / push.sum())[:n]
    s = scratch(r, 14, 700, 4200, .0025); y[:len(s)] += s * .35
    return edges(y, .0005, .03) * vel ** 1.3


def shaker(vel, r, back=False):
    """Seeds in a gourd: nobody hears a seed, only a crowd of tiny collisions that swells as they are thrown and stops at the wall."""
    n = int(.17 * SR); t = secs(n)
    up = (.029 if back else .021) * r.uniform(.9, 1.1)
    e = (t / up * np.exp(1 - t / up)) ** (2.4 if back else 2.8)
    hits = (r.random(n) < .05 + .6 * e) * r.standard_normal(n) * np.sqrt(e)
    lo, hi = (5900, 8000) if back else (6500, 8800)
    y = bp(hits, lo * .85, lo * 1.15, 1) + bp(hits, hi * .88, hi * 1.12, 1) * .9 + .06 * bp(hits, 1100, 2100, 1)
    return edges(lp(y, 8000 + 5000 * vel, 1), .002, .03) * vel ** 1.3 * 1.3


def brush_tap(vel, r, ring=1.):
    """Wire brush tapped on a snare drum: the wires land one after the other, the drum below answers."""
    n = int(.24 * SR); t = secs(n)
    w = r.standard_normal(n)
    e = np.clip(t / .005, 0, 1) ** 1.5 * (.75 * np.exp(-t / .02) + .25 * np.exp(-t / .045))
    y = bp(w, 1500, 6500, 1) * e + .5 * bp(np.roll(w, 999), 5000, 10000, 1) * np.clip(t / .007, 0, 1) * np.exp(-t / .045)
    f = np.array([176, 204, 262, 318, 407]) * r.uniform(.97, 1.03, 5)        # damped with a cloth: a thud, not a note
    y += ring * .42 * modes(f, [.085, .08, .07, .06, .05], [1, .9, .7, .5, .35], n) * np.minimum(1, t / .003)
    return edges(y, .001, .05) * vel ** 1.3


def brush_sweep(vel, dur, r):
    """The other brush draws a half circle: hush, with the grain of the coated skin."""
    n = int(dur * SR); t = np.arange(n) / n
    e = np.sin(np.pi * t ** .8) ** 1.6
    grain = 1 + .35 * np.clip(wander(n, 70, r), -2, 2)
    w = r.standard_normal(n) * (r.random(n) < .5)
    a, b = bp(w, 650, 1900, 1), bp(w, 1700, 5200, 1)
    return edges((a * (1 - .5 * t) + .7 * b * (.5 + .7 * t)) * e * grain, .004, .02) * vel ** 1.3


@lru_cache(None)
def _ride(i):
    r = dice("ride", i)
    n = int(2.6 * SR); t = secs(n)
    c = dice("ride metal")                                                   # the same cymbal every time, struck somewhere else
    f = np.sort(c.uniform(220, 15000, 900))
    T = np.interp(f, [220, 1000, 3000, 7000, 15000], [2.6, 2.2, 1.5, .8, .35]) * c.uniform(.6, 1.4, 900)
    a = np.interp(f, [220, 600, 1500, 3500, 7000, 15000], [.16, .3, .5, .55, .42, .16]) * np.abs(r.normal(0, 1, 900)) * .05
    low, high = f < 4500, f >= 4500
    y = modes(f[low], T[low], a[low], n, r.uniform(0, TAU, low.sum()))
    y += modes(f[high], T[high], a[high], n, r.uniform(0, TAU, high.sum())) * (1 - .8 * np.exp(-t / .012))   # the shimmer needs a moment to build
    ping = np.array([1180, 1763, 2491, 3277, 4120, 5333]) * r.uniform(.997, 1.003, 6)
    y += modes(ping, [.5, .42, .34, .28, .2, .15], np.array([.2, .3, .34, .28, .2, .12]) * r.uniform(.6, 1.3, 6), n, r.uniform(0, TAU, 6))
    s = scratch(r, 10, 2500, 9000, .0016); y[:len(s)] += .5 * s
    return edges(y, .0008, .5)


def ride(vel, r):
    """Ride cymbal under the tip of a light stick."""
    return lp(_ride(int(r.integers(8))), 5200 + 6500 * vel, 1) * vel ** 1.3 * .6


# ---------------------------------------------------------------- blown and sung phrases

def contour(notes, n, r, glide, scoop=0., vibrato=(5.2, 14, .3), drift=3.):
    """Pitch of a whole phrase in semitones. `notes` are (start, length, midi, velocity) in seconds; touching notes are slurred.
    vibrato = (speed Hz, depth in cents, seconds before it begins)."""
    t = secs(n)
    p = np.full(n, float(notes[0][2]))
    depth = np.zeros(n)
    for i, (a, d, m, v) in enumerate(notes):
        slur = i and a - (notes[i - 1][0] + notes[i - 1][1]) < .05
        if slur:
            x = np.clip((t - a + glide * .55) / glide, 0, 1)
            p += (m - notes[i - 1][2]) * x * x * (3 - 2 * x)
        else:
            p = np.where(t >= a - .03, m - scoop * np.exp(-np.maximum(t - a, 0) / .04), p)
        w = np.clip((t - a - vibrato[2]) / .45, 0, 1) * (t < a + d)
        depth = np.where(t >= a, w * min(1.25, .55 + d * .5), depth)
    speed = vibrato[0] * (1 + .05 * wander(n, 1.5, r))
    vib = np.sin(TAU * np.cumsum(speed) / SR + r.uniform(0, TAU))
    depth = lp(depth, 8, 1)
    return p + vib * depth * vibrato[1] / 100 + (drift * wander(n, 3, r) + .35 * drift * wander(n, 13, r)) / 100, vib * depth


def breath(notes, n, attack, release, sag=.12, swell=.15):
    """Loudness of a whole phrase: the tallest of the single note envelopes, so that slurred notes only dip."""
    t = secs(n); e = np.zeros(n)
    for a, d, m, v in notes:
        x = np.clip((t - a) / attack, 0, 1); y = np.clip((t - a - d) / release, 0, 1)
        u = np.clip((t - a) / max(d, .05), 0, 1)
        shape = 1 - sag * np.clip((t - a - attack) / .25, 0, 1) + (swell * np.sin(np.pi * u) if d > .6 else 0)
        e = np.maximum(e, v * (.5 - .5 * np.cos(np.pi * x)) * (.5 + .5 * np.cos(np.pi * y)) * shape)
    return lp(e, 45, 1)


def overtones(f0, e, shape, r, count, fmax=12000, step=96):
    """Additive synthesis: `shape(h, f, e)` gives the strength of overtone h at frequency f while the player blows e."""
    n = len(f0); ph = TAU * np.cumsum(f0) / SR
    c = np.minimum(np.arange(0, n + step, step), n - 1); i = np.arange(n)
    y = np.zeros(n)
    for h in range(1, count + 1):
        f = h * f0[c]
        if f.min() > fmax: break
        a = shape(h, f, e[c]) * np.clip((fmax - f) / (fmax * .2), 0, 1)
        y += np.interp(i, c, a) * np.sin(h * ph + (0 if h == 1 else r.uniform(0, TAU)))
    return y


def phrase_length(notes, tail):
    return int((max(a + d for a, d, *_ in notes) + tail) * SR)


def whistle(notes, r):
    """Somebody whistling while they wait. Lips make an almost pure tone; what makes it human is the air around the note and the unsteady pitch."""
    n = phrase_length(notes, .25)
    p, vib = contour(notes, n, r, .08, .5, (5.5, 26, .28), 5.)
    e = breath(notes, n, .055, .09, .1, .2) * (1 + .10 * vib) * (1 + .05 * wander(n, 9, r))
    f = hz(p)
    y = overtones(f, e, lambda h, f, e: e * [0, 1, .006, .003][h], r, 3)
    w = r.standard_normal(n)
    ph = TAU * np.cumsum(f) / SR                                             # breath noise sits around the note: move low noise up to it
    near = lp(w, 140, 2) * np.sin(ph) + lp(np.roll(w, 5000), 140, 2) * np.cos(ph)
    air = bp(np.roll(w, 9000), 2500, 9000, 2)
    puff = np.zeros(n)
    for a, d, m, v in notes:
        k = int(a * SR); q = np.arange(min(n - k, int(.12 * SR))) / SR
        puff[k:k + len(q)] += v * np.exp(-q / .025)
    return edges(y + near * e ** .8 * 1.5 + air * (.010 * e ** .6 + .03 * puff), .004, .05)


def flugel(notes, r, dark=1.):
    """Flugelhorn: the louder it is blown, the more overtones the bell lets out."""
    n = phrase_length(notes, .3)
    p, vib = contour(notes, n, r, .045, .4, (5.0, 13, .38), 3.)
    e = breath(notes, n, .055, .10, .14, .22) * (1 + .05 * vib) * (1 + .025 * wander(n, 8, r))
    f = hz(p)
    def shape(h, f, e):
        fc = (480 + 1250 * e) * dark
        return e ** (1 + .12 * (h - 1)) * h ** -.25 / (1 + (f / fc) ** 2) ** 1.35 * (1 + .6 * np.exp(-.5 * (np.log2(f / 620) / .5) ** 2))
    y = overtones(f, e, shape, r, 22, 9000)
    lip = np.zeros(n)
    for a, d, m, v in notes:
        k = int(a * SR); q = np.arange(min(n - k, int(.06 * SR))) / SR
        lip[k:k + len(q)] += v * np.minimum(1, q / .004) * np.exp(-q / .012)
    w = r.standard_normal(n)
    y += bp(w, 350, 1800, 1) * lip * .16 + bp(np.roll(w, 7000), 600, 3500, 1) * e * .012
    return edges(warmth(y, .5, .1), .003, .05) * .8


def theremin(notes, r):
    """A hand in the air: wide vibrato, every step is a slide."""
    n = phrase_length(notes, .5)
    p, vib = contour(notes, n, r, .16, .8, (5.7, 34, .16), 5.)
    e = breath(notes, n, .14, .24, .05, .3) * (1 + .14 * vib)
    def shape(h, f, e):
        voice = 1 + 1.6 * np.exp(-.5 * (np.log2(f / 950) / .35) ** 2) + .9 * np.exp(-.5 * (np.log2(f / 2500) / .25) ** 2)
        return e * [0, 1, .46, .24, .12, .07, .04, .022, .012][h] * voice
    y = overtones(hz(p), e, shape, r, 8, 9000)
    return edges(warmth(y * .6, .8, .12), .01, .1)


# ---------------------------------------------------------------- sections

def brass_stab(ms, vel, dur, r, wah=0.):
    """Three horns with cup mutes, close together but not quite: one lump of harmony. Stereo."""
    n = int((dur + .25) * SR)
    out = np.zeros((n, 2))
    for i, m in enumerate(ms):
        for who in range(2):
            late = max(0, r.normal(.006, .005))
            notes = [(late, dur * r.uniform(.94, 1.04), midi(m), vel * r.uniform(.9, 1.05))]
            p, vib = contour(notes, n, r, .03, .5, (5.2, 8, .3), 3.)
            e = breath(notes, n, .022, .07, .35, 0.)
            det = r.normal(0, 3.5) / 100
            def shape(h, f, e):
                fc = 700 + 1900 * e
                mute = .28 + 1.5 * np.exp(-.5 * (np.log2(f / 980) / .42) ** 2) + .5 * np.exp(-.5 * (np.log2(f / 2100) / .3) ** 2)
                return e ** (1 + .08 * (h - 1)) * h ** -.2 / (1 + (f / fc) ** 2) ** 1.2 * mute
            y = overtones(hz(p + det), e, shape, r, 20, 7000)
            k = int(.05 * SR); q = np.arange(k) / SR
            y[:k] += bp(r.standard_normal(k), 400, 2200, 1) * np.exp(-q / .01) * np.minimum(1, q / .003) * vel * .12
            out += pan(y, (i - (len(ms) - 1) / 2) * .22 + (who - .5) * .12)
    if wah:
        t = secs(n)[:, None]; w = np.clip((t - .03) / (dur * .7), 0, 1)
        out = lp(out, 750, 2) * (1 - w) + out * w
    return edges(out, .002, .04) * .25


def accordion(m, vel, dur, r, attack=.08, release=.10, swell=.25, mellow=1.):
    """One button of an accordion: two free reeds, a hair apart, so that the note trembles. A reed lets air through in puffs, and it
    starts flat until it has found its swing. Stereo, because the reeds sit apart."""
    n = int((dur + release * 1.6) * SR); t = secs(n)
    u = np.clip(t / max(dur, .1), 0, 1)
    e = np.clip(t / attack, 0, 1); e = e * e * (3 - 2 * e) * (1 + swell * np.sin(np.pi * u))
    e *= np.where(t > dur, .5 + .5 * np.cos(np.pi * np.clip((t - dur) / release, 0, 1)), 1) * (1 + .05 * wander(n, 6, r))
    out = np.zeros((n, 2))
    for cents, g, side in ((-3, 1., -.4), (5, .8, .4)):
        bend = cents + r.normal(0, 1) - 38 * r.uniform(.6, 1.3) * np.exp(-t / .055) + 3.5 * wander(n, 5, r)
        puff, uneven = .21 * r.uniform(.92, 1.08), r.uniform(.75, 1.3, 64)
        def shape(h, f, e):
            a = np.abs(np.sin(np.pi * h * puff)) / h ** .6 / (1 + (f / (1900 * mellow)) ** 2) ** .85 * uneven[h]
            a = a * (1 + .9 * np.exp(-.5 * (np.log2(f / 480) / .4) ** 2) + .8 * np.exp(-.5 * (np.log2(f / 1500) / .35) ** 2))
            return a * np.maximum(e, 0) ** (1 + .6 * min(1, (h - 1) / 6))
        out += pan(overtones(hz(midi(m) + bend / 100), e, shape, r, 60, 8000) * g, side)
    s = scratch(r, 20, 300, 2200, .005)                                      # buttons and valves
    k = int(dur * SR)
    out[:len(s)] += s[:, None] * .12; out[k:k + len(s)] += s[:n - k, None] * .08
    out += bp(r.standard_normal((n, 2)), 700, 4000, 1) * e[:, None] * .015
    return edges(out, .002, .03) * vel * .25


# resonances of the mouth: frequency, width, strength
VOWEL = {"oo": ((330, 70, 1.), (760, 90, .35), (2500, 140, .04), (3400, 170, .02)), "oh": ((460, 80, 1.), (830, 90, .5), (2650, 140, .063), (3500, 180, .03)),
         "ah": ((760, 90, 1.), (1200, 110, .56), (2800, 150, .18), (3700, 200, .10))}


def singer(m, dur, r, vowel, n, attack, throat=1.):
    """One voice: vocal cords, then a mouth. The overtones wander through the resonances of the mouth as the voice shakes, and that is the life in it."""
    size = r.normal(1, .05) * throat
    notes = [(max(0, r.normal(.05, .04)), dur * r.uniform(.95, 1.02), midi(m) + r.normal(0, .14), 1.)]
    p, vib = contour(notes, n, r, .05, r.uniform(.2, .8), (r.uniform(5, 6.2), r.uniform(.6, 1.3) * 42, r.uniform(.1, .5)), 12.)
    e = breath(notes, n, attack, .3, .05, .15) * (1 + .06 * vib) * (1 + .05 * wander(n, 7, r))
    mouth = [(c * size * r.uniform(.97, 1.03), b, g) for c, b, g in VOWEL[vowel]]
    def shape(h, f, e):
        return e * h ** -.65 * (sum(g / np.sqrt((1 - (f / c) ** 2) ** 2 + (f * b / c ** 2) ** 2) * (b / c) for c, b, g in mouth) + .004)
    y = overtones(hz(p), e, shape, r, 24, 9000)
    w = r.standard_normal(n)
    return y + sum(g * bp(w, c * .9, c * 1.1, 1) for c, b, g in mouth) * e * .10


def choir(m, vel, dur, r, vowel="ah", attack=.3, release=.5, glass=.2, voices=5):
    """A small choir behind glass: a few voices on every note, and above them the ring of a bowed wine glass. Stereo."""
    n = int((dur + release) * SR); t = secs(n)
    f0 = float(hz(midi(m)))
    y = np.zeros((n, 2))
    for i in range(voices):
        y += pan(singer(m, dur, r, vowel, n, attack), (i / max(1, voices - 1) - .5) * 1.5) / np.sqrt(voices)
    if glass:
        g = modes([f0 * 2, f0 * 2.003, f0 * 4.64], 1e4, [.5, .4, .07], n, r.uniform(0, TAU, 3)) * (1 + .3 * wander(n, 1.2, r))
        e = np.clip(t / (attack + .3), 0, 1) * np.clip((dur + release - t) / release, 0, 1)
        y += pan(g * glass * .3 * np.sin(np.pi / 2 * e) ** 2, r.uniform(-.5, .5))
    return edges(y, .005, .05) * vel


def strings(m, vel, dur, r, attack=.35, release=.7, desks=4, bright=1.):
    """A small string section: every player has an own idea of the pitch, an own vibrato and an own bow arm. Stereo."""
    n = int((dur + release) * SR); t = secs(n)
    m = midi(m); out = np.zeros((n, 2))
    e = np.sin(np.pi / 2 * np.clip(t / attack, 0, 1) * np.clip((dur + release - t) / release, 0, 1)) ** 2
    box = [(f * r.uniform(.94, 1.06), g) for f, g in ((280, .8), (460, 1.), (950, .6), (2300, .7))]      # what a violin's body likes to say
    for i in range(desks):
        notes = [(max(0, r.normal(.03, .03)), dur + release, m + r.normal(0, .06), 1.)]
        p, vib = contour(notes, n, r, .05, r.uniform(0, .25), (r.uniform(4.9, 6.1), r.uniform(9, 17), r.uniform(.15, .5)), 4.)
        arm = np.clip(1 + .16 * wander(n, 1.1, r) + .07 * wander(n, 6, r), .4, 1.6)
        uneven = r.uniform(.7, 1.3, 64)
        def shape(h, f, a):
            fc = (1500 + 900 * vel) * bright * a
            return a * uneven[h] / h ** .85 / (1 + (f / fc) ** 2) ** .8 * (.5 + sum(g * np.exp(-.5 * (np.log2(f / c) / .28) ** 2) for c, g in box))
        y = overtones(hz(p), arm * (1 + .03 * vib), shape, r, 30, 7500)
        y += bp(r.standard_normal(n), 1200, 4200, 1) * arm * .022                # rosin
        out += pan(y, (i / max(1, desks - 1) - .5) * 1.3 + r.uniform(-.1, .1)) / np.sqrt(desks)
    return edges(out * e[:, None], .004, .03) * vel * .5


# ---------------------------------------------------------------- electric piano

def chorus(x, depth=.8, speed=.8):
    """A second, slightly late copy on each side whose pitch sways. The sway closes on itself when `speed` fits the length of x."""
    t = np.arange(len(x)); n = len(x)
    out = x.copy()
    for ch, turn in ((0, 0.), (1, np.pi / 2)):
        out[:, ch] += depth * np.interp((t - SR * (.0125 + .0025 * np.sin(TAU * speed * t / SR + turn))) % n, t, x[:, ch])
    return out / np.sqrt(1 + depth ** 2)


def epiano(m, vel, dur, r):
    """A steel tine swings past a pickup that is not quite centred: soft notes sing, hard notes bark. Add motor(spread=pi) on the bus."""
    m = midi(m); f0 = float(hz(m)) * 2 ** (r.normal(0, 1.5) / 1200)
    rel = .09; n = int((dur + rel * 5) * SR); n2 = 2 * n
    T = 8 * (262 / f0) ** .5
    # at 88.2 kHz: modes() counts in samples, so halve frequencies and double times
    x = modes(np.array([f0, f0 * 1.0011]) / 2, np.array([T, T * .5]) * 2, [.8, .25], n2)
    tine = modes(np.array([f0 * 6.2, f0 * 6.24, f0 * 13.9]) / 2, np.array([.42, .3, .06]) * 2, np.array([.05, .03, .02]) * (.35 + vel), n2)
    def hammer(y, touch, f):                                                 # neoprene tips: harder towards the treble, or they would swallow the note
        push = np.hanning(int(touch * (262 / f0) ** .9) + 8)
        return signal.oaconvolve(y, push / np.abs((push * np.exp(-1j * TAU * f / SR / 2 * np.arange(len(push)))).sum()))[:n2]
    x = hammer(x, 170, f0) + hammer(tine, 60, f0 * 6.2) * .25 * min(1, (330 / f0) ** .6)
    swing, aside = (.22 + .48 * vel) * (330 / f0) ** .12, .25 * r.uniform(.94, 1.06)
    y = np.gradient(1 / (1 + ((swing * x - aside) / .62) ** 2)) * SR * 2 / (TAU * f0)
    y = signal.resample_poly(y, 1, 2)[:n]
    s = scratch(r, 30, 120, 900, .008); y[:len(s)] += s * .07 * vel
    off = int(dur * SR)
    y[off:] *= np.exp(-np.arange(n - off) / SR / rel)
    y = lp(y, 4200, 1) - .25 * lp(y, 160, 1)
    return edges(warmth(y, .6, .08), .0008, .02) * vel ** .55 * .9
