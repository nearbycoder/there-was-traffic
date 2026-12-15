using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>
/// A car from the front, so close that its windscreen fills the screen. This is only the drawing, in layers: what is behind the glass, the
/// steering wheel and the light on the glass, the painted body with a hole where the windscreen is, and the wipers.
/// </summary>
public sealed class TicketCar
{
    /// <summary>The canvases reach this far over the edge of the board, for screens with notches.</summary>
    public const float Over = 200;

    static readonly Color face = Feel.Hex(0x4cb2f4), shade = Feel.Hex(0x5787dc), shine = Feel.Hex(0xa9e2ff), dark = Feel.Hex(0x3b2a5e), seat = Feel.Hex(0x57438a), chrome = Feel.Hex(0xe6ecf9), steel = Feel.Hex(0x9fb0d8);

    /// <summary>The windscreen at its widest, and how much narrower it is at the top on either side.</summary>
    public Rect Glass; public float Lean;
    /// <summary>How thick the pillars are, the height of the roof, and how big the details of the bonnet are.</summary>
    public float Pillar, Roof, Detail;
    /// <summary>Where the driver sits.</summary>
    public Rect Driver;
    Vector2 size;

    public void Lay(float width, float height) => size = new(width, height);

    static Vector2 O(Rect r) => r.min + new Vector2(Over, Over);

    /// <summary>The edge of the windscreen. grow: further out on all sides; lift: further out at the top and on the left only.</summary>
    void Window(Painter2D p, Vector2 o, float grow = 0, float lift = 0)
    {
        var g = Glass; float round = Mathf.Min(52, g.height * .12f) * Mathf.Lerp(.6f, 1, Detail) + grow;
        p.Shape(new[] { o + new Vector2(g.x + Lean - grow - lift, g.y - grow - lift), o + new Vector2(g.xMax - Lean + grow, g.y - grow - lift), o + new Vector2(g.xMax + grow, g.yMax + grow), o + new Vector2(g.x - grow - lift, g.yMax + grow) }, new[] { round, round, round * .8f, round * .8f }, new[] { 9 * Detail, 6 * Detail, 10 * Detail, 6 * Detail });
    }

    /// <summary>The outline of the car with a hole for the windscreen. grow: further out, for the contour; cut: narrower on the right, for the shadow.</summary>
    void Shell(Painter2D p, Vector2 o, Color color, float grow = 0, float cut = 0, float lift = 0)
    {
        var g = Glass; float d = Detail, w = size.x, belt = g.yMax - 4 - grow, wing = belt + 44 * d, top = g.y - Roof - grow, side = Pillar + grow, round = 78 * d + grow, neck = Mathf.Max(6, 30 * d - grow); p.fillColor = color; p.BeginPath();
        p.Shape(new[]
        {
            o + new Vector2(g.x + Lean - side, top), o + new Vector2(g.xMax - Lean + side - cut, top), o + new Vector2(g.xMax + side - cut, belt), o + new Vector2(w + 120, wing), o + new Vector2(w + 120, size.y + Over), o + new Vector2(-120, size.y + Over),
            o + new Vector2(-120, wing), o + new Vector2(g.x - side, belt)
        }, new[] { round, round, neck, 60, 10, 10, 60, neck }, new[] { 12 * d, 9 * d, 0, 0, 0, 0, 0, 9 * d });
        Window(p, o, 0, lift); p.Fill(FillRule.OddEven);
    }

