"""The cast: everyone who is stuck in traffic, and the helpers on the pavement.

Drivers are head and shoulders on the window sill at (0,0), in two moods: `idle` (bored, each in their own way) and `wow`.
A car window shows only y = .02 to .42, so eyes sit at about y = .28 and whatever makes the joke stays below .42; ears may go higher."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *

PLUM, TONGUE = "#7a2450", "coral"


# ---- helpers ----------------------------------------------------------------------------------------
class Toon(Art):
    """Art with a `pose`: everything drawn inside it is turned, stretched and moved, so that a head can lean or jump."""
    _m = ()

    @contextmanager
    def pose(self, deg=0, about=(0, .05), dx=0, dy=0, sx=1, sy=1):
        old = self._m; self._m = ((deg, about, dx, dy, sx, sy),) + old
        yield
        self._m = old

    def _t(self, g):
        for deg, about, dx, dy, sx, sy in self._m: g = move(turn(grow(g, sx, sy, about), deg, about), dx, dy)
        return g

    def add(self, g, *k, **kw): super().add(self._t(g), *k, **kw); return g
    def mark(self, g, *k, **kw): super().mark(self._t(g), *k, **kw); return g
    def line(self, pts, *k, **kw): return super().line(list(self._t(LineString(pts)).coords), *k, **kw)


def person(name, **kw): return Toon(name, outer=.034, inner=.018, poses=True, **kw)


def over(x, y, deg=0):
    """Everything above a slanted line through (x, y)."""
    return move(turn(rrect(-2, 0, 4, 2, 0), deg), x, y)


def eye(a, x, y, r, ry=None, look=(.28, -.10), pupil=.50, lid=.5, tilt=0, skin="tan", white="white", iris=None, w=.020):
    """A bored eye. lid: how far it hangs down (0 open, 1 shut); tilt: its slant in degrees."""
    ry = ry or r; e = ell(x, y, r, ry); a.add(e, white, shade=False, line=.016)
    px, py = x + look[0] * r, y + look[1] * ry
    if iris: a.mark(ell(px, py, pupil * 1.75 * r, pupil * 1.75 * ry) & e, iris)
    a.mark(ell(px, py, pupil * r, pupil * ry) & e, "ink"); yy = y + ry * (1 - 2 * lid); gx, gy = px - .42 * pupil * r, py + .10 * ry
    if gy < yy + math.tan(math.radians(tilt)) * (gx - x) - w / 2: a.mark(ell(gx, gy, .30 * pupil * r) & e, "white")                # no glint if the lid would leave a speck of it
    if lid > 0:
        a.mark(ell(x, y, r + .014, ry + .014) & over(x, yy, tilt), skin)
        c, s = math.cos(math.radians(tilt)), math.sin(math.radians(tilt)); seg = LineString([(x - c, yy - s), (x + c, yy + s)]) & puff(e, .008)
        a.line(list(seg.coords), w, taper=False)


def pop(a, x, y, r, ry=None, iris=TONGUE, look=(.12, 0)):
    """A startled eye: huge white, tiny pupil."""
    ry = ry or r; a.add(ell(x, y, r, ry), "white", shade=False, line=.016)
    a.mark(ell(x + look[0] * r, y + look[1] * r, r * .44), iris); a.mark(ell(x + look[0] * r, y + look[1] * r, r * .21), "ink")


def shut(a, x, y, r, dip=.45, w=.024, color="ink"):
    """A closed eye: one sagging arc."""
    a.line([(x + r * u, y - r * dip * (1 - u * u)) for u in (-1, -.5, 0, .5, 1)], w, color)


def gasp(a, x, y, rx, ry, tongue=True):
    g = a.add(ell(x, y, rx, ry), PLUM, shade=False, line=.016)
    if tongue: a.mark(ell(x, y - ry * .62, rx * .74, ry * .46) & puff(g, -.006), TONGUE)


BUST = blob([(-.21, -.11), (-.20, .03), (-.10, .10), (.10, .10), (.20, .03), (.21, -.11)])
def bust(a, color): return a.add(BUST, color, shade=.03)


def inside(g): return puff(g, -.006)                                # so that a patch of colour stops at the inner line


def melt(g, r=.014):
    """Round off every corner, inside and out."""
    return g.buffer(r, 12).buffer(-2 * r, 12).buffer(r, 12)


def contour(g, o):
    """The kit's outer contour as a shape, for `plain` parts that must join another part without a seam."""
    return unary_union([g.buffer(o, 12), move(g, o * .26, -o * .40).buffer(o, 12)])


def taper(g, o0, o1, y0, y1, n=24):
    """A contour that grows from o0 at height y0 to o1 at height y1: a thick outline that runs out where two parts join."""
    k = [i / (n - 1) for i in range(n)]
    return melt(unary_union([contour(g & over(0, y0 + (y1 - y0) * t), o0 + (o1 - o0) * t) for t in k]), .010)


def lit(a, pts, color, w=.020, alpha=.75):
    """The light catching a round head at the upper left."""
    a.mark(stroke(pts, [w * .4, w, w, w * .4]), light(color, 1.7), alpha)


# ---- drivers ----------------------------------------------------------------------------------------
def dog():
    """Twenty-two years at the same office. Sighs."""
    a = person("dog"); T, E, M = "#e39a56", "#8f4e33", "#fff3dc"; lid = shadow(T, .55)
    skull = blob([(-.145, .27), (-.135, .365), (-.05, .42), (.06, .42), (.14, .37), (.158, .27), (.14, .16), (-.125, .16)])
    for mood in ("idle", "wow"):
        wow = mood == "wow"
        with a.part(mood):
            with a.pose(dy=.015 if wow else 0):
                if wow: a.add(blob([(.095, .375), (.12, .445), (.175, .490), (.235, .475), (.262, .395), (.240, .335), (.210, .385), (.175, .375), (.145, .31)]), E, shade=.025)
                else: a.add(blob([(.10, .40), (.17, .395), (.222, .31), (.240, .19), (.222, .10), (.185, .085), (.155, .15), (.13, .27)]), E, shade=.025)
            bust(a, "#a8dcff")
            for s in (-1, 1): a.add(poly([(.005, .062), (s * .075, .085), (s * .085, .030), (s * .040, .010)], .008), "white", shade=False)
            a.add(poly([(-.022, .030), (.032, .030), (.058, -.10), (-.048, -.10)], .008), "red", shade=.015); a.add(rrect(-.032, .018, .074, .046, .014), "red", shade=.012)
            with a.pose(dy=.015 if wow else 0):
                with a.group():
                    a.add(skull, T); a.add(blob([(-.138, .145), (-.105, .205), (-.02, .24), (.10, .245), (.19, .20), (.214, .13), (.170, .070), (.06, .048), (-.06, .050), (-.125, .085)]), M)
                a.mark(blob([(-.01, .22), (.005, .36), (.0, .44), (.075, .44), (.065, .36), (.08, .22)]) & inside(skull), M)
                if wow: pop(a, -.062, .295, .072); pop(a, .105, .30, .072)
                else: eye(a, -.062, .288, .054, look=(.3, -.25), tilt=16, skin=lid); eye(a, .100, .292, .054, look=(.3, -.25), tilt=-16, skin=lid)
                a.add(ell(.085, .222, .052, .036), "ink", shade=False, line=False); a.mark(ell(.068, .234, .016, .009), "white", .9)
                if wow:
                    gasp(a, .075, .115, .060, .062)
                    a.add(blob([(-.090, .385), (-.12, .450), (-.175, .495), (-.235, .480), (-.262, .400), (-.240, .340), (-.210, .390), (-.175, .380), (-.145, .315)]), E, shade=.025)
                else:
                    a.line([(.085, .19), (.082, .145)], .018, taper=False); a.line([(-.055, .112), (.0, .100), (.050, .115), (.082, .148), (.118, .115), (.160, .110), (.19, .130)], .020)
                    a.add(blob([(-.085, .405), (-.155, .405), (-.215, .32), (-.240, .19), (-.222, .085), (-.175, .065), (-.140, .13), (-.118, .25)]), E, shade=.025)
                    lit(a, [(-.212, .19), (-.200, .29), (-.165, .365)], E)
    a.save()


