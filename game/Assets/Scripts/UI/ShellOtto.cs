using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>
/// Otto at home on his cushion. He rolls in, pops out with the thing he came for, watches what is chosen and hops when his shell grows.
/// Drawn from the same parts as on the street (World/Snail.cs); his own units are those of the street.
/// </summary>
sealed class ShellOtto : VisualElement
{
    static readonly Color32 ink = Paint.Ink, plush = Feel.Hex(0xe0558f), plushDark = Feel.Hex(0xa8347f), plushLight = Feel.Hex(0xff9cc0), tassel = Feel.Hex(0xffd04f), tasselDark = Feel.Hex(0xf2a02e), lamp = Feel.Hex(0xffb070);

    readonly ShellPen pen = new(); readonly Vector2[] edge = new Vector2[44], shape = new Vector2[44];
    readonly Part body, shell, mouth, bow, shut, joy; readonly Part[] eye = new Part[2], pupil = new Part[2]; readonly Spot back, face, hand;
    Spring hop = new(0), squash = new(0), bulge = new(0), tuck = new(1), left = new(0), right = new(0), seat = new(0);
    Vector2 gaze; float time, blink = 2, happy, away = 1, size = 80, middle, floor; int run = 1, wears = 1; bool rolling; Action found;

    /// <summary>Where the thing he looks at is, in the units of the sheet.</summary>
    public Vector2 Eyes;
    /// <summary>He faces left.</summary>
    public bool Flip;
    /// <summary>The size of one pixel.</summary>
    public float Pixel = 1;

