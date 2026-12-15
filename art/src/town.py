"""The far side of the street: the café's neighbours, the skyline and sky behind them, the plants and the street furniture.
Backdrop: full of charm, but calmer than the traffic in front of it.

Buildings stand with the middle of the doorstep on (0, 0). Doors are not always in the middle of the house, so every building also has
the anchors "left" and "right": where its walls meet the ground. Use those to pack a street."""
import os, random, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *

SKY = "#a9dcf5"
GLASS, GLASS2 = "#8fd9ea", "#6fb9cf"                 # window glass by day: the top, and the dim shop behind the sill
WARM, WARM2 = "#ffd27a", "#ffb056"                   # the same after dark


# ---- helpers --------------------------------------------------------------------------------------
def box(x, y, w, h): return rrect(x, y, w, h, 0)


def bez(p0, c, p1, n=16):
    """Points along a quadratic curve: p0 to p1, pulled toward c."""
    t = np.linspace(0, 1, n)[:, None]; p0, c, p1 = (np.array(p, float) for p in (p0, c, p1))
    return [tuple(q) for q in (1 - t) ** 2 * p0 + 2 * t * (1 - t) * c + t * t * p1]


def curve(pts, n=12):
    """Points along a smooth open line through pts."""
    p = np.asarray(pts, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1:i + 3]
        for t in np.linspace(0, 1, n, endpoint=False): out.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return out + [tuple(p[-2])]


def bar(pts, w, r=.03):
    """Thick line with square, slightly rounded ends: boards, beams, roof slabs."""
    g = LineString(pts).buffer(w / 2, cap_style="flat", join_style="round"); return g.buffer(-r, 8).buffer(r, 8)


def day(c, k=.24): return mix(c, GLASS, k)           # something seen through a shop window by day ...
def eve(c, k=.30): return mix(c, "#ff9a3c", k)       # ... and with the lights on


def pane(a, g, low=.36):
    """Glass of any shape. Put what is in the window on top with mark(), then call glint()."""
    x0, y0, x1, y1 = g.bounds; a.add(g, GLASS, shade=False)
    if low: a.mark(box(x0, y0, x1 - x0, (y1 - y0) * low) & g, GLASS2, .6)
    return g


def glint(a, g, at=((.10, .24), (.46, .08)), alpha=.5, lean=.46):
    """Two diagonal reflections. at = (where along the bottom, how wide), in fractions of the width."""
    x0, y0, x1, y1 = g.bounds; w = x1 - x0; s = (y1 - y0) * lean
    for t, q in at: a.mark(poly([(x0 + w * t, y0), (x0 + w * (t + q), y0), (x0 + w * (t + q) + s, y1), (x0 + w * t + s, y1)], 0) & g, "white", alpha)


def warm(a, g, low=.40, color=WARM):
    """The same pane after dark. A hair smaller, so that the ink around it stays."""
    g = puff(g, -.011); x0, y0, x1, y1 = g.bounds; a.add(g, color, shade=False, line=False)
    if low: a.mark(box(x0, y0, x1 - x0, (y1 - y0) * low) & g, WARM2, .7)
    return g


def bricks(a, wall, spots, w=.20, h=.085):
    for x, y in spots: a.mark(rrect(x, y, w, h, .02), shadow(wall, .55), .7)


def seams(a, x0, x1, n, y0, y1, color):
    """Short upright joints in a plinth."""
    for i in range(1, n): x = x0 + (x1 - x0) * i / n; a.line([(x, y0), (x, y1)], .016, shadow(color, 1.2), taper=False)


def spines(x, y, w, h, seed):
    """A row of book spines standing on y: [(shape, colour, band)]. The last one leans."""
    R = random.Random(seed); out = []; pal = ["#e8617a", "#f7c95c", "#5f8fe0", "#4fb389", "#f39a5a", "#9b7fe0", "#fff1d2"]; last = None; e = x + w
    while x < e - .17:
        c = R.choice([p for p in pal if p != last]); last = c; bw, bh = R.uniform(.075, .13), h * R.uniform(.68, 1.)
        out.append((rrect(x, y, bw, bh, .012), c, rrect(x, y + bh * R.choice((.2, .7)), bw, .03, 0))); x += bw + .012
    bh = h * .86; g = rrect(x + .02, y, .085, bh, .012); t = lambda q: turn(q, 14, (x + .10, y)); out.append((t(g), R.choice([p for p in pal if p != last]), t(rrect(x + .02, y + bh * .7, .085, .03, 0))))
    return out


