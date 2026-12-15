using System;
using System.Collections.Generic;
using UnityEngine;

namespace Traffic;

/// <summary>The button's dot display: 5 x 7 letters that stand still when they fit and scroll when they do not.</summary>
public sealed class Dots
{
    // Seven rows per letter, five dots each, as base-32 digits (0-9 a-v): bit 4 is the left dot.
    static readonly Dictionary<char, string> font = new()
    {
        ['A'] = "ehhvhhh", ['B'] = "uhhuhhu", ['C'] = "ehggghe", ['D'] = "uhhhhhu", ['E'] = "vgguggv", ['F'] = "vgguggg", ['G'] = "ehgnhhf", ['H'] = "hhhvhhh", ['I'] = "e44444e", ['J'] = "72222ic", ['K'] = "hikokih", ['L'] = "ggggggv", ['M'] = "hrllhhh",
        ['N'] = "hhpljhh", ['O'] = "ehhhhhe", ['P'] = "uhhuggg", ['Q'] = "ehhhlid", ['R'] = "uhhukih", ['S'] = "fgge11u", ['T'] = "v444444", ['U'] = "hhhhhhe", ['V'] = "hhhhha4", ['W'] = "hhhllla", ['X'] = "hha4ahh", ['Y'] = "hhha444", ['Z'] = "v1248gv",
        ['0'] = "ehjlphe", ['1'] = "4c4444e", ['2'] = "eh1248v", ['3'] = "v2421he", ['4'] = "26aiv22", ['5'] = "vgu11he", ['6'] = "68guhhe", ['7'] = "v124888", ['8'] = "ehhehhe", ['9'] = "ehhf12c",
        ['.'] = "00000cc", [','] = "0000c48", ['!'] = "4444404", ['?'] = "eh12404", [':'] = "0cc0cc0", ['\''] = "c480000", ['('] = "2488842", [')'] = "8422248", ['-'] = "000v000", ['+'] = "044v440", ['%'] = "op248j3", ['/'] = "01248g0",
        ['×'] = "00ha4ah", ['<'] = "248g842", ['>'] = "8421248", ['*'] = "04lel40", ['&'] = "cikcali", ['"'] = "aaa0000",
        ['$'] = "4elkelu", ['#'] = "aavavaa", ['_'] = "000000v", ['='] = "00v0v00", ['|'] = "4444444", [' '] = "0000000",
        ['^'] = "04evvv0", ['~'] = "008l200",
    };

    const float Pitch = .0405f, ScrollSpeed = 27;
    const int Columns = 42;

    readonly Part dot;
    string text = ""; float age, hold; int width;
    string after; bool blink;

    public Color32 Color = Paint.Amber;
    public float Night;
    /// <summary>True when the current line has been shown long enough (or has scrolled through).</summary>
    public bool Done => age > hold;

    public Dots(Art button) { dot = button["dot"]; }

    static int Wide(string s) => s.Length * 6 - 1;

    /// <param name="stay">seconds a line that fits stays on</param>
    public void Show(string line, float stay = 2.5f, string then = null, bool flashing = false, bool atOnce = false)
    {
        text = line.ToUpperInvariant(); age = atOnce ? .5f : 0; width = Wide(text); after = then; blink = flashing;
        hold = width <= Columns ? age + stay : (width + Columns) / ScrollSpeed;
    }

    public string Text => text;

    public void Step(float dt)
    {
        age += dt;
        if (after != null && age > hold) { var a = after; Show(a); }
    }

    public void Draw(Ink ink, in Pose button, Vector2 centre, float flash)
    {
        if (dot == null || text.Length == 0) return;
        bool fits = width <= Columns;
        float shift = fits ? (Columns - width) / 2f : Columns - age * ScrollSpeed;
        if (fits) shift = Mathf.Floor(shift);
        if (blink && fits && Mathf.Repeat(age, .9f) > .62f) return;
        int wipe = fits ? (int)(age * 160) : 999;      // letters that fit are written on from the left
        var bright = Color32.Lerp(Color, Paint.White, .25f + flash * .7f);
        int c0 = Mathf.FloorToInt(shift);
        for (int i = 0; i < text.Length; i++)
        {
            int col = c0 + i * 6; if (col > Columns || col < -5) continue;
            if (!font.TryGetValue(text[i], out var rows)) continue;
            for (int r = 0; r < 7; r++)
            {
                char ch = rows[r]; int bits = ch <= '9' ? ch - '0' : ch - 'a' + 10;
                for (int b = 0; b < 5; b++)
                {
                    if ((bits >> (4 - b) & 1) == 0) continue;
                    int x = col + b; if (x < 0 || x >= Columns || x > wipe) continue;
                    ink.Draw(dot, button.Move(centre.x + (x - Columns / 2f + .5f) * Pitch, centre.y + (3 - r) * Pitch).Scale(.64f), bright, Fx.Lit);
                }
            }
        }
        var p = button.Point(centre.x, centre.y); float s = Mathf.Abs(button.Ax);
        ink.Light(p.x, p.y, 1.05f * s, Color, .16f + .10f * Night + flash * .3f);
    }
}