    /// <summary>The street behind the car, at the end of a long day.</summary>
    public void Street(Painter2D p, Rect r)
    {
        var o = O(r); float foot = r.yMax; p.fillGradient = FillGradient.MakeLinearGradient(Feel.Hex(0x3a2a78), Feel.Hex(0x9a5a9c), o, o + new Vector2(0, size.y * .55f), AddressMode.Clamp); p.BeginPath(); p.MoveTo(r.min); p.LineTo(new(r.xMax, r.y)); p.LineTo(r.max); p.LineTo(new(r.x, foot)); p.ClosePath(); p.Fill();
        for (int i = 0; i < 26; i++) p.Dot(o + new Vector2(size.x * Feel.Hash(i + 300), size.y * .12f * Feel.Hash(i + 340)), 1 + 1.3f * Feel.Hash(i + 380), new Color(1, .95f, .82f, .75f));
        float x = r.x; for (int i = 0; x < r.xMax; i++)
        {
            float wide = (96 + 70 * Feel.Hash(i + 500)) * Mathf.Lerp(.6f, 1, Detail), top = o.y + (34 + 50 * Feel.Hash(i + 540)) * Mathf.Lerp(.6f, 1, Detail); p.fillColor = i % 2 == 0 ? Feel.Hex(0x33256a) : Feel.Hex(0x2c205c);
            p.BeginPath(); p.MoveTo(new(x, foot)); p.LineTo(new(x, top)); if (i % 3 != 1) p.LineTo(new(x + wide * .5f, top - 30 * Detail)); p.LineTo(new(x + wide, top)); p.LineTo(new(x + wide, foot)); p.ClosePath(); p.Fill();
            for (float y = top + 22 * Detail; y < o.y + size.y * .8f; y += 54 * Detail) for (int k = 0; k < 2; k++) { bool lit = Feel.Hash(i * 31 + k * 7 + (int)y) > .45f; p.Flat(new Rect(x + wide * (.2f + .38f * k), y, wide * .2f, 25 * Detail), 4 * Detail, lit ? Feel.Hex(0xffcf7a) : Feel.Hex(0x473585), i + k, .6f); }
            x += wide + 3;
        }
    }

    /// <summary>The seats, and the dark around them.</summary>
    public void Inside(Painter2D p, Rect r)
    {
        var o = O(r); var g = Glass; float d = Detail;
        p.BeginPath(); Window(p, o, 7); p.fillGradient = FillGradient.MakeLinearGradient(Feel.Hex(0x4a3675), Feel.Hex(0x7562a8), o + new Vector2(0, g.y), o + new Vector2(0, g.yMax), AddressMode.Clamp); p.Fill();
        Seat(Driver.center.x); Seat(g.x + g.xMax - Driver.center.x);
        void Seat(float x)
        {
            float w = 104 * d, h = 190 * d, y = o.y + g.yMax - 158 * d; var back = new Rect(o.x + x - w * .72f, y + 46 * d, w * 1.44f, h); var rest = new Rect(o.x + x - w * .42f, y - 22 * d, w * .84f, 56 * d);
            p.Flat(new Rect(rest.center.x - 22 * d, rest.yMax - 6, 8 * d, 30 * d), 2, Paint.Ink, 5, 0); p.Flat(new Rect(rest.center.x + 14 * d, rest.yMax - 6, 8 * d, 30 * d), 2, Paint.Ink, 6, 0);
            p.Slab(back, 30 * d, seat, Feel.Hex(0x46357a), 7, 4, 6 * d, .12f); p.Slab(rest, 22 * d, seat, Feel.Hex(0x46357a), 8, 4, 5 * d, .16f);
        }
    }

    /// <summary>What is in front of the driver: the dashboard, the steering wheel, and the light on the glass.</summary>
    public void Front(Painter2D p, Rect r)
    {
        var o = O(r); var g = Glass; float d = Detail, bottom = o.y + g.yMax, left = o.x + g.x, right = o.x + g.xMax, middle = o.x + g.center.x, edge = bottom - 40 * d, crest = bottom - 74 * d;
        p.fillColor = dark; p.BeginPath(); p.MoveTo(new(left - 6, bottom + 8)); p.LineTo(new(left - 6, edge)); p.QuadraticCurveTo(new(middle, crest), new(right + 6, edge)); p.LineTo(new(right + 6, bottom + 8)); p.ClosePath(); p.Fill();
        p.Pen(Feel.Hex(0x8f7fc0), 3 * Mathf.Max(d, .7f)); p.BeginPath(); p.MoveTo(new(left + 22 * d, edge - 2.4f * d)); p.QuadraticCurveTo(new(middle, crest), new(right - 22 * d, edge - 2.4f * d)); p.Stroke();
        var at = new Vector2(o.x + Driver.center.x, bottom + 30 * d); float big = Driver.width * .58f;
        p.Pen(Paint.Ink, 21 * d); p.BeginPath(); p.Arc(at, big, 180, 360); p.Stroke(); p.Pen(Feel.Hex(0x6a5896), 11 * d); p.BeginPath(); p.Arc(at, big, 180, 360); p.Stroke(); p.Pen(new Color(1, 1, 1, .35f), 3 * d); p.BeginPath(); p.Arc(at, big + 2.5f * d, 205, 250); p.Stroke();
        Streak(.05f, .12f, .16f); Streak(.195f, .035f, .16f); Streak(.45f, .13f, .10f); Streak(.605f, .035f, .10f);
        void Streak(float from, float wide, float strength)
        {
            float lean = Mathf.Min(g.height * .42f, g.width * .33f), x = left + g.width * from, w = g.width * wide, top = o.y + g.y - 4; p.fillColor = new Color(.72f, .93f, 1, strength);
            p.BeginPath(); p.MoveTo(new(x + lean, top)); p.LineTo(new(x + lean + w, top)); p.LineTo(new(x + w, bottom + 4)); p.LineTo(new(x, bottom + 4)); p.ClosePath(); p.Fill();
        }
    }

