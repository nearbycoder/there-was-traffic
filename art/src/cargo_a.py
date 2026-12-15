"""Cargo, first half: what falls out of bikes, cars and trains. Thirteen small treasures, one joke each."""
import os, random, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *
from inkkit import _spline

DARK = "#33225c"            # holes and deep slots: dark, but never as dark as the ink


class Desk:
    """Draw an item upright, get it tilted: every shape goes through the same bend, size, turn and nudge on its way to the art.
    Shadows are worked out afterwards, so the light still comes from the upper left."""

    def __init__(self, a, deg=0, dx=0, dy=0, size=1., bend=None): self.a, self.deg, self.dx, self.dy, self.size, self.bend = a, deg, dx, dy, size, bend

    def put(self, g):
        if self.bend: g = shapely.make_valid(shapely.transform(g.segmentize(.025), lambda P: np.stack(self.bend(P[:, 0], P[:, 1]), 1)))
        return move(turn(grow(g, self.size), self.deg), self.dx, self.dy)

    def add(self, g, color, **k): self.a.add(self.put(g), color, **k); return g
    def cut(self, g): self.a.cut(self.put(g))

    def mark(self, g, color, alpha=1., on=None):
        """Flat decal, cut to the shape `on`."""
        g = g if on is None else g & on
        if not g.is_empty: self.a.mark(self.put(g), color, alpha)
        return g

    def paint(self, g, color, on, d=.06):
        """A decal that lies on `on`, with the cel shadow of that shape (d deep) running on across it."""
        g = self.mark(g, color, on=on)
        if not g.is_empty: G, B = self.put(g), self.put(on); self.a.mark(G & (B - move(B, -d * .75, d)), shadow(color))
        return g

    def ink(self, g, w=None, color="ink"):
        """Draw a shape's edge again after painting on it."""
        self.a._p().ops.append(("edge", self.put(g), color, self.a.inner if w is None else w))

    def line(self, pts, w=.026, color="ink"): self.a._p().ops.append(("fill", self.put(stroke(pts, [w * .4, w, w, w * .4])), color, 1.))

    def glint(self, pts, w=.06, dot=None, r=.02, alpha=1.):
        """The white highlight at the upper left: a fat little stroke, and usually a dot after it."""
        self.mark(swell(pts, w), "white", alpha)
        if dot: self.mark(ell(*dot, r), "white", alpha)

    def printed(self, thing, lines, color="red"):
        """Lines printed on the white of the sticker itself: a ding, a toot. Call it first; `thing` is what they must keep clear of."""
        u = unary_union([self.put(g) for g in lines]); self.a._p().ops += [("fill", puff(puff(u, .105), -.050) - puff(self.put(thing), .085), "white", 1.), ("fill", u, color, 1.)]


def swell(pts, w, ends=.5):
    """A brush stroke: fattest in the middle, narrower at both ends."""
    return stroke(pts, [w * (ends + (1 - ends) * math.sin(math.pi * i / 10)) for i in range(11)], n=16)


def ray(c, deg, r0, r1, w=.036, w2=.050): x, y = math.cos(math.radians(deg)), math.sin(math.radians(deg)); return stroke([(c[0] + x * r0, c[1] + y * r0), (c[0] + x * r1, c[1] + y * r1)], w, w2)


