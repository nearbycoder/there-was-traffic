"""Runway and Milky Way traffic: a plane, a jet, a blimp, a rocket, a flying saucer and a moon buggy. All of them late.

Every lid swings up, the way the game turns it: away from its hinge, like the boot of the taxi. The rocket's hinge is at the left
end of its hatch, all the others are at the right. Under each lid the body shows a dark hold (the saucer shows a cup)."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *

HOLD = "#3a2a5c"                                                     # the dark inside of things, the same as in the taxi


# ---- helpers --------------------------------------------------------------------------------------
def tilt(deg, about, to=(0, 0)):
    """Two functions that lean a drawing made level: one for shapes, one for lists of points."""
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg)); ax, ay = about
    P = lambda pts: [(ax + (x - ax) * c - (y - ay) * s + to[0], ay + (x - ax) * s + (y - ay) * c + to[1]) for x, y in pts]
    return (lambda g: move(turn(g, deg, about), *to)), P


def foil(x, y, l, h, deg=0):
    """A wing seen end-on: fat round nose at the right, thin tail at the left."""
    return turn(blob([(x + l * .50, y - h * .02), (x + l * .43, y + h * .40), (x + l * .20, y + h * .56), (x - l * .15, y + h * .42), (x - l * .44, y + h * .13), (x - l * .50, y),
                      (x - l * .42, y - h * .13), (x - l * .10, y - h * .34), (x + l * .22, y - h * .46), (x + l * .43, y - h * .38)]), deg, (x, y))


def arc(cx, cy, rx, ry, a0, a1, n=14): return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / (n - 1))), cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / (n - 1)))) for i in range(n)]


def on(a, base, g, color, alpha=1.):
    """A decal on one piece. It stops short of that piece's ink line instead of nibbling at it."""
    return a.mark(g & puff(base, -.007), color, alpha)


def low(g, d): return g - move(g, -d * .75, d)                        # the part of a shape that lies in the cel shadow


def window(a, g):
    """A hole to look out of. The ink laid under its edge hides any sliver of paint."""
    a.mark(puff(g, .014), "ink"); a.cut(g)


def skin(body, depth, win):
    """A panel cut out of a body along its edge, so that a hatch sits flush: `depth` thick, as long as `win` says."""
    g = puff(puff((body - puff(body, -depth)) & win, -.03), .03)
    return max(getattr(g, "geoms", [g]), key=lambda q: q.area)


def badge(a, x, y, r):
    """The snail shell that turns up on everything: Otto's, in miniature."""
    d = ell(x, y, r, r * .95); a.add(d, "shell", shade=r * .20, line=.020)
    def coil(a0, r0, n=48): return [(x + math.cos(math.radians(a0 - 800 * t)) * r * r0 * (1 / r0) ** t, y + math.sin(math.radians(a0 - 800 * t)) * r * .95 * r0 * (1 / r0) ** t) for t in (i / (n - 1) for i in range(n))]
    P = coil(-20, .075); on(a, d, stroke(P, [r * .04 + .30 * math.hypot(u - x, v - y) for u, v in P], smooth=False), "#ffbe85")
    Q = coil(150, .075); a.mark(stroke(Q, [r * .10 + .07 * math.hypot(u - x, v - y) for u, v in Q], smooth=False) & d, "ink")


def lens(a, x, y, rx, ry): a.add(ell(x, y, rx, ry), "cream", shade=min(rx, ry) * .25); a.mark(ell(x - rx * .24, y + ry * .34, rx * .34, ry * .32), "white")


def tyre(a, r):
    """The taxi's wheel in any size."""
    a.add(ell(0, 0, r), "coal", shade=.03); a.add(ell(0, 0, r * .52), "chrome", shade=.018)
    for i in range(5): a.mark(ell(r * .29 * math.cos(TAU * i / 5), r * .29 * math.sin(TAU * i / 5), r * .070), "slate")
    a.mark(ell(0, 0, r * .11), "slate"); a.mark(pie(0, 0, r * .88, 112, 150) - ell(0, 0, r * .70), "white", .35)


def patch(a, x, y, w, h, deg, color, n=3):
    """A cloth patch, sewn on in a hurry."""
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg)); P = lambda u, v: (x + u * c - v * s, y + u * s + v * c)
    a.add(turn(rrect(x - w / 2, y - h / 2, w, h, .03), deg, (x, y)), color, shade=.02, line=.016)
    for i in range(n):
        t = ((i + .5) / n - .5) * .86
        for q in (1, -1):
            a.line([P(t * w, q * h / 2 + .030), P(t * w + .008, q * h / 2 - .030)], .017, taper=False)
            a.line([P(q * w / 2 + .030, t * h), P(q * w / 2 - .030, t * h + .008)], .017, taper=False)


