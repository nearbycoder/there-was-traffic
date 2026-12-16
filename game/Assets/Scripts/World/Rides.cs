using System;
using System.Collections.Generic;
using UnityEngine;

namespace Traffic;

/// <summary>How one vehicle looks and moves.</summary>
public sealed class Ride
{
    public enum Doing { Queueing, Startled, Leaving, Sinking, Gone }

    public Vehicle V; public Art Art, Driver;
    public int Lane, Id; public float Dir;             // +1 drives to the right
    public float S, Speed, Goal, Wait;                 // distance from the crossing while queueing
    public float X, Y, VX, VY, Hop, Along;             // free movement once it leaves
    public Spring Tilt = new(0), Squash = new(0), Lid = new(0);
    public float Wheel, Flash, Hue, Age, Since, Puff;
    public bool Wow, Painted, Parked, Hover, Splashed, Floats, Hovers;
    public Doing Now;
    public int Place;                                  // position in its queue

    public float Nose => Art.MaxX;
    public float Tail => -Art.MinX;
    public Vector2 Middle => new(X, Y + Hop + Art.Height * .45f);
}

/// <summary>Every vehicle on the street: queues that close up, startled drivers, getaways.</summary>
public sealed class Rides
{
    public const float NearRow = .10f, FarRow = .42f, Edge = 1.08f, Gap = .20f;

    readonly Town town; readonly Sparks sparks;
    readonly List<Ride>[] leaving = new List<Ride>[6];
    readonly Stack<Ride> spare = new();
    readonly Art[,] arts = new Art[6, 3]; readonly Art[] drivers; readonly Part splat;
    readonly Art puddle;
    float time;

    /// <summary>Raised when a vehicle drives through the paint.</summary>
    public Action<Ride> Splashed;
    public float PuddleSize;                           // 0 = no puddle
    public float PuddleLeft = 5, PuddleRight = 5;       // distance from the crossing on either side
    public bool Watching;                              // all drivers stare at Otto (the ending)
    public bool Quiet;                                 // engines off
    readonly List<Ride>[] extras = new List<Ride>[6];  // a jam that is only there to be seen
    public float Night;

    public Rides(Town town, Sparks sparks)
    {
        this.town = town; this.sparks = sparks;
        for (int i = 0; i < 6; i++) { leaving[i] = new List<Ride>(); extras[i] = new List<Ride>(); for (int k = 0; k < 3; k++) arts[i, k] = Atlas.Get(Content.Vehicles[i][k].Id, "taxi"); }
        drivers = new Art[Content.Drivers.Length]; for (int i = 0; i < drivers.Length; i++) drivers[i] = Atlas.Get(Content.Drivers[i].Id, "frog");
        splat = Atlas.Get("fx_splat").Parts is { Length: > 0 } p ? p[0] : null; puddle = Atlas.Get("paint_puddle");
    }

    public static float Row(float dir) => dir > 0 ? NearRow : FarRow;

    Ride Make(Vehicle v)
    {
        var r = spare.Count > 0 ? spare.Pop() : new Ride(); var art = arts[(int)v.Lane, v.Kind]; float dir = v.Side == Side.Left ? 1 : -1;
        r.V = v; r.Art = art; r.Driver = drivers[v.Driver % drivers.Length]; r.Lane = (int)v.Lane; r.Dir = dir; r.Id = v.Id; r.Now = Ride.Doing.Queueing; r.Age = r.Since = r.Flash = r.Hop = r.VX = r.VY = r.Along = r.Speed = r.Wait = 0;
        r.Wow = r.Painted = r.Parked = r.Hover = r.Splashed = false; r.Tilt = r.Squash = r.Lid = new Spring(0); r.Wheel = Feel.Rnd(0, 360); r.Puff = Feel.Rnd(0, 2);
        r.Hue = Livery(art.Name);
        r.Floats = v.Lane == Lane.Water; r.Hovers = art.Name is "blimp" or "rocket" or "ufo";
        v.View = r; return r;
    }