    public ShellOtto()
    {
        pickingMode = PickingMode.Ignore; AddToClassList("sh-otto"); generateVisualContent += Draw;
        var lids = Atlas.Get("otto_lids"); shut = lids["shut"]; joy = lids["joy"]; var art = Atlas.Get("otto"); body = art["body"]; shell = art["shell"]; mouth = art["mouth"]; bow = art["bow"];
        for (int i = 0; i < 2; i++) { eye[i] = art["eye" + i]; pupil[i] = art["pupil" + i]; }
        back = art.At("back", -.2f, 1.2f); face = art.At("face", .76f, 1.4f); hand = art.At("hand", 1.02f, .4f);
        // The outline of a pillow at size 1: round like a lens, with blunt ends.
        for (int i = 0; i < edge.Length; i++) { float a = ShellSpiral.Turn * i / edge.Length, c = Mathf.Cos(a), s = Mathf.Sin(a); edge[i] = new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .72f), Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 1.15f)); }
    }

    /// <summary>Makes him as big as the room allows, with everything he carries. Returns how tall that is.</summary>
    public float Fit(float width, float height, int run)
    {
        // Mitt and mints hang behind him, the umbrella and the cake are on top of his shell.
        bool behind = run >= 6; float wide = behind ? 3.20f : 2.75f, high = run >= 7 ? 2.78f : run >= 5 ? 2.40f : 2.28f; size = Mathf.Min(width / wide, height / high);
        middle = width / 2 + (behind ? (Flip ? -1 : 1) * .10f * size : 0); floor = (high - .46f) * size; style.width = width; style.height = high * size; return high * size;
    }

    /// <summary>The middle of his face, in the units of the sheet.</summary>
    public Vector2 Face => layout.position + new Vector2(middle + (Flip ? -1 : 1) * face.X * size, floor - face.Y * size);

    /// <summary>Rolls in with what he has been wearing, and pops out with what this run brings.</summary>
    public void Come(int run, Action found) { this.run = run; wears = run - 1; this.found = found; rolling = true; away = 1; tuck = new(1); Sound.Play("roll", .35f, 1.15f); }

    public void Finish() { if (rolling) { away = 0; Arrive(); } tuck = new(0); }

    void Arrive() { rolling = false; wears = run; seat.V -= 5; happy = 1; Hop(1); found?.Invoke(); }

    public void Hop(float power) { hop.V = Mathf.Max(hop.V, 2.8f * power); squash.V -= 2.2f * power; left.V += Feel.Rnd(-200, 200) * power; right.V += Feel.Rnd(-200, 200) * power; }
    /// <summary>His shell has grown a little.</summary>
    public void Swell() { bulge.V += 2.4f; happy = 1; Hop(.8f); }

    public void Step(float dt)
    {
        time += dt; happy = Feel.Ease(happy, 0, 1.1f, dt); if (rolling && (away -= dt / .62f) <= 0) { away = 0; Arrive(); }
        hop.To(0, 2.3f, .42f, dt); if (hop.X < 0) { hop.X = 0; if (hop.V < -1) { squash.V += -hop.V * .6f; seat.V += hop.V * 1.2f; } hop.V = 0; }
        squash.To(0, 3.6f, .28f, dt); bulge.To(0, 3.4f, .24f, dt); seat.To(0, 3.0f, .30f, dt); tuck.To(rolling ? 1 : 0, 3.0f, .42f, dt);
        var to = (Eyes - Face) / size; to.y = -to.y; if (Flip) to.x = -to.x; gaze = Vector2.Lerp(gaze, to.normalized * Mathf.Min(1, to.magnitude / 1.5f), 1 - Mathf.Exp(-9 * dt));
        left.To(-gaze.x * 13, 2.5f, .30f, dt); right.To(-gaze.x * 15, 2.1f, .28f, dt); if ((blink -= dt) < -.13f) blink = Feel.Chance(.2f) ? .16f : Feel.Rnd(1.6f, 4.8f); MarkDirtyRepaint();
    }

    // ---- drawing --------------------------------------------------------------------------------

    void Draw(MeshGenerationContext c)
    {
        float u = size, dir = Flip ? -1 : 1, dent = Mathf.Clamp(seat.X, -1, 1), sink = dent * .05f * u; var at = new Vector2(middle, floor); pen.Soft = Pixel;
        pen.Disc(at - new Vector2(0, .62f * u), 2.1f * u, Feel.Fade(lamp, .30f), Feel.Fade(lamp, 0), false, 48); Cushion(at + new Vector2(0, .17f * u - sink * .5f), u, 1 - dent * .10f); pen.Hand(c);
        // His own drawing has y pointing up. While he rolls, everything turns around the middle of his shell.
        float gone = (1 - Feel.Out(1 - away)) * -3.4f * u * dir, sq = Mathf.Clamp(squash.X * .14f, -.16f, .18f), breath = Mathf.Sin(time * 2.1f) * .012f;
        var root = Pose.At(at.x + gone, at.y - hop.X * .40f * u - sink, dir * u * (1 + sq * .6f), -u * (1 - sq + breath)); if (away > 0) root = root.Move(-.10f, .72f).Turn(-dir * gone / (.62f * u) * Mathf.Rad2Deg).Move(.10f, -.72f);
        float t = Mathf.Clamp(tuck.X, 0, 1.15f), k = 1 - t; bool worn = k > .5f; var skin = root.Move(-.16f * t, .10f * t).Scale(Mathf.Max(.02f, 1 - t * .92f), Mathf.Max(.02f, 1 - t * .80f));
        if (k > .04f)
        {
            Put(c, body, skin); if (worn && wears >= 6) Item(c, "item_mitt", skin.Move(-1.06f, .05f)); if (worn && wears >= 8) Item(c, "item_mints", skin.Move(-1.34f, .30f)); DrawEyes(c, skin, k);
            Put(c, mouth, skin.Move(mouth.At.x, mouth.At.y).Scale(1 + happy * .55f, 1 + happy * 1.1f), false); if (worn && wears >= 2) Put(c, bow, skin);
        }
        float b = Mathf.Clamp(bulge.X * .15f, -.10f, .20f); var house = root.Move(shell.At.x, shell.At.y).Turn(Mathf.Sin(time * 1.3f) * .8f + sq * 20).Scale(1 + b, 1 + b * .7f - breath * .5f).Move(-shell.At.x, -shell.At.y);
        Put(c, shell, house); if (!worn) return; var top = house.Move(back.X, back.Y); if (wears >= 5) Item(c, "item_umbrella", top); if (wears >= 7) Item(c, "item_cake", top.Move(0, .20f));
        if (wears >= 3) Item(c, wears >= 9 ? "item_bouquet_big" : "item_bouquet_small", skin.Move(hand.X, hand.Y).Turn(Mathf.Sin(time * 1.7f) * 1.5f - sq * 30));
    }

    /// <summary>Eyes on their stalks, and his glasses. They follow what he looks at, and close when he's glad.</summary>
    void DrawEyes(MeshGenerationContext c, in Pose skin, float k)
    {
        bool glad = happy > .35f;
        for (int i = 0; i < 2; i++)
        {
            var e = eye[i]; var stalk = skin.Move(e.At.x, e.At.y).Turn((i == 0 ? left.X : right.X) * .8f).Scale(1, Mathf.Lerp(.35f, 1, k)); Put(c, e, stalk, false); var ball = stalk.Move(pupil[i].At.x - e.At.x - .04f, .40f);
            if (glad || blink < 0) Put(c, glad ? joy : shut, ball, false); else Put(c, pupil[i], ball.Move(gaze.x * .062f, gaze.y * .066f), false);
        }
        if (wears >= 4) Item(c, "item_glasses", skin.Move(face.X, face.Y - .40f).Turn((left.X + right.X) * .4f).Move(0, .40f * Mathf.Lerp(.35f, 1, k)));
    }

    static void Item(MeshGenerationContext c, string name, in Pose p) { foreach (var q in Atlas.Get(name).Parts) Put(c, q, p); }

    /// <summary>One part of the drawing, at its place in the pose or right at the pose's own.</summary>
    static void Put(MeshGenerationContext c, Part s, in Pose pose, bool placed = true)
    {
        if (s == null) return; var p = placed ? pose.Move(s.At.x, s.At.y) : pose; float l = s.Left, t = s.Top, r = l + s.W, b = t - s.H; var m = c.Allocate(4, 6, Atlas.Pages[s.Page]); var uv = m.uvRegion;
        Corner(p, l, t, s.U0, s.V1); Corner(p, r, t, s.U1, s.V1); Corner(p, r, b, s.U1, s.V0); Corner(p, l, b, s.U0, s.V0);
        // The interface only shows triangles that run clockwise; a mirrored pose turns them around.
        int one = p.Mirrored ? 1 : 2, two = 3 - one; m.SetNextIndex(0); m.SetNextIndex((ushort)one); m.SetNextIndex((ushort)two); m.SetNextIndex(0); m.SetNextIndex((ushort)(one + 1)); m.SetNextIndex((ushort)(two + 1));
        void Corner(in Pose at, float x, float y, float u, float v) { var q = at.Point(x, y); m.SetNextVertex(new Vertex { position = new Vector3(q.x, q.y, Vertex.nearZ), tint = Paint.White, uv = new Vector2(uv.xMin + u * uv.width, uv.yMin + v * uv.height) }); }
    }

    /// <summary>A plump cushion with a gold tassel at each end. The middle gives way where he sits.</summary>
    void Cushion(Vector2 at, float u, float fat)
    {
        float w = 1.26f * u, h = .27f * u * fat; Tassel(at, -1, u); Tassel(at, 1, u);
        Pillow(at, w, h, plush); Pillow(at + new Vector2(0, h * .34f), w * .95f, h * .66f, plushDark); Pillow(at + new Vector2(0, -h * .30f), w * .90f, h * .50f, plushLight);
        pen.Disc(at + new Vector2(0, -h * .62f), new Vector2(.98f * u, 0), new Vector2(0, .10f * u), Feel.Fade(plushDark, .70f), Feel.Fade(plushDark, 0), false);
        Outline(at, w, h); pen.Line(shape, .075f * u, ink, true);
    }

    void Pillow(Vector2 at, float w, float h, Color32 c) { Outline(at, w, h); pen.Fill(shape, at, c, c); }
    void Outline(Vector2 at, float w, float h) { for (int i = 0; i < edge.Length; i++) shape[i] = at + new Vector2(edge[i].x * w, edge[i].y * h); }

    void Tassel(Vector2 cushion, int side, float u)
    {
        var knot = cushion + new Vector2(side * 1.28f * u, 0);
        for (int i = -1; i <= 1; i++)
        {
            var tip = knot + new Vector2(side * .06f + i * .075f, .25f) * u; Thread(knot, tip, .05f * u, .075f * u, ink, ink); Thread(knot, tip - new Vector2(0, .04f * u), .02f * u, .038f * u, tassel, tasselDark);
        }
        pen.Disc(knot, .115f * u, ink, ink, true, 20); pen.Disc(knot, .07f * u, tassel, tassel, true, 20);
    }

    void Thread(Vector2 from, Vector2 to, float thin, float thick, Color32 top, Color32 bottom)
    {
        pen.Lift(); pen.Rib(from - new Vector2(thin, 0), from + new Vector2(thin, 0), top, top); pen.Rib(to - new Vector2(thick, 0), to + new Vector2(thick, 0), bottom, bottom);
    }
}