# ---- Runway ---------------------------------------------------------------------------------------
def prop_plane():
    """Tubby, proud, and wearing a moustache."""
    a = Art("prop_plane", bg="runway"); R = "red"
    T, P = tilt(11, (.30, 0), (.06, .80)); at = lambda x, y: P([(x, y)])[0]
    hub, h = at(.985, 0), at(-.385, .465)
    with a.part("back"):
        a.add(T(rrect(-.36, .02, .62, .30, .06)), HOLD, shade=False)
        a.add(T(rrect(-.40, .16, .18, .52, .085)), "brown", shade=.035)                                     # headrest
    with a.part("prop", at=hub, spin="prop"):                                                               # behind the body, so that the spinner covers the hub
        for s in (1, -1):
            b = turn(blob([(-.032, 0), (-.055, s * .16), (-.080, s * .38), (-.060, s * .57), (.005, s * .64), (.057, s * .56), (.070, s * .38), (.050, s * .16), (.032, 0)]), 6)
            a.add(b, "tan", shade=.035); on(a, b, turn(rrect(-.2, .44 if s > 0 else -.70, .4, .26, 0), 6), "butter"); on(a, b, turn(rrect(-.2, .385 if s > 0 else -.44, .4, .055, 0), 6), "brown")
    with a.part("body", hue=True):
        a.add(stroke([at(-.80, -.12), (-.80, .14)], .085, .07), "steel", shade=.02)                         # tail leg
        fin = T(blob([(-.46, .34), (-.62, .58), (-.80, .80), (-.98, .88), (-1.13, .78), (-1.17, .46), (-1.11, .12), (-.90, -.02)]))
        a.add(fin, R, shade=.07); on(a, fin, T(poly([(-1.4, .58), (-.4, .58), (-.4, .71), (-1.4, .71)], 0)), "cream"); a.line(P([(-.915, .85), (-.945, .55), (-.89, .24)]), .020)
        F = T(blob([(.68, .42), (.48, .455), (.33, .42), (.245, .29), (.02, .225), (-.17, .27), (-.26, .43), (-.37, .50), (-.54, .41), (-.80, .21), (-1.0, .08), (-1.06, -.03), (-1.0, -.13),
                    (-.74, -.25), (-.36, -.38), (.06, -.45), (.46, -.43), (.68, -.38)]))
        a.add(F, R, shade=.11)
        flap = skin(F, .125, T(poly([(-.82, .0), (-.74, .6), (-.36, .7), (-.385, .1)], 0))); a.mark(puff(flap, -.022), HOLD)
        a.add(T(foil(-.92, .045, .44, .12)), "cream", shade=.025)                                           # tailplane
        a.add(T(poly([(.50, -.46), (.82, -.40), (.82, .40), (.50, .48)], [.10, .18, .18, .10])), "cream", shade=.06)   # cowling
        a.line(P([(.585, .40), (.60, .12)]), .020, shadow("cream", 1.6))
        a.add(T(blob([(.80, .18), (.96, .155), (1.09, .05), (1.10, -.04), (.96, -.155), (.80, -.18)])), R, shade=.045); a.mark(T(ell(.93, .07, .050, .030)), "white", .9)   # spinner
        a.mark(T(stroke([(.81, -.085), (.725, -.17), (.61, -.155), (.54, -.05), (.585, .03), (.645, -.015)], [.05, .11, .115, .075, .05, .03])), "ink")                  # moustache
        c = at(-.50, -.045); a.add(ell(*c, .170), "cream", shade=.025); badge(a, c[0], c[1], .115)
        on(a, F, T(move(foil(.12, -.15, .78, .25), -.02, -.075)), "ink", .20)                                # wing, end-on, and its shadow
        a.add(T(foil(.12, -.15, .78, .25)), "cream", shade=.045); a.line(P([(-.10, -.145), (.12, -.11), (.36, -.095)]), .018, shadow("cream", 1.6))
        a.add(T(stroke([(.47, .075), (.33, .10)], .085)), "chrome", shade=.02, line=.02); a.mark(T(ell(.315, .103, .020, .030, 8)), "ink")          # exhaust
        a.add(T(poly([(.31, .42), (.58, .45), (.42, .76), (.335, .76)], [.02, .02, .05, .05])), "glass", shade=False)  # windscreen
        a.add(blob([(.625, .36), (.665, .435), (.800, .480), (.830, .350), (.800, .225), (.680, .280)]), "steel", shade=.03); lens(a, .822, .350, .052, .125)           # landing lamp
    with a.part("glint", plain=True):
        a.add(T(poly([(.375, .48), (.425, .485), (.395, .70), (.365, .70)], .004)), "white", shade=False, line=False)
        a.add(T(blob([(-1.115, .42), (-1.105, .56), (-1.085, .56), (-1.09, .42)]) | blob([(-1.075, .745), (-1.030, .805), (-.975, .830), (-1.010, .790), (-1.050, .735)])), "white", shade=False, line=False)
        a.add(ell(*at(.43, -.145), .038), "green", shade=False, line=.018); a.mark(ell(*at(.42, -.130), .012), "white")      # starboard light
    with a.part("lid", at=h, spin="lid", ink=.030, hue=True):
        o = lambda g: move(g, -h[0], -h[1])
        a.add(o(flap), light(R, .55), shade=.03); a.add(o(T(turn(rrect(-.645, .262, .13, .05, .022), 36, (-.58, .29)))), "chrome", shade=False, line=.018)
    with a.part("wheel", at=(.42, .225), spin="wheel"): tyre(a, .215)
    with a.part("tailwheel", at=(-.82, .115), spin="wheel", ink=.036):
        a.add(ell(0, 0, .105), "coal", shade=.02); a.add(ell(0, 0, .050), "chrome", shade=False, line=.014); a.mark(rrect(-.032, -.008, .064, .016, .006), "slate")
    a.anchor("driver", -.01, 1.02, .95); a.anchor("cargo", -.62, 1.02); a.anchor("smoke", *at(.28, .11))
    a.glow(.85, .35, .5, "butter", 1.3); a.glow(.90, .35, 2.2, "butter", .8, "beam"); a.glow(*at(-1.06, .0), .3, "red", 1); a.glow(*at(.43, -.145), .26, "lime", 1); a.glow(.14, 1.18, .45, "amber", .8)
    a.glow(*at(-.88, .52), .60, "amber", .7); a.glow(*c, .42, "butter", .7)                                   # light on the tail and on the roundel
    a.save()


