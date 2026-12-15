"""Vehicles for the Railway and the Waterway."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *

DARK = "#3a2a5c"                # the inside of every cab
WINE = "#8c2146"                # the gaps between red spokes and bars
LEAF = "#45c23c"                # the game turns the hue of most vehicles: this green also makes a good blue, violet, raspberry and amber


def _window(a, g):
    """A hole for the driver (or the glass behind it), with ink under its edge so that no paint shines through."""
    a.mark(puff(g, .020), "ink"); a.cut(g)


# ---- the Railway ----------------------------------------------------------------------------------
def steam_engine():
    """A kettle that went into transport: the dome is its lid, and somebody left the tea bag in."""
    a = Art("steam_engine", bg="ballast"); G = LEAF
    boiler = blob([(-.50, .40), (-.10, .345), (.30, .35), (.64, .43), (.855, .64), (.90, .87), (.81, 1.08), (.55, 1.225), (.18, 1.297), (-.14, 1.290), (-.50, 1.19)])
    band = stroke([(.455, .3), (.500, .82), (.455, 1.4)], .075); I = "#666b86"
    f = lambda g: turn(g, 3, (.62, 1.1))
    with a.part("back", plain=True): a.add(poly([(-1.0, .78), (-.44, .78), (-.44, 1.36), (-.98, 1.36)], .06), DARK, shade=False, line=False)
    with a.part("trim"):                                                                                                  # everything that keeps its colour when the paint changes
        fun = a.add(f(stroke([(.62, 1.08), (.62, 1.28), (.62, 1.43), (.62, 1.60)], [.30, .32, .39, .54], smooth=False) & rrect(0, 1, 1.3, .60, 0)), "coal", shade=.07)
        a.mark(fun & f(rrect(.2, 1.32, .9, .12, 0)), "red"); a.mark(f(stroke([(.505, 1.20), (.475, 1.30)], .03)), "white", .35)
        a.add(f(rrect(.30, 1.535, .64, .13, .055)), "gold", shade=.035); a.mark(f(rrect(.36, 1.622, .28, .02, .01)), "white", .8)
        a.add(poly([(.84, .76), (1.03, .70), (1.03, 1.04), (.84, .98)], .03), "gold", shade=.035); a.add(ell(1.035, .87, .058, .165), "cream", shade=.02); a.mark(ell(1.022, .93, .02, .055), "white")
        a.add(poly([(.66, .42), (.90, .42), (.99, .24), (1.17, .055), (.66, .055)], [.02, .03, .12, .04, .02]), "red", shade=.04)         # cow-catcher
        for k in range(3): a.mark(poly([(.735 + k * .054, .35), (.763 + k * .058, .35), (.83 + k * .104, .095), (.762 + k * .104, .095)], .008), WINE)
        a.add(rrect(.62, .355, .36, .11, .04), "cream", shade=.03)
    with a.part("body", hue=True):
        a.add(rrect(-.90, .22, 1.56, .26, .05), "night", shade=False)                                                     # frame
        a.add(rrect(-.05, 1.20, .24, .175, .035), "steel", shade=.03); a.mark(rrect(-.02, 1.345, .18, .05, .01), "ink")   # the hole under the lid
        b = a.add(boiler, G, shade=.11)
        a.mark(b & rrect(-.6, .30, 1.6, .24, 0), shadow(G, 1.0))
        a.mark(b - rrect(-1, 0, 1.49, 2, 0), "ink")                                        # bed for the smokebox
        a.add(b & band, "cream", shade=.018, line=.020)
        a.add(poly([(-1.07, .36), (-.38, .36), (-.385, 1.38), (-1.02, 1.40)], [.10, .05, .03, .03]), G, shade=.08)        # cab
        a.mark(rrect(-.985, .655, .52, .105, .035) - rrect(-.963, .677, .476, .061, .02), "cream")
        _window(a, poly([(-.975, .84), (-.47, .84), (-.47, 1.29), (-.945, 1.30)], [.05, .05, .09, .11]))
        a.add(poly([(-1.19, 1.36), (-.24, 1.33), (-.34, 1.46), (-.72, 1.54), (-1.09, 1.50)], [.05, .05, .12, .4, .14]), "cream", shade=.045)   # roof
        a.mark(blob([(-.32, 1.11), (-.17, 1.165), (-.01, 1.185), (-.01, 1.150), (-.16, 1.125), (-.30, 1.07)]), "white", .7)
    with a.part("smokebox", plain=True):                                                                                  # on its own, because iron stays iron whatever the paint
        s = a.add(puff(boiler, -.012) - rrect(-1, 0, 1.49, 2, 0) - puff(band, .009), I, shade=False, line=False); a.mark(s - move(boiler, -.0675, .09), shadow(I))
        a.mark(blob([(.60, 1.115), (.71, 1.065), (.79, .96), (.75, .94), (.68, 1.025), (.59, 1.075)]), "white", .55)
    with a.part("glint", plain=True): a.add(poly([(-.958, 1.06), (-.930, .92), (-.908, .92), (-.938, 1.15)], .006), "white", shade=False, line=False)
    with a.part("tag", at=(.15, 1.27), spin="bob", ink=.030):
        a.line([(0, .0), (.014, -.10), (.0, -.22)], .026, taper=False)
        t = lambda g: turn(g, -5, (0, -.2))
        a.add(t(poly([(-.105, -.465), (.105, -.465), (.105, -.25), (.045, -.195), (-.045, -.195), (-.105, -.25)], .018)), "cream", shade=.02)
        a.mark(t(poly([(-.066, -.41), (-.054, -.315), (.07, -.262), (.048, -.39)], [.0, .06, .0, .06])), "green"); a.line([(-.08, -.438), (-.02, -.36), (.038, -.30)], .014, "pine")
    with a.part("lid", at=(.31, 1.315), spin="lid", ink=.036):
        a.add(ell(-.24, .02, .19, .17) & rrect(-.5, .02, .7, .4, 0), "gold", shade=.05); a.add(rrect(-.475, -.035, .475, .085, .04), "gold", shade=.03)
        a.add(ell(-.24, .215, .065, .058), "red", shade=.02); a.mark(stroke([(-.378, .06), (-.358, .12), (-.305, .16)], .035, .02), "white", .85)
    with a.part("cylinder", ink=.034):
        a.add(rrect(.345, .355, .32, .165, .045), "steel", shade=.035); a.mark(rrect(.40, .30, .035, .3, 0) | rrect(.575, .30, .035, .3, 0), "gold")
    with a.part("wheel", at=(-.665, .285), also=[(-.01, .285)], spin="wheel"):
        r = .275; a.add(ell(0, 0, r), "steel", shade=.03); a.add(ell(0, 0, r * .79), "red", shade=False)
        for i in range(5): a.mark((pie(0, 0, r * .66, 72 * i + 10, 72 * i + 62) - ell(0, 0, r * .36)).buffer(-.010).buffer(.010), WINE)
        a.add(ell(0, 0, r * .26), "gold", shade=.015); a.mark(pie(0, 0, r * .96, 112, 150) - ell(0, 0, r * .86), "white", .8)
    with a.part("wheel_small", at=(.49, .155), spin="wheel", ink=.040):
        a.add(ell(0, 0, .142), "steel", shade=.025); a.add(ell(0, 0, .088), "red", shade=False)
        for i in range(3): a.mark(ell(.056 * math.cos(TAU * i / 3), .056 * math.sin(TAU * i / 3), .017), WINE)
        a.mark(ell(0, 0, .026), "gold")
    with a.part("rod", at=(-.565, .195), ink=.03):
        a.add(rrect(-.065, -.042, .785, .084, .04) | ell(0, 0, .07) | ell(.655, 0, .07), "chrome", shade=.025)
        for x in (0, .655): a.mark(ell(x, 0, .028), "slate")
    a.anchor("driver", -.72, .795, .98); a.anchor("cargo", .07, 1.38); a.anchor("smoke", .59, 1.70); a.anchor("crank", .10, -.09)
    a.glow(1.06, .87, .55, "butter", 1.2); a.glow(1.10, .85, 2.2, "butter", .8, "beam"); a.glow(-.54, .92, .5, "orange", .9); a.glow(.07, 1.34, .35, "amber", .5)
    a.save()


def tram():
    """Short, round, and not the one you are waiting for."""
    a = Art("tram", bg="ballast"); R = "red"
    W = (-.90, -.31); w = .49; S, T = .585, 1.03                                                                        # passenger windows: left edges, width, sill, top
    with a.part("back", plain=True):
        a.add(rrect(.26, .52, .66, .56, .08), DARK, shade=False, line=False); a.add(rrect(.32, .52, .17, .38, .07), "teal", shade=.03)
        for x in W:
            a.add(rrect(x - .03, S - .04, w + .06, T - S + .08, .04), "glass", shade=False, line=False); a.mark(rrect(x - .03, S - .04, w + .06, .17, 0), "#86cdea")
            a.mark(poly([(x + .07, S - .04), (x + .17, S - .04), (x + .33, T + .04), (x + .23, T + .04)], .01), "white", .75)
            for s in (.13, .34): a.mark(stroke([(x + s, T + .03), (x + s, T - .09)], .020) | ring(x + s, T - .125, .036, .020), "coral")        # hand straps
    with a.part("body", hue=True):
        a.add(rrect(-.62, .085, 1.24, .20, .05), "iron", shade=.03)                                                      # truck
        up = poly([(-1.05, .53), (1.05, .53), (.95, 1.30), (-.95, 1.30)], [0, 0, .16, .16])
        lo = poly([(-.84, .185), (.84, .185), (1.01, .29), (1.05, .46), (1.05, .54), (-1.05, .54), (-1.05, .46), (-1.01, .29)], [.10, .10, .13, .1, 0, 0, .1, .13])
        a.add(up, "cream", shade=.085); a.add(lo, R, shade=.055)
        a.mark(rrect(-.84, .385, 1.60, .036, .01), "cream")
        for x in W: _window(a, rrect(x, S, w, T - S, .08))
        _window(a, poly([(.31, S), (.90, S), (.855, T), (.31, T)], [.05, .07, .12, .08]))
        a.add(rrect(-.68, 1.30, .34, .115, .02), "iron", shade=.02)                                                        # curb of the hatch
        a.add(ell(0, 1.15, 1.27, .265) & rrect(-1.075, 1.245, 2.15, .3, (.04, .04, 0, 0)), "steel", shade=.045)
        a.mark(stroke([(-.82, 1.315), (-.5, 1.355), (-.15, 1.375)], .024), "white", .8)
    with a.part("lamps", ink=.032):
        a.add(ell(1.02, .37, .095, .115), "chrome", shade=.02); a.add(ell(1.035, .37, .062, .085), "cream", shade=False, line=.014); a.mark(ell(1.025, .395, .022, .035), "white")
        a.add(rrect(-1.10, .31, .09, .15, .035), "amber", shade=.02)
    with a.part("glint", plain=True): a.add(poly([(.338, .82), (.368, .68), (.390, .68), (.350, .91)], .006) | poly([(.80, .99), (.845, .89), (.825, .99), (.77, 1.005)], .006), "white", shade=False, line=False)
    with a.part("lid", at=(-.30, 1.41), spin="lid", ink=.036):
        a.add(rrect(-.44, -.035, .46, .09, .04), "fog", shade=.03); a.add(rrect(-.28, .05, .12, .05, .02), "coral", shade=.015)
    with a.part("pantograph", at=(.42, 1.40), spin="bob", ink=.030):
        for s in (-1, 1): a.add(stroke([(s * .06, .0), (s * .20, .125), (s * .05, .245)], .044, smooth=False), "red", shade=False, line=.014)
        a.add(rrect(-.15, -.03, .30, .06, .02), "iron", shade=.01); a.add(stroke([(-.25, .225), (-.18, .268), (.18, .268), (.25, .225)], .045), "chrome", shade=.01)
    with a.part("wheel", at=(-.33, .165), also=[(.33, .165)], spin="wheel", ink=.045):
        a.add(ell(0, 0, .160), "steel", shade=.03); a.add(ell(0, 0, .105), "iron", shade=.02)
        for i in range(4): a.mark(ell(.06 * math.cos(TAU * i / 4), .06 * math.sin(TAU * i / 4), .018), "ink")
        a.mark(ell(0, 0, .024), "chrome")
    text = letters("NOT THIS ONE", 0, -.056, .170, "Lilita", spacing=.006)
    with a.part("sign", at=(-.02, 1.185), text=True, ink=.034): a.add(rrect(-.63, -.10, 1.26, .21, .05), "night", shade=.025); a.mark(text, "butter")
    with a.part("lit", lit=True, plain=True):
        for x in W:
            a.add(rrect(x + .01, S + .01, w - .02, T - S - .02, .07), "#ffdd8a", shade=False, line=False)
            for s in (.13, .34): a.mark(stroke([(x + s, T - .01), (x + s, T - .09)], .020) | ring(x + s, T - .125, .036, .020), "#d9824a")
    with a.part("signlit", at=(-.02, 1.185), lit=True, text=True, plain=True): a.add(text, "#ffefa6", shade=False, line=False)
    a.anchor("driver", .60, .535, .98); a.anchor("cargo", -.53, 1.48); a.anchor("smoke", -1.10, .18)
    a.glow(1.05, .37, .5, "butter", 1.2); a.glow(1.1, .35, 2.2, "butter", .8, "beam"); a.glow(-1.06, .385, .32, "amber", 1); a.glow(-.02, 1.185, .8, "butter", .6); a.glow(-.36, .80, .8, "amber", .7); a.glow(.42, 1.67, .28, "sky", .8)
    a.save()


def mine_cart():
    """It has had falls. Somebody put a plaster on the worst one."""
    a = Art("mine_cart", bg="ballast"); B = "#4a86ea"
    with a.part("back"):                                                                                                  # pickaxe
        a.add(stroke([(-.05, .70), (-.425, 1.50)], .085), "tan", shade=.02)
        a.add(move(turn(blob([(-.40, -.135), (-.22, .03), (.0, .085), (.22, .03), (.40, -.135), (.19, -.055), (.0, -.04), (-.19, -.055)]), 25), -.365, 1.36), "chrome", shade=.035)
    with a.part("body", hue=True):
        a.add(rrect(-.60, .19, 1.20, .13, .05), "iron", shade=.03)
        t = a.add(poly([(-.49, .26), (.47, .26), (.55, .45), (.70, .88), (-.73, .88), (-.67, .67), (-.535, .555), (-.585, .42)], [.10, .12, .1, .02, .02, .06, .05, .08]), B, shade=.09)
        a.mark(t & rrect(-.8, .2, 1.6, .15, 0), shadow(B, .9)); a.mark(puff(t, -.012) & rrect(-.75, .50, .20, .30, 0), B)
        for p, q in (((-.36, .2), (-.49, .9)), ((.33, .2), (.46, .9))):
            a.add(t & stroke([p, q], .09), "steel", shade=.02, line=.018)
            for k in (.30, .52, .74): a.mark(ell(p[0] + (q[0] - p[0]) * k, .2 + .7 * k, .019), "slate")
        a.add(stroke([(-.79, .885), (-.44, .85), (-.10, .88), (.30, .84), (.78, .875)], .14), "steel", shade=.04)
        a.mark(stroke([(.46, .895), (.56, .902), (.68, .918)], .024), "white", .8); a.mark(ell(.40, .888, .014), "white", .8)
        a.line([(-.25, .74), (-.30, .66), (-.28, .57)], .028); a.line([(.215, .62), (.24, .53), (.20, .44)], .028)
    with a.part("patch", ink=.026):
        for r in (40, -36): a.add(turn(rrect(-.225, .515, .45, .135, .065), r, (-.02, .58)), "skin", shade=.02, line=.02)
        a.mark(turn(rrect(-.09, .515, .14, .135, .02), 40, (-.02, .58)), light("skin", .9))
        for r in (40, -36):
            for x in (-.175, .13): a.mark(turn(ell(x, .56, .012) | ell(x, .604, .012), r, (-.02, .58)), shadow("skin", 1.4))
    with a.part("arm", ink=.030): a.add(stroke([(.62, .72), (.80, .86), (.845, 1.10), (.95, 1.25), (1.07, 1.22), (1.08, 1.13)], .066), "steel", shade=.015); a.add(rrect(.55, .655, .15, .14, .04), "steel", shade=.02); a.mark(ell(.625, .725, .024), "slate")
    with a.part("lid", at=(-.13, .985), spin="lid", ink=.036):
        a.add(rrect(-.71, -.045, .72, .10, .025), "tan", shade=.03)
        for x in (-.48, -.24): a.line([(x, -.035), (x + .01, .045)], .02, taper=False)
        a.add(rrect(-.45, .045, .16, .06, .025), "brown", shade=.015)
    with a.part("wheel", at=(-.33, .17), also=[(.33, .17)], spin="wheel", ink=.045):
        a.add(ell(0, 0, .165), "steel", shade=.03); a.add(ell(0, 0, .105), "iron", shade=.02)
        for i in range(4): a.mark(ell(.060 * math.cos(TAU * i / 4), .060 * math.sin(TAU * i / 4), .018), "ink")
        a.mark(ell(0, 0, .028), "chrome")
    with a.part("lantern", at=(1.08, 1.13), spin="bob", ink=.034):
        a.add(ring(0, -.045, .05, .028), "steel", shade=False, line=False); a.add(poly([(-.12, -.13), (.12, -.13), (.06, -.065), (-.06, -.065)], .015), "red", shade=.02)
        a.add(rrect(-.098, -.35, .196, .23, .05), "amber", shade=.02); a.mark(drop(0, -.245, .15), "cream"); a.add(rrect(-.125, -.41, .25, .075, .02), "red", shade=.02)
    a.anchor("driver", .35, .84, 1.0); a.anchor("cargo", -.48, 1.06); a.anchor("smoke", -.72, .16)
    a.glow(1.08, .88, .75, "amber", 1.3); a.glow(1.12, .86, 2.0, "amber", .7, "beam")
    a.save()


# ---- the Waterway ---------------------------------------------------------------------------------
def _hull(g): return g - rrect(-4, -4, 8, 3.93, 0)                                                                       # boats end flat under the foam: with its ink the hull reaches y = -.14


def _foam(a, x0, x1, seed=0):
    """The wash along the waterline, from stern x0 to bow x1; it hides the flat cut of the hull. A wave breaks at the bow, a smaller one behind."""
    n = max(6, int(round((x1 - x0) / .19))); X = [x0 + (x1 - x0) * i / n for i in range(n + 1)]; W = "#f8fffd"
    with a.part("foam", plain=True):
        top = [(x, .002 + (.032 if i % 2 else -.028) + .012 * math.sin(i * 1.7 + seed)) for i, x in enumerate(X)]
        low = [(x, -.172 + (.014 if i % 2 else -.010)) for i, x in enumerate(X)]
        g = blob([(x0 - .09, -.095), (x0 - .01, -.155)] + low[1:-1] + [(x1 + .02, -.15), (x1 + .13, -.090), (x1 + .05, -.02)] + top[::-1][1:-1] + [(x0 - .03, -.02)])
        bow = stroke([(x1 - .22, -.07), (x1 - .06, -.005), (x1 + .030, .090), (x1 + .105, .140), (x1 + .170, .105), (x1 + .160, .045), (x1 + .118, .055)], [.10, .135, .105, .074, .050, .034, .020], n=12)
        aft = stroke([(x0 + .18, -.07), (x0 + .04, -.02), (x0 - .035, .050), (x0 - .10, .078), (x0 - .140, .042), (x0 - .112, .014)], [.09, .110, .080, .054, .036, .020], n=12)
        a.add(g, "#b3eaf4", shade=False, line=False); a.mark(g & move(g, -.010, .048), W); a.mark(bow | aft, W, clip=False)
        for k in (.30, .64):                                                                                              # a couple of curls in the foam
            x = x0 + (x1 - x0) * k; a.mark(stroke([(x - .19, -.078), (x - .07, -.076), (x + .015, -.052), (x + .042, -.012), (x + .012, .010), (x - .012, -.010)], [.004, .016, .025, .024, .017, .008], n=12), "#8ad8ea")


def tugboat():
    """Small boat, large funnel. One of the fenders is a doughnut, and the driver has been waiting a while."""
    a = Art("tugboat", bg="water"); R = "red"
    f = lambda g: turn(g, 6, (-.36, .4))
    with a.part("back", plain=True): a.add(rrect(-.03, .56, .60, .58, .06), DARK, shade=False, line=False); a.add(rrect(.03, .56, .16, .36, .06), "teal", shade=.03)
    with a.part("body", hue=True):
        fun = a.add(f(poly([(-.60, .30), (-.12, .30), (-.10, 1.56), (-.62, 1.56)], .03)), R, shade=.08)                  # funnel
        a.mark(fun & f(rrect(-.8, 1.02, .9, .23, 0)), "cream"); a.mark(fun & f(rrect(-.16, 1.02, .06, .23, 0)), shadow("cream"))
        a.add(f(rrect(-.67, 1.46, .62, .15, .055)), "iron", shade=.045); a.mark(f(rrect(-.61, 1.56, .22, .02, .01)), "white", .5)
        a.mark(f(rrect(-.565, .80, .038, .17, .018)), "white", .55)
        a.add(poly([(-.17, .36), (.62, .40), (.60, 1.15), (-.13, 1.16)], .05), "cream", shade=.07)                       # wheelhouse
        _window(a, poly([(.015, .64), (.53, .65), (.52, 1.085), (.03, 1.085)], [.06, .06, .07, .07]))
        a.add(poly([(-.27, 1.14), (.80, 1.06), (.74, 1.18), (.34, 1.30), (-.17, 1.30)], [.05, .05, .06, .3, .12]), R, shade=.05)
        a.add(rrect(-.95, .36, .37, .32, .03), "cream", shade=.045); a.mark(rrect(-.92, .645, .31, .05, 0), "ink")       # hatch
        h = a.add(_hull(blob([(-.86, -.20), (.0, -.24), (.70, -.20), (.98, .08), (1.08, .42), (1.08, .70), (.82, .585), (.40, .475), (-.10, .415), (-.62, .42), (-1.02, .52), (-1.09, .30), (-1.03, .02)])), R, shade=.10)
        a.mark(h & rrect(-1.3, -.3, 2.6, .345, 0), shadow(R)); a.mark(stroke([(-.985, .375), (-.90, .345), (-.80, .325)], .032), "white", .55)
        a.add(stroke([(-1.06, .505), (-.62, .42), (-.10, .415), (.40, .475), (.82, .585), (1.06, .69)], .10), "cream", shade=.03)
    with a.part("glint", plain=True): a.add(poly([(.040, .84), (.062, .71), (.084, .71), (.050, .93)], .006), "white", shade=False, line=False)
    with a.part("lid", at=(-.545, .705), spin="lid", ink=.036): a.add(rrect(-.45, -.035, .46, .09, .035), "tan", shade=.03); a.add(rrect(-.30, .05, .14, .055, .02), "brown", shade=.015)
    with a.part("lamp", ink=.032):
        a.add(poly([(.22, 1.27), (.38, 1.27), (.34, 1.36), (.26, 1.36)], .015), "iron", shade=.015); a.add(poly([(.16, 1.36), (.38, 1.32), (.38, 1.54), (.16, 1.50)], .04), "gold", shade=.03); a.add(ell(.385, 1.43, .04, .11), "cream", shade=False)
    with a.part("fenders", ink=.030):
        for x, y, r in ((-.66, .20, .160), (.96, .34, .195)):
            a.add(ell(x, y, r) - ell(x, y, r * .50), "coal", shade=.035); a.mark(pie(x, y, r * .90, 108, 152) - ell(x, y, r * .72), "white", .5)
        x, y, r = .16, .19, .180; bite = ell(x + .140, y + .120, .060) | ell(x + .072, y + .172, .052) | ell(x + .185, y + .045, .050)
        a.add(ell(x, y, r) - ell(x, y, .076) - bite, "tan", shade=.03)
        wavy = blob([(x + .145 * math.cos(TAU * i / 14) * (1.07 if i % 2 else .94), y + .010 + .145 * math.sin(TAU * i / 14) * (1.07 if i % 2 else .94)) for i in range(14)])
        a.mark(wavy - ell(x, y, .096) - bite.buffer(.014), "pink")
        for i, c in ((1.95, "butter"), (2.75, "white"), (3.6, "sky"), (4.5, "butter"), (5.5, "white")): X, Y = x + .120 * math.cos(i), y + .120 * math.sin(i); a.mark(turn(rrect(X - .026, Y - .011, .052, .022, .01), i * 80, (X, Y)), c)
    _foam(a, -1.0, 1.0)
    a.anchor("driver", .275, .60, .98); a.anchor("cargo", -.77, .80); a.anchor("smoke", -.48, 1.68)
    a.glow(.28, .86, .7, "butter", .7); a.glow(.40, 1.43, .5, "butter", 1.2); a.glow(.42, 1.42, 2.4, "butter", .8, "beam")
    a.save()


def swan_boat():
    """A pedal boat. It has carried four thousand people and liked none of them."""
    a = Art("swan_boat", bg="water"); C = "rose"
    with a.part("back", hue=True): a.add(rrect(-.46, .36, .44, .66, .18), C, shade=.05); a.mark(stroke([(-.385, .60), (-.385, .84), (-.33, .93)], .035), "white", .5)   # seat
    px, py = .56, .10
    o = lambda g: move(g, -px, -py)
    q = lambda *p: [(x - px, y - py) for x, y in p]
    with a.part("neck", at=(px - .04, py), spin="bob"):
        n = stroke([(.50, .0), (.70, .32), (.60, .66), (.555, .95), (.62, 1.22), (.76, 1.38)], [.78, .50, .27, .21, .22, .30]) | ell(.76, 1.41, .23, .20)
        a.add(o(n - rrect(-4, -4, 8, 3.98, 0)), "white", shade=.07)
        a.mark(o(n & stroke([(.36, .60), (.62, .50), (.95, .60)], .065)), "coal")                                        # a lamp on a strap, which it did not ask for
        a.add(o(poly([(.80, .40), (.91, .38), (.91, .60), (.80, .58)], .03)), "gold", shade=.02); a.add(o(ell(.915, .49, .037, .108)), "cream", shade=False)
        a.add(o(blob([(.86, 1.44), (.955, 1.535), (1.02, 1.47), (1.0, 1.33), (.95, 1.25), (.90, 1.31)])), "coal", shade=False)                   # black mask: a swan, not a goose
        a.add(o(blob([(.96, 1.47), (1.06, 1.44), (1.25, 1.27), (1.22, 1.19), (1.05, 1.20), (.95, 1.27)])), "orange", shade=.03)
        a.line(q((.97, 1.345), (1.07, 1.32), (1.17, 1.24)), .022)
        a.add(o(ell(.765, 1.46, .110)), "white", shade=False, line=.022); a.mark(o(ell(.73, 1.43, .050)), "ink"); a.mark(o(ell(.715, 1.445, .016)), "white")
        a.mark(o(pie(.765, 1.463, .123, 0, 180)), "#cdbfee"); a.line(q((.64, 1.47), (.765, 1.478), (.890, 1.455)), .036, taper=False)
        a.line(q((.70, 1.325), (.765, 1.308), (.825, 1.33)), .020)
    with a.part("body", hue=True):
        b = a.add(_hull(poly([(-.80, -.20), (.70, -.20), (.88, .10), (.74, .40), (.42, .54), (-.42, .54), (-.66, .62), (-.84, .86), (-.87, .70), (-1.04, .76), (-1.0, .58), (-1.12, .54), (-1.02, .20)], [.2, .25, .25, .25, .2, .2, .25, .03, .03, .03, .03, .04, .4])), "white", shade=.10)
        a.mark(b & rrect(-1.3, -.3, 2.6, .395, 0), C)
        a.mark(ell(-.15, .350, .29, .125), C); a.mark(ell(-.15, .350, .25, .090), "ink")                                  # the locker under the wing
        a.add(stroke([(-.50, .555), (.0, .54), (.34, .545)], .085), C, shade=.025)
    with a.part("lid", at=(.36, .34), spin="lid", ink=.042):
        a.add(blob([(.06, .02), (-.02, .13), (-.22, .17), (-.55, .16), (-.82, .20), (-1.02, .28), (-.97, .16), (-.86, .07), (-.92, .03), (-.86, -.05), (-.70, -.08), (-.74, -.13), (-.64, -.185), (-.40, -.205), (-.12, -.19), (.04, -.10)]), "white", shade=.06)
        a.line([(-.85, .07), (-.66, .045), (-.48, .07)], .026); a.line([(-.69, -.08), (-.50, -.09), (-.34, -.055)], .026)
    with a.part("sign", at=(-.83, .31), text=True, ink=.03, hue=True): a.add(ell(0, 0, .105), C, shade=.02); a.mark(letters("7", 0, -.058, .17, "Lilita"), "white")
    _foam(a, -.95, .93)
    a.anchor("driver", .0, .51, 1.0); a.anchor("cargo", -.16, .42); a.anchor("smoke", -.98, .05)
    a.glow(.88, .49, .5, "butter", 1.2); a.glow(.91, .48, 2.0, "butter", .8, "beam"); a.glow(-.1, .80, .6, "pink", .5)
    a.save()


def _crate(a, x, y, w, h, c):
    """A wooden box: planks between two posts."""
    a.add(rrect(x, y, w, h, .02), c, shade=.045)
    for k in (1, 2): a.mark(rrect(x, y + h * k / 3 - .007, w, .014, 0), shadow(c, 1.5))
    for q in (x, x + w - .065): a.mark(rrect(q, y, .065, h, 0), light(c, .55)); a.mark(rrect(q + (.065 if q == x else -.012), y, .012, h, 0), shadow(c, 1.2))


def barge():
    """Long, low, slow. One sock."""
    a = Art("barge", bg="water"); G = LEAF
    with a.part("back", plain=True): a.add(rrect(-1.07, .42, .54, .52, .05), DARK, shade=False, line=False)
    with a.part("chimney", ink=.032):
        a.add(poly([(-1.0, .98), (-.86, .98), (-.87, 1.20), (-1.02, 1.20)], .015), "steel", shade=.03); a.add(poly([(-1.11, 1.185), (-.78, 1.185), (-.90, 1.285), (-1.0, 1.285)], .02), "coral", shade=.02)
    with a.part("mast", ink=.032):
        a.add(stroke([(.66, .22), (.675, 1.10)], .062), "tan", shade=.015); a.add(ell(.675, 1.165, .080), "cream", shade=.02); a.mark(ell(.65, 1.19, .022, .028), "white")       # pole and lamp
        a.line([(-.52, 1.0), (-.1, .945), (.30, .985), (.65, 1.075)], .026, taper=False)
        for x, y in ((-.27, .955), (-.02, .940)): a.add(turn(rrect(x - .020, y - .050, .040, .095, .012), 4, (x, y)), "tan", shade=False, line=False)                           # pegs for the rest of the laundry
    with a.part("load", ink=.042):
        _crate(a, -.40, .16, .48, .44, "tan"); a.mark(rrect(-.37, .565, .42, .05, 0), "ink"); _crate(a, .12, .16, .33, .29, "#d99a5f")
        for r, s in ((-62, .68), (60, .72), (-34, .94), (32, .96), (-3, 1.1)): a.add(move(turn(grow(blob([(0, 0), (.068, .14), (.0, .40), (-.068, .14)]), s), -r), .94, .50), "green", shade=.02, line=.018)
        a.add(poly([(.81, .50), (1.07, .50), (1.03, .20), (.85, .20)], .02), "shell", shade=.03); a.add(rrect(.78, .455, .32, .075, .025), "shell", shade=.02)
    with a.part("body", hue=True):
        a.add(poly([(-1.13, .20), (-.48, .20), (-.48, .94), (-1.11, .95)], .03), "cream", shade=.05); _window(a, rrect(-1.045, .47, .49, .41, .07))
        a.add(poly([(-1.20, .91), (-.38, .89), (-.47, 1.0), (-.79, 1.05), (-1.12, 1.03)], [.04, .04, .08, .3, .10]), G, shade=.04)
        h = a.add(_hull(poly([(-1.09, -.2), (.98, -.2), (1.16, .30), (.88, .25), (-.88, .25), (-1.16, .30)], [.10, .16, .03, .2, .2, .03])), G, shade=.07)
        a.mark(h & rrect(-1.5, -.3, 3, .325, 0), shadow(G)); a.mark(stroke([(-1.04, .165), (-.86, .140), (-.66, .136)], .030), "white", .5); a.mark(ell(-.585, .136, .016), "white", .5)
        a.add(stroke([(-1.15, .305), (-.88, .255), (.88, .255), (1.15, .305)], .10), "cream", shade=.03)
    with a.part("glint", plain=True): a.add(poly([(-1.030, .68), (-1.006, .55), (-.984, .55), (-1.020, .77)], .006), "white", shade=False, line=False)
    with a.part("lid", at=(.115, .63), spin="lid", ink=.036): a.add(rrect(-.56, -.04, .57, .09, .02), light("tan", .4), shade=.03); a.add(rrect(-.35, .05, .15, .05, .02), "brown", shade=.012)
    with a.part("sock", at=(.335, .99), spin="bob", ink=.032):
        k = a.add(blob([(-.08, .02), (.08, .02), (.085, -.17), (.20, -.23), (.215, -.32), (.14, -.365), (-.02, -.35), (-.085, -.27), (-.09, -.12)]), "cream", shade=.025)
        for y in (-.05, -.135): a.mark(k & rrect(-.2, y - .02, .5, .04, 0), "rose")
        a.mark(k & ell(.20, -.30, .085), "rose"); a.mark(k & ell(-.07, -.31, .07), "rose"); a.add(rrect(-.022, -.02, .044, .10, .012), "tan", shade=False, line=.016)
    _foam(a, -1.10, 1.06)
    a.anchor("driver", -.80, .43, .95); a.anchor("cargo", -.16, .74); a.anchor("smoke", -.945, 1.32)
    a.glow(-.80, .70, .6, "butter", .7); a.glow(.675, 1.165, .5, "butter", 1.2); a.glow(.70, 1.16, 2.2, "butter", .8, "beam")
    a.save()


if __name__ == "__main__":
    draw(steam_engine, tram, mine_cart, tugboat, swan_boat, barge, sheet="sheet_rails_boats", cols=3)
