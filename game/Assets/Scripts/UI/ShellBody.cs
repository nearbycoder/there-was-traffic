using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>
/// One layer of the drawn shell. Everything is made of triangles, so it is sharp at any size; the centre of the spiral is the corner of the element.
/// Layers are drawn again only while the shell grows, the camera zooms or a light changes.
/// </summary>
abstract class ShellLayer : VisualElement
{
    const float Fine = .05f;
    /// <summary>Interface units for one node width, and for one pixel; and the place where the shell ends for now.</summary>
    public float Zoom = 100, Pixel = 1, Grown = 5;

    protected readonly ShellPen pen = new(); protected int n; protected float end;
    protected readonly float[] angle = new float[720], low = new float[720], high = new float[720]; protected readonly Vector2[] way = new Vector2[720];

    protected ShellLayer() { pickingMode = PickingMode.Ignore; style.position = Position.Absolute; generateVisualContent += c => { pen.Soft = Pixel; Trace(); Draw(); pen.Hand(c); }; }

    protected abstract void Draw();

    /// <summary>Walks along the corridor once and notes where both walls are.</summary>
    void Trace()
    {
        end = ShellSpiral.Angle(Grown); n = Mathf.Clamp(Mathf.CeilToInt(end / Fine), 8, angle.Length - 1);
        for (int i = 0; i <= n; i++) { float a = angle[i] = end * i / n; way[i] = ShellSpiral.Way(a); low[i] = ShellSpiral.Wall(a - ShellSpiral.Turn) * Zoom; high[i] = ShellSpiral.Wall(a) * Zoom; }
    }

    /// <summary>A growth stripe across the corridor, bent the way a shell grows.</summary>
    protected void Stripe(float at, float half, Color32 from, Color32 to)
    {
        pen.Lift();
        for (int k = 0; k <= 7; k++) { float v = k / 7f, bend = .13f * Mathf.Sin(Mathf.PI * v) - .05f, h = half * (.62f + .55f * v); pen.Rib(Across(at + bend - h, v), Across(at + bend + h, v), from, to); }
    }

    /// <summary>A point of the corridor: v is 0 at the inner wall and 1 at the outer one.</summary>
    protected Vector2 Across(float place, float v) { float a = ShellSpiral.Angle(place); return ShellSpiral.Way(a) * (Mathf.Lerp(ShellSpiral.Wall(a - ShellSpiral.Turn), ShellSpiral.Wall(a), v) * Zoom); }

    /// <summary>Stripes are drawn by hand: never quite the same distance, never quite the same width.</summary>
    protected static (float at, float half) Hand(int stripe) => (stripe * .5f + .14f * (Feel.Hash(stripe + 40) - .5f), .085f + .05f * Feel.Hash(stripe + 90));
}

/// <summary>The corridor: warm and bright where he has been, dim ahead, in another colour with every turn.</summary>
sealed class ShellFloor : ShellLayer
{
    static readonly (float at, Color c)[] warm =
    {
        (0, Feel.Hex(0xffcf83)), (2.5f, Feel.Hex(0xffb85f)), (6, Feel.Hex(0xff994c)), (10, Feel.Hex(0xff7b50)), (14, Feel.Hex(0xf95f68)),
        (19, Feel.Hex(0xe94f8f)), (25, Feel.Hex(0xb84fb6)), (31, Feel.Hex(0x8753d2)), (40, Feel.Hex(0x4f3bb0)),
    };
    static readonly Color cream = Feel.Hex(0xfff0cf);
    static readonly Vector2 dark = new Vector2(.56f, .83f).normalized, glint = new Vector2(-.75f, -.66f).normalized;
    static readonly float[] across = { 0, .14f, .5f, .86f, 1 }, round = { .90f, 1, 1.04f, .99f, .88f };

    /// <summary>The light of every node from 0 to 1, and how far down the corridor some of it reaches.</summary>
    public readonly float[] Lamps = new float[ShellSpiral.Count]; public float Reach;
    readonly float[] place = new float[720], light = new float[720];

