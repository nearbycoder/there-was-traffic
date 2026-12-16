"""The controller: its buttons as symbols, the whole thing as a picture, the signs for mouse, keys and fingers, and the glove that
reaches into the street when somebody plays with the sticks.

The symbols are icons like those in icons.py, but smaller still: 22 to 40 pixels, next to words, on signs, paper and the dark purple of
the interface. So a symbol is one shape and one letter. Yellow always means: this one. Run the file and look at
build/previews/sheet_controls_small.png, then at sheet_controls.png.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit")); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from inkkit import *
from inkkit import _fix, _paint, _spline
from icons import icon, over, arc, edge, glove as hand

LIT = "taxi"                                                        # what to press or where to push
LIGHT, LIGHT_LIP = "#f1f4fb", "#a9b4cb"                             # bumpers, triggers, keys
DARK, DARK_LIP, DARK_LIGHT = "#565c84", "#383c66", "#9aa1c8"        # sticks, Menu and View, the cross in the large picture


# ---- helpers --------------------------------------------------------------------------------------
def capital(c):
    """Our own fat capitals, one unit high and standing on (0, 0). The headline font clogs up at 22 pixels; these keep their holes open."""
    if c == "A": return poly([(-.50, 0), (-.175, 1), (.175, 1), (.50, 0), (.205, 0), (.155, .165), (-.155, .165), (-.205, 0)], [.06, .07, .07, .06, .06, .03, .03, .06]) - poly([(-.095, .375), (.095, .375), (.0, .715)], .025)
    if c == "B": return _fix(rrect(-.40, .46, .78, .54, (0, .20, .255, .07)) | rrect(-.40, 0, .84, .55, (.07, .275, .20, 0))) - rrect(-.120, .210, .265, .185, (.05, .09, .09, .05)) - rrect(-.120, .610, .225, .175, (.05, .085, .085, .05))
    if c == "X": return poly([(-.50, 0), (-.185, 0), (0, .30), (.185, 0), (.50, 0), (.185, .505), (.48, 1), (.175, 1), (0, .72), (-.175, 1), (-.48, 1), (-.185, .505)], [.07, .07, .02, .07, .07, .03, .07, .07, .02, .07, .07, .03])
    if c == "Y": return poly([(-.50, 1), (-.185, 1), (0, .66), (.185, 1), (.50, 1), (.145, .385), (.145, 0), (-.145, 0), (-.145, .385)], [.07, .07, .02, .07, .07, .05, .06, .06, .05])
    if c == "L": return poly([(-.33, 0), (.33, 0), (.33, .255), (-.045, .255), (-.045, 1), (-.33, 1)], [.07, .06, .06, .03, .07, .07])
    if c == "R": return _fix(rrect(-.40, .315, .795, .685, (0, .28, .30, .07)) | rrect(-.40, 0, .285, .6, (.07, .07, 0, 0)) | poly([(-.06, .42), (.135, 0), (.46, 0), (.215, .46)], [0, .06, .07, 0])) - rrect(-.120, .560, .240, .205, (.05, .095, .095, .05))
    if c == "T": return poly([(-.39, 1), (.39, 1), (.39, .745), (.143, .745), (.143, 0), (-.143, 0), (-.143, .745), (-.39, .745)], [.07, .07, .06, .03, .07, .07, .03, .06])


def word(s, x, y, h, gap=.10):
    """Capitals in a row, h high, the whole word centred on (x, y)."""
    out = []; at = 0
    for i, c in enumerate(s):
        g = capital(c); x0, _, x1, _ = g.bounds
        if s[i - 1:i + 1] == "LT": at -= .10                        # the T moves in over the foot of the L
        out.append(move(g, at - x0)); at += x1 - x0 + gap
    return move(grow(unary_union(out), h), x - (at - gap) / 2 * h, y - h / 2)


def gleam(a, cx, cy, r, a0, a1, w=.050, ry=None, color="white", alpha=.9):
    """The light on something round: a soft crescent from angle a0 to a1."""
    P = [math.radians(a0 + (a1 - a0) * i / 6) for i in range(7)]; a.mark(stroke([(cx + r * math.cos(t), cy + (ry or r) * math.sin(t)) for t in P], [w * .3, w * .8, w, w, w * .8, w * .3]), color, alpha)


def dome(a, color, lip, glyph, ink="white", rim=None, y=.030, light="white"):
    """A round button you want to press: a glossy cap, and below it a strip of its side. The glint keeps clear of the letter's corner."""
    c = ell(0, y, .420, .392); a.add(_fix(c | move(c, 0, -.075)), lip, shade=False); a.add(c, color, shade=.045, line=.028)
    if rim: a.mark(puff(glyph, .027) & puff(c, -.012), rim)
    a.mark(glyph, ink); gleam(a, 0, y, .352, 141, 182, .046, .326, light); a.mark(ell(-.122, y + .316, .023), light, .9)