    /// <summary>Everything painted. The windscreen stays open, so the tickets can slide under its edge.</summary>
    public void Body(Painter2D p, Rect r)
    {
        var o = O(r); var g = Glass; float d = Detail, w = size.x, h = size.y, belt = g.yMax - 4;
        if (g.x > 44) { Mirror(new Vector2(g.x - Pillar - 22 * d, belt - 96 * d), -1); Mirror(new Vector2(g.xMax + Pillar + 22 * d, belt - 96 * d), 1); }
        float ink = Mathf.Max(d, .62f); Shell(p, o, Paint.Ink, 6 * ink); Shell(p, o, shade); Shell(p, o, face, 0, 9 * d, 7 * d);
        // The rubber around the glass. It is filled, not stroked, because a broad stroke shows a hairline gap where it closes.
        p.fillColor = Paint.Ink; p.BeginPath(); Window(p, o, 8.4f * ink); Window(p, o, -4.4f * ink); p.Fill(FillRule.OddEven); p.Pen(Feel.Hex(0x7a68ab), 2.3f * ink); p.BeginPath(); Window(p, o, 3 * ink); p.Stroke();
        // Light on the roof and on the left pillar.
        var tl = o + new Vector2(g.x + Lean - Pillar, g.y - Roof); p.Pen(shine, 5 * d); p.BeginPath(); p.MoveTo(tl + new Vector2(64 * d, 13 * d)); p.QuadraticCurveTo(tl + new Vector2(200 * d, 4 * d), tl + new Vector2(Mathf.Min(w * .3f, 380 * d), 4 * d)); p.Stroke(); p.Line(tl + new Vector2(Mathf.Min(w * .3f, 380 * d) + 24 * d, 3.6f * d), tl + new Vector2(Mathf.Min(w * .3f, 380 * d) + 50 * d, 3.4f * d));

        // The bonnet: the sill with its slots, two creases, and a broad light.
        float sill = o.y + g.yMax + 9 * d, foot = o.y + h; p.Slab(new Rect(o.x + g.x + g.width * .035f, sill, g.width * .93f, 15 * d), 7 * d, Feel.Hex(0x5f4f94), dark, 11, 4 * Mathf.Max(d, .7f), 3 * d, .2f);
        p.Pen(dark, 3.4f * d); for (int i = 0; i < 11; i++) { float x = o.x + g.center.x + (i - 5) * 17 * d; p.Line(new(x - 4 * d, sill + 4.5f * d), new(x + 4 * d, sill + 9.5f * d)); }
        p.Pen(shade, 5 * d); for (int side = -1; side <= 1; side += 2) { p.BeginPath(); p.MoveTo(new(o.x + g.center.x + side * g.width * .345f, sill + 26 * d)); p.QuadraticCurveTo(new(o.x + g.center.x + side * g.width * .33f, foot - 30 * d), new(o.x + g.center.x + side * g.width * .285f, foot + 30)); p.Stroke(); }
        p.Pen(shine, 6 * d); p.Line(new(o.x + g.center.x - g.width * .30f, sill + 33 * d), new(o.x + g.center.x - g.width * .20f, sill + 31 * d)); p.Line(new(o.x + g.center.x - g.width * .182f, sill + 30.6f * d), new(o.x + g.center.x - g.width * .165f, sill + 30.4f * d));
        Lamp(new(o.x + Mathf.Max(64 * d + 12, g.x + g.width * .085f), foot - 16 * d)); Lamp(new(o.x + w - Mathf.Max(64 * d + 12, g.x + g.width * .085f), foot - 16 * d));

        // Headlamps with tired lids.
        void Lamp(Vector2 at)
        {
            float big = 66 * d; p.Dot(at + new Vector2(1.5f, 2.5f) * d, big + 7 * d, Paint.Ink); p.Dot(at, big, steel); p.Dot(at - new Vector2(3, 3) * d, big - 4 * d, chrome); p.Dot(at, big - 13 * d, Paint.Ink); p.Dot(at, big - 17 * d, Feel.Hex(0xf6c877)); p.Dot(at - new Vector2(3, 4) * d, big - 20 * d, Feel.Hex(0xfff3c9));
            p.Pen(new Color(1, 1, 1, .95f), 7 * d); p.BeginPath(); p.Arc(at, big - 31 * d, 196, 238); p.Stroke();
            p.fillColor = Paint.Ink; p.BeginPath(); p.Arc(at, big + 6 * d, 180, 360); p.ClosePath(); p.Fill(); p.fillColor = shade; p.BeginPath(); p.Arc(at - new Vector2(0, 5 * d), big, 180, 360); p.ClosePath(); p.Fill(); p.fillColor = face; p.BeginPath(); p.Arc(at - new Vector2(2 * d, 9 * d), big - 5 * d, 180, 360); p.ClosePath(); p.Fill();
            p.Pen(shine, 5 * d); p.BeginPath(); p.Arc(at - new Vector2(0, 5 * d), big - 13 * d, 212, 248); p.Stroke();
        }
        void Mirror(Vector2 at, int side) { var b = new Rect(o.x + at.x - 43 * d, o.y + at.y - 30 * d, 86 * d, 62 * d); p.Pen(Paint.Ink, 20 * d); p.Line(new(b.center.x, b.center.y + 10 * d), new(b.center.x - side * 42 * d, b.yMax + 12 * d)); p.Slab(b, 24 * d, face, shade, 21 + side, 5 * d, 7 * d, .5f); }
    }

