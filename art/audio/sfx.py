"""
sfx - every sound effect of There Was Traffic, synthesised from scratch.

    art/.venv/bin/python art/audio/sfx.py                 # render everything, print the measurements
    art/.venv/bin/python art/audio/sfx.py press_1 green   # only these, and draw them
    art/.venv/bin/python art/audio/sfx.py "honk_*" --ears # patterns work; --ears also asks the classifier of macOS what it hears

Masters go to build/audio/sfx/*.wav (24 bit), the game gets game/Assets/Resources/Audio/Sfx/*.ogg.
The instruments are in sfx_kit.py, the measurements in sfx_check.py. The music is a bossa nova in F major, so everything
with a pitch uses F G A C D. Style: toys, not machines. Round, close and short; nothing sharp between 2 and 5 kHz.
"""
import fnmatch, os, sys
from concurrent.futures import ProcessPoolExecutor
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import soundfile as sf
from sfx_kit import *
import sfx_check as check

# How loud each sound is, in LUFS (loudest 200 ms; loops: average). Everyday sounds sit at -20 to -21, the big moments 3 dB
# above them, and whatever plays many times at once sits below. The first pattern that fits counts.
LEVELS = [
    # the big moments
    ("build", -17), ("bloom", -17), ("cheer", -17), ("found", -17.5), ("setoff", -17.5), ("goback", -18), ("claim", -18), ("loves", -18),
    ("press_stomp", -18), ("citation", -18.5), ("icecream_catch", -18.5), ("lovesnot", -19), ("walk_step", -19), ("patience", -19), ("buy_*", -19.5), ("green", -19.5),
    # every day
    ("icecream", -20), ("node_*", -20), ("wave_up", -20), ("sink_*", -20), ("pick_*", -20.5), ("land_shiny", -20.5), ("press_up", -28), ("press_*", -21),
    ("pop_*", -21), ("honk_bell", -22), ("honk_*", -21), ("cash", -21), ("petal_*", -21), ("splat", -21), ("phone", -21), ("mole", -21.5),
    # behind
    ("munch", -22), ("nope", -22), ("bender", -22), ("tail", -22.5), ("wave_lost", -23), ("red", -23.5), ("*_panel", -23.5), ("land_*", -23.5), ("coo_*", -24),
    ("arrive_*", -25), ("sweep", -25), ("tab", -27), ("peck", -26), ("type", -28.5), ("tick", -32), ("hover", -32),
    # loops
    ("roll", -26), ("amb_*", -34), ("engine", -36)]
def target(name): return next(l for p, l in LEVELS if fnmatch.fnmatch(name, p))

# Noise is never the same twice, and some takes are better than others. Like in a studio: the take that was kept.
TAKES = {"arrive_bike": 7, "arrive_road": 7, "arrive_runway": 8, "honk_bell": 12, "honk_whistle": 11, "honk_cart": 11, "honk_tug": 8, "honk_barge": 11, "honk_prop": 8, "honk_blimp": 11, "press_stomp": 12,
         "munch": 8, "cash": 7, "splat": 8, "sink_open": 5, "mole": 6, "open_panel": 8, "close_panel": 11, "build": 10, "coo_2": 12, "icecream": 3, "cheer": 2, "wave_up": 7, "icecream_catch": 9, "engine": 9, "amb_day": 3, "amb_night": 11, "roll": 7}

SOUNDS = {}
def sound(*names):
    """Register a function for one sound, or for a numbered family: the function then gets 0, 1, 2..."""
    def keep(fn):
        for i, n in enumerate(names): SOUNDS[n] = (lambda i=i: fn(i)) if len(names) > 1 else fn
        return fn
    return keep

def family(stem, n): return [f"{stem}_{i + 1}" for i in range(n)]


# ================================================================ the button

HOUSING = panel("button box", 210, 5200, 11, 34, -3.2)
DOME = panel("button dome", 520, 6200, 8, 18, -2.5)
LOOSE = panel("loose screws", 1000, 7500, 26, 24, -3.0)
RELAY = panel("relay", 260, 5600, 14, 28, -3.5)

@sound(*family("press", 4))
def press(i):
    """A fingertip lands on the plastic dome, the spring gives way, the plunger seats on its rubber stop."""
    t = Tape(); seat = (.0085, .0100, .0075, .0092)[i]; tune = (1, .965, 1.035, .985)[i]; f = 174.6 * tune
    t.put(0, hit(DOME, force(1.8), .03, tune), -12)
    t.put(seat, drop(f * 1.5, f, .010, .085, rise=.0014, over=((1.62, .30, .5), (2.4, .14, .4))), -2)
    t.put(seat, hit(HOUSING, force(1.0), .075, tune * 1.08), 0)
    t.put(seat, noise(.016, 300, 3800, -3) * bump(.016, .0006, .001, .014), -15)                          # rubber meets plastic
    t.put(seat + .0065, hit(HOUSING, force(.7), .05, tune * 1.04), -12)                                   # and rebounds a little
    t.put(seat + .002, ring(force(.4), [(1320 * tune, .070, 1), (1985, .060, .7), (2790 / tune, .040, .5)], .08, beat=11), -23)   # the spring
    return t.x

@sound("press_up")
def press_up():
    """The spring pushes the dome back up."""
    t = Tape(); t.put(0, hit(DOME, force(.5), .045, 1.1), 0); t.put(.0055, hit(HOUSING, force(.8), .05, 1.3), 0)
    t.put(.0055, drop(250, 300, .006, .030, rise=.001, over=()), -9); t.put(0, noise(.008, 900, 6000, -3) * bump(.008, .0004, 0, .007), -17)
    return t.x

@sound("press_stomp")
def press_stomp():
    """A boot on the button. Everything that was screwed on is now less screwed on."""
    t = Tape(); t.put(0, drop(190, 78, .020, .24, rise=.0015, over=((1.55, .6, .5), (2.36, .35, .35))), 0); t.put(0, noise(.05, 180, 3200, -5) * bump(.05, .001, .006, .042), -4)
    t.put(.005, hit(HOUSING, force(1.0), .13, .78), 1); t.put(.013, hit(HOUSING, force(.5), .09, .95), -6)
    for at, loud in ((.062, -9), (.139, -12), (.188, -15), (.222, -19), (.244, -23)):                     # one screw dances and settles
        t.put(at, hit(LOOSE, force(.25), .12, dice.near(1, .03), .8), loud); t.put(at + .002, hit(HOUSING, force(.8), .05, 1.5, .6), loud - 3)
    return room(t.x, "shop", -19)

LAMP = panel("lamp", 500, 7100, 6.25, 25, 1.0)

@sound("tick")
def tick():
    """The little lamp around the button."""
    t = Tape(); t.put(0, hit(LAMP, force(.6), .03), 0); t.put(.0027, hit(LAMP, force(.6), .03, .77), -14)
    return room(t.x, "box", -8)

def relay(tune=1.0):
    """Two contacts and the armature of a signal relay: k-tunk."""
    t = Tape(); t.put(0, hit(RELAY, force(.5), .04, tune * 1.5), -8); t.put(.0035, hit(RELAY, force(.4), .03, tune * 1.9), -13)
    t.put(.014, drop(250 * tune, 174.6 * tune, .008, .085, over=((1.6, .35, .6), (2.5, .2, .4))), -2); t.put(.014, hit(RELAY, force(1.2), .08, tune), 0)
    return t.x

DOORBELL = [(1, 1, 1), (2.605, .5, .27), (4.73, .35, .62), (9.1, .2, .32)]

def chime(f, t60=1.2, ms=1.5, sub=-20):
    """The voice of the crossing: a metal bar over a wooden box, like a good front door."""
    f = hz(f); t = Tape(); t.put(0, ring(force(ms), scaled(f, DOORBELL, t60), t60, beat=1.1), 0); t.put(0, ring(force(2), [(f / 2, .3, 1)], .4), sub); t.put(0, hit(HOUSING, force(.5), .04, 1.6), -14)
    return t.x

@sound("green")
def green():
    """Clunk. Ding-dong, the other way up. Go."""
    t = Tape(); t.put(0, relay(1.1), -1); t.put(.052, chime("C5", .8), -2.5); t.put(.052 + .134, chime("F5", 1.15, sub=-13), 0)
    return room(t.x, "shop", -17)

@sound("red")
def red():
    """Back to normal."""
    t = Tape(); t.put(0, relay(.80), 0); t.put(.064, drop(160, 130.8, .012, .09, over=((1.6, .3, .6),)), -8); t.put(.064, hit(RELAY, force(1.8), .08, .72), -6)
    return room(t.x, "shop", -21)


# ================================================================ traffic pulls up

HUB = panel("freewheel", 1065, 3600, 28, 11, -4.7)
HULL = panel("wooden hull", 400, 3600, 20, 22, -4.0)
COUPLING = panel("coupling", 430, 7600, 34, 30, -2.2)
LID = panel("tin lid", 480, 7500, 32, 26, -3.2)

def putt(rate, sec, f, gas=-5, tin=-8):
    """A toy engine: every bang is a small round pok, with a puff out of the pipe and a rattle of the bonnet."""
    fire = pulses(rate, sec, .05, .12, .22); u = tt(.12); ph = TAU * np.cumsum(f * (1 + .35 * np.exp(-u / .006))) / SR
    pok = (np.sin(ph) * 10 ** (-3 * u / .09) + .5 * np.sin(2.4 * ph) * 10 ** (-3 * u / .048)) * (1 - np.exp(-u / .0007))
    x = [signal.fftconvolve(fire, pok)[:len(fire)], after(fire, 1.5, .009) * noise(sec, 250, 3000, -4), hit(LID, signal.fftconvolve(fire, force(.7))[:len(fire)], sec, 1.25)]
    return hp(sum(norm(y, db) for y, db in zip(x, (0, gas, tin))), 80)

@sound("arrive_bike")
def arrive_bike():
    """A freewheel ticks slower and slower, and one brake block has an opinion."""
    sec = .70; t = Tape(); pawl = pulses(curve(sec, (0, 26), (.28, 18), (.5, 11), (.70, 6.5)), sec, .16, .1) * curve(sec, (0, .5), (.08, 1), (.42, .9), (.70, .4)); d = n_(.0105); two = pawl.copy(); two[d:] += .2 * pawl[:-d]
    t.put(0, hit(HUB, signal.fftconvolve(two, force(1.0))[:len(two)], sec), 0); t.put(0, hit(HOUSING, signal.fftconvolve(two, force(1.2))[:len(two)], sec, 1.8), -5)
    t.put(0, noise(sec, 260, 2200, -5) * curve(sec, (0, .3), (.1, 1), (.45, .5), (.70, 0)), -12)         # tyres on tarmac
    f = glide(.13, (0, 1010), (.033, "D6"), (.09, 1233), (.13, 1034)); t.put(.42, formants(reed(f, .13, 6.4, .012, .25), [(1233, 470, 0), (2584, 822, -10)], .2) * bump(.13, .03, .04, .06), -8)
    return within(room(t.x, "street", -14), .80)

