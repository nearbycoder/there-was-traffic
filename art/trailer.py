"""
trailer - cuts the trailer from the scenes that Film (game/Assets/Editor) has shot, on the beat of the street's tune.

    art/.venv/bin/python art/trailer.py <folder> [--draft]

Needs ffmpeg, the films in game/Screenshots/film (see docs/Build.md) and the music masters in build/audio.
Writes trailer.mp4 (1080p60), trailer_web.mp4 (720p60, for the site), trailer.jpg and the sound on its own.

Every scene keeps time with the tune from its first picture on, so a shot is only: which film, from which beat, how many beats.
The tune comes in with the first press, and every lane brings its instrument along, exactly as in the game.
"""
import os
import subprocess
import sys

import numpy as np
import skia
import soundfile as sf

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
sys.path[:0] = [os.path.join(HERE, "kit"), os.path.join(HERE, "audio")]
from inkkit import Art, letters, move, rrect                       # noqa: E402
from music_check import lufs                                       # noqa: E402
from music_synth import SR, db, tame                               # noqa: E402

FILMS, AUDIO = os.path.join(ROOT, "game", "Screenshots", "film"), os.path.join(ROOT, "build", "audio")
BEAT, FPS = 60 / 104, 60

# film, first beat, beats, caption (or None), how far into the shot it drops in, how long it stays (beats)
SHOTS = [
    ("Late", 0, 12, [("A snail is late for a date.", .6, 3.9), ("You have the crosswalk button.", 5, 6.4)]),
    ("First", 0, 12, [("More green, more traffic.", 4.5, 6.6)]),
    ("Shopping", 0, 8, [("So you build more road.", .4, 7)]),
    ("Highway", 0, 4, []), ("Railway", 0, 4, []), ("Waterway", 0, 4, []), ("Runway", 0, 4, []), ("MilkyWay", 0, 8, []),
    ("Mayhem", 0, 16, [("It helps a little.", 6, 6)]),
    ("Home", 0, 16, [("Every so often, he forgets something.", .5, 4.2)]),
    ("Mabel", 3, 3, [("Pick flowers.", .2, 2.6)]), ("Mabel", 8, 7.8, []),               # in full bloom on 96
    ("Claims", .8, 5.2, [("Return lost property.", .4, 4)]),                            # the stamps on 100
    ("Spring", 0, 4, [("Take your time.", .3, 14.6)]), ("Summer", 0, 4, []), ("Autumn", 0, 4, []), ("Winter", 0, 4, []),
    ("Steps", 2, 18, [("It's only six lanes.", 8, 7)]),
    ("Name", 0, 12, [("Play it free in your browser.", 5, 99)]),
]


def beats_before(i): return sum(s[2] for s in SHOTS[:i])
def start_of(name): return beats_before(next(i for i, s in enumerate(SHOTS) if s[0] == name))


# ---- the captions: road signs on two poles that drop in from above --------------------------------

def sign(text, path, height, poles=True):
    """A green road sign as a picture; k is pixels per unit at 1080 lines."""
    k = 100 * height / 1080; a = Art("caption " + text, bg="sky", outer=.07, inner=.03, wobble=.8); size = .66
    words = letters(text, 0, 0, size); x0, _, x1, _ = words.bounds; w, h, r = x1 - x0 + .95, 1.22, .30
    if poles:
      with a.part("poles"):
        for s in (-1, 1): a.add(rrect(s * (w / 2 - .62) - .07, h - .2, .14, 3.2, .05), "steel")
    with a.part("board"):
        g = rrect(-w / 2, 0, w, h, r); a.add(g, "sign_green", shade=False); a.mark(g - move(g, -.035, .05), "#0f6f52"); q = g.buffer(-.10, 12); a.mark(q - q.buffer(-.045, 12), "white")
    with a.part("words", plain=True): a.add(move(words, -(x0 + x1) / 2, .385), "white", shade=False, line=False)
    W, H = int((w + .5) * k), int((h + 3.3) * k); surface = skia.Surface(W, H); canvas = surface.getCanvas(); canvas.clear(0); a.compose(canvas, W / 2, H - .22 * k, k)
    surface.makeImageSnapshot().save(path, skia.kPNG); return W, H


# ---- the sound ------------------------------------------------------------------------------------