def lip(a, g, color, side, depth, shade=.045):
    """A flat thing with a thickness, like the key of a keyboard."""
    a.add(_fix(unary_union([g, move(g, 0, -depth), move(g, 0, -depth / 2)])), side, shade=False); a.add(g, color, shade=shade, line=.028)


def head(x, y, deg, w=.19, d=.115):
    """A fat little arrow head. Its tip is at (x, y), and deg is where it points."""
    return move(turn(poly([(0, 0), (-d, w / 2), (-d, -w / 2)], [.030, .022, .022]), deg), x, y)


def heads(a, r, w=.19, d=.115, ry=None, color=LIT):
    """Four of them all around: this moves."""
    for i, (x, y) in enumerate(((1, 0), (0, 1), (-1, 0), (0, -1))): a.add(head(x * r, y * (ry or r), i * 90, w, d), color, shade=.018, line=False)


# ---- A B X Y --------------------------------------------------------------------------------------
GREEN, RED, BLUE, YELLOW = ("#2fa552", "#0d6b58", "white", "#0c6a52"), ("#ef404c", "#a10c5f", "white", "#b0104f"), ("#3580f2", "#4a35b4", "white", "#2c45bd"), ("#ffc62e", "#e0741c", "ink", None)          # cap, side, letter, rim of the letter


def _face(c, color, side, ink, rim):
    a = icon("pad_" + c.lower()); a.wob *= .6; dome(a, color, side, word(c, .012 if c == "B" else 0, .036, .505), ink, rim); a.save()


def pad_a(): _face("A", *GREEN)
def pad_b(): _face("B", *RED)
def pad_x(): _face("X", *BLUE)
def pad_y(): _face("Y", *YELLOW)


# ---- bumpers and triggers -------------------------------------------------------------------------
def _bumper(name, s):
    """Wide and flat, round on the outside."""
    a = icon(name); a.wob *= .6; F = (lambda g: g) if s < 0 else flip
    g = F(poly([(-.42, -.215), (.42, -.235), (.42, .275), (-.42, .235)], [.17, .085, .085, .33])); lip(a, g, LIGHT, LIGHT_LIP, .065)
    a.mark(word("LB" if s < 0 else "RB", -.012 * s, .008, .375, .09), "ink"); a.save()


def _trigger(name, s):
    """Tall, and its top curls outwards, like the real thing seen from the front."""
    a = icon(name); a.wob *= .6; F = (lambda g: g) if s < 0 else flip
    g = F(blob([(-.345, -.33), (-.13, -.375), (.20, -.375), (.410, -.33), (.435, -.10), (.37, .14), (.21, .33), (-.01, .435), (-.25, .475), (-.43, .43), (-.450, .31), (-.385, .18), (-.345, .02), (-.345, -.16)])); lip(a, g, LIGHT, LIGHT_LIP, .065)
    a.mark(F(stroke([(-.335, .345), (-.12, .345), (.09, .270), (.245, .135)], [.030, .046, .046, .022])), "#cfd7e8")          # the ridge where the finger lies
    a.mark(word("LT" if s < 0 else "RT", -.036 * s, -.140, .385, .075), "ink"); a.save()


def pad_lb(): _bumper("pad_lb", -1)
def pad_rb(): _bumper("pad_rb", 1)
def pad_lt(): _trigger("pad_lt", -1)
def pad_rt(): _trigger("pad_rt", 1)


# ---- sticks ---------------------------------------------------------------------------------------
def _stick(name, c):
    """Seen from above. The top is a dish, so its shadow lies on the side the light comes from. The cap takes the room, for the sake of its letter, and
    the arrow heads are flat and wide."""
    a = icon(name); a.seed = 3; a.wob *= .6; heads(a, .490, .29, .126)
    a.add(ell(0, 0, .330), DARK_LIP, shade=False); a.add(ell(0, .012, .318), DARK, shade=.03, line=False); gleam(a, 0, .012, .291, 102, 174, .026, color=DARK_LIGHT, alpha=1)
    d = ell(0, .012, .262); a.mark(d, "#747ca8"); a.mark(d - move(d, .020, -.028), "#444a72"); a.mark(word(c, .010 if c == "L" else .006, .012, .410), "white"); a.save()


