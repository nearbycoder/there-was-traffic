"""Everything small that flies, pops, splashes or gets stamped: effects, things on the road, comic words, paper things and the logo."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *
from inkkit import _spline, _fix

TONE = "#d9d0ef"            # the one shade tone for everything white: multiplied by a tint it becomes a darker version of that tint
DEEP = "#b7a8dc"


# ---- helpers --------------------------------------------------------------------------------------
def _at(r, deg, c=(0, 0)): return (c[0] + r * math.cos(math.radians(deg)), c[1] + r * math.sin(math.radians(deg)))
def _join(*g): return unary_union([q for q in g if q is not None and not q.is_empty])
def _goo(g, d): return g.buffer(d, 12).buffer(-2 * d, 12).buffer(d, 12)                       # melts inner corners and rounds the outer ones
def _cloud(L): return _join(*[ell(x, y, r) for x, y, r in L])
def _arc(cx, cy, r, a0, a1, w, w2=None, n=9): return stroke([_at(r, a0 + (a1 - a0) * i / (n - 1), (cx, cy)) for i in range(n)], w, w2)
def _curve(pts, n=10): return [tuple(q) for q in _spline(pts, False, n)]                            # open smooth curve as points
def _crescent(g, dx, dy): return g - move(g, dx, dy)                                          # what stays in shadow when the light moves this way
def _edge(a, g, w): a._p().ops.append(("edge", _fix(g), "ink", w))                              # the ink line of a shape, laid on last so that no tone covers it
def _flat(a, g, c="white", alpha=1.): a.mark(g, c, alpha, clip=False)
def _box(x0, y0, x1, y1): return Polygon([(x0, y0), (x1, y0), (x1, y1), (x0, y1)])


@contextmanager
def _plain(name, part="main", **kw):
    """A sprite without ink, usually white, for the game to tint."""
    a = Art(name, wobble=kw.pop("wobble", .6), **kw)
    with a.part(part, plain=True): yield a
    a.save()


# ---- smoke and dust -------------------------------------------------------------------------------
def _puff(name, lobes, curls, bits=()):
    """Cartoon smoke. lobes: (x, y, r). Each lobe keeps its own light, so the shade gets a scalloped edge."""
    a = Art(name, outer=.026, inner=.016, wobble=.7)
    u = _cloud(lobes).buffer(-.012).buffer(.012)
    a.add(u, "white", shade=False, line=False); a.mark(u - _cloud([(x - r * .20, y + r * .34, r * .98) for x, y, r in lobes]), TONE)
    for x, y, r, a0, a1 in curls: a.mark(_arc(x, y, r, a0, a1, [.008, .028, .028, .008]), DEEP)
    _edge(a, u, .016)
    for x, y, r in bits: g = a.add(ell(x, y, r), "white", shade=False, line=False); a.mark(_crescent(g, -r * .25, r * .40), TONE); _edge(a, g, .016)
    a.save()


def fx_puff_a():
    _puff("fx_puff_a", [(0, 0, .25), (-.25, -.06, .17), (-.17, .17, .18), (.08, .22, .19), (.26, .06, .18), (.17, -.16, .17), (-.08, -.17, .16)],
          [(-.07, .05, .12, 200, 20), (.15, .0, .09, 250, 60)])


def fx_puff_b():
    _puff("fx_puff_b", [(-.34, -.08, .13), (-.18, .02, .20), (.06, .08, .24), (.29, .02, .18), (.12, -.12, .17), (-.12, -.12, .13)],
          [(.06, .07, .13, 210, 10), (-.19, .02, .08, 200, 20)], bits=[(.41, .28, .055)])


def fx_puff_c():
    """Curling up and coming apart."""
    L = [(*_at(.215 + .012 * i, 40 + i * 47, (-.02, .0)), (.155, .170, .175, .160, .130, .098)[i]) for i in range(6)]
    _puff("fx_puff_c", L, [(-.175, .115, .085, 200, 40), (-.20, -.09, .075, 220, 80)], bits=[(.335, -.175, .060), (.405, .015, .036)])


def fx_dust():
    """Low and wide, kicked up by a wheel: one real roll, the rest already settling. No flat base, or it turns into a cloud on a shelf."""
    with _plain("fx_dust") as a:
        L = [(-.44, -.075, .062, .050), (-.29, -.045, .112, .088), (-.07, .005, .160, .132), (.17, -.015, .140, .112), (.36, -.055, .095, .072)]
        u = _join(*[ell(*q) for q in L]).buffer(-.010).buffer(.010)
        _flat(a, u); _flat(a, u - _join(*[ell(x - rx * .16, y + ry * .40, rx * 1.02, ry) for x, y, rx, ry in L]), TONE)
        _flat(a, _arc(-.085, .010, .080, 195, 35, [.006, .022, .006]), DEEP); _flat(a, _arc(.175, -.010, .062, 195, 45, [.006, .019, .006]), DEEP)
        for x, y, r in ((.105, .170, .030), (.275, .125, .020), (.505, -.065, .028), (-.330, .100, .022), (-.555, -.085, .020)): _flat(a, ell(x, y, r))


# ---- sparks, stars, rings --------------------------------------------------------------------------
def _twinkle(r, waist=.12, squash=.84, n=4, rot=0):
    """Star with hollow sides, like a glint on chrome."""
    tips = [np.array(_at(r * (1 if i % 2 == 0 else squash), 90 + rot + 360 * i / n)) for i in range(n)]; Q = []
    for i in range(n):
        s, e, m = tips[i], tips[(i + 1) % n], np.array(_at(r * waist, 90 + rot + 360 * (i + .5) / n))
        for t in np.linspace(0, 1, 14, endpoint=False): Q.append((1 - t) ** 2 * s + 2 * t * (1 - t) * m + t * t * e)
    return Polygon(Q).buffer(.011, 8)


def fx_spark():
    with _plain("fx_spark", wobble=0) as a: _flat(a, _twinkle(.31, .02))


def fx_star():
    a = Art("fx_star", outer=.044, wobble=.8)
    a.add(star(0, 0, 5, .315, .180, 9, .050), "taxi", shade=.055)
    a.mark(stroke([(-.150, .070), (-.080, .100), (-.045, .185)], [.014, .036, .014]), "white", .95); a.mark(ell(-.035, .225, .013), "white", .95)
    a.save()


def fx_ring():
    with _plain("fx_ring", wobble=0) as a:
        P = [_at(.92, t) for t in range(0, 360, 5)]
        _flat(a, stroke(P, [.066 + .020 * math.cos(math.radians(t + 50)) for t in range(0, 360, 5)], closed=True, smooth=False))


def _spiky(n, r1, r2, seed, sx=1., sy=1., jit=.22, rot=0, hollow=.10):
    """Comic impact: tips of uneven length, sides bent slightly inwards."""
    import random
    R = random.Random(seed); tips = []
    for i in range(n):
        t = 90 + rot + 360 * (i + R.uniform(-.16, .16)) / n; L = r1 * (1 - jit * (i % 2) - R.uniform(0, .10)); tips.append((t, L))
    Q = []
    for i in range(n):
        (t0, l0), (t1, l1) = tips[i], tips[(i + 1) % n]
        if i == n - 1: t1 += 360
        tm = (t0 + t1) / 2; v = np.array(_at(r2 * R.uniform(.92, 1.06), tm))
        for s, e in ((np.array(_at(l0, t0)), v), (v, np.array(_at(l1, t1)))):
            m = (s + e) / 2 * (1 - hollow)
            for t in np.linspace(0, 1, 7, endpoint=False): Q.append((1 - t) ** 2 * s + 2 * t * (1 - t) * m + t * t * e)
    return affinity.scale(Polygon(Q).buffer(0), sx, sy, origin=(0, 0))


def fx_burst():
    a = Art("fx_burst", outer=.046)
    a.add(_spiky(11, .90, .47, 4, 1.0, .84, hollow=.13), "taxi", shade=.085)
    a.mark(_spiky(11, .60, .33, 4, 1.0, .84, hollow=.13), "butter"); a.mark(_spiky(11, .49, .27, 4, 1.0, .84, hollow=.13), "white")
    a.save()


def fx_rays():
    with _plain("fx_rays", wobble=0) as a:
        for R, half, al in ((2.0, 7.6, .24), (1.50, 7.0, .32), (.98, 6.4, .50)):
            w = pie(0, 0, R, -half, half); k = R * math.tan(math.radians(half)) * .62
            w = w.buffer(-k, 12).buffer(k, 12) | pie(0, 0, R - k * 2, -half, half)
            _flat(a, _join(*[turn(w, i * 30 + 15) for i in range(12)]), "white", al)


def fx_lines():
    with _plain("fx_lines", wobble=.4) as a:
        for i in range(7):
            t = 180 - i * 30 + (0, 3, -2, 0, 3, -3, 0)[i]; r0 = .48; r1 = (.74, .90, .80, .98, .80, .90, .74)[i]
            _flat(a, stroke([_at(r0, t), _at(r1, t)], .034, .094))


def fx_streak():
    with _plain("fx_streak", wobble=.6) as a:
        _flat(a, stroke([(-.40, .0), (.1, .006), (.74, .0)], [.012, .058, .084, .024])); _flat(a, stroke([(-.74, .0), (-.54, .002)], .012, .030))


# ---- confetti, leaves, petals ---------------------------------------------------------------------
def fx_confetti_a():
    """A strip of paper that has caught some air."""
    with _plain("fx_confetti_a", wobble=0) as a:
        top = [(-.155, .035), (-.09, .105), (-.01, .085), (.07, .045), (.155, .085)]; low = [(x + .035, y - .125) for x, y in top]
        g = Polygon([*_curve(top), *reversed(_curve(low))]).buffer(-.008).buffer(.008); r = lambda q: turn(q, 24)
        _flat(a, r(g)); _flat(a, r(g & Polygon([(-.015, .3), (.045, -.3), (.135, -.3), (.095, .3)])), TONE)


def fx_confetti_b():
    with _plain("fx_confetti_b", wobble=0) as a:
        g = ell(0, 0, .120, .098, 25); _flat(a, move(g, .012, -.020), DEEP); _flat(a, g)


def fx_confetti_c():
    """A paper curl with one loop in it: white outside, shaded inside, pinched where it turns over."""
    with _plain("fx_confetti_c", wobble=0) as a:
        w = .060; inside = _curve([(-.19, -.07), (-.11, -.085), (-.01, -.06), (.055, .015), (.040, .080)], 12)
        outside = _curve([(.040, .080), (-.02, .110), (-.070, .05), (-.02, -.02), (.07, -.06), (.19, -.035)], 12)
        _flat(a, stroke(inside, [.014, w * .9, w, w * .9, .030]), TONE); _flat(a, stroke(outside, [.030, w * .9, w, w, w * .9, .014]))


def fx_leaf():
    """A scrap of lettuce. Somebody has already had a bite."""
    a = Art("fx_leaf", outer=.042, inner=.018); r = lambda q: turn(q, -20)
    P = [(0, -.28), (-.09, -.18), (-.20, -.08), (-.26, .07), (-.19, .20), (-.04, .27), (.12, .25), (.23, .15), (.25, .0), (.17, -.11), (.07, -.19)]
    F = [(-.190, -.085, .066), (-.262, .035, .076), (-.232, .170, .072), (-.110, .258, .080), (.048, .280, .076), (.190, .215, .074), (.255, .085, .072), (.215, -.055, .070)]
    u = _goo(_join(blob(P), *[ell(*f) for f in F]), .014); bite = _join(ell(.190, .305, .098), ell(.300, .200, .104), ell(.345, .070, .080)); u = u - bite
    a.add(r(u), "lettuce", shade=.048, line=False)
    a.mark(r(blob([(-.165, .05), (-.115, .170), (.0, .185), (.075, .10), (.07, -.05), (0, -.16), (-.095, -.07)])), light("lettuce", .9), .75)
    a.mark(r((bite.buffer(.026) - bite) & u), "#e9f7b8")                                                                    # torn edge
    a.mark(r(_join(stroke([(0, -.30), (.0, -.06), (-.015, .16)], .072, .020), stroke([(0, -.11), (-.08, -.01), (-.155, .06)], .038, .014), stroke([(0, -.05), (.07, .03), (.12, .06)], .034, .014))), "#f3fcd6")
    _edge(a, r(u), .018); a.save()


def fx_petal():
    with _plain("fx_petal", wobble=.3) as a:
        g = turn(blob([(0, -.15), (-.07, -.07), (-.105, .04), (-.07, .125), (-.012, .115), (.05, .135), (.10, .05), (.065, -.07)]), -28)
        _flat(a, g); _flat(a, _crescent(g, -.026, .030), TONE); _flat(a, turn(stroke([(0, -.12), (-.008, .0), (-.005, .07)], .020, .006), -28), TONE)


def fx_leaf_autumn():
    with _plain("fx_leaf_autumn", wobble=.3) as a:
        half = [(.0, .28), (.050, .165), (.115, .190), (.092, .085), (.235, .105), (.185, .025), (.215, -.035), (.085, -.060), (.090, -.125), (.0, -.095)]
        g = poly(half + [(-x, y) for x, y in reversed(half[1:-1])], .010) | stroke([(0, -.08), (.01, -.18), (.04, -.26)], .030, .038)
        r = lambda q: turn(q, -18); _flat(a, r(g)); _flat(a, r(_crescent(g, -.026, .030)), TONE)
        _flat(a, r(_join(stroke([(0, -.12), (0, .17)], .024, .006), *[stroke([(0, -.07), (s * .15, .065)], .020, .005) for s in (-1, 1)])), DEEP)


# ---- paint and water ------------------------------------------------------------------------------
def fx_drop():
    a = Art("fx_drop", outer=.042, inner=.018)
    a.add(turn(drop(0, 0, .40), -16), "sky", shade=.045)
    a.mark(_arc(-.005, -.04, .078, 150, 235, [.010, .030, .010]), "white", .95); a.mark(ell(-.028, .065, .014), "white", .95)
    a.save()


def fx_splat():
    """Thrown from the left: the long fingers are on the right, the back is round."""
    with _plain("fx_splat", wobble=.6) as a:
        fingers = [(4, .47, .080, .066), (33, .37, .095, .050), (62, .46, .074, .062), (97, .37, .100, .060), (132, .42, .074, .050), (170, .39, .120, .075),
                   (214, .41, .076, .056), (243, .35, .090, .050), (276, .45, .075, .064), (308, .37, .090, .052), (336, .44, .074, .050)]
        g = [move(blob([_at(.30 * k, t) for t, k in ((0, 1.0), (40, .94), (80, 1.05), (120, .97), (165, 1.10), (205, 1.0), (250, 1.06), (290, .96), (330, 1.02))]), -.02, 0)]
        for t, r, w, h in fingers: g += [stroke([_at(.16, t), _at(r, t)], w * 2.4, w), ell(*_at(r, t), h)]
        u = _goo(_join(*g), .034); dots = _join(ell(.45, .25, .040), ell(.53, .35, .022), ell(-.42, .42, .030), ell(-.50, -.13, .034), ell(.19, -.50, .026))
        _flat(a, u | dots); _flat(a, _crescent(u, -.034, .048) | _crescent(dots, -.010, .016), TONE)


def fx_rain():
    with _plain("fx_rain", wobble=0) as a: _flat(a, stroke([(.085, .27), (-.085, -.27)], .012, .046), "white", .9)


def fx_bubble():
    with _plain("fx_bubble", wobble=.5) as a:
        _flat(a, ell(0, 0, .20), "white", .16); _flat(a, ring(0, 0, .19, .024), "white", .92)
        _flat(a, _arc(0, 0, .150, -70, 10, [.008, .034, .008]), "#ffc4ec", .85); _flat(a, _arc(0, 0, .155, 195, 250, [.006, .022, .006]), "#b9f4ff", .8)
        _flat(a, _arc(0, 0, .125, 112, 160, [.020, .050, .020]), "white"); _flat(a, ell(-.022, .140, .016), "white")


def fx_flake():
    with _plain("fx_flake", wobble=0) as a:
        g = [ell(0, 0, .045)]
        for i in range(6):
            t = 90 + i * 60; g.append(stroke([(0, 0), _at(.185, t)], .036))
            for s in (-1, 1): b = np.array(_at(.105, t)); g.append(stroke([b, b + np.array(_at(.070, t + s * 52))], .030))
        _flat(a, _join(*g))


# ---- comic signs ----------------------------------------------------------------------------------
def fx_note_a():
    a = Art("fx_note_a", outer=.042, inner=.018)
    g = _goo(_join(stroke([(.020, -.14), (.045, .25)], .062), ell(-.055, -.17, .112, .086, 22),
                   blob([(.030, .29), (.080, .18), (.170, .11), (.190, -.02), (.160, -.045), (.135, .03), (.065, .085), (.03, .12)])), .010)
    a.add(g, "mint", shade=.026); a.mark(ell(-.090, -.145, .030, .019, 22), "white", .95)
    a.save()


def fx_note_b():
    a = Art("fx_note_b", outer=.042, inner=.018)
    g = _goo(_join(stroke([(-.105, -.16), (-.100, .16)], .062), stroke([(.195, -.10), (.200, .22)], .062), ell(-.170, -.180, .102, .080, 20), ell(.130, -.120, .102, .080, 20),
                   poly([(-.131, .075), (.231, .140), (.231, .285), (-.131, .220)], .014)), .010)
    a.add(_join(Polygon(g.exterior)), "ink", shade=False, line=False); a.add(g, "pink", shade=.026)
    for x, y in ((-.205, -.158), (.095, -.098)): a.mark(ell(x, y, .028, .018, 20), "white", .95)
    a.save()


def fx_heart():
    a = Art("fx_heart", outer=.046)
    r = lambda q: turn(q, 8)
    a.add(r(blob([(0, -.255), (-.15, -.13), (-.270, .02), (-.265, .155), (-.15, .230), (-.045, .190), (0, .130), (.045, .190), (.15, .230), (.265, .155), (.270, .02), (.15, -.13)])), "#ff4f74", shade=.055)
    a.mark(r(_arc(-.145, .085, .080, 92, 185, [.014, .044, .014])), "white", .95); a.mark(r(ell(-.085, .163, .017)), "white", .95)
    a.save()


def fx_zzz():
    a = Art("fx_zzz", outer=.042, inner=.018)
    for x, y, s, r, c in ((-.27, -.25, .28, 12, "#b9a4ff"), (-.07, -.08, .38, -6, "#cdbdff"), (.20, .13, .50, 9, "#eae2ff")):
        g = letters("Z", 0, -.36, 1, "Lilita"); a.add(move(turn(grow(g, s), r), x, y), c, shade=s * .07)
    a.save()


def fx_exclaim():
    a = Art("fx_exclaim"); C = "#ff4a4f"; r = lambda g: turn(g, -7)
    a.add(r(poly([(-.112, .30), (.112, .30), (.055, -.075), (-.055, -.075)], [.05, .05, .035, .035])), C, shade=.04); a.add(r(ell(0, -.205, .078, .074)), C, shade=.03)
    a.mark(r(stroke([(-.066, .24), (-.034, .04)], .036, .016)), "white", .95)
    a.save()


def fx_question():
    a = Art("fx_question"); C = "taxi"; r = lambda g: turn(g, 7)
    a.add(r(ell(.0, .13, .13)), "ink", shade=False, line=False)                                                                                     # no sliver of road inside the hook
    a.add(r(stroke([(-.135, .13), (-.095, .245), (.02, .285), (.125, .22), (.12, .105), (.03, .03), (.0, -.065)], .115)), C, shade=.035); a.add(r(ell(.0, -.215, .072)), C, shade=.03)
    a.mark(r(_arc(0, .16, .125, 160, 108, [.012, .028, .012])), "white", .95)
    a.save()


def fx_feather():
    """From one of the staff: pale, with the dark band every pigeon wears."""
    a = Art("fx_feather", outer=.040, inner=.018, wobble=.5); r = lambda g: turn(g, 34)
    v = blob([(-.235, -.045), (-.185, .060), (-.03, .128), (.15, .128), (.29, .066), (.355, -.015), (.25, -.058), (.08, -.078), (-.11, -.080)])
    v = v - poly([(-.085, .20), (.015, .20), (-.045, .040)], .006) - poly([(.085, -.16), (.185, -.16), (.100, -.028)], .006)
    q = [(-.42, -.100), (-.25, -.040), (-.02, .012), (.16, .022), (.29, .004)]
    a.add(r(stroke(q[:3], .036)), "cream", shade=False); a.add(r(v), "#dde2f5", shade=.028, line=False)
    a.mark(r(blob([(.185, .20), (.225, .06), (.200, -.12), (.45, -.12), (.45, .20)])), "#7d84a8"); a.mark(r(blob([(.115, .20), (.155, .06), (.130, -.12), (.165, -.12), (.190, .06), (.150, .20)])), "#b4bbd8")
    _edge(a, r(v), .018); a.mark(r(stroke(q, .032, .010)), "cream")
    a.save()


def fx_crumb():
    with _plain("fx_crumb", wobble=0) as a:
        g = poly([(-.080, -.035), (-.018, -.070), (.062, -.048), (.080, .014), (.026, .062), (-.050, .052)], .022)
        _flat(a, g, "#f0b568"); _flat(a, _crescent(g, -.018, .026), "#c97c45"); _flat(a, ell(-.020, .022, .030, .018, 15), "#ffe3a8")


# ---- things on the road ---------------------------------------------------------------------------
def paint_puddle():
    """Three tins of paint, one accident. Lies flat: everything is drawn as a round splat and then squashed."""
    a = Art("paint_puddle", outer=.036, inner=.018, wobble=.8); K = .31; flat = lambda g: affinity.scale(g, 1, K, origin=(0, 0))
    fingers = [(0, .66, .16, .085), (27, .61, .14, .085), (62, .60, .17, .110), (104, .58, .20, .120), (142, .64, .14, .090), (174, .67, .16, .090), (206, .60, .16, .105), (250, .60, .20, .120), (294, .59, .17, .100), (332, .64, .15, .095)]
    g = [blob([_at(.50 * k, t) for t, k in ((0, 1.02), (45, .97), (90, 1.0), (135, .97), (180, 1.04), (225, .97), (270, 1.0), (315, .97))])]
    for t, r, w, h in fingers: g += [stroke([_at(.3, t), _at(r, t)], w * 2.0, w), ell(*_at(r, t), h)]
    u = flat(_goo(_join(*g), .07))
    with a.part("main"):
        a.add(u, "#ff6fb2", shade=.036)
        C, Y, P = "#35cdee", "#ffd93b", "#ff6fb2"; curl = lambda p, w: flat(stroke(_curve(p), w))
        a.mark(flat(blob([(-.95, -.5), (-.95, .85), (-.36, .85), (-.20, .55), (-.34, .20), (-.28, -.10), (-.34, -.36), (-.62, -.60)])), C)
        a.mark(flat(blob([(.06, .9), (.14, .46), (.40, .32), (.22, .06), (.36, -.16), (.62, -.10), (.95, .1), (.95, .9)])), Y)
        a.mark(curl([(-.36, .08), (-.16, .14), (.02, .06), (.06, -.10), (-.06, -.20), (-.18, -.14)], [.20, .13, .10, .085, .07, .03]), C)                     # where they meet, they curl into each other
        a.mark(curl([(-.28, -.34), (-.46, -.30), (-.58, -.14), (-.52, .02), (-.42, .0)], [.16, .11, .085, .06, .03]), P)
        a.mark(curl([(.30, .20), (.16, .28), (.06, .40), (.10, .52), (.18, .50)], [.16, .11, .08, .06, .03]), Y)
        a.mark(_crescent(u, -.018, .034), "ink", .20)
        a.mark(_join(flat(stroke([(-.60, .22), (-.52, .40), (-.38, .52)], [.02, .075, .02])), flat(ell(-.11, .54, .035, .04)), flat(stroke([(.30, -.28), (.44, -.24), (.53, -.12)], [.02, .055, .02]))), "white", .95); _edge(a, u, .018)
    with a.part("drops"):
        for x, y, r, c in ((-.70, .150, .048, "#ffd93b"), (.70, -.145, .046, "#35cdee"), (-.60, -.185, .030, "#ff6fb2")): a.add(ell(x, y, r, r * .55), c, shade=.010)
    with a.part("sign", at=(.50, .06), text=True, ink=.034):
        for x in (-.13, .13): a.add(rrect(x - .026, -.02, .052, .16, .02), "brown", shade=.012)
        t = lambda q: turn(q, -4)
        a.add(t(poly([(-.245, .10), (.245, .09), (.235, .51), (-.235, .52)], .045)), "cream", shade=.028)
        a.mark(t(letters("WET", .010, .302, .165, "Lilita")), "ink"); a.mark(t(letters("PAINT", 0, .155, .150, "Lilita")), "ink")
        a.mark(t(_goo(_box(-.30, .480, .30, .60) | stroke([(-.192, .50), (-.192, .375)], .046) | stroke([(-.122, .50), (-.122, .452)], .038) | stroke([(.196, .50), (.196, .425)], .040), .010)), "#ff6fb2")
    a.save()


def sinkhole():
    """Goes down further than the council has looked. Something down there is looking back."""
    a = Art("sinkhole", outer=.026, inner=.018, wobble=.9)
    hole = poly([(-.63, .015), (-.52, .115), (-.35, .125), (-.21, .195), (-.02, .165), (.16, .200), (.31, .145), (.50, .120), (.62, .020), (.50, -.100), (.33, -.110), (.19, -.180), (.0, -.155), (-.20, -.185), (-.36, -.120), (-.54, -.095)], .035)
    rim = poly([(-.745, .02), (-.67, .135), (-.50, .170), (-.35, .255), (-.09, .235), (.16, .275), (.40, .215), (.58, .165), (.735, .045), (.70, -.085), (.50, -.165), (.31, -.245), (.07, -.220), (-.17, -.255), (-.42, -.195), (-.62, -.145)], .02)
    cracks = [(176, .60, .80), (148, .52, .78), (112, .50, .66), (74, .44, .64), (36, .52, .76), (8, .58, .84), (-28, .52, .78), (-62, .42, .64), (-104, .42, .62), (-146, .50, .76)]
    e = lambda r, t: (r * math.cos(math.radians(t)), r * math.sin(math.radians(t)) * .36 - .005)
    with a.part("cracks", plain=True):                                                                                                                # running off into the tarmac
        for P in ([(-.70, .015), (-.775, .045), (-.810, -.005), (-.880, .020)], [(.70, .005), (.775, -.030), (.800, .020), (.850, .002)],
                  [(-.50, -.150), (-.575, -.222), (-.615, -.200), (-.680, -.250)], [(.44, .195), (.500, .250), (.550, .232), (.605, .268)]):
            _flat(a, stroke(P, [.062, .044, .032, .010], smooth=False), "ink")
    with a.part("main"):
        a.add(rim, "ink", shade=False, line=False)
        gaps = _join(*[stroke([e(r0 * .85, t - 4), e((r0 + r1) / 2 * .98, t + 4), e(r1 * 1.08, t)], .034, .020, smooth=False) for t, r0, r1 in cracks])
        slabs = rim - hole.buffer(.010) - gaps
        a.mark(slabs, "#a9aec8"); a.mark(_crescent(slabs, -.008, .022), "#7f85a6")
        a.mark(hole, "#9a6450"); a.mark(hole & move(hole, .005, -.050), "#6d4450"); a.mark(hole & move(hole, .012, -.095), "#35215e")
        deep = hole & move(hole, .012, -.095); P = []; W = []
        for i in range(60):
            t = i / 59; ang = math.radians(170 - t * 800); r = .07 + .56 * t; P.append((math.cos(ang) * r, -.070 + math.sin(ang) * r * .25)); W.append(.010 + .030 * t)
        a.mark(_chunks(stroke(P, W, smooth=False) & deep, .002), "#8468dc", .50); a.mark(ell(0, -.070, .17, .042) & deep, "#1a0f36")
        _edge(a, hole, .014)
        for x in (-.055, .055): a.mark(ell(x, -.066, .036, .030), "#ffe04d"); a.mark(ell(x + .006, -.064, .012, .022), "ink")
    a.anchor("hole", 0, -.06)
    a.save()


def barrier():
    """Has been driven into at least once, and patched up by somebody kind."""
    a = Art("barrier", outer=.046); R = "red"
    with a.part("main"):
        for x in (-.47, .47):
            a.add(poly([(x - .21, .0), (x + .21, .0), (x + .16, .090), (x - .16, .090)], .03), "coal", shade=.025)
            a.add(poly([(x - .050, .06), (x + .050, .06), (x + .045, .50), (x - .045, .50)], .015), "steel", shade=.03)
        for y0, h, w, sag in ((.175, .125, .64, .010), (.375, .300, .70, .022)):
            low = [(-w, y0 + .012), (-w * .4, y0 - sag * .6), (w * .35, y0 - sag), (w, y0 + .020)]; top = [(w, y0 + h + .016), (w * .4, y0 + h - sag), (-w * .35, y0 + h - sag * .3), (-w, y0 + h + .006)]
            g = a.add(Polygon(_curve(low, 5) + _curve(top, 5)).buffer(-.035).buffer(.035), "white", shade=False); k = (h + .1) * .80
            for i in range(-6, 6): x = i * .29 + .03; a.mark(Polygon([(x, y0 - .05), (x + .145, y0 - .05), (x + .145 + k, y0 + h + .05), (x + k, y0 + h + .05)]) & g, R)
            a.mark(_crescent(g, -.022, .048), "ink", .20); _edge(a, g, .026)
        a.mark(stroke([(.350, .690), (.318, .612), (.345, .560), (.300, .470), (.338, .425), (.318, .372)], [.034, .026, .022, .022, .018, .006], smooth=False) & g, "ink")     # the crack, and the plaster
        for r in (38, -44):
            q = lambda s: move(turn(s, r), .326, .512)
            a.add(q(rrect(-.128, -.043, .256, .086, .040)), "#f3b98a", shade=.012, line=.016)
        a.mark(move(turn(_join(*[ell(x, y, .008) for x in (-.018, .018) for y in (-.018, .018)]), -44), .326, .512), "#b9764f")
    with a.part("lamp", at=(-.47, .69)):
        a.add(rrect(-.090, -.04, .18, .10, .025), "coal", shade=.02)
        a.add(ell(0, .135, .110, .118) & _box(-1, .05, 1, 1), "amber", shade=.032); a.mark(_arc(0, .135, .070, 100, 175, [.010, .030, .010]), "white", .95)
    a.glow(-.47, .83, .75, "amber", 1.4); a.anchor("lamp", -.47, .83)
    a.save()


def cone_small():
    a = Art("cone_small", outer=.042); O = "orange"; r = lambda g: shear(g, .10)
    a.add(poly([(-.240, .0), (.240, .0), (.215, .090), (-.215, .090)], .03), shadow(O, .8), shade=.022)
    b = a.add(r(poly([(-.160, .07), (.160, .07), (.048, .475), (-.048, .475)], [.02, .02, .04, .04])), O, shade=False)
    a.mark(r(_box(-1, .205, 1, .330)) & b, "white"); a.mark(_crescent(b, -.040, .045), shadow(O, 1.5), .42); a.mark(r(stroke([(-.095, .12), (-.042, .40)], .026, .016)), "white", .80); _edge(a, b, .026)
    a.save()


def queue_sign():
    """The game writes "+12" on the empty panel. The little plate below shows what there are twelve of."""
    a = Art("queue_sign", outer=.042); Y = "sign_yellow"; t = lambda g: turn(g, 2, (0, .6))
    a.add(ell(0, .015, .135, .038), "coal", shade=.012); a.add(rrect(-.036, .015, .072, .60, .02), "steel", shade=.022)
    a.add(rrect(-.225, .195, .45, .155, .035), "cream", shade=.018)
    for i in range(3):
        x = -.136 + i * .136; a.mark(_join(rrect(x - .060, .243, .120, .038, .012), poly([(x - .040, .27), (x + .034, .27), (x + .020, .318), (x - .030, .318)], .012), ell(x - .031, .240, .018), ell(x + .031, .240, .018)), "ink")
    p = rrect(-.340, .405, .68, .43, .090); a.add(t(p), Y, shade=.034); a.mark(t(p.buffer(-.036) - p.buffer(-.058)), "ink", .9)
    a.anchor("text", 0, .62, 1.)
    a.save()


ROAD = [paint_puddle, sinkhole, barrier, cone_small, queue_sign]
# ---- comic lettering ------------------------------------------------------------------------------
_caps = {}


def _glyph(ch, font):
    """One letter standing on y = 0 with its left edge at x = 0 and capitals exactly 1 tall."""
    if font not in _caps: _caps[font] = letters("H", 0, 0, 1, font, "left").bounds[3]
    g = grow(letters(ch, 0, 0, 1, font, "left"), 1 / _caps[font]); return move(g, -g.bounds[0], 0)


def _bend(g, f):
    """Push every point of a shape through f(x, y): arcs, waves, bulges."""
    return _fix(shapely.transform(g.segmentize(.025), lambda P: np.array([f(x, y) for x, y in P])))


def _row(word, font="Bangers", size=.55, gap=.045, scale=None, tilt=None, lift=None, wide=1., tuck=.45):
    """Set a word letter by letter. Letters are pushed together until their shapes, not their boxes, are `gap` apart.
    scale, tilt, lift: one value per letter. Returns the letters as shapes, centred on x = 0, standing on y = 0."""
    n = len(word); scale = scale or [1] * n; tilt = tilt or [0] * n; lift = lift or [0] * n; out = []; space = 0
    for ch in word:
        if ch == " ": space = size * .28; continue
        i = len(out); k = size * scale[i]; g = grow(_glyph(ch, font), k * wide, k); c = g.centroid; g = move(turn(g, tilt[i], (c.x, 0)), 0, lift[i])
        if out:
            prev = _join(*out[-2:]); w = g.bounds[2] - g.bounds[0]; g = move(g, prev.bounds[2] + gap - g.bounds[0]); slid = 0
            while prev.distance(move(g, -.008)) > gap and slid < w * tuck: g = move(g, -.008); slid += .008
            g = move(g, space); space = 0
        out.append(g)
    x0, _, x1, _ = _join(*out).bounds
    return [move(g, -(x0 + x1) / 2) for g in out]


def _fit(L, W, y=0.):
    """Scale a set of letters to W units wide and centre it on (0, y)."""
    x0, y0, x1, y1 = _join(*L).bounds; k = W / (x1 - x0)
    return [affinity.scale(move(g, -(x0 + x1) / 2, -(y0 + y1) / 2 + y / k), k, k, origin=(0, 0)) for g in L]


def _filled(g): return _join(*[Polygon(q.exterior) for q in (g.geoms if hasattr(g, "geoms") else [g])])


def _chunks(g, least):
    """Drop the crumbs of a shape, keep the pieces an eye can read."""
    return _join(*[q for q in (g.geoms if hasattr(g, "geoms") else [g]) if q.area > least])


def _side(g, drop): return _join(*[move(g, drop[0] * t, drop[1] * t) for t in np.linspace(0, 1, 7)])


def _pool(a, L, drop=(.026, -.046), r=.056):
    """Ink under a set of letters. It closes the pin-pricks between them and inside them, so that nothing glints through."""
    u = _join(*[_side(g, drop) for g in L]); a.add(_filled(_fix(u.buffer(r, 8).buffer(-r, 8)) | u), "ink", shade=False, line=False)


def _ink_letters(a, L, color, deep, drop=(.026, -.046), horizon=.50, glint=True, under=True, tone=None, line=.018):
    """Letters as fat stickers: a two-tone lit face, a thick side that falls away to the lower right, ink."""
    C = color if isinstance(color, list) else [color] * len(L); D = deep if isinstance(deep, list) else [deep] * len(L)
    S = [_side(g, drop) for g in L]; u = _join(*S)
    if under: _pool(a, L, drop)
    for i, (g, q, c, dp) in enumerate(zip(L, S, C, D)):
        x0, y0, x1, y1 = g.bounds; h = y1 - y0; later = _join(*S[i + 1:]).buffer(line * .5)                                                        # what the next letters will cover
        a.add(q, "ink", shade=False, line=False); a.mark(_chunks(_fix(q.buffer(-line * .4) - g.buffer(line * .5) - later).buffer(-line * .45, 4).buffer(line * .45, 4), line * .10), dp)     # side, with the slivers left as ink
        a.add(g, c, shade=False, line=False)
        if horizon: a.mark(g & _box(x0 - .1, y0 + h * horizon, x1 + .1, y1 + .1), tone or light(c, .75))
        d = min(.032, .07 * h); a.mark(_crescent(g, -d * .8, d), shadow(c, .9), .9)
        if glint:
            inn = g.buffer(-min(.030, .075 * h), 6); e = _fix(inn - move(inn, .021, -.029))
            e = _fix(e & _box(x0 - .1, y0 + h * .56, x0 + (x1 - x0) * .60, y1 + .1)).buffer(-.0045).buffer(.0045)
            Q = sorted([r for r in (e.geoms if hasattr(e, "geoms") else [e]) if r.area > .0006], key=lambda r: -r.area)[:2]
            if Q: a.mark(_join(*Q), "white", .95)
        _edge(a, g, line)
    return u


def _sfx(name): return Art(name, sticker=True, outer=.040, inner=.018, wobble=.8)


# ---- comic words ----------------------------------------------------------------------------------
def w_honk():
    """Gets louder."""
    a = _sfx("w_honk"); L = _row("HONK!", "Bangers", 1, .07, [.74, .86, 1.0, 1.18, 1.36], [9, 4, -2, -7, -12], [.10, .05, .0, -.05, -.10])
    _ink_letters(a, _fit(L, 1.56), "#ff4a4f", "#8f2163"); a.save()


def w_beep():
    """Short, square, pleased with itself."""
    a = _sfx("w_beep"); L = _row("BEEP", "Lilita", 1, .07, [1.08, .92, .98, 1.06], [7, -6, 5, -8], [0, .10, -.04, .09])
    _ink_letters(a, _fit(L, 1.24), "taxi", "#e2582c"); a.save()


def w_meep():
    """Starts brave, ends small."""
    a = _sfx("w_meep"); L = _row("MEEP", "Lilita", 1, .07, [1.10, .90, .76, .66], [8, -5, 7, -12], [0, .02, .12, .16])
    _ink_letters(a, _fit(L, 1.18), "mint", "#17807c"); a.save()


def w_toot():
    a = _sfx("w_toot"); L = _row("TOOT", "Lilita", 1, .07, [.84, 1.16, 1.16, .84], [13, 3, -3, -13], [-.04, .0, .0, -.04])
    _ink_letters(a, _fit(L, 1.34), "sky", "#3450ab"); a.save()


def w_ding():
    """Swings like a bell."""
    a = _sfx("w_ding"); L = _row("DING!", "Lilita", 1, .07, [1.10, .92, .90, 1.0, 1.16], [-15, -7, 2, 9, 14], [.20, .04, .0, .07, .20])
    _ink_letters(a, _fit(L, 1.36), "#ffe163", "#d9772a"); a.save()


def w_choo():
    """Climbs out of the funnel: the last two letters are nearly smoke rings."""
    a = _sfx("w_choo"); L = _row("CHOO", "Lilita", 1, .06, [.82, .90, 1.10, 1.34], [6, 2, 8, -10], [-.24, -.14, .04, .20])
    _ink_letters(a, _fit(L, 1.36), ["#b58cff", "#c19cff", "#d3b6ff", "#e8d8ff"], "#5a3ab0"); a.save()


def w_splash():
    """In it goes. The water behind the word is the word's fault."""
    a = _sfx("w_splash"); R = [(8, .62, .10, .075), (33, .70, .085, .085), (58, .50, .10, .070), (84, .66, .085, .095), (112, .52, .10, .070), (138, .72, .08, .080), (168, .60, .10, .075)]
    g = [ell(0, -.02, .52, .42)]
    for t, r, w, h in R: g += [stroke([_at(.2, t), _at(r, t)], w * 2.4, w), ell(*_at(r, t), h)]
    u = affinity.scale(_goo(_join(*g), .045), 1.16, .74, origin=(0, 0)); u = u - _box(-2, -2, 2, -.16)
    a.add(u, "#a9eeff", shade=.04); a.mark(_join(_arc(.052, .415, .052, 95, 185, [.008, .026, .008]), ell(-.655, .360, .024, .016, 30), ell(-.30, .385, .016, .012)), "white")
    a.add(ell(.36, .46, .042, .046), "#a9eeff", shade=.012)
    L = _row("SPLOSH", "Lilita", 1, .07, [1.10, .94, .92, 1.12, .94, 1.12], [8, -6, 5, 0, -6, -9], [.0, .12, .0, -.08, .10, .06])
    L = [move(g, 0, -.08) for g in _fit([_bend(g, lambda x, y: (x, y + .050 * math.sin(x * 4.2 + .6))) for g in L], 1.54)]
    _ink_letters(a, L, "#3fd0f2", "#2a56b8"); a.save()


