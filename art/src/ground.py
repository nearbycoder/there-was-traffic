"""Everything flat: six lanes, two pavements, the kerbs between them and the crossing. Seamless sideways."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *

W, H = 8, 1.36          # every lane tile
CROSS = 1.95            # width of the crossing


def speckle(t, color, n, alpha=.5, r=(.008, .02), y=None):
    for _ in range(n):
        s = t.rnd.uniform(*r); t.mark(ell(t.rnd.uniform(0, t.w), t.rnd.uniform(*(y or (.05, t.h - .05))), s * 1.5, s), color, alpha)


def edges(t, color, w=.045, inset=.10, alpha=.9):
    for y in (inset, t.h - inset - w): t.rough(0, y, t.w, y + w, color, alpha, amp=.006)


def lane_bike():
    t = Tile("lane_bike", W, H, "bike", 3)
    for x, y, rx, ry in ((1.2, .5, 1.0, .25), (4.6, .95, 1.3, .2), (6.6, .35, .8, .18)): t.patch(x, y, rx, ry, light("bike", .45), .6)
    speckle(t, "bike_dark", 60); speckle(t, light("bike", 1), 40)
    edges(t, "#eefcf4")
    for i in range(8): t.rough(i + .22, H / 2 - .028, i + .74, H / 2 + .028, "#eefcf4", .85, amp=.008)
    for x, d in ((2.0, 1), (6.0, -1)):                                                   # a bicycle painted on the ground
        with_y = .36 if d > 0 else 1.0; q = lambda g: move(grow(g, .62 * d, .40), x, with_y)
        w = "#eefcf4"
        for dx in (-.30, .30): t.mark(q(ring(dx, 0, .22, .07)), w, .85)
        t.mark(q(stroke([(-.30, 0), (-.10, .34), (.20, .34), (.30, 0)], .065, smooth=False) | stroke([(-.10, .34), (.0, .0), (.20, .34)], .065, smooth=False) | stroke([(-.30, 0), (.0, .0)], .065) | stroke([(.17, .34), (.15, .46), (.27, .48)], .06, smooth=False) | stroke([(-.18, .42), (-.04, .42)], .07)), w, .85)
    t.save()


def lane_road():
    t = Tile("lane_road", W, H, "asphalt", 5)
    for y in (.34, .52, .88, 1.06): t.rough(0, y - .055, W, y + .055, shadow("asphalt", .35), .40, amp=.02)            # tyre tracks
    for x, y, w, h in ((.7, .18, 1.1, .42), (5.1, .72, .9, .46)): t.mark(rrect(x, y, w, h, .05), "asphalt_dark", .8); t.mark(rrect(x, y, w, h, .05) - rrect(x + .02, y + .02, w - .04, h - .04, .04), shadow("asphalt", .9), .7)
    for p in ([(2.6, .30), (2.75, .42), (2.7, .55), (2.9, .66)], [(6.9, 1.15), (7.05, 1.02), (7.0, .9), (7.2, .78)], [(3.9, 1.2), (4.05, 1.08), (4.0, .98)]): t.mark(stroke(p, .030, .008), shadow("asphalt", 1), .75)
    speckle(t, light("asphalt", 1), 110, .45); speckle(t, shadow("asphalt", .8), 90, .5)
    edges(t, "#f5f0ff")
    for i in range(6): t.rough(i * 4 / 3 + .25, H / 2 - .034, i * 4 / 3 + .95, H / 2 + .034, "taxi", .95, amp=.009)
    t.save()


def lane_rail():
    t = Tile("lane_rail", W, H, "ballast", 7)
    for _ in range(420):
        s = t.rnd.uniform(.022, .050); c = t.rnd.choice([light("ballast", 1), shadow("ballast", .7), shadow("ballast", 1.2), "#b7a59b", light("ballast", .5)])
        t.patch(t.rnd.uniform(0, W), t.rnd.uniform(.02, H - .02), s * 1.3, s, c, .9, 6)
    for i in range(16):
        x = i * .5 + .25; t.mark(rrect(x - .12, .17, .26, 1.02, .04), shadow("cocoa", 1.6), .55)
        t.rough(x - .13, .20, x + .11, 1.20, "#95644a", 1, amp=.010); t.rough(x - .13, 1.06, x + .11, 1.20, light("#95644a", .9), .8, amp=.006)
        for k in (-.05, .04): t.mark(stroke([(x + k, .26), (x + k + .01, 1.12)], .014), shadow("#95644a", 1), .7)
    for y in (.36, .90):
        t.band(y - .045, y + .010, shadow("iron", 1.5), .9); t.band(y, y + .085, "steel"); t.band(y + .052, y + .085, "#eef4ff")
        for i in range(16): t.mark(rrect(i * .5 + .17, y - .03, .16, .035, .01), "iron")
    t.save()


def lane_water():
    t = Tile("lane_water", W, H, "water", 9)
    t.band(0, .26, light("water", .8), .7); t.band(0, .13, light("water", 1.6), .7)
    for x, y, rx, ry in ((1.4, .74, 1.2, .20), (4.4, .52, 1.5, .18), (6.9, .9, 1.1, .20), (3.1, 1.12, 1.4, .12)): t.patch(x, y, rx, ry, "water_dark", .55)
    t.rough(0, H - .20, W, H, shadow("water_dark", 1.1), .75, amp=.03)                              # shade under the far quay
    t.save()


def _waves(name, seed, n, color, alpha):
    t = Tile(name, W, H, None, seed); R = t.rnd
    for i in range(n):
        x, y, s = (i + R.random() * .7) * W / n, R.uniform(.16, H - .22), R.uniform(.16, .40)
        t.mark(stroke([(x - s, y), (x - s * .5, y + .045), (x, y), (x + s * .5, y + .045), (x + s, y)], [.006, .034, .038, .034, .006]), color, alpha)
    t.save()


def lane_water_a(): _waves("lane_water_a", 2, 15, "#e9fffb", .85)
def lane_water_b(): _waves("lane_water_b", 6, 12, light("water", 1.5), .8)


def lane_runway():
    t = Tile("lane_runway", W, H, "runway", 11)
    for i in range(4):
        for j in range(2): t.mark(rrect(i * 2 + .02, j * H / 2 + .02, 1.96, H / 2 - .04, .02), t.rnd.choice([light("runway", .25), shadow("runway", .16), light("runway", .1)]), .8)
    for _ in range(9): x, y = t.rnd.uniform(0, W), t.rnd.uniform(.35, 1.0); t.mark(stroke([(x, y), (x + t.rnd.uniform(.6, 1.4), y + t.rnd.uniform(-.05, .05))], .07, .01), shadow("runway", 1.2), .30)
    speckle(t, light("runway", 1.2), 70, .4)
    edges(t, "white", .06)
    for i in range(3): t.rough(i * W / 3 + .5, H / 2 - .075, i * W / 3 + 1.9, H / 2 + .075, "white", .95, amp=.010)
    for i in range(8):
        for y in (.055, H - .055): t.mark(ell(i + .5, y, .045, .036), "#ffe08a" if i % 2 else "#8fd8ff")
    t.save()


def lane_stars():
    t = Tile("lane_stars", W, H, "space", 13)
    for x, y, rx, ry, c, a in ((1.3, .55, 1.7, .34, "space_light", .65), (5.0, .85, 2.0, .34, "space_light", .60), (3.0, .95, 1.0, .18, "#8a4fc4", .55), (6.6, .48, 1.1, .20, "#8a4fc4", .55), (1.5, .52, .8, .13, "#d168c8", .42), (5.4, .84, .9, .13, "#d168c8", .38), (3.9, .42, .6, .07, "#5f9bf0", .35)): t.patch(x, y, rx, ry, c, a, 12)
    for y in (.0, H - .055): t.rough(0, y, W, y + .055, "#b79bff", .75, amp=.012)
    for _ in range(120): s = t.rnd.uniform(.006, .016); t.mark(ell(t.rnd.uniform(0, W), t.rnd.uniform(.08, H - .08), s), t.rnd.choice(["white", "#ffe9b8", "#bfe6ff"]), t.rnd.uniform(.5, 1))
    t.save()


def lane_stars_a():
    t = Tile("lane_stars_a", W, H, None, 17)
    for i in range(16):
        x, y, s = (i + t.rnd.random() * .8) * W / 16, t.rnd.uniform(.14, H - .14), t.rnd.uniform(.045, .105)
        t.mark(star(x, y, 4, s, s * .26, r=.004), t.rnd.choice(["white", "#ffe9b8", "#c9edff", "#ffd0f2"]))
    for i in range(6): t.mark(rrect(i * 4 / 3 + .30, H / 2 - .024, .5, .048, .024), "#cdbcff", .75)
    t.save()


def paving():
    """Near pavement: big friendly slabs. 8 x 4 units, the bottom may run off the screen."""
    t = Tile("paving", W, 4, "paving", 19)
    row = 0; y = 4.0
    while y > -.2:
        h = .50 + row * .055; off = .5 if row % 2 else 0; n = 8
        for i in range(n):
            x = i + off; c = t.rnd.choice(["paving", "paving", "#ded5c9", "#d2c7bf", "#dcd1c2", "#d6cbc8"])
            t.mark(rrect(x + .022, y - h + .022, .956, h - .044, .05), c); t.mark(rrect(x + .05, y - .055, .90, .016, .008), light("paving", 1), .65)
            if t.rnd.random() < .16: p = (x + t.rnd.uniform(.2, .7), y - h * .4); t.mark(stroke([p, (p[0] + .09, p[1] - .10), (p[0] + .05, p[1] - .19)], .020, .006), shadow("paving", 1.1), .7)
        t.mark(Polygon([(0, y - h - .016), (W, y - h - .016), (W, y - h + .016), (0, y - h + .016)]), "paving_dark", .9)
        y -= h; row += 1
    t.ops.insert(1, (_box(0, 0, W, 4), "paving_dark", .9))
    speckle(t, shadow("paving", .8), 60, .35, y=(0, 4))
    t.band(3.90, 4.0, light("paving", .9)); t.save()


def _box(x0, y0, x1, y1): return poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], 0)


def kerb():
    """Between lanes: top face and the darker front that shows the step down. .20 tall."""
    t = Tile("kerb", W, .20, "paving", 23)
    t.band(0, .075, shadow("paving", 1.5)); t.band(.075, .095, light("paving", 1))
    for i in range(8): t.mark(_box(i - .012, 0, i + .012, .20), shadow("paving", 1.1), .8)
    t.save()


def kerb_grass():
    t = Tile("kerb_grass", W, .20, "grass", 29)
    t.band(0, .07, shadow("paving", 1.4)); t.band(.065, .085, light("paving", .6))
    for i in range(64): x = i / 8 + t.rnd.uniform(-.03, .03); h = t.rnd.uniform(.05, .10); t.mark(Polygon([(x - .035, .10), (x + .005, .10 + h), (x + .035, .10)]), t.rnd.choice(["grass_dark", light("grass", .8), "grass"]))
    t.save()


def pavement_far():
    """In front of the café: small warm tiles, .62 deep."""
    t = Tile("pavement_far", W, .62, "#e6cdb4", 31)
    for j in range(3):
        for i in range(20):
            x = i * .4 + (.2 if j % 2 else 0); c = t.rnd.choice(["#ecd6be", "#e0c4a8", "#e6cdb4", "#f0dcc6"]); t.mark(rrect(x + .012, j * .18 + .092, .376, .156, .03), c)
    t.band(0, .062, shadow("#e6cdb4", 1.5)); t.band(.062, .085, light("#e6cdb4", 1)); t.save()


def crossing():
    """The ladder to the café: white bars for one lane, hand painted. Centred on x = 0."""
    a = Art("crossing", bg="asphalt", wobble=1.6)
    with a.part("main", plain=True):
        for i in range(4):
            y = .115 + i * .315; a.add(rrect(-CROSS / 2, y, CROSS, .185, .03), "#fbf8ff", shade=False, line=False)
            for _ in range(2): pass
    with a.part("planks", plain=True):                                                 # over water: floating boards
        for i in range(4):
            y = .115 + i * .315; a.add(rrect(-CROSS / 2 - .03, y - .055, CROSS + .06, .20, .04), shadow("water_dark", 1.4), shade=False, line=False)
            a.add(rrect(-CROSS / 2, y, CROSS, .185, .04), "#f7e3bd", shade=.03, line=.018, ink="cocoa")
            for x in (-.62, 0, .62): a.line([(x, y + .02), (x + .01, y + .165)], .014, shadow("#f7e3bd", 1.4))
    with a.part("glow", plain=True):                                                   # over space: bars of light
        for i in range(4):
            y = .115 + i * .315; a.add(rrect(-CROSS / 2, y, CROSS, .185, .09), "#bda8ff", shade=False, line=False); a.mark(rrect(-CROSS / 2 + .05, y + .04, CROSS - .10, .105, .05), "#fff6dc")
    a.save()


if __name__ == "__main__":
    draw(lane_bike, lane_road, lane_rail, lane_water, lane_water_a, lane_water_b, lane_runway, lane_stars, lane_stars_a, paving, kerb, kerb_grass, pavement_far, crossing)
