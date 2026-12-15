"""Fourteen flowers to pluck, the cart that sells them, and everything Otto went back home for.

Every flower exists twice. `daisy` is the one the player plucks: 'stem', ONE 'petal' (pivot at its base, pointing up; the
game turns copies of it around the anchor 'head') and 'centre', which covers the petal bases. `daisy_bloom` is the finished
sticker for the shop, the book and the bouquet.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *
from inkkit import _spline as spline

BG = "#f3e3cf"


# ---- tools ----------------------------------------------------------------------------------------
def lance(L, W, peak=.5, base=.2, point=1., bend=0., n=24):
    """A petal standing on (0,0) and pointing up, widest at `peak` of its length. point: .5 is a round tip, 1 a pointed one, 1.6 a needle."""
    L_, R_ = [], []
    for i in range(n + 1):
        t = i / n
        w = base + (1 - base) * math.sin(math.pi / 2 * t / peak) if t < peak else max(0., 1 - ((t - peak) / (1 - peak)) ** 2) ** point
        L_.append((bend * t * t - w * W / 2, t * L)); R_.append((bend * t * t + w * W / 2, t * L))
    return Polygon(L_ + R_[::-1]).buffer(0)


def place(g, x, y, ang=0, s=1.): return move(turn(grow(g, s), ang), x, y)


def spots(pts, x, y, ang=0, s=1.):
    """The same move as place(), for the points of a line."""
    c, q = math.cos(math.radians(ang)) * s, math.sin(math.radians(ang)) * s
    return [(x + c * u - q * v, y + q * u + c * v) for u, v in pts]


def blade(pts, w, peak=.42, n=19):
    """A leaf along a bent line: pointed at both ends, widest at `peak`."""
    k = math.log(.5) / math.log(peak)
    return stroke(pts, [max(.012, w * math.sin(math.pi * (i / (n - 1)) ** k) ** .85) for i in range(n)], n=12)


def leaf(a, pts, w, color="green", peak=.42, rib=.020, shade=None):
    """A leaf with its middle rib."""
    g = a.add(blade(pts, w, peak), color, shade=min(.05, w * .22) if shade is None else shade)
    if rib:
        a.line(along(pts, (.06, .3, .55, .80)), rib, shadow(color, 1.5))
    return g


def along(pts, ts):
    """Points on the smooth line through pts, at these fractions of its length."""
    c = LineString([tuple(q) for q in spline(pts, False, 40)]) if len(pts) > 2 else LineString(pts)
    return [c.interpolate(t, normalized=True).coords[0] for t in ts]


def woven(a, pts, w, color, line=.026, shade=.018, first=0):
    """A strand that crosses itself, over and under in turn: knots and loops. At a crossing only the two edges of the upper strand are
    inked, exactly as far as they lie on the lower one."""
    c = LineString([tuple(q) for q in spline(pts, False, 10)]); n = int(c.length / .012); P = [c.interpolate(i / n, normalized=True).coords[0] for i in range(n + 1)]
    P = [tuple(sum(q[d] for q in P[max(0, i - 3):i + 4]) / len(P[max(0, i - 3):i + 4]) for d in (0, 1)) for i in range(n + 1)]             # rounder bends
    g = a.add(stroke(P, w, smooth=False), color, shade=shade); hits = []; cuts = []
    for i in range(n):
        for j in range(i + 4, n):
            (x1, y1), (x2, y2), (x3, y3), (x4, y4) = P[i], P[i + 1], P[j], P[j + 1]; d = (x2 - x1) * (y4 - y3) - (y2 - y1) * (x4 - x3)
            if abs(d) < 1e-12: continue
            u = ((x3 - x1) * (y4 - y3) - (y3 - y1) * (x4 - x3)) / d; v = ((x3 - x1) * (y2 - y1) - (y3 - y1) * (x2 - x1)) / d
            if 0 <= u < 1 and 0 <= v < 1: hits += [(i, j), (j, i)]
    K = int(w * 3 / .012); hits.sort(); at = [i for i, _ in hits]; band = lambda p, q, W: LineString(P[max(0, p):q + 1]).buffer(W / 2, 8, cap_style="flat")
    for m, (i, j) in enumerate(hits):
        if m % 2 == first: continue
        p = max(i - K, (at[m - 1] + i) // 2 if m else 0); q = min(i + K, (i + at[m + 1]) // 2 if m + 1 < len(at) else n)                    # half way to the next crossing
        meet = band(p, q, w + line * 2) & band(j - K, j + K, w + .006); meet = min(meet.geoms, key=Point(P[i]).distance) if hasattr(meet, "geoms") else meet
        cuts.append((band(p, q, w + line) - band(p, q, w - line)) & meet)
    a.mark(g - (g - unary_union(cuts)).buffer(-.011, 8).buffer(.022, 8).buffer(-.011, 8), "ink")                                       # no steps where two lines meet


def within(g, d=.013): return g.buffer(-d)


def plug(a, most=.02, o=.05):
    """Fill the pinholes that the outline would leave between neighbours. Filling one can close the next, hence the rounds."""
    p = a._p()
    for _ in range(4):
        fat = p.sil.buffer(o, 12) | move(p.sil, o * .26, -o * .40).buffer(o, 12); small = [Polygon(r) for q in (fat.geoms if hasattr(fat, "geoms") else [fat]) for r in q.interiors if Polygon(r).area < most]
        if not small: return
        for h in small: h = h.buffer(o * 1.1); p.ops.insert(0, ("fill", h, "ink", 1.)); p.sil = p.sil.union(h)


def stalk(a, pts, w=.095, w2=None, color="leaf", shade=.022, plus=None):
    """plus: thorns and the like that grow out of the stem, as part of the same shape."""
    g = stroke(pts, w, w2 or w); a.add(g if plus is None else g | plus, color, shade=shade)
    a.mark(stroke([(x - w * .20, y) for x, y in pts], w * .20) & g, light(color, 1.1), .9)
    return g


JIG = (2.5, -3, 1, 3.5, -2, 0, -3.5, 2, 4, -1.5, 3, -2.5, 1.5, -.5, 2)
LEN = (1., .96, 1.03, .98, 1.02, .95, 1., 1.04, .97, 1.01, .99, 1.03, .96, 1.02, 1.)


def ring_of(n, rot=0, jig=1.): return [(i, rot - 360 * i / n + JIG[i % 15] * jig, 1 + (LEN[i % 15] - 1) * jig) for i in range(n)]


def alternate(q): return q[1::2] + q[0::2]


# ---- daisy ----------------------------------------------------------------------------------------
def _daisy_petal(): return blob([(-.035, 0), (-.075, .20), (-.112, .38), (-.098, .50), (-.045, .555), (.012, .540), (.060, .556), (.104, .49), (.112, .36), (.072, .18), (.035, 0)])


def _daisy_centre(a, x, y, r):
    a.add(ell(x, y, r, r * .95), "taxi", shade=r * .30)
    for u, v in ((-.1, .35), (.30, .28), (.12, -.08), (-.38, -.02), (-.16, -.40), (.42, -.18), (.16, -.46)): a.mark(ell(x + u * r, y + v * r, r * .075), "orange")
    a.mark(ell(x - r * .42, y + r * .46, r * .20, r * .12, 38), "white", .95)


def _ladybird(a, x, y, s=1., ang=0):
    """She does not care how many petals there are."""
    a.add(place(ell(.085, .030, .045, .042), x, y, ang, s), "night", shade=False, line=.016)
    b = a.add(place(blob([(-.10, -.02), (-.085, .06), (-.01, .105), (.07, .07), (.095, -.02)]), x, y, ang, s), "red", shade=.018 * s, line=.018)
    for u, v in ((-.045, .02), (.005, .065), (.04, .015)): a.mark(place(ell(u, v, .018), x, y, ang, s) & b, "ink")


def _ladybird_above(a, x, y, s=1., ang=0):
    P = lambda g: place(g, x, y, ang, s)
    a.add(P(ell(0, .082, .046, .040)), "night", shade=False, line=.014); b = a.add(P(ell(0, 0, .082, .092)), "red", shade=.016 * s, line=.018)
    a.line(spots([(0, .09), (0, -.09)], x, y, ang, s), .016, taper=False)
    for m in (-1, 1): a.mark(P(ell(m * .042, .030, .019) | ell(m * .036, -.040, .017)) & b, "ink"); a.mark(P(ell(m * .022, .096, .009)), "white")


def daisy():
    a = Art("daisy", bg=BG, wobble=.5); H = (.02, 1.60)
    with a.part("stem"):
        stalk(a, [(0, .02), (-.035, .5), (.045, 1.05), (.02, 1.60)], .095, .085)
        leaf(a, [(-.02, .42), (-.22, .50), (-.50, .80)], .24, "green"); leaf(a, [(.0, .62), (.22, .66), (.46, .92)], .22, "green")
        _ladybird(a, .33, .86, 1.05, 34)
    with a.part("petal", at=H, ink=.032):
        g = a.add(_daisy_petal(), "white", shade=False)
        a.mark(g & ell(0, .62, .20, .13), "#ffc4d8"); a.mark(g & ell(0, .0, .12, .27), "#dcdcf2")
        a.line([(.0, .22), (-.008, .32), (.0, .43)], .016, "#b9b7dc")
    with a.part("centre", at=H): _daisy_centre(a, 0, 0, .195)
    a.anchor("head", *H); a.save()


def daisy_bloom():
    a = Art("daisy_bloom", bg=BG, sticker=True, wobble=.5); x, y = 0, .25
    stalk(a, [(.02, -.70), (-.03, -.42), (.03, -.10), (0, .20)], .085)
    leaf(a, [(-.02, -.59), (-.21, -.55), (-.42, -.38)], .20, "green"); leaf(a, [(.0, -.50), (.18, -.50), (.40, -.37)], .18, "green")
    for i, t, l in alternate(ring_of(12, 8)):
        g = a.add(place(_daisy_petal(), x, y, t, .80 * l), "white" if i % 2 == 0 else "#ece9fa", shade=.016, line=.022)
        a.mark(place(ell(0, .62, .20, .11), x, y, t, .80 * l) & g, "#ffc4d8"); a.mark(ell(x + .012, y - .018, .215, .205) & within(g), "#cfcbe8")
    _daisy_centre(a, x, y, .155); _ladybird_above(a, .232, .438, .74, -51)
    a.save()


# ---- tulip ----------------------------------------------------------------------------------------
def tulip():
    """Stands up straight, hands on hips."""
    a = Art("tulip", bg=BG); H = (0, 1.60); C, S = "coral", "#35a878"
    with a.part("stem"):
        _akimbo(a, 0, .98, 1.12, S, lambda: stalk(a, [(0, .02), (0, .8), (0, 1.60)], .105, color=S))
    with a.part("petal", at=H, ink=.034):
        g = a.add(lance(.58, .36, .52, .22, .78), C, shade=False)
        a.mark(g & ell(0, .0, .20, .24), "butter"); a.mark(g - move(grow(g, .78, .88), 0, .0), light(C, .9))
        for s in (-1, 1): a.line([(s * .03, .20), (s * .065, .34), (s * .035, .48)], .016, shadow(C, 1.2))
    with a.part("centre", at=H):
        a.add(star(0, 0, 6, .215, .13, 0, .05), "#5b2a63", shade=.03)
        for i in range(6):
            q = spots([(0, .05), (0, .135)], 0, 0, 60 * i + 30); a.line(q, .020, "butter", taper=False); a.mark(ell(*q[1], .030, .020, 60 * i + 30), "amber")
        a.add(ell(0, 0, .062), "lime", shade=.015, line=.018)
    a.anchor("head", *H); a.save()


def _akimbo(a, x, y, s, color, stem):
    """Two leaves as arms: out to the elbow, where each one folds over, and back to the hip. The stem runs between the two halves."""
    q = lambda m, *p: [(x + m * u * s, y + v * s) for u, v in p]
    for m in (-1, 1):
        a.add(poly(q(m, (-.02, .055), (.13, .095), (.31, .03), (.50, -.235), (.385, -.365), (.215, -.165), (.08, -.04), (-.02, -.02)), [.0, .12, .16, .015, .015, .12, .10, .0]), light(color, .45), shade=.035)
        a.line(q(m, (.05, .03), (.19, .00), (.31, -.10), (.42, -.27)), .018, shadow(color, 1.1))
    stem()
    for m in (-1, 1): a.add(poly(q(m, (.50, -.235), (.515, -.365), (.40, -.485), (.16, -.475), (-.045, -.405), (.12, -.375), (.27, -.355), (.385, -.365)), [.015, .06, .12, .14, .012, .12, .06, .015]), shadow(color, .45), shade=.02)


def tulip_bloom():
    a = Art("tulip_bloom", bg=BG, sticker=True); C, S = "coral", "#35a878"; x, y = 0, .36
    _akimbo(a, 0, -.10, .94, S, lambda: stalk(a, [(0, -.72), (0, -.3), (0, .10)], .095, color=S))
    for m in (-1, 1): a.add(move(blob([(0, -.30), (m * .20, -.10), (m * .22, .16), (m * .135, .335), (m * .03, .18), (-m * .03, -.1)]), x, y), shadow(C, 1.1), shade=False)
    for m in (-1, 1): a.add(move(blob([(0, -.345), (m * .19, -.315), (m * .325, -.13), (m * .335, .10), (m * .285, .315), (m * .17, .16), (m * .05, .0)]), x, y), C, shade=.04)
    g = a.add(move(lance(.62, .40, .48, .45, .80), x, y - .35), light(C, .45), shade=.05)
    a.mark(move(lance(.40, .13, .5, .1, 1.2), x - .03, y - .22) & g, "butter", .85)
    a.save()


# ---- sunflower ------------------------------------------------------------------------------------
def _sun_petal(): return lance(.60, .23, .45, .45, .95)


def _sun_centre(a, x, y, r):
    a.add(ell(x, y, r), "#7a4326", shade=r * .2); a.mark(ell(x - r * .04, y + r * .05, r * .66), "#5a2c22")
    for j, (q, n) in enumerate(((.82, 13), (.50, 8), (.22, 4))):
        for i in range(n):
            t = TAU * (i + j * .5) / n; a.mark(ell(x - r * .02 + math.cos(t) * r * q, y + r * .02 + math.sin(t) * r * q, r * .070), "amber" if j == 0 else "orange")


def _watch(a, x, y, s=1.):
    """It is running late as well."""
    a.add(place(blob([(-.215, .045), (-.12, .062), (0, .05), (.12, .062), (.215, .045), (.225, -.02), (.12, -.072), (0, -.085), (-.12, -.072), (-.225, -.02)]), x, y, 0, s), "red", shade=.025 * s, line=.02)
    for u in (-.165, .165): a.mark(ell(x + u * s, y - .008 * s, .014 * s, .018 * s), shadow("red", 1.6))
    a.add(ell(x, y, .115 * s), "white", shade=.02 * s, line=.022); a.mark(ring(x, y, .102 * s, .018 * s), "gold")
    a.line([(x, y + .065 * s), (x, y), (x + .048 * s, y - .02 * s)], .022 * s, taper=False)


def sunflower():
    a = Art("sunflower", bg=BG); H = (.04, 1.60); S = "#4fa844"
    with a.part("stem"):
        stalk(a, [(0, .02), (-.04, .5), (.0, 1.1), (.04, 1.60)], .135, .12, S)
        leaf(a, [(-.03, .66), (-.24, .78), (-.60, .72)], .36, "green", .40); leaf(a, [(.0, .84), (.22, .98), (.55, .94)], .32, "green", .40)
        _watch(a, -.02, .36, 1.15)
    with a.part("petal", at=H, ink=.034):
        g = a.add(_sun_petal(), "taxi", shade=False); a.mark(g & ell(0, .10, .16, .26), "orange")
        for s in (-1, 1): a.line([(s * .03, .30), (s * .045, .40), (s * .02, .50)], .016, "#e8951c")
    with a.part("centre", at=H): _sun_centre(a, 0, 0, .30)
    a.anchor("head", *H); a.save()


def sunflower_bloom():
    a = Art("sunflower_bloom", bg=BG, sticker=True); x, y = .0, .25; S = "#4fa844"
    stalk(a, [(.02, -.72), (-.02, -.42), (.0, -.1), (0, .2)], .115, color=S)
    leaf(a, [(-.02, -.32), (-.18, -.22), (-.43, -.32)], .26, "green", .42); leaf(a, [(.0, -.28), (.18, -.18), (.42, -.26)], .25, "green", .42)
    for i, t, l in alternate(ring_of(14, 0)):
        c = "taxi" if i % 2 == 0 else "orange"; g = a.add(place(_sun_petal(), x, y, t, .80 * l), c, shade=.025, line=.022); a.mark(ell(x + .010, y - .012, .285) & within(g), shadow(c, 1.1))
    _sun_centre(a, x, y, .235); _watch(a, .0, -.52, .86)
    a.save()


# ---- rose -----------------------------------------------------------------------------------------
def _swirl(a, x, y, r, C="red", squash=1.):
    """Petals wrapped around each other, seen from the front: each ring touches the one before it."""
    u = v = 0; last = 1.
    for j, (q, t) in enumerate(((1., 0), (.79, 125), (.585, 245), (.40, 15), (.22, 140))):
        u += math.cos(math.radians(t)) * (last - q); v += math.sin(math.radians(t)) * (last - q); last = q
        a.add(ell(x + u * r, y + v * r * squash, q * r, q * r * squash), mix(C, "#a3143f", .12 * j), shade=r * .10, line=.022)


def _thorn(x, y, m, s=1.): return poly([(x, y + .060 * s), (x + m * .185 * s, y + .085 * s), (x, y - .085 * s)], [.0, .012, .0])


def _plaster(a, x, y, ang, s=1.):
    g = a.add(place(rrect(-.19, -.062, .38, .124, .06), x, y, ang, s), "#f3c08e", shade=.02 * s, line=.022)
    a.mark(place(rrect(-.062, -.062, .124, .124, .01), x, y, ang, s) & g, "#ffe3c2")
    for u in (-.13, .13): a.mark(place(ell(u, .02, .012) | ell(u, -.024, .012), x, y, ang, s), "#c98a55")


def rose():
    a = Art("rose", bg=BG); H = (.0, 1.60); C = "red"
    with a.part("stem"):
        stalk(a, [(0, .02), (.03, .5), (-.04, 1.0), (.0, 1.60)], .10, plus=_thorn(-.0, .60, -1, 1.15) | _thorn(.02, .20, 1, 1.15) | _thorn(-.03, 1.10, 1, 1.0))
        leaf(a, [(.02, .58), (.22, .74), (.52, .80)], .27, "leaf", .46); leaf(a, [(-.02, .78), (-.20, .96), (-.46, 1.04)], .24, "leaf", .46)
        _plaster(a, .03, .40, 20, 1.0)
    with a.part("petal", at=H, ink=.034):
        g = a.add(blob([(-.06, 0), (-.20, .15), (-.285, .36), (-.21, .515), (-.06, .565), (.0, .545), (.07, .568), (.215, .51), (.285, .35), (.20, .14), (.06, 0)]), C, shade=False)
        a.mark(g - move(g, .0, -.055), light(C, 1.1)); a.mark(g & ell(0, .0, .24, .28), shadow(C, .9))
    with a.part("centre", at=H): _swirl(a, 0, 0, .30)
    a.anchor("head", *H); a.save()


def rose_bloom():
    a = Art("rose_bloom", bg=BG, sticker=True); C = "red"; x, y = 0, .32
    stalk(a, [(.02, -.72), (.02, -.4), (-.02, -.15), (0, .05)], .09, plus=_thorn(.0, -.37, -1, 1.) | _thorn(.02, -.645, 1, .95))
    leaf(a, [(.0, -.30), (.16, -.20), (.42, -.20)], .22, "leaf", .46); leaf(a, [(-.02, -.18), (-.18, -.10), (-.40, -.14)], .20, "leaf", .46)
    for m in (-1, 1): a.add(move(blob([(0, -.28), (m * .24, -.24), (m * .40, -.02), (m * .395, .17), (m * .28, .22), (m * .12, .10)]), x, y), shadow(C, .4), shade=.04)
    a.add(move(blob([(-.27, .10), (-.20, .31), (.0, .375), (.20, .31), (.27, .10), (0, -.1)]), x, y), C, shade=.03)
    _swirl(a, x, y + .12, .235, C, .88)
    a.add(move(blob([(-.36, .10), (-.27, .05), (-.08, -.04), (.10, -.12), (.14, -.30), (.0, -.355), (-.20, -.30), (-.34, -.12)]), x, y), C, shade=.04)
    a.add(move(blob([(.35, .12), (.24, .05), (.06, -.04), (-.06, -.17), (-.02, -.33), (.15, -.32), (.31, -.16)]), x, y), light(C, .25), shade=.05)
    _plaster(a, .02, -.505, 20, .80)
    a.save()


# ---- forget-me-not --------------------------------------------------------------------------------
FMN = "#5cb8ff"


def _fmn_petal(): return blob([(-.05, 0), (-.18, .11), (-.258, .30), (-.20, .49), (-.06, .565), (.02, .552), (.09, .562), (.21, .475), (.258, .29), (.18, .11), (.05, 0)])


def _myosotis(a, x, y, s, rot=0):
    """One small blue flower."""
    for i in (1, 4, 2, 3, 0):
        t = rot + i * 72; g = a.add(place(_fmn_petal(), x, y, t, s), FMN, shade=False, line=.022); a.mark(g - move(g, *spots([(0, -.045)], 0, 0, t, s)[0]), light(FMN, 1.2)); a.mark(place(ell(0, .02, .16, .24), x, y, t, s) & g, shadow(FMN, .6))
    a.mark(star(x, y, 5, .30 * s, .13 * s, rot, .03 * s), "white")
    a.add(ell(x, y, .125 * s), "taxi", shade=False, line=.02); a.mark(ell(x, y, .05 * s), "#d9722a")


KNOT = [(-.0, -.20), (-.125, -.05), (-.155, .10), (-.045, .205), (.115, .155), (.160, .0), (.07, -.135), (-.10, -.185), (-.205, -.095), (-.095, .005), (.02, .07), (.045, .22)]


def _knot(a, x, y, s, w, color, below, above):
    """A knot in the stem, so that he remembers this time."""
    woven(a, below + [(x + u * s, y + v * s) for u, v in KNOT] + above, w, color)


def forget_me_not():
    a = Art("forget_me_not", bg=BG); H = (.0, 1.60); S = "#58b368"
    with a.part("stem"):
        a.add(stroke([(.0, .84), (.18, .90), (.38, .84)], .06), S, shade=False); a.add(stroke([(.0, .78), (-.18, .90), (-.40, .90)], .06), S, shade=False)
        _knot(a, .0, .42, 1.18, .10, S, [(.0, .02), (.035, .12)], [(.02, .82), (.0, 1.05), (.0, 1.30), (.0, 1.60)])
        leaf(a, [(.0, .80), (.16, 1.02), (.42, 1.10)], .19, "green", .5); plug(a)
        for x, y, r, c in ((.43, .82, .090, "#ff9fd0"), (-.45, .90, .080, "#b9a0ff")): a.add(ell(x, y, r, r * .95), c, shade=.02); a.mark(ell(x - .025, y + .03, .022, .016, 30), "white", .9)
    with a.part("petal", at=H, ink=.034):
        g = a.add(_fmn_petal(), FMN, shade=False); a.mark(g - move(g, 0, -.045), light(FMN, 1.1)); a.mark(g & ell(0, .02, .17, .27), shadow(FMN, .6))
        for m in (-1, 1): a.line([(m * .07, .28), (m * .10, .38), (m * .09, .46)], .016, shadow(FMN, 1.1))
    with a.part("centre", at=H, ink=.022):
        a.add(star(0, 0, 5, .30, .150, 0, .03), "white", shade=.022, line=False); a.add(ell(0, 0, .130), "taxi", shade=.03); a.mark(ell(0, 0, .054), "#d9722a"); a.mark(ell(-.05, .062, .026, .016, 35), "white", .9)
    a.anchor("head", *H); a.save()


def forget_me_not_bloom():
    a = Art("forget_me_not_bloom", bg=BG, sticker=True); S = "#58b368"
    a.add(stroke([(.02, -.16), (.18, -.10), (.30, .0)], .055), S, shade=False); a.add(stroke([(.0, -.18), (-.18, -.14), (-.32, -.06)], .055), S, shade=False)
    _knot(a, .0, -.42, .98, .085, S, [(.01, -.74), (.02, -.67)], [(.02, -.12), (.0, .0), (.0, .20)])
    leaf(a, [(.02, -.14), (-.10, -.06), (-.16, .14)], .15, "green"); leaf(a, [(.03, -.12), (.18, -.14), (.38, -.27)], .14, "green")
    _myosotis(a, .315, .06, .37, 20); _myosotis(a, -.34, -.02, .30, -12)
    _myosotis(a, -.02, .34, .66, 4)
    a.save()


# ---- dandelion ------------------------------------------------------------------------------------
FLUFF = "#eef1ff"


def _tuft(r=.175, n=9):
    """The parachute on top of one seed: a burst of soft hairs."""
    return star(0, 0, n, r, r * .74, 0, r * .16)


def _parachute(a, x, y, ang, s=1., L=.40, ink="ink", hairs="#b4b8de", seed=.19, r=.175, n=9):
    a.line(spots([(0, .02), (.004, L * .5), (0, L - .02)], x, y, ang, s), .032 * max(s, .75), ink, taper=False)
    u, v = spots([(0, L)], x, y, ang, s)[0]; a.add(place(_tuft(r, n), u, v, ang, s), FLUFF, shade=False)
    for i in range(n): t = math.radians(ang + 90 + i * 360 / n); a.line([(u + math.cos(t) * r * .17 * s, v + math.sin(t) * r * .17 * s), (u + math.cos(t) * r * .72 * s, v + math.sin(t) * r * .72 * s)], .016 * max(s, .8), hairs)
    a.add(place(lance(seed, .095, .45, .4, .8), x, y, ang, s), "#b98a4a", shade=False, line=.016)


def _lion_leaf(a, x, y, m, s=1., ang=0):
    """Dandelion: lion's tooth, after the leaves."""
    P = [(0, -.05), (.10, -.10), (.13, -.03), (.23, -.105), (.27, -.02), (.37, -.07), (.40, .0), (.54, .05), (.40, .075), (.35, .155), (.26, .085), (.20, .17), (.12, .075), (.07, .12), (0, .05)]
    q = lambda p: spots([(m * u, v) for u, v in p], x, y, ang * m, s)
    a.add(poly(q(P), .018), "green", shade=.025); a.line(q([(.03, .0), (.2, .012), (.42, .035)]), .018, shadow("green", 1.5))