def hamster():
    """Headphones on, where her ears aren't."""
    a = person("hamster"); G, M, H = "#ffab45", "#fff3dc", "teal"; lid = shadow(G, .55)
    head = blob([(0, .405), (.115, .39), (.175, .32), (.200, .23), (.215, .14), (.175, .065), (.06, .042), (-.06, .042), (-.175, .065), (-.215, .14), (-.200, .23), (-.175, .32), (-.115, .39)])
    for mood in ("idle", "wow"):
        wow = mood == "wow"
        with a.part(mood):
            bust(a, "grape"); a.add(stroke([(-.18, .06), (-.08, .01), (.08, .01), (.18, .06)], .07), light("grape", .6), shade=.015)
            with a.pose(dy=.015 if wow else 0):
                for s in (-1, 1): a.add(ell(s * .125, .435, .058), G, shade=False); a.mark(ell(s * .125, .435, .032), "pink")
                a.add(head, G)
                C = inside(head) & (ell(-.12, .125, .125, .105) | ell(.135, .125, .125, .105) | ell(.01, .12, .09, .13)); a.mark(C, M); a.mark(blob([(-.02, .23), (-.005, .34), (-.025, .42), (.055, .42), (.035, .34), (.05, .23)]) & inside(head), M)
                a.mark(C - move(head, -.034, .044), shadow(M, .9), .6)
                a.add(stroke([(-.205, .26), (-.185, .36), (-.11, .415), (0, .435), (.11, .415), (.185, .36), (.205, .26)], .042), H, shade=.01)
                if wow: pop(a, -.072, .280, .072); pop(a, .098, .285, .072)
                else: eye(a, -.074, .268, .054, lid=.52, skin=lid); eye(a, .098, .271, .054, lid=.52, skin=lid)
                for s in (-1, 1): a.add(rrect(s * .205 - .038, .165, .076, .145, .034), H, shade=.018); a.mark(rrect(s * .205 - .018, .20, .016, .07, .008), light(H, 1.6), .9)
                if wow:
                    R = (1.08, .84, 1.14, .88, 1.02, .82, 1.12, .86, 1.20, .86, 1.06, .86)
                    a.add(melt(blob([(.040 + .124 * r * math.cos(TAU * i / 12 + .25), .138 + .080 * r * math.sin(TAU * i / 12 + .25)) for i, r in enumerate(R)]), .026), "pink", shade=.016); a.mark(ell(-.030, .166, .018, .009, 28), "white", .9)
                    for x, y, r in ((-.135, .112, .014), (.180, .112, .011)): a.mark(ell(x, y, r), "pink")
                    g = a.add(ell(.040, .126, .048, .050), PLUM, shade=False, line=.016); a.mark(rrect(.010, .138, .060, .042, .008) & puff(g, -.004), "white"); a.line([(.040, .140), (.040, .172)], .010, taper=False)
                else:
                    a.mark(ell(.02, .218, .022, .016), "rose"); a.add(ell(.048, .130, .076), "pink", shade=.018); a.mark(ell(.020, .165, .020, .013, 35), "white", .95)
    a.save()


def duck():
    """On the phone. Has been since the last junction."""
    a = person("duck"); G, B, W, C = "#1fae7c", "#ffb529", "#d5d9ea", "#a35f43"; lid = shadow(G, .5)
    for mood in ("idle", "wow"):
        wow = mood == "wow"
        with a.part(mood):
            bust(a, C)
            with a.pose(dy=.01 if wow else 0):
                with a.group(): a.add(stroke([(.0, .150), (.0, .25)], .19), G); a.add(ell(.002, .290, .158, .125), G)
                a.mark(ell(.140, .31, .03, .07), G) if not wow else a.mark(ell(-.146, .300, .012, .030), "ink")
            a.add(blob([(-.118, .105), (-.04, .088), (.04, .088), (.118, .105), (.135, .060), (.06, .030), (-.06, .030), (-.135, .060)]), "white", shade=.014)
            with a.pose(dy=.01 if wow else 0):
                if wow:
                    a.add(blob([(.01, .22), (.12, .215), (.195, .19), (.185, .105), (.135, .060), (.075, .085), (.02, .15)]), PLUM, shade=False); a.mark(ell(.115, .105, .050, .024, -28), TONGUE)
                    a.add(blob([(.005, .165), (.035, .095), (.095, .040), (.165, .040), (.200, .075), (.180, .098), (.135, .080), (.090, .100), (.045, .165)]), shadow(B, .9), shade=False)
                else:
                    a.add(blob([(.01, .215), (.12, .205), (.195, .195), (.175, .155), (.09, .155), (.02, .18)]), PLUM, shade=False)
                    a.add(blob([(.01, .185), (.06, .148), (.13, .122), (.195, .125), (.205, .150), (.165, .163), (.10, .170), (.05, .195)]), shadow(B, .9), shade=False)
                a.add(blob([(-.005, .215), (.005, .270), (.06, .300), (.13, .285), (.205, .250), (.250, .212), (.222, .188), (.13, .190), (.04, .192)]), B, shade=.022); a.mark(ell(.115, .262, .014, .007, -12), "ink"); a.mark(ell(.045, .275, .022, .010, 20), "white", .7)
                if wow: pop(a, -.060, .312, .076); pop(a, .092, .326, .068)
                else: eye(a, -.058, .318, .060, look=(.25, .25), lid=.40, skin=lid); eye(a, .086, .328, .052, look=(.25, .25), lid=.40, skin=lid)
            with a.pose(deg=12 if not wow else 24, about=(-.15, .15), dx=0 if not wow else -.058, dy=0 if not wow else .150):
                a.add(rrect(-.202, .115, .104, .205, .024), "rose", shade=.014); a.mark(rrect(-.183, .262, .030, .036, .010), "ink")
            # a wing, folded round the phone: three pointed feathers at the tip, the blue band below them
            wing = [blob([(-.200, -.11), (-.242, -.02), (-.256, .07), (-.252, .150), (-.218, .205), (-.160, .210), (-.112, .10), (-.098, .0), (-.085, -.11)])]
            for x, y, d, l, w in ((-.136, .192, 22, .075, .040), (-.118, .146, 4, .078, .040), (-.132, .102, -14, .066, .036)) if not wow else ((-.222, .206, 108, .076, .038), (-.170, .216, 74, .080, .040), (-.124, .172, 32, .072, .037)):
                wing.append(turn(blob([(x - l, y), (x - l * .2, y + w), (x + l * .62, y + w * .55), (x + l, y), (x + l * .62, y - w * .55), (x - l * .2, y - w)]), d, (x, y)))
            wing = a.add(melt(unary_union(wing), .004), W, shade=.020)
            for y, h, c in ((.038, .054, "white"), (.048, .034, "blue")): a.mark(turn(rrect(-.30, y, .25, h, .004), -10, (-.19, .07)) & puff(wing, -.009), c)
    a.save()


def sheep():
    """Was only popping out for milk. In her dressing gown."""
    a = person("sheep"); W, F, R = "#fffaf0", "#eeb088", "rose"; lid = shadow(F, .7)
    for mood in ("idle", "wow"):
        wow = mood == "wow"
        with a.part(mood):
            bust(a, "mint")
            for s in (-1, 1): a.add(blob([(s * .03, .0), (s * .10, .115), (s * .165, .085), (s * .12, .02), (s * .04, -.10), (s * .005, -.10)]), "#c9f7e6", shade=.01)
            with a.pose(dy=.015 if wow else 0):
                with a.group():
                    a.add(ell(0, .25, .16, .14), W)
                    for x, y, r in ((-.140, .13, .060), (-.180, .215, .060), (-.160, .310, .066), (-.085, .378, .064), (.01, .405, .070), (.10, .378, .064), (.168, .310, .066), (.186, .215, .060), (.148, .13, .060)): a.add(ell(x, y, r), W)
                a.add(blob([(-.112, .235), (-.10, .31), (.012, .34), (.125, .31), (.138, .235), (.118, .13), (.082, .055), (.015, .036), (-.052, .055), (-.090, .13)]), F, shade=.03)
                a.mark(ell(.018, .092, .070, .050), light(F, 1.2))
                for s in (-1, 1): a.add(blob([(s * .11, .275), (s * .16, .295), (s * .220, .250), (s * .245, .180), (s * .205, .165), (s * .150, .205)]) if not wow else blob([(s * .115, .262), (s * .155, .30), (s * .210, .335), (s * .252, .330), (s * .238, .275), (s * .17, .232)]), F, shade=.015)
                if wow: pop(a, -.052, .230, .066); pop(a, .088, .235, .066)
                else:
                    eye(a, -.056, .210, .048, .050, look=(.42, -.20), lid=.40, w=.018, tilt=8, skin="#8f9df0"); eye(a, .090, .213, .048, .050, look=(.42, -.20), lid=.40, w=.018, tilt=-8, skin="#8f9df0")
                if wow: gasp(a, .02, .092, .040, .042)
                else: a.mark(ell(.004, .122, .009, .006) | ell(.036, .122, .009, .006), shadow(F, 2.2)); a.mark(heart(.020, .078, .052), R)
                with a.group():
                    for x, y, r in ((-.070, .330, .052), (.015, .345, .060), (.102, .330, .052)): a.add(ell(x, y, r), W)
            for i, (x, y, d, w) in enumerate(((-.150, .372, 38, .112), (.012, .368, 0, .136), (.172, .372, -38, .112))):                    # curlers, the big one on the fringe, where a window shows it
                with a.pose(deg=d + (0 if not wow else (30, -18, -35)[i]), about=(x, y), dx=0 if not wow else (-.015, .01, .02)[i], dy=0 if not wow else (.058, .104, .056)[i]):
                    a.add(rrect(x - w / 2, y - .045, w, .090, .030), "pink", shade=.016)
                    for k in (-.23, 0, .23): a.mark(rrect(x + k * w - .0055, y - .033, .011, .066, .005), R)
    a.save()


