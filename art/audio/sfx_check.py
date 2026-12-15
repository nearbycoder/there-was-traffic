"""
sfx_check - ears for somebody who cannot hear. Measures sounds and draws them.

    art/.venv/bin/python art/audio/sfx_check.py                     # table of every master in build/audio/sfx
    art/.venv/bin/python art/audio/sfx_check.py press_1 green       # only these, plus a picture in build/audio/looks/
    art/.venv/bin/python art/audio/sfx_check.py --ears honk_bell    # also ask the sound classifier built into macOS what it hears

loud    perceived loudness in LUFS (BS.1770 K-weighting). One-shots: their loudest 200 ms, because the ear adds up about that
        much. Loops: the whole loop. Mono counts as playing from both speakers.
phone   how much quieter it gets on a phone speaker that plays nothing below about 350 Hz
peak    true peak in dBFS (4x oversampled).  crest: peak above the RMS of the sounding part
cent    spectral centroid in Hz.  sharp: sharpness in acum (Zwicker; speech is about 1.1, hiss about 3)
2-5k    share of the K-weighted energy between 2 and 5 kHz, where ears tire first.  <40: energy below 40 Hz against the total, dB
start   ms until the sound is there (-40 dB of its peak).  end: level of the last ms against the peak, dB
width   side against mid in dB; "mono" for mono
"""
import os, subprocess, sys, tempfile
import numpy as np
import soundfile as sf
from PIL import Image, ImageDraw, ImageFont
from scipy import signal

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE))
MASTERS = os.path.join(ROOT, "build", "audio", "sfx"); LOOKS = os.path.join(ROOT, "build", "audio", "looks")
SR = 44100
LOOPS = ("amb_day", "amb_night", "amb_space", "roll", "engine")


# ---------------------------------------------------------------- numbers

def _kfilter(fs=SR):
    K = np.tan(np.pi * 1681.974450955533 / fs); Q = .7071752369554196; V = 10 ** (3.999843853973347 / 20); B = V ** .4996667741545416; a = 1 + K / Q + K * K
    s1 = [(V + B * K / Q + K * K) / a, 2 * (K * K - V) / a, (V - B * K / Q + K * K) / a, 1, 2 * (K * K - 1) / a, (1 - K / Q + K * K) / a]
    K = np.tan(np.pi * 38.13547087602444 / fs); Q = .5003270373238773; a = 1 + K / Q + K * K
    return np.array([s1, [1, -2, 1, 1, 2 * (K * K - 1) / a, (1 - K / Q + K * K) / a]])
_K = _kfilter()
_PHONE = np.vstack([signal.butter(2, 350, "high", fs=SR, output="sos"), signal.butter(1, 9000, "low", fs=SR, output="sos")])

def _power(x):
    x = np.atleast_2d(x); p = (x ** 2).sum(0); return 2 * p if x.shape[0] == 1 else p