@sound("arrive_road")
def arrive_road():
    """A toy engine putters up and the tyres get the last word."""
    sec = .68; t = Tape(); t.put(0, putt(curve(sec, (0, 27), (.25, 24), (.5, 17), (.66, 14)), sec, 196) * curve(sec, (0, .4), (.12, 1), (.44, .7), (sec, .15)), 0)
    f = glide(.09, (0, 1455), (.018, 1500), (.09, 1440)); w = noise(.09, 400, 7000, -2); t.put(.47, (sweep(w, f, 16, "bp") * 2 + .5 * sweep(w, f * 1.48, 16, "bp") + .1 * reed(f, .09, 3, .02, .3)) * bump(.09, .010, .04, .04), -13)
    return within(room(t.x, "street", -18), .80)

def chuff(dark, sec=.21):
    """Steam leaves a small funnel."""
    return formants(noise(sec, 150, 4200 * dark, -3) * bump(sec, .016, .012, sec - .03), [(480 * dark, 420, 0), (1500 * dark, 1100, -5)], .25)

@sound("arrive_rail")
def arrive_rail():
    """Two soft chuffs, then the couplings say hello to each other."""
    t = Tape()
    for at, dark, db in ((0, 1.0, -1), (.20, .84, -2.5)): t.put(at, chuff(dark), db); t.put(at + .006, drop(120, 82, .02, .10, over=()), db - 8)
    for at, tune, db in ((.43, 1, -2), (.474, 1.12, -6)): t.put(at, hit(COUPLING, force(.6), .22, tune), db); t.put(at, hit(HOUSING, force(1.5), .08, .9), db - 5)
    return within(room(t.x, "street", -17), .80)

def droplets(t, at, span, n, lo, hi, db):
    """Scatter bubbles on a tape; big ones are low and loud."""
    for k in range(n): f = dice.log(lo, hi); t.put(at + span * dice(), bubble(f, dice(1.15, 1.7), 22 / f), db + dice(-9, 0) - 4 * np.log2(f / lo) / np.log2(hi / lo))

@sound("arrive_water")
def arrive_water():
    """A bow wave runs ahead and the boat leans on its own planks."""
    sec = .74; t = Tape(); w = noise(sec, 120, 9000, -3); f = glide(sec, (0, 745), (.24, 1860), (.5, 1210), (sec, 650))
    t.put(0, sweep(w, f, 1.9, "bp") * curve(sec, (0, .12), (.24, 1), (.46, .45), (sec, 0)) * np.maximum(1 + .94 * wander(sec, 67), .05), 0); droplets(t, .05, .5, 24, 380, 2600, 6)
    slip = pulses(curve(.28, (0, 10), (.12, 17), (.28, 8)), .28, .3, .3) * bump(.28, .04, .12, .12); t.put(.44, hit(HULL, signal.fftconvolve(slip, force(1.8))[:len(slip)], .28, 1.4), -4.4)
    return within(room(lp(t.x, 5000, 1), "street", -12), .82)

@sound("arrive_runway")
def arrive_runway():
    """A propeller runs out of reasons to turn."""
    sec = .78; t = Tape(); r = curve(sec, (0, 37), (.3, 28), (.6, 22), (.78, 15)); loud = curve(sec, (0, .4), (.08, 1), (.5, .75), (.78, .25)); blade = pulses(r, sec, .03, .08); wup = after(blade, 7, .0064); wup /= wup.max()
    t.put(0, formants(noise(sec, 100, 2830, -3.8) * (wup + .035), [(478, 335, 0), (1688, 1010, -2)], .3) * loud, 0); t.put(0, hp(after(blade, 4.9, .0045), 50) * loud, -7)
    t.put(0, reed(r * 4, sec, 21, .01, .1) * curve(sec, (0, .7), (.3, .6), (.70, 0)), -11); t.put(0, hit(HULL, signal.fftconvolve(blade, force(1.6))[:len(blade)], sec, .7) * loud, -15)
    return within(room(t.x, "street", -19), .84)

@sound("arrive_stars")
def arrive_stars():
    """Something glides in from very far away and parks."""
    sec = .68; t = Tape(); f = glide(sec, (0, "F4"), (.17, "C5"), (.28, 650), (.42, "C5"), (sec, "C5")) * (1 + .045 * curve(sec, (0, .1), (.26, .6), (.5, 1)) * np.sin(phase(6.5, sec)))
    hum = pipe(f, sec, curve(sec, (0, .12), (.13, .9), (.36, 1), (.56, .7), (sec, 0)), .26, (1, .34, .16, .06, .03)); t.put(0, formants(hum, [(520, 600, 0), (1700, 900, -8)], .5), 0)
    for k, p in enumerate(("F6", "C6", "A6", "D6", "G6")): t.put(.11 + .055 * k, struck(p, GLASS, .55, .55, 1.2, 5), -19 - k * .8)
    return within(room(t.x, "hall", -20), .80, .34)


# ================================================================ horns

def toot(f, sec, bright, peaks, attack=.008, release=.035, scoop=.05, sag=0.0, jitter=.003, rough=.04, dry=.15):
    """A small horn: it has to climb to its note, and it lets go a little at the end."""
    t = tt(sec); b = 1 - scoop * np.exp(-t / .012) - sag * np.clip((t - sec + release * 1.6) / (release * 1.6), 0, 1) ** 2
    return formants(reed(hz(f) * b, sec, bright, jitter, rough), peaks, dry) * bump(sec, attack, sec - attack - release, release)

@sound("honk_bell")
def honk_bell():
    """Dring-dring."""
    t = Tape(); sec = .95; r = np.zeros(n_(sec)); dome = [(1, 1, 1), (2.69, .5, .22), (2.73, .46, .12), (3.45, .3, .34), (5.2, .2, .14)]
    for at, k, loud in ((0, 8, 1), (.29, 9, .9)):
        for j in range(k): r[n_(at + j * .0235 + dice(0, .002))] += loud * (.55 + .45 * np.sin(np.pi * (j + 1) / (k + 1))) * dice(.8, 1.1)
    t.put(0, ring(signal.fftconvolve(r, force(.20))[:len(r)], scaled(hz("C6"), dome, 1.2), sec, beat=11, twin=.5), 0); t.put(0, hit(HUB, signal.fftconvolve(r, force(.4))[:len(r)], sec, .7), -20)
    return within(room(lp(t.x, 7000), "street", -18), .95, .45)

@sound("honk_moped")
def honk_moped():
    """Meep meep."""
    t = Tape(); P = [(1180, 380, 0), (1830, 490, -9), (3100, 720, -8)]
    for at, sec in ((0, .085), (.135, .155)):
        for v, g in ((1, 0), (1.0045, -6)): t.put(at, toot(hz("C5") * v, sec, 23, P, .004, .026, .065, .03, .001, .28, .05), g)
    return room(lp(sat(t.x, 2.2, .12), 4600, 2), "street", -20)

TAXI = [(640, 260, 0), (1250, 400, -3), (2350, 700, -11)]

@sound("honk_taxi")
def honk_taxi():
    """F and A, the two notes every city knows."""
    t = Tape()
    for at, sec, db in ((0, .10, -1.5), (.165, .24, 0)):
        for p, g in (("F4", 0), ("A4", -1)): t.put(at, toot(p, sec, 13, TAXI, .006, .04, .04, .03, rough=.08), db + g)
        t.put(at, hit(HOUSING, force(1.2), .05, .8), db - 14)
    return room(lp(sat(t.x, 1.5, .1), 5000, 2), "street", -16)

@sound("honk_van")
def honk_van():
    """The battery is doing its best."""
    sec = .92; t = Tape(); d = glide(sec, (0, .94), (.035, 1.0), (.27, .99), (.62, .82), (.92, .667)); wob = 1 + .022 * curve(sec, (0, 0), (.3, .4), (.85, 1)) * np.sin(phase(curve(sec, (0, 9), (.92, 5.5)), sec)); s = curve(sec, (0, 1), (.3, 1), (.92, .68))
    P = [(560 * s, 240, 0), (1080 * s, 360, -4), (2050 * s, 600, -12)]; k = curve(sec, (0, 17), (.3, 14), (.92, 3)); e = curve(sec, (0, 0), (.010, 1), (.28, .92), (.62, .62), (.86, .12), (.92, 0))
    for p, g in (("C4", 0), ("A3", -1.5)): t.put(0, formants(reed(hz(p) * d * wob, sec, k, .004, .09), P, .25) * e, g)
    t.put(.80, noise(.12, 300, 1800, -4) * bump(.12, .02, .02, .08), -19)                                 # it sits down
    return room(lp(sat(t.x, 1.6, .1), 4200, 2), "street", -17)

@sound("honk_whistle")
def honk_whistle():
    """Toot-toooot, with steam."""
    t = Tape()
    for at, sec, db in ((0, .13, -2), (.19, .40, 0)):
        e = bump(sec, .022, max(sec - .022 - .075, .01), .075); u = tt(sec); s = (1 - .13 * np.exp(-u / .016)) * (1 - .05 * np.clip((u - sec + .08) / .08, 0, 1))
        for p, g in (("C5", -1), ("F5", 0), ("A5", -2.5)): t.put(at, pipe(hz(p) * s * dice.near(1, .002), sec, e, .22, (1, .10, .16, .03, .03), .004), db + g)
        t.put(at, noise(sec + .09, 900, 6500, -5) * bump(sec + .09, .008, sec * .55, sec * .45 + .07), db - 14)
    return within(room(t.x, "street", -15), .80)

@sound("honk_tram")
def honk_tram():
    """Ding ding."""
    t = Tape(); gong = [(1, 1, 1), (2.52, .58, .90), (3.12, .54, .50), (4.26, .38, .52), (5.6, .27, .30), (7.3, .19, .20)]
    for at, db in ((0, -1), (.21, 0)): t.put(at, ring(force(.30), scaled(hz("F5"), gong, 1.3), 1.1, beat=8), db); t.put(at, hit(COUPLING, force(.5), .04, 1.2), db - 19)
    return within(room(lp(t.x, 6000), "street", -19), 1.1, .5)

@sound("honk_cart")
def honk_cart():
    """One wheel needs oil and has needed it since the war."""
    t = Tape()
    for at, pts, db in ((0, ((0, 640), (.07, "C6"), (.12, 1120), (.21, "A5")), 0), (.27, ((0, 700), (.06, "A5"), (.14, 930), (.26, "D5")), -2)):
        sec = pts[-1][0]; f = glide(sec, *pts); x = reed(f, sec, 4.5, .016, .22) * (1 + .45 * np.sin(phase(f / 13, sec))) + .12 * noise(sec, 700, 4000, -3)
        t.put(at, formants(x, [(900, 420, 0), (1750, 520, -3), (2900, 700, -13)], .1) * bump(sec, .025, sec * .4, sec * .5), db)
    for at in (.02, .13, .30, .42): t.put(at, hit(COUPLING, force(.9), .10, .8, .6), -14 + dice(-2, 2))
    return room(lp(t.x, 5000, 2), "street", -17)