def bear():
    """Long haul. Brought a neck pillow for the bikeway."""
    a = person("bear"); B, M, P = "#bd7842", "#f4d3a2", "#9b72f4"
    for mood in ("idle", "wow"):
        wow = mood == "wow"
        with a.part(mood):
            bust(a, "red")
            a.mark(puff(BUST, -.009) & unary_union([rrect(x - .012, -.15, .024, .3, 0) for x in (-.15, .0, .15)] + [rrect(-.3, -.065, .6, .024, 0)]), "ink", .35)
            with a.pose(deg=0 if wow else 9, about=(0, .05), dy=.02 if wow else -.015):
                for s in (-1, 1): a.add(ell(s * .150, .385, .060), B, shade=.015); a.mark(ell(s * .150, .380, .032), M)
                a.add(blob([(0, .42), (.11, .405), (.185, .33), (.212, .22), (.185, .12), (.08, .04), (-.08, .04), (-.185, .12), (-.212, .22), (-.185, .33), (-.11, .405)]), B, shade=.04)
                lit(a, [(-.180, .25), (-.162, .325), (-.105, .375)], B)
                a.add(ell(.015, .165, .115, .088), M, shade=.02, line=False)
                if wow: pop(a, -.088, .285, .074); pop(a, .105, .29, .074)
                else: shut(a, -.092, .272, .054, w=.026); shut(a, .112, .272, .054, w=.026)
                a.add(ell(.018, .225, .048, .032), "ink", shade=False, line=False); a.mark(ell(.002, .236, .015, .008), "white", .9)
                if wow: gasp(a, .02, .135, .050, .048)
                else: a.mark(drop(.052, .118, .050), "sky"); a.add(ell(.025, .150, .028, .022), PLUM, shade=False, line=.014)
            with a.pose(dy=.02 if wow else 0):
                pad = a.add(stroke([(-.190, .145), (-.205, .05), (-.11, .010), (.0, .0), (.11, .010), (.205, .05), (.190, .145)], [.07, .10, .11, .11, .11, .10, .07]), P, shade=.025)
                a.mark(stroke([(-.172, .145), (-.165, .075), (-.10, .046), (.0, .038), (.10, .046), (.165, .075), (.172, .145)], [.014, .022, .024, .024, .024, .022, .014]) & puff(pad, -.009), "#d3b8ff")
                a.mark(stroke([(-.222, .085), (-.205, .045), (-.145, .025)], .018), "white", .7)
    a.save()


def fox():
    """Could not possibly care less."""
    a = person("fox"); O, W, D, S = "#ff8a35", "#fff6e6", "#70405f", "teal"
    head = blob([(-.10, .385), (0, .375), (.11, .385), (.17, .33), (.200, .25), (.238, .175), (.165, .135), (.11, .09), (.065, .048), (.035, .040), (.005, .048), (-.05, .09), (-.13, .135), (-.232, .175), (-.195, .25), (-.165, .33)])
    agape = blob([(-.10, .385), (0, .375), (.11, .385), (.17, .33), (.200, .25), (.238, .175), (.165, .135), (.115, .085), (.076, .036), (.037, .022), (-.002, .036), (-.05, .085), (-.13, .135), (-.232, .175), (-.195, .25), (-.165, .33)])
    cheeks = blob([(-.25, .17), (-.16, .222), (-.085, .20), (-.015, .165), (.0, .10), (.04, .02), (-.05, .06), (-.14, .11)]) | blob([(.25, .17), (.175, .222), (.135, .20), (.085, .165), (.07, .10), (.03, .02), (.12, .06), (.18, .11)]) | ell(.037, .066, .052, .062)
    for mood in ("idle", "wow"):
        wow = mood == "wow"
        with a.part(mood):
            bust(a, "#4b4f8a")
            a.add(move(stroke([(-.17, .07), (-.07, .005), (.07, .005), (.17, .07)], .090), 0, .010 if wow else 0), S, shade=.02)
            with a.pose(deg=0 if wow else 6, about=(0, .05), dy=.018 if wow else .0):
                for s in (-1, 1):
                    k = .02 if wow else 0
                    a.add(poly([(s * .185, .27), (s * .208, .50 + k), (s * .030, .37)], [.02, .026, .02]), O, shade=.02); a.mark(poly([(s * .168, .31), (s * .188, .455 + k), (s * .080, .37)], .012), D)
                face = a.add(agape if wow else head, O, shade=.035); lit(a, [(-.150, .285), (-.135, .335), (-.09, .362)], O, .018)
                a.mark(inside(face) & cheeks, W)
                if wow: pop(a, -.068, .265, .072); pop(a, .118, .27, .072)
                else:
                    eye(a, -.070, .245, .056, .046, look=(.55, -.1), lid=.48, skin=shadow(O, .5)); eye(a, .118, .250, .056, .046, look=(.55, -.1), lid=.38, skin=shadow(O, .5))
                    a.line([(-.12, .310), (-.075, .318), (-.03, .305)], .022); a.line([(.08, .318), (.125, .345), (.17, .325)], .022)
                    a.line([(-.124, .248), (-.148, .262)], .013, taper=False); a.line([(.172, .262), (.194, .278)], .013, taper=False)
                a.add(ell(.037, .135, .036, .026), "ink", shade=False, line=False); a.mark(ell(.026, .143, .011, .006), "white", .9)
                if wow: gasp(a, .037, .084, .034, .034)
                else: a.line([(.037, .11), (.037, .092)], .016, taper=False); a.line([(.0, .084), (.037, .090), (.075, .092), (.105, .110)], .018)
            if not wow:
                a.add(blob([(-.215, -.11), (-.222, .0), (-.232, .075), (-.205, .128), (-.145, .142), (-.090, .118), (-.085, .070), (-.118, .030), (-.112, -.11)]), D, shade=.018)
                a.line([(-.165, .098), (-.162, .134)], .012, taper=False); a.line([(-.125, .092), (-.122, .130)], .012, taper=False)
    a.save()


def raccoon():
    """Night shift. Those are not markings."""
    a = person("raccoon"); G, K, W, C = "#b3bad2", "#40365f", "#fffaf0", "blue"
    head = blob([(0, .40), (.12, .385), (.18, .31), (.205, .24), (.242, .155), (.175, .11), (.08, .05), (.02, .04), (-.05, .05), (-.15, .11), (-.235, .155), (-.200, .24), (-.18, .31), (-.12, .385)])
    for mood in ("idle", "wow"):
        wow = mood == "wow"
        with a.part(mood):
            bust(a, "#f4694f"); a.add(move(stroke([(-.135, .075), (-.05, .02), (.05, .02), (.135, .075)], .045), 0, .012 if wow else 0), "cream", shade=.008)
            with a.pose(dy=.012 if wow else 0):
                for s in (-1, 1): a.add(blob([(s * .10, .36), (s * .122, .435), (s * .185, .482), (s * .232, .445), (s * .222, .365), (s * .17, .30)]), G, shade=False); a.mark(blob([(s * .155, .37), (s * .165, .405), (s * .184, .422), (s * .190, .395), (s * .182, .360), (s * .168, .345)]), K)
                a.add(head, G, shade=.035)
                a.mark(inside(head) & (ell(-.18, .145, .09, .05, 20) | ell(.19, .145, .09, .05, -20)), W)
                a.mark(blob([(.0, .26), (-.06, .315), (-.14, .305), (-.195, .225), (-.17, .165), (-.10, .165), (-.03, .20)]) | blob([(.035, .26), (.10, .315), (.17, .305), (.215, .225), (.19, .165), (.13, .165), (.065, .20)]), K)
                a.mark(ell(.02, .125, .085, .075), W)
                if wow: pop(a, -.085, .262, .070); pop(a, .115, .265, .070)
                else:
                    for x in (-.090, .115):
                        eye(a, x, .252, .052, look=(.25, -.2), lid=.50, skin="#6a5a8e")
                        for k in (.018, .036): a.line([(x - .036, .205 - k + .010), (x, .205 - k), (x + .036, .205 - k + .010)], .011, "#a79dd0")
                a.add(ell(.022, .168, .036, .026), "ink", shade=False, line=False); a.mark(ell(.010, .177, .011, .006), "white", .9)
                if wow: gasp(a, .022, .098, .038, .036)
                else: a.line([(-.03, .102), (.02, .096), (.07, .110)], .018); a.add(stroke([(.055, .105), (.175, .128)], .020), "sand", shade=False, line=.012)
            with a.pose(deg=0 if not wow else 12, about=(0, .36), dy=0 if not wow else .06):
                a.add(blob([(-.165, .325), (-.16, .41), (-.085, .470), (.02, .475), (.11, .44), (.15, .36), (.14, .325), (.0, .335)]), C, shade=.03); lit(a, [(-.130, .375), (-.11, .42), (-.06, .448)], C)
                a.add(blob([(-.02, .325), (.08, .365), (.18, .350), (.252, .310), (.235, .292), (.16, .300), (.07, .302)]), shadow(C, .8), shade=False)
                a.add(ell(.0, .412, .036, .032), "amber", shade=False, line=.012)
    a.save()


