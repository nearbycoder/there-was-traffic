"""
Packs build/art/* into game/Assets/Resources/Art.

    art/.venv/bin/python art/pack.py          (PACK_TO=<folder> writes somewhere else)

  atlas_<n>.bytes   pages for the street, premultiplied alpha (the game draws the whole street in one go from these)
  ui_<n>.bytes      pages with flattened pictures for the interface, straight alpha
                    A page is a list of drawings, each with its own palette of up to 256 colours. That takes a third of what PNG takes:
                    int count, int bytes of pixels; count x ushort (x, y from the bottom, w, h, colours); all palettes (rgba); all pixels (one byte each, rows from the top), packed with LZ4
  atlas.txt         what is where, one record per line:
    pages <street pages> <interface pages> <size>
    art <name> <poses 0/1>
    part <name> <page> <x> <y> <w> <h>  <left> <top> <width> <height>  <at x> <at y>  <spin|-> <flags> <n also> [x y]...     (flags: l lit, t text, h hue)
    anchor <name> <x> <y> <scale>          glow <x> <y> <r> <rrggbb> <power> <kind>
    tile <name> <page> <x> <y> <w> <h>  <width> <height>
    glyph <code> <page> <x> <y> <w> <h>  <left> <top> <width> <height> <advance>
    icon <name> <page> <x> <y> <w> <h>   <width> <height>   [<left> <bottom> <right> <top>: edges that do not stretch, in pixels]
Pixel rectangles have y measured from the bottom, as Unity wants it. Lengths are in units.
"""
import json, os, struct, sys
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
sys.path.insert(0, os.path.join(HERE, "kit"))
import imagequant, lz4.block, skia
from inkkit import letters, PPU, _polys, rgb, affinity, unary_union, assemble

ART = os.path.join(ROOT, "build", "art"); DEST = os.environ.get("PACK_TO") or os.path.join(ROOT, "game", "Assets", "Resources", "Art")
SIZE, PAD = 2048, 4

CARGO = """baguette bike_bell newspaper lunchbox helmet traffic_cone fuzzy_dice spare_tire coffee air_freshener suitcase pocket_watch whistle coal ticket
anchor rubber_duck bottle life_ring crab peanuts neck_pillow black_box pilot_hat perfume moon_rock space_helmet alien_ticket star_jar tiny_planet""".split()
# Only in the interface, or in both places. Everything else is only in the street.
UI_ONLY = ("ic_", "up_", "val_", "nd_", "stamp_", "fr_", "pad_", "key_", "mouse_", "touch_", "tag", "citation", "speech", "logo")
UI_AND_STREET = ("ic_hand", "pad_x", "key_tab")
UI_ALSO = set(CARGO) | {"glove", "mabel", "pigeon", "mole_crew", "taxi", "otto", "rhoda", "ic_lettuce", "ic_patience", "w_new", "w_bloom", "w_loves", "w_lovesnot"} | {f"fx_{n}" for n in "star spark heart petal leaf puff_a ring burst rays confetti_a confetti_b confetti_c note_a note_b zzz".split()} \
    | {f"item_{n}" for n in "bouquet_small bouquet_big glasses umbrella cake mitt mints".split()}
# Flowers that are plucked in the interface come as separate parts: icons "daisy.stem", "daisy.petal", "daisy.centre". Where they go is in the street's record of the same drawing.
FLOWERS = "daisy tulip sunflower rose forget_me_not dandelion cactus broccoli cauliflower flytrap plastic lavender bluebell water_lily".split()
SKIP = {"app_icon"}
# Things that are only ever seen small, far away or soft do not need full resolution in the street.
SCALE = {"skyline": .45, "skyline_lit": .45, "hills": .45, "string_lights": .6, "string_lights_lit": .6, "paving": .7, "fx_rays": .4,
         "cafe": .8, "bookshop": .68, "laundrette": .68, "clock_shop": .68, "snail_mail": .68, "cinema": .68, "bakery": .68, "house_tall": .68, "house_round": .68,
         "cloud_a": .5, "cloud_b": .5, "cloud_c": .5, "sun": .6, "moon": .7, "flower_cart": .75, "ic_lettuce": .6, "ic_patience": .6}