def read(path):
    x, rate = sf.read(path, always_2d=True); x = x if x.shape[1] == 2 else np.repeat(x[:, :1], 2, 1)
    if rate != SR:
        from scipy.signal import resample_poly
        from math import gcd
        g = gcd(SR, rate); x = resample_poly(x, SR // g, rate // g, axis=0)
    return x


def at(beat): return round(beat * BEAT * SR)


class Desk:
    def __init__(self, beats): self.mix = np.zeros((at(beats) + SR, 2))

    def lay(self, x, beat, gain=0., fade_in=.004, fade_out=.02):
        x = x.copy(); n = len(x); t = np.arange(n) / SR; x *= (np.clip(t / fade_in, 0, 1) * np.clip((n / SR - t) / fade_out, 0, 1))[:, None] * 10 ** (gain / 20)
        a = at(beat); b = min(len(self.mix), a + n); self.mix[a:b] += x[:b - a]


def layer(name, first, last, loop=0):
    """A piece of one layer of the street's tune. It sits where the tune would be if it had started with the first press."""
    x = read(os.path.join(AUDIO, name + ".wav")); a = at(first - loop) % len(x); n = at(last) - at(first); return np.take(x, np.arange(a, a + n), axis=0, mode="wrap")


def sound(beats):
    desk = Desk(beats); go = 4                                      # the first press
    lane = {n: start_of(s) for n, s in (("m2_road", "Highway"), ("m3_rail", "Railway"), ("m4_water", "Waterway"), ("m5_runway", "Runway"), ("m6_stars", "MilkyWay"))}
    home, mabel, spring, steps, name = start_of("Home"), start_of("Mabel"), start_of("Spring"), start_of("Steps"), start_of("Name"); jam = start_of("Mayhem")
    tune = [("m1_bike", go, home), ("m_melody", start_of("Shopping"), lane["m2_road"]), *[(n, b, home) for n, b in lane.items()], ("m_melody", jam, home),
            ("m1_bike", mabel, steps), ("m4_water", mabel, steps), ("m6_stars", mabel, steps), ("m_melody", mabel, start_of("Claims")), ("m2_road", start_of("Claims"), steps), ("m3_rail", start_of("Claims"), steps),
            ("m5_runway", spring, steps), ("m_melody", spring, steps)]
    for n, a, b in tune: desk.lay(layer(n, a, b, go), a, -2.5, .03, .12)
    shell = read(os.path.join(AUDIO, "m_shell.wav")); desk.lay(shell[:at(mabel - home - 4)], home + 4, -2.5, .6, .5)
    final = read(os.path.join(AUDIO, "m_finale.wav")); desk.lay(final[:at(name - steps - 3)], steps + 3, -3, .01, .9)
    desk.lay(read(os.path.join(AUDIO, "m_title.wav")), name + 1.15 / BEAT - .80 / BEAT, 0, .005, .3)
    for i, (film, first, count, _) in enumerate(SHOTS):
        x = read(os.path.join(FILMS, film + ".wav"))[at(first):at(first + count)]; desk.lay(x, beats_before(i), -3.5, .012, .06)
    x = desk.mix; x *= 10 ** ((-14.5 - lufs(x)) / 20); return tame(x, db(-5), db(-1.2))


# ---- the picture ----------------------------------------------------------------------------------

def drop(a, b, height):
    """Where the top of a sign is, as an ffmpeg expression: it falls in, swings twice and is pulled up again."""
    fall = f"-{height}*exp(-7.5*(t-{a:.4f}))*cos(11*(t-{a:.4f}))"; lift = f"-{height}*pow(max(0,(t-{b:.4f})/.22),2)"
    return f"{fall}{lift}"


def cut(folder, draft):
    os.makedirs(folder, exist_ok=True); tmp = os.path.join(folder, "parts"); os.makedirs(tmp, exist_ok=True); width, height = (960, 540) if draft else (1920, 1080); fps = 30 if draft else FPS
    total = beats_before(len(SHOTS)); print(f"{total} beats, {total * BEAT:.1f} s")
    wav = os.path.join(folder, "trailer.wav"); sf.write(wav, sound(total)[:at(total)], SR, subtype="PCM_24")
    inputs, chains, cuts, frame, signs = [], [], [], 0, []
    for i, (film, first, count, captions) in enumerate(SHOTS):
        # whole pictures only, counted from the start, so that the cuts never drift away from the beat
        a, b = round(beats_before(i) * BEAT * fps), round(beats_before(i + 1) * BEAT * fps); s = round(first * BEAT * fps)
        inputs += ["-i", os.path.join(FILMS, film + ".mp4")]; chains.append(f"[{i}:v]fps={fps},trim=start_frame={s}:end_frame={s + b - a},setpts=PTS-STARTPTS,scale={width}:{height}:flags=lanczos,setsar=1,format=yuv444p,tpad=stop_mode=clone:stop_duration=1,trim=end_frame={b - a}[v{i}]"); cuts.append(f"[v{i}]")
        for text, after, stay in captions: signs.append((text, (beats_before(i) + after) * BEAT, min(total * BEAT + 9, (beats_before(i) + after + stay) * BEAT)))
    chains.append("".join(cuts) + f"concat=n={len(SHOTS)}:v=1:a=0[c0]"); n = len(SHOTS)
    for j, (text, a, b) in enumerate(signs):
        png = os.path.join(tmp, f"sign{j}.png"); low = text.startswith("Play it"); w, h = sign(text, png, height, not low); inputs += ["-loop", "1", "-framerate", str(fps), "-i", png]; y0 = height * (.60 if low else .235) - h
        chains.append(f"[{n + j}:v]format=rgba[s{j}]"); chains.append(f"[c{j}][s{j}]overlay=x=(W-w)/2:y='{y0:.1f}{drop(a, b, h + 40)}':eval=frame:shortest=1:enable='between(t,{a - .02:.4f},{b + .3:.4f})'[c{j + 1}]")
    out = os.path.join(folder, "trailer.mp4"); last = f"[c{len(signs)}]"; end = total * BEAT
    chains.append(f"{last}fade=t=out:st={end - .7:.3f}:d=0.7:color=0x2b1a3f,format=yuv420p[out]")
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", *inputs, "-i", wav, "-filter_complex", ";".join(chains), "-map", "[out]", "-map", f"{n + len(signs)}:a", "-t", f"{end:.4f}", "-r", str(fps), "-c:v", "libx264", "-preset", "veryfast" if draft else "slow", "-crf", "20" if draft else "17",
                    "-profile:v", "high", "-c:a", "aac", "-b:a", "224k", "-movflags", "+faststart", out], check=True)
    if draft: return out
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", out, "-vf", "scale=1280:720:flags=lanczos", "-c:v", "libx264", "-preset", "veryslow", "-crf", "27", "-maxrate", "2600k", "-bufsize", "5200k", "-profile:v", "high", "-c:a", "aac", "-b:a", "128k", "-movflags", "+faststart", os.path.join(folder, "trailer_web.mp4")], check=True)
    return out


if __name__ == "__main__": print(cut(sys.argv[1], "--draft" in sys.argv))
