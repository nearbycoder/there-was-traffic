using System;
using System.Collections.Generic;
using UnityEngine;

namespace Traffic;

/// <summary>Everybody else on the street: pigeons, the sweeper, the mole, the sinkhole, the ice cream truck, Mabel and the road crew.</summary>
public sealed class Life
{
    readonly Town town; readonly Sparks sparks; readonly Words words;
    readonly Art pigeon, mole, crew, hole, truck, sweeper, cartArt, mabel, barrier, cone, sign;
    readonly Art[] blooms;
    float time;

    public float Night;

    public Life(Town town, Sparks sparks, Words words)
    {
        this.town = town; this.sparks = sparks; this.words = words;
        pigeon = Atlas.Get("pigeon"); mole = Atlas.Get("mole"); crew = Atlas.Get("mole_crew"); hole = Atlas.Get("sinkhole"); truck = Atlas.Get("ice_cream_truck"); sweeper = Atlas.Get("street_sweeper"); cartArt = Atlas.Get("flower_cart");
        mabel = Atlas.Get("mabel"); barrier = Atlas.Get("barrier"); cone = Atlas.Get("cone_small"); sign = Atlas.Get("queue_sign");
        blooms = new Art[Content.Flowers.Length]; for (int i = 0; i < blooms.Length; i++) blooms[i] = Atlas.Get(Content.Flowers[i].Id + "_bloom");
    }

    public void Step(Game game, View view, Crosswalk button, float dt)
    {
        time += dt; Pigeons(game, button, dt); Moles(dt); Hole(dt); Truck(game, view, dt); Cart(game, view, dt); Crew(dt);
    }

    // ---- pigeons ------------------------------------------------------------------------------

    sealed class Bird { public float X, Y, Peck, Fly = 1, Look, Turn; public bool Left; public Vector2 From; }
    readonly List<Bird> birds = new();
    public bool Coffee;
    static readonly float[] perch = { .92f, -.92f, .34f, -.34f };

    void Pigeons(Game game, Crosswalk button, float dt)
    {
        int want = game.Now.Pigeons;
        while (birds.Count < want) { birds.Add(new Bird { Fly = 0, From = new Vector2(Feel.Rnd(3f, 6f) * (birds.Count % 2 == 0 ? 1 : -1), Feel.Rnd(5f, 7f)), Left = perch[birds.Count % 4] > 0 }); Sound.Any("coo", 2, .5f); }
        while (birds.Count > want) birds.RemoveAt(birds.Count - 1);
        foreach (var b in birds) { b.Fly = Mathf.Min(1, b.Fly + dt * .75f); b.Peck = Mathf.Max(0, b.Peck - dt * 4.6f); b.Look -= dt; if (b.Look < 0) { b.Look = Feel.Rnd(.6f, 2.4f); b.Turn = Feel.Rnd(-14, 12); if (Feel.Chance(.12f)) b.Left = !b.Left; } }
    }

    public void Peck(Crosswalk button, int which)
    {
        if (birds.Count == 0) return;
        var b = birds[which % birds.Count]; b.Peck = 1;
        if (Feel.Chance(.10f)) sparks.Add(new Sparks.Mote { Art = sparks.Feather, X = button.X + perch[which % 4] * button.Size, Y = button.Y + 2.2f * button.Size, VX = Feel.Rnd(-.6f, .6f), VY = .9f, Gravity = 1.1f, Drag = 1.6f, VTurn = Feel.Rnd(-90, 90), Size = button.Size, Life = 1.7f, Color = Paint.White, Layer = Layer.Air, Sway = .8f });
    }