def w_quack():
    """Opens wide at both ends, like the mouth it came from."""
    a = _sfx("w_quack"); L = _row("QUACK", "Bangers", 1, .07, [1.24, .96, .84, .98, 1.26], [10, 5, 0, -6, -11], [-.08, .04, .09, .04, -.08])
    _ink_letters(a, _fit(L, 1.52), "#ff9332", "#a8325a"); a.save()


def w_nyoom():
    """Already gone: the left side has not caught up yet."""
    a = _sfx("w_nyoom"); L = [shear(g.buffer(.040, 8), .20) for g in _row("NYOOM", "Bangers", 1, .12, [.84, .92, 1.0, 1.07, 1.17])]
    L = [move(g, .125) for g in _fit(L, 1.46)]; x0 = _join(*L).bounds[0]
    for y, l, w in ((.082, .155, .054), (-.030, .25, .064), (-.140, .135, .048)): a.add(stroke([(x0 + .04 + y * .34 - l, y), (x0 + .03 + y * .30, y), (x0 + .14 + y * .30, y)], [.018, w, w]), "#c8fff0", shade=False, line=.014)
    _ink_letters(a, L, "#35dcb4", "#186a86"); a.save()


def w_vroom():
    """Comes straight at you."""
    a = _sfx("w_vroom"); L = _row("VROOM", "Bangers", 1, .07, wide=1.05)
    L = [_bend(g, lambda x, y: (x * (1 + .10 * x), (y - .5) * (.66 + .28 * (x + 1.4)) + .10 * x)) for g in L]
    _ink_letters(a, _fit(L, 1.52), "#ff6a3c", "#8d1f5c"); a.save()