@sound("honk_tug")
def honk_tug():
    """Small boat, big opinion."""
    sec = .48; t = Tape(); P = [(300, 150, 0), (620, 190, -9), (1480, 370, -8)]
    t.put(0, toot("F3", sec, 14, P, .045, .17, .05, .04, .002, .14, .08), 0); t.put(0, toot("C4", sec, 10, P, .052, .17, .05, .04, .002, .14, .08), -4.5); t.put(0, noise(sec, 200, 2500, -4) * bump(sec, .03, .14, .25), -11)
    return room(sat(t.x, 1.4, .1), "street", -13)

@sound("honk_swan")
def honk_swan():
    """Offended. Will be writing a letter."""
    t = Tape()
    for at, sec, b, c, db in ((0, .355, "F5", "A4", 0), (.510, .22, "D5", "G4", -5)):
        f = glide(sec, (0, 300), (sec * .26, 315), (sec * .26 + .05, b), (sec * .72, hz(b) * .99), (sec, hz(c) * .97)); m = curve(sec, (0, 905), (sec * .3, 1256), (sec, 1005))
        x = voice(f, sec, [(m, 387, 0), (m * 1.85, 495, -6), (3440, 500, -5.5)], open_=.59, jitter=.005, shimmer=.055, breath=.185, double=.46); t.put(at, x * bump(sec, .012, sec * .55, sec * .36), db)
    return room(lp(sat(t.x, 1.17, .1), 5600, 2), "street", -17)

@sound("honk_barge")
def honk_barge():
    """Long, low and not in a hurry."""
    sec = 1.08; t = Tape(); P = [(265, 130, 0), (440, 165, -4), (960, 320, -8)]
    for p, g in ((hz("F2"), 0), (hz("C3"), -7)): t.put(0, toot(p, sec, 68, P, .060, .18, .10, .015, .008, .13, .15), g)
    t.put(0, noise(sec, 200, 2500, -4) * bump(sec, .05, .35, .55), -11)
    return room(lp(sat(t.x, 3.2, .1), 4000), "street", -10)

@sound("honk_prop")
def honk_prop():
    """Brrrr, p- rrrr... put. Put."""
    sec = .80; t = Tape(); fire = pulses(curve(sec, (0, 35), (.24, 30), (.31, 23), (.40, 29), (sec, 11)), sec, .06, .13, .11) * curve(sec, (0, .6), (.08, 1), (.5, .85), (sec, .5)); fire[n_(.27):n_(.335)] *= .12      # it misses a beat
    fire = np.pad(fire, (0, n_(.22))); fire[n_(.93)] = .55; sec = len(fire) / SR; P = [(hz("F2") * 1.5, 110, 0), (hz("C4"), 220, -3), (hz("C5"), 440, -8)]
    t.put(0, formants(after(fire, 2.8, .005), P, .1), 0); t.put(0, formants(after(fire, 1.2, .0071) * noise(sec, 200, 2600, -3), P, .5), 1.7); t.put(0, hit(LID, signal.fftconvolve(fire, force(.7))[:len(fire)], sec, 1.1), -18)
    return room(t.x, "street", -15.5)

@sound("honk_jet")
def honk_jet():
    """Bing, bong. This is your captain. I'm also stuck."""
    t = Tape(); bar = [(1, 1, 1), (3.01, .64, .70), (5.5, .54, .05), (10.4, .27, .02)]
    for at, p, db in ((0, "C5", -1), (.27, "A4", 0)): t.put(at, ring(force(.4), scaled(hz(p), bar, 1.45), 1.1, beat=.4), db); t.put(at, hit(HOUSING, force(.8), .04, 1.5), db - 12)
    return within(room(cone(t.x, 330, 6200, 1.4, .8), "hall", -9.5), 1.1, .5)

@sound("honk_blimp")
def honk_blimp():
    """A very slow leak."""
    sec = 1.0; t = Tape(); f = glide(sec, (0, 400), (.07, "C5"), (.26, "A4"), (.42, 480), (.70, "F4"), (1.0, 190)) * (1 + .03 * wander(sec, 13)); flap = curve(sec, (0, 52), (.5, 36), (1.0, 13))
    lips = np.clip(1 + 1.1 * np.sin(phase(flap, sec)) * curve(sec, (0, .25), (.45, .7), (1.0, 1)), 0, 2); e = curve(sec, (0, 0), (.04, 1), (.6, .75), (.93, .3), (1.0, 0))
    t.put(0, formants(reed(f, sec, 6, .02, .25) * lips * e, [(600, 320, 0), (1350, 520, -4), (2500, 900, -15)], .2), 0); t.put(0, noise(sec, 500, 5500, -3.5) * lips * e, -5)
    return room(lp(t.x, 5500, 2), "street", -20)

@sound("honk_rocket")
def honk_rocket():
    """Fizz... pop."""
    sec = .40; t = Tape(); e = curve(sec, (0, .25), (.1, .6), (.36, 1), (.40, .3))
    t.put(0, lp(crinkle(sec, curve(sec, (0, 500), (.4, 1700)), 600, 6500, .7, 1.8, .35, -4), 4200, 1) * e, -8); t.put(0, noise(sec, 350, 1500, -3) * e, -14)
    t.put(.405, bubble(330, 2.1, .085, attack=.0010, bend=.35), 0); t.put(.405, noise(.03, 400, 5000, -3) * fall(.03, .025, .0004), -6); t.put(.405, drop(260, 130, .01, .07), -6)
    for k in range(5): t.put(.45 + dice(0, .16), hit(HUB, force(.3), .02, dice(.6, 1)), -17 - 1.5 * k)
    return room(t.x, "street", -17)

@sound("honk_ufo")
def honk_ufo():
    """Wubba boop."""
    sec = .60; t = Tape(); f = glide(sec, (0, "F4"), (.09, "C5"), (.36, "C5"), (.45, "F5"), (.60, "F5")) * (1 + .085 * np.sin(phase(8.5, sec)) * curve(sec, (0, 1), (.34, 1), (.44, .1), (.6, 0)))
    ph = phase(f, sec); x = np.sin(ph + .9 * np.sin(ph * .5 + 1) * curve(sec, (0, 1), (.36, .8), (.5, .2)) + .45 * np.sin(2 * ph)) + .5 * np.sin(ph * 1.004 + .8 * np.sin(ph * 1.004))
    x = sweep(x, curve(sec, (0, 900), (.06, 2000), (.12, 900), (.18, 2000), (.24, 900), (.30, 2000), (.37, 1000), (.46, 2600), (.6, 900)), 1.8) * curve(sec, (0, 0), (.02, 1), (.33, .8), (.39, .35), (.43, 1), (.6, 0))
    t.put(0, x, 0); t.put(0, noise(sec, 900, 5000, -3) * np.abs(x), -23)
    return within(room(t.x, "hall", -18), .95, .4)

@sound("honk_buggy")
def honk_buggy():
    """Krrt. Over."""
    t = Tape(); t.put(0, crinkle(.085, 2600, 500, 5000, .5, 2, .5) * bump(.085, .004, .05, .03), -7)
    for at, a, b, sec in ((.085, "C6", "F6", .085), (.205, "A5", "C6", .12)):
        f = glide(sec, (0, a), (sec * .45, b), (sec, b)); t.put(at, (reed(f, sec, 2.2, .004, .06) + .3 * pipe(f, sec, 1, .3)) * bump(sec, .008, sec * .55, sec * .35), -1)
    t.put(.33, crinkle(.10, curve(.10, (0, 2600), (.1, 900)), 500, 5000, .5, 2, .5) * bump(.10, .006, .02, .07), -8)
    return room(cone(t.x, 420, 3600, 2.2, 1.0), "box", -14)


# ================================================================ lids, cargo and lettuce

TOY = panel("soft toy", 230, 4200, 6, 24, -4.5)
CORK = panel("cork", 420, 5200, 4.5, 20, -3.5)
CARD = panel("cardboard", 150, 4200, 5, 28, -3.6)
DESK = panel("desk", 130, 4200, 16, 30, -4.2)

def puff(sec, f0, f1, soft=.006):
    """A breath of air out of a small opening."""
    return sweep(noise(sec, 200, 10000, -3), glide(sec, (0, f0), (sec, f1)), .9, "bp") * fall(sec, sec * 1.05, soft)

@sound(*family("pop", 3))
def pop(i):
    """The catch lets go like a cork, the lid flies up on its spring, and the air leaves with it."""
    f = hz(("F4", "A4", "C5")[i]); t = Tape(); sec = .30; u = tt(sec); size = (1, 1.07, 1.15)[i]; shiver = phase(27 * np.exp(-u / .25), sec); w = f * (1 + .05 * np.sin(shiver))
    t.put(0, hit(LID, force(.5), .07, size), -12); t.put(.002, hit(CORK, force(.5), .05, size * 1.05), -4)
    t.put(.002, bubble(f * .72, 2.1, .050, attack=.0010, bend=.36), 0); t.put(.002, drop(f * .9, f * .5, .012, .050), -8); t.put(.014, puff(.16, 1900, 500, .010), -10)
    t.put(.012, sum(g * np.sin(phase(w * r, sec)) for r, g in ((1, 1), (2.76, .5), (5.4, .25))) * (1 + .6 * np.sin(shiver + 1)) * fall(sec, .22, .004), -8)      # a flat spring let go: it shivers, slower and slower
    return room(sat(lp(t.x, 7000, 1), 2.0), "street", -22)

def thud(f, sec=.13, size=1.0):
    t = Tape(); t.put(0, drop(f * 1.75, f, .013, sec, rise=.0018, over=((1.6, .36, .5), (2.4, .18, .4))), 0)
    t.put(0, hit(TOY, force(1.5), .09, size), 0); t.put(0, noise(.035, 250, 3600, -5) * fall(.035, .04, .0008), -12)
    return t.x

@sound(*family("land", 3))
def land(i):
    """Something soft from somebody's boot meets the road, twice."""
    f = hz(("D3", "F3", "A3")[i]); t = Tape(); gap = (.100, .088, .078)[i]
    t.put(0, thud(f, .13, (1, 1.12, 1.28)[i]), 0); t.put(gap, thud(f * 1.06, .09, (1.05, 1.2, 1.35)[i]), -8.5); t.put(gap * 1.62, thud(f * 1.1, .06, 1.3), -16)
    return room(t.x, "street", -22)

@sound("land_shiny")
def land_shiny():
    """The same thud, but the thing is worth something."""
    t = Tape(); t.put(0, land(1), -2)
    for k, p in enumerate(("F5", "A5", "C6", "F6")): t.put(.030 + .042 * k, struck(p, GLOCK, .75 - .08 * k, .8, .6, 3), -6 - (0, .5, 1, 2)[k])
    t.put(.16, struck("C7", GLASS, .5, .5, .5, 6) * (1 + .5 * np.sin(phase(11, .5))), -19)
    return within(room(t.x, "shop", -16), .66, .5)