def dandelion():
    a = Art("dandelion", bg=BG); H = (.0, 1.60)
    with a.part("stem"):
        _lion_leaf(a, .02, .18, 1, 1.15, 26); _lion_leaf(a, .0, .20, -1, 1.15, 30)
        stalk(a, [(0, .02), (.05, .5), (-.05, 1.1), (.0, 1.60)], .085, .075, "#a5c96a")
    with a.part("petal", at=H, ink=.018): _parachute(a, 0, 0, 0, seed=.14, r=.205, n=11)
    with a.part("centre", at=H, ink=.030):
        a.add(star(0, 0, 13, .225, .172, 0, .022), "#d3d6f3", shade=False); a.add(ell(0, 0, .135), "#dcd9a0", shade=.032)
        for i in range(7): a.mark(ell(math.cos(i * TAU / 6) * .075 * (i < 6), math.sin(i * TAU / 6) * .075 * (i < 6), .018), "#8d6a3a")
    a.anchor("head", *H); a.save()


def dandelion_bloom():
    a = Art("dandelion_bloom", bg=BG, sticker=True); x, y = -.06, .23
    _lion_leaf(a, .02, -.60, 1, .86, 16); _lion_leaf(a, .0, -.58, -1, .86, 20)
    stalk(a, [(.02, -.72), (.05, -.45), (-.03, -.12), (x, .2)], .075, .065, "#a5c96a")
    n = 15
    rim = unary_union([ell(x + math.cos(TAU * i / n) * .355, y + math.sin(TAU * i / n) * .355, .088) for i in range(n) if i not in (1, 2)] + [ell(x, y, .365)]) - ell(x + .37, y + .27, .13)
    a.add(rim, FLUFF, shade=.07)
    for i in range(n):
        t = TAU * i / n
        if i in (1, 2): continue
        u, v = x + math.cos(t) * .32, y + math.sin(t) * .32; a.line([(x, y), (u, v)], .018, "#b4b8de", taper=False)
        a.mark(star(u, v, 7, .085, .028, math.degrees(t) - 90, .004), "white")
    for i in range(7):
        t = TAU * (i + .3) / 7; u, v = x + math.cos(t) * .175, y + math.sin(t) * .175; a.line([(x, y), (u, v)], .016, "#b4b8de", taper=False); a.mark(star(u, v, 7, .080, .026, i * 20, .004), "white")
    a.add(ell(x, y, .065), "#b98a4a", shade=.014, line=.018)
    _parachute(a, .24, .40, -42, .74, .34, "#b4b8de"); _parachute(a, .375, .09, -72, .58, .34, "#b4b8de")
    a.save()