def clockface(a, x, y, r, h, m, rim, face="cream", ticks=12, w=None, tone=lambda c: c):
    """A clock that is sure of itself: rim, face, marks, and hands at h:m."""
    if rim: a.add(ell(x, y, r), rim, shade=r * .12)
    q = ell(x, y, r * (.80 if rim else 1)); a.mark(q, tone(face)); r2 = r * (.80 if rim else 1); w = w or r * .085
    for i in range(ticks):
        t = TAU * i / ticks; big = i % (ticks // 4) == 0; r0 = r2 * (.70 if big else .80); a.mark(stroke([(x + math.sin(t) * r0, y + math.cos(t) * r0), (x + math.sin(t) * r2 * .89, y + math.cos(t) * r2 * .89)], w * (.9 if big else .55)), tone("ink"))
    for t, l, k in ((TAU * (h % 12 + m / 60) / 12, .46, 1.25), (TAU * m / 60, .70, .9)):
        a.mark(stroke([(x - math.sin(t) * r2 * .12, y - math.cos(t) * r2 * .12), (x + math.sin(t) * r2 * l, y + math.cos(t) * r2 * l)], w * k * 1.1, w * k * .8), tone("ink"))
    a.mark(ell(x, y, w * 1.25), tone("red"))


# ---- buildings ------------------------------------------------------------------------------------
def bookshop():
    """The roof is an open book, put down on its face so that nobody loses the page."""
    a = Art("bookshop", bg=SKY)
    W, B, D, C = "#b4dfc0", "#79b79c", "#2f6f69", "#5873cc"          # wall, plinth, woodwork, book cover
    L, R, M, E = -1.98, 1.06, -.46, 2.32                              # walls, ridge, eaves
    with a.part("main"):
        a.add(rrect(L, 0, R - L, E + .10, .04), W, shade=.11)
        bricks(a, W, ((-1.90, 1.60), (.82, 1.40), (.70, 1.18), (-.62, 1.58)))
        a.add(rrect(L, 0, R - L, .27, .03), B, shade=.05); seams(a, L, R, 7, .03, .24, B)
        # the pages: a fan of sheets hanging from the spine
        top = (M, 3.86); l0, r0 = L - .20, R + .20
        page = Polygon(bez((M - .04, top[1]), (M - .78, 3.02), (l0, E + .02)) + bez((l0 + .02, E), (M, E + .10), (r0 - .02, E)) + bez((r0, E + .02), (M + .78, 3.02), (M + .04, top[1])))
        a.add(page, "#fff0cf", shade=False)
        for i in range(1, 12):
            t = i / 12; x = l0 + (r0 - l0) * t; k = abs(t - .5) * 2; s = 1 if t > .5 else -1
            a.mark(stroke(bez((M + s * .02, 3.74), (M + s * (.05 + .70 * k), 3.02 + .10 * (1 - k)), (x, E)), .016, .026, smooth=False) & puff(page, -.02), shadow("#fff0cf", 1.1), .8)
        a.mark(page - move(page, 0, -.16), shadow("#fff0cf", 1.2), .35)                                                 # shade under the cover
        covers = [bar(bez((M + s * .06, 3.93), (M + s * .84, 3.08), (M + s * 2.02, E - .06)), .20, .05) for s in (-1, 1)]; spine = rrect(M - .29, 3.74, .58, .33, (.07, .07, .14, .14))
        with a.group():
            for g in covers: a.add(g, C)
        for s, g in zip((-1, 1), covers):
            a.mark(bar(bez((M + s * .25, 3.83), (M + s * .84, 3.16), (M + s * 1.50, E + .34)), .028, 0) & g, light(C, 1.3), .9)
            a.mark(g & ell(M + s * 2.02, E - .06, .30), "gold"); a.mark(g & (ell(M + s * 2.02, E - .06, .33) - ell(M + s * 2.02, E - .06, .30)), shadow(C, 1.5))      # corner guards
        a.add(spine, C, shade=.05)
        a.mark(box(M - .29, 3.80, .58, .035) | box(M - .29, 3.95, .58, .035), "gold")
        # window full of books
        x, y, w, h = -1.80, .42, 1.22, 1.16; g = box(x + .07, y + .07, w - .14, h - .14)
        a.add(rrect(x, y, w, h, .05), D, shade=.03); pane(a, g, 0); books = spines(x + .11, y + .10, w - .24, .40, 5) + spines(x + .11, y + .62, w - .24, .36, 2)
        for q, c, b in books: a.mark(q & g, day(c)); a.mark(b & g, day(light(c, 1.2)))
        a.mark(rrect(x + .07, y + .57, w - .14, .045, 0), D); glint(a, g, alpha=.38)
        a.add(rrect(x - .07, y - .09, w + .14, .12, .03), B, shade=.03)
        # door
        a.add(rrect(-.44, 0, .88, 1.44, (.02, .02, .08, .08)), D, shade=.04); a.add(rrect(-.34, .08, .68, 1.28, (.02, .02, .05, .05)), "#ee7d6c", shade=.04)
        d = rrect(-.24, .60, .48, .66, (.03, .03, .20, .20)); pane(a, d, 0); glint(a, d, ((.05, .30),)); a.add(rrect(-.24, .18, .48, .30, .04), light("#ee7d6c", .5), shade=False, line=.018, ink=shadow("#ee7d6c", 1.4))
        a.add(rrect(-.17, .80, .34, .20, .04), "paper", shade=.015, line=.018); a.mark(letters("SHH", 0, .857, .125, "Lilita"), "ink")
        a.add(ell(.275, .54, .040), "gold", shade=False, line=.016)
    with a.part("lit", lit=True, plain=True):
        q = warm(a, g, 0)
        for b, c, e in books: a.mark(b & q, eve(c)); a.mark(e & q, eve(light(c, 1.2)))
        a.mark(rrect(x + .07, y + .57, w - .14, .045, 0), D)
        q = warm(a, d, 0); a.mark(rrect(-.17, .80, .34, .20, .04), "#fff6dc"); a.mark(letters("SHH", 0, .857, .125, "Lilita"), "ink")
    with a.part("pile", at=(.725, 0), ink=.034):                                                                          # bargains, or the next delivery
        for i, (dx, w, h, c) in enumerate(((0, .45, .13, "#e8617a"), (.03, .39, .11, "#f7c95c"), (-.03, .41, .12, "#5873cc"), (.02, .32, .10, "#f39a5a"))):
            y0 = (0, .13, .24, .36)[i]; b = turn(rrect(dx - w / 2, y0, w, h, .03), (0, 0, 0, -5)[i], (dx, y0)); a.add(b, c, shade=.025, line=.018); a.mark(turn(box(dx + w / 2 - .10, y0 + .025, .10, h - .05), (0, 0, 0, -5)[i], (dx, y0)), "cream")
    with a.part("ribbon", at=(M, 3.75), spin="bob", ink=.034): a.add(Polygon(bez((-.085, .02), (-.14, -.5), (-.07, -1.00)) + [(.03, -.88)] + bez((.13, -1.01), (.03, -.5), (.085, .02))), "#f2545b", shade=.03)
    with a.part("sign", at=(M, 1.94)):
        a.add(rrect(-1.34, -.20, 2.68, .47, .10), "#245e5a", shade=.05); a.add(rrect(-1.26, -.13, 2.52, .34, .06), "#2f7a72", shade=False, line=False)
        a.mark(letters("Chapter Two", 0, -.075, .37, "Lilita"), "#ffe9b0")
    with a.part("signlit", at=(M, 1.94), lit=True, plain=True): a.add(letters("Chapter Two", 0, -.075, .37, "Lilita"), "#fff3c4", shade=False, line=False)
    a.glow(-1.18, 1.0, 1.4, "amber", 1.0); a.glow(0, .92, .8, "butter", .7); a.glow(M, 1.98, 1.5, "butter", .8)
    a.anchor("door", 0, 0); a.anchor("left", L, 0); a.anchor("right", R, 0)
    a.save()


def _drum(a, X, Y, r, what, tone=lambda c: c, frame=True, water=True, glass=True):
    """The round door of a washing machine with something going round in it."""
    if frame: a.add(ell(X, Y, r), tone("#dfe7f2"), shade=r * .12); a.add(ell(X, Y, r * .74), tone("#4fb4de"), shade=False)
    q = ell(X, Y, r * .72); m = lambda g, c, al=1.: a.mark(g & q, tone(c), al); k = r / .25
    if water: m(ell(X, Y - r * .55, r * .95, r * .72), "#7fd0ee")
    if what == "fish":
        f = blob([(X - .085 * k, Y - .01 * k), (X - .02 * k, Y + .050 * k), (X + .06 * k, Y + .035 * k), (X + .10 * k, Y - .01 * k), (X + .05 * k, Y - .050 * k), (X - .03 * k, Y - .055 * k)]) | poly([(X - .07 * k, Y - .01 * k), (X - .145 * k, Y + .055 * k), (X - .125 * k, Y - .01 * k), (X - .145 * k, Y - .07 * k)], .01)
        m(f, "#ff8a3c"); m(ell(X + .058 * k, Y + .008 * k, .014 * k), "ink"); m(ell(X + .09 * k, Y + .085 * k, .014 * k), "white", .9); m(ell(X + .065 * k, Y + .125 * k, .010 * k), "white", .9)
    else:
        for i, c in enumerate(what): m(turn(blob([(X - .02 * k, Y + .02 * k), (X + .06 * k, Y + .11 * k), (X + .15 * k, Y + .06 * k), (X + .17 * k, Y - .05 * k), (X + .10 * k, Y - .02 * k), (X + .03 * k, Y - .01 * k)]), 360 * i / len(what) + 20, (X, Y)), c)
    if glass: a.mark(pie(X, Y, r * .62, 112, 158) - ell(X, Y, r * .46), "white", .8)


def laundrette():
    """Spin City. Somebody was generous with the soap."""
    a = Art("laundrette", bg=SKY)
    W, B, D = "#f9b9c6", "#fff1dc", "#2c8d92"
    L, R, H = -.76, 2.74, 2.50; drums = ((.96, ("#f2545b", "#fff6e6", "#f2545b")), (1.56, "fish"), (2.16, ("#f7c95c", "#8d74d8", "#fff6e6")))
    with a.part("main"):
        a.add(rrect(L, 0, R - L, H, .04), W, shade=.11); bricks(a, W, ((-.69, 1.60), (2.48, 2.20), (-.70, .62), (2.46, 1.66)))
        a.add(rrect(L, 0, R - L, .30, .03), B, shade=.05)
        for i in range(11): a.mark(box(L + i * .3182, .155, .1591, .145) | box(L + .1591 + i * .3182, .03, .1591, .125), "#8fd5cf", .75)
        a.add(rrect(L - .08, H - .10, R - L + .16, .24, .06), B, shade=.05)                                             # coping
        # the window and its row of machines
        x, y, w, h = .56, .44, 2.00, 1.16; g = box(x + .07, y + .07, w - .14, h - .14)
        a.add(rrect(x, y, w, h, .06), D, shade=.03); pane(a, g, 0)
        for X, _ in drums:
            a.mark(rrect(X - .285, y + .0, .57, .88, .04) & g, "#f6f8fb"); a.mark(rrect(X - .285, y + .70, .57, .18, (0, 0, .04, .04)) & g, "#cfdfee")
            a.mark(rrect(X - .22, y + .755, .20, .065, .02), "#8fd5cf"); a.mark(ell(X + .09, y + .788, .036), "coral"); a.mark(ell(X + .20, y + .788, .036), "slate")
        for X, what in drums: _drum(a, X, y + .385, .245, what)
        glint(a, g, ((.05, .09), (.17, .03), (.60, .09)), .34)
        a.add(rrect(x - .07, y - .10, w + .14, .13, .03), B, shade=.03)
        # door
        a.add(rrect(-.44, 0, .88, 1.44, (.02, .02, .08, .08)), D, shade=.04); d = rrect(-.34, .09, .68, 1.26, (.02, .02, .05, .05)); pane(a, d); glint(a, d, ((-.05, .36), (.50, .10)), .5, .25)
        a.add(rrect(-.27, .60, .54, .085, .04), "#fff1dc", shade=.015, line=.018)
    with a.part("lit", lit=True, plain=True):
        q = warm(a, g, 0)
        for X, what in drums:
            a.mark(rrect(X - .285, y + .0, .57, .88, .04) & q, "#fff2d0"); a.mark(rrect(X - .285, y + .70, .57, .18, (0, 0, .04, .04)) & q, "#ffdca0")
            a.mark(ell(X, y + .385, .245), "#a86a5a"); k = 0 if what == "fish" else .30; a.mark(ell(X, y + .385, .185), "#4fb4de" if not k else "#ff9440"); _drum(a, X, y + .385, .245, what, lambda c: mix(c, "#ff9c48", k), False)      # the fish has its own light
        warm(a, d - puff(rrect(-.27, .60, .54, .085, .04), .012))
    with a.part("sign", at=(1.02, 1.98)):
        a.add(rrect(-1.12, -.20, 2.50, .46, .10), "#1f747b", shade=.05); a.add(rrect(-1.04, -.13, 2.34, .33, .06), "#2c8d92", shade=False, line=False)
        a.mark(letters("Spin City", .43, -.08, .39, "Lilita"), "#fff3d6")
    with a.part("signlit", at=(1.02, 1.98), lit=True, plain=True): a.add(letters("Spin City", .43, -.08, .39, "Lilita"), "#fffbe0", shade=False, line=False)
    wash = ("#f2545b", "#fff6e6", "#f7c95c", "#fff6e6")                                                              # the sign: only the washing turns, not the glass
    with a.part("porthole", at=(.04, 2.02), ink=.045): _drum(a, 0, 0, .44, (), glass=False)
    with a.part("drum", at=(.04, 2.02), spin="wheel", plain=True): _drum(a, 0, 0, .44, wash, frame=False, water=False, glass=False)
    with a.part("glass", at=(.04, 2.02), plain=True): _drum(a, 0, 0, .44, (), frame=False, water=False)
    with a.part("foam"):
        a.add(puff(puff(unary_union([rrect(L - .12, H + .06, R - L + .24, .20, .08)] + [ell(X, Y, r) for X, Y, r in ((-.66, 2.72, .24), (-.28, 2.88, .30), (.20, 3.02, .40), (.72, 2.92, .34), (1.12, 2.80, .24), (1.46, 2.74, .20), (1.80, 2.80, .25), (2.22, 2.84, .29), (2.62, 2.70, .23),
                            (-.72, 2.50, .16), (-.46, 2.54, .15), (1.02, 2.56, .17), (1.26, 2.48, .16), (1.50, 2.58, .14), (2.56, 2.50, .17), (2.78, 2.56, .14))]), .02), -.02), "#fdfdff", shade=.075)
        for X, Y, r, p in ((-.28, 2.88, .22, 120), (.20, 3.02, .31, 110), (.72, 2.92, .25, 60), (2.22, 2.84, .21, 100), (1.80, 2.80, .16, 130)): a.mark(stroke([(X + math.cos(math.radians(t)) * r, Y + math.sin(math.radians(t)) * r) for t in np.linspace(p - 48, p + 48, 14)], [.026, .042, .042, .026], smooth=False), "#cfe3f7")
    with a.part("bubbles", at=(.6, 3.5), spin="bob", ink=.026):
        for X, Y, r in ((.20, .16, .13), (.52, -.02, .08), (1.28, -.26, .105)): a.add(ell(X, Y, r), "#d9f5ff", shade=r * .22, line=False); a.mark(ell(X - r * .34, Y + r * .36, r * .26), "white")
    a.glow(.80, 1.05, 1.3, "amber", .40); a.glow(2.25, 1.05, 1.3, "amber", .40); a.glow(0, .75, .95, "butter", .8); a.glow(1.2, 2.0, 1.5, "butter", .8)
    a.anchor("door", 0, 0); a.anchor("left", L, 0); a.anchor("right", R, 0)
    a.save()


def clocks(a, x, y, g, tone):
    """What the clock shop has in its window. Every one of them is right, according to itself."""
    m = lambda q, c, al=1.: a.mark(q & g, tone(c), al)
    m(rrect(x + .62, y + .07, .27, .80, (.02, .02, .13, .13)), "#9a5a4c"); m(box(x + .675, y + .14, .16, .34), "#57304a"); m(stroke([(x + .755, y + .46), (x + .735, y + .26)], .022), "gold"); m(ell(x + .733, y + .24, .045), "gold")
    for q in (-.10, .10): m(ell(x + .30 + q, y + .415, .058), "coral")
    m(stroke([(x + .20, y + .12), (x + .17, y + .06)], .035) | stroke([(x + .40, y + .12), (x + .43, y + .06)], .035), "#57304a"); m(ell(x + .30, y + .25, .175), "coral")
    m(ell(x + .30, y + .80, .165), "#4f8fd0")
    for X, Y, r, hh, mm in ((x + .755, y + .72, .10, 3, 0), (x + .30, y + .25, .135, 7, 40), (x + .30, y + .80, .125, 1, 25)): clockface(a, X, Y, r, hh, mm, None, "#fff6e2", 4, r * .13, tone)


def clock_shop():
    """Later. A cuckoo clock with a front door. No two clocks agree, and the cuckoo has stopped trying."""
    a = Art("clock_shop", bg=SKY)
    W, D, C, P, G = "#e3b07a", "#6d3f55", "#a2545c", "#b27459", "#57b3a6"          # planks, dark wood, roof, plinth, paint
    L, R, M, top = -1.72, .64, -.54, 4.00
    under = lambda x: top - .17 - 1.01 * abs(x - M)                                                                   # underside of the roof
    for i, (s, n) in enumerate(((-1, 1.02), (1, .52))):                                                               # pine cone weights on chains
        with a.part(f"weight{i}", at=(M + s * 1.50, 2.36), spin="bob", ink=.036):
            a.add(stroke([(0, 0), (0, -n)], .034), "gold", shade=False, line=False)
            a.add(blob([(0, -n + .05), (.10, -n - .03), (.125, -n - .18), (.07, -n - .34), (0, -n - .42), (-.07, -n - .34), (-.125, -n - .18), (-.10, -n - .03)]), "#b5764a", shade=.04)
            for w, y in ((.07, -.06), (.10, -.15), (.085, -.24), (.05, -.32)): a.line([(-w, -n + y + .03), (0, -n + y - .02), (w, -n + y + .03)], .020, "#74423c")
    with a.part("main"):
        a.add(poly([(L, 0), (R, 0), (R, under(R) + .05), (M, under(M) + .05), (L, under(L) + .05)], .02), W, shade=.11)
        for i in range(1, 9): x = L + (R - L) * i / 9; a.mark(box(x - .010, 0, .020, 4.1), shadow(W, .7), .55)
        a.add(rrect(L, 0, R - L, .27, .03), P, shade=.05); seams(a, L, R, 6, .03, .24, P)
        n = 7; lace = unary_union([ell(M + s * (.12 + .235 * i), under(M + .12 + .235 * i) - .015, .125) for i in range(n) for s in (-1, 1)] + [ell(M, under(M) - .06, .16)])
        a.add(lace, "#ffe2b0", shade=.02, line=.020)                                                                  # carved trim under the roof
        with a.group():
            for s in (-1, 1): a.add(bar([(M - s * .08, top + .08), (M + s * 1.84, top - 1.84 * 1.01)], .25, .05), C)
        for s in (-1, 1): a.mark(bar([(M + s * .12, top - .06), (M + s * 1.68, top + .06 - 1.68 * 1.01)], .030, 0), light(C, 1.4), .8)
        for k in (48, -48, 0): a.add(turn(blob([(M, top - .02), (M + .085, top + .10), (M + .065, top + .25), (M, top + .36), (M - .065, top + .25), (M - .085, top + .10)]), k, (M, top - .02)), G if k else light(G, .7), shade=.03)
        # the big clock
        a.add(ell(M, 2.52, .545), D, shade=.06); a.add(ell(M, 2.52, .450), "#fff3da", shade=.03)
        for i in range(12):
            t = TAU * i / 12; r0 = .32 if i % 3 == 0 else .37; a.mark(stroke([(M + math.sin(t) * r0, 2.52 + math.cos(t) * r0), (M + math.sin(t) * .405, 2.52 + math.cos(t) * .405)], .044 if i % 3 == 0 else .026), "ink")
        # the cuckoo's hatch, shutters open
        for s in (-1, 1): a.add(poly([(M + s * .20, 3.12), (M + s * .37, 3.08), (M + s * .37, 3.30), (M + s * .20, 3.38)], .012), G, shade=.02, line=.02)
        a.add(rrect(M - .255, 3.06, .51, .50, (.01, .01, .25, .25)), D, shade=.03); a.add(rrect(M - .185, 3.10, .37, .39, (.01, .01, .18, .18)), "#35204a", shade=False, line=False)
        # window
        x, y, w, h = L + .16, .42, 1.02, 1.08; g = box(x + .07, y + .07, w - .14, h - .14)
        a.add(rrect(x, y, w, h, .05), D, shade=.03); pane(a, g); clocks(a, x, y, g, day); glint(a, g, alpha=.34)
        a.add(rrect(x - .06, y - .09, w + .12, .12, .03), P, shade=.03)
        # door
        a.add(rrect(-.42, 0, .84, 1.42, (.02, .02, .10, .10)), D, shade=.04); a.add(rrect(-.33, .08, .66, 1.26, (.02, .02, .07, .07)), G, shade=.04)
        for q in (-.11, .11): a.line([(q, .12), (q, 1.30)], .018, shadow(G, 1.2), taper=False)
        d = ell(0, .94, .205); a.add(ell(0, .94, .255), D, shade=.02); pane(a, d, 0); glint(a, d, ((.10, .34),)); a.add(ell(.24, .56, .040), "gold", shade=False, line=.016)
    with a.part("lit", lit=True, plain=True):
        q = warm(a, g); clocks(a, x, y, q, eve); warm(a, d, 0); a.add(ell(M, 2.52, .435), "#fff0b8", shade=False, line=False)
        for i in range(12):
            t = TAU * i / 12; r0 = .32 if i % 3 == 0 else .37; a.mark(stroke([(M + math.sin(t) * r0, 2.52 + math.cos(t) * r0), (M + math.sin(t) * .405, 2.52 + math.cos(t) * .405)], .044 if i % 3 == 0 else .026), "ink")
    with a.part("hour", at=(M, 2.52), plain=True): a.add(turn(stroke([(0, -.05), (0, .20)], .060, .048), 55), "ink", shade=False, line=False)
    with a.part("minute", at=(M, 2.52), spin="wheel", plain=True): a.add(turn(stroke([(0, -.08), (0, .32)], .048, .030), -62), "ink", shade=False, line=False); a.mark(ell(0, 0, .050), "red")
    with a.part("cuckoo", at=(M, 3.10), spin="bob", ink=.034):
        q = 1.36; S = lambda *p: [(x * q, y * q) for x, y in p]                                                       # it has seen enough
        a.add(stroke([(-.21, -.02), (.23, -.02)], .060), "#b5764a", shade=False, line=.016)
        a.add(blob(S((-.21, .19), (-.15, .05), (.0, .01), (.12, .06), (.16, .17), (.115, .265), (.01, .29), (-.065, .205), (-.14, .165))), "#ffcf4d", shade=.035)
        a.add(blob(S((-.15, .155), (-.03, .175), (.02, .105), (-.04, .045), (-.11, .075))), "orange", shade=.018, line=.018); a.add(poly(S((.13, .215), (.26, .165), (.13, .13)), .015), "coral", shade=False, line=.018)
        a.add(ell(.070 * q, .200 * q, .046 * q), "white", shade=False, line=.016); a.mark(pie(.070 * q, .206 * q, .052 * q, 0, 180), shadow("#ffcf4d", .7)); a.line(S((.018, .206), (.124, .206)), .020, taper=False); a.mark(ell(.082 * q, .184 * q, .016 * q), "ink")
    with a.part("sign", at=(M, 1.80)):
        a.add(poly([(-1.02, -.20), (1.02, -.20), (.90, .02), (1.02, .24), (-1.02, .24), (-.90, .02)], .05), D, shade=.05); a.mark(poly([(-.86, -.13), (.86, -.13), (.76, .02), (.86, .17), (-.86, .17), (-.76, .02)], .03), light(D, .5))
        a.mark(letters("Later", 0, -.095, .41, "Lilita"), "#ffe3a3")
    with a.part("signlit", at=(M, 1.80), lit=True, plain=True): a.add(letters("Later", 0, -.095, .41, "Lilita"), "#fff3c4", shade=False, line=False)
    a.glow(x + .51, .95, 1.3, "amber", 1.0); a.glow(0, .94, .6, "butter", .7); a.glow(M, 2.52, 1.0, "butter", .8); a.glow(M, 1.84, 1.1, "butter", .6)
    a.anchor("door", 0, 0); a.anchor("left", L, 0); a.anchor("right", R, 0)
    a.save()


def shell(a, cx, cy, r, color, band, turns=2.1, sx=1.04, sy=.95):
    """A big spiral shell, seen from the side, like Otto's but quieter: one band, one ink line."""
    a.add(blob([(cx + math.cos(t) * r * sx * (1 + .035 * math.sin(2 * t + .6)), cy + math.sin(t) * r * sy * (1 + .03 * math.cos(3 * t))) for t in np.linspace(0, TAU, 14, endpoint=False)]), color, shade=.12)
    def spiral(a0, k, w0, w1, r0=.05, n=150):
        P, W = [], []
        for i in range(n):
            t = i / (n - 1); ang = math.radians(a0 - t * 360 * turns); q = r * (r0 + (k - r0) * t ** .95); P.append((cx + math.cos(ang) * q * sx, cy + math.sin(ang) * q * sy)); W.append(w0 + (w1 - w0) * t)
        return P, W
    a.mark(stroke(*spiral(-70, .80, r * .03, r * .20), smooth=False), band); a.line(spiral(110, .86, 0, 0)[0], .034, "ink", taper=False)


def parcels(a, x, y, g, tone, small=False):
    """The backlog, stacked in the window."""
    m = lambda q, c, al=1.: a.mark(q & g, tone(c), al); tape = "#f6dfb4"
    for X, Y, w, h, c in (((.02, 0, .34, .26, "#c98d5f"), (.30, 0, .26, .20, "#dca870"), (.07, .26, .25, .20, "#b97a55"), (.34, .20, .19, .16, "#c98d5f"), (.11, .46, .17, .13, "#e0b27c")) if not small else ((.05, 0, .30, .22, "#dca870"), (.12, .22, .20, .15, "#c98d5f"))):
        m(rrect(x + X, y + Y, w, h, .015), c); m(box(x + X + w * .42, y + Y, w * .16, h), tape); m(box(x + X, y + Y + h * .44, w, .03), tape, .8)
    if small:
        for i in range(3): m(turn(rrect(x + .36, y + .02 + i * .05, .19, .035, .01), (2, -3, 4)[i], (x + .45, y + .02)), "#fff6e2")


def snail_mail():
    """The post office is in no hurry, and it shows: a shell on the roof and two eyes on stalks."""
    a = Art("snail_mail", bg=SKY)
    W, S, B, N = "#e88c7a", "#fff0d8", "#dfbf9f", "#4468ba"              # brick, stone, plinth, postal blue
    L, R, H = -1.98, 1.98, 2.14
    with a.part("shell", at=(-.56, 2.56)): shell(a, 0, .58, .98, "#66bfa8", "#9ddfc8"); a.mark(blob([(-.72, .86), (-.58, 1.10), (-.34, 1.30), (-.22, 1.34), (-.40, 1.12), (-.56, .92)]), "#d6f7ea", .9)
    for i, (x, dx, h) in enumerate(((1.36, .10, .68), (.96, -.04, .86))):                                           # lamp posts, or eyes
        with a.part(f"eye{i}", at=(x, 2.56)):
            a.add(stroke([(0, -.10), (dx * .3, h * .5), (dx, h)], [.16, .115, .115]), "#66bfa8", shade=.03)
            a.add(ell(dx, h + .19, .225, .235), S, shade=.045); a.mark(ell(dx + .065, h + .185, .085, .105), "ink"); a.mark(ell(dx + .040, h + .225, .030), "white")
    with a.part("main"):
        a.add(rrect(L, 0, R - L, H + .3, .03), W, shade=.11); bricks(a, W, ((-1.66, 1.84), (-.86, 1.86), (.68, 1.80), (1.50, 1.86), (-.86, .56), (.68, .84)))
        a.add(rrect(L, 0, R - L, .30, .03), B, shade=.05); seams(a, L, R, 9, .03, .27, B)
        for x in (L - .03, R - .19): a.add(rrect(x, .28, .22, H - .22, .02), S, shade=.04); a.add(rrect(x - .04, .28, .30, .12, .02), S, shade=.03)
        a.add(rrect(L - .12, H, R - L + .24, .34, .04), S, shade=.05); a.add(rrect(L - .22, H + .30, R - L + .44, .17, .05), S, shade=.05)            # frieze and cornice
        # arched windows with parcels
        wins = []
        for x in (-1.64, .88):
            a.add(rrect(x, .52, .76, 1.18, (.03, .03, .38, .38)), S, shade=.03); g = rrect(x + .09, .60, .58, 1.01, (.02, .02, .29, .29)); pane(a, g, 0); parcels(a, x + .09, .60, g, day, x > 0); wins.append((x, g))
            glint(a, g, ((.04, .24), (.46, .08)), .42); a.add(rrect(x - .06, .42, .88, .13, .03), S, shade=.03)
        # double door
        a.add(rrect(-.64, 0, 1.28, 1.62, (.02, .02, .10, .10)), S, shade=.05); a.add(rrect(-.52, .06, 1.04, 1.44, (.01, .01, .06, .06)), "#34406f", shade=False); doors = []
        for s in (-1, 1):
            x = -.47 if s < 0 else .015; a.add(rrect(x, .08, .455, 1.36, .03), N, shade=.03, line=.02); g = rrect(x + .085, .74, .285, .58, (.02, .02, .14, .14)); pane(a, g, 0); glint(a, g, ((-.1, .45),)); doors.append(g)
            a.add(rrect(x + .085, .50, .285, .10, .03), "gold", shade=.015, line=.018); a.mark(rrect(x + .125, .535, .205, .025, .01), "ink"); a.mark(rrect(x + .085, .17, .285, .22, .03) - rrect(x + .105, .19, .245, .18, .02), shadow(N, 1.2))
        a.add(rrect(-.80, -.01, 1.60, .12, .03), B, shade=.03)
    with a.part("lit", lit=True, plain=True):
        for x, g in wins: q = warm(a, g, 0); parcels(a, x + .09, .60, q, eve, x > 0)
        for g in doors: warm(a, g, 0)
    for i, (x, dx, h) in enumerate(((1.36, .10, .68), (.96, -.04, .86))):
        with a.part(f"eye{i}_lit", at=(x, 2.56), lit=True, plain=True): a.add(ell(dx, h + .19, .212, .222), "#ffeeb0", shade=False, line=False); a.mark(ell(dx + .065, h + .185, .085, .105), "ink"); a.mark(ell(dx + .040, h + .225, .030), "white")
    with a.part("sign", at=(0, 2.34)):
        a.add(rrect(-1.34, -.22, 2.68, .50, .12), shadow(N, .9), shade=.05); a.add(rrect(-1.26, -.15, 2.52, .37, .08), N, shade=False, line=False)
        a.mark(letters("Snail Mail", .20, -.085, .385, "Lilita"), "#fff3d6")
        a.add(turn(rrect(-1.11, -.085, .36, .25, .03), 5, (-.93, .04)), S, shade=.02, line=.018); a.mark(turn(stroke([(-1.09, .145), (-.93, .03), (-.77, .145)], .024, smooth=False), 5, (-.93, .04)), shadow(S, 1.6)); a.mark(ell(-.93, .035, .042), "red")
    with a.part("signlit", at=(0, 2.34), lit=True, plain=True): a.add(letters("Snail Mail", .20, -.085, .385, "Lilita"), "#fffbe0", shade=False, line=False)
    a.glow(-1.26, 1.1, 1.2, "amber", .9); a.glow(1.26, 1.1, 1.2, "amber", .9); a.glow(0, 1.0, 1.0, "butter", .7); a.glow(0, 2.36, 1.5, "butter", .7); a.glow(1.46, 3.43, .75, "butter", 1.0); a.glow(.92, 3.61, .75, "butter", 1.0)
    a.anchor("door", 0, 0); a.anchor("left", L, 0); a.anchor("right", R, 0)
    a.save()


def cinema():
    """The picture house. The film is four hours long and starts late."""
    a = Art("cinema", bg=SKY)
    W, G, N, B = "#9aa0ea", "#ffd069", "#e0557f", "#5f62b8"             # plaster, gold, neon sign, plinth
    L, R = -2.02, 2.02
    with a.part("main"):
        a.add(rrect(L, 0, R - L, 2.2, .02), W, shade=.10)
        for x, h, r in ((2.02, 2.80, .20), (1.34, 3.28, .20), (.72, 3.74, .24)):                                      # three steps up to the sign
            a.add(rrect(-x, 1.9, 2 * x, h - 1.9, (0, 0, r, r)), W, shade=.10); a.add(rrect(-x - .05, h - .15, 2 * x + .10, .20, (.05, .05, .10, .10)), G, shade=.045)
        for x0, n, h in ((.40, 2, 1.22), (.88, 3, .74), (1.54, 3, .24)):
            for i in range(n):
                for s in (-1, 1): a.mark(rrect(s * (x0 + i * .155) - .03, 2.28, .06, h, .03), shadow(W, .7), .75)
        a.add(rrect(L, 0, R - L, .24, .03), B, shade=.05)
        # doors with portholes
        a.add(rrect(-.66, 0, 1.32, 1.60, .03), G, shade=.04); a.add(box(-.57, .05, 1.14, 1.5), "#3a2350", shade=False); ports = []
        for s in (-1, 1):
            x = -.53 if s < 0 else .015; a.add(rrect(x, .07, .515, 1.46, .03), "#c2446b", shade=.03, line=.02)
            X = x + .2575; g = ell(X, 1.02, .145); a.add(ell(X, 1.02, .185), G, shade=.015, line=.018); pane(a, g, 0); glint(a, g, ((.08, .34),)); ports.append(g)
            a.add(rrect(-.085 if s < 0 else .035, .48, .050, .42, .025), G, shade=False, line=.016); a.mark(rrect(x + .05, .12, .415, .17, .02), G, .9)
        # the box office, sold out
        a.add(rrect(-1.80, .24, .90, 1.30, (.02, .02, .03, .03)), B, shade=.04); t = rrect(-1.70, .62, .70, .80, (.03, .03, .34, .34)); pane(a, t, 0); glint(a, t, ((.02, .22), (.36, .08)))
        a.add(rrect(-1.87, .50, 1.04, .13, .03), G, shade=.03); a.mark(pie(-1.35, .625, .13, 0, 180), "#4a4a86")
        a.add(turn(rrect(-1.65, .90, .60, .24, .04), 5, (-1.35, 1.02)), "paper", shade=.02, line=.018); a.mark(turn(letters("SOLD OUT", -1.35, .965, .128, "Lilita"), 5, (-1.35, 1.02)), "red")
        # a poster: the moon, a long road, somebody small
        a.add(rrect(.92, .36, .86, 1.16, .03), G, shade=.03); q = box(1.00, .44, .70, 1.00); a.add(q, "#3d3f8f", shade=False, line=.018); poster(a, q)
    with a.part("lit", lit=True, plain=True):
        for g in ports: warm(a, g, 0)
        g = warm(a, t, 0); a.mark(pie(-1.35, .625, .13, 0, 180) & g, "#8a4a3a"); a.mark(turn(rrect(-1.65, .90, .60, .24, .04), 5, (-1.35, 1.02)), "#fff6dc"); a.mark(turn(letters("SOLD OUT", -1.35, .965, .128, "Lilita"), 5, (-1.35, 1.02)), "red")
        a.add(puff(q, -.01), "#5658b8", shade=False, line=False); poster(a, puff(q, -.01))
    with a.part("blade", at=(0, 3.14)):
        a.add(star(0, 1.00, 5, .20, .10, 0, .03), G, shade=.03)
        a.add(rrect(-.29, -.92, .58, 1.82, .24), N, shade=.05); a.mark(rrect(-.235, -.86, .47, 1.70, .19) - rrect(-.21, -.835, .42, 1.65, .17), light(N, 1.7), .9)
        for i, c in enumerate("CINEMA"): a.mark(letters(c, 0, .605 - i * .228, .265, "Lilita"), "#fff3d6")
    with a.part("blade_lit", at=(0, 3.14), lit=True, plain=True):
        for i, c in enumerate("CINEMA"): a.add(letters(c, 0, .605 - i * .228, .265, "Lilita"), "#fffbe0", shade=False, line=False)
    bulbs = [(-1.86 + i * 3.72 / 16, y) for y in (-.405, .435) for i in range(17)]
    with a.part("marquee", at=(0, 1.96)):
        a.add(rrect(-1.98, -.48, 3.96, .99, .12), N, shade=.06); a.add(rrect(-1.80, -.33, 3.60, .69, .05), "#fffaf0", shade=.03)
        for y in (-.20, .065, .27): a.mark(box(-1.74, y, 3.48, .012), shadow("white", .8), .6)
        a.mark(letters("NOW SHOWING:", 0, .105, .235, "Overpass"), "ink"); a.mark(letters("A LONG WAIT", 0, -.255, .405, "Overpass"), "#c93b5f")
        for x, y in bulbs: a.mark(ell(x, y, .040), "#fff0b0")
    with a.part("marquee_lit", at=(0, 1.96), lit=True, plain=True):
        a.add(rrect(-1.79, -.32, 3.58, .67, .05), "#fff4cf", shade=False, line=False); a.mark(letters("NOW SHOWING:", 0, .105, .235, "Overpass"), "ink"); a.mark(letters("A LONG WAIT", 0, -.255, .405, "Overpass"), "#c93b5f")
        for x, y in bulbs: a.mark(ell(x, y, .044), "#fffbe0", clip=False)
    a.glow(0, 1.96, 2.6, "butter", .35); a.glow(-1.95, 2.0, 1.2, "butter", .6); a.glow(1.95, 2.0, 1.2, "butter", .6); a.glow(0, 3.2, 1.3, "rose", .8); a.glow(0, .8, 1.1, "amber", .8); a.glow(-1.35, 1.0, .8, "amber", .7)
    a.anchor("door", 0, 0); a.anchor("left", L, 0); a.anchor("right", R, 0)
    a.save()


def poster(a, q):
    m = lambda g, c, al=1.: a.mark(g & q, c, al); x, y, _, _ = q.bounds
    m(ell(x + .40, y + .62, .215), "#ffe9a8"); m(poly([(x - .1, y - .1), (x + .9, y - .1), (x + .9, y + .34), (x + .45, y + .42), (x - .1, y + .28)], .05), "#7a5fc9"); m(poly([(x + .22, y - .1), (x + .56, y - .1), (x + .50, y + .40), (x + .46, y + .40)], 0), "#b59af0")
    s = ell(x + .43, y + .50, .085, .080) | stroke([(x + .29, y + .425), (x + .52, y + .425), (x + .575, y + .52)], .05) | stroke([(x + .57, y + .51), (x + .62, y + .60)], .016) | stroke([(x + .57, y + .51), (x + .555, y + .61)], .016); m(s, "ink")
    for X, Y in ((.10, .86), (.60, .90), (.14, .62)): m(ell(x + X, y + Y, .012), "white")


def breads(a, x, y, g, tone):
    """Loaves, buns and a cake in the bakery window, x and y at its lower left corner."""
    m = lambda q, c, al=1.: a.mark(q & g, tone(c), al); C, K = "#d98f4c", "#ffd9a0"
    m(box(x - .1, y + .50, 1.4, .04), "#8a5a44")
    for X, s in ((.20, 1.), (.53, .9)):                                                                               # two round loaves
        m(ell(x + X, y + .11 * s, .165 * s, .135 * s), C)
        for k in (-.07, .0, .07): m(stroke([(x + X + k - .02, y + .13 * s), (x + X + k + .03, y + .21 * s)], .022), K)
    for i, (X, d) in enumerate(((.76, 7), (.85, -1), (.94, -9))): m(turn(rrect(x + X - .04, y + .06, .085, .40, .04), d, (x + .85, y)), (C, "#e7a55f", C)[i])
    m(poly([(x + .69, y - .02), (x + 1.01, y - .02), (x + 1.05, y + .20), (x + .65, y + .20)], .02), "#a5684a"); m(box(x + .64, y + .12, .42, .025), "#c98a63")
    for X in (.14, .36): m(ell(x + X, y + .61, .105, .085), "#e7a55f"); m(ell(x + X - .02, y + .655, .05, .022), K)                   # buns
    m(rrect(x + .60, y + .56, .34, .17, .02), "#fff6e6"); m(rrect(x + .60, y + .63, .34, .035, 0), "#f2738f"); m(rrect(x + .57, y + .54, .40, .025, .01), "#8fb7e8"); m(ell(x + .77, y + .755, .035), "red")


def bakery():
    """A slice of toast with a front door. The butter is still melting."""
    a = Art("bakery", bg=SKY)
    C, F, D, N = "#d08a4c", "#ffe8bd", "#7b4a56", "#6ba3e0"            # crust, crumb, woodwork, paint
    M = -.56; L, R = M - 1.30, M + 1.30
    half = [(1.30, 0), (1.31, .8), (1.30, 1.66), (1.44, 2.00), (1.63, 2.40), (1.60, 2.84), (1.30, 3.15), (.82, 3.26), (.36, 3.22)]
    crust = Polygon(curve([(M - x, y) for x, y in half] + [(M, 3.15)] + [(M + x * .99, y + .01) for x, y in half[::-1]]))
    with a.part("main"):
        a.add(crust, C, shade=.10); a.mark(puff(crust, -.035) - move(puff(crust, -.035), .045, -.045), light(C, 1.3), .9)
        crumb = puff(crust, -.17) - box(M - 3, -1, 6, 1.26); a.add(crumb, F, shade=.05, line=.022, ink=shadow(C, 1.6))
        for x, y, r in ((-1.18, 2.72, .07), (-1.06, 2.56, .035), (1.10, 2.78, .06), (1.24, 2.56, .035), (.96, 2.02, .045), (-1.02, 2.00, .05)): a.mark(ell(M + x, y, r * 1.25, r, 20), shadow(F, .8), .7)
        seams(a, L, R, 6, .03, .22, C)
        a.mark(letters("Loaf", M, 2.08, .80, "Lilita"), "#a9603a"); a.mark(letters("Loaf", M, 2.08, .80, "Lilita") - move(letters("Loaf", M, 2.08, .80, "Lilita"), .018, -.022), "#7d4030", .55)
        # window
        x, y, w, h = M - 1.07, .44, 1.20, 1.14; g = box(x + .07, y + .07, w - .14, h - .14)
        a.add(rrect(x, y, w, h, .05), D, shade=.03); pane(a, g, 0); breads(a, x + .07, y + .07, g, day); glint(a, g, alpha=.36)
        a.add(rrect(x - .07, y - .09, w + .14, .12, .03), C, shade=.03)
        # door
        a.add(rrect(-.42, 0, .84, 1.50, (.02, .02, .06, .06)), D, shade=.04); a.add(rrect(-.33, .08, .66, 1.36, (.02, .02, .04, .04)), N, shade=.04)
        d = rrect(-.23, .62, .46, .74, .04); pane(a, d, 0); glint(a, d, ((.0, .34),)); a.mark(rrect(-.23, .18, .46, .30, .04) - rrect(-.205, .205, .41, .25, .03), shadow(N, 1.2)); a.add(ell(.275, .56, .038), "gold", shade=False, line=.016)
    with a.part("lit", lit=True, plain=True): q = warm(a, g, 0); breads(a, x + .07, y + .07, q, eve); warm(a, d, 0)
    with a.part("awning", at=(M, 1.52)):
        n = 9; w = 2.72 / n
        for i in range(n):
            X = -1.36 + i * w; k = .030 * (4 - i); a.add(poly([(X + k, .36), (X + w + k - .030, .36), (X + w, .02), (X + w / 2, -.13), (X, .02)], [0, 0, .01, .035, .01]), N if i % 2 == 0 else "cream", shade=.045, line=.020)
        a.mark(box(-1.4, .30, 2.8, .07), "ink", .16)
    with a.part("butter", at=(M - .05, 3.16)):
        drips = [stroke([(x, .06), (x + .01, y * .5), (x, y)], [w * 1.15, w * .85, w]) for x, y, w in ((-.46, -.34, .16), (-.16, -.16, .13), (.18, -.46, .17), (.46, -.20, .13))]
        a.add(puff(puff(unary_union([blob([(-.62, .07), (-.40, .16), (.40, .16), (.66, .06), (.60, -.03), (.50, -.085), (.0, -.145), (-.50, -.075)])] + drips), .03), -.03), "#ffd550", shade=.055)
        a.add(turn(rrect(-.36, .08, .72, .27, .06), -4), "#ffe27a", shade=.05)
        a.mark(turn(rrect(-.30, .25, .50, .045, .02), -4), "#fff7cf"); a.mark(ell(.165, -.46, .025, .04), "#fff7cf"); a.mark(ell(-.475, -.32, .022, .036), "#fff7cf")
    with a.part("signlit", lit=True, plain=True): a.add(letters("Loaf", M, 2.08, .80, "Lilita"), "#ff9a4a", shade=False, line=False)
    a.glow(M - .45, .95, 1.4, "amber", 1.0); a.glow(0, .95, .7, "butter", .7); a.glow(M, 2.3, 1.4, "orange", .7)
    a.anchor("door", 0, 0); a.anchor("left", L, 0); a.anchor("right", R, 0)
    a.save()


def blossoms(a, x, y, n, step, seed=0, cols=("rose", "butter", "coral", "lilac"), r=.095):
    """A flower box: a row of round green tufts with a blossom on each, like the café's."""
    for i in range(n): a.add(ell(x + i * step, y + .02 * math.sin(i * 2.1 + seed), r, r * .9), "leaf" if (i + seed) % 2 else "green", shade=.02, line=.016)
    for i in range(n): a.mark(star(x + i * step, y + r * .5, 5, r * .52, r * .28, i * 20, .01), cols[(i + seed) % len(cols)], clip=False); a.mark(ell(x + i * step, y + r * .5, .013), "cream", clip=False)


def house_tall():
    """Squeezed in. It has a balcony, and a windowsill where there is definitely no cat."""
    a = Art("house_tall", bg=SKY)
    W, S, B, N, I = "#ffd88f", "#fff5de", "#cf9468", "#5470bd", "#453f70"           # wall, trim, plinth, paint, iron
    M = .46; L, R = M - 1.08, M + 1.08
    half = [(1.08, 3.02), (1.06, 3.20), (.88, 3.36), (.66, 3.50), (.53, 3.72), (.47, 3.94), (.28, 4.09)]
    top = curve([(M + x, y) for x, y in half] + [(M, 4.14)] + [(M - x, y) for x, y in half[::-1]])
    with a.part("main"):
        a.add(ell(M, 4.25, .105), S, shade=.02)
        a.add(Polygon([(L, 0), (R, 0)] + top), W, shade=.10); bricks(a, W, ((L + .10, 2.62), (R - .34, 2.48), (R - .30, 1.80), (L + .14, 3.00)))
        a.add(rrect(L, 0, R - L, .30, .03), B, shade=.05); seams(a, L, R, 5, .03, .27, B)
        for s in (-1, 1): a.add(ell(M + s * 1.04, 3.17, .155), S, shade=.03); a.mark(ring(M + s * 1.04, 3.17, .070, .026), shadow(S, 1.5))
        a.add(stroke(top[14:-14], .15, smooth=False), S, shade=.03)
        a.add(rrect(L - .07, 1.50, R - L + .14, .13, .03), S, shade=.03)                                             # belt between the floors
        panes = []
        o = ell(M, 3.80, .135, .150); a.add(puff(o, .060), S, shade=.02); pane(a, o, 0); glint(a, o, ((.05, .34),)); panes.append(o)
        # the windowsill
        g = box(M - .40, 2.90, .80, .50); a.add(rrect(M - .48, 2.84, .96, .64, .04), S, shade=.03); pane(a, g, .22); nocat(a, g, M, day); glint(a, g, ((.02, .16), (.26, .05)), .45); panes.append(g)
        a.add(rrect(M - .56, 2.775, 1.12, .135, .035), S, shade=.035)
        # French window
        f = rrect(M - .40, 1.70, .80, .88, (0, 0, .36, .36)); a.add(rrect(M - .49, 1.62, .98, 1.05, (.02, .02, .42, .42)), S, shade=.03); pane(a, f); glint(a, f, ((-.06, .26), (.36, .08)))
        a.add(box(M - .03, 1.64, .06, .93), S, shade=False, line=.018); f = f - box(M - .045, 1.6, .09, 1.1)
        # ground floor: the door and one window
        a.add(rrect(-.43, 0, .86, 1.40, (.02, .02, .14, .14)), S, shade=.04); a.add(rrect(-.33, .08, .66, 1.22, (.02, .02, .08, .08)), N, shade=.04)
        d = pie(0, 1.00, .22, 0, 180); pane(a, d, 0); a.line([(0, 1.00), (0, 1.21)], .022, taper=False)
        for y, h in ((.18, .32), (.58, .32)): a.mark(rrect(-.23, y, .46, h, .03) - rrect(-.205, y + .025, .41, h - .05, .02), shadow(N, 1.2))
        a.add(ell(.245, .55, .036), "gold", shade=False, line=.016); a.add(rrect(-.11, .70, .22, .06, .02), "gold", shade=False, line=.016)
        w = box(.72, .62, .58, .66); a.add(rrect(.64, .55, .74, .80, .04), S, shade=.03); pane(a, w); a.mark(Polygon([(.72, 1.28), (1.01, 1.28)] + bez((1.01, 1.28), (.93, .92), (.72, .84))) | Polygon([(1.30, 1.28), (1.01, 1.28)] + bez((1.01, 1.28), (1.09, .92), (1.30, .84))), "#fff6e6", .85); glint(a, w, ((.06, .16),), .5)
        a.add(rrect(.58, .49, .86, .14, .035), S, shade=.035)
    with a.part("lit", lit=True, plain=True):
        warm(a, panes[0], 0); q = warm(a, panes[1], .22); nocat(a, q, M, eve); warm(a, f); warm(a, d, 0)
        q = warm(a, w); a.mark((Polygon([(.72, 1.28), (1.01, 1.28)] + bez((1.01, 1.28), (.93, .92), (.72, .84))) | Polygon([(1.30, 1.28), (1.01, 1.28)] + bez((1.01, 1.28), (1.09, .92), (1.30, .84)))) & q, "#fff3d0")
    with a.part("cushion", at=(M - .20, 2.90), ink=.028):                                                            # for nobody in particular
        C = "#ef6f91"; T = lambda g: turn(g, 7, (0, 0)); P = [(-.175, .0), (.175, .0), (.185, .315), (-.185, .315)]; m = (0, .157); g = []
        for (x0, y0), (x1, y1) in zip(P, P[1:] + P[:1]): mx, my = (x0 + x1) / 2, (y0 + y1) / 2; g += bez((x0, y0), (mx + (m[0] - mx) * .22, my + (m[1] - my) * .22), (x1, y1), 10)[:-1]
        a.add(T(Polygon(g).buffer(-.012).buffer(.022)), C, shade=.035)
        for x, y in P: a.mark(T(stroke([(x * .22, m[1] + (y - m[1]) * .22), (x * .62, m[1] + (y - m[1]) * .62)], [.026, .008])), shadow(C, 1.5))
        a.mark(T(ell(0, m[1], .030)), "gold"); a.mark(T(stroke([(-.130, .262), (-.030, .252)], .024)), "white", .65)
    with a.part("balcony", at=(M, 1.62), ink=.036):
        a.add(rrect(-.92, -.10, 1.84, .13, .04), S, shade=.03)
    with a.part("railing", at=(M, 1.62), plain=True):
        n = 10
        for i in range(n + 1): a.add(rrect(-.84 + i * 1.68 / n - .019, .035, .038, .41, 0), "ink", shade=False, line=False)
        a.add(rrect(-.90, .42, 1.80, .085, .040), "ink", shade=False, line=False); a.mark(rrect(-.86, .462, 1.72, .022, .010), light(I, 2.2), .9)
    with a.part("boxes", at=(M, 1.62), ink=.030):
        blossoms(a, -.66, .50, 4, .135, 1, ("coral", "rose")); blossoms(a, .42, .50, 3, .135, 0, ("rose", "butter"))
    a.glow(M, 2.1, 1.1, "amber", .9); a.glow(M, 3.1, .9, "amber", .8); a.glow(1.0, .95, .9, "amber", .8); a.glow(0, 1.05, .6, "butter", .6)
    a.anchor("door", 0, 0); a.anchor("left", L, 0); a.anchor("right", R, 0)
    a.save()


def nocat(a, g, M, tone):
    """The notice in the window: a cat, crossed out."""
    X, Y = M + .21, 3.165; m = lambda q, c, al=1.: a.mark(q & g, tone(c), al)
    m(ell(X, Y, .175), "#fffaf0"); m(ell(X, Y - .015, .082, .072) | poly([(X - .080, Y - .01), (X - .078, Y + .105), (X - .01, Y + .05)], .008) | poly([(X + .080, Y - .01), (X + .078, Y + .105), (X + .01, Y + .05)], .008), "ink")
    m(ring(X, Y, .158, .036) | stroke([(X - .11, Y - .11), (X + .11, Y + .11)], .036), "red")


def grass(a, x, y, s, color):
    """Three blades."""
    for dx, dy in ((-.060, .055), (.004, .095), (.058, .060)): a.mark(stroke([(x + dx * .15 * s, y), (x + dx * .7 * s, y + dy * .6 * s), (x + dx * s, y + dy * s)], [.026 * s, .022 * s, .010 * s]), color)


def house_round():
    """It grew. There is a garden on the roof, and in the garden there is a shed, and on the shed ..."""
    a = Art("house_round", bg=SKY)
    W, S, N, K, G = "#ffd3b2", "#fff0d8", "#49a9a0", "#c8745f", "#8ccb66"          # plaster, stone, paint, clay, grass
    L, R = -1.20, 1.18
    with a.part("chimney", at=(.80, 2.2)):
        pipe = curve([(-.02, 0), (.0, .30), (.10, .50), (.21, .68), (.22, .84)]); a.add(stroke(pipe, .21, smooth=False), K, shade=.05); a.add(rrect(.07, .88, .30, .12, .04), shadow(K, .5), shade=.03)
        a.mark(stroke([(p[0] - .055, p[1]) for p in pipe[2:-4]], .028, smooth=False), light(K, 1.6), .8)
        for p in ([(-.10, .33), (.10, .27)], [(.08, .71), (.28, .55)]): a.mark(stroke(p, .022), shadow(K, 1.3))
    body = Polygon(curve([(-1.20, 0), (-1.36, .46), (-1.43, 1.02), (-1.36, 1.62), (-1.10, 2.16), (-.64, 2.52), (.02, 2.64), (.70, 2.48), (1.14, 2.08), (1.38, 1.50), (1.42, .94), (1.33, .42), (1.18, 0)]))
    with a.part("main"):
        a.add(body, W, shade=.12)
        for x, y, w, h in ((-1.16, .07, .28, .16), (-.84, .06, .20, .12), (-1.24, .27, .20, .12), (.80, .07, .24, .14), (1.00, .24, .22, .13)): a.mark(rrect(x, y, w, h, .05), shadow(W, .5))
        panes = []
        for X, Y, r in ((-.92, 1.10, .23), (.93, 1.16, .19)):
            a.add(ell(X, Y, r + .075), S, shade=.03); g = ell(X, Y, r); pane(a, g); glint(a, g, ((.0, .28), (.42, .08))); b = box(X - .016, Y - r, .032, 2 * r) | box(X - r, Y - .016, 2 * r, .032); a.mark(b & g, S); panes.append(g - b)
        a.add(ell(0, .66, .665, .665) - box(-1, -1, 2, 1.0), S, shade=.05); a.add(ell(0, .65, .535) - box(-1, -1, 2, 1.06), N, shade=.06)
        for x in (-.30, -.10, .10, .30): a.mark(box(x - .009, .05, .018, 1.2) & puff(ell(0, .65, .535), -.03), shadow(N, 1.2))
        d = ell(0, .84, .15); a.add(ell(0, .84, .195), S, shade=.015, line=.02); pane(a, d, 0); glint(a, d, ((.06, .34),)); a.add(ell(.34, .58, .042), "gold", shade=False, line=.016)
        a.add(rrect(-.62, -.02, 1.24, .12, .05), S, shade=.03)
    with a.part("lit", lit=True, plain=True):
        for g in panes + [d]: warm(a, g, 0)
    with a.part("garden", at=(0, 2.55)):
        shed = [(-.80, .05), (-.83, .28), (-.74, .50), (-.50, .62), (-.26, .50), (-.17, .28), (-.20, .05)]
        for x, h, c in ((.20, .34, "rose"), (.40, .42, "butter"), (.60, .30, "coral")):
            a.add(stroke([(x, -.05), (x + .02, h)], .035), "leaf", shade=False, line=False); a.add(ell(x + .02, h + .04, .085, .080), c, shade=.02); a.mark(ell(x + .02, h + .04, .032), "cream")
        a.add(Polygon(curve(shed)), W, shade=.04); a.add(ell(-.50, .13, .12, .14), N, shade=.02, line=.02); a.mark(ell(-.455, .13, .014), "gold")
        a.add(ell(-.31, .27, .045), GLASS, shade=False, line=.018)
        a.add(stroke([(-.52, .62), (-.50, .82)], .028), "leaf", shade=False, line=False); a.add(ell(-.50, .85, .062), "rose", shade=.015); a.mark(ell(-.50, .85, .024), "cream")
        a.add(blob([(-.90, .30), (-.80, .52), (-.50, .70), (-.20, .52), (-.10, .30), (-.20, .33), (-.28, .40), (-.40, .38), (-.50, .45), (-.62, .39), (-.72, .41), (-.80, .33)]), G, shade=.03)
        roof = curve([(-1.50, -1.02), (-1.40, -.62), (-1.10, -.22), (-.60, .10), (.02, .20), (.66, .08), (1.12, -.26), (1.42, -.70), (1.48, -1.10)]); n = 13; fringe = []
        for i in range(n):
            t = i / (n - 1); x = 1.48 - 2.98 * t; y = -.46 - .62 * abs(t - .5) ** 2 * 4 + (.05 if i % 2 else -.10); fringe.append((x, y))
        g = a.add(blob(roof[::6] + fringe[1:-1]), G, shade=.08)
        for x, y, k in ((-1.14, -.50, .9), (-.80, -.20, 1.1), (-.42, -.16, .8), (.00, .00, 1.), (.40, -.18, 1.1), (.78, -.16, .85), (1.10, -.46, 1.)): grass(a, x, y, k, shadow(G, .9))
    a.glow(-.92, 1.1, .8, "amber", .9); a.glow(.93, 1.16, .7, "amber", .9); a.glow(0, .84, .6, "butter", .8)
    a.anchor("door", 0, 0); a.anchor("left", L, 0); a.anchor("right", R, 0); a.anchor("smoke", 1.0, 3.22)
    a.save()


# ---- far backdrop: flat tones without ink, made to be tinted -------------------------------------------
FAR, MID, NEAR = "#dbe3f6", "#c3d0ee", "#a9b9e2"


def _tower(x, w, h, top, lean=0.):
    """One building of the skyline, standing on y = 0 with its middle at x: (silhouette, window grid)."""
    T = lambda g: shear(g, lean, (x, 0)); l, r = x - w / 2, x + w / 2; b = rrect(l, -.1, w, h + .1, (0, 0, .03, .03)); extra = []
    aerial = lambda X, Y, s=1.: box(X - .010, Y - .03, .020, .30 * s) | box(X - .055 * s, Y + .16 * s, .11 * s, .016) | box(X - .038 * s, Y + .215 * s, .076 * s, .016) | ell(X, Y + .28 * s, .018)
    if top == "dome": extra = [ell(x, h - .01, w * .44, w * .46), box(x - .012, h + w * .30, .024, .22), ell(x, h + w * .46 + .13, .026)]
    if top == "gable": extra = [poly([(l - .03, h - .02), (r + .03, h - .02), (x, h + w * .62)], .02)]
    if top == "step": extra = [rrect(x - w * .33, h - .05, w * .66, .20, .02), rrect(x - w * .17, h + .10, w * .34, .19, .02), box(x - .012, h + .25, .024, .24)]
    if top == "slant": b = poly([(l, -.1), (r, -.1), (r, h - w * .10), (l, h + w * .34)], [0, 0, .03, .03])
    if top == "spire": extra = [rrect(x - w * .62, h - .09, w * 1.24, .09, .03), poly([(x - w * .50, h - .02), (x + w * .50, h - .02), (x + .015, h + w * 1.75), (x - .015, h + w * 1.75)], .01)]
    if top == "onion": extra = [blob([(x - w * .36, h - .02), (x - w * .50, h + w * .28), (x - w * .30, h + w * .58), (x - .02, h + w * .92), (x, h + w * 1.12), (x + .02, h + w * .92), (x + w * .30, h + w * .58), (x + w * .50, h + w * .28), (x + w * .36, h - .02)])]
    if "tank" in top:
        X = x + w * (.14 if "l" not in top[4:] else -.14); extra = [rrect(X - .115, h + .10, .23, .20, .03), poly([(X - .14, h + .285), (X + .14, h + .285), (X, h + .42)], .02)] + [stroke([(X + s * .085, h - .03), (X + s * .075, h + .12)], .022) for s in (-1, 1)]
    if "aerial" in top: extra.append(aerial(x - w * .22, h, 1.1))
    if "twin" in top: extra += [aerial(x - w * .24, h, .8), aerial(x + w * .20, h, 1.15)]
    if "stack" in top: extra += [rrect(x - w * .30, h - .04, .085, .20, .015), rrect(x - w * .30 - .015, h + .13, .115, .045, .01), rrect(x + w * .10, h - .04, .085, .13, .015)]
    if top == "crane": extra = [box(x - .022, h - .03, .044, .42), bar([(x - .30, h + .34), (x + .62, h + .39)], .038, .005), box(x + .50, h + .17, .014, .20), rrect(x + .455, h + .075, .105, .10, .015), poly([(x - .30, h + .24), (x - .17, h + .24), (x - .17, h + .36), (x - .30, h + .36)], .01)]
    if top == "wheel":                                                                                               # a big wheel, for the queue
        Y = h + .30; b = poly([(x - .20, -.1), (x + .20, -.1), (x + .03, Y), (x - .03, Y)], .01); extra = [ring(x, Y, .36, .034), ell(x, Y, .05)] + [bar([(x - .36 * math.cos(t), Y - .36 * math.sin(t)), (x + .36 * math.cos(t), Y + .36 * math.sin(t))], .014, 0) for t in (.2, .985, 1.77, 2.556)]
        extra += [rrect(x + .36 * math.cos(.2 + i * TAU / 8) - .038, Y + .36 * math.sin(.2 + i * TAU / 8) - .060, .076, .066, .02) for i in range(8)]; return unary_union([b] + extra), []
    cols = max(1, int((w - .06) / .115)); rows = int((h - .30) / .155); wins = []
    for i in range(cols):
        for j in range(rows): wins.append(T(rrect(x + (i - (cols - 1) / 2) * .115 - .0275, h - .155 - j * .155 - .04, .055, .075, .010)))
    return T(unary_union([b] + extra)), wins


CITY = [                                                                                                            # back to front: (tone, x, width, height, roof, lean)
    (FAR, [(.30, .52, 1.36, "dome", .02), (1.02, .40, 1.62, "aerial", .05), (1.47, .46, 1.18, "slant", -.03), (2.16, .34, 1.48, "onion", 0), (2.80, .54, 1.30, "step", -.03), (3.52, .42, 1.66, "twin", -.05), (4.16, .50, 1.22, "gable", .03),
           (4.95, .42, 1.30, "spire", .01), (5.43, .54, 1.56, "tank", -.02), (6.10, .46, 1.20, "slant", .04), (6.70, .42, 1.52, "step", .02), (7.36, .50, 1.34, "aerial", -.04)]),
    (MID, [(.00, .50, .92, "tankl", 0), (.62, .46, 1.12, "gable", .05), (1.26, .58, .84, "stack", -.02), (1.88, .42, 1.20, "tank", -.05), (2.46, .50, .94, "aerial", .03), (3.16, .60, 1.06, "crane", 0), (3.84, .40, .86, "gable", -.04), (4.48, .54, 1.16, "tankl", .04),
           (5.16, .46, .86, "wheel", 0), (5.80, .50, 1.14, "twin", -.03), (6.42, .44, .88, "dome", 0), (7.02, .52, 1.10, "tank", .04), (7.62, .40, .98, "gable", -.04)]),
    (NEAR, [(.31, .62, .56, "stack", .02), (.98, .50, .70, "tank", -.03), (1.62, .60, .48, "gable", 0), (2.22, .52, .64, "aerial", .05), (2.86, .62, .50, "stack", 0), (3.46, .50, .72, "slant", -.02), (4.12, .66, .54, "tankl", 0), (4.78, .50, .66, "gable", .04),
            (5.42, .62, .46, "aerial", 0), (6.06, .50, .70, "stack", -.05), (6.70, .62, .52, "twin", 0), (7.28, .48, .68, "tank", .03), (7.80, .46, .50, "gable", -.03)])]


def skyline():
    """The rest of the city, which is also waiting."""
    t = Tile("skyline", 8, 2.2, None, 3)
    for tone, row in CITY:
        for q in row:
            g, wins = _tower(*q); t.mark(g, tone)
            for w in wins: t.mark(w, shadow(tone, .42), .8)
    t.save()


def skyline_lit():
    """Only the windows with somebody behind them."""
    t = Tile("skyline_lit", 8, 2.2, None, 3); rows = [[_tower(*q) for q in row] for _, row in CITY]
    for k, row in enumerate(rows):
        for n, (_, wins) in enumerate(row):
            front = unary_union([move(h, dx) for r in rows[k + 1:] for h, _ in r for dx in (-8, 0, 8)] + [h for h, _ in row[n + 1:]] + [Point(0, -9).buffer(.01)])
            for w in wins:
                if t.rnd.random() < (.36, .46, .52)[k] and (w & front).area < w.area * .02: t.mark(puff(w, .024), "#ffd27a", .26); t.mark(w, t.rnd.choice(["#ffe08f", "#ffd27a", "#ffc56b", "#fff0bd"]), (.75, .9, 1.)[k])
    t.save()


def hills():
    """Soft hills with tiny trees, and a road. There is a queue on it."""
    t = Tile("hills", 8, 1.2, None, 4); A, B, C = "#cfe8c4", "#b4dba6", "#94c98c"
    for x, y, rx, ry in ((.9, .10, 1.5, .82), (3.2, .05, 1.7, 1.02), (5.6, .08, 1.5, .80), (7.4, .0, 1.2, .96)): t.mark(ell(x, y, rx, ry), A)
    for x, y, r in ((2.95, 1.04, .050), (3.12, 1.07, .065), (3.42, 1.06, .045), (7.50, .95, .06), (7.30, .96, .045), (1.02, .91, .05)): t.mark(ell(x, y + .02, r, r * 1.15) | box(x - .010, y - .07, .020, .08), B)
    t.band(-.1, .30, B)
    for x, y, rx, ry in ((-.2, .05, 1.35, .58), (2.1, .0, 1.4, .64), (4.5, .05, 1.6, .66), (6.5, .0, 1.2, .56)): t.mark(ell(x, y, rx, ry), B)
    for x, y, rx, ry in ((2.05, .50, .62, .085), (6.45, .42, .52, .075), (7.72, .50, .46, .070)): t.mark(ell(x, y, rx, ry), A, .55)                                 # sun on the tops
    road = curve([(3.30, -.05), (3.62, .10), (4.30, .17), (5.02, .23), (5.10, .34), (4.62, .41), (4.10, .46), (4.16, .56), (4.46, .63), (4.60, .70)], 10); n = len(road)
    t.mark(stroke(road, [.105, .10, .092, .082, .070, .060, .050, .042, .034, .024], smooth=False), A)
    for q in (.13, .20, .27, .345, .42, .55, .62, .69, .76, .82, .88): x, y = road[int(q * (n - 1))]; w = .115 * (1 - q * .72); t.mark(rrect(x - w / 2, y - w * .16, w, w * .34, w * .10) | rrect(x - w * .24, y + w * .10, w * .50, w * .30, w * .10), C)      # bumper to bumper
    for x, y, r in ((.62, .50, .075), (.80, .46, .055), (1.62, .60, .06), (1.80, .625, .085), (2.62, .60, .06), (3.60, .58, .06), (3.78, .62, .09), (5.30, .60, .07), (5.94, .50, .07), (6.12, .53, .09), (6.90, .52, .06), (7.40, .52, .08), (7.58, .55, .055)):
        t.mark(ell(x, y + .05, r, r * 1.15) | box(x - .012, y - .06, .024, .08), C)
    for x, y, s in ((2.78, .56, .8), (5.46, .56, 1.), (5.59, .54, .75), (.20, .60, .9)): t.mark(poly([(x - .07 * s, y - .02), (x + .07 * s, y - .02), (x, y + .26 * s)], .012) | box(x - .010, y - .06, .020, .06), C)
    t.save()


# ---- sky ------------------------------------------------------------------------------------------
def _cloud(name, puffs, base, low=.11, curls=()):
    """Flat cartoon cloud: round tops on a level base, one shade tone along the bottom."""
    a = Art(name, bg="#8fd6ff", wobble=.7); x0, x1, y0, h = base
    g = unary_union([ell(x, y, r, r * .94) for x, y, r in puffs] + [rrect(x0, y0, x1 - x0, h, h / 2)]) - box(-5, y0 - 2, 10, 2)
    with a.part("main", plain=True):
        a.add(g, "#fdfeff", shade=False, line=False); s = "#cfe2f6"
        a.mark(rrect(x0, y0, x1 - x0, h, h / 2) - rrect(x0 - .04, y0 + low, x1 - x0 + .02, h + .3, h / 2), s)
        for x, y, r, p, q in curls: a.mark(stroke([(x + math.cos(math.radians(t)) * r, y + math.sin(math.radians(t)) * r) for t in np.linspace(p, q, 12)], [.026, .042, .042, .026], smooth=False), s)
    a.save()


def cloud_a(): _cloud("cloud_a", ((-.72, .30, .26), (-.28, .50, .42), (.34, .42, .36), (.78, .26, .24)), (-1.16, 1.18, 0, .30), .13, ((-.28, .50, .33, 100, 165), (.34, .42, .27, 60, 120)))
def cloud_b(): _cloud("cloud_b", ((-.26, .22, .20), (.08, .32, .28), (.38, .18, .16)), (-.60, .62, 0, .20), .09, ((.08, .32, .20, 100, 170),))


def cloud_c():
    """If you have been waiting long enough, this one looks like somebody you know."""
    a = Art("cloud_c", bg="#8fd6ff", wobble=.7); s = "#cfe2f6"
    body = unary_union([rrect(-.98, 0, 1.96, .21, .105), ell(-.20, .42, .40, .37), ell(-.52, .24, .20, .17), ell(.62, .30, .20, .24), ell(.30, .20, .20, .15)]); horns = [stroke([(.56, .46), (.50, .66)], .075) | ell(.49, .70, .062), stroke([(.70, .46), (.76, .64)], .075) | ell(.77, .68, .062)]
    g = unary_union([body] + horns) - box(-5, -2, 10, 2)
    with a.part("main", plain=True):
        a.add(g, "#fdfeff", shade=False, line=False); a.mark(rrect(-.98, 0, 1.96, .21, .105) - rrect(-1.02, .095, 1.98, .50, .105), s)
        P = [(-.20 + math.cos(math.radians(60 - t * 560)) * (.03 + .235 * t), .42 + math.sin(math.radians(60 - t * 560)) * (.03 + .22 * t)) for t in np.linspace(0, 1, 60)]; a.mark(stroke(P, .030, .048, smooth=False), s)
    a.save()


def sun():
    a = Art("sun", bg="#8fd6ff", wobble=.6)
    with a.part("rays", spin="wheel", plain=True):
        for i in range(12):
            r1 = .98 if i % 2 == 0 else .84; a.add(turn(poly([(.60, -.115), (.60, .115), (r1, .055), (r1, -.055)], [.03, .03, .045, .045]), i * 30), "#ffc23e" if i % 2 == 0 else "#ffd061", shade=False, line=False)
    with a.part("disc", plain=True):
        a.add(ell(0, 0, .54), "#ffd84f", shade=False, line=False); g = ell(0, 0, .54); a.mark(g - move(g, -.06, .075), "#ffb43a"); a.mark(ell(-.05, .06, .40), "#ffe27a"); a.mark(stroke([(math.cos(math.radians(t)) * .43, math.sin(math.radians(t)) * .43) for t in range(118, 163, 5)], [.040, .075, .075, .045], smooth=False), "#fff6cf"); a.mark(ell(math.cos(math.radians(103)) * .43, math.sin(math.radians(103)) * .43, .030), "#fff6cf")
    a.glow(0, 0, 1.6, "butter", .6)
    a.save()


def moon():
    a = Art("moon", bg="#3f4396", wobble=.6); g = ell(0, 0, .52)
    with a.part("disc", plain=True):
        a.add(g, "#fff4d2", shade=False, line=False); a.mark(g - ell(-.13, .12, .55), "#e2d3ea")
        for x, y, r in ((-.15, .13, .125), (.12, -.17, .085)): a.mark(ell(x, y, r, r * .92), "#ecdcc6"); a.mark(ell(x, y, r, r * .92) - ell(x + r * .20, y - r * .22, r, r * .92), "#d6c2c8")
    a.glow(0, 0, 1.9, "butter", .35)
    a.save()


# ---- plants in four seasons: always the same trunk and the same shape ---------------------------------
BARK, SNOW, SNOW2, GRASS, STRAW = "#a56f4f", "#fbfdff", "#cfdff2", "#8ccb66", "#eeb04f"


def leafy(puffs, d=.05):
    """A crown of round puffs, the creases between them softened."""
    return puff(puff(unary_union([ell(*p) for p in puffs]), d), -d)


def bend(g, k, y0):
    """Lean everything above y0 to the right, more and more toward the top."""
    return shapely.transform(g.segmentize(.04), lambda P: np.stack([P[:, 0] + k * np.maximum(0, P[:, 1] - y0) ** 2, P[:, 1]], 1))


def tufts(a, pts, color, s=1., w=.028):
    """Foliage, said quietly: a big scallop and a small one beside it."""
    for x, y in pts:
        a.mark(stroke(bez((x - .075 * s, y + .025 * s), (x, y - .085 * s), (x + .065 * s, y + .030 * s), 8), [.008, w, w, .008]), color)
        a.mark(stroke(bez((x + .075 * s, y - .015 * s), (x + .115 * s, y - .080 * s), (x + .160 * s, y - .010 * s), 8), [.008, w * .9, w * .9, .008]), color)


def blossom(a, x, y, r, color, eye="butter", rot=0, clip=True):
    for i in range(5): t = math.radians(90 + rot + 72 * i); a.mark(ell(x + math.cos(t) * r * .56, y + math.sin(t) * r * .56, r * .50, r * .42, 90 + rot + 72 * i), color, clip=clip)
    a.mark(ell(x, y, r * .30), eye, clip=clip)


def leaf(x, y, s, rot=0):
    """A single leaf, pointing up before it is turned."""
    return turn(blob([(x, y + s * .60), (x + s * .24, y + s * .20), (x + s * .20, y - s * .22), (x, y - s * .40), (x - s * .20, y - s * .22), (x - s * .24, y + s * .20)]), rot, (x, y))


def foot(a, w, season):
    """What grows, lies or drifts around the foot of a tree."""
    if season == "winter": a.add(blob([(-w / 2, 0), (-w * .36, w * .12), (-w * .08, w * .20), (w * .24, w * .15), (w / 2, 0), (0, -.015)]), SNOW, shade=.035)
    else: a.add(Polygon(curve([(x * w, y) for x, y in ((-.5, -.01), (-.42, .07), (-.35, .03), (-.26, .12), (-.17, .04), (-.05, .10), (.05, .03), (.16, .11), (.25, .04), (.37, .09), (.5, -.01))])), STRAW if season == "autumn" else GRASS, shade=.02)


def _tree_round(season):
    """A cherry tree: blossom, cherries, gold, and then a nest that somebody left."""
    a = Art("tree_round_" + season, bg=SKY); winter = season == "winter"
    with a.part("trunk", ink=.041 if winter else None):
        a.add(Polygon(curve([(-.24, 0), (-.13, .10), (-.098, .34), (-.104, .70)] + ([(-.108, .90)] if winter else [(-.14, 1.16)])) + curve(([(.086, .90)] if winter else [(.12, 1.16)]) + [(.086, .70), (.098, .34), (.14, .12), (.27, 0)])), BARK, shade=.04 if winter else .05)
        a.line([(-.03, .22), (-.012, .36), (-.025, .50)], .022, shadow(BARK, 1.2)); a.mark(ell(.028, .585, .027, .040), shadow(BARK, 1.5)); foot(a, .84, season)
    with a.part("crown", at=(0, 1.0), spin="bob", ink=.041 if winter else None):
        if winter:
            S = lambda pts, w, w2: stroke(pts, w, w2); N = "#d3a468"
            wood = unary_union([poly([(-.108, -.20), (.086, -.20), (.13, .10), (.12, .24), (-.14, .24), (-.15, .10)], 0),
                                S([(-.03, .10), (-.18, .30), (-.44, .42), (-.68, .56), (-.82, .90)], .21, .062), S([(.0, .14), (.05, .50), (-.04, .84), (.04, 1.32)], .20, .060), S([(.04, .10), (.22, .28), (.50, .36), (.72, .50), (.84, .84)], .20, .062),   # three limbs
                                S([(-.40, .40), (-.43, .72), (-.37, 1.08)], .125, .056), S([(.03, .62), (.22, .80), (.31, 1.16)], .115, .056), S([(.50, .36), (.58, .66), (.54, 1.00)], .115, .056),                                                    # their shoots
                                S([(-.66, .54), (-.84, .56), (-.96, .67)], .090, .048), S([(-.03, .82), (-.13, .95), (-.145, 1.13)], .080, .048), S([(.70, .48), (.86, .48), (.97, .58)], .090, .048)])                                              # and twigs
            wood = puff(puff(wood, .03), -.03); a.add(wood, BARK, shade=.04)
            a.mark(poly([(-.095, -.32), (-.095, -.20), (-.107, -.11), (.072, -.11), (.073, -.32)], 0), BARK, clip=False); a.mark(poly([(.056, -.32), (.073, -.32), (.073, -.20), (.086, -.11), (.069, -.11), (.056, -.20)], 0), shadow(BARK), clip=False)      # no ink across the trunk
            for pts, w in (([(-.62, .585), (-.48, .555), (-.34, .500), (-.17, .375)], .135), ([(.28, .385), (.38, .445), (.50, .475)], .115), ([(.63, .505), (.72, .590), (.775, .680)], .095), ([(-.965, .715), (-.87, .650), (-.755, .635)], .085), ([(.78, .555), (.87, .565), (.965, .630)], .085), ([(.08, .73), (.17, .835), (.225, .93)], .080)):
                a.add(stroke(pts, [.04, w, w, .04]), SNOW, shade=.020, line=.020)                                                                         # it stays where a branch is flat enough
            a.add(Polygon(curve([(.07, .40), (.10, .29), (.22, .245), (.34, .29), (.37, .40)])), N, shade=.02, line=.02)                                     # a nest, to let
            for q in ((.14, .34, .24, .285), (.22, .365, .33, .325)): a.line([(q[0], q[1]), (q[2], q[3])], .016, shadow(N, 1.4))
            a.add(blob([(.045, .395), (.11, .465), (.22, .495), (.33, .465), (.395, .395), (.22, .375)]), SNOW, shade=.018, line=.018)
        else:
            C, K, V = {"spring": ("#ffb2d0", "#ffd0e2", "#f58bb8"), "summer": ("#79c75e", "#9bdc78", "#4ba85a"), "autumn": ("#f7a24a", "#ffc46b", "#e2743f")}[season]
            a.add(leafy([(-.48, .42, .40), (-.36, .82, .42), (.08, 1.00, .44), (.50, .76, .42), (.46, .36, .38), (0, .34, .42), (0, .62, .56)]), C, shade=.13)
            a.mark(leafy([(-.46, .60, .25), (-.30, .88, .29), (.02, 1.08, .28), (-.14, .72, .26)], .04), K); tufts(a, ((-.66, .30), (-.20, .40), (.32, .46), (.56, .78), (-.28, .86), (-.02, .26)), V, 1.15)
            if season == "spring":
                for i, (x, y) in enumerate(((-.44, .58), (.06, .74), (.50, .22), (-.28, .14), (.34, 1.06), (-.06, 1.20), (.70, .56))): blossom(a, x, y, .082, "#fffafc", "#ffc65c", i * 25)
            if season == "summer":
                for x, y in ((-.44, .20), (.30, .72), (-.06, 1.00)):
                    a.mark(stroke([(x - .055, y), (x, y + .13), (x + .055, y + .01)], .018, smooth=False), "#2f7d4d"); a.mark(ell(x - .058, y - .02, .052), "#e8404f"); a.mark(ell(x + .058, y - .01, .052), "#e8404f"); a.mark(ell(x - .073, y, .014) | ell(x + .043, y + .01, .014), "#ffc9c9")
    if season == "autumn":
        with a.part("leaves", at=(0, .72), spin="bob", ink=.026):                                                          # two that could not wait
            for x, y, s, r, c in ((-.60, -.12, .24, 55, "#f7a24a"), (.50, -.28, .22, -75, "#ffc46b")):
                a.add(leaf(x, y, s, r), c, shade=.02, line=False); t = math.radians(r); a.line([(x - math.sin(t) * s * .42, y + math.cos(t) * s * .42), (x + math.sin(t) * s * .40, y - math.cos(t) * s * .40)], .018, "#c9603a")
    a.save()


def tree_round_spring(): _tree_round("spring")
def tree_round_summer(): _tree_round("summer")
def tree_round_autumn(): _tree_round("autumn")
def tree_round_winter(): _tree_round("winter")


def _tier(y0, y1, w0, w1, n, sag=.07):
    """One skirt of a fir: narrow at y1, wide at y0, with n scallops along the hem."""
    R = w0 / 2; hem = []; dy = lambda t: .055 * (abs(t - .5) * 2) ** 2
    for i in range(n):
        xa, xb = R - w0 * i / n, R - w0 * (i + 1) / n; ya, yb = y0 + dy(i / n), y0 + dy((i + 1) / n); hem += bez((xa, ya), ((xa + xb) / 2, min(ya, yb) - sag * 1.7), (xb, yb), 8)
    g = Polygon(bez((w1 / 2, y1), (w0 * .20, y0 + (y1 - y0) * .42), (R, y0 + .055)) + hem + bez((-R, y0 + .055), (-w0 * .20, y0 + (y1 - y0) * .42), (-w1 / 2, y1)))
    return g.buffer(.012, 6).buffer(-.024, 6).buffer(.012, 6)


def _tree_tall(season):
    """A larch: a fir tree that could not make up its mind about leaves."""
    a = Art("tree_tall_" + season, bg=SKY)
    C, K, V = {"spring": ("#a3d66c", "#c6ea8e", "#6fb552"), "summer": ("#4fae76", "#72c98c", "#2f8a66"), "autumn": ("#f3ba4a", "#ffd778", "#d98a38"), "winter": ("#5a9f8f", "#7dbbaa", "#3b7d78")}[season]
    with a.part("trunk"):
        a.add(Polygon(curve([(-.20, 0), (-.11, .09), (-.085, .30), (-.08, .62)]) + curve([(.08, .62), (.085, .30), (.12, .10), (.22, 0)])), BARK, shade=.045); foot(a, .70, season)
    with a.part("crown", at=(0, .40), spin="bob"):
        spec = ((.02, .86, 1.20, .30, 5), (.52, 1.32, 1.00, .24, 4), (.98, 1.74, .78, .18, 3), (1.40, 2.22, .56, .07, 3)); B = lambda g: bend(g, .115, .75); tiers = [B(_tier(*q)) for q in spec]
        for i, (q, g) in enumerate(zip(spec, tiers)):
            y0, y1, w0, w1, n = q; a.add(g, C, shade=.07)
            a.mark(puff(g, -.012) & B(Polygon(bez((-w1 / 2 - .1, y1 + .1), (-w0 * .20 - .1, y0 + (y1 - y0) * .42), (-w0 / 2 - .1, y0 + .05)) + bez((-w0 / 2 + .045, y0 + .085), (-w0 * .20 + .085, y0 + (y1 - y0) * .42), (-w1 / 2 + .05, y1 + .1)))), K)        # light down the left side
            if i < 3: a.mark(puff(g, -.012) & move(tiers[i + 1], 0, -.075), shadow(C, 1.1), .55)                                          # the skirt above throws a shadow
            if season == "spring": a.mark((g - move(g, 0, .048)) & B(box(-2, y0 - .2, 4, .36)), "#dff5a8")                      # new shoots
            if season == "winter":
                h = y1 - y0; hem = [(w0 * (.47 - .94 * t), y0 + .125 + .05 * (2 * t - 1) ** 2 + (.055 if k % 2 else -.035)) for k, t in enumerate(np.linspace(0, 1, 2 * n + 1))]
                s = B(Polygon(bez((-w0 * .49, y0 + .10), (-w0 * .20, y0 + h * .42), (-w1 / 2, y1)) + bez((w1 / 2, y1), (w0 * .20, y0 + h * .42), (w0 * .49, y0 + .10)) + curve(hem)).buffer(.012).buffer(-.024).buffer(.012)) & puff(g, -.012); a.mark(s, SNOW); a.mark(s - move(s, -.04, .055), SNOW2)
        if season in ("summer", "autumn"): tufts(a, ((-.26, .20), (.20, .17), (-.16, .68), (.20, .70), (.02, 1.14)), V, 1.05)
        if season == "spring":
            for x, y in ((-.30, .26), (.10, .22), (.33, .29), (-.14, .74), (.24, .72), (.06, 1.18)): a.mark(ell(x, y, .036, .050), "#ee7fa9"); a.mark(ell(x - .010, y + .016, .012), "#ffd5e4")
    a.save()


def tree_tall_spring(): _tree_tall("spring")
def tree_tall_summer(): _tree_tall("summer")
def tree_tall_autumn(): _tree_tall("autumn")
def tree_tall_winter(): _tree_tall("winter")


def _bush(season):
    """Somebody has been sitting in this bush since spring. Also waiting."""
    a = Art("bush_" + season, bg=SKY)
    C, K, V, I = {"spring": ("#8fd06a", "#b4e48c", "#58b05a", "#243f48"), "summer": ("#5fb667", "#84cf80", "#3a915c", "#1f3b48"), "autumn": ("#ee7f4a", "#ffa765", "#c9523f", "#4a2440"), "winter": ("#5a9f8f", "#7dbbaa", "#3b7d78", "#243a4a")}[season]
    with a.part("crown", spin="bob"):
        g = (leafy([(-.42, .20, .25), (-.22, .42, .28), (.12, .50, .29), (.40, .30, .28), (.52, .15, .18), (-.54, .12, .17), (0, .22, .40)], .04) | box(-.50, 0, 1.02, .2)) - box(-2, -1, 4, 1.0)
        a.add(g, C, shade=.09); a.mark(leafy([(-.36, .34, .16), (-.18, .50, .18), (.06, .60, .16)], .03), K); tufts(a, ((-.50, .14), (.40, .44), (.46, .12), (.14, .64)), V, 1.)
        a.mark(leafy([(-.12, .235, .115), (.04, .25, .125), (.18, .235, .105)], .03), I); lid = {"spring": 0, "summer": 0, "autumn": .55, "winter": .28}[season]
        for x in (-.045, .115):
            up = box(x - .1, .311 - .132 * lid, .2, .2) if lid else Point(9, 9).buffer(.01); a.mark(ell(x, .245, .058, .064) - up, "white"); a.mark(ell(x + .018, .240, .027, .033) - up, "ink"); a.mark(ell(x + .008, .254, .010) - up, "white")      # open, or past caring
        if season == "spring":
            for i, (x, y) in enumerate(((-.54, .30), (-.24, .60), (.28, .52), (.58, .26), (-.30, .08), (.06, .70))): blossom(a, x, y, .068, "#fffafc", "#ffc65c", i * 31)
        if season == "summer":
            for x, y in ((-.46, .34), (.36, .24), (.28, .56), (-.06, .66), (-.32, .09), (.60, .20)): a.mark(ell(x, y, .042), "#e8404f"); a.mark(ell(x - .012, y + .014, .012), "#ffc9c9")
        if season == "winter":
            s = leafy([(-.42, .42, .17), (-.22, .61, .20), (.12, .69, .22), (.42, .51, .18), (.0, .65, .22)], .05) & puff(g, -.012); a.mark(s, SNOW); a.mark(s - move(s, -.04, .055), SNOW2)
            for x, y in ((-.46, .20), (.42, .18), (.32, .08)): a.mark(ell(x, y, .038), "#e8404f"); a.mark(ell(x - .011, y + .013, .011), "#ffc9c9")
    a.save()


def bush_spring(): _bush("spring")
def bush_summer(): _bush("summer")
def bush_autumn(): _bush("autumn")
def bush_winter(): _bush("winter")


# ---- street furniture: stands on the pavement, (0, 0) on the ground ------------------------------------
IRON, WALK = "#3f7c86", "#e6cdb4"


def scroll(x, y, r, a0, turns, n=40, r0=.12):
    """Points of an ironwork curl that ends in the middle, at (x, y)."""
    return [(x + math.cos(math.radians(a0 + 360 * turns * t)) * r * (1 - (1 - r0) * t), y + math.sin(math.radians(a0 + 360 * turns * t)) * r * (1 - (1 - r0) * t)) for t in np.linspace(0, 1, n)]


def lamp_post():
    """The smith was asked for something curly, and had just met a snail."""
    a = Art("lamp_post", bg=WALK); X, Y = .42, 1.22
    glass = poly([(X - .115, Y), (X + .115, Y), (X + .195, Y + .33), (X - .195, Y + .33)], [.03, .03, .02, .02])
    with a.part("main", ink=.042):
        coil = scroll(.36, 2.02, .355, 190, -1.62, 60, .10); post = [(.006 * t ** 3, .20 + 1.62 * t) for t in np.linspace(0, 1, 24)]
        w = list(np.interp(np.linspace(0, 1, 24), [0, .45, 1], [.150, .125, .115])) + list(np.interp(np.linspace(0, 1, 60), [0, .25, .5, .75, 1], [.115, .110, .098, .080, .060]))
        a.mark(ell(.36, 2.02, .27), "ink", clip=False); a.add(rrect(X - .055, Y + .45, .11, .13, .03), "gold", shade=.015); a.add(stroke(post + coil, w, smooth=False), IRON, shade=.032)          # post and coil are one piece
        a.mark(stroke([(-.030, .34), (-.028, 1.00), (-.024, 1.80)], .024), light(IRON, 2.0), .9); a.mark(stroke(scroll(.36, 2.02, .372, 172, -.32, 16, .9), .022, smooth=False), light(IRON, 2.0), .9)
        a.add(ell(.36, 2.02, .060), "gold", shade=.015)
        a.add(rrect(-.115, 1.24, .23, .075, .03), "gold", shade=.02); a.add(rrect(-.125, .54, .25, .075, .03), IRON, shade=.02)
        a.add(poly([(-.12, .30), (.12, .30), (.17, .12), (-.17, .12)], .03), IRON, shade=.04); a.add(rrect(-.25, 0, .50, .14, .04), IRON, shade=.04)
        a.add(glass, "#fff3c9", shade=False); a.mark(poly([(X - .12, Y + .33), (X - .04, Y + .33), (X - .01, Y), (X - .07, Y)], 0) & glass, "white", .8); a.line([(X, Y), (X, Y + .33)], .022, IRON, taper=False)
        a.add(poly([(X - .25, Y + .32), (X + .25, Y + .32), (X + .10, Y + .49), (X - .10, Y + .49)], .03), IRON, shade=.03); a.add(rrect(X - .10, Y - .07, .20, .08, .03), IRON, shade=.02)
    with a.part("lit", lit=True, plain=True): a.add(puff(glass, -.010), "#fff1b0", shade=False, line=False); a.mark(ell(X, Y + .14, .085, .11), "#fffdf0")
    a.glow(X, Y + .17, 1.35, "butter", 1.3); a.glow(X, Y + .17, .5, "butter", 1.2); a.glow(X - .10, .02, .95, "amber", .5)
    a.anchor("lamp", X, Y + .17)
    a.save()


def bench():
    """Wet paint. It has been wet since March."""
    a = Art("bench", bg=WALK); C = "#57b9ac"
    with a.part("main"):
        for s in (-1, 1):
            a.add(stroke([(s * .60, .90), (s * .58, .50), (s * .60, .04)], .095), "slate", shade=.025); a.add(rrect(s * .60 - .11, -.01, .22, .085, .03), "slate", shade=.02)
        a.mark(box(-.70, .76, 1.40, .10), "ink")
        for y, h, d in ((.835, .145, .6), (.635, .145, -.4)): a.add(turn(rrect(-.78, y, 1.56, h, .05), d, (0, y)), C, shade=.035); a.mark(turn(rrect(-.70, y + h - .045, .62, .022, .011), d, (0, y)), "white", .75)
        for x, l, w in ((-.46, .17, .060), (.30, .24, .066), (.45, .11, .050)): a.add(stroke([(x, .42), (x, .42 - l)], [w * 1.2, w]), C, shade=.012, line=.018)
        with a.group(): a.add(rrect(-.84, .39, 1.68, .155, .055), C)
        a.mark(rrect(-.76, .495, .74, .024, .012), "white", .75); a.mark(ell(.06, .507, .016), "white", .75)
        for x, l, w in ((-.46, .17, .060), (.30, .24, .066), (.45, .11, .050)): a.mark(stroke([(x, .44), (x, .40)], w * 1.0), C, clip=False)
        for s in (-1, 1): a.add(stroke(curve([(s * .60, .56), (s * .62, .68), (s * .72, .735), (s * .80, .71)]), .085, smooth=False), "slate", shade=.015)
    with a.part("puddle", plain=True, z=-1): a.add(ell(.31, .005, .17, .045), C, shade=False, line=False)
    with a.part("note", at=(.10, .80), text=True, ink=.030):
        a.add(turn(rrect(-.27, -.20, .54, .38, .025), 4), "paper", shade=.02); a.mark(turn(letters("WET", 0, .005, .165, "Lilita"), 4), "red"); a.mark(turn(letters("PAINT", 0, -.145, .165, "Lilita"), 4), "red")
        a.mark(turn(rrect(-.08, .145, .16, .06, .01), 4), "#f2c879", .9, clip=False)
    a.anchor("seat", 0, .54)
    a.save()


def hydrant():
    """Leaks. The daisy is not complaining."""
    a = Art("hydrant", bg=WALK); C = "#ee5f55"; T = lambda g: turn(g, 3)
    with a.part("puddle", plain=True, z=-1): a.add(blob([(.10, -.03), (.30, .045), (.56, .03), (.68, -.02), (.50, -.07), (.24, -.075)]), "#7fd0ee", shade=False, line=False); a.mark(ell(.46, .0, .09, .014), "white", .8)
    with a.part("daisy", at=(.50, .0), spin="bob", ink=.030):
        a.add(stroke(curve([(0, -.02), (-.02, .16), (.03, .34)]), .040, smooth=False), "leaf", shade=False, line=False); a.add(leaf(.075, .12, .17, -62), "green", shade=.01, line=False)
        for i in range(8): a.add(ell(.03 + math.cos(TAU * i / 8) * .078, .39 + math.sin(TAU * i / 8) * .078, .052, .036, 360 * i / 8), "white", shade=False, line=.010, ink=shadow("white", 1.4))
        a.add(ell(.03, .39, .046), "amber", shade=.01, line=False)
    with a.part("main"):
        for s in (-1, 1): a.add(T(rrect(s * .245 - .075, .36, .15, .17, .04)), "chrome", shade=.025)
        a.add(T(poly([(-.175, .06), (.175, .06), (.165, .66), (-.165, .66)], .03)), C, shade=.06)
        a.mark(T(rrect(-.125, .16, .042, .40, .02)), light(C, 1.6), .85)
        a.add(T(Polygon(curve([(-.185, .64), (-.165, .78), (-.07, .88), (.07, .88), (.165, .78), (.185, .64)]))), C, shade=.04); a.add(T(rrect(-.225, .60, .45, .085, .035)), C, shade=.03); a.add(T(rrect(-.055, .86, .11, .095, .03)), "chrome", shade=.02)
        a.add(T(rrect(-.24, -.01, .48, .12, .035)), C, shade=.035)
        a.add(T(ell(.0, .38, .120)), C, shade=.02); a.add(T(ell(0, .38, .075)), "chrome", shade=.02); a.mark(T(star(0, .38, 5, .034, .024, 0, .006)), "slate")
    with a.part("drip", at=(.245, .33), plain=True): a.add(drop(0, -.03, .10), "#7fd0ee", shade=.012, line=.016)
    a.anchor("drip", .245, .30)
    a.save()


def bin():
    """The flowers wilted. Getting new flowers."""
    a = Art("bin", bg=WALK); C = "#6fb08f"; G = "#8fae5e"
    with a.part("flowers", ink=.034):
        a.add(poly([(-.22, .60), (.10, .60), (.06, 1.04), (-.30, 1.00)], .03), "#f9cfdc", shade=.03); a.line([(-.12, .66), (-.16, .98)], .016, shadow("#f9cfdc", 1.3)); a.line([(.0, .66), (-.02, 1.00)], .016, shadow("#f9cfdc", 1.3))
        wilted = (([(-.20, .96), (-.30, 1.20), (-.47, 1.18), (-.53, .96)], "#ee86a8", .125), ([(-.02, 1.00), (.10, 1.24), (.31, 1.22), (.40, 1.00)], "#f2b955", .125), ([(-.12, 1.00), (-.12, 1.30), (.02, 1.36), (.065, 1.22)], "#ab92dd", .115))
        for pts, c, r in wilted:
            a.add(stroke(curve(pts), .040, smooth=False), G, shade=False, line=.014); x, y = pts[-1]; y -= r * .45
            for k in (0, 4, 1, 3, 2): t = math.radians(-90 + (k - 2) * 38); a.add(ell(x + math.cos(t) * r * .62, y + math.sin(t) * r * .62, r * .60, r * .34, math.degrees(t)), c, shade=.012, line=.014)
            a.add(ell(x, y + r * .18, r * .46, r * .36), shadow(c, 1.0), shade=False, line=.014)
        a.add(poly([(-.30, .96), (-.10, 1.00), (.08, 1.02), (.06, .88), (-.12, .80), (-.27, .86)], .02), "#f9cfdc", shade=.02, line=.016)
    with a.part("main"):
        a.add(poly([(-.27, .02), (.27, .02), (.34, .70), (-.34, .70)], [.06, .06, .02, .02]), C, shade=.07)
        for i in range(5): x = -.20 + i * .10; a.mark(stroke([(x * .98, .12), (x * 1.22, .56)], .032), shadow(C, .9))
        a.mark(stroke([(-.222, .12), (-.272, .56)], .028), light(C, 1.5), .9)
        a.add(rrect(-.38, .62, .76, .115, .045), C, shade=.03); a.mark(rrect(-.32, .685, .34, .022, .011), light(C, 1.8), .9); a.add(rrect(-.31, -.01, .62, .085, .03), shadow(C, .7), shade=.02)
    with a.part("petal", plain=True, z=-1): a.add(ell(.52, .0, .060, .030, 14), "#ee86a8", shade=False, line=.014); a.add(ell(.43, -.045, .050, .024, -20), "#f2b955", shade=False, line=.014)
    a.save()


def bollard():
    """Otto once waved at it for ten minutes. In his defence: look at it."""
    a = Art("bollard", bg=WALK); C, B = "#7f93e6", "#fbdcea"
    with a.part("main"):
        a.add(Polygon(curve([(-.225, .06), (-.205, .34), (-.200, .72), (-.196, .94), (-.14, 1.08), (0, 1.13), (.14, 1.08), (.196, .94), (.200, .72), (.205, .34), (.225, .06)])), C, shade=.06)
        a.mark(stroke(bez((-.140, .97), (-.11, 1.05), (-.03, 1.075)), .032, smooth=False), light(C, 1.8), .9)
        a.add(rrect(-.222, .61, .444, .31, .03), B, shade=.04)                                                        # the reflective band
        for s in (-1, 1): a.add(ell(s * .104, .768, .097), "ink", shade=False, line=False); a.mark(ell(s * .104, .768, .073), "#fff4cf"); a.mark(pie(s * .104, .768, .073, -75, 25) - ell(s * .104 - .016, .782, .060), "#f3cf8a"); a.mark(ell(s * .104 - .022, .792, .022), "white")
        a.mark(stroke([(-.03, .790), (.03, .790)], .034), "ink"); a.mark(stroke([(-.222, .790), (-.18, .784)], .028) | stroke([(.18, .784), (.222, .790)], .028), "ink")
        a.line([(-.070, .515), (.005, .488), (.085, .522)], .036, taper=True)                                        # a scratch. Probably
        a.mark(ell(-.12, .33, .020) | ell(.13, .22, .015), shadow(C, 1.2)); a.add(rrect(-.28, -.01, .56, .125, .04), shadow(C, .8), shade=.03)
    with a.part("lit", lit=True, plain=True):
        for s in (-1, 1): a.add(ell(s * .104, .768, .073), "#fff0b0", shade=False, line=False); a.mark(ell(s * .104 - .022, .792, .022), "white")
    a.glow(0, .768, .40, "butter", .7)
    a.save()


def parking_meter():
    """Expired."""
    a = Art("parking_meter", bg=WALK); C = "#8aa4d6"; T = lambda g: turn(g, -7, (0, .78)); P = lambda x, y: tuple(T(Point(x, y)).coords[0])
    with a.part("main"):
        a.add(stroke([(0, .065), (0, .80)], .115), "iron", shade=.03); a.mark(rrect(-.038, .10, .024, .60, .01), light("iron", 1.6), .8); a.add(rrect(-.20, -.01, .40, .10, .04), "iron", shade=.03)
        a.add(T(rrect(.27, .93, .15, .065, .03)), "steel", shade=.02); a.add(T(ell(.425, .965, .060)), "chrome", shade=.015)                               # the crank
        a.add(T(poly([(-.22, .76), (.22, .76), (.31, .88), (.31, 1.20), (-.31, 1.20), (-.31, .88)], [.05, .05, .08, .02, .02, .08])), C, shade=.06)
        a.add(T(rrect(-.11, .71, .22, .08, .03)), "iron", shade=.02)
        dome = Polygon([(math.cos(math.radians(t)) * .325, 1.17 + math.sin(math.radians(t)) * .40) for t in range(0, 181, 5)]); a.add(T(dome), "steel", shade=.04)
        g = T(Polygon([(math.cos(math.radians(t)) * .255, 1.20 + math.sin(math.radians(t)) * .31) for t in range(0, 181, 5)])); a.add(g, "#fff5dc", shade=False)
        a.mark(T(Polygon([(math.cos(math.radians(t)) * .255, 1.20 + math.sin(math.radians(t)) * .31) for t in range(0, 181, 5)]) - Polygon([(math.cos(math.radians(t)) * .20, 1.20 + math.sin(math.radians(t)) * .245) for t in range(0, 181, 5)])), "#ee5f55")        # time is up
        for s in (-1, 1):
            x = s * .098; e = T(ell(x, 1.285, .080, .086)); a.add(e, "white", shade=False, line=.016); a.mark(T(ell(x + .010, 1.252, .040, .046)) & e, "ink"); a.mark(T(ell(x - .005, 1.274, .014)), "white")
            a.mark(T(poly([(x - .11, 1.41), (x + .11, 1.41), (x + .11, 1.312 - s * .020), (x - .11, 1.312 + s * .020)], 0)) & e, "#f2c9a0"); a.line([P(x - .080, 1.311 + s * .016), P(x + .080, 1.311 - s * .016)], .022, taper=False)
        a.add(T(rrect(-.265, 1.145, .53, .06, .02)), "steel", shade=.015)
        a.add(T(rrect(-.145, .86, .29, .18, .045)), "chrome", shade=.02); a.mark(T(stroke(bez((-.088, .915), (0, 1.005), (.088, .915)), .036, smooth=False)), "ink")                    # the coin slot
        a.mark(T(stroke([(-.262, .92), (-.265, 1.10)], .026)), light(C, 1.8), .9); a.mark(T(stroke(bez((-.275, 1.28), (-.245, 1.42), (-.12, 1.515)), .022, smooth=False)), "white", .9)
    with a.part("tear", at=P(-.135, 1.165), ink=.024): a.add(drop(0, -.01, .155), "#7fd0ee", shade=.02, line=False); a.mark(ell(-.018, -.030, .015), "white")
    a.save()


def mailbox():
    """Collected regularly. The letters inside call it home."""
    a = Art("mailbox", bg=WALK); C, N = "#66bfa8", "#4468ba"
    with a.part("main"):
        a.mark(ell(.155, 1.20, .055, .10), "ink", clip=False)
        for x, d, h in ((.20, .05, .20), (.07, -.03, .25)): a.add(stroke([(x, 1.02), (x + d, 1.06 + h)], [.07, .055]), C, shade=.015); a.add(ell(x + d, 1.10 + h, .070), "cream", shade=.02); a.mark(ell(x + d + .022, 1.10 + h, .028, .034), "ink")
        a.add(rrect(-.085, .04, .17, .34, .02), "iron", shade=.03); a.add(rrect(-.21, -.01, .42, .10, .04), "iron", shade=.03)
        a.add(Polygon(curve([(-.36, .34), (-.375, .60), (-.36, .86), (-.24, 1.06), (-.03, 1.13), (.20, 1.06), (.34, .86), (.365, .60), (.36, .34)])), N, shade=.07)
        g = ell(-.02, .80, .285, .275); a.add(g, C, shade=.05); P = [(-.02 + math.cos(math.radians(70 - t * 640)) * (.03 + .205 * t), .80 + math.sin(math.radians(70 - t * 640)) * (.03 + .195 * t)) for t in np.linspace(0, 1, 70)]; a.mark(stroke(P, [.02, .045, .06], smooth=False), "#a5e3cd"); a.line(scroll(-.02, .80, .235, 100, 1.75, 70, .08), .024, taper=False)
        a.add(rrect(-.39, .30, .78, .10, .04), shadow(N, .7), shade=.03)
    with a.part("letter", at=(.10, .50), ink=.028):
        a.add(turn(rrect(-.17, -.04, .34, .20, .02), -14, (0, 0)), "#fff8e6", shade=.02, line=.018); a.mark(turn(stroke([(-.16, .15), (0, .05), (.16, .15)], .018, smooth=False), -14, (0, 0)), shadow("cream", 1.6)); a.mark(turn(ell(0, .055, .030), -14, (0, 0)), "red")
    with a.part("slot", at=(.02, .46), ink=.024): a.add(rrect(-.24, -.045, .48, .095, .04), "cream", shade=.02); a.mark(rrect(-.18, -.012, .36, .030, .015), "ink")
    a.save()


def web(a, x, y, r, a0, a1, spokes=5, rings=4, color="white"):
    """A cobweb in a corner at (x, y), between the directions a0 and a1."""
    for i in range(spokes): t = math.radians(a0 + (a1 - a0) * i / (spokes - 1)); a.mark(stroke([(x, y), (x + math.cos(t) * r, y + math.sin(t) * r)], .014), color, .95, clip=False)
    for k in range(1, rings + 1):
        q = r * (.22 + .72 * k / rings)
        for i in range(spokes - 1):
            t0, t1 = (math.radians(a0 + (a1 - a0) * j / (spokes - 1)) for j in (i, i + 1)); tm = (t0 + t1) / 2; a.mark(stroke(bez((x + math.cos(t0) * q, y + math.sin(t0) * q), (x + math.cos(tm) * q * .80, y + math.sin(tm) * q * .80), (x + math.cos(t1) * q, y + math.sin(t1) * q), 8), .013, smooth=False), color, .95, clip=False)


def bus_stop():
    """SOON. The spider has had time to settle in."""
    a = Art("bus_stop", bg=WALK); C, Y = "#4f8fa8", "#ffcf5a"
    with a.part("glass", plain=True):
        a.mark(box(-.84, .34, 1.68, 1.62), "#c9f1ff", .38, clip=False)
        for x, w in ((-.62, .26), (-.24, .09), (.36, .16)): a.mark(poly([(x, .34), (x + w, .34), (x + w + .56, 1.96), (x + .56, 1.96)], 0) & box(-.84, .34, 1.68, 1.62), "white", .38, clip=False)
    with a.part("main"):
        for x in (-.88, .88): a.add(rrect(x - .05, .02, .10, 1.86, .02), C, shade=.025); a.add(rrect(x - .12, -.01, .24, .09, .03), C, shade=.02)
        a.add(rrect(-.86, .30, 1.72, .07, .02), C, shade=.02)
        a.add(rrect(-.66, .46, 1.32, .13, .045), "#f3a25d", shade=.035); a.mark(rrect(-.58, .545, .52, .020, .01), "white", .7)
        for x in (-.46, .46): a.add(rrect(x - .035, .04, .07, .43, .02), C, shade=.02)
        a.add(Polygon(bez((-1.10, 1.86), (0, 2.08), (1.10, 1.86)) + [(1.12, 1.98)] + bez((1.10, 2.02), (0, 2.28), (-1.10, 2.02)) + [(-1.12, 1.98)]).buffer(.02).buffer(-.01), C, shade=.05); a.mark(stroke(bez((-.96, 2.02), (0, 2.21), (.2, 2.15)), .024, smooth=False), light(C, 1.8), .8)
    with a.part("web", plain=True, ink=0): web(a, .835, 1.885, .64, 178, 268, 6, 4)
    with a.part("spider", at=(.52, 1.86), spin="bob", plain=True):
        a.mark(stroke([(0, 0), (0, -.62)], .012), "white", .95, clip=False)
        for s in (-1, 1):
            for y0, y1 in ((.05, .10), (.02, .02), (-.02, -.06), (-.05, -.12)): a.mark(stroke([(0, -.70 + y0 * .5), (s * .085, -.70 + y0 + .045), (s * .125, -.70 + y1 - .02)], .018), "ink", clip=False)
        a.mark(ell(0, -.70, .070, .062), "ink", clip=False)
        for s in (-1, 1): a.mark(ell(s * .026, -.690, .022), "white", clip=False); a.mark(ell(s * .026 + .004, -.695, .010), "ink", clip=False)
    with a.part("sign", at=(-.30, 2.30), text=True):
        a.add(rrect(-.52, -.17, 1.04, .42, .09), Y, shade=.04); a.mark(rrect(-.47, -.12, .94, .32, .06) - rrect(-.45, -.10, .90, .28, .05), shadow(Y, 1.3), .8); a.mark(letters("SOON", 0, -.075, .33, "Lilita"), "ink")
    with a.part("signlit", at=(-.30, 2.30), text=True, lit=True, plain=True): a.add(rrect(-.45, -.10, .90, .28, .05), "#fff0b4", shade=False, line=False); a.mark(letters("SOON", 0, -.075, .33, "Lilita"), "ink")
    a.glow(-.30, 2.34, .95, "butter", .7)
    a.anchor("seat", 0, .58)
    a.save()


def street_sign():
    """Both are correct."""
    a = Art("street_sign", bg=WALK)
    with a.part("pole"):
        a.add(rrect(-.065, .0, .13, 1.80, .03), "#b98556", shade=.035); a.mark(rrect(-.035, .25, .024, 1.30, .012), light("#b98556", 1.5), .8); a.add(ell(0, 1.84, .095), "gold", shade=.02)
        a.add(Polygon(curve([(x * .56, y) for x, y in ((-.5, -.01), (-.40, .09), (-.30, .04), (-.18, .15), (-.06, .05), (.06, .13), (.18, .05), (.30, .12), (.40, .04), (.5, -.01))])), GRASS, shade=.02)
    with a.part("boards", at=(0, 1.40), text=True):
        for s, y, c, w, tx in ((1, -.24, "#3f9aa6", "THERE", .03), (-1, .12, "#e8705f", "HERE", -.05)):
            T = lambda g: turn(g, s * -4, (0, y)); b = T(poly([(-s * .42, y - .155), (s * .46, y - .155), (s * .70, y), (s * .46, y + .155), (-s * .42, y + .155)], [.03, .03, .04, .03, .03]))
            a.add(b, c, shade=.035); a.mark(T(letters(w, tx + s * .03, y - .085, .25, "Lilita")), "#fff6df")
            for x in (-.34,): a.mark(T(ell(s * x, y, .020)), shadow(c, 1.6))
    a.save()


def planter():
    """A misunderstanding with a customer. Since then one of them keeps a lookout."""
    a = Art("planter", bg=WALK); C = "#d9875f"
    with a.part("flowers", at=(0, .30), spin="bob", ink=.036):
        for x, h, d, c, r in ((.30, .50, .17, "#ffd25e", .105), (-.44, .22, -.05, "#f47f9c", .10), (-.17, .32, -.02, "#fff3dc", .10), (.09, .22, .01, "#b79af0", .098), (.47, .20, .05, "#f47f9c", .095)):
            a.add(stroke(curve([(x, -.02), (x + d * .15, h * .5), (x + d, h)]), .040, smooth=False), "leaf", shade=False, line=False)
            for k in range(6): t = TAU * k / 6 + x * 3; a.add(ell(x + d + math.cos(t) * r * .62, h + .05 + math.sin(t) * r * .62, r * .50, r * .44, math.degrees(t)), c, shade=.012, line=.012, ink=shadow(c, 1.5))
            a.add(ell(x + d, h + .05, r * .40), "#f39a45" if c != "#fff3dc" else "#ffc65c", shade=.01, line=.014)
        a.add(leafy([(-.46, .06, .13), (-.25, .11, .13), (-.03, .07, .13), (.19, .10, .13), (.42, .06, .14)], .03), "#79c75e", shade=.03); tufts(a, ((-.40, .12), (-.06, .12), (.30, .12)), "#4ba85a", .8)
    with a.part("main"):
        a.add(poly([(-.52, .02), (.52, .02), (.57, .32), (-.57, .32)], [.04, .04, .02, .02]), C, shade=.06)
        a.add(rrect(-.62, .27, 1.24, .115, .04), light(C, .7), shade=.03); a.mark(rrect(-.54, .345, .50, .020, .01), "white", .6)
        for x in (-.42, .42): a.add(rrect(x - .07, -.03, .14, .07, .02), shadow(C, .8), shade=.015)
    with a.part("label", at=(0, .155), text=True, plain=True): a.mark(letters("NOT LETTUCE", 0, -.057, .160, "Lilita"), "#fff3d6", clip=False)
    a.save()


BULBS = ("#f2545b", "#ffb72b", "#62c850", "#4db6f5", "#ff8cc0")


def _swag():
    """Where the cable runs and where the bulbs hang: two long swags from x = 0 to 4 and 4 to 8."""
    y = lambda x: .53 - .235 * (1 - ((x % 4) / 2 - 1) ** 2); bulbs = [(.25 + i * .5, y(.25 + i * .5), BULBS[i % 5] if i < 15 else BULBS[2]) for i in range(16)]
    return [(x, y(x)) for x in np.linspace(0, 4, 41)] + [(x, y(x)) for x in np.linspace(4.1, 8, 40)], bulbs


def _bulb(x, y): return blob([(x - .030, y - .055), (x - .062, y - .125), (x - .036, y - .185), (x, y - .200), (x + .036, y - .185), (x + .062, y - .125), (x + .030, y - .055)])


def string_lights():
    t = Tile("string_lights", 8, .6, None, 5); cable, bulbs = _swag()
    t.mark(stroke([(-.2, cable[2][1])] + cable + [(8.2, cable[2][1])], .030, smooth=False), "ink")
    for x in (0, 4): t.mark(ell(x, .53, .040), "ink")
    for x, y, c in bulbs:
        b = _bulb(x, y); t.mark(b.buffer(.020), "ink"); t.mark(rrect(x - .036, y - .070, .072, .075, .012), "ink"); t.mark(b, c); t.mark(b - move(b, -.016, .020), shadow(c)); t.mark(ell(x - .022, y - .118, .012, .022, -10), "white", .9)
    t.save()


def string_lights_lit():
    t = Tile("string_lights_lit", 8, .6, None, 5)
    for x, y, c in _swag()[1]:
        for k in range(9): t.mark(ell(x, y - .125, .205 - k * .014), c, .035 + .006 * k)
        b = _bulb(x, y); t.mark(b, light(c, .8)); t.mark(ell(x, y - .130, .030, .042), "#fffbe6", .95)
    t.save()


if __name__ == "__main__":
    ARTS = [bookshop, laundrette, clock_shop, snail_mail, cinema, bakery, house_tall, house_round,
            tree_round_spring, tree_round_summer, tree_round_autumn, tree_round_winter, tree_tall_spring, tree_tall_summer, tree_tall_autumn, tree_tall_winter,
            bush_spring, bush_summer, bush_autumn, bush_winter, cloud_a, cloud_b, cloud_c, sun,
            moon, lamp_post, bench, hydrant, bin, bollard, parking_meter, mailbox, bus_stop, street_sign, planter]
    TILES = [skyline, skyline_lit, hills, string_lights, string_lights_lit]
    draw(*ARTS, *TILES)
    contact("sheet_town", [f.__name__ for f in ARTS], 8)                                                              # the tiles have no parts, so they are not on it
