"""Every icon in the game: the currencies, the buttons, the shop rows, the lane signs and the nodes of the Shell.

One sprite ("main") each, inside a 1 x 1 box around (0,0), ink included. They are shown between 28 and 72 pixels on road-sign
green, yellow, blue and cream, so every icon is one thing, drawn big, in two or three colours. Run the file and look at
build/previews/sheet_icons_small.png: whatever you cannot name at a glance there has to be redrawn.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *
from inkkit import _spline, _paint, _fix


# ---- helpers --------------------------------------------------------------------------------------
class Icon(Art):
    """An Art that fills the 1 x 1 box and sits in the middle of it, contour included. Draw at any size you like: save() scales
    the shapes to fit and leaves the line widths alone."""
    def __init__(self, name, size=.965): super().__init__(name, bg="sign_green", outer=.055, inner=.032); self.size = size

    def save(self, preview=True):
        p = self._p(); x0, y0, x1, y1 = p.sil.bounds; o = self.outer; L, R, T, B = o, o * 1.26, o, o * 1.40                       # what the contour adds on each side
        k = min((self.size - L - R) / (x1 - x0), (self.size - T - B) / (y1 - y0)); cx, cy = (x0 + x1) / 2 * k + (R - L) / 2, (y0 + y1) / 2 * k + (T - B) / 2
        F = lambda g: move(grow(g, k), -cx, -cy)
        p.ops = [(kind, F(g), c, a) for kind, g, c, a in p.ops]; p.sil = F(p.sil); p.holes = [F(g) for g in p.holes]
        self.anchors = {n: (x * k - cx, y * k - cy, z) for n, (x, y, z) in self.anchors.items()}
        return super().save(preview)


def icon(name, **kw): return Icon(name, **kw)


def frill(pts, amp=.035, n=10, sharp=.62, phase=0., uneven=.18):
    """Smooth closed curve whose edge is ruffled like a lettuce leaf: n round lobes with a tight fold between them.
    amp: how far the lobes stick out, or one value per control point (0 where the edge should stay plain)."""
    m = 24; P = np.array(_spline(pts, True, m)); k = len(P)
    side = -1 if np.sum(P[:, 0] * np.roll(P[:, 1], -1) - np.roll(P[:, 0], -1) * P[:, 1]) < 0 else 1
    d = np.linalg.norm(np.roll(P, -1, 0) - P, axis=1); s = np.concatenate([[0], np.cumsum(d)[:-1]]) / d.sum()
    T = np.roll(P, -1, 0) - np.roll(P, 1, 0); N = np.stack([T[:, 1], -T[:, 0]], 1) * side / np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9)
    A = np.full(k, float(amp)) if np.isscalar(amp) else np.interp(np.arange(k) / m, np.arange(len(amp) + 1), list(amp) + [amp[0]])
    s2 = s + uneven / n * np.sin(TAU * 2 * s + phase * 3) / 1.6
    return puff(puff(shapely.make_valid(Polygon(P + N * (A * np.abs(np.sin(math.pi * (n * s2 + phase))) ** sharp)[:, None])), -.004), .004)


def arc(cx, cy, r, a0, a1, w, ry=None, taper=False):
    """A thick line along a circle, from angle a0 to a1."""
    k = max(5, int(abs(a1 - a0) / 9)); ry = r if ry is None else ry
    P = [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / k)), cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / k))) for i in range(k + 1)]
    return stroke(P, [w * .35, w, w, w * .35] if taper else w, smooth=False)


def glint(a, cx, cy, r, a0=112, a1=166, w=.055, ry=None, dot=True, alpha=.9):
    """The white glint at the upper left of anything round: a fat short arc and one dot after it."""
    ry = r if ry is None else ry; a.mark(arc(cx, cy, r, a1, a0, w, ry, True), "white", alpha)
    if dot: t = math.radians(a0 - 17); a.mark(ell(cx + r * math.cos(t), cy + ry * math.sin(t), w * .46), "white", alpha)


def over(a, g, d=.042):
    """A contour between a front piece and what is behind it. Call it just before adding the front piece."""
    back = a._p().sil
    if back is not None: a.mark(puff(g, d) & puff(back, .02), "ink", clip=False)      # a little past the old edge: that is under the contour anyway


def edge(a, g):
    """The inner line around a shape, drawn again on top of whatever was painted on it."""
    a._p().ops.append(("edge", g, "ink", a.inner))


def shaded(a, g, color, dark, d=.06):
    """Like a.add, with the shadow colour chosen by hand (the automatic one turns yellow-greens brown)."""
    a.add(g, color, shade=False, line=False); a.mark((g - move(g, -d * .75, d)), dark); edge(a, g)


# ---- currencies -----------------------------------------------------------------------------------
def ic_lettuce():
    """The currency, and the most seen icon in the game: a bright heart tucked into two leaves, with a frilly collar behind."""
    a = icon("ic_lettuce"); rib = "#fcfeea"; T = lambda g: turn(g, -4)
    shaded(a, T(frill([(0, .372), (-.25, .297), (-.367, .07), (-.32, -.18), (0, -.30), (.32, -.18), (.367, .07), (.25, .297)], [.060, .060, .05, 0, 0, 0, .05, .060], 11, phase=.2)), "#62bb4a", "#379a5a", .075)
    H = lambda g: T(grow(g, 1.045, 1.035, about=(0, -.10)))
    heart = H(frill([(0, .300), (-.19, .245), (-.275, .05), (-.22, -.16), (0, -.28), (.22, -.16), (.275, .05), (.19, .245)], [.038, .038, .02, 0, 0, 0, .02, .038], 9, phase=.2))
    shaded(a, heart, "#c6f160", "#8edb4c", .075)
    a.mark(H(stroke([(.02, -.20), (-.02, .03), (-.005, .205)], .105, .035)), rib)
    for s, y, q in ((-1, -.055, .88), (1, -.01, 1)): a.mark(H(stroke([(0, y - .035), (s * .085 * q, y + .06 * q), (s * .155 * q, y + .145 * q)], .044, .026)), rib)
    for s in (-1, 1):                                                # the two leaves it sits in; the right one is in front
        g = frill([(s * -.06, -.385), (s * .20, -.35), (s * .36, -.20), (s * .395, .02), (s * .30, .11), (s * .18, -.05), (s * .04, -.17), (s * -.08, -.26)], [0, .03, .055, .055, .045, .015, 0, 0], 8, phase=.1 if s > 0 else .35)
        shaded(a, T(g), "#98dd42", "#5dbb4c", .055); a.mark(T(stroke([(s * -.03, -.35), (s * .14, -.24), (s * .28, -.03)], .088, .032)), rib)
    a.mark(H(blob([(-.222, .085), (-.208, .175), (-.140, .240), (-.168, .155)])) & puff(heart, -.026), "white", .95); a.mark(H(ell(-.095, .250, .018)), "white", .95)
    a.save()


def ic_patience():
    """Prestige currency: an hourglass. The sand is in no hurry either."""
    a = icon("ic_patience"); C = "gold"; S = "#b58cff"
    T = lambda g: turn(g, -8)
    glass = blob([(-.25, .33), (-.265, .20), (-.17, .08), (-.065, .0), (-.17, -.08), (-.265, -.20), (-.25, -.33), (.25, -.33), (.265, -.20), (.17, -.08), (.065, .0), (.17, .08), (.265, .20), (.25, .33)])
    a.add(T(glass), "#eaf7ff", shade=.05)
    inn = puff(glass, -.045)
    a.mark(T(inn & (rrect(-.5, -.5, 1, .64, 0) - rrect(-.5, -.5, 1, .5, 0))), S)                           # what is left on top
    a.mark(T(inn & ell(.0, -.33, .27, .19)), S); a.mark(T(inn & ell(.10, -.36, .20, .13)), shadow(S, .8))
    a.mark(T(rrect(-.018, -.24, .036, .30, .01)), S)
    for y in (.305, -.425): a.add(T(rrect(-.33, y, .66, .125, .055)), C, shade=.035)
    a.mark(T(rrect(-.265, .375, .22, .028, .014)), "white", .85)
    a.mark(T(stroke([(-.195, .255), (-.205, .19), (-.16, .125)], [.02, .05, .02])), "white", .95)
    a.save()


# ---- round buttons and menus ----------------------------------------------------------------------
def cone(a, x, y, s, O="orange"):
    """The traffic cone of the game, simplified. x: middle, y: ground."""
    F = lambda g: grow(g, s, s); M = lambda g: move(F(g), x, y)
    a.add(M(poly([(-.36, .0), (.36, .0), (.32, .14), (-.32, .14)], .05)), shadow(O, .7), shade=.03)
    b = M(poly([(-.25, .11), (.25, .11), (.075, .74), (-.075, .74)], [.02, .02, .06, .06])); a.add(b, O, shade=False, line=False)
    a.mark(M(poly([(-.4, .28), (.4, .28), (.4, .46), (-.4, .46)], 0)) & b, "white"); a.mark(b - move(b, -.055 * s, .06 * s), shadow(O, 1.1), .55)
    edge(a, b); a.mark(M(stroke([(-.115, .22), (-.045, .60)], .05, .03)), "white", .7)


def ic_roadworks():
    a = icon("ic_roadworks")
    T = lambda g: turn(g, -16, (.22, 0))
    a.add(T(stroke([(.24, .36), (.24, -.12)], .085)), "#d98a4e", shade=.02)
    a.add(T(poly([(.12, .34), (.36, .34), (.36, .43), (.12, .43)], .045)), "red", shade=.02)
    a.add(T(poly([(.10, -.08), (.38, -.08), (.385, -.28), (.24, -.43), (.095, -.28)], [.05, .05, .08, .05, .08])), "chrome", shade=.05)
    cone(a, -.14, -.41, .84)
    a.save()


def ic_shell():
    """Otto's shell. Somebody is in."""
    a = icon("ic_shell"); C, B = "shell", "#ffc48c"
    a.add(blob([(-.425, .0), (-.375, .24), (-.18, .405), (.08, .42), (.29, .31), (.40, .09), (.385, -.14), (.24, -.32), (-.02, -.385), (-.28, -.28)]), C, shade=.09)
    P = []; W = []; Q = []
    for i in range(60):                                               # a pale band that widens as it winds outward, and the ink line between the whorls
        t = i / 59; u = math.radians(-60 + t * 560); r = .045 + .285 * t
        P.append((-.05 + math.cos(u) * r * 1.02, .085 + math.sin(u) * r)); W.append((.045 + .070 * t) * min(1, ((1 - t) / .30 + .02) ** .7))
        r2 = .03 + .30 * t; Q.append((-.05 + math.cos(u + math.pi) * r2 * 1.02, .085 + math.sin(u + math.pi) * r2))
    a.mark(stroke(P, W, smooth=False), B); a.line(Q, .038, taper=False)
    door = blob([(-.10, -.25), (-.06, -.12), (.10, -.055), (.30, -.08), (.435, -.20), (.40, -.35), (.24, -.415), (.04, -.395)])
    a.add(door, "cream", shade=.02); a.add(puff(door, -.052), "#4b2358", shade=False, line=False)
    for x, y in ((.075, -.225), (.250, -.228)):
        a.add(ell(x, y, .080, .086), "white", shade=False, line=False); a.mark(ell(x + .022, y + .004, .040, .046), "ink")
    a.mark(stroke([(-.365, .085), (-.325, .215), (-.235, .315)], [.02, .050, .02]), "white", .95)
    a.save()