def pad_ls(): _stick("pad_ls", "L")
def pad_rs(): _stick("pad_rs", "R")


# ---- the cross ------------------------------------------------------------------------------------
def _cross(name, lit=None):
    """lit: which arm, counted from the right and against the clock. All five have the same cross, so one can take the place of another. It is a little
    lighter than the other dark things: there is no white sign on it to carry it, and it has to stand out from the purple of the interface all the same."""
    a = icon(name); a.seed = 7; a.wob *= .6; w, r = .158, .42
    g = _fix(rrect(-r, -w, 2 * r, 2 * w, .075) | rrect(-w, -r, 2 * w, 2 * r, .075)).buffer(.030, 16).buffer(-.030, 16); lip(a, g, "#6d75a6", "#454b7a", .06, .03)          # inner corners rounded, or light and shadow end in little steps
    e = puff(g, -.030); a.mark(e - move(e, .020, -.022), "#9aa2d0")                        # an edge of light, or it looks like a hole
    for i in range(4):
        T = lambda q: turn(q, i * 90)
        if i != lit: a.mark(T(head(.350, 0, 0, .135, .085)), "#525a8c"); continue
        arm = T(poly([(.070, 0), (.170, -w), (r, -w), (r, w), (.170, w)], [.02, .03, .075, .075, .03])) & g; a.mark(_fix(move(arm, 0, -.06) - puff(g, .014)), "#d9821c"); a.add(arm, LIT, shade=.032, line=.026); a.mark(T(head(.378, 0, 0, .245, .170)), "ink")
    a.save()


def pad_dpad(): _cross("pad_dpad")
def pad_right(): _cross("pad_right", 0)
def pad_up(): _cross("pad_up", 1)
def pad_left(): _cross("pad_left", 2)
def pad_down(): _cross("pad_down", 3)


# ---- the two small ones in the middle -------------------------------------------------------------
# The window in front is solid and the one behind it only a corner: two outlines would be a blur at 22 pixels.
_front = rrect(-.140, -.250, .41, .360, .06); _back = rrect(-.286, -.075, .395, .331, .07) - rrect(-.204, -.5, 1, .674, .03)
WINDOWS = _fix(puff(puff(_back, -.018), .018) | _front); LINES = unary_union([rrect(-.255, y - .052, .51, .104, .042) for y in (-.185, 0, .185)])


def _small(name, glyph, x, y):
    """The light on these is not white, so that nothing competes with the sign."""
    a = icon(name); a.wob *= .6; dome(a, DARK, DARK_LIP, move(grow(glyph, .92), x, y), light=DARK_LIGHT); a.save()


def pad_menu(): _small("pad_menu", LINES, .010, .030)
def pad_view(): _small("pad_view", WINDOWS, .030, .022)


# ---- mouse and keys -------------------------------------------------------------------------------
SEAM = [(-.6, -.01), (-.30, .078), (0, .100), (.30, .078), (.6, -.01)]                        # between the buttons and the back of the mouse


def mouse(a, x, y, s, deg=0, lit=False, wheel=DARK):
    """Seen from above, s high. lit: the left button. The wheel is dark wherever something yellow has to be seen: a bright one looks like an eye."""
    T = lambda g: move(turn(grow(g, s), deg), x, y); h = [(0, .50), (.19, .478), (.320, .375), (.370, .16), (.362, -.11), (.300, -.35), (.165, -.472), (0, -.50)]
    body = blob(h + [(-u, v) for u, v in h[-2:0:-1]]); a.add(T(body), LIGHT, shade=.075 * s)
    if lit:                                                          # cut along the seam itself, or a thin yellow wedge comes out below the line
        left = body & _fix(Polygon(_spline(SEAM, False, 10) + [(.6, .7), (-.6, .7)])) & rrect(-1, -1, 1, 2, 0); a.mark(T(left), LIT); a.mark(T(stroke([(-.285, .20), (-.265, .315), (-.175, .405)], [.02, .052, .02])), "white", .9)
    lines = _fix(stroke(SEAM, .040 / s) | stroke([(0, .08), (0, .6)], .040 / s)); a.mark(T(lines & puff(body, .02)), "ink")
    w = T(rrect(-.062, .165, .124, .215, .062)); over(a, w, .026); a.add(w, wheel, shade=.02, line=False); edge(a, T(body))


