"""The pieces every screen hangs on: the button, Otto, and one vehicle, driver and two pieces of loot as the yardstick for style."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *


# ---- Otto -----------------------------------------------------------------------------------------
def _snail(name, skin, shell, band, bow=None, lashes=False):
    a = Art(name, bg="paving")
    with a.part("body"):
        b = a.add(blob([(-1.06, .05), (-.80, .15), (-.42, .27), (.06, .33), (.33, .42), (.42, .66), (.47, .92), (.64, 1.10), (.88, 1.08), (1.03, .90),
                        (1.02, .70), (.90, .56), (.80, .40), (.83, .22), (.98, .08), (.90, .0), (.5, .015), (.2, -.01), (-.1, .015), (-.4, -.01), (-.7, .01)]), skin, shade=.085)
        a.mark(blob([(-1.1, .0), (-.7, .075), (-.2, .085), (.3, .09), (.7, .10), (1.0, .06), (1.0, -.1), (-1.0, -.1)]), light(skin, .9))            # pale sole
        for i in range(9): a.line([(-.74 + i * .185, .0), (-.72 + i * .185, .055)], .02, shadow(skin, 1.3))                                       # frilly hem
        a.mark(ell(.80, .70, .085, .055), "coral", .55)                                                                                             # cheek
        a.mark(blob([(.50, .88), (.60, 1.03), (.74, 1.05), (.62, .96)]), light(skin, 1.5), .8)
    with a.part("shell", at=(-.16, .34)):
        a.add(blob([(-.50, .08), (-.585, .36), (-.47, .68), (-.16, .875), (.20, .83), (.46, .58), (.53, .28), (.42, .05), (.10, -.07), (-.25, -.06)]), shell, shade=.12)
        c = (.0, .39); P = []; W = []
        for i in range(64):                                          # one spiral band, growing as it goes
            t = i / 63; ang = math.radians(-60 - t * 830); r = .035 * (.56 / .035) ** (t ** .92)
            P.append((c[0] + math.cos(ang) * r * 1.02, c[1] + math.sin(ang) * r * .92)); W.append(.018 + r * .30)
        a.mark(stroke(P, W, smooth=False), band)
        a.mark(stroke([(x - .0, y) for x, y in P], [w * .30 for w in W], smooth=False), light(band, .9))
        Q = []
        for i in range(64):
            t = i / 63; ang = math.radians(120 - t * 830); r = .030 * (.54 / .030) ** (t ** .92)
            Q.append((c[0] + math.cos(ang) * r * 1.02, c[1] + math.sin(ang) * r * .92))
        a.line(Q, .026, "ink", taper=False)
        a.mark(blob([(-.40, .48), (-.33, .62), (-.18, .74), (-.06, .78), (-.18, .66), (-.30, .52)]), light(shell, 2), .85)
        a.mark(ell(.04, .785, .028), light(shell, 2), .85)
        a.parts[-1].ops.append(("fill", (a._p().sil - move(a._p().sil, -.07, .10)), "ink", .16))
    for i, (x, dx) in enumerate(((.66, -.02), (.86, .04))):          # the far eye first
        with a.part(f"eye{i}", at=(x, 1.0)):
            a.add(stroke([(0, -.04), (dx * .6, .12), (dx, .28)], [.115, .085, .09]), skin, shade=.03)
            a.add(ell(dx + .01, .40, .165, .175), "white", shade=.035)
            if lashes:
                for s in (28, 62): a.line([(dx + .01 + math.cos(math.radians(s)) * .16, .40 + math.sin(math.radians(s)) * .17), (dx + .01 + math.cos(math.radians(s)) * .26, .40 + math.sin(math.radians(s)) * .27)], .034)
        with a.part(f"pupil{i}", at=(x + dx + .05, 1.40), plain=True):
            a.add(ell(0, 0, .082, .098), "ink", shade=False, line=False)
            a.mark(ell(-.026, .036, .030), "white"); a.mark(ell(.032, -.034, .014), "white", .9)
    with a.part("mouth", at=(.90, .70), plain=True): a.line([(-.10, .035), (-.03, -.022), (.045, -.005), (.075, .04)], .034)
    if bow:
        with a.part("bow", at=(.83, .47)):
            for s in (-1, 1): a.add(poly([(0, -.045), (s * .185, -.125), (s * .205, 0), (s * .185, .125), (0, .045)], .035), bow, shade=.03)
            a.add(rrect(-.055, -.06, .11, .12, .04), shadow(bow), shade=.02)
            for s, x, y in ((1, .12, .045), (1, .13, -.05), (-1, .13, .04), (-1, .11, -.05)): a.mark(ell(s * x, y, .016), "cream")
    a.anchor("hand", 1.02, .40); a.anchor("hat", .74, 1.10); a.anchor("back", -.20, 1.20); a.anchor("face", .76, 1.40)
    a.save()


def otto(): _snail("otto", "snail", "shell", "#ffbe85", "rose")
def rhoda(): _snail("rhoda", "#f9d7ea", "#6f8df2", "#b9ccff", None, True)


# ---- the button -----------------------------------------------------------------------------------
def button():
    """WAIT-O-MATIC. The dome is r = .74; the game fills a ring of dots around it and writes on the LED window."""
    a = Art("button", bg="paving", outer=.055, inner=.030)
    Y = "sign_yellow"
    with a.part("pole"):
        a.add(rrect(-.20, -3.4, .40, 2.5, .05), "iron", shade=.09)
        a.mark(rrect(-.12, -3.4, .06, 2.5, .02), light("iron", 1.4), .8)
        a.add(rrect(-.29, -1.42, .58, .16, .05), "steel", shade=.05); a.add(rrect(-.29, -1.74, .58, .16, .05), "steel", shade=.05)
    with a.part("box"):
        a.add(rrect(-1.24, -1.26, 2.48, 3.06, .36), shadow(Y, .9), shade=.10)                              # side wall, so it reads as a solid box
        a.add(rrect(-1.24, -1.12, 2.48, 2.92, .36), Y, shade=.07, shine=True)
        a.add(rrect(-1.07, -.97, 2.14, 2.62, .25), light(Y, .45), shade=False, line=.018, ink=shadow(Y, 1.5))
        # LED window under a hood
        a.add(rrect(-.93, .98, 1.86, .58, .13), shadow(Y, 1.2), shade=False)
        a.add(rrect(-.87, 1.01, 1.74, .48, .09), "#241634", shade=False)
        a.mark(poly([(-.82, 1.47), (-.48, 1.47), (-.70, 1.04), (-.82, 1.04)], .02), "white", .07)
        a.add(poly([(-1.05, 1.46), (1.05, 1.46), (.95, 1.69), (-.95, 1.69)], .07), Y, shade=.05)
        # collar, wide enough to carry the ring of signal lamps
        a.add(ell(0, .02, .93, .88), "coal", shade=.08)
        a.add(ell(0, .04, .735, .69), "ink", shade=False, line=False)
        a.mark(ring(0, .03, .79, .035), light("coal", 1.6), .8)
        for x in (-.94, .94):
            for y in (-.80, .82):
                a.add(ell(x, y, .060), "steel", shade=.02, line=.02); a.line([(x - .035, y - .02), (x + .035, y + .02)], .018, taper=False)
        # plate: a snail, an arrow, a bit of hope
        a.add(rrect(-.50, -1.06, 1.0, .20, .06), "paper", shade=.02, line=.02)
        a.mark(poly([(.06, -.975), (.24, -.975), (.24, -1.015), (.37, -.960), (.24, -.905), (.24, -.945), (.06, -.945)], .004), "ink")
        a.mark(ell(-.20, -.945, .056) | stroke([(-.35, -1.012), (-.08, -1.012), (-.05, -.945)], .03) | stroke([(-.05, -.95), (-.02, -.895)], .013), "ink")
    for name, col in (("red", "#ff4a4f"), ("amber", "#ffac2a"), ("green", "#3fd873")):
        with a.part("wall_" + name, at=(0, .04), ink=.02): a.add(ell(0, -.045, .64, .585), shadow(col, 1.6), shade=.05)
        with a.part("dome_" + name, at=(0, .04), ink=.02):
            a.add(ell(0, .070, .64, .575), col, shade=.10)
            a.mark(ell(.0, .0, .47, .38), light(col, .9), .55)
            a.mark(pie(0, .07, .555, 106, 160) - ell(.05, .015, .47, .44), "white", .85)
            a.mark(ell(-.12, .53, .036), "white", .85)
            snail = ell(-.06, .06, .155) | stroke([(-.32, -.13), (.10, -.13), (.20, .04)], .09) | stroke([(.19, .03), (.26, .16)], .035) | stroke([(.19, .03), (.17, .17)], .035)
            a.mark(snail, shadow(col, 1.7), .55); a.mark(ring(-.06, .06, .075, .03), light(col, .9), .75)
    with a.part("dot", plain=True): a.add(ell(0, 0, .034), "white", shade=False, line=False)
    a.anchor("led", 0, 1.25); a.anchor("dome", 0, .04)
    a.save(preview=False)
    a.parts = [p for p in a.parts if p.name in ("pole", "box", "wall_amber", "dome_amber")]
    a._preview(-1.4, 1.4, -1.9, 1.95)


# ---- a vehicle ------------------------------------------------------------------------------------
def taxi():
    a = Art("taxi")
    Y = "taxi"
    with a.part("back"):
        a.add(poly([(-.62, .70), (.56, .70), (.34, 1.24), (-.48, 1.24)], .12), "#3a2a5c", shade=False)
        a.add(rrect(-.44, .70, .22, .34, .08), "coral", shade=.03)                                       # seat back
    with a.part("body"):
        with a.group():
            a.add(poly([(-.74, .70), (.64, .70), (.40, 1.32), (-.56, 1.32)], [.02, .02, .20, .20]), Y)
            a.add(rrect(-1.06, .22, 2.12, .60, (.16, .18, .26, .20)), Y)
        a.mark(rrect(-1.2, .20, 2.4, .13, .0), shadow(Y, 1.1))
        a.cut(poly([(-.08, .80), (.49, .80), (.33, 1.20), (-.08, 1.20)], [.05, .05, .10, .05]))            # the driver's window
        g = a.add(poly([(-.56, .80), (-.19, .80), (-.19, 1.20), (-.45, 1.20)], [.05, .05, .05, .10]), "glass", shade=False)
        a.mark(poly([(-.50, .80), (-.40, .80), (-.28, 1.20), (-.36, 1.20)], .01), "white", .75)
        for i in range(12):                                                                                   # checker belt
            for j in range(2): a.mark(rrect(-.66 + i * .105, .55 + j * .055, .105, .055, 0), "ink" if (i + j) % 2 else "white")
        a.line([(-.13, .80), (-.135, .56), (-.10, .36)], .022); a.line([(.52, .78), (.55, .58), (.50, .36)], .022)
        a.line([(-.04, .72), (.07, .72)], .036)
        a.add(ell(.965, .62, .095, .115), "cream", shade=.02); a.mark(ell(.945, .655, .035, .045), "white")  # headlamp
        a.add(rrect(-1.09, .56, .11, .17, .04), "red", shade=.02)                                            # tail lamp
        for x, s in ((.86, 1), (-1.14, -1)): a.add(rrect(x, .25, .28, .13, .06), "chrome", shade=.03)        # bumpers
        a.mark(pie(-.62, .25, .315, 0, 180) | pie(.62, .25, .315, 0, 180), "ink")                            # wheel arches
        a.mark(blob([(-.42, 1.26), (-.10, 1.285), (.22, 1.27), (.22, 1.245), (-.10, 1.25), (-.40, 1.235)]), "white", .7)
    with a.part("glint", plain=True): a.add(poly([(-.04, .95), (.00, .83), (.04, .83), (-.04, 1.06)], .006) | poly([(.37, 1.08), (.41, 1.00), (.35, 1.17), (.30, 1.17)], .006), "white", shade=False, line=False)
    with a.part("sign", at=(-.08, 1.40), text=True):
        a.add(rrect(-.27, -.10, .54, .22, .06), "cream", shade=.03)
        a.mark(letters("TAXI", 0, -.055, .19, "Lilita"), "ink")
    with a.part("lid", at=(-.66, .80), spin="lid", ink=.032):
        a.add(rrect(-.39, -.04, .41, .085, .04), light(Y, .3), shade=.03); a.mark(rrect(-.33, .012, .22, .016, .008), "white", .8)
    with a.part("wheel", at=(-.62, .245), also=[(.62, .245)], spin="wheel"):
        a.add(ell(0, 0, .235), "coal", shade=.03); a.add(ell(0, 0, .125), "chrome", shade=.02)
        for i in range(5): a.mark(ell(.066 * math.cos(TAU * i / 5), .066 * math.sin(TAU * i / 5), .017), "slate")
        a.mark(ell(0, 0, .024), "slate"); a.mark(pie(0, 0, .205, 112, 150) - ell(0, 0, .165), "white", .35)
    a.anchor("driver", .20, .78, 1.0); a.anchor("cargo", -.84, .92); a.anchor("smoke", -1.14, .24)
    a.glow(1.0, .62, .55, "butter", 1.2); a.glow(1.1, .5, 2.2, "butter", .8, "beam"); a.glow(-1.06, .64, .32, "red", 1); a.glow(-.08, 1.40, .5, "butter", .8)
    a.save()


def frog():
    """A driver: head and shoulders, resting on the window sill at (0,0). Two moods: bored, and startled."""
    a = Art("frog", outer=.034, inner=.018, poses=True); G = "#8fdb4a"
    for mood in ("idle", "wow"):
        wow = mood == "wow"; y = .03 if wow else 0
        with a.part(mood):
            a.add(blob([(-.21, -.11), (-.20, .03), (-.10, .10), (.10, .10), (.20, .03), (.21, -.11)]), "amber", shade=.03)                 # raincoat
            a.add(poly([(-.12, .10), (.0, .015), (.12, .10), (.0, .14)], .02), light("amber", .8), shade=False)
            with a.group(): a.add(ell(-.125, .355 + y, .092), G); a.add(ell(.125, .355 + y, .092), G); a.add(ell(0, .215 + y, .222, .15), G)
            a.mark(ell(0, .135 + y, .17, .075), "#f4f7c0")                                                                                  # pale chin
            for x, q, r in ((-.17, .26, .022), (-.14, .22, .013), (.175, .25, .018)): a.mark(ell(x, q + y, r), shadow(G, 1.2), .8)
            for s in (-1, 1):
                X, Y = s * .125, .362 + y
                if wow:
                    a.add(ell(X, Y + .01, .080), "white", shade=False, line=.016); a.mark(ell(X + .01, Y + .01, .036), "coral"); a.mark(ell(X + .012, Y + .01, .017), "ink")
                else:
                    a.add(ell(X, Y, .066), "#ff7a3d", shade=False, line=.016); a.mark(rrect(X - .030, Y - .030, .068, .026, .012), "ink")
                    a.mark(ell(X - .02, Y + .0, .014), "white"); a.mark(pie(X, Y + .012, .072, 8, 172), shadow(G, .6)); a.line([(X - .068, Y + .016), (X + .068, Y + .016)], .018, taper=False)
            if wow: a.add(ell(.02, .135 + y, .050, .058), "#7a2450", shade=False, line=.016); a.mark(ell(.02, .105 + y, .032, .022), "coral")
            else: a.line([(-.135, .178), (-.05, .148), (.07, .150), (.155, .186)], .020)
    a.save()


# ---- loot -----------------------------------------------------------------------------------------
def traffic_cone():
    a = Art("traffic_cone", sticker=True); O = "orange"
    a.add(poly([(-.34, .0), (.34, .0), (.30, .13), (-.30, .13)], .04), shadow(O, .7), shade=.03)
    body = a.add(poly([(-.235, .10), (.235, .10), (.065, .70), (-.065, .70)], [.02, .02, .05, .05]), O, shade=.07)
    a.mark(poly([(-.3, .25), (.3, .25), (.3, .38), (-.3, .38)], 0) & body, "white"); a.mark(poly([(-.3, .49), (.3, .49), (.3, .58), (-.3, .58)], 0) & body, "white")
    a.mark((body - move(body, -.05, .06)), shadow("white", 1.2), .55)
    a.mark(stroke([(-.135, .17), (-.045, .62)], .035, .02), "white", .65)
    a.save()


def baguette():
    a = Art("baguette", sticker=True); B = "#eda550"
    g = a.add(turn(blob([(-.46, .0), (-.40, .10), (-.15, .135), (.15, .135), (.36, .115), (.40, .06), (.36, .02), (.41, -.04), (.35, -.10), (.1, -.13), (-.2, -.125), (-.41, -.09)]), 32), B, shade=.06)
    a.mark(turn(blob([(.36, .115), (.40, .06), (.36, .02), (.41, -.04), (.35, -.10), (.30, -.02), (.31, .05)]), 32), "cream")
    for x in (-.28, -.10, .08): a.mark(turn(blob([(x - .05, -.07), (x + .02, .0), (x + .10, .10), (x + .13, .09), (x + .07, -.02), (x - .0, -.08)]), 32), "#ffd98f"); a.line([tuple(np.array(turn(Point(x - .05, -.07), 32).coords[0])), tuple(np.array(turn(Point(x + .10, .10), 32).coords[0]))], .02, "#a85f2a")
    a.save()


if __name__ == "__main__":
    draw(otto, rhoda, button, taxi, frog, traffic_cone, baguette, sheet="sheet_hero")