# ---- bikeway --------------------------------------------------------------------------------------
def bike_bell():
    a = Art("bike_bell", bg="bike", sticker=True); d = Desk(a, -12, -.032, -.022, .89); C = "#ffcb3f"
    dome = blob([(-.335, -.12), (-.305, -.02), (-.285, .10), (-.21, .235), (-.08, .305), (.08, .305), (.21, .235), (.285, .10), (.305, -.02), (.335, -.12), (.2, -.135), (-.2, -.135)])
    d.printed(dome, [ray((0, -.03), g, r, r + .075) for g, r in ((24, .428), (46, .440), (68, .445))])                  # ding
    d.add(rrect(-.130, -.43, .26, .25, .115), "steel", shade=.035); d.add(ell(0, -.310, .056), DARK, shade=False)    # the clamp, and the hole where a bike was
    d.add(stroke([(-.10, -.185), (-.31, -.222)], .080), "steel", shade=.015)                                         # thumb lever
    d.add(ell(-.355, -.225, .100, .074, -8), "red", shade=.03); d.mark(ell(-.377, -.202, .038, .016, -8), "white", .9)
    d.add(poly([(-.235, -.11), (.235, -.11), (.185, -.225), (-.185, -.225)], .03), "iron", shade=.03)
    d.add(ell(0, .325, .068, .058), "chrome", shade=.018)
    d.add(dome, C, shade=.080, line=False); d.mark(rrect(-1, -.2, 2, .118, 0), shadow(C), on=dome); d.mark(rrect(-1, -.090, 2, .016, 0), shadow(C, 1.7), on=dome); d.ink(dome)
    d.glint([(-.225, .05), (-.195, .145), (-.115, .225)], .066, (-.045, .250), .022)
    a.save()


def newspaper():
    a = Art("newspaper", bg="bike", sticker=True)
    d = Desk(a, 8, -.01, .015, .93, lambda x, y: (x + .024 * np.sin(y * 5 + .6), y + .028 * np.sin(x * 6.5 + .9)))
    back = d.add(rrect(-.245, -.435, .62, .77, .03), "paper", shade=.028); e = rrect(-.245, -.404, .588, .80, .03)   # the pages nobody reads
    d.mark(puff(e, .006) - puff(e, -.006), shadow("paper", 1.7), on=puff(back, -.021))
    ear = poly([(.165, -.4), (.35, -.4), (.35, -.20)], 0); page = d.add(rrect(-.330, -.365, .640, .755, .025) - ear, "white", shade=False, line=False)
    G = d.put(page); a.mark(G - move(G, -.026, .035), shadow("white", .9))
    d.mark(rrect(-.272, .320, .53, .032, .008), "ink"); d.mark(rrect(-.272, .295, .53, .010, 0), "ink")
    d.mark(letters("ROAD", -.004, .112, .226), "ink"); d.mark(letters("STILL THERE", -.004, .004, .1025), "ink")
    pic = rrect(-.270, -.305, .53, .275, .015); c = -.005
    d.mark(pic, "sky"); d.mark(ell(c - .15, -.23, .23, .135) | ell(c + .18, -.23, .25, .105), "green", on=pic); d.mark(rrect(-.3, -.34, .6, .10, 0), "leaf", on=pic)
    d.mark(poly([(c - .175, -.315), (c + .175, -.315), (c + .025, -.145), (c - .025, -.145)], 0), "slate", on=pic)
    for y0, y1, w in ((-.300, -.252, .029), (-.230, -.198, .018), (-.182, -.162, .011)): d.mark(poly([(c - w, y0), (c + w, y0), (c + w * .7, y1), (c - w * .7, y1)], 0), "butter", on=pic)
    d.mark(ell(.180, -.087, .036), "taxi", on=pic); d.ink(pic, .018)
    d.ink(page); d.add(poly([(.165, -.365), (.308, -.212), (.175, -.205)], [.01, .01, .03]), shadow("white", .8), shade=.02)     # dog-ear
    a.save()