def ic_book():
    """Lost and found: a cardboard box, a tag, and somebody's umbrella."""
    a = icon("ic_book"); K = "#e3a866"
    T = lambda g: turn(g, 14, (-.2, 0))
    a.add(T(stroke([(-.20, -.05), (-.20, .20), (-.20, .32), (-.265, .40), (-.345, .36), (-.35, .29)], .088)), "red", shade=.02)
    a.add(T(poly([(-.30, .0), (-.10, .0), (-.155, .20), (-.245, .20)], .03)), "blue", shade=.03)
    a.add(rrect(-.37, -.415, .74, .48, (.05, .05, .02, .02)), K, shade=.08)
    a.add(poly([(-.43, .09), (.43, .09), (.36, -.085), (-.36, -.085)], [.03, .03, .03, .03]), light(K, 1.1), shade=.03)
    tag = turn(poly([(-.14, -.30), (.14, -.30), (.14, .06), (.065, .15), (-.065, .15), (-.14, .06)], .03), 12)
    at = (.065, -.125); tag = move(tag, *at); over(a, tag, .04)
    a.add(tag, "white", shade=.03, line=False)
    a.mark(move(turn(letters("?", 0, -.245, .33), 12), *at), "red"); a.mark(move(turn(ell(0, .085, .026), 12), *at), "ink")
    a.save()


def ic_flower():
    """She loves me, she loves me not: one petal is on its way down."""
    a = icon("ic_flower"); P = "#ff86bd"; c = (-.03, .12)
    a.add(blob([(.015, -.36), (.13, -.20), (.34, -.15), (.305, -.30), (.17, -.375)]), "green", shade=.03)
    a.add(stroke([(-.02, .0), (.025, -.2), (.01, -.41)], .075), "green", shade=.015)
    for i in (1, 2, 3, 4, 6, 0): a.add(move(turn(ell(0, .19, .118, .145), i * 360 / 7), *c), P, shade=.03)             # number 5 has left
    a.add(ell(*c, .125), "gold", shade=.03)
    a.add(move(turn(ell(0, 0, .095, .125), 50), .30, -.02), P, shade=.025)
    a.save()


def ic_citation():
    """A parking ticket, torn off a pad. Red on top, like the big ones."""
    a = icon("ic_citation"); T = lambda g: turn(g, -8); n = 6
    zig = [(-.32, .42)] + [(-.32 + .64 * i / n, -.345 if i % 2 == 0 else -.425) for i in range(n + 1)] + [(.32, .42)]
    g = a.add(T(poly(zig, .018)), "#ffe7a3", shade=.05); h = T(rrect(-.5, .245, 1, .3, 0)) & g; a.mark(h, "red"); a.mark(h - move(h, -.035, .05), shadow("red")); a.mark(T(rrect(-.5, .232, 1, .030, 0)) & g, "ink"); edge(a, g)
    b = T(rrect(-.225, -.095, .27, .27, .05)); a.add(b, "blue", shade=.02); a.mark(T(letters("P", -.09, -.050, .26)), "white")
    a.mark(T(rrect(.095, .095, .145, .055, .02) | rrect(.095, -.030, .145, .055, .02) | rrect(-.225, -.235, .465, .060, .02)), "ink", .9)
    a.save()


def ic_gear():
    a = icon("ic_gear"); n = 8; C = "chrome"
    teeth = unary_union([turn(poly([(-.108, .20), (.108, .20), (.080, .428), (-.080, .428)], [0, 0, .035, .035]), i * 360 / n + 4) for i in range(n)])
    a.add((ell(0, 0, .325) | teeth) - ell(0, 0, .150), C, shade=.07)
    a.mark(ring(0, 0, .236, .030), shadow(C, .9)); glint(a, 0, 0, .282, 112, 158, .048)
    a.save()


def _horn(a, off):
    """An old car horn: squeeze the ball, the street hears about it."""
    Y, R = ("fog", "#8b91ad") if off else ("gold", "red")
    a.add(poly([(-.30, -.085), (-.02, -.31), (-.02, .31), (-.30, .085)], [.05, .02, .02, .05]), Y, shade=.07)
    a.add(ell(-.02, 0, .075, .345), light(Y, .6), shade=.025); a.mark(stroke([(-.21, .085), (-.10, .185)], .045, .028), "white", .85)
    a.add(ell(-.345, 0, .135, .165), R, shade=.045); glint(a, -.345, 0, .085, 112, 172, .042, .10, dot=False)


def _no(a, x, y, r=.135, w=.115):
    """The red cross that says: off."""
    g = _fix(stroke([(x - r, y - r), (x + r, y + r)], w) | stroke([(x - r, y + r), (x + r, y - r)], w)); over(a, g | ell(x, y, r + w * .3), .048)
    a.add(g, "red", shade=.028, line=False); a.mark(stroke([(x - r * 1.08, y + r * .98), (x - r * .40, y + r * .30)], .030), "white", .8)


def ic_sound_on():
    a = icon("ic_sound_on"); _horn(a, False)
    for r in (.215, .365): a.add(arc(-.01, 0, r, -42, 42, .085), "white", shade=False, line=False)
    a.save()


def ic_sound_off():
    a = icon("ic_sound_off"); _horn(a, True); _no(a, .265, .0, .120, .110); a.save()


def _note(a, off):
    """Two quavers on one beam. off: the second one makes room for the cross."""
    C = "fog" if off else "sky"; y1 = -.06 if off else -.20
    E = [turn(ell(x, y, .165, .125), 18, (x, y)) for x, y in ((-.225, -.285), (.215, -.215))][:1 if off else 2]
    g = _fix(unary_union(E + [poly([(-.165, -.27), (-.07, -.27), (-.07, .215), (.275, .280), (.275, y1), (.37, y1), (.37, .425), (-.165, .335)], [0, 0, 0, 0, 0, 0, .03, .03])]))
    a.add(g, C, shade=.030)
    a.mark(stroke([(-.120, .283), (.10, .325)], .042, .030), "white", .9)
    for x, y in ((-.275, -.245), (.165, -.175))[:1 if off else 2]: a.mark(turn(ell(x, y, .050, .028), 24, (x, y)), "white", .9)


def ic_music_on():
    a = icon("ic_music_on"); _note(a, False); a.save()


def ic_music_off():
    a = icon("ic_music_off"); a.add(rrect(-.12, -.34, .30, .18, 0), "ink", shade=False, line=False); _note(a, True); _no(a, .245, -.215, .145, .120); a.save()


def ic_lock():
    a = icon("ic_lock")
    a.add(stroke([(-.195, -.05), (-.195, .20), (-.12, .345), (0, .385), (.12, .345), (.195, .20), (.195, -.05)], .115), "chrome", shade=.025)
    a.add(rrect(-.335, -.415, .67, .475, (.14, .14, .10, .10)), "gold", shade=.07)
    a.mark(ell(0, -.135, .078) | poly([(-.035, -.14), (.035, -.14), (.058, -.305), (-.058, -.305)], .015), "ink")
    a.mark(stroke([(-.255, -.145), (-.255, -.02), (-.15, -.01)], [.02, .05, .02]), "white", .9)
    a.save()


def ic_check():
    a = icon("ic_check")
    a.add(poly([(-.425, .045), (-.275, .165), (-.125, -.02), (.265, .405), (.425, .265), (-.10, -.375)], [.06, .06, .03, .06, .06, .08]), "#63e06a", shade=.055)
    a.mark(stroke([(.045, .110), (.255, .338)], .045, .030), "white", .85); a.mark(stroke([(-.350, .050), (-.275, .108)], .042, .03), "white", .85)
    a.save()


def ic_close():
    a = icon("ic_close", size=.955); a.add(_fix(stroke([(-.29, -.29), (.29, .30)], .215) | stroke([(.30, -.29), (-.30, .29)], .215)), "red", shade=.045)
    a.mark(stroke([(-.325, .285), (-.165, .130)], .045, .028), "white", .85); a.mark(stroke([(.205, .265), (.275, .325)], .042, .03), "white", .85)
    a.save()


def ic_star():
    a = icon("ic_star"); a.add(star(0, 0, 5, .49, .275, 3, .08), "gold", shade=.075)
    a.mark(stroke([(-.070, .195), (-.010, .330)], [.03, .05]), "white", .9); a.mark(stroke([(-.320, .125), (-.155, .145)], [.026, .048]), "white", .9)
    a.save()


def ic_arrow():
    a = icon("ic_arrow"); a.add(poly([(-.425, -.115), (.0, -.145), (-.02, -.365), (.43, .0), (-.02, .365), (.0, .145), (-.425, .115)], [.06, .02, .07, .07, .07, .02, .06]), "white", shade=.065); a.save()