    /// <summary>The colour of the corridor at a place, from dark to fully lit.</summary>
    public static Color Tone(float place, float light)
    {
        int i = 0; while (i < warm.Length - 2 && warm[i + 1].at < place) i++; var c = Color.Lerp(warm[i].c, warm[i + 1].c, (place - warm[i].at) / (warm[i + 1].at - warm[i].at));
        return Color.Lerp(new Color(c.r * .34f + .12f, c.g * .19f + .055f, c.b * .40f + .21f), c, light);
    }

    float Light(float at)
    {
        int i = Mathf.Clamp((int)at, 0, Lamps.Length - 1), j = Mathf.Min(i + 1, Lamps.Length - 1); float f = Mathf.Max(0, at - i);
        return Mathf.Max(Mathf.Max(.30f * Feel.Smooth((Reach + .8f - at) / .7f), Mathf.Min(Lamps[i], Lamps[j])), Mathf.Max(Lamps[i] * Near(f), Lamps[j] * Near(1 - f)));
        static float Near(float far) => 1 - Feel.Smooth((far - .38f) / .45f);
    }

    protected override void Draw()
    {
        for (int i = 0; i <= n; i++) { place[i] = ShellSpiral.Place(angle[i]); light[i] = Light(place[i]); }
        int last = -1; Color32 near = new Color(.04f, .015f, .09f, .80f), far = Feel.Fade(near, 0);       // a soft dark edge lifts the shell off the night behind it
        for (int i = 0; i <= n; i++) if (angle[i] > end - ShellSpiral.Turn) { int a = pen.Dot(way[i] * high[i], near); pen.Dot(way[i] * (high[i] + .46f * Zoom), far); if (last >= 0) pen.Quad(last, last + 1, a + 1, a); last = a; }
        last = -1;
        for (int i = 0; i <= n; i++)
        {
            var t = Tone(place[i], light[i]); int first = 0;
            for (int k = 0; k < across.Length; k++) { var c = t * round[k]; c.a = 1; int d = pen.Dot(way[i] * Mathf.Lerp(low[i], high[i], across[k]), c); if (k == 0) first = d; }
            if (last >= 0) for (int k = 0; k < across.Length - 1; k++) pen.Quad(last + k, last + k + 1, first + k + 1, first + k);
            last = first;
        }
        for (int s = -7; ; s++) { var (at, half) = Hand(s); if (at + half + .25f > Grown) break; Stripe(at, half, Pale(at - half), Pale(at + half)); }
        Shades();
        Color32 Pale(float at) { float l = Light(Mathf.Max(0, at)); return Color.Lerp(Tone(at, l), cream, .07f + .25f * l); }
    }

    /// <summary>The light comes from the upper left: a flat shadow on the far side of every turn, a glint on the near side.</summary>
    void Shades()
    {
        pen.Lift();
        for (int i = 0; i <= n; i++)
        {
            float w = (high[i] - low[i]) * .30f * Feel.Smooth(Vector2.Dot(way[i], dark) * 1.15f); if (w < .3f) { pen.Lift(); continue; }
            var c = Shade(i); pen.Rib(way[i] * (high[i] - w), way[i] * high[i], c, c);
        }
        pen.Lift();
        for (int i = 0; i <= n; i++)
        {
            float w = (high[i] - low[i]) * .20f * Feel.Smooth(-Vector2.Dot(way[i], dark) * 1.15f); if (w < .3f || low[i] <= 0) { pen.Lift(); continue; }
            var c = Shade(i); pen.Rib(way[i] * low[i], way[i] * (low[i] + w), c, c);
        }
        pen.Lift();
        for (int i = 0; i <= n; i++)
        {
            float room = high[i] - low[i], w = room * .062f * Feel.Smooth((Vector2.Dot(way[i], glint) - .62f) / .3f); if (w < .3f) { pen.Lift(); continue; }
            Color32 g = Feel.Fade(Color.white, .10f + .58f * light[i]); float r = high[i] - room * .115f; pen.Rib(way[i] * (r - w), way[i] * r, g, g);
        }
        // Shadows lean towards the next colour, like everywhere in the game.
        Color32 Shade(int i) { var c = Tone(place[i] + 6, light[i]) * .86f; c.a = .80f; return c; }
    }
}

