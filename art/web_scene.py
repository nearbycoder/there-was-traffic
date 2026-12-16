"""
The pictures for the scenes of the website: everything in web_pictures.py is in plain daylight and in one piece, this adds the
pieces that move (button, snails, wheels), the traffic of each lane in the light of that lane, houses and trees by the hour,
the frames, and the drawings of art/src/web.py.

    art/.venv/bin/python art/src/web.py && art/.venv/bin/python art/web_scene.py [group ...]

Writes web/pictures/*.webp and prints nothing but problems and sizes. What the page has to know about the traffic (where the
wheels sit) goes to build/web_cars.json, which is pasted into the top of web/site.js.
"""
import json, math, os, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import web_pictures as W
from web_pictures import ART, ROOT, WEB, png, save, turned, PPU
WEBART = os.path.join(ROOT, "build", "web_art"); FINEART = os.path.join(ROOT, "build", "web_fine"); FINE = 400


# ---- the light of each place: what far and near things are multiplied with, and how dark it is (from World/Daylight.cs) ----
LIGHT = {"day": ("#ffffff", "#ffffff", 0.), "gold": ("#fff0d6", "#fff8e8", 0.), "sunset": ("#ffd8bc", "#ffe6d0", .34), "dusk": ("#c4a8d8", "#d0b8e2", .78),
         "night": ("#8480d0", "#9490da", 1.), "space": ("#7672c6", "#8a85d4", 1.), "evening": ("#dca9bd", "#e8c2c6", .95)}
SKY = {  # skyline, hills, clouds
    "day": ("#b4ddf2", "#9fd9a8", "#ffffff"), "gold": ("#e6cfa6", "#c4cf86", "#fff4dc"), "sunset": ("#d8808e", "#c77f86", "#ffc0a4"), "dusk": ("#7c4f9c", "#6b4b96", "#b684c4"),
    "night": ("#3f3888", "#3a3585", "#54509c"), "evening": ("#b0608f", "#9a5688", "#f3a79c")}
LANES = {"bike": "day", "road": "gold", "rail": "sunset", "water": "dusk", "runway": "night", "stars": "space"}


def hexes(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255
def toward(h, k): return 1 - (1 - hexes(h)) * k
def tint(im, rgb):
    a = np.asarray(im.convert("RGBA"), np.float32).copy(); a[..., :3] *= rgb; return Image.fromarray(np.round(a).astype(np.uint8), "RGBA")
def faded(im, k):
    a = np.asarray(im, np.float32).copy(); a[..., 3] *= k; return Image.fromarray(np.round(a).astype(np.uint8), "RGBA")
def weigh(name):
    p = os.path.join(WEB, name + ".webp"); return os.path.getsize(p)


class Board:
    """A big transparent sheet with (0,0) on the ground in the middle, in units, y up."""
    def __init__(self, x0, y0, x1, y1): self.x0, self.y1, self.k = x0, y1, PPU; k = PPU; self.im = Image.new("RGBA", (int((x1 - x0) * k), int((y1 - y0) * k)))

    def put(self, im, left, top, flip=False):
        if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT)
        self.im.alpha_composite(im, (max(0, round((left - self.x0) * self.k)), max(0, round((self.y1 - top) * self.k))))

    def turned(self, im, at, left, top, degrees, flip=False):
        """Puts a part that is turned around its pivot. left, top: from the pivot."""
        if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT); left, degrees = -(left + im.width / PPU), -degrees
        k = self.k; R = int(max(abs(left), abs(left + im.width / k), abs(top), abs(top - im.height / k)) * 1.5 * k) + 4; s = Image.new("RGBA", (2 * R, 2 * R)); s.alpha_composite(im, (round(R + left * k), round(R - top * k)))
        s = premul(s).rotate(degrees, Image.BICUBIC); self.im.alpha_composite(unpremul(s), (round((at[0] - self.x0) * k) - R, round((self.y1 - at[1]) * k) - R))

    def glow(self, x, y, r, color, power):
        k = self.k; n = int(r * k); yy, xx = np.mgrid[-n:n + 1, -n:n + 1]; d = np.sqrt(xx ** 2 + yy ** 2) / max(n, 1); a = np.clip(1 - d, 0, 1) ** 2 * min(1, power); s = np.zeros((2 * n + 1, 2 * n + 1, 4), np.float32); s[..., :3] = hexes(color) * 255; s[..., 3] = a * 255
        s = Image.fromarray(s.astype(np.uint8), "RGBA"); X, Y = round((x - self.x0) * k) - n, round((self.y1 - y) * k) - n; big = Image.new("RGBA", self.im.size); big.paste(s, (X, Y)); self.im.alpha_composite(big)

    def box(self): return self.im.getbbox()