def mouse_click():
    a = icon("mouse_click"); a.wob *= .6; mouse(a, 0, 0, .9, 7, True); a.save()


def mouse_move():
    """The mouse is as large as the arrow heads allow. Any larger, and they are specks at 24 pixels."""
    a = icon("mouse_move"); a.wob *= .6; heads(a, .455, .32, .150, .530); mouse(a, 0, 0, .64); a.save()


def key(a, x, y, w, h, glyph=None, depth=.055, r=.065):
    """A white key. x, y: the middle of its top."""
    lip(a, rrect(x - w / 2, y - h / 2, w, h, r), LIGHT, LIGHT_LIP, depth, .03)
    if glyph is not None: a.mark(move(glyph, x, y), "ink")


def key_arrows():
    a = icon("key_arrows"); a.wob *= .6
    for x, y, d in ((0, .17, 90), (-.315, -.17, 180), (0, -.17, -90), (.315, -.17, 0)): u, v = math.cos(math.radians(d)) * .070, math.sin(math.radians(d)) * .070; key(a, x, y, .275, .270, head(u, v, d, .196, .136))
    a.save()


def key_side(name, deg):
    """One of them alone, for the round buttons on the street."""
    a = icon(name); a.wob *= .6; u, v = math.cos(math.radians(deg)) * .17, math.sin(math.radians(deg)) * .17; key(a, 0, .045, .80, .72, head(u, v, deg, .46, .33), .100, .15); a.save()


def key_right(): key_side("key_right", 0)
def key_up(): key_side("key_up", 90)
def key_left(): key_side("key_left", 180)
def key_down(): key_side("key_down", -90)


def named(name, what, size=.43):
    """A key with its name on it, wide enough for that."""
    a = icon(name); a.wob *= .6; key(a, 0, .03, .88, .56, letters(what, 0, -size * .33, size, "Overpass"), .075, .12); a.save()


def key_tab(): named("key_tab", "Tab")


def key_esc(): named("key_esc", "Esc")


def key_space():
    """The long one at the bottom, with the sign for a space on it."""
    a = icon("key_space"); a.wob *= .6; key(a, 0, .03, .96, .50, _fix(rrect(-.31, -.115, .62, .085, .02) | rrect(-.31, -.115, .085, .205, .02) | rrect(.225, -.115, .085, .205, .02)), .075, .12); a.save()


# ---- fingers --------------------------------------------------------------------------------------
def shape_of(T):
    """The outline of the glove, for the contour between it and what it touches."""
    a = icon("_"); hand(a, T); return a._p().sil


def touch(a, T):
    over(a, shape_of(T), .05); hand(a, T)


def touch_tap():
    a = icon("touch_tap"); T = lambda g: move(grow(turn(g, 10), .90), .04, -.06); hand(a, T)
    for x0, y0, x1, y1 in ((-.305, .255, -.405, .30), (-.225, .400, -.285, .49), (-.02, .425, .01, .525), (.12, .330, .215, .40)): a.add(stroke([(x0, y0), (x1, y1)], .072), LIT, shade=False, line=False)
    a.save()


def touch_hold():
    """The ring fills up while the finger stays. It starts behind the hand, so that the yellow is one long piece with one end that moves; the rest is pale,
    because a dark one sinks into the interface."""
    a = icon("touch_hold"); T = lambda g: move(grow(turn(g, 10), .78), .085, -.13); c = T(Point(-.08, .345)).coords[0]; track, full = ring(*c, .276, .130), arc(*c, .276, 262, 66, .130)
    a.add(ell(*c, .342), DARK_LIP, shade=False, line=False); a.mark(track, "fog"); a.mark(puff(full, .026) & track, DARK_LIP); a.mark(full, LIT); touch(a, T); a.save()