# ---- cactus ---------------------------------------------------------------------------------------
def _cactus_petal(): return lance(.50, .22, .50, .35, .9)


def _hazard_pot(a, x, y, s=1.):
    """High risk."""
    g = a.add(place(poly([(-.25, 0), (.25, 0), (.315, .36), (-.315, .36)], [.06, .06, .0, .0]), x, y, 0, s), "taxi", shade=False)
    for i in range(-3, 4): a.mark(place(poly([(i * .20 - .05, -.02), (i * .20 + .05, -.02), (i * .20 + .20, .38), (i * .20 + .10, .38)], 0), x, y, 0, s) & g, "ink")
    a.mark(g - move(g, -.05 * s, .035 * s), "#d9722a", .55)
    r = a.add(place(rrect(-.36, .29, .72, .13, .04), x, y, 0, s), "taxi", shade=.03 * s); a.mark(place(rrect(-.31, .36, .30, .022, .01), x, y, 0, s) & r, "white", .85)


def _spines(a, pts, c="#fff1c4"):
    for x, y in pts: a.mark(stroke([(x - .030, y + .028), (x, y)], .015, .020) | stroke([(x + .030, y + .028), (x, y)], .015, .020), c)


def cactus():
    a = Art("cactus", bg=BG); H = (.0, 1.56); C = "#4fb866"
    with a.part("stem"):
        a.add(stroke([(-.10, .78), (-.34, .80), (-.40, .92), (-.40, 1.16)], .19), C, shade=.035); a.add(stroke([(.10, .62), (.34, .64), (.40, .76), (.40, 1.0)], .19), C, shade=.035)
        a.add(blob([(-.215, .34), (-.235, .80), (-.21, 1.22), (-.12, 1.45), (0, 1.50), (.12, 1.45), (.21, 1.22), (.235, .80), (.215, .34), (0, .30)]), C, shade=.07)
        for u in (-.085, .075): a.line([(u * 1.1, .44), (u * 1.3, .85), (u * 1.05, 1.30)], .022, shadow(C, 1.2))
        _spines(a, ((-.15, .62), (.0, .58), (.15, .70), (-.01, .84), (-.165, .95), (.0, 1.10), (.15, 1.06), (-.12, 1.22), (-.40, 1.02), (.40, .86)))
        a.mark(stroke([(-.155, 1.16), (-.10, 1.34)], .045, .03), light(C, 2), .9)
        _hazard_pot(a, 0, 0)
    with a.part("petal", at=H, ink=.034):
        g = a.add(_cactus_petal(), "#ff72ad", shade=False); a.mark(g & ell(0, .0, .12, .24), "#d63a86"); a.line([(0, .22), (0, .40)], .016, "#d63a86"); a.mark(g - move(g, 0, -.04), "#ffb3d4")
    with a.part("centre", at=H):
        a.add(star(0, 0, 9, .165, .115, 0, .03), "taxi", shade=.025); a.mark(ell(0, 0, .065), "orange"); a.mark(ell(-.055, .06, .025, .018, 30), "white", .9)
    a.anchor("head", *H); a.save()