def lunchbox():
    a = Art("lunchbox", bg="bike", sticker=True); R = "red"; d = Desk(a, 0, .005, -.025)
    t, h = 22, (-.375, -.07); L = lambda g: turn(g, t, h); pt = lambda x, y: L(Point(x, y)).coords[0]
    d.add(poly([(-.35, -.10), (.345, -.10), pt(.33, .0), pt(-.34, .0)], .01), "#3a2a5c", shade=False)                # mostly air in there
    d.add(L(stroke([(-.125, .09), (-.11, .225), (.11, .225), (.125, .09)], .075, n=24)), "cream", shade=.015)
    S = lambda g: move(turn(g, 14), .085, .016)                                                                      # one olive, on a stick, as if it were a party
    d.add(S(rrect(-.250, -.020, .455, .040, .014)), "sand", shade=False, line=.016); d.add(S(ell(0, 0, .152, .112)), "lime", shade=.040)
    d.add(S(ell(.122, 0, .030, .056)), "red", shade=False, line=.016); d.mark(S(rrect(.122, -.013, .076, .026, .008)), "sand"); d.mark(S(ell(-.062, .048, .040, .019, 16)), "white")
    box = d.add(poly([(-.355, -.37), (.335, -.37), (.375, -.07), (-.385, -.07)], [.10, .10, .02, .02]), R, shade=.065, line=False)
    n, q, y0 = 7, .096, -.305; X = lambda i, y: -.385 + .10 * (-.07 - y) + i / n * (.76 - .233 * (-.07 - y))        # picnic checks, leaning with the sides
    check = unary_union([poly([(X(i, y), y), (X(i + 1, y), y), (X(i + 1, y + q), y + q), (X(i, y + q), y + q)], 0) for j, y in enumerate((y0, y0 + q)) for i in range(n) if (i + j) % 2])
    d.paint(rrect(-.5, y0, 1, 2 * q, 0), "coral", box, .065); d.paint(check, "cream", box, .065); d.ink(box)
    d.add(L(rrect(-.385, -.07, .76, .205, (.02, .02, .13, .13))), R, shade=.045)
    d.glint([pt(-.325, .01), pt(-.285, .075), pt(-.19, .09)], .042, pt(-.125, .092), .019, .95)
    d.add(L(rrect(.305, -.135, .095, .12, .03)), "gold", shade=.02)
    a.save()


def helmet():
    """Fits a melon perfectly."""
    a = Art("helmet", bg="bike", sticker=True); H = "grape"; d = Desk(a, 6)
    melon = d.add(ell(-.005, -.125, .325, .290), "#b2e65f", shade=.07, line=False)
    for x, b in ((-.25, -.10), (-.09, -.03), (.08, .03), (.245, .10)):
        P = [(x * .62, .2), (x + b * .1 - .018, .06), (x + b * .35 + .022, -.05), (x + b * .35 - .018, -.17), (x * .95 + .01, -.28), (x * .6, -.40)]
        d.paint(stroke(P, [.03, .06, .095, .09, .06, .02]), "leaf", melon, .07)
    d.ink(melon)
    for P in ([(-.265, -.05), (-.175, -.205), (.015, -.315)], [(.275, -.05), (.215, -.19), (.07, -.31)]): d.add(stroke(P, .066), "cream", shade=False)
    d.add(move(turn(rrect(-.082, -.054, .164, .108, .035), -4), .035, -.325), "red", shade=.02); d.mark(rrect(-.002, -.334, .074, .017, .006), "ink")
    sh = d.add(blob([(.405, -.055), (.405, .09), (.315, .265), (.13, .385), (-.10, .39), (-.295, .28), (-.395, .10), (-.41, -.06), (-.34, -.105), (-.17, -.058), (.02, -.035), (.20, -.045), (.34, -.085)]), H, shade=.08, line=False)
    rim = d.mark(stroke([(-.43, -.065), (-.34, -.072), (-.17, -.025), (.02, -.003), (.20, -.013), (.345, -.052), (.43, -.045)], .060), "butter", on=sh); d.mark(rim - move(rim, -.012, .022), shadow("butter"))
    d.ink(sh)
    for P in ([(-.225, .10), (-.195, .215), (-.110, .300)], [(-.008, .125), (.005, .235), (.035, .330)], [(.205, .115), (.212, .20), (.196, .278)]): d.mark(swell(P, .082, .55), DARK)
    d.glint([(-.342, .07), (-.305, .185), (-.240, .270)], .050, (-.185, .322), .020, .95)
    a.save()