PREFIX = {"tree_": .62, "bush_": .62, "lane_": .85}
UI_SCALE = {"tag": .62, "logo": .75, "logo_small": .6, "citation": .7, "speech": .5, "otto": .6, "otto_bare": .6, "rhoda": .6, "pad_whole": .75}
# Frames from art/src/frames.py: how much of the left, top, right and bottom edge keeps its shape, in interface units of three pixels.
FRAMES = {"fr_card": (24, 24, 24, 25), "fr_paper": (34, 34, 34, 35), "fr_sign": (26, 26, 26, 27), "fr_blue": (26, 26, 26, 27), "fr_brown": (26, 26, 26, 27), "fr_dark": (29, 29, 29, 30), "fr_pill": (27, 26, 27, 27),
          "fr_well": (17, 17, 17, 17), **{f"fr_{c}": (22, 21, 22, 27) for c in ("yellow", "green", "red", "azure", "white", "grey")}, "fr_dot": (17, 17, 17, 17), "fr_her": (44, 25, 25, 37), "fr_him": (25, 25, 44, 37), "fr_post": (0, 8, 0, 8)}
GLYPHS = "0123456789.,+-×%KMBTQaiSxpOcNo!?:/"


def ui_only(n): return any(n == p or (p.endswith("_") and n.startswith(p)) for p in UI_ONLY) or n == "logo_small"
def to_ui(n): return ui_only(n) or n in UI_ALSO or n.endswith("_bloom")
def to_street(n): return not ui_only(n) or n in UI_ALSO or n in UI_AND_STREET


def scale_of(name):
    if name in SCALE: return SCALE[name]
    return next((s for p, s in PREFIX.items() if name.startswith(p)), 1.)


def premul(im):
    a = np.asarray(im.convert("RGBA"), np.float32).copy(); a[..., :3] *= a[..., 3:] / 255
    return Image.fromarray(np.round(a).astype(np.uint8), "RGBA")


def unpremul(im):
    """Give transparent pixels the colour of their nearest neighbour, so that filtering never pulls in black."""
    from scipy.ndimage import distance_transform_edt
    a = np.asarray(im.convert("RGBA")).copy(); clear = a[..., 3] < 8
    if clear.all() or not clear.any(): return Image.fromarray(a, "RGBA")
    _, (iy, ix) = distance_transform_edt(clear, return_indices=True); a[..., :3] = a[iy, ix, :3]
    return Image.fromarray(a, "RGBA")


def shrink(im, s):
    """Resize in premultiplied space, then back, so edges stay clean."""
    if s == 1: return im
    size = (max(1, round(im.width * s)), max(1, round(im.height * s))); a = np.asarray(premul(im).resize(size, Image.LANCZOS), np.float32).copy()
    al = np.maximum(a[..., 3:], 1e-3); a[..., :3] = np.clip(a[..., :3] * 255 / al, 0, 255); return Image.fromarray(np.round(a).astype(np.uint8), "RGBA")


def palette(im, premultiplied):
    """Up to 256 colours for one drawing, and the number of the colour of every pixel."""
    a = np.asarray(im); colours, idx = np.unique(a.reshape(-1, 4), axis=0, return_inverse=True); clear = a[..., 3] == 0
    if len(colours) > 256 - (0 if premultiplied else 16):
        q = imagequant.quantize_pil_image(im, dithering_level=0., max_colors=256 if premultiplied else 240, min_quality=0, max_quality=100); colours = np.array(q.getpalette("RGBA"), np.uint8).reshape(-1, 4); idx = np.asarray(q)
    idx = idx.reshape(a.shape[:2]).astype(np.int32); colours = colours.astype(np.float32)
    if premultiplied: colours[:, :3] *= colours[:, 3:] / 255
    elif clear.any() and not clear.all():
        # Clear pixels take the colour of the nearest visible one, so that filtering never pulls in black. Sixteen such colours are plenty.
        from scipy.ndimage import distance_transform_edt
        _, (iy, ix) = distance_transform_edt(clear, return_indices=True); near = colours[idx[iy, ix], :3][clear]; seen, inv, n = np.unique(np.round(near), axis=0, return_inverse=True, return_counts=True); best = seen[np.argsort(-n)[:16]]
        to = np.argmin(((seen[:, None] - best[None]) ** 2).sum(-1), 1); idx[clear] = len(colours) + to[inv.reshape(-1)]; colours = np.concatenate([colours, np.concatenate([best, np.zeros((len(best), 1))], 1)])
    colours, again = np.unique(np.round(colours).astype(np.uint8), axis=0, return_inverse=True); idx = again.reshape(-1)[idx]; used, idx = np.unique(idx, return_inverse=True)
    if len(used) > 256: raise SystemExit("too many colours")
    return colours[used], idx.reshape(a.shape[:2]).astype(np.uint8)