def cactus_bloom():
    """Hands up."""
    a = Art("cactus_bloom", bg=BG, sticker=True); C = "#4fb866"; x, y = .0, .47
    a.add(stroke([(-.08, -.10), (-.27, -.09), (-.335, .0), (-.335, .20)], .155), C, shade=.03); a.add(stroke([(.08, -.22), (.27, -.21), (.335, -.12), (.335, .06)], .155), C, shade=.03)
    a.add(blob([(-.175, -.42), (-.195, -.05), (-.175, .25), (-.10, .40), (0, .44), (.10, .40), (.175, .25), (.195, -.05), (.175, -.42), (0, -.45)]), C, shade=.055)
    for u in (-.07, .06): a.line([(u * 1.1, -.30), (u * 1.3, .0), (u * 1.05, .28)], .020, shadow(C, 1.2))
    _spines(a, ((-.125, -.18), (.0, -.22), (.125, -.10), (-.01, .02), (-.13, .10), (.12, .16), (-.335, .09), (.335, -.04)))
    for i, t, l in alternate(ring_of(8, 10, .6)): g = a.add(place(_cactus_petal(), x, y, t, .52 * l), "#ff72ad" if i % 2 == 0 else "#f0559a", shade=.016, line=.020)
    a.add(star(x, y, 9, .085, .06, 0, .02), "taxi", shade=.012, line=.018)
    _hazard_pot(a, 0, -.73, .86)
    a.save()


# ---- broccoli -------------------------------------------------------------------------------------
FRONT, GLOSS = "#45b257", "#93dc70"


def _curd(x, y, rx, ry, n=9, b=.36, rot=0):
    """A bumpy head: a ring of round bumps around an oval. b: size of the bumps."""
    r = min(rx, ry) * b
    return unary_union([ell(x + math.cos(TAU * i / n + rot) * (rx - r * .75), y + math.sin(TAU * i / n + rot) * (ry - r * .75), r) for i in range(n)] + [ell(x, y, rx - r * .55, ry - r * .55)])


def _freckles(a, x, y, rx, ry, color, r=.018, seed=0, n=7, g=None):
    for i in range(n):
        t = i * 2.4 + seed; q = .25 + .55 * ((i * .618 + seed * .37) % 1); u, v = x + math.cos(t) * rx * q, y + math.sin(t) * ry * q
        e = stroke([(u - r * 1.1, v - r * .4), (u, v + r * .7), (u + r * 1.1, v - r * .4)], r * .9)
        if g is None or g.contains(e): a.mark(e, color)


def _floret(a, x, y, rx, ry, color, seed=0, n=9, dots=7, glint=None):
    g = a.add(_curd(x, y, rx, ry, n, rot=seed), color, shade=min(rx, ry) * .28)
    e = ell(x - rx * .38, y + ry * .46, rx * .20, ry * .13, 35); _freckles(a, x, y, rx, ry, shadow(color, 1.15), min(.020, rx * .10), seed, dots, g - e.buffer(.045)); a.mark(e & g, glint or light(color, 1.5), .95)
    return g


def _yellow_bud(a, x, y, s=1., ang=0):
    """Technically a flower."""
    a.line([(x, y - .09 * s), (x, y)], .03, "#57ad45", taper=False)
    for i in range(4): a.add(place(ell(0, .050, .038, .050), x, y, ang + i * 90, s), "taxi", shade=False, line=.016)
    a.mark(ell(x, y, .026 * s), "orange")


def broccoli():
    a = Art("broccoli", bg=BG); H = (.0, 1.56); B, T = "#2f9e4f", "#b5dd72"
    with a.part("stem"):
        a.add(poly([(-.17, .0), (.17, .0), (.155, .62), (.34, 1.10), (.40, 1.45), (-.40, 1.45), (-.34, 1.10), (-.155, .62)], [.06, .06, .3, .2, .05, .05, .2, .3]), T, shade=.06)
        for m in (-1, 1): a.line([(m * .03, .74), (m * .08, .98), (m * .20, 1.24)], .022, shadow(T, 1.4))
        a.mark(stroke([(-.095, .10), (-.09, .30)], .035), "white", .7)
        a.add(poly([(-.195, .40), (.195, .40), (.19, .53), (-.19, .53)], .04), "blue", shade=.03); a.mark(rrect(-.14, .485, .16, .02, .01), "white", .8)
    with a.part("petal", at=H, ink=.034):
        a.add(poly([(-.055, 0), (.055, 0), (.10, .30), (-.10, .30)], .02), T, shade=False); _floret(a, 0, .40, .20, .185, B, .3, 8, 5, GLOSS)
    with a.part("centre", at=H): _floret(a, 0, .0, .28, .26, FRONT, 1., 10, 8, GLOSS); _yellow_bud(a, .04, .05, 1.25, 20)
    a.anchor("head", *H); a.save()


def broccoli_bloom():
    a = Art("broccoli_bloom", bg=BG, sticker=True); B, T = "#2f9e4f", "#b5dd72"
    a.add(poly([(-.125, -.72), (.125, -.72), (.115, -.30), (.26, -.02), (.32, .20), (-.32, .20), (-.26, -.02), (-.115, -.30)], [.05, .05, .2, .15, .05, .05, .15, .2]), T, shade=.05)
    for m in (-1, 1): a.line([(m * .02, -.26), (m * .06, -.10), (m * .15, .04)], .020, shadow(T, 1.4))
    a.add(poly([(-.145, -.52), (.145, -.52), (.14, -.415), (-.14, -.415)], .035), "blue", shade=.025); a.mark(rrect(-.11, -.452, .12, .018, .008), "white", .8)
    _floret(a, .0, .44, .30, .24, shadow(B, .5), .2, 10, 6, "#4fbf63")
    _floret(a, -.29, .25, .20, .19, B, .9, 8, 5, GLOSS); _floret(a, .29, .26, .20, .19, shadow(B, .25), .4, 8, 5, "#4fbf63")
    _floret(a, .01, .22, .26, .22, FRONT, .5, 10, 7, GLOSS)
    _yellow_bud(a, .13, .60, 1.15, 12)
    a.save()


# ---- cauliflower ----------------------------------------------------------------------------------
CURD = "#fff3d6"


def _bowtie(a, x, y, s=1., c="#474c9c"):
    for m in (-1, 1): a.add(place(poly([(0, -.040), (m * .175, -.115), (m * .20, 0), (m * .175, .115), (0, .040)], .03), x, y, -4, s), c, shade=.025 * s, line=.02); a.mark(place(ell(m * .10 - .03, .045, .035, .014, m * 20), x, y, -4, s), light(c, 2.4), .9)
    a.add(place(rrect(-.048, -.055, .096, .11, .035), x, y, -4, s), light(c, .9), shade=.015 * s, line=.02)


def _tux(a, y, s):
    """Formal broccoli: the leaves are the jacket, the stalk is the shirt."""
    q = lambda m, p: [(m * u * s, y + v * s) for u, v in p]; J = "#3f9b55"
    for m in (-1, 1):
        a.add(blob(q(m, [(.10, .02), (.28, .30), (.52, .52), (.60, .70), (.50, .78), (.30, .70), (.12, .50)])), shadow(J, .7), shade=False)
    a.add(poly(q(1, [(-.17, -.02), (.17, -.02), (.19, .36), (.15, .62), (-.15, .62), (-.19, .36)]), [.06, .06, .1, .02, .02, .1]), "#f4f3cf", shade=.05 * s)
    for m in (-1, 1):
        a.add(blob(q(m, [(.0, .135), (.10, .09), (.27, .155), (.40, .34), (.46, .60), (.43, .70), (.33, .68), (.22, .54), (.13, .36)])), J if m < 0 else light(J, .35), shade=.05 * s)
        a.line(q(m, [(.06, .16), (.22, .30), (.37, .58)]), .024 * s ** .5, light(J, 1.9)); a.line(q(m, [(.20, .28), (.33, .33)]), .018 * s ** .5, light(J, 1.9)); a.line(q(m, [(.28, .41), (.40, .46)]), .018 * s ** .5, light(J, 1.9))


def cauliflower():
    a = Art("cauliflower", bg=BG); H = (.0, 1.56)
    with a.part("stem"):
        a.add(poly([(-.125, .62), (.125, .62), (.100, 1.54), (-.100, 1.54)], .03), "#dfe9ac", shade=.035)                               # a neck, for when the florets are gone
        _tux(a, .04, 1.26)
        for v in (.44, .58): a.mark(ell(0, v, .026), "ink")
        _bowtie(a, 0, .87, 1.2)
    with a.part("petal", at=H, ink=.034):
        a.add(poly([(-.055, 0), (.055, 0), (.10, .30), (-.10, .30)], .02), "#e9efbe", shade=False); _floret(a, 0, .40, .205, .185, CURD, .3, 8, 4)
    with a.part("centre", at=H): _floret(a, 0, 0, .29, .265, light(CURD, .5), 1., 10, 8)
    a.anchor("head", *H); a.save()


def cauliflower_bloom():
    a = Art("cauliflower_bloom", bg=BG, sticker=True)
    _tux(a, -.70, .95)
    _floret(a, 0, .47, .31, .23, shadow(CURD, .25), .2, 10, 6)
    _floret(a, -.27, .27, .21, .19, CURD, .9, 8, 4); _floret(a, .27, .28, .21, .19, shadow(CURD, .15), .4, 8, 4)
    _floret(a, 0, .21, .25, .21, light(CURD, .5), .5, 10, 6)
    for v in (-.31, -.43): a.mark(ell(0, v, .021), "ink")
    _bowtie(a, 0, -.11, 1.05); plug(a)
    a.save()


# ---- venus flytrap --------------------------------------------------------------------------------
TRAP, MAW = "#7cc942", "#f2436a"


def _tooth(L=.60, W=.165): return lance(L, W, .45, .8, 1.0)


def _maw(a, x, y, s):
    """Venus, after all: an open trap is a heart. With a bit of lettuce stuck in it."""
    g = a.add(move(grow(heart(0, 0, .70), s), x, y), TRAP, shade=.05 * s)
    inn = a.add(move(grow(heart(0, 0, .535), s), x, y + .008 * s), MAW, shade=False, line=.022)
    a.mark(inn - move(inn, .045 * s, -.05 * s), shadow(MAW, 1.5)); a.mark(move(grow(heart(0, 0, .30), s), x, y - .01 * s), light(MAW, .8), .75)
    a.line([(x, y + .17 * s), (x - .008 * s, y - .02 * s), (x, y - .225 * s)], .028 * max(s, .8), shadow(MAW, 2.2))
    for u, v in ((-.15, .075), (-.10, -.03), (.10, -.06)): a.mark(ell(x + u * s, y + v * s, .016 * s), "#ffd3da")