def jet():
    """Late Air. The clock on the tail is right twice a day, which beats the timetable."""
    a = Art("jet", bg="runway"); B, W = "blue", "#f6f6ff"
    door = rrect(-.905, .70, .32, .33, .08); h = (-.60, 1.015); wins = [(-.42 + i * .165, .655) for i in range(5)]; c = (-.965, 1.40)
    F = blob([(1.18, .64), (1.145, .84), (1.05, 1.08), (.86, 1.285), (.55, 1.365), (.22, 1.275), (-.22, 1.165), (-.72, 1.11), (-1.04, 1.11), (-1.17, 1.03), (-1.10, .87),
              (-.88, .64), (-.58, .44), (-.20, .325), (.28, .285), (.72, .305), (1.04, .42)])
    belly = blob([(1.4, .60), (1.0, .575), (.6, .53), (.1, .51), (-.35, .56), (-.75, .70), (-1.02, .90), (-1.4, 1.2), (-1.5, .2), (.0, .1), (1.4, .2)])
    def clock():
        a.mark(pie(c[0], c[1], .128, 30, 90), "red")
        for k in range(4): a.mark(turn(rrect(c[0] - .012, c[1] + .115, .024, .035, .005), k * 90, c), "slate")
        a.mark(stroke([c, (c[0] + .098, c[1] + .056)], .030) | stroke([c, (c[0] - .004, c[1] + .075)], .040) | ell(*c, .028), "ink")
    with a.part("back"):
        a.add(puff(F, -.085) & rrect(.40, .66, .75, .7, 0), HOLD, shade=False); a.add(rrect(.42, .68, .15, .44, .07), "coral", shade=.03)
    with a.part("body", hue=True):
        a.add(ell(.06, 1.250, .058, .068), "red", shade=.015)                                               # beacon
        for x, y in ((-.52, .46), (.80, .42)): a.add(stroke([(x, y), (x, .17)], .085), "steel", shade=.02)  # legs
        fin = poly([(-.30, 1.04), (-.86, 1.685), (-1.215, 1.690), (-1.09, .94)], [.02, .15, .10, .05])
        a.add(fin, B, shade=.085); on(a, fin, poly([(-.42, 1.10), (-.95, 1.72), (-.60, 1.72), (-.24, 1.10)], 0), light(B, 1.1))
        a.add(F, W, shade=.10); on(a, F, belly, B); on(a, F, low(F, .10) & belly, shadow(B))
        window(a, poly([(.465, .77), (1.06, .77), (.965, 1.10), (.80, 1.245), (.465, 1.26)], [.05, .05, .08, .09, .07]))
        a.mark(blob([(.20, 1.225), (.36, 1.290), (.43, 1.295), (.36, 1.255), (.22, 1.195)]), "white")
        for i, (x, y) in enumerate(wins):
            w = rrect(x, y, .100, .130, .045); a.add(w, "glass_dark", shade=False, line=.018)
            if i == 1: on(a, w, rrect(x, y + .05, .100, .09, 0), "cream")                                   # somebody is asleep
        a.mark(door, HOLD)
        a.add(foil(-1.050, 1.01, .33, .10, 4), W, shade=.02)                                                 # tailplane
        lens(a, 1.085, .50, .060, .085); a.add(ell(*c, .175), "cream", shade=.025); clock()
        a.add(poly([(-.22, .28), (-.06, .22), (-.06, .46), (-.22, .42)], .03), "iron", shade=.02)           # one engine ...
        E = blob([(-.12, .345), (-.09, .455), (.06, .520), (.24, .540), (.34, .52), (.34, .155), (.24, .135), (.06, .155), (-.09, .23)]); stripe = rrect(.035, .0, .11, .6, 0)
        a.add(E, W, shade=.055); on(a, E, stripe, "orange"); on(a, E, low(E, .055) & stripe, shadow("orange"))
        a.add(ell(.335, .330, .085, .200), "chrome", shade=.02); a.add(ell(.352, .330, .055, .150), HOLD, shade=False, line=.018); a.mark(ell(.345, .33, .026, .055), "cream")
        a.add(foil(.05, .535, .80, .150, 3), W, shade=.03)                                                  # ... and a tiny wing
    with a.part("glint", plain=True): a.add(poly([(.505, .92), (.54, .80), (.575, .80), (.505, 1.02)], .006) | poly([(.990, .985), (1.025, .87), (1.002, .87), (.962, 1.00)], .006), "white", shade=False, line=False)
    with a.part("lid", at=h, spin="lid", ink=.018, hue=True):
        o = lambda g: move(g, -h[0], -h[1]); d = o(door)
        a.add(d, W, shade=.028); on(a, d, o(belly), B); on(a, d, o(low(door, .028) & belly), shadow(B)); a.add(rrect(-.215, -.135, .11, .045, .02), "chrome", shade=False, line=.018)
    with a.part("wheel", at=(-.52, .175), also=[(.80, .175)], spin="wheel"): tyre(a, .165)
    with a.part("sign", at=(-.065, .95), text=True, plain=True, hue=True): a.add(letters("LATE AIR", 0, -.085, .235, "Lilita"), "#2a52b8", shade=False, line=False)
    with a.part("lit", lit=True, plain=True):                                                               # cabin lights and clock after dark
        for i, (x, y) in enumerate(wins): a.add(rrect(x + .008, y + .008, .084, .114 if i != 1 else .04, .034), "#ffdf8e", shade=False, line=False)
        a.add(ell(*c, .158), "#fff3cf", shade=False, line=False); clock()
    a.anchor("driver", .735, .75, .90); a.anchor("cargo", -.76, .90); a.anchor("smoke", -.24, .35)
    a.glow(1.10, .50, .55, "butter", 1.2); a.glow(1.15, .48, 2.2, "butter", .8, "beam"); a.glow(.06, 1.28, .30, "red", 1.1); a.glow(*c, .45, "butter", .7)
    a.glow(-.04, .72, .62, "amber", .7); a.glow(.80, 1.0, .5, "butter", .6)
    a.save()


