"""Stretchable frames for the interface: cards, signs, buttons, bubbles. Cut in nine by the game (see FRAMES in art/pack.py).

One interface unit is .015 here, which makes three pixels: enough for sharp lines on a phone.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "kit"))
from inkkit import *

U = .015


def _frame(name, w, h, r, color, lip=0, ink=3.6, inset=None, gloss=True, shade=2.2, extra=None, lipcolor=None, wobble=.55):
    """A rounded box of w by h units. lip: how thick its lower edge is, like the side of a key. inset: colour of a line inside the edge."""
    a = Art(name, bg="paving", outer=ink * U, inner=.016, wobble=wobble); W, H, R = w * U, h * U, r * U
    with a.part("main"):
        if lip: a.add(rrect(0, 0, W, H, R), lipcolor or shadow(color, 1.5), shade=False, line=False)
        g = rrect(0, lip * U, W, H - lip * U, R)
        a.add(g, color, shade=False, line=.018 if lip else False)
        if shade: a.mark((g - move(g, -shade * U * .8, shade * U)), shadow(color, .9))
        if inset:
            o = 4.2 * U; q = g.buffer(-o, 12); a.mark(q - q.buffer(-2.1 * U, 12), inset)
        if gloss:
            q = g.buffer(-3.2 * U, 12); band = (q - move(q, 1.6 * U, -1.9 * U)) & poly([(-1, H * .52), (W * .40, H * .52), (W * .62, H + 1), (-1, H + 1)], 0)
            if not inset: a.mark(band.buffer(-.004).buffer(.004), light(color, 2.2), .9)
        if extra: extra(a, g, W, H)
    a.save()


def fr_card(): _frame("fr_card", 84, 84, 17, "cream", shade=2.6)
def fr_paper(): _frame("fr_paper", 120, 120, 26, "#fff6e0", ink=4.4, shade=3.4)
def fr_sign(): _frame("fr_sign", 96, 84, 18, "sign_green", inset="white", shade=2.4)
def fr_blue(): _frame("fr_blue", 96, 84, 18, "sign_blue", inset="white", shade=2.4)
def fr_brown(): _frame("fr_brown", 96, 84, 18, "sign_brown", inset="white", shade=2.4)
def fr_dark(): _frame("fr_dark", 96, 84, 22, "#46356e", ink=3.8, shade=3)
def fr_pill(): _frame("fr_pill", 72, 48, 23, "#3d2d63", ink=3.2, shade=2.2)
def fr_well(): _frame("fr_well", 60, 60, 13, "#e9d8b4", ink=2.4, shade=0, gloss=False)

def fr_yellow(): _frame("fr_yellow", 84, 60, 16, "taxi", lip=6)
def fr_green(): _frame("fr_green", 84, 60, 16, "#5fd35a", lip=6, lipcolor="#1c8a63")
def fr_red(): _frame("fr_red", 84, 60, 16, "red", lip=6)
def fr_azure(): _frame("fr_azure", 84, 60, 16, "#56aef7", lip=6)
def fr_white(): _frame("fr_white", 84, 60, 16, "white", lip=6, lipcolor="#b9b0d6")
def fr_grey(): _frame("fr_grey", 84, 60, 16, "#b3a9c9", lip=4, gloss=False)

def fr_round(): _frame("fr_round", 72, 72, 36, "cream", lip=5, lipcolor="#d8b98a")
def fr_dot(): _frame("fr_dot", 30, 30, 15, "red", ink=2.8, shade=1.6)


def _bubble(name, color, left):
    a = Art(name, bg="paving", outer=3.4 * U, inner=.016, wobble=.5); W, H = 92 * U, 60 * U; t = 9 * U
    g = rrect(0, t, W, H - t, 20 * U)
    tail = blob([(8 * U, t + 18 * U), (3 * U, t + 4 * U), (-9 * U, t - 7 * U), (8 * U, t - 5 * U), (26 * U, t + 2 * U), (26 * U, t + 14 * U)])
    g = unary_union([g, tail]); g = g if left else flip(g, W / 2)
    with a.part("main"):
        a.add(g, color, shade=False, line=False); a.mark(g - move(g, -1.8 * U, 2.4 * U), shadow(color, .8))
    a.save()


def fr_her(): _bubble("fr_her", "white", True)
def fr_him(): _bubble("fr_him", "#a5ec9b", False)


# ---- the gantry the signs hang on ------------------------------------------------------------------
def fr_post():
    a = Art("fr_post", bg="paving", outer=3.4 * U, inner=.016, wobble=.35)
    with a.part("main"):
        g = a.add(rrect(0, 0, 18 * U, 90 * U, 2 * U), "steel", shade=False, line=False); a.mark(rrect(11.5 * U, -.1, 8 * U, 2, 0) & g, shadow("steel", 1)); a.mark(rrect(3.2 * U, -.1, 2.6 * U, 2, 0) & g, "chrome")
    a.save()


def fr_cap():
    a = Art("fr_cap", bg="paving", outer=3.4 * U, inner=.018)
    with a.part("main"): a.add(rrect(0, 0, 30 * U, 11 * U, 5 * U), "steel", shade=.03); a.add(ell(15 * U, 15 * U, 8 * U, 7 * U), "taxi", shade=.03)
    a.save()


def fr_bolt():
    a = Art("fr_bolt", bg="paving", outer=2.2 * U, inner=.014, wobble=.3)
    with a.part("main"): a.add(ell(0, 0, 4.4 * U), "steel", shade=.02); a.line([(-2.6 * U, -1.6 * U), (2.6 * U, 1.6 * U)], .022, "iron", taper=False)
    a.save()


def fr_flag():
    """The sticker on a row that was not there a minute ago."""
    a = Art("fr_flag", bg="paving", outer=3 * U, inner=.016, wobble=.5)
    with a.part("main"):
        n = 14; g = star(0, 0, n, 25 * U, 21 * U, 6, .02); a.add(g, "rose", shade=.035); L = letters("NEW", 0, -6.4 * U, 15.5 * U, "Lilita"); a.mark(turn(L, 12), "white", clip=False)
    a.save()


ALL = [fr_card, fr_paper, fr_sign, fr_blue, fr_brown, fr_dark, fr_pill, fr_well, fr_yellow, fr_green, fr_red, fr_azure, fr_white, fr_grey, fr_round, fr_dot, fr_her, fr_him, fr_post, fr_cap, fr_bolt, fr_flag]
if __name__ == "__main__": draw(*ALL, sheet="sheet_frames", cols=6)
