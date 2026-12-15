"""Paste finished art into one street picture: a quick check of colour, size and crowding without starting Unity."""
import os, sys, random
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "kit"))
from inkkit import *
from inkkit import _paint

def scene(out, W=1600, H=900, lanes=("bike", "road", "rail"), night=0., sky=("#8fd6ff", "#d9f3ff"), tint=None, far=3.3, near=.20):
    nL = len(lanes); units = (nL * 1.56 + far) / (1 - near); k = H / units; s = skia.Surface(W, H); cv = s.getCanvas(); R = random.Random(3)
    X = lambda x: W / 2 + x * k; Y = lambda y: H - y * k
    q = skia.Paint(AntiAlias=True); q.setShader(skia.GradientShader.MakeLinear([skia.Point(0, 0), skia.Point(0, H * .3)], [_paint(sky[0]).getColor(), _paint(sky[1]).getColor()])); cv.drawRect(skia.Rect.MakeWH(W, H * .4), q)
    smp = skia.SamplingOptions(skia.CubicResampler.Mitchell())
    P = skia.Paint(AntiAlias=True)
    if tint: P.setColorFilter(skia.ColorFilters.Blend(skia.ColorSetARGB(255, *tint), skia.BlendMode.kModulate))
    def tile(n, y, h=None, off=0):
        im = skia.Image.open(os.path.join(OUT, n, "tile.png")); m = json.load(open(os.path.join(OUT, n, "meta.json")))["tile"]; x = -m[0] * 4 + off
        while X(x) < W: cv.drawImageRect(im, skia.Rect.MakeLTRB(X(x), Y(y + m[1]), X(x + m[0]) + .6, Y(y) + .6), smp, P); x += m[0]
        return m[1]
    def put(n, x, y, sc=1., flip=False, only=None, skip=(), rot=0):
        d = os.path.join(OUT, n); m = json.load(open(os.path.join(d, "meta.json")))
        for p in sorted(m["parts"], key=lambda p: p["z"]):
            if (only and p["name"] not in only) or p["name"] in skip or (p["lit"] and night < .3): continue
            im = skia.Image.open(os.path.join(d, p["name"] + ".png")); PP = skia.Paint(AntiAlias=True) if p["lit"] else P
            for ax, ay in [p["at"], *p["also"]]:
                cv.save(); cv.translate(X(x), Y(y)); cv.rotate(-rot); cv.translate((-ax if flip else ax) * k * sc, -ay * k * sc)
                if flip and not p["text"]: cv.scale(-1, 1)
                cv.drawImageRect(im, skia.Rect.MakeXYWH(p["left"] * k * sc, -p["top"] * k * sc, p["w"] * k * sc, p["h"] * k * sc), smp, PP); cv.restore()
        if night > .3:
            for gx, gy, r, c, pw, kind in m["glows"]:
                if kind == "beam": continue
                rr = r * k * sc; gx2, gy2 = X(x + (-gx if flip else gx) * sc), Y(y + gy * sc); b = [int(v * 255) for v in rgb(c)]; g = skia.Paint(AntiAlias=True, BlendMode=skia.BlendMode.kPlus)
                g.setShader(skia.GradientShader.MakeRadial((gx2, gy2), rr, [skia.ColorSetARGB(int(130 * night * min(1.6, pw)), *b), skia.ColorSetARGB(int(40 * night * pw), *b), 0], [0, .4, 1])); cv.drawCircle(gx2, gy2, rr, g)
    def shade(x, y, rx, ry=.10): cv.drawOval(skia.Rect.MakeLTRB(X(x - rx), Y(y + ry), X(x + rx), Y(y - ry)), _paint("ink", .24))
    def anchor(n): return json.load(open(os.path.join(OUT, n, "meta.json")))["anchors"]
    base = near * units; top = base + nL * 1.56
    # far side
    tile("pavement_far", top - .02); 
    put("cafe", 0, top + .44)
    if os.path.exists(os.path.join(OUT, "cafe_table")): shade(2.9, top + .22, .9); put("cafe_table", 2.9, top + .20)
    tile("paving", base - 4.0)
    ys = []
    for i, l in enumerate(lanes):
        y = base + i * 1.56; ys.append(y); tile("lane_" + l, y + .0)
        if l == "water": tile("lane_water_b", y, off=1.3); tile("lane_water_a", y)
        if l == "stars": tile("lane_stars_a", y)
        put("crossing", 0, y, only={"water": ("planks",), "stars": ("glow",)}.get(l, ("main",)))
        tile("kerb_grass" if i % 2 == 0 else "kerb", y + 1.36)
    for i in reversed(range(nL)):
        y = ys[i]
        for side in (1, -1):
            n = 0; x = 1.75 + R.uniform(0, .25)
            while x < W / 2 / k + 1.2:
                v = "taxi"; px = -x if side > 0 else x; py = y + (.10 if side > 0 else .42); fl = side < 0; hop = 0
                shade(px, py + .02, 1.05); put(v, px, py, 1, fl, only=("back",)); dr = anchor(v)["driver"]; put("frog", px + (-dr[0] if fl else dr[0]), py + dr[1], 1., fl, only=("idle",)); put(v, px, py, 1, fl, skip=("back",)); x += 2.42
    for n, x, y, r in (("traffic_cone", .9, ys[0] + .2, -14), ("baguette", -.5, ys[-1] + .5, 8), ("baguette", 1.2, ys[-1] + .25, -70), ("traffic_cone", -1.0, ys[1] + .7, 20)):
        if os.path.exists(os.path.join(OUT, n)): shade(x, y - .02, .34, .07); put(n, x, y, 1, rot=r)
    sz = units / 8.6
    shade(-3.1 * sz, base * .60, 1.15 * sz, .12 * sz); put("otto", -3.1 * sz, base * .60, sz)
    put("button", 0, 1.16 * sz, .80 * sz, only=("pole", "box", "wall_amber", "dome_amber"))
    s.makeImageSnapshot().save(os.path.join(PREVIEWS, out + ".png"), skia.kPNG); print(out, f"{k:.0f} px per unit")

if __name__ == "__main__":
    scene("mock_day")
    scene("mock_night", lanes=("bike", "road", "rail", "water", "runway", "stars"), night=1, sky=("#1c1e5a", "#5a4aa8"), tint=(126, 122, 206), far=2.9, near=.19)
    scene("mock_phone", 780, 1688, lanes=("bike", "road", "rail", "water"), sky=("#ffb37a", "#ffe0b0"), tint=(255, 226, 206), far=5, near=.24)
