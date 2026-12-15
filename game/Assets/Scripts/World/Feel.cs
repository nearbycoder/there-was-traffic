using System;
using UnityEngine;

namespace Traffic;

/// <summary>A number that springs to its target.</summary>
public struct Spring
{
    public float X, V;
    public Spring(float x) { X = x; V = 0; }

    /// <summary>Frequency in swings per second; damping 1 = no overshoot, .3 = bouncy.</summary>
    public void To(float target, float frequency, float damping, float dt)
    {
        // Closed form of a damped spring, so it stays stable at any frame rate.
        float w = frequency * 6.2831853f, x = X - target;
        if (damping < .999f)
        {
            float wd = w * MathF.Sqrt(1 - damping * damping), e = MathF.Exp(-damping * w * dt), c = MathF.Cos(wd * dt), s = MathF.Sin(wd * dt), k = (V + damping * w * x) / wd;
            float nx = e * (x * c + k * s); V = e * ((k * wd - damping * w * x) * c - (x * wd + damping * w * k) * s); X = target + nx;
        }
        else { float e = MathF.Exp(-w * dt), k = V + w * x; X = target + (x + k * dt) * e; V = (V - w * k * dt) * e; }
    }
}

public static class Feel
{
    static uint seed = 2463534242;
    static uint Next() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return seed; }

    /// <summary>Cheap randomness for looks only. The rules have their own.</summary>
    public static float Rnd() => (Next() & 0xffffff) / 16777216f;
    public static float Rnd(float a, float b) => a + (b - a) * Rnd();
    public static int Rnd(int n) => (int)(Next() % (uint)Mathf.Max(1, n));
    public static bool Chance(float p) => Rnd() < p;
    public static T Any<T>(params T[] of) => of[Rnd(of.Length)];
    /// <summary>The same random number for the same input, 0 to 1.</summary>
    public static float Hash(int i) { uint h = (uint)i * 374761393u + 668265263u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; }

    public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
    public static float Out(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }
    public static float In(float t) { t = Mathf.Clamp01(t); return t * t * t; }
    public static float BackOut(float t) { t = Mathf.Clamp01(t) - 1; return 1 + t * t * (2.7f * t + 1.7f); }
    /// <summary>Moves a toward b; the rate is how much of the gap closes per second, independent of frame rate.</summary>
    public static float Ease(float a, float b, float rate, float dt) => b + (a - b) * MathF.Exp(-rate * dt);
    public static Color Ease(Color a, Color b, float rate, float dt) => Color.Lerp(b, a, MathF.Exp(-rate * dt));

    public static Color32 Fade(Color32 c, float alpha) { c.a = (byte)(c.a * Mathf.Clamp01(alpha)); return c; }
    public static Color32 Hex(uint rgb, byte a = 255) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, a);
}

/// <summary>Colours the code needs by name. The same values as in art/kit/inkkit.py.</summary>
public static class Paint
{
    public static readonly Color32 White = Feel.Hex(0xffffff), Ink = Feel.Hex(0x2b1a3f), Cream = Feel.Hex(0xfff1d2), Paper = Feel.Hex(0xf7ead0), Green = Feel.Hex(0x3fd873), Amber = Feel.Hex(0xffac2a),
        Red = Feel.Hex(0xff4a4f), Lettuce = Feel.Hex(0x9ddc4a), Lilac = Feel.Hex(0xc8adff), Yellow = Feel.Hex(0xffd035), Butter = Feel.Hex(0xffe993), Sky = Feel.Hex(0x74ccff), Pink = Feel.Hex(0xff98c6),
        Rose = Feel.Hex(0xf2548f), Orange = Feel.Hex(0xff9332), Coral = Feel.Hex(0xff7460), Mint = Feel.Hex(0x86e6c6), Snail = Feel.Hex(0xffd9ad), Fog = Feel.Hex(0xdde1ee);
}
