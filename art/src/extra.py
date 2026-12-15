"""Small additions made while putting the street together: eyelids for the snails, and what the ice cream truck shouts."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit")); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from inkkit import *
from effects import _bend, _fit, _ink_letters, _row, _sfx


# ---- eyelids: the pivot is the middle of an eyeball, the same size as in hero.py -------------------
def _lids(name, skin, lashes):
    a = Art(name, bg="paving"); ball = lambda: ell(0, 0, .165, .175)
    def lash(y, up):                                                  # two flicks at the outer corner
        if lashes:
            for s in (-14, 18): a.line([(math.cos(math.radians(s)) * .15, y + math.sin(math.radians(s)) * .10), (math.cos(math.radians(s)) * .245, y + up + math.sin(math.radians(s)) * .17)], .032)
    with a.part("shut", plain=True):
        a.add(ball(), skin, shade=.03); a.mark(blob([(-.10, .06), (-.02, .125), (.07, .10), (0, .085)]), light(skin, 1.4), .8)
        a.line([(-.125, -.005), (-.06, -.052), (.01, -.064), (.08, -.048), (.135, .002)], .040); lash(-.01, -.03)
    with a.part("joy", plain=True):
        a.add(ball(), skin, shade=.03); a.line([(-.120, -.055), (-.065, .020), (.005, .044), (.075, .018), (.130, -.058)], .044); lash(.0, .02)
    with a.part("low", plain=True):
        half = ball() & poly([(-.3, .012), (.3, -.004), (.3, .4), (-.3, .4)], 0)
        a.add(half, skin, shade=.02, line=False); a.line([(-.168, .012), (-.06, .004), (.06, .0), (.170, -.004)], .034, taper=False)
        if lashes: a.line([(.15, .0), (.245, -.035)], .032)
    a.save()


def otto_lids(): _lids("otto_lids", "snail", False)
def rhoda_lids(): _lids("rhoda_lids", "#f9d7ea", True)


# ---- flavours ---------------------------------------------------------------------------------------
def w_pistachio():
    a = _sfx("w_pistachio"); L = _row("PISTACHIO!", "Lilita", 1, .06, [1.08, .94, .98, 1.0, .96, .98, 1.0, .94, 1.06, 1.12], [6, -3, 3, -2, 2, -3, 3, -2, 4, -9], [.02, .06, .0, .05, .0, .05, .0, .06, .0, .05])
    _ink_letters(a, _fit(L, 2.05), "#b5dd6c", "#3f7f4a"); a.save()


def w_strawberry():
    a = _sfx("w_strawberry"); L = _row("STRAWBERRY!", "Lilita", 1, .06, None, [5, -3, 3, -2, 2, -3, 3, -2, 3, -4, -9], [.0, .06, .0, .06, .0, .06, .0, .06, .0, .06, .03])
    L = [_bend(g, lambda x, y: (x, y + .030 * math.cos(x * 1.1))) for g in L]
    _ink_letters(a, _fit(L, 2.25), "#ff6f9f", "#9c2358"); a.save()


def w_vanilla():
    a = _sfx("w_vanilla"); L = _row("VANILLA!", "Lilita", 1, .06, [1.10, .96, 1.0, .98, 1.0, 1.0, .98, 1.12], [7, -3, 2, -2, 3, -2, 3, -10], [.0, .05, .0, .06, .0, .05, .0, .05])
    _ink_letters(a, _fit(L, 1.80), "#fff0bd", "#c98a3c"); a.save()


if __name__ == "__main__":
    draw(otto_lids, rhoda_lids, w_pistachio, w_strawberry, w_vanilla, sheet="sheet_extra", cols=3)