    /// <summary>How far the paint of a new vehicle is turned around the colour wheel. Only turns that suit its own colours.</summary>
    static float Livery(string name) => name switch
    {
        "taxi" or "swan_boat" or "steam_engine" => 0, "scooter" => Feel.Any(0f, 0f, .12f, .42f, .55f), "tugboat" => Feel.Any(0f, 0f, .10f, .45f, .58f),
        "ufo" or "rocket" or "blimp" => Feel.Any(0f, 0f, .40f, .55f), _ => Feel.Any(0f, 0f, .07f, .33f, .50f, .62f),
    };

    void Free(Ride r) { if (r.V != null && r.V.View == r) r.V.View = null; r.V = null; r.Now = Ride.Doing.Gone; spare.Push(r); }

    /// <summary>A vehicle has joined a queue. It drives in from beyond the edge of the picture.</summary>
    public Ride Arrive(Game game, Vehicle v, Cause cause, View view)
    {
        var r = Make(v); var q = game.Queue(v.Lane, v.Side); float out0 = (r.Dir > 0 ? -view.Left : view.Right) + r.Nose + .4f, last = 0;
        foreach (var o in q) if (o != v && o.View is Ride b && b.Now == Ride.Doing.Queueing) last = Mathf.Max(last, b.S + b.Tail + Gap + r.Nose);
        r.S = Mathf.Max(out0, last + .6f) + Feel.Rnd(0, .9f); r.Speed = cause == Cause.Tailgater ? 15 : 11;
        r.X = -r.Dir * r.S; r.Y = town.Y(r.Lane) + Row(r.Dir);
        // Vehicles that come from a lucky hole or a puddle show it from the start.
        r.Painted = v.Painted && PuddleSize <= 0;
        if (cause == Cause.Idling) { r.S = last > 0 ? last : Edge + r.Nose; r.Speed = 0; r.Parked = true; }
        return r;
    }

    /// <summary>A vehicle that just stands there, unknown to the rules.</summary>
    public Ride Extra(int lane, float dir, int seed)
    {
        var r = Make(new Vehicle { Id = 5000 + seed, Lane = (Lane)lane, Kind = seed * 7 % 11 % 3, Driver = seed * 5 + lane, Side = dir > 0 ? Side.Left : Side.Right }); r.V = null; r.Parked = true; return r;
    }

    /// <summary>Makes every queue reach further than the picture, for the last look at the whole street.</summary>
    public void Extend(Game game, float half)
    {
        int n = 0;
        for (int l = 0; l < 6; l++)
        {
            if (town.Open[l] < .5f) continue;
            for (int s = 0; s < 2; s++)
            {
                float at = Edge; foreach (var v in game.Queue((Lane)l, (Side)s)) if (v.View is Ride o) at = Mathf.Max(at, o.S + o.Tail + Gap);
                for (; at < half; n++) { var r = Extra(l, s == 0 ? 1 : -1, n + l * 31); r.S = at + r.Nose; at = r.S + r.Tail + Gap; r.X = -r.Dir * r.S; r.Y = town.Y(l) + Row(r.Dir); extras[l].Add(r); }
            }
        }
    }

    public void ClearExtras() { foreach (var list in extras) { foreach (var r in list) Free(r); list.Clear(); } }
    public void DrawExtra(Ink ink, Ride r, View view) => DrawRide(ink, r, view, default);

    /// <summary>Everybody who is waiting, for the moments when the whole street does something together.</summary>
    public IEnumerable<Ride> Waiting(Game game, int lane) { for (int s = 0; s < 2; s++) foreach (var v in game.Queue((Lane)lane, (Side)s)) if (v.View is Ride r) yield return r; }

