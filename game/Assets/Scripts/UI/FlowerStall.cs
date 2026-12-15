using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>A picture drawn with the pen. It is drawn again only when it gets a new place.</summary>
public sealed class FlowerCanvas : VisualElement
{
    /// <summary>Size of the details: 1 on a big screen.</summary>
    public float K = 1;

    public FlowerCanvas(string css, Action<FlowerPen, float, float, float> draw)
    {
        pickingMode = PickingMode.Ignore; this.Css("fl-canvas").Css(css);
        generateVisualContent += c => { var r = contentRect; if (r.width > 2 && r.height > 2) draw(new FlowerPen(c, K), r.width, r.height, K); };
    }

    public void Put(Rect r, float k) { FlowerStall.Put(this, r); K = k; MarkDirtyRepaint(); }
}

/// <summary>Mabel's cart from close by: everything on it that stands still. Every drawing gets its width, its height and the size of its details. The colours are those of art/src/flowers.py.</summary>
public static class FlowerStall
{
    static readonly Color32
        wood = Feel.Hex(0xe2a05c), woodLight = Feel.Hex(0xf0c88a), woodDark = Feel.Hex(0xce7655), trim = Feel.Hex(0xb4693c), trimDark = Feel.Hex(0x9a433d), slate = Feel.Hex(0x43386b),
        rose = Paint.Rose, roseDark = Feel.Hex(0xbe36a4), cream = Paint.Cream, creamDark = Feel.Hex(0xdec2aa), orange = Paint.Orange, orangeDark = Feel.Hex(0xe96348),
        chrome = Feel.Hex(0xe4ebf5), chromeDark = Feel.Hex(0xb9b3d6), steel = Feel.Hex(0xa9b4cb), chalk = Feel.Hex(0xfffdf6), chalkDark = Feel.Hex(0xdbd6f0),
        leaf = Feel.Hex(0x3fa956), leafDark = Feel.Hex(0x11866b), pine = Feel.Hex(0x1f7d60), pineDark = Feel.Hex(0x005c5a), cloud = Feel.Hex(0xcf9fd0), cloudDark = Feel.Hex(0xaf80c6);
    static readonly Color32[] bulbs = { Feel.Hex(0xffc1dc), Feel.Hex(0x86e6c6), Feel.Hex(0xffe993) };

    /// <summary>Gives an element its place, in units of its parent.</summary>
    public static void Put(this VisualElement e, Rect r) { e.style.left = r.x; e.style.top = r.y; e.style.width = r.width; e.style.height = r.height; }

    static Color32 Ink(float alpha) => Feel.Fade(Paint.Ink, alpha);
    static Color32 Light(float alpha) => Feel.Fade(Paint.White, alpha);

    /// <summary>Width of a contour. It shrinks less than the things it goes around.</summary>
    static float Contour(float k) => 4.4f * Mathf.Lerp(1, k, .6f);