# ---- highway --------------------------------------------------------------------------------------
def _fur(s, rot, n=15, deep=.048, seed=1):
    """A soft square in a coat that falls the way fur does: each tuft bulges out and ends in a tip on its lower side."""
    R = random.Random(seed); L = turn(Polygon(np.asarray(rrect(-s, -s, 2 * s, 2 * s, .08).exterior.coords)[:-1]), rot).exterior; P = []
    at = lambda t: np.array(L.interpolate(t % L.length).coords[0]); cuts = np.cumsum([R.uniform(.8, 1.2) for _ in range(n)]); cuts = np.concatenate([[0], cuts / cuts[-1]]) * L.length
    for u, v in zip(cuts[:-1], cuts[1:]):
        a, b = at(u), at(v); k = deep * R.uniform(.85, 1.15); level = abs(a[1] - b[1]) < .45 * np.linalg.norm(a - b)
        comb = [(0, 0), (.12, .38), (.34, .74), (.62, .95), (.93, 1.06)]                                             # root to tip
        if level and (a + b)[1] < 0: comb = [(0, 0), (.14, .42), (.34, .84), (.55, 1.05), (.76, .60)]              # underneath: hanging straight down
        elif (b[1] > a[1]) if not level else ((b[0] > 0) != (b[0] > a[0])): comb = [(0, 0)] + [(1 - f, o) for f, o in comb[:0:-1]]
        for f, o in comb: q = at(u + (v - u) * f); P.append(tuple(q * (1 + k * o / np.linalg.norm(q))))
    return Polygon(P).buffer(0)


def fuzzy_dice():
    a = Art("fuzzy_dice", sticker=True); C = "rose"; D = Desk(a, 0, -.005, .010, .94)
    cord = lambda pts, w: D.add(stroke(pts, w, n=14), "cream", shade=False)
    cord([(-.012, .235), (-.086, .315), (-.050, .400), (.050, .400), (.086, .315), (.012, .235)], .064)              # the loop that went over the mirror
    cord([(-.010, .235), (-.095, .14), (-.140, -.05)], .070); cord([(.010, .235), (.095, .18), (.145, .02)], .070); D.add(ell(0, .235, .070, .054), "cream", shade=.012)
    for cx, cy, rot, pips, sd in ((.200, -.105, -13, ((-1, 1), (0, 0), (1, -1)), 4), (-.188, -.215, 11, ((-1, 1), (1, 1), (0, 0), (-1, -1), (1, -1)), 9)):
        T = lambda g: move(turn(g, rot), cx, cy); f = D.add(move(_fur(.184, rot, seed=sd), cx, cy), C, shade=False, line=False)
        D.mark(f - move(T(rrect(-.225, -.225, .45, .45, .10)), -.058, .075), shadow(C)); D.ink(f, .022)
        for x, y in pips: D.mark(T(ell(x * .100, y * .100, .046)), "cream")
    a.save()


def spare_tire():
    a = Art("spare_tire", sticker=True); n = 12; lit = "#6f759d"
    block = lambda i: turn(poly([(-.074, .20), (.074, .20), (.064, .415), (-.064, .415)], [0, 0, .026, .026]), i * 360 / n + 9)
    a.add(ell(0, 0, .320) | unary_union([block(i) for i in range(n)]), lit, shade=False, line=False)
    for i in range(6, 11): a.mark(block(i), shadow(lit))                                                             # the blocks that face away from the sun
    a._p().ops.append(("edge", a._p().sil, "ink", a.inner)); a.add(ell(0, 0, .314), "#4f5475", shade=.05)
    a.add(ell(0, 0, .224), "cream", shade=.035); a.add(ell(0, 0, .173), "red", shade=.035)
    for i in range(5): a.mark(ell(.106 * math.cos(TAU * i / 5 + .3), .106 * math.sin(TAU * i / 5 + .3), .026), "#7c1d4e")
    a.add(ell(0, 0, .048), "chrome", shade=.015)
    a.mark(pie(0, 0, .292, 112, 150) - ell(0, 0, .250), "white", .6); a.mark(ell(.271 * math.cos(math.radians(101)), .271 * math.sin(math.radians(101)), .022), "white", .6)
    P = lambda g, r: move(turn(g, r), .190, .180)                                                                    # somebody did try
    for r in (45, -45): a.add(P(rrect(-.150, -.050, .30, .10, .047), r), "#ffb58e", shade=.018, line=.022)
    a.mark(P(rrect(-.044, -.044, .088, .088, .01), 45), "#ffe2cc")
    a.save()