BAR = panel("rosewood", 400, 4200, 8, 24, -2.6)
SCALE = ("F4", "G4", "A4", "C5", "D5", "F5", "G5", "A5")

@sound(*family("pick", 8))
def pick(i):
    """A marimba bar with a bubble inside. The short string and the thumb behind it keep it from being a beep."""
    f = hz(SCALE[i]); t = Tape(); sec = .150; u = tt(sec); ph = phase(f * (1 - .28 * np.exp(-u / .0090)), sec); die = lambda t60: 10 ** (-3 * u / t60)
    t.put(0, (np.sin(ph) * (.75 * die(.105) + .25 * die(.20)) + .11 * np.sin(2 * ph) * die(.07) + .03 * np.sin(3 * ph) * die(.05)) * (1 - np.exp(-u / .0020)), -3)
    t.put(.0012, ring(force(.7), [(f * 3.93, .055, 1), (f * 9.24, .018, .25)], .07), -9 - i * .5); t.put(0, hit(BAR, force(1.1), .05, 1 + .06 * i), -6)
    t.put((.0020 + .36 / f) % (1 / f), pluck(f, .17, .12, .40, ms=1.0), 3)                                # in step with the bar: otherwise some notes cancel themselves
    t.put(.003, drop(230, 170, .008, .05, over=()), -5)
    return room(sat(t.x, 1.5), "box", -14)

def crunch(sec, top, jaw):
    """Teeth through something fresh: countless small cracks, each with a pitch of its own."""
    t = Tape(); r = curve(sec, (0, 715), (sec * .28, 1820), (sec, 120))
    t.put(0, lp(debris(sec, r, 1000, top, .0069, 22, 2.0, .22), top), 0); t.put(0, lp(crinkle(sec, r, 1000, 8000, .86, 2.0, .05, -1.8), top), -13); t.put(0, drop(jaw * 1.4, jaw, .012, .07), -14)
    return t.x

@sound("munch")
def munch():
    """Otto eats a leaf. Politely."""
    t = Tape(); t.put(0, crunch(.150, 6800, 190), 0); t.put(.205, crunch(.135, 5200, 165), -3); t.put(.395, crunch(.115, 3600, 150), -7)
    return room(formants(sat(t.x, 4.0), [(690, 550, 0), (1780, 1245, -6)], .52), "box", -17)


def leaves(sec, r0, r1, lo=1100, hi=5600, heavy=2.4):
    """A handful of lettuce."""
    r = curve(sec, (0, r0), (sec * .2, r1), (sec * .55, r1 * .35), (sec, 40)); t = Tape(); t.put(0, debris(sec, r, lo, hi, .0055, 18, heavy, .25), 0); t.put(0, crinkle(sec, r, lo * .8, 7500, .8, 2.0, .08, -3), -4)
    return lp(t.x, 6500, 1)

@sound("cash")
def cash():
    """A bundle of lettuce lands in the till."""
    t = Tape(); t.put(0, lp(leaves(.23, 300, 1500), 4600, 1), -5); t.put(.02, drop(230, 160, .012, .07), -10); t.put(.02, hit(CARD, force(1.4), .05, 1.4), -8)
    t.put(.045, struck("C6", GLOCK, .60, .6, .7, 3), -3); t.put(.045, struck("F5", VIBES, .5, .55, 1.4), -5); t.put(.085, struck("F6", GLOCK, .45, .5, .7, 4), -9)
    return within(room(t.x, "shop", -17), .5, .5)


# ================================================================ the shop

def stamp(tune=1.0):
    """Handle, spring, rubber, ink, paper, desk."""
    t = Tape(); t.put(0, hit(DESK, force(.7), .05, 2.1 * tune), -13)
    t.put(.026, drop(176 * tune, 104 * tune, .014, .12, rise=.0025), -1); t.put(.026, hit(DESK, force(1.5), .14, tune * 1.1), 0); t.put(.026, noise(.03, 250, 2600, -5) * fall(.03, .035, .001), -9)
    return t.x

@sound(*family("buy", 3))
def buy(i):
    """Approved. The chord climbs with the bill."""
    t = Tape(); t.put(0, stamp((1, 1.05, 1.1)[i]), -1)
    for k, p in enumerate((("F4", "A4", "C5"), ("A4", "C5", "F5"), ("C5", "F5", "A5"))[i]):
        t.put(.034 + .011 * k, keys(p, .80, 1.0, .75, .05), -6 - (2 - k) * 1.2); t.put(.034 + .011 * k, struck(p, MARIMBA, .30, .32, 1.0), -7 - (2 - k))
    t.put(.034, keys("F3", .7, .8, .5, 0), -12)
    return within(room(t.x, "shop", -17), .78, .5)

LOG = panel("log drum", 400, 3800, 18, 16, -5)

@sound("nope")
def nope():
    """A kind, wooden uh-uh."""
    t = Tape()
    for at, p, sec, db in ((0, "A3", .115, -1), (.150, "F3", .17, 0)):
        f = hz(p); t.put(at, ring(force(2.2), [(f, sec * 1.3, 1), (f * 2.76, sec * .4, .25)], sec * 1.3), db); t.put(at, hit(LOG, force(1.2), .07, f / 220), db - 6)
        t.put(at, voice(glide(sec, (0, f * 1.06), (sec * .3, f), (sec, f * .93)), sec, [(560, 130, 0), (1080, 180, -7), (2400, 300, -22)], open_=.7, breath=.06) * bump(sec, .012, sec * .35, sec * .55), db - 5)
    return room(t.x, "box", -16)

def rub(sec, f0, f1, rate=1900):
    """Two sheets of card sliding past each other."""
    return sweep(crinkle(sec, rate, 250, 8000, 1.4, 2.4, .5, -3), glide(sec, (0, f0), (sec, f1)), .8, "bp")

@sound("open_panel")
def open_panel():
    """A cardboard sign swings out."""
    t = Tape(); t.put(0, rub(.17, 480, 1800) * curve(.17, (0, .3), (.09, 1), (.17, .1)), -5); t.put(0, hit(CARD, force(1.6), .05, 1.5), -9)
    t.put(.125, hit(CARD, force(1.8), .10, 1.2), 0); t.put(.125, drop(190, 135, .014, .09), -5); t.put(.13, puff(.12, 900, 350), -13)
    return room(t.x, "shop", -20)

@sound("close_panel")
def close_panel():
    """And back against the wall."""
    t = Tape(); t.put(0, rub(.14, 1600, 420) * curve(.14, (0, .3), (.05, 1), (.14, .2)), -6); t.put(.095, hit(CARD, force(2.2), .12, .9), 0); t.put(.095, drop(150, 98, .016, .12), -3); t.put(.10, puff(.10, 600, 260), -14)
    return room(t.x, "shop", -20)

NAIL = panel("fingernail on card", 750, 6500, 5, 28, -5.6)

@sound("tab")
def tab():
    """A fingernail on card."""
    t = Tape(); t.put(0, hit(NAIL, force(1.1), .05), 0); t.put(0, drop(220, 155, .006, .030, rise=.0015, over=()), -9); t.put(0, noise(.006, 500, 6000, -3) * fall(.006, .008, .0003), -15)
    return room(lp(t.x, 5000, 1), "shop", -20)

@sound("hover")
def hover():
    """A breath."""
    t = Tape(); t.put(0, lp(hit(CARD, force(1.0), .03, 3.2), 3500), 0); t.put(0, struck("C6", MARIMBA, .03, .03, 1.2), -9)
    return t.x


# ================================================================ good news

MANHOLE = panel("manhole cover", 330, 6800, 42, 30, -2.6)
STONE = panel("paving stone", 420, 5200, 14, 22, -4)

def hammer_hit():
    """One stroke of a very small jackhammer."""
    t = Tape(); t.put(0, drop(150, 92, .009, .06, rise=.001), 0); t.put(0, hit(STONE, force(.6), .045, dice.near(1, .05), .5), -1); t.put(.012, noise(.045, 500, 4600, -3) * bump(.045, .006, .008, .03), -13)
    return t.x

def rubble(t, at, span, n, db):
    """Stones that were a road a moment ago."""
    for k in range(n):
        s = dice.log(.75, 2.4); w = at + span * dice() ** 1.4; t.put(w, hit(STONE, force(dice(.4, .9)), .05, s, .8), db + dice(-9, 0) - 3 * np.log2(s), dice(-.5, .5))
        if dice() < .5: t.put(w + dice(.03, .06), hit(STONE, force(.4), .04, s * 1.15, .8), db - 9 + dice(-6, 0))

def rip(sec, r0=157, r1=880, top=6000):
    """Tape or perforated paper letting go, tooth by tooth."""
    e = after(pulses(glide(sec, (0, r0), (sec, r1)), sec, .77, .88), .3, .0008); x = (e / e.max() * 4.4 + .10) * noise(sec, 250, top, -2.2)
    return x / level(x) + amp(-14) * norm(crinkle(sec, 1950, 250, top, .85, 2, .1, -2))

def trumpet(p, sec, power):
    """A small brass instrument in the hands of a mole."""
    return lp(formants(brass(hz(p) * dice.near(1, .0015), sec, power, 2.1, .008, .07, .08), [(1350, 1150, 0), (2700, 2200, -13)], .14), 3600)

@sound("build")
def build():
    """A crew of moles opens a road: hammer, rubble, barrier tape, and a fanfare nobody asked for."""
    t = Tape(wide=True); beat = 60 / 104; s = beat / 4
    for k in range(12):
        if k % 6 < 4: t.put(k * s / 2 + dice(0, .003), hammer_hit(), 3 + (1.2 if k in (0, 6) else 0) + dice(-.8, .8), dice(-.15, .15))
    rubble(t, 5.2 * s, .55, 26, -3); t.put(5.1 * s, puff(.45, 900, 260, .03), -12)
    t.put(8.0 * s, rip(.24) * curve(.24, (0, .4), (.15, 1), (.24, .7)), -6, .25); t.put(8.0 * s + .24, hit(CARD, force(.5), .05, 1.8), -12, .25)
    go = 10 * s; d = beat / 6
    for k, chord in enumerate((("F4", "C4"), ("A4", "F4"), ("C5", "A4"), ("F5", "C5", "A4"))):
        sec = .82 if k == 3 else d * .92; power = curve(sec, (0, 0), (.012, 1), (.12, .70), (.54, .80), (sec, 0)) if k == 3 else curve(sec, (0, 0), (.010, 1), (sec * .7, .7), (sec, 0))
        for j, p in enumerate(chord): t.put(go + k * d, trumpet(p, sec, power), (0, -5, -6)[j], (0, -.5, .5)[j])
    for at, p, sec, db in ((0, "C3", .27, -9), (3 * d, "F3", .74, -6)): t.put(go + at, brass(hz(p), sec, curve(sec, (0, 0), (.025, 1), (sec * .55, .7), (sec, 0)), 1.1), db, -.2)      # the tuba is also a mole
    t.put(go + 3 * d, struck("F6", GLOCK, .9, .9, .4, 5), -12, .3); t.put(go + 3 * d, noise(.10, 900, 5500, -3) * fall(.10, .12, .001), -14)
    return room(t.x, "street", -14, True)