    /// <summary>Colours from top to bottom, evenly spread.</summary>
    static FillGradient Down(float from, float to, params uint[] colors)
    {
        var keys = new GradientColorKey[colors.Length]; for (int i = 0; i < keys.Length; i++) keys[i] = new GradientColorKey(Feel.Hex(colors[i]), i / (keys.Length - 1f));
        var g = new Gradient(); g.SetKeys(keys, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
        return FillGradient.MakeLinearGradient(g, new Vector2(0, from), new Vector2(0, to), AddressMode.Clamp);
    }

    // ---- the evening ------------------------------------------------------------------------------

    /// <summary>The evening behind the cart: sky, a low sun and the roofs of the town.</summary>
    public static void Sky(FlowerPen p, float w, float h, float k)
    {
        float x = w * .46f, y = h * .86f, r = Mathf.Min(h * .30f, 190 * k); p.Box(0, 0, w, h).Fill(Down(0, h, 0x4c3b8c, 0x6f5bb5, 0x9a71c2, 0xe58fa8, 0xffbd8a));
        p.Oval(x, y, r * 1.9f, r * 1.9f).Fill(Feel.Hex(0xffd9a0, 26)); p.Oval(x, y, r * 1.42f, r * 1.42f).Fill(Feel.Hex(0xffd9a0, 40)); p.Oval(x, y, r, r).Fill(Down(y - r, y + r, 0xffe9b4, 0xffb27a));
        Town(p, w, h, k, 1.45f, 3, Feel.Hex(0xa66bb4), Feel.Hex(0xffd79a, 150)); Town(p, w, h, k, 1, 31, Feel.Hex(0x7d519f), Feel.Hex(0xffe3a0, 235));
    }

    /// <summary>One row of houses: round trees, gables, hip roofs and flat ones, some with a chimney, some with light.</summary>
    static void Town(FlowerPen p, float w, float h, float k, float tall, int seed, Color32 color, Color32 lit)
    {
        for (float x = -20 * k; x < w + 20 * k; seed++)
        {
            float a = Feel.Hash(seed), b = Feel.Hash(seed * 7 + 1), wide = (58 + 46 * a) * k, up = (44 + 46 * b) * k * tall, top = h - up, roof = wide * .42f; int kind = (int)(Feel.Hash(seed * 3 + 5) * 4);
            if (kind == 0)
            {
                p.Oval(x + wide * .3f, top + 16 * k, wide * .42f, wide * .40f).Fill(color); p.Oval(x + wide * .72f, top + 26 * k, wide * .36f, wide * .36f).Fill(color);
                p.Box(x, top + 24 * k, wide, up).Fill(color); x += wide * .9f; continue;
            }
            if (kind == 1) p.Shape(2 * k, x, h + 4, x, top, x + wide / 2, top - roof, x + wide, top, x + wide, h + 4).Fill(color);
            else if (kind == 2) p.Shape(3 * k, x, h + 4, x, top, x + wide * .16f, top - roof * .7f, x + wide * .84f, top - roof * .7f, x + wide, top, x + wide, h + 4).Fill(color);
            else p.Box(x, top - 8 * k, wide, up + 12 * k, 4 * k).Fill(color);
            if (b > .4f) p.Box(x + wide * .68f, top - roof * .95f, 9 * k, roof, 2 * k).Fill(color);
            for (int i = 0; i < 2; i++) if (Feel.Hash(seed * 11 + i) > .45f) p.Box(x + wide * (.22f + .36f * i), top + 12 * k, 10 * k, 13 * k, 3 * k).Fill(lit);
            x += wide + 3 * k;
        }
    }

    /// <summary>A flat cloud with its own shadow underneath.</summary>
    public static void Cloud(FlowerPen p, float w, float h, float k)
    {
        p.Box(0, h * .68f, w, h * .32f, h * .16f).Fill(cloudDark); p.Box(0, h * .60f, w, h * .28f, h * .14f).Fill(cloud);
        p.Oval(w * .36f, h * .43f, w * .18f, h * .43f).Fill(cloud); p.Oval(w * .61f, h * .55f, w * .15f, h * .31f).Fill(cloud);
        p.Line(w * .25f, h * .38f, w * .28f, h * .23f, w * .36f, h * .14f).Edge(4 * k, cloudDark);
    }

    /// <summary>This one looks like somebody.</summary>
    public static void SnailCloud(FlowerPen p, float w, float h, float k)
    {
        foreach (float x in new[] { .73f, .86f }) { p.Line(w * .79f, h * .62f, w * x, h * .16f).Edge(9 * k, cloud); p.Oval(w * x, h * .13f, 8 * k, 8 * k).Fill(cloud); }
        p.Box(0, h * .74f, w, h * .26f, h * .13f).Fill(cloudDark); p.Box(0, h * .68f, w, h * .22f, h * .11f).Fill(cloud);
        p.Oval(w * .38f, h * .44f, h * .43f, h * .43f).Fill(cloud); p.Oval(w * .79f, h * .62f, w * .10f, h * .25f).Fill(cloud);
        var turns = new float[40]; for (int i = 0; i < 20; i++) { float a = .4f + i * .58f, r = h * (.03f + .0145f * i); turns[i * 2] = w * .38f + Mathf.Cos(a) * r; turns[i * 2 + 1] = h * .44f + Mathf.Sin(a) * r; }
        p.Line(turns).Edge(5 * k, cloudDark);
    }

    // ---- the cart ---------------------------------------------------------------------------------

    /// <summary>The far side of the awning, the posts that carry it, and a string of lamps.</summary>
    public static void Posts(FlowerPen p, float w, float h, float k, float eaves)
    {
        int n = Scallops(w, k); float s = w / n, inset = 14 * k;
        for (int i = 0; i < n; i++) p.Begin(true).To(i * s, 0).To((i + 1) * s, 0).To((i + 1) * s, eaves).Bow((i + .5f) * s, eaves, s / 2, s * .28f).Fill(i % 2 == 0 ? Feel.Hex(0x5c2a63) : Feel.Hex(0x6b4078));
        foreach (float x in new[] { inset, w - inset - 30 * k })
        {
            p.Box(x, 0, 30 * k, h + 10, 2).Ink(4 * k).Fill(trim); p.Box(x, 0, 23 * k, h + 10, 2).Fill(wood); p.Line(x + 6 * k, 0, x + 6 * k, h).Edge(3 * k, Feel.Fade(woodLight, .85f));
            p.Line(x + 14 * k, eaves, x + 13 * k, h * .6f, x + 15 * k, h).Edge(1.8f * k, Feel.Fade(trim, .6f)); p.Box(x, 0, 30 * k, eaves + s * .34f).Fill(Ink(.34f));
        }
        var (lamps, swags) = String(w, k); p.Begin(false); for (int i = 0; i <= swags * 12; i++) { var q = Wire(Mathf.Min(.9999f, i / (swags * 12f)), w, k, eaves, swags); p.To(q.x, q.y); } p.Edge(2.6f * k, Paint.Ink);
        for (int i = 0; i < lamps; i++)
        {
            var q = Wire((i + .5f) / lamps, w, k, eaves, swags); float y = q.y + 13 * k, r = 8 * k; p.Box(q.x - 4 * k, q.y - 2 * k, 8 * k, 8 * k, 2 * k).Fill(Paint.Ink);
            p.Oval(q.x, y, r * .92f, r * 1.1f).Ink(2.4f * k).Fill(bulbs[i % 3]); p.Oval(q.x - r * .3f, y - r * .4f, r * .28f, r * .36f).Fill(Light(.9f));
        }
    }

    /// <summary>The light of every third lamp. It has a canvas of its own, so that it can swell without anything being drawn again.</summary>
    public static void Shine(FlowerPen p, float w, float k, float eaves, int from)
    {
        var (lamps, swags) = String(w, k);
        for (int i = from; i < lamps; i += 3)
        {
            var q = Wire((i + .5f) / lamps, w, k, eaves, swags); p.Oval(q.x, q.y + 13 * k, 31 * k, 31 * k).Fill(Feel.Fade(bulbs[from], .15f)); p.Oval(q.x, q.y + 13 * k, 19 * k, 19 * k).Fill(Feel.Fade(bulbs[from], .30f));
        }
    }

    /// <summary>How many lamps there are on the string, and how often it sags.</summary>
    static (int Lamps, int Swags) String(float w, float k) { float far = w - 88 * k; return (Mathf.Max(6, (int)(far / (74 * k))), Mathf.Max(1, Mathf.RoundToInt(far / (420 * k)))); }
    static Vector2 Wire(float t, float w, float k, float eaves, int swags) { float u = t * swags % 1; return new Vector2(Mathf.Lerp(44 * k, w - 44 * k, t), eaves + (22 + 120 * u * (1 - u)) * k); }

    /// <summary>An odd number, so that both ends are rose.</summary>
    static int Scallops(float w, float k) => Mathf.Max(3, Mathf.RoundToInt(w / (112 * k) / 2 - .5f) * 2 + 1);

    /// <summary>Striped cloth with a scalloped edge.</summary>
    public static void Awning(FlowerPen p, float w, float h, float k)
    {
        int n = Scallops(w, k); float s = w / n, bow = s * .30f, eaves = h - bow - 8 * k, crease = eaves - 22 * k, low = crease + 8 * k, ink = Contour(k); float Up(float x) => w / 2 + (x - w / 2) * .90f;
        p.Shape(0, Up(0), 0, Up(w), 0, w, low, 0, low).Ink(ink).Fill(cream);
        for (int i = 0; i < n; i++)
        {
            float a = i * s, b = a + s; bool red = i % 2 == 0; if (red) p.Shape(0, Up(a), 0, Up(b), 0, b, low, a, low).Fill(rose);
            p.Shape(0, Up(b) - 9 * k, 0, Up(b), 0, b, crease, b - 10 * k, crease).Fill(red ? Feel.Fade(roseDark, .55f) : Feel.Fade(creamDark, .75f));
            p.Line(Mathf.Lerp(Up(a), a, .1f) + 13 * k, crease * .12f, Mathf.Lerp(Up(a), a, .72f) + 13 * k, crease * .72f).Edge(4.5f * k, Light(red ? .34f : .85f));
        }
        p.Box(0, crease - 12 * k, w, 20 * k).Fill(Ink(.16f));
        for (int i = 0; i < n; i++)
        {
            float a = i * s, b = a + s; bool red = i % 2 == 0; p.Begin(true).To(a, crease).To(b, crease).To(b, eaves).Bow((a + b) / 2, eaves, s / 2, bow).Ink(ink).Fill(red ? roseDark : creamDark);
            b -= 5 * k; p.Begin(true).To(a, crease).To(b, crease).To(b, eaves - 2 * k).Bow((a + b) / 2, eaves - 2 * k, (b - a) / 2, bow - 5 * k).Fill(red ? rose : cream);
            p.Line(a + 10 * k, crease + 9 * k, a + 10 * k, eaves, a + 15 * k, eaves + bow * .42f).Edge(4 * k, Light(red ? .5f : .95f));
        }
        p.Line(0, crease, w, crease).Edge(3 * k, Ink(.55f));
    }

    /// <summary>The counter: a thick board on top and planks below, running out of the picture.</summary>
    public static void Counter(FlowerPen p, float w, float h, float k)
    {
        int n = Mathf.Max(3, Mathf.RoundToInt(w / (132 * k))); float board = 34 * k, ink = Contour(k), step = w / n; p.Box(6 * k, board - 6 * k, w - 12 * k, h + 20).Ink(ink).Fill(trim);
        for (int i = 0; i < n; i++)
        {
            float x = i * step, a = Feel.Hash(i + 40), b = Feel.Hash(i * 5 + 2), g = x + step * (.34f + .3f * b), y = board + (36 + 60 * a) * k;
            p.Box(x, board, step, h).Fill(Feel.Fade(a > .5f ? woodDark : trimDark, .10f + .16f * a)); p.Line(x + 7 * k, board + 12 * k, x + 7 * k, h).Edge(3 * k, Feel.Fade(woodDark, .55f));
            if (i > 0) p.Line(x, board, x + 1, h * .5f, x, h + 10).Edge(3 * k, Ink(.82f));
            p.Line(g, y, g + 3 * k, y + 34 * k, g - 2 * k, y + 70 * k).Edge(2 * k, Ink(.22f)); p.Line(g + 13 * k, y + 22 * k, g + 15 * k, y + 60 * k, g + 12 * k, y + 120 * k).Edge(2 * k, Ink(.16f));
            p.Oval(x + step / 2, board + 25 * k, 3.4f * k, 3.4f * k).Fill(Ink(.6f)); p.Oval(x + step / 2 - k, board + 24 * k, 1.3f * k, 1.3f * k).Fill(Light(.55f));
        }
        p.Box(6 * k, board - 4 * k, w - 12 * k, 17 * k).Fill(Ink(.30f)); p.Box(0, 0, w, board, 9 * k).Ink(ink).Fill(woodDark); p.Box(2 * k, 0, w - 5 * k, board - 8 * k, 8 * k).Fill(wood);
        p.Line(16 * k, 6 * k, w * .3f, 5.5f * k, w - 26 * k, 6 * k).Edge(4.2f * k, Feel.Fade(woodLight, .95f));
        for (int i = 0; i < n; i++)
        {
            float x = step * (i + .2f + .4f * Feel.Hash(i + 70)), l = (40 + 50 * Feel.Hash(i + 80)) * k;
            p.Line(x, 14.5f * k, x + l / 2, 15.5f * k, x + l, 14 * k).Edge(2 * k, Feel.Fade(trim, .65f)); p.Line(x + 24 * k, 19.5f * k, x + 24 * k + l * .6f, 19 * k).Edge(2 * k, Feel.Fade(trim, .45f));
        }
    }

    /// <summary>A slate in a wooden frame that hangs on a nail.</summary>
    public static void Slate(FlowerPen p, float w, float h, float k)
    {
        float top = 24 * k; p.Box(10 * k, top + 10 * k, w - 13 * k, h - top - 7 * k, 9 * k).Fill(Ink(.26f));
        p.Begin(false).To(w * .18f, top + 4 * k).To(w * .5f, 7 * k).To(w * .82f, top + 4 * k).Edge(3 * k, Paint.Ink); p.Oval(w * .5f, 7 * k, 4 * k, 4 * k).Ink(2.4f * k).Fill(chrome);
        p.Box(5 * k, top, w - 11 * k, h - top - 7 * k, 9 * k).Ink(Contour(k)).Fill(trim); p.Box(5 * k, top, w - 14 * k, h - top - 11 * k, 8 * k).Fill(wood);
        p.Box(16 * k, top + 11 * k, w - 33 * k, h - top - 29 * k, 4 * k).Ink(2 * k).Fill(slate);
        p.Line(24 * k, h - 26 * k, w * .3f, h - 31 * k, w * .5f, h - 25 * k).Edge(3 * k, Light(.10f)); p.Line(w * .6f, top + 20 * k, w * .78f, top + 17 * k, w - 26 * k, top + 21 * k).Edge(3 * k, Light(.10f));
    }

    /// <summary>On tall screens Mabel stands behind a second board, and the flowers in front of a dark wall.</summary>
    public static void Shelf(FlowerPen p, float w, float h, float k)
    {
        float board = 22 * k; p.Box(-20, board - 4 * k, w + 40, h).Fill(Down(0, h, 0x45307a, 0x5f49a0, 0x8a6cc0));
        for (int i = 0; i < 3; i++) { float x = w * (.5f + (i - 1) * .32f); p.Oval(x, h * .40f, w * .15f, h * .36f).Fill(Feel.Hex(0xffe0f0, 20)); p.Oval(x, h * .40f, w * .10f, h * .26f).Fill(Feel.Hex(0xffe0f0, 22)); }
        p.Box(-20, board, w + 40, 16 * k).Fill(Ink(.35f)); p.Box(-20, 0, w + 40, board).Ink(4 * k).Fill(woodDark); p.Box(-20, 0, w + 40, board - 7 * k).Fill(wood);
        p.Line(14 * k, 5 * k, w - 20 * k, 5 * k).Edge(3.6f * k, Feel.Fade(woodLight, .95f));
    }

    /// <summary>The dark alcove under the counter in which the bouquet stands on tall screens. foot: where the cone stands.</summary>
    public static void Niche(FlowerPen p, float w, float h, float k, Vector2 foot)
    {
        p.Box(6 * k, 6 * k, w - 12 * k, h + 40 * k, 30 * k).Ink(5 * k).Fill(woodDark); p.Box(15 * k, 15 * k, w - 30 * k, h + 40 * k, 24 * k).Ink(3 * k).Fill(Down(0, h, 0x3a2560, 0x56408f, 0x7d62b4));
        float wide = Mathf.Min(foot.x, w - foot.x) * .84f; p.Oval(foot.x, foot.y * .95f, wide, foot.y * .72f).Fill(Feel.Hex(0xffd9f0, 22)); p.Oval(foot.x, foot.y, wide * .7f, foot.y * .54f).Fill(Feel.Hex(0xffd9f0, 26));
        p.Box(15 * k, 15 * k, w - 30 * k, 26 * k, 22 * k).Fill(Ink(.30f)); p.Box(17 * k, foot.y, w - 34 * k, h).Ink(4 * k).Fill(woodDark); p.Box(17 * k, foot.y, w - 34 * k, 9 * k).Fill(wood);
    }

    // ---- what stands on it ------------------------------------------------------------------------

    /// <summary>Greenery that stands in a bucket behind the flower.</summary>
    public static void Leaves(FlowerPen p, float w, float h, float k)
    {
        Lance(p, w * .5f, h, -44, h * .86f, 15 * k, pine, pineDark, k); Lance(p, w * .5f, h, 42, h * .90f, 15 * k, pine, pineDark, k);
        Lance(p, w * .46f, h, -21, h * .98f, 15 * k, leaf, leafDark, k); Lance(p, w * .54f, h, 23, h * .94f, 15 * k, leaf, leafDark, k);
    }

    /// <summary>A collar of leaves around the stems of the bouquet.</summary>
    public static void Greens(FlowerPen p, float w, float h, float k)
    {
        for (int i = 0; i < 7; i++)
        {
            float t = i / 3f - 1; bool far = i % 2 == 0; Lance(p, w * (.5f + t * .16f), h, t * 74, h * (1 - .22f * Mathf.Abs(t)) * (far ? 1 : .8f), 15 * k, far ? pine : leaf, far ? pineDark : leafDark, k);
        }
    }

    /// <summary>One pointed leaf with a fold in the middle. u runs from its foot to its tip, v across.</summary>
    static void Lance(FlowerPen p, float x, float y, float degrees, float length, float width, Color32 color, Color32 dark, float k)
    {
        float a = degrees * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a); float X(float u, float v) => x + s * u * length + c * v * width; float Y(float u, float v) => y - c * u * length + s * v * width;
        p.Blob(X(0, 0), Y(0, 0), X(.22f, -.8f), Y(.22f, -.8f), X(.6f, -.9f), Y(.6f, -.9f), X(.98f, 0), Y(.98f, 0), X(.6f, .9f), Y(.6f, .9f), X(.22f, .8f), Y(.22f, .8f)).Ink(3.4f * k).Fill(color);
        p.Blob(X(.06f, 0), Y(.06f, 0), X(.5f, .05f), Y(.5f, .05f), X(.95f, .05f), Y(.95f, .05f), X(.6f, .9f), Y(.6f, .9f), X(.22f, .8f), Y(.22f, .8f)).Fill(Feel.Fade(dark, .8f));
        p.Line(X(.12f, 0), Y(.12f, 0), X(.86f, 0), Y(.86f, 0)).Edge(2 * k, Ink(.5f));
    }