def loudness(x, phone=False, loop=False):
    """LUFS of the loudest 200 ms, or of the whole sound for loops."""
    x = np.atleast_2d(x)
    if loop: x = np.tile(x, 2)
    else: x = np.pad(x, ((0, 0), (0, int(.2 * SR))))
    if phone: x = signal.sosfilt(_PHONE, x)
    p = _power(signal.sosfilt(_K, x))
    if loop: return -.691 + 10 * np.log10(p[len(p) // 2:].mean() + 1e-15)
    w = int(.2 * SR); c = np.cumsum(np.r_[0, p]); return -.691 + 10 * np.log10((c[w:] - c[:-w]).max() / w + 1e-15)

def true_peak(x): return 20 * np.log10(np.abs(signal.resample_poly(np.atleast_2d(x), 4, 1, axis=-1)).max() + 1e-9)

def _spectrum(x, weighted=True):
    m = np.atleast_2d(x)
    if weighted: m = signal.sosfilt(_K, m)
    n = max(m.shape[1], SR // 4); return np.fft.rfftfreq(n, 1 / SR), (np.abs(np.fft.rfft(m, n)) ** 2).sum(0)

_BARK = np.array([20, 100, 200, 300, 400, 510, 630, 770, 920, 1080, 1270, 1480, 1720, 2000, 2320, 2700, 3150, 3700, 4400, 5300, 6400, 7700, 9500, 12000, 15500])
def sharpness(x):
    """Zwicker sharpness, simplified: specific loudness per critical band with spreading, for the loudest 200 ms at a normal listening level."""
    m = np.atleast_2d(x).mean(0); p = np.convolve(m ** 2, np.ones(int(.2 * SR)), "full"); e = int(np.argmax(p)); s = m[max(0, e - int(.2 * SR)):e + 1]
    s = np.pad(s, (0, max(0, SR // 4 - len(s)))); f = np.fft.rfftfreq(len(s), 1 / SR); P = np.abs(np.fft.rfft(s)) ** 2
    L = np.array([10 * np.log10(P[(f >= a) & (f < b)].sum() + 1e-20) for a, b in zip(_BARK[:-1], _BARK[1:])])
    L += 68 - 10 * np.log10(P.sum() + 1e-20); z = np.arange(24) + .5; fc = np.sqrt(_BARK[:-1] * _BARK[1:]); E = np.zeros(24)
    for i in range(24):
        up = np.maximum(24 + 230 / fc[i] - .2 * L[i], 4); E += 10 ** ((L[i] - np.where(z > z[i], up * (z - z[i]), 27 * (z[i] - z))) / 10)
    k = fc / 1000; Tq = 3.64 * k ** -.8 - 6.5 * np.exp(-.6 * (k - 3.3) ** 2) + 1e-3 * k ** 4; T = 10 ** (np.minimum(Tq, 60) / 10)
    N = .08 * T ** .23 * np.maximum((.5 + .5 * E / T) ** .23 - 1, 0); g = np.where(z > 15.8, .15 * np.exp(.42 * (z - 15.8)) + .85, 1)
    return float(.11 * (N * g * z).sum() / (N.sum() + 1e-12))

def onsets(x, loop=False):
    """Moments where something new starts (ms)."""
    m = np.pad(np.atleast_2d(x).mean(0), (512, 512), mode="wrap" if loop else "constant"); h = 88; f, t, S = signal.stft(m, SR, nperseg=512, noverlap=512 - h, boundary=None)
    M = np.log1p(np.abs(S) / (np.abs(S).max() + 1e-12) * 300)[:260]; d = np.maximum(M[:, 2:] - M[:, :-2], 0).mean(0)
    k, _ = signal.find_peaks(d, height=max(d.max() * .22, .02), distance=int(.028 * SR / h), prominence=d.max() * .12)
    return [max(0, int(round(((i + 2) * h + 256 - 512) / SR * 1000))) for i in k]

_NAMES = "C C# D Eb E F F# G Ab A Bb B".split()
def note(f):
    m = 69 + 12 * np.log2(f / 440); r = int(round(m)); return f"{_NAMES[r % 12]}{r // 12 - 1}{100 * (m - r):+.0f}"

def partials(x, k=3):
    """The strongest steady tones, as notes with cents."""
    m = np.atleast_2d(x).mean(0); n = len(m); w = m * np.hanning(n + 2)[1:-1]; N = max(1 << 17, n); P = np.abs(np.fft.rfft(signal.sosfilt(_K, w), N)); f = np.fft.rfftfreq(N, 1 / SR)
    lo = int(60 * N / SR); pk, _ = signal.find_peaks(P[lo:], distance=max(1, int(30 * N / SR)), height=P[lo:].max() * .08); pk = pk[np.argsort(-P[lo:][pk])][:k] + lo
    return " ".join(note(f[i]) for i in pk)

def measure(x, loop=False):
    x = np.atleast_2d(x); m = x.mean(0); pk = np.abs(x).max() + 1e-12; on = np.abs(x).max(0) > pk * .01; i = int(np.argmax(on)); j = len(on) - int(np.argmax(on[::-1]))
    f, P = _spectrum(x); tot = P.sum() + 1e-30; _, R = _spectrum(x, False); L = loudness(x, loop=loop); tp = true_peak(x)
    d = dict(sec=x.shape[1] / SR, loud=L, phone=loudness(x, True, loop) - L, peak=tp, crest=20 * np.log10(pk) - 10 * np.log10((x[:, i:j] ** 2).mean() + 1e-15),
             cent=float((f * P).sum() / tot), sharp=sharpness(x), mid=100 * P[(f >= 2000) & (f < 5000)].sum() / tot, low=10 * np.log10(R[f < 40].sum() / (R.sum() + 1e-30) + 1e-9),
             start=i / SR * 1000, end=20 * np.log10(np.abs(x[:, -44:]).max() / pk + 1e-6), width=None, onsets=onsets(x, loop), tones=partials(x))
    if x.shape[0] == 2: s = (x[0] - x[1]) / 2; d["width"] = 10 * np.log10((s ** 2).mean() / ((m ** 2).mean() + 1e-15) + 1e-9)
    return d

def seam(x, clean=None):
    """Does a loop click where it starts again? Octave by octave, how far the energy around the seam (5 ms) sticks out of what
    the clean loop has there anyway (60 ms around it), in dB. Anything 40 dB below the whole sound counts as inaudible."""
    x = np.atleast_2d(x).mean(0); clean = x if clean is None else np.atleast_2d(clean).mean(0); n = len(x); f = np.fft.rfftfreq(n, 1 / SR); w = int(.005 * SR); worst = -99
    floor = (clean ** 2).mean() * 1e-4; near = np.r_[-w:w]; around = np.r_[-12 * w:12 * w]; X, C = np.fft.rfft(x), np.fft.rfft(clean); box = np.fft.rfft(np.r_[np.ones(w), np.zeros(n - w)]) / w
    for c in 88 * 2.0 ** np.arange(8):
        band = np.exp(-.5 * (np.log2(np.maximum(f, 1) / c) / .42) ** 2); p, q = (np.roll(np.fft.irfft(np.fft.rfft(np.fft.irfft(S * band, n) ** 2) * box, n), -w // 2) for S in (X, C))
        worst = max(worst, 10 * np.log10((p[near].max() + floor) / (q[around].max() + floor)))
    return worst

def compare(wav, ogg, loop):
    """Is the OGG still the same sound? Returns a complaint, or nothing."""
    a, b = (sf.read(p, always_2d=True)[0].T for p in (wav, ogg)); bad = []; top = np.abs(b).max(); move = loudness(b, loop=loop) - loudness(a, loop=loop)
    if a.shape != b.shape: return f"shape {a.shape} became {b.shape}"
    if abs(move) > .5: bad.append(f"loudness moved {move:+.2f}")
    if true_peak(b) > -.5: bad.append(f"peak {true_peak(b):.1f}")
    if loop and seam(b, a) > 1.5: bad.append(f"seam {seam(b, a):.1f} dB")
    if not loop and np.abs(b[:, [0, -1]]).max() > .01 * top: bad.append(f"starts or ends with a click, {20 * np.log10(np.abs(b[:, [0, -1]]).max() / top):.0f} dB")
    if not loop and measure(b)["start"] > 5: bad.append(f"starts after {measure(b)['start']:.1f} ms")
    return ", ".join(bad)

HEAD = f"{'sound':14}{'sec':>6}{'loud':>7}{'phone':>7}{'peak':>7}{'crest':>6}{'cent':>6}{'sharp':>6}{'2-5k':>6}{'<40':>5}{'start':>6}{'end':>5}{'width':>6}  tones / onsets in ms"
def row(name, d):
    w = "mono" if d["width"] is None else f"{d['width']:.0f}"; on = d["onsets"]; o = " ".join(map(str, on[:9])) + (f" +{len(on) - 9}" if len(on) > 9 else "")
    return (f"{name:14}{d['sec']:6.2f}{d['loud']:7.1f}{d['phone']:7.1f}{d['peak']:7.1f}{d['crest']:6.1f}{d['cent']:6.0f}{d['sharp']:6.2f}{d['mid']:5.0f}%{d['low']:5.0f}"
            f"{d['start']:6.1f}{d['end']:5.0f}{w:>6}  {d['tones']} / {o}")


# ---------------------------------------------------------------- pictures

F0, OCT, PER = 45.0, 8.5, 15
def scalogram(x, cols, span):
    """Energy over time and log frequency (Gaussian filter bank): sharp in time at the top, sharp in pitch at the bottom."""
    n = len(x); N = 1 << int(np.ceil(np.log2(n + 2048))); X = np.fft.fft(x, N); f = np.fft.fftfreq(N, 1 / SR); out = np.zeros((int(OCT * PER), cols)); edge = np.linspace(0, span * SR, cols + 1).astype(int)
    for r in range(out.shape[0]):
        c = F0 * 2 ** (r / PER); s = max(c / 13, 14); y = np.abs(np.fft.ifft(X * 2 * np.exp(-.5 * ((f - c) / s) ** 2) * (f > 0)))[:n] ** 2; C = np.cumsum(np.r_[0, y])
        a, b = np.minimum(edge[:-1], n), np.minimum(np.maximum(edge[1:], edge[:-1] + 1), n); out[r] = np.where(b > a, (C[b] - C[a]) / np.maximum(b - a, 1), 0)
    return out

_MAP = np.array([(8, 6, 20), (40, 18, 84), (101, 26, 110), (165, 44, 96), (220, 74, 62), (247, 125, 21), (252, 186, 60), (252, 253, 191)], float)
def _colour(v):
    v = np.clip(v, 0, 1) * (len(_MAP) - 1); i = np.minimum(v.astype(int), len(_MAP) - 2); return (_MAP[i] + (_MAP[i + 1] - _MAP[i]) * (v - i)[..., None]).astype(np.uint8)

def _font(s):
    try: return ImageFont.truetype(os.path.join(ROOT, "art", "fonts", "Overpass-SemiBold.ttf"), s)
    except OSError: return ImageFont.load_default()

def picture(name, x, w=440, h=300, span=None, text=""):
    """One sound: name, waveform, spectrogram from 45 Hz to 16 kHz."""
    m = np.atleast_2d(x); mono = m.mean(0); span = span or max(len(mono) / SR * 1.02, .12); im = Image.new("RGB", (w, h), (24, 20, 34)); d = ImageDraw.Draw(im); L, T, WH = 30, 18, 44; cw = w - L - 4
    d.text((4, 2), name, fill=(255, 240, 200), font=_font(13)); d.text((w - 6, 3), text, fill=(170, 160, 190), font=_font(11), anchor="ra")
    e = np.linspace(0, span * SR, cw + 1).astype(int); pk = np.abs(mono).max() + 1e-9
    for c in range(cw):
        s = mono[e[c]:max(e[c + 1], e[c] + 1)]
        if len(s): d.line([(L + c, T + WH / 2 - s.max() / pk * WH / 2), (L + c, T + WH / 2 - s.min() / pk * WH / 2)], fill=(120, 205, 190))
    y0 = T + WH + 4; sh = h - y0 - 14; S = scalogram(mono, cw, span); dB = 10 * np.log10(S + 1e-14); dB -= dB.max()
    im.paste(Image.fromarray(_colour(1 + dB / 62)[::-1]).resize((cw, sh), Image.BILINEAR), (L, y0))
    for f in (100, 200, 500, 1000, 2000, 5000, 10000):
        y = y0 + sh - np.log2(f / F0) / OCT * sh; d.line([(L, y), (L + cw, y)], fill=(90, 84, 110), width=1); d.text((L - 3, y), f"{f // 1000}k" if f >= 1000 else str(f), fill=(170, 160, 190), font=_font(10), anchor="rm")
    step = next(s for s in (.01, .02, .05, .1, .2, .5, 1, 2) if span / s <= 9)
    for i in range(int(span / step) + 1): X = L + i * step / span * cw; d.line([(X, y0 + sh), (X, y0 + sh + 3)], fill=(170, 160, 190)); d.text((X, y0 + sh + 2), f"{i * step:g}", fill=(170, 160, 190), font=_font(10), anchor="ma")
    return im

def sheet(sounds, path, cols=4, w=440, h=300):
    """Many sounds on one picture. sounds: [(name, x)]"""
    rows = -(-len(sounds) // cols); im = Image.new("RGB", (cols * (w + 4), rows * (h + 4)), (60, 52, 80))
    for i, (name, x) in enumerate(sounds): d = measure(x, name in LOOPS); im.paste(picture(name, x, w, h, text=f"{d['loud']:.0f} LUFS  sharp {d['sharp']:.1f}  phone {d['phone']:.0f}"), (i % cols * (w + 4) + 2, i // cols * (h + 4) + 2))
    os.makedirs(os.path.dirname(path), exist_ok=True); im.save(path); return path


# ---------------------------------------------------------------- a second opinion

def ears(names, folder=MASTERS, window=1.0):
    """What the sound classifier of macOS hears: {name: 'label .93, ...'}. Empty on other systems.
    It gets a faint room noise as well: it was trained on recordings, and hears mosquitoes in perfect silence."""
    tool = os.path.join(ROOT, "build", "audio", "listen"); src = os.path.join(HERE, "listen.swift")
    if sys.platform != "darwin": return {}
    if not os.path.exists(tool) or os.path.getmtime(tool) < os.path.getmtime(src):
        os.makedirs(os.path.dirname(tool), exist_ok=True)
        if subprocess.run(["xcrun", "swiftc", "-O", src, "-o", tool]).returncode: return {}
    with tempfile.TemporaryDirectory() as tmp:
        for n in names:
            x, _ = sf.read(os.path.join(folder, n + ".wav"), always_2d=True)
            if n in LOOPS: k = int(.3 * SR); x = np.tile(x, (int(np.ceil(3 * SR / len(x))), 1)); x[:k] *= np.linspace(0, 1, k)[:, None]; x[-k:] *= np.linspace(1, 0, k)[:, None]      # no loop starts with a bang
            x = x.T * 10 ** ((-20 - loudness(x.T)) / 20); x *= min(1, .95 / np.abs(x).max()); lead = np.zeros((x.shape[0], int(.12 * SR)))
            x = np.concatenate([lead, x, np.zeros((x.shape[0], max(int(.15 * SR), int(window * 1.3 * SR) - x.shape[1])))], 1)
            x = x + signal.lfilter([.05], [1, -.95], np.random.default_rng(1).standard_normal(x.shape[1])) * 10 ** (-52 / 20); sf.write(os.path.join(tmp, n + ".wav"), x.T, SR, subtype="PCM_16")
        out = subprocess.run([tool, str(window)] + [os.path.join(tmp, n + ".wav") for n in names], capture_output=True, text=True).stdout
    return dict(l.split(".wav\t", 1) for l in out.splitlines() if ".wav\t" in l)


if __name__ == "__main__":
    args = [a for a in sys.argv[1:] if not a.startswith("--")]; names = args or sorted(f[:-4] for f in os.listdir(MASTERS) if f.endswith(".wav"))
    S = [(n, sf.read(os.path.join(MASTERS, n + ".wav"), always_2d=True)[0].T) for n in names]; print(HEAD)
    for n, x in S: print(row(n, measure(x, n in LOOPS)))
    if args or "--looks" in sys.argv:
        for i in range(0, len(S), 12): print(sheet(S[i:i + 12], os.path.join(LOOKS, f"{S[i][0]}.png"), cols=min(4, len(S))))
    if "--ears" in sys.argv:
        heard = ears(names)
        for n in names: print(f"{n:14}{heard.get(n, '')}")