    public void DrawPigeons(Ink ink, Crosswalk button)
    {
        ink.On(Layer.Front); var look = Look.Plain(Night); look.Fx = Fx.Boil | Fx.Soft;
        for (int i = 0; i < birds.Count; i++)
        {
            var b = birds[i]; float s = button.Size * .86f, home = button.X + perch[i % 4] * button.Size, top = button.Y + 1.74f * button.Size, fly = Feel.Smooth(b.Fly), peck = b.Peck > 0 ? MathF.Sin(b.Peck * 3.1416f) : 0;
            float x = Mathf.Lerp(home + b.From.x * s, home, fly), y = Mathf.Lerp(top + b.From.y * s, top, fly) + (fly < 1 ? MathF.Sin(time * 22) * .06f : peck * .05f * s);
            var p = Pose.At(x, y, (b.Left ? -1 : 1) * s, s * (1 - peck * .06f)).Turn(fly < 1 ? -12 : peck * -9 * (b.Left ? -1 : 1));
            foreach (var part in pigeon.Parts)
            {
                if (part.Name == "cup" && !Coffee) continue;
                var q = p.Move(part.At.x, part.At.y);
                if (part.Name == "head") q = q.Turn(peck > 0 ? -62 * peck : b.Turn + MathF.Sin(time * 2.2f + i) * 3).Move(0, peck > 0 ? -.03f : MathF.Abs(MathF.Sin(time * 3.2f + i * 2)) * .018f);
                else if (part.Name == "wing") q = q.Turn(fly < 1 ? MathF.Sin(time * 34) * 70 : peck * 24);
                else if (part.Name == "tail") q = q.Turn(peck * 14);
                else if (part.Name == "legs" && fly < 1) q = q.Scale(1, .5f);
                ink.Draw(part, q, Paint.White, look.Fx);
            }
        }
    }

    // ---- the mole that opens vehicles from below ----------------------------------------------

    struct Pop { public float X, Y, T; public int Lane; }
    readonly List<Pop> pops = new();
    public void PopUp(float x, float y, int lane) { pops.Add(new Pop { X = x, Y = y, Lane = lane }); Sound.Play("mole", .7f); }
    void Moles(float dt) { for (int i = pops.Count - 1; i >= 0; i--) { var p = pops[i]; p.T += dt; pops[i] = p; if (p.T > 1.15f) pops.RemoveAt(i); } }

    public void DrawMoles(Ink ink, int lane)
    {
        foreach (var p in pops)
        {
            if (p.Lane != lane) continue;
            float open = Mathf.Min(Feel.Out(p.T / .12f), Feel.Out((1.15f - p.T) / .15f)), up = Mathf.Min(Feel.BackOut((p.T - .04f) / .22f), Feel.Smooth((1.0f - p.T) / .2f)); if (up < 0) up = 0;
            var at = Pose.At(p.X, p.Y, open); ink.On(Layer.Traffic);
            Show(ink, mole["cover"], at); Show(ink, mole["hole"], at);
            var m = mole["mole"]; if (m != null && up > .02f) ink.Draw(m, at.Move(m.At.x, m.At.y - (1 - up) * .35f).Scale(1, up).Turn(MathF.Sin(p.T * 24) * 7 * (p.T < .6f ? 1 : 0)), Paint.White, Fx.Boil | Fx.Soft);
            Show(ink, mole["rim"], at);
        }
    }

    static void Show(Ink ink, Part p, in Pose at) { if (p != null) ink.Draw(p, at.Move(p.At.x, p.At.y), Paint.White); }

    // ---- the sinkhole --------------------------------------------------------------------------

    int holeLane = -1; float holeOpen, holeGoal, spin;
    public float HoleX { get; private set; } = -3.2f;
    public bool HoleIsOpen => holeGoal > 0;
    public int HoleLane => holeLane;
    public void OpenHole(int lane, View view) { holeLane = lane; holeGoal = 1; HoleX = -Mathf.Min(3.4f, -view.FreeLeft * .55f); }
    public void CloseHole() => holeGoal = 0;
    void Hole(float dt) { holeOpen = Mathf.MoveTowards(holeOpen, holeGoal, dt * 2.4f); spin += dt; if (holeOpen <= 0 && holeGoal <= 0) holeLane = -1; }

    public void DrawHole(Ink ink, int lane)
    {
        if (lane != holeLane || holeOpen <= 0) return;
        ink.On(Layer.Traffic); float k = Feel.BackOut(holeOpen) * (1 + .025f * MathF.Sin(time * 7)), y = town.Y(lane) + .34f;
        foreach (var p in hole.Parts) ink.Draw(p, Pose.At(HoleX, y, 1.18f * k).Move(p.At.x, p.At.y), Paint.White);
        if (holeGoal > 0 && Feel.Chance(.12f)) sparks.Add(new Sparks.Mote { Art = sparks.Crumb, X = HoleX + Feel.Rnd(-1.6f, 1.6f), Y = y + Feel.Rnd(.2f, .7f), VX = 0, VY = -.5f, Size = .8f, Grow = -1.2f, Life = .5f, Color = Paint.White, Layer = Layer.Loot });
    }

    // ---- ice cream -----------------------------------------------------------------------------