def _scrap(a, x, y, ang, s):
    """The lettuce it was not supposed to have."""
    edge = [(math.cos(t) * .100, .10 + math.sin(t) * .135) for t in (TAU * i / 9 + .35 for i in range(9))]
    g = a.add(place(unary_union([ell(u, v, .046) for u, v in edge] + [ell(0, .10, .10, .135)]) - ell(.125, .215, .075), x, y, ang, s), "lettuce", shade=.03 * s, line=.02)
    a.line(spots([(.0, -.04), (.004, .06), (-.012, .17)], x, y, ang, s), .026 * s, "#e9f7b4")
    for p in ([(.0, .05), (.055, .10)], [(.0, .02), (-.06, .07)], [(-.006, .11), (-.055, .16)]): a.line(spots(p, x, y, ang, s), .016 * s, "#e9f7b4")


def flytrap():
    a = Art("flytrap", bg=BG); H = (.0, 1.56); S = "#58ad3f"
    with a.part("stem"):
        for m, (u, v) in ((-1, (-.40, .74)), (1, (.42, .60))): a.add(stroke([(0, .20), (u * .7, v * .55), (u, v)], .07), S, shade=False); _podlet(a, u, v, m, 1.2)
        a.add(blob([(-.045, .0), (-.06, .30), (-.17, .62), (-.15, .95), (-.05, 1.12), (-.045, 1.5), (.045, 1.5), (.05, 1.12), (.15, .95), (.17, .62), (.06, .30), (.045, .0)]), S, shade=.05); a.line([(0, .12), (.0, .60), (.0, 1.06)], .024, light(S, 1.9))
    with a.part("petal", at=H, ink=.030):
        g = a.add(_tooth(), "cream", shade=False); a.mark(g & ell(0, 0, .2, .30), TRAP); a.line([(-.022, .36), (-.012, .47)], .022, "white")
    with a.part("centre", at=H): _maw(a, 0, 0, 1.12); _scrap(a, .10, -.06, -38, 1.12)
    a.anchor("head", *H); a.save()


def _podlet(a, x, y, m, s):
    """A small one, shut, with its mouth full."""
    for i in range(4): a.add(place(lance(.17, .085, .35, .8), x + m * (-.115 + i * .077) * s, y + (.085 - abs(i - 1.5) * .014) * s, -m * (i - 1.5) * 17, s), "cream", shade=False, line=.016)
    a.add(move(grow(blob([(-.20, .06), (-.10, .125), (.06, .13), (.19, .07), (.14, -.06), (.0, -.12), (-.14, -.06)]), s * m, s, about=(0, 0)), x, y), TRAP, shade=.035 * s)
    a.line([(x - .15 * s, y + .065 * s), (x, y + .085 * s), (x + .15 * s, y + .065 * s)], .026, MAW)


def flytrap_bloom():
    a = Art("flytrap_bloom", bg=BG, sticker=True); S = "#58ad3f"; x, y = 0, .27
    for m, (u, v) in ((-1, (-.335, -.36)), (1, (.335, -.44))): a.add(stroke([(0, -.66), (u * .7, v - .14), (u, v)], .06), S, shade=False); _podlet(a, u, v, m, .88)
    a.add(blob([(-.04, -.72), (-.05, -.56), (-.12, -.40), (-.10, -.22), (-.04, -.12), (-.04, .1), (.04, .1), (.04, -.12), (.10, -.22), (.12, -.40), (.05, -.56), (.04, -.72)]), S, shade=.035); a.line([(0, -.66), (.0, -.42), (.0, -.16)], .022, light(S, 1.9))
    rim = LineString(grow(heart(0, 0, .70), 1.05).exterior.coords); side = [p for p in (rim.interpolate(i / 400, normalized=True).coords[0] for i in range(400)) if p[0] > .004]
    side = sorted(side, key=lambda p: -math.atan2(p[1] + .02, p[0])); n = len(side)
    for q, L in ((.20, .30), (.33, .31), (.45, .31), (.57, .30), (.69, .29), (.81, .27), (.92, .24)):
        (u0, v0), (u, v), (u1, v1) = side[int(q * n) - 6], side[int(q * n)], side[min(n - 1, int(q * n) + 6)]; t = math.degrees(math.atan2(v1 - v0, u1 - u0)) + 90; c = math.radians(t)
        for m in (-1, 1): a.add(place(lance(L, .125, .35, .8, 1.0), x + m * (u - math.cos(c) * .10), y + v - math.sin(c) * .10, m * (t - 90)), "cream", shade=False, line=.02)
    _maw(a, x, y, 1.05); _scrap(a, x + .09, y - .055, -38, 1.02); plug(a)
    a.save()


# ---- plastic flower -------------------------------------------------------------------------------
PLASTIC, TUBE = "#ff4a9d", "#17b28a"


def _moulded(): return lance(.56, .40, .62, .34, .5) | rrect(-.030, .545, .06, .045, .010)


def _moulded_petal(a, x, y, t, s, shade):
    g = a.add(place(_moulded(), x, y, t, s), PLASTIC, shade=shade, line=.024)
    a.line(spots([(.0, .10), (.0, .30), (.0, .55)], x, y, t, s), .020 * max(.7, s), shadow(PLASTIC, 1.4), taper=False); a.line(spots([(-.018, .12), (-.018, .30), (-.018, .53)], x, y, t, s), .014 * max(.7, s), light(PLASTIC, 1.8), taper=False)
    return g


def _tag(a, x, y, ang, s=1.):
    """It was on offer."""
    g = a.add(place(poly([(-.20, -.125), (.17, -.125), (.17, .125), (-.20, .125), (-.275, .05), (-.275, -.05)], [.03, .03, .03, .03, .02, .02]), x, y, ang, s), "#fff8e4", shade=.02 * s, line=.02)
    a.mark(place(letters("1.99", -.008, -.058, .165, "Lilita"), x, y, ang, s), "red"); a.mark(place(ell(-.215, 0, .026), x, y, ang, s), "ink")


def plastic():
    a = Art("plastic", bg=BG); H = (.0, 1.60)
    with a.part("stem"):
        for m, v in ((-1, .52), (1, .70)):
            g = a.add(move(turn(flip(lance(.52, .28, .5, .35, .8)) if m < 0 else lance(.52, .28, .5, .35, .8), -m * 62), m * .03, v), TUBE, shade=.035); p = spots([(0, .08), (0, .26), (0, .43)], m * .03, v, -m * 62); a.line(p, .020, shadow(TUBE, 1.3), taper=False)
            a.mark(place(stroke([(-m * .07, .18), (-m * .075, .32)], .030), m * .03, v, -m * 62) & g, "white", .85)
        a.add(stroke([(0, .02), (0, 1.60)], .09), TUBE, shade=.022); a.mark(rrect(-.030, .06, .016, 1.5, .008), "white", .8)
        for v in (.46, .64): a.add(rrect(-.075, v, .15, .075, .025), light(TUBE, .4), shade=.015, line=.02)
        _tag(a, .40, .30, -28, 1.15); a.line([(.045, .60), (.12, .56), (.18, .43)], .024, "#fff8e4", taper=False)
    with a.part("petal", at=H, ink=.034):
        _moulded_petal(a, 0, 0, 0, 1., False); a.mark(stroke([(-.115, .30), (-.125, .40), (-.095, .48)], .040, .030), "white", .92); a.mark(ell(-.050, .525, .016), "white", .92)
    with a.part("centre", at=H): _button(a, 0, 0, .185)
    a.anchor("head", *H); a.save()


def _button(a, x, y, r):
    """Held on with a screw."""
    a.add(ell(x, y, r), "taxi", shade=r * .25); a.add(ell(x, y, r * .56), "chrome", shade=r * .10, line=.02)
    a.mark(place(rrect(-r * .40, -r * .085, r * .80, r * .17, .004) | rrect(-r * .085, -r * .40, r * .17, r * .80, .004), x, y, 24), "iron"); a.mark(ell(x - r * .60, y + r * .52, r * .16, r * .10, 40), "white")


def plastic_bloom():
    a = Art("plastic_bloom", bg=BG, sticker=True, wobble=.4); x, y = -.04, .28
    g = a.add(place(lance(.42, .23, .5, .35, .8), x - .02, -.52, 60), TUBE, shade=.03); a.line(spots([(0, .07), (0, .21), (0, .35)], x - .02, -.52, 60), .018, shadow(TUBE, 1.3), taper=False); a.mark(place(stroke([(.055, .15), (.06, .25)], .026), x - .02, -.52, 60) & g, "white", .85)
    a.add(stroke([(x, -.72), (x, .2)], .085), TUBE, shade=.02); a.mark(rrect(x - .028, -.68, .015, .7, .007), "white", .8)
    for v in (-.565, -.33): a.add(rrect(x - .068, v, .136, .068, .022), light(TUBE, .4), shade=.012, line=.02)
    _tag(a, x + .345, -.46, -22, .88); a.line([(x + .04, -.36), (x + .10, -.345), (x + .168, -.39)], .020, "#fff8e4", taper=False)
    for i in (1, 3, 5, 2, 4, 0): _moulded_petal(a, x, y, -60 * i, .80, .02)
    for i in range(6):
        t = math.radians(-60 * i + 90); u, v = x + math.cos(t) * .30, y + math.sin(t) * .30; a.mark(stroke([(u - .085, v + .02), (u - .05, v + .075)], .034, .026), "white", .92)
    _button(a, x, y, .145)
    a.save()


# ---- lavender -------------------------------------------------------------------------------------
LAV, LAVLIT, SAGE = "#8e66dc", "#cdb0ff", "#7fb58d"


def _lav_bud(a, x, y, t, s, c=LAV, lit=True, line=None):
    g = a.add(place(lance(.36, .17, .55, .55, .5), x, y, t, s), c, shade=.02 * s if line else False, line=line)
    if lit: a.mark(place(ell(-.06, .25, .05) | ell(.06, .25, .05) | ell(0, .30, .05), x, y, t, s) & g, LAVLIT)
    return g


def _bee(a, x, y, s=1., ang=0):
    """Asleep. Do not wake."""
    P = lambda g: place(g, x, y, ang, s)
    for q in (58, 28): a.add(P(place(lance(.21, .12, .62, .4, .5), .00, .07, q)), "#d9f2ff", shade=False, line=.018)
    b = P(blob([(-.20, .0), (-.15, .095), (.0, .12), (.14, .10), (.21, .02), (.17, -.07), (.0, -.10), (-.14, -.08)])); a.add(b, "taxi", shade=.025 * s, line=.02)
    for u in (-.10, .005): a.mark(P(rrect(u - .030, -.14, .055, .30, 0)) & b, "ink")
    a.line(spots([(.095, .035), (.125, .018), (.155, .035)], x, y, ang, s), .018, taper=False); a.mark(P(ell(.105, -.018, .022, .014)), "coral", .8)