def gliss(t, at, notes, gap, db, rise=.5, spread=.6, sec=1.0):
    """A thumb across the harp."""
    n = len(notes)
    for k, p in enumerate(notes): t.put(at + gap * k + dice(0, .003), pluck(p, sec, 1.1, .24, .30, .55, grit=.10), db + rise * (k - n + 1), spread * (2 * k / max(n - 1, 1) - 1))

@sound("found")
def found():
    """First of its kind: the tag flutters, the stamp lands, the light catches it."""
    t = Tape(wide=True); sec = .27; flap = .5 + .5 * np.sin(phase(curve(sec, (0, 17), (sec, 31)), sec) - 1.4); t.put(0, crinkle(sec, 1500, 500, 5500, 1.6, 2.2, .6, -4) * flap ** 1.6 * curve(sec, (0, .6), (.08, 1), (sec, .35)), -12, -.2)
    t.put(.25, stamp(), 0); gliss(t, .385, ("F5", "A5", "C6", "D6", "F6", "A6"), .070, -5, .35)
    for k, p in enumerate(("F5", "A5", "C6", "D6", "F6", "A6")): t.put(.385 + .070 * k, struck(p, GLOCK, .80, .85, .5, 3), -8 - .4 * k, (.5, -.4, .2, -.5, .4, 0)[k])
    for k, p in enumerate(("F4", "A4", "C5")): t.put(.735 + .012 * k, pluck(p, 1.0, 1.4, .34, .32, .9), -7, (-.3, .3, 0)[k])
    for side in (-.8, .8): t.put(.36, breath(1.1, (("F4", -4), ("C5", -3), ("A5", -7), ("F5", -6)), 2) * bump(1.1, .35, .15, .6), -17, side)
    return room(t.x, "shop", -13, True)

@sound("claim")
def claim():
    """Returned to its rightful snail."""
    t = Tape(wide=True); t.put(0, stamp(.94), 0)
    for k, (p, side) in enumerate((("F4", -.3), ("C5", .3), ("A5", -.1))): at = .085 + .030 * k; t.put(at, struck(p, VIBES, 1.1, 1.15, .9, 1.2) * (1 + .12 * np.sin(phase(5.4, 1.15))), -3 - k * .5, side); t.put(at, pluck(p, 1.0, 1.2, .34, .30, .9), -7, -side)
    t.put(.27, struck("C6", GLOCK, .8, .9, .6, 3), -8, .2); t.put(.27, struck("F5", VIBES, .9, .9, 1.1, 1), -7, -.2)
    return room(t.x, "shop", -14, True)

@sound("patience")
def patience():
    """A little more sand in the hourglass, and it glows."""
    sec = 1.35; t = Tape(wide=True); flow = curve(sec, (0, .5), (.12, 1), (.75, .7), (1.15, .18), (1.35, .02))
    for side in (-.5, .5): t.put(0, lp(debris(sec, 900 * flow, 2300, 8200, .0035, 16, 2.4, .15) + .35 * noise(sec, 1800, 7000, -3) * flow, 7000, 1), -13, side)
    t.put(0, ring(after(pulses(170 * flow + 5, sec, .9, .5), .3, .0005) * flow, [(1760, .10, 1), (2794, .07, .5), (4100, .04, .25)], sec), -19)     # the glass answers
    for p, g, at in (("F4", 0, 0), ("C5", -3, .06), ("A4", -4, .12), ("F5", -8, .2)): t.put(at, glow(p, sec, bump(sec, .42, .15, .78), (1, .34, .12, .05)), -5 + g)
    for side in (-.8, .8): t.put(0, breath(sec, (("F4", 0), ("A4", -3), ("C5", -2), ("F5", -5), ("A5", -9)), 2.5) * bump(sec, .40, .20, .75), -7, side)
    t.put(.34, struck("A5", GLASS, .9, .95, 1.6, 2), -9, .3); t.put(.50, struck("C6", GLASS, .9, .9, 1.6, 2), -12, -.3)
    return room(t.x, "shop", -15, True)

def lips(f, sec, power, air=.16):
    """Whistling through pursed lips."""
    return pipe(f * (1 + .007 * np.sin(phase(5.6, sec)) * curve(sec, (0, 0), (.1, .3), (.2, 1))), sec, power, air, (1, .07, .02), .004)

@sound("citation")
def citation():
    """The ticket comes off the pad. The officer is pleased with it."""
    t = Tape(); t.put(0, rip(.26) * curve(.26, (0, .35), (.18, 1), (.26, .7)), -5); t.put(.26, hit(CARD, force(.5), .04, 2.0), -9); t.put(.27, rub(.09, 1500, 700) * fall(.09, .09), -15)
    for at, sec, pts, db in ((.40, .15, ((0, 800), (.045, 1046.5), (.11, 1060), (.15, 1010)), -1), (.58, .34, ((0, 1150), (.05, 1046.5), (.13, "A5"), (.26, 878), (.34, 800)), 0)):
        t.put(at, lips(glide(sec, *pts), sec, bump(sec, .028, sec * .5, sec * .4)), db)
    return room(t.x, "street", -14)


# ================================================================ street life

@sound("splat")
def splat():
    """Wet paint was an understatement."""
    t = Tape(); sec = .38; e = curve(sec, (0, 0), (.004, 1), (.03, .64), (.10, .32), (sec, 0)); w = noise(sec, 150, 8000, -3) * np.clip(1 + 1.1 * wander(sec, 55), 0, 3)
    t.put(0, (sweep(w, glide(sec, (0, 2900), (.04, 640), (.13, 1420), (sec, 330)), 4.2, "bp") + .15 * sweep(w, glide(sec, (0, 900), (.06, 380), (sec, 260)), 2.0, "bp")) * e, 0)
    t.put(0, drop(240, 112, .016, .09), -8); t.put(0, noise(.012, 300, 4500, -3) * fall(.012, .012, .0005), -9); droplets(t, .04, .30, 17, 560, 2100, -4)
    return within(room(lp(t.x, 4000, 1), "street", -15), .48)

@sound("tail")
def tail():
    """One more behind. It says sorry."""
    t = Tape(); t.put(0, thud(hz("F3") * .85, .10, 1.15), -1); t.put(.004, hit(LID, force(1.2), .08, .8), -9)
    t.put(.105, toot("F5", .070, 14, [(1180, 400, 0), (1830, 500, -8)], .005, .03, .08, .05, .002, .2, .1), -4)
    return room(lp(t.x, 5000, 2), "street", -18)

@sound("bender")
def bender():
    """Tin meets tin, gently."""
    t = Tape(); t.put(0, hit(LID, force(.9), .16, .9), 0); t.put(0, drop(230, 150, .010, .08), -3); t.put(.028, hit(LID, force(.6), .12, 1.22), -5); t.put(.075, hit(LID, force(.5), .09, 1.5), -11); t.put(.112, hit(LID, force(.4), .07, 1.62), -16)
    return room(t.x, "street", -19)

def gulp(sec, f0, f1, q=5.0):
    """Air and water pushed through a throat."""
    f = glide(sec, (0, f0), (sec, f1)); ph = phase(f, sec)
    return np.sin(ph) + .28 * np.sin(2 * ph + .5) + .08 * np.sin(3 * ph) + .16 * sweep(noise(sec, 100, 5000, -3), f * 2, q, "bp")

@sound("sink_open")
def sink_open():
    """The road swallows."""
    t = Tape(); t.put(0, rub(.10, 700, 300, 1200) * fall(.10, .12, .004), -13); t.put(0, hit(STONE, force(1.4), .08, .7), -10)
    t.put(.06, gulp(.15, 470, 165) * bump(.15, .012, .05, .088), 0); t.put(.20, gulp(.085, 150, 260) * bump(.085, .006, .02, .058), -1); t.put(.20, drop(150, 78, .025, .22), -4)
    for k in range(5): t.put(.27 + .045 * k + dice(0, .015), bubble(dice(190, 420), 1.5, .07), -9 - 2 * k)
    return room(t.x, "shell", -10)

@sound("sink_out")
def sink_out():
    """The road thinks again."""
    t = Tape(); t.put(0, gulp(.10, 260, 150) * bump(.10, .010, .03, .06), -5); t.put(.085, gulp(.20, 140, 560) * curve(.20, (0, 0), (.05, .5), (.17, 1), (.20, 0)), 0)
    t.put(.285, bubble(hz("F4") * .8, 2.1, .10, attack=.0010, bend=.36), 2); t.put(.285, noise(.02, 400, 6000, -3) * fall(.02, .02, .0004), -6); t.put(.285, drop(240, 120, .012, .10), -5); t.put(.295, puff(.16, 1700, 420), -14)
    droplets(t, .33, .14, 5, 420, 1200, -14)
    return room(t.x, "street", -17)

WRENCH = [(1318, .16, 1), (2113, .13, .6), (3390, .09, .35), (4720, .06, .15), (6100, .04, .08)]

@sound("mole")
def mole():
    """Iron slides over stone; somebody below has a wrench and a plan."""
    sec = .34; t = Tape(); grind = pulses(curve(sec, (0, 60), (.15, 130), (.34, 70)), sec, .8, .6) + .05 * noise(sec, 300, 5000, -3); e = curve(sec, (0, .15), (.10, 1), (.26, .7), (.34, .1))
    t.put(0, hit(MANHOLE, signal.fftconvolve(grind, force(.7))[:len(grind)], sec, .4) * e, -5); t.put(0, rub(sec, 520, 900, 900) * e, -10)
    t.put(.335, hit(MANHOLE, force(1.0), .26, .92), 0); t.put(.335, drop(150, 95, .012, .10), -4); t.put(.372, hit(MANHOLE, force(.7), .18, 1.0), -7)
    for at, db in ((.56, -6), (.665, -4), (.77, -8)): t.put(at, ring(force(.35), [(f * dice.near(1, .004), a, g) for f, a, g in WRENCH], .2), db); t.put(at, hit(STONE, force(.8), .04, 1.5), db - 7)
    return room(lp(t.x, 6500, 1), "street", -16)

@sound("sweep")
def sweep_():
    """One short stroke of a brush."""
    sec = .27; t = Tape(); e = curve(sec, (0, 0), (.08, 1), (.27, 0)); f = glide(sec, (0, 650), (.09, 1300), (.27, 720))
    t.put(0, sweep(crinkle(sec, 1700, 250, 8000, 2.2, 2.8, 1.2, -4), f, 1.1, "bp") * e, 0); t.put(0, debris(sec, 300 * e + 1, 700, 2600, .008, 12, 2.2, .3), -13)
    return room(lp(t.x, 4500, 1), "street", -20)