def w_whirr():
    """Bent around the propeller that makes it."""
    a = _sfx("w_whirr"); L = _row("WHIRR", "Lilita", 1, .07, [1.0, 1.0, 1.0, 1.0, 1.0]); R = 2.3
    L = [_bend(g, lambda x, y: ((R + y) * math.sin(x / R * .92), (R + y) * math.cos(x / R * .92) - R)) for g in L]
    _ink_letters(a, _fit(L, 1.56), "#7f9bff", "#3a3599"); a.save()


def w_boop():
    """One soft bounce from left to right."""
    a = _sfx("w_boop"); L = _row("BOOP", "Lilita", 1, .06, [.98, 1.04, 1.04, .98], [11, 5, -5, -11], [-.10, .12, .12, -.10], wide=1.08)
    _ink_letters(a, _fit(L, 1.24), "pink", "#b03a8e"); a.save()


def w_pop():
    a = _sfx("w_pop"); B = lambda k: _spiky(13, .88 * k, .58 * k, 12, 1.0, .66, jit=.16, hollow=.12)
    a.add(B(1), "taxi", shade=.05); a.mark(B(.86), "butter", .95)
    L = _row("POP!", "Lilita", 1, .06, [.96, 1.14, .96, 1.10], [13, 0, -9, -15], [.0, .05, .0, .05])
    _ink_letters(a, _fit(L, 1.20), "#ff4f86", "#8f2163"); a.save()