def lavender():
    a = Art("lavender", bg=BG); H = (.0, 1.58)
    with a.part("stem"):
        stalk(a, [(0, .02), (.03, .5), (-.03, 1.0), (.0, 1.58)], .075, color=SAGE)
        for p, w in (([(.02, .12), (-.20, .30), (-.48, .62)], .15), ([(.02, .20), (.22, .36), (.46, .70)], .14)): leaf(a, p, w, light(SAGE, .4), .5, .018, .02)
        for t in (64, -64, 34, -34): _lav_bud(a, -.02, .86, t, .80, shadow(LAV, .35) if abs(t) > 40 else LAV, line=.022)
        _lav_bud(a, -.02, .85, 0, .80, light(LAV, .3), line=.022)
    with a.part("petal", at=H, ink=.032):
        a.add(lance(.44, .255, .68, .56, .5), LAV, shade=False); a.line([(0, .12), (0, .24), (0, .34)], .018, shadow(LAV, 1.3))
        g = a.add(ell(-.075, .455, .070) | ell(.075, .455, .070) | ell(0, .515, .065) | ell(0, .42, .075), LAVLIT, shade=False); a.mark(ell(0, .45, .024), "butter")
    with a.part("centre", at=H):
        a.add(_curd(0, 0, .215, .20, 8, .42), shadow(LAV, .9), shade=.04); _bee(a, .0, .03, 1.18, -6)
    a.anchor("head", *H); a.save()


def _spike(a, x, y, s, rows, ang=0, taken=0):
    """A flower spike from the top down, so that every whorl sits in front of the one above."""
    for j in range(rows - 1 - taken, -1, -1):
        k = 1 - .40 * j / max(1, rows - 1); u, v = spots([(0, j * .155)], x, y, ang, s)[0]
        for t, c in ((46, shadow(LAV, .5)), (-46, shadow(LAV, .75)), (0, light(LAV, .25))): _lav_bud(a, u, v, ang + t * (.6 + .4 * k), s * k * .86, c, True, .020)


def lavender_bloom():
    a = Art("lavender_bloom", bg=BG, sticker=True)
    for p, w in (([(.0, -.60), (-.20, -.44), (-.46, -.40)], .085), ([(.02, -.62), (.22, -.50), (.46, -.50)], .085)): leaf(a, p, w, light(SAGE, .4), .5, .014, .015)
    for p in ([(.0, -.66), (-.14, -.40), (-.29, -.10)], [(.02, -.66), (.16, -.42), (.30, -.16)], [(.0, -.72), (.01, -.40), (0, .0)]): a.add(stroke(p, .058), SAGE, shade=.012)
    _spike(a, -.29, -.17, .68, 4, 13); _spike(a, .30, -.23, .62, 4, -13); _spike(a, 0, -.16, 1.0, 4, 0, 1)
    _bee(a, .02, .455, .95, -8); plug(a, .004)
    a.save()


# ---- bluebell -------------------------------------------------------------------------------------
BELL = "#6a7cf5"


def _bell_shape():
    """Standing on its crown at (0,0), mouth up."""
    R = [(.05, 0), (.125, .050), (.152, .17), (.158, .27), (.185, .345), (.250, .395), (.195, .435), (.125, .405), (.075, .41), (.0, .470)]
    return blob(R + [(-u, v) for u, v in R[-2::-1]])


def _bell(a, x, y, t, s, c=BELL, shade=None, swing=.0, slim=1.):
    """With a green cap where it hangs, and a gold clapper."""
    P = lambda g: place(grow(g, slim, 1), x, y, t, s)
    a.add(place(ell(swing, .497, .056), x, y, t, s), "gold", shade=.014, line=.02); g = a.add(P(_bell_shape()), c, shade=(.05 * s if shade is None else shade))
    for m in (-1, 1): a.line(spots([(m * .040 * slim, .11), (m * .058 * slim, .23), (m * .098 * slim, .37)], x, y, t, s), .020, shadow(c, 1.3))
    a.mark(P(stroke([(.098, .10), (.112, .20)], .034, .022)) & g, light(c, 2.2), .9)
    a.add(place(blob([(-.075, .052), (-.060, -.012), (.0, -.035), (.060, -.012), (.075, .052), (.036, .036), (.0, .062), (-.036, .036)]), x, y, t, s), "#4aa86a", shade=False, line=.018)
    return g


def bluebell():
    a = Art("bluebell", bg=BG); H = (.0, 1.58); S = "#4aa86a"
    with a.part("stem"):
        leaf(a, [(.0, .06), (-.20, .42), (-.50, .72)], .17, "green", .5); leaf(a, [(.02, .06), (.24, .34), (.56, .50)], .17, "green", .5); stalk(a, [(0, .02), (.04, .5), (-.04, 1.1), (.0, 1.58)], .09, color=S)
    with a.part("petal", at=H, ink=.034): a.add(stroke([(0, .0), (0, .24)], .046), S, shade=False); _bell(a, 0, .22, 0, .82, shade=False, slim=.80)
    with a.part("centre", at=H): a.add(_curd(0, 0, .135, .13, 6, .45), S, shade=.025); a.mark(ell(-.04, .045, .028, .018, 35), light(S, 2), .9)
    a.anchor("head", *H); a.save()


def bluebell_bloom():
    """Rings when nobody is listening."""
    a = Art("bluebell_bloom", bg=BG, sticker=True); S = "#4aa86a"
    leaf(a, [(-.02, -.66), (-.22, -.44), (-.45, -.22)], .20, "green", .5); leaf(a, [(.02, -.66), (.22, -.50), (.45, -.36)], .18, "green", .5)
    a.add(stroke([(-.07, .20), (-.17, .425), (-.29, .34)], .058), S, shade=False); stalk(a, [(.02, -.72), (.0, -.35), (-.06, .10), (-.08, .42), (.06, .63), (.24, .60), (.31, .47)], .08, .055, S)
    _bell(a, -.29, .33, 186, .92, shadow(BELL, .25), swing=.03); _bell(a, .31, .46, 173, .95, swing=-.03); _bell(a, .02, .12, 180, 1.0, light(BELL, .30), swing=.02); plug(a, .012)
    a.save()


# ---- water lily -----------------------------------------------------------------------------------
LILY, LILYTIP = "#fff0f6", "#ff9cc6"


def _lily_petal(L=.58, W=.27): return lance(L, W, .46, .35, .95)


def _pad(a, x, y, rx, ry):
    """It came with its own lane: a ring road, one way."""
    g = a.add(ell(x, y, rx, ry), "#2f9e6a", shade=ry * .16); lane = lambda o, i: ell(x, y, rx * o, ry * (o - .03)) - ell(x, y, rx * i, ry * (i - .08))
    a.mark(lane(.90, .50), "asphalt"); a.mark(lane(.90, .865), light("asphalt", 2), .9)
    for t in range(194, 330, 26): a.mark(stroke([(x + math.cos(math.radians(t + q)) * rx * .70, y + math.sin(math.radians(t + q)) * ry * .63) for q in (0, 7, 14)], ry * .13), "white")
    return g


def water_lily():
    a = Art("water_lily", bg=BG); H = (.0, 1.58); S = "#57a86a"
    with a.part("stem"):
        stalk(a, [(0, .02), (-.05, .18), (-.03, .36), (.0, .56)], .09, color=S)
        _pad(a, 0, .60, .60, .25); stalk(a, [(0, .62), (.03, .9), (-.02, 1.2), (.0, 1.58)], .09, color=S)
    with a.part("petal", at=H, ink=.034):
        g = a.add(_lily_petal(), LILY, shade=False); a.mark(g - move(grow(g, .86, .90), 0, -.01), LILYTIP); a.mark(g & ell(0, .60, .20, .20), LILYTIP); a.mark(g & ell(0, 0, .14, .24), "#ffd0e2"); a.line([(0, .22), (0, .40)], .016, "#f07fb0")
    with a.part("centre", at=H): _stamens(a, 0, 0, .20)
    a.anchor("head", *H); a.save()


def _stamens(a, x, y, r):
    a.add(star(x, y, 11, r, r * .68, 0, .02), "amber", shade=r * .18); a.add(ell(x, y, r * .50), "taxi", shade=r * .10, line=.018)
    for i in range(6): a.mark(ell(x + math.cos(TAU * i / 6) * r * .26, y + math.sin(TAU * i / 6) * r * .26, r * .08), "orange")


def water_lily_bloom():
    a = Art("water_lily_bloom", bg=BG, sticker=True); S = "#57a86a"; y = .03
    stalk(a, [(.03, -.72), (-.05, -.54), (.03, -.36), (0, -.12)], .08, color=S); _pad(a, 0, -.06, .50, .24)
    def row(angs, L, W, c, tip, yy):
        for t in angs:
            h = a.add(place(_lily_petal(L, W), t * -.0010, yy, t), c, shade=.03, line=.022); a.mark(place(ell(0, L, W * .8, L * .30), t * -.0010, yy, t) & h, tip, .9)
    row((60, -60, 33, -33, 0), .60, .24, "#ffc3dc", "#ff86b8", y); row((76, -76, 48, -48, 17, -17), .47, .22, "#ffdcea", LILYTIP, y - .03)
    a.add(star(0, y + .16, 11, .145, .095, 0, .015), "amber", shade=.02, line=.02)
    row((56, -56), .36, .23, LILY, "#ffc3dc", y - .06); row((24, -24), .31, .22, LILY, "#ffc3dc", y - .07); row((0,), .27, .21, "white", "#ffc3dc", y - .08)
    a.save()


# ---- what Otto forgot ------------------------------------------------------------------------------
# Every pivot (0,0) is one of Otto's anchors: glasses and snorkel 'face', umbrella and cake 'back', bouquets 'hand'; the
# mitt has the tip of his tail at (-1.06, .05), and the mints stand on the mitt, at (-1.34, .30).
EYES = ((-.11, 0), (.15, 0))                                         # his eyeballs as seen from 'face': radius .165, the right one in front


def item_glasses():
    """Round ones, with tape. He had been waving at a bollard."""
    a = Art("item_glasses", bg="paving"); C = "teal"; (x0, y0), (x1, y1) = EYES
    with a.part("main", ink=.020):
        front = ell(x1, y1, .200, .208)
        for x, y in (EYES[0], EYES[1]): a.mark((ell(x, y, .19, .20) - move(ell(x, y, .165, .175), -.03, .035)) - (front if x == x0 else Polygon()), "sky", .30, clip=False)
        a.add(stroke([(x0 - .20, .05), (x0 - .31, .075), (x0 - .37, .045)], .050), C, shade=False)
        for x, y, hide in ((x0, y0, front), (x1, y1, None)):
            g = ell(x, y, .232, .240) - ell(x, y, .178, .186); g = g if hide is None else g - hide; a.add(g, C, shade=.016)
            a.mark((ring(x, y, .207, .018) & pie(x, y, .30, 95, 165)) - (hide or Polygon()), "white", .85)
        a.add(place(rrect(-.045, -.058, .09, .116, .012), .022, .178, 8), "cream", shade=.012, line=.018); a.line([(.005, .20), (.010, .155)], .012, "#cdbb95", taper=False)
    a.save()