def _kriss(d, x, y, w, h, pen):
    """The name, by a barista with a marker, in a hurry. x is the left end, w the width of a letter."""
    S = [[(.50, .87), (.36, 1.0), (.14, .97), (.04, .80), (.16, .60), (.38, .44), (.48, .24), (.36, .03), (.14, -.01), (-.03, .13)]]
    for g, step, dy in (([[(0, 0), (.02, 1)], [(.55, 1.02), (.06, .46), (.60, -.02)]], .90, 0), ([[(0, -.02), (.03, 1)], [(-.06, .98), (.42, 1.0), (.50, .72), (.06, .48), (.54, -.03)]], .87, .012),
                        ([[(.04, 0), (0, 1.03)]], .38, -.008), (S, .80, .012), (S, 0, -.004)):
        for P in g: d.mark(stroke([(x + u * w, y + dy + v * h) for u, v in P], pen, smooth=len(P) > 3), "ink")
        x += step * w


def coffee():
    a = Art("coffee", sticker=True); d = Desk(a, -7, -.005, -.0); Lid = "coral"
    d.add(poly([(-.19, -.415), (.19, -.415), (.275, .22), (-.275, .22)], [.06, .06, .01, .01]), "white", shade=.06)
    d.add(poly([(-.234, -.30), (.234, -.30), (.288, .115), (-.288, .115)], .02), "#e39a50", shade=.045)
    _kriss(d, -.196, -.170, .119, .165, .036)
    d.add(rrect(-.31, .185, .62, .11, .048), Lid, shade=.03)
    d.add(poly([(-.25, .285), (.25, .285), (.210, .395), (-.210, .395)], [.02, .02, .05, .05]), Lid, shade=.03)
    d.glint([(-.265, .250), (-.17, .256), (-.075, .257)], .036, (-.005, .259), .017, .95)
    a.save()


def _ruffle(pts, n, amp, amps):
    """A smooth closed curve with a lettuce edge: n round lobes with tight folds between them. amps: 0 to 1 at each point, 0 where the edge stays plain."""
    P = np.asarray(blob(pts, 24).exterior.coords)[:-1]; k = len(P)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); t = s / (s[-1] + np.linalg.norm(P[0] - P[-1]))
    T = np.roll(P, -1, 0) - np.roll(P, 1, 0); N = np.stack([T[:, 1], -T[:, 0]], 1) * (1 if Polygon(P).exterior.is_ccw else -1); N /= np.linalg.norm(N, axis=1, keepdims=True)
    A = amp * np.interp(np.arange(k) / 24, np.arange(len(amps) + 1), list(amps) + [amps[0]])
    return puff(puff(shapely.make_valid(Polygon(P + N * (A * np.abs(np.sin(math.pi * n * t)) ** .75)[:, None])), -.004), .004)


