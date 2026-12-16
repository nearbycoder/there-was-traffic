"""
Makes the app icons of every platform from build/art/app_icon (drawn by art/src/icons.py).

    art/.venv/bin/python art/app_icons.py

  game/Assets/Icons/icon.png         whole square, for iOS and everything that rounds its own corners
                    icon_mac.png     rounded square with air around it, for macOS, Windows and Linux
                    icon_round.png   circle, for old Android launchers
                    icon_back/_front.png   the two layers of an Android adaptive icon; a launcher shows the middle two thirds and lets them slide
                    icon_mono.png    Otto in one colour, for Android's themed icons
                    launch.png       Otto alone, for the moment in which a phone starts the game
  web/icons/                         the same for the web page
"""
import json, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); FROM = os.path.join(ROOT, "build", "art", "app_icon"); TO = os.path.join(ROOT, "game", "Assets", "Icons"); WEB = os.path.join(ROOT, "web", "icons")
N = 1024


def layer(name): return Image.open(os.path.join(FROM, name + ".png")).convert("RGBA").resize((N, N), Image.LANCZOS)


def stack(*ims):
    out = ims[0].copy()
    for i in ims[1:]: out = Image.alpha_composite(out, i)
    return out


def mask(shape, big=4):
    m = Image.new("L", (N * big, N * big), 0); d = ImageDraw.Draw(m); shape(d, big); return m.resize((N, N), Image.LANCZOS)


def spread(im, share):
    """Shrinks the picture to the middle and continues its outermost pixels to the edge."""
    size = round(N * share); a = np.asarray(im.resize((size, size), Image.LANCZOS)); low = (N - size) // 2
    return Image.fromarray(np.pad(a, ((low, N - size - low), (low, N - size - low), (0, 0)), mode="edge"), "RGBA")


def rounded(im, size, radius):
    """A rounded square of this size in the middle, with a soft shadow under it."""
    low = (N - size) // 2; m = mask(lambda d, k: d.rounded_rectangle((low * k, low * k, (low + size) * k, (low + size) * k), radius * k, fill=255))
    face = Image.new("RGBA", (N, N)); face.paste(im.resize((size, size), Image.LANCZOS), (low, low)); face.putalpha(Image.fromarray((np.asarray(face.getchannel("A"), np.float32) * np.asarray(m, np.float32) / 255).astype(np.uint8)))
    shade = Image.new("RGBA", (N, N), (30, 16, 50, 0)); shade.putalpha(Image.fromarray((np.asarray(m.filter(ImageFilter.GaussianBlur(14)), np.float32) * .34).astype(np.uint8))); under = Image.new("RGBA", (N, N)); under.paste(shade, (0, 12), shade)
    return Image.alpha_composite(under, face)


def plain(im):
    """White shapes with the ink lines cut out, in the middle of the safe area."""
    a = np.asarray(im, np.float32); light = a[..., :3].max(-1); m = np.clip((light - 95) / 60, 0, 1) * a[..., 3]; out = np.full(a.shape, 255, np.uint8); out[..., 3] = m.astype(np.uint8); o = Image.fromarray(out, "RGBA"); o = o.crop(o.getbbox())
    k = N * .50 / max(o.size); o = o.resize((round(o.width * k), round(o.height * k)), Image.LANCZOS); c = Image.new("RGBA", (N, N), (255, 255, 255, 0)); c.alpha_composite(o, ((N - o.width) // 2, (N - o.height) // 2)); return c


def figure(name, k=200):
    """Somebody from build/art with all parts in place. k: pixels per unit there."""
    at = os.path.join(os.path.dirname(FROM), name); c = Image.new("RGBA", (N, N))
    for p in sorted(json.load(open(os.path.join(at, "meta.json")))["parts"], key=lambda q: q["z"]): c.alpha_composite(Image.open(os.path.join(at, p["name"] + ".png")).convert("RGBA"), (round(N / 2 + (p["at"][0] + p["left"]) * k), round(N * .7 - (p["at"][1] + p["top"]) * k)))
    o = c.crop(c.getbbox()); c = Image.new("RGBA", (N, N)); c.alpha_composite(o, ((N - o.width) // 2, (N - o.height) // 2)); return c


def main():
    os.makedirs(TO, exist_ok=True); os.makedirs(WEB, exist_ok=True); figure("otto").save(os.path.join(TO, "launch.png"), optimize=True)
    back, button, otto = layer("back"), layer("button"), layer("otto"); whole = stack(back, button, otto)
    whole.convert("RGB").save(os.path.join(TO, "icon.png")); rounded(whole, 824, 186).save(os.path.join(TO, "icon_mac.png"))
    disc = whole.copy(); disc.putalpha(mask(lambda d, k: d.ellipse((8 * k, 8 * k, (N - 8) * k, (N - 8) * k), fill=255))); disc.save(os.path.join(TO, "icon_round.png"))
    share = .66; stack(spread(back, share), spread(button, share)).convert("RGB").save(os.path.join(TO, "icon_back.png")); spread(otto, share).save(os.path.join(TO, "icon_front.png"))
    plain(otto).save(os.path.join(TO, "icon_mono.png")); tile = rounded(whole, 1000, 224)
    for n, im in (("favicon-32", tile), ("favicon-64", tile), ("icon-192", tile), ("icon-512", tile)): im.resize((int(n.split("-")[1]),) * 2, Image.LANCZOS).save(os.path.join(WEB, n + ".png"), optimize=True)
    whole.convert("RGB").resize((180, 180), Image.LANCZOS).save(os.path.join(WEB, "apple-touch-icon.png"), optimize=True)
    stack(spread(back, .82), spread(button, .82), spread(otto, .82)).convert("RGB").resize((512, 512), Image.LANCZOS).save(os.path.join(WEB, "icon-maskable-512.png"), optimize=True)


main()
