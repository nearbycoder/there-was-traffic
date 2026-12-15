using System;
using UnityEngine;

namespace Traffic;

/// <summary>Where and how a drawing sits: a position plus the directions its x and y axes point in.</summary>
public struct Pose
{
    public float X, Y, Ax, Ay, Bx, By;

    public static Pose At(float x, float y, float scale = 1) => new() { X = x, Y = y, Ax = scale, By = scale };
    public static Pose At(float x, float y, float sx, float sy) => new() { X = x, Y = y, Ax = sx, By = sy };

    /// <summary>The point (x, y) of this drawing, in the world.</summary>
    public readonly Vector2 Point(float x, float y) => new(X + Ax * x + Bx * y, Y + Ay * x + By * y);

    public readonly Pose Move(float x, float y) { var p = this; p.X += Ax * x + Bx * y; p.Y += Ay * x + By * y; return p; }

    public readonly Pose Turn(float degrees)
    {
        if (degrees == 0) return this;
        float r = degrees * Mathf.Deg2Rad, c = MathF.Cos(r), s = MathF.Sin(r); var p = this;
        p.Ax = Ax * c + Bx * s; p.Ay = Ay * c + By * s; p.Bx = Bx * c - Ax * s; p.By = By * c - Ay * s;
        return p;
    }

    public readonly Pose Scale(float sx, float sy) { var p = this; p.Ax *= sx; p.Ay *= sx; p.Bx *= sy; p.By *= sy; return p; }
    public readonly Pose Scale(float s) => Scale(s, s);

    /// <summary>Leans the top to the side: the x of a point grows with its y.</summary>
    public readonly Pose Lean(float k) { var p = this; p.Bx += Ax * k; p.By += Ay * k; return p; }

    public readonly bool Mirrored => Ax * By - Ay * Bx < 0;
}