    /// <summary>A zinc bucket and the shadow it stands in.</summary>
    public static void Bucket(FlowerPen p, float w, float h, float k)
    {
        float m = 6 * k, top = 12 * k, a = m, b = w - m, foot = (b - a) * .075f, low = h - 7 * k, ink = Contour(k);
        float L(float y) => Mathf.Lerp(a, a + foot, (y - top) / (low - top)); float R(float y) => Mathf.Lerp(b, b - foot, (y - top) / (low - top));
        p.Oval(w / 2 + 5 * k, low + 3 * k, w * .49f, 8 * k).Fill(Ink(.34f)); p.Shape(8 * k, a, top, b, top, b - foot, low, a + foot, low).Ink(ink).Fill(chromeDark);
        p.Shape(7 * k, a, top, b - 15 * k, top, b - foot - 12 * k, low - 5 * k, a + foot, low - 5 * k).Fill(chrome);
        p.Shape(3 * k, b - 25 * k, top, b - 16 * k, top, b - foot - 12 * k, low - 6 * k, b - foot - 20 * k, low - 6 * k).Fill(Feel.Fade(chalk, .8f));
        foreach (float t in new[] { .40f, .74f })
        {
            float y = Mathf.Lerp(top, low, t), d = 5 * k; p.Shape(2 * k, L(y) - 1, y - d, R(y) + 1, y - d, R(y + d) + 1, y + d, L(y + d) - 1, y + d).Fill(steel);
            p.Line(L(y), y - d, w / 2, y - d + 2 * k, R(y), y - d).Edge(1.8f * k, Ink(.5f)); p.Line(L(y), y + d, w / 2, y + d + 2 * k, R(y), y + d).Edge(1.8f * k, Ink(.5f));
        }
        p.Line(a + 14 * k, top + 13 * k, a + foot * .55f + 14 * k, low * .62f).Edge(6 * k, Light(.95f));
        p.Box(a - 5 * k, top - 8 * k, b - a + 10 * k, 15 * k, 7 * k).Ink(ink).Fill(steel); p.Box(a - 3 * k, top - 8 * k, b - a + 4 * k, 10 * k, 5 * k).Fill(chrome);
        p.Line(a + 8 * k, top - 4.5f * k, w * .42f, top - 4.5f * k).Edge(3 * k, Light(1));
    }

