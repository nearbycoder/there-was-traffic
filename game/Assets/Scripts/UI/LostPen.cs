using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>A surface to draw on. The drawing is made once and again only when its size changes or Again() is called.</summary>
public sealed class LostCanvas : VisualElement
{
    readonly Action<Painter2D, Rect> draw;
    public LostCanvas(string css, Action<Painter2D, Rect> draw) { this.draw = draw; pickingMode = PickingMode.Ignore; this.Css(css); generateVisualContent += c => { var r = contentRect; if (r.width > 1 && r.height > 1) this.draw(c.painter2D, r); }; }
    public void Again() => MarkDirtyRepaint();
}

/// <summary>The colours of one kind of wood.</summary>
public readonly struct LostTimber
{
    public readonly Color Face, Shade, Grain, Shine;
    public LostTimber(uint face, uint shade, uint grain, uint shine) { Face = Feel.Hex(face); Shade = Feel.Hex(shade); Grain = Feel.Hex(grain); Shine = Feel.Hex(shine); }
    /// <summary>The front of the cabinet, its dark inside, and the pale top of the counter.</summary>
    public static readonly LostTimber Oak = new(0xc67d45, 0xae5544, 0xa9603a, 0xdfa468), Walnut = new(0x8f5233, 0x6f3530, 0x824a2f, 0xaf7247), Pine = new(0xe0a561, 0xc57b50, 0xca8a4d, 0xf6d09a);
}

/// <summary>
/// Draws the way the pictures are inked: edges that bow a little, corners that are never quite the same, a thick contour that is heavier
/// at the lower right, a cool shadow on that side and a glint at the upper left. The same seed always draws the same thing.
/// </summary>
public static class LostPen
{
    static float Off(int seed, int n) => Feel.Hash(seed * 97 + n) * 2 - 1;

    /// <summary>The outline of a box, ready to be filled.</summary>
    public static void Trace(this Painter2D p, Rect r, float round, int seed, float bow = 1.3f)
    {
        float most = Mathf.Min(r.width, r.height) / 2; float Corner(int n) => Mathf.Min(round * (1 + .18f * Off(seed, n)), most);
        float a = Corner(0), b = Corner(1), c = Corner(2), d = Corner(3); Vector2 tl = r.min, tr = new(r.xMax, r.yMin), br = r.max, bl = new(r.xMin, r.yMax);
        void Edge(Vector2 from, Vector2 to, Vector2 outward, int n)
        {
            float k = bow * Mathf.Min(1.5f, .35f + (to - from).magnitude / 300);
            p.BezierCurveTo(Vector2.Lerp(from, to, .33f) + outward * (Off(seed, n) * k), Vector2.Lerp(from, to, .67f) + outward * (Off(seed, n + 1) * k), to);
        }
        p.BeginPath(); p.MoveTo(tl + new Vector2(a, 0));
        Edge(tl + new Vector2(a, 0), tr - new Vector2(b, 0), Vector2.down, 4); p.ArcTo(tr, br, b);
        Edge(tr + new Vector2(0, b), br - new Vector2(0, c), Vector2.right, 6); p.ArcTo(br, bl, c);
        Edge(br - new Vector2(c, 0), bl + new Vector2(d, 0), Vector2.up, 8); p.ArcTo(bl, tl, d);
        Edge(bl - new Vector2(0, d), tl + new Vector2(0, a), Vector2.left, 10); p.ArcTo(tl, tr, a); p.ClosePath();
    }

    /// <summary>A flat box without a contour.</summary>
    public static void Flat(this Painter2D p, Rect r, float round, Color color, int seed, float bow = 1.3f) { if (r.width <= 0 || r.height <= 0) return; p.Trace(r, round, seed, bow); p.fillColor = color; p.Fill(FillRule.NonZero); }

    /// <summary>A solid box with contour, shadow and glint. depth: how far the shadow reaches in from the lower right.</summary>
    public static void Slab(this Painter2D p, Rect r, float round, Color face, Color shade, int seed, float ink = 3.6f, float depth = 3, float shine = .35f)
    {
        p.Flat(new Rect(r.x - ink, r.y - ink, r.width + ink * 2.1f, r.height + ink * 2.45f), round + ink, Paint.Ink, seed);
        p.Flat(r, round, shade, seed + 1); p.Flat(new Rect(r.x, r.y, r.width - depth * .8f, r.height - depth), round, face, seed + 2);
        if (shine > 0) p.Glint(r, round, shine);
    }

