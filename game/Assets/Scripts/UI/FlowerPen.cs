using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>
/// Draws scenery that looks like the pictures from art/kit: a thick contour that is heavier at the lower right, flat colour, thin inner lines,
/// and edges that are never quite straight. Make a shape first, then ink it, fill it or line it.
/// </summary>
public sealed class FlowerPen
{
    readonly List<Vector2> path = new(512), grown = new(512), knots = new(64); readonly Painter2D paint; readonly float wobble; bool closed; Vector2 last;

    public FlowerPen(MeshGenerationContext to, float wobble = 1.1f) { paint = to.painter2D; paint.lineJoin = LineJoin.Round; paint.lineCap = LineCap.Round; this.wobble = wobble; }

    // ---- shapes -------------------------------------------------------------------------------

    public FlowerPen Box(float x, float y, float w, float h, float r = 0) => Shape(r, x, y, x + w, y, x + w, y + h, x, y + h);

    /// <summary>Straight sides between these corners (x, y, x, y...), rounded by r.</summary>
    public FlowerPen Shape(float r, params float[] xy) { Take(xy); return Round(r); }

    /// <summary>A soft closed shape through these points.</summary>
    public FlowerPen Blob(params float[] xy) { Take(xy); return Curve(true); }

    /// <summary>A line through these points, for Edge.</summary>
    public FlowerPen Line(params float[] xy) { Take(xy); return Curve(false); }

    public FlowerPen Oval(float x, float y, float rx, float ry)
    {
        Begin(true); int n = Mathf.Clamp((int)(Mathf.Max(rx, ry) * .6f), 32, 90); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; Add(new(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry)); }
        return this;
    }

    /// <summary>Starts a shape that is built point by point with To and Bow.</summary>
    public FlowerPen Begin(bool close) { path.Clear(); closed = close; return this; }
    public FlowerPen To(float x, float y) { Along(path.Count > 0 ? last : new(x, y), new(x, y)); last = new(x, y); return this; }
    /// <summary>The lower half of an oval, from its right end to its left: one scallop of an awning.</summary>
    public FlowerPen Bow(float x, float y, float rx, float ry) { for (int i = 0; i <= 14; i++) { float a = i * Mathf.PI / 14; Add(new(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry)); } last = new(x - rx, y); return this; }

    // ---- ink and colour -------------------------------------------------------------------------

    /// <summary>The contour. Comes before the colour.</summary>
    public FlowerPen Ink(float width)
    {
        Grow(width); paint.fillColor = Paint.Ink; Trace(grown, width * .26f, width * .42f); paint.Fill(); Trace(grown, 0, 0); paint.Fill(); return this;
    }

    public FlowerPen Fill(Color color) { paint.fillColor = color; Trace(path, 0, 0); paint.Fill(); return this; }
    public FlowerPen Fill(FillGradient blend) { paint.fillGradient = blend; Trace(path, 0, 0); paint.Fill(); return this; }

    /// <summary>A thin line along the shape.</summary>
    public FlowerPen Edge(float width, Color color) { paint.strokeColor = color; paint.lineWidth = width; Trace(path, 0, 0); paint.Stroke(); return this; }

    // ---- the hand -------------------------------------------------------------------------------

    void Take(float[] xy) { knots.Clear(); for (int i = 0; i + 1 < xy.Length; i += 2) knots.Add(new(xy[i], xy[i + 1])); }

    FlowerPen Round(float r)
    {
        Begin(true); int n = knots.Count; Vector2 start = default, from = default;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = knots[(i + n - 1) % n], b = knots[i], c = knots[(i + 1) % n], u = a - b, v = c - b; float lu = u.magnitude, lv = v.magnitude; u /= lu; v /= lv;
            float half = Mathf.Acos(Mathf.Clamp(Vector2.Dot(u, v), -1, 1)) / 2, cut = r <= 0 ? 0 : Mathf.Min(r / Mathf.Tan(half), Mathf.Min(lu, lv) * .49f); Vector2 p = b + u * cut, q = b + v * cut;
            if (i == 0) start = p; else Along(from, p); from = q;
            if (cut > 0) for (int k = 0; k <= 6; k++) { float t = k / 6f; Add((1 - t) * (1 - t) * p + 2 * t * (1 - t) * Vector2.Lerp(b, (p + q) / 2, .12f) + t * t * q); } else Add(b);
        }
        Along(from, start); return this;
    }

    FlowerPen Curve(bool close)
    {
        Begin(close); int n = knots.Count, end = close ? n : n - 1;
        Vector2 At(int i) => close ? knots[(i + n) % n] : i < 0 ? 2 * knots[0] - knots[1] : i >= n ? 2 * knots[n - 1] - knots[n - 2] : knots[i];
        for (int i = 0; i < end; i++)
        {
            Vector2 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2); int steps = Mathf.Clamp((int)((c - b).magnitude / 7), 3, 24);
            for (int k = 0; k < steps; k++) { float t = k / (float)steps; Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); }
        }
        if (!close) Add(knots[n - 1]); return this;
    }

    void Along(Vector2 a, Vector2 b) { int n = Mathf.Max(1, (int)((b - a).magnitude / 26)); for (int i = 1; i <= n; i++) Add(Vector2.Lerp(a, b, i / (float)n)); }

    /// <summary>Nobody draws a straight line freehand.</summary>
    void Add(Vector2 p)
    {
        float x = p.x * .0155f, y = p.y * .0155f;
        path.Add(p + wobble * new Vector2(
            Mathf.Sin(x * 1.1f + y * .55f) + .6f * Mathf.Sin(y * 1.7f - x * .7f + 1) + .3f * Mathf.Sin((x + y) * 3.1f + 2),
            Mathf.Sin(y * 1.1f - x * .6f + 2) + .6f * Mathf.Sin(x * 1.9f + y * .7f) + .3f * Mathf.Sin((x - y) * 3.3f + 1)));
    }

    void Trace(List<Vector2> points, float dx, float dy)
    {
        var by = new Vector2(dx, dy); paint.BeginPath(); for (int i = 0; i < points.Count; i++) if (i == 0) paint.MoveTo(points[i] + by); else paint.LineTo(points[i] + by);
        if (closed) paint.ClosePath();
    }

    /// <summary>The same shape, larger by this much on all sides. Filled, it makes a contour without the hair-thin cracks that a wide stroke has at its joints.</summary>
    void Grow(float by)
    {
        float area = 0; knots.Clear(); grown.Clear();
        for (int i = 0; i < path.Count; i++) { Vector2 a = path[i], b = path[(i + 1) % path.Count]; area += a.x * b.y - b.x * a.y; if ((b - a).sqrMagnitude > .01f) knots.Add(a); }
        for (int i = 0, n = knots.Count; i < n; i++)
        {
            Vector2 a = (knots[i] - knots[(i + n - 1) % n]).normalized, b = (knots[(i + 1) % n] - knots[i]).normalized, way = new(a.y + b.y, -a.x - b.x);
            grown.Add(knots[i] + way * (Mathf.Sign(area) * 2 * by / Mathf.Max(1.3f, way.sqrMagnitude)));
        }
    }
}
