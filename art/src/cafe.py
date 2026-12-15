"""Café Lento: the whole point of crossing the road."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *


def _flowers(a, x, y, n, step, seed=0):
    for i in range(n): a.add(ell(x + i * step, y + .02 * math.sin(i * 2.1 + seed), .095, .085), "leaf" if (i + seed) % 2 else "green", shade=.02, line=.016)
    for i in range(n): c = ("rose", "butter", "coral", "lilac")[(i + seed) % 4]; a.mark(star(x + i * step, y + .05, 5, .048, .026, i * 20, .01), c, clip=False); a.mark(ell(x + i * step, y + .05, .013), "cream", clip=False)


def cafe():
    a = Art("cafe", bg="#a9dcf5")
    W, T, D = "#ffe0b0", "#e08f5f", "#8a4a5a"
    with a.part("main"):
        a.add(rrect(-.95, 2.95, .42, .80, .03), "#c9705a", shade=.06); a.add(rrect(-1.02, 3.68, .56, .13, .03), "#a9523f", shade=.03)      # chimney
        a.add(rrect(-2.2, 0, 4.4, 2.9, .04), W, shade=.12)
        for x, y in ((-2.02, 1.50), (-1.98, 1.62), (1.80, 1.58), (1.92, 1.46), (-.60, 2.45), (1.86, 2.60), (-2.06, 2.62)): a.mark(rrect(x, y, .20, .085, .02), shadow(W, .55), .7)   # a few bricks
        a.add(rrect(-2.2, 0, 4.4, .30, .03), T, shade=.05)
        for i in range(9): a.line([(-1.95 + i * .49, .03), (-1.95 + i * .49, .27)], .016, shadow(T, 1.2), taper=False)
        for x in (-1.98, .60):                                                                        # shop windows
            a.add(rrect(x, .40, 1.38, .98, .06), D, shade=.03); a.add(rrect(x + .08, .48, 1.22, .82, .03), "#8fd9ea", shade=False)
            a.mark(rrect(x + .08, .48, 1.22, .30, .0), "#6fb9cf", .6)
            a.mark(poly([(x + .18, .48), (x + .48, .48), (x + .86, 1.30), (x + .56, 1.30)], .01), "white", .55); a.mark(poly([(x + .58, .48), (x + .68, .48), (x + 1.06, 1.30), (x + .96, 1.30)], .01), "white", .55)
            a.add(rrect(x - .06, .33, 1.50, .12, .03), T, shade=.03)
        a.mark(stroke([(-1.55, .80), (-1.38, .80)], .05) | ell(-1.46, .74, .09, .07), "#5a3a5e", .65)        # cup on the sill
        a.mark(rrect(.98, .48, .30, .20, .04) | ell(1.13, .70, .13, .09), "#5a3a5e", .55)
        a.add(rrect(-.46, 0, .92, 1.42, (.02, .02, .10, .10)), D, shade=.04); a.add(rrect(-.35, .10, .70, 1.20, (.02, .02, .08, .08)), "#7ccfc4", shade=False)
        a.mark(poly([(-.28, .10), (-.02, .10), (.24, 1.30), (-.02, 1.30)], .01), "white", .5); a.add(ell(.25, .66, .045), "gold", shade=False, line=.016)
        a.add(rrect(-.17, .80, .34, .20, .04), "paper", shade=.015, line=.018); a.mark(letters("OPEN", 0, .86, .105, "Lilita"), "red")
        for x in (-1.72, -.36, 1.00):                                                                  # upstairs windows
            a.add(rrect(x, 2.12, .72, .64, (.02, .02, .30, .30)), D, shade=.03); a.add(rrect(x + .07, 2.17, .58, .52, (.02, .02, .25, .25)), "#8fd9ea", shade=False)
            a.mark(poly([(x + .14, 2.17), (x + .28, 2.17), (x + .46, 2.69), (x + .32, 2.69)], .01), "white", .55)
            a.line([(x + .36, 2.17), (x + .36, 2.69)], .032, D, taper=False); a.line([(x + .07, 2.38), (x + .65, 2.38)], .028, D, taper=False)
            a.add(rrect(x - .07, 2.02, .86, .15, .03), "#b9654d", shade=.03)
        a.add(poly([(-2.38, 2.84), (2.38, 2.84), (2.10, 3.30), (-2.10, 3.30)], .06), "#7c4fa0", shade=.08)
        for i in range(12): x = -1.98 + i * .36; a.line([(x - .02, 2.90), (x + .02, 3.06)], .020, shadow("#7c4fa0", 1.5)); a.line([(x + .17, 3.08), (x + .19, 3.24)], .020, shadow("#7c4fa0", 1.5))
        a.mark(rrect(-2.1, 3.235, 4.2, .03, .01), light("#7c4fa0", 1.6), .8)
    with a.part("boxes", ink=.03):
        for k, x in enumerate((-1.72, -.36, 1.00)): _flowers(a, x + .02, 2.17, 6, .136, k)
    with a.part("lit", lit=True, plain=True):                                                          # the same windows after dark
        for x in (-1.98, .60): a.add(rrect(x + .08, .48, 1.22, .82, .03), "#ffd27a", shade=False, line=False); a.mark(rrect(x + .08, .48, 1.22, .34, .0), "#ffb056", .7)
        a.mark(stroke([(-1.55, .80), (-1.38, .80)], .05) | ell(-1.46, .74, .09, .07), "#8a4a3a", .9); a.mark(rrect(.98, .48, .30, .20, .04) | ell(1.13, .70, .13, .09), "#8a4a3a", .8)
        a.add(rrect(-.35, .10, .70, 1.20, (.02, .02, .08, .08)), "#ffd98a", shade=False, line=False); a.mark(rrect(-.17, .80, .34, .20, .04), "#fff6dc"); a.mark(letters("OPEN", 0, .86, .105, "Lilita"), "red")
        for x in (-1.72, 1.00): a.add(rrect(x + .07, 2.17, .58, .52, (.02, .02, .25, .25)), "#ffc56b", shade=False, line=False); a.mark(rrect(x + .345, 2.17, .032, .52, 0) | rrect(x + .07, 2.366, .58, .028, 0), D)
    with a.part("awning"):
        n = 11; w = 4.72 / n; x0 = -2.36
        for i in range(n):
            g = poly([(x0 + i * w + .035 * (5 - i), 1.86), (x0 + (i + 1) * w + .035 * (4 - i), 1.86), (x0 + (i + 1) * w, 1.44), (x0 + i * w, 1.44)], 0) | ell(x0 + (i + .5) * w, 1.445, w / 2, .115)
            a.add(g, "coral" if i % 2 == 0 else "cream", shade=.05, line=.020)
        a.mark(poly([(-2.2, 1.86), (2.2, 1.86), (2.22, 1.79), (-2.22, 1.79)], 0), "ink", .16)
    with a.part("sign", at=(0, 1.90)):
        a.add(rrect(-1.10, -.20, 2.2, .48, .13), "#4c2f55", shade=.05); a.add(rrect(-1.03, -.14, 2.06, .36, .09), "#6a4173", shade=False, line=False)
        a.mark(letters("Café Lento", 0, -.065, .33, "Lilita"), "#ffe9b0")
        a.add(ell(-.90, .04, .10, .085), "cream", shade=.02, line=.016); a.mark(ring(-.90, .04, .045, .02), "shell")
    with a.part("signlit", at=(0, 1.90), lit=True, plain=True): a.add(letters("Café Lento", 0, -.065, .33, "Lilita"), "#fff3c4", shade=False, line=False)
    a.glow(-1.3, .85, 1.5, "amber", 1.0); a.glow(1.3, .85, 1.5, "amber", 1.0); a.glow(0, .6, 1.2, "butter", .8); a.glow(0, 1.95, 1.5, "butter", .9)
    a.anchor("door", 0, 0)
    a.save()


def cafe_table():
    """The table for two. Origin under its middle; chairs at either side. The chair on the right is hers."""
    a = Art("cafe_table", bg="pavement_far" if "pavement_far" in PAL else "#e6cdb4")
    for nm, s in (("chair_l", -1), ("chair_r", 1)):
        with a.part(nm, at=(s * .56, 0)):
            a.add(stroke([(s * .18, .0), (s * .15, .34), (s * .20, .80)], .05), "#c25a7a", shade=.01); a.add(stroke([(-s * .16, 0), (-s * .13, .32)], .05), "#c25a7a", shade=.01)
            a.add(rrect(-.20 if s > 0 else -.20, .32, .40, .08, .035), "rose", shade=.02); a.add(ell(s * .20, .72, .05, .17), "rose", shade=.02)
    with a.part("table"):
        a.add(stroke([(0, .02), (0, .44)], .055), "coal", shade=.01); a.add(ell(0, .03, .20, .045), "coal", shade=.015)
        a.add(ell(0, .48, .44, .115), "white", shade=.04); a.mark(ell(0, .48, .33, .075), "#ffd7d7", .6)
    with a.part("vase", at=(.02, .50), ink=.026):
        a.add(stroke([(0, .16), (.02, .36)], .022), "leaf", shade=False, line=False); a.add(poly([(-.055, 0), (.055, 0), (.04, .18), (-.04, .18)], .02), "sky", shade=.015); a.add(star(.025, .40, 5, .085, .05, 10, .02), "butter", shade=.01); a.mark(ell(.025, .40, .025), "orange")
    with a.part("candle", at=(-.18, .50), ink=.024): a.add(rrect(-.030, 0, .06, .13, .01), "cream", shade=.01); a.mark(ell(0, .16, .022, .036), "amber", clip=False)
    a.glow(-.18, .68, .45, "amber", 1)
    a.anchor("seat_l", -.62, .0); a.anchor("seat_r", .62, .0)
    a.save()


if __name__ == "__main__": draw(cafe, cafe_table)
