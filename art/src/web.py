"""Drawings that only the website needs: the pier Otto crawls down, the edges of the road decks, sign shapes, frames, stamps, planets.

They go to build/web_art, not to build/art, so that art/pack.py does not put them into the game.

    art/.venv/bin/python art/src/web.py [names]      then art/web_scene.py turns them into web/pictures
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE))
os.environ["INK_OUT"] = os.path.join(ROOT, "build", "web_art"); os.environ["INK_PREVIEWS"] = os.path.join(ROOT, "build", "web_previews")
sys.path.insert(0, os.path.join(HERE, "..", "kit"))
import inkkit
from inkkit import *
from inkkit import _fix, _paint, _polys, _sbox

U = .015                        # one interface unit, three pixels, as in frames.py


class Column(Tile):
    """A strip that repeats downwards for ever instead of sideways."""
    def image(self, k=PPU):
        W, H = int(round(self.w * k)), int(round(self.h * k)); s = skia.Surface(W, H); cv = s.getCanvas(); cv.clear(0)
        for g, c, a in self.ops:
            _, y0, _, y1 = g.bounds
            for dy in (-self.h, 0, self.h):
                if y1 + dy < -.05 or y0 + dy > self.h + .05: continue
                path = skia.Path(); path.setFillType(skia.PathFillType.kEvenOdd)
                for q in _polys(g):
                    for r in [q.exterior, *q.interiors]:
                        P = np.asarray(r.coords)[:-1]; path.addPoly([skia.Point(float(u * k), float(H - (v + dy) * k)) for u, v in P], True)
                cv.drawPath(path, _paint(c, a))
        return s.makeImageSnapshot()


def wavy(t, x0, x1, y, w, color="ink", alpha=1., amp=.010, turns=(2, 5), vertical=False, phase=0.):
    """An ink line right across a tile that meets itself at the seam."""
    L = t.h if vertical else t.w; n = 160; f = lambda s: amp * (math.sin(TAU * turns[0] * s + phase) + .6 * math.sin(TAU * turns[1] * s + 1.3 + phase)); v = lambda s: w / 2 * (1 + .16 * math.sin(TAU * 3 * s + .5 + phase))
    up = [(L * i / n, y + f(i / n) + v(i / n)) for i in range(n + 1)]; dn = [(L * i / n, y + f(i / n) - v(i / n)) for i in range(n, -1, -1)]; P = up + dn
    t.mark(Polygon([(b, a) for a, b in P] if vertical else P), color, alpha)


def inked(t, g, color, w=.035, shade=None, d=.04):
    """A small thing with its own outline on a tile."""
    t.mark(unary_union([puff(g, w), move(puff(g, w), w * .25, -w * .4)]), "ink"); t.mark(g, color)
    if shade is not False: t.mark(_fix(g - move(g, -d * .75, d)), shade or shadow(color))


# ---- the pier -------------------------------------------------------------------------------------
def _pier(name, seed, deco=None):
    """The stone pier that carries the decks, and the path Otto takes. 2.2 wide, repeats after 4."""
    t = Column(name, 2.2, 4, None, seed); R = t.rnd; x0, x1 = .06, 2.10
    t.mark(_sbox(x0, -1, x1, 6), "paving_dark")
    for j in range(8):
        y = j * .5; cols = [(x0, .40), (.40, 1.08), (1.08, 1.76), (1.76, x1)] if j % 2 else [(x0, .74), (.74, 1.42), (1.42, x1)]
        for a, b in cols:
            c = R.choice(["paving", "#ded5c9", "#d2c7bf", "#dcd1c2", "#d6cbc8", "#e3dacd"]); t.mark(rrect(a + .020, y + .020, b - a - .040, .46, .055), c)
            t.mark(rrect(a + .05, y + .425, b - a - .10, .018, .008), light("paving", 1.1), .8); t.mark(rrect(a + .035, y + .020, b - a - .07, .045, .02), shadow("paving", .7), .55)
            if R.random() < .22: p = (a + R.uniform(.12, max(.13, b - a - .2)), y + .36); t.mark(stroke([p, (p[0] + .07, p[1] - .10), (p[0] + .03, p[1] - .19)], .022, .006), shadow("paving", 1.3), .8)
    t.mark(_sbox(x1 - .20, -1, x1, 6), "ink", .10); t.mark(_sbox(x0, -1, x0 + .06, 6), "white", .35)
    if deco == "grass":
        for i in range(9):
            y = round(R.uniform(.1, 3.8) * 2) / 2 + .01; x = R.choice([R.uniform(.12, .5), R.uniform(1.6, 2.0)])
            for dx, h in ((-.05, .10), (0, .16), (.05, .11)): t.mark(poly([(x + dx - .022, y - .01), (x + dx * 1.5, y + h), (x + dx + .022, y - .01)], .004), R.choice(["grass_dark", "grass"]))
            if i % 3 == 0:
                for q in range(5): t.mark(ell(x + .10 + .030 * math.cos(TAU * q / 5), y + .10 + .030 * math.sin(TAU * q / 5), .020), "white")
                t.mark(ell(x + .10, y + .10, .018), "gold")
    if deco == "leaves":
        for i in range(11): x, y, c = R.uniform(.2, 1.95), R.uniform(0, 4), R.choice(["orange", "#e8622f", "amber", "#c94f2c"]); t.mark(turn(blob([(x - .09, y), (x - .02, y + .05), (x + .10, y + .01), (x - .01, y - .05)]), R.uniform(0, 360), (x, y)), c); 
    if deco == "snow":
        for j in range(8):
            y = j * .5 + .47; a = R.uniform(.1, .9); b = a + R.uniform(.5, 1.0); t.mark(blob([(a, y), (a + .15, y + .06), ((a + b) / 2, y + .08), (b - .1, y + .05), (min(b, 2.05), y), ((a + b) / 2, y - .03)]), "white", .95); t.mark(blob([(a + .05, y - .005), ((a + b) / 2, y + .012), (min(b, 2.0) - .05, y - .004), ((a + b) / 2, y - .03)]), "#cfdcf5", .9)
    wavy(t, 0, 0, x0, .056, vertical=True, amp=.007); wavy(t, 0, 0, x1 + .01, .074, vertical=True, amp=.007, phase=1.)
    t.save()


def pier_spring(): _pier("pier_spring", 3, "grass")
def pier_plain(): _pier("pier_plain", 5)
def pier_autumn(): _pier("pier_autumn", 7, "leaves")
def pier_winter(): _pier("pier_winter", 9, "snow")


def pier_space():
    """No pier holds the Milky Way up. Stepping stones do."""
    t = Column("pier_space", 2.2, 4, None, 21); R = t.rnd
    for j in range(5):
        y = .4 + j * .8; x = 1.1 + (.12 if j % 2 else -.12); w, h = R.uniform(.72, .86), R.uniform(.24, .28)
        g = blob([(x + w * math.cos(TAU * i / 9) * R.uniform(.90, 1.06), y + h * math.sin(TAU * i / 9) * R.uniform(.86, 1.06)) for i in range(9)])
        t.mark(move(puff(g, .05), .012, -.085), "ink"); t.mark(move(puff(g, .05), 0, 0), "ink"); t.mark(move(g, 0, -.075), "#6a57b0"); t.mark(g, "#b7a4e6"); t.mark(g - move(g, .05, -.05), light("#b7a4e6", 1.1)); 
        for cx, cy, r in ((-.35, .05, .09), (.22, -.06, .12), (.45, .10, .05)): t.mark(ell(x + cx, y + cy, r * 1.4, r * .62), "#9683d0"); t.mark(ell(x + cx + .012, y + cy - .016, r * 1.2, r * .45), "#a893de")
    t.save()


def slime():
    """What Otto leaves behind. .9 wide, repeats after 3."""
    t = Column("slime", .9, 3, None, 4); n = 120; e = lambda s, p: .035 * math.sin(TAU * 2 * s + p) + .022 * math.sin(TAU * 5 * s + p * 2)
    L = [(.12 + e(i / n, 0), 3 * i / n) for i in range(n + 1)]; Q = [(.78 + e(i / n, 2), 3 * i / n) for i in range(n, -1, -1)]; t.mark(Polygon(L + Q), "#eafff6", .46)
    L = [(.20 + e(i / n, 1), 3 * i / n) for i in range(n + 1)]; Q = [(.30 + e(i / n, 1.4), 3 * i / n) for i in range(n, -1, -1)]; t.mark(Polygon(L + Q), "white", .55)
    for y, x, r in ((.4, .62, .05), (.9, .52, .03), (1.5, .64, .06), (2.2, .55, .035), (2.7, .66, .045)): t.mark(ell(x, y, r, r * 1.5), "white", .75)
    t.save()


def _slick(y, s, p): return y + .012 * math.sin(TAU * 2 * s + p) + .009 * math.sin(TAU * 5 * s + p * 2)          # the edge of a trail that lies down


def slime_flat():
    """The same trail on the last pavement, seen from the side and therefore flatter. Repeats after 3."""
    t = Tile("slime_flat", 3, .42, None, 4); n = 120; X = [3 * i / n for i in range(n + 1)]
    t.mark(Polygon([(x, _slick(.075, x / 3, 0)) for x in X] + [(x, _slick(.345, x / 3, 2)) for x in X[::-1]]), "#eafff6", .46)
    t.mark(Polygon([(x, _slick(.115, x / 3, 1)) for x in X] + [(x, _slick(.160, x / 3, 1.4)) for x in X[::-1]]), "white", .55)
    for x, y, r in ((.4, .27, .040), (.95, .24, .024), (1.55, .28, .048), (2.15, .25, .028), (2.7, .29, .036)): t.mark(ell(x, y, r * 1.5, r * .62), "white", .75)
    t.save()


def slime_bend():
    """Where he comes down from the pier and turns towards the café. The strip arrives at the top, as wide as `slime`; the rest leaves on the right, as high as `slime_flat`."""
    from inkkit import _spline
    H = 1.0; W = 1.5; e = lambda s, p: .035 * math.sin(TAU * 2 * s + p) + .022 * math.sin(TAU * 5 * s + p * 2); down = lambda x, p, d: [(x + e(-k / 3, p), H - k) for k in d]
    top = (0, .05, .10, .15); far = (1.30, 1.36, 1.43, W); L = _spline([*down(.12, 0, top), (.085, .62), (.10, .40), (.20, .20), (.40, .090), (.70, .058), (1.02, .066), *[(x, _slick(.075, (x - W) / 3, 0)) for x in far]], False, 10)
    R = _spline([*down(.78, 2, top), (.835, .68), (.865, .54), (.945, .425), (1.10, .358), *[(x, _slick(.345, (x - W) / 3, 2)) for x in far]], False, 10)
    A = _spline([*down(.20, 1, top), (.185, .62), (.205, .42), (.30, .25), (.50, .145), (.76, .105), (1.05, .106), *[(x, _slick(.115, (x - W) / 3, 1)) for x in far]], False, 10)
    B = _spline([*down(.30, 1.4, top), (.285, .63), (.300, .45), (.385, .300), (.555, .195), (.79, .152), (1.06, .150), *[(x, _slick(.160, (x - W) / 3, 1.4)) for x in far]], False, 10)
    s = skia.Surface(int(W * PPU), int(H * PPU)); cv = s.getCanvas(); cv.clear(0)                      # exactly this big: it has to meet its neighbours
    for g, c, al in ((Polygon([*L, *R[::-1]]), "#eafff6", .46), (Polygon([*A, *B[::-1]]), "white", .55), (ell(.56, .66, .036, .050), "white", .75), (ell(.63, .36, .055, .040), "white", .75), (ell(1.06, .255, .052, .020), "white", .75)):
        path = skia.Path()
        for q in _polys(_fix(g)): path.addPoly([skia.Point(float(x * PPU), float((H - y) * PPU)) for x, y in q.exterior.coords], True)
        cv.drawPath(path, _paint(c, al))
    d = os.path.join(inkkit.OUT, "slime_bend"); os.makedirs(d, exist_ok=True); s.makeImageSnapshot().save(os.path.join(d, "tile.png"), skia.kPNG); print("[ink] slime_bend")


# ---- the edges of the decks -----------------------------------------------------------------------
W, H = 8, .78


def _deck(name, color, seed, face=None):
    """What you see of a road from below: an inked edge, the side of the slab, and the shadow it throws on the scene underneath."""
    t = Tile(name, W, H, None, seed); lo, hi = .24, .72
    n = 160; s = [(W * i / n, .07 + .018 * math.sin(TAU * 3 * i / n) + .010 * math.sin(TAU * 8 * i / n)) for i in range(n + 1)]; t.mark(Polygon(s + [(W, lo), (0, lo)]), "ink", .20)
    t.mark(_sbox(0, lo, W, hi), color)
    if face: face(t, lo, hi)
    t.mark(_sbox(0, lo, W, lo + .08), "ink", .16)
    wavy(t, 0, 0, hi, .056, amp=.006); wavy(t, 0, 0, lo, .085, amp=.009, phase=2.)
    return t


def _joints(t, lo, hi, color, step=1.6, off=.4):
    for i in range(int(W / step)): x = off + i * step; t.mark(_sbox(x - .016, lo, x + .016, hi), shadow(color, 1.4), .9); t.mark(_sbox(x + .016, lo, x + .034, hi), light(color, 1), .7)
    t.mark(_sbox(0, hi - .10, W, hi - .05), light(color, 1), .8)


def _bolt(t, x, y, r=.045): inked(t, ell(x, y, r), "steel", .022, d=.02); t.mark(stroke([(x - r * .5, y - r * .3), (x + r * .5, y + r * .3)], .016), "iron")


def deck_bike():
    C = "#cbc2d8"
    def face(t, lo, hi):
        _joints(t, lo, hi, C); t.mark(_sbox(0, lo + .13, W, lo + .20), "#4fb8a4", .9)
        for i in range(5):
            for d in (-.12, .12): _bolt(t, .4 + i * 1.6 + d, hi - .17)
    t = _deck("deck_bike", C, 2, face); R = t.rnd
    for cx, n in ((1.3, 7), (4.5, 10), (7.1, 5)):                                        # something grows over the edge
        G = unary_union([ell(cx + (i - n / 2) * .13, H - .10 - R.uniform(0, .10) - .20 * math.sin(math.pi * (i + .5) / n) * R.uniform(.5, 1), R.uniform(.085, .13), R.uniform(.075, .11)) for i in range(n)])
        inked(t, G, "#62b84e", .036, d=.05); t.mark(puff(G, -.05) - move(puff(G, -.05), .03, -.04), light("#62b84e", 1), .9)
        for i in range(0, n, 2): x, y = cx + (i - n / 2) * .13 + .03, H - .20 - R.uniform(0, .10); [t.mark(ell(x + .030 * math.cos(TAU * q / 5), y + .030 * math.sin(TAU * q / 5), .022), "#ffd3e6") for q in range(5)]; t.mark(ell(x, y, .018), "gold")
    t.save()


def deck_road():
    C = "#a9a3c0"
    def face(t, lo, hi):
        _joints(t, lo, hi, C, 2.0, .5); y0, y1 = lo + .05, lo + .20; t.mark(_sbox(0, y0, W, y1), "#ffcf3d")
        for i in range(32): x = i * .25; t.mark(Polygon([(x, y0), (x + .125, y0), (x + .125 + .12, y1), (x + .12, y1)]), "ink")
        for x in (1.5, 5.5): inked(t, rrect(x - .16, hi - .22, .32, .13, .05), "#5d5878", .026); t.mark(stroke([(x - .05, hi - .22), (x - .03, lo + .04)], [.05, .02]), shadow(C, 1.2), .6)
    _deck("deck_road", C, 4, face).save()


def deck_rail():
    C = "#8f7a86"
    def face(t, lo, hi):
        t.mark(_sbox(0, hi - .17, W, hi), "#6d5362")
        for i in range(16): x = i * .5 + .25; inked(t, rrect(x - .125, hi - .165, .25, .15, .03), "#a56b47", .022, d=.03); t.mark(ring(x, hi - .09, .035, .012), shadow("#a56b47", 1.2), .9)
        t.mark(_sbox(0, lo, W, hi - .19), "#7d8ab0"); t.mark(_sbox(0, hi - .23, W, hi - .20), light("#7d8ab0", 1.4)); wavy(t, 0, 0, hi - .185, .026, amp=.004)
        for i in range(32): x = i * .25 + .125; t.mark(ell(x + .006, lo + .165, .026), shadow("#7d8ab0", 1.6)); t.mark(ell(x, lo + .172, .022), light("#7d8ab0", 1.2))
    _deck("deck_rail", C, 6, face).save()


def deck_water():
    """The waterway is an aquarium from the side. The council calls it a feature."""
    C = "#2f9ccb"
    def face(t, lo, hi):
        R = t.rnd; t.mark(_sbox(0, hi - .13, W, hi), light("water", 1.1)); t.rough(0, hi - .15, W, hi - .12, light("water", 1.8), .9, amp=.012)
        for x, y, rx, ry in ((1.1, lo + .12, .9, .07), (4.0, lo + .17, 1.2, .06), (6.7, lo + .10, .8, .08)): t.patch(x, y, rx, ry, "#247fb0", .6)
        for x, y, s, d, c in ((.9, lo + .26, 1, 1, "orange"), (2.5, lo + .17, .7, -1, "#ffd035"), (4.3, lo + .28, .8, 1, "#ff98c6"), (5.8, lo + .18, 1.1, -1, "coral"), (7.2, lo + .27, .65, 1, "#b9e64c")):
            f = ell(0, 0, .105 * s, .060 * s) | poly([(-.08 * s, 0), (-.18 * s, .06 * s), (-.155 * s, 0), (-.18 * s, -.06 * s)], .01); f = move(grow(f, d, 1), x, y); inked(t, f, c, .020, d=.02); t.mark(ell(x + .055 * s * d, y + .012, .015 * s + .004), "ink")
            for k in range(2): t.mark(ring(x + d * (.17 + k * .07) * s, y + .05 + k * .05, .018 + .006 * k, .009), "white", .9)
        for i in range(4): x = i * 2 + .1; inked(t, rrect(x - .05, lo - .03, .10, hi - lo + .04, .02), "steel", .024, d=.03)
    t = _deck("deck_water", C, 8, face)
    for x, y, s in ((1.35, .13, .10), (3.3, .09, .07), (6.2, .12, .09)): inked(t, drop(x, y, s * 1.3), "#8be0f7", .018, shade=False)
    t.save()


def deck_runway():
    C = "#c9cfe6"
    def face(t, lo, hi):
        _joints(t, lo, hi, C, 2.0, 1.0)
        for i in range(4): L = letters("MIND THE PLANE", i * 2, lo + .13, .17, "Overpass"); t.mark(L, "#7d85ad", .9)
        for i in range(8): x = i + .5 if i % 2 else i + .5; 
    t = _deck("deck_runway", C, 10, face)
    for i in range(8):
        x = i + .0 if i % 2 else i + .0; c = "#ffd75e" if i % 2 else "#7fd0ff"
        if i % 2: inked(t, rrect(x - .085, H - .215, .17, .10, .03), "iron", .022, d=.02); inked(t, ell(x, H - .24, .062, .070), c, .022, d=.02); t.mark(ell(x - .02, H - .22, .018, .022), "white")
    t.save()


def deck_pave():
    C = "#c7a98f"
    def face(t, lo, hi):
        t.mark(_sbox(0, hi - .13, W, hi), "#e6cdb4"); t.mark(_sbox(0, hi - .145, W, hi - .12), shadow("#e6cdb4", 1.3))
        for i in range(8): t.mark(_sbox(i + .5 - .012, hi - .13, i + .5 + .012, hi), shadow("#e6cdb4", 1.1), .8)
        for j in range(2):
            for i in range(20): x = i * .4 + (.2 if j else 0); t.mark(rrect(x + .012, lo + .03 + j * .155, .376, .135, .02), t.rnd.choice(["#c9906f", "#bf8364", "#d49b78", "#c78a69"]))
    _deck("deck_pave", "#8f5f4c", 12, face).save()


# ---- sign shapes ----------------------------------------------------------------------------------
def _sign(name, g, color, rim="white", w=.085, inner=None):
    a = Art(name, bg="sky", outer=.058, inner=.030); a.add(g, rim, shade=.05, line=False); f = puff(g, -w); a.add(f, color, shade=.055, line=False if inner is None else .03)
    if inner: q = puff(f, -.055); a.mark(q - puff(q, -.035), inner)
    b = f.bounds; s = puff(f, -.07); h = (b[3] - b[1]) / 2; a.mark(((s - move(s, .035, -.045)) & poly([(b[0], 0), (b[0] + h * .62, b[3]), (b[0], b[3])], 0)).buffer(-.004).buffer(.004), "white", .75); a.save()


def sg_round(): _sign("sg_round", ell(0, 0, .78), "sign_blue")
def sg_diamond(): _sign("sg_diamond", turn(rrect(-.64, -.64, 1.28, 1.28, .16), 45), "sign_yellow", "#ffe9a6", .05, "ink")
def sg_square(): _sign("sg_square", rrect(-.72, -.72, 1.44, 1.44, .22), "sign_green")
def sg_octagon(): _sign("sg_octagon", poly([(.80 * math.cos(math.radians(22.5 + 45 * i)), .80 * math.sin(math.radians(22.5 + 45 * i))) for i in range(8)], .07), "sign_red")


# ---- frames ---------------------------------------------------------------------------------------
def fr_bulbs():
    """Cinema frame. The edges repeat two lamps: one on, one resting."""
    for which in ("a", "b"):
        n = 96 * U; w = 19 * U; a = Art("fr_bulbs_" + which, bg="sky", outer=3.4 * U, inner=.018, wobble=0)
        with a.part("main"):
            g = rrect(0, 0, n, n, 9 * U); a.add(g, "#c23355", shade=False, line=False); a.mark(g - move(g, -2.2 * U, 2.6 * U), shadow("#c23355", 1)); a.mark(puff(g, -2.4 * U) - puff(g, -3.8 * U), light("#c23355", 1), .8); h = rrect(w, w, n - 2 * w, n - 2 * w, 3 * U); a.mark(puff(h, 2.2 * U), "ink"); a.cut(h)
            c = 9.6 * U; L = [(c + (n - 2 * c) * 0, 0)]; P = []
            m = [12 * U, 36 * U, 60 * U, 84 * U]
            for i, q in enumerate(m):
                P += [(q, c, i), (q, n - c, i)]
                if 0 < i < 3: P += [(c, q, i), (n - c, q, i)]
            for x, y, i in P:
                on = (i % 2 == 0) == (which == "a"); a.mark(ell(x, y, 5.6 * U), "ink"); a.mark(ell(x, y, 4.2 * U), "#fff1b0" if on else "#e0934a"); a.mark(ell(x - 1.3 * U, y + 1.3 * U, 1.3 * U), "white", .95 if on else .5)
                if on: a.mark(ring(x, y, 6.6 * U, 1.6 * U), "#ffd98a", .55)
        a.save(preview=which == "a")


def fr_airmail():
    n = 96 * U; a = Art("fr_airmail", bg="sky", outer=3.2 * U, inner=.016, wobble=0); P = 32 * U
    with a.part("main"):
        g = rrect(0, 0, n, n, 5 * U); a.add(g, "#fffaf0", shade=False, line=False); band = g - rrect(8.5 * U, 8.5 * U, n - 17 * U, n - 17 * U, 2 * U)
        for i in range(-4, 9):
            for k, c in ((0, "#ea3d47"), (.5, "#2a78d0")): x = (i + k) * P; a.mark(Polygon([(x + P * .02, 0), (x + P * .27, 0), (x + P * .27 - n, n), (x + P * .02 - n, n)]) & band, c)
        a.mark(g - move(g, -1.6 * U, 2 * U), "ink", .12)
    a.save()


def fr_tag():
    """Luggage tag that may grow both ways. What has to stay round and in the middle, the eyelet, is a picture of its own: tag_loop."""
    a = Art("fr_tag", bg="sky", outer=3.6 * U, inner=.018, wobble=.5); w, h = 120 * U, 130 * U; c = 24 * U
    with a.part("main"):
        g = poly([(0, 0), (w, 0), (w, h - c), (w - c, h), (c, h), (0, h - c)], [9 * U, 9 * U, 5 * U, 5 * U, 5 * U, 5 * U]); a.add(g, "#fff3da", shade=False, line=False); a.mark(g - move(g, -2.2 * U, 2.6 * U), shadow("#fff3da", 1)); a.mark(_sbox(-1, h - 46 * U, 9, h - 34 * U) & g, "coral"); a.mark(_sbox(-1, h - 46 * U, 9, h - 44.4 * U) & g, shadow("coral", 1)); a.mark(_sbox(-1, h - 46 * U, 9, h - 34 * U) & (g - move(g, -2.2 * U, 2.6 * U)), shadow("coral", 1))
        q = puff(g, -3.2 * U); a.mark(q - puff(q, -.8 * U), "#e8d3a8", .8)
    a.save()


def tag_loop():
    """A nail, a loop of string over it, and the eyelet both ends of the string go through. (0, 0) is the middle of the eyelet, the nail is 1.02 above it."""
    from effects import _rope, _arc
    a = Art("tag_loop", bg="sky", outer=.045, inner=.020, wobble=.4); N = 1.02
    with a.part("eye"): a.add(ell(0, 0, .172), "#eeb44c", shade=.030, line=False); a.mark(_arc(0, 0, .138, 130, 215, [.010, .026, .010]), "white", .9); a.add(ell(0, 0, .098), "ink", shade=False, line=False)
    with a.part("string", ink=.030): _rope(a, [(.030, .0), (.040, .16), (.092, .42), (.128, .70), (.105, .95), (0, 1.055), (-.105, .95), (-.128, .70), (-.092, .42), (-.040, .16), (-.030, .0)], .062)
    with a.part("nail"): a.add(ell(0, N, .082, .078), "steel", shade=.022, line=False); a.mark(ell(-.025, N + .026, .024, .018), "white", .95)
    a.save()


def seal():
    """What the council stamps on a paid ticket."""
    a = Art("seal", bg="#ffe9a6", wobble=.5); G = "#12855f"
    with a.part("main", plain=True): a.add(ell(0, 0, .56), "#ffe9a6", shade=False, line=False); a.mark(ring(0, 0, .515, .062), G); a.mark(turn(letters("+2%", .0, -.135, .385, "Lilita"), 13), G)
    a.save()


def _paddle(name, g, color, word, size):
    """What a crossing guard holds up. It sticks out of the lower edge of the window, so the handle is long."""
    a = Art(name, bg="sky", outer=.066, inner=.030, wobble=.7)
    with a.part("main"):
        a.add(rrect(-.115, -2.1, .23, 1.6, .05), "#c98350", shade=.05); a.mark(rrect(-.065, -2.0, .045, 1.4, .02), light("#c98350", 1.2), .9)
        a.add(g, "white", shade=.05, line=.030); f = puff(g, -.085); a.add(f, color, shade=.050, line=False); a.mark(letters(word, 0, -size * .355, size, "Overpass", spacing=.005), "white")
        s = puff(f, -.055); a.mark(((s - move(s, .030, -.038)) & poly([(-.9, .22), (-.28, .9), (-.9, .9)], 0)).buffer(-.004).buffer(.004), "white", .8)
    a.save()


def ctl_stop(): _paddle("ctl_stop", poly([(.82 * math.cos(math.radians(22.5 + 45 * i)), .82 * math.sin(math.radians(22.5 + 45 * i))) for i in range(8)], .07), "sign_red", "STOP", .465)
def ctl_go(): _paddle("ctl_go", ell(0, 0, .785), "sign_green", "GO", .72)


def fr_phone():
    """A telephone with a hole for the picture: 540 x 1170."""
    a = Art("fr_phone", bg="sky", outer=.055, inner=.024, wobble=.25); w, h = 1.50, 1.50 * 1170 / 540; b = .105
    with a.part("main"):
        a.add(rrect(w + b - .02, h * .62, .05, .34, .02), "iron", shade=False, line=False)
        g = rrect(-b, -b, w + 2 * b, h + 2 * b, .27); a.add(g, "#4b4470", shade=.05, line=False); q = puff(g, -.03); a.mark((q - move(q, .022, -.028)) & _sbox(-1, h * .5, 5, 9), light("#4b4470", 1.6), .9); s = rrect(0, 0, w, h, .17); a.mark(puff(s, .030), "ink"); a.cut(s)
    with a.part("notch", plain=True): a.add(rrect(w / 2 - .20, h - .135, .40, .085, .042), "ink", shade=False, line=False)
    a.anchor("screen", w / 2, h / 2); a.save()


# ---- wood, cloth, chain ---------------------------------------------------------------------------
def plank():
    """A shelf, seen a little from above."""
    t = Tile("plank", 4, .40, None, 5); C = "#c08350"; t.mark(_sbox(0, .24, 4, .36), light(C, .9)); t.mark(_sbox(0, .06, 4, .24), C)
    for x, y, l in ((.2, .31, 1.0), (1.5, .28, .8), (2.7, .32, 1.0)): t.mark(stroke([(x, y), (x + l * .5, y + .012), (x + l, y)], [.004, .012, .004]), shadow(C, .6), .7)
    for x, y, l in ((.1, .17, 1.3), (1.7, .13, .9), (2.8, .18, 1.0)): t.mark(stroke([(x, y), (x + l * .5, y - .02), (x + l, y)], [.004, .016, .004]), shadow(C, 1.1), .8)
    for x in (.9, 2.9): t.mark(ring(x, .155, .030, .014), shadow(C, 1.2), .8)
    t.mark(_sbox(0, .05, 4, .10), shadow(C, 1), .7); wavy(t, 0, 0, .245, .022, amp=.004); wavy(t, 0, 0, .362, .050, amp=.005); wavy(t, 0, 0, .048, .070, amp=.007, phase=1.); t.save()


def chain():
    t = Column("chain", .20, .40, None, 1)
    for y, flat in ((.1, False), (.3, True)):
        if flat: t.mark(rrect(.10 - .050, y - .145, .10, .29, .045), "ink"); t.mark(rrect(.10 - .018, y - .115, .036, .23, .018), "steel")
        else: g = rrect(.10 - .085, y - .14, .17, .28, .085); t.mark(g, "ink"); q = puff(g, -.028); t.mark(q, "steel"); t.mark(puff(g, -.062), "ink"); t.mark(_sbox(0, y - .2, .075, y + .2) & (q - puff(g, -.062)), "chrome")
    t.save()


def snowbank():
    t = Tile("snowbank", 8, .62, None, 8); n = 24; R = t.rnd; h = [R.uniform(.20, .46) for _ in range(n)]; h = [max(.16, h[i] * (.6 + .5 * math.sin(i * 1.1))) for i in range(n)]
    from inkkit import _spline
    P = _spline([(i * 8 / n, h[i % n]) for i in range(-2, n + 3)], False, 8); g = Polygon([(-.8, -.1)] + [tuple(p) for p in P] + [(8.8, -.1)]); t.ops.append((_fix(g.buffer(.05)), "ink", 1.)); t.ops.append((_fix(g), "white", 1.)); t.ops.append((_fix(g - move(g, -.05, .075)), "#c3d3f2", 1.))
    t.ops = [(_fix(q & _sbox(0, -1, 8, 2)), c, a) for q, c, a in t.ops]; t.save()


# ---- stamps ---------------------------------------------------------------------------------------
def _stamp(name, color, draw_it):
    a = Art(name, bg="cream", outer=.040, inner=.026, wobble=.5); w, h = 1.30, 1.50; g = _sbox(0, 0, w, h); n, m = 8, 9
    for i in range(n): g = g - ell((i + .5) * w / n, 0, .048) - ell((i + .5) * w / n, h, .048)
    for i in range(m): g = g - ell(0, (i + .5) * h / m, .048) - ell(w, (i + .5) * h / m, .048)
    a.add(g, "#fffdf6", shade=False, line=False); f = rrect(.13, .13, w - .26, h - .26, .03); a.add(f, color, shade=False, line=.018); a.mark(poly([(.13, .13), (w - .13, .13), (w - .13, .62), (.13, .46)], 0) & f, shadow(color, .5)); draw_it(a, w / 2, h / 2 - .02)
    a.mark(letters("SNAIL MAIL", w / 2, h - .275, .125, "Lilita"), "white"); a.save()


def _swirl(a, x, y, r, color, w=.3):
    P = [(x + r * (1 - i / 40) ** .9 * math.cos(math.radians(200 - i * 20)), y + r * (1 - i / 40) ** .9 * math.sin(math.radians(200 - i * 20))) for i in range(39)]; a.mark(stroke(P, [r * w * (1 - .6 * i / 39) for i in range(39)], smooth=False), color, clip=False)


def st_mac():
    def d(a, x, y):
        a.add(rrect(x - .36, y - .20, .72, .50, .05), "#d9deea", shade=.03); a.add(rrect(x - .315, y - .155, .63, .41, .025), "#7db8ff", shade=False, line=.018); a.mark(rrect(x - .06, y + .22, .12, .05, .015), "ink"); _swirl(a, x, y + .04, .125, "white", .34)
        a.add(poly([(x - .47, y - .30), (x + .47, y - .30), (x + .40, y - .195), (x - .40, y - .195)], .02), "#eef1f8", shade=.03); a.mark(rrect(x - .10, y - .285, .20, .03, .01), "#aab0c6")
    _stamp("st_mac", "coral", d)


def st_win():
    """An actual window, with curtains. It opens outwards."""
    def d(a, x, y):
        a.add(rrect(x - .10, y - .30, .20, .16, .0), "#8b93b4", shade=.02); a.add(rrect(x - .23, y - .35, .46, .075, .03), "#d9deea", shade=.02); a.add(rrect(x - .42, y - .17, .84, .56, .05), "#4a4e6b", shade=.03); f = a.add(rrect(x - .365, y - .115, .73, .45, .02), "#9fe0ff", shade=False, line=.018)
        a.mark(ell(x + .16, y + .20, .07), "#ffd035"); a.mark(blob([(x - .40, y - .12), (x - .15, y + .03), (x + .10, y - .04), (x + .40, y + .02), (x + .40, y - .2), (x - .40, y - .2)]) & f, "#8bd05c")
        for g in (rrect(x - .022, y - .115, .044, .45, 0), rrect(x - .365, y + .085, .73, .044, 0)): a.mark(g, "#fffdf6")
        for s in (-1, 1): c = poly([(x + s * .365, y + .335), (x + s * .13, y + .335), (x + s * .20, y + .10), (x + s * .30, y - .115), (x + s * .365, y - .115)], .02); a.add(c, "#f2548f", shade=.03, line=.018)
    _stamp("st_win", "#19a7b8", d)


def st_linux():
    def d(a, x, y): pass                                                    # a penguin moves in later, see art/web_scene.py
    _stamp("st_linux", "sign_yellow", d)


def st_android():
    def d(a, x, y):
        for s in (-1, 1): a.add(stroke([(x + s * .12, y + .30), (x + s * .20, y + .43)], .05), "#62c850", shade=False)
        a.add(rrect(x - .25, y - .40, .50, .74, .10), "#4a4e6b", shade=.03); a.add(rrect(x - .195, y - .30, .39, .55, .04), "#62c850", shade=.03, line=.018)
        for s in (-1, 1): a.mark(ell(x + s * .085, y + .09, .034), "white")
        a.mark(stroke([(x - .08, y - .06), (x, y - .10), (x + .08, y - .06)], .032), "white"); a.mark(rrect(x - .05, y - .365, .10, .03, .012), "#aab0c6")
    _stamp("st_android", "indigo", d)


def st_ios():
    def d(a, x, y):
        a.add(rrect(x - .26, y - .42, .52, .84, .12), "#d9deea", shade=.03); a.add(rrect(x - .205, y - .365, .41, .73, .075), "#ffb0d0", shade=False, line=.018); a.mark(rrect(x - .075, y + .285, .15, .05, .025), "ink"); a.mark(poly([(x - .3, y - .4), (x + .3, y - .4), (x + .3, y - .02), (x - .3, y - .16)], 0) & rrect(x - .195, y - .355, .39, .71, .07), "#ff86b8"); _swirl(a, x, y + .04, .125, "white", .34); a.mark(rrect(x - .07, y - .335, .14, .022, .01), "white")
    _stamp("st_ios", "sign_blue", d)


def st_web():
    def d(a, x, y):
        a.add(rrect(x - .43, y - .32, .86, .68, .06), "white", shade=.03); a.add(rrect(x - .43, y + .19, .86, .17, (.0, .0, .06, .06)), "#c8adff", shade=False, line=.018)
        for i, c in enumerate(("red", "gold", "green")): a.mark(ell(x - .355 + i * .075, y + .275, .026), c)
        a.mark(rrect(x - .12, y + .24, .48, .07, .03), "white"); g = ell(x, y - .065, .19); a.add(g, "#74ccff", shade=.03, line=.018); a.mark(blob([(x - .16, y - .02), (x - .05, y + .06), (x + .02, y - .03), (x - .06, y - .12)]) | blob([(x + .05, y - .16), (x + .15, y - .10), (x + .16, y + .02), (x + .06, y - .02)]), "green")
    _stamp("st_web", "sign_green", d)


def postmark():
    a = Art("postmark", bg="cream", wobble=.5)
    with a.part("main", plain=True):
        for r, w in ((.62, .035), (.42, .022)): a.add(ring(0, 0, r, w), "#3b4a9c", shade=False, line=False)
        for word, up in (("SNAIL MAIL", True), ("SOON ENOUGH", False)):
            n = len(word); span = 128 if up else 150
            for i, ch in enumerate(word):
                if ch == " ": continue
                t = (i - (n - 1) / 2) * span / n; L = letters(ch, 0, 0, .155, "Overpass"); b = L.bounds; L = move(L, 0, -(b[1] + b[3]) / 2)
                a.mark(turn(move(L, 0, .52), -t), "#3b4a9c", clip=False) if up else a.mark(turn(move(L, 0, -.52), t), "#3b4a9c", clip=False)
        a.mark(letters("LATER", 0, -.065, .20, "Lilita"), "#3b4a9c", clip=False)
        for j in range(4): a.mark(stroke([(.68 + i * .14, .26 - j * .17 + (.045 if i % 2 else -.045)) for i in range(9)], .034), "#3b4a9c", clip=False)
    a.save()


# ---- space ----------------------------------------------------------------------------------------
def planet_ring():
    a = Art("planet_ring", bg="space"); C = "coral"
    with a.part("main", plain=True):
        T = lambda g: turn(g, -16); r = T(ell(0, 0, 1.75, .42) - ell(0, 0, 1.22, .24)); back = r & T(_sbox(-3, 0, 3, 2)); front = r & T(_sbox(-3, -2, 3, 0))
        a.add(back, "#f9c98a", shade=False, line=False); g = ell(0, 0, 1.0); a.add(g, C, shade=.20, line=False); 
        for y, h, c, al in ((.45, .16, light(C, 1), .8), (.05, .20, shadow(C, .5), .55), (-.40, .12, light(C, .7), .7)): a.mark(T(_sbox(-2, y, 2, y + h)) & g, c, al)
        a.mark(g - move(g, -.16, .20), shadow(C, 1.2), .9); a.mark(front, "#ffdca3", clip=False); a.mark(front - move(front, 0, -.05), "white", .5, clip=False)
    a.save()


def planet_mint():
    a = Art("planet_mint", bg="space"); C = "#5fd0c0"
    with a.part("main", plain=True):
        g = ell(0, 0, .80); a.add(g, C, shade=.16, line=False)
        for x, y, r in ((-.30, .30, .17), (.25, .05, .24), (-.15, -.35, .13), (.35, .48, .08), (-.52, -.08, .08)): a.mark(ell(x, y, r, r * .92), shadow(C, .8), .85); a.mark(ell(x + .02, y - .03, r * .85, r * .76), shadow(C, .4), .9)
        a.mark(g - move(g, -.14, .17), shadow(C, 1.3), .8); a.mark(pie(0, 0, .70, 110, 160) - ell(.04, -.02, .64), "white", .7)
    a.save()


def planet_lilac():
    a = Art("planet_lilac", bg="space"); C = "#b79bff"
    with a.part("main", plain=True):
        g = ell(0, 0, .55); a.add(g, C, shade=.12, line=False)
        for y, h in ((.20, .09), (-.08, .13), (-.36, .08)): a.mark(_sbox(-1, y, 1, y + h) & g, light(C, 1), .7)
        a.mark(g - move(g, -.10, .12), shadow(C, 1.3), .8)
    a.save()


def comet():
    a = Art("comet", bg="space")
    with a.part("main", plain=True):
        a.add(poly([(0, .16), (-2.3, .62), (-1.5, .30), (-2.9, .20), (-1.6, .04), (-2.2, -.16), (0, -.16)], .03), "#8f7bff", shade=False, line=False); a.mark(poly([(0, .11), (-1.5, .40), (-1.0, .16), (-1.8, .10), (-.9, 0), (0, -.10)], .03), "#d9d0ff"); a.add(star(.02, 0, 5, .36, .19, 10, .05), "#fff0b8", shade=.05, line=False)
    a.save()


def _stars(name, n, seed, big):
    t = Tile(name, 4, 4, None, seed); R = t.rnd
    for _ in range(n): x, y, s = R.uniform(0, 4), R.uniform(.05, 3.95), R.uniform(.008, .020); t.mark(ell(x, y, s), R.choice(["white", "#ffe9b8", "#bfe6ff", "#ffd9f2"]), R.uniform(.45, 1))
    for _ in range(big): x, y, s = R.uniform(0, 4), R.uniform(.15, 3.85), R.uniform(.05, .10); t.mark(star(x, y, 4, s, s * .24, r=.004), R.choice(["white", "#fff2cf", "#d3f0ff"]))
    t.save()


def stars_a(): _stars("stars_a", 70, 3, 5)
def stars_b(): _stars("stars_b", 26, 8, 9)


def shell_world():
    """Otto's shell as a place of its own: big enough to have a horizon, and that is all one sees of it. One unit here is one unit of the page. The ground is .6 below the edge of the scene."""
    a = Art("shell_world", bg="space", outer=.062, inner=.034, wobble=1.1); C, B = "shell", "#ffbe85"; R, H = 8.6, 2.45; cy = H - R; R_ = __import__("random").Random(11)
    P = lambda t, d: ((R - d) * math.sin(math.radians(t)), cy + (R - d) * math.cos(math.radians(t)))                      # t: degrees to the right of the top; d: how far down from the horizon
    def band(d0, d1, a0=-60, a1=60, n=90): T = [a0 + (a1 - a0) * i / n for i in range(n + 1)]; return Polygon([P(t, d0(t)) for t in T] + [P(t, d1(t)) for t in T[::-1]])
    wide = lambda t: 1.34 + .0150 * t + .016 * math.sin(t * .23)                                                          # a shell grows: this whorl is narrow where it is old and wide where it is young
    inner = lambda t, k: wide(t) + k * (1.02 + .010 * t)                                                                  # the whorl before it
    g = ell(0, cy, R) & _sbox(-9, -.15, 9, 9); a.add(g, C, shade=False, line=False)
    a.mark(band(lambda t: wide(t) * .30, lambda t: wide(t) * .64), B); a.mark(band(lambda t: wide(t) * .385, lambda t: wide(t) * .50), light(B, .9))
    a.mark(band(wide, lambda t: 9), shadow(C, .35)); a.mark(band(lambda t: inner(t, .34), lambda t: inner(t, .72)), B); a.mark(band(lambda t: inner(t, .44), lambda t: inner(t, .57)), light(B, .9)); a.mark(band(wide, lambda t: wide(t) + .13), shadow(C, 1.2), .75)
    for i, t in enumerate(range(-39, 46, 5)):                                                                             # growth lines: one for every winter
        u = t + R_.uniform(-1.3, 1.3); w = wide(u); d0, d1 = w * R_.uniform(.12, .20), w * R_.uniform(.80, .92); a.mark(stroke([P(u - 1.1 * (1 - (2 * k / 6 - 1) ** 2), d0 + (d1 - d0) * k / 6) for k in range(7)], [.010, .034, .042, .040, .034, .024, .008]), shadow(C, .8), .5)
    for t, d, r in ((-24.5, .50, .23), (-14.5, .25, .13), (-8.5, .86, .30), (1.8, .30, .17), (9.6, .98, .22), (17.0, .46, .33), (27.5, 1.22, .26), (31.0, .42, .16), (-31, .62, .12)):      # craters, flat because they are seen from the side, without ink because they are far away
        x, y = P(t, d); k = .34 + .20 * min(1, d); dent = turn(ell(x, y, r, r * k), -t, (x, y)); a.mark(move(puff(dent, .030), .022, -.034), light(C, 1.3), .9); a.mark(dent, shadow(C, .75)); a.mark(dent - move(dent, r * .16, -r * .20), shadow(C, 1.45))
    T = [t for t in range(-46, 48, 3) if P(t, wide(t))[1] > -.22]; a.line([P(t, wide(t)) for t in T], .072, "ink", taper=False)      # the seam between two whorls
    sh = g - move(ell(0, cy, R), -.30, .09); a.mark(sh & _sbox(0, -1, 9, 9), shadow(C, 1.1), .6); a.mark(band(lambda t: .105, lambda t: .105 + .085 * math.sin(math.pi * (t + 32) / 24), -32, -8, 30), light(C, 2.2), .95); a.mark(puff(Point(*P(-6.4, .140)), .040), light(C, 2.2), .95)
    a.save(preview=False)


