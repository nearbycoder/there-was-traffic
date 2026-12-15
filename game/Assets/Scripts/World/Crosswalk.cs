using System;
using UnityEngine;

namespace Traffic;

/// <summary>The yellow button: dome, ring of signal lamps and dot display.</summary>
public sealed class Crosswalk
{
    const int MaxLamps = 36;

    readonly Art art;
    readonly Part pole, box, dotPart;
    readonly Part[] walls, domes;
    readonly float[] pop = new float[MaxLamps];
    public readonly Dots Display;

    Spring press = new(0), squash = new(0), lean = new(0), big = new(1);
    float flash, green, time, held, ringFlash, charge;
    int shown;

    public float X, Y, Size = 1;
    public bool Hover;
    /// <summary>Signal steps filled and needed. Set by the street every frame.</summary>
    public int Filled, Needed = 10;
    /// <summary>The Green Wave multiplier in force, 1 to 3, and its charge 0 to 1.</summary>
    public int Level = 1; public float Charge;
    public bool Walk;      // the ending: the dome stays green
    /// <summary>The lamps do not chase each other around the ring.</summary>
    public bool Steady;
    /// <summary>1 keeps it in its place on the screen however the camera moves; Sink then lowers it out of the picture.</summary>
    public float Hold, Sink;
    /// <summary>Turns the yellow of the box around the colour wheel, and cuts the post short: the button on the other side.</summary>
    public float Hue; public bool Stub; public Layer Layer = Layer.Front;

    public Crosswalk()
    {
        art = Atlas.Get("button"); pole = art["pole"]; box = art["box"]; dotPart = art["dot"];
        walls = new[] { art["wall_red"], art["wall_amber"], art["wall_green"] }; domes = new[] { art["dome_red"], art["dome_amber"], art["dome_green"] };
        Display = new Dots(art);
    }

    public void Place(View view)
    {
        Size = .80f * view.Size; X = 0;
        // The plate sits a little above the edge of the picture; on tall screens there is more pavement below it.
        float up = (view.Tall ? 1.30f : 1.36f) * Size + (view.Tall ? .12f * view.Size : 0); Y = view.FreeBottom + up;
        if (Hold > 0)
        {
            float k = 1 / Mathf.Max(.05f, view.Close); var edge = new Vector2(view.Eye.x - view.StageEye.x * k, view.Eye.y - (view.StageEye.y - view.FreeBottom) * k);
            X = Mathf.Lerp(X, edge.x, Hold); Y = Mathf.Lerp(Y, edge.y + up * k - Sink * 4.2f * Size * k, Hold); Size = Mathf.Lerp(Size, Size * k, Hold);
        }
    }

    public bool Hit(Vector2 p, float slack = 0)
    {
        float x = (p.x - X) / Size, y = (p.y - Y) / Size; slack /= Size;
        return Mathf.Abs(x) < 1.30f + slack && y > -1.45f - slack && y < 1.9f + slack;
    }

    public Vector2 Dome => new(X, Y + .05f * Size);

    public void Press(int amount, bool stomp, bool lucky)
    {
        press.V = -(stomp ? 5.2f : 2.9f); press.X = Mathf.Min(press.X, stomp ? -.13f : -.085f);
        squash.V += stomp ? 3.4f : 1.25f; lean.V += Feel.Rnd(-1f, 1f) * (stomp ? 60 : 26);
        flash = Mathf.Max(flash, stomp ? 1 : .42f); held = .07f;
    }

    public void Green() { green = 1.25f; ringFlash = 1; squash.V -= 4.2f; big.V += 2.6f; flash = 1; for (int i = 0; i < pop.Length; i++) pop[i] = 1; }

    public void Nope() { lean.V += 80; }

    public bool IsGreen => green > 0;

    public void Step(float dt)
    {
        time += dt; held -= dt; green = Mathf.Max(0, green - dt); flash = Feel.Ease(flash, 0, 11, dt); ringFlash = Feel.Ease(ringFlash, 0, 3.2f, dt); charge = Feel.Ease(charge, Charge, 8, dt);
        press.To(held > 0 ? -.10f : 0, 5.5f, .34f, dt); squash.To(0, 4.6f, .30f, dt); lean.To(0, 3.6f, .24f, dt); big.To(Hover ? 1.018f : 1, 4, .4f, dt);
        int lamps = Lamps, lit = Lit(lamps);
        if (lit > shown) for (int i = Mathf.Max(0, shown); i < lit && i < MaxLamps; i++) pop[i] = 1;
        shown = lit;
        for (int i = 0; i < MaxLamps; i++) pop[i] = Feel.Ease(pop[i], 0, 7, dt);
        Display.Step(dt);
    }