/// <summary>The ink: the long wall, thicker on the outside, and the mouth where the shell ends for now.</summary>
sealed class ShellWall : ShellLayer
{
    static readonly Color32 ink = Paint.Ink, lip = Feel.Hex(0xffe8cd), lipShade = Feel.Hex(0xdc9d9f), hole = Feel.Hex(0x6b3383), holeEdge = Feel.Hex(0x3a1a56);

    protected override void Draw()
    {
        float thin = 2.2f + .036f * Zoom, bold = 3 + .055f * Zoom; pen.Lift();
        for (int i = 0; i <= n; i++)
        {
            float a = angle[i], outside = Feel.Smooth((a - (end - ShellSpiral.Turn) + .45f) / .8f), wave = Mathf.Sin(a * 2.3f + 1) * .5f + Mathf.Sin(a * 5.1f + 2) * .3f + Mathf.Sin(a * 9.7f) * .2f;
            float half = Mathf.Lerp(thin, bold, outside) / 2 * (1 + .16f * Mathf.Sin(a * 3.1f + 4) + .08f * wave) * Feel.Smooth(a / 3), r = high[i] + wave * .010f * Zoom + outside * half * .6f;
            pen.Rib(way[i] * (r - half), way[i] * (r + half), ink, ink);
        }
        Vector2 u = ShellSpiral.Way(end), v = ShellSpiral.Ahead(end); float w = ShellSpiral.Width(end) * Zoom, tall = w * .54f, deep = w * .25f; var at = u * ShellSpiral.Middle(end) * Zoom + v * deep * .1f;
        pen.Disc(at, u * (tall + bold), v * (deep + bold), ink, ink); pen.Disc(at, u * tall, v * deep, lipShade, lipShade); pen.Disc(at - new Vector2(.016f, .022f) * w, u * tall * .95f, v * deep * .92f, lip, lip);
        pen.Disc(at + v * deep * .04f, u * (tall * .74f + thin * .6f), v * (deep * .60f + thin * .6f), ink, ink); pen.Disc(at + v * deep * .04f, u * tall * .74f, v * deep * .60f, hole, holeEdge);
    }
}

/// <summary>What has not grown yet: the same spiral going on in the dark, all the way out of the picture.</summary>
sealed class ShellNight : ShellLayer
{
    static readonly Color wall = Feel.Hex(0x180b2a), band = Feel.Hex(0x5a3570), glow = Feel.Hex(0xa8457c);

    protected override void Draw()
    {
        float far = 1500 / Zoom, lit = ShellSpiral.Wall(end) * 1.55f * Zoom; pen.Disc(Vector2.zero, lit, Feel.Fade(glow, .62f), Feel.Fade(glow, 0), false, 64);
        for (int s = (int)(Grown * 2); ; s++)
        {
            var (at, half) = Hand(s); float a = ShellSpiral.Angle(at); if (ShellSpiral.Wall(a - ShellSpiral.Turn) > far) break;
            Color32 c = Feel.Fade(band, .34f * Mathf.Clamp01(1.25f - ShellSpiral.Wall(a) * Zoom / 1150)); Stripe(at, half, c, c);
        }
        pen.Lift();
        for (float a = end; ShellSpiral.Wall(a - ShellSpiral.Turn) < far; a += .08f)
        {
            float r = ShellSpiral.Wall(a) * Zoom, half = (2.6f + .03f * Zoom) / 2 * (1 + .16f * Mathf.Sin(a * 3.1f + 4)); Color32 k = Feel.Fade(wall, .9f * Feel.Smooth((a - end) / .6f));
            var w = ShellSpiral.Way(a); pen.Rib(w * (r - half), w * (r + half), k, k);
        }
    }
}