def ic_home():
    a = icon("ic_home")
    a.add(poly([(.16, .10), (.31, .10), (.31, .42), (.15, .42)], .02), "#c9705a", shade=.03)
    a.add(rrect(-.315, -.415, .63, .50, (.04, .04, 0, 0)), "cream", shade=.06)
    a.add(rrect(-.115, -.415, .25, .30, (.0, .0, .11, .11)), "teal", shade=.03); a.mark(ell(.075, -.275, .022), "cream")
    a.add(poly([(-.445, -.015), (-.03, .415), (.06, .415), (.445, -.015), (.36, -.11), (-.36, -.11)], [.05, .06, .06, .05, .05, .05]), "coral", shade=.06)
    a.mark(stroke([(-.30, .06), (-.06, .31)], [.025, .055]), "white", .85)
    a.save()


def ic_phone():
    """The date is texting."""
    a = icon("ic_phone"); T = lambda g: turn(g, 7, (-.15, -.1))
    a.add(T(rrect(-.385, -.425, .49, .81, .10)), "coal", shade=.04)
    a.add(T(rrect(-.32, -.30, .36, .60, .04)), "sky", shade=False, line=False); a.mark(T(poly([(-.32, -.06), (-.32, .14), (-.06, .30), (.04, .30), (.04, .22)], 0)), "white", .45)
    a.mark(T(ell(-.14, -.362, .034)), "fog")
    b = ell(.175, .185, .255, .215) | poly([(-.03, .10), (.10, -.01), (-.085, -.115)], .02); over(a, b, .045)
    a.add(b, "white", shade=.035, line=False); a.mark(plump(.175, .185, .30), "rose")
    a.save()


def ic_info():
    a = icon("ic_info"); a.add(ell(0, 0, .43), "white", shade=.05); a.add(ell(-.004, .006, .335), "sign_blue", shade=.05, line=False)
    a.mark(ell(0, .165, .078) | rrect(-.07, -.225, .14, .295, .05), "white")
    a.save()


def glove(a, T=lambda g: g, cuff="blue"):
    """The white glove of a traffic warden, pointing up. The fingertip is at (-.08, .42)."""
    W = "white"
    a.add(T(poly([(-.175, -.27), (.265, -.27), (.285, -.425), (-.195, -.425)], [.02, .02, .05, .05])), cuff, shade=.03)
    parts = [stroke([(-.12, -.20), (-.265, -.085), (-.335, .04)], [.18, .155, .135]), blob([(-.16, -.28), (-.185, -.10), (-.15, .04), (.0, .08), (.20, .05), (.31, -.04), (.325, -.16), (.275, -.28), (.05, -.30)]),
             stroke([(-.08, -.05), (-.08, .33)], .185), stroke([(.085, -.05), (.090, .105)], .150), stroke([(.205, -.06), (.212, .065)], .140), stroke([(.315, -.10), (.315, -.005)], .120)]
    a.add(T(puff(puff(unary_union(parts), .012), -.012)), W, shade=.05)
    for x, y in ((.012, .115), (.149, .085), (.262, .035)): a.mark(T(stroke([(x, y + .06), (x + .002, y - .04), (x - .004, y - .15)], [.034, .034, .012])), "ink")


def ic_hand():
    """Press here. The anchor "tip" is the fingertip."""
    a = icon("ic_hand"); T = lambda g: move(grow(turn(g, 10), .90), .04, -.06); glove(a, T)
    for x0, y0, x1, y1 in ((-.305, .255, -.405, .30), (-.225, .400, -.285, .49), (-.02, .425, .01, .525), (.12, .330, .215, .40)): a.add(stroke([(x0, y0), (x1, y1)], .064), "coral", shade=False, line=False)
    a.anchor("tip", *T(Point(-.08, .42)).coords[0]); a.save()


def snail_sign(a, go, color, ink="ink"):
    """The little figure on the crossing lights. go: off it dashes, by its standards. Otherwise: bolt upright, waiting."""
    if go:
        a.add(blob([(-.47, -.335), (-.30, -.275), (-.10, -.225), (.10, -.19), (.185, -.10), (.265, .025), (.375, .065), (.455, -.015), (.425, -.15), (.365, -.235), (.425, -.315), (.375, -.36), (.0, -.345), (-.25, -.355)]), color, shade=False)
        for x, y, u, v in ((.325, .01, .165, .255), (.405, .0, .370, .290)): a.add(stroke([(x, y), (u + (x - u) * .42, v - .10), (u, v)], .072), color, shade=False, line=False); a.add(ell(u, v, .084), color, shade=False, line=False)
        c, r = (-.085, .015), .265
        for x0, x1, y in ((-.50, -.405, .145), (-.53, -.415, -.015)): a.add(stroke([(x0, y), (x1, y)], .062), color, shade=False, line=False)
    else:
        a.add(blob([(-.285, -.43), (-.27, -.345), (-.06, -.30), (.075, -.20), (.095, .0), (.095, .12), (.195, .19), (.305, .13), (.325, -.05), (.325, -.28), (.345, -.385), (.30, -.43), (.0, -.42)]), color, shade=False)
        for x, u in ((.140, .088), (.268, .318)): a.add(stroke([(x, .12), (u, .40)], .070), color, shade=False, line=False); a.add(ell(u, .41, .083), color, shade=False, line=False)
        c, r = (-.105, .0), .245
    a.add(ell(*c, r, r * .98), color, shade=False)
    Q = [(c[0] + math.cos(math.radians(-70 - i * 13)) * (.022 + r * .64 * i / 40), c[1] + math.sin(math.radians(-70 - i * 13)) * (.022 + r * .64 * i / 40)) for i in range(41)]
    a.mark(stroke(Q, .050, smooth=False), ink)
    return c, r


def ic_walk():
    a = icon("ic_walk", size=.952); c, r = snail_sign(a, True, "#4df08a")
    glint(a, *c, r - .055, 118, 160, .045, dot=False); a.save()


def ic_wait():
    a = icon("ic_wait"); c, r = snail_sign(a, False, "#ff5a5c")
    glint(a, *c, r - .055, 118, 160, .045, dot=False); a.save()


def ic_save():
    a = icon("ic_save", size=.94)
    a.add(poly([(-.42, -.42), (.42, -.42), (.42, .27), (.27, .42), (-.42, .42)], [.07, .07, .05, .05, .07]), "blue", shade=.06)
    a.add(rrect(-.225, .14, .42, .28, (.03, .03, 0, 0)), "chrome", shade=.03); a.mark(rrect(.045, .19, .085, .20, .02), "ink")
    a.add(rrect(-.29, -.42, .58, .38, (0, 0, .04, .04)), "cream", shade=False)
    for y, w in ((-.185, .36), (-.305, .24)): a.mark(rrect(-.19, y, w, .060, .025), "ink", .85)
    a.mark(stroke([(-.355, .15), (-.355, .345)], .045, .035), "white", .85)
    a.save()


def ic_trash():
    a = icon("ic_trash"); C, L = "red", "fog"
    a.add(poly([(-.265, -.42), (.265, -.42), (.33, .15), (-.33, .15)], [.07, .07, .0, .0]), C, shade=.065)
    for x in (-.135, .0, .135): a.mark(stroke([(x * .88, -.29), (x * 1.08, .025)], .052), "ink")
    T = lambda g: turn(g, 9, (-.3, .15))
    a.add(T(stroke([(-.12, .26), (-.10, .365), (.10, .365), (.12, .26)], .070, smooth=False)), L, shade=.015)
    a.add(T(rrect(-.40, .14, .80, .135, .055)), L, shade=.03); a.mark(T(stroke([(-.31, .218), (-.10, .218)], .032)), "white", .95)
    a.save()


def ic_screen():
    """Full screen."""
    a = icon("ic_screen", size=.97); a.add(rrect(-.43, -.35, .86, .70, .11), "sky", shade=.06)
    for sx in (-1, 1):
        for sy in (-1, 1): a.mark(poly([(sx * .315, sy * .235), (sx * .085, sy * .235), (sx * .085, sy * .135), (sx * .215, sy * .135), (sx * .215, sy * .030), (sx * .315, sy * .030)], [.03, .03, .03, .01, .03, .03]), "ink")
    a.mark(stroke([(-.375, .12), (-.375, .245), (-.33, .295), (-.21, .295)], [.02, .04, .04, .02]), "white", .9)
    a.save()


def ic_trophy():
    a = icon("ic_trophy"); C = "gold"
    for s in (-1, 1): a.add(stroke([(s * .20, .30), (s * .38, .31), (s * .395, .13), (s * .28, .0), (s * .12, -.02)], .080), C, shade=.015)
    a.add(poly([(-.065, -.10), (.065, -.10), (.085, -.31), (-.085, -.31)], .02), shadow(C, .7), shade=.02)
    a.add(poly([(-.29, .42), (.29, .42), (.265, .10), (.10, -.135), (-.10, -.135), (-.265, .10)], [.05, .05, .12, .08, .08, .12]), C, shade=.075)
    a.add(rrect(-.235, -.42, .47, .155, .04), "coal", shade=.03)
    a.mark(star(.0, .165, 5, .125, .062, 0, .018), "white"); a.mark(stroke([(-.225, .345), (-.215, .13), (-.165, .03)], [.045, .05, .02]), "white", .9)
    a.save()


def plump(x=0., y=0., s=1.):
    """A fat, happy heart. s: size (1 fills the box)."""
    g = blob([(.030, .175), (-.085, .325), (-.235, .385), (-.385, .310), (-.440, .145), (-.395, -.030), (-.265, -.205), (-.110, -.345), (-.005, -.415), (.055, -.365), (.055, -.10)])
    return move(grow(_fix(g | flip(g)), s), x, y)


def ic_heart():
    a = icon("ic_heart", size=.952); a.add(plump(), "#ff4f74", shade=.085)
    a.mark(stroke([(-.345, .080), (-.325, .215), (-.215, .290)], [.03, .075, .035]), "white", .9); a.mark(ell(-.130, .285, .030), "white", .9)
    a.save()