def touch_sweep():
    """The trail starts thin where the finger came from and ends in an arrow head. The head covers the last 32 degrees of the arc and points along
    them, not along the end of the trail: only then do both barbs stick out equally."""
    a = icon("touch_sweep"); T = lambda g: move(grow(turn(g, -10), .80), -.01, -.12); c, r = (-.02, -.10), .46; at = lambda t: (c[0] + r * math.cos(math.radians(t)), c[1] + r * math.sin(math.radians(t)))
    tail = stroke([at(176 - 118 * i / 14) for i in range(15)], [.050 + .055 * i / 14 for i in range(15)]); tip = move(turn(poly([(0, 0), (-.270, .200), (-.245, 0), (-.270, -.200)], [.035, .035, .03, .035]), 24 + 16.5 - 90), *at(24))
    a.add(stroke([(.04, .20), (.19, .10)], .05), "ink", shade=False, line=False)          # between finger and arrow there would be specks of background
    a.add(_fix(tail | tip), LIT, shade=.024, line=False); touch(a, T); a.save()


# ---- three tabs: how do you play? -----------------------------------------------------------------
def ic_pad():
    """The little brother of pad_whole. The bumpers are taller than they should be, or they are gone at 28 pixels."""
    a = icon("ic_pad"); a.wob *= .8; g = both([(0, .150), (.10, .155), (.21, .195), (.315, .180), (.400, .105), (.445, -.02), (.462, -.17), (.450, -.30), (.385, -.385), (.300, -.375), (.235, -.290), (.175, -.215), (.09, -.195), (0, -.190)])
    for f in (lambda q: q, flip): a.add(f(poly([(.085, .0), (.090, .305), (.205, .330), (.350, .310), (.440, .190), (.445, .0)], [.02, .085, .13, .13, .08, .02])), LIGHT, shade=False)
    over(a, g, .030); a.add(g, "shell", shade=.055); c = (-.232, -.005); a.mark(rrect(c[0] - .128, c[1] - .046, .256, .092, .022) | rrect(c[0] - .046, c[1] - .128, .092, .256, .022), "ink")
    D = [(.232 + x, -.005 + y, k) for x, y, k in ((0, .100, "#ffcb33"), (0, -.100, "#3ccb62"), (-.100, 0, "#4a97ff"), (.100, 0, "#ff4a55"))]; a.mark(unary_union([ell(x, y, .072) for x, y, _ in D]), "ink")
    for x, y, k in D: a.mark(ell(x, y, .050), k)
    a.mark(stroke([(-.395, .030), (-.365, .105), (-.300, .145)], [.02, .042, .02]), "white", .9); a.save()


def ic_keys():
    a = icon("ic_keys"); lip(a, rrect(-.44, -.16, .58, .56, .10), LIGHT, LIGHT_LIP, .085, .04); a.mark(word("T", -.215, .135, .285), "ink"); mouse(a, .22, -.15, .60, -10, wheel="teal"); a.save()


def ic_touch():
    a = icon("ic_touch"); P = lambda g: turn(g, 7); a.add(P(rrect(-.36, -.43, .58, .88, .11)), "coal", shade=.04); a.add(P(rrect(-.295, -.31, .45, .66, .04)), "sky", shade=False, line=False)
    T = lambda g: move(grow(turn(g, 24), .66), .16, -.17); c = T(Point(-.08, .345)).coords[0]; a.mark(ring(*c, .155, .050), "white"); touch(a, T); a.save()


# ---- the whole thing ------------------------------------------------------------------------------
def both(h):
    """A closed curve from its right half, listed from the top middle to the bottom middle."""
    return blob(h + [(-x, y) for x, y in h[-2:0:-1]])