def item_umbrella():
    """In case. Its crook hooks over the front of the shell."""
    a = Art("item_umbrella", bg="paving"); C = "blue"
    with a.part("main", ink=.036):
        a.add(stroke([(.10, .105), (.40, .10), (.535, .09), (.60, .0), (.555, -.085), (.475, -.075)], .062), "#c9814a", shade=.014)
        a.add(stroke([(-.60, .118), (-.76, .122)], .05), "chrome", shade=False)
        g = a.add(poly([(-.66, .085), (-.10, .0), (.20, -.035), (.265, .025), (.215, .065), (.275, .115), (.21, .155), (.25, .205), (.17, .245), (-.12, .225), (-.66, .155)], [.03, .2, .05, .015, .02, .015, .02, .015, .05, .2, .03]), C, shade=.035)
        for p in ([(.20, .065), (-.10, .085), (-.50, .112)], [(.20, .155), (-.10, .150), (-.50, .132)]): a.line(p, .020, shadow(C, 1.6))
        a.mark(stroke([(-.46, .155), (-.12, .200), (.10, .212)], .022, .030) & g, light(C, 2), .9)
        a.add(poly([(-.195, -.005), (-.125, -.015), (-.115, .24), (-.185, .235)], .015), "butter", shade=.012, line=.02); a.mark(ell(-.155, .115, .020), "orange")
    a.save()


def item_mitt():
    """For the oven. It was off."""
    a = Art("item_mitt", bg="paving"); C = "#f2545b"
    with a.part("main", ink=.042):
        a.add(blob([(.085, .17), (.075, .31), (.02, .425), (-.075, .435), (-.12, .345), (-.095, .22), (-.06, .10)]), C, shade=.035); a.mark(stroke([(-.075, .33), (-.045, .395)], .026, .018), "white", .85)
        g = a.add(blob([(.24, -.035), (.02, -.050), (-.22, -.045), (-.385, .025), (-.425, .135), (-.345, .235), (-.16, .255), (.05, .235), (.24, .23)]), C, shade=.05)
        for u in (-.36, -.16, .04): a.mark(stroke([(u, -.08), (u + .30, .30)], .015) & within(g), shadow(C, .8))
        a.mark(stroke([(-.365, .115), (-.315, .185), (-.20, .215)], .030, .020), "white", .85)
        g = a.add(poly([(.165, -.060), (.335, -.070), (.365, .255), (.165, .265)], .035), "cream", shade=.025); a.mark(poly([(.15, .065), (.40, .058), (.40, .130), (.15, .138)], 0) & within(g), "teal")
    a.save()


def item_cake():
    """The cake is taller than the box."""
    a = Art("item_cake", bg="paving"); B, R, I = "#fff8ea", "teal", "#ff8fbf"
    with a.part("main", ink=.042):
        g = a.add(rrect(-.245, .10, .49, .30, .04), "#f2c27c", shade=.03); a.mark(rrect(-.245, .205, .49, .045, 0) & within(g), "cream")
        a.add(poly([(-.268, .52), (.268, .52), (.278, .36), (.245, .265), (.185, .295), (.155, .375), (.095, .365), (.065, .235), (-.02, .250), (-.045, .345), (-.115, .360), (-.155, .275), (-.225, .275), (-.278, .37)], .030), I, shade=.03); a.mark(stroke([(-.215, .40), (-.205, .455)], .03), "white", .85)
        a.add(poly([(-.285, -.05), (.285, -.05), (.315, .150), (-.315, .150)], [.03, .03, .015, .015]), B, shade=.04)
        a.add(turn(rrect(-.335, .485, .67, .105, .025), 7, (0, .53)), B, shade=.025)
        a.add(poly([(-.045, -.05), (.045, -.05), (.049, .150), (-.049, .150)], .005), R, shade=False); a.add(turn(rrect(-.05, .485, .10, .105, .008), 7, (0, .53)), R, shade=False)
        for m in (-1, 1): a.add(blob([(0, .595), (m * .07, .700), (m * .185, .745), (m * .225, .665), (m * .13, .605)]), R, shade=.018); a.mark(blob([(m * .07, .635), (m * .13, .690), (m * .175, .680), (m * .12, .635)]), shadow(R, 1.2))
        a.add(ell(0, .615, .052, .048), light(R, .5), shade=.012)
    a.save()


def item_mints():
    """Garlic lettuce. Never again."""
    a = Art("item_mints", bg="paving")
    with a.part("main", ink=.032):
        a.add(poly([(-.175, .10), (.165, .10), (.135, .335), (-.205, .325)], [.01, .01, .06, .06]), "mint", shade=.022)
        for m in (-1, 1): a.mark(place(lance(.105, .058, .5, .2, .8), -.027, .205, 4 - m * 46), "pine")
        for x, y, r in ((-.055, .175, .058), (.060, .178, .056), (-.115, .135, .056), (.005, .140, .060), (.120, .135, .056)): a.add(ell(x, y, r, r * .92), "white", shade=.014, line=.017); a.mark(ell(x, y, r * .42, r * .34), "#bff0de")
        g = a.add(rrect(-.195, -.015, .39, .155, .055), "teal", shade=.028); a.mark(rrect(-.145, .088, .13, .020, .010) & g, light("teal", 2.4), .9)
    a.save()


# ---- bouquets
def _m_daisy(a, x, y, r, n=8, c="white"):
    for i, t, l in alternate(ring_of(n, 10, .6)): a.add(place(lance(r, r * .62, .62, .35, .5), x, y, t), c, shade=False, line=.016)
    a.add(ell(x, y, r * .38), "taxi", shade=False, line=.016)


def _m_blue(a, x, y, r, rot=0):
    for i in (1, 4, 2, 3, 0): a.add(place(ell(0, r * .55, r * .42, r * .46), x, y, rot + i * 72), FMN, shade=False, line=.016)
    a.mark(star(x, y, 5, r * .5, r * .24, rot, .01), "white"); a.mark(ell(x, y, r * .20), "taxi")


def _m_tulip(a, x, y, s, t, c="coral"):
    for m in (-1, 1): a.add(place(blob([(0, -.15), (m * .10, -.11), (m * .135, .02), (m * .115, .15), (m * .05, .06), (0, -.02)]), x, y, t, s), shadow(c, .4), shade=False, line=.018)
    a.add(place(lance(.29, .17, .45, .5, .8), *spots([(0, -.155)], x, y, t, s)[0], t, s), light(c, .3), shade=.02 * s, line=.018)


def _m_rose(a, x, y, r, c="red"):
    for q, d, t in ((1., 0, 0), (.70, .16, 130), (.42, .18, 250)): a.add(ell(x + math.cos(math.radians(t)) * d * r, y + math.sin(math.radians(t)) * d * r, q * r, q * r * .95), mix(c, "#a3143f", .25 * (1 - q)), shade=r * .14, line=.018)


def _m_sun(a, x, y, r, n=12):
    for i, t, l in alternate(ring_of(n, 0, .5)): a.add(place(lance(r, r * .46, .45, .5, .95), x, y, t), "taxi" if i % 2 == 0 else "orange", shade=False, line=.016)
    a.add(ell(x, y, r * .46), "#7a4326", shade=r * .06, line=.02)
    for i in range(7): a.mark(ell(x + math.cos(TAU * i / 6) * r * .24 * (i < 6), y + math.sin(TAU * i / 6) * r * .24 * (i < 6), r * .05), "amber")


def _paper(a, t, s, w, h, c="#fbe6bd"):
    """The cone of wrapping paper, with a collar that folds outwards."""
    q = lambda *p: spots(p, 0, 0, t, s)
    a.add(poly(q((-.055, -.13), (.055, -.13), (w * .55, h * .80), (w * .62, h * 1.02), (w * .18, h * .86), (-.02 * w, h * 1.0), (-w * .22, h * .85), (-w * .62, h * 1.0), (-w * .55, h * .78)), [.02, .02, .05, .02, .05, .02, .05, .02, .05]), c, shade=.05 * s)
    a.line(q((.0, .02), (w * .12, h * .45), (w * .20, h * .82)), .020, shadow(c, 1.4)); a.line(q((-.02, .04), (-w * .16, h * .40), (-w * .24, h * .78)), .018, shadow(c, 1.1))


def _bow(a, x, y, s, c, ang=0):
    for m in (-1, 1): a.add(place(poly([(0, .0), (m * .05, -.17), (m * .115, -.15), (m * .03, .02)], .01), x, y, ang, s), shadow(c, .6), shade=False, line=.018)
    for m in (-1, 1): a.add(place(poly([(0, -.032), (m * .135, -.085), (m * .155, .0), (m * .135, .085), (0, .032)], .025), x, y, ang, s), c, shade=.018 * s, line=.018)
    a.add(place(rrect(-.038, -.042, .076, .084, .025), x, y, ang, s), light(c, .6), shade=False, line=.018)


def item_bouquet_small():
    a = Art("item_bouquet_small", bg="paving"); t = -36
    with a.part("main", ink=.036):
        P = lambda u, v: spots([(u, v)], 0, 0, t)[0]
        for u, v, r in ((-.20, .58, 30), (.22, .56, -34), (.02, .70, 4)): a.add(place(lance(.30, .13, .5, .3), *P(u * .4, v - .28), t + r), "green", shade=.02)
        a.add(move(ell(0, 0, .17, .13, t), *P(.02, .46)), "leaf", shade=False)
        _m_tulip(a, *P(.02, .60), 1.0, t - 2); _m_blue(a, *P(.185, .455), .135, 20); _m_daisy(a, *P(-.165, .455), .155)
        _paper(a, t, 1., .34, .36); _bow(a, *P(0, .02), .78, "rose", t)
    a.save()