# ---- shop rows ------------------------------------------------------------------------------------
def car(a, x, y, s, color, rot=0, sleepy=False, tall=1., clip=None, cabin=True):
    """The toy car of the icons, seen from the side, nose to the right. x: middle, y: road, s: length, tall: how far it is stretched
    upward, clip: only this much of it is visible, cabin: False when somebody is parked on top of it."""
    def F(g, t=tall):
        g = move(turn(grow(g, s, s * t), rot), x, y); return g if clip is None else _fix(g & clip)
    X = .240; W = [F(ell(q, .14 * tall, .150), 1) for q in (-X, X)]; b = rrect(-.5, .12, 1.0, .335, (.09, .09, .17, .13))
    g = F(b | poly([(-.385, .30), (.275, .30), (.105, .70), (-.255, .70)], [.02, .02, .13, .13]) if cabin else b)
    over(a, unary_union([g, *W]), .036); a.add(g, color, shade=.055 * min(1, s * 1.5))
    if cabin: a.add(F(poly([(-.245, .42), (.145, .42), (.045, .605), (-.185, .605)], [.03, .03, .06, .06])), "glass", shade=False, line=.026); a.mark(F(rrect(-.075, .418, .05, .19, 0)), "ink")
    lamp = F(ell(.425, .335, .058, .070)); a.add(lamp, "butter", shade=False, line=.022)
    if sleepy: a.mark(lamp & F(rrect(.3, .325, .3, .2, 0)), shadow(color, .6)); a.mark(F(rrect(.362, .308, .132, .038, .01)), "ink")
    for q, w in zip((-X, X), W): a.add(w, "coal", shade=False, line=.026); a.mark(F(ell(q, .14 * tall, .064), 1), "chrome")
    a.mark(F(stroke([(-.445, .275), (-.438, .360), (-.385, .402)], [.016, .040, .020])) & puff(g, -.014), "white", .9)


def up_wait():
    """Shorter Wait: the button, against the clock."""
    a = icon("up_wait"); Y = "sign_yellow"
    a.add(rrect(-.43, -.30, .70, .73, .13), Y, shade=.06)
    a.add(ell(-.08, .075, .255, .245), "coal", shade=False); a.add(ell(-.08, .060, .175, .160), shadow("orange", 1.2), shade=False, line=False); a.add(ell(-.08, .095, .175, .155), "orange", shade=.035, line=False)
    glint(a, -.08, .095, .115, 112, 165, .045, .10, dot=False); a.mark(stroke([(-.365, .25), (-.35, .335), (-.27, .365)], [.02, .04, .02]), "white", .9)
    c = (.205, -.185); w = unary_union([ell(*c, .235), rrect(c[0] - .06, c[1] + .18, .12, .135, .035)])
    over(a, w, .045)
    a.add(rrect(c[0] - .06, c[1] + .18, .12, .135, .035), "red", shade=.02)
    a.add(ell(*c, .235), "red", shade=.04); a.add(ell(*c, .160), "white", shade=False, line=.028)
    a.mark(pie(*c, .128, 90, 10), "red", .35); a.mark(stroke([(c[0], c[1] + .105), c, (c[0] + .085, c[1] + .015)], .042, smooth=False), "ink")
    a.save()


def up_rush():
    """Rush hour: three cars, one gap, no gap."""
    a = icon("up_rush")
    car(a, -.222, .040, .48, "sky"); car(a, -.072, -.180, .58, "taxi"); car(a, .125, -.42, .68, "red")           # every bonnet ends behind the next roof
    a.save()


def up_billboard():
    a = icon("up_billboard")
    for x in (-.235, .235): a.add(rrect(x - .055, -.43, .11, .32, .02), "brown", shade=.02)
    a.add(rrect(-.44, -.195, .88, .56, .06), "cream", shade=.04); p = a.add(rrect(-.365, -.125, .73, .42, .03), "rose", shade=False, line=False)
    for x in (-.22, .22): a.mark(poly([(x - .05, .36), (x + .05, .36), (x + .17, -.2), (x - .17, -.2)], 0) & p, "#ff9cc4", .75)
    a.mark(star(-.125, .075, 5, .190, .098, 8, .03), "butter"); a.mark(rrect(.095, .110, .20, .080, .03) | rrect(.095, -.030, .13, .080, .03), "white")
    for x in (-.22, .22): g = poly([(x - .045, .440), (x + .045, .440), (x + .085, .330), (x - .085, .330)], .025); over(a, g, .035); a.add(g, "gold", shade=.02, line=False)
    a.save()


def up_toll():
    """Exact change only."""
    a = icon("up_toll")
    T = lambda g: turn(g, 28, (-.22, -.04)); arm = T(rrect(-.25, -.105, .80, .135, .045)); a.add(arm, "white", shade=.03)
    for x in (.0, .24, .48): a.mark(T(poly([(x - .02, -.2), (x + .09, -.2), (x + .15, .2), (x + .04, .2)], 0)) & arm, "red")
    edge(a, arm)
    coin = ell(-.215, .225, .155); a.add(coin, "gold", shade=.03); a.mark(ring(-.215, .225, .098, .026), shadow("gold", .8))
    box = rrect(-.415, -.42, .40, .60, (.05, .05, .08, .08)); over(a, box, .04); a.add(box, "blue", shade=.055, line=False)
    a.mark(rrect(-.335, .065, .24, .055, .02), "ink"); a.mark(rrect(-.30, -.245, .17, .14, .03), "ink", .85); a.mark(stroke([(-.365, -.08), (-.365, .06)], .035, .03), "white", .85)
    a.save()


def up_plaza():
    """Toll plaza: the same thing with a roof and an opinion of itself."""
    a = icon("up_plaza")
    a.add(rrect(-.18, -.30, .53, .30, 0), "ink", shade=False, line=False); arm = rrect(-.18, -.335, .53, .135, .03); a.add(arm, "white", shade=.02)
    for x in (.0, .20): a.mark(poly([(x - .065, -.35), (x + .030, -.35), (x + .075, -.15), (x - .020, -.15)], 0) & arm, "red")
    edge(a, arm)
    a.add(rrect(.285, -.43, .125, .45, .02), "cream", shade=.03); booth = a.add(rrect(-.410, -.43, .315, .45, .03), "cream", shade=.045)
    a.add(rrect(-.335, -.215, .165, .145, .03), "glass", shade=False, line=.028); a.mark(rrect(-.41, -.335, .315, .055, 0) & puff(booth, -.020), "red")
    a.add(poly([(-.470, -.035), (.470, -.035), (.395, .175), (-.395, .175)], .05), "blue", shade=.045); a.mark(stroke([(-.350, .125), (-.215, .127)], .034), "white", .9)
    st = star(.0, .205, 5, .270, .145, 0, .04); over(a, st, .04); a.add(st, "gold", shade=.04, line=False); a.mark(stroke([(-.04, .315), (-.005, .390)], .03, .04), "white", .9)
    a.save()


def board(a, shape, color, line="white", w=.062):
    """A traffic sign: border, field, glint."""
    g = ell(0, 0, .43) if shape == "round" else turn(rrect(-.345, -.345, .69, .69, .10), 45)
    a.add(g, line, shade=False, line=False); f = puff(g, -w); a.add(f, color, shade=.05, line=False)
    if shape == "round": glint(a, 0, 0, .315, 118, 158, .040, dot=False)
    else: a.mark(stroke([(-.275, .055), (-.10, .225)], [.02, .042, .02]), "white", .9)
    return f


def up_bike():
    a = icon("up_bike"); f = board(a, "round", "sign_blue"); L = lambda P, w=.052: stroke([(x, y - .015) for x, y in P], w, smooth=False)
    g = unary_union([ring(-.165, -.10, .108, .052), ring(.165, -.10, .108, .052), L([(-.165, -.085), (-.075, .10), (.095, .10), (.165, -.085)]), L([(-.165, -.085), (.0, -.085), (.095, .10)]), L([(.0, -.085), (-.085, .155)]),
                     L([(-.14, .165), (-.04, .165)], .055), L([(.095, .10), (.075, .175), (.155, .185)])])
    a.mark(grow(g, 1.04), "white"); a.save()


def up_road():
    a = icon("up_road"); board(a, "diamond", "taxi", "ink", .030)
    g = unary_union([poly([(-.165, .02), (.125, .02), (.065, .165), (-.115, .165)], [.0, .0, .045, .045]), rrect(-.245, -.115, .49, .165, (.04, .04, .07, .06))]) - poly([(-.115, .045), (-.030, .045), (-.030, .125), (-.085, .125)], .015) - poly([(.015, .045), (.085, .045), (.048, .125), (.015, .125)], .015)
    g = g - ell(-.13, -.115, .098) - ell(.13, -.115, .098) | ell(-.13, -.115, .066) | ell(.13, -.115, .066)
    a.mark(move(g, 0, -.02), "ink"); a.save()


def up_rail():
    a = icon("up_rail"); board(a, "round", "sign_brown", "cream")
    g = unary_union([rrect(-.235, -.07, .17, .25, .015), rrect(-.265, .155, .230, .058, .02), rrect(-.10, -.07, .325, .165, (.01, .02, .07, .01)), poly([(.090, .05), (.150, .05), (.180, .215), (.060, .215)], .015), ell(.0, .09, .050)]) - rrect(-.192, .040, .088, .080, .015)
    for x, y, r in ((-.140, -.130, .088), (.040, -.153, .065), (.180, -.153, .065)): g = (g - ell(x, y, r + .026)) | ell(x, y, r)
    a.mark(move(grow(g, .93), .012, -.022), "cream"); a.save()


def up_water():
    a = icon("up_water"); board(a, "diamond", "#19a7b8")
    a.mark(poly([(-.225, -.015), (.245, -.015), (.150, -.145), (-.140, -.145)], [.015, .015, .04, .04]), "white"); a.mark(poly([(.025, .305), (.025, .022), (.190, .022)], .015) | poly([(-.025, .245), (-.025, .022), (-.150, .022)], .015), "white")
    a.mark(stroke([(-.130 + i * .0065, -.222 + .021 * math.sin(.35 + i * .40)) for i in range(41)], .044, smooth=False), "white")
    a.save()


