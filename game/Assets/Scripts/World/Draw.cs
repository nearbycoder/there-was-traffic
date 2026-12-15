using System;
using UnityEngine;

namespace Traffic;

/// <summary>How to draw a whole drawing this frame.</summary>
public struct Look
{
    public Color32 Tint;
    public Fx Fx;
    public float Flash, Hue, Wheel, Prop, Lid, Bob, Night;
    public Action<Ink, string> After;

    public static Look Plain(float night = 0) => new() { Tint = Paint.White, Night = night, Fx = Fx.Boil };
}

/// <summary>Draws the parts of a drawing with their moving bits in place.</summary>
public static class Drawing
{
    /// <summary>Where a part sits inside the drawing, with its wheel, lid or propeller turned.</summary>
    public static Pose Place(Part p, Vector2 at, in Pose body, in Look look)
    {
        var q = body.Move(at.x, at.y);
        switch (p.Spin)
        {
            case Spin.Wheel: q = q.Turn(look.Wheel); break;
            case Spin.Lid: if (look.Lid != 0) q = q.Turn(look.Lid * Opens(p)); break;
            case Spin.Prop: { float s = MathF.Cos(look.Prop * .09f); q = q.Scale(1, Mathf.Abs(s) < .12f ? .12f : s); break; }
            case Spin.Bob: q = q.Turn(look.Bob * 4); break;
        }
        // Words stay readable when the thing faces the other way.
        if (p.Text && body.Mirrored) q = q.Scale(-1, 1);
        return q;
    }

    /// <summary>Which way round a lid swings open, seen from its hinge.</summary>
    static float Opens(Part p)
    {
        float x = p.Left + p.W / 2, y = p.Top - p.H / 2;
        if (Mathf.Abs(x) >= Mathf.Abs(y) * .8f) return x > 0 ? 1 : -1;
        return p.At.x < 0 ? -1 : 1;
    }

    public static void Part(Ink ink, Part p, in Pose body, in Look look)
    {
        if (p == null) return;
        Color32 tint = look.Tint; var fx = look.Fx; float hue = p.Hue ? look.Hue : 0;
        if (p.Lit) { if (look.Night <= .02f) return; tint.a = (byte)(tint.a * look.Night); fx |= Fx.Lit; }
        ink.Draw(p, Place(p, p.At, body, look), tint, fx, look.Flash, hue);
        foreach (var a in p.Also) ink.Draw(p, Place(p, a, body, look), tint, fx, look.Flash, hue);
    }

    public static void Whole(Ink ink, Art art, in Pose body, in Look look, string skip = null)
    {
        foreach (var p in art.Parts) if (p.Name != skip) Part(ink, p, body, look);
        Lights(ink, art, body, look.Night * look.Tint.a / 255f);
    }

    /// <summary>The soft lights of a drawing, after dark.</summary>
    public static void Lights(Ink ink, Art art, in Pose body, float night)
    {
        if (night <= .02f) return;
        float size = MathF.Sqrt(Mathf.Abs(body.Ax * body.By - body.Ay * body.Bx));
        foreach (ref readonly var g in art.Glows.AsSpan())
        {
            var c = g.Color; c.a = (byte)(Mathf.Clamp01(night * g.Power * (g.Beam ? .34f : .42f)) * 255);
            if (g.Beam) ink.Draw(Atlas.Beam, body.Move(g.X, g.Y).Scale(g.R * .5f, g.R * .42f).Move(1, 0), c, Fx.Lit | Fx.Add);
            else { var at = body.Point(g.X, g.Y); ink.Draw(Atlas.Glow, Pose.At(at.x, at.y, g.R * size), c, Fx.Lit | Fx.Add); }
        }
    }
}