def w_bonk():
    """The K never saw it coming."""
    a = _sfx("w_bonk"); L = _row("BONK", "Lilita", 1, .05, [1.06, .98, 1.0, 1.04], [5, -4, 3, -27], [0, .03, .0, -.10])
    L = _fit(L, 1.36); _ink_letters(a, L, "#9a6bf2", "#45278f")
    for x, y, r, t in ((.520, .385, .115, 10), (.720, .255, .080, -14)): a.add(star(x, y, 5, r, r * .52, t, .012), "taxi", shade=.016)
    a.save()


def w_stomp():
    """Lands flat-footed: tall, wider at the bottom, and the dust has to go somewhere."""
    a = _sfx("w_stomp"); L = [g.buffer(.040, 8) for g in _row("STOMP!", "Bangers", 1, .11, [1, 1, 1, 1, 1, 1.05], [0, 0, 0, 0, 0, 4])]
    L = _fit([_bend(g, lambda x, y: (x * (1.18 - .18 * y), y)) for g in L], 1.36); y0, y1 = _join(*L).bounds[1::2]
    L = [affinity.scale(g, 1, .64 / (y1 - y0), origin=(0, 0)) for g in L]; x0, y0, x1, y1 = _join(*L).bounds
    for x, k in ((x0, -1), (x1, 1)):
        D = [(x + k * .002, y0 + .030, .110), (x + k * .085, y0 - .008, .076), (x + k * .150, y0 - .030, .046)]; u = _join(*[ell(x, y, r, r * .86) for x, y, r in D])
        a.add(u, "white", shade=False, line=False); a.mark(u - _join(*[ell(x - r * .18, y + r * .34, r, r * .86) for x, y, r in D]), TONE); _edge(a, u, .016)
    _ink_letters(a, L, "#ff5a3d", "#6a2a63", drop=(.0, -.088)); a.save()


