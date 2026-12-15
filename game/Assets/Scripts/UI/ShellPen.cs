using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>Collects coloured triangles and hands them over as one mesh. Edges fade out over one pixel, so that they look smooth at any size.</summary>
sealed class ShellPen
{
    Vertex[] points = new Vertex[1024]; ushort[] corners = new ushort[3072]; int used, ends, last = -1;
    /// <summary>One pixel, in the units of the drawing.</summary>
    public float Soft = 1;

    /// <summary>One corner of the mesh. Returns its number, for Tri and Quad.</summary>
    public int Dot(Vector2 at, Color32 c)
    {
        if (used == points.Length) Array.Resize(ref points, used * 2);
        points[used] = new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = c }; return used++;
    }

    public void Tri(int a, int b, int c)
    {
        if (ends + 3 > corners.Length) Array.Resize(ref corners, corners.Length * 2);
        // The interface only shows triangles that run clockwise.
        Vector2 p = points[a].position, q = points[b].position, r = points[c].position; if ((q.x - p.x) * (r.y - p.y) < (q.y - p.y) * (r.x - p.x)) (b, c) = (c, b);
        corners[ends++] = (ushort)a; corners[ends++] = (ushort)b; corners[ends++] = (ushort)c;
    }

    public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

    /// <summary>The next rib starts a new strip.</summary>
    public void Lift() => last = -1;

    /// <summary>One cross-section of a strip, from edge to edge. It is joined to the one before.</summary>
    public void Rib(Vector2 a, Vector2 b, Color32 ca, Color32 cb)
    {
        var rim = (b - a).normalized * Soft; int i = Dot(a - rim, Feel.Fade(ca, 0)); Dot(a, ca); Dot(b, cb); Dot(b + rim, Feel.Fade(cb, 0));
        if (last >= 0) for (int k = 0; k < 3; k++) Quad(last + k, last + k + 1, i + k + 1, i + k);
        last = i;
    }

    /// <summary>An ellipse with the half axes u and v.</summary>
    public void Disc(Vector2 at, Vector2 u, Vector2 v, Color32 middle, Color32 edge, bool crisp = true, int sides = 40)
    {
        int hub = Dot(at, middle), first = used; float grow = 1 + Soft / Mathf.Max(.01f, Mathf.Min(u.magnitude, v.magnitude));
        for (int i = 0; i <= sides; i++)
        {
            float a = ShellSpiral.Turn * i / sides; var p = u * Mathf.Cos(a) + v * Mathf.Sin(a); int k = Dot(at + p, edge); if (crisp) Dot(at + p * grow, Feel.Fade(edge, 0));
            int step = crisp ? 2 : 1; if (i > 0) { Tri(hub, k - step, k); if (crisp) Quad(k - step, k - step + 1, k + 1, k); }
        }
    }

    public void Disc(Vector2 at, float r, Color32 middle, Color32 edge, bool crisp = true, int sides = 40) => Disc(at, new Vector2(r, 0), new Vector2(0, r), middle, edge, crisp, sides);

    /// <summary>A round band between two radii.</summary>
    public void Ring(Vector2 at, float inner, float outer, Color32 c, int sides = 64)
    {
        Lift(); for (int i = 0; i <= sides; i++) { float a = ShellSpiral.Turn * i / sides; var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); Rib(at + u * inner, at + u * outer, c, c); }
    }

    /// <summary>A closed shape around a middle, filled from one colour at the top to another at the bottom.</summary>
    public void Fill(ReadOnlySpan<Vector2> edge, Vector2 middle, Color32 top, Color32 bottom)
    {
        float low = float.MaxValue, high = float.MinValue; foreach (var p in edge) { low = Mathf.Min(low, p.y); high = Mathf.Max(high, p.y); }
        int hub = Dot(middle, Tone(middle)), first = used, n = edge.Length; foreach (var p in edge) { Dot(p, Tone(p)); Dot(p + (p - middle).normalized * Soft, Feel.Fade(Tone(p), 0)); }
        for (int i = 0; i < n; i++) { int a = first + i * 2, b = first + (i + 1) % n * 2; Tri(hub, a, b); Quad(a, a + 1, b + 1, b); }
        Color32 Tone(Vector2 p) => Color32.Lerp(top, bottom, (p.y - low) / Mathf.Max(.001f, high - low));
    }

    /// <summary>A line through these points. A closed one comes back to where it began.</summary>
    public void Line(ReadOnlySpan<Vector2> way, float wide, Color32 c, bool closed = false)
    {
        Lift(); int n = way.Length;
        for (int i = 0; i < (closed ? n + 1 : n); i++)
        {
            Vector2 from = way[closed ? (i + n - 1) % n : Mathf.Max(0, i - 1)], to = way[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)], at = way[i % n], along = (to - from).normalized, side = new Vector2(-along.y, along.x) * (wide / 2);
            Rib(at - side, at + side, c, c);
        }
    }

    /// <summary>Hands everything over and starts from nothing.</summary>
    public void Hand(MeshGenerationContext c)
    {
        if (ends > 0) { var m = c.Allocate(used, ends); for (int i = 0; i < used; i++) m.SetNextVertex(points[i]); for (int i = 0; i < ends; i++) m.SetNextIndex(corners[i]); }
        used = ends = 0; last = -1;
    }
}
