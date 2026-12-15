"""
inkkit - draws the game's 2D cartoon art in code, in one consistent hand-inked style.

    art/.venv/bin/python art/src/highway.py             # draw everything in the file
    art/.venv/bin/python art/src/highway.py taxi van    # only these

You place shapes; the kit does what an inker does: a thick outer contour that is heavier at the lower right, thinner
inner lines, a cool hue-shifted cel shadow at the lower right, a glossy highlight at the upper left, and a slight
wobble so that nothing looks like clip art.

    from inkkit import *

    def taxi():
        a = Art("taxi")                                   # x to the right, y UP. (0,0) is where it touches the ground.
        with a.part("wheel", at=(-.62, .24)):             # a separate sprite, so the game can spin it
            a.add(ell(0, 0, .24), "coal")
            a.add(ell(0, 0, .12), "fog")
        with a.part("body"):
            a.add(rrect(-1.05, .22, 2.1, .62, .2), "taxi")
            a.mark(rrect(-.9, .46, 1.8, .1, .02), "ink")
        a.anchor("cargo", -.7, .9)
        a.save()

    draw(taxi)

Sizes: 1 unit is about as tall as a small car without its roof. A taxi is 2.1 long and 1.3 tall, a cargo item fits in
0.8 x 0.8. The smallest thing worth drawing is .03 wide: on screen one unit is 80 to 130 pixels.

SHAPES (all return shapely geometry: combine them with | union, - cut away, & overlap)
    rrect(x, y, w, h, r)            rounded box from its lower left corner; r may be (lower left, lower right, upper right, upper left)
    ell(cx, cy, rx, ry=None, rot=0) ellipse
    poly([(x,y)...], r=.04)         polygon with rounded corners (r may be a list, one per corner)
    blob([(x,y)...])                smooth closed curve through the points: the best tool for anything alive
    stroke([(x,y)...], w, w2=None)  thick smooth line; w and w2 are the widths at the two ends, w may be a list
    ring(cx, cy, r, w)  pie(cx, cy, r, a0, a1)  star(cx, cy, n, r1, r2, rot=0, r=.02)  heart(cx, cy, s)  drop(cx, cy, s)
    letters("TAXI", x, y, size, font="Lilita", align="center")
    move(g, dx, dy)  turn(g, deg, about=(0,0))  grow(g, sx, sy=None, about=(0,0))  flip(g, x=0)  puff(g, d)  (puff = fatter or thinner)

DRAWING (inside `with a.part(name)`, or directly for single-sprite art)
    a.add(shape, color, shade=None, shine=None, line=None, ink=None)
          shade: True/False or a depth in units.  shine: True/False.  line: False for no outline of its own, or a width.
    a.mark(shape, color, alpha=1, clip=True)   flat detail on top (decals, glints, stripes): no outline, cut to what is below
    a.line([(x,y)...], w=.028, color="ink")    a drawn detail line, tapered at the ends
    a.cut(shape)                               a hole through this part, e.g. a window the driver looks out of
    a.group(): shapes added inside share one shadow and one inner line, for things built from overlapping pieces

PARTS
    with a.part("lid", at=(x,y), also=[(x,y)...], spin="wheel"|"lid"|"prop"|"bob"|None, lit=False, text=False, z=0):
          `at` is the pivot; shapes inside are drawn relative to it. Parts are stacked in the order you make them.
          also=... repeats the same sprite at more places (the second wheel).
          lit=True: only visible after dark, and never dimmed (glowing windows, lamps, neon).
          hue=True: the game may turn this part's colours around the colour wheel, so one drawing gives many liveries. Draw it in
          one strong colour (red, blue or green work best); greys, creams and ink stay as they are.
          text=True: the game keeps this part unmirrored when the thing faces the other way (signs with words on them).
    a.anchor("driver", x, y, scale)            a named spot for the game: driver, cargo, smoke, hat, hand...
    a.glow(x, y, r, color, power=1, kind="spot"|"beam")   soft light the game adds after dark
    a.sticker = True                           white border outside the ink, so that loot pops from any background

save() writes build/art/<name>/*.png + meta.json, and a preview in build/previews/<name>.png: large, then at game size
by day and by night on the art's background colour (Art(..., bg="asphalt")).
"""
import json, math, os, sys
import numpy as np
import skia
import shapely
from shapely import affinity
from shapely.geometry import Polygon, MultiPolygon, LineString, Point, GeometryCollection, box as _sbox
from shapely.ops import unary_union
from contextlib import contextmanager

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
OUT = os.environ.get("INK_OUT", os.path.join(ROOT, "build", "art"))
PREVIEWS = os.environ.get("INK_PREVIEWS", os.path.join(ROOT, "build", "previews"))
FONTS = os.path.join(ROOT, "art", "fonts")
PPU = 200                       # pixels per unit in the finished sprites
TAU = 2 * math.pi