    float truckX, truckOut = -1, truckHop; bool truckHere; Spring truckTilt; float noteIn;
    public bool TruckHere => truckHere;
    public Vector2 TruckMiddle => new(truckX, truckHop + .9f);

    void Truck(Game game, View view, float dt)
    {
        bool here = game.Truck != null;
        if (here && !truckHere) { truckHere = true; truckX = view.Left - 2; truckOut = -1; truckHop = 0; }
        if (!truckHere) return;
        truckTilt.To(0, 2.4f, .2f, dt);
        if (here)
        {
            // Crosses the visible street in the time it has left.
            float goal = view.Right + 1.6f, v = (goal - truckX) / Mathf.Max(.4f, (float)game.Truck.TimeLeft); truckX += v * dt;
            noteIn -= dt; if (noteIn < 0) { noteIn = .42f; sparks.Add(new Sparks.Mote { Art = sparks.Notes[Feel.Rnd(2)], X = truckX + .5f, Y = 1.7f, VX = Feel.Rnd(-.5f, .1f), VY = .9f, Size = .75f, Life = 1.3f, Color = Paint.White, Fx = Fx.Lit, Layer = Layer.Air, Sway = .7f }); }
        }
        else { truckOut = Mathf.Max(0, truckOut) + dt; truckX += (3 + truckOut * 16) * dt; if (truckX > view.Right + 3) truckHere = false; }
    }

    /// <summary>It is driving past, and has not been caught yet.</summary>
    public bool TruckPasses => truckHere && truckOut < 0;
    public bool HitTruck(Vector2 p, float slack) => truckHere && truckOut < 0 && Mathf.Abs(p.x - truckX) < 1.35f + slack && p.y > -.3f - slack && p.y < 2.1f + slack;
    public void Served(Flavour f) { truckTilt.V = 200; truckOut = 0; sparks.Confetti(truckX, 1.4f, 26, 5.5f); sparks.Wave(truckX, .9f, 1.6f, Paint.Pink); }

    public void DrawTruck(Ink ink)
    {
        if (!truckHere) return;
        ink.On(Layer.Traffic); var look = Look.Plain(Night); look.Wheel = -truckX / .24f * Mathf.Rad2Deg; look.Bob = MathF.Sin(time * 6.2f) * 1.6f; look.Fx = Fx.Boil | Fx.Soft;
        ink.Shadow(truckX, -.06f, 1.25f, .10f); var body = Pose.At(truckX, -.06f + MathF.Abs(MathF.Sin(time * 9)) * .03f, 1 + truckTilt.X * .002f).Turn(truckTilt.X * .12f + MathF.Sin(time * 4.6f) * 1.2f);
        for (int i = 0; i < truck.Parts.Length; i++) { if (i == 1) { var d = Atlas.Get("penguin"); var a = truck.At("driver"); var f = d[truckOut >= 0 ? "wow" : "idle"]; if (f != null && truck.Has("driver")) ink.Draw(f, body.Move(a.X, a.Y).Scale(a.Scale), Paint.White, Fx.Boil | Fx.Soft); } Drawing.Part(ink, truck.Parts[i], body, look); }
        Drawing.Lights(ink, truck, body, Night);
    }

    // ---- the sweeper ---------------------------------------------------------------------------

    float sweepX = -9, sweepY, sweepDir = 1, sweepLane; bool sweepOut; Drop prey; float brush;

    /// <summary>Drives to the nearest cargo. Returns what it has just picked up.</summary>
    public Drop Sweep(Game game, View view, Loot loot, float dt)
    {
        if (!game.Now.Sweeper) { sweepOut = false; return null; }
        // Fast enough for the number of pieces a second it is meant to manage, whatever the distances are.
        float speed = 2.2f + (float)game.Now.SweeperSpeed * Mathf.Max(1.1f, Mathf.Min(3.2f, view.Right * 3.2f / Mathf.Max(4, loot.Drops.Count)));
        if (!sweepOut) { sweepOut = true; sweepX = view.Left - 1.5f; sweepY = town.Y(0) + .2f; Sound.Play("sweep", .6f); }
        if (prey != null && (prey.C == null || prey.C.Taken)) prey = null;
        if (prey == null)
        {
            float best = 1e9f; foreach (var d in loot.Drops) { if (!d.Landed) continue; float q = Mathf.Abs(d.X - sweepX) + Mathf.Abs(d.Ground - sweepY) * 1.7f; if (q < best) { best = q; prey = d; } }
        }
        brush += dt * (prey != null ? 900 : 160);
        if (prey == null) { sweepX += MathF.Sin(time * .4f) * .12f * dt; return null; }
        float dx = prey.X - sweepX, dy = prey.Ground - sweepY; if (Mathf.Abs(dx) > .4f) sweepDir = Mathf.Sign(dx);
        var to = new Vector2(dx - sweepDir * .75f, dy); float dist = to.magnitude; if (dist > .001f) { var m = to / dist * Mathf.Min(dist, speed * dt); sweepX += m.x; sweepY += m.y; }
        if (Feel.Chance(dt * 7)) sparks.Skid(sweepX + sweepDir * .8f, sweepY, 1, .5f, -sweepDir);
        if (dist > .16f) return null;
        var got = prey; prey = null; return got;
    }