def up_runway():
    a = icon("up_runway"); board(a, "round", "orange")
    g = unary_union([stroke([(0, -.24), (0, .0), (0, .255)], [.05, .105, .095, .05]), poly([(-.0, .105), (.285, -.065), (.285, -.135), (.0, -.045), (-.285, -.135), (-.285, -.065)], [.0, .03, .02, .0, .02, .03]), poly([(0, -.135), (.115, -.215), (.115, -.265), (0, -.225), (-.115, -.265), (-.115, -.215)], [.0, .015, .015, 0, .015, .015])])
    a.mark(move(grow(turn(g, -42), .95), .012, -.012), "white"); a.save()


def up_stars():
    a = icon("up_stars"); board(a, "diamond", "indigo")
    T = lambda g: turn(g, 18); p = ell(-.0, -.0, .150); r = ell(0, 0, .275, .085) - ell(0, 0, .215, .040)
    a.mark(p, "butter"); a.mark(T(puff(ell(0, 0, .275, .085), .022) - ell(0, 0, .197, .022)) - (p & T(rrect(-.5, .0, 1, .5, 0))), "indigo"); a.mark(T(r) - (p & T(rrect(-.5, .0, 1, .5, 0))), "white")
    a.mark(star(.108, .212, 4, .066, .025, 0, .006), "white"); a.mark(star(-.118, -.200, 4, .056, .021, 0, .006), "white")
    a.save()


def more(a, x=.275, y=-.215):
    """The green arrow on every "worth more" row."""
    g = move(poly([(0, .200), (.185, .010), (.085, .010), (.085, -.195), (-.085, -.195), (-.085, .010), (-.185, .010)], [.03, .04, .015, .035, .035, .015, .04]), x, y)
    over(a, g, .048); a.add(g, "#5fe070", shade=.035, line=False); a.mark(stroke([(x - .085, y + .050), (x - .012, y + .125)], .026, .034), "white", .9)


def _baguette(a, x, y, L, rot, bite=False):
    F = lambda g: move(turn(g, rot), x, y); h = L / 2
    g = blob([(-h, .0), (-h * .80, .078), (-h * .35, .108), (h * .35, .108), (h * .80, .078), (h, .0), (h * .80, -.072), (h * .35, -.098), (-h * .35, -.098), (-h * .80, -.072)])
    if bite: teeth = ell(h * .98, .060, .115) | ell(h, -.060, .080); g = _fix(g - teeth)
    over(a, F(g), .036); a.add(F(g), "#eda550", shade=.045)
    if bite: a.mark(F(puff(teeth, .070) & puff(g, -.004)), "#fff0c8"); edge(a, F(g))
    for t in (-.56, -.14, .28) if bite else (-.52, -.06, .40): a.mark(F(stroke([(t * h - .035, -.045), (t * h + .075, .070)], [.026, .060, .026]) & puff(g, -.012)), "#ffe3a6")


def val_bike():
    """Longer baguettes. One end is missing. Nobody saw anything."""
    a = icon("val_bike")
    _baguette(a, -.02, -.285, .84, 3); _baguette(a, -.04, -.045, .82, -5); _baguette(a, -.05, .195, .84, 8, True)
    more(a, .285, -.195); a.save()


def val_road():
    a = icon("val_road"); O = "orange"
    for i, y in enumerate((-.43, -.315, -.20)): a.add(rrect(-.40 + i * .012, y, .62 - i * .024, .105, .045), shadow(O, .7) if i % 2 == 0 else O, shade=.02)
    b = poly([(-.31, -.105), (.13, -.105), (-.025, .43), (-.155, .43)], [.02, .02, .055, .055]); a.add(b, O, shade=False, line=False)
    a.mark(poly([(-.5, .03), (.3, .03), (.3, .18), (-.5, .18)], 0) & b, "white"); a.mark(b - move(b, -.045, .05), shadow(O, 1.1), .5); edge(a, b); a.mark(stroke([(-.195, -.02), (-.130, .33)], .045, .03), "white", .7)
    more(a); a.save()


def val_rail():
    """The suitcase with the stickers."""
    a = icon("val_rail"); T = lambda g: turn(g, 6)
    a.add(T(stroke([(-.220, .16), (-.205, .345), (.055, .345), (.070, .16)], .085)), "amber", shade=.02)
    g = a.add(T(rrect(-.475, -.375, .80, .595, .11)), "teal", shade=.07)
    for x, y in ((-.475, .22), (.325, .22), (-.475, -.375)): a.mark(T(ell(x, y, .185)) & g, "amber"); a.mark(T(ring(x, y, .185, .030)) & g, "ink")
    edge(a, g); s = T(ell(-.175, -.085, .170)); a.add(s, "cream", shade=False, line=.026); k = puff(s, -.034); a.mark(k, "sky")
    a.mark(T(poly([(-.42, -.30), (-.185, .030), (-.09, -.09), (-.03, -.04), (.12, -.30)], .02)) & k, "grape")
    more(a, .295, -.230); a.save()


def val_water():
    """The rubber duck. He's the captain."""
    a = icon("val_water"); Y = "taxi"; C = lambda g: turn(g, 7, (-.02, .25))
    with a.group(): a.add(blob([(-.455, .060), (-.33, -.005), (-.18, -.06), (-.02, -.06), (.16, -.04), (.31, -.10), (.345, -.23), (.26, -.36), (.04, -.42), (-.18, -.415), (-.35, -.33), (-.45, -.16)]), Y); a.add(ell(.060, .070, .240, .230), Y)
    a.add(blob([(.245, .095), (.35, .110), (.480, .075), (.485, .020), (.42, -.020), (.31, -.030), (.235, -.005)]), "orange", shade=.025)
    a.add(C(blob([(-.165, .275), (-.225, .365), (-.11, .460), (.10, .465), (.245, .395), (.205, .275)])), "white", shade=.04)
    a.add(C(blob([(.05, .225), (.22, .235), (.375, .175), (.355, .130), (.22, .145), (.05, .165)])), "coal", shade=False)
    a.add(C(poly([(-.170, .200), (.205, .180), (.210, .300), (-.175, .315)], .025)), "navy", shade=.02); a.add(C(ell(.020, .252, .060)), "gold", shade=False, line=.024)
    a.add(ell(.130, .065, .066, .074), "white", shade=False, line=.024); a.mark(ell(.152, .058, .040, .050), "ink")
    a.mark(stroke([(-.395, -.055), (-.385, -.155)], .036), "white", .85); a.mark(stroke([(-.28, -.17), (-.16, -.265), (.0, -.270)], [.02, .045, .02]), shadow(Y, 1.2))
    more(a, .300, -.245); a.save()


def val_runway():
    """The pilot's hat. Confidence, in hat form."""
    a = icon("val_runway"); T = lambda g: turn(g, 6); N = "#4468e0"
    a.add(T(blob([(-.31, -.10), (-.335, -.235), (-.20, -.365), (.0, -.415), (.20, -.365), (.335, -.235), (.31, -.10), (0, -.14)])), "#3c4383", shade=.035); a.mark(T(stroke([(-.255, -.245), (-.145, -.325), (-.01, -.355)], [.02, .050, .02])), "#a9b4f2")
    crown = a.add(T(blob([(-.485, .215), (-.40, .330), (-.20, .375), (0, .435), (.20, .375), (.40, .330), (.485, .215), (.36, .06), (.31, -.03), (0, -.08), (-.31, -.03), (-.36, .06)])), N, shade=.07)
    a.mark(T(blob([(-.49, .215), (-.40, .345), (-.20, .395), (0, .455), (.20, .395), (.40, .345), (.49, .215), (.24, .275), (0, .330), (-.24, .275)])) & crown, light(N, 1.6)); edge(a, crown)
    b = T(blob([(-.315, .035), (-.16, -.015), (0, -.032), (.16, -.015), (.315, .035), (.31, -.120), (.16, -.172), (0, -.190), (-.16, -.172), (-.31, -.120)]))
    a.add(b, "#2b3a8c", shade=False); a.mark(T(stroke([(-.34, -.050), (-.16, -.105), (0, -.122), (.16, -.105), (.34, -.050)], .058) & rrect(-1, -1, 1.24, 2, 0)) & b, "gold"); edge(a, b)
    wings = unary_union([poly([(s * .02, .215), (s * .20, .235), (s * .335, .290), (s * .275, .190), (s * .225, .175), (s * .200, .115), (s * .145, .105), (s * .02, .055)], [0, .05, .022, .02, .004, .022, .004, 0]) for s in (-1, 1)] + [ell(0, .135, .105)])
    a.add(T(wings), "gold", shade=.022, line=.030); a.mark(T(ell(0, .135, .056)), "shell")                                                    # all one piece: two wings and a dot look like a scowl
    a.mark(T(stroke([(-.415, .215), (-.345, .290), (-.235, .325)], [.02, .040, .02])), "white", .9)
    more(a, .300, -.235); a.save()


def val_stars():
    """The tiny planet. Somebody lives there, and they're late too."""
    a = icon("val_stars"); c, r = (-.06, -.075), .285; B, R = "#35cdbd", "#ff8dbd"; T = lambda g: turn(g, 18, c); H = lambda g: turn(g, 5, (-.06, .2))
    a.add(H(rrect(-.160, .165, .20, .20, .01)), "cream", shade=.02, line=.028); a.mark(H(rrect(-.094, .232, .066, .066, .012)), "ink"); a.add(H(poly([(-.235, .320), (-.06, .475), (.115, .320)], .03)), "red", shade=.025, line=.028)
    ball = a.add(ell(*c, r), B, shade=.07); a.mark(T(stroke([(-.45, .055), (-.10, .090), (.10, .055), (.40, .085)], .055)) & ball, light(B, 1.4)); edge(a, ball)
    glint(a, *c, r - .065, 125, 168, .050, dot=False); band = _fix(T(ell(*c, .485, .165) - ell(*c, .345, .070)) - (puff(ball, .016) & T(rrect(-1, c[1], 2, 1, 0))))
    over(a, band, .03); a.add(band, R, shade=False, line=False); a.mark(band & T(ell(*c, .415, .115) - ell(*c, .345, .070)), light(R, 1.3))
    more(a, .300, -.245); a.save()