class Both(Tile):
    """A patch that repeats in both directions."""
    def image(self, k=PPU):
        base = self.ops; self.ops = []
        for g, c, a in base:
            _, y0, _, y1 = g.bounds
            for dy in (-self.h, 0, self.h):
                if y1 + dy >= -.05 and y0 + dy <= self.h + .05: self.ops.append((move(g, 0, dy), c, a))
        im = Tile.image(self, k); self.ops = base; return im


# ---- around the button, and painted on the pavement -----------------------------------------------
def btn_foot():
    """What the big button stands on: a block of concrete that has been there for a while."""
    a = Art("btn_foot", bg="paving", outer=.058, inner=.028); C = "#c9c1d6"
    a.mark(ell(.05, -.02, 1.20, .16), "ink", .16, clip=False)
    for x, d in ((-1.02, -1), (-.90, -.4), (.98, 1), (.84, .3), (1.08, 1.5)): a.add(poly([(x - .045, .0), (x + .06 * d, .30 + .05 * abs(d)), (x + .05, .0)], .015), "grass_dark", shade=False, line=.02)
    g = a.add(poly([(-.94, 0), (.94, 0), (.80, .34), (.70, .44), (-.70, .44), (-.80, .34)], .06), C, shade=.07); a.mark(poly([(-.79, .335), (.79, .335), (.70, .44), (-.70, .44)], .03) & g, light(C, 1.3)); a.mark(stroke([(-.79, .33), (.79, .33)], .018), shadow(C, 1), .8)
    a.line([(-.52, .33), (-.46, .22), (-.55, .13), (-.50, .05)], .020, shadow(C, 2)); a.line([(.55, .02), (.62, .12), (.58, .20)], .018, shadow(C, 2))
    a.add(ell(0, .405, .50, .115), "slate", shade=.03); a.mark(ell(0, .42, .42, .08), "steel"); a.mark(ell(.02, .41, .40, .07), "slate")
    for x in (-.415, .415): a.add(ell(x, .40, .045, .035), "steel", shade=False, line=.016)
    for x, h in ((-.72, .20), (-.64, .13), (.70, .16)): a.add(poly([(x - .035, -.01), (x + .02, h), (x + .04, -.01)], .012), "grass", shade=False, line=.018)
    for q in range(5): a.mark(ell(-.80 + .052 * math.cos(TAU * q / 5 + .3), .24 + .052 * math.sin(TAU * q / 5 + .3), .036), "white", clip=False)
    a.mark(ell(-.80, .24, .030), "gold", clip=False); a.save()