PAL = {
    "ink": "#2b1a3f", "white": "#fffdf6", "cream": "#fff1d2", "paper": "#f7ead0",
    "fog": "#dde1ee", "stone": "#aab0c6", "slate": "#737a98", "coal": "#4a4e6b", "night": "#2f3156",
    "red": "#f2434b", "coral": "#ff7460", "orange": "#ff9332", "amber": "#ffb72b", "taxi": "#ffd035", "butter": "#ffe993",
    "lime": "#b9e64c", "green": "#62c850", "leaf": "#3fa956", "pine": "#1f7d60", "mint": "#86e6c6", "teal": "#22b3aa",
    "sky": "#74ccff", "blue": "#3d86f4", "navy": "#34509f", "indigo": "#5d52d6", "grape": "#8d5ae6", "lilac": "#c8adff",
    "pink": "#ff98c6", "rose": "#f2548f", "skin": "#ffd7ae", "brown": "#a8683d", "cocoa": "#734734", "tan": "#e6b87f", "sand": "#f8dfab",
    "gold": "#ffc83a", "chrome": "#e4ebf5", "steel": "#a9b4cb", "iron": "#676d8a", "glass": "#b5ecff", "glass_dark": "#3f5f95",
    # cast
    "snail": "#ffd9ad", "shell": "#f47d4a", "lettuce": "#9ddc4a", "lettuce_dark": "#57ad45",
    # ground (no ink on these: the background stays quiet)
    "asphalt": "#6d7391", "asphalt_dark": "#5f6583", "bike": "#4fb8a4", "bike_dark": "#42a794", "ballast": "#a8978f", "water": "#48b9dc",
    "water_dark": "#2f9ccb", "runway": "#8f96ad", "space": "#2c2463", "space_light": "#5a3fa6", "paving": "#d9cfc4", "paving_dark": "#c6b9b0",
    "grass": "#8bd05c", "grass_dark": "#6fb94f",
    # signs
    "sign_green": "#12855f", "sign_yellow": "#ffc93b", "sign_red": "#ea3d47", "sign_blue": "#2a78d0", "sign_brown": "#8a5630",
}


# ---- colour ---------------------------------------------------------------------------------------
def rgb(c):
    if isinstance(c, str):
        h = PAL.get(c, c)
        if not h.startswith("#"): raise KeyError(f"unknown colour {c!r}")
        return tuple(int(h[i:i + 2], 16) / 255 for i in (1, 3, 5))
    return tuple(float(x) for x in c[:3])


def _oklch(c):
    r, g, b = [(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4) for x in rgb(c)]
    l = (.4122214708 * r + .5363325363 * g + .0514459929 * b) ** (1 / 3); m = (.2119034982 * r + .6806995451 * g + .1073969566 * b) ** (1 / 3)
    s = (.0883024619 * r + .2817188376 * g + .6299787005 * b) ** (1 / 3)
    L = .2104542553 * l + .7936177850 * m - .0040720468 * s; a = 1.9779984951 * l - 2.4285922050 * m + .4505937099 * s
    b_ = .0259040371 * l + .7827717662 * m - .8086757660 * s
    return L, math.hypot(a, b_), math.degrees(math.atan2(b_, a)) % 360


def _unlch(L, C, H):
    for _ in range(24):                                         # pull chroma in until the colour fits the screen
        a, b = C * math.cos(math.radians(H)), C * math.sin(math.radians(H))
        l = (L + .3963377774 * a + .2158037573 * b) ** 3; m = (L - .1055613458 * a - .0638541728 * b) ** 3; s = (L - .0894841775 * a - 1.2914855480 * b) ** 3
        v = (4.0767416621 * l - 3.3077115913 * m + .2309699292 * s, -1.2684380046 * l + 2.6097574011 * m - .3413193965 * s, -.0041960863 * l - .7034186147 * m + 1.7076147010 * s)
        if max(v) <= 1.002 and min(v) >= -.002: break
        C *= .93
    return tuple(max(0., min(1., (12.92 * x if x <= .0031308 else 1.055 * max(x, 0) ** (1 / 2.4) - .055))) for x in v)


def _toward(h, target, most):
    d = (target - h + 180) % 360 - 180
    return (h + max(-most, min(most, d))) % 360


def shadow(c, k=1.):
    """Cartoon shadow: darker and turned toward violet, the way painters do it. k scales the strength."""
    L, C, H = _oklch(c)
    if C < .03: return _unlch(L - .105 * k, max(C, .035), 295)
    return _unlch(max(.12, L - (.10 + .03 * (L > .8)) * k), C * 1.04, _toward(H, 300, 24 * k))


def light(c, k=1.):
    """Lighter and turned toward sunlight."""
    L, C, H = _oklch(c)
    return _unlch(min(.985, L + .085 * k), C * (1 - .18 * k), _toward(H, 100, 12 * k) if C > .02 else 95)


