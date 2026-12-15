using UnityEngine;

namespace Traffic;

/// <summary>
/// Where everything is inside the shell. One wall winds out from the centre, and the corridor lies between one turn of it and the next.
/// An angle keeps counting from the centre and never starts again. A place is a position along the corridor, counted in nodes: 4.5 is halfway between two.
/// Lengths are about one node wide, y points down.
/// </summary>
static class ShellSpiral
{
    public const float Turn = 2 * Mathf.PI;
    const float Slope = .130f, Growth = .0020f;                 // how fast the wall moves outwards, and how much faster with every turn
    const float First = 10.6f, Apart = 1.24f;                   // angle of the second node, and the way from one node to the next in node widths
    const float Fills = .76f, Heart = 1.12f, Gate = 1.22f;      // part of the corridor a node fills, size of the first node, how much bigger the last one is
    const float Mouth = 62 * Mathf.Deg2Rad;                     // where on the screen the corridor ends: below, to the right

    public static readonly int Count = Content.Nodes.Length;
    static readonly float[] angles = new float[Count], sizes = new float[Count];
    static readonly Vector2[] spots = new Vector2[Count];
    static readonly float tilt;

    static ShellSpiral()
    {
        float a = First; sizes[0] = Heart; angles[0] = First - 1.35f;
        for (int i = 1; i < Count; i++)
        {
            float big = i == Count - 1 ? Gate : 1;
            if (i > 1) for (float gone = 0, from = Width(a) * Fills; gone < Apart * (from + Width(a) * Fills * big) / 2; a += .002f) gone += .002f * Middle(a);
            angles[i] = a; sizes[i] = Width(a) * Fills * big;
        }
        tilt = Mouth + a; for (int i = 1; i < Count; i++) spots[i] = Way(angles[i]) * Middle(angles[i]);
    }

    /// <summary>Distance of the wall from the centre.</summary>
    public static float Wall(float angle) => angle > 0 ? angle * (Slope + Growth * angle) : 0;
    public static float Middle(float angle) => (Wall(angle) + Wall(angle - Turn)) / 2;
    public static float Width(float angle) => Wall(angle) - Wall(angle - Turn);
    /// <summary>Direction from the centre, as it is on the screen.</summary>
    public static Vector2 Way(float angle) => new(Mathf.Cos(tilt - angle), Mathf.Sin(tilt - angle));
    /// <summary>Direction along the corridor, towards the mouth.</summary>
    public static Vector2 Ahead(float angle) => new(Mathf.Sin(tilt - angle), -Mathf.Cos(tilt - angle));

    public static Vector2 Spot(int node) => spots[node];
    public static float Size(int node) => sizes[node];

    public static float Angle(float place)
    {
        if (place < 0) return Mathf.Max(0, angles[0] + place * 1.25f);
        int i = Mathf.Min((int)place, Count - 2); return angles[i] + (angles[i + 1] - angles[i]) * (place - i);
    }

    public static float Place(float angle)
    {
        if (angle <= angles[0]) return 0; int i = 0; while (i < Count - 2 && angles[i + 1] < angle) i++;
        return i + (angle - angles[i]) / (angles[i + 1] - angles[i]);
    }

    /// <summary>The room a shell takes that has grown up to this place.</summary>
    public static Rect Box(float place)
    {
        float end = Angle(place); Vector2 low = Vector2.zero, high = Vector2.zero;
        for (int i = 0; i <= 60; i++) { float a = end - Turn * i / 60; var p = Way(a) * Wall(a); low = Vector2.Min(low, p); high = Vector2.Max(high, p); }
        return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
    }
}