def to_pil(im): return Image.fromarray(np.array(im.toarray(colorType=skia.kRGBA_8888_ColorType, alphaType=skia.kUnpremul_AlphaType)), "RGBA")


def without(d, m, part):
    """A whole drawing with one part left out."""
    P = [p for p in m["parts"] if p["name"] != part]; x0 = min(p["at"][0] + p["left"] for p in P); y1 = max(p["at"][1] + p["top"] for p in P)
    W = max(p["at"][0] + p["left"] + p["w"] for p in P) - x0; H = y1 - min(p["at"][1] + p["top"] - p["h"] for p in P); im = Image.new("RGBA", (int(W * PPU) + 2, int(H * PPU) + 2))
    for p in P: im.alpha_composite(Image.open(os.path.join(d, p["name"] + ".png")).convert("RGBA"), (round((p["at"][0] + p["left"] - x0) * PPU), round((y1 - p["at"][1] - p["top"]) * PPU)))
    return im


def glyph(ch, k=170, size=1.0, o=.085):
    """One digit or letter with an ink contour, for the numbers that fly about in the street."""
    g = letters(ch, 0, 0, size, "Lilita", "left"); body = unary_union([g.buffer(o, 12), affinity.translate(g, .02, -.03).buffer(o, 12)])
    x0, y0, x1, y1 = body.bounds; x0 -= .02; y0 -= .02; x1 += .02; y1 += .02
    s = skia.Surface(int((x1 - x0) * k) + 1, int((y1 - y0) * k) + 1); cv = s.getCanvas(); cv.clear(0)
    for geo, col in ((body, "ink"), (g, "white")):
        p = skia.Path(); p.setFillType(skia.PathFillType.kEvenOdd)
        for q in _polys(geo):
            for r in [q.exterior, *q.interiors]: p.addPoly([skia.Point((a - x0) * k, (y1 - b) * k) for a, b in r.coords[:-1]], True)
        c = [int(v * 255) for v in rgb(col)]; cv.drawPath(p, skia.Paint(AntiAlias=True, Color=skia.ColorSetRGB(*c)))
    adv = letters(ch + "|", 0, 0, size, "Lilita", "left").bounds[2] - letters("|", 0, 0, size, "Lilita", "left").bounds[2]
    return to_pil(s.makeImageSnapshot()), x0, y1, (x1 - x0), (y1 - y0), adv


class Pages:
    """Skyline packer."""
    def __init__(self): self.pages = []

    def place(self, w, h):
        for i, sky in enumerate(self.pages):
            r = self._fit(sky, w, h)
            if r: return (i, *r)
        self.pages.append([(0, 0, SIZE)]); r = self._fit(self.pages[-1], w, h)
        if not r: raise SystemExit(f"{w}x{h} does not fit a page")
        return (len(self.pages) - 1, *r)

    def _fit(self, sky, w, h):
        best = None
        for i in range(len(sky)):
            x = sky[i][0]
            if x + w > SIZE: break
            y, left, j = 0, w, i
            while left > 0: y = max(y, sky[j][1]); left -= sky[j][2]; j += 1
            if y + h <= SIZE and (best is None or (y + h, x) < (best[1] + h, best[0])): best = (x, y)
        if not best: return None
        x, y = best; out = []
        for sx, sy, sw in sky:
            a, b = sx, sx + sw
            if b <= x or a >= x + w: out.append((sx, sy, sw)); continue
            if a < x: out.append((a, sy, x - a))
            if b > x + w: out.append((x + w, sy, b - x - w))
        out.append((x, y + h, w)); out.sort(); m = [out[0]]
        for s in out[1:]:
            if s[1] == m[-1][1]: m[-1] = (m[-1][0], s[1], m[-1][2] + s[2])
            else: m.append(s)
        sky[:] = m; return x, y