def mix(a, b, k):
    a, b = rgb(a), rgb(b)
    return tuple(a[i] * (1 - k) + b[i] * k for i in range(3))


def _paint(c, alpha=1., aa=True):
    r, g, b = rgb(c)
    return skia.Paint(AntiAlias=aa, Color=skia.Color4f(r, g, b, alpha).toColor() if False else skia.ColorSetARGB(int(round(alpha * 255)), int(round(r * 255)), int(round(g * 255)), int(round(b * 255))))


# ---- shapes ---------------------------------------------------------------------------------------
def _spline(pts, closed, n=14):
    p = np.asarray(pts, float); m = len(p); out = []
    for i in range(m if closed else m - 1):
        p0 = p[(i - 1) % m] if closed or i > 0 else 2 * p[0] - p[1]
        p1, p2 = p[i], p[(i + 1) % m]
        p3 = p[(i + 2) % m] if closed or i + 2 < m else 2 * p[-1] - p[-2]
        # centripetal parametrisation: no loops or overshoot at sharp bends
        t0 = 0; t1 = t0 + max(np.linalg.norm(p1 - p0) ** .5, 1e-6); t2 = t1 + max(np.linalg.norm(p2 - p1) ** .5, 1e-6); t3 = t2 + max(np.linalg.norm(p3 - p2) ** .5, 1e-6)
        for t in np.linspace(t1, t2, n, endpoint=False):
            a1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1; a2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2; a3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3
            b1 = (t2 - t) / (t2 - t0) * a1 + (t - t0) / (t2 - t0) * a2; b2 = (t3 - t) / (t3 - t1) * a2 + (t - t1) / (t3 - t1) * a3
            out.append((t2 - t) / (t2 - t1) * b1 + (t - t1) / (t2 - t1) * b2)
    if not closed: out.append(p[-1])
    return out


def _fix(g):
    return g if g.is_valid else shapely.make_valid(g)


def ell(cx, cy, rx, ry=None, rot=0):
    g = affinity.scale(Point(0, 0).buffer(1, 40), rx, rx if ry is None else ry, origin=(0, 0))
    if rot: g = affinity.rotate(g, rot, origin=(0, 0))
    return affinity.translate(g, cx, cy)


def poly(pts, r=.04):
    """Polygon with rounded corners. r: one radius, or one per corner."""
    n = len(pts); rr = [r] * n if np.isscalar(r) else list(r)
    P = [np.array(p, float) for p in pts]; out = []
    for i in range(n):
        a, b, c = P[i - 1], P[i], P[(i + 1) % n]
        u, v = a - b, c - b; lu, lv = np.linalg.norm(u), np.linalg.norm(v)
        if lu < 1e-9 or lv < 1e-9: continue
        u, v = u / lu, v / lv
        ang = math.acos(max(-1, min(1, float(u @ v))))
        if rr[i] <= 0 or ang > math.pi - .02: out.append(b); continue
        t = min(rr[i] / math.tan(ang / 2), lu * .49, lv * .49); R = t * math.tan(ang / 2)
        c0 = b + (u + v) / np.linalg.norm(u + v) * (R / math.sin(ang / 2))
        s, e = b + u * t, b + v * t
        a0, a1 = math.atan2(*(s - c0)[::-1]), math.atan2(*(e - c0)[::-1])
        d = (a1 - a0 + math.pi) % TAU - math.pi; k = max(2, int(abs(d) / .12))
        out += [c0 + R * np.array([math.cos(a0 + d * j / k), math.sin(a0 + d * j / k)]) for j in range(k + 1)]
    return _fix(Polygon(out))


def rrect(x, y, w, h, r=.06):
    rr = (r,) * 4 if np.isscalar(r) else r
    return poly([(x, y), (x + w, y), (x + w, y + h), (x, y + h)], list(rr))


def blob(pts, n=14):
    return _fix(Polygon(_spline(pts, True, n)))


def stroke(pts, w, w2=None, closed=False, smooth=True, n=10):
    """Thick line through points. w: width, or a list of widths along the points; w2: width at the far end."""
    ctrl = np.asarray(pts, float)
    P = _spline(ctrl, closed, n) if smooth and len(ctrl) > 2 else [ctrl[0] + (ctrl[-1] - ctrl[0]) * t for t in np.linspace(0, 1, n)] if len(ctrl) == 2 else list(ctrl)
    k = np.linspace(0, 1, len(P))
    if np.isscalar(w): W = np.full(len(P), float(w)) if w2 is None else w + (w2 - w) * k
    else: W = np.interp(k, np.linspace(0, 1, len(w)), w)
    if np.ptp(W) < 1e-9:
        return _fix((Polygon(P).exterior if closed else LineString(P)).buffer(W[0] / 2, 12))
    discs = [Point(*p).buffer(max(q, .002) / 2, 10) for p, q in zip(P, W)]
    return _fix(unary_union([unary_union([a, b]).convex_hull for a, b in zip(discs, discs[1:] + ([discs[0]] if closed else []))]))