    /// <summary>One wiper, lying to the left of its hinge, which is in the middle of the right end.</summary>
    public void Wiper(Painter2D p, Rect r)
    {
        float y = r.center.y, right = r.xMax - r.height / 2, left = r.x + 4, k = r.height / 40; var hinge = new Vector2(right, y); var joint = new Vector2(Mathf.Lerp(left, right, .46f), y - 4 * k);
        p.Slab(new Rect(left + 3, y - 1 * k, (right - left) * .88f, 7 * k), 3.4f * k, Feel.Hex(0x6a5896), dark, 41, 3.6f * k, 2.6f * k, 0); p.Pen(Feel.Hex(0xb9c4e2), 1.8f * k); p.Line(new(left + 12 * k, y + 1.2f * k), new(left + (right - left) * .80f, y + 1.2f * k));
        p.Pen(Paint.Ink, 14 * k); p.Line(hinge, joint); p.Dot(joint, 10 * k, Paint.Ink); p.Pen(steel, 6.4f * k); p.Line(hinge, joint); p.Dot(joint, 5.6f * k, chrome); p.Pen(Color.white, 2 * k); p.Line(Vector2.Lerp(hinge, joint, .1f) - new Vector2(0, 1.6f * k), Vector2.Lerp(hinge, joint, .82f) - new Vector2(0, 1.6f * k));
        p.Dot(hinge + new Vector2(1, 1.5f) * k, 18 * k, Paint.Ink); p.Dot(hinge, 13.6f * k, steel); p.Dot(hinge - new Vector2(1.6f, 1.8f) * k, 11 * k, chrome); p.Screw(hinge, 5.4f * k, .6f);
    }

    /// <summary>The number plate.</summary>
    public static void Plate(Painter2D p, Rect r)
    {
        var b = new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 12); float k = r.height / 78; p.Slab(b, 11 * k, Feel.Hex(0xfff6df), Feel.Hex(0xdccbb4), 51, 4.4f, 3.4f, 0);
        p.Flat(new Rect(b.x + 1, b.y + 1, 46 * k, b.height - 3), 10 * k, Feel.Hex(0x2a78d0), 52); p.Screw(new(b.x + 62 * k, b.y + 12 * k), 4.4f * k, .5f); p.Screw(new(b.xMax - 14 * k, b.y + 12 * k), 4.4f * k, 2.1f);
        p.Pen(Feel.Fade(Feel.Hex(0xc9b698), .9f), 2); p.Trace(new Rect(b.x + 51 * k, b.y + 4, b.width - 55 * k, b.height - 9), 8 * k, 53); p.Stroke();
    }
}
