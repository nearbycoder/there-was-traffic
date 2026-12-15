"""
Small copies of the two fonts for the web page and the loading screen.

    art/.venv/bin/python art/web_fonts.py

Only the letters a page in English needs. The licence reserves the name of Lilita One for the original,
so the small copy is called "Street Display".
"""
import os
from fontTools import subset
from fontTools.ttLib import TTFont
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
SITE = os.path.join(ROOT, "web", "fonts"); BOOT = os.path.join(ROOT, "game", "Assets", "WebGLTemplates", "Street", "boot")
LETTERS = "".join(map(chr, range(32, 127))) + " ×·–—‘’“”…←→↓©é★✓"


def small(source, name, family, *places):
    source = os.path.join(HERE, "fonts", source)
    f = TTFont(source); o = subset.Options(); o.layout_features = ["kern", "liga", "calt", "tnum"]; o.hinting = False; o.name_IDs = [0, 1, 2, 3, 4, 5, 6, 13, 14]; o.flavor = "woff2"
    s = subset.Subsetter(o); s.populate(text=LETTERS); s.subset(f)
    if family:
        for r in f["name"].names:
            if r.nameID in (1, 3, 4, 6): r.string = family.replace(" ", "") if r.nameID == 6 else family
    f.flavor = "woff2"
    for to in places: os.makedirs(to, exist_ok=True); f.save(os.path.join(to, name + ".woff2")); print(name, os.path.getsize(os.path.join(to, name + ".woff2")))


small("LilitaOne-Regular.ttf", "lilita", "Street Display", SITE, BOOT)
small("Overpass-Bold.ttf", "overpass", None, BOOT)
small("Overpass-SemiBold.ttf", "overpass-600", None, SITE)
small("Overpass-Black.ttf", "overpass-900", None, SITE)
