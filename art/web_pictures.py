"""
Flattened pictures for the web page and the loading screen, from build/art.

    art/.venv/bin/python art/web_pictures.py

  web/pictures/<name>.webp                         everything the marketing page uses
  game/Assets/WebGLTemplates/Street/boot/*.webp    what the loading screen uses
"""
import json, os, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE); sys.path.insert(0, os.path.join(HERE, "kit"))
from inkkit import PPU
ART = os.path.join(ROOT, "build", "art"); WEB = os.path.join(ROOT, "web", "pictures"); BOOT = os.path.join(ROOT, "game", "Assets", "WebGLTemplates", "Street", "boot")


def meta(name): return json.load(open(os.path.join(ART, name, "meta.json")))
def png(name, part): return Image.open(os.path.join(ART, name, part + ".png")).convert("RGBA")


def turned(im, degrees, hue=0):
    """The same hue turn as in the game's shader: a rotation around the grey axis that leaves the ink alone."""
    if not hue: return im
    a = np.asarray(im, np.float32) / 255; c = a[..., :3]; k, s = np.cos(hue * 2 * np.pi), np.sin(hue * 2 * np.pi); axis = np.full(3, .57735, np.float32)
    t = np.clip(c * k + np.cross(np.broadcast_to(axis, c.shape), c) * s + axis * (c @ axis)[..., None] * (1 - k), 0, 1); m = np.clip((c.max(-1, keepdims=True) - .27) / .18, 0, 1); m = m * m * (3 - 2 * m)
    return Image.fromarray(np.round(np.concatenate([c + (t - c) * m, a[..., 3:]], -1) * 255).astype(np.uint8), "RGBA")


def build(name, driver=None, mood="idle", skip=(), lit=False, hue=0, also=()):
    """One drawing with all its parts in place, with somebody at the wheel if wanted. also: other drawings at given places (name, x, y, scale)."""
    m = meta(name); todo = []; seated = driver is None
    for n, p in enumerate(sorted(m["parts"], key=lambda q: q["z"])):
        if not seated and not (n == 0 and p["name"] == "back"): todo.append(seat(m, driver, mood)); seated = True
        if p["name"] in skip or p.get("lit") and not lit: continue
        im = turned(png(name, p["name"]), 0, hue if p.get("hue") else 0)
        for at in [p["at"], *p.get("also", [])]: todo.append((im, at[0] + p["left"], at[1] + p["top"]))
    for other, x, y, s in also:
        for p in sorted(meta(other)["parts"], key=lambda q: q["z"]):
            im = png(other, p["name"]); im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS); todo.append((im, x + (p["at"][0] + p["left"]) * s, y + (p["at"][1] + p["top"]) * s))
    x0, y1 = min(t[1] for t in todo), max(t[2] for t in todo); x1, y0 = max(t[1] + t[0].width / PPU for t in todo), min(t[2] - t[0].height / PPU for t in todo)
    out = Image.new("RGBA", (int((x1 - x0) * PPU) + 2, int((y1 - y0) * PPU) + 2))
    for im, x, y in todo: out.alpha_composite(im, (round((x - x0) * PPU), round((y1 - y) * PPU)))
    return out.crop(out.getbbox())


def seat(m, driver, mood):
    x, y, s = m["anchors"]["driver"]; p = next(q for q in meta(driver)["parts"] if q["name"] == mood); im = png(driver, mood); im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    return im, x + p["left"] * s, y + p["top"] * s


def save(im, to, name, width=None, height=None):
    k = min(width / im.width if width else 9, height / im.height if height else 9, 1); os.makedirs(to, exist_ok=True)
    a = np.asarray(im, np.float32).copy(); a[..., :3] *= a[..., 3:] / 255; small = np.asarray(Image.fromarray(np.round(a).astype(np.uint8), "RGBA").resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS), np.float32).copy()
    al = np.maximum(small[..., 3:], 1); small[..., :3] = np.clip(small[..., :3] * 255 / al, 0, 255); Image.fromarray(np.round(small).astype(np.uint8), "RGBA").save(os.path.join(to, name + ".webp"), quality=88, method=6)