def penguin():
    """Booked two weeks somewhere warm. Regrets it."""
    a = person("penguin"); N, W, B = "#3f66bd", "#fffaf2", "orange"
    for mood in ("idle", "wow"):
        wow = mood == "wow"
        with a.part(mood):
            with a.pose(dy=.012 if wow else 0):
                h = a.add(blob([(0, .425), (.10, .405), (.17, .335), (.188, .23), (.175, .10), (.14, .0), (-.14, .0), (-.175, .10), (-.188, .23), (-.17, .335), (-.10, .405)]), N, shade=.035)
                a.mark(inside(h) & (ell(-.070, .200, .092, .098) | ell(.098, .200, .086, .098) | ell(.015, .10, .130, .10)), W); lit(a, [(-.155, .30), (-.130, .355), (-.07, .390)] if wow else [(-.105, .370), (-.065, .393), (-.015, .402)], N)
                a.mark(ell(-.125, .158, .028, .019) | ell(.150, .158, .022, .019), "coral", .6)
                if wow: pop(a, -.062, .270, .070); pop(a, .105, .275, .068)
                else: eye(a, -.062, .256, .054, look=(.3, -.05), lid=.46, skin=shadow(N, -.7)); eye(a, .104, .259, .052, look=(.3, -.05), lid=.46, skin=shadow(N, -.7))
                if wow:
                    g = a.add(ell(.050, .150, .052, .058), PLUM, shade=False, line=.016); a.mark(ell(.050, .112, .036, .024) & puff(g, -.008), TONGUE)
                with a.pose(deg=8 if wow else 0, about=(-.03, .20), dy=.008 if wow else 0): a.add(blob([(-.035, .200), (-.005, .236), (.055, .238), (.115, .210), (.155, .176), (.10, .160), (.03, .158)]) if not wow else blob([(-.035, .200), (-.005, .236), (.055, .238), (.115, .212), (.150, .186), (.10, .182), (.03, .180)]), B, shade=.016)
                if not wow: a.add(drop(-.160, .318, .085), "sky", shade=False, line=.014); a.mark(ell(-.168, .305, .010, .014), "white", .9)
            a.add(BUST - poly([(-.07, .13), (.08, .13), (.005, .015)], .0), "#ff7a63", shade=.03)
            for x, y, r in ((-.14, .02, 10), (-.07, -.06, 40), (.04, -.05, 20)): a.mark(star(x, y, 5, .042, .022, r, .01), "butter"); a.mark(ell(x, y, .011), "rose")
            with a.pose(deg=-8 if not wow else -18, about=(.175, .0)):
                a.add(rrect(.163, -.05, .026, .16, .010), "sand", shade=False, line=.014)
                g = a.add(rrect(.122, .082, .108, .150, (.020, .020, .053, .053)), "lime", shade=.018); a.mark(rrect(.10, .124, .16, .040, 0) & puff(g, -.008), "butter"); a.mark(rrect(.141, .108, .014, .085, .007), "white", .85)
            a.add(blob([(.222, -.11), (.235, -.04), (.215, .022), (.165, .036), (.135, .008), (.145, -.05), (.135, -.11)]), N, shade=.015)
    a.save()


def owl():
    """Professor of something. One eye on the road, one eye off."""
    a = person("owl"); P, W, G, D = "#9a86db", "#fff1d6", "pine", "#6c55ad"
    for mood in ("idle", "wow"):
        wow = mood == "wow"
        with a.part(mood):
            bust(a, G)
            with a.pose(deg=0 if wow else -3, dy=.012 if wow else 0):
                head = a.add(blob([(0, .405), (.11, .395), (.190, .32), (.212, .21), (.17, .10), (.07, .045), (-.07, .045), (-.17, .10), (-.212, .21), (-.190, .32), (-.11, .395)]), P, shade=.035)
                for s in (-1, 1): a.mark(ell(s * .097, .225, .108, .112) & inside(head), W)
                a.mark(ell(0, .270, .030, .050), W)
                if wow: pop(a, -.096, .24, .086, iris="amber"); pop(a, .100, .24, .086, iris="amber")
                else:
                    a.add(ell(-.098, .230, .070), P, shade=False, line=.016); a.mark(ell(-.098, .230, .062) - ell(-.098, .205, .075), light(P, .9)); shut(a, -.098, .215, .064, dip=.35, w=.024)
                    eye(a, .098, .232, .072, look=(.2, -.2), pupil=.42, iris="amber", lid=.48, skin=light(P, .5))
                for s in (-1, 1):
                    q = [(s * .004, .262), (s * .075, .322), (s * .160, .338), (s * .258, .345), (s * .225, .395), (s * .130, .415), (s * .050, .390), (0, .350)] if not wow else [(s * .004, .290), (s * .070, .345), (s * .150, .368), (s * .200, .410), (s * .222, .515), (s * .150, .480), (s * .060, .415), (0, .360)]
                    a.add(blob(q), D, shade=.014)
                a.add(blob([(-.040, .195), (-.02, .228), (.022, .228), (.044, .195), (.004, .115)]) if not wow else blob([(-.040, .155), (-.02, .188), (.022, .188), (.044, .155), (.004, .070)]), "amber", shade=.012)
            for s in (-1, 1): a.add(poly([(0, .022), (s * .085, .065), (s * .085, -.025)], .015), "red", shade=.01)
            a.add(ell(0, .02, .024), "red", shade=False)
    a.save()


def alien():
    """Three eyes, three ways of being bored."""
    a = person("alien", bg="space"); P, L = "#ff86c3", "lime"; lid = shadow(P, .7)
    for mood in ("idle", "wow"):
        wow = mood == "wow"
        with a.part(mood):
            bust(a, "#59cfd6"); a.add(stroke([(-.13, .075), (0, .045), (.13, .075)], .055), "butter", shade=.01)
            with a.pose(dy=.012 if wow else 0):
                q = [(.0, .37), (.004, .455), (.050, .508), (.112, .500)] if not wow else [(.0, .37), (.004, .44), (.0, .512)]
                a.add(stroke(q, .056, .042), P, shade=.01); a.add(ell(q[-1][0] + (.014 if not wow else 0), q[-1][1] - (.014 if not wow else 0), .047), L, shade=.014) if not wow else a.add(ell(*q[-1], .037), L, shade=.012); a.mark(ell(q[-1][0] + (0 if not wow else -.010), q[-1][1] + (.004 if not wow else .011), .010), "white", .85)
                a.add(blob([(0, .415), (.12, .405), (.205, .34), (.222, .25), (.17, .155), (.095, .08), (.0, .052), (-.095, .08), (-.17, .155), (-.222, .25), (-.205, .34), (-.12, .405)]), P, shade=.04)
                lit(a, [(-.190, .285), (-.172, .345), (-.12, .378)], P)
                for x, y, r in ((.095, .380, .016), (.135, .362, .010), (-.135, .155, .012)): a.mark(ell(x, y, r), shadow(P, .9), .8)
                if wow: pop(a, -.135, .258, .058, iris="grape"); pop(a, .140, .258, .058, iris="grape"); pop(a, .003, .282, .082, iris="grape")
                else:
                    shut(a, -.138, .258, .050, w=.024); eye(a, .142, .262, .052, look=(.1, .35), lid=.26, tilt=-8, skin=lid); eye(a, .003, .278, .068, look=(.35, -.1), lid=.50, skin=lid)
                if wow: gasp(a, .003, .132, .042, .047)
                else: a.line([(-.05, .130), (-.015, .143), (.02, .130), (.055, .140)], .021)
    a.save()


