"""
music - the score of "There Was Traffic": hold music that fell in love.

    art/.venv/bin/python art/audio/music.py                  # render everything, mix, check, write .ogg and .wav
    art/.venv/bin/python art/audio/music.py m1_bike m_title  # only these

Writes game/Assets/Resources/Audio/Music/*.ogg and 24-bit masters to build/audio/*.wav. Instruments live in music_synth.py, the
measuring tools in music_check.py.

THE TUNE. F major, 104 beats a minute, 32 bars, A A B A. Two ideas carry it:
  - It is always late. Every phrase comes in an eighth after the bar has started.
  - It never gets home. All the sighs (E-D, D-C, A-G) stop one step short, and the last phrase, "there was traffic", hangs on G.
    Only in m_finale, when they meet, does it start on the beat and land on F.
In the bridge the chord of D7(b9) slips down a semitone into D flat major while the tune holds its E flat: the moment he looks up.

THE LAYERS. m1_bike .. m6_stars and m_melody are exactly LOOP samples long, start together and may be faded freely.
They are printed at their final level: play them all at the same volume.

THE FINALE. Two bars for every lane. CUES holds the second at which each of them begins, and when he is over, when they look at each other
and when the last chord falls. Finale.cs walks and cuts by it: print it with `music.py m_finale` and copy it over when the score changes.
"""
import os
import sys
import time
from concurrent.futures import ProcessPoolExecutor

import numpy as np
import soundfile as sf

from music_check import lufs
from music_synth import *

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OGG = os.path.join(ROOT, "game", "Assets", "Resources", "Audio", "Music")
WAV = os.path.join(ROOT, "build", "audio")

BPM, BARS = 104, 32
LOOP = round(BARS * 4 * 60 / BPM * SR)                                       # 3 256 615 samples, 73.85 s


LILT = (0, .266, .528, .784, 1)                                              # where the sixteenths of a beat really fall: lazily