    /// <summary>The vehicle has been opened: freeze, flash, then a getaway over the others' heads.</summary>
    public void Open(Vehicle v, int place)
    {
        if (v.View is not Ride r) return;
        r.Now = Ride.Doing.Startled; r.Since = 0; r.Flash = 1; r.Wow = true; r.Lid.V = r.Art.Name == "swan_boat" ? 18 : 46;   // a wing must not dip into the water
        r.Squash.V += 5; r.Tilt.V += Feel.Rnd(-60, 60); r.Place = place;
        leaving[r.Lane].Add(r);
    }

    public void Sink(Vehicle v, float holeX)
    {
        if (v.View is not Ride r) return;
        r.Now = Ride.Doing.Sinking; r.Since = 0; r.Wow = true; r.VX = holeX; r.Tilt.V = 240 * r.Dir; leaving[r.Lane].Add(r);
    }

    public void Clear(Game game)
    {
        for (int l = 0; l < 6; l++)
        {
            foreach (var r in leaving[l]) Free(r); leaving[l].Clear();
            for (int s = 0; s < 2; s++) foreach (var v in game.Queue((Lane)l, (Side)s)) if (v.View is Ride r) Free(r);
        }
    }

    public void Step(Game game, View view, float dt)
    {
        time += dt;
        for (int l = 0; l < 6; l++)
        {
            for (int s = 0; s < 2; s++) Queue(game.Queue((Lane)l, (Side)s), l, dt, view);
            for (int i = leaving[l].Count - 1; i >= 0; i--) { var r = leaving[l][i]; if (Leave(r, view, dt)) { leaving[l].RemoveAt(i); Free(r); } }
        }
    }

    void Queue(IReadOnlyList<Vehicle> q, int lane, float dt, View view)
    {
        float edge = Edge; Ride ahead = null; float laneY = town.Y(lane);
        for (int i = 0; i < q.Count; i++)
        {
            if (q[i].View is not Ride r) continue;
            float goal = edge + r.Nose; edge = goal + r.Tail + Gap; r.Place = i; r.Age += dt;
            if (goal < r.Goal - .05f && r.Parked && r.Wait <= 0) r.Wait = .05f + Mathf.Min(i, 6) * .045f + Feel.Rnd(0, .05f);   // each driver reacts a little later than the one in front
            r.Goal = goal;
            if (r.Wait > 0) { r.Wait -= dt; goal = r.S; }
            // Braking curve: as fast as still allows a stop at the goal.
            float left = r.S - goal, want = left > 0 ? Mathf.Min(12.5f, MathF.Sqrt(2 * 24 * left)) : left * 6; float before = r.Speed;
            r.Speed = Mathf.MoveTowards(r.Speed, want, (want > r.Speed ? 30 : 60) * dt);
            float step = r.Speed * dt; if (left > 0 && step > left) { step = left; }
            r.S -= step;
            if (ahead != null) { float min = ahead.S + ahead.Tail + Gap * .5f + r.Nose; if (r.S < min) { r.S = min; r.Speed = Mathf.Min(r.Speed, Mathf.Max(0, ahead.Speed)); } }
            float acc = (r.Speed - before) / Mathf.Max(dt, .001f);
            // Nose dives when braking, lifts when pulling away.
            r.Tilt.To(Mathf.Clamp(acc * .13f, -4.5f, 3.2f), 3.4f, .28f, dt); r.Squash.To(0, 4, .28f, dt); r.Flash = Feel.Ease(r.Flash, 0, 12, dt); r.Lid.To(0, 4, .3f, dt);
            r.Wheel -= step / .24f * Mathf.Rad2Deg * .62f;
            if (!r.Parked && left < .03f && r.Speed < 1.2f) { r.Parked = true; r.Squash.V += 1.5f; r.Tilt.V -= 46; if (Mathf.Abs(r.X) < view.Right + 1) { sparks.Skid(-r.Dir * (r.S - r.Nose * .6f), laneY + Row(r.Dir), 2, .8f, r.Dir); } }
            else if (left > .5f && r.Wait <= 0) r.Parked = false;
            r.X = -r.Dir * r.S; r.Y = laneY + Row(r.Dir) * town.Open[lane]; r.Hop = 0;
            if (!r.Splashed && r.V.Painted && PuddleSize > 0 && r.S <= (r.Dir > 0 ? PuddleLeft : PuddleRight)) { r.Splashed = r.Painted = true; r.Squash.V += 3; Splashed?.Invoke(r); }
            else if (r.V.Painted && PuddleSize <= 0) r.Painted = true;
            Smoke(r, view, dt); ahead = r;
        }
    }

