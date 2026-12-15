"""Everything on wheels that is not the taxi: three for the bikeway, two for the highway, and two specials.

All lids hinge at their right-hand end, like the taxi's boot, so the same turn opens every one of them.
A part with hue=True holds paint (and the rider's clothes): lamps and glass live in 'glint', so they keep their colour."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *
from inkkit import _fix, _polys

DARK, SEAT = "#3a2a5c", "#8d5a86"                                                         # inside of a cab, and what you sit on in there


# ---- helpers --------------------------------------------------------------------------------------
class Lean:
    """Tilts shapes and point lists together: nothing here stands perfectly straight."""
    def __init__(self, deg, about=(0, 0)): self.deg, self.about = deg, about
    def __call__(self, g): return turn(g, self.deg, self.about)

    def p(self, *pts):
        c, s = math.cos(math.radians(self.deg)), math.sin(math.radians(self.deg)); X, Y = self.about
        return [(X + (x - X) * c - (y - Y) * s, Y + (x - X) * s + (y - Y) * c) for x, y in pts]


def _solid(a, g, color, dark, d=None, line=None, ink="ink"):
    """a.add with a shadow tone of my own choice."""
    p = a._p(); g = _fix(g); x0, y0, x1, y1 = g.bounds; d = max(.016, min(.11, .13 * min(x1 - x0, y1 - y0))) if d is None else d
    p.ops += [("fill", g, color, 1.), ("fill", _fix(g - move(g, -d * .75, d)), dark, 1.)]
    if line is not False: p.ops.append(("edge", g, ink, line or a.inner))
    p.sil = g if p.sil is None else _fix(p.sil | g)
    return g


def _in(g): return puff(g, -.0135)                                                        # what is left of a shape inside its ink line


def _window(a, g): a.mark(puff(g, .016), "ink"); a.cut(g)                                 # ink first, so that no hairline of paint shows around the hole


def _plug(a, *pts): a.mark(poly(pts, .01), "ink", clip=False)                             # closes a gap too small to read as a gap


def _arch(a, r, *wheels):
    """Wheel houses, open downwards."""
    for x, y in wheels: a.mark(pie(x, y, r, 0, 180) | rrect(x - r, y - .3, r * 2, .302, 0), "ink")


def _glyphs(s, x, y, size, jig={}, font="Lilita"):
    """A word as separate letters, so that single ones can slip. jig: {index: (dx, dy, degrees)}."""
    out = sorted(_polys(letters(s, x, y, size, font)), key=lambda g: g.bounds[0])
    for i, (dx, dy, deg) in jig.items(): g = out[i]; out[i] = move(turn(g, deg, (g.bounds[0], g.bounds[3])), dx, dy)
    return out


def _sprinkles(a, *items, f=lambda g: g):
    for x, y, deg, c in items: a.mark(f(turn(rrect(x - .025, y - .0095, .050, .019, .009), deg, (x, y))), c)


def _eye(a, g, slope, lid, at=.0):
    """A headlamp with a heavy lid. slope: how far the lid hangs lower at the back."""
    x0, y0, x1, y1 = g.bounds; y = (y0 + y1) / 2 + at; a.add(g, "cream", shade=.02)
    cover = poly([(x0 - .1, y - slope), (x1 + .1, y + slope), (x1 + .1, y1 + .1), (x0 - .1, y1 + .1)], 0); a.mark(cover & _in(g), lid)
    k = slope / ((x1 - x0) / 2 + .1) * ((x1 - x0) / 2); a.mark(stroke([(x0, y - k), (x1, y + k)], .028) & g, "ink"); return cover


def _tyre(a, r, hub="chrome", dots=5, k=.53, dot="slate"):
    a.add(ell(0, 0, r), "coal", shade=.03); a.add(ell(0, 0, r * k), hub, shade=.02)
    for i in range(dots): a.mark(ell(r * k * .53 * math.cos(TAU * i / dots), r * k * .53 * math.sin(TAU * i / dots), r * .072), dot)
    a.mark(ell(0, 0, r * .10), dot); a.mark(pie(0, 0, r * .87, 112, 150) - ell(0, 0, r * .70), "white", .35)


def _spoked(a, r, n=9, w=.062, tyre="coal", rim="cream", spoke="ink", inside="#f4fff9", haze=.62):
    """Bicycle wheel: the road shows through, behind a pale haze that lets the spokes stand out. Heavy contour outside only."""
    a.add(ell(0, 0, r), tyre, shade=.02); a.cut(ell(0, 0, r - w))
    a.mark(ell(0, 0, r - w), inside, haze, clip=False); a.mark(ring(0, 0, r - w - .011, .022), rim, clip=False)
    for i in range(n): a.line([(0, 0), ((r - w - .02) * math.cos(TAU * i / n + .3), (r - w - .02) * math.sin(TAU * i / n + .3))], .017 + .02 * (spoke != "ink"), spoke, taper=False)
    a.add(ell(0, 0, r * .15 + .012), "chrome", shade=False)


# ---- riders ---------------------------------------------------------------------------------------
# The game puts an animal's head and shoulders at the driver anchor; everything from the collar down is drawn here.
# The anchor sits .033 to .053 above `neck`: the kit's wobble moves every collar a little, so each rider has a height of his own.
# Too low and the collar swallows the sheep's lips, too high and the frog's shirt shows.


def _nape(a, x, y): a.mark(ell(x, y + .085, .125, .050), "ink", clip=False)                # goes into 'back': no road shows between chin and collar


def _rider(a, neck, hip, knee, ankle, shoulder, elbow, hand, wool, cloth, shoe="cream"):
    x, y = neck; u, v = hip
    a.add(stroke([hip, knee, ankle], [.25, .215, .14]), cloth, shade=.03)
    a.add(move(blob([(-.075, .045), (-.085, -.05), (-.02, -.075), (.12, -.075), (.165, -.045), (.14, -.005), (.07, .015), (.055, .055)]), *ankle), shoe, shade=.022)
    a.add(blob([(x, y + .065), (x - .165, y + .062), (x - .246, y - .02), ((x * 2 + u) / 3 - .276, (y * 2 + v) / 3 - .02), (u - .245, v + .07), (u - .165, v - .035), (u + .02, v - .060), (u + .175, v - .015),
                ((x + u * 2) / 3 + .245, (y + v * 2) / 3), (x + .258, y - .13), (x + .236, y - .01), (x + .165, y + .062)]), wool, shade=.05)
    a.add(stroke([(x - .155, y + .048), (x, y + .018), (x + .155, y + .048)], .075), light(wool, .5), shade=.015)      # roll-neck: hides the join
    a.add(stroke([shoulder, elbow, hand], [.175, .16, .12]), wool, shade=.03); a.add(ell(*hand, .070, .064), "cream", shade=.015)


# ---- bikeway --------------------------------------------------------------------------------------
def cargo_bike():
    """The box is bigger than the rider, and honest about what is in it."""
    a = Art("cargo_bike", bg="bike"); R, RD, W, CL = "#f4503f", "#c22f52", "#ffd65c", "#4d4a9c"
    rear, front, crank = (-.71, .355), (.97, .21), (-.23, .25)
    with a.part("back"):
        a.add(stroke([(-1.01, .825), (-.80, .845), (-.58, .82)], .055), "steel", shade=.01); _nape(a, -.44, 1.10)     # carrier: the pennant stands on it
    with a.part("wheel", at=rear, spin="wheel"): _spoked(a, .35, 11, .066)
    with a.part("wheel_small", at=front, spin="wheel"): _spoked(a, .205, 7, .058)
    with a.part("pennant", at=(-.89, .74), spin="bob", ink=.034):
        a.add(stroke([(0, 0), (.0, .46), (-.025, .88)], .046), "cream", shade=False)
        a.add(blob([(-.005, .905), (-.11, .915), (-.20, .865), (-.28, .87), (-.345, .83), (-.26, .78), (-.18, .715), (-.10, .68), (.005, .635)]), "orange", shade=.035)
    with a.part("body", hue=True):
        a.add(stroke([(rear[0] + .447 * math.cos(math.radians(q)), rear[1] + .447 * math.sin(math.radians(q))) for q in range(68, 160, 10)], .07), R, shade=.015)     # mudguard
        a.add(rrect(-1.17, .44, .10, .145, .045), R, shade=False)                                    # tail lamp housing
        _plug(a, (-.37, .70), (-.18, .70), (-.22, .50), (-.28, .50))
        a.add(stroke([crank, (-.45, .78)], .095), R, shade=.02)
        a.add(stroke([(.04, .24), (-.005, .70), (-.035, 1.02)], .085), R, shade=.02)
        _solid(a, stroke([rear, (-.47, .30), crank, (.13, .215), (.42, .213), (.655, .232)], [.085, .105, .115, .115, .11, .10]), R, RD, .022)
        a.add(stroke([(.84, .64), (.905, .45), front], .09), R, shade=.02); a.add(ell(*front, .038), "chrome", shade=False)
        a.add(ell(-.015, 1.115, .052, .045), "gold", shade=.015)                                     # bell
        a.add(blob([(-.74, .80), (-.71, .735), (-.50, .715), (-.28, .75), (-.30, .79), (-.50, .80)]), "coal", shade=.015)
        a.add(stroke([(-.27, .17), (-.07, .17)], .042), "iron", shade=False)
        _rider(a, (-.44, 1.10), (-.48, .84), (-.10, .715), (-.22, .275), (-.39, 1.0), (-.23, .88), (-.095, 1.065), W, CL)
    with a.part("glint", plain=True): a.add(rrect(-1.17, .44, .10, .145, .045), "amber", shade=.015)
    with a.part("box"):
        a.add(rrect(.05, .88, .94, .12, .02), DARK, shade=False)
        a.add(ell(1.0, .765, .078, .084), "cream", shade=.015); a.mark(ell(.992, .795, .024, .028), "white")     # lantern
        tub = poly([(.12, .30), (.69, .30), (1.00, .96), (.02, .96)], [.05, .08, .04, .04]); a.add(tub, "#eab876", shade=.06)
        for y in (.415, .635, .855): a.mark(stroke([(-.1, y + .004), (1.2, y - .004)], .018) & _in(tub), "#b9804c")
        for x, y in ((.10, .745), (.855, .745), (.135, .525), (.765, .525)): a.mark(ell(x, y, .016), "#9a6238")
    with a.part("lid", at=(1.01, 1.0), spin="lid", ink=.042):
        a.add(blob([(-1.06, -.035), (-1.07, .02), (-1.03, .055), (-.5, .085), (.0, .055), (.045, .02), (.03, -.035), (-.5, -.030)]), "#cc8c52", shade=.03)
        a.mark(stroke([(-.98, .022), (-.60, .048), (-.30, .050)], [.012, .022, .010]), light("#cc8c52", 1.5), .9)
    with a.part("sign", at=(.475, .635), text=True, plain=True):
        a.add(turn(letters("MOSTLY", 0, .050, .172) | letters("BREAD", -.022, -.160, .172), 1.2), "#5e3542", shade=False, line=False)
    a.anchor("driver", -.44, 1.145, 1.0); a.anchor("cargo", .51, 1.10); a.anchor("smoke", -1.04, .10)
    a.glow(1.03, .77, .45, "butter", 1.1); a.glow(1.15, .6, 1.9, "butter", .7, "beam"); a.glow(-1.14, .51, .28, "red", 1)
    a.save()


def scooter():
    """Nearly all box. The promise on it is getting harder to keep."""
    a = Art("scooter", bg="bike"); O, OD, W, CL = "#ff9332", "#e2603f", "#8d5ae6", "#4a4e6b"
    cowl = blob([(-.95, .48), (-.89, .64), (-.62, .72), (-.28, .70), (-.04, .61), (.04, .44), (.13, .335), (.38, .305), (.44, .23), (.07, .19), (-.30, .23), (-.72, .29), (-.91, .36)])
    lamp = rrect(-1.015, .425, .13, .16, .05)
    with a.part("back"):
        a.add(stroke([(.50, 1.00), (.44, 1.10), (.36, 1.115)], .055), "coal", shade=False); _nape(a, .02, 1.10)     # far half of the handlebar
    with a.part("body", hue=True):
        a.add(lamp, O, shade=False); _solid(a, cowl, O, OD, .06)
        a.mark(blob([(-.86, .56), (-.78, .645), (-.60, .675), (-.44, .67), (-.60, .645), (-.76, .60)]), "white", .7)
        for k in range(3): a.line([(-.29 + k * .07, .47 - k * .008), (-.26 + k * .07, .56 - k * .012)], .026)
        a.add(poly([(.36, .33), (.52, .30), (.70, .42), (.675, .90), (.50, .94), (.45, .58)], [.03, .06, .12, .06, .05, .2]), O, shade=.035)      # leg shield
        a.add(stroke([(.74 + .305 * math.cos(math.radians(q)), .22 + .305 * math.sin(math.radians(q))) for q in range(184, 24, -8)], [.09, .10, .11, .10, .05]), O, shade=False)     # mudguard
        a.add(rrect(-.34, .68, .44, .09, .045), "coal", shade=.02)
        a.add(ell(.605, .97, .155, .16), O, shade=.03)
        _rider(a, (.02, 1.10), (-.06, .82), (.33, .75), (.29, .40), (.05, 1.0), (.20, .87), (.405, 1.06), W, CL)
    with a.part("glint", plain=True):
        a.add(ell(.66, .97, .115, .132), "cream", shade=.02); a.mark(ell(.635, 1.015, .038, .048), "white")
        a.add(_fix(lamp - puff(cowl, .012)), "red", shade=False)
    with a.part("screen", ink=.032):                                                                  # a fly screen. Flies not included
        pane = blob([(.50, 1.105), (.72, 1.125), (.725, 1.26), (.655, 1.44), (.54, 1.535), (.445, 1.53), (.425, 1.46), (.475, 1.28)]); a.add(pane, "#cdf1ff", shade=False)
        for y, h in ((1.36, .105), (1.46, .040)): a.mark(poly([(.40, y), (.80, y - .12), (.80, y - .12 - h), (.40, y - h)], 0) & _in(pane), "white", .9)
    with a.part("box"):
        a.add(rrect(-1.055, 1.40, .685, .115, .02), DARK, shade=False)                               # the far rim, seen when the lid is up
        a.add(poly([(-1.06, .755), (-.36, .755), (-.335, 1.46), (-1.09, 1.46)], [.10, .10, .03, .03]), "cream", shade=.06)
    with a.part("lid", at=(-.335, 1.47), spin="lid", hue=True, ink=.042):
        a.add(blob([(-.78, -.045), (-.80, .02), (-.75, .085), (-.60, .125), (-.38, .135), (-.15, .125), (-.02, .085), (.015, .02), (.0, -.045), (-.38, -.045)]), O, shade=.035)
        a.mark(blob([(-.73, .045), (-.60, .092), (-.42, .105), (-.60, .075)]), "white", .7)
    with a.part("wheel", at=(-.56, .22), also=[(.74, .22)], spin="wheel"): _tyre(a, .21)
    with a.part("sign", at=(-.715, 1.10), text=True, plain=True):
        a.add(letters("STILL", 0, .03, .195) | letters("WARM", 0, -.155, .195), "red", shade=False, line=False)
    a.anchor("driver", .02, 1.133, 1.0); a.anchor("cargo", -.71, 1.56); a.anchor("smoke", -1.0, .26)
    a.glow(.70, .97, .5, "butter", 1.2); a.glow(.87, .8, 2., "butter", .8, "beam"); a.glow(-.97, .51, .3, "red", 1)
    a.save()


def bike_trailer():
    """He was told to leave the house, so he brought it."""
    a = Art("bike_trailer", bg="bike"); R, RD, W, CL = "#f2548f", "#c23a86", "#ffb72b", "#4d4a9c"; F = "#d9704f"
    rear, front, crank = (.24, .235), (.91, .235), (.565, .235)
    with a.part("back"):
        a.add(stroke([(-.32, .40), (-.04, .455), (.20, .565), (.46, .60)], .085), "steel", shade=.018)   # the wagon hangs on the saddle post
        _plug(a, (.29, .53), (.46, .535), (.49, .40), (.36, .44), (.30, .48)); _nape(a, .42, 1.10)
    with a.part("wheel", at=rear, also=[front], spin="wheel"): _spoked(a, .23, 8, .058)
    with a.part("body", hue=True):
        a.add(stroke([crank, (.39, .78)], .095), R, shade=.02)
        _solid(a, stroke([rear, (.41, .215), crank, (.71, .40), (.80, .74)], [.085, .105, .115, .11, .10]), R, RD, .022)
        a.add(stroke([(.805, .78), (.825, .68), (.865, .50), front], .09), R, shade=.02); a.add(ell(*front, .038), "chrome", shade=False)
        _plug(a, (.48, .70), (.66, .70), (.62, .46), (.56, .46)); _plug(a, (.62, .20), (.84, .20), (.80, .45), (.68, .45))
        a.add(stroke([(.80, .84), (.845, .99), (.83, 1.085), (.735, 1.085)], .052), "chrome", shade=.014)     # handlebar
        a.add(blob([(.14, .80), (.17, .735), (.37, .715), (.57, .75), (.55, .79), (.37, .80)]), "coal", shade=.015)
        a.add(stroke([(.565, .165), (.765, .165)], .042), "iron", shade=False)
        _rider(a, (.42, 1.10), (.39, .84), (.755, .71), (.61, .27), (.46, 1.0), (.61, .88), (.735, 1.04), W, CL)
    with a.part("wagon"):
        a.add(rrect(-1.11, .90, .89, .125, .02), DARK, shade=False)                                  # the far rim, seen when the roof is up
        a.add(blob([(.80, .87), (.82, .925), (.90, .955), (.945, .95), (.945, .785), (.90, .785), (.82, .815)]), "chrome", shade=.02); a.add(ell(.945, .868, .036, .088), "butter", shade=False)      # the bicycle's lamp
        tub = poly([(-1.08, .30), (-.26, .30), (-.18, .97), (-1.15, .97)], [.10, .10, .03, .03]); a.add(tub, "cream", shade=.06)
        for x0, x1 in ((-.93, -.965), (-.405, -.365)): a.mark(stroke([(x0, .25), (x1, 1.0)], .018) & _in(tub), shadow("cream", 1))
        a.mark(rrect(-1.2, .28, 1.1, .15, 0) & _in(tub), "#ffc2d4"); a.mark(rrect(-1.2, .42, 1.1, .020, 0) & _in(tub), shadow("cream", 1.4))
        glass = ell(-.665, .735, .112); a.add(ell(-.665, .735, .155), F, shade=.02); a.add(glass, "#8fd9ea", shade=False)
        a.mark(poly([(-.77, .70), (-.70, .85), (-.66, .85), (-.74, .68)], .005) & _in(glass), "white", .8)
        a.mark((rrect(-.678, .6, .026, .3, 0) | rrect(-.8, .722, .3, .026, 0)) & _in(glass), F)
    with a.part("lit", lit=True, plain=True): a.add(_fix(_in(glass) - rrect(-.678, .6, .026, .3, 0) - rrect(-.8, .722, .3, .026, 0)), "#ffd884", shade=False, line=False)
    with a.part("lid", at=(-.14, .985), spin="lid", hue=True, ink=.045):
        a.add(stroke([(-.80, .18), (-.80, .42)], .105), "iron", shade=.015); a.add(poly([(-.90, .40), (-.70, .40), (-.75, .49), (-.85, .49)], .02), "iron", shade=.015)
        for k in range(7): a.add(ell(-1.0 + k * .155, -.005, .080, .085), "cream", shade=.015, line=.018)
        a.add(blob([(-1.085, .005), (-1.08, .11), (-.90, .245), (-.54, .32), (-.17, .245), (.0, .11), (.005, .005), (-.5, .012)]), R, shade=.05)
        a.mark(blob([(-1.0, .12), (-.86, .21), (-.62, .268), (-.46, .276), (-.64, .24), (-.86, .165)]), "white", .7)
    with a.part("wheel_wagon", at=(-.665, .255), spin="wheel"): _spoked(a, .25, 8, .066, "brown", "butter", "#c98a4b", "#fff0c4", 1.)
    a.anchor("driver", .42, 1.153, 1.0); a.anchor("cargo", -.66, 1.15); a.anchor("smoke", -.94, 1.52)
    a.glow(.96, .87, .42, "butter", 1.1); a.glow(1.08, .7, 1.8, "butter", .7, "beam"); a.glow(-.665, .735, .55, "amber", 1.1)
    a.save()


# ---- highway --------------------------------------------------------------------------------------
def hatchback():
    """An egg on wheels with the whole household on top. The load pushes its tail down."""
    a = Art("hatchback"); R, RD = "#fb5a46", "#cc3455"; t = Lean(2.4, (.3, .25))
    dome = t(blob([(-.80, .22), (-.895, .38), (-.905, .58), (-.845, .82), (-.66, 1.025), (-.38, 1.13), (-.04, 1.145), (.27, 1.08), (.52, .925), (.72, .745),
                   (.87, .59), (.93, .42), (.88, .25), (.60, .20), (0, .19), (-.55, .20)]))
    band = _fix((dome - puff(dome, -.105)) & t(poly([(-1.3, .585), (-.6, .585), (-.555, .9), (-.555, 1.5), (-1.3, 1.5)], 0)))
    pane = t(poly([(-.665, .64), (-.225, .64), (-.225, 1.04), (-.36, 1.03), (-.59, .84)], [.06, .05, .05, .10, .12]))
    with a.part("back"):
        a.add(t(poly([(-.74, .56), (.60, .56), (.36, 1.02), (-.50, 1.06)], .10)), DARK, shade=False); a.add(t(rrect(-.135, .55, .19, .37, .08)), SEAT, shade=.03)
    hx, hy = t.p((-.18, 1.10))[0]
    with a.part("luggage", at=(hx, hy), spin="bob"):
        q = lambda g: move(t(g), -hx, -hy); P = lambda *pts: [(x - hx, y - hy) for x, y in t.p(*pts)]; k = lambda g: q(turn(g, -2.5, (-.35, 1.25)))
        bed = t(blob([(-.97, .955), (-.95, 1.04), (-.81, 1.15), (-.63, 1.228), (-.49, 1.228), (-.30, 1.268), (-.08, 1.268), (.06, 1.245), (.24, 1.225), (.42, 1.145), (.55, 1.035), (.60, .945), (.575, .86), (.49, .84), (.39, .9), (.2, 1.0), (-.04, 1.06), (-.34, 1.05), (-.62, .97), (-.80, .905), (-.91, .89)]))
        bed = a.add(move(_fix(bed - puff(dome, -.006)), -hx, -hy), "cream", shade=.045)               # the mattress hangs over both ends
        for (x0, y0), (x1, y1) in (((-.87, .86), (-.91, 1.12)), ((-.73, .9), (-.78, 1.2)), ((-.60, .94), (-.63, 1.26)), ((-.34, 1.0), (-.35, 1.3)), ((.0, 1.0), (.01, 1.3)), ((.21, .98), (.24, 1.26)), ((.455, .80), (.535, 1.12))):
            a.mark(q(stroke([(x0, y0), (x1, y1)], .038)) & _in(bed), "sky", .9)
        case = a.add(q(turn(rrect(-.74, 1.235, .74, .255, .055), -2.5, (-.35, 1.25))), "teal", shade=.04)   # the big suitcase
        for x in (-.76, -.10): a.mark(k(rrect(x, 1.2, .12, .33, 0)) & _in(case), "tan")                  # leather corners
        a.line(P((-.63, 1.385), (-.11, 1.36)), .020, shadow("teal", 1.6), taper=False)
        a.mark(k(stroke([(-.45, 1.36), (-.43, 1.325), (-.31, 1.325), (-.29, 1.36)], .036)), "ink")
        a.add(q(ell(.165, 1.365, .145)), "amber", shade=.03)                                         # a rolled-up rug
        a.line(P(*[(.165 + math.cos(math.radians(40 - i * 24)) * (.012 + i * .0049), 1.365 + math.sin(math.radians(40 - i * 24)) * (.012 + i * .0049)) for i in range(24)]), .022, "#c9532f", taper=False)
        bowl = ell(-.50, 1.575, .132, .118); a.add(q(bowl), "#e4fbff", shade=False)                   # the goldfish rides on top
        a.mark(q(poly([(-.7, 1.40), (-.3, 1.40), (-.3, 1.605), (-.7, 1.615)], 0) & _in(bowl)), "#57c2f6")
        a.mark(q(blob([(-.575, 1.555), (-.53, 1.59), (-.48, 1.578), (-.435, 1.602), (-.448, 1.555), (-.435, 1.51), (-.48, 1.535), (-.53, 1.522)])), "#ff8a2b"); a.mark(q(ell(-.552, 1.562, .009)), "ink")
        a.mark(q(ell(-.555, 1.640, .030, .016, 35)), "white")
        for pts in (((-.205, 1.0), (-.215, 1.24), (-.20, 1.36), (-.19, 1.50)), ((.34, .86), (.385, 1.04), (.40, 1.22))): a.mark(q(stroke(pts, .064)), "ink"); a.mark(q(stroke(pts, .034)), "butter")
    with a.part("body", hue=True):
        _solid(a, dome, R, RD, .10)
        a.mark(t(rrect(-.7, .15, 1.4, .165, 0)) & _in(dome), RD)
        a.mark(puff(band, -.012), DARK)
        _window(a, t(poly([(-.12, .64), (.63, .64), (.43, .93), (.22, 1.055), (-.12, 1.065)], [.05, .05, .16, .12, .05])))
        a.add(pane, DARK, shade=False)
        a.line(t.p((-.175, .64), (-.185, .46), (-.15, .27)), .022); a.line(t.p((.635, .62), (.60, .53), (.52, .46)), .022)
        a.line(t.p((-.09, .56), (.02, .56)), .036)
        for x, w in ((.74, .27), (-.99, .27)): a.add(t(rrect(x, .23, w, .12, .058)), "chrome", shade=.03)
        _arch(a, .30, (-.53, .22), (.53, .22))
    with a.part("glint", plain=True):
        a.add(pane, "glass", shade=False)
        a.mark(t(ell(-.42, .69, .140, .14) | ell(-.525, .80, .054) | ell(-.315, .81, .054)) & _in(pane), "#5f7fa8", .75)      # somebody small had to sit in the back
        a.mark(t(poly([(-.59, .64), (-.50, .64), (-.35, 1.05), (-.42, 1.05)], .01)) & _in(pane), "white", .75)
        a.add(t(ell(.795, .50, .112, .130)), "cream", shade=.02); a.mark(t(ell(.770, .543, .040, .050)), "white")
        a.add(t(rrect(-.945, .40, .10, .15, .045)), "amber", shade=.02)
        a.add(t(poly([(.485, .83), (.53, .755), (.47, .90), (.415, .93)], .006)), "white", shade=False, line=False)
    lx, ly = t.p((-.565, 1.065))[0]
    with a.part("lid", at=(lx, ly), spin="lid", hue=True, ink=.026):                                # the tailgate
        a.add(move(puff(band, .004), -lx, -ly), R, shade=False)
        a.mark(move(t(stroke([(-.864, .655), (-.838, .760), (-.768, .884), (-.660, .984)], [.008, .028, .030, .010])), -lx, -ly), "white", .7)
    with a.part("wheel", at=(-.53, .22), also=[(.53, .22)], spin="wheel"): _tyre(a, .215)
    x, y = t.p((.115, .60))[0]
    a.anchor("driver", x, y, .88); a.anchor("cargo", -.84, .92); a.anchor("smoke", -1.02, .20)
    a.glow(.83, .53, .55, "butter", 1.2); a.glow(.95, .45, 2.1, "butter", .8, "beam"); a.glow(-.93, .46, .32, "red", 1)
    a.save()


def van():
    """Tall, tired and kind. One letter has had enough."""
    a = Art("van"); B, BD = "blue", "#5a55cf"
    box = poly([(-1.06, .24), (.84, .24), (.84, .92), (.685, 1.46), (.54, 1.575), (-.22, 1.545), (-1.10, 1.64)], [.10, .05, .05, .22, .16, 1.5, .30])
    nose = blob([(.50, .24), (.96, .245), (1.075, .34), (1.15, .50), (1.165, .68), (1.10, .85), (.96, .93), (.78, .945), (.5, .9)])
    shell = puff(puff(box | nose, .05), -.05)
    with a.part("back"):
        a.add(poly([(.10, .80), (.88, .80), (.70, 1.44), (.10, 1.44)], .08), DARK, shade=False); a.add(rrect(.11, .74, .20, .44, .08), SEAT, shade=.03)
    with a.part("body", hue=True):
        a.add(rrect(-.77, 1.50, .50, .115, .03), DARK, shade=False)                                   # hatch frame
        _solid(a, shell, B, BD, .10)
        a.mark(rrect(-.7, .20, 1.36, .16, 0) & _in(shell), BD)
        a.mark(stroke([(-1.018, .96), (-1.030, 1.325), (-.998, 1.445), (-.91, 1.533), (-.80, 1.564), (-.70, 1.558)], [.008, .036, .040, .040, .036, .02]), "white", .6)
        _window(a, poly([(.17, .885), (.775, .885), (.635, 1.36), (.17, 1.385)], [.05, .06, .13, .06]))
        a.line([(.105, 1.45), (.095, .9), (.13, .36)], .022)
        a.line([(.21, .79), (.33, .79)], .036)
        a.mark(ell(.748, .600, .050, .034), "#ff9ac4", .8)                                            # it means well
        _arch(a, .315, (-.62, .24), (.58, .24))
        a.add(rrect(-1.17, .25, .28, .13, .06), "chrome", shade=.03)
        a.add(stroke([(.78, .255), (.95, .285), (1.10, .37)], [.10, .13, .12]), "chrome", shade=.03)      # a long lower lip
        lid = _eye(a, ell(.945, .665, .145, .15), .039, shadow(B, .55), .029)                            # and a heavy eyelid
        a.mark(ell(.955, .625, .052) - lid, "amber"); a.mark(ell(.935, .63, .018), "white")
    with a.part("glint", plain=True):
        _solid(a, rrect(-1.135, .60, .10, .20, .04), "red", "#c92f55", .02)
        a.add(poly([(.195, 1.36), (.245, 1.36), (.195, 1.25)], .006) | poly([(.725, .905), (.755, .905), (.70, 1.09)], .006), "white", shade=False, line=False)
    with a.part("lid", at=(-.26, 1.60), spin="lid", hue=True, ink=.032): a.add(poly([(-.56, -.035), (.02, -.035), (.02, .03), (-.09, .075), (-.45, .075), (-.56, .03)], .03), light(B, .5), shade=.03)
    with a.part("wheel", at=(-.62, .245), also=[(.58, .245)], spin="wheel"): _tyre(a, .235)
    with a.part("sign", at=(-.49, .98), text=True, ink=.028):
        for g in _glyphs("MAYBE", 0, .04, .295, {0: (0, .0, 2), 2: (0, .012, 0)}) + _glyphs("TODAY", 0, -.25, .295, {4: (.02, -.035, -17)}):
            a.mark(puff(Polygon(g.exterior), -.03), "ink", clip=False); a.add(g, "cream", shade=False, line=.018)     # no wall paint inside the O
    a.anchor("driver", .455, .865, 1.0); a.anchor("cargo", -.53, 1.70); a.anchor("smoke", -1.16, .22)
    a.glow(.96, .64, .55, "butter", 1.2); a.glow(1.1, .5, 2.2, "butter", .8, "beam"); a.glow(-1.08, .70, .32, "red", 1)
    a.save()


# ---- specials -------------------------------------------------------------------------------------
def _cornet(a, x, y, s, col):
    """A little ice cream, flat: for the rack in the serving hatch."""
    a.mark(poly([(x - .42 * s, y + .62 * s), (x + .42 * s, y + .62 * s), (x, y - .35 * s)], .02 * s), "#eeb063"); a.mark(ell(x, y + .88 * s, .50 * s, .46 * s), col); a.mark(ell(x - .16 * s, y + 1.04 * s, .13 * s, .10 * s), "white", .8)


def ice_cream_truck():
    """Low truck, enormous cone. The roof is iced and sags a little under the weight."""
    a = Art("ice_cream_truck"); P, PD, M = "#ff9ec6", "#dd78bd", "#8fe9cd"; PISTACHIO, STRAWBERRY, VANILLA = "#a4e07f", "#ff7fa8", "#fff0c9"
    box = blob([(-1.13, .26), (-1.17, .60), (-1.16, .98), (-1.07, 1.12), (-.80, 1.135), (-.30, 1.09), (.30, 1.13), (.66, 1.125), (.80, 1.04), (.885, .83), (.93, .62), (.92, .30), (.80, .24), (-.2, .235), (-1.0, .24)])
    nose = blob([(.50, .24), (.98, .245), (1.10, .33), (1.165, .48), (1.14, .62), (1.02, .70), (.86, .715), (.6, .7)])
    shell = puff(puff(box | nose, .05), -.05); hatch, shelf = rrect(-.76, .61, .75, .36, .04), rrect(-.84, .565, .91, .078, .035)
    n = 7; w = .93 / n; awn = []
    for i in range(n):
        x0 = -.85 + i * w; q = lambda u: .050 * (u - n / 2) / (n / 2)
        awn.append(poly([(x0, 1.0), (x0 + w, 1.0), (x0 + w + q(i + 1), .845), (x0 + q(i), .845)], 0) | ell(x0 + w / 2 + (q(i) + q(i + 1)) / 2, .848, w / 2 + .004, .050))
    with a.part("back"):
        a.add(poly([(.24, .56), (.92, .56), (.80, 1.06), (.24, 1.06)], .08), DARK, shade=False); a.add(rrect(.25, .52, .18, .36, .08), SEAT, shade=.03)
    with a.part("cone", at=(-.30, 1.08), spin="bob"):
        k = Lean(6); cone = k(poly([(-.195, .28), (.195, .28), (.035, -.12), (-.035, -.12)], [.03, .03, .02, .02])); a.add(cone, "#eeb063", shade=.05)
        for i in range(-4, 6):
            for d in (-1, 1): a.mark(k(stroke([(d * (-.28 + i * .092), -.15), (d * (.02 + i * .092), .33)], .016)) & _in(cone), "#b9703a")
        a.add(k(blob([(-.275, .34), (-.245, .22), (-.18, .255), (-.125, .17), (-.06, .25), (.03, .21), (.03, .33), (-.02, .46), (-.14, .51), (-.25, .45)])), PISTACHIO, shade=.04)
        a.add(k(blob([(-.02, .33), (.01, .235), (.075, .26), (.135, .13), (.19, .25), (.255, .23), (.28, .36), (.24, .47), (.12, .52), (.0, .45)])), STRAWBERRY, shade=.04)
        a.add(k(blob([(-.185, .50), (-.15, .41), (-.06, .435), (.02, .39), (.09, .43), (.165, .41), (.185, .51), (.14, .63), (.0, .68), (-.14, .62)])), VANILLA, shade=.04)
        a.mark(k(blob([(-.135, .53), (-.10, .61), (-.02, .645), (-.07, .59), (-.10, .53)])), "white", .9)
        a.add(k(ell(.02, .70, .056)), "red", shade=.018); a.mark(k(ell(.0, .72, .014)), "white")
        _sprinkles(a, (-.20, .385, 30, "rose"), (-.105, .335, -40, "cream"), (.10, .355, 20, "cream"), (.215, .40, -60, "butter"), (.17, .30, 60, "cream"), f=k)
    with a.part("body"):
        a.add(rrect(-.955, 1.08, .30, .10, .02), DARK, shade=False)                                  # the freezer's far rim, seen when its lid is up
        _solid(a, shell, P, PD, .085); inner = _in(shell)
        a.mark(rrect(-1.3, .20, 2.6, .26, 0) & inner, M); a.mark(rrect(-.7, .20, 1.36, .115, 0) & inner, "#57cbbd"); a.mark(rrect(-1.3, .445, 2.6, .032, 0) & inner, "white")
        a.add(hatch, DARK, shade=False)
        for x, c in ((-.60, PISTACHIO), (-.385, STRAWBERRY), (-.17, VANILLA)): _cornet(a, x, .655, .105, c)
        _window(a, poly([(.31, .61), (.865, .61), (.765, 1.0), (.31, 1.01)], [.05, .05, .12, .05]))
        ice = _fix(shell - move(shell, 0, -.095) & rrect(-1.3, .9, 2.4, .4, 0))
        for x, y, d in ((-1.11, .80, .13), (-.985, .99, .10), (-.885, .90, .10), (.242, .84, .105), (.80, .935, .085)): ice = ice | stroke([(x, 1.07), (x, y)], d)
        ice = ice | (rrect(-.86, .998, 1.66, .08, 0) & shell)                                              # runs on behind the awning and over the top of the cab window
        ice = puff(puff(ice, .024), -.024) & shell; a.add(ice, "white", shade=.03)
        _sprinkles(a, (-1.095, .985, 60, "amber"), (-1.105, .86, 100, "rose"), (.225, 1.035, 40, "sky"), (.246, .895, -70, "rose"), (.335, 1.072, -20, "amber"), (.72, 1.055, 55, "#62c850"), (.793, .985, -60, "rose"))
        a.mark(rrect(-.86, .985, .95, .030, 0), "ink")
        for i, g in enumerate(awn): a.add(g, "rose" if i % 2 == 0 else "cream", shade=.03, line=.018)
        a.add(shelf, "cream", shade=.025)
        a.add(ell(1.0, .515, .105, .12), "cream", shade=.02); a.mark(ell(.977, .555, .038, .046), "white")
        for x in (.90, -1.22): a.add(rrect(x, .245, .30, .125, .06), "chrome", shade=.03)
        _arch(a, .30, (-.66, .225), (.62, .225)); _plug(a, (.90, .242), (.97, .242), (.97, .215), (.90, .205))
    with a.part("lit", lit=True, plain=True):
        g = _fix(hatch - puff(unary_union(awn), .012) - puff(shelf, .015)); a.add(_in(g), "#ffc861", shade=False, line=False); a.mark(rrect(-.9, .6, 1.1, .10, 0), "#ffe9a6")
        for x, c in ((-.60, PISTACHIO), (-.385, STRAWBERRY), (-.17, "#fff6dc")): _cornet(a, x, .655, .105, c)
    with a.part("glint", plain=True): a.add(poly([(.812, .63), (.842, .63), (.78, .85)], .006), "white", shade=False, line=False)
    with a.part("lid", at=(-.635, 1.14), spin="lid", ink=.032):                                     # the freezer
        a.add(blob([(-.36, -.035), (-.365, .02), (-.30, .065), (-.17, .078), (-.045, .065), (.02, .02), (.015, -.035), (-.17, -.03)]), M, shade=.025); a.mark(stroke([(-.30, .028), (-.20, .046), (-.12, .046)], [.01, .02, .01]), "white", .9)
    with a.part("horn", at=(.50, 1.13)):
        a.add(poly([(-.10, -.04), (.10, -.04), (.06, .10), (-.06, .10)], .02), "chrome", shade=.015); h = Lean(8, (0, .1))
        a.add(h(blob([(-.15, .10), (-.15, .20), (-.05, .215), (.06, .25), (.16, .33), (.17, .15), (.16, -.03), (.06, .05), (-.05, .085)])), "gold", shade=.03); a.add(h(ell(.165, .15, .042, .178)), "#d97a22", shade=False)
    with a.part("wheel", at=(-.66, .225), also=[(.62, .225)], spin="wheel"): _tyre(a, .215, "cream", dot="rose")
    a.anchor("driver", .575, .595, .86); a.anchor("cargo", -.82, 1.24); a.anchor("smoke", -1.24, .20)
    a.glow(1.03, .52, .55, "butter", 1.2); a.glow(1.15, .45, 2.1, "butter", .8, "beam"); a.glow(-1.16, .42, .3, "red", .7); a.glow(-.385, .74, .8, "amber", .9); a.glow(-.34, 1.55, .6, "pink", .8)
    a.save()


def street_sweeper():
    """Small, municipal, proud of it: the roof is an official cap, and the snout is too good for the dirt."""
    a = Art("street_sweeper"); G, GD, C = "#bfe64e", "#73c653", "#4a6fe0"; t = Lean(2.5, (-.2, .2))
    tub = t(blob([(-.64, .19), (-.73, .30), (-.765, .58), (-.715, .86), (-.58, .955), (-.40, .95), (-.28, .90), (-.215, .77), (.05, .725), (.21, .68), (.29, .52), (.26, .30), (.14, .19), (-.28, .18)]))
    cab = t(poly([(-.25, .55), (.275, .55), (.265, 1.22), (-.255, 1.22)], .04))
    with a.part("back"):
        a.add(t(poly([(-.22, .60), (.26, .60), (.25, 1.2), (-.22, 1.2)], .06)), DARK, shade=False); a.add(t(rrect(-.215, .58, .15, .38, .07)), SEAT, shade=.03)
    with a.part("snout", at=(.14, .50)):
        hose = a.add(stroke([(-.04, .0), (.17, .03), (.36, .09), (.48, .21), (.535, .35)], [.22, .20, .18, .17, .17]), "fog", shade=.035)
        for (x, y), (u, v) in (((.20, .04), (.96, .26)), ((.31, .075), (.88, .46)), ((.405, .13), (.74, .67)), ((.475, .205), (.56, .83)), ((.515, .29), (.36, .93))):
            a.mark(stroke([(x - v * .14, y + u * .14), (x + u * .012, y + v * .012), (x + v * .14, y - u * .14)], .028) & _in(hose), "slate")
        a.add(move(turn(poly([(-.10, -.02), (.10, -.02), (.17, .14), (-.17, .14)], [.02, .02, .03, .03]), -16), .54, .35), "orange", shade=.03)
    with a.part("body"):
        _solid(a, rrect(-.865, .45, .16, .17, .05), "red", "#c92f55", .02)
        a.add(cab, G, shade=False); _solid(a, tub, G, GD, .08)
        a.mark(t(rrect(-1, .15, 1.4, .13, 0)) & _in(tub), GD)
        _window(a, t(poly([(-.18, .765), (.205, .765), (.195, 1.18), (-.185, 1.18)], .05)))
        a.line(t.p((-.75, .665), (-.52, .69), (-.24, .685)), .022)                                   # the hopper's lid
        for i in range(3): a.line(t.p((-.60 + i * .075, .76), (-.59 + i * .075, .87)), .026)
        _arch(a, .225, (-.43, .165), (.02, .165)); a.mark(rrect(-.43, .0, .45, .285, 0), "ink")
        _eye(a, t(ell(.168, .592, .072, .078)), .0, GD, .012)                                         # a lamp that looks down on you
    with a.part("cap", at=t.p((.01, 1.18))[0]):
        a.add(blob([(-.29, .02), (-.365, .15), (-.23, .235), (.05, .265), (.325, .205), (.385, .10), (.30, .01), (0, .03)]), C, shade=.04)
        a.mark(blob([(-.285, .14), (-.21, .195), (-.05, .225), (-.11, .19), (-.21, .145)]), "white", .55)
        a.add(rrect(-.290, -.045, .595, .095, .03), "gold", shade=.02)
        a.add(blob([(.11, -.01), (.29, .0), (.41, -.055), (.445, -.11), (.35, -.095), (.21, -.07), (.10, -.055)]), "coal", shade=.015)
        a.add(star(.09, .115, 5, .075, .042, 4, .012), "gold", shade=False, line=.016)
    with a.part("beacon", at=t.p((-.01, 1.43))[0]):
        a.add(rrect(-.10, -.03, .20, .065, .02), "iron", shade=.01); a.add(poly([(-.08, .02), (.08, .02), (.07, .15), (-.07, .15)], [.01, .01, .06, .06]), "orange", shade=.025); a.mark(ell(-.030, .10, .018, .030), "white", .9)
    with a.part("wheel", at=(-.43, .165), also=[(.02, .165)], spin="wheel"): _tyre(a, .16)
    with a.part("brush", at=(.43, .255), spin="wheel"):
        a.add(star(0, 0, 16, .258, .207, r=.022), "sky", shade=False)
        for i in range(16): x, y = math.cos(TAU * i / 16 + math.pi / 2), math.sin(TAU * i / 16 + math.pi / 2); a.line([(x * .10, y * .10), (x * .222, y * .222)], .020, C)
        a.add(ell(0, 0, .095), "chrome", shade=False); a.mark(ell(0, 0, .034), "slate"); a.mark(ell(.0, .060, .012) | ell(.052, -.030, .012) | ell(-.052, -.030, .012), "slate")
    with a.part("sign", at=(-.340, .485), text=True, plain=True): a.add(turn(letters("CLEANISH", 0, -.060, .168), 2.5), "ink", shade=False, line=False)
    x, y = t.p((.01, .725))[0]
    a.anchor("driver", x, y, .77); a.anchor("cargo", -.48, 1.04); a.anchor("smoke", -.84, .22); a.anchor("snout", .74, 1.02)
    a.glow(-.02, 1.50, .75, "orange", 1.4); a.glow(.17, .57, .40, "butter", 1.1); a.glow(.45, .5, 1.7, "butter", .7, "beam"); a.glow(-.81, .53, .26, "red", .9)
    a.save()


if __name__ == "__main__":
    draw(cargo_bike, scooter, bike_trailer, hatchback, van, ice_cream_truck, street_sweeper, sheet="sheet_wheels")