def blimp():
    """A slow airship that announces the obvious. It was tied to a bollard. It still is."""
    a = Art("blimp", bg="runway"); Y, C = "sign_yellow", "coral"
    H = blob([(1.17, 1.27), (1.11, 1.49), (.88, 1.655), (.48, 1.735), (-.02, 1.725), (-.48, 1.61), (-.86, 1.42), (-1.08, 1.245), (-1.09, 1.16), (-.88, 1.02), (-.50, .88), (-.05, .795), (.42, .775), (.86, .85), (1.11, 1.03)])
    with a.part("back"):
        a.add(rrect(-.04, .36, .59, .46, .05), HOLD, shade=False); a.add(rrect(-.01, .36, .13, .38, .06), "teal", shade=.03)
    with a.part("rope", at=(.985, 1.02), spin="bob", ink=.036):                                             # hangs behind the hull
        B = turn(rrect(-.095, -.885, .19, .44, (.02, .02, .095, .095)), 8, (0, -.45)); Q = lambda y, h: turn(rrect(-.2, y, .4, h, 0), 8, (0, -.45))
        a.add(stroke([(0, .04), (.035, -.14), (-.01, -.30), (.0, -.47)], .048), "tan", shade=.012)
        a.add(poly([(-.10, -.80), (.02, -.83), (.16, -.79), (.215, -.87), (.14, -.955), (-.02, -.97), (-.13, -.90)], .03), "stone", shade=.03)
        a.add(B, "red", shade=.035)
        for v in (-.70, -.85): on(a, B, Q(v, .080), "white"); on(a, B, low(B, .035) & Q(v, .080), shadow("white"))
        a.add(turn(rrect(-.125, -.590, .25, .055, .025), 8, (0, -.45)), "tan", shade=.012, line=.018); a.mark(turn(ell(-.04, -.50, .016, .028, -20), 8, (0, -.45)), "white", .9)
    with a.part("prop", at=(-.63, .52), spin="prop", ink=.036):
        for s in (1, -1):
            b = blob([(-.022, 0), (-.050, s * .12), (-.040, s * .220), (.0, s * .245), (.040, s * .220), (.050, s * .12), (.022, 0)]); a.add(b, "tan", shade=.02); on(a, b, rrect(-.1, .16 if s > 0 else -.3, .2, .14, 0), "butter")
    with a.part("body"):
        a.add(ell(-1.00, 1.675, .056, .066), "red", shade=.015)                                             # beacon
        a.add(poly([(-.50, 1.48), (-.86, 1.645), (-1.18, 1.640), (-1.08, 1.30)], [.02, .11, .11, .02]), C, shade=.06)   # tail fins
        a.add(poly([(-.50, .98), (-.85, .74), (-1.17, .74), (-1.08, 1.14)], [.02, .11, .11, .02]), C, shade=.06)
        a.add(poly([(-.66, .46), (-.46, .42), (-.46, .62), (-.66, .58)], .04), "steel", shade=.02)          # propeller shaft
        a.add(blob([(-.49, .86), (-.50, .60), (-.47, .38), (-.36, .275), (.0, .255), (.40, .265), (.585, .37), (.63, .60), (.62, .86)]), C, shade=.06)
        a.mark(rrect(-.36, .34, .30, .33, .06), HOLD)
        window(a, poly([(.02, .385), (.505, .385), (.525, .75), (.02, .75)], [.05, .07, .05, .05]))
        a.add(H, Y, shade=.10)
        for s in (1, -1): a.line([(-1.02, 1.205 + s * .02), (-.50, 1.235 + s * .205), (.10, 1.255 + s * .265), (.72, 1.255 + s * .19), (1.14, 1.25 + s * .02)], .018, shadow(Y, 1.5))
        a.mark(blob([(-.52, 1.535), (-.24, 1.635), (.10, 1.685), (.24, 1.675), (.08, 1.650), (-.22, 1.595), (-.48, 1.505)]), "white", .75)
        a.add(blob([(1.145, 1.40), (1.05, 1.36), (1.02, 1.26), (1.05, 1.15), (1.135, 1.10), (1.18, 1.26)]), C, shade=.02, line=.020)                # nose cap
        patch(a, .58, 1.560, .25, .20, -9, "mint"); patch(a, .70, .960, .20, .16, 14, "rose"); patch(a, -.37, .985, .165, .15, -20, "sky", 2)
        a.add(foil(-.975, 1.205, .42, .125), C, shade=.025); lens(a, .635, .45, .05, .075)
    with a.part("glint", plain=True): a.add(poly([(.05, .56), (.085, .42), (.115, .42), (.05, .66)], .006), "white", shade=False, line=False)
    with a.part("lid", at=(-.06, .665), spin="lid", ink=.022):
        a.add(rrect(-.30, -.325, .30, .33, .06), light(C, .45), shade=.03); a.add(rrect(-.205, -.145, .11, .045, .02), "chrome", shade=False, line=.018)
    with a.part("sign", at=(.10, 1.25), text=True, plain=True): a.add(letters("JAM AHEAD", 0, -.11, .31, "Lilita"), "ink", shade=False, line=False)
    with a.part("signlit", at=(.10, 1.25), text=True, plain=True, lit=True): a.add(letters("JAM AHEAD", 0, -.11, .31, "Lilita"), "#fff0b0", shade=False, line=False)
    a.anchor("driver", .27, .372, .81); a.anchor("cargo", -.22, .56); a.anchor("smoke", -.70, .52)
    a.glow(.66, .45, .5, "butter", 1.2); a.glow(.72, .44, 2.1, "butter", .8, "beam"); a.glow(-1.00, 1.70, .28, "red", 1.1); a.glow(.25, .56, .45, "butter", .7)
    for x in (-.35, .10, .55): a.glow(x, 1.25, .62, "amber", .75)
    a.save()


