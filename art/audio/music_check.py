"""
music_check - ears for a composer who has none: measures sound files and draws pictures of them.

    art/.venv/bin/python art/audio/music_check.py                      # the whole score: mix, seams, tuning, harmony, registers, the other pieces, the .ogg files
    art/.venv/bin/python art/audio/music_check.py a.wav b.ogg          # only these files: one line of numbers and one picture each

Numbers: LUFS (ITU-R BS.1770, gated), peak and true peak in dBFS, crest factor, spectral centroid, share of energy between
2 and 5 kHz, stereo width (side against mid) and mono loss, onsets. Pictures go to build/audio/pictures.
"""
import os
import sys

import numpy as np
import soundfile as sf
from PIL import Image, ImageDraw, ImageFont
from scipy import signal

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
PICTURES = os.path.join(ROOT, "build", "audio", "pictures")


def load(path):
    x, sr = sf.read(path, always_2d=True)
    return (np.repeat(x, 2, 1) if x.shape[1] == 1 else x[:, :2]), sr


def dB(x, floor=-120.):
    return float(np.maximum(20 * np.log10(np.maximum(np.abs(x), 1e-12)), floor)) if np.ndim(x) == 0 else np.maximum(20 * np.log10(np.maximum(np.abs(x), 1e-12)), floor)


# ---------------------------------------------------------------- loudness

def k_weight(x, sr):
    """The two filters of BS.1770: a lift for the head, a cut for the rumble."""
    K, Q, Vh = np.tan(np.pi * 1681.974450955533 / sr), .7071752369554196, 10 ** (3.999843853973347 / 20)
    Vb = Vh ** .4996667741545416
    a0 = 1 + K / Q + K * K
    x = signal.lfilter(np.array([Vh + Vb * K / Q + K * K, 2 * (K * K - Vh), Vh - Vb * K / Q + K * K]) / a0, [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0], x, axis=0)
    K, Q = np.tan(np.pi * 38.13547087602444 / sr), .5003270373238773
    a0 = 1 + K / Q + K * K
    return signal.lfilter([1, -2, 1], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0], x, axis=0)


def blocks(x, sr, size=.4, hop=.1):
    z = k_weight(x, sr) ** 2
    c = np.concatenate([np.zeros((1, z.shape[1])), np.cumsum(z, 0)])
    n, h = int(size * sr), int(hop * sr)
    i = np.arange(0, max(1, len(x) - n + 1), h)
    return ((c[np.minimum(i + n, len(x))] - c[i]) / n).sum(1)


def lufs(x, sr=44100):
    p = blocks(x, sr)
    l = -.691 + 10 * np.log10(np.maximum(p, 1e-12))
    p1 = p[l > -70]
    if not len(p1): return -99.
    gate = -.691 + 10 * np.log10(p1.mean()) - 10
    return float(-.691 + 10 * np.log10(p[l > max(gate, -70)].mean()))


def lufs_curve(x, sr=44100, size=3., hop=.5):
    return -.691 + 10 * np.log10(np.maximum(blocks(x, sr, size, hop), 1e-9))


def true_peak(x):
    return dB(np.abs(signal.resample_poly(x, 4, 1, axis=0)).max())


# ---------------------------------------------------------------- spectrum, time, space