def pad_whole():
    """Built by somebody who likes snails: the grips are wound like a shell, and there is a shell in the middle as well."""
    a = Art("pad_whole", bg="cream"); C, B = "shell", "#ffbe85"; sides = ((-1, flip), (1, lambda g: g))
    def spot(name, x, y): a.anchor(name, *a._warp(np.array([[x, y]], float), a.seed, a.wob)[0])           # the wobble moves the drawing a little, and the anchors with it
    g = both([(0, .535), (.34, .560), (.70, .645), (1.03, .640), (1.30, .475), (1.455, .17), (1.535, -.20), (1.54, -.56), (1.43, -.87), (1.20, -.985), (.965, -.91), (.80, -.750), (.60, -.665), (.30, -.640), (0, -.635)])
    for s, F in sides:                                               # triggers, then bumpers, then the body in front of them. Each word sits in the middle of the white one can see
        t = F(blob([(.60, .62), (.615, .84), (.70, .995), (.875, 1.085), (1.10, 1.135), (1.28, 1.115), (1.325, 1.00), (1.27, .83), (1.24, .62)])); a.add(t, LIGHT, shade=.05); a.mark(word("LT" if s < 0 else "RT", s * 1.045, 1.005, .128, .09), "ink")
        b = F(poly([(.42, .45), (.42, .815), (.74, .900), (1.10, .855), (1.36, .640), (1.40, .40), (1.10, .40)], [.05, .085, .5, .42, .16, .05, .05])); over(a, b, .040); a.add(b, LIGHT, shade=.05); a.mark(turn(word("LB" if s < 0 else "RB", s * .780, .785, .128, .09), 3.5 * s, (s * .780, .785)), "ink")
        spot("lt" if s < 0 else "rt", s * 1.045, 1.005); spot("lb" if s < 0 else "rb", s * .780, .785)
    over(a, g, .046); a.add(g, C, shade=False, line=False); dark = g - move(g, -.070, .095); a.mark(dark, shadow(C))
    for s, F in sides:                                               # one whorl on each grip, like one stroke of a brush. It ends in a point before the edge, so that the grips stay calm
        P = []; W = []
        for i in range(60): t = i / 59; u = math.radians(-110 + t * 322); r = .028 + .335 * t ** 1.06; P.append((1.180 + math.cos(u) * r * .92, -.545 + math.sin(u) * r)); W.append((.038 + .135 * t) * min(1, max(.10, (1 - t) / .42)))
        b = F(stroke(P, W, smooth=False)); a.mark(b, B); a.mark(b & dark, mix(B, shadow(C), .42))
    edge(a, g); a.mark(stroke([(-1.265, .27), (-1.175, .415), (-1.03, .520), (-.84, .555)], [.02, .055, .055, .02]), "white", .9); a.mark(ell(-.735, .552, .027), "white", .9)

    def well(x, y, r=.276): a.add(ell(x, y, r), shadow(C, 1.6), shade=False, line=.024); a.mark(ell(x + .012, y - .030, r - .030) & ell(x, y, r - .012), shadow(C, .9))
    def stick(name, x, y):
        well(x, y); a.add(ell(x, y - .020, .214), DARK_LIP, shade=False); y += .020; a.add(ell(x, y, .210, .204), DARK, shade=.03); gleam(a, x, y, .180, 102, 174, .027, color=DARK_LIGHT, alpha=1)
        d = ell(x, y, .145); a.mark(d, "#747ca8"); a.mark(d - move(d, .018, -.026), "#444a72"); spot(name, x, y)
    stick("ls", -.890, .165); stick("rs", .390, -.300)
    x, y = -.390, -.300; well(x, y); q = move(_fix(rrect(-.204, -.074, .408, .148, .040) | rrect(-.074, -.204, .148, .408, .040)), x, y + .014); a.add(_fix(q | move(q, 0, -.038)), DARK_LIP, shade=False); a.add(q, DARK, shade=.02); spot("dpad", x, y + .014)
    for i in range(4): a.mark(move(turn(head(.173, 0, 0, .076, .048), i * 90), x, y + .014), "#454a74")
    for c, dx, dy, color, side, ink, rim in (("Y", 0, .240, *YELLOW), ("X", -.240, 0, *BLUE), ("B", .240, 0, *RED), ("A", 0, -.240, *GREEN)):
        x, y = .895 + dx, .178 + dy; u = ell(x, y, .150, .143); v = _fix(u | move(u, 0, -.046)); a.mark(puff(v, .030), "ink"); a.add(v, side, shade=False, line=False); a.add(u, color, shade=.022, line=.020); w = word(c, x, y, .178); spot(c.lower(), x, y)
        if rim: a.mark(puff(w, .011), rim)
        a.mark(w, ink); gleam(a, x, y, .124, 138, 182, .022, .118)
    for x, name in ((-.262, "view"), (.262, "menu")): a.add(ell(x, .125, .094), DARK, shade=.02, line=.024); a.mark(move(grow(WINDOWS if x < 0 else LINES, .235), x, .125), "white"); spot(name, x, .125)
    y = .315; a.mark(ell(0, y, .182), "#ffd9a0", .55); a.add(ell(0, y, .150), "cream", shade=.022, line=.024); T = [i / 47 for i in range(48)]; U = [(math.radians(250 - t * 640), .008 + .098 * t) for t in T]
    a.mark(stroke([(math.cos(u) * r, y - .002 + math.sin(u) * r) for u, r in U], [.020 + .016 * t for t in T], smooth=False), "#ee6a38")
    a.save()