def astromouse():
    """The cheese has been floating there since Tuesday."""
    a = person("astromouse", bg="space"); M, W, K = "#b7afdc", "#fffaf2", "#8ed2f4"
    dome = ell(0, .258, .232); glass = puff(dome, -.010)
    for mood in ("idle", "wow"):
        wow = mood == "wow"
        with a.part(mood):
            bust(a, W); a.mark(rrect(-.3, -.075, .6, .032, 0) & puff(BUST, -.009), "red")
            a.add(dome, K, shade=False); a.mark(glass - move(glass, -.035, .030), shadow(K, .9), .7)
            a.add(ell(.048, .345, .064), M, shade=False); a.mark(ell(.050, .345, .038), "pink")
            face = a.add(blob([(-.175, .19), (-.155, .275), (-.07, .318), (.030, .300), (.078, .245), (.112, .195), (.122, .155), (.088, .112), (.02, .076), (-.09, .068), (-.155, .11)]), M, shade=.03)
            a.mark(blob([(.130, .165), (.052, .176), (-.013, .146), (-.028, .098), (.022, .050), (.110, .08)]) & inside(face), W)
            a.add(ell(-.128, .335, .078), M, shade=.014); a.mark(ell(-.125, .333, .048), "pink")
            if wow: pop(a, -.070, .222, .060, look=(.2, 0)); pop(a, .044, .232, .054, look=(.2, 0))
            else: eye(a, -.076, .214, .048, look=(.45, .30), lid=.30, tilt=5, skin=shadow(M, .6)); eye(a, .042, .224, .043, look=(.45, .30), lid=.30, tilt=-5, skin=shadow(M, .6))
            if wow: gasp(a, .040, .112, .034, .036)
            else: a.line([(-.012, .112), (.012, .119), (.034, .110), (.054, .117)], .016)
            a.add(ell(.120, .168, .028, .023), "rose", shade=False, line=.014)
            with a.pose(deg=16 if not wow else 50, about=(.16, .30), dx=-.008 if not wow else -.013, sx=.92, sy=.92):
                g = a.add(poly([(.085, .262), (.212, .262), (.212, .350)], [.008, .012, .016]), "taxi", shade=.014, line=.016); a.mark(ell(.172, .288, .014) | ell(.200, .322, .010), shadow("taxi", 1.2))
            a.mark(stroke([(-.207, .250), (-.196, .345), (-.145, .422), (-.085, .455)], [.010, .020, .022, .012]) & glass, "white", .9); a.mark(ell(-.040, .466, .012), "white", .9)
            a.add(rrect(-.165, -.002, .33, .066, .030), "orange", shade=.015)
    a.save()


# ---- helpers on the pavement ------------------------------------------------------------------------
def pigeon():
    """Works here. Has a badge. The head turns at the neck, so that it can peck; the cup is a perk."""
    a = Toon("pigeon", bg="paving", outer=.040, inner=.021); G, N, L, D = "#a3b6de", "#8391d2", "#d3def6", "#4f5488"
    belly = blob([(-.290, .290), (-.238, .415), (-.10, .500), (.06, .525), (.205, .490), (.292, .385), (.290, .265), (.212, .160), (.06, .106), (-.11, .110), (-.238, .180)])
    with a.part("legs", ink=.028):
        for x in (-.092, .066): a.add(unary_union([stroke([(x, .20), (x + .004, .055)], .038)] + [stroke([(x + .004, .058), (x + dx * .6, y + .022), (x + dx, y)], [.040, .036, .030]) for dx, y in ((.092, .022), (.040, .004), (-.046, .014))]), "coral", shade=.012, line=False)
    with a.part("tail", at=(-.230, .290)):
        a.add(blob([(.08, .085), (-.06, .055), (-.165, .010), (-.200, -.038), (-.175, -.072), (-.06, -.065), (.08, -.055)]), N, shade=.02); a.mark(blob([(-.130, .055), (-.170, .020), (-.215, -.03), (-.18, -.09), (-.120, -.08), (-.115, -.005)]), D)
    with a.part("body"):
        a.add(belly, G, shade=.055); a.mark(blob([(.232, .250), (.264, .310), (.255, .385), (.205, .445), (.226, .350)]), light(G, 1.3), .75)
        a.line([(.060, .470), (.105, .385), (.138, .305)], .022, "red", taper=False); a.line([(.232, .440), (.205, .375), (.168, .305)], .022, "red", taper=False)
        with a.pose(deg=6, about=(.155, .25)):
            card = a.add(rrect(.098, .172, .114, .136, .014), "white", shade=.010, line=.018); a.mark(rrect(.098, .280, .114, .030, 0) & puff(card, -.008), "red")
            a.mark(ell(.134, .240, .019) | ell(.134, .212, .027, .015) & puff(card, -.01), N); a.mark(rrect(.168, .236, .030, .010, .004) | rrect(.168, .216, .030, .010, .004), D)
    with a.part("wing", at=(.000, .425), spin="lid", ink=.026, z=2):
        W = a.add(blob([(.052, -.030), (.022, .030), (-.060, .038), (-.170, -.005), (-.280, -.078), (-.368, -.146), (-.290, -.152), (-.200, -.160), (-.100, -.160), (-.004, -.120)]), L, shade=.030)
        for x in (-.125, -.205): a.mark(stroke([(x + .045, .08), (x + .010, -.06), (x + .022, -.22)], .036) & puff(W, -.010), D)
        a.mark(stroke([(-.080, .012), (-.025, .014), (.014, .0)], [.008, .018, .008]), "white", .8)
    with a.part("head", at=(.090, .470), plain=True, z=3):
        H = blob([(-.152, -.066), (-.130, .045), (-.098, .135), (-.062, .218), (.022, .268), (.112, .246), (.152, .170), (.145, .085), (.162, .0), (.176, -.062), (.120, -.048), (.066, -.092), (.012, -.058), (-.050, -.100), (-.102, -.060)])
        K = blob([(.122, .200), (.188, .205), (.245, .172), (.230, .146), (.172, .140), (.120, .142)])
        a.mark(taper(H | K, .0105, .040, -.11, .10), "ink", clip=False)
        a.add(K, "#ffb07a", shade=.012, line=.018); a.add(H, N, shade=False); dim = H - move(H, -.026, .034)
        for g, c in ((H, N), (H & blob([(-.2, .040), (-.13, .060), (-.06, .035), (.01, .062), (.08, .036), (.15, .060), (.2, .04), (.2, -.2), (-.2, -.2)]), "#4fc3a6"), (H & blob([(-.2, -.015), (-.13, .0), (-.06, -.022), (.01, .004), (.08, -.02), (.15, .0), (.2, -.015), (.2, -.2), (-.2, -.2)]), "grape")):
            a.mark(g, c); a.mark(g & (dim if c == "grape" else dim & rrect(.11, -.2, .2, .6, 0)), shadow(c))
        a.mark(puff(H, .0105) - puff(H, -.0105), "ink", clip=False)
        a.add(ell(.138, .196, .027, .019, -10), "white", shade=False, line=.016)
        eye(a, .058, .176, .052, look=(.25, -.25), pupil=.46, iris="orange", lid=.46, tilt=-4, skin=shadow(N, .8))
        a.mark(stroke([(-.082, .100), (-.056, .176), (-.014, .226)], [.008, .020, .020, .008]) & puff(H, -.016), light(N, 1.7), .75)
    a.anchor("beak", .330, .624)
    with a.part("cup", at=(-.030, .182), z=1, ink=.016):                                                                                      # painted before the wing, which holds it
        with a.pose(deg=5, about=(0, 0), sx=.94, sy=.94):
            a.add(poly([(-.040, -.082), (.040, -.082), (.054, .058), (-.054, .058)], .010), "white", shade=.014, line=.018); a.mark(poly([(-.0455, -.036), (.0455, -.036), (.0500, .018), (-.0500, .018)], .004), "#b9783f"); a.add(rrect(-.062, .048, .124, .032, .012), "cocoa", shade=False, line=.016)
    a.save()


FUR, MUZZLE, PAW, HIVIS, TAPE = "#8f5e4c", "#cf9f82", "#ff97a8", "orange", "#fff38a"
MOLE = [(-.20, .10), (-.285, .24), (-.30, .42), (-.265, .60), (-.205, .74), (-.09, .845), (.06, .855), (.175, .79), (.27, .715), (.370, .665), (.415, .610), (.375, .550), (.27, .515), (.235, .465), (.275, .36), (.275, .22), (.20, .10), (0, .075)]