def w_rush():
    a = _sfx("w_rush"); T = _row("RUSH", "Bangers", 1, .06, [.94, 1.0, 1.06, 1.14], [4, 1, -2, -5], wide=1.04); B = _row("HOUR!", "Bangers", 1, .06, [1.06, 1.06, 1.06, 1.12, 1.30], [3, 1, -1, -4, -9], wide=1.06)
    f = lambda x, y: (x, y + .10 * x)
    a_top = [_bend(g, f) for g in _fit(T, 1.16, .23)]; b_low = [_bend(g, f) for g in _fit(B, 1.62, -.23)]
    a_top = [move(g, -.16, .02) for g in a_top]; _pool(a, a_top + b_low)
    _ink_letters(a, a_top, "#ffd035", "#d4452f", under=False); _ink_letters(a, b_low, "#ff4a4f", "#7d1f63", under=False); a.save()


def w_new():
    a = _sfx("w_new"); L = _row("NEW!", "Lilita", 1, .06, [1.02, .96, 1.02, 1.16], [6, -3, 4, -11], [.0, .05, .03, .06])
    L = [_bend(g, lambda x, y: (x, y + .12 * x)) for g in L]
    _ink_letters(a, _fit(L, 1.22), "#9be04a", "#1f7d60"); a.save()


def _flower(a, x, y, r, c, rot=0):
    a.mark(_join(*[ell(*_at(r * .56, rot + i * 72, (x, y)), r * .46) for i in range(5)]), c, clip=False); a.mark(ell(x, y, r * .34), "orange", clip=False)


def _hollow(g):
    """Where the hole of an O is: (x, y, size)."""
    h = max((Polygon(r) for q in (g.geoms if hasattr(g, "geoms") else [g]) for r in q.interiors), key=lambda p: p.area); x0, y0, x1, y1 = h.bounds
    return (x0 + x1) / 2, (y0 + y1) / 2, min(x1 - x0, y1 - y0)


def w_bloom():
    a = _sfx("w_bloom")
    T = _fit(_row("FULL", "Lilita", 1, .06, None, [7, 3, -3, -7], [-.05, .0, .0, -.05]), .84, .275); B = _fit(_row("BLOOM!", "Lilita", 1, .06, [.98, .96, 1.16, 1.16, .98, 1.06], [6, 3, 1, -1, -4, -9], [.02, .0, -.06, -.06, .0, .04]), 1.66, -.165)
    _pool(a, T + B, r=.075); _ink_letters(a, T, "#b9e64c", "#2f8a5c", under=False); _ink_letters(a, B, "#ff7ab8", "#a8307f", under=False)
    for g in (B[2], B[3]): x, y, w = _hollow(g); _flower(a, x, y, .105, "white", 90)
    a.save()