def ring(cx, cy, r, w): return ell(cx, cy, r + w / 2) - ell(cx, cy, r - w / 2)


def pie(cx, cy, r, a0, a1):
    k = max(3, int(abs(a1 - a0) / 5))
    return _fix(Polygon([(cx, cy)] + [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / k)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / k))) for i in range(k + 1)]))


def star(cx, cy, n, r1, r2, rot=0, r=.02):
    return poly([(cx + (r1 if i % 2 == 0 else r2) * math.cos(math.radians(90 + rot) + math.pi * i / n), cy + (r1 if i % 2 == 0 else r2) * math.sin(math.radians(90 + rot) + math.pi * i / n)) for i in range(2 * n)], r)


def heart(cx, cy, s):
    t = np.linspace(0, TAU, 60, endpoint=False)
    return affinity.translate(_fix(Polygon(np.stack([.0625 * s * 8 / 8 * 16 * np.sin(t) ** 3 / 2, s * (13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)) / 32 + .05 * s], 1))), cx, cy)


def drop(cx, cy, s):
    return blob([(cx, cy + s * .62), (cx + s * .16, cy + s * .22), (cx + s * .31, cy - s * .10), (cx + s * .20, cy - s * .36), (cx, cy - s * .44), (cx - s * .20, cy - s * .36), (cx - s * .31, cy - s * .10), (cx - s * .16, cy + s * .22)])


def move(g, dx, dy=0): return affinity.translate(g, dx, dy)
def turn(g, deg, about=(0, 0)): return affinity.rotate(g, deg, origin=about)
def grow(g, sx, sy=None, about=(0, 0)): return affinity.scale(g, sx, sx if sy is None else sy, origin=about)
def flip(g, x=0): return affinity.scale(g, -1, 1, origin=(x, 0))
def puff(g, d): return g.buffer(d, 12)
def shear(g, k, about=(0, 0)): return affinity.translate(affinity.affine_transform(affinity.translate(g, -about[0], -about[1]), [1, k, 0, 1, 0, 0]), *about)


_faces = {}
FONT_FILES = {"Lilita": "LilitaOne-Regular.ttf", "Overpass": "Overpass-Black.ttf", "OverpassBold": "Overpass-ExtraBold.ttf", "Mono": "OverpassMono-VF.ttf", "Bangers": "Bangers-Regular.ttf"}


def letters(s, x, y, size, font="Lilita", align="center", spacing=0):
    """Text as a shape. y is the baseline; size is the em height in units."""
    if font not in _faces: _faces[font] = skia.Typeface.MakeFromFile(os.path.join(FONTS, FONT_FILES.get(font, font)))
    f = skia.Font(_faces[font], 200); f.setSubpixel(True)
    ids = f.textToGlyphs(s); adv = f.getWidths(ids); k = size / 200; geoms = []; cx = 0
    for gid, w in zip(ids, adv):
        path = f.getPath(gid)
        if path is not None and not path.isEmpty():
            g = None; m = skia.PathMeasure(path, True)
            while True:
                L = m.getLength()
                if L > 0:
                    n = max(8, int(L / 3)); c = []
                    for i in range(n):
                        r = m.getPosTan(L * i / n)
                        q = r[0] if isinstance(r, (tuple, list)) else r
                        c.append((q.x(), -q.y()))
                    q = _fix(Polygon(c)); g = q if g is None else g.symmetric_difference(q)
                if not m.nextContour(): break
            if g is not None: geoms.append(affinity.translate(g, cx, 0))
        cx += w + spacing / k
    total = (cx - spacing / k) * k
    g = affinity.scale(unary_union(geoms), k, k, origin=(0, 0))
    return affinity.translate(g, x - {"left": 0, "center": total / 2, "right": total}[align], y)


def _polys(g):
    if g is None or g.is_empty: return []
    if isinstance(g, Polygon): return [g]
    if isinstance(g, (MultiPolygon, GeometryCollection)): return [q for p in g.geoms for q in _polys(p)]
    return []


# ---- the art object -------------------------------------------------------------------------------
class _Part:
    def __init__(self, name, at, spin, lit, text, z, plain, also=(), ink=None, hue=False):
        self.hue = hue; self.ink = ink; self.also = [tuple(q) for q in also]
        self.name, self.at, self.spin, self.lit, self.text, self.z, self.plain = name, at, spin, lit, text, z, plain
        self.ops = []; self.sil = None; self.holes = []