# ---- nodes of the Shell ---------------------------------------------------------------------------
def nd_whorl():
    """The first whorl, with its stripes."""
    a = icon("nd_whorl"); n = 160; C = []; W = []
    for i in range(n):
        t = i / (n - 1); u = math.radians(-35 + t * 640); r = .012 + .318 * t; C.append((math.cos(u) * r, math.sin(u) * r)); W.append(.070 + .135 * t)
    g = stroke(C, W, smooth=False); C = np.array(C); W = np.array(W)[:, None]; T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); N = np.stack([-T[:, 1], T[:, 0]], 1)
    R = math.degrees(math.atan2(T[-1][1], T[-1][0])) - 90; end = lambda q: move(turn(q, R), *C[-1]); g = _fix(g - end(rrect(-.13, 0, .26, .2, 0)))          # cut the end off square: that is the doorway
    a.add(g, "shell", shade=False, line=False); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]); at = .10
    while at < L[-1] - .09:                                          # stripes across the band, wider as it grows
        w = .042 + .055 * at / L[-1]; I = np.where((L >= at) & (L <= at + w))[0]
        if len(I) > 1: a.mark(_fix(Polygon([*(C[I] + N[I] * .47 * W[I]), *(C[I] - N[I] * .47 * W[I])[::-1]])) & g, "#ffcf9c")
        at += w * 2.2
    a.mark(g - move(g, -.024, .032), shadow("shell", 1), .85); edge(a, g)
    a.add(end(ell(0, 0, .125, .062)), "cream", shade=False); a.add(end(ell(0, 0, .073, .026)), "#4b2358", shade=False, line=False)
    a.save()


def nd_look():
    """Left. Right. Both at once, to save time."""
    a = icon("nd_look"); S = "snail"
    a.add(blob([(-.185, -.43), (-.205, -.30), (-.275, -.14), (-.23, .04), (.0, .10), (.23, .04), (.275, -.14), (.205, -.30), (.185, -.43), (.0, -.42)]), S, shade=.06)
    for s in (-1, 1):
        a.mark(ell(s * .185, -.195, .050, .034), "coral", .6)
        a.add(ell(s * .225, .165, .240, .270), "white", shade=.05); x = s * .350
        a.mark(ell(x, .160, .105, .145) & ell(s * .225, .165, .224, .254), "ink"); a.mark(ell(x - .030, .222, .040, .046), "white")
    a.mark(stroke([(-.085, -.235), (-.02, -.272), (.05, -.262), (.095, -.215)], [.02, .044, .044, .02]), "ink")
    a.save()


def nd_tail():
    """Tailgaters: there is always one right behind, even uphill."""
    a = icon("nd_tail"); r = 30; c, q = math.cos(math.radians(r)), math.sin(math.radians(r))
    for d, z, color in ((.0, .66, "sky"), (-.565, .58, "red")): car(a, d * c, d * q, z, color, rot=r, tall=1.25)
    a.save()


def nd_lucky():
    """Good manners: the press that counts twice."""
    a = icon("nd_lucky"); glove(a, lambda g: move(grow(turn(g, 12), .84), -.12, -.08))
    g = letters("×2", .215, .085, .46, "Lilita", spacing=-.015); g = puff(g, .006); over(a, g, .045); a.add(g, "gold", shade=.022, line=False)
    a.save()


def nd_paint():
    """Wet paint, in the three colours of the puddle."""
    a = icon("nd_paint"); g = ell(-.04, .04, .26, .215) | ell(.10, -.05, .21, .18)
    for x, y, w, r in ((-.285, .330, .13, .082), (.035, .385, .09, .052), (.235, .235, .20, .100), (.425, .010, .085, .060), (.330, -.215, .12, .078), (.075, -.395, .085, .066), (-.175, -.265, .20, .090), (-.415, -.060, .12, .072)): g = g | stroke([(0, 0), (x, y)], .20, w) | ell(x, y, r)
    a.add(_fix(puff(puff(_fix(g), .055), -.055)), "#ff62ab", shade=.065)
    for x, y, r, c in ((.385, .370, .070, "#35c8f2"), (-.380, -.372, .066, "#ffd93b")): a.add(ell(x, y, r), c, shade=.02, line=False)
    glint(a, -.03, .05, .175, 108, 170, .062); a.save()


def nd_scenic():
    a = icon("nd_scenic"); c = (-.14, .15)
    for t in (56, 98, 140, 182, 224): u = math.radians(t); a.add(stroke([(c[0] + math.cos(u) * .235, c[1] + math.sin(u) * .235), (c[0] + math.cos(u) * .315, c[1] + math.sin(u) * .315)], .066), "orange", shade=False, line=False)
    a.add(ell(*c, .205), "gold", shade=.04); glint(a, *c, .140, 112, 165, .042, dot=False)
    a.add(rrect(.055, -.45, .115, .79, .03), "brown", shade=.02)
    a.add(poly([(-.10, .025), (.335, .025), (.445, .125), (.335, .225), (-.10, .225)], [.03, .03, .03, .03, .03]), "cream", shade=.03)
    a.add(poly([(.305, -.265), (-.135, -.265), (-.245, -.165), (-.135, -.065), (.305, -.065)], [.03, .03, .03, .03, .03]), "cream", shade=.03)
    a.mark(rrect(.0, .097, .24, .055, .02) | rrect(-.06, -.192, .24, .055, .02), "ink", .85)
    a.save()


def nd_pigeon():
    """Works here. Not impressed."""
    a = icon("nd_pigeon"); G, N, L, D = "#a3b6de", "#8391d2", "#d3def6", "#4f5488"
    for x in (-.02, .13): a.add(stroke([(x, -.22), (x + .01, -.40), (x + .085, -.41)], .060, smooth=False), "coral", shade=False, line=False)
    a.add(poly([(.310, .340), (.535, .235), (.530, .190), (.315, .150)], [.02, .03, .03, .02]), "#ffa66e", shade=.03)
    body = blob([(-.46, -.03), (-.28, .05), (-.08, .10), (.03, .22), (.09, .37), (.21, .435), (.33, .37), (.36, .22), (.33, .06), (.355, -.08), (.28, -.24), (.08, -.315), (-.14, -.28), (-.30, -.155)])
    a.add(body, G, shade=.075); a.mark(body & blob([(-.06, .17), (.10, .13), (.42, .12), (.6, .3), (.4, .6), (.0, .6), (-.1, .4)]), N)
    zig = lambda y, h: Polygon([(-.1, y + h), (.55, y + h)] + [(.55 - .65 * i / 8, y - (.0 if i % 2 else .045)) for i in range(9)])                   # the collar: two zigzag bands
    a.mark(_fix(zig(.035, .12)) & body, "grape"); a.mark(_fix(zig(.115, .09)) & body, "#4fc3a6"); edge(a, body)
    w = blob([(-.40, -.055), (-.16, .045), (.04, .0), (.105, -.10), (.0, -.205), (-.16, -.20)]); a.add(w, L, shade=.035, line=False)
    for x in (-.215, -.085): a.mark(stroke([(x, .08), (x + .035, -.06), (x + .005, -.24)], .058) & w, D)
    edge(a, w); e = ell(.205, .285, .084); a.add(e, "orange", shade=False, line=.026); a.mark(ell(.226, .258, .038), "ink"); a.mark(e & rrect(0, .300, .5, .2, 0), shadow(N, .8)); a.mark(rrect(.116, .287, .178, .026, .01), "ink")
    a.save()


def nd_coffee():
    """Coffee for pigeons: see the footprint."""
    a = icon("nd_coffee"); T = lambda g: turn(g, -6)
    a.add(T(poly([(-.265, .19), (.265, .19), (.190, -.43), (-.190, -.43)], [.01, .01, .06, .06])), "cream", shade=.06)
    a.add(T(poly([(-.285, .085), (.285, .085), (.245, -.270), (-.245, -.270)], .03)), "brown", shade=.05)
    a.mark(T(unary_union([stroke([(0, -.145), (math.sin(math.radians(t)) * .185, -.145 + math.cos(math.radians(t)) * .185)], .055) for t in (-40, 0, 40)] + [stroke([(0, -.145), (0, -.215)], .055)])), "cream")
    a.add(T(poly([(-.235, .23), (.235, .23), (.205, .375), (-.205, .375)], [.0, .0, .04, .04])), "coral", shade=.03); a.add(T(rrect(-.315, .145, .63, .115, .045)), "coral", shade=.03)
    a.mark(T(stroke([(-.245, .210), (-.06, .210)], .034)), "white", .85); a.mark(T(rrect(.03, .318, .11, .036, .015)), "ink")
    a.save()


def nd_reach():
    """Wide load: things come to you."""
    a = icon("nd_reach"); T = lambda g: turn(g, -35, (0, 0)); box = rrect(-.6, -.6, 1.2, .80, 0)
    u = stroke([(-.215, .40), (-.215, -.06), (-.150, -.220), (0, -.285), (.150, -.220), (.215, -.06), (.215, .40)], .205) & box
    a.add(T(u), "red", shade=.06); t = u & rrect(-.6, .055, 1.2, .3, 0); a.add(T(t), "white", shade=.035)
    a.mark(T(stroke([(-.262, -.02), (-.235, -.160), (-.160, -.245)], [.02, .048, .02])), "white", .9)
    for x, d in ((-.215, -.055), (.215, .055), (0, 0)): a.add(T(stroke([(x * 1.0 + d * .4, .285 if x else .200), (x * 1.0 + d * 1.6, .395 if x else .330)], .066)), "sky", shade=False, line=False)
    a.save()


def bloom(a, x, y, r, color, mid="gold", n=5, rot=0):
    g = _fix(unary_union([ell(x + math.cos(math.radians(90 + rot + i * 360 / n)) * r * .56, y + math.sin(math.radians(90 + rot + i * 360 / n)) * r * .56, r * .47) for i in range(n)] + [ell(x, y, r * .5)]))
    over(a, g, .032); a.add(g, color, shade=.03, line=False); a.add(ell(x, y, r * .34), mid, shade=False, line=.024)