    public void DrawSweeper(Ink ink, int lane)
    {
        if (!sweepOut) return;
        int mine = 0; for (int i = 5; i > 0; i--) if (sweepY >= town.Y(i) - .05f && town.Open[i] > .5f) { mine = i; break; } if (mine != lane) return;
        ink.On(Layer.Traffic); var look = Look.Plain(Night); look.Wheel = -brush; look.Fx = Fx.Boil | Fx.Soft; float s = .78f;
        ink.Shadow(sweepX, sweepY, .8f * s, .08f); var body = Pose.At(sweepX, sweepY + MathF.Abs(MathF.Sin(time * 17)) * .014f, sweepDir * s, s).Turn(MathF.Sin(time * 8) * .8f);
        for (int i = 0; i < sweeper.Parts.Length; i++)
        {
            if (i == 1 && sweeper.Has("driver")) { var a = sweeper.At("driver"); var f = Atlas.Get("raccoon")["idle"]; if (f != null) ink.Draw(f, body.Move(a.X, a.Y).Scale(a.Scale), Paint.White, Fx.Boil | Fx.Soft); }
            Drawing.Part(ink, sweeper.Parts[i], body, look);
        }
        float blink = Mathf.Repeat(time, .8f) < .4f ? 1 : .2f; var q = body.Point(-.1f, 1.15f); ink.Light(q.x, q.y, .7f, Paint.Orange, blink * (.25f + .4f * Night)); Drawing.Lights(ink, sweeper, body, Night);
    }

    // ---- Mabel's flower cart -------------------------------------------------------------------

    float cartIn, glad, cartX, cartY, cartS = 1; bool cartCan;
    public Vector2 CartMiddle => new(cartX, cartY + 1.1f * cartS);
    public float CartTop => cartY + 2.5f * cartS;
    public void Gladden() => glad = 2.2f;

    void Cart(Game game, View view, float dt)
    {
        bool on = game.Cart != null; cartIn = Mathf.MoveTowards(cartIn, on ? 1 : 0, dt * .8f); glad -= dt; cartCan = on && game.Cart.CanVisit; cartS = view.Size * .80f;
        // Where there is no room beside the button, she sets up across the street.
        if (view.Across) { cartS = .92f; cartX = Mathf.Max(-2.75f, view.FreeLeft + 1.42f * cartS) + (1 - Feel.Out(cartIn)) * -6; cartY = town.TopY + .16f; }
        else { cartX = Mathf.Min(3.45f * view.Size, view.FreeRight - 1.1f * view.Size) + (1 - Feel.Out(cartIn)) * 9; cartY = view.FreeBottom + .50f * view.Size; }
    }

    public bool HitCart(Vector2 p) => cartIn > .9f && Mathf.Abs(p.x - cartX) < 1.35f * cartS && p.y > cartY - .2f * cartS && p.y < cartY + 2.5f * cartS;