def w_loves():
    """A smile, with a heart where the O keeps its hole."""
    a = _sfx("w_loves"); L = _row("LOVES ME", "Lilita", 1, .06, [1.02, 1.16, .96, .92, .92, .98, 1.06], [4, 2, 2, 0, -2, -2, -4]); R = 3.9
    L = _fit([_bend(g, lambda x, y: ((R - y) * math.sin(x / R), R - (R - y) * math.cos(x / R))) for g in L], 1.60)
    _ink_letters(a, L, "#ff5f93", "#97246f"); x, y, w = _hollow(L[1]); a.mark(heart(x + .004, y - .006, .125), "#ffe3ee", clip=False); a.save()


def w_lovesnot():
    """The same sentence with the air let out."""
    a = _sfx("w_lovesnot"); R = 2.7
    T = _row("LOVES ME", "Lilita", 1, .06, [.96, 1.06, .96, .94, .94, .98, .98], [-2, 2, -2, 1, 2, -2, 3])
    T = _fit([_bend(g, lambda x, y: ((R + y) * math.sin(x / R), (R + y) * math.cos(x / R) - R)) for g in T], 1.62, .20); N = _fit(_row("NOT", "Lilita", 1, .06, [1.0, 1.08, 1.0], [5, -3, -8], [0, -.04, -.02]), .84, -.22)
    _ink_letters(a, T, "#8fa3d9", "#3a4387"); _ink_letters(a, N, "#6f7fd6", "#2f2f78"); a.save()


WORDS = [w_honk, w_beep, w_meep, w_toot, w_ding, w_choo, w_splash, w_quack, w_nyoom, w_vroom, w_whirr, w_boop, w_pop, w_bonk, w_stomp, w_rush, w_new, w_bloom, w_loves, w_lovesnot]


# ---- paper things ---------------------------------------------------------------------------------
PAPER, EDGE = "#fff3d6", "#e9d5ac"


def _rope(a, P, w, c="tan"):
    """Twisted string along a smooth path. The twists stay inside the string."""
    Q = _curve(P, 10); g = a.add(stroke(P, w), c, shade=False, line=.018); a.mark(_crescent(g, -w * .16, w * .22) & g, shadow(c, .9))
    d = np.cumsum([0] + [math.dist(Q[i], Q[i + 1]) for i in range(len(Q) - 1)]); at = lambda u: np.array([np.interp(u, d, [q[k] for q in Q]) for k in (0, 1)])
    for i in range(1, round(d[-1] / (w * 1.15))):
        u = i * w * 1.15; t = at(u + .01) - at(u - .01); t = t / np.linalg.norm(t); n = np.array([-t[1], t[0]]); m = at(u)
        a.mark(_fix(stroke([m - n * w * .62 - t * w * .40, m - n * w * .16 - t * w * .06, m + n * w * .16 + t * w * .06, m + n * w * .62 + t * w * .40], w * .20) & g.buffer(-.004)), shadow(c, 1.6))
    _edge(a, g, .018); return g


def tag():
    """Lost & Found luggage tag. Everything below the band is left empty for the game; the coffee ring stays in its corner."""
    a = Art("tag", bg="sign_green", outer=.060, inner=.030, wobble=1.1); Y = 1.72
    full = poly([(-1.66, -2.16), (1.66, -2.16), (1.66, 1.44), (.96, 2.16), (-.96, 2.16), (-1.66, 1.44)], [.22, .22, .18, .18, .18, .18]); body = full - ell(0, Y, .125)
    with a.part("main"):
        a.add(body, PAPER, shade=.085)
        k = full.buffer(-.105); a.mark(k - k.buffer(-.020), EDGE)                                                      # printed frame
        a.mark(_crescent(full.buffer(-.030), .030, -.036) & _box(-2, .2, .9, 3), "white", .95)
        cup = _join(_arc(1.16, -1.66, .40, 20, 330, [.030, .062, .050, .066, .036, .020], n=24), _arc(1.16, -1.66, .345, 200, 290, [.006, .020, .006]))
        a.mark(cup & full.buffer(-.02), "#d9ab6c", .42); _edge(a, body, .030)
    with a.part("band", plain=True, hue=True):
        b = full.buffer(-.016) & _box(-2, .92, 2, 1.34); _flat(a, b, "coral"); _flat(a, (b & _box(-2, .92, 2, .985)) | (b - move(full, -.064, .085)), shadow("coral", .9)); _flat(a, b & _box(-2, 1.285, 2, 1.34), light("coral", .8))
    with a.part("ring", at=(0, Y)):
        a.add(ell(0, 0, .300), "#eeb44c", shade=.035); a.mark(_arc(0, 0, .244, 135, 215, [.014, .036, .014]), "white", .9); a.add(ell(0, 0, .178), "ink", shade=False, line=False)
    with a.part("string", at=(0, Y), ink=.044):                                                                                       # both ends come out of the hole
        _rope(a, [(.064, .018), (.080, .22), (.185, .54), (.325, .86), (.300, 1.18), (.030, 1.36), (-.265, 1.22), (-.350, .90), (-.215, .55), (-.085, .22), (-.064, .018)], .112)
    a.anchor("band", 0, 1.13); a.anchor("picture", 0, .05); a.anchor("text", 0, -1.05)
    a.save()


def _worn(g, seed, n=70, big=.030, edge=True):
    """What a rubber stamp really leaves behind: pinholes, a dry corner, frayed edges."""
    import random
    R = random.Random(seed); x0, y0, x1, y1 = g.bounds; S = []
    for _ in range(n):
        x, y = R.uniform(x0, x1), R.uniform(y0, y1); r = R.uniform(.005, big) * (1 if R.random() < .25 else .45)
        S.append(blob([(x + r * R.uniform(.6, 1.5) * math.cos(t), y + r * R.uniform(.6, 1.3) * math.sin(t)) for t in (0, 1.2, 2.5, 3.8, 5.0)], 4))
    return g - _join(*S)


def stamp_new():
    a = Art("stamp_new", bg="paper", wobble=1.0); C = "#e03a44"
    with a.part("main", plain=True, text=True):
        f = rrect(-1.02, -.42, 2.04, .84, .14); g = _join(f - f.buffer(-.075), f.buffer(-.115) - f.buffer(-.145))
        t = _fit(_row("FOUND", "Lilita", 1, .10), 1.52)
        _flat(a, turn(_worn(_join(g, *t), 3, 130, .040), 8), C, .92)
    a.save()


def stamp_claimed():
    a = Art("stamp_claimed", bg="paper", wobble=1.0); C = "#1d9a5b"
    with a.part("main", plain=True, text=True):
        r = _join(ring(0, 0, .80, .075), ring(0, 0, .68, .030)) - _box(-1.3, -.285, 1.3, .285)
        f = rrect(-1.22, -.245, 2.44, .49, .08); g = _join(r, f - f.buffer(-.060))
        t = _fit(_row("CLAIMED", "Lilita", 1, .10), 2.08)
        snail = _join(ell(-.06, .455, .125), stroke([(-.25, .325), (.12, .325), (.20, .44)], .062), stroke([(.19, .43), (.245, .545)], .026), stroke([(.18, .43), (.165, .555)], .026)) - stroke([(-.05, .455), (-.02, .49), (-.085, .50), (-.10, .44), (-.04, .40), (.02, .44)], .020)
        s3 = _join(*[star(x, y, 5, z, z * .5, 0, .004) for x, y, z in ((-.26, -.44, .075), (0, -.47, .105), (.26, -.44, .075))])
        _flat(a, turn(_worn(_join(g, snail, s3, *t), 8, 150, .036), -9), C, .92)
    a.save()


def citation():
    """Parking ticket. Title on the red band, text in the middle; the bar code is only for show. The stub shows who it is about."""
    a = Art("citation", bg="sign_green", outer=.046, inner=.024, wobble=.9); Y = "#ffe9a6"; R = "#ee4f4b"
    n = 6; teeth = _join(*[ell(x, -.75 + 1.5 * (i + .5) / n, .070) for i in range(n) for x in (-1.62, 1.62)])
    f = rrect(-1.60, -.75, 3.2, 1.5, .06); p = f - teeth; dim = f - move(f, -.052, .048)                               # shaded as a plain slip of paper, then bitten
    a.add(p, Y, shade=False); a.mark(p & dim, shadow(Y, 1.0))
    h = p & _box(-2, .40, 2, 1); a.mark(h, R); a.mark(h & dim & _box(1.5, .40, 2, 1), shadow(R, .9)); a.mark(h & _box(-2, .40, 2, .435), shadow(R, .9)); a.mark(h & _box(-2, .705, 2, 1), light(R, .7))
    x0 = -.86                                                                                                              # perforation between the stub and the rest
    for i in range(10): y = -.655 + i * .1455; a.mark(ell(x0, y, .024), shadow(Y, 2.2) if y < .40 else shadow(R, 2))
    sh = ell(-.03, .10, .205); P = [(-.03 + (.02 + .155 * v) * math.cos(v * 8.6), .10 + (.02 + .150 * v) * math.sin(v * 8.6)) for v in np.linspace(0, 1, 40)]          # watermark of the offender
    body = _join(stroke([(-.315, -.125), (-.05, -.130), (.18, -.120), (.262, .02), (.250, .10)], [.030, .10, .115, .100, .085]), stroke([(.232, .10), (.205, .245)], .034), stroke([(.268, .10), (.305, .235)], .034), ell(.205, .255, .036), ell(.310, .248, .036))
    cx, cy = -1.225, -.175; W = affinity.scale(_join(body - sh.buffer(.026), sh - stroke(P, .026, .040, smooth=False)), .86, .86, origin=(0, 0)); a.mark(move(W, cx, cy), shadow(Y, 1.0)); _edge(a, p, .024)
    import random; Q = random.Random(4); x = 1.04
    while x < 1.43: w = Q.choice((.016, .024, .036)); a.mark(_box(x, -.60, x + w, .25), "ink"); x += w + Q.choice((.016, .022, .030))
    a.anchor("title", -.72, .58); a.anchor("text", -.72, .18); a.anchor("picture", cx, cy)
    a.save()