def item_bouquet_big():
    """New flowers. He may have overdone it. One of them is a traffic cone."""
    a = Art("item_bouquet_big", bg="paving"); t = -33; k = .86
    with a.part("main", ink=.045):
        for x, y, r, L in ((.17, .60, 46, .28), (.245, 1.10, 9, .30), (.45, 1.22, 2, .34), (.80, 1.08, -34, .34), (.92, .72, -66, .30), (.86, .40, -96, .28)): a.add(place(lance(L, .17, .5, .3), x * k, y * k, r, k), "green" if x < .5 else "leaf", shade=.025)
        a.add(blob([(.16, .40), (.20, .86), (.44, 1.02), (.78, .84), (.84, .46), (.66, .24), (.36, .26)]), "leaf", shade=False)
        cone = place(poly([(-.17, -.24), (.17, -.24), (.045, .27), (-.045, .27)], [.02, .02, .04, .04]), .66 * k, 1.17 * k, -14, k); a.add(cone, "orange", shade=.035)
        for v0, v1 in ((-.12, -.01), (.08, .16)): a.mark(place(poly([(-.3, v0), (.3, v0), (.3, v1), (-.3, v1)], 0), .66 * k, 1.17 * k, -14, k) & cone, "white")
        for fn, x, y, r, *more in ((_m_tulip, .37, 1.09, 1.25, 8, "#ff6fae"), (_m_tulip, .90, .90, 1.25, -30), (_m_daisy, .255, .78, .180, 9), (_m_rose, .80, .66, .165), (_m_blue, .83, .40, .165, 10), (_m_sun, .53, .76, .28),
                                   (_m_rose, .215, .50, .145, "#ff7fb4"), (_m_daisy, .585, .43, .155, 8, "#fff3c4"), (_m_blue, .395, .46, .14, 30)): fn(a, x * k, y * k, r * k, *more)
        _paper(a, t, 1.35 * k, .46, .34); _bow(a, *spots([(0, .05)], 0, 0, t)[0], 1.1 * k, "rose", t)
    a.save()


def item_snorkel():
    """For the Waterway. He is standing on the pavement."""
    a = Art("item_snorkel", bg="paving"); C = "sign_yellow"
    with a.part("main", ink=.026):
        hole = blob([(-.30, .0), (-.265, .165), (-.11, .205), (.02, .165), (.15, .205), (.305, .165), (.34, .0), (.305, -.165), (.15, -.20), (.02, -.175), (-.11, -.20), (-.265, -.165)])
        a.mark(hole, "sky", .16, clip=False)
        a.add(stroke([(-.31, .03), (-.43, .05), (-.50, .02)], .085) - puff(hole, .035), "coal", shade=.015)
        T = [(.135, -.725), (.25, -.775), (.385, -.70), (.445, -.50), (.455, -.10), (.450, .25), (.425, .52)]
        a.add(stroke(T, .092), "blue", shade=.02); a.mark(stroke([(x - .022, y + .004) for x, y in T[3:]], .018), light("blue", 2), .9)
        a.add(stroke([(.440, .40), (.425, .535)], .108), "orange", shade=.018)
        a.add(puff(hole, .062) - hole, C, shade=.022); a.mark((puff(hole, .040) - puff(hole, .022)) & _sbox_(-.36, .02, -.02, .30), "white", .85)
        a.add(rrect(.375, -.02, .12, .09, .02), "coal", shade=False)
        for x in (-.16, .12): a.mark(poly([(x - .09, -.04), (x - .04, -.09), (x + .05, .115), (x + .0, .14)], .012), "white", .5, clip=False)
    a.save()


def _sbox_(x0, y0, x1, y1): return Polygon([(x0, y0), (x1, y0), (x1, y1), (x0, y1)])


# ---- the flower cart ------------------------------------------------------------------------------
WOOD, TRIM = "#e2a05c", "#b4693c"


def _bucket(a, x, y, w=.40, h=.45):
    """Standing on its shelf; y is the rim. No opening to see: this street is drawn flat, from the side."""
    g = a.add(poly([(x - w * .37, y - h), (x + w * .37, y - h), (x + w * .5, y - .03), (x - w * .5, y - .03)], [.04, .04, .01, .01]), "chrome", shade=.055)
    for v in (.36, .70): a.mark(poly([(x - w, y - h * v - .012), (x + w, y - h * v - .012), (x + w, y - h * v + .012), (x - w, y - h * v + .012)], 0) & within(g), "steel")
    a.mark(stroke([(x - w * .30, y - .10), (x - w * .255, y - h + .09)], .045, .030), "white", .9)
    a.line([(x - w * .405, y - .075), (x - w * .28, y - .195), (x, y - .240), (x + w * .28, y - .195), (x + w * .405, y - .075)], .026, "iron", taper=False)
    a.add(rrect(x - w * .5 - .025, y - .055, w + .05, .075, .03), "fog", shade=.018, line=.022)
    for m in (-1, 1): a.mark(ell(x + m * w * .405, y - .080, .022), "iron")


def _clamp(a, x, y, r):
    """So that is why she never moves the cart."""
    Y = "taxi"; t = math.radians(-32); u, v = x + math.cos(t) * r, y + math.sin(t) * r
    a.add(stroke([(x, y), (u, v)], .13), Y, shade=.03)
    a.add(place(poly([(-.19, -.10), (.19, -.10), (.19, .115), (-.19, .115)], [.05, .05, .03, .03]), u + .015, v - .01, -122), Y, shade=.035)
    for m in (-.10, .0, .10): a.mark(place(poly([(m - .030, -.06), (m + .020, -.06), (m + .050, .075), (m, .075)], 0), u + .015, v - .01, -122), "ink")
    a.add(ell(x, y, .165), Y, shade=.035); a.mark(ring(x, y, .118, .020), shadow(Y, 1.2)); a.mark(ell(x, y + .022, .034) | poly([(x - .016, y + .01), (x + .016, y + .01), (x + .026, y - .062), (x - .026, y - .062)], .004), "ink")
    a.mark(stroke([(x - .105, y + .065), (x - .060, y + .112)], .026), "white", .95)


def flower_cart():
    a = Art("flower_cart", bg="paving"); C = .865                                                                                      # C: top of the counter
    with a.part("back"):
        a.add(poly([(-1.10, 1.78), (1.10, 1.78), (1.00, 2.02), (-1.00, 2.02)], .05), "#6d2f5a", shade=False)                           # the shade under the awning
        for x in (-.99, .99): a.add(rrect(x - .045, C - .15, .09, 1.2, .02), WOOD, shade=.025)
        a.add(rrect(-1.02, C - .17, 2.04, .18, .02), TRIM, shade=False)
        for x, y, t, L in ((-.88, -.05, 26, .44), (-.70, -.05, -4, .36), (.60, -.05, 14, .40), (.82, -.05, -18, .46), (.40, -.05, -4, .30)): a.add(place(lance(L, .17, .5, .35), x, C + y, t), "pine" if t > 0 else "leaf", shade=.025)
    with a.part("front"):
        a.add(stroke([(.90, .56), (1.08, .58), (1.26, .67)], .080), WOOD, shade=.02); a.add(stroke([(1.205, .640), (1.285, .685)], .115), "coal", shade=.02)         # handle
        a.add(poly([(.76, .42), (.90, .42), (.87, .0), (.765, .0)], .02), TRIM, shade=.025)                                             # prop
        g = a.add(poly([(-1.10, C - .04), (1.04, C - .04), (.96, .37), (.60, .315), (-.70, .315), (-1.02, .37)], [.02, .02, .10, .2, .2, .10]), WOOD, shade=.075)
        for p in ([(-1.07, .665), (-.2, .655), (1.01, .665)], [(-1.04, .510), (-.2, .495), (.98, .510)]): a.mark(stroke(p, .022) & within(g), TRIM)
        for x, y in ((-.48, .74), (.18, .59), (.15, .75), (-.54, .585)): a.mark(stroke([(x, y), (x + .10, y + .004)], .014, .008), TRIM, .8)
        for x0, x1 in ((-1.06, -.56), (.16, 1.08)): a.add(rrect(x0, .435, x1 - x0, .085, .03), TRIM, shade=.02)                          # shelves for the buckets
        a.add(rrect(-1.20, C - .11, 2.34, .115, .045), light(WOOD, .7), shade=.03); a.mark(rrect(-1.12, C - .045, .55, .020, .01), "white", .8)
        x, y, r = -.20, .405, .395
        a.add(ell(x, y, r), "#6b4436", shade=.05); a.add(ell(x, y, r * .78), "#43294a", shade=False)
        for i in range(4): a.add(place(rrect(-.030, -r * .80, .060, r * 1.60, 0), x, y, 45 * i + 12), "tan", shade=False)
        a.add(ring(x, y, r * .86, r * .17), "#c98350", shade=.025)
        a.mark(pie(x, y, r * .96, 112, 152) - ell(x, y, r * .88), "white", .35)
        _clamp(a, x, y, r * .92)
        for x in (-.81, .41, .86): _bucket(a, x, C + .085)
        plug(a, .004)
    with a.part("awning"):
        n = 9; w = 2.58 / n; P = lambda q: 1.875 + .42 * math.sqrt(max(0, 1 - (q / 1.36) ** 2))
        for i in range(n):
            x0, x1 = -1.29 + i * w, -1.29 + (i + 1) * w; top = [x0 + (x1 - x0) * j / 6 for j in range(7)]
            g = Polygon([(x0, 1.885), *[(u * .93, P(u)) for u in top], (x1, 1.885)]).union(ell((x0 + x1) / 2, 1.890, w / 2, .085)); a.add(g, "rose" if i % 2 == 0 else "cream", shade=.045, line=.020)
        a.mark(stroke([(-1.20, 1.920), (0, 1.935), (1.20, 1.920)], .016), "ink", .22)
        a.mark(stroke([(-.93, 2.10), (-.62, 2.205), (-.30, 2.255)], .030, .020), "white", .75)
    with a.part("sign", at=(0, 2.115), text=True):
        a.add(rrect(-.47, -.135, .94, .27, .10), "#5b3a78", shade=.03); a.mark(letters("Mabel's", 0, -.072, .235, "Lilita"), "#ffe9b0")
    with a.part("lit", lit=True, ink=.018):                                                                                           # bulbs along the awning after dark
        for i in range(1, 9): x = -1.29 + i * 2.58 / 9; a.add(ell(x, 1.825, .036, .042), ("butter", "#ffc1dc", "mint")[i % 3], shade=False, line=False)
    for i in range(1, 9): a.glow(-1.29 + i * 2.58 / 9, 1.825, .26, ("butter", "#ffc1dc", "mint")[i % 3], .7)
    a.glow(0, 1.45, 1.25, "amber", .55)
    a.anchor("mabel", -.27, C - .055); a.anchor("slot1", -.81, C + .08); a.anchor("slot2", .41, C + .08); a.anchor("slot3", .86, C + .08)
    a.save()


ALL = [daisy, tulip, sunflower, rose, forget_me_not, dandelion, cactus, broccoli, cauliflower, flytrap, plastic, lavender, bluebell, water_lily]
BLOOMS = [daisy_bloom, tulip_bloom, sunflower_bloom, rose_bloom, forget_me_not_bloom, dandelion_bloom, cactus_bloom, broccoli_bloom, cauliflower_bloom, flytrap_bloom, plastic_bloom, lavender_bloom, bluebell_bloom, water_lily_bloom]
CART = [flower_cart]
ITEMS = [item_glasses, item_umbrella, item_mitt, item_cake, item_mints, item_bouquet_small, item_bouquet_big, item_snorkel]

if __name__ == "__main__": draw(*ALL, *BLOOMS, *CART, *ITEMS, sheet="sheet_flowers")