def paint_scroll():
    """Road paint: a word and an arrow, seen from where you stand, with the wear of a busy crossing."""
    a = Art("paint_scroll", bg="paving", wobble=.6); R = __import__("random").Random(6)
    word = letters("SCROLL", 0, .98, .74, "Overpass", spacing=.02); arrow = poly([(-.13, .86), (.13, .86), (.13, .50), (.42, .50), (0, .04), (-.42, .50), (-.13, .50)], .02); g = unary_union([word, arrow])
    b = g.bounds
    for _ in range(26): x, y = R.uniform(b[0], b[2]), R.uniform(b[1], b[3]); g = g - turn(blob([(x - R.uniform(.02, .07), y), (x, y + .012), (x + R.uniform(.02, .07), y + .004), (x, y - .012)]), R.uniform(-25, 25), (x, y))
    g = shapely.transform(g, lambda c: np.stack([c[:, 0] * (1.10 - .16 * c[:, 1]), c[:, 1] * .78], 1))
    with a.part("main", plain=True): a.add(move(g, .010, -.018), "ink", shade=False, line=False); a.add(g, "white", shade=False, line=False)
    a.save()


# ---- under the pavement ---------------------------------------------------------------------------
def earth():
    """What is under the far pavement. Repeats in both directions, so nothing in it lies in layers."""
    C = "#6e4636"; t = Both("earth", 8, 4, None, 14); R = t.rnd; t.mark(_sbox(-1, -1, 9, 5), C)
    for _ in range(15): t.patch(R.uniform(0, 8), R.uniform(0, 4), R.uniform(.3, 1.1), R.uniform(.12, .34), R.choice([shadow(C, .55), light(C, .35), "#75493a"]), .75)
    for _ in range(46): x, y = R.uniform(0, 8), R.uniform(0, 4); t.mark(ell(x, y, R.uniform(.012, .034), R.uniform(.010, .022)), R.choice([shadow(C, 1.6), light(C, 1.1)]), .8)
    for x, y, w, h, c in ((.7, 3.2, .30, .20, "#8d7f94"), (1.25, 3.05, .16, .12, "#a39bb0"), (4.6, .75, .34, .22, "#93869c"), (6.9, 2.5, .24, .18, "#8d7f94"), (3.1, 1.95, .18, .12, "#a39bb0"), (7.35, 2.33, .13, .10, "#a39bb0"), (2.2, .45, .22, .15, "#85768e")):
        inked(t, blob([(x + w * math.cos(TAU * i / 8) * R.uniform(.88, 1.08), y + h * math.sin(TAU * i / 8) * R.uniform(.86, 1.08)) for i in range(8)]), c, .030, d=.035)
    x, y = 5.6, 3.15; inked(t, ell(x, y, .24, .23), "#d9b48c", .028, d=.035)                          # somebody from long ago, also late
    P = [(x + .19 * (1 - i / 40) ** .9 * math.cos(math.radians(-30 - i * 22)), y + .18 * (1 - i / 40) ** .9 * math.sin(math.radians(-30 - i * 22))) for i in range(38)]; t.mark(stroke(P, [.034 * (1 - .6 * i / 38) for i in range(38)], smooth=False), shadow("#d9b48c", 2))
    x, y = 2.35, 2.75; B = unary_union([turn(rrect(x - .22, y - .04, .44, .08, .03), 24, (x, y)), *[ell(x + sx * .20 + dx, y + sx * .09 + dy, .065) for sx in (-1, 1) for dx, dy in ((sx * .015, .045), (sx * .035, -.035))]]); inked(t, B, "#f3e6cf", .026, d=.025)
    for x, y, d in ((3.9, 2.9, 1), (6.2, 1.25, -1)): t.mark(stroke([(x - .20 * d, y - .02), (x - .08 * d, y + .07), (x + .04 * d, y - .03), (x + .18 * d, y + .05)], .105), "ink"); t.mark(stroke([(x - .20 * d, y - .02), (x - .08 * d, y + .07), (x + .04 * d, y - .03), (x + .18 * d, y + .05)], .058), "#ff9a92")
    t.save()