def speech():
    """A message bubble. The tail is at the lower left: mirror it for the other sender."""
    a = Art("speech", bg="sign_green", outer=.046, inner=.022, wobble=.6)
    b = blob([(-.98, .04), (-.95, .28), (-.80, .385), (-.40, .40), (.40, .40), (.82, .385), (.965, .28), (.985, .04), (.96, -.20), (.80, -.305), (.40, -.32), (-.40, -.32), (-.80, -.305), (-.95, -.20)])
    t = blob([(-.80, -.10), (-.86, -.28), (-1.02, -.40), (-.78, -.405), (-.52, -.30), (-.45, -.12)])
    a.add(_goo(b | t, .012), "white", shade=.040); a.anchor("text", 0, .04)
    a.save()


THINGS = [tag, stamp_new, stamp_claimed, citation, speech]


# ---- the logo -------------------------------------------------------------------------------------
# Letters drawn for this title, one unit tall: fat stems, tiny windows, rounded like coachwork.
def _T(): return poly([(0, 1), (.585, 1), (.585, .725), (.425, .725), (.415, 0), (.165, 0), (.160, .725), (0, .725)], [.07, .07, .06, .03, .06, .06, .03, .06])
def _R():
    g = _join(poly([(0, 0), (.240, 0), (.245, 1), (0, 1)], [.06, .05, .02, .07]), rrect(.10, .385, .440, .615, (.02, .29, .29, .02)), poly([(.19, .46), (.44, .50), (.580, 0), (.315, 0)], [.02, .02, .06, .06]))
    return g - rrect(.225, .605, .110, .165, .05)
def _A(): return poly([(0, 0), (.150, 1), (.470, 1), (.620, 0), (.380, 0), (.360, .17), (.260, .17), (.240, 0)], [.06, .10, .10, .06, .05, .03, .03, .05]) - poly([(.257, .375), (.363, .375), (.328, .67), (.292, .67)], .02)
def _F(): return poly([(0, 0), (.240, 0), (.240, .340), (.425, .340), (.425, .575), (.240, .575), (.240, .735), (.480, .735), (.480, 1), (0, 1)], [.06, .06, .03, .06, .06, .03, .03, .06, .07, .07])
def _I(): return rrect(0, 0, .285, 1, .075)


def _wheel(a, x, y, r, line=.028):
    a.add(ell(x, y, r), "coal", shade=r * .16, line=line); a.add(ell(x, y, r * .52), "chrome", shade=r * .12, line=line * .75); a.mark(ell(x, y, r * .15), "slate")
    a.mark(pie(x, y, r * .86, 112, 152) - ell(x, y, r * .70), "white", .5)


def _otto_c(a, cx, cy, R, drop, line=.034, look=(-.22, .06)):
    """The last letter is Otto, tucked into his shell at the head of the queue, looking back at what he has done."""
    t0, t1 = -50, 36; span = 360 + t0 - t1; c = (cx, cy); q = lambda x, y: (cx + R * x, cy + R * y); inner = lambda k: R * (.41 + .10 * k)
    P = [_at(R * (1 - .012 * math.sin(math.radians(t))), t, c) for t in np.linspace(t1, 360 + t0, 70)]
    Q = [_at(inner(1 - (t - t1) / span), t, (cx - R * .03, cy)) for t in np.linspace(360 + t0 + 8, t1 - 4, 60)]
    g = _fix(Polygon(P + Q)).buffer(-R * .065).buffer(R * .065); S = _join(*[move(g, drop[0] * t, drop[1] * t) for t in np.linspace(0, 1, 9)])
    a.add(_filled(_join(S, ell(cx, cy, R * .74))), "ink", shade=False, line=False); a.add(S, "#9c2f4e", shade=False, line=line * .8)
    bx, by, rb = cx - R * .10, cy + R * .02, R * .36; b = ell(bx, by, rb, rb * .98); a.mark(b, "#8c2f4d")                  # the inner whorl lies in the dark: the C stays a C
    W = [(bx + rb * (.06 + .82 * k ** .9) * math.cos(.35 + k * 8.0), by + rb * (.06 + .80 * k ** .9) * math.sin(.35 + k * 8.0)) for k in np.linspace(0, 1, 60)]
    a.mark(stroke(W, [rb * (.10 + .16 * k) for k in np.linspace(0, 1, 60)], smooth=False) & b, "#c9555a"); a.mark(_crescent(b, R * .05, -R * .07), "#5f1f46", .85); a.mark(_crescent(b, -R * .10, R * .05), "ink", .55)
    a.add(g, "shell", shade=False, line=False); K = np.linspace(0, 1, 60)
    band = lambda k, d: _at((inner(k) + R) / 2 + R * d, 360 + t0 + 4 - k * (span + 10), c)
    a.mark(stroke([band(k, .02) for k in K], [R * (.28 - .13 * k) for k in K], smooth=False) & g, "#ffbe85"); a.mark(stroke([band(k, .035) for k in K], [R * (.095 - .045 * k) for k in K], smooth=False) & g, "#ffe2bd")
    a.mark(_crescent(g, -R * .07, R * .10), shadow("shell", 1.1), .85)
    a.mark(_arc(cx, cy, R * .885, 112, 156, [R * .02, R * .085, R * .02]), "white", .95); a.mark(ell(*_at(R * .89, 101, c), R * .036), "white", .95); _edge(a, g, line)
    E = ((*q(.50, .17), R * .285), (*q(.955, .09), R * .325))
    for st in (((.06, -.16), (.20, -.15), (.36, -.06)), ((.20, -.31), (.48, -.33), (.76, -.16))): a.add(stroke([q(*p) for p in st], [R * .17, R * .15, R * .15]), "snail", shade=R * .03, line=line * .8)
    for x, y, r in E:
        a.add(ell(x, y, r, r * 1.05), "white", shade=r * .20, line=line); px, py = look
        a.mark(ell(x + r * px, y + r * py, r * .50, r * .58), "ink"); a.mark(ell(x + r * (px - .17), y + r * (py + .22), r * .18), "white"); a.mark(ell(x + r * (px + .2), y + r * (py - .22), r * .09), "white", .9)


def _there_was(a, x, y, w, h, rot, size, line=.034, arrow="down", shift=0.):
    """Highway sign, with the arrow pointing at the problem."""
    r = lambda g: turn(g, rot, (x, y)); p = rrect(x - w / 2, y - h / 2, w, h, h * .15); e = h * .050
    a.add(r(p), "sign_green", shade=False, line=line); a.mark(_crescent(r(p), -h * .03, h * .045), shadow("sign_green", 1.1)); a.mark(r(p.buffer(-e) - p.buffer(-e * 2.1)), "white"); _edge(a, r(p), line)
    t = letters("There Was", 0, 0, 1, "Overpass", "left"); k = size / letters("T", 0, 0, 1, "Overpass", "left").bounds[3]; t = grow(move(t, -t.bounds[0]), k).buffer(size * .012); tw = t.bounds[2]
    aw = size * .84 if arrow else 0; gap = size * .44 if arrow else 0; x0 = x - (tw + gap + aw) / 2 + shift
    a.mark(r(move(t, x0, y - size / 2)), "white")
    if arrow:
        c = x0 + tw + gap + aw / 2; u = size * .5; g = poly([(-u * .30, u), (u * .30, u), (u * .30, u * .02), (u * .84, u * .02), (0, -u), (-u * .84, u * .02), (-u * .30, u * .02)], u * .08)
        a.mark(r(move(turn(g, 90 if arrow == "right" else 0), c, y)), "sign_yellow")


def _die_cut(a, ink, white, drop=(.02, -.03)):
    """Ink and white border by hand, so that a seven-unit logo gets a line of its own weight."""
    p = a._p(); u = _filled(_fix(p.sil.buffer(ink * .9, 8).buffer(-ink * .9, 8)) | p.sil); sway = lambda g, k, f: _bend(g, lambda x, y: (x + k * math.sin(y * 2.3 + x * 1.1 + f), y + k * math.sin(x * 2.9 - y * .7 + f * 2)))
    thick = _join(u.buffer(ink, 12), move(u, *drop).buffer(ink, 12)); thick = sway(_filled(_fix(thick.buffer(ink * .62, 12).buffer(-ink * .62, 12)) | thick), .012, 1); p.plain = True
    rim = _join(u, move(u, *drop)).buffer(ink + white, 12); w = (ink + white) * .75
    p.ops[:0] = [("fill", _filled(rim.buffer(w, 12).buffer(-w, 12)), "white", 1.), ("fill", _filled(thick), "ink", 1.)]               # narrow notches in the border are closed


def _queue(H, tilt, hop, gap, x0, base, wide=1.):
    """T, R, A, F, F and I, nose to tail. Each is pushed forward until it nearly touches the one in front."""
    out = []
    for f, q, h in zip((_T, _R, _A, _F, _F, _I), tilt, hop):
        g = grow(f(), H * wide, H * h); g = turn(g, q, (g.centroid.x, 0)); g = move(g, 0, base - g.bounds[1])
        if out:
            prev = _join(*out); g = move(g, prev.bounds[2] + gap - g.bounds[0]); n = 0
            while prev.distance(move(g, -.006)) > gap and n < 60: g = move(g, -.006); n += 1
        out.append(g)
    dx = x0 - out[0].bounds[0]; return [move(g, dx) for g in out]