    public void DrawCart(Ink ink, bool tall)
    {
        if (cartIn <= 0) return;
        ink.On(tall ? Layer.Back : Layer.Front); float hop = cartCan ? MathF.Max(0, MathF.Sin(time * 2.6f)) * .03f : 0; var body = Pose.At(cartX, cartY, cartS * (1 - hop * .4f), cartS * (1 + hop)); var look = Look.Plain(Night); look.Fx = Fx.Boil | Fx.Soft; look.Bob = MathF.Sin(time * 1.6f) * .4f;
        ink.Shadow(cartX, cartY, 1.35f * cartS, .12f * cartS);
        Drawing.Part(ink, cartArt["back"], body, look);
        var a = cartArt.At("mabel", -.3f, .8f); var m = mabel[glad > 0 ? "happy" : "idle"]; if (m != null) ink.Draw(m, body.Move(a.X, a.Y + MathF.Sin(time * 1.5f) * .012f).Scale(a.Scale).Turn(glad > 0 ? MathF.Sin(time * 11) * 5 : MathF.Sin(time * .8f) * 1.5f), Paint.White, Fx.Boil | Fx.Soft);
        for (int i = 0; i < 3; i++) { var s = cartArt.At("slot" + (i + 1), -.7f + i * .7f, .9f); var b = blooms[(i * 4 + 1) % blooms.Length]; if (b.Parts.Length > 0 && cartArt.Has("slot1")) ink.Draw(b.Parts[0], body.Move(s.X, s.Y + .42f).Scale(.62f).Turn(MathF.Sin(time * 1.2f + i) * 3 + (i - 1) * -7), Paint.White, Fx.Boil | Fx.Soft); }
        foreach (var part in cartArt.Parts) if (part.Name != "back") Drawing.Part(ink, part, body, look);
        Drawing.Lights(ink, cartArt, body, Night);
        if (cartCan && sparks.Heart != null && Feel.Chance(.012f)) sparks.Add(new Sparks.Mote { Art = sparks.Heart, X = cartX + Feel.Rnd(-.8f, .8f), Y = cartY + 2 * cartS, VY = .7f, Size = .5f * cartS, Life = 1.2f, Color = Paint.White, Fx = Fx.Lit, Layer = Layer.Air, Sway = .5f });
    }

    // ---- the crew that builds a lane -----------------------------------------------------------

    int siteLane = -1; float site;
    const float SiteTime = 2.9f;
    public bool Building => siteLane >= 0;
    public void Build(int lane) { siteLane = lane; site = 0; }
    void Crew(float dt) { if (siteLane < 0) return; site += dt; if (site > SiteTime) siteLane = -1; }

    public void DrawCrew(Ink ink, View view)
    {
        if (siteLane < 0) return;
        ink.On(Layer.Loot); float y = town.Y(siteLane) + .30f, t = site, gone = Mathf.Clamp01((SiteTime - t) / .35f), half = Mathf.Min(4.2f, view.FreeRight * .8f);
        void Man(string pose, float x, float delay, bool flip, float shake)
        {
            var p = crew[pose]; if (p == null) return; float k = Feel.BackOut((t - delay) / .3f) * Feel.Smooth(gone); if (k <= .01f) return;
            ink.Shadow(x, y, .5f * k, .07f); ink.Draw(p, Pose.At(x + (shake > 0 ? MathF.Sin(t * 90) * .018f : 0), y + MathF.Abs(MathF.Sin(t * 70)) * shake, flip ? -k : k, k), Paint.White, Fx.Boil | Fx.Soft);
        }
        Man("drill", -half * .42f, .15f, false, .035f); Man("sign", half * .36f, .30f, false, 0); Man("tea", half * .78f, .45f, true, 0);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * half * .62f, k = Feel.BackOut((t - .05f * i) / .25f) * gone; if (k <= .01f) continue; var art = i % 3 == 0 ? barrier : cone;
            foreach (var p in art.Parts) ink.Draw(p, Pose.At(x, y - .22f, k).Move(p.At.x, p.At.y), Paint.White);
        }
        if (t < SiteTime - .5f && Feel.Chance(.5f)) { sparks.Skid(-half * .42f + .3f, y - .02f, 1, .9f); if (Feel.Chance(.35f)) sparks.Spray(sparks.Crumb, -half * .42f + .3f, y, 1, 3, Paint.White, 1, 9, 90, 90, .5f, Fx.None); }
    }

    // ---- small yellow signs at the edge of the picture: how many more are waiting ---------------

    public void DrawSign(Ink ink, float x, float y, int count, bool right)
    {
        if (count <= 0) return;
        ink.On(Layer.Loot); float s = .74f + .03f * MathF.Sin(time * 3 + y); var at = sign.At("text", 0, .8f); var p = Pose.At(x, y, s);
        foreach (var part in sign.Parts) ink.Draw(part, p.Move(part.At.x, part.At.y), Paint.White);
        var c = p.Point(at.X, at.Y); ink.Write("+" + count, c.x, c.y - .10f, .34f, Paint.White, .5f, 0);
    }

    public void Clear() { pops.Clear(); holeGoal = 0; holeOpen = 0; holeLane = -1; truckHere = false; siteLane = -1; prey = null; }
}