def burrow():
    """The canteen of the mole crew. Seven wide; the moles themselves are put in by the page."""
    a = Art("burrow", bg="cocoa", outer=.075, inner=.032, wobble=1.); g = blob([(-3.3, .25), (-3.45, .95), (-2.95, 1.62), (-1.9, 1.92), (-.6, 1.86), (.7, 2.02), (2.1, 1.90), (3.05, 1.60), (3.5, .90), (3.28, .22), (2.0, .02), (.2, .0), (-1.8, .02)]); a.add(g, "#3a2140", shade=False, line=False)
    a.mark(g - move(g, .03, -.13), "#251330"); fl = blob([(-3.6, .34), (-1.6, .44), (.4, .38), (2.2, .45), (3.7, .34), (3.7, -.3), (-3.7, -.3)]) & g; a.mark(fl, "#8a5a43"); a.mark(fl - move(fl, 0, -.05), light("#8a5a43", 1), .9)
    for x, y, r in ((-2.4, .18, .05), (-.9, .14, .035), (1.2, .17, .045), (2.6, .20, .05)): a.mark(ell(x, y, r * 1.6, r), shadow("#8a5a43", 1.4))
    for x in (-2.35, 2.55):                                                              # props, so that the pavement stays up
        a.add(rrect(x - .10, .28, .20, 1.50, .03), "#a56b47", shade=.04); a.add(rrect(x - .38, 1.60, .76, .17, .04), "#b87a52", shade=.04); a.mark(stroke([(x - .03, .4), (x - .01, 1.5)], .014), shadow("#a56b47", 1.4))
    a.line([(.15, 1.98), (.15, 1.62)], .03); a.add(poly([(-.13, 1.64), (.43, 1.64), (.30, 1.78), (0, 1.78)], .03), "pine", shade=.03); a.add(ell(.15, 1.59, .105, .10), "#fff3b8", shade=False); a.glow(.15, 1.30, 1.9, "#ffd98a", .9)
    a.add(rrect(-1.45, .34, 1.05, .10, .03), "#c08350", shade=.03); [a.add(rrect(x, .10, .09, .26, .02), "#a56b47", shade=False) for x in (-1.36, -.58)]      # a bench
    a.add(rrect(1.25, .30, .56, .42, .05), "#c08350", shade=.05); a.mark(stroke([(1.29, .51), (1.77, .51)], .02), "ink", .6); a.mark(letters("CONES", 1.53, .35, .15, "Overpass"), "cream")
    a.save()