    void Smoke(Ride r, View view, float dt)
    {
        r.Puff -= dt * (r.Speed > 1 ? 4 : 1); if (Quiet || r.Puff > 0 || !r.Art.Has("smoke") || r.X < view.Left || r.X > view.Right || sparks.Room < 400) return;
        r.Puff = Feel.Rnd(.7f, 2.4f); if (r.Lane is 0 or 3 && r.Art.Name != "tugboat") return;
        var a = r.Art.At("smoke"); float x = r.X + r.Dir * a.X, y = r.Y + a.Y; bool up = r.Art.Name is "steam_engine" or "tugboat";
        sparks.Add(new Sparks.Mote { Art = sparks.Puffs[Feel.Rnd(3)], X = x, Y = y, VX = (up ? -.15f : -.7f) * r.Dir, VY = up ? 1.0f : .25f, Drag = 1.2f, VTurn = Feel.Rnd(-60, 60), Size = up ? .34f : .18f, Grow = up ? .34f : .30f, Life = up ? 1.1f : .6f, Color = Feel.Hex(0xffffff, 200), Layer = Layer.Loot });
    }

    /// <summary>Returns true once the vehicle has left the picture.</summary>
    bool Leave(Ride r, View view, float dt)
    {
        r.Since += dt; r.Flash = Feel.Ease(r.Flash, 0, 9, dt); r.Lid.To(1, 3.2f, .24f, dt); r.Squash.To(0, 4, .26f, dt);
        float ground = town.Y(r.Lane) + Row(r.Dir) * town.Open[r.Lane];
        if (r.Now == Ride.Doing.Sinking)
        {
            float t = Mathf.Clamp01(r.Since / .55f); r.X = Mathf.Lerp(r.X, r.VX, 1 - MathF.Exp(-9 * dt)); r.Hop = MathF.Sin(t * 3.1416f) * .5f; r.Along = t; r.Tilt.X += 620 * dt * r.Dir;
            return t >= 1;
        }
        if (r.Now == Ride.Doing.Startled)
        {
            r.Tilt.To(0, 5, .2f, dt);
            if (r.Since < .10f) return false;
            // The ones further back have to jump higher to clear the queue.
            r.Now = Ride.Doing.Leaving; r.VX = 5.5f + Feel.Rnd(0, 1.5f); r.VY = 2.1f + Mathf.Min(r.Place, 7) * .34f + Feel.Rnd(0, .7f); if (r.Lane == 5) r.VY += .8f;
        }
        r.VX += 21 * dt; r.VY -= (r.Lane == 5 ? 5.5f : 10.5f) * dt; r.Hop += r.VY * dt; r.X += r.Dir * r.VX * dt; r.Y = ground;
        if (r.Hop < 0) { r.Hop = 0; if (r.VY < -2) { r.Squash.V += 3.2f; sparks.Skid(r.X - r.Dir * .6f, r.Y, 3, .9f); if (r.Floats) sparks.Splash(r.X, r.Y, 4, .8f); } r.VY = r.VY < -2.4f ? -r.VY * .32f : 0; }
        r.Tilt.To(r.Hop > .02f ? Mathf.Clamp(r.VY * 4.2f, -15, 17) : 3, 2.6f, .42f, dt); r.Wheel -= r.VX * dt / .24f * Mathf.Rad2Deg;
        if (r.Since < .6f && Feel.Chance(dt * 26)) sparks.Puff(r.X - r.Dir * r.Tail * .9f, r.Y + .12f + r.Hop, 1, .42f, .5f, Layer.Loot);
        return r.Dir > 0 ? r.X - r.Tail > view.Right + .5f : r.X + r.Tail < view.Left - .5f;
    }