def _face(a, eyes="open", mouth="smile", hat=(0, 0, 0)):
    """The head end of a mole: muzzle, cheek, nose, thick glasses and hard hat."""
    a.mark(blob([(.18, .585), (.26, .640), (.37, .665), (.43, .610), (.375, .54), (.27, .505), (.19, .525)]), MUZZLE)
    a.mark(ell(.150, .575, .042, .028), "coral", .7)
    if mouth == "smile": a.add(poly([(.272, .552), (.312, .556), (.308, .515), (.276, .512)], .010), "white", shade=False, line=.014); a.line([(.185, .575), (.225, .550), (.29, .548), (.362, .566)], .022)
    elif mouth == "flat": a.line([(.205, .550), (.26, .545), (.31, .552), (.352, .558)], .022)
    elif mouth == "grit":
        g = a.add(rrect(.205, .520, .150, .058, .022), "white", shade=False, line=.018)
        for x in (.243, .280, .317): a.line([(x, .524), (x, .574)], .012, taper=False)
        a.line([(.208, .549), (.352, .549)], .012, taper=False)
    elif mouth == "bliss": a.line([(.205, .560), (.245, .538), (.30, .540), (.345, .562)], .022)
    a.line([(.04, .715), (-.06, .735), (-.16, .735)], .026, taper=False)
    for x, y, r, k in ((.272, .715, .064, 1), (.125, .700, .092, 0)):                                                                # the far lens first
        g = a.add(ell(x, y, r), "#f3fbff", shade=False, line=.030)
        if eyes == "fog":
            a.mark(puff(g, -.012), "#dfe9f4"); a.mark(stroke([(x - r * .55, y + r * .1), (x - r * .1, y + r * .35), (x + r * .45, y + r * .25)], r * .30), "white", .9); a.mark(stroke([(x - r * .35, y - r * .45), (x + r * .25, y - r * .30)], r * .24), "white", .9)
        else:
            dx, dy = {"open": (.30, .10), "up": (.22, .42), "shake": ((-.28, .30), (.34, -.28))[k], "half": (.42, -.16)}[eyes]; q = .17 if eyes == "shake" else .40
            a.mark(ell(x + dx * r, y + dy * r, q * r) & puff(g, -.014), "ink")
            if eyes != "shake": a.mark(ell(x + dx * r - .14 * r, y + dy * r + (.14 if eyes != "up" else -.04) * r, .13 * r), "white")
            if eyes in ("half", "up"):
                h = .30 if eyes == "half" else .62; top = puff(g, -.014) & over(x, y + r * h * (.2 if eyes == "half" else 1), 0 if eyes == "half" else (-14, 10)[k])
                a.mark(top, shadow(FUR, .5)); b = top.bounds; a.line([(b[0] - .004, b[1] + (.0 if eyes == "half" else .0)), (b[2] + .004, b[1])] if eyes == "half" else [(x - r, y + r * h + (.020, -.012)[k]), (x + r, y + r * h - (.022, -.010)[k])], .018, taper=False)
        if eyes == "half": a.mark(stroke([(x - r * .58, y + r * .28), (x - r * .28, y + r * .60)], r * .15), "white", .9)
    a.add(ell(.418, .625, .056, .047), PAW, shade=.014, line=.018); a.mark(ell(.402, .641, .016, .011), "white", .9)
    dx, dy, deg = hat
    with a.pose(deg=deg, about=(0, .86), dx=dx, dy=dy):
        a.add(blob([(-.235, .825), (-.228, .93), (-.160, 1.015), (-.03, 1.058), (.10, 1.040), (.195, .965), (.228, .850), (.0, .835)]), "taxi", shade=.045)
        a.line([(.075, .870), (.084, .955), (.040, 1.028)], .020, shadow("taxi", 1.4)); a.line([(-.045, .865), (-.050, .955), (-.078, 1.022)], .020, shadow("taxi", 1.4))
        a.mark(stroke([(-.190, .905), (-.165, .965), (-.120, 1.000)], [.012, .026, .012]), "white", .85)
        a.add(blob([(-.285, .815), (-.262, .858), (.0, .872), (.22, .884), (.350, .880), (.372, .855), (.25, .832), (.0, .815), (-.20, .796)]), light("taxi", .6), shade=.016)


def _fist(a, x, y, deg=0, r=.066):
    """A big pink digging paw, closed round something."""
    with a.pose(deg=deg, about=(x, y)):
        a.add(blob([(x - r, y - r * .3), (x - r * .85, y + r * .6), (x - r * .1, y + r * .88), (x + r * .75, y + r * .7), (x + r * 1.05, y), (x + r * .7, y - r * .75), (x - r * .2, y - r * .85)]), PAW, shade=.014)
        for k in (-.15, .32): a.line([(x + r * k, y + r * .30), (x + r * (k + .05), y + r * .80)], .014, taper=False)


def _vest(a, M, y0=.13, y1=.485):
    """Hi-vis waistcoat cut from the body shape, with two bands of reflective tape."""
    V = a.add(puff(M, .006) & poly([(-.5, y0), (.5, y0), (.5, y1), (.20, y1 - .045), (.07, y1 - .040), (-.06, y1 + .015), (-.5, y1 + .065)], [0, 0, 0, .10, .10, .10, 0]), HIVIS, shade=.045)
    tape = puff(V, -.010) & (stroke([(-.5, y0 + .120), (0, y0 + .085), (.5, y0 + .120)], .062) | stroke([(-.135, y0 + .10), (-.150, y1 + .1)], .058)); a.mark(tape, TAPE); a.mark(tape - move(V, -.034, .045), shadow(TAPE, 1.2))
    return V


def _arm(a, *pts, w=(.125, .110, .095)): a.add(stroke(pts, list(w)), FUR, shade=.020)


def _boots(a, *feet):
    for x, y, d in feet:
        with a.pose(deg=d, about=(x, y)):
            b = a.add(blob([(x - .075, y + .015), (x - .080, y + .120), (x - .010, y + .150), (x + .060, y + .115), (x + .130, y + .085), (x + .165, y + .040), (x + .150, y + .006), (x, y)]), "navy", shade=.022); a.mark(rrect(x - .12, y - .01, .32, .030, 0) & puff(b, -.010), "#24376f")


def mole():
    """The mole on the inside. Comes up through a manhole and opens things from below."""
    a = Toon("mole", bg="asphalt", outer=.046, inner=.024)
    out, hole = ell(0, .145, .45, .135), ell(0, .158, .365, .092)
    ring_ = out - hole; S = "steel"
    def iron(a, front):
        half = over(0, .150) if not front else rrect(-1, -1, 2, 1.150, 0)
        a.mark((contour(out, .046) - puff(out, -.004)) & half if front else contour(out, .046), "ink", clip=False)
        a.mark(out if not front else ring_ & half, S, clip=False)
        a.mark((out - move(out, 0, .030)) & half, shadow(S), clip=False)
        a.mark((ell(0, .148, .425, .120) - ell(0, .150, .405, .110)) & half, light(S, 1.6), .9, clip=False)
        for t in range(0, 360, 30):
            x, y = .408 * math.cos(math.radians(t + 15)), .1500 + .113 * math.sin(math.radians(t + 15))
            if (y < .150) == front or not front: a.mark(ell(x, y, .017, .010), shadow(S, 1.6), clip=False)
        a.mark((puff(hole, .012) - puff(hole, -.012)) & half, "ink", clip=False)
    with a.part("hole", plain=True):
        a.add(out, S, shade=False, line=False); iron(a, False)
        a.mark(hole, "#1c1030"); a.mark(hole - move(hole, 0, -.040), "#4a3560"); a.mark((puff(hole, .012) - puff(hole, -.012)), "ink", clip=False)
    with a.part("mole", at=(0, .150)):                                                                                           # the pivot is the middle of the hole: scale it up from there
        with a.pose(dx=-.02, dy=-.250):
            M = blob(MOLE) & (rrect(-1, .262, 2, 2, 0) | ell(0, .262, .345, .115))
            a.add(M, FUR, shade=.05); _vest(a, M, -.2, .51)
            _face(a, "up", "smile", (0, 0, 2))
            with a.pose(deg=16, about=(-.410, .72), dx=-.040):                                                                    # the wrench
                w = (rrect(-.448, .66, .076, .36, .02) | ell(-.410, 1.060, .100, .092)) - turn(rrect(-.450, 1.050, .080, .20, .012), 0, (-.410, 1.06))
                a.add(w | ell(-.410, .640, .052), "chrome", shade=.022); a.mark(rrect(-.428, .80, .018, .17, .008), "white", .9); a.mark(ell(-.410, .640, .020), "iron")
            _arm(a, (-.100, .430), (-.290, .435), (-.418, .555), (-.445, .690), w=(.135, .125, .110, .095)); _fist(a, -.452, .735, 8, .074)
    with a.part("rim", plain=True):
        iron(a, True)
    a.anchor("wrench", -.565, .980)
    with a.part("cover", at=(.765, .100)):
        with a.pose(deg=-13, about=(0, 0)):
            lid = ell(0, 0, .335, .120); a.add(lid | move(lid, 0, -.042), "iron", shade=False); a.add(lid, S, shade=.022); top = ell(0, .004, .265, .088)
            a.mark(puff(top, .010) - puff(top, -.004), shadow(S, 1.5))
            for k in range(-3, 4): a.mark(top & stroke([(k * .085 - .07, -.15), (k * .085 + .07, .15)], .015), shadow(S, 1.3)); a.mark(top & stroke([(k * .085 + .07, -.15), (k * .085 - .07, .15)], .015), shadow(S, 1.3))
            a.mark(ell(-.297, .004, .016, .012) | ell(.297, .004, .016, .012), "ink")
    a.save()