# ---- Milky Way ------------------------------------------------------------------------------------
def rocket():
    """Somebody bought a moon. It rides on the roof and wears a seat belt."""
    a = Art("rocket", bg="space"); R, W, M = "red", "cream", "butter"
    H = blob([(1.14, .74), (1.025, .90), (.78, 1.065), (.42, 1.175), (.02, 1.19), (-.38, 1.12), (-.68, .99), (-.76, .76), (-.68, .54), (-.38, .40), (.02, .335), (.42, .345), (.78, .45), (1.03, .59)])
    rib = lambda x: [(x + .085 * (1 - ((y - .76) / .43) ** 2), y) for y in np.linspace(1.32, .20, 15)]       # a seam round the hull, bulging towards the nose
    ahead = lambda x: Polygon(rib(x) + [(1.5, .20), (1.5, 1.32)])
    m = (-.02, 1.415); disc = ell(0, 0, .25); craters = ((-.130, -.045, .062), (.095, .095, .052), (-.020, .185, .026), (-.150, .095, .024), (.195, .000, .024), (-.045, -.165, .030))
    def moon(c, pit, lip):
        a.add(disc, c, shade=.05 if lip else False, line=None if lip else False)
        for x, y, r in craters:
            on(a, disc, ell(x, y, r), pit)
            if lip: on(a, disc, ell(x + r * .16, y - r * .2, r * .78, r * .74), lip)
        on(a, disc, stroke([(-.30, .19), (-.06, .055), (.09, -.08), (.21, -.26)], .062), "coal"); on(a, disc, stroke([(-.30, .206), (-.052, .070), (.102, -.068), (.225, -.25)], .012), "stone")
        B = lambda g: move(turn(g, -48, (0, 0)), .125, -.112); a.add(B(rrect(-.055, -.052, .11, .104, .02)), "chrome", shade=False, line=.018); a.mark(B(rrect(-.022, -.030, .05, .060, .012)), "red")
    with a.part("back"):
        a.add(ell(.40, .78, .27, .28), HOLD, shade=False)
    with a.part("flame", at=(-.90, .76), spin="bob", ink=.036):
        a.add(blob([(.06, .13), (-.07, .165), (-.18, .13), (-.27, .165), (-.235, .07), (-.36, .01), (-.24, -.05), (-.28, -.15), (-.17, -.12), (-.07, -.165), (.06, -.13)]), "orange", shade=False)
        a.mark(blob([(.06, .09), (-.09, .105), (-.17, .07), (-.255, .01), (-.17, -.06), (-.09, -.10), (.06, -.09)]), "taxi"); a.mark(blob([(.06, .05), (-.065, .055), (-.145, .0), (-.065, -.055), (.06, -.05)]), "white")
    with a.part("moon", at=m): moon(M, shadow(M, .9), shadow(M, .55))                                       # behind the hull, so that it sits snugly
    with a.part("moonlit", at=m, lit=True, plain=True): moon("#fff0ae", "#f2cf84", None)
    with a.part("body", hue=True):
        a.add(poly([(-.64, .60), (-.86, .57), (-.86, .95), (-.64, .92)], .02), "steel", shade=.035); a.add(rrect(-.915, .535, .075, .45, .035), "chrome", shade=.025)          # nozzle
        a.add(poly([(-.30, 1.06), (-.72, 1.45), (-1.03, 1.47), (-.83, 1.10), (-.74, .90)], [.02, .10, .09, .10, .02]), R, shade=.06)
        a.add(poly([(-.30, .46), (-.72, .23), (-1.03, .215), (-.84, .46), (-.74, .62)], [.02, .08, .08, .10, .02]), R, shade=.06)
        a.add(H, W, shade=.11)
        for g in (ahead(.78) - ahead(.97), ahead(-.545) - ahead(-.40)): on(a, H, g, R); on(a, H, low(H, .11) & g, shadow(R))
        on(a, H, ahead(.97), "cream"); a.mark(ell(1.105, .790, .018, .030, 25), "white")
        for x in (.78, .97): a.mark(stroke(rib(x), .024, smooth=False) & puff(H, .01), "ink")
        flap = skin(H, .165, poly([(-.115, .2), (-.135, .9), (.180, .9), (.165, .2)], 0)); a.mark(puff(flap, -.01), HOLD)
        a.mark(blob([(-.24, 1.075), (.0, 1.125), (.22, 1.125), (.22, 1.095), (.0, 1.085), (-.23, 1.03)]), "white", .95); a.mark(ell(.28, 1.105, .018), "white", .95)
        a.add(ell(.40, .77, .315, .325), "chrome", shade=.035); window(a, ell(.40, .77, .245, .255))
        for i in range(8): a.mark(ell(.40 + .286 * math.cos(TAU * (i + .5) / 8), .77 + .296 * math.sin(TAU * (i + .5) / 8), .016), "slate")
        a.add(foil(-.60, .74, .58, .13), R, shade=.03)
    with a.part("glint", plain=True): a.add(pie(.40, .77, .228, 156, 206) - ell(.425, .775, .205, .215), "white", shade=False, line=False)
    h = (-.120, .365)
    with a.part("lid", at=h, spin="lid", ink=.022, hue=True):                                               # hinge at the left: open, it stands on the clear part of the hull
        a.add(move(flap, -h[0], -h[1]), R, shade=.028); a.add(rrect(.090, .045, .11, .04, .02), "chrome", shade=False, line=.016)
    a.anchor("driver", .40, .55, .88); a.anchor("cargo", .02, .36); a.anchor("smoke", -1.02, .76)
    a.glow(-1.02, .76, .75, "orange", 1.4); a.glow(-.95, .76, .35, "butter", 1.2); a.glow(1.12, .74, .45, "butter", 1.1); a.glow(1.16, .73, 2.1, "butter", .8, "beam"); a.glow(.40, .80, .45, "butter", .7); a.glow(*m, .62, "butter", .8)
    a.save()