def coo(note, purr, wet, parts):
    """A pigeon: a nearly closed beak, a full chest, and a purr about twenty times a second."""
    t = Tape(); at = 0; f0 = hz(note)
    for sec, ratio, db, r in parts:
        f = glide(sec, (0, f0 * ratio * .9), (sec * .35, f0 * ratio), (sec, f0 * ratio * .72)); e = bump(sec, sec * .25, sec * .25, sec * .5) * (1 - r * (.5 + .5 * np.sin(phase(purr, sec))))
        t.put(at, voice(f, sec, [(f * 1.02, 120, 0), (f * 2, 240, -13), (f * 3, 400, -22)], open_=.85, jitter=.013, shimmer=.05, breath=.38) * e, db); at += sec + .115
    return room(t.x, "street", wet)

@sound("coo_1")
def coo_1(): return coo("G4", 18.7, -15, ((.40, .92, -4, .79), (.38, 1, 0, .63), (.17, .79, -4, .47)))

@sound("coo_2")
def coo_2(): return coo("F4", 23.2, -13, ((.36, .91, -3, .70), (.36, 1, 0, .56)))

@sound("peck")
def peck():
    """Beak on plastic."""
    t = Tape(); t.put(0, hit(DOME, force(.35), .045, 1.15, .5), 0); t.put(0, hit(HOUSING, force(.9), .05, 1.7, .5), -5); t.put(0, drop(420, 330, .005, .03, over=()), -10)
    return t.x

@sound("wave_up")
def wave_up():
    """All the lights ahead turn green."""
    t = Tape(); sec = .48; t.put(0, sweep(noise(sec, 200, 8000, -4), glide(sec, (0, 400), (.34, 1900), (.48, 2300)), 1.5, "bp") * curve(sec, (0, .15), (.30, 1), (.48, 0)), -10)
    for k, p in enumerate(("C4", "F4", "G4", "C5", "D5")): at = .02 + .05 * k; t.put(at, pluck(p, .9, 1.1, .30, .30, .8), -3 + .8 * k); t.put(at, struck(p, MARIMBA, .30, .30, 1.2), -6 + .8 * k)
    t.put(.30, keys("F4", .9, 1.2, .6, .03), -8); t.put(.30, pluck("F5", .9, 1.0, .30, .30, .7), -2); t.put(.30, struck("F5", VIBES, .70, .75, 1.2, 1), -7)
    return within(room(t.x, "shop", -15), .92, .5)

@sound("wave_lost")
def wave_lost():
    """Oh well."""
    sec = .62; t = Tape(); f = glide(sec, (0, 420), (.07, "A4"), (.26, "G4"), (.48, "D4"), (.62, 270)) * (1 + .010 * np.sin(phase(4.8, sec)) * curve(sec, (0, 0), (.3, 1))); e = bump(sec, .05, .16, .41)
    t.put(0, pipe(f, sec, e, .30, (1, .20, .09, .03)), 0); t.put(0, voice(f, sec, [(680, 160, 0), (1120, 200, -5), (2500, 400, -20)], open_=.8, breath=.35) * e, -4); t.put(0, puff(sec, 1500, 500, .05), -14)
    return room(t.x, "shop", -14)


# ================================================================ the ice cream truck and the flower cart

SOUR = {"F5": -9, "C5": 12, "D5": -15, "A5": 17, "G5": -6, "F4": 8, "C4": -11, "A4": 10}       # cents: every bell is wrong in its own way
SUGAR = [(1, 1, 1), (2.32, .6, .3), (4.25, .35, .12)]
TRUCK = [(1, 1, 1), (2.353, .325, .62), (5.92, .53, .68), (11.5, .27, .34), (14.7, .10, .29)]

def truck_bell(p, t60):
    f = hz(p) * 2 ** (SOUR[p] / 1200); return ring(force(.30), scaled(f, TRUCK, t60), min(t60, 1.6), beat=8)

@sound("icecream")
def icecream():
    """Eight notes on bells that have seen every street in town, through a horn on the roof. Two bars at 104 BPM."""
    t = Tape(); e = 60 / 104 / 2; at = 0
    for p, long in (("F5", 2), ("C5", 1), ("D5", 2), ("A5", 1), ("G5", 1), ("A5", 1), ("D5", 1), ("F5", 3)):
        t.put(at * e + dice(0, .006), truck_bell(p, 2.0), dice(-.8, .5)); t.put(at * e, hit(LID, force(.3), .03, 1.9), -30); at += long
    for at, p in ((0, "F4"), (3, "F4"), (6, "C4"), (9, "F4")): t.put(at * e, truck_bell(p, 1.6), -17)
    x = warp(t.x, 1 + .0015 * np.sin(phase(.9, len(t.x) / SR)) + .0006 * np.sin(phase(6.3, len(t.x) / SR)))                # a tired motor
    return within(room(cone(x, 580, 5450, 1.9, 1.75), "street", -7), 4.0, .14)

@sound("icecream_catch")
def icecream_catch():
    """Scoop, plop, sparkle."""
    t = Tape(); sec = .20; t.put(0, sweep(noise(sec, 200, 5500, -4) * (1 + .6 * np.clip(wander(sec, 55), -1, 1)), glide(sec, (0, 420), (.15, 1400), (.2, 1700)), 1.8, "bp") * curve(sec, (0, .3), (.12, 1), (.2, 0)), -6)
    t.put(.22, bubble(250, 2.1, .13, attack=.0012, bend=.4), 0); t.put(.22, drop(230, 130.8, .014, .12), -4); t.put(.22, noise(.04, 300, 2600, -5) * fall(.04, .04, .001), -10)
    gliss(t, .30, ("F4", "A4", "C5", "D5", "F5", "G5", "A5", "C6", "D6", "F6"), .026, -4, .3, 0)
    for k in range(18): t.put(.38 + .5 * dice() ** 1.3, ring(force(.2), scaled(hz(dice.pick(("F6", "G6", "A6", "C7", "D7", "F7", "G7", "A7"))) * dice.near(1, .006), SUGAR, .35), .3), -16 - dice(0, 9))      # sugar
    return within(room(t.x, "shop", -14), 1.0, .5)

@sound(*family("petal", 7))
def petal(i):
    """Loves me. Loves me not."""
    p = ("F4", "G4", "A4", "C5", "D5", "F5", "G5")[i]; t = Tape()
    t.put(0, pluck(p, 1.1, 1.25 - .06 * i, .30, .34, .8, grit=.12), 0); t.put(0, pluck(hz(p) * 1.0012, 1.1, 1.0, .42, .20, 1.2), -7)
    t.put(0, hit(CARD, force(.35), .03, 2.6), -19); t.put(.004, puff(.05, 2400, 1400, .003), -25)
    return within(room(t.x, "shop", -15), .95, .6)

@sound("loves")
def loves():
    """She loves him."""
    t = Tape()
    for k, (p, db) in enumerate((("F3", -3), ("C4", -3), ("A4", -2), ("C5", -2), ("F5", 0))): t.put(.020 * k if k < 3 else .13 + .13 * (k - 3), pluck(p, 1.4, 1.6, .28, .32, .8), db)
    for at, p, db in ((.13, "C5", -5), (.26, "F5", -2), (.26, "A5", -4)): t.put(at, struck(p, VIBES, 1.1, 1.15, 1.0, 1) * (1 + .10 * np.sin(phase(5.2, 1.15))), db)
    for p, db in (("F3", -13), ("A4", -13), ("C5", -14)): t.put(.26, keys(p, 1.1, 1.5, .5, .02), db)
    return within(room(t.x, "shop", -14), 1.45, .5)

@sound("lovesnot")
def lovesnot():
    """She loves him... not today."""
    t = Tape()
    for at, sec, pts, wah, db in ((0, .24, ((0, 285), (.03, "D4"), (.24, "D4")), ((0, 420), (.09, 950), (.24, 480)), -1), (.27, .62, ((0, 255), (.03, "C4"), (.22, 258), (.62, 208)), ((0, 420), (.12, 900), (.30, 520), (.42, 760), (.62, 330)), 0)):
        f = glide(sec, *pts) * (1 + .012 * np.sin(phase(5.4, sec)) * curve(sec, (0, 0), (.25, 1))); x = brass(f, sec, bump(sec, .03, sec * .45, sec * .5) * .85, .8, 0, .04)
        t.put(at, sweep(x, curve(sec, *wah), 2.4, "bp") + .25 * lp(x, 700), db)
    t.put(.80, puff(.16, 1100, 420, .02), -19)
    return room(t.x, "shop", -15)

@sound("bloom")
def bloom():
    """Every petal at once."""
    t = Tape(wide=True); sec = 1.5; swell = curve(sec, (0, .06), (.35, .35), (.72, 1), (.95, .8), (1.5, 0))
    for p, g in (("F3", -3), ("C4", -2), ("F4", 0), ("A4", 0), ("C5", -2), ("G5", -8)): t.put(0, glow(p, sec, swell, (1, .42, .18, .08, .03)), -6 + g)
    for side in (-.8, .8): t.put(0, breath(sec, (("F4", 0), ("A4", 0), ("C5", -1), ("F5", -3), ("G5", -8), ("A5", -6), ("C6", -9)), 2.5) * swell, -3, side)
    gliss(t, .17, ("F4", "G4", "A4", "C5", "D5", "F5", "G5", "A5", "C6", "D6", "F6"), .048, -5, .7)
    for k, (p, side) in enumerate((("F6", .2), ("A6", -.4), ("C7", .5))): t.put(.71 + .060 * k, struck(p, GLOCK, 1.0, 1.0, .6, 4), -9 - 2 * k, side)
    t.put(0, sweep(noise(sec, 300, 8000, -4), glide(sec, (0, 700), (.72, 3000), (1.5, 1400)), .8, "bp") * swell ** 2, -20)
    return within(room(t.x, "hall", -15, True), 1.75, .4)


# ================================================================ phone and shell

BLOCK = panel("wooden box", 330, 5000, 28, 22, -2.5)

@sound("phone")
def phone():
    """Two knuckles on a small wooden box."""
    t = Tape()
    for at, p, db in ((0, "A4", -1.5), (.115, "C5", 0)): f = hz(p); t.put(at, ring(force(.7), [(f, .32, 1), (f * 2.69, .074, .68), (f * 9, .037, .34)], .3), db); t.put(at, hit(BLOCK, force(.85), .07, f / 480), db - 6.7)
    return room(t.x, "shop", -18)

KEY = panel("key", 1000, 3200, 7, 25, -1.5)