def premul(im): a = np.asarray(im, np.float32).copy(); a[..., :3] *= a[..., 3:] / 255; return Image.fromarray(np.round(a).astype(np.uint8), "RGBA")
def unpremul(im):
    a = np.asarray(im, np.float32).copy(); al = np.maximum(a[..., 3:], 1); a[..., :3] = np.clip(a[..., :3] * 255 / al, 0, 255); return Image.fromarray(np.round(a).astype(np.uint8), "RGBA")


def keep(im, name, width=None, height=None, q=84, lossless=False):
    """Scales down if needed and writes the picture."""
    k = min(width / im.width if width else 9, height / im.height if height else 9, 1.)
    if k < 1: im = unpremul(premul(im).resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS))
    im.save(os.path.join(WEB, name + ".webp"), method=6, **({"lossless": True, "quality": 100} if lossless else {"quality": q, "alpha_quality": 100})); return im


def drawing(name, light, near=False, skip=(), also=(), glows=True, strength=1., margin=0.):
    """A house, a tree or a bench at that hour: tinted, with its windows lit if it is dark enough. margin: units around it in which the light may run out."""
    far, close, night = LIGHT[light]; rgb = toward(close if near else far, strength); m = W.meta(name); B = Board(-4, -1, 4, 6)
    for p in sorted(m["parts"], key=lambda q: q["z"]):
        if p["name"] in skip: continue
        im = png(name, p["name"])
        if p.get("lit"):
            if night <= .02: continue
            im = faded(im, min(1, night))
        else: im = tint(im, rgb)
        for at in [p["at"], *p.get("also", [])]: B.put(im, at[0] + p["left"], at[1] + p["top"])
    if night > .02 and glows:
        solid = B.im.copy(); x0, y0, x1, y1 = solid.getbbox()
        for g in m["glows"]:
            if g[5] == "spot": B.glow(g[0], g[1], g[2], g[3], .34 * night * g[4])
        if margin: pad = round(margin * PPU); return soft(B.im.crop((x0 - pad, y0 - pad, x1 + pad, y1 + pad)), pad)
        if name != "lamp_post": B.im = B.im.crop((x0, y0, x1, y1)); return B.im                 # the light of a window stays on the wall
    return B.im.crop(B.im.getbbox())


# ---- traffic --------------------------------------------------------------------------------------
RIGHT = {"cargo_bike": ("duck", 0), "scooter": ("sheep", .55), "bike_trailer": ("bear", 0), "taxi": ("fox", 0), "hatchback": ("dog", 0), "van": ("hamster", .62), "steam_engine": ("owl", 0), "tram": ("raccoon", 0), "mine_cart": ("dog", 0),
         "tugboat": ("hamster", 0), "swan_boat": ("penguin", 0), "barge": ("frog", 0), "prop_plane": ("duck", 0), "jet": ("bear", 0), "blimp": ("raccoon", 0), "rocket": ("alien", 0), "ufo": ("alien", 0), "moon_buggy": ("astromouse", 0)}
LEFT = {"cargo_bike": ("fox", .33), "scooter": ("frog", 0), "bike_trailer": ("penguin", .5), "taxi": ("owl", 0), "hatchback": ("raccoon", .5), "van": ("bear", 0), "steam_engine": ("frog", 0), "tram": ("sheep", .5), "mine_cart": ("duck", .33),
        "tugboat": ("bear", .58), "swan_boat": ("dog", 0), "barge": ("fox", .5), "prop_plane": ("sheep", .33), "jet": ("penguin", .55), "blimp": ("owl", .4), "rocket": ("astromouse", .55), "ufo": ("astromouse", .4), "moon_buggy": ("alien", .5)}