    /// <summary>Otto's vase: a traffic cone, upside down in a wooden ring.</summary>
    public static void Cone(FlowerPen p, float w, float h, float k)
    {
        float top = 16 * k, low = h - 10 * k, a = w * .12f, b = w - a, tip = w * .13f, m = w / 2, ring = w * .34f, up = h - 30 * k, ink = Contour(k);
        float L(float t) => Mathf.Lerp(a, m - tip, t); float R(float t) => Mathf.Lerp(b, m + tip, t); float Y(float t) => Mathf.Lerp(top, low, t);
        void Band(float t, float u, float l, float r, Color32 c) => p.Shape(0, Mathf.Lerp(L(t), R(t), l), Y(t), Mathf.Lerp(L(t), R(t), r), Y(t), Mathf.Lerp(L(u), R(u), r), Y(u), Mathf.Lerp(L(u), R(u), l), Y(u)).Fill(c);

        p.Shape(5 * k, a, top, b, top, m + tip, low, m - tip, low).Ink(ink).Fill(orange); Band(.02f, .98f, .74f, 1, orangeDark);
        Band(.22f, .42f, 0, 1, chalk); Band(.22f, .42f, .74f, 1, chalkDark); Band(.60f, .77f, 0, 1, chalk); Band(.60f, .77f, .74f, 1, chalkDark);
        foreach (float t in new[] { .22f, .42f, .60f, .77f }) p.Line(L(t), Y(t), m, Y(t) + 2 * k, R(t), Y(t)).Edge(2 * k, Ink(.45f));
        p.Line(Mathf.Lerp(L(.1f), R(.1f), .14f), Y(.1f), Mathf.Lerp(L(.8f), R(.8f), .16f), Y(.8f)).Edge(5 * k, Light(.6f));
        p.Box(5 * k, top - 10 * k, w - 10 * k, 17 * k, 6 * k).Ink(ink).Fill(orangeDark); p.Box(6 * k, top - 10 * k, w - 14 * k, 11 * k, 5 * k).Fill(orange);
        p.Line(16 * k, top - 6 * k, w * .46f, top - 6 * k).Edge(3.4f * k, Light(.6f));

        p.Oval(m + 5 * k, h + 2 * k, ring * 1.3f, 7 * k).Fill(Ink(.34f)); p.Shape(6 * k, m - ring * .82f, up, m + ring * .82f, up, m + ring, h, m - ring, h).Ink(ink).Fill(trim);
        p.Shape(5 * k, m - ring * .80f, up, m + ring * .62f, up, m + ring * .74f, h - 5 * k, m - ring * .95f, h - 5 * k).Fill(wood); p.Line(m - ring * .62f, up + 7 * k, m + ring * .3f, up + 7 * k).Edge(3 * k, Feel.Fade(woodLight, .9f));
    }