@sound("type")
def type_():
    """One key: the finger arrives, the key lands, the key comes back."""
    t = Tape(); t.put(0, hit(KEY, force(.18), .035, 1.4), -6.8); t.put(.007, hit(KEY, force(.27), .045, .9), 0); t.put(.058, hit(KEY, force(.18), .03, 1.55), -22)
    return room(t.x, "box", -11)

SHELL = panel("snail shell", 414, 5440, 12, 24, -2.6)

def rolling(sec, turns, size=1.0, rough=900, loop=False):
    """A hollow shell on paving: a dense stream of tiny knocks over a soft rumble, louder once per turn where the lip of the shell comes round."""
    lip = .22 + .78 * (.5 + .5 * np.cos(phase(turns, sec) + np.pi)) ** 1.5; k = np.zeros(n_(sec)); at = times(sec, rough * lip)
    np.add.at(k, (at * SR).astype(int) % len(k), np.minimum(dice.g.pareto(1.95, len(at)) + .4, 5) * np.interp(at, tt(sec), lip))
    one = np.zeros(n_(.4)); p = force(1.75); one[:len(p)] = p; body = hit(SHELL, one, .4, size); x = around(k, body) if loop else signal.fftconvolve(k, body)[:len(k)]
    return norm(x) + norm(noise(sec, 200, 4000, -4) * lip, -19) + norm(noise(sec, 95, 420, -4) * lip, -9)

@sound("goback")
def goback():
    """Otto tucks in, rolls home, and the picture closes on his face."""
    t = Tape(wide=True); t.put(0, gulp(.085, 620, 300, 4) * bump(.085, .004, .02, .06), -5); t.put(.07, bubble(230, 2.2, .11, attack=.001, bend=.36), 1); t.put(.07, drop(260, 140, .012, .10), -4); t.put(.07, hit(SHELL, force(1.0), .10, .8), -5)
    sec = 1.95; ball = warp(rolling(sec, curve(sec, (0, 3.2), (.6, 6.5), (1.95, 8.0)), 1.1), curve(sec, (0, 1.2), (.5, 1.08), (1.95, .50)))
    ball = hp(sweep(ball, glide(sec, (0, 5500), (.7, 3000), (1.95, 420)), .7), 80) * curve(sec, (0, 0), (.06, .9), (.35, 1), (1.2, .5), (1.95, 0)); w = np.linspace(0, 1, len(ball)); t.put(.20, np.stack([ball * np.cos(w * .55 + .47), ball * np.sin(w * .55 + .47)]), 0)
    for k, at in enumerate((.46, .72, .93, 1.10, 1.25)): t.put(at, hit(SHELL, force(1.2), .08, .95 - .09 * k), -7 - 2 * k, .1 + .12 * k)                   # kerbs
    sec = .74; e = curve(sec, (0, 0), (.12, .7), (.48, 1), (.64, .3), (.74, 0)); t.put(2.0, hit(CARD, signal.fftconvolve(pulses(glide(sec, (0, 44), (.62, 15), (.74, 12)), sec, .05, .1), force(.9))[:n_(sec)], sec, 1.4) * e, -8)      # blades of the iris
    t.put(2.0, sweep(noise(sec, 200, 5000, -5), glide(sec, (0, 1700), (.6, 360), (.74, 260)), 1.2, "bp") * e, -12)
    f = glide(sec, (0, 560), (.12, "C5"), (.60, "F4"), (.74, 330)); t.put(2.0, pipe(f, sec, curve(sec, (0, 0), (.10, .8), (.5, .6), (.72, 0)), .5, (1, .16, .08)), -15)
    t.put(2.70, drop(200, 87.3, .02, .20), -3); t.put(2.70, hit(CARD, force(1.6), .08, 1.1), -4); t.put(2.70, struck("F4", MARIMBA, .28, .3, 1.6), -9)
    return room(t.x, "street", -17, True)

@sound("setoff")
def setoff():
    """The picture opens again. Late, but rested."""
    t = Tape(wide=True); t.put(0, bubble(230, 2.2, .09, attack=.001, bend=.36), -4); t.put(0, hit(SHELL, force(1.0), .08, .9), -9)
    sec = .42; e = curve(sec, (0, .1), (.30, 1), (.42, 0)); t.put(.03, sweep(noise(sec, 200, 8000, -3.5), glide(sec, (0, 380), (.42, 2800)), 1.3, "bp") * e, -10); t.put(.03, hit(CARD, signal.fftconvolve(pulses(glide(sec, (0, 14), (.42, 48)), sec, .05, .1), force(.7))[:n_(sec)], sec, 1.6) * e, -13)
    gliss(t, .14, ("F4", "G4", "A4", "C5", "D5", "F5", "G5", "A5", "C6"), .033, -3, .6)
    for k, (p, sec) in enumerate((("A5", .07), ("C6", .07), ("D6", .07), ("F6", .34))): t.put(.40 + .062 * k, pipe(glide(sec, (0, hz(p) * .97), (.015, p), (sec, p)) * (1 + .006 * np.sin(phase(5.8, sec))), sec, bump(sec, .010, sec * .45, sec * .5), .22, (1, .22, .08, .02)), -8, (-.2, .2, -.1, .1)[k])     # a very small flute
    for k, p in enumerate(("F4", "A4", "C5", "F5")): t.put(.586 + .010 * k, pluck(p, 1.1, 1.4, .30, .32, .8), -4, -.5 + .33 * k)
    t.put(.586, struck("F6", GLOCK, 1.0, 1.0, .35, 5), -10, .3)
    return within(room(t.x, "shop", -13, True), 1.5, .45)

@sound(*family("node", 5))
def node(i):
    """The shell grows a ring: a click like a pearl on porcelain, and a note inside it."""
    p = ("C5", "D5", "F5", "A5", "C6")[i]; f = hz(p); t = Tape()
    t.put(0, ring(force(.18), [(2350, .030, 1), (3480, .022, .6), (5300, .012, .3)], .05), -11); t.put(.0, hit(SHELL, force(.5), .05, 1.6), -6)
    t.put(.012, struck(f, GLASS, .75, .8, 1.0, 2.6), 0); t.put(.012, struck(f * .5, MARIMBA, .35, .4, 1.8), -7); ph = phase(f, .6); t.put(.0125, (np.sin(ph) + .2 * np.sin(2 * ph) + .06 * np.sin(3 * ph)) * bump(.6, .06, .05, .48), -10)      # swells in step with the note
    return within(room(t.x, "shop", -14), .7, .5)

@sound("walk_step")
def walk_step():
    """One foot. He only has the one."""
    t = Tape(); sec = .26; stick = pulses(glide(sec, (0, 120), (.12, 60), (.26, 30)), sec, .7, .6) * curve(sec, (0, .3), (.08, 1), (.26, .2))
    t.put(0, formants(after(stick, 1.4, .003), [(620, 300, 0), (1350, 480, -3), (2400, 900, -11)], .1), -5); droplets(t, .04, .22, 8, 420, 1300, -9); t.put(.25, bubble(300, 1.9, .08, bend=.36), -6)
    t.put(.10, pluck("F2", 1.7, 1.9, .36, .35, 1.6), -2); t.put(.10, pluck("F3", 1.6, 1.8, .34, .32, 1.2), -1); t.put(.10, keys("F3", 1.5, 1.7, .6, .01), -5)
    for p, g in (("C4", -10), ("A4", -13), ("F4", -13)): t.put(.10, glow(p, 1.5, bump(1.5, .16, .2, 1.1), (1, .35, .14)).mean(0), g)
    return within(room(t.x, "shop", -14), 1.7, .45)

@sound("cheer")
def cheer():
    """Three seconds in which nobody minds the traffic."""
    t = Tape(wide=True); sec = 2.9
    for k in range(28):                                                                                  # throats
        d = dice(.57, 1.34); f0 = dice.log(283, 664); s = (f0 / 220) ** .25; a = dice(.85, 1.15); f = glide(d, (0, f0 * .85), (d * .2, f0 * 1.46), (d * .6, f0 * 1.41), (d, f0 * .85)) * (1 + .044 * wander(d, 7))
        x = voice(f, d, [(785 * s * a, 237, 0), (1476 * s * dice(.85, 1.15), 355, -5.7), (2700 * s, 420, -12.5)], breath=.37, jitter=.016, open_=.6); t.put(dice(0, .22) if k % 2 else dice(.2, sec - d - .1), x * bump(d, .06, d * .4, d * .5), dice(-8, 0), dice(-.85, .85))
    for side in (-.8, .8): t.put(0, formants(noise(sec, 300, 5000, -3), [(785, 600, 0), (1476, 900, -2)], .2) * curve(sec, (0, .2), (.3, 1), (1.5, .7), (sec, .1)) * (1 + .25 * wander(sec, 9)), -13, side)
    for at in times(sec - .1, curve(sec - .1, (0, 60), (.4, 100), (1.8, 80), (sec - .1, 12))): t.put(at, noise(.04, 500, dice(1800, 4600), -3) * fall(.04, dice(.02, .05), .0008), dice(-18, -9.5), dice(-.9, .9))      # paws
    for k in range(9):                                                                                   # whatever was in the glovebox
        p = dice.pick(("F4", "A4", "C5", "D5", "F5")); at = dice(.02, .2) if k < 3 else dice(.25, 2.0); side = dice(-.9, .9); peaks = [(dice(700, 1100), 380, 0), (dice(1500, 2100), 600, -6)]; b = dice(6, 12)
        for j in range(2): d = (dice(.08, .12), dice(.14, .30))[j]; t.put(at, lp(toot(hz(p) * dice.near(1, .004), d, b, peaks, .008, .05, .08, .05), 4200), dice(-14, -10), side); at += d + dice(.04, .07)
    x = room(lp(t.x, 7500, 1), "street", -12.5, True); return x[:, :n_(3.0)] * curve(3.0, (0, 1), (1.7, 1), (2.5, .5), (3.0, 0))[:x.shape[1]]


# ================================================================ loops: everything here wraps around, so the end meets the start

def slow(sec, turns, lo, hi, at=0.0):
    """A level that drifts between lo and hi, a whole number of times per loop."""
    return lo + (hi - lo) * (.5 + .5 * np.sin(TAU * (turns * tt(sec) / sec + at)))

def chirps(t, at, notes, db, side):
    """A small bird: quick whistled strokes. notes: (pause before, length, from Hz, over Hz, to Hz)"""
    for gap, sec, a, b, c in notes:
        at += gap; f = glide(sec, (0, a), (sec * .22, b), (sec, c)); t.put(at, pipe(f, sec, bump(sec, sec * .25, sec * .15, sec * .6), .06, (1, .16, .01), .004), db + dice(-2, 1), side); at += sec

def passing(t, at, sec, f, db, side):
    """One car, some streets away: tyres, and a little engine."""
    e = bump(sec, sec * .45, .05, sec * .5); x = sweep(noise(sec, 110, 4500, -3), glide(sec, (0, f * .6), (sec * .5, f), (sec, f * .5)), 1.7, "bp") * e; y = reed(dice(50, 80) * glide(sec, (0, 1.06), (sec * .5, 1), (sec, .92)), sec, 9, .01, .1) * e
    t.put(at, np.stack([x, x]), db, side); t.put(at, np.stack([y, y]), db - 1, side)