def ufo():
    """A flying saucer, complete with the cup and the spoon."""
    a = Art("ufo", bg="space"); U, K = "mint", "coral"
    LAMPS = [(-.955, .540, "red"), (-.66, .485, "amber"), (-.34, .453, "lime"), (.0, .443, "sky"), (.34, .453, "pink"), (.66, .485, "amber"), (.955, .540, "red")]
    with a.part("back"):
        a.add(ell(0, .97, .34, .06), shadow(K, 1.3), shade=False)
    with a.part("body", hue=True):
        a.add(blob([(-.52, .44), (-.38, .29), (.0, .245), (.38, .29), (.52, .44)]), "steel", shade=.04)         # the lamp underneath
        hull = blob([(-1.18, .58), (-1.08, .45), (-.72, .365), (.0, .325), (.72, .365), (1.08, .45), (1.18, .58), (1.06, .685), (.70, .765), (.0, .80), (-.70, .765), (-1.06, .685)])
        a.add(hull, U, shade=.08)
        a.add(hull & blob([(-1.3, .62), (-1.2, .2), (.0, .1), (1.2, .2), (1.3, .62), (.75, .588), (.0, .565), (-.75, .588)]), "cream", shade=.035)
        a.mark(blob([(-1.00, .650), (-.78, .70), (-.55, .735), (-.55, .710), (-.78, .670), (-.98, .625)]), "white", .85)
        cup = poly([(-.355, 1.00), (.355, 1.00), (.235, .700), (-.235, .700)], [.02, .02, .11, .11]); a.add(ring(-.365, .865, .078, .052), K, shade=.015); a.add(cup, K, shade=.05)
        on(a, cup, poly([(-.5, .872), (.5, .872), (.5, .922), (-.5, .922)], 0), "cream"); a.mark(blob([(-.29, .975), (-.24, .975), (-.185, .78), (-.215, .765)]), "white", .55)
    with a.part("lamps", plain=True):
        for x, y, c in LAMPS: a.add(ell(x, y, .072, .064), c, shade=.014, line=.020); a.mark(ell(x - .018, y + .020, .022, .018), "white", .9)
    with a.part("spoon", at=(-.74, .84), ink=.030):
        a.add(turn(ell(.10, 0, .135, .066) | stroke([(.0, 0), (-.24, .014), (-.48, .0)], [.040, .050, .085]), -25, (0, 0)), "chrome", shade=.020)
        a.mark(turn(ell(.105, .010, .090, .032), -25, (0, 0)), shadow("chrome", 1.1))
    D = blob([(-.54, .02), (-.565, .30), (-.46, .64), (-.23, .845), (.0, .89), (.23, .845), (.46, .64), (.565, .30), (.54, .02), (.0, .0)]); h = (.54, .75)
    with a.part("lid", at=h, spin="lid", ink=.032):
        o = lambda g: move(g, -h[0], 0)
        G = o(D); I = puff(G, -.048)
        a.add(G, "ink", shade=False, line=False); a.cut(I); a.mark(G - puff(G, -.032), "#eafcff"); a.mark(I, "glass", .10); a.mark(I - move(I, -.06, .07), "glass", .16)
        a.mark(o(blob([(-.435, .30), (-.39, .53), (-.25, .715), (-.205, .685), (-.315, .51), (-.365, .30)])), "white", .75); a.mark(o(ell(-.145, .755, .030, .022, 20)), "white", .75)
        a.add(o(rrect(-.60, -.045, 1.20, .080, .03)), "gold", shade=.022)
    with a.part("lit", lit=True, plain=True):
        for x, y, c in LAMPS: a.add(ell(x, y, .062, .054), c, shade=False, line=False); a.mark(ell(x - .016, y + .018, .022, .018), "white", .9)
        a.mark(blob([(-.36, .30), (-.30, .275), (.0, .245), (.30, .275), (.36, .30), (.0, .315)]), "#eafff6", .95, clip=False)
    a.anchor("driver", 0, .985, .93); a.anchor("cargo", 0, 1.05); a.anchor("smoke", 0, .22)
    for x, y, c in LAMPS: a.glow(x, y, .24, c, .85)
    a.glow(0, .14, .80, "mint", .9); a.glow(0, .26, .40, "white", .7); a.glow(0, 1.22, .55, "butter", .6); a.glow(0, .86, .45, "amber", .8)
    a.save()