class Score:
    """What everybody has on the stand: when a beat falls, which chord it is, how loud the passage is, and what the tune is doing."""

    def __init__(self, tempo, chart, tune=(), swell=lambda bar: 1., start=0., lilt=LILT, cut=None):
        """tempo: beats per minute, or [(beat, bpm), ...] between which it glides. start: the beat that falls on second 0.
        cut: (a, b) goes straight from the end of bar a - 1 to bar b. The bars keep their numbers, the tempo counts what is played."""
        if np.ndim(tempo) == 0: tempo = [(0, tempo)]
        self.x = np.arange(-16 * 64, 200 * 64) / 64                            # a 64th of a beat apart
        self.y = np.concatenate([[0], np.cumsum(60 / np.interp(self.x, *zip(*tempo)) / 64)[:-1]])
        self.y -= np.interp(start, self.x, self.y)
        self.chart, self.tune, self.swell, self.lilt, self.cut = chart, tune, swell, lilt, cut

    def __call__(self, bar, beat=0.):
        p = (bar - 1) * 4 + beat
        if self.cut and p >= (self.cut[1] - 1) * 4: p -= (self.cut[1] - self.cut[0]) * 4
        w = np.floor(p)
        return float(np.interp(w + np.interp(p - w, [0, .25, .5, .75, 1], self.lilt), self.x, self.y))

    def chord(self, bar, beat=0.):
        """Name of the chord sounding at this point. Runs over into the next bar, and from the last bar into the first."""
        bar, beat = bar + int(beat // 4), beat % 4
        b = self.chart[(bar - 1) % len(self.chart)]
        return b[0] if len(b) == 1 or beat < 2 else b[1]

    def notes(self, column, bar, beat=0.):
        return CHORDS[self.chord(bar, beat)][column]

    def halves(self, bar):
        """(beat, beats) of every chord in this bar."""
        return ((0, 4),) if self.chord(bar) == self.chord(bar, 2) else ((0, 2), (2, 2))

    def wait(self, bar, beat, m):
        """The tune is always late, and the others are polite: a note that would rub against the one he is still holding waits until he lets go."""
        for b, q, d, n, *_ in self.tune:
            a = (b - bar) * 4 + q
            if a <= beat < a + d - .05 and abs(midi(n) - midi(m)) % 12 == 1: return a + d
        return beat


# ---------------------------------------------------------------- harmony

#              thumb root, fifth  guitar fingers              accordion             choir                 horns                 marimba                      all notes
CHORDS = {
    "Fmaj9":  (("F2", "C3"),      ("E3", "A3", "C4", "G4"),   ("E4", "A4"),         ("C5", "E5", "G5"),   ("E4", "G4", "C5"),   ("E4", "G4", "A4", "C5"),    "F A C E G"),
    "Abdim7": (("Ab2", "D3"),     ("F3", "B3", "D4"),         ("F4", "Ab4"),        ("B4", "D5", "F5"),   ("F4", "Ab4", "B4"),  ("D4", "F4", "Ab4", "B4"),   "Ab B D F"),
    "Gm9":    (("G2", "D3"),      ("F3", "Bb3", "D4", "A4"),  ("F4", "Bb4"),        ("G4", "D5", "F5"),   ("F4", "A4", "D5"),   ("D4", "F4", "A4", "D5"),    "G Bb D F A"),
    "C13":    (("C3", "G2"),      ("Bb3", "E4", "A4"),        ("E4", "G4"),         ("G4", "D5", "E5"),   ("E4", "Bb4", "D5"),  ("E4", "G4", "A4", "D5"),    "C E G Bb D A"),
    "Am7":    (("A2", "E2"),      ("G3", "C4", "E4"),         ("E4", "G4"),         ("C5", "E5", "G5"),   ("E4", "G4", "C5"),   ("E4", "G4", "A4", "C5"),    "A C E G"),
    "D7b9":   (("D3", "A2"),      ("F#3", "C4", "Eb4"),       ("Eb4", "F#4"),       ("C5", "Eb5", "F#5"), ("Eb4", "F#4", "C5"), ("Eb4", "F#4", "A4", "C5"),  "D F# A C Eb"),
    "C9sus":  (("C3", "G2"),      ("F3", "Bb3", "D4"),        ("D4", "F4"),         ("Bb4", "D5", "F5"),  ("F4", "Bb4", "D5"),  ("D4", "F4", "G4", "Bb4"),   "C F G Bb D"),
    "C7b9":   (("C3", "G2"),      ("E3", "Bb3", "Db4"),       ("Db4", "E4"),        ("Bb4", "Db5", "E5"), ("E4", "Bb4", "Db5"), ("E4", "G4", "Bb4", "Db5"),  "C E G Bb Db"),
    "F6/9":   (("F2", "C3"),      ("A3", "D4", "G4"),         ("D4", "G4"),         ("C5", "D5", "G5"),   ("D4", "G4", "C5"),   ("D4", "G4", "A4", "C5"),    "F A C D G"),
    "F13b9":  (("F2", "C3"),      ("Eb3", "A3", "D4", "F#4"), ("Eb4", "A4"),        ("A4", "D5", "F#5"),  ("Eb4", "A4", "D5"),  ("F#4", "A4", "C5", "D5"),   "F A C Eb Gb D"),
    "Bbmaj9": (("Bb2", "F2"),     ("A3", "D4", "F4"),         ("D4", "A4"),         ("A4", "D5", "F5"),   ("D4", "A4", "C5"),   ("D4", "F4", "A4", "C5"),    "Bb D F A C"),
    "Eb9#11": (("Eb3", "Bb2"),    ("G3", "Db4", "F4", "A4"),  ("Db4", "G4"),        ("A4", "Db5", "F5"),  ("Db4", "G4", "A4"),  ("F4", "G4", "A4", "Db5"),   "Eb G Bb Db F A"),
    "Am9":    (("A2", "E2"),      ("G3", "C4", "E4", "B4"),   ("C4", "G4"),         ("G4", "B4", "E5"),   ("C4", "G4", "B4"),   ("E4", "G4", "B4", "C5"),    "A C E G B"),
    "Dbmaj9": (("Db3", "Ab2"),    ("F3", "C4", "Eb4"),        ("C4", "F4", "Ab4"),  ("Ab4", "C5", "F5"),  ("F4", "Ab4", "C5"),  ("Eb4", "F4", "Ab4", "C5"),  "Db F Ab C Eb"),
    "Db6/9":  (("Db3", "Ab2"),    ("F3", "Bb3", "Eb4"),       ("Bb3", "F4", "Ab4"), ("Ab4", "Bb4", "F5"), ("F4", "Ab4", "Bb4"), ("Eb4", "F4", "Ab4", "Bb4"), "Db F Ab Bb Eb"),
    "Bbm6":   (("Bb2", "F2"),     ("G3", "Db4", "F4"),        ("Db4", "G4"),        ("Bb4", "Db5", "F5"), ("Db4", "F4", "G4"),  ("Db4", "F4", "G4", "Bb4"),  "Bb Db F G"),
}
THUMBS, FINGERS, REEDS, CHOIR, HORNS, BARSET, ALL = range(7)
CHART = ("Fmaj9 | Abdim7 | Gm9 | C13 | Am7 | D7b9 | Gm9 | C9sus C7b9 | "
         "Fmaj9 | Abdim7 | Gm9 | C13 | Am7 | D7b9 | Gm9 C13 | F6/9 F13b9 | "
         "Bbmaj9 | Eb9#11 | Am9 | D7b9 | Dbmaj9 | Db6/9 | C9sus | C7b9 | "
         "Fmaj9 | Abdim7 | Gm9 | Bbm6 | Am7 | D7b9 | Gm9 C13 | F6/9 C9sus")
CHART = [b.split() for b in CHART.split("|")]


# ---------------------------------------------------------------- the tune: bar, beat, length in beats, note

TUNE = [
    (1, .5, .5, "C5"), (1, 1, .5, "A4"), (1, 1.5, 1, "C5"), (1, 2.5, 2.5, "E5"), (2, 1, 1.25, "D5"),                       # Sorry I'm late
    (3, .5, .5, "Bb4"), (3, 1, .5, "G4"), (3, 1.5, 1, "Bb4"), (3, 2.5, 2.5, "D5"), (4, 1, 1.25, "C5"),                     # Sorry I'm slow
    (5, .5, .45, "A4"), (5, 1, .5, "A4"), (5, 1.5, .45, "C5"), (5, 2, .5, "C5"), (5, 2.5, .45, "E5"), (5, 3, .5, "E5"),    # I was almost at your
    (5, 3.5, 1.5, "G5"), (6, 1, .8, "F#5"), (6, 2, .5, "Eb5"), (6, 2.5, .5, "D5"), (6, 3, .5, "Eb5"), (6, 3.5, 1, "C5"),   # window when a road got
    (7, 1, .5, "Bb4"), (7, 1.5, .5, "C5"), (7, 2, 2.5, "D5"),                                                              # in the way

    (9, .5, .5, "C5"), (9, 1, .5, "A4"), (9, 1.5, 1, "C5"), (9, 2.5, 2.5, "E5"), (10, 1, 1.25, "D5"),
    (11, .5, .5, "Bb4"), (11, 1, .5, "G4"), (11, 1.5, 1, "Bb4"), (11, 2.5, 2.5, "F5"), (12, 1, 1.25, "E5"),
    (13, .5, .45, "A4"), (13, 1, .5, "A4"), (13, 1.5, .45, "C5"), (13, 2, .5, "C5"), (13, 2.5, .45, "E5"), (13, 3, .5, "E5"),
    (13, 3.5, 1.5, "G5"), (14, 1, .8, "A5"), (14, 2, .5, "G5"), (14, 2.5, .5, "F#5"), (14, 3, .5, "Eb5"), (14, 3.5, 1, "D5"),
    (15, 1, .5, "Bb4"), (15, 1.5, .5, "D5"), (15, 2, 1.2, "C5"), (15, 3.5, 2.5, "A4"),

    (17, .5, .5, "F5"), (17, 1, 2.5, "A5"), (17, 3.5, 2, "G5"), (18, 2, .5, "F5"), (18, 2.5, .5, "Eb5"), (18, 3, .5, "F5"),
    (18, 3.5, 2, "E5"), (19, 2, .5, "D5"), (19, 2.5, .5, "C5"), (19, 3, .5, "D5"), (19, 3.5, 5.5, "Eb5"),                  # held while the ground moves
    (21, 2, .5, "F5"), (21, 2.5, 1, "Ab5"), (21, 3.5, 2.5, "C6"), (22, 2, .5, "Bb5"), (22, 2.5, 1, "Ab5"), (22, 3.5, 2, "G5"),
    (23, 2, .5, "F5"), (23, 2.5, .5, "G5"), (23, 3, .5, "F5"), (23, 3.5, 2, "E5"), (24, 2, 1.25, "Db5"),

    (25, .5, .5, "C5"), (25, 1, .5, "A4"), (25, 1.5, 1, "C5"), (25, 2.5, 2.5, "E5"), (26, 1, 1.25, "D5"),
    (27, .5, .5, "Bb4"), (27, 1, .5, "G4"), (27, 1.5, 1, "Bb4"), (27, 2.5, 2.5, "D5"), (28, 1, 1.25, "Db5"),
    (29, .5, .45, "A4"), (29, 1, .5, "A4"), (29, 1.5, .45, "C5"), (29, 2, .5, "C5"), (29, 2.5, .45, "E5"), (29, 3, .5, "E5"),
    (29, 3.5, 1.5, "G5"), (30, 1, .8, "F#5"), (30, 2, .5, "Eb5"), (30, 2.5, .5, "D5"), (30, 3, .5, "Eb5"), (30, 3.5, 1, "C5"),
    (31, 1, .5, "Bb4"), (31, 1.5, .8, "D5"), (31, 2.5, .5, "C5"), (31, 3, .5, "D5"), (31, 3.5, 1.5, "A4"), (32, 1, 2, "G4"),   # there was traffic
]
# a second voice under the long notes, mostly a sixth below. The tune is late, this one arrives on time
UNDER = [(1, 2.5, 1.5, "G4"), (2, 0, 2.2, "F4"), (3, 2.5, 1.5, "F4"), (4, 0, 2.2, "E4"), (5, 3.5, 2.3, "C5"), (7, 2, 2.5, "F4"),
         (9, 2.5, 1.5, "G4"), (10, 0, 2.2, "F4"), (11, 2.5, 1.5, "A4"), (12, 0, 2.2, "G4"), (13, 3.5, 2.3, "C5"), (15, 2, 1.2, "E4"), (15, 3.5, 2.4, "C4"),
         (17, 1, 2.4, "C5"), (18, 0, 1.9, "Db5"), (19, 0, 1.9, "G4"), (20, 0, 3.3, "F#4"), (21, 0, 1.9, "F4"), (21, 3.5, 2.4, "Eb5"), (23, 0, 1.9, "Bb4"),
         (24, 0, 1.9, "G4"), (24, 2, 1.2, "E4"), (25, 2.5, 1.5, "G4"), (26, 0, 2.2, "F4"), (27, 2.5, 1.5, "F4"), (28, 0, 2.2, "F4"), (29, 3.5, 2.3, "C5"),
         (31, 3.5, .5, "C4"), (32, 0, 3, "D4")]


def only(line, a, b):
    """What a line does from bar a to bar b."""
    return [n for n in line if a <= n[0] <= b]


# ---------------------------------------------------------------- hands

class Player:
    """Plays notes onto a tape the way a person would: near the beat, not on it, and never twice equally loud."""

    def __init__(self, tape, score, name, late=0., loose=.005, uneven=.08):
        self.tape, self.score, self.r = tape, score, dice("player", name)
        self.late, self.loose, self.uneven = late, loose, uneven

    def time(self, bar, beat):
        return self.score(bar, beat) + self.late + float(np.clip(self.r.normal(0, self.loose), -2.5 * self.loose, 2.5 * self.loose))

    def length(self, bar, beat, beats):
        return self.score(bar, beat + beats) - self.score(bar, beat)

    def vel(self, v, bar):
        return float(np.clip(v * self.r.normal(1, self.uneven) * self.score.swell(bar), .05, 1.1))

    def play(self, voice, bar, beat, beats, note, v, gain=1., place=0., send=.15, at=None, **more):
        """One pitched note or, if `note` is None, one stroke."""
        t = self.time(bar, beat) if at is None else at
        args = (self.vel(v, bar),) if note is None else (note, self.vel(v, bar), self.length(bar, beat, beats))
        self.tape.lay(voice(*args, self.r, **more), t, gain, place, send)
        return t

    def sing(self, voice, notes, gain=1., place=0., send=.2, up=0, v=.75, gap=.6, **more):
        """A melody given as (bar, beat, beats, note[, velocity]). Notes closer than `gap` beats are sung in one breath."""
        phrase = []
        pos = lambda n: (n[0] - 1) * 4 + n[1]
        def out():
            t = [self.time(n[0], n[1]) for n in phrase]
            end = [self.score(n[0], n[1] + n[2]) + self.late for n in phrase]
            line = []
            for i, n in enumerate(phrase):
                e = end[i]
                if i + 1 < len(phrase) and pos(phrase[i + 1]) - pos(n) - n[2] < .03: e = t[i + 1]
                line.append((t[i] - t[0] + .05, max(.06, e - t[i]), midi(n[3]) + up, self.vel(n[4] if len(n) > 4 else v, n[0])))
            self.tape.lay(voice(line, self.r, **more), t[0] - .05, gain, place, send)
        for n in notes:
            if phrase and pos(n) - pos(phrase[-1]) - phrase[-1][2] > gap: out(); phrase = []
            phrase.append(n)
        if phrase: out()


def swell(bar):
    """The long breath of the whole loop: rises into the bridge, is fullest on the D flat chord, and lets go at the end."""
    return float(np.interp((bar - 1) % BARS + 1, [1, 8, 9, 16, 17, 20, 21, 22, 24, 25, 30, 32], [.93, .99, .95, 1.02, .98, 1.06, 1.1, 1.08, 1., .97, 1., .9]))


# ---------------------------------------------------------------- m1: shaker, rim, bicycle bell, nylon guitar

# One letter per eighth: X rings, x rings without its top note, o is short and light, a already plays the chord of the next bar. The thumb walks on its own.
COMP = ("X.o..X.a ..o..X.. X.o..X.a ..o.X..a ..X..o.a ..o..X.. X.o..X.a ..o.X... "
        ".....X.a .....X.. .....X.. ....X..a ..X..o.a ..o..X.. X.o.X..a ..o.X... "
        "~ ~ ~ ~ = = X.o..X.. X.o.X... "
        "X.o..X.a ..o..X.. X.o..X.. ..X..X.a ..X..o.a ..o..X.. X.o.X..a ..o.X...").split()
# little lines between the chords: where the guitar remembers the tune, and the way into each new section
ASIDES = [(8, 3, .45, "E4"), (8, 3.5, .45, "G4"),
          (9, .5, .5, "C4"), (9, 1, .5, "A3"), (9, 1.5, .9, "C4"), (10, .5, .5, "E4"), (10, 1, 1.2, "D4"),
          (11, .5, .5, "Bb3"), (11, 1, .5, "G3"), (11, 1.5, .9, "Bb3"), (12, .5, .5, "F4"), (12, 1, .9, "E4"),
          (16, 3, .45, "C4"), (16, 3.5, .45, "Eb4"),
          (22, 3, .5, "F4"), (22, 3.5, .5, "Eb4"), (24, 3, .45, "Bb3"), (24, 3.5, .45, "Db4"),
          (32, 3, .45, "D4"), (32, 3.5, .45, "E4")]


def strum(p, bar, beat, beats, names, v, spread=.012, gain=1., place=-.2, send=.2, up=True):
    t = p.time(bar, beat)
    for i, m in enumerate(names if up else names[::-1]):
        top = 1.08 if i == len(names) - 1 else .94
        p.play(nylon, bar, beat, beats, m, v * top, gain, place, send, at=t + i * spread * p.r.uniform(.6, 1.4))


def guitar(tape, score, bars, comp=COMP, asides=ASIDES, gain=1.):
    f = Player(tape, score, "fingers", .003, .005, .09)
    b = Player(tape, score, "thumb", -.002, .004, .07)
    for bar in bars:
        pat, then = comp[(bar - 1) % len(comp)], comp[bar % len(comp)]
        root, fifth = score.notes(THUMBS, bar)
        b.play(nylon, bar, 0, 1.85, root, .60, gain, -.2, .14, thumb=True)
        b.play(nylon, bar, 2, 1.5, fifth if len(score.halves(bar)) == 1 else score.notes(THUMBS, bar, 2)[0], .50, gain, -.2, .14, thumb=True)
        if bar % 4 == 3: b.play(nylon, bar, 3.5, .45, fifth, .36, gain, -.2, .14, thumb=True)
        c = score.notes(FINGERS, bar)
        if pat == "~":                                                       # the bridge: broken chords that keep ringing
            c = c[:3] + c[-1:]
            for i, k in enumerate((0, 1, 2, 3, 1, 2, 0)):
                f.play(nylon, bar, (i + 1) / 2, (2.2, 2.2, 2.2, 2.2, 2.2, 1.2, .48)[i], c[k], (.50, .54, .62, .60, .5, .56, .46)[i], gain, -.2, .2)
        elif pat == "=":                                                     # D flat: one slow rolled chord, and let it hang
            strum(f, bar, 0, 3.4 if bar % 2 else 2.7, c + (("Ab4",) if bar % 2 else ("F4",)), .66, .042, gain)
            for i, k in ((3, 1), (4, 2), (5, 1)): f.play(nylon, bar, i / 2 + .5, 1.2, c[k], .42, gain, -.2, .2)
        else:
            hits = [i for i, x in enumerate(pat) if x != "."]
            ends = hits[1:] + [8 + next((i for i, x in enumerate(then) if x != "."), 2)]
            for i, end in zip(hits, ends):
                c, ring = score.notes(FINGERS, bar, i / 2 + (.5 if pat[i] == "a" else 0)), pat[i] != "o"
                strum(f, bar, i / 2, min(1.35, (end - i) / 2 - .12) if ring else .38, c if pat[i] in "Xa" else c[:3], {"X": .62, "x": .62, "o": .44, "a": .58}[pat[i]], gain=gain)
    for bar, beat, beats, m, *v in asides:
        if bar in bars: f.play(nylon, bar, beat, beats, m, v[0] if v else .62 if beat % 1 else .55, gain, -.2, .22)


def shakers(tape, score, bars, gain=1., place=.42, quiet=()):
    s = Player(tape, score, "shaker", -.002, .0028, .07)
    for bar in bars:
        for i in range(16):
            if bar % 8 == 0 and i in (13, 15): continue                      # he looks up at the end of each line
            v = (.78, .30, .52, .34, .66, .28, .58, .36)[i % 8] * (.62 if bar in quiet else 1)
            s.play(shaker, bar, i / 4, 0, None, v, gain, place, .05, back=i % 2 == 1)


def rims(tape, score, bars, gain=1., place=-.34):
    s = Player(tape, score, "rim", .004, .003, .09)
    for bar in bars:
        hits = (0, 1.5, 3) if bar % 2 else (1, 2.5)                          # the bossa clave
        if 17 <= bar <= 20: hits = (3,) if bar % 2 else (2.5,)
        if 21 <= bar <= 22: hits = ()
        for b in hits: s.play(rim, bar, b, 0, None, .66 if b in (0, 2.5) else .56, gain, place, .16)


def bells(tape, score, at, gain=1., place=.5, **how):
    s = Player(tape, score, "bell", 0, .004, .05)
    for bar, beat, v in at: s.play(bikebell, bar, beat, 0, None, v, gain, place, .3, **how)


DRING = dict(rolls=5, laps=1, gap=.016)                                      # once and short: where it is quiet, two long rolls are a telephone


def m1_bike(tape, score):
    guitar(tape, score, FORM)
    shakers(tape, score, FORM, .37, quiet=range(17, 23))
    rims(tape, score, FORM, 1.)
    bells(tape, score, [(4, 3, .6), (16, 1, .7), (32, 2, .5)], .11)


# ---------------------------------------------------------------- m2: upright bass, muted kick

def bassline(text):
    """Bars of "note beat beats [g|s]": g is a ghost note, s slides in from the semitone above."""
    return [[(n[0], float(n[1]), float(n[2]), "".join(n[3:])) for n in map(str.split, bar.split(","))] for bar in text.split("|")]


BASS = bassline("""
F1 0 1.4, F1 1.5 .4 g, C2 2 1.4, G1 3.5 .42 | Ab1 0 1.4, B1 1.5 .4 g, D2 2 1.4, Ab1 3.5 .42 | G1 0 1.4, G1 1.5 .4 g, D2 2 1.4, B1 3.5 .42 | C2 0 .92, E2 1 .92, D2 2 .92, Bb1 3 .92 |
A1 0 1.4, A1 1.5 .4 g, E2 2 1.4, Eb2 3.5 .42 | D2 0 1.4, D2 1.5 .4 g, A1 2 1.4, Ab1 3.5 .42 | G1 0 1.4, G1 1.5 .4 g, D2 2 1.4, B1 3.5 .42 | C2 0 .92, G1 1 .92, C2 2 .92, E1 3 .92 |
F1 0 1.4, F1 1.5 .4 g, C2 2 1.4, G1 3.5 .42 | Ab1 0 1.4, Ab1 1.5 .4 g, D2 2 1.4, Ab1 3.5 .42 | G1 0 1.4, Bb1 1.5 .4 g, D2 2 1.4, B1 3.5 .42 | C2 0 .92, D2 1 .92, E2 2 .92, G1 3 .45, Ab1 3.5 .42 |
A1 0 1.4, A1 1.5 .4 g, E2 2 1.4, Eb2 3.5 .42 | D2 0 1.4, C2 1.5 .4 g, A1 2 1.4, Ab1 3.5 .42 | G1 0 1.4, D2 1.5 .4 g, C2 2 1.4, E1 3.5 .42 | F1 0 1.4, C2 1.5 .4 g, F1 2 .92, A1 3 .92 |
Bb1 0 1.9, F2 2 1.4, E2 3.5 .42 | Eb2 0 1.9, Bb1 2 1.4, Bb1 3.5 .42 | A1 0 1.9, E2 2 1.4, Eb2 3.5 .42 | D2 0 1.4, D2 1.5 .4 g, A1 2 .92, D2 3 .92 |
Db2 0 2.9 s, Ab1 3 .92 | Db2 0 1.4, Ab1 1.5 .4 g, Db2 2 1.4, Db2 3.5 .42 | C2 0 1.4, C2 1.5 .4 g, G1 2 1.4, G1 3.5 .42 | C2 0 .92, Bb1 1 .92, G1 2 .92, E1 3 .92 |
F1 0 1.4, F1 1.5 .4 g, C2 2 1.4, G1 3.5 .42 | Ab1 0 1.4, B1 1.5 .4 g, D2 2 1.4, Ab1 3.5 .42 | G1 0 1.4, G1 1.5 .4 g, D2 2 1.4, A1 3.5 .42 | Bb1 0 1.4, Bb1 1.5 .4 g, F2 2 1.4, Bb1 3.5 .42 |
A1 0 1.4, A1 1.5 .4 g, E2 2 1.4, Eb2 3.5 .42 | D2 0 1.4, D2 1.5 .4 g, A1 2 1.4, Ab1 3.5 .42 | G1 0 1.4, D2 1.5 .4 g, C2 2 1.4, E1 3.5 .42 | F1 0 1.9, C2 2 .92, A1 3 .45, G1 3.5 .42
""")


def bass(tape, score, bars, line=BASS, gain=1.):
    p = Player(tape, score, "bass", .006, .0045, .06)
    for bar in bars:
        for note, beat, beats, how in line[(bar - 1) % len(line)]:
            v = .46 if how == "g" else .58 if beat == 3.5 else .76 if beat == 0 else .70
            slide = 1. if how == "s" else (-.8 if p.r.random() < .10 and beats > 1 else 0.)
            p.play(upright, bar, beat, beats, note, v, gain, 0, .05, slide=slide)


def kicks(tape, score, bars, gain=1., calm=range(17, 23)):
    p = Player(tape, score, "kick", .002, .0025, .06)
    for bar in bars:
        for b, v in ((0, .74), (2, .64)) if bar in calm else ((0, .74), (1.5, .38), (2, .64), (3.5, .42)):
            p.play(kick, bar, b, 0, None, v, gain, 0, .03)


def m2_road(tape, score):
    bass(tape, score, FORM)
    kicks(tape, score, FORM, .42)


# ---------------------------------------------------------------- m3: brushes and ride like a small train, vibraphone answering

# what she answers: the tune asks, the vibraphone replies while it waits
REPLIES = [(2, 2.5, .45, "B4 F5"), (2, 3, .45, "D5 Ab5"), (2, 3.5, 1.5, "D5 A5"), (4, 2.5, .45, "A4 E5"), (4, 3, .45, "Bb4 G5"), (4, 3.5, 1.5, "G4 E5"),
           (8, 1.5, .45, "D5 F5"), (8, 2.5, 1.3, "Db5 E5"),
           (10, 2.5, .45, "F4 D5"), (10, 3, .45, "B4 F5"), (10, 3.5, 1.6, "D5 A5"), (12, 2.5, .45, "D5 A5"), (12, 3, .45, "E5 Bb5"), (12, 3.5, 1.5, "C5 G5"),
           (16, 2.5, .45, "A4 Eb5"), (16, 3, .45, "D5 F#5"), (16, 3.5, .5, "Eb5 A5"),
           (17, 0, 3.6, "D5 A5 C6"), (18, 0, 3.6, "Db5 G5 A5"), (19, 0, 3.6, "E5 G5 B5"), (20, 0, 3.6, "C5 Eb5 F#5"), (21, 0, 3.8, "C5 Eb5 Ab5 C6"), (22, 0, 3.4, "Bb4 Eb5 Ab5"),
           (23, 0, 3.4, "D5 F5 Bb5"), (24, 0, 1.8, "Db5 E5 Bb5"), (24, 2.5, .45, "E5 G5"), (24, 3, .45, "G5 Bb5"), (24, 3.5, .5, "Bb5 Db6"),
           (26, 2.5, .45, "D5 Ab5"), (26, 3, .45, "F5 B5"), (26, 3.5, 1.5, "F5 A5"), (28, 2.5, .45, "Bb4 F5"), (28, 3, .45, "Db5 G5"), (28, 3.5, 1.5, "C5 E5"),
           (32, 1.5, .45, "E5 C6"), (32, 2, .45, "F5 D6"), (32, 2.5, .95, "D5 A5"), (32, 3.5, 1.3, "C5 G5")]


def brushes(tape, score, bars, gain=1., place=.12):
    """Boom-chick-a, boom-chick-a: the beat belongs to the bass, the brushes are the wheels on the joints of the rails."""
    p = Player(tape, score, "brushes", -.003, .003, .08)
    for bar in bars:
        soft = .8 if 17 <= bar <= 22 else 1
        for q in range(4):
            p.tape.lay(brush_sweep(p.vel(.46 * soft, bar), p.length(bar, q, .56), p.r), p.time(bar, q) - .02, gain, place - .2, .08)
            p.play(brush_tap, bar, q + .5, 0, None, (.66 if q % 2 else .56) * soft, gain, place, .10)
            p.play(brush_tap, bar, q + .75, 0, None, .36 * soft, gain, place + .1, .10, ring=.5)
            if q == 3 and bar % 4 == 0: p.play(brush_tap, bar, q + .25, 0, None, .42, gain, place + .1, .10, ring=.5)


def rides(tape, score, bars, gain=1., place=.38):
    p = Player(tape, score, "ride", -.003, .003, .1)
    for bar in bars:
        for b, v in ((0, .34), (1, .52), (1.75, .26), (2, .34), (3, .52), (3.75, .28)):
            p.play(ride, bar, b, 0, None, v, gain, place, .06)


def vibraphone(tape, score, line, gain=1., place=-.28):
    """`line` holds (bar, beat, beats, one or more notes[, velocity])."""
    mine = type(tape)(tape.n)
    p = Player(mine, score, "vibes", .010, .007, .08)
    for bar, beat, beats, names, *v in line:
        t = p.time(bar, beat)
        for i, m in enumerate(names.split()):
            p.play(vibes, bar, beat, beats, m, v[0] if v else .40, gain, place + (midi(m) - 76) * .02, .30, at=t + i * .028)
    turns = whole(tape.n, 5.2)
    tape.dry += motor(mine.dry, 0, turns, .34, .8)
    tape.wet += motor(mine.wet, 0, turns, .34, .8)


def whole(n, speed):
    """The nearest speed at which something that goes round fits a whole number of times into n samples."""
    return max(1, round(speed * n / SR)) * SR / n


def m3_rail(tape, score):
    brushes(tape, score, FORM, .34)
    rides(tape, score, FORM, .20)
    vibraphone(tape, score, REPLIES, .36)


# ---------------------------------------------------------------- m4: accordion like a tide, marimba like ripples

# the accordion plays for two bars, then the marimba has two. In the bridge it holds its breath for a bar before the D flat chord
TIDE = (1, 2, 5, 6, 9, 10, 13, 14, 17, 18, 19, 21, 22, 25, 26, 29, 30)
ROLLS = [(2, 2.4, 1.1, 0, 2), (6, 2.4, 1.1, 1, 3), (10, 2.4, 1.1, 0, 2), (14, 2.4, 1.1, 1, 3), (16, 2, 1.4, 1, 3), (17, 1, 2.4, 0, 2), (18, 1, 2.4, 1, 3), (19, 1, 2.4, 0, 2), (20, 2, 1.7, 0, 3),
         (21, .5, 3.2, 1, 3), (22, 1, 2.4, 0, 2), (23, 2, 1.7, 1, 3), (24, 2, 1.7, 0, 2), (26, 2.4, 1.1, 0, 2), (30, 2.4, 1.1, 1, 3), (32, 2, 1.8, 0, 2)]


def bellows(tape, score, bars, gain=1.):
    """Two reeds that only ever move by a step."""
    p = Player(tape, score, "accordion", -.03, .008, .05)
    for bar in bars:
        for beat, beats in score.halves(bar):
            for m in score.notes(REEDS, bar, beat):
                q = score.wait(bar, beat, m)
                breathe = .22 if bar % 2 == 0 and beat + beats == 4 else 0
                x = accordion(m, p.vel(.5 if bar % 2 else .6, bar), p.length(bar, q, beat + beats - q) - breathe, p.r, attack=.14, release=.14, swell=.4, mellow=1.15)
                tape.lay(hp(x @ np.array([[1, 0], [.35, .65]]), 380, 1), p.time(bar, q), gain, 0, .2)        # reeds above, strings of the guitar below


def marimbas(tape, score, bars, rolls, gain=1., place=.36):
    """An easy off-beat figure between the guitar chords, and long soft rolls that swell and sink: that is what water is on a marimba.
    (Quick runs of sixteenths are a telephone.)"""
    p = Player(tape, score, "marimba", .004, .006, .09)
    for bar in bars:
        for beat, which, v in ((.5, (0,), .40), (1, (2,), .34), (1.5, (1, 3), .48), (2.5, (0, 2), .42), (3.5, (1,), .34)):
            c = score.notes(BARSET, bar, beat + (.5 if beat == 3.5 else 0))
            for k in which:
                if score.wait(bar, beat, c[k]) == beat: p.play(marimba, bar, beat, .8, c[k], v, gain, place + (k - 1.5) * .12, .22)
    for bar, beat, beats, i, j in rolls:
        c = score.notes(BARSET, bar, beat)
        t0, d = score(bar, beat), p.length(bar, beat, beats)
        t, n = 0., 0
        while t < d:
            lift = np.sin(np.pi * min(1, t / d * 1.02)) ** 1.2
            x = strike(midi(c[(i, j)[n % 2]]), p.vel((.17 + .34 * lift) * p.r.uniform(.75, 1.1), bar), .45, p.r, ratio=[1, 3.96, 9.5], amp=[1, .35, .08], t60=[1.5, .25, .07], fall=.75, contact=.0013, tok=.08, tokband=(400, 1400), bloom=.008, release=.06)
            tape.lay(x, t0 + t + p.r.normal(0, .009), gain, place + (.1 if n % 2 else -.1), .26)
            t += 1 / (9.5 * (.72 + .42 * lift)); n += 1


def m4_water(tape, score):
    bellows(tape, score, TIDE, .36)
    marimbas(tape, score, [b for b in FORM if b not in TIDE], ROLLS, .62)


# ---------------------------------------------------------------- m5: muted brass, flugelhorn

STABS = [(1, 2.5, .42, 0), (3, 2.5, .42, 0), (5, 1.5, .35, 0), (9, 2.5, .4, 0), (9, 3.5, .35, 0), (11, 2.5, .4, 0), (11, 3.5, .35, 0), (15, 3.5, 1.3, 1), (16, 2.5, .4, 0), (16, 3.5, .7, 0),
         (18, 3.5, .4, 0), (20, 2.5, .4, 0), (20, 3.5, 2.2, 1), (22, 2.5, .4, 0), (23, 1.5, .35, 0), (24, 2.5, .4, 0), (24, 3.5, .4, 0), (25, 2.5, .42, 0), (27, 2.5, .42, 0), (31, 3.5, 1.3, 1)]
COUNTER = [(6, .5, .5, "A3"), (6, 1, 1, "C4"), (6, 2, 2, "Eb4", .6), (7, 0, 1.2, "D4", .6), (7, 2.5, .5, "F4"), (7, 3, .5, "G4"), (7, 3.5, .5, "A4"), (8, 0, 1.5, "Bb4"), (8, 1.5, .5, "A4"), (8, 2, 1, "G4"), (8, 3, 1.3, "E4"),
           (13, 1, 1, "E4", .6), (13, 2, 1, "D4", .6), (13, 3, 1.6, "C4", .6), (14, 1.5, .5, "D4"), (14, 2, .5, "Eb4"), (14, 2.5, .5, "F#4"), (14, 3, 2, "A4"), (15, 1, 1, "Bb4"), (15, 2, 1.3, "E4"), (15, 3.5, 2.2, "C4", .6),
           (16, 2, .5, "Eb4"), (16, 2.5, .5, "F#4"), (16, 3, .5, "A4"), (16, 3.5, .5, "D5"), (17, 0, 1.5, "C5"), (17, 1.5, 2, "F4"), (18, 0, .5, "Db4"), (18, .5, .5, "F4"), (18, 1, 1, "G4"), (18, 2, 1.5, "A4"), (18, 3.5, 1.5, "G4"),
           (19, 1, .5, "C5"), (19, 1.5, .5, "B4"), (19, 2, 1.6, "G4"), (20, .5, .5, "F#4"), (20, 1, .5, "A4"), (20, 1.5, 1, "C5", .85), (20, 2.5, 1.5, "A4", .85), (21, 0, 2.6, "Ab4", .85),
           (22, .5, .5, "Eb4"), (22, 1, .5, "F4"), (22, 1.5, 2, "Ab4"), (23, 0, 1.5, "Bb4"), (23, 1.5, .5, "A4"), (23, 2, 1.6, "G4"), (24, .5, .5, "E4"), (24, 1, .5, "G4"), (24, 1.5, 1.5, "Bb4"), (24, 3, 1, "Ab4"), (25, 0, 1.6, "G4", .6),
           (28, 2, .5, "Db4"), (28, 2.5, .5, "F4"), (28, 3, .5, "G4"), (28, 3.5, 2.5, "G4"), (30, .5, .5, "A4"), (30, 1, 1.5, "F#4"), (30, 2.5, 1.5, "C4", .6), (31, 0, 1.5, "D4", .65), (31, 2, 1.4, "E4", .65), (31, 3.5, 2.4, "C4", .6)]


def stabs(tape, score, what, gain=1., v=.6):
    p = Player(tape, score, "brass", .008, .004, .07)
    for bar, beat, beats, wah in what:
        x = brass_stab(score.notes(HORNS, bar, beat + (.5 if beat == 3.5 else 0)), p.vel(v, bar), p.length(bar, beat, beats), p.r, wah)
        tape.lay(x @ np.array([[.62, .38], [0, 1.]]), p.time(bar, beat), gain, 0, .2)


def horn(tape, score, line, gain=.30, v=.72, dark=1.):
    Player(tape, score, "flugelhorn", .018, .008, .05).sing(flugel, line, gain, -.12, .28, v=v, dark=dark)


def m5_runway(tape, score):
    stabs(tape, score, STABS, .80)
    horn(tape, score, COUNTER)


# ---------------------------------------------------------------- m6: glass choir, theremin in the bridge, sparkles

def heaven(tape, score, bars, gain=1., up=0, v=.6, release=.6):
    p = Player(tape, score, "choir", -.09, .01, .05)
    for bar in bars:
        for beat, beats in score.halves(bar):
            for m in score.notes(CHOIR, bar, beat):
                q = score.wait(bar, beat, m)
                p.play(choir, bar, q, beat + beats - q, midi(m) + up, v, gain, 0, .5, attack=.5 if q == beat else .25, release=release, voices=4, glass=.35)


def sparkles(tape, score, bars, gain=1., busy=None):
    """Somebody brushes past a string of small glasses: two or three at a time, never one alone (one alone is a beep)."""
    p = Player(tape, score, "sparkles", 0, .02, .2)
    for bar in bars:
        pcs = [midi(x + "6") % 12 for x in score.notes(ALL, bar).split()]
        high = [m for m in range(82, 99) if m % 12 in pcs]
        for i in range(4):
            if p.r.random() < (busy or (.95 if 21 <= bar <= 22 else .6)):
                j, side, t = int(p.r.integers(len(high) - 2)), p.r.uniform(-.8, .8), p.time(bar, i + p.r.choice([0, .25, .5]))
                for k in range(int(p.r.choice([2, 3, 3]))):
                    p.play(glint, bar, i, 2.4, high[j + k], p.r.uniform(.35, .6) * (1 - .12 * k), gain, side + k * .12, .6, at=t + k * p.r.uniform(.05, .09))


# the bridge without its quick turns, which a hand in the air cannot make (and which would ring like a telephone)
AIR = [(16, 3.5, 1, "C5", .4), (17, .5, .5, "F5"), (17, 1, 2.5, "A5"), (17, 3.5, 2.5, "G5"), (18, 2, 1.5, "F5"), (18, 3.5, 2.5, "E5"), (19, 2, 1.5, "D5"), (19, 3.5, 5.5, "Eb5"),
       (21, 2, .5, "F5"), (21, 2.5, 1, "Ab5"), (21, 3.5, 2.5, "C6"), (22, 2, .5, "Bb5"), (22, 2.5, 1, "Ab5"), (22, 3.5, 2.5, "G5"), (23, 2, 1.5, "F5"), (23, 3.5, 2.5, "E5"), (24, 2, 1.25, "Db5")]


def ether(tape, score, line, gain=.22):
    Player(tape, score, "theremin", .0, .008, .04).sing(theremin, line, gain, .16, .42, v=.72)


def m6_stars(tape, score):
    heaven(tape, score, [b for b in FORM if b not in TIDE or 17 <= b <= 24], .10)
    ether(tape, score, AIR)
    sparkles(tape, score, FORM, .055)


# ---------------------------------------------------------------- m_melody: electric piano with somebody whistling along

def keys(tape, score, notes, under, gain=1., v=.66, octave=.42):
    """The tune on an electric piano: the quick notes with a quiet octave below, the long ones with their second voice. The two speakers
    of its cabinet take turns."""
    mine = type(tape)(tape.n)
    p = Player(mine, score, "epiano", .016, .007, .07)
    for bar, beat, beats, m, *vel in notes:
        force = (vel[0] if vel else v) * (1.08 if beats > 1 else .96)
        t = p.play(epiano, bar, beat, beats * .98, m, force, gain, 0, .13)
        if octave and beats < 1: p.play(epiano, bar, beat, beats * .98, midi(m) - 12, force * .9, gain * octave, 0, .10, at=t + .004)
    for bar, beat, beats, m in under: p.play(epiano, bar, beat, beats, m, v * .66, gain, 0, .13)
    tape.dry += motor(chorus(mine.dry, .8, whole(tape.n, .8)), 0, whole(tape.n, 5.2), .40, np.pi)
    tape.wet += mine.wet


def whistler(tape, score, notes, gain=.12, v=.75):
    Player(tape, score, "whistle", .020, .008, .04).sing(whistle, notes, gain, .10, .34, up=12, v=v)


def m_melody(tape, score):
    keys(tape, score, TUNE, UNDER, .62)
    whistler(tape, score, TUNE)


# ---------------------------------------------------------------- m_finale: he crosses

# A lane is two bars wide, and each hands the tune to its own instrument: guitar, (bass,) vibraphone, accordion, flugelhorn, theremin. When he steps
# onto the other kerb the harmony slips into D flat and holds its breath. Then they meet. For the first time the tune starts on the beat, she sings
# it with him a third higher instead of answering, and it comes home to F. It is the song of the street without bars 5 to 12.
HOME = [(25, 0, .5, "C5"), (25, .5, .5, "A4"), (25, 1, 1, "C5"), (25, 2, 2, "E5"), (26, 0, 2.4, "D5"),
        (27, 0, .5, "Bb4"), (27, .5, .5, "G4"), (27, 1, 1, "Bb4"), (27, 2, 2, "D5"), (28, 0, 2.4, "Db5"),
        (29, 0, .45, "A4"), (29, .5, .5, "A4"), (29, 1, .45, "C5"), (29, 1.5, .5, "C5"), (29, 2, .45, "E5"), (29, 2.5, .5, "E5"), (29, 3, 1, "G5"),
        (30, 0, 1.4, "F#5"), (30, 1.5, .5, "Eb5"), (30, 2, .5, "D5"), (30, 2.5, .5, "Eb5"), (30, 3, 1, "C5"),
        (31, 0, 1, "Bb4"), (31, 1, 1, "D5"), (31, 2, .5, "C5"), (31, 2.5, .5, "D5"), (31, 3, 1, "A4"), (32, 0, 3.6, "G4", .68)]                  # and then F
HERS = [(25, 0, .5, "E5"), (25, .5, .5, "C5"), (25, 1, 1, "E5"), (25, 2, 2, "G5"), (26, 0, 2.4, "F5"),
        (27, 0, .5, "D5"), (27, .5, .5, "Bb4"), (27, 1, 1, "D5"), (27, 2, 2, "F5"), (28, 0, 2.4, "F5"),
        (29, 0, .5, "C5"), (29, .5, .5, "C5"), (29, 1, .5, "E5"), (29, 1.5, .5, "E5"), (29, 2, .5, "G5"), (29, 2.5, .5, "G5"), (29, 3, 1, "B5"),
        (30, 0, 1.4, "A5"), (30, 1.5, .5, "F#5"), (30, 2, .5, "F#5"), (30, 2.5, .5, "F#5"), (30, 3, 1, "Eb5"),
        (31, 0, 1, "D5"), (31, 1, 1, "F5"), (31, 2, .5, "E5"), (31, 2.5, .5, "F5"), (31, 3, 1, "C5"), (32, 0, 3.6, "Bb4"), (33, 0, 1.2, "A4")]
I_JUST_GOT_HERE = [(33, 1.5, .5, "A4 C5"), (33, 2, .5, "C5 F5"), (33, 2.5, .5, "D5 G5"), (33, 3, 6, "F5 A5")]
WITH_HIM = [(25, 2, 2, "G4"), (26, 0, 3.6, "F4"), (27, 2, 2, "F4"), (28, 0, 3.6, "F4"), (29, 3, 1, "C5"), (30, 0, 3, "C5"), (31, 0, 2, "F4"), (31, 2, 2, "E4"), (32, 0, 2, "D4"), (32, 2, 1.6, "Db4"), (33, 0, 7.6, "C4"), (33, 0, 7.6, "A3")]
# the flugelhorn's way through the last eight bars: one long staircase down
STAIRS = [(25, 0, 4, "A4"), (26, 0, 3.8, "Ab4"), (27, 0, 4, "G4", .66), (28, 0, 2, "G4", .7), (28, 2, 1.8, "F4", .7), (29, 0, 3.8, "E4"), (30, 0, 4, "F#4"), (31, 0, 2, "F4", .64), (31, 2, 1.8, "E4", .64),
          (32, 0, 2, "F4", .56), (32, 2, 1.8, "E4", .56), (33, 0, 3.8, "C4", .5)]
INTRO = [(-1, 0, 3.9, "F2", .60), (-1, .5, 3.4, "C3", .46), (-1, 1, 2.9, "A3", .52), (-1, 1.5, 2.4, "E4", .58), (-1, 2, 1.9, "G4", .62), (-1, 3, .9, "C4", .50),
         (0, 0, 1.9, "G2", .56), (0, .5, 1.4, "F3", .46), (0, 1, 1., "Bb3", .52), (0, 1.5, .5, "D4", .56), (0, 2, 1.8, "C3", .54), (0, 2.5, 1.4, "Bb3", .48), (0, 3, 1, "D4", .52)]
CROSSING = ("X......a ....o.X. X......a ....o.X. o......a ......o. X....o.a ..o.X... "          # he plays and sings at the same time
            "X.o..X.a ..o..X.. X.o..X.. ..o.X..a ..X..o.a ..o..X.. X.o.X..a ..o.X... ~ ~ ~ ~ = = X.o..X.. X.o.X... "
            "X.o..X.a ..o..X.. x.o..x.a ..o..X.a ..X..o.a ..o..X.. x...X... X...X...").split()
CUT = (5, 13)
WALK = [1, 2, 3, 4, *range(13, 25)]
TEMPO = [(-8, 88), (-4, 92), (0, 100), (10, 104), (32, 107), (56, 107), (60, 102), (63.5, 76), (64, 100), (72, 104), (86, 102), (92, 84), (95.5, 62), (96, 68)]
LAST = CHART[:30] + [["Gm9", "C13"], ["C9sus", "C7b9"], ["F6/9"], ["F6/9"]] + [["Fmaj9"], ["Gm9", "C9sus"]]        # the last two are the bars before bar 1


def rise(bar):
    """The finale grows lane by lane, is proud of him on the kerb, holds its breath, and opens when they meet."""
    return float(np.interp(bar, [-1, 1, 3, 13, 15, 17, 19, 20, 21, 23, 24, 25, 28, 30, 31, 32, 33], [.82, .86, .88, .90, .92, .95, .96, 1.0, 1.08, .96, 1.04, 1.16, 1.12, 1.08, .96, .86, .76]))


FINALE = Score(TEMPO, LAST, only(TUNE, 1, 24) + HOME + [(33, 0, 8, "F4")], rise, start=-8.25, cut=CUT)
RING = 7.0                                                                   # seconds from the last chord to the end of the file
CUES = {name: round(FINALE(bar), 2) for name, bar in dict(guitar=-1, bike=1, road=3, rail=13, water=15, runway=17, stars=19, kerb=21, meeting=25, last_chord=33).items()}
CUES["end"] = round(FINALE(33) + RING, 2)
BARLINES = [round(FINALE(bar), 3) for bar in (-1, 0, *WALK, *range(25, 34))]


def f_bike(tape, score):
    f = Player(tape, score, "first steps", 0, .010, .06)
    for bar, beat, beats, m, v in INTRO: f.play(nylon, bar, beat, beats, m, v * 1.2, 1., -.2, .24, thumb=midi(m) < 52, stop=.1)
    for bar, beat, beats, m in only(TUNE, 1, 4):                             # in octaves, as guitarists like to
        t = f.play(nylon, bar, beat, beats, m, .86 if beats >= 1 else .76, 1., -.2, .24, sing=True)
        f.play(nylon, bar, beat, beats, midi(m) - 12, .72 if beats >= 1 else .64, 1., -.2, .20, at=t - .012, sing=True)
    guitar(tape, score, range(1, 5), CROSSING, gain=.9)
    guitar(tape, score, range(13, 33), CROSSING, only(ASIDES, 16, 24), gain=.70)                     # now others have the tune
    strum(f, 33, 0, 8, ("F2", "C3", "A3", "D4", "G4", "C5"), .66, .075, send=.3)
    shakers(tape, score, [*WALK, *range(25, 31)], .32, quiet=range(21, 23))
    rims(tape, score, [*WALK, *range(25, 31)], .80)
    bells(tape, score, [(2, 3, .6), (4, 3, .6), (24, 1, .6)], .11)
    bells(tape, score, [(33, 4.7, .9)], .42, **DRING)                        # somebody else is late


def f_road(tape, score):
    line = BASS[:30] + bassline("G1 0 1.9, C2 2 1.9 | C2 0 1.9, G1 2 .95, E1 3 .95 | F1 0 8")
    line[1] = [n for n in line[1] if n[1] >= 2]                              # two notes of run-up
    bass(tape, score, [2, 3, 4, *range(13, 34)], line)
    kicks(tape, score, [3, 4, *range(13, 31)], .42)
    kicks(tape, score, (31, 32), .30, calm=(31, 32))


def f_rail(tape, score):
    brushes(tape, score, range(13, 31), .34)
    rides(tape, score, range(13, 31), .20)
    p = Player(tape, score, "run-up", 0, .003, .05)
    for beat, v in ((2.5, .34), (3, .46), (3.25, .34), (3.5, .56), (3.75, .46)): p.play(brush_tap, 4, beat, 0, None, v, .42, .14, .14)
    p = Player(tape, score, "swell", 0, .004, .05)                           # a roll on the cymbal lifts him onto the kerb, and a longer one carries both over the last line
    for i in range(34): p.play(ride, 20, 2.2 + 1.8 * i / 34, 0, None, .05 + .25 * (i / 33) ** 1.6, .30, .3 - .4 * (i % 2), .2)
    p.play(ride, 21, 0, 0, None, .62, .30, .2, .3)
    for i in range(44): p.play(ride, 24, 1.8 + 2.2 * i / 44, 0, None, .06 + .34 * (i / 43) ** 1.6, .30, .3 - .4 * (i % 2), .2)
    song = [(*n, .84) for n in only(TUNE, 13, 14)] + [(*n, .42) for n in only(UNDER, 13, 14)]
    vibraphone(tape, score, song + only(REPLIES, 16, 24) + [(*n, .62) for n in HERS] + I_JUST_GOT_HERE, .40)


def f_water(tape, score):
    p = Player(tape, score, "musette", .006, .006, .05)
    for bar, beat, beats, m in only(TUNE, 15, 16):
        x = accordion(m, p.vel(.74, bar), p.length(bar, beat, beats * .97), p.r, attack=.045, release=.06, swell=.3 if beats > 1 else 0, mellow=1.1)
        tape.lay(x @ np.array([[.85, .15], [.3, .7]]), p.time(bar, beat), .78, 0, .22)
    bellows(tape, score, range(15, 32), .33)                                 # and out of breath before the last chord
    marimbas(tape, score, [15, 16, *range(25, 31)], [(14, 2, 1.9, 1, 3)] + only(ROLLS, 16, 24) + [(32, 2, 1.8, 0, 2)], .62)


def f_runway(tape, score):
    song = [(bar, beat, beats if (bar, beat) < (18, 3.5) else 1.4, midi(m) - 12, .86) for bar, beat, beats, m in only(TUNE, 17, 18)]
    horn(tape, score, song, .46)
    horn(tape, score, only(COUNTER, 19, 24) + STAIRS, .32, dark=1.3)
    stabs(tape, score, [(16, 2.5, .4, 0), (16, 3.5, .7, 1)] + only(STABS, 18, 24) + [(21, 0, 2.2, 1)] + [(25, 2.5, .42, 0), (26, 3.5, .5, 0), (28, 2.5, .42, 0), (30, 2.5, .4, 0), (30, 3.5, .5, 0)], 1.1)


def f_stars(tape, score):
    heaven(tape, score, range(19, 25), .19)
    heaven(tape, score, range(25, 33), .17, up=-12)
    heaven(tape, score, (33,), .17, up=-12, release=2.6)
    ether(tape, score, [(18, 3.5, 2.5, "E5", .5)] + only(AIR, 19, 24) + [(25, 0, 2, "C5", .3)], .32)
    sparkles(tape, score, (19, 20, 21, 22, 23, 24, 25, 26, 33), .055)


def f_both(tape, score):
    """Otto himself, and the strings. Until now they only played in his shell (m_shell), where he dreams; now they play outside."""
    keys(tape, score, HOME + [(33, 0, 7.6, "F4", .62)], WITH_HIM, .74, v=.74)
    whistler(tape, score, HOME + [(33, 0, 4.4, "F4", .60)], .13, v=.84)
    p = Player(tape, score, "strings", -.12, .01, .04)
    for bar in range(24, 34):
        for beat, beats in score.halves(bar):
            for m in (*score.notes(THUMBS, bar, beat)[bar == 33:], *score.notes(FINGERS, bar, beat)[:3]):      # the last root belongs to the bass
                p.play(strings, bar, beat, beats + (bar == 33), m, .6, {24: .08, 33: .17}.get(bar, .155), 0, .4, attack=.45, release=2.6 if bar == 33 else .8)


LOUDER = dict(m1_bike=0., m2_road=.8, m3_rail=2.5, m4_water=3.5, m5_runway=2.5, m6_stars=4., m_melody=5.)      # than in the street


def m_finale():
    score, n = FINALE, int(CUES["end"] * SR)
    out = np.zeros((n, 2))
    for (name, louder), part in zip(LOUDER.items(), (f_bike, f_road, f_rail, f_water, f_runway, f_stars, f_both)):
        tape = Take(n)
        part(tape, score)
        out += mixdown(name, tape, DESK[name][4] + louder)
    return edges(tame(out, db(-3), db(-1.5)), .01, 1.3)


# ---------------------------------------------------------------- m_shell: the tune on a music box, half asleep, and the strings he dreams of

SHELL = 40 * SR                                                              # 8 bars at 48 beats a minute


def sea(n, r, waves):
    """What one hears in a shell: a ring of noise (so it has no seam) that comes and goes."""
    f = np.fft.rfftfreq(n, 1 / SR)
    w = np.exp(-.5 * (np.log2(np.maximum(f, 1) / 480) / .7) ** 2)
    y = np.fft.irfft(w * np.exp(1j * r.uniform(0, TAU, (2, len(f)))), n).T
    t = TAU * waves * np.arange(n) / n
    return y / np.sqrt((y ** 2).mean()) * (.25 + .75 * (.5 - .5 * np.cos(t + .7 * np.sin(t))) ** 1.5)[:, None]


def m_shell():
    move = lambda line: [(bar - 24, *rest) for bar, *rest in only(line, 25, 32)]
    score = Score(48, CHART[24:], move(TUNE), lambda bar: 1., lilt=(0, .25, .5, .75, 1))      # a cylinder does not swing
    box, bows, shell = Loop(SHELL), Loop(SHELL), Loop(SHELL)
    p = Player(box, score, "music box", 0, .004, .07)
    for bar, beat, beats, m in score.tune: p.play(musicbox, bar, beat, 4, midi(m) + 12, .60 if beats > 1 else .52, 1., .1, .3)
    for bar in range(1, 9):
        low, c = score.notes(THUMBS, bar), score.notes(FINGERS, bar)
        late = score.notes(FINGERS, bar, 2)
        for beat, m, v in ((0, midi(low[0]) + 24, .40), (1, midi(c[1]) + 12, .26), (2, midi(late[0]) + 12, .34), (3, midi(late[1]) + 12, .26), (3.5, midi(late[2]) + 12, .24)):
            p.play(musicbox, bar, beat, 4, m, v, 1., -.25 + (m - 65) * .02, .3)
    q = Player(bows, score, "shell strings", -.35, .02, .05)
    for bar in range(1, 9):
        for beat, beats in score.halves(bar):
            upper = score.notes(FINGERS, bar, beat)
            for m in (*score.notes(THUMBS, bar, beat), upper[1], upper[-1]):      # wide apart: a close chord that stands still down there is a ship
                q.play(strings, bar, beat, beats, m, .5, 1., 0, .5, attack=1., release=1.4, desks=3, bright=.7)
    shell.dry += sea(SHELL, dice("sea"), 5)
    return mixdown("shell_box", box) + mixdown("shell_strings", bows) + mixdown("shell_sea", shell)


# ---------------------------------------------------------------- m_title: the call is answered

def m_title():
    """Six seconds. The tune comes down a telephone line; on its fourth note somebody picks up and the whole band is in the room. She answers.
    A bicycle is late."""
    n = 6 * SR
    score = Score(BPM, [["Fmaj9"]], (), lambda bar: 1., start=.42)
    line, band, tune = Take(n), Take(n), Take(n)
    on_hold = [(1, .5, .5, "C5"), (1, 1, .5, "A4"), (1, 1.5, 1., "C5")]
    keys(line, score, on_hold, (), .62, v=.8)
    p = Player(line, score, "hold", .0, .004, .05)
    for beat, m in ((.5, "C3"), (.5, "Bb3"), (.5, "D4"), (1.5, "G2"), (1.5, "Bb3"), (1.5, "E4")): p.play(nylon, 1, beat, .7, m, .6, .7)
    for i in range(2, 10): p.play(shaker, 1, i / 4, 0, None, .5 if i % 2 == 0 else .3, .3)
    t = score(1, 2.5)
    phone = line.dry.mean(1)
    phone = bp(warmth(phone / np.abs(phone).max() * 1.2, 2.2, .1) + .010 * dice("line").standard_normal(n), 400, 3000, 4)
    phone *= np.clip((t - secs(n)) / .03, 0, 1)
    phone = np.stack([phone, phone], 1)

    p = Player(band, score, "band", .0, .003, .04)
    strum(p, 1, 2.5, 9, ("F2", "C3", "E3", "A3", "C4", "G4"), .80, .016, 1., send=.25)
    p.play(upright, 1, 2.5, 9, "F1", .85, .50, 0, .06); p.play(kick, 1, 2.5, 0, None, .8, .40, 0, .05); p.play(ride, 1, 2.5, 0, None, .7, .22, .3, .2)
    for m in ("E4", "A4"): p.play(accordion, 1, 2.5, 1.5, m, .62, .20, 0, .25, attack=.10, release=.5, swell=.5)
    for m in ("G4", "C5", "E5"): p.play(choir, 1, 2.5, 4.2, m, .6, .15, 0, .6, attack=.22, release=1.8, voices=4, glass=.3)
    band.lay(brass_stab(("E4", "G4", "C5"), .66, 1.1, p.r, 1), t, .62, 0, .25)
    for i, m in enumerate(("C6", "E6", "G6", "A6", "C7")): p.play(glint, 1, 2.5, 2.5, m, .5, .05, -.6 + i * .3, .6, at=t + .10 + i * .085)
    vibraphone(band, score, [(2, 1, .45, "C5 G5", .6), (2, 1.5, .45, "D5 A5", .6), (2, 2, 5, "G5 C6", .62)], .42)
    bells(band, score, [(2, 3.9, .95)], .26, **DRING)
    keys(tune, score, [(1, 2.5, 4, "E5", .9)], [(1, 2.5, 4, "G4")], .62)
    whistler(tune, score, [(1, 2.5, 2.2, "E5", .85)], .10)
    out = phone * db(-20.5 - lufs(phone)) + mixdown("title_band", band) + mixdown("m_melody", tune, -21.)
    return edges(tame(out, db(-3), db(-1.5)), .004, 1.3)


# ---------------------------------------------------------------- the mix

FORM = range(1, BARS + 1)
BPM_EXACT = BARS * 4 * 60 * SR / LOOP
STREET = Score(BPM_EXACT, CHART, TUNE, swell)
LAYERS = dict(m1_bike=m1_bike, m2_road=m2_road, m3_rail=m3_rail, m4_water=m4_water, m5_runway=m5_runway, m6_stars=m6_stars, m_melody=m_melody)
PIECES = dict(m_shell=m_shell, m_finale=m_finale, m_title=m_title)
# where each player stands in the room (metres right of the middle, metres away), how much room, how much hall, and how loud the
# finished layer is in LUFS. Together the seven come to about -16.
DESK = dict(m1_bike=(-.6, 1.8, .50, .55, -21.), m2_road=(0., 2.4, .22, .40, -23.3), m3_rail=(.8, 3.0, .45, .60, -27.), m4_water=(-1.4, 3.2, .45, .65, -26.5),
            m5_runway=(1.3, 3.4, .45, .70, -26.), m6_stars=(.2, 4.2, .30, 1.0, -27.5), m_melody=(.1, 1.6, .35, .60, -23.5),
            shell_box=(.2, 1.4, .40, .80, -22.), shell_strings=(0., 4.0, .30, .80, -24.5), shell_sea=(0., 3., 0., 0., -41.), title_band=(0., 2.2, .40, .65, -17.))


# highest frequency that each layer keeps: nothing up there but hiss, which a phone cannot play and the file would have to carry
TOP = dict(m2_road=6000, m4_water=10000, m5_runway=9000, m_melody=10000, shell_strings=6000, shell_sea=4000)


def polish(name, x):
    """Per layer equaliser. Everything is cut below 40 Hz, and whatever is low stands in the middle."""
    x = hp(x, 40, 2)
    if name == "m1_bike": x = bell(bell(shelf(x, 130, -3., high=False), 190, -1.5, 1.1), 3000, -1.5, .8)     # below 160 Hz the thumb makes room for the bass
    if name == "m2_road": x = bell(bell(bell(x, 750, 3., .8), 115, 2., .8), 200, -2.5, 1.2)
    if name == "m3_rail": x = bell(x, 3200, -2.5, .8)
    if name == "m4_water": x = bell(hp(x, 170, 1), 2800, -3., .8)
    if name == "m5_runway": x = bell(hp(x, 170, 1), 2900, -3., .7)
    if name == "m6_stars": x = bell(hp(x, 260, 1), 3000, -4., .7)
    if name == "m_melody": x = bell(hp(x, 180, 1), 2800, -1.5, .8)
    if name == "shell_box": x = bell(hp(x, 220, 2), 3200, -3., .8)
    mid, side = x.mean(1), (x[:, 0] - x[:, 1]) / 2
    side = lp(hp(side, 180, 1), 8000) * (name != "m2_road")
    return lp(np.stack([mid + side, mid - side], 1), TOP.get(name, 12500), 4)


CREST = dict(m2_road=12., shell_box=18.)                                     # peaks that stand further than this above the loudness are held down (else 13.5)


def mixdown(name, tape, loud=None):
    """Put the players of one tape into the room, through the equaliser and to their loudness."""
    x, y, near, far, usual = DESK[name]
    mix = tape.dry + tape.reverb(tape.dry, room(x, y)) * near + tape.reverb(tape.wet, hall()) * far
    mix = tape.through(mix, lambda s: polish(name, s))
    loud = usual if loud is None else loud
    mix *= db(loud - lufs(mix))
    top = db(loud + CREST.get(name, 13.5))
    return tape.through(mix, lambda s: tame(s, top * .7, top))


def render(name):
    if name in PIECES: return PIECES[name]()
    tape = Loop(LOOP)
    LAYERS[name](tape, STREET)
    return mixdown(name, tape)


# Vorbis quality, 0 to 1. All ten files at .5 are 9 MB and there is room for 6, so the bits go where something is heard alone
QUALITY = dict(m1_bike=.30, m2_road=.30, m3_rail=.15, m4_water=.20, m5_runway=.20, m6_stars=.20, m_melody=.25, m_shell=.30, m_finale=.25, m_title=.30)


def save(name, x):
    os.makedirs(WAV, exist_ok=True); os.makedirs(OGG, exist_ok=True)
    sf.write(os.path.join(WAV, name + ".wav"), x, SR, subtype="PCM_24")
    path = os.path.join(OGG, name + ".ogg")
    with sf.SoundFile(path, "w", SR, 2, format="OGG", subtype="VORBIS", compression_level=1 - QUALITY[name]) as f:
        for i in range(0, len(x), 65536): f.write(x[i:i + 65536])            # libsndfile can crash on one very long Vorbis block
    return os.path.getsize(path)


def job(name):
    t = time.time()
    x = render(name)
    return name, len(x), save(name, x), time.time() - t


if __name__ == "__main__":
    names = sys.argv[1:] or [*LAYERS, *PIECES]
    with ProcessPoolExecutor(min(10, len(names))) as pool:
        for name, n, size, t in pool.map(job, names): print(f"{name:<12}{n / SR:7.2f} s {size / 1000:8.0f} kB   rendered in {t:5.1f} s")
    print("finale cues, seconds:", "  ".join(f"{k} {v}" for k, v in CUES.items()))
    print("finale bars, seconds:", ", ".join(f"{v:.2f}f" for v in BARLINES))
    if not sys.argv[1:]:
        import music_check
        music_check.main([])