CARS = {"cargo_bike": ("duck", 0), "scooter": ("sheep", .55), "bike_trailer": ("bear", 0), "taxi": ("fox", 0), "hatchback": ("dog", 0), "van": ("hamster", .62), "steam_engine": ("owl", 0), "tram": ("raccoon", 0), "mine_cart": ("dog", 0),
        "tugboat": ("hamster", 0), "swan_boat": ("penguin", 0), "barge": ("frog", 0), "prop_plane": ("duck", 0), "jet": ("bear", 0), "blimp": ("raccoon", 0), "rocket": ("alien", 0), "ufo": ("alien", 0), "moon_buggy": ("astromouse", 0), "ice_cream_truck": ("penguin", 0), "street_sweeper": ("raccoon", 0)}
CARGO = "baguette bike_bell newspaper lunchbox helmet traffic_cone fuzzy_dice spare_tire coffee air_freshener suitcase pocket_watch whistle coal ticket anchor rubber_duck bottle life_ring crab peanuts neck_pillow black_box pilot_hat perfume moon_rock space_helmet alien_ticket star_jar tiny_planet".split()


def one(job):
    kind, n, *rest = job
    if kind == "car": who, hue = rest; save(build(n, who, hue=hue), WEB, n, 620); save(build(n, who, "wow", hue=hue), WEB, n + "_wow", 620)
    if kind == "plain": save(build(n), WEB, n, *rest)
    if kind == "bare": skip, width, name = rest; save(build(n, skip=skip), WEB, name, width)
    if kind == "house": save(build(n), WEB, n, 760); save(build(n, lit=True), WEB, n + "_lit", 760)
    if kind == "poses":
        for p in meta(n)["parts"]: im = png(n, p["name"]); save(im.crop(im.getbbox()), WEB, f"{n}_{p['name']}", 320)
    if kind == "tile": im = png(n, "tile"); im.resize((im.width // 2, im.height // 2), Image.LANCZOS).save(os.path.join(WEB, n + ".webp"), quality=88, method=6)


def main():
    os.makedirs(WEB, exist_ok=True); os.makedirs(BOOT, exist_ok=True); have = set(os.listdir(ART)); todo = [("car", n, *v) for n, v in CARS.items()] + [("plain", n, 220, 220) for n in CARGO]
    todo += [("house", n) for n in "cafe bookshop house_tall bakery snail_mail house_round cinema clock_shop laundrette".split()]
    todo += [("plain", n, 560) for n in "flower_cart button lamp_post bench planter hydrant mailbox parking_meter bus_stop street_sign bollard cafe_table sinkhole barrier cone_small sun moon cloud_a cloud_b cloud_c tree_round_spring tree_tall_spring tree_round_winter tree_tall_winter tree_round_autumn tree_round_summer bush_spring".split()]
    todo += [("plain", n, 1000) for n in ("logo", "logo_small")] + [("bare", "otto", ("bow",), 520, "otto_bare"), ("bare", "pigeon", ("cup",), 260, "pigeon"), ("plain", "otto", 520), ("plain", "rhoda", 520), ("poses", "mabel"), ("poses", "mole_crew")]
    todo += [("plain", n, 360, 360) for n in sorted(have) if n.startswith(("ic_", "w_", "fx_", "up_", "val_", "nd_", "stamp_", "item_")) or n.endswith("_bloom") or n in ("citation", "tag", "queue_sign")]
    todo += [("tile", n) for n in "lane_bike lane_road lane_rail lane_water lane_runway lane_stars paving pavement_far kerb kerb_grass skyline skyline_lit hills string_lights string_lights_lit".split()]
    for job in [t for t in todo if t[1] not in have]: print("no drawing called", job[1])
    with ProcessPoolExecutor() as many: list(many.map(one, [t for t in todo if t[1] in have]))
    save(build("logo"), BOOT, "logo", 820); save(build("otto", skip=("bow",)), BOOT, "otto", 240); save(build("cafe"), BOOT, "cafe", 420); im = png("lane_bike", "tile"); im.resize((im.width // 2, im.height // 2), Image.LANCZOS).save(os.path.join(BOOT, "lane.webp"), quality=86, method=6)
    print(len(os.listdir(WEB)), "pictures,", sum(os.path.getsize(os.path.join(WEB, f)) for f in os.listdir(WEB)) // 1024, "KB")


if __name__ == "__main__": main()