def _signal(a, g, line):
    """The I is a signal. It is red."""
    x0, y0, x1, y1 = g.bounds; h = y1 - y0; w = x1 - x0; c = g.centroid
    for i, col in enumerate(("red", "amber", "green")):
        x, y, r = c.x + (.5 - i * .5) * 0, y0 + h * (.795 - i * .285), w * .285
        a.mark(ell(x + r * .10, y - r * .16, r * 1.18), shadow("taxi", 2.0), .8); a.add(ell(x, y, r), col if i == 0 else mix(shadow(col, 1.3), "ink", .12), shade=r * .2, line=line * .7); a.mark(ell(x - r * .32, y + r * .36, r * .24), "white", .95 if i == 0 else .35)


def logo():
    a = Art("logo", bg="asphalt", wobble=1.2); H = 1.60; base = -1.40; drop = (.080, -.132); line = .034
    _there_was(a, -.17, .875, 4.74, 1.18, 2.6, .495)
    L = _queue(H, [3.5, -2.5, 1.5, -4, 3, -4.5], [1.0, .95, 1.05, .96, 1.03, 1.0], .082, -3.40, base, .91)
    _ink_letters(a, L, "#ffcf33", "#dd4f2c", drop=drop, line=line)
    T, A, I = L[0].bounds, L[2].bounds, L[5].bounds; R = H * .505
    a.add(rrect(T[0] - .035, T[3] - .415, .130, .265, .055), "red", shade=.028, line=.026); a.mark(ell(T[0] + .005, T[3] - .215, .020, .030), "white", .9)      # tail lamp: the back of the queue
    _signal(a, L[5], line); _otto_c(a, I[2] + .082 + R, base + R - .01, R, drop, line)
    for x in (A[0] + .200, A[2] - .200): _wheel(a, x, base - .005, .185)
    _die_cut(a, .074, .080)
    a.save()


def logo_small():
    """The same title on one line, for a corner of the screen."""
    a = Art("logo_small", bg="asphalt", wobble=.9); H = .81; base = -.385; drop = (.038, -.062); line = .021
    _there_was(a, -1.735, .030, 2.24, .68, 1.5, .268, line=.023, arrow=None, shift=-.050)
    L = _queue(H, [3, -2, 1.5, -3.5, 2.5, -4], [1.0, .97, 1.03, .97, 1.03, 1.0], .042, -.675, base, .95)
    _ink_letters(a, L, "#ffcf33", "#dd4f2c", drop=drop, line=line)
    A, I = L[2].bounds, L[5].bounds; R = H * .505
    _signal(a, L[5], line); _otto_c(a, I[2] + .040 + R, base + R - .005, R, drop, line)
    for x in (A[0] + .108, A[2] - .108): _wheel(a, x, base - .005, .099, .017)
    _die_cut(a, .047, .050, (.012, -.018))
    a.save()


def _crop(name, half=2.56):
    """Cut every part to the exact square, so the picture has no transparent rim, and redo the preview the way phones show it."""
    d = os.path.join(OUT, name); m = json.load(open(os.path.join(d, "meta.json"))); n = int(round(half * 2 * PPU)); flat = skia.Surface(n, n)
    for q in m["parts"]:
        f = os.path.join(d, q["name"] + ".png"); im = skia.Image.open(f); s = skia.Surface(n, n); cv = s.getCanvas(); cv.clear(0)
        x, y = (q["at"][0] + q["left"] + half) * PPU, (half - q["at"][1] - q["top"]) * PPU
        cv.drawImage(im, x, y, skia.SamplingOptions(skia.FilterMode.kLinear)); flat.getCanvas().drawImage(im, x, y, skia.SamplingOptions(skia.FilterMode.kLinear)); s.makeImageSnapshot().save(f, skia.kPNG)
        q.update(at=[0, 0], left=-half, top=half, w=half * 2, h=half * 2)
    json.dump(m, open(os.path.join(d, "meta.json"), "w"), indent=1)
    im = flat.makeImageSnapshot().withDefaultMipmaps(); o = skia.Surface(1180, 480); cv = o.getCanvas(); cv.clear(skia.ColorSetRGB(*[int(v * 255) for v in rgb("fog")])); x = 24; sm = skia.SamplingOptions(skia.FilterMode.kLinear, skia.MipmapMode.kLinear)
    for k, shape in ((432, 0), (180, 1), (180, 2), (96, 1), (48, 1), (48, 2), (32, 1)):
        r = skia.Rect.MakeXYWH(x, 240 - k / 2, k, k); cv.save()
        if shape: cv.clipRRect(skia.RRect.MakeRectXY(r, k * (.225 if shape == 1 else .5), k * (.225 if shape == 1 else .5)), True)
        cv.drawImageRect(im, r, sm); cv.restore(); x += k + 18
    o.makeImageSnapshot().save(os.path.join(PREVIEWS, name + ".png"), skia.kPNG)


def app_icon():
    """He looks up at the button. Lines are three times as heavy as in the game: this is seen at 48 pixels."""
    a = Art("app_icon", bg="teal", outer=.125, inner=.075, wobble=1.2); Y = "sign_yellow"; RD = "#ff4a4f"; S = "snail"; B = _box(-2.9, -2.9, 2.9, 2.9)
    with a.part("back", plain=True):
        _flat(a, B, "#17a79f"); _flat(a, move(_join(*[turn(pie(0, 0, 8, -7.5, 7.5), i * 30 + 15) for i in range(12)]), .60, .70) & B, "#3fc4b4")
    with a.part("button"):
        cx, cy, r = .66, .74, 1.36; t = lambda g: turn(g, -7, (cx, cy)); box = rrect(cx - 2.15, cy - 4.4, 5.4, 6.62, .62)
        a.add(t(box), Y, shade=False); a.mark(t(stroke([(-1.22, .55), (-1.22, 1.75), (-1.12, 2.20)], [.03, .13, .05])), "white", .9)
        a.add(t(ell(cx, cy, r * 1.32, r * 1.28)), "coal", shade=.14); a.mark(t(_arc(cx, cy, r * 1.17, 60, 200, [.02, .07, .02], n=20)), light("coal", 2), .9); a.add(t(ell(cx, cy, r * 1.06, r * 1.02)), "ink", shade=False, line=False)
        a.add(t(ell(cx, cy - r * .13, r * .98, r * .93)), shadow(RD, 1.6), shade=False, line=.04); a.add(t(ell(cx, cy + r * .06, r * .98, r * .91)), RD, shade=r * .13, line=.04)
        a.add(ell(1.86, -1.60, .20, .19), "steel", shade=.05, line=.06); a.mark(stroke([(1.74, -1.67), (1.98, -1.53)], .07), "ink")
        a.mark(t(_arc(cx, cy + r * .06, r * .70, 108, 162, [.10, .27, .27, .10], n=12)), "white", .92); a.mark(t(ell(cx - r * .085, cy + r * .755, r * .085)), "white", .92)
    with a.part("otto"):
        k, dx, dy = .84, -.62, -.44; q = lambda g: move(grow(g, k), dx, dy); look = (.21, .23)
        sx, sy, sr = -2.28, -2.42, 1.22                                                                                  # just enough shell to know him by
        a.add(ell(sx, sy, sr, sr * .96), "shell", shade=.16); P = [(sx + (.10 + .98 * v) * math.cos(1.5 + v * 7.4), sy + (.10 + .94 * v) * math.sin(1.5 + v * 7.4)) for v in np.linspace(0, 1, 60)]
        a.mark(stroke(P, [.10 + .30 * v for v in np.linspace(0, 1, 60)], smooth=False) & ell(sx, sy, sr, sr * .96), "#ffbe85"); _edge(a, ell(sx, sy, sr, sr * .96), .075)
        a.add(q(blob([(-2.15, -3.8), (-1.72, -2.45), (-1.22, -1.62), (-.45, -1.10), (.62, -1.06), (1.42, -1.55), (1.88, -2.35), (2.10, -3.8)])), S, shade=.16)
        a.mark(q(poly([(-.22, -1.02), (.34, -1.00), (.08, -.5)], .02)), "ink", clip=False)
        for x, y, x2, y2 in ((-.62, -1.74, -.80, -.78), (.82, -1.72, .96, -.70)): a.add(q(stroke([(x, y), (x2, y2)], .50, .46)), S, shade=.06)
        a.mark(q(ell(-.62, -2.00, .36, .25)), S); a.mark(q(ell(.84, -2.00, .36, .25)), S)
        for n, (x, y, r) in enumerate(((-.84, -.42, .94), (.94, -.30, 1.03))):
            a.add(q(ell(x, y, r, r * 1.04)), "white", shade=r * .14); px, py = x + r * (look[0] - .03 * (n * 2 - 1)), y + r * look[1]
            a.mark(q(ell(px, py, r * .57, r * .64)), "ink"); a.mark(q(ell(px - r * .20, py + r * .24, r * .205)), "white"); a.mark(q(ell(px + r * .22, py - r * .24, r * .10)), "white", .9)
        for x in (-.80, 1.08): a.mark(q(ell(x, -2.12, .28, .18)), "coral", .62)
        a.mark(q(stroke([(-.20, -1.98), (.02, -2.21), (.32, -2.20), (.52, -1.95)], [.05, .12, .12, .05])), "ink")
    a.save(preview=False); _crop("app_icon")


FX = [fx_puff_a, fx_puff_b, fx_puff_c, fx_dust, fx_spark, fx_star, fx_ring, fx_burst, fx_rays, fx_lines, fx_streak, fx_confetti_a, fx_confetti_b, fx_confetti_c,
      fx_leaf, fx_petal, fx_drop, fx_splat, fx_note_a, fx_note_b, fx_heart, fx_zzz, fx_exclaim, fx_question, fx_flake, fx_rain, fx_leaf_autumn, fx_bubble, fx_feather, fx_crumb]

if __name__ == "__main__":
    draw(*FX, *ROAD, *WORDS, *THINGS, logo, logo_small, app_icon, sheet="sheet_effects", cols=6)