    int Lamps => Mathf.Clamp(Needed, 3, MaxLamps);
    int Lit(int lamps) => Needed <= 0 ? 0 : Filled >= Needed ? lamps : Mathf.CeilToInt(Filled * lamps / (float)Needed - .0001f);

    public void Draw(Ink ink, float night)
    {
        ink.On(Layer);
        float sq = Mathf.Clamp(squash.X * .16f, -.10f, .12f), s = Size * big.X;
        // The post stays put; the box jiggles on top of it.
        ink.Shadow(X, Y - (Stub ? 1.60f : 1.36f) * Size, 1.35f * Size, .10f * Size, .20f);
        var look = Look.Plain(night); look.Fx = Fx.Soft;
        if (Stub) ink.Draw(pole, Pose.At(X, Y - .85f * Size, Size, Size * .30f).Move(pole.At.x, pole.At.y + .85f), Paint.White); else Drawing.Part(ink, pole, Pose.At(X, Y, Size), look);
        var body = Pose.At(X, Y - 1.2f * Size, s * (1 + sq * .7f), s * (1 - sq)).Turn(lean.X).Move(0, 1.2f);
        if (Hue != 0) ink.Draw(box, body.Move(box.At.x, box.At.y), Paint.White, Fx.Soft, 0, Hue); else Drawing.Part(ink, box, body, look);

        int colour = Walk || green > 0 ? 2 : Filled > 0 ? 1 : 0;
        Ring(ink, body, colour, night);
        Display.Night = night; Display.Draw(ink, body, new Vector2(0, 1.25f), flash * .35f);

        var dome = look; dome.Flash = flash * .55f;
        Drawing.Part(ink, walls[colour], body, dome);
        float p = Mathf.Clamp(press.X, -.17f, .06f);
        Drawing.Part(ink, domes[colour], body.Move(0, p).Scale(1 - p * .22f, 1 + p * .5f), dome);
        var at = body.Point(0, .05f); Color32 glow = colour == 2 ? Paint.Green : colour == 1 ? Paint.Amber : Paint.Red;
        ink.Light(at.x, at.y, 2.3f * s, glow, .10f + .20f * night + .40f * flash + (colour == 2 ? .22f + .10f * MathF.Sin(time * 9) : 0));
    }

    void Ring(Ink ink, in Pose body, int colour, float night)
    {
        int n = Lamps, lit = Lit(n); float r = Mathf.Min(.060f, 2.45f / n * .78f);
        Color32 off = Feel.Hex(0x2f3156), on = colour == 2 ? Paint.Green : Level >= 3 ? Feel.Hex(0x6ff0ff) : Level == 2 ? Feel.Hex(0xb6f25a) : Feel.Hex(0xffd24a);
        for (int i = 0; i < n; i++)
        {
            float a = (90 - 360f * (i + .5f) / n) * Mathf.Deg2Rad, x = MathF.Cos(a) * .832f, y = .03f + MathF.Sin(a) * .784f;
            bool yes = colour == 2 ? Steady || Mathf.Repeat(time * 2.2f - i / (float)n, .34f) < .22f || ringFlash > .5f : i < lit;
            float big = 1 + pop[i] * .9f;
            ink.Draw(Atlas.Disc, body.Move(x, y).Scale(r * 1.36f), Paint.Ink, Fx.None);
            ink.Draw(Atlas.Disc, body.Move(x, y).Scale(r * (yes ? big : 1)), yes ? Color32.Lerp(on, Paint.White, pop[i]) : off, yes ? Fx.Lit : Fx.None);
            if (yes)
            {
                ink.Draw(Atlas.Disc, body.Move(x - r * .25f, y + r * .3f).Scale(r * .34f * big), Feel.Fade(Paint.White, .8f), Fx.Lit);
                var p = body.Point(x, y); ink.Light(p.x, p.y, r * 4.6f * Size, on, .26f + .24f * night + pop[i] * .5f);
            }
        }
        // Green Wave: an arc of light outside the lamps that fills as the rhythm builds
        if (charge > .01f)
        {
            const int k = 40; var c = Level >= 3 ? Feel.Hex(0x6ff0ff) : Level == 2 ? Feel.Hex(0xb6f25a) : Feel.Hex(0xffe28a);
            for (int i = 0; i < k * charge; i++)
            {
                float a = (90 - 360f * (i + .5f) / k) * Mathf.Deg2Rad; var q = body.Move(MathF.Cos(a) * .955f, .03f + MathF.Sin(a) * .905f).Turn(a * Mathf.Rad2Deg);
                ink.Draw(Atlas.White, q.Scale(.030f, .115f), c, Fx.Lit);
            }
        }
    }
}