    /// <summary>The front-most vehicle under a point, with some slack for fingers.</summary>
    public Vehicle At(Game game, Vector2 p, float slack, View view)
    {
        Vehicle best = null; float score = 1e9f;
        for (int l = 0; l < 6; l++)
        {
            float y = town.Y(l); if (town.Open[l] < .5f || p.y < y - slack || p.y > y + 2.4f + slack) continue;
            for (int s = 0; s < 2; s++)
                foreach (var v in game.Queue((Lane)l, (Side)s))
                {
                    if (v.View is not Ride r || r.X + r.Nose < view.Left || r.X - r.Nose > view.Right) continue;
                    float mx = r.X + r.Dir * (r.Art.MaxX + r.Art.MinX) / 2, hx = r.Art.Length / 2 + slack, hy = r.Art.Height / 2, dx = Mathf.Abs(p.x - mx) / hx, dy = Mathf.Abs(p.y - (r.Y + hy)) / (hy + slack);
                    if (dx > 1 || dy > 1) continue;
                    float d = dx * dx + dy * dy * 1.4f + (s == 1 ? .04f : 0); if (d < score) { score = d; best = v; }
                }
        }
        return best;
    }

    /// <summary>The vehicle nearest to a point, of those that can be seen well. The one that has been the nearest until now stays it a little longer.</summary>
    public Ride Nearest(Game game, Vector2 p, View view, Ride now)
    {
        Ride best = null; float least = float.MaxValue;
        for (int q = 0; q < 12; q++)
        {
            if (town.Open[q / 2] < .5f) continue; var queue = game.Queue((Lane)(q / 2), (Side)(q % 2));
            for (int i = 0; i < queue.Count; i++)
            {
                if (queue[i].View is not Ride r) continue;
                float x = r.X + r.Dir * (r.Art.MaxX + r.Art.MinX) / 2; if (r.Now != Ride.Doing.Queueing || x < view.FreeLeft + .3f || x > view.FreeRight - .3f) continue;
                float dx = Mathf.Abs(p.x - x), dy = Mathf.Abs(p.y - r.Y - r.Art.Height * .5f), ox = Mathf.Max(0, dx - r.Art.Length * .3f), oy = Mathf.Max(0, dy - r.Art.Height * .25f);
                float d = ox * ox + oy * oy * 1.3f + (dx * dx + dy * dy) * .06f; if (r == now) d = d * .62f - .04f; if (d < least) { least = d; best = r; }
            }
        }
        return best;
    }

    public static Vector2 CargoPoint(Ride r) { var a = r.Art.At("cargo", -.4f, .9f); return new Vector2(r.X + r.Dir * a.X, r.Y + r.Hop + a.Y); }

    // ---- drawing -----------------------------------------------------------------------------

    public void Draw(Ink ink, Game game, View view, int lane, Vector2 watch)
    {
        ink.On(Layer.Traffic);
        if (PuddleSize > 0 && town.Open[lane] > .9f) for (int d = -1; d <= 1; d += 2)
        {
            float y = town.Y(lane) + (d < 0 ? NearRow : FarRow) - .06f; var p = Pose.At(d < 0 ? -PuddleLeft : PuddleRight, y, PuddleSize);
            foreach (var part in puddle.Parts) if (part.Name != "sign" || lane == 0) ink.Draw(part, p.Move(part.At.x, part.At.y), Paint.White);
        }
        for (int s = 1; s >= 0; s--)
        {
            var q = game.Queue((Lane)lane, (Side)s);
            foreach (var r in extras[lane]) if ((r.Dir > 0) == (s == 0)) DrawRide(ink, r, view, watch);
            for (int i = q.Count - 1; i >= 0; i--) if (q[i].View is Ride r) DrawRide(ink, r, view, watch);
            foreach (var r in leaving[lane]) if ((r.Dir > 0) == (s == 0)) DrawRide(ink, r, view, watch);
        }
    }