# ---- the glove in the street ----------------------------------------------------------------------
def melt(g, r):
    """Rounds every corner, inside and out, so that fingers grow out of the hand."""
    return g.buffer(r, 16).buffer(-2 * r, 16).buffer(r, 16)


def glove():
    """The hand of ic_hand, grown up: it wanders over the road, dives and grabs, and for the mouse it also points. All poses share wrist, hem and cuff, so only the
    fingers move. The anchor "tip" is the end of the finger that points."""
    a = Art("glove", bg="asphalt", poses=True, outer=.060); W, S = "white", shadow("white", 1.6); T = lambda g: turn(move(g, 0, .075), 7)
    for pose in ("open", "grab", "point"):
        with a.part(pose):
            c = poly([(-.235, -.33), (.260, -.33), (.315, -.565), (-.290, -.565)], [.03, .03, .075, .075]); a.add(T(c), "blue", shade=.05); a.mark(T(rrect(-.5, -.466, 1, .042, 0) & puff(c, -.012)), "#8fc0ff"); a.add(T(ell(.202, -.502, .040)), "gold", shade=.012, line=.020)
            if pose == "open":
                palm = blob([(-.225, -.33), (-.275, -.16), (-.300, .02), (-.260, .14), (-.06, .200), (.14, .19), (.285, .10), (.325, -.05), (.290, -.22), (.245, -.33), (.0, -.35)])
                F = [([(-.14, -.16), (-.305, -.085), (-.425, .040), (-.485, .165)], [.24, .214, .202, .190]), ([(-.185, .04), (-.252, .27), (-.312, .455)], [.182, .188, .182]), ([(-.055, .08), (-.078, .35), (-.097, .580)], [.184, .192, .184]),
                     ([(.090, .07), (.130, .33), (.166, .548)], [.184, .190, .180]), ([(.225, .0), (.315, .200), (.394, .362)], [.178, .178, .170])]
                a.add(T(melt(unary_union([palm] + [stroke(P, w) for P, w in F]), .013)), W, shade=.055); a.mark(T(stroke([(-.238, .015), (-.208, -.06), (-.228, -.135)], [.010, .026, .010])), S)
                darts = ((-.130, .080, -.104, -.100), (.014, .080, .010, -.100), (.158, .080, .126, -.100))
            elif pose == "point":
                X = [(.056, .222, .204), (.216, .180, .196), (.350, .094, .176)]                                         # the three that stay in the fist: x, how far up, width
                palm = blob([(-.225, -.33), (-.280, -.17), (-.280, -.03), (-.195, .10), (-.06, .18), (.14, .17), (.350, .07), (.380, -.07), (.316, -.22), (.245, -.33), (.0, -.35)])
                finger = stroke([(-.128, -.12), (-.158, .22), (-.178, .565)], [.250, .212, .200]); thumb = stroke([(-.14, -.17), (-.300, -.105), (-.412, .000), (-.462, .112)], [.23, .208, .194, .180])
                a.add(T(melt(unary_union([palm, thumb, finger] + [stroke([(x * .94, .0), (x, y)], w) for x, y, w in X]), .016)), W, shade=.055)
                for x, y in ((-.048, .324), (.137, .278), (.294, .190)): a.mark(T(stroke([(x + .004, y + .09), (x, y - .08), (x * .97, y - .22)], [.062, .038, .014])), "ink")
                for x, y, w in X: a.mark(T(stroke([(x * .95 - .052, y - .165), (x * .95, y - .139), (x * .95 + .052, y - .165)], [.012, .030, .012])), S)
                darts = ((-.112, -.075, -.090, -.195), (.012, -.075, .010, -.195), (.136, -.075, .110, -.195)); a.anchor("tip", *T(Point(-.180, .665)).coords[0])
            else:
                X = [(-.238, .190, .212), (-.076, .230, .208), (.090, .224, .206), (.250, .174, .196)]                    # knuckles: x, how far up, width
                palm = blob([(-.225, -.33), (-.290, -.17), (-.325, .02), (-.28, .14), (-.06, .18), (.14, .17), (.325, .10), (.360, -.06), (.305, -.22), (.245, -.33), (.0, -.35)])
                a.add(T(stroke([(-.16, -.19), (-.345, -.130), (-.452, -.015), (-.440, .112)], [.23, .214, .200, .190])), W, shade=.05)
                fist = T(melt(unary_union([palm] + [stroke([(x * .94, .0), (x, y)], w) for x, y, w in X]), .012)); over(a, fist, .046); a.add(fist, W, shade=.055)          # one even line between thumb and fist
                for (x0, y0, w0), (x1, y1, w1) in zip(X, X[1:]): x = (x0 + w0 / 2 + x1 - w1 / 2) / 2; y = min(y0 + w0 / 2, y1 + w1 / 2); a.mark(T(stroke([(x, y + .03), (x, y - .07), (x * .97, y - .20)], [.056, .038, .014])), "ink")
                for x, y, w in X: a.mark(T(stroke([(x * .95 - .060, .030), (x * .95, .056), (x * .95 + .060, .030)], [.014, .034, .014])), S)
                darts = ((-.112, -.030, -.090, -.165), (.012, -.030, .010, -.165), (.136, -.030, .110, -.165))
            for x0, y0, x1, y1 in darts: a.mark(T(stroke([(x0, y0), (x1, y1)], [.042, .016])), "ink")
            a.add(T(rrect(-.265, -.405, .555, .125, .058)), W, shade=.035); a.mark(T(unary_union([stroke([(x, -.322), (x, -.364)], .018) for x in (-.16, .02, .19)])), S)
    a.save()