def air_freshener():
    a = Art("air_freshener", sticker=True); d = Desk(a, 7, -.015, .005, .955); D, G, pale, rib = "lettuce_dark", "lettuce", "#d9f18c", "#f6fcd6"
    d.add(stroke([(0, .16), (-.062, .27), (-.066, .365), (0, .412), (.066, .365), (.062, .27)], .064, closed=True, n=16), "cream", shade=False)
    pts = [(0, .255), (-.095, .215), (-.125, .10), (-.26, .03), (-.365, -.14), (-.315, -.325), (-.15, -.375), (0, -.36), (.15, -.375), (.315, -.325), (.365, -.14), (.26, .03), (.125, .10), (.095, .215)]
    leaf = _ruffle(pts, 13, .052, [0, 0, .2, .9, 1, 1, 1, 1, 1, 1, 1, .9, .2, 0])                                  # hanging from its own stem
    dim = puff(leaf, .01) - move(puff(blob(pts), .034), -.040, .055)                                                # one smooth shadow over everything, or the ruffles turn to confetti
    d.add(leaf, D, shade=False, line=False); d.mark(dim, shadow(D), on=leaf); inner = d.mark(puff(leaf, -.046), G); d.mark(dim, shadow(G, .9), on=inner)
    d.mark(blob([(0, .33), (-.14, .22), (-.11, .08), (-.17, -.06), (-.19, -.20), (0, -.28), (.19, -.20), (.17, -.06), (.11, .08), (.14, .22)]), pale, on=leaf)
    d.mark(stroke([(0, .28), (0, .10), (0, -.30)], [.15, .09, .03]), rib, on=leaf)
    for s in (-1, 1): d.mark(stroke([(0, .09), (s * .13, .01), (s * .27, -.055)], [.045, .034, .012]), rib, on=leaf)
    d.ink(leaf); d.add(ell(0, .175, .036), DARK, shade=False, line=.02)
    d.add(ell(0, -.185, .280, .152), "cream", shade=.03); d.mark(letters("NEW", 0, -.128, .088), "rose"); d.mark(letters("SNAIL", 0, -.258, .152), "ink")
    a.save()


# ---- railway --------------------------------------------------------------------------------------
def suitcase():
    a = Art("suitcase", bg="ballast", sticker=True); T = "teal"
    d = Desk(a, 6, 0, -.045, 1, lambda x, y: (x * (1 + .05 * (1 - (y / .30) ** 2)), y * (1 + .10 * np.maximum(0, 1 - (x / .42) ** 2))))      # packed by somebody who sat on it
    d.add(stroke([(-.145, .20), (-.130, .350), (.130, .350), (.145, .20)], .075, n=24), "amber", shade=.02)
    box = d.add(rrect(-.395, -.295, .79, .53, .085), T, shade=.07, line=False)
    for sx in (-1, 1):
        for sy in (-1, 1): e = d.paint(ell(sx * .395, -.03 + sy * .265, .125), "amber", box, .07); d.ink(e, .020)
    d.ink(box); d.line([(-.24, .165), (.0, .172), (.24, .165)], .026)
    c = (-.195, -.055); d.add(ell(*c, .152), "cream", shade=.015, line=.022); k = ell(*c, .122)                     # the mountains, the sea, and five stars
    d.mark(k, "sky"); d.mark(poly([(-.40, -.25), (-.22, .040), (-.175, -.033), (-.145, .007), (.02, -.25)], .01), "grape", on=k); d.mark(poly([(-.255, -.013), (-.22, .040), (-.185, -.013), (-.208, .0), (-.228, -.018)], .004), "white", on=k)
    q = lambda g: move(turn(g, -8), .130, .040); s = q(rrect(-.160, -.103, .32, .206, .03)); d.add(s, "cream", shade=.015, line=.022); k = puff(s, -.028)
    d.mark(k, "coral"); d.mark(q(ell(0, -.030, .080)), "butter", on=k); d.mark(q(rrect(-.2, -.14, .4, .105, 0)), "blue", on=k)
    d.add(star(.185, -.180, 5, .112, .060, 14, .02), "rose", shade=.018, line=.022)
    a.save()