    void DrawRide(Ink ink, Ride r, View view, Vector2 watch)
    {
        var art = r.Art; if (r.X + art.Length < view.Left || r.X - art.Length > view.Right) return;
        bool moving = r.Speed > .4f || r.Now == Ride.Doing.Leaving; float phase = r.Id * 1.7f, y = r.Y + r.Hop, turn = r.Tilt.X;
        // Every engine has its own idle: shudder, bob on the water, hover.
        if (r.Floats) { y += MathF.Sin(time * 1.9f + phase) * .030f; turn += MathF.Sin(time * 1.5f + phase) * 1.3f; }
        else if (r.Hovers) { y += MathF.Sin(time * 2.2f + phase) * .045f; turn += MathF.Sin(time * 1.3f + phase) * 1.1f; }
        else if (r.Lane != 0 && !Quiet) y += MathF.Abs(MathF.Sin(time * (moving ? 26 : 15) + phase)) * (moving ? .016f : .010f);
        else if (moving) turn += MathF.Sin(time * 11 + phase) * 1.4f;

        float sq = Mathf.Clamp(r.Squash.X * .13f, -.13f, .16f), big = r.Hover && r.Now == Ride.Doing.Queueing ? 1.05f : 1, gone = 1;
        if (r.Now == Ride.Doing.Startled) big *= 1 + .16f * MathF.Sin(Mathf.Clamp01(r.Since / .14f) * 3.1416f);
        if (r.Now == Ride.Doing.Sinking) gone = 1 - Feel.In(r.Along);
        if (!r.Floats) ink.Shadow(r.X + r.Dir * (art.MaxX + art.MinX) / 2, r.Y + .01f, art.Length * .50f * (1 - Mathf.Min(.5f, r.Hop * .3f)) * gone, .10f, .25f * gone);
        var body = Pose.At(r.X, y, r.Dir * big * (1 + sq * .7f) * gone, big * (1 - sq) * gone).Turn(r.Dir * turn);
        var look = new Look { Tint = Paint.White, Fx = Fx.Boil | Fx.Soft, Flash = Mathf.Max(r.Flash, r.Hover && r.Now == Ride.Doing.Queueing ? .10f + .05f * MathF.Sin(time * 14) : 0), Hue = r.Hue, Wheel = r.Wheel, Prop = Quiet ? phase * 60 : time * 1900 + phase * 60, Lid = Mathf.Max(0, r.Lid.X) * 112, Bob = MathF.Sin(time * (moving ? 12 : 2.4f) + phase), Night = Night };

        int stack = Mathf.Min(3, r.V?.Stack ?? 1);
        for (int n = stack - 1; n >= 1; n--) { var up = body.Move(MathF.Sin(time * 2 + n + phase) * .03f * n, art.Height * .60f * n).Turn(MathF.Sin(time * 1.6f + n * 2 + phase) * 2.2f).Scale(.94f); Body(ink, r, art, up, look, watch, drivers[(r.Driver == null ? 0 : Array.IndexOf(drivers, r.Driver) + n * 3) % drivers.Length]); }
        Body(ink, r, art, body, look, watch, r.Driver);
        if (r.V != null && r.V.Stack > 1 && r.Now == Ride.Doing.Queueing) Badge(ink, "×" + r.V.Stack, r.X, r.Y + art.Height * (1 + .6f * (stack - 1)) + .16f, .36f, Paint.Yellow);
        if (r.V != null && r.V.Sunk && r.Now == Ride.Doing.Queueing)
        {
            float pulse = .5f + .5f * MathF.Sin(time * 6 + phase); ink.Light(r.X, r.Y + art.Height * .5f, 1.7f, Paint.Lilac, .35f + .25f * pulse);
            if (Feel.Chance(.05f)) sparks.Add(new Sparks.Mote { Art = sparks.Spark, X = r.X + Feel.Rnd(-1f, 1f), Y = r.Y + Feel.Rnd(.1f, 1.4f), VY = .5f, Size = Feel.Rnd(.4f, .9f), Life = .6f, Color = Paint.Lilac, Fx = Fx.Lit, Layer = Layer.Loot });
        }
    }