def stft(x, sr, size=4096, hop=1024):
    m = x.mean(1) if x.ndim == 2 else x
    m = np.pad(m, (size // 2, size))
    w = np.hanning(size)
    f = np.lib.stride_tricks.sliding_window_view(m, size)[::hop]
    return np.abs(np.fft.rfft(f * w, axis=1)) / w.sum() * 2, np.fft.rfftfreq(size, 1 / sr), np.arange(len(f)) * hop / sr


def spectrum(x, sr):
    f, p = signal.welch(x, sr, nperseg=8192, axis=0)
    return f, p.sum(1) if p.ndim == 2 else p


def centroid(x, sr):
    f, p = spectrum(x, sr)
    a = np.sqrt(p)
    return float((f * p).sum() / p.sum()), float((f * a).sum() / a.sum())


def band_share(x, sr, lo, hi):
    f, p = spectrum(x, sr)
    return float(10 * np.log10(p[(f >= lo) & (f < hi)].sum() / p.sum() + 1e-12))


def onsets(x, sr, hop=256, size=1024):
    """Times at which the spectrum suddenly grows."""
    S, _, t = stft(x, sr, size, hop)
    L = np.log1p(S * 2000)
    flux = np.maximum(np.diff(L, axis=0), 0).sum(1)
    flux = np.concatenate([[0], flux])
    local = signal.medfilt(flux, 31)
    k = np.ones(9) / 9
    thr = 1.35 * np.convolve(local, k, "same") + .12 * flux.max()
    pk, _ = signal.find_peaks(flux, distance=int(.05 * sr / hop))
    return t[pk[flux[pk] > thr[pk]]]


def width(x):
    """Side against mid in dB (0 = as much difference as sum, -20 = nearly mono), correlation, and what mono playback loses."""
    m, s = (x[:, 0] + x[:, 1]) / 2, (x[:, 0] - x[:, 1]) / 2
    em, es = (m ** 2).mean() + 1e-15, (s ** 2).mean() + 1e-15
    corr = float((x[:, 0] * x[:, 1]).mean() / np.sqrt((x[:, 0] ** 2).mean() * (x[:, 1] ** 2).mean() + 1e-20))
    return 10 * np.log10(es / em), corr, 10 * np.log10(em / (em + es))


def seam(x, sr=44100):
    """Can the place where the loop closes be heard? Returns the jump from the last sample to the first, compared with ordinary steps nearby
    (1 = like a loud moment; a step of less than one 16-bit digit counts as none) and in dBFS; then what a click would consist of, the
    energy above 1.5 kHz in slices of a millisecond: at the seam, and in the loudest slice within 100 ms of it, in dBFS."""
    step = np.abs(np.diff(np.concatenate([x[-2000:], x[:2000]]), axis=0))
    high = signal.sosfiltfilt(signal.butter(4, 1500, "high", fs=sr, output="sos"), np.concatenate([x[-sr:], x[:sr]]), axis=0)
    ms = sr // 1000
    e = np.array([(high[i:i + ms] ** 2).mean() for i in range(sr - 100 * ms, sr + 100 * ms, ms)])
    e = 10 * np.log10(e + 1e-14)
    return float(step[1999].max() / (np.percentile(step, 99) + 2 ** -15)), float(dB(step[1999].max())), float(e[98:103].max()), float(e.max())


def line(name, x, sr):
    peak = dB(np.abs(x).max())
    rms = 10 * np.log10((x ** 2).mean() + 1e-15)
    c, ca = centroid(x, sr)
    w, corr, loss = width(x)
    on = onsets(x, sr)
    return (f"{name:<22}{len(x) / sr:7.2f} s {lufs(x, sr):7.1f} LUFS  peak {peak:6.1f}  true {true_peak(x):6.1f}  crest {peak - rms:5.1f}  "
            f"centroid {c:5.0f}/{ca:5.0f} Hz  2-5k {band_share(x, sr, 2000, 5000):6.1f} dB  <40 {band_share(x, sr, 0, 40):6.1f} dB  "
            f"side/mid {w:6.1f} dB  corr {corr:5.2f}  mono {loss:5.2f} dB  onsets {len(on)}"), on


# ---------------------------------------------------------------- pictures

def _heat(v):
    """0..1 -> dark aubergine, plum, coral, yellow, cream."""
    stops = np.array([[18, 12, 30], [66, 28, 92], [176, 50, 98], [245, 120, 60], [253, 214, 110], [255, 252, 235]], float)
    p = np.clip(v, 0, 1) * (len(stops) - 1)
    i = np.minimum(p.astype(int), len(stops) - 2)
    f = (p - i)[..., None]
    return (stops[i] * (1 - f) + stops[i + 1] * f).astype(np.uint8)


def _font(size):
    try: return ImageFont.truetype(os.path.join(ROOT, "art", "fonts", "Overpass-Regular.ttf"), size)
    except OSError: return ImageFont.load_default()


def picture(x, sr, path, title="", t0=0., t1=None, lo=40, hi=16000, range_db=78, W=1500, H=620, marks=(), bars=None, size=None):
    """Waveform on top, spectrogram with a musical (logarithmic) pitch axis below."""
    t1 = min(len(x) / sr, t1 or len(x) / sr)
    y = x[int(t0 * sr):int(t1 * sr)]
    size = size or (8192 if t1 - t0 > 8 else 4096 if t1 - t0 > 1.5 else 2048)
    hop = max(32, int(len(y) / W / 1.5))
    S, f, t = stft(y, sr, size, hop)
    fy = np.geomspace(hi, lo, H)
    i = np.clip(np.searchsorted(f, fy) - 1, 0, len(f) - 2)
    w = ((fy - f[i]) / (f[i + 1] - f[i]))[:, None]
    M = S.T[i] * (1 - w) + S.T[i + 1] * w
    for n in range(H - 1):                                                   # where one picture row covers several bins, show the loudest
        a, b = np.searchsorted(f, fy[n + 1]), np.searchsorted(f, fy[n])
        if b - a > 1: M[n] = S[:, a:b].max(1)
    M = dB(M)
    cols = np.clip((np.arange(W) + .5) / W * (t1 - t0) / (hop / sr), 0, len(t) - 1).astype(int)
    M = M[:, cols]
    top = M.max()
    img = _heat((M - top + range_db) / range_db)
    L, T, WH = 64, 34, 110
    out = Image.new("RGB", (W + L + 14, H + T + WH + 34), (250, 245, 232))
    out.paste(Image.fromarray(img), (L, T + WH))
    d = ImageDraw.Draw(out)
    small = _font(13)
    d.text((L, 8), f"{title}    top of scale {top:.0f} dBFS, range {range_db} dB", fill=(50, 30, 60), font=_font(16))
    edge = np.linspace(0, len(y), W + 1).astype(int)
    mono = y.mean(1) if y.ndim == 2 else y
    pk = np.abs(mono).max() + 1e-9
    for c in range(W):
        s = mono[edge[c]:max(edge[c] + 1, edge[c + 1])]
        d.line([(L + c, T + WH / 2 - s.max() / pk * WH * .46), (L + c, T + WH / 2 - s.min() / pk * WH * .46)], fill=(120, 60, 120))
    for v in (50, 100, 200, 400, 800, 1600, 3200, 6400, 12800):
        if lo < v < hi:
            yy = T + WH + np.log(hi / v) / np.log(hi / lo) * H
            d.line([(L - 5, yy), (L, yy)], fill=(50, 30, 60)); d.text((6, yy - 8), f"{v}", fill=(50, 30, 60), font=small)
    if bars:
        ticks = [(b, f"{int(round(b / bars)) + 1}") for b in np.arange(np.ceil(t0 / bars) * bars, t1, bars)]
    else:
        step = next(s for s in (.05, .1, .2, .5, 1, 2, 5, 10, 20) if (t1 - t0) / s <= 16)
        ticks = [(v, f"{v:g}") for v in np.arange(np.ceil(t0 / step) * step, t1 + 1e-9, step)]
    for v, s in ticks:
        xx = L + (v - t0) / (t1 - t0) * W
        d.line([(xx, T + WH + H), (xx, T + WH + H + 5)], fill=(50, 30, 60)); d.text((xx + 2, T + WH + H + 7), s, fill=(50, 30, 60), font=small)
    for m in marks:
        if t0 <= m <= t1: xx = L + (m - t0) / (t1 - t0) * W; d.line([(xx, T + WH - 8), (xx, T + WH)], fill=(20, 140, 120), width=2)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save(path)
    return path


# ---------------------------------------------------------------- how the layers get on with each other

LAYERS = ["m1_bike", "m2_road", "m3_rail", "m4_water", "m5_runway", "m6_stars", "m_melody"]
STACKS = [("layer 1 alone", 1), ("layers 1-2", 2), ("layers 1-3", 3), ("layers 1-4", 4), ("layers 1-5", 5), ("layers 1-6", 6), ("all seven", 7)]
NAMES = "C Db D Eb E F Gb G Ab A Bb B".split()


def peaks_of(x, sr, size=16384, hop=8192, lo=60, hi=2500, keep=12, floor=-38):
    """Strong steady partials per frame: (time, frequency, strength), frequency to a fraction of a cent by fitting a parabola."""
    S, f, t = stft(x, sr, size, hop)
    out = []
    a, b = np.searchsorted(f, lo), np.searchsorted(f, hi)
    for i, row in enumerate(S):
        L = dB(row[a - 1:b + 1])
        k, _ = signal.find_peaks(L, height=max(L.max() + floor, -85), distance=3)
        k = k[np.argsort(-L[k])][:keep]
        for j in k:
            if 0 < j < len(L) - 1:
                y0, y1, y2 = L[j - 1:j + 2]
                d = .5 * (y0 - y2) / (y0 - 2 * y1 + y2)
                out.append((t[i], (a - 1 + j + d) * sr / size, 10 ** (y1 / 20)))
    return np.array(out)


def tuning(x, sr):
    """Cents away from A = 440 equal temperament: weighted median and the middle half."""
    p = peaks_of(x, sr, keep=6, floor=-20)
    c = 1200 * np.log2(p[:, 1] / 440)
    c = (c + 50) % 100 - 50
    o = np.argsort(c); w = np.cumsum(p[o, 2]) / p[:, 2].sum()
    return tuple(float(c[o][np.searchsorted(w, q)]) for q in (.5, .25, .75))


def chroma(x, sr, t0, t1):
    S, f, t = stft(x[int(t0 * sr):int(t1 * sr)], sr, 16384, 4096)
    e = (S ** 2).mean(0); ok = (f > 60) & (f < 2000)
    pc = np.round(12 * np.log2(f[ok] / 440) + 69).astype(int) % 12
    c = np.bincount(pc, e[ok], 12)
    return c / (c.sum() + 1e-15)


def thirds(x, sr, hop=.1):
    """Energy in third-octave bands from 50 Hz to 10 kHz, ten times a second, weighted like the ear."""
    z = k_weight(x, sr)
    S, f, t = stft(z, sr, 4096, int(hop * sr))
    edge = 50 * 2 ** (np.arange(24) / 3)
    c = np.concatenate([np.zeros((len(S), 1)), np.cumsum(S ** 2, 1)], 1)
    i = np.searchsorted(f, edge)
    return c[:, i[1:]] - c[:, i[:-1]], edge[:-1] * 2 ** (1 / 6)


def mix_report(load_layer, clock=None, chords=None, bars=32):
    X = {n: load_layer(n) for n in LAYERS}
    n = {len(x) for x in X.values()}
    print(f"\nlengths: {n}  " + ("all the same" if len(n) == 1 else "DIFFERENT"))
    sr = 44100
    print("\nLAYERS")
    for k, x in X.items(): print(line(k, x, sr)[0])
    print("\nMIX (plain sum, no limiter)")
    acc = 0
    for i, (label, k) in enumerate(STACKS):
        acc = acc + X[LAYERS[k - 1]]
        c = lufs_curve(acc, sr)
        print(f"{label:<16}{lufs(acc):7.1f} LUFS   peak {dB(np.abs(acc).max()):6.2f}   true peak {true_peak(acc):6.2f} dBFS   loudest/softest 3 s {c.max():6.1f} /{c.min():6.1f}")
    m = X["m1_bike"] + X["m_melody"]
    print(f"{'layer 1 + tune':<16}{lufs(m):7.1f} LUFS   peak {dB(np.abs(m).max()):6.2f}")
    f, p = spectrum(acc, sr)
    print("all seven, octave bands: " + "  ".join(f"{c}:{10 * np.log10(p[(f >= c / 2 ** .5) & (f < c * 2 ** .5)].sum() / p.sum()):.0f}" for c in (31, 63, 125, 250, 500, 1000, 2000, 4000, 8000, 16000)) + " dB")

    print("\nSEAM: jump from last to first sample against ordinary steps nearby (below 1 = nothing to hear), and the energy above 1.5 kHz there")
    for k, x in [*X.items(), ("all seven", acc)]: print("  %-12s step %5.2f (%6.1f dBFS)   click band %6.1f dBFS, loudest moment nearby %6.1f" % (k, *seam(x, sr)))

    print("\nTUNING: cents from A = 440, median (middle half)")
    for k, x in X.items(): print("  %-12s %+5.1f  (%+.1f .. %+.1f)" % (k, *tuning(x, sr)))

    if chords:
        print("\nHARMONY: share of the energy that lies on notes of the chord, per bar")
        for k, x in X.items():
            row = []
            for bar in range(1, bars + 1):
                names, t0, t1 = chords(bar)
                c = chroma(x, sr, t0, t1); row.append(sum(c[i] for i in names))
            print(f"  {k:<12}" + " ".join(f"{int(round(v * 100)):3d}" for v in row) + f"   mean {np.mean(row):.2f}")

    print("\nREGISTERS: share of each layer's energy per octave (Hz)")
    T = {k: thirds(x, sr) for k, x in X.items()}
    fc = next(iter(T.values()))[1]
    octs = [(45, 90), (90, 180), (180, 360), (360, 720), (720, 1440), (1440, 2880), (2880, 5760), (5760, 12000)]
    print("               " + "".join(f"{a:>7}" for a, b in octs))
    for k, (E, _) in T.items():
        tot = E.sum(); print(f"  {k:<12} " + "".join(f"{100 * E[:, (fc >= a) & (fc < b)].sum() / tot:6.0f}%" for a, b in octs))
    print("\nFIGHTS: share of the time in which two layers are equally loud (within 4 dB) in the same third of an octave, both close to the top of the mix")
    total = sum(E for E, _ in T.values())
    frame = total.max(1, keepdims=True)
    ks = list(T)
    print("               " + "".join(f"{k[:9]:>11}" for k in ks))
    for a in ks:
        row = []
        for b in ks:
            if ks.index(b) <= ks.index(a): row.append("          ·"); continue
            A, B = T[a][0], T[b][0]
            hot = (A > frame * 10 ** -1.2) & (B > frame * 10 ** -1.2)
            near = np.abs(10 * np.log10((A + 1e-12) / (B + 1e-12))) < 4
            row.append(f"{100 * (hot & near).any(1).mean():10.0f}%")
        print(f"  {a:<12} " + "".join(row))
    return X, acc


def pieces_report(load_piece, cues):
    print("\nOTHER PIECES")
    X = {k: load_piece(k) for k in ("m_shell", "m_finale", "m_title")}
    for k, x in X.items(): print(line(k, x, 44100)[0])
    print("  m_shell seam: step %.2f (%.1f dBFS)   click band %.1f dBFS, loudest moment nearby %.1f" % seam(X["m_shell"]))
    for k in ("m_finale", "m_title"):
        x = X[k]; print(f"  {k}: first sample {dB(np.abs(x[0]).max()):.0f} dBFS, last sample {dB(np.abs(x[-1]).max()):.0f} dBFS, last 50 ms {dB(np.abs(x[-2205:]).max()):.0f} dBFS")
    print("  m_finale, loudness between the cues:")
    names = list(cues)
    for a, b in zip(names[:-1], names[1:]):
        y = X["m_finale"][int(cues[a] * 44100):int(cues[b] * 44100)]
        print(f"    {a:<11}{cues[a]:6.2f} s .. {cues[b]:6.2f} s {lufs(y):7.1f} LUFS   peak {dB(np.abs(y).max()):6.1f}")
    return X


def files_report(folder, masters):
    """The compressed files as the game gets them: length to the sample, peak after decoding, seam, and how far the coding noise lies below the music."""
    print("\nFILES")
    total = 0
    for k, x in masters.items():
        p = os.path.join(folder, k + ".ogg")
        y, sr = load(p)
        size = os.path.getsize(p); total += size
        step, _, click, near = seam(y)
        loop = "" if k in ("m_finale", "m_title") else f"   seam: step {step:.2f}, click band {click:.0f}, nearby {near:.0f} dBFS"
        noise = 10 * np.log10(((y[:len(x)] - x[:len(y)]) ** 2).mean() / (x ** 2).mean())
        print(f"  {k:<10}{size / 1000:6.0f} kB {size * 8 / len(y) * sr / 1000:5.0f} kbit/s   {sr} Hz   {len(y)} samples {'ok' if len(y) == len(x) else 'WRONG LENGTH'}   peak {dB(np.abs(y).max()):6.2f} dBFS   coding noise {noise:.0f} dB{loop}")
    print(f"  together {total / 1e6:.2f} MB")
    street = sum(load(os.path.join(folder, k + ".ogg"))[0] for k in LAYERS)
    print(f"  all seven decoded and added: {lufs(street):.1f} LUFS, peak {dB(np.abs(street).max()):.2f} dBFS")


def main(files):
    if not files:
        import music
        def chords(bar):
            names, c = music.CHART[bar - 1], music.STREET
            pcs = {NAMES.index({"F#": "Gb"}.get(n, n)) for name in names for n in music.CHORDS[name][music.ALL].split()}
            return pcs, c(bar, 0), c(bar + 1, 0)
        master = lambda n: load(os.path.join(ROOT, "build", "audio", n + ".wav"))[0]
        X, acc = mix_report(master, chords=chords)
        bar = len(acc) / 44100 / 32
        P = pieces_report(master, music.CUES)
        files_report(music.OGG, {**X, **P})
        for k, x in [*X.items(), ("all_seven", acc)]: picture(x, 44100, os.path.join(PICTURES, k + ".png"), k, bars=bar)
        picture(P["m_shell"], 44100, os.path.join(PICTURES, "m_shell.png"), "m_shell", bars=5.)
        picture(P["m_finale"], 44100, os.path.join(PICTURES, "m_finale.png"), "m_finale", marks=list(music.CUES.values()))
        picture(P["m_title"], 44100, os.path.join(PICTURES, "m_title.png"), "m_title", size=2048)
        return
    for p in files:
        x, sr = load(p)
        name = os.path.splitext(os.path.basename(p))[0]
        s, on = line(name, x, sr)
        print(s)
        print("   onsets:", " ".join(f"{v:.2f}" for v in on[:40]), "…" if len(on) > 40 else "")
        print("   picture:", picture(x, sr, os.path.join(PICTURES, name + ".png"), name, marks=on))


if __name__ == "__main__":
    main(sys.argv[1:])