SMALL = [pad_a, pad_b, pad_x, pad_y, pad_lb, pad_rb, pad_lt, pad_rt, pad_ls, pad_rs, pad_dpad, pad_up, pad_right, pad_down, pad_left, pad_menu, pad_view,
         ic_pad, ic_keys, ic_touch, mouse_click, mouse_move, key_arrows, key_up, key_right, key_down, key_left, key_tab, key_esc, key_space, touch_tap, touch_hold, touch_sweep]
ALL = [*SMALL, pad_whole, glove]


# ---- judging --------------------------------------------------------------------------------------
def judge(names, out, big=196, cols=8):
    """Every symbol large, then at 40, 28 and 22 pixels on the colours it is used on."""
    import skia
    grounds = ("sign_green", "sign_yellow", "sign_blue", "cream", "#3d2d63"); f = skia.Font(skia.Typeface.MakeFromFile(os.path.join(FONTS, "Overpass-Bold.ttf")), 15); smp = skia.SamplingOptions(skia.FilterMode.kLinear, skia.MipmapMode.kLinear)
    names = [n for n in names if os.path.exists(os.path.join(OUT, n, "main.png"))]; w = big + 24; h = w + 128 + 24
    s = skia.Surface(cols * w, -(-len(names) // cols) * h); cv = s.getCanvas(); cv.clear(_paint("asphalt").getColor())
    for i, n in enumerate(names):
        x, y = i % cols * w, i // cols * h; p = json.load(open(os.path.join(OUT, n, "meta.json")))["parts"][0]; im = skia.Image.open(os.path.join(OUT, n, "main.png")).withDefaultMipmaps()
        def put(cx, cy, size): cv.drawImageRect(im, skia.Rect.MakeXYWH(cx + p["left"] * size, cy - p["top"] * size, p["w"] * size, p["h"] * size), smp)
        put(x + w / 2, y + w / 2, big)
        for j, c in enumerate(grounds):
            cx = x + (j + .5) * w / len(grounds); cv.drawRect(skia.Rect.MakeXYWH(x + j * w / len(grounds), y + w, w / len(grounds), 128), _paint(c))
            for cy, size in ((26, 40), (70, 28), (106, 22)): put(round(cx), y + w + cy, size)
        cv.drawRect(skia.Rect.MakeXYWH(x, y + w + 128, w, 24), _paint("ink")); cv.drawString(n, x + 8, y + w + 145, f, _paint("white")); cv.drawRect(skia.Rect.MakeXYWH(x, y, 1, h), _paint("ink", .35))
    s.makeImageSnapshot().save(os.path.join(PREVIEWS, out + ".png"), skia.kPNG)


if __name__ == "__main__":
    draw(*ALL, sheet="sheet_controls", cols=8)
    judge([b.__name__ for b in SMALL], "sheet_controls_small")