class Sheet:
    def __init__(self, stem, premultiplied): self.stem, self.pm, self.items = stem, premultiplied, []

    def put(self, lines, im, fmt, wrap=False):
        im = im if self.pm else unpremul(im); w, h = im.size; big = Image.new("RGBA", (w + 2 * PAD, h + 2 * PAD))
        if wrap:
            for dx in (-w, 0, w): big.paste(im, (PAD + dx, PAD))
            big.paste(big.crop((0, PAD, big.width, PAD + 1)).resize((big.width, PAD)), (0, 0)); big.paste(big.crop((0, PAD + h - 1, big.width, PAD + h)).resize((big.width, PAD)), (0, PAD + h))
        else: big.paste(im, (PAD, PAD))
        self.items.append((big, len(lines), fmt)); lines.append(None)

    def save(self, lines):
        pages = Pages(); spots = [(im, rec, fmt, *pages.place(*im.size)) for im, rec, fmt in sorted(self.items, key=lambda t: (-t[0].height, -t[0].width))]
        sheets = [[] for _ in pages.pages]
        for im, rec, fmt, pg, x, y in spots:
            sheets[pg].append((x, SIZE - y - im.height, im.width, im.height, *palette(im, self.pm))); w, h = im.width - 2 * PAD, im.height - 2 * PAD; lines[rec] = fmt(pg, x + PAD, SIZE - (y + PAD + h), w, h)
        for f in os.listdir(DEST):
            stem = f.split(".")[0]
            if f.startswith(self.stem + "_") and int(stem[len(self.stem) + 1:]) >= len(sheets): os.remove(os.path.join(DEST, f))
        bytes = 0
        for i, s in enumerate(sheets):
            pixels = b"".join(d[5].tobytes() for d in s); out = struct.pack("<ii", len(s), len(pixels)) + b"".join(struct.pack("<5H", *d[:4], len(d[4])) for d in s) + b"".join(d[4].tobytes() for d in s)
            out += lz4.block.compress(pixels, mode="high_compression", compression=12, store_size=False); open(os.path.join(DEST, f"{self.stem}_{i}.bytes"), "wb").write(out); bytes += len(out)
        used = sum(i[0].width * i[0].height for i in self.items) / (SIZE * SIZE); print(f"{self.stem}: {len(self.items)} pictures on {len(sheets)} pages ({used:.2f} pages of pixels), {bytes // 1024} KB")
        return len(sheets)