LANE_OF = {n: lane for lane, names in {"bike": "cargo_bike scooter bike_trailer", "road": "taxi hatchback van", "rail": "steam_engine tram mine_cart", "water": "tugboat swan_boat barge", "runway": "prop_plane jet blimp", "stars": "rocket ufo moon_buggy"}.items() for n in names.split()}
HOW_FAR = {"bike_trailer": 66, "ufo": 78, "hatchback": 100, "cargo_bike": 96}          # degrees; the others open 112
GLOW = .5                                                                                # units of margin for the light of the vehicles that drive after dark: lane.glow in web/site.js
MOVING = ("wheel", "wheel_small", "wheel_wagon", "rod", "prop", "tailwheel", "flame")


def opens(p):
    x, y = p["left"] + p["w"] / 2, p["top"] - p["h"] / 2
    if abs(x) >= abs(y) * .8: return 1 if x > 0 else -1
    return -1 if p["at"][0] < 0 else 1


def vehicle(name, mood, left, light, whole=False, strength=.58):
    """One vehicle without its turning parts on a fixed sheet. left: it faces that way, with its words still readable."""
    driver, hue = (LEFT if left else RIGHT)[name]; _, close, night = LIGHT[light]; rgb = toward(close, strength); m = W.meta(name); B = Board(-3.2, -.5, 3.2, 4.2); f = -1 if left else 1; seated = False
    for n, p in enumerate(sorted(m["parts"], key=lambda q: q["z"])):
        if not seated and not (n == 0 and p["name"] == "back"):
            x, y, s = m["anchors"]["driver"]; q = next(q for q in W.meta(driver)["parts"] if q["name"] == mood); im = png(driver, mood); im = tint(im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS), rgb); l, t = x + q["left"] * s, y + q["top"] * s + (.04 if mood == "wow" else 0)
            B.put(im, -(l + im.width / PPU) if left else l, t, left); seated = True
        if (p["name"] in MOVING or p["spin"] in ("wheel", "prop")) and not whole: continue
        if p.get("lit"):
            if night <= .02: continue
            im = faded(png(name, p["name"]), min(1, night))
        else: im = tint(turned(png(name, p["name"]), 0, hue if p.get("hue") else 0), rgb)
        for at in [p["at"], *p.get("also", [])]:
            if p["spin"] == "lid" and mood == "wow": B.turned(im, (f * at[0], at[1]), p["left"], p["top"], HOW_FAR.get(name, 112) * opens(p), left)
            elif left and p.get("text"): B.put(im, -at[0] + p["left"], at[1] + p["top"])
            elif left: B.put(im, -(at[0] + p["left"] + im.width / PPU), at[1] + p["top"], True)
            else: B.put(im, at[0] + p["left"], at[1] + p["top"])
    B.solid = B.im.getbbox()
    if night > .3:
        for g in m["glows"]:
            if g[5] == "spot": B.glow(f * g[0], g[1], g[2] * .8, g[3], .42 * night * g[4])
    return B


def soft(im, pad):
    """Cuts the glow to a margin around the vehicle and lets it run out before that margin ends: a light has no straight edge."""
    a = np.asarray(im, np.float32).copy(); h, w = a.shape[:2]; s = lambda n: np.clip(np.minimum(np.arange(n), np.arange(n)[::-1]) / pad, 0, 1); e = lambda v: v * v * (3 - 2 * v); a[..., 3] *= e(s(h))[:, None] * e(s(w))[None]; return Image.fromarray(np.round(a).astype(np.uint8), "RGBA")