class Art:
    OUTER, INNER = .050, .026

    def __init__(self, name, bg="asphalt", sticker=False, seed=None, wobble=1., outer=None, inner=None, poses=False):
        """poses=True: the parts are alternatives (idle, wow), never shown together; the preview puts them side by side."""
        self.name, self.bg, self.sticker, self.poses = name, bg, sticker, poses
        self.seed = (sum(ord(c) * (i + 7) for i, c in enumerate(name)) if seed is None else seed) % 1000
        self.wob = .0075 * wobble
        self.outer = self.OUTER if outer is None else outer
        self.inner = self.INNER if inner is None else inner
        self.parts, self.anchors, self.glows = [], {}, []
        self._cur = None; self._grp = None

    # ---- structure
    @contextmanager
    def part(self, name, at=(0, 0), also=(), spin=None, lit=False, text=False, z=0, plain=False, ink=None, hue=False):
        """plain=True leaves out the outer contour (soft shapes, background pieces). ink=.03 sets the contour width by hand."""
        old = self._cur; self._cur = _Part(name, at, spin, lit, text, z, plain, also, ink, hue); self.parts.append(self._cur)
        yield self._cur
        self._cur = old

    def _p(self):
        if self._cur is None:
            for p in self.parts:
                if p.name == "main": return p
            self.parts.append(_Part("main", (0, 0), None, False, False, 0, False)); return self.parts[-1]
        return self._cur

    def anchor(self, name, x, y, scale=1.): self.anchors[name] = (x, y, scale)
    def glow(self, x, y, r, color="butter", power=1., kind="spot"): self.glows.append((x, y, r, "#%02x%02x%02x" % tuple(int(v * 255) for v in rgb(color)), power, kind))

    @contextmanager
    def group(self):
        old = self._grp; self._grp = []
        yield
        items, self._grp = self._grp, old
        p = self._p(); u = _fix(unary_union([g for g, *_ in items]))
        for g, c, *_ in items: p.ops.append(("fill", g, c, 1.))
        x0, y0, x1, y1 = u.bounds; d = max(.018, min(.11, .13 * min(x1 - x0, y1 - y0)))
        cres = _fix(u - affinity.translate(u, -d * .75, d))
        for i, (g, c, *_) in enumerate(items):
            vis = g
            for h, *_ in items[i + 1:]: vis = _fix(vis - h)
            p.ops.append(("fill", _fix(vis & cres), shadow(c), 1.))
        p.ops.append(("edge", u, "ink", self.inner)); p.sil = u if p.sil is None else _fix(p.sil | u)

    # ---- drawing
    def add(self, g, color, shade=None, shine=None, line=None, ink="ink"):
        if self._grp is not None: self._grp.append((g, color)); return g
        p = self._p(); g = _fix(g)
        if g.is_empty: return g
        x0, y0, x1, y1 = g.bounds; m = min(x1 - x0, y1 - y0)
        p.ops.append(("fill", g, color, 1.))
        d = max(.016, min(.11, .13 * m)) if shade is None or shade is True else float(shade or 0)
        if d > 0: p.ops.append(("fill", _fix(g - affinity.translate(g, -d * .75, d)), shadow(color), 1.))
        if shine is None: shine = False
        if shine:
            k = max(.35, min(1., m / .6)) * (1 if shine is True else shine)
            inn = g.buffer(-.055 * k, 8)
            if not inn.is_empty:
                band = _fix(inn - affinity.translate(inn, .040 * k, -.050 * k))
                cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; w, h = x1 - x0, y1 - y0
                win = poly([(x0 - .1, cy - h * .10), (x0 + w * .30, cy - h * .05), (x0 + w * .62, y1 + .1), (x0 - .1, y1 + .1)], .01)
                band = _fix(band & win).buffer(-.004).buffer(.004)
                p.ops.append(("fill", band, mix(light(color, 1.2), "white", .6), .95))
                dot = _polys(band)
                if dot:
                    bx0, by0, bx1, by1 = band.bounds
                    q = ell(bx1 + .055 * k, by1 - .018 * k, .020 * k)
                    if inn.contains(q): p.ops.append(("fill", q, mix(light(color, 1.2), "white", .6), .95))
        if line is not False: p.ops.append(("edge", g, ink, self.inner if line in (None, True) else line))
        p.sil = g if p.sil is None else _fix(p.sil | g)
        return g

    def mark(self, g, color, alpha=1., clip=True):
        p = self._p(); g = _fix(g)
        if clip and p.sil is not None: g = _fix(g & p.sil)
        p.ops.append(("fill", g, color, alpha)); return g

    def line(self, pts, w=.028, color="ink", taper=True, closed=False, alpha=1.):
        n = len(pts)
        g = stroke(pts, [w * .35, w, w, w * .35] if taper and not closed else w, closed=closed)
        self._p().ops.append(("fill", g, color, alpha)); return g

    def cut(self, g):
        p = self._p(); p.ops.append(("cut", _fix(g), None, 1.)); p.holes.append(_fix(g))

    # ---- output
    def _warp(self, P, seed, amp):
        x, y = P[:, 0], P[:, 1]; s = seed
        dx = np.sin(x * 3.1 + y * 1.7 + s) + np.sin(y * 5.3 - x * 2.1 + s * 1.7) * .7 + np.sin((x + y) * 9.7 + s * 2.3) * .35
        dy = np.sin(y * 3.4 - x * 1.9 + s * 1.3) + np.sin(x * 5.9 + y * 2.3 + s * .7) * .7 + np.sin((x - y) * 10.3 + s * 1.9) * .35
        return np.stack([x + dx * amp, y + dy * amp], 1)

    def _path(self, g, k, ox, oy, at=(0, 0), seed=0, amp=None):
        path = skia.Path(); path.setFillType(skia.PathFillType.kEvenOdd)
        amp = self.wob if amp is None else amp
        for q in _polys(g):
            q = q.segmentize(.07) if amp else q
            for r in [q.exterior, *q.interiors]:
                P = np.asarray(r.coords)[:-1]
                if len(P) < 3: continue
                if amp: P = self._warp(P + np.array(at), self.seed + seed, amp) - np.array(at)
                P = np.stack([(P[:, 0] - ox) * k, (oy - P[:, 1]) * k], 1)
                path.addPoly([skia.Point(float(a), float(b)) for a, b in P], True)
        return path

    def _render(self, p, k):
        """One part to an image. Returns (surface image, left, top) with left/top in units relative to the part's pivot."""
        if p.sil is None and not p.ops: return None
        body = unary_union([g for kind, g, *_ in p.ops if kind != "cut" and not g.is_empty] or [Point(0, 0).buffer(.01)])
        sil = p.sil if p.sil is not None else None
        if sil is not None and not p.plain:
            bx = sil.bounds; small = min(bx[2] - bx[0], bx[3] - bx[1])
            o = p.ink if p.ink is not None else self.outer * max(.52, min(1., (small / .55) ** .5))
        pad = .04 + (0 if p.plain or sil is None else o * 1.5) + (.06 if self.sticker else 0)
        x0, y0, x1, y1 = body.bounds; x0 -= pad; y0 -= pad; x1 += pad; y1 += pad
        W, H = int(math.ceil((x1 - x0) * k)), int(math.ceil((y1 - y0) * k))
        surf = skia.Surface(W, H); cv = surf.getCanvas(); cv.clear(0)
        P = lambda g, **kw: self._path(g, k, x0, y1, p.at, **kw)
        if sil is not None and not p.plain:
            if self.sticker:
                cv.drawPath(P(_fix(unary_union([sil.buffer(o + .050, 12), affinity.translate(sil, .012, -.018).buffer(o + .050, 12)]))), _paint("white"))
            thick = _fix(unary_union([sil.buffer(o, 12), affinity.translate(sil, o * .26, -o * .40).buffer(o, 12)]))
            cv.drawPath(P(thick, seed=.8, amp=self.wob * 1.25), _paint("ink"))
        for kind, g, color, a in p.ops:
            if g.is_empty: continue
            if kind == "fill": cv.drawPath(P(g), _paint(color, a))
            elif kind == "edge":
                e = _fix(g.buffer(a / 2, 10) - g.buffer(-a / 2, 10)); cv.drawPath(P(e, seed=.25), _paint(color))
            elif kind == "cut":
                q = skia.Paint(AntiAlias=True); q.setBlendMode(skia.BlendMode.kClear); cv.drawPath(P(g), q)
                e = _fix(g.buffer(self.inner * .9, 10) - g); cv.drawPath(P(e, seed=.25), _paint("ink"))
        return surf.makeImageSnapshot(), x0, y1

    def save(self, preview=True):
        d = os.path.join(OUT, self.name); os.makedirs(d, exist_ok=True)
        for f in os.listdir(d): os.remove(os.path.join(d, f))
        meta = {"name": self.name, "parts": [], "anchors": self.anchors, "glows": self.glows, "poses": self.poses}
        for p in self.parts:
            r = self._render(p, PPU)
            if r is None: continue
            im, left, top = r
            im.save(os.path.join(d, p.name + ".png"), skia.kPNG)
            meta["parts"].append({"name": p.name, "at": p.at, "also": p.also, "left": left, "top": top, "w": im.width() / PPU, "h": im.height() / PPU,
                                  "spin": p.spin, "lit": p.lit, "text": p.text, "z": p.z, "hue": p.hue})
        json.dump(meta, open(os.path.join(d, "meta.json"), "w"), indent=1)
        spots = [(q, at) for q in meta["parts"] for at in [q["at"], *q["also"]]]
        xs = [at[0] + q["left"] for q, at in spots] + [at[0] + q["left"] + q["w"] for q, at in spots]
        ys = [at[1] + q["top"] for q, at in spots] + [at[1] + q["top"] - q["h"] for q, at in spots]
        print(f"[ink] {self.name}: {len(meta['parts'])} parts, x {min(xs):.2f}..{max(xs):.2f}, y {min(ys):.2f}..{max(ys):.2f}")
        if preview: self._preview(min(xs), max(xs), min(ys), max(ys))
        return meta

    def compose(self, cv, x, y, k, night=0., mirror=False):
        """Draw the assembled art at pixel (x, y) = its origin, k pixels per unit. Used by previews and mock-ups."""
        for p in sorted(self.parts, key=lambda q: q.z):
            if p.lit and night <= .02: continue
            r = self._render(p, k)
            if r is None: continue
            im, left, top = r; q = skia.Paint(AntiAlias=True)
            if p.lit: q.setAlphaf(min(1., night))
            elif night > 0:
                q.setColorFilter(skia.ColorFilters.Blend(skia.ColorSetARGB(255, *[int(255 * (1 - night) + v * night) for v in (112, 104, 190)]), skia.BlendMode.kModulate))
            for ax, ay in [p.at, *p.also]:
                cv.save(); cv.translate(x + (-ax if mirror else ax) * k, y - ay * k)
                if mirror and not p.text: cv.scale(-1, 1)
                cv.drawImage(im, left * k, -top * k, skia.SamplingOptions(skia.FilterMode.kLinear), q)
                cv.restore()
        if night > .02:
            for gx, gy, r, c, pw, kind in self.glows:
                R = r * k; X, Y = x + (-gx if mirror else gx) * k, y - gy * k; rr, gg, bb = [int(v * 255) for v in rgb(c)]
                q = skia.Paint(AntiAlias=True, BlendMode=skia.BlendMode.kPlus)
                q.setShader(skia.GradientShader.MakeRadial((X, Y), R, [skia.ColorSetARGB(int(150 * night * min(1.5, pw)), rr, gg, bb), skia.ColorSetARGB(int(46 * night * pw), rr, gg, bb), 0], [0, .4, 1]))
                cv.drawCircle(X, Y, R, q)

    def _preview(self, x0, x1, y0, y1):
        os.makedirs(PREVIEWS, exist_ok=True)
        big = min(430 / max(y1 - y0, .2), 620 / max(x1 - x0, .2), 420); w1 = int((x1 - x0) * big + 60); H = 480
        cells = [(big, 0., w1, H), (80, 0., int((x1 - x0) * 80 + 44), 0), (120, .0, int((x1 - x0) * 120 + 50), 0), (80, 1., int((x1 - x0) * 80 + 44), 0)]
        W = sum(c[2] for c in cells); s = skia.Surface(W, H); cv = s.getCanvas(); x = 0; b = rgb(self.bg)
        if self.poses:
            n = len(self.parts); big = min(430 / max(y1 - y0, .2), 900 / n / max(x1 - x0, .2), 420); ks = (big, 120, 80); W = int(sum((x1 - x0) * k * n + 40 for k in ks))
            s = skia.Surface(W, H); cv = s.getCanvas(); cv.clear(_paint(self.bg).getColor()); allp = self.parts; x = 20
            for k in ks:
                for p in allp:
                    self.parts = [p]; self.compose(cv, x - x0 * k, (H + (y1 - y0) * k) / 2 + y0 * k, k); x += (x1 - x0) * k
                x += 40
            self.parts = allp; cells = []
        for k, night, w, _ in cells:
            c = b if not night else tuple(v * n for v, n in zip(b, (.44, .41, .75)))
            cv.drawRect(skia.Rect.MakeXYWH(x, 0, w, H), _paint(c))
            cv.drawRect(skia.Rect.MakeXYWH(x, 0, 2, H), _paint("white", .25))
            h = (y1 - y0) * k; base = (H + h) / 2 + y0 * k
            self.compose(cv, x + w / 2 - (x0 + x1) / 2 * k, base, k, night); x += w
        s.makeImageSnapshot().save(os.path.join(PREVIEWS, self.name + ".png"), skia.kPNG)