    // ---- what she says ----------------------------------------------------------------------------

    /// <summary>A speech bubble that points at a mouth. Where the mouth is counts from the bubble's upper left corner.</summary>
    public static void Bubble(FlowerPen p, float w, float h, float k, Vector2 mouth)
    {
        float m = 5 * k, r = Mathf.Min(26 * k, h * .34f), b = h - m, e = w - m; bool below = mouth.y > h;
        float at = below ? Mathf.Clamp(mouth.x, m + r * 1.5f, w * .7f) : Mathf.Clamp(mouth.y, m + r, b - r * 1.2f); Vector2 from = below ? new(at, b) : new(m, at), tip = from + Vector2.ClampMagnitude(mouth - from, 27 * k);
        void Form(float d)
        {
            if (below) p.Shape(r, m, m, e - d, m, e - d, b - d, at + 13 * k, b - d, tip.x, tip.y - d, at - 11 * k, b - d, m, b - d);
            else p.Shape(r, m, m, e - d, m, e - d, b - d, m, b - d, m, at + 12 * k, tip.x, tip.y, m, at - 10 * k);
        }
        Form(0); p.Ink(4 * Mathf.Lerp(1, k, .5f)).Fill(chalkDark); Form(4.5f * k); p.Fill(chalk);
    }
}