def _jackhammer(a):
    """Upright, the point at (0,0), the handles at y = .43."""
    a.add(poly([(-.026, .16), (.026, .16), (.026, .035), (0, -.005), (-.026, .035)], .006), "chrome", shade=.012)
    a.add(rrect(-.088, .160, .176, .215, .045), "red", shade=.030); a.mark(rrect(-.088, .235, .176, .040, 0) & rrect(-.079, .169, .158, .197, .04), "cream"); a.mark(rrect(-.060, .290, .022, .060, .010), "white", .8)
    a.add(rrect(-.058, .128, .116, .048, .016), "steel", shade=.010); a.add(stroke([(-.185, .435), (-.10, .400), (.10, .400), (.185, .435)], .058), "coal", shade=.010)


def mole_crew():
    """Three moles, one job. Two of them are supervising."""
    a = Toon("mole_crew", bg="asphalt", outer=.046, inner=.024, poses=True); M = blob(MOLE)
    with a.part("drill"):
        a.add(unary_union([ell(x, y, r, r * .82) for x, y, r in ((.115, .020, .050), (.175, .045, .062), (.330, .048, .068), (.405, .022, .052))]), "#f6e7cf", shade=.014, line=False)          # dust
        with a.pose(dx=-.17):
            _boots(a, (.13, 0, 0))
            with a.pose(deg=-4, about=(0, 0)): _arm(a, (.16, .42), (.30, .37), (.46, .42), w=(.10, .095, .085))
            _boots(a, (-.22, 0, 0))
            with a.pose(deg=-4, about=(0, 0)): a.add(M, FUR, shade=.05); _vest(a, M, .13, .51); _face(a, "shake", "grit", (-.01, .030, 8))
        with a.pose(dx=.245, deg=5, about=(0, 0)): _jackhammer(a); _fist(a, .150, .440, 10, .060)
        with a.pose(dx=-.17): _arm(a, (-.115, .445), (-.085, .300), (.08, .290), (.245, .415), w=(.135, .120, .110, .095))
        with a.pose(dx=.245, deg=5, about=(0, 0)): _fist(a, -.150, .440, -6, .068)
        for q in ([(-.535, .50), (-.558, .57), (-.545, .64)], [(-.590, .48), (-.620, .57), (-.602, .66)], [(.305, .755), (.335, .81), (.325, .875)], [(.362, .735), (.398, .81), (.384, .895)]): a.line(q, .026)
    with a.part("sign", text=True):
        with a.pose(dx=-.215):
            _boots(a, (-.15, 0, 0)); a.add(stroke([(-.02, .16), (.12, .12)], .13, .11), FUR, shade=False)
            with a.pose(deg=-44, about=(.245, .010)): _boots(a, (.095, 0, 0))
            with a.pose(deg=-3, about=(0, 0)): a.add(M, FUR, shade=.05); _vest(a, M, .13, .51); _face(a, "half", "flat")
        with a.pose(dx=.325):
            a.add(rrect(-.130, -.004, .26, .060, (.02, .02, .03, .03)), "coal", shade=.012)
            disc = a.add(ell(0, .262, .246), "red", shade=.028); a.mark(ell(0, .262, .205), "cream"); a.mark(letters("SORRY", 0, .220, .120, "Lilita"), "ink")
            a.mark(pie(0, .262, .232, 112, 158) - ell(0, .262, .217), "white", .85)
        _arm(a, (-.235, .440), (-.130, .345), (.060, .395), (.325, .492), w=(.135, .125, .110, .095)); _fist(a, .420, .498, -28, .070)
    with a.part("tea"):
        a.add(poly([(-.250, .0), (.130, .0), (.085, .270), (-.205, .270)], [.02, .02, .03, .03]), "blue", shade=.035); a.add(rrect(-.272, -.004, .424, .050, .018), light("blue", .7), shade=.012)
        a.line([(-.235, .050), (-.190, .130), (-.06, .165), (.07, .130), (.115, .050)], .026, "chrome", taper=False); a.mark(rrect(-.195, .170, .020, .075, .010), "white", .75)
        with a.pose(dx=-.115, dy=.135, sx=.93, sy=.88, about=(0, .10)):
            a.add(M, FUR, shade=.05); _vest(a, M, .13, .51); _face(a, "fog", "bliss")
        a.add(stroke([(.010, .285), (.180, .290), (.215, .130)], [.150, .135, .115]), FUR, shade=.02); _boots(a, (.215, 0, 0))
        with a.pose(dx=.115, dy=-.035):
            a.add(ring(.335, .455, .050, .030), "cream", shade=False, line=.020); a.add(rrect(.170, .370, .165, .170, (.04, .04, .015, .015)), "cream", shade=.022); a.add(ell(.2525, .540, .083, .021), "#b9783f", shade=False, line=.016); a.mark(heart(.262, .452, .085), "red")
            for x, y in ((.256, -.004), (.314, .018)): a.mark(stroke([(x, .592 + y), (x + .022, .640 + y), (x - .008, .695 + y), (x + .020, .755 + y)], [.012, .028, .026, .010]), "white", .85, clip=False)
        _arm(a, (-.190, .515), (-.150, .370), (.070, .335), (.215, .390), w=(.125, .115, .105, .09)); _fist(a, .265, .405, -4, .068)
    a.save()


def _daisy(a, x, y, r, n=8, rot=0, petal="white"):
    """One bloom; the petals are a single shape, so that the ink stays outside."""
    a.add(unary_union([turn(ell(x + r * .62, y, r * .42, r * .27), rot + 360 * i / n, (x, y)) for i in range(n)] + [ell(x, y, r * .5)]), petal, shade=r * .12, line=.018)
    for i in range(n): t = math.radians(rot + 360 * (i + .5) / n); a.line([(x + r * .40 * math.cos(t), y + r * .40 * math.sin(t)), (x + r * .66 * math.cos(t), y + r * .66 * math.sin(t))], .010, shadow(petal, 1.6), taper=False)
    a.add(ell(x, y, r * .34), "amber", shade=r * .08, line=.016)


SAGE = "#83ccb4"


def _hand(a, x, y, deg=0, r=.062, color=SAGE):
    """A stubby tortoise hand, closed round a stem."""
    with a.pose(deg=deg, about=(x, y)):
        a.add(blob([(x - r * .9, y - r * .6), (x - r, y + r * .4), (x - r * .3, y + r * .95), (x + r * .6, y + r * .85), (x + r * 1.05, y + r * .1), (x + r * .6, y - r * .8), (x - r * .2, y - r)]), color, shade=.014)
        for k in (-.05, -.45): a.line([(x + r * .15, y + r * (k + .42)), (x + r * .92, y + r * (k + .50))], .013, taper=False)


