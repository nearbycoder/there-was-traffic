"""
Smaller versions of the pictures from the game, so that a phone does not load what a big screen needs.

    art/.venv/bin/python art/web_media.py

Reads web/media/shot-*.webp, phone-*.webp and trailer.jpg and writes <name>-<width>.webp next to them; web/index.html offers
them to the browser with srcset. Run it again whenever one of the originals has changed: the script says which ones were stale.
"""
import os, re
from PIL import Image
MEDIA = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "web", "media")
WIDTHS = {"shot": (480, 800, 1120), "phone": (180, 360), "trailer": (800, 1120)}


def main():
    for f in sorted(os.listdir(MEDIA)):
        name, end = os.path.splitext(f); kind = name.split("-")[0]
        if kind not in WIDTHS or end not in (".webp", ".jpg") or re.search(r"-\d{3,4}$", name): continue
        full = os.path.join(MEDIA, f); im = Image.open(full).convert("RGB"); made = []
        for w in WIDTHS[kind]:
            out = os.path.join(MEDIA, f"{name}-{w}.webp")
            if os.path.exists(out) and os.path.getmtime(out) >= os.path.getmtime(full): continue
            im.resize((w, round(im.height * w / im.width)), Image.LANCZOS).save(out, quality=78, method=6); made.append(f"{w}: {os.path.getsize(out) // 1024} KB")
        if made: print(name, ", ".join(made))


if __name__ == "__main__": main()