def main():
    lines = []; street = Sheet("atlas", True); ui = Sheet("ui", False); os.makedirs(DEST, exist_ok=True)
    for name in sorted(os.listdir(ART)):
        d = os.path.join(ART, name); f = os.path.join(d, "meta.json")
        if name in SKIP or not os.path.exists(f): continue
        m = json.load(open(f)); s = scale_of(name)
        if "tile" in m:
            im = shrink(Image.open(os.path.join(d, "tile.png")).convert("RGBA"), s); tw, th = m["tile"]
            street.put(lines, im, lambda p, x, y, w, h, name=name, tw=tw, th=th: f"tile {name} {p} {x} {y} {w} {h} {tw} {th}", wrap=True); continue
        if to_street(name):
            lines.append(f"art {name} {int(bool(m.get('poses')))}")
            for p in sorted(m["parts"], key=lambda q: q["z"]):
                im = Image.open(os.path.join(d, p["name"] + ".png")).convert("RGBA"); box = im.getbbox() or (0, 0, 1, 1)
                left, top = p["left"] + box[0] / PPU, p["top"] - box[1] / PPU; W, H = (box[2] - box[0]) / PPU, (box[3] - box[1]) / PPU
                flags = "".join(c for c, k in (("l", "lit"), ("t", "text"), ("h", "hue")) if p.get(k)) or "-"; also = p.get("also", [])
                street.put(lines, shrink(im.crop(box), s), lambda pg, x, y, w, h, p=p, left=left, top=top, W=W, H=H, flags=flags, also=also:
                    f"part {p['name']} {pg} {x} {y} {w} {h} {left:.4f} {top:.4f} {W:.4f} {H:.4f} {p['at'][0]:.4f} {p['at'][1]:.4f} {p['spin'] or '-'} {flags} {len(also)}" + "".join(f" {a:.4f} {b:.4f}" for a, b in also))
            for k, (x, y, sc) in m["anchors"].items(): lines.append(f"anchor {k} {x:.4f} {y:.4f} {sc:.3f}")
            for x, y, r, c, pw, kind in m["glows"]: lines.append(f"glow {x:.3f} {y:.3f} {r:.3f} {c[1:]} {pw:.2f} {kind}")
        if to_ui(name):
            def icon(key, im):
                u = UI_SCALE.get(key, UI_SCALE.get(name, 1.))
                box = im.getbbox() or (0, 0, 1, 1); im = im.crop(box); W, H = im.width / PPU, im.height / PPU
                l, t, r, b = [3 * v for v in FRAMES.get(key, (0, 0, 0, 0))]; edges = f" {l} {b} {r} {t}" if key in FRAMES else ""
                ui.put(lines, shrink(im, u), lambda p, x, y, w, h: f"icon {key} {p} {x} {y} {w} {h} {W:.3f} {H:.3f}" + edges)
            if m.get("poses"):
                for p in m["parts"]: icon(f"{name}.{p['name']}", Image.open(os.path.join(d, p["name"] + ".png")).convert("RGBA"))
            else: icon(name, to_pil(assemble(name)[0]))
            if name == "otto": icon("otto_bare", without(d, m, "bow"))                # as he is on the first run
        if name in FLOWERS:
            for p in m["parts"]:
                im = Image.open(os.path.join(d, p["name"] + ".png")).convert("RGBA"); im = im.crop(im.getbbox()); W, H = im.width / PPU, im.height / PPU
                ui.put(lines, shrink(im, .85), lambda pg, x, y, w, h, key=f"{name}.{p['name']}", W=W, H=H: f"icon {key} {pg} {x} {y} {w} {h} {W:.3f} {H:.3f}")
    for ch in GLYPHS:
        im, left, top, W, H, adv = glyph(ch); street.put(lines, im, lambda p, x, y, w, h, ch=ch, left=left, top=top, W=W, H=H, adv=adv: f"glyph {ord(ch)} {p} {x} {y} {w} {h} {left:.4f} {top:.4f} {W:.4f} {H:.4f} {adv:.4f}")
    # built-in helpers: a white square, soft light, a headlight beam, a ground shadow
    def func(n, w, h, f, W, H):
        yy, xx = np.mgrid[0:h, 0:w]; a = np.clip(f((xx + .5) / w * 2 - 1, 1 - (yy + .5) / h * 2), 0, 1); im = np.full((h, w, 4), 255, np.uint8); im[..., 3] = np.round(a * 255)
        lines.append(f"art {n} 0"); street.put(lines, Image.fromarray(im, "RGBA"), lambda p, x, y, pw, ph: f"part main {p} {x} {y} {pw} {ph} {-W / 2} {H / 2} {W} {H} 0 0 - - 0")
    func("_white", 8, 8, lambda x, y: np.ones_like(x), 1, 1)
    func("_glow", 160, 160, lambda x, y: np.clip(1 - np.hypot(x, y), 0, 1) ** 2.1, 2, 2)
    func("_beam", 256, 128, lambda x, y: np.clip(1 - (x + 1) / 2, 0, 1) ** 1.5 * np.clip(1 - np.abs(y) / (.10 + .9 * (x + 1) / 2), 0, 1) ** .9 * np.clip((x + 1) * 14, 0, 1), 2, 1)
    func("_shadow", 160, 48, lambda x, y: np.clip((1 - np.hypot(x, y)) * 5, 0, 1), 2, .6)
    func("_soft", 128, 128, lambda x, y: np.clip(1.15 - np.hypot(x, y) * 1.15, 0, 1) ** 1.2, 2, 2)
    func("_disc", 256, 256, lambda x, y: np.clip((1 - np.hypot(x, y)) * 64, 0, 1), 2, 2)
    n, u = street.save(lines), ui.save(lines)
    open(os.path.join(DEST, "atlas.txt"), "w").write(f"pages {n} {u} {SIZE}\n" + "\n".join(lines) + "\n")


if __name__ == "__main__": main()