def mabel():
    """Sells flowers. Grows them herself, on herself."""
    a = Toon("mabel", bg="paving", outer=.042, inner=.022, poses=True); G, C, T, SH, P = SAGE, "#b79af0", "#ffd98a", "#b9803a", "#e8b65f"; K = shadow(C, 1.1)
    up = rrect(-2, 0, 4, 3, 0)
    for mood in ("idle", "happy"):
        joy = mood == "happy"
        with a.part(mood):
            # the shell, with this season's stock
            a.add(stroke([(-.300, .50), (-.345, .64), (-.355, .78)], .034), "leaf", shade=False, line=.016); a.add(stroke([(-.410, .40), (-.465, .50), (-.472, .58)], .034), "leaf", shade=False, line=.016)
            a.add(blob([(-.335, .590), (-.275, .590), (-.205, .650), (-.195, .715), (-.270, .690)]), "green", shade=.010, line=.016)
            a.add(blob([(-.546, .675), (-.516, .638), (-.474, .682), (-.432, .638), (-.401, .675), (-.408, .585), (-.441, .545), (-.506, .545), (-.538, .585)]), "coral", shade=.020)
            _daisy(a, -.362, .820, .100, 8, 10)
            sh = a.add(blob([(-.470, -.06), (-.492, .18), (-.450, .38), (-.335, .530), (-.160, .590), (.03, .55), (.12, .35), (.10, -.06)]) & up, SH, shade=.045)
            for pts in ([(-.330, .475), (-.200, .530), (-.090, .450), (-.120, .330), (-.275, .305), (-.370, .380)], [(-.440, .320), (-.385, .335), (-.315, .260), (-.325, .130), (-.405, .095), (-.465, .165)]): a.mark(poly(pts, .035) & puff(sh, -.028), P)
            with a.pose(deg=0 if not joy else 5, about=(.04, .40), dy=0 if not joy else .012): a.add(stroke([(.045, .34), (.060, .56)], .215, .21), G, shade=.03); a.line([(-.03, .445), (.05, .428), (.135, .445)], .016, shadow(G, 1.4)); a.line([(-.03, .485), (.05, .468), (.135, .485)], .016, shadow(G, 1.4))
            # far arm with a daisy
            fy = 0 if not joy else .085
            if not joy: a.add(ell(.410, .700, .012), "ink", shade=False, line=False)                                         # closes a pinhole between hat, beak and flower
            a.add(stroke([(.245, .270), (.395, .200), (.450, .290 + fy)], [.150, .135, .115]), C, shade=.018); a.add(stroke([(.458, .350 + fy), (.474, .520 + fy)], .026), "leaf", shade=False, line=.014); _daisy(a, .478, .575 + fy, .088, 8, 22, "white"); _hand(a, .462, .365 + fy, 8)
            # knitted cardigan over a blouse
            body = a.add(blob([(-.275, -.06), (-.285, .13), (-.235, .290), (-.120, .385), (.05, .410), (.225, .375), (.318, .255), (.338, .11), (.330, -.06)]) & up, C, shade=.040); inn = puff(body, -.010)
            for x, y in ((-.165, .255), (-.085, .255), (-.205, .075), (-.125, .075), (-.045, .075), (.240, .205), (.255, .105)): a.mark((stroke([(x - .022, y + .020), (x, y - .006)], .015) | stroke([(x + .022, y + .020), (x, y - .006)], .015)) & inn, K, .9)
            a.add(poly([(-.04, .44), (.215, .43), (.150, .17), (.140, -.02), (.085, -.02), (.085, .17)], .02) & puff(body, -.003), "cream", shade=False)
            a.mark(inn & stroke([(-.085, .43), (.020, .28), (.052, .13), (.052, -.03)], .050), light(C, .7)); a.mark(inn & stroke([(.250, .42), (.195, .28), (.172, .13), (.170, -.03)], .050), light(C, .7)); a.mark(inn & rrect(-.4, -.03, 1, .075, 0) - rrect(.078, -.1, .070, .3, 0), light(C, .7))
            for k in range(8): a.mark(rrect(-.245 + k * .042, .008, .010, .030, .004) & inn, K, .7)
            for y in (.085, .185): a.add(ell(.184 + (y - .085) * .08, y, .020), "gold", shade=False, line=.013)
            for q in ([(.048, .400), (-.085, .455), (-.120, .375), (-.020, .310), (.055, .340)], [(.062, .400), (.185, .455), (.222, .385), (.140, .315), (.060, .340)]): a.add(blob(q), "white", shade=.010, line=.018)
            # near arm
            if joy: a.add(stroke([(-.185, .270), (-.205, .130), (.030, .205)], [.150, .135, .110]), C, shade=.02); a.mark(stroke([(-.010, .190), (.034, .206)], .086), light(C, .7)); _hand(a, .085, .230, 22, .066)
            else: a.add(stroke([(-.185, .270), (-.200, .115), (.020, .110)], [.150, .135, .110]), C, shade=.02); a.mark(stroke([(-.022, .110), (.024, .110)], .086), light(C, .7)); _hand(a, .078, .118, 0, .066)
            with a.pose(deg=0 if not joy else 5, about=(.04, .40), dy=0 if not joy else .012):
                # perm, head, glasses on their chain
                for x, y, r in ((-.150, .735, .052), (-.172, .660, .050), (-.150, .585, .046)): a.add(ell(x, y, r), "#eef0fb", shade=.012)
                face = a.add(blob([(-.135, .650), (-.112, .770), (-.015, .850), (.125, .855), (.245, .805), (.315, .728), (.372, .660), (.392, .600), (.372, .556), (.345, .575), (.318, .520), (.215, .482), (.06, .475), (-.080, .520)]), G, shade=.045)
                beak = inside(face) & blob([(.330, .800), (.285, .660), (.235, .585), (.225, .520), (.29, .44), (.45, .52), (.45, .80)]); a.mark(beak, "#f3e7b4"); a.mark(beak - ell(.262, .672, .112, .104), shadow("#f3e7b4"), .8)
                for q in ([(-.085, .775), (-.030, .820), (.010, .790), (-.030, .755)], [(-.118, .640), (-.100, .600), (-.058, .610), (-.066, .648)], [(-.070, .575), (-.030, .545), (.005, .565), (-.025, .598)]): a.mark(poly(q, .012), shadow(G, .9), .75)
                a.mark(ell(.085, .566, .052, .034), "coral", .6 if not joy else .9); a.mark(ell(.354, .628, .012, .009, -35), "#b98d5a")
                if joy: a.add(blob([(.140, .585), (.235, .562), (.352, .582), (.318, .520), (.235, .496), (.168, .522)]), PLUM, shade=False, line=.018); a.mark(ell(.238, .517, .046, .018), TONGUE)
                else: a.line([(.182, .566), (.222, .544), (.290, .545), (.352, .567)], .024)
                a.line([(.03, .715), (-.125, .700)], .026, taper=False)
                a.line([(-.120, .700), (-.185, .600), (-.165, .480), (-.095, .425)], .030, taper=False)
                for k in range(9): t = k / 8; a.mark(ell(-.120 * (1 - t) ** 3 - .555 * (1 - t) ** 2 * t - .495 * (1 - t) * t * t - .095 * t ** 3, .700 * (1 - t) ** 3 + 1.80 * (1 - t) ** 2 * t + 1.44 * (1 - t) * t * t + .425 * t ** 3, .0125), "gold", clip=False)
                for x, y, r in ((.268, .700, .066), (.112, .688, .088)):
                    g = a.add(ell(x, y, r), "#f6fbff", shade=False, line=.034); a.mark(puff(g, .009) - puff(g, -.006), "gold", clip=False)
                    if joy: a.line([(x - r * .58, y - r * .22), (x - r * .30, y + r * .20), (x, y + r * .34), (x + r * .30, y + r * .20), (x + r * .58, y - r * .22)], .025)
                    else:
                        a.mark(ell(x + r * .20, y + r * .02, r * .44, r * .50), "ink"); a.mark(ell(x + r * .03, y + r * .24, r * .16), "white"); a.mark(ell(x + r * .36, y - r * .18, r * .07), "white")
                        a.mark(puff(g, -.008) & over(x, y + r * .56, 0), shadow(G, .5)); a.line([(x - r * .76, y + r * .56), (x + r * .76, y + r * .56)], .016, taper=False)
                # straw hat
                with a.pose(deg=0 if not joy else 3, about=(.05, .84), dy=0 if not joy else .02):
                    a.add(blob([(-.155, .845), (-.150, .955), (-.075, 1.040), (.055, 1.068), (.180, 1.036), (.252, .945), (.255, .845), (.05, .862)]), T, shade=.04)
                    a.mark(poly([(-.2, .84), (.3, .84), (.3, .930), (-.2, .920)], 0), "rose"); a.mark(stroke([(-.105, .955), (-.065, 1.002), (.0, 1.030)], [.010, .024, .010]), "white", .85)
                    a.add(blob([(-.305, .760), (-.290, .820), (-.12, .872), (.10, .884), (.335, .866), (.490, .800), (.520, .742), (.450, .742), (.315, .800), (.10, .826), (-.11, .812), (-.245, .758)]), light(T, .5), shade=.018)
                    for x0, x1, y in ((-.16, .01, .846), (.17, .34, .846)): a.line([(x0, y), ((x0 + x1) / 2, y + .010), (x1, y - .002)], .014, shadow(T, 1.1))
    a.save()


if __name__ == "__main__":
    draw(dog, hamster, duck, sheep, bear, fox, raccoon, penguin, owl, alien, astromouse, pigeon, mole, mole_crew, mabel, sheet="sheet_drivers")