def nd_cart():
    """Mabel's flower cart."""
    a = icon("nd_cart"); W = "#e2a05c"; n = 7; w = .98 / n; q, r = (-.13, -.315), .150
    a.add(rrect(-.40, -.14, .80, .40, 0), "#6d2f5a", shade=False)                                                                              # the shade under the awning
    for x in (-.405, .340): a.add(rrect(x, -.14, .065, .40, .01), W, shade=False, line=.026)
    for x, y, z, c, m in ((-.195, -.010, .135, "butter", "orange"), (.195, -.010, .135, "lilac", "gold"), (0, .015, .155, "white", "gold")): bloom(a, x, y, z, c, m, 5, 10)
    for i in range(n):
        x = -.49 + i * w; g = Polygon([(x, .215), (x * .80, .435), ((x + w) * .80, .435), (x + w, .215)]).union(ell(x + w / 2, .218, w / 2, .060)); a.add(g, "rose" if i % 2 == 0 else "cream", shade=False, line=.022)
    a.mark(stroke([(-.335, .385), (-.22, .390)], .032), "white", .85)
    tub = a.add(poly([(-.455, -.095), (.455, -.095), (.395, -.300), (-.395, -.300)], [.04, .04, .06, .06]), W, shade=.05); a.mark(stroke([(-.5, -.195), (.5, -.195)], .024) & puff(tub, -.012), "#b4693c")
    g = ell(*q, r); over(a, g, .036); a.add(g, "brown", shade=.03, line=False); a.add(ell(*q, r * .62), "butter", shade=False, line=.024)
    for t in (10, 70, 130): a.mark(turn(rrect(q[0] - r * .6, q[1] - .014, r * 1.2, .028, 0), t, q), "ink")
    a.mark(ell(*q, .035), "ink"); a.save()


def signal(a, x, y, s, lamps):
    """A signal head, all the others dark. x: middle, y: bottom, s: width."""
    r = s * .335; g = rrect(x - s / 2, y, s, s * (.30 + .655 * lamps), s * .24); over(a, g, .036); a.add(g, "sign_yellow", shade=s * .10, line=False)
    for i in range(lamps):
        cy = y + s * (.48 + i * .655); a.add(ell(x, cy, r), "ink", shade=False, line=False); a.add(ell(x, cy, r * .84), "#7a2a4a" if i else "#3fe07a", shade=False if i else r * .22, line=False)
        if not i: a.mark(ell(x - r * .04, cy + r * .06, r * .48), "#b4ffc6", .85)
    return g


def nd_wave():
    """Green wave: three signals in a row, and for once they agree."""
    a = icon("nd_wave"); signal(a, .390, -.125, .190, 3); signal(a, .145, -.260, .265, 3); signal(a, -.215, -.45, .410, 3)
    a.mark(stroke([(-.378, .10), (-.378, .36), (-.325, .418)], [.02, .032, .02]), "white", .85); a.save()


def nd_foot():
    """Lead foot: the boot really is made of lead, and the button gives way."""
    a = icon("nd_foot"); C = "#c3cbe6"; B = lambda g: move(grow(g, .76), -.015, .095)
    a.add(rrect(-.47, -.475, .94, .165, .06), "sign_yellow", shade=.045); a.mark(stroke([(-.40, -.375), (-.28, -.375)], .03), "white", .8)
    a.add(blob([(-.345, -.335), (-.440, -.250), (-.430, -.125), (-.335, -.065), (-.20, -.125), (.0, -.160), (.20, -.125), (.335, -.065), (.430, -.125), (.440, -.250), (.345, -.335), (.0, -.345)]), "orange", shade=.05)
    a.mark(stroke([(-.405, -.235), (-.395, -.155), (-.345, -.115)], [.02, .042, .02]), "white", .9)
    leg = B(blob([(-.285, .42), (-.270, .14), (-.32, -.06), (-.345, -.21), (.0, -.22), (.385, -.22), (.410, -.08), (.30, .04), (.14, .10), (.080, .22), (.085, .42)])); sole = B(poly([(-.385, -.195), (.440, -.195), (.450, -.335), (.15, -.335), (.115, -.295), (-.045, -.295), (-.08, -.375), (-.385, -.375)], [.04, .05, .05, .02, .02, .02, .03, .04]))
    over(a, leg | B(rrect(-.385, -.375, .83, .18, .04)), .03); a.add(leg, C, shade=.06); a.mark(B(poly([(.10, -.30), (.23, -.30), (.36, .2), (.23, .2)], 0)) & puff(leg, -.012), light(C), .9)
    a.add(B(rrect(-.335, .370, .475, .135, .05)), light(C, .9), shade=.025); a.add(sole, "coal", shade=.03)
    for x, y in ((.010, .265), (.035, .150), (.115, .060)): a.mark(B(stroke([(x - .070, y + .005), (x + .080, y + .050)], .062)), "coral")
    a.mark(B(stroke([(-.220, .27), (-.220, .08)], .060, .035)), "white", .9)
    a.save()


def nd_sweep():
    a = icon("nd_sweep"); T = lambda g: turn(g, -38, (0, -.1)); G = "gold"
    a.add(T(rrect(-.045, -.05, .090, .62, .04)), "brown", shade=.02)
    b = poly([(-.135, -.115), (.135, -.115), (.27, -.45), (.14, -.475), (.0, -.46), (-.14, -.475), (-.27, -.45)], [.0, .0, .04, .03, .03, .03, .04]); a.add(T(b), G, shade=.055)
    for x, u in ((-.075, -.135), (.0, .0), (.075, .135)): a.mark(T(stroke([(x, -.19), (u, -.425)], [.02, .032, .02])), "ink")
    a.add(T(rrect(-.160, -.155, .32, .155, .05)), "red", shade=.035); a.mark(T(stroke([(-.105, -.045), (.02, -.045)], .032)), "white", .85)
    for x, y, r in ((.165, -.415, .075), (.300, -.365, .098), (.415, -.430, .060)): a.add(ell(x, y, r), "cream", shade=.02, line=False)
    a.save()


def nd_mole():
    """Mole on the inside, on his way out through a manhole."""
    a = icon("nd_mole", size=.955); M, Z, P, S = "#97634f", "#dcae8d", "#ff97a8", "#8790b4"; y0 = -.300; U = lambda g: move(g, 0, .03); front = rrect(-1, -1, 2, 1.02 + y0, 0)
    out, hole = ell(0, y0, .495, .195), ell(0, y0 + .018, .410, .135); iron = _fix(out - hole)
    def rim(g): a.mark(g, S); a.mark(g & (out - move(out, -.020, .032)), shadow(S)); a.mark(g & ell(0, y0 + .018, .440, .160), light(S, 1.6))
    a.add(out, S, shade=False, line=False); rim(iron); lip = _fix(puff(hole, .016) - puff(hole, -.016)); a.mark(hole, "#1c1030"); a.mark(lip, "ink")
    body = U(blob([(-.215, -.40), (-.285, -.12), (-.272, .06), (-.250, .17), (.0, .27), (.250, .17), (.272, .06), (.285, -.12), (.215, -.40)])); a.add(body & (hole | rrect(-1, y0, 2, 2, 0)), M, shade=.06)
    for s in (-1, 1): a.add(U(ell(s * .130, .030, .092, .100)), "white", shade=False, line=.026); a.mark(U(ell(s * .130 + .030, .022, .046, .056)), "ink"); a.mark(U(ell(s * .130 + .012, .050, .016)), "white")
    a.add(U(blob([(-.165, -.155), (-.115, -.055), (.0, -.020), (.115, -.055), (.165, -.155), (.09, -.225), (-.09, -.225)])), Z, shade=.03, line=.026); a.add(U(ell(0, -.060, .088, .066)), P, shade=False, line=.026); a.mark(U(ell(-.026, -.040, .024, .015)), "white", .9)
    a.add(U(_fix(ell(0, .170, .275, .265) & rrect(-.5, .17, 1, .5, 0))), "taxi", shade=.05); a.add(U(rrect(-.350, .115, .70, .105, .048)), "taxi", shade=.025)
    a.mark(U(rrect(-.048, .215, .096, .225, .03)), light("taxi", 1.2)); a.mark(U(arc(0, .18, .195, 158, 118, .046, .185, True)), "white", .9)
    rim(iron & front); a.mark(lip & front, "ink")
    for s in (-1, 1):
        g = move(blob([(s * .130, -.060), (s * .135, .050), (s * .225, .093), (s * .315, .060), (s * .325, -.050), (s * .230, -.095)]), 0, -.385); over(a, g, .03); a.add(g, P, shade=.02, line=False)
        for x in (.195, .262): a.mark(stroke([(s * x, -.475), (s * x, -.412)], .026), "ink")
    a.save()


def nd_toll():
    """Toll pass."""
    a = icon("nd_toll"); T = lambda g: turn(g, 10); card = rrect(-.45, -.30, .90, .60, .09); g = card - ell(.195, .30, .062) - ell(.195, -.30, .062)
    a.add(T(g), "blue", shade=False); a.mark(T(card - move(card, -.041, .055)), shadow("blue")); st = g & rrect(.195, -.5, .5, 1, 0); a.mark(T(st), "white")
    for y in (-.36, -.13, .10, .33): a.mark(T(poly([(.18, y - .10), (.18, y + .015), (.48, y + .135), (.48, y + .02)], 0) & st), "red")
    edge(a, T(g)); a.mark(T(rrect(.180, -.225, .030, .45, .01)), "ink")
    c = T(ell(-.130, .0, .195)); a.add(c, "gold", shade=.04); q = c.centroid; a.mark(ring(q.x, q.y, .135, .030), shadow("gold", .9)); glint(a, q.x, q.y, .165, 112, 165, .034, dot=False)
    a.mark(T(stroke([(-.395, .20), (-.395, .02)], .036, .03)), "white", .8); a.save()