@sound("amb_day")
def amb_day():
    """A city that is stuck somewhere else, some air, a few birds."""
    sec = 12.0; t = Tape(sec, wide=True, loop=True)
    for side, a in ((-.8, 0), (.8, .4)): t.put(0, noise(sec, 170, 530, -7) * slow(sec, 2, .75, 1, a) * slow(sec, 5, .85, 1, a + .3), -2, side); t.put(0, noise(sec, 400, 3000, -5) * slow(sec, 3, .5, 1, a + .1) * slow(sec, 7, .8, 1, a), -14, side)
    for at, d, f, db, side in ((.2, 2.6, 1170, -7, -.6), (3.6, 2.2, 980, -9, .5), (5.4, 2.8, 1240, -8, .1), (9.3, 2.4, 1080, -8, -.3)): passing(t, at, d, f, db, side)
    b = Tape(sec, wide=True, loop=True); tweet = lambda f, n: [(0 if k == 0 else dice(.095, .115), .123 * dice(.9, 1.08), f * 1.24, f, f * .62) for k in range(n)]
    for at, f, n, db, side in ((.9, 2610, 5, 0, -.6), (4.2, 2850, 4, -4, .5), (6.7, 2540, 6, -1, -.55), (10.4, 2760, 4, -3, .6)): chirps(b, at, tweet(f, n), db, side)
    t.put(0, room(b.x, "street", -7, True, loop=True), -5)
    return room(t.x, "street", -10, True, loop=True)

@sound("amb_night")
def amb_night():
    """Crickets with nowhere to be, and the last cars far away."""
    sec = 12.0; t = Tape(sec, wide=True, loop=True)
    for side, a in ((-.8, 0), (.8, .5)): t.put(0, noise(sec, 100, 420, -6) * slow(sec, 1, .6, 1, a) * slow(sec, 4, .8, 1, a), 0, side); t.put(0, noise(sec, 300, 1800, -6) * slow(sec, 2, .5, 1, a + .2), -12, side)
    for at, d, f, db, side in ((1.5, 4.5, 620, -8, -.5), (7.2, 5.0, 540, -9, .6)): passing(t, at, d, f, db, side)
    for f, per, strokes, db, side, at in ((3300, 17, 3, -9, -.55, .1), (3170, 14, 4, -12, .6, .33), (3430, 21, 3, -16, .1, .05)):
        song = Tape(sec, loop=True); gap = .0387
        for k in range(per):
            w = (k + at) * sec / per + dice(-.03, .03); loud = -3 + 3 * np.sin(TAU * (k / per * 2 + at))
            for j in range(strokes): d = gap * .42; song.put(w + j * gap, pipe(f * dice.near(1, .003), d, bump(d, d * .35, d * .1, d * .5), .24, (1, .08, .03), .002), loud - (4 if j == 0 else dice(0, 1.5)))
        t.put(0, room(song.x, "street", -3.5, loop=True), db, side)
    return t.x

@sound("amb_space")
def amb_space():
    """The quiet between lanes of stars: breaths that come and go, and dust that catches the light."""
    sec = 12.0; t = Tape(sec, wide=True, loop=True)
    for side in (-.8, .8): t.put(0, breath(sec, (("F3", 0), ("C4", -3)), 1.6) * slow(sec, 1, .4, 1, dice()), -8, side)
    for k in range(15):
        f = hz(("C5", "G5", "D5", "F5", "C6", "G5", "A5", "D6")[k % 8]); d = dice(3.0, 5.2); t.put((k + dice(-.3, .3)) * sec / 15, breath(d, ((f, 0),), 18) * bump(d, d * .48, .05, d * .47), dice(-5, 0) - 3 * np.log2(f / 523), dice(-.85, .85))
    for side, a in ((-.8, 0), (.8, .37)): t.put(0, noise(sec, 600, 2600, -5) * slow(sec, 1, .3, 1, a) * slow(sec, 3, .6, 1, a), -7, side); t.put(0, noise(sec, 2600, 7000, -3) * slow(sec, 2, .1, 1, a + .25), -24, side)
    for k in range(9): t.put((k + dice(.1, .9)) * sec / 9, struck(dice.pick(("C6", "F6", "G6", "A6", "D6", "C7")), GLASS, 2.2, 2.0, 1.2, 2) * fade(np.ones(n_(2.0)), .02, .9), -15 - dice(0, 8), dice(-.8, .8))
    return room(t.x, "space", -7, True, loop=True)

@sound("roll")
def roll():
    """The shell on its way: four turns."""
    return eq(rolling(1.5, 4 / 1.5, loop=True), lambda f: 1 / np.sqrt(1 + (f / 2300) ** 2) / np.sqrt(1 + (70 / np.maximum(f, 1)) ** 6))

@sound("engine")
def engine():
    """Everybody is still in gear."""
    sec = 4.0; t = Tape(sec, wide=True, loop=True); one = np.zeros(n_(.5)); one[0] = 1
    for db, side in ((0, -.3), (-1, .5), (-2, -.7), (-6, .8)):                                           # all at the same speed: otherwise they beat like a helicopter
        fire = np.roll(pulses(126 / sec, sec, .004, .14, .14), int(dice(0, n_(sec)))); s = 2 ** dice(-.3, .3); pipe_ = [(176 * s, 88 * s, 0), (555 * s, 280 * s, -.4), (1165 * s, 585 * s, -5.4)]
        blow = around(fire, formants(after(one, 4.6, .0094), pipe_, .1)); gas = around(fire, after(one, 1.2, .0072)) * noise(sec, 250, 3550, -4); tin = around(fire, hit(LID, force(.8), .3, 1.1)); t.put(0, norm(blow) + norm(gas, -7.7) + norm(tin, -12.3), db, side)
    for side in (-.8, .8): t.put(0, noise(sec, 100, 900, -5), -24, side)
    return eq(room(t.x, "street", -9, True, loop=True), lambda f: 1 / np.sqrt(1 + (85 / np.maximum(f, 1)) ** 6))


# ================================================================ mastering

ROOT = check.ROOT; GAME = os.path.join(ROOT, "game", "Assets", "Resources", "Audio", "Sfx")

def master(name, x):
    """Cut the rumble, trim the silence, round off the ends, set the loudness."""
    x = np.atleast_2d(x); loop = name in check.LOOPS
    if not np.isfinite(x).all(): raise ValueError(f"{name} contains NaN or infinity")
    if loop: x = eq(x, lambda f: 1 / np.sqrt((1 + (46 / np.maximum(f, 1e-3)) ** 6) * (1 + (f / 15000) ** 4)))
    else:
        x = lp(hp(np.pad(x, ((0, 0), (0, n_(.05)))), 46, 3), 15000, 2); e = np.abs(x).max(0); top = e.max()
        a = max(0, int(np.argmax(e > top * amp(-42))) - n_(.0006)); w = n_(.006); soft = np.sqrt(np.convolve(e ** 2, np.ones(w) / w, "same")); b = len(e) - int(np.argmax(soft[::-1] > top * amp(-62)))
        x = x[:, a:b]; x = np.pad(fade(x, .0006, min(.09, .22 * x.shape[1] / SR)), ((0, 0), (n_(.0015), n_(.002))))        # a breath of silence, so the codec starts cleanly
    x = x * amp(target(name) - check.loudness(x, loop=loop)); over = check.true_peak(x) + 1.0
    if over > 0: raise ValueError(f"{name} would clip by {over:.1f} dB: lower its level or make it less spiky")
    return x

def encode(path, x, quality=.5):
    with sf.SoundFile(path, "w", SR, x.shape[0], "VORBIS", format="OGG", compression_level=1 - quality) as f:
        for i in range(0, x.shape[1], 8192): f.write(x[:, i:i + 8192].T)

def turn(x, path, quality):
    """A loop may start anywhere. Of 24 quiet places, each moved to the nearest zero crossing, take the one where the codec makes
    the cleanest seam. So it can also be played once without a click."""
    w = n_(.02); p = around((np.atleast_2d(x) ** 2).sum(0), np.ones(w) / w); e = np.abs(np.atleast_2d(x)).max(0); e = e + np.roll(e, 1); spots = []; near = np.arange(-n_(.003), n_(.003))
    for k in np.argsort(p):
        if all(min(abs(k - s), len(p) - abs(k - s)) > n_(.05) for s in spots): spots.append(int((k + near[np.argmin(e[(k + near) % len(p)])]) % len(p)))
        if len(spots) == 24: break
    def cost(k): y = np.roll(x, -k, 1); encode(path, y, quality); return check.seam(sf.read(path, always_2d=True)[0].T, y)
    return np.roll(x, -min(spots, key=cost), 1)

def render(name):
    """Quality 5 is enough for nearly everything; a file whose decoded version fails a check gets a better one."""
    dice.seed(f"{name} {TAKES[name]}" if name in TAKES else name); x = master(name, SOUNDS[name]()); loop = name in check.LOOPS; wav, ogg = os.path.join(check.MASTERS, name + ".wav"), os.path.join(GAME, name + ".ogg")
    for quality in (.8,) if name in ("roll", "engine") else (.5, .6, .7, .8):
        y = turn(x, ogg, quality) if loop else x; sf.write(wav, y.T, SR, subtype="PCM_24"); encode(ogg, y, quality); bad = check.compare(wav, ogg, loop)
        if not bad: break
    return name, check.measure(sf.read(wav, always_2d=True)[0].T, loop), bad, os.path.getsize(ogg)

def main(args):
    os.makedirs(check.MASTERS, exist_ok=True); os.makedirs(GAME, exist_ok=True); want = [a for a in args if not a.startswith("--")]
    names = [n for n in SOUNDS if not want or any(fnmatch.fnmatch(n, w) for w in want)]
    with ProcessPoolExecutor(8) as pool: done = list(pool.map(render, names))
    print(check.HEAD)
    for n, d, c, size in done: print(check.row(n, d) + (f"   !! {c}" if c else ""))
    sizes = [os.path.getsize(os.path.join(GAME, f)) for f in os.listdir(GAME) if f.endswith(".ogg")]
    print(f"{len(done)} rendered; {len(sizes)} files for the game, {sum(sizes) / 1e6:.2f} MB")
    if "--ears" in args:
        heard = check.ears(names)
        for n in names: print(f"{n:14}{heard.get(n, '')}")
    if want:
        S = [(n, sf.read(os.path.join(check.MASTERS, n + ".wav"), always_2d=True)[0].T) for n in names]
        for i in range(0, len(S), 12): print(check.sheet(S[i:i + 12], os.path.join(check.LOOKS, f"look_{i // 12 + 1}.png"), cols=min(4, len(S))))

if __name__ == "__main__": main(sys.argv[1:])