    void Body(Ink ink, Ride r, Art art, in Pose body, in Look look, Vector2 watch, Art driver)
    {
        bool seated = false; int first = art.Parts.Length > 0 && art.Parts[0].Name == "back" ? 1 : 0;
        for (int i = 0; i < art.Parts.Length; i++)
        {
            if (i == first && !seated) { Seat(ink, r, art, body, look, driver); seated = true; }
            if (art.Parts[i].Name == "rod") { Rod(ink, art, art.Parts[i], body, look); continue; }
            Drawing.Part(ink, art.Parts[i], body, look);
        }
        if (r.Painted && splat != null)
        {
            // Wet paint all over it, the same blots every time for the same vehicle
            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Lerp(art.MinX + .35f, art.MaxX - .35f, Feel.Hash(r.Id * 5 + i)), y = Mathf.Lerp(.25f, art.Height * (art.Name is "swan_boat" or "barge" or "mine_cart" ? .40f : .68f), Feel.Hash(r.Id * 5 + i + 77)); var c = i % 3 == 0 ? Paint.Pink : i % 3 == 1 ? Paint.Yellow : Paint.Sky; c.a = 235;
                ink.Draw(splat, body.Move(x, y).Turn(i * 73).Scale(.30f + .22f * Feel.Hash(r.Id + i)), c, look.Fx, look.Flash);
            }
        }
        Drawing.Lights(ink, art, body, Night * (look.Tint.a / 255f));
    }

    /// <summary>The connecting rod goes round with the wheels without turning itself.</summary>
    static void Rod(Ink ink, Art art, Part rod, in Pose body, in Look look)
    {
        var c = art.At("crank"); float a = look.Wheel * Mathf.Deg2Rad, x = c.X * MathF.Cos(a) - c.Y * MathF.Sin(a) - c.X, y = c.X * MathF.Sin(a) + c.Y * MathF.Cos(a) - c.Y;
        ink.Draw(rod, body.Move(rod.At.x + x, rod.At.y + y), look.Tint, look.Fx, look.Flash);
    }

    void Seat(Ink ink, Ride r, Art art, in Pose body, in Look look, Art driver)
    {
        if (driver == null || !art.Has("driver")) return;
        var at = art.At("driver"); bool wow = r.Wow || Watching; var face = driver[wow ? "wow" : "idle"]; if (face == null) return;
        float nod = wow ? 0 : MathF.Sin(time * 1.4f + r.Id) * .010f, jump = r.Wow ? MathF.Abs(MathF.Sin(r.Since * 22)) * .05f : 0;
        ink.Draw(face, body.Move(at.X, at.Y + nod + jump).Scale(at.Scale).Turn(wow ? 0 : MathF.Sin(time * .7f + r.Id * 2) * 2.2f), look.Tint, look.Fx, look.Flash);
    }

    /// <summary>A number on a dark pill.</summary>
    public static void Badge(Ink ink, string text, float x, float y, float size, Color32 color) => ink.Write(text, x, y - size * .3f, size, color);

    /// <summary>How many vehicles wait beyond the edge of the free part of the picture.</summary>
    public int Beyond(Game game, int lane, int side, View view, out float y)
    {
        int n = 0; float edge = side == 0 ? -view.FreeLeft : view.FreeRight; y = town.Y(lane) + (side == 0 ? NearRow : FarRow);
        foreach (var v in game.Queue((Lane)lane, (Side)side)) if (v.View is Ride r && r.S - r.Nose * .4f > edge) n += v.Stack;
        return n;
    }
}