def cars(name):
    lane = LANE_OF[name]; light = LANES[lane]; m = W.meta(name); out = {}
    for left in (False, True):
        calm, wow = vehicle(name, "idle", left, light), vehicle(name, "wow", left, light); a, b = calm.solid, wow.solid; x0, y0, x1, y1 = min(a[0], b[0]), min(a[1], b[1]), max(a[2], b[2]), max(a[3], b[3]); pad = round(GLOW * PPU) if LIGHT[light][2] > .3 else 0
        for B, tail in ((calm, ""), (wow, "_wow")): im = B.im.crop((x0 - pad, y0 - pad, x1 + pad, y1 + pad)); keep(soft(im, pad) if pad else im, f"car_{name}_{'l' if left else 'r'}{tail}", q=82)
        out["l" if left else "r"] = [round(v, 3) for v in (calm.x0 + x0 / PPU, calm.y1 - y0 / PPU, (x1 - x0) / PPU, (y1 - y0) / PPU)]
    sprites = []; rgb = toward(LIGHT[light][1], .58); order = sorted(m["parts"], key=lambda q: q["z"]); first = next(i for i, p in enumerate(order) if p["name"] not in MOVING and p["name"] != "back")
    for i, p in enumerate(order):
        if p["name"] not in MOVING and p["spin"] not in ("wheel", "prop"): continue
        hue = {0: RIGHT[name][1], 1: LEFT[name][1]}; im = png(name, p["name"]); names = []
        for side in (0, 1):
            if side and not p.get("hue") and p["spin"] == "wheel": names.append(names[0]); continue
            q = tint(turned(im, 0, hue[side] if p.get("hue") else 0), rgb); n = f"part_{name}_{p['name']}" + ("_l" if side else ""); keep(q.transpose(Image.FLIP_LEFT_RIGHT) if side else q, n, q=84); names.append(n)
        sprites.append({"p": names, "k": p["spin"] or p["name"], "w": round(p["w"], 3), "h": round(p["h"], 3), "l": round(p["left"], 3), "t": round(p["top"], 3), "at": [[round(v, 3) for v in at] for at in [p["at"], *p.get("also", [])]], "under": i < first})
    an = m["anchors"]; return name, {"lane": lane, "box": out, "sprites": sprites, "cargo": an.get("cargo"), "smoke": an.get("smoke"), "crank": an.get("crank")}


# ---- everything else ------------------------------------------------------------------------------
def webart(name, part="main"): return Image.open(os.path.join(WEBART, name, part + ".png")).convert("RGBA")


def whole(name):
    """A drawing of art/src/web.py with all its parts in place."""
    m = json.load(open(os.path.join(WEBART, name, "meta.json"))); B = Board(-4, -4, 4, 4)
    for p in sorted(m["parts"], key=lambda q: q["z"]): B.put(webart(name, p["name"]), p["at"][0] + p["left"], p["at"][1] + p["top"])
    return B.im.crop(B.im.getbbox())


def fine(job):
    """Does a job with the drawings of redraw()."""
    global PPU; was = W.ART, W.PPU, PPU; W.ART, W.PPU, PPU = FINEART, FINE, FINE
    try: one(job)
    finally: W.ART, W.PPU, PPU = was