def sprout(a, x, y, s):
    """The currency again, very small: collar, heart, two leaves. s: size."""
    F = lambda g: move(grow(g, s), x, y); P = lambda *p: F(Point(*p)).coords[0]
    g = F(frill([(0, .372), (-.25, .297), (-.367, .07), (-.32, -.18), (0, -.30), (.32, -.18), (.367, .07), (.25, .297)], .07, 9, phase=.2)); over(a, g, .032); shaded(a, g, "#98dd42", "#4fae4c", .075 * s)
    a.mark(F(ell(0, .02, .25, .27)), "#d2f76c"); a.mark(F(stroke([(.0, -.30), (.0, .20)], .13, .06)), "#fcfeea")
    for q in (-1, 1): a.mark(F(stroke([(0, -.08), (q * .15, .12)], .07, .04)), "#fcfeea"); a.mark(stroke([P(q * .44, .20), P(q * .24, -.06), P(q * -.02, -.33)], .028) & g, "ink")


def nd_glove():
    """Glove compartment. For once there is a glove in it, and some lettuce for later."""
    a = icon("nd_glove"); C = "#f0705f"
    a.add(poly([(-.47, -.13), (.47, -.13), (.47, .30), (.40, .43), (-.40, .43), (-.47, .30)], [.08, .08, .06, .08, .08, .06]), C, shade=.05)
    a.add(rrect(-.365, -.06, .73, .385, .07), "#4a2a63", shade=False); sprout(a, -.120, .078, .52)
    a.add(poly([(-.375, -.045), (.375, -.045), (.430, -.36), (.365, -.44), (-.365, -.44), (-.430, -.36)], [.02, .02, .05, .05, .05, .05]), "#ffa48e", shade=.05); a.add(rrect(-.215, -.350, .17, .080, .035), "chrome", shade=.015, line=.026)
    h = _fix(puff(puff(unary_union([rrect(.065, -.02, .235, .22, .06), stroke([(.105, .0), (.095, -.205)], .092), stroke([(.185, .0), (.187, -.250)], .092), stroke([(.265, .0), (.278, -.205)], .092), stroke([(.275, .12), (.350, .035), (.365, .0)], .088)]), .012), -.012))
    over(a, h, .038); a.add(h, "white", shade=.03, line=False)
    for x, d in ((.141, -.004), (.229, .004)): a.mark(stroke([(x, -.045), (x + d, -.225)], [.020, .032]), "ink")
    a.mark(stroke([(-.410, .18), (-.410, .28), (-.370, .355)], [.02, .04, .02]), "white", .8)
    a.save()


def nd_idle():
    """Already idling."""
    a = icon("nd_idle"); car(a, .120, -.42, .70, "mint", sleepy=True, tall=1.1)
    for x, y, r in ((-.320, -.290, .105), (-.430, -.195, .072)): a.add(ell(x, y, r), "fog", shade=.02, line=False)
    for t, x, y, z, r in (("Z", .010, .215, .24, -8), ("Z", .215, .255, .34, 8)): g = turn(puff(letters(t, x, y, z, "Lilita"), .006), r, (x, y)); a.add(g, "white", shade=.016, line=False)
    a.save()


def nd_carpool():
    """Carpool, taken literally."""
    a = icon("nd_carpool"); a.add(rrect(-.20, -.22, .40, .42, 0), "ink", shade=False, line=False)
    car(a, .0, -.43, .70, "red", cabin=False); car(a, .025, -.135, .64, "taxi", rot=-3, cabin=False); car(a, -.030, .130, .58, "sky", rot=5); a.save()


def nd_bender():
    """A friendly nudge."""
    a = icon("nd_bender"); a.add(rrect(-.24, .02, .48, .12, 0), "ink", shade=False, line=False)
    for s, c in ((-1, "red"), (1, "sky")):
        X = lambda P: [(s * x, y) for x, y in P]
        a.add(poly(X([(.47, -.33), (.065, -.33), (.050, -.08), (.125, -.005), (.265, .025), (.365, .245), (.47, .245)]), [.04, .05, .07, .06, .03, .05, .04]), c, shade=.04)
        a.add(poly(X([(.47, .045), (.335, .045), (.400, .180), (.47, .180)]), [.01, .02, .03, .01]), "glass", shade=False, line=.026)
        a.add(ell(s * .114, -.105, .056, .075), "butter", shade=False, line=.026); a.add(poly(X([(.012, -.235), (.235, -.235), (.235, -.345), (.012, -.345)]), [.05, .03, .03, .05]), "chrome", shade=.025)
        a.add(ell(s * .365, -.335, .115), "coal", shade=False); a.mark(ell(s * .365, -.335, .050), "chrome")
    st = star(0, .215, 8, .265, .155, 6, .02); over(a, st, .04); a.add(st, "gold", shade=.04, line=False); a.mark(star(0, .215, 8, .145, .085, 6, .01), "white"); a.save()


def nd_sink():
    """Sinkhole. The car is fine. The car is thinking."""
    a = icon("nd_sink"); a.add(rrect(-.48, -.47, .96, .47, .13), "#8c90b2", shade=.045)
    h = blob([(-.385, -.245), (-.315, -.135), (-.13, -.085), (.10, -.080), (.315, -.135), (.395, -.255), (.29, -.355), (.06, -.400), (-.19, -.390), (-.33, -.335)]); a.add(h, "#2a1745", shade=False, line=False)
    a.mark(h - move(h, .0, -.080), "#cf8f5c"); a._p().ops.append(("edge", h, "ink", .045))
    car(a, -.225, .020, .80, "red", rot=-74, tall=1.05, clip=_fix(rrect(-1, -.245, 2, 2, 0) | puff(h, -.03)))
    a.save()


def nd_right():
    """Right of way. It is green. It is really green."""
    a = icon("nd_right")
    for t in (-32, 0, 32):
        for s in (-1, 1): u = math.radians(t); a.add(stroke([(s * math.cos(u) * .375, -.185 + math.sin(u) * .375), (s * math.cos(u) * .470, -.185 + math.sin(u) * .470)], .070), "#7df7a0", shade=False, line=False)
    a.add(rrect(-.265, -.445, .53, .89, .13), "sign_yellow", shade=.055)
    a.add(ell(0, .235, .150), "#7a2a4a", shade=False, line=.04); a.mark(arc(0, .235, .095, 112, 165, .030, taper=True), "white", .45)
    a.add(ell(0, -.170, .215), "#3fdc76", shade=.035, line=.04); a.mark(ell(-.005, -.165, .155), "#a2ffba", .75)
    g = _fix(unary_union([ell(-.030, -.145, .088), stroke([(-.155, -.262), (.070, -.258), (.098, -.165)], .050), stroke([(.092, -.17), (.070, -.085)], .026), stroke([(.102, -.17), (.130, -.090)], .026), ell(.068, -.080, .025), ell(.134, -.085, .025)])) - ring(-.030, -.145, .042, .022)
    a.mark(g, "#12503c")
    a.mark(stroke([(-.212, .20), (-.212, .335), (-.155, .392)], [.02, .04, .02]), "white", .9)
    a.save()


ALL = [ic_lettuce, ic_patience, ic_roadworks, ic_shell, ic_book, ic_flower, ic_citation, ic_gear,
       ic_sound_on, ic_sound_off, ic_music_on, ic_music_off, ic_lock, ic_check, ic_close, ic_star, ic_arrow, ic_home, ic_phone, ic_info, ic_hand,
       ic_walk, ic_wait, ic_save, ic_trash, ic_screen, ic_trophy, ic_heart,
       up_wait, up_rush, up_billboard, up_toll, up_plaza, up_bike, up_road, up_rail, up_water, up_runway, up_stars,
       val_bike, val_road, val_rail, val_water, val_runway, val_stars,
       nd_whorl, nd_look, nd_tail, nd_lucky, nd_paint, nd_scenic, nd_pigeon, nd_coffee, nd_reach, nd_cart, nd_wave, nd_foot, nd_sweep, nd_mole,
       nd_toll, nd_glove, nd_idle, nd_carpool, nd_bender, nd_sink, nd_right]


# ---- judging --------------------------------------------------------------------------------------
def judge(names, out, big=196, cols=8, labels=True):
    """Every icon large, then at 40 px on green, yellow, blue and cream, and at 28 px: the sizes the game uses."""
    import skia
    smp = skia.SamplingOptions(skia.FilterMode.kLinear, skia.MipmapMode.kLinear); f = skia.Font(skia.Typeface.MakeFromFile(os.path.join(FONTS, "Overpass-Bold.ttf")), 15)
    names = [n for n in names if os.path.exists(os.path.join(OUT, n, "main.png"))]
    w, h = big + 24, big + 24 + 56 + 44 + 24; rows = -(-len(names) // cols); s = skia.Surface(cols * w, rows * h); cv = s.getCanvas(); cv.clear(_paint("sign_green").getColor())
    def put(n, cx, cy, size):
        m = json.load(open(os.path.join(OUT, n, "meta.json")))
        for p in m["parts"]:
            im = skia.Image.open(os.path.join(OUT, n, p["name"] + ".png")).withDefaultMipmaps()
            cv.drawImageRect(im, skia.Rect.MakeXYWH(cx + (p["at"][0] + p["left"]) * size, cy - (p["at"][1] + p["top"]) * size, p["w"] * size, p["h"] * size), smp)
    for i, n in enumerate(names):
        x, y = i % cols * w, i // cols * h; cv.save(); cv.clipRect(skia.Rect.MakeXYWH(x, y, w, h))
        put(n, x + w / 2, y + 12 + big / 2, big); y1 = y + big + 24
        for j, c in enumerate(("sign_green", "sign_yellow", "sign_blue", "cream")):
            cv.drawRect(skia.Rect.MakeXYWH(x + j * w / 4, y1, w / 4, 100), _paint(c)); put(n, x + (j + .5) * w / 4, y1 + 28, 40); put(n, x + (j + .5) * w / 4, y1 + 76, 28)
        cv.drawRect(skia.Rect.MakeXYWH(x, y1 + 100, w, 24), _paint("ink"))
        if labels: cv.drawString(n, x + 8, y1 + 117, f, _paint("white"))
        cv.drawRect(skia.Rect.MakeXYWH(x, y, 1, h), _paint("ink", .35)); cv.restore()
    s.makeImageSnapshot().save(os.path.join(PREVIEWS, out + ".png"), skia.kPNG)


if __name__ == "__main__":
    draw(*ALL, sheet="sheet_icons", cols=11)
    judge([b.__name__ for b in ALL], "sheet_icons_small", cols=8)