def moon_buggy():
    """Out for a picnic: deckchair, cool box, flag. Bring your own air."""
    a = Art("moon_buggy", bg="space"); O = "orange"
    with a.part("back"):
        a.add(stroke([(-.435, .70), (-.470, 1.655)], .058), "chrome", shade=.014)                             # flagpole and flag
        a.add(blob([(-.515, 1.63), (-.65, 1.66), (-.83, 1.62), (-1.03, 1.655), (-1.005, 1.485), (-1.03, 1.305), (-.83, 1.285), (-.65, 1.325), (-.515, 1.305), (-.510, 1.46)]), "cream", shade=.03)
        badge(a, -.770, 1.472, .120)
        C = lambda g: turn(g, 13, (-.22, .60))                                                              # deckchair
        a.add(C(rrect(-.345, .60, .225, .63, .02)), "cream", shade=False)
        for x in (-.318, -.232): a.mark(C(rrect(x, .60, .052, .63, 0)), "rose")
        for x in (-.375, -.125): a.add(C(rrect(x, .60, .048, .78, .022)), "tan", shade=.012, line=.020)
        a.add(C(rrect(-.405, 1.225, .335, .060, .026)), "tan", shade=.015, line=.020)
    with a.part("body", hue=True):
        a.add(stroke([(.43, .80), (.475, 1.02)], .046), "chrome", shade=False); a.add(ell(.478, 1.045, .054), "red", shade=.015)   # the steering stick
        a.add(stroke([(.74, .78), (.74, 1.05)], .064), "steel", shade=.015)                                 # dish mast
        tub = blob([(-.36, .52), (-.375, .84), (-.25, .885), (.10, .875), (.38, .885), (.62, .895), (.84, .82), (1.0, .70), (1.03, .58), (.90, .50), (.3, .475)])
        a.add(tub, O, shade=.065)
        a.mark(blob([(-.30, .835), (.06, .842), (.36, .850), (.58, .858), (.58, .835), (.36, .825), (.06, .815), (-.30, .805)]), light(O, 1.6), .9)
        a.add(rrect(-1.0, .60, .55, .39, (.05, .05, .02, .02)), "sky", shade=.045); a.mark(rrect(-1.0, .93, .55, .07, 0), HOLD)        # cool box
        a.add(stroke([(-.885, .87), (-.86, .775), (-.62, .775), (-.595, .87)], .040, smooth=False), "chrome", shade=False, line=.018)
        for x in (-.66, .66): a.mark(pie(x, .33, .40, 0, 180), "ink"); a.add(stroke(arc(x, .33, .405, .405, 22, 158), .10), O, shade=.022)
        a.line([(.20, .80), (.215, .64), (.19, .53)], .020); a.line([(-.14, .73), (-.02, .735)], .034)
        lens(a, 1.0, .655, .060, .085); a.add(rrect(-1.085, .56, .085, .13, .03), "red", shade=.015)
    with a.part("dish", at=(.74, 1.06), spin="bob"):
        Q = lambda g: turn(g, -42, (0, 0))
        a.add(Q(stroke([(0, .12), (0, .40)], .030)), "steel", shade=False, line=.016)
        a.add(Q(blob([(-.285, .235), (-.235, .10), (-.12, .0), (0, -.03), (.12, .0), (.235, .10), (.285, .235), (.0, .25)])), "white", shade=.035)
        a.add(Q(ell(0, .235, .285, .062)), shadow("white", .9), shade=False); a.add(Q(stroke([(0, .23), (0, .40)], .030)), "steel", shade=False, line=.016); a.add(Q(ell(0, .42, .045)), "red", shade=.012)
    with a.part("lid", at=(-.445, .995), spin="lid", ink=.030):
        a.add(rrect(-.59, -.030, .61, .125, (.02, .02, .06, .06)), "white", shade=.025)
    with a.part("wheel", at=(-.66, .33), also=[(.66, .33)], spin="wheel"):
        tread = ring(0, 0, .262, .096); a.add(ell(0, 0, .31), HOLD, shade=False); a.add(tread, "chrome", shade=.022)
        for i in range(8): a.mark(turn(rrect(-.016, .05, .032, .17, 0), i * 45, (0, 0)), "chrome")
        for i in range(20):                                                                                 # woven wire tread
            for k in (1, -1): a.mark(turn(stroke([(-.034 * k, .210), (.034 * k, .314)], .013), i * 18, (0, 0)) & puff(tread, -.016), shadow("chrome", 1.2))
        a.add(ell(0, 0, .080), O, shade=.015); a.mark(ell(-.02, .025, .022), "white", .9)
    a.anchor("driver", .05, .865, .95); a.anchor("cargo", -.72, 1.05); a.anchor("smoke", -1.06, .46)
    a.glow(1.03, .655, .5, "butter", 1.3); a.glow(1.08, .65, 2.2, "butter", .8, "beam"); a.glow(-1.06, .625, .28, "red", 1); a.glow(1.02, 1.37, .22, "red", 1); a.glow(.14, 1.10, .5, "amber", .7)
    a.save()


if __name__ == "__main__":
    draw(prop_plane, jet, blimp, rocket, ufo, moon_buggy, sheet="sheet_sky", cols=3)
