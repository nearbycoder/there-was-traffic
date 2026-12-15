"""Cargo, second half: what falls out of boats, planes and things from further away."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *
from inkkit import _spline


# ---- helpers --------------------------------------------------------------------------------------
class Lean:
    """Draw upright, place tilted. Every shape takes the same turn before it is inked, so the light still falls from the upper left."""
    def __init__(self, a, deg=0, at=(0, 0), k=1.): self.a, self.deg, self.at, self.k = a, deg, at, k
    def __call__(self, g): return move(grow(turn(g, self.deg), self.k), *self.at)
    def pt(self, p): q = self(Point(*p)); return q.x, q.y
    def add(self, g, color, **kw): self.a.add(self(g), color, **kw); return g
    def mark(self, g, color, alpha=1., clip=True): self.a.mark(self(g), color, alpha, clip); return g
    def line(self, pts, w=.028, color="ink", **kw): self.a.line([self.pt(p) for p in pts], w, color, **kw)
    def edge(self, g, w=None): self.a._p().ops.append(("edge", self(g), "ink", self.a.inner if w is None else w))       # ink the outline again, over decals that ran up to it


def gleam(g, inset=.035, w=.03, win=None):
    """A wet highlight: follows the upper left edge from the inside, with soft round ends."""
    i = puff(g, -inset); b = i - move(i, w * .8, -w)
    if win is not None: b = b & win
    return b.buffer(-w * .38).buffer(w * .38)


def rope(L, pts, w, color, frays=(), line=.022, step=.062, behind=None):
    """Twisted cord through the points; frays are the loose strands at the far end, as (dx, dy). behind = what the cord passes under."""
    e = pts[-1]; g = stroke(pts, w)
    for dx, dy in frays: g = g | stroke([e, (e[0] + dx * .55 - dy * .12, e[1] + dy * .55 + dx * .12), (e[0] + dx, e[1] + dy)], [w * .66, w * .50, w * .20])
    if behind is not None: g = g - behind
    L.add(g, color, shade=w * .22, line=line)
    P = np.array(_spline(np.array(pts, float), False, 12)); D = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    for s in np.arange(step * .6, D[-1] - step * .2, step):
        i = min(np.searchsorted(D, s), len(P) - 2); t = P[i + 1] - P[i]; t = t / np.linalg.norm(t); n = np.array([-t[1], t[0]]); c = P[i]
        L.mark(stroke([tuple(c - n * w * .5 - t * w * .28), tuple(c + n * w * .5 + t * w * .28)], .016) & g, shadow(color, 1.4))
    L.edge(g, line)
    return g


def snail(x, y, s, look=1):
    """Somebody small, seen in a reflection."""
    g = ell(-.06, .06, .155) | stroke([(-.34, -.13), (.10, -.13), (.20, .04)], [.05, .09, .09]) | stroke([(.19, .03), (.27, .17)], .04) | stroke([(.18, .03), (.16, .18)], .04)
    return move(grow(g, s * look, s), x, y)


class Loot(Art):
    """A sticker of one part. Saving centres it on (0,0), fits it to .85 x .85 and tidies the contour: where it would leave pinholes or
    pinched corners, the ink flows together the way a brush line does, so that no white slivers are left."""
    def __init__(self, name, bg, text=False):                        # text=True: carries lettering, must never be shown mirrored
        super().__init__(name, bg=bg, sticker=True); self._p().text = text

    def add(self, g, color, shade=None, shine=None, line=None, ink="ink"):
        n = len(self._p().ops); g = super().add(g, color, shade, shine, line, ink); ops = self._p().ops
        if shade is not False and len(ops) > n + 1 and ops[n + 1][0] == "fill":      # a shadow that would only peep out as a hairline is left away
            kind, dark, *rest = ops[n + 1]; seen = dark if line is False else dark & g.buffer(-(line or self.inner) / 2)
            ops[n + 1] = (kind, seen.buffer(-.0035).buffer(.0095) & dark, *rest)
        return g

    def save(self, r=.030, size=.85):
        p = self._p(); x0, y0, x1, y1 = p.sil.bounds; k = min(1., size / max(x1 - x0, y1 - y0)); cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        place = lambda g: grow(move(g, -cx, -cy), k)
        p.ops = [(kind, place(g), *rest) for kind, g, *rest in p.ops]; p.sil = place(p.sil); self.glows = [((x - cx) * k, (y - cy) * k, *rest) for x, y, *rest in self.glows]
        o = self.outer * max(.52, min(1., (min(x1 - x0, y1 - y0) * k / .55) ** .5)); parts = lambda g: list(getattr(g, "geoms", [g]))
        def patches(g, d):                                          # what closing the gaps narrower than 2d adds, with a little overlap
            q = g.buffer(d, 12).buffer(-d, 12); q = unary_union([q] + [Polygon(h).buffer(.004) for s in parts(q) for h in s.interiors if Polygon(h).area < .0035])
            return unary_union([s for s in parts(q - g) if s.area > 3e-5] or [Polygon()]).buffer(.012) & q
        def as_contour(P): return P + self._warp(P, self.seed + .8, self.wob * 1.25) - self._warp(P, self.seed, self.wob)      # the contour wobbles a little differently from what lies inside it
        white = patches(unary_union([p.sil.buffer(o + .05, 12), move(p.sil, .012, -.018).buffer(o + .05, 12)]), r * 1.3)
        ink = patches(unary_union([p.sil.buffer(o, 12), move(p.sil, o * .26, -o * .40).buffer(o, 12)]), r)
        p.ops[:0] = [("fill", white, "white", 1.), ("fill", shapely.transform(ink.segmentize(.02), as_contour), "ink", 1.)]
        super().save()

    def _render(self, p, k):                                        # same margin on all four sides, whatever the patches did
        im, left, top = super()._render(p, k); x0, y0, x1, y1 = p.sil.bounds; m = .165
        a, b = max(0, int((x0 - m - left) * k)), max(0, int((top - y1 - m) * k)); w, h = min(im.width() - a, math.ceil((x1 - x0 + 2 * m) * k)), min(im.height() - b, math.ceil((y1 - y0 + 2 * m) * k))
        return im.makeSubset(skia.IRect.MakeXYWH(a, b, w, h)), left + a / k, top - b / k


def glyph(i, x, y, s):
    """One letter of an alphabet nobody here can read."""
    w = .17; G = (
        lambda: ring(0, 0, .34, w) | ell(0, 0, .12), lambda: stroke([(-.4, -.4), (0, .42), (.4, -.4)], w, smooth=False) | ell(0, -.22, .12), lambda: stroke([(-.38, .4), (.3, .4), (-.1, 0), (.36, -.4)], w, smooth=False),
        lambda: ell(-.28, .3, .13) | ell(.28, .3, .13) | stroke([(-.4, -.1), (0, -.4), (.4, -.1)], w), lambda: stroke([(0, .42), (0, -.42)], w) | ring(0, .12, .26, w), lambda: stroke([(.3, .36), (-.3, .3), (-.25, -.3), (.3, -.2), (.1, .08)], w),
        lambda: stroke([(-.36, .4), (-.36, -.4)], w) | stroke([(0, .4), (0, -.1)], w) | ell(0, -.33, .12) | stroke([(.36, .4), (.36, -.4)], w))
    return move(grow(G[i % len(G)](), s), x, y)


def jet(s=1.):
    """The plane everybody knows from airport signs, nose up, centred on its wings."""
    g = stroke([(0, -.235), (0, -.05), (0, .10), (0, .20)], [.060, .110, .110, .062]) | ell(0, .185, .044, .060)
    w = poly([(.0, .110), (.255, -.045), (.265, -.110), (.0, -.045)], [.0, .03, .025, .0]); t = poly([(.0, -.135), (.120, -.205), (.123, -.250), (.0, -.215)], [.0, .02, .015, .0])
    return grow(g | w | flip(w) | t | flip(t), s)


def spark(x, y, r):
    """Four-pointed twinkle."""
    return poly([(x + (r if i % 2 == 0 else r * .28) * math.cos(math.pi * i / 4), y + (r if i % 2 == 0 else r * .28) * math.sin(math.pi * i / 4)) for i in range(8)], .004)


# ---- water ----------------------------------------------------------------------------------------
def anchor():
    a = Loot("anchor", "water"); L = Lean(a, 13); C = "#4f7df0"; H = light(C, 2.6)
    shank = poly([(-.056, .27), (.056, .27), (.080, -.34), (-.080, -.34)], .02)
    arms = stroke([(-.365, -.08), (-.305, -.235), (-.15, -.350), (0, -.380), (.15, -.350), (.305, -.235), (.365, -.08)], [.08, .115, .14, .16, .14, .115, .08])
    tips = poly([(-.475, -.130), (-.405, .105), (-.235, -.085)], .035); tips = tips | flip(tips)
    eye = ring(0, .345, .100, .072); body = eye | shank | arms | tips
    L.add(body, C, shade=.040)
    L.mark(poly([(.016, .14), (.09, .14), (.10, -.27), (.066, -.27)], .0) & shank, shadow(C)); L.edge(body)
    L.mark(gleam(eye, .016, .030, rrect(-.2, .34, .25, .2, 0)), H)
    L.mark(stroke([(-.030, .07), (-.044, -.22)], .032), H)
    L.mark(stroke([(-.405, .03), (-.432, -.085)], .032, .026), H); L.mark(stroke([(.385, .03), (.325, -.045)], .028), H)
    L.mark(stroke([(-.285, -.300), (-.18, -.375)], .028), H)
    L.add(rrect(-.20, .125, .40, .095, .045) | ell(-.205, .1725, .068) | ell(.205, .1725, .068), C, shade=.032)
    L.mark(stroke([(-.02, .198), (.10, .198)], .026), H); L.mark(ell(-.225, .196, .020), H)
    rope(L, [(.10, .37), (.0, .335), (-.085, .330), (-.130, .235), (-.110, .12), (-.165, .0), (-.175, -.10)], .080, "gold", ((-.055, -.085), (.004, -.100), (.055, -.075)), behind=puff(eye, .004) & rrect(.02, .1, .28, .5, 0))
    a.save(.018)


def rubber_duck():
    a = Loot("rubber_duck", "water"); Y = "taxi"
    body = blob([(-.425, .05), (-.32, .0), (-.18, -.06), (-.02, -.06), (.16, -.04), (.285, -.10), (.32, -.22), (.24, -.345), (.04, -.405), (-.17, -.40), (-.335, -.315), (-.42, -.15)])
    head = ell(.095, .085, .228, .215)
    with a.group(): a.add(body, Y); a.add(head, Y)
    a.add(blob([(.265, .025), (.37, .015), (.395, -.015), (.34, -.05), (.25, -.03)]), "#ef5b2c", shade=False, line=.02)
    a.add(blob([(.240, .118), (.33, .118), (.445, .10), (.46, .05), (.40, .015), (.30, .005), (.235, .02)]), "orange", shade=.022, line=.022)
    a.mark(stroke([(.30, .088), (.39, .082)], .022), light("orange", 2.2))
    wing = blob([(-.335, -.075), (-.22, -.13), (-.05, -.125), (.06, -.17), (.08, -.245), (-.02, -.305), (-.17, -.30), (-.28, -.22)])
    a.mark(wing, light(Y, 1.0)); a.mark(wing - move(wing, -.02, .035), shadow(Y, .35))
    a.line([(-.335, -.085), (-.275, -.23), (-.15, -.305), (.0, -.30), (.085, -.235)], .028)
    a.add(ell(.160, .112, .068, .080), "white", shade=False, line=.02); a.mark(ell(.186, .098, .044, .052), "ink"); a.mark(ell(.168, .112, .015), "white")
    a.mark(poly([(.222, .118), (.262, .112), (.34, .115), (.36, .16), (.25, .17)], .01), "ink")                       # the visor's shade, down to the beak
    a.mark(stroke([(-.092, .10), (-.075, .02)], .034, .022), "white", .85)
    a.mark(stroke([(-.375, -.05), (-.365, -.14)], .030), "white", .8)
    C = Lean(a, 7, (-.005, -.012))                                                                  # the cap: a size too small, worn with total conviction
    C.add(blob([(-.125, .275), (-.175, .345), (-.09, .43), (.08, .435), (.205, .375), (.175, .275)]), "white", shade=.035)
    C.add(poly([(-.125, .225), (.165, .205), (.17, .285), (-.13, .30)], .02), "navy", shade=.015, line=.022)
    C.add(blob([(.05, .215), (.20, .215), (.325, .160), (.315, .120), (.22, .125), (.12, .150), (.05, .170)]), "coal", shade=False, line=.024)
    C.mark(stroke([(.13, .188), (.235, .170)], .020), light("coal", 2.5))
    C.add(ell(.020, .262, .050), "gold", shade=False, line=.018)
    C.mark(stroke([(.020, .288), (.020, .240)], .012) | stroke([(-.006, .252), (.004, .238), (.020, .234), (.036, .238), (.046, .252)], .011) | stroke([(.006, .276), (.034, .276)], .010), "navy")
    a.save()


def bottle():
    a = Loot("bottle", "water"); L = Lean(a, -33, (-.035, -.02)); G = "#63d8ae"; D = "#27a587"
    L.add(poly([(-.07, .26), (.07, .26), (.085, .47), (-.085, .47)], .03), "tan", shade=.03)
    for x, y in ((-.035, .42), (.03, .385)): L.mark(ell(x, y, .014, .010), shadow("tan", 1.2))
    glass = blob([(-.17, -.45), (.0, -.465), (.17, -.45), (.232, -.36), (.235, -.12), (.21, .04), (.12, .14), (.088, .22), (.086, .33), (-.086, .33), (-.088, .22), (-.12, .14), (-.21, .04), (-.235, -.12), (-.232, -.36)])
    g = L.add(glass, G, shade=False)
    L.mark(g - puff(g, -.045), light(G, .9)); sh = L(g); a.mark(sh - move(sh, -.075, .055), D); L.edge(g)
    S = Lean(a, -44, (-.075, -.085)); cream = "#fff0cf"                                             # the message: rolled up, sealed with a heart
    S.add(rrect(-.098, -.215, .196, .425, (.05, .05, .01, .01)), cream, shade=.04, line=.024)
    S.add(ell(0, .207, .098, .044), "#ffdfa6", shade=False, line=.02); S.line([((.014 + .0075 * i) * math.cos(.72 * i), .207 + (.014 + .0075 * i) * .44 * math.sin(.72 * i)) for i in range(9)], .013, taper=False)
    S.add(rrect(-.112, -.050, .224, .085, .02), "rose", shade=.02, line=.022)
    S.add(heart(0, -.009, .145), "red", shade=.015, line=.02)
    L.mark(stroke([(-.178, -.34), (-.183, -.10), (-.155, .03)], .042), "white", .92); L.mark(ell(-.108, .100, .017), "white", .92)
    L.mark(stroke([(.165, -.37), (.178, -.22)], .022), "white", .7)
    L.add(rrect(-.115, .265, .23, .085, .035), G, shade=.025); L.mark(stroke([(-.075, .322), (-.02, .322)], .02), "white", .9)
    a.save()


def life_ring():
    a = Loot("life_ring", "water"); L = Lean(a); R, W = "red", "white"; T = -16
    bite = ell(.318, .322, .104) | ell(.190, .388, .088) | ell(.395, .196, .084)
    tube = ring(0, 0, .265, .190); wide = ring(0, 0, .2855, .235)
    at = lambda deg, r: (math.cos(math.radians(deg + T)) * r, math.sin(math.radians(deg + T)) * r)
    a.add(ring(0, 0, .2855, .245) - bite, "ink", shade=False, line=False)
    for q in range(4):                                                                              # the grab line, held against the tube by the bands
        c = stroke([at(90 * q + d, .376) for d in range(8, 83, 6)], .064) - puff(bite, .012)
        a.add(c, "#ffd88c", shade=.014, line=False)
        for d in range(21, 74, 8): a.mark(stroke([at(90 * q + d - 2.4, .346), at(90 * q + d + 2.4, .406)], .017) & c, "#c98a4a")
        L.edge(c, .022)
    a.add(tube - bite, R, shade=.036); a.mark((tube - bite) & pie(0, 0, .6, -10, 60), R)
    bands = [(turn(poly([(.0, -.092), (.5, -.102), (.5, .102), (.0, .092)], 0), 90 * q + T) & wide).buffer(-.022).buffer(.022) for q in range(4)]
    for b in bands: a.add(b - bite, W, shade=.030, line=.024)
    whole = unary_union([tube, *bands]) - bite                                                      # doughnut after all
    a.mark(whole & puff(bite, .060), "#ffdc92"); a.mark(whole & (puff(bite, .074) - puff(bite, .056)), "#c46a2c"); L.edge(whole, .022)
    for x, y in ((.262, .203), (.163, .274), (.300, .124)): a.mark(ell(x, y, .011), "#e3a352")
    a.mark(gleam(tube - bite, .034, .042, pie(0, 0, .6, 103, 138)), "white", .92); a.mark(ell(*at(215, .302), .019), "white", .92)
    a.save()


def crab():
    a = Loot("crab", "water"); L = Lean(a, 0, (0, .015), .90); C = "#ff5b48"; D = "#ee3a4c"
    for s in (-1, 1):
        for pts, w in (([(.18, -.12), (.370, -.19), (.440, -.385)], [.100, .100, .052]), ([(.110, -.12), (.168, -.28), (.152, -.425)], [.110, .105, .055])): L.add(stroke([(s * x, y) for x, y in pts], w), C, shade=.022)
    for s in (-1, 1): L.add(stroke([(s * .20, .09), (s * .375, .155), (s * .470, .045), (s * .385, -.065)], [.095, .09, .09, .085]), C, shade=.022)
    shell = blob([(-.27, .09), (-.15, .175), (.15, .175), (.27, .09), (.30, -.03), (.235, -.17), (.09, -.22), (-.09, -.22), (-.235, -.17), (-.30, -.03)])
    for s in (-1, 1): shell = shell | stroke([(s * .10, .06), (s * .14, .30)], [.15, .13])
    shell = shell.buffer(.045, 12).buffer(-.045, 12)
    L.add(shell, C, shade=.055)
    L.mark(ell(0, -.215, .155, .095) & shell, "#ffb38c"); L.edge(shell)
    for s in (-1, 1):
        e = ell(s * .14, .345, .112)
        L.add(e, "white", shade=False, line=.024); L.mark(ell(s * .14 + .032, .322, .048, .054), "ink"); L.mark(ell(s * .14 + .015, .338, .016), "white")
        L.mark(rrect(s * .14 - .2, .360, .4, .2, 0) & e, shadow(C, .5)); L.line([(s * .14 - .112, .360), (s * .14 + .112, .360)], .028, taper=False); L.edge(e, .024)
    L.line([(-.09, .035), (-.02, .058), (.05, .052), (.10, .018)], .034)
    claw = ell(-.035, .0, .120, .112) | stroke([(-.02, .045), (.095, .108), (.215, .060)], [.13, .105, .022]) | stroke([(-.02, -.045), (.085, -.100), (.185, -.072)], [.12, .088, .022])
    claw = claw.buffer(.016, 12).buffer(-.016, 12); hip = lambda g: move(turn(grow(g, .95), -55), -.292, -.045)            # hands on hips
    hands = [(hip(claw), hip(claw.convex_hull)), (flip(hip(claw)), flip(hip(claw.convex_hull)))]
    shine = gleam(shell, .032, .038, rrect(-.3, .03, .16, .12, 0)) - puff(hands[0][0], .034); L.mark(shine.buffer(-.013).buffer(.013), "#ffd6c4")
    for i, (c, full) in enumerate(hands):
        L.mark(full - puff(shell, -.013), "ink"); L.add(c, D, shade=False); L.mark(c - move(c, -.022, .030), shadow(D)); L.edge(c)
        L.mark(gleam(c, .030, .032, [rrect(-.42, -.02, .16, .2, 0), rrect(.24, -.02, .085, .2, 0)][i]), "#ffc9bd")
    a.save(.020)


# ---- runway ---------------------------------------------------------------------------------------
def peanuts():
    a = Loot("peanuts", "runway", text=True); B, N = "#2f8ff0", "#f2b964"
    L = Lean(a, 5, (-.01, .0))
    teeth = lambda y0, y1: [(-.30 + i * .60 / 12, y0 if i % 2 == 0 else y1) for i in range(13)]
    back = L.add(poly([(.31, -.1)] + [(-x, y) for x, y in teeth(.245, .205)] + [(-.31, -.1)], .006), "#b9c6f5", shade=False)   # the back of the bag, still sealed
    L.mark(rrect(-.5, .146, 1, .018, 0) & back, "#8796da")
    L.mark(poly([(-.4, .13), (-.1, .10), (.1, .02), (.4, .02), (.4, -.2), (-.4, -.2)], .02) & back, "#5a68b8"); L.edge(back)
    P = Lean(a, -19, (.090, .168))
    P.add(blob([(0, .235), (.083, .214), (.120, .136), (.104, .058), (.085, .010), (.109, -.047), (.139, -.120), (.104, -.203), (0, -.235), (-.104, -.203), (-.139, -.120), (-.109, -.047), (-.085, .010), (-.104, .058), (-.120, .136), (-.083, .214)]), N, shade=.045)
    for x, y in ((-.01, .172), (.052, .150), (.022, .100), (-.037, .078), (.037, .031), (-.02, -.005), (.055, -.047), (-.055, -.062), (.0, -.094)): P.mark(stroke([(x, y - .016), (x + .004, y + .016)], .018), shadow(N, 1.0))
    P.mark(stroke([(-.070, .090), (-.075, .146), (-.047, .186)], .032), light(N, 2.6))
    front = poly(teeth(-.425, -.385) + [(.325, -.22), (.31, -.04), (.225, -.075), (.16, -.005), (.095, -.045), (.02, .065), (-.05, .025), (-.135, .135), (-.205, .100), (-.305, .180), (-.325, -.02), (-.325, -.22)], [.006] * 13 + [.12, .02] + [.012] * 7 + [.02, .2, .12])
    L.add(front, B, shade=False); side = poly([(.245, .2), (.5, .2), (.5, -.5), (.265, -.5), (.285, -.22)], .02) & front
    L.mark(side, shadow(B)); L.mark(rrect(-.5, -.5, 1, .155, 0) & front, shadow(B, .8)); L.mark(rrect(-.5, -.362, 1, .018, 0) & front, shadow(B, 1.9))
    L.mark(front - move(front, -.004, -.034), "white")
    band = blob([(-.5, -.115), (-.25, -.100), (.0, -.130), (.25, -.115), (.5, -.140), (.5, -.325), (.25, -.305), (.0, -.325), (-.25, -.295), (-.5, -.31)]) & front
    L.mark(band, "taxi"); L.mark(band & side, shadow("taxi", .8)); L.edge(front)
    L.mark(turn(letters("PEANUT", -.008, -.270, .160), -1.5, (0, -.2)), "ink")
    L.mark(stroke([(-.262, .075), (-.273, -.045)], .034), "white", .9)
    a.save(.022)


def neck_pillow():
    a = Loot("neck_pillow", "runway", text=True); L = Lean(a, -10); P, Q = "#9b72f4", "#d3b8ff"
    half = [(.130, .400), (.238, .350), (.286, .258), (.386, .190), (.442, .060), (.448, -.10), (.426, -.26), (.356, -.372), (.248, -.412), (.150, -.368), (.104, -.27), (.112, -.14), (.130, -.02), (.108, .058), (.060, .098)]
    u = blob([(0, .412)] + half + [(0, .110)] + [(-x, y) for x, y in half[::-1]])
    L.add(u, P, shade=.065)
    lap = puff(blob([(.102, -.6), (.104, -.27), (.112, -.14), (.130, -.02), (.108, .058), (.060, .098), (0, .110), (-.060, .098), (-.108, .058), (-.130, -.02), (-.112, -.14), (-.104, -.27), (-.102, -.6)]), .078) & u
    L.mark(lap, Q); L.mark(lap - move(lap, -.03, .03), shadow(Q, .8)); L.mark((puff(lap, .010) - puff(lap, -.010)) & puff(u, -.008), "ink"); L.edge(u)
    folds = [[(s * .286, .262), (s * .262, .232), (s * .222, .160)] for s in (-1, 1)]                     # where it folds
    L.mark((gleam(u, .040, .044, rrect(-.5, -.06, .47, .6, 0)) - puff(stroke(folds[0], .03), .016)).buffer(-.012).buffer(.012), "white", .9)
    for f in folds: L.line(f, .030)
    for x, y, s, r in ((-.332, -.332, .165, -6), (-.312, -.172, .120, 8)): L.mark(turn(letters("Z", x, y, s), r, (x, y)), "butter")
    a.save()


def black_box():
    a = Loot("black_box", "runway", text=True); O = "#ff8420"
    L = Lean(a, -7, (0, -.02))
    L.add(stroke([(-.20, .16), (-.185, .31), (-.11, .37), (.11, .37), (.185, .31), (.20, .16)], .095), "steel", shade=.036)
    L.add(stroke([(-.105, .37), (.105, .37)], .115), "coal", shade=False); L.mark(stroke([(-.10, .395), (.03, .395)], .022), light("coal", 2.4))
    box = L.add(poly([(-.375, -.345), (.375, -.345), (.40, .235), (-.40, .235)], [.09, .09, .06, .06]), O, shade=.065)
    L.mark(rrect(-.5, .155, 1, .2, 0) & box, light(O, 1.2)); L.mark(rrect(-.5, -.5, 1, .225, 0) & box, shadow(O))
    L.mark(rrect(-.5, -.285, 1, .150, 0) & box, "ink")
    for i in range(-1, 7): L.mark(poly([(-.45 + i * .155, -.266), (-.372 + i * .155, -.266), (-.307 + i * .155, -.154), (-.385 + i * .155, -.154)], .004) & box, "taxi")
    L.edge(box); L.add(rrect(-.340, -.072, .68, .205, .035), "night", shade=False, line=.022)
    L.mark(letters("BLACK BOX", 0, -.015, .126), "white")
    for x in (-.342, .342): L.mark(ell(x, .193, .019), "#b5501f")
    L.mark(stroke([(-.280, .195), (-.06, .195)], .030), "white", .95); L.mark(ell(.0, .195, .015), "white", .95)
    a.save()


def pilot_hat():
    a = Loot("pilot_hat", "runway"); L = Lean(a, 9, (0, -.02)); N = "#4468e0"; G = "gold"
    visor = blob([(-.27, -.06), (-.285, -.17), (-.17, -.295), (0, -.345), (.17, -.295), (.285, -.17), (.27, -.06), (0, -.12)])
    L.add(visor, "#3c4383", shade=.035)
    L.mark(stroke([(-.215, -.195), (-.12, -.265), (.0, -.292)], [.02, .045, .02]), "#a9b4f2"); L.mark(ell(.052, -.289, .014), "#a9b4f2")
    crown = blob([(-.43, .20), (-.36, .30), (-.18, .345), (0, .40), (.18, .345), (.36, .30), (.43, .20), (.32, .06), (.275, -.02), (0, -.07), (-.275, -.02), (-.32, .06)])
    L.add(crown, N, shade=False); L.mark(crown - move(crown, -.062, .030), shadow(N))
    top = blob([(-.44, .20), (-.36, .32), (-.18, .365), (0, .42), (.18, .365), (.36, .32), (.44, .20), (.22, .255), (0, .305), (-.22, .255)]) & crown
    L.mark(top, light(N, 1.5)); L.mark(stroke([(-.45, .200), (-.22, .255), (0, .305), (.22, .255), (.45, .200)], .022) & crown, "#2b3a8c"); L.edge(crown)
    belt = blob([(-.280, .04), (-.14, -.005), (0, -.02), (.14, -.005), (.280, .04), (.275, -.10), (.14, -.15), (0, -.168), (-.14, -.15), (-.275, -.10)])
    L.add(belt, "#2b3a8c", shade=False); L.mark(stroke([(-.30, -.045), (-.14, -.102), (0, -.120), (.14, -.102), (.30, -.045)], .040) & belt, G); L.edge(belt, .024)
    wing = unary_union([stroke(q, w) for q, w in (([(.02, .135), (.14, .175), (.285, .235)], [.08, .075, .030]), ([(.02, .120), (.13, .135), (.245, .170)], [.08, .07, .026]), ([(.02, .100), (.10, .098), (.195, .110)], [.07, .055, .022]))])
    with a.group(): L.add(wing, G); L.add(flip(wing), G)
    L.add(ell(0, .125, .082), "shell", shade=.018, line=.024); L.mark(ring(.004, .122, .042, .017), "#ffe0b8"); L.mark(ell(.004, .122, .012), "#ffe0b8")    # a shell with wings: fly snail class
    L.mark(gleam(crown, .03, .036, rrect(-.45, .12, .26, .3, 0)), "white", .95)
    a.save()


def perfume():
    a = Loot("perfume", "runway"); L = Lean(a, 3); K, P, G = "#ff6fb5", "#ffdcee", "gold"
    body = poly([(-.285, -.435), (.285, -.435), (.365, -.205), (.225, -.030), (-.225, -.030), (-.365, -.205)], [.08, .08, .10, .07, .07, .10])
    fly = lambda g: move(turn(g, -45), .088, .229)                                                  # the stopper, cleared for take-off
    L.add(fly(jet(.92)), G, shade=.024, line=.024); L.mark(fly(stroke([(-.011, .150), (-.020, -.02)], .021)), light(G, 2.6))
    L.add(rrect(-.120, -.055, .24, .095, .035), G, shade=.022, line=.024); L.mark(stroke([(-.080, .010), (-.015, .010)], .020), light(G, 2.6))
    L.add(body, P, shade=False); b = L(body)
    a.mark(blob([(-.6, -.135), (-.2, -.150), (.1, -.117), (.6, -.140), (.6, -.7), (-.6, -.7)]) & b, K); a.mark(b - move(b, -.065, .045), shadow(K), .9); L.edge(body)
    L.add(poly([(0, -.118), (.130, -.248), (0, -.378), (-.130, -.248)], .025), "cream", shade=.02, line=.022)                                                # notes of kerosene
    L.mark(drop(.0, -.251, .172), "orange"); L.mark(drop(.004, -.277, .088), "#ffe27a")
    L.mark(gleam(body, .036, .044, rrect(-.45, -.31, .24, .4, 0)), "white", .95)
    a.save()


# ---- stars ----------------------------------------------------------------------------------------
def moon_rock():
    """A lump broken off the moon: old cratered crust outside, still glowing where it broke."""
    a = Loot("moon_rock", "space"); L = Lean(a, 0, (.02, .0)); M = "#a594e6"; G = "#6fefff"
    crust = [(-.23, -.34), (-.36, -.22), (-.42, -.03), (-.385, .16), (-.27, .30), (-.09, .38), (.10, .37), (.25, .285)]
    o = [(.345, .165), (.265, .060), (.380, -.065), (.245, -.115), (.235, -.285), (.095, -.230), (-.02, -.375), (-.110, -.280)]
    i = [(.25, .285), (.205, .155), (.130, .050), (.140, -.065), (.015, -.095), (-.035, -.210), (-.15, -.235), (-.23, -.34)]
    g = poly(crust + o, [.04, .12, .14, .14, .14, .14, .14, .05] + [.028] * 8)
    L.add(g, M, shade=False)
    L.mark(g - move(g, .070, -.075), light(M, 1.4)); L.mark((g - move(g, -.02, .06)) & rrect(-.5, -.5, .5, .5, 0), shadow(M, .8))
    L.mark(Polygon(i + [(-.23, -.6), (.6, -.6), (.6, .3)]) & g, G)
    for q, col in (((i[0], o[0], i[1]), "#39c8f2"), ((i[1], o[0], o[1], i[2]), "#cdfcff"), ((i[3], o[2], o[3]), "#39c8f2"), ((i[3], o[3], o[4], i[4]), "#cdfcff"), ((i[4], o[5], i[5]), "#39c8f2"), ((i[5], o[5], o[6]), "#cdfcff"), ((i[6], o[7], i[7]), "#39c8f2")):
        L.mark(Polygon(q) & g, col)
    L.mark(stroke(i, .024, smooth=False) & g, "ink"); L.edge(g)
    for x, y, r in ((-.140, .060, .145), (.085, .245, .062), (-.285, -.165, .052)):
        c = ell(x, y, r, r * .84); L.mark(c, shadow(M, 2.0)); L.mark(c - move(c, -r * .14, r * .22), light(M, 1.9))
    L.mark(spark(-.275, .215, .056), "white"); L.mark(spark(.235, -.028, .048), "white")
    a.glow(.10, -.12, .62, G, 1.1)
    a.save()


def space_helmet():
    a = Loot("space_helmet", "space"); L = Lean(a); W = "#f6f5ff"
    a.add(stroke([(-.345, .05), (-.385, .20), (-.375, .33)], .035), "steel", shade=False, line=.02); a.add(ell(-.375, .355, .045), "coral", shade=.012, line=.022)
    neck = a.add(rrect(-.265, -.425, .53, .17, .055), "steel", shade=False); a.mark(rrect(-.5, -.5, 1, .106, 0) & neck, shadow("steel")); a.mark(rrect(-.5, -.395, 1, .050, 0) & neck, "coral"); L.edge(neck)
    dome = a.add(ell(.01, .03, .365, .355), W, shade=.07)
    a.add(ell(-.325, .0, .082, .112), "coral", shade=.022); a.mark(ell(-.335, .012, .040, .062), light("coral", 1.5))
    visor = blob([(-.20, .135), (-.06, .225), (.16, .215), (.295, .10), (.305, -.06), (.20, -.185), (.0, -.22), (-.17, -.15), (-.235, -.005)])
    a.add(puff(visor, .040), "#8d97bd", shade=False); a.add(visor, "gold", shade=False)
    a.mark(visor & blob([(-.5, -.02), (-.1, .0), (.2, -.005), (.5, -.04), (.5, -.5), (-.5, -.5)]), "#ff9a2e"); a.mark(visor & blob([(-.5, -.12), (.0, -.10), (.5, -.15), (.5, -.5), (-.5, -.5)]), "#f2701f")
    a.mark((visor - move(visor, .02, -.035)) & rrect(-.5, .0, 1, 1, 0), "#ffe58a"); L.edge(visor)
    a.mark(snail(.115, .012, .50), "#8c3318")                                                       # whoever found it is having a good look
    a.mark(gleam(visor, .036, .060, rrect(-.3, .02, .20, .3, 0)), "white", .96); a.mark(ell(-.045, .163, .022), "white", .96)
    a.mark(gleam(dome, .028, .028, rrect(-.24, .25, .22, .2, 0)), "#c4cbee")
    a.save()


def alien_ticket():
    a = Loot("alien_ticket", "space"); L = Lean(a, -10, (0, 0)); G, D = "#c4f74f", "#3d2f8f"
    n = 10; zig = [(-.30 + i * .06, -.425 if i % 2 == 0 else -.385) for i in range(n + 1)]
    g = poly(zig + [(.315, .0), (.295, .42), (-.305, .42), (-.29, .0)], [.006] * 11 + [.3, .05, .05, .3])
    L.add(g, G, shade=False); L.mark((g - move(g, .044, 0)) & rrect(-.5, -.5, .28, 1, 0), "#ecffb0"); L.mark((g - move(g, -.034, 0)) & rrect(.262, -.5, .5, 1, 0), "#5fdc6a")
    L.mark(rrect(-.5, .255, 1, .3, 0) & g, "#6a55e8"); L.mark(rrect(-.5, .244, 1, .022, 0) & g, "ink"); L.edge(g)
    for i, x in enumerate((-.205, -.105, -.005, .095, .195)): L.mark(glyph((3, 0, 5, 1, 4)[i], x, .333, .084), G)
    L.mark(ell(-.005, .035, .175), "#ecffb0")
    hat = pie(-.005, .048, .075, 0, 180); L.mark(hat, "#7fe9ff"); L.mark(ell(-.005, .038, .135, .045), D); L.mark((hat.buffer(.011) - hat.buffer(-.011)), D)      # no hovering at any time
    for x in (-1, 0, 1): L.mark(stroke([(-.005 + x * .058, -.020), (-.005 + x * .078, -.078)], .022), D)
    L.mark((ring(-.005, .035, .168, .042) | stroke([(-.123, .153), (.113, -.083)], .042)), "red")
    for j, (y, w) in enumerate(((-.205, 5), (-.300, 4))):
        for i in range(w): L.mark(glyph(i * 3 + j * 2 + 1, -.205 + i * .10, y, .072), D)
    a.glow(0, 0, .75, G, 1.0)
    a.save()


def star_jar():
    a = Loot("star_jar", "space", text=True); L = Lean(a, 5, (0, -.01)); B = "#545ee6"; Y = "#ffd437"
    jar = blob([(-.225, .215), (-.30, .115), (-.335, -.08), (-.318, -.30), (-.20, -.415), (.20, -.415), (.318, -.30), (.335, -.08), (.30, .115), (.225, .215)])
    L.add(jar, B, shade=False); L.mark(ell(0, -.17, .285, .245), "#6f70f8"); L.mark(ell(0, -.20, .215, .185), "#8f86ff")
    j = L(jar); a.mark(j - move(j, -.055, .04), "#3a37b4"); L.mark((jar - puff(jar, -.034)), "#8fa2ff", .9); L.edge(jar)
    def sleeper(x, y, r, t, mouth):
        F = Lean(a, 5 + t, L.pt((x, y))); body = F.add(star(0, 0, 5, r, r * .60, 0, r * .28), Y, shade=r * .17, line=.024)
        for s in (-1, 1): F.mark(ell(s * r * .50, -r * .17, r * .12, r * .075) & puff(body, -.012), "coral", .8)
        for s in (-1, 1): F.line([(s * r * .31 + r * .20 * u, r * (.10 - .17 * (1 - u * u))) for u in (-1, -.55, 0, .55, 1)], max(.017, r * .115), taper=False)
        if mouth: F.mark(ell(0, -r * .29, r * .095, r * .115), "#b5491f")
    sleeper(.155, -.265, .145, -20, False); sleeper(.095, -.015, .120, 24, False); sleeper(-.095, -.195, .200, 10, True)
    for x, y, s in ((-.165, .030, .085), (-.085, .095, .115)): L.mark(letters("z", x, y, s), "#dfe4ff")
    lid = L.add(rrect(-.26, .215, .52, .165, .045), "coral", shade=.032); L.mark(rrect(-.5, .215, 1, .045, 0) & lid, shadow("coral", .9)); L.edge(lid)
    for i in range(5): L.line([(-.16 + i * .08, .282), (-.16 + i * .08, .340)], .018, shadow("coral", 1.3), taper=False)
    L.mark(stroke([(-.215, .345), (-.215, .290)], .028), "white", .9)
    L.mark(stroke([(-.262, .03), (-.280, -.14), (-.262, -.27)], .036), "white", .92); L.mark(ell(-.222, .10, .020), "white", .92)
    a.glow(0, -.18, .6, "butter", 1.1)
    a.save()


def tiny_planet():
    a = Loot("tiny_planet", "space"); L = Lean(a); T, R = "#35cdbd", "#ff8dbd"; c = (0, -.125)
    at = lambda g: move(turn(g, 15), *c)
    H = Lean(a, 7, (-.030, .135))                                                                   # home
    H.add(rrect(.052, .10, .080, .170, .014), "#e0607c", shade=.016, line=.024)
    H.add(rrect(-.118, -.05, .236, .18, .015), "cream", shade=False); H.mark(rrect(.072, -.05, .06, .18, 0), shadow("cream", .8)); H.edge(rrect(-.118, -.05, .236, .18, .015), .024)
    H.add(poly([(-.185, .100), (.185, .100), (.0, .265)], .030), "red", shade=.025, line=.024); H.mark(stroke([(-.115, .135), (-.03, .210)], .022), light("red", 2.2))
    H.mark(rrect(-.052, .006, .104, .078, .012), "#5a3a5e"); H.mark(rrect(-.040, .017, .080, .056, .006), "#ffd447"); H.mark(rrect(-.005, .017, .010, .056, 0), "#5a3a5e")
    ball = a.add(ell(*c, .268), T, shade=.055)
    for q, w, col in (([(-.4, .085), (-.1, .135), (.1, .10), (.4, .14)], .046, light(T, 1.3)), ([(-.4, -.17), (-.05, -.135), (.12, -.175), (.4, -.14)], .05, shadow(T, .9))): a.mark(at(stroke(q, w)) & ball, col)
    L.edge(ball); band = at(ell(0, 0, .450, .140) - ell(0, 0, .328, .068)) - (puff(ball, .012) & at(rrect(-.6, 0, 1.2, .6, 0)))         # in front below, behind above
    a.add(band, R, shade=False, line=False); a.mark(band - move(band, -.012, .024), shadow(R)); a.mark(band & at(ell(0, 0, .390, .104)), light(R, 1.4)); L.edge(band, .024)
    a.mark(gleam(ball, .035, .040, rrect(-.3, -.1, .18, .3, 0)), "white", .92)
    a.glow(-.03, .18, .28, "amber", 1.2)
    a.save()


if __name__ == "__main__":
    draw(anchor, rubber_duck, bottle, life_ring, crab, peanuts, neck_pillow, black_box, pilot_hat, perfume, moon_rock, space_helmet, alien_ticket, star_jar, tiny_planet,
         sheet="sheet_cargo_b", cols=5)