REG = {}


def draw(*builders, sheet=None, cols=4):
    """Build everything, or only the names given on the command line. sheet="name" also makes one contact sheet."""
    want = sys.argv[1:]
    names = [b.__name__ for b in builders]
    for w in want:
        if w not in names: print(f"[ink] nothing called {w}; have {names}")
    for b in builders:
        if not want or b.__name__ in want: b()
    if sheet: contact(sheet, names, cols)


def contact(out, names, cols=4, tile=(440, 300)):
    """One sheet of finished art at large size, for judging a family together."""
    names = [n for n in names if os.path.exists(os.path.join(OUT, n, "meta.json"))]
    if not names: return
    rows = -(-len(names) // cols); s = skia.Surface(cols * tile[0], rows * tile[1]); cv = s.getCanvas(); cv.clear(_paint("asphalt").getColor())
    for i, n in enumerate(names):
        im, (x0, y0, x1, y1) = assemble(n)
        k = min((tile[0] - 40) / im.width(), (tile[1] - 40) / im.height(), 1.4)
        cx, cy = (i % cols + .5) * tile[0], (i // cols + .5) * tile[1]
        cv.drawImageRect(im, skia.Rect.MakeXYWH(cx - im.width() * k / 2, cy - im.height() * k / 2, im.width() * k, im.height() * k), skia.SamplingOptions(skia.CubicResampler.Mitchell()))
    s.makeImageSnapshot().save(os.path.join(PREVIEWS, out + ".png"), skia.kPNG)


def assemble(name, lit=False):
    """Finished sprites of one art put back together: (image, bounds in units)."""
    d = os.path.join(OUT, name); m = json.load(open(os.path.join(d, "meta.json")))
    if m.get("poses"):
        at = 0
        for p in m["parts"]: p["at"] = [at - p["left"], p["at"][1]]; p["also"] = []; at += p["w"] + .05
    P = sorted([p for p in m["parts"] if lit or not p["lit"]], key=lambda p: p["z"])
    Q = [(p, at) for p in P for at in [p["at"], *p.get("also", [])]]
    x0 = min(at[0] + p["left"] for p, at in Q); y1 = max(at[1] + p["top"] for p, at in Q)
    x1 = max(at[0] + p["left"] + p["w"] for p, at in Q); y0 = min(at[1] + p["top"] - p["h"] for p, at in Q)
    s = skia.Surface(int((x1 - x0) * PPU) + 2, int((y1 - y0) * PPU) + 2); cv = s.getCanvas(); cv.clear(0)
    for p, at in Q:
        cv.drawImage(skia.Image.open(os.path.join(d, p["name"] + ".png")), (at[0] + p["left"] - x0) * PPU, (y1 - at[1] - p["top"]) * PPU)
    return s.makeImageSnapshot(), (x0, y0, x1, y1)


class Tile:
    """A seamless background strip, w units wide, repeated sideways for ever. No ink: the ground stays quieter than the cast.
    Everything drawn wraps around the left and right edge by itself. y runs from 0 (near) to h (far)."""
    def __init__(self, name, w, h, color=None, seed=1):
        import random
        self.name, self.w, self.h, self.ops, self.rnd = name, w, h, [], random.Random(seed)
        if color is not None: self.ops.append((_sbox(-w, 0, 2 * w, h), color, 1.))

    def mark(self, g, color, alpha=1.): self.ops.append((_fix(g), color, alpha))
    def band(self, y0, y1, color, alpha=1.): self.mark(_sbox(-.01, y0, self.w + .01, y1), color, alpha)

    def rough(self, x0, y0, x1, y1, color, alpha=1., amp=.012, step=.11):
        """Hand-painted bar with slightly uneven edges."""
        R = self.rnd; n = max(2, int(abs(x1 - x0) / step)); m = max(1, int(abs(y1 - y0) / step)); j = lambda: R.uniform(-amp, amp)
        p = [(x0 + (x1 - x0) * i / n, y0 + j()) for i in range(n + 1)] + [(x1 + j(), y0 + (y1 - y0) * i / m) for i in range(1, m)] \
            + [(x1 - (x1 - x0) * i / n, y1 + j()) for i in range(n + 1)] + [(x0 + j(), y1 - (y1 - y0) * i / m) for i in range(1, m)]
        g = _fix(Polygon(p)).buffer(-.012).buffer(.012); self.mark(g, color, alpha); return g

    def patch(self, cx, cy, rx, ry, color, alpha=1., n=9):
        """Irregular puddle-like patch."""
        R = self.rnd; self.mark(blob([(cx + rx * math.cos(TAU * i / n) * R.uniform(.78, 1.12), cy + ry * math.sin(TAU * i / n) * R.uniform(.78, 1.12)) for i in range(n)]), color, alpha)

    def image(self, k=PPU):
        W, H = int(round(self.w * k)), int(round(self.h * k)); s = skia.Surface(W, H); cv = s.getCanvas(); cv.clear(0)
        for g, c, a in self.ops:
            x0, _, x1, _ = g.bounds
            for dx in (-self.w, 0, self.w):
                if x1 + dx < -.05 or x0 + dx > self.w + .05: continue
                path = skia.Path(); path.setFillType(skia.PathFillType.kEvenOdd)
                for q in _polys(g):
                    for r in [q.exterior, *q.interiors]:
                        P = np.asarray(r.coords)[:-1]; path.addPoly([skia.Point(float((u + dx) * k), float(H - v * k)) for u, v in P], True)
                cv.drawPath(path, _paint(c, a))
        return s.makeImageSnapshot()

    def save(self):
        d = os.path.join(OUT, self.name); os.makedirs(d, exist_ok=True)
        for f in os.listdir(d): os.remove(os.path.join(d, f))
        im = self.image(); im.save(os.path.join(d, "tile.png"), skia.kPNG)
        json.dump({"name": self.name, "tile": [self.w, self.h]}, open(os.path.join(d, "meta.json"), "w"))
        print(f"[ink] tile {self.name}: {self.w} x {self.h}")
        os.makedirs(PREVIEWS, exist_ok=True); im.save(os.path.join(PREVIEWS, self.name + ".png"), skia.kPNG)