def one(job):
    kind, *a = job
    if kind == "fine": fine(tuple(a))
    if kind == "whole": name, width, how = a; keep(whole(name), name, width, q=how.get("q", 88), lossless=how.get("lossless", False))
    if kind == "tile": name, how = a; keep(webart(name, "tile"), name, **how)
    if kind == "poses":
        for p in W.meta(a[0])["parts"]: im = png(a[0], p["name"]); keep(im.crop(im.getbbox()), f"{a[0]}_{p['name']}", a[1], q=86)
    if kind == "ticket":                                                                    # its red is a little darker here, so that the small white words on it pass 4.5 : 1
        im = np.asarray(png("citation", "main"), np.float32).copy(); c = im[..., :3] / 255; red = np.clip((c[..., 0] - c[..., 1] - .34) / .12, 0, 1) * (c[..., 2] < .55); im[..., :3] *= 1 - red[..., None] * (1 - np.array([.895, .60, .80])); im = Image.fromarray(np.round(im).astype(np.uint8), "RGBA"); keep(im.crop(im.getbbox()), "citation", q=88)
    if kind == "car": return cars(*a)
    if kind == "thing": name, light, near, width, out = a; keep(drawing(name, light, near), out, width)
    if kind == "skip": name, light, skip, width, out, how = a; keep(drawing(name, light, True, skip=skip, **how), out, width)
    if kind == "cloud": name, light, width = a; keep(tint(W.build(name), hexes(SKY[light][2])) if light else W.build(name), f"{name}_{light}" if light else name, width, q=80)
    if kind == "town":
        light = a[0]; im = tint(png("skyline", "tile"), hexes(SKY[light][0]))
        if LIGHT[light][2] > .3: im.alpha_composite(faded(png("skyline_lit", "tile"), min(1, LIGHT[light][2])))
        keep(im, "skyline_" + light, 1000, q=80); keep(tint(png("hills", "tile"), hexes(SKY[light][1])), "hills_" + light, 1000, q=80)
    if kind == "lane":
        n = a[0]; light = LANES[n]; k = toward(LIGHT[light][1], 1.); im = tint(png("lane_" + n, "tile"), k)
        if n == "runway":                                                                  # its lamps shine, whatever the hour
            plain = np.asarray(png("lane_runway", "tile"), np.float32); dim = np.asarray(im, np.float32).copy(); rim = np.zeros(dim.shape[:2], bool); rim[:22] = True; rim[-22:] = True; c = plain[..., :3]; lamp = rim & ((c.max(-1) - c.min(-1)) > 70); dim[lamp] = plain[lamp]; im = Image.fromarray(dim.astype(np.uint8), "RGBA")
        keep(im.convert("RGB"), "street_" + n, q=84)
        if n == "water":
            for w in "ab": keep(tint(png("lane_water_" + w, "tile"), toward(LIGHT[light][1], .5)), "street_water_" + w, 1200, q=80)
        if n == "stars": keep(png("lane_stars_a", "tile"), "street_stars_a", 1200, q=80)
        part = {"water": "planks", "stars": "glow"}.get(n, "main"); m = next(p for p in W.meta("crossing")["parts"] if p["name"] == part); bars = tint(png("crossing", part), toward(LIGHT[light][1], 0 if n == "stars" else .8))
        sheet = Image.new("RGBA", (bars.width, 252)); sheet.alpha_composite(bars, (0, round((.115 - .075 + 1.26 - m["top"]) * PPU))); keep(sheet, "cross_" + n, q=86)
    if kind == "ground":
        name, light, out, w = a; keep(tint(png(name, "tile"), toward(LIGHT[light][1], 1.)), out, w, q=84)
    if kind == "web":                                                                       # from art/src/web.py
        name, part, light, out, width, how = a; im = plain = webart(name, part)
        if light: im = tint(im, toward(LIGHT[light][1], how.get("k", 1.)))
        if how.get("shine"):                                                                # colourful means lamp
            a0 = np.asarray(plain, np.float32); a1 = np.asarray(im).copy(); lamp = (a0[..., :3].max(-1) - a0[..., :3].min(-1)) > 80; a1[lamp] = a0[lamp].astype(np.uint8); im = Image.fromarray(a1, "RGBA")
        if how.get("glow"):
            m = json.load(open(os.path.join(WEBART, name, "meta.json"))); B = Board(-4, -1, 4, 3); q = m["parts"][0]; B.put(im, q["left"], q["top"]); solid = np.asarray(B.im)[..., 3].copy()
            for g in m["glows"]: B.glow(g[0], g[1], g[2], g[3], how["glow"] * g[4])
            a1 = np.asarray(B.im).copy(); a1[..., 3] = solid; im = Image.fromarray(a1, "RGBA"); im = im.crop(im.getbbox())
        keep(im, out, width, q=how.get("q", 86), lossless=how.get("lossless", False))
    if kind == "frame": keep(tint(png(a[0], "main"), .985 if a[0] == "fr_blue" else 1), a[0], lossless=True)       # a little darker, so that small white text on it passes 4.5 : 1
    if kind == "part": name, part, out, width = a; keep(png(name, part), out, width, q=88)
    if kind == "logo": keep(W.build("logo"), "logo_big", 1429, q=86)
    if kind == "penguin":
        im = webart("st_linux"); p = png("penguin", "idle"); p = p.crop(p.getbbox()); k = 152 / p.width; p = p.resize((152, round(p.height * k)), Image.LANCZOS); im.alpha_composite(p, ((im.width - p.width) // 2 - 2, 292 - p.height)); keep(im, "st_linux", 220)
    if kind == "open": name, width, out = a; B = vehicle(name, "wow", False, "day", whole=True); keep(B.im.crop(B.im.getbbox()), out, width)
    if kind == "cart":                                                                      # Mabel stands between these two
        sheets = []
        for names in (("back",), ("front", "awning", "sign", "lit")):
            B = Board(-1.45, -.15, 1.50, 2.45)
            for p in sorted(W.meta("flower_cart")["parts"], key=lambda q: q["z"]):
                if p["name"] not in names: continue
                im = png("flower_cart", p["name"]); B.put(im if p.get("lit") else tint(im, toward(LIGHT["dusk"][1], .7)), p["at"][0] + p["left"], p["at"][1] + p["top"])
            sheets.append(B.im)
        keep(sheets[0], "cart_back", 980, q=84); keep(sheets[1], "cart_front", 980, q=84)
    if kind == "potted":                                                                    # Mabel's daisy before anybody has touched it
        B = Board(-1, -1.1, 1, 2.7); dusk = toward(LIGHT["dusk"][1], .45); P = {p["name"]: p for p in W.meta("daisy")["parts"]}; Q = {p["name"]: p for p in json.load(open(os.path.join(WEBART, "flowerpot", "meta.json")))["parts"]}
        put = lambda im, p: B.put(tint(im, dusk), p["at"][0] + p["left"], p["at"][1] + p["top"])
        put(webart("flowerpot", "back"), Q["back"]); put(png("daisy", "stem"), P["stem"])
        for i in range(a[0]): B.turned(tint(png("daisy", "petal"), dusk), P["petal"]["at"], P["petal"]["left"], P["petal"]["top"], i * 360 / a[0])
        put(png("daisy", "centre"), P["centre"]); put(webart("flowerpot", "front"), Q["front"]); keep(B.im.crop(B.im.getbbox()), "daisy_pot", q=86)
        for n in ("back", "front"): keep(tint(webart("flowerpot", n), dusk), "pot_" + n, q=88)
        for n in ("stem", "petal", "centre"): keep(tint(png("daisy", n), dusk), "daisy_" + n, q=88)
    if kind == "face": who, skip = a; im = W.build(who, skip=skip); keep(im.crop(im.getbbox()), who + "_face", 160, q=88)
    if kind == "who": name, mood, out = a; im = png(name, mood); keep(im.crop(im.getbbox()), out, 200, q=88)
    if kind == "lights":
        im = png("string_lights", "tile"); im = tint(im, toward(LIGHT[a[0]][1], .8)); im.alpha_composite(png("string_lights_lit", "tile")); keep(im, "lights_" + a[0], q=84)
    if kind == "fx": name, color, out = a; im = W.build(name); keep(tint(im, hexes(color)), out, 90)


def again(to, k, *draws):
    """Draws things of the game once more, with k pixels for a unit. A third value thins the ink: for what stands next to bigger drawings here."""
    import inkkit; was = inkkit.OUT, inkkit.PPU, inkkit.PREVIEWS; sys.path.insert(0, os.path.join(HERE, "src")); inkkit.OUT, inkkit.PPU, inkkit.PREVIEWS = to, k, os.path.join(ROOT, "build", "web_previews"); os.makedirs(inkkit.PREVIEWS, exist_ok=True)
    art = inkkit.Art; ink = art.OUTER, art.INNER
    try:
        for where, what, *thin in draws: art.OUTER, art.INNER = [v * (thin or [1])[0] for v in ink]; getattr(__import__(where), what)()
    finally: inkkit.OUT, inkkit.PPU, inkkit.PREVIEWS = was; art.OUTER, art.INNER = ink


def redraw():
    """What the page shows larger than the game ever does."""
    again(FINEART, FINE, ("cafe", "cafe_table", .56), ("drivers", "mabel"), ("drivers", "raccoon"), ("flowers", "flower_cart"), ("town", "cloud_a"), ("town", "cloud_b"), ("town", "cloud_c"))


def button_parts():
    """The big button gets more pixels than the rest: people will look at it closely."""
    again(WEBART, 300, ("hero", "button")); m = json.load(open(os.path.join(WEBART, "button", "meta.json")))
    parts = {p["name"]: p for p in m["parts"]}; still = Image.new("RGBA", (820, 1164)); first = parts["box"]            # until the parts have arrived: the same button in one piece, with its light on red
    for n in ("pole", "box", "wall_red", "dome_red"): p = parts[n]; im = webart("button", n); still.alpha_composite(im.crop((0, 0, im.width, min(im.height, 1164 - max(0, round((first["top"] - p["at"][1] - p["top"]) * 300))))), (max(0, round((p["at"][0] + p["left"] - first["left"]) * 300)), max(0, round((first["top"] - p["at"][1] - p["top"]) * 300))))
    keep(still, "button_red", 660, q=84)
    for p in m["parts"]:
        if p["name"] != "dot": keep(webart("button", p["name"]), "bt_" + p["name"], q=88)
    print("button", [(p["name"], p["at"], round(p["left"], 4), round(p["top"], 4), round(p["w"], 4), round(p["h"], 4)) for p in m["parts"]])


def jobs():
    J = {g: [] for g in "cars scenery sky clouds lanes ground web frames rigs hands misc".split()}
    J["cars"] = [("car", n) for n in RIGHT]
    S = J["scenery"]
    def thing(names, light, near, width, short=None):
        for n in names.split(): S.append(("thing", n, light, near, width, f"{n}_{short or light}"))
    thing("cinema tree_round_summer", "gold", False, 760); thing("planter", "gold", True, 400)
    thing("clock_shop tree_round_autumn tree_tall_autumn", "sunset", False, 760); thing("lamp_post", "sunset", True, 560); thing("bus_stop", "sunset", True, 560)
    thing("bookshop tree_tall_spring", "dusk", False, 760); thing("lamp_post", "dusk", True, 560)
    thing("laundrette tree_round_winter tree_tall_winter", "night", False, 760); thing("lamp_post parking_meter", "night", True, 560)
    thing("snail_mail cafe bookshop laundrette house_round tree_round_spring", "evening", False, 800); thing("lamp_post street_sign", "evening", True, 560)
    J["sky"] = [("town", n) for n in SKY]; J["clouds"] = [("fine", "cloud", "cloud_" + c, n, {"a": 860, "b": 486, "c": 760}[c]) for n, which in {"": "abc", "gold": "ab", "sunset": "ab", "dusk": "c", "night": "b", "evening": "abc"}.items() for c in which]
    J["lanes"] = [("lane", n) for n in LANES]
    G = J["ground"]
    for light in ("day", "gold", "sunset", "dusk", "night", "evening"): G.append(("ground", "pavement_far", light, "pave_" + light, None))
    G += [("ground", "paving", "day", "paving_day", 1200), ("ground", "paving", "evening", "paving_evening", 1200)]
    X = J["web"]; web = lambda name, light=None, out=None, width=None, part="main", **how: X.append(("web", name, part, light, out or name, width, how))
    for pier, light in (("spring", "day"), ("plain", "gold"), ("autumn", "sunset"), ("plain", "dusk"), ("winter", "night"), ("plain", "evening")): web("pier_" + pier, light, "pier_" + light, part="tile")
    web("pier_space", part="tile"); X += [("tile", n, {"lossless": True}) for n in ("slime", "slime_flat", "slime_bend")]
    for d, light in (("bike", "day"), ("road", "gold"), ("rail", "sunset"), ("water", "dusk"), ("runway", "night"), ("pave", "evening")): web("deck_" + d, light, part="tile", k=.8, shine=d == "runway")
    for n in ("sg_round", "sg_diamond", "sg_square", "sg_octagon", "fr_tag", "seal"): web(n, lossless=True)
    X += [("whole", "tag_loop", None, {"lossless": True}), ("ticket",)] + [("whole", n, 220, {}) for n in ("ctl_stop", "ctl_go")]
    web("fr_airmail", lossless=True); web("fr_bulbs_a", lossless=True); web("fr_bulbs_b", lossless=True); web("fr_phone", None, None, 397, lossless=True)
    web("plank", "sunset", part="tile"); web("chain", part="tile", lossless=True); web("snowbank", "night", part="tile", k=.8)
    for n in ("st_mac", "st_win", "st_android", "st_ios", "st_web"): web(n, width=220)
    web("postmark", lossless=True); web("planet_ring", width=620); web("planet_mint"); web("planet_lilac"); web("comet", width=520); web("stars_a", part="tile", lossless=True); web("stars_b", part="tile", lossless=True); web("shell_world", "space", width=1900, k=.35, q=82)
    web("btn_foot"); web("paint_scroll", width=430); web("earth", part="tile", q=78); web("burrow", glow=.5)
    X.append(("penguin",))
    J["frames"] = [("frame", n) for n in "fr_card fr_paper fr_sign fr_blue fr_brown fr_dark fr_pill fr_yellow fr_white fr_her fr_him fr_post".split()]
    R = J["rigs"]
    for who in ("otto", "rhoda"): R += [("part", who, p["name"], f"{who}_{p['name']}", None) for p in W.meta(who)["parts"]] + [("part", who + "_lids", p["name"], f"{who}_lid_{p['name']}", None) for p in W.meta(who + "_lids")["parts"] if p["name"] != "low"]
    R += [("part", "mole", p, "mole_" + p, None) for p in ("hole", "mole", "rim", "cover")] + [("skip", "pigeon", "day", ("head", "cup"), None, "pigeon_body", {}), ("part", "pigeon", "head", "pigeon_head", None)]
    S += [("fine", "skip", "cafe_table", "evening", ("table", "vase", "candle"), 700, "cafe_chairs", {"glows": False}), ("fine", "skip", "cafe_table", "evening", ("chair_l", "chair_r"), 620, "cafe_top", {"margin": .25})]
    J["hands"] = [("thing", n, "day", True, None, n) for n in ("ic_touch", "ic_keys", "ic_pad", "fr_bolt")]             # the extra plate below the four signs, from art/src/controls.py
    J["misc"] = [("fine", "cart"), ("fine", "poses", "mabel", 440), ("potted", 11), ("face", "otto", ("bow",)), ("face", "rhoda", ()), ("fine", "who", "raccoon", "idle", "raccoon_clerk"), ("thing", "daisy", "day", True, None, "daisy"), ("logo",), ("open", "taxi", 620, "taxi_open"), ("lights", "dusk"), ("fx", "fx_petal", "#ff9cc4", "petal"), ("fx", "fx_leaf_autumn", "#f08a3c", "leaf_a"), ("fx", "fx_leaf_autumn", "#d9552f", "leaf_b"), ("fx", "fx_flake", "#ffffff", "flake")]
    return J


def main():
    J = jobs(); want = sys.argv[1:] or [*J, "button"]; todo = [j for g in want if g in J for j in J[g]]
    before = {f: 1 for f in os.listdir(WEB)}
    if any(j[0] == "fine" for j in todo): redraw()
    with ProcessPoolExecutor() as many: results = list(many.map(one, todo))
    table = {r[0]: r[1] for r in results if isinstance(r, tuple)}
    if table: json.dump(table, open(os.path.join(ROOT, "build", "web_cars.json"), "w"))
    if "button" in want: button_parts()
    new = [f for f in os.listdir(WEB) if f not in before]; print(len(new), "new pictures,", sum(os.path.getsize(os.path.join(WEB, f)) for f in os.listdir(WEB)) // 1024, "KB in all")


if __name__ == "__main__": main()