def pocket_watch():
    """Runs slow: both hands are one snail."""
    a = Art("pocket_watch", bg="ballast", sticker=True); G = "gold"; d = Desk(a, 0, -.108, -.112, .975)
    Q = LineString(_spline([(.01, .425), (.11, .475), (.23, .468), (.34, .40), (.425, .295), (.463, .180), (.468, .070)], False, 12)); n = 9
    d.add(ring(0, .435, .066, .054), G, shade=.01); d.add(rrect(-.070, .285, .140, .092, .03), "amber", shade=.02)     # ring, and the crown that nobody winds
    for i in range(n):
        q, e = [Q.interpolate(min(1, (i + f) / (n - .4)), normalized=True) for f in (.1, .6)]
        d.add(ell(q.x, q.y + .035 * max(0, 1 - i / 4), .055, .043, math.degrees(math.atan2(e.y - q.y, e.x - q.x))), "amber" if i % 2 else G, shade=.012, line=.02)
    d.add(turn(heart(.464, -.040, .160), -4, (.464, -.040)), "rose", shade=.016, line=.02)                           # he is late for something
    d.add(ell(0, 0, .315), G, shade=.05); d.add(ell(0, 0, .246), "cream", shade=False); d.mark(ell(0, 0, .246) - ell(.02, -.025, .236), shadow("cream"), .8)
    for i in range(12):
        big = i % 3 == 0; d.mark(turn(rrect(-.017 if big else -.009, .160 if big else .190, .034 if big else .018, .058 if big else .026, .006), i * 30), "ink" if big else "steel")
    d.mark(stroke([(-.175, -.100), (-.06, -.055), (.095, .025)], [.014, .060, .060]) | stroke([(.085, .02), (.130, .085)], .056) | stroke([(.124, .07), (.126, .142)], .019) | stroke([(.130, .07), (.183, .116)], .019) | ell(.126, .146, .016) | ell(.187, .119, .016), "ink")
    d.add(ell(-.015, .028, .092, .084), "shell", shade=.022, line=.02)
    d.line([(-.015 + .060 * k * math.cos(k * 9), .028 + .056 * k * math.sin(k * 9)) for k in np.linspace(.1, 1, 12)], .017)
    d.mark(pie(0, 0, .296, 115, 152) - ell(0, 0, .265), "white", .95); d.mark(ell(.281 * math.cos(math.radians(104)), .281 * math.sin(math.radians(104)), .016), "white", .95)
    a.save()


def whistle():
    a = Art("whistle", bg="ballast", sticker=True); B = "#ffd143"; d = Desk(a, 15, -.010, .010, .88)
    whole = ell(-.075, -.06, .262) | poly([(-.08, .202), (.43, .165), (.43, -.025), (.03, -.07)], [0, .03, .03, 0]); body = whole - poly([(.035, .30), (.225, .30), (.13, .085), (.035, .085)], .012)
    d.printed(body, [ray((.09, .16), g, .170, .240, .034, .048) for g in (72, 100, 128)])                            # extremely loud
    d.add(stroke([(-.325, .02), (-.395, -.10), (-.365, -.24)], .084), "red", shade=.015)                             # what is left of the cord
    for s, l in ((-28, .12), (0, .14), (26, .12)): q = turn(Point(0, -l), s).coords[0]; d.add(stroke([(-.355, -.26), (-.355 + q[0], -.26 + q[1])], .05, .075), "red", shade=.012, line=.016)
    d.add(ell(-.357, -.255, .060, .047), "amber", shade=.012)
    d.add(ring(-.325, .075, .055, .052), "amber", shade=False)
    d.add(ell(.070, .118, .078), "tan", shade=.02)                                                                   # the pea
    d.add(body, B, shade=False, line=False); d.paint(body, B, whole, .065); d.ink(body); d.add(ell(-.075, -.06, .150), "red", shade=.03); d.mark(star(-.075, -.06, 5, .095, .043, -6, .008), "cream")
    d.glint([(-.275, .0), (-.225, .105), (-.125, .165)], .042, (-.062, .172), .017, .95)
    d.add(rrect(.365, -.050, .085, .235, .03), "amber", shade=.02)
    a.save()