# ---- for the daisy that visitors may pluck -------------------------------------------------------
def flowerpot():
    """A clay pot in two parts, so that a flower can stand between them. (0, 0) is the middle of the soil."""
    a = Art("flowerpot", bg="paving", outer=.058, inner=.030); C = "#e0784a"
    with a.part("back", z=0): a.add(ell(0, .0, .56, .125), shadow(C, 1), shade=False); a.mark(ell(0, -.02, .47, .085), "#5a3a35"); a.mark(ell(-.05, -.05, .36, .05), "#6e4a40")
    with a.part("front", z=2):
        lip = ell(0, -.0, .56, .125); body = poly([(-.47, -.20), (.47, -.20), (.36, -.86), (-.36, -.86)], [.02, .02, .07, .07]); a.add(body, C, shade=.07); a.mark(poly([(-.40, -.30), (-.31, -.30), (-.25, -.76), (-.31, -.76)], .03), light(C, 1.4), .9)
        rim = poly([(-.56, -.01), (.56, -.01), (.53, -.27), (-.53, -.27)], .04) - ell(0, .0, .50, .095); rim = rim | (lip - ell(0, .012, .50, .098)) & _sbox(-1, -1, 1, 0); a.add(rim, C, shade=.045); a.mark(stroke([(-.47, -.105), (-.38, -.135), (-.20, -.155)], .03), light(C, 1.6), .9)
        a.add(turn(rrect(-.17, -.66, .34, .22, .03), -5), "#fff6e6", shade=False, line=.018); a.mark(turn(letters("FREE", 0, -.605, .125, "Overpass"), -5), "#8a4a1c")
    a.save()


ALL = [pier_spring, pier_plain, pier_autumn, pier_winter, pier_space, slime, slime_flat, slime_bend, deck_bike, deck_road, deck_rail, deck_water, deck_runway, deck_pave, sg_round, sg_diamond, sg_square, sg_octagon, fr_bulbs, fr_airmail, fr_tag, tag_loop, seal, ctl_stop, ctl_go, fr_phone,
       plank, chain, snowbank, st_mac, st_win, st_linux, st_android, st_ios, st_web, postmark, planet_ring, planet_mint, planet_lilac, comet, stars_a, stars_b, shell_world, btn_foot, paint_scroll, earth, burrow, flowerpot]
if __name__ == "__main__": draw(*ALL)