    /// <summary>The light on the upper left corner of a box.</summary>
    public static void Glint(this Painter2D p, Rect r, float round, float strength, float gap = 4)
    {
        float x = r.x + gap, y = r.y + gap, c = Mathf.Max(3, round - gap * .5f);
        p.Pen(new Color(1, .96f, .86f, strength), 2.2f); p.BeginPath(); p.MoveTo(new(x, y + Mathf.Min(r.height * .5f, c + 34))); p.LineTo(new(x, y + c)); p.ArcTo(new(x, y), new(x + c, y), c); p.LineTo(new(x + Mathf.Min(r.width * .4f, c + 60), y)); p.Stroke();
    }

    /// <summary>Colour and width of the lines that follow.</summary>
    public static void Pen(this Painter2D p, Color color, float width) { p.strokeColor = color; p.lineWidth = width; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; }

    public static void Line(this Painter2D p, Vector2 a, Vector2 b) { p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke(); }

    /// <summary>Adds a closed shape with round corners to the path, clockwise. bulge: how far the edge after each corner bends outward.</summary>
    public static void Shape(this Painter2D p, Vector2[] corner, float[] round, float[] bulge)
    {
        int n = corner.Length; Vector2 Near(int i, int to) { Vector2 a = corner[i % n], way = corner[to % n] - a; return a + way.normalized * Mathf.Min(round[i % n], way.magnitude / 2); }
        void Bend(Vector2 from, Vector2 over, Vector2 to) => p.BezierCurveTo(Vector2.Lerp(from, over, .667f), Vector2.Lerp(to, over, .667f), to);
        p.MoveTo(Near(0, 1));
        for (int i = 1; i <= n; i++)
        {
            Vector2 a = Near(i - 1, i), b = Near(i, i + n - 1), way = (b - a).normalized;
            Bend(a, (a + b) / 2 + new Vector2(way.y, -way.x) * bulge[i - 1], b); Bend(b, corner[i % n], Near(i, i + 1));
        }
        p.ClosePath();
    }

    /// <summary>A board: a slab with grain along its longer side.</summary>
    public static void Board(this Painter2D p, Rect r, LostTimber wood, int seed, float round = 5, float ink = 3.6f, float depth = 3, float shine = .3f)
    {
        p.Slab(r, round, wood.Face, wood.Shade, seed, ink, depth, 0); p.Grain(r, wood, seed, depth); if (shine > 0) p.Glint(r, round, shine, 3.2f);
    }

    /// <summary>Wavy lines along the longer side of a board.</summary>
    public static void Grain(this Painter2D p, Rect r, LostTimber wood, int seed, float depth = 3)
    {
        bool lying = r.width >= r.height; float length = lying ? r.width : r.height, across = lying ? r.height : r.width; Vector2 At(float along, float over) => lying ? new(r.x + along, r.y + over) : new(r.x + over, r.y + along);
        p.Pen(wood.Grain, Mathf.Clamp(across / 16, 1.3f, 2.4f)); int rows = Mathf.Clamp((int)(across / 13), 1, 9), n = 0;
        for (int i = 0; i < rows; i++)
        {
            float over = (i + .5f + .28f * Off(seed, 40 + i)) / rows * (across - depth * 2) + depth * .5f, along = 10 + Feel.Hash(seed * 7 + i) * 60;
            while (along < length - 14)
            {
                float run = Mathf.Min(length - 10 - along, 46 + 130 * Feel.Hash(seed * 13 + ++n)), sway = across * .05f * Off(seed, 60 + n);
                p.BeginPath(); p.MoveTo(At(along, over)); p.BezierCurveTo(At(along + run * .33f, over + sway), At(along + run * .66f, over - sway), At(along + run, over + sway * .4f)); p.Stroke();
                along += run + 22 + 90 * Feel.Hash(seed * 17 + n);
            }
        }
    }

    /// <summary>A knot in the wood.</summary>
    public static void Knot(this Painter2D p, Vector2 at, float size, LostTimber wood)
    {
        Dot(p, at, size * 1.5f, wood.Face); p.Pen(wood.Grain, Mathf.Max(1.4f, size * .24f)); p.BeginPath(); p.Arc(at, size * 1.3f, 20, 310); p.Stroke(); p.BeginPath(); p.Arc(at, size * .6f, 190, 480); p.Stroke();
    }

    /// <summary>A screw with its slot.</summary>
    public static void Screw(this Painter2D p, Vector2 at, float size, float turn)
    {
        Dot(p, at + new Vector2(size * .06f, size * .12f), size * 1.42f, Paint.Ink); Dot(p, at, size, Feel.Hex(0xffd980)); p.Pen(Feel.Hex(0x9a5a26), size * .34f);
        var d = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (size * .56f); p.Line(at - d, at + d);
    }

    public static void Dot(this Painter2D p, Vector2 at, float radius, Color color) { p.fillColor = color; p.BeginPath(); p.Arc(at, radius, 0, 360); p.Fill(); }
}