def coal():
    """Gift-wrapped, because it might be feedback."""
    a = Art("coal", bg="ballast", sticker=True); K = ["#b4bade", "#868bb3", "#676c97", "#54587f", "#464967", "#3b3c5b", "#322f50", "#2c2845"]          # lit to unlit
    O = dict(A=(-.36, -.30), B=(-.425, -.11), C=(-.355, .09), E=(-.13, .21), F=(.10, .24), G=(.27, .15), H=(.39, .12), I=(.425, -.10), J=(.32, -.33), K=(.10, -.35), L=(.0, -.41), M=(-.24, -.375), P=(-.17, -.06), Q=(.08, .03), R=(.22, -.08), S=(-.02, -.21))
    lump = a.add(poly([O[c] for c in "ABCEFGHIJKLM"][::-1], .016), "coal", shade=False, line=False)
    for f, c in (("CEP", 0), ("BCP", 2), ("ABP", 3), ("EFQP", 1), ("FGRQ", 3), ("GHR", 2), ("HIR", 5), ("IJR", 6), ("JKSR", 7), ("KLS", 7), ("LMS", 5), ("MAPS", 4), ("PQRS", 4)): a.mark(poly([O[q] for q in f], 0), K[c])
    band = a.add(stroke([(.09, .22), (.07, .03), (.005, -.21), (.01, -.5)], .105, smooth=False) & lump, "red", shade=False, line=False); a.mark(band - move(band, -.030, .02), shadow("red")); a._p().ops.append(("edge", band, "ink", .022))
    a.add(star(-.225, .060, 4, .088, .025, 0, .006), "white", shade=False, line=False)
    T = lambda g: move(turn(grow(g, 1.15), -12), .095, .215)
    for s in (-1, 1):
        a.add(T(blob([(0, .025), (s * .07, .10), (s * .175, .14), (s * .215, .05), (s * .175, -.050), (s * .07, -.040)])), "red", shade=.025)
        a.mark(T(swell([(s * .05, .022), (s * .09, .035), (s * .135, .045)], .024, .3)), "ink")
    a.add(T(rrect(-.055, -.048, .110, .108, .040)), "red", shade=.022); a.mark(T(ell(-.018, .024, .018)), "white", .85)
    a.save()


def ticket():
    a = Art("ticket", bg="ballast", sticker=True); P = "pink"
    d = Desk(a, 11, 0, 0, .95, lambda x, y: (x, y + .024 * np.sin(x * 5 + .4)))
    d.add(rrect(-.425, -.215, .85, .43, .035) - ell(-.225, .215, .052) - ell(-.225, -.215, .052), P, shade=.058)
    f = rrect(-.185, -.16, .565, .32, .02); d.mark(f, "cream"); d.ink(f, .014, shadow(P, 1.3)); c = .0975
    for i in range(5): d.mark(rrect(-.234, -.125 + i * .054, .018, .032, .006), "ink")                               # tear here
    d.mark(letters("VALID", c, .058, .100), "rose"); d.mark(move(grow(letters("YESTERDAY", c, 0, .0990), 1, 1.82, (c, 0)), 0, -.122), "ink")
    for s in (-1, 1): d.mark(rrect(c + s * .200 - .045, .086, .090, .018, .008), "rose")
    d.cut(heart(-.326, -.002, .118))                                                                                 # the conductor's punch
    a.save()


if __name__ == "__main__":
    draw(bike_bell, newspaper, lunchbox, helmet, fuzzy_dice, spare_tire, coffee, air_freshener, suitcase, pocket_watch, whistle, coal, ticket, sheet="sheet_cargo_a", cols=5)
