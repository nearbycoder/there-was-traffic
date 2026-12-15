using System;
using System.Collections.Generic;
using UnityEngine;

namespace Traffic;

/// <summary>One piece of cargo lying on (or flying over) the road.</summary>
public sealed class Drop
{
    public Cargo C; public Art Art; public int Lane;
    public float X, Ground, Z, VX, VG, VZ, Turn, VTurn, Age, Still, Nudge; public int Bounces; public bool Landed;
    public Spring Pop = new(0);
    public Vector2 Middle => new(X, Ground + Z + .30f);
    // On its way back to its owner
    public Ride Owner; public Vector2 Since; public float Back;
}

/// <summary>Cargo: bursts out, bounces, lies about, and flies into Otto's shell when you sweep over it.</summary>
public sealed class Loot
{
    struct Flight { public Part Art; public Vector2 From, Bend; public float T, Life, Turn, VTurn, Size; public double Worth; public bool Big; }

    readonly Town town; readonly Sparks sparks;
    readonly List<Drop> drops = new(); readonly Stack<Drop> spare = new(); readonly List<Flight> flights = new(); readonly List<Drop> home = new();
    readonly Art[] arts;
    float time;

    public Action<Drop, bool> Landed;                  // second value: first bounce of something precious
    public Action<double> Banked;                      // something has arrived in the shell
    public Action<Drop> Returned;                      // an owner has it back
    public IReadOnlyList<Drop> Drops => drops;
    public float Night;

    public Loot(Town town, Sparks sparks)
    {
        this.town = town; this.sparks = sparks; arts = new Art[Content.Items.Length];
        for (int i = 0; i < arts.Length; i++) arts[i] = Atlas.Get(Content.Items[i].Id, "traffic_cone");
    }

    public static Part Picture(int item) { var a = Atlas.Get(Content.Items[item].Id, "traffic_cone"); return a.Parts[0]; }

    /// <summary>Throws one piece out of a vehicle. n and of spread several pieces into a fan.</summary>
    public void Throw(Cargo c, int lane, Vector2 from, float rowY, View view, int n, int of, float speed = 1)
    {
        var d = spare.Count > 0 ? spare.Pop() : new Drop();
        d.C = c; d.Art = arts[c.Item]; d.Lane = lane; c.View = d; d.Age = d.Still = 0; d.Bounces = 0; d.Landed = false; d.Pop = new Spring(-.7f) { V = 9 }; d.Nudge = Feel.Rnd(2, 7); d.Owner = null;
        float y0 = town.Y(lane), fan = of > 1 ? (n / (of - 1f) - .5f) * 1.5f : Feel.Rnd(-.75f, .75f);
        float tx = from.x + fan + Feel.Rnd(-.35f, .35f), tg = y0 + Feel.Rnd(.06f, .78f);
        tx = Clear(tx, lane, view);
        float g = Gravity(lane), z0 = Mathf.Max(0, from.y - rowY); d.VZ = Feel.Rnd(3.4f, 4.9f) * speed * (lane == 5 ? .72f : 1); float T = (d.VZ + MathF.Sqrt(d.VZ * d.VZ + 2 * g * z0)) / g;
        d.X = from.x; d.Ground = rowY; d.Z = z0; d.VX = (tx - from.x) / T; d.VG = (tg - rowY) / T; d.Turn = Feel.Rnd(-40, 40); d.VTurn = Feel.Rnd(260, 620) * (Feel.Chance(.5f) ? 1 : -1);
        drops.Add(d);
    }

    /// <summary>Keeps cargo where a finger can reach it: on the visible road, not behind the button or Otto.</summary>
    float Clear(float x, int lane, View view)
    {
        float s = view.Size; x = Mathf.Clamp(x, view.FreeLeft + .55f, view.FreeRight - .55f);
        if (lane > 0) return x;
        float b = 1.32f * s; if (Mathf.Abs(x) < b) x = x < 0 ? -b - Feel.Rnd(0, .4f) : b + Feel.Rnd(0, .4f);
        return Mathf.Clamp(x, view.FreeLeft + .45f, view.FreeRight - .45f);
    }

    static float Gravity(int lane) => lane == 5 ? 6.5f : 15;

    public void Step(View view, float dt)
    {
        time += dt;
        foreach (var d in drops)
        {
            d.Age += dt; d.Pop.To(0, 4.4f, .30f, dt);
            if (d.Owner != null)
            {
                if ((d.Back += dt / .55f) <= 0) { d.Since = new Vector2(d.X, d.Ground + d.Z); continue; }
                float t = Mathf.Clamp01(d.Back), e = t * t * (3 - 2 * t); var to = d.Owner.Middle; d.X = Mathf.Lerp(d.Since.x, to.x, e); d.Ground = Mathf.Lerp(d.Since.y, d.Owner.Y, e); d.Z = Mathf.Lerp(0, to.y - d.Owner.Y, e) + MathF.Sin(t * 3.1416f) * 1.5f; d.Turn += 420 * dt; d.Landed = false;
                if (t >= 1) home.Add(d); continue;
            }
            if (d.Landed)
            {
                d.Still += dt; d.Nudge -= dt;
                if (d.Nudge < 0 && d.Still > 5) { d.Nudge = Feel.Rnd(3, 8); d.Landed = false; d.VZ = 1.5f; d.Bounces = 3; d.VX = d.VG = 0; d.VTurn = 0; d.Pop.V = 3; }
                continue;
            }
            d.VZ -= Gravity(d.Lane) * dt; d.Z += d.VZ * dt; d.X += d.VX * dt; d.Ground += d.VG * dt; d.Turn += d.VTurn * dt;
            if (d.Z > 0 || d.VZ > 0) continue;
            d.Z = 0; d.Bounces++; float hit = -d.VZ; d.Pop.V -= hit * 1.4f;
            if (d.Bounces == 1) { if (d.Lane == 3) sparks.Splash(d.X, d.Ground, 3, .7f); else sparks.Skid(d.X, d.Ground, 2, .55f); }
            Landed?.Invoke(d, d.Bounces == 1);
            if (hit > 1.6f && d.Bounces < 3) { d.VZ = hit * .36f; d.VX *= .45f; d.VG *= .3f; d.VTurn *= .35f; }
            else { d.Landed = true; d.VX = d.VG = d.VZ = 0; d.VTurn = 0; d.Turn = Mathf.Repeat(d.Turn + 180, 360) - 180; d.Turn = Mathf.Clamp(d.Turn, -38, 38); }
        }
        foreach (var d in home) { Returned?.Invoke(d); if (d.C != null) Forget(d.C); } home.Clear();
        for (int i = flights.Count - 1; i >= 0; i--)
        {
            var f = flights[i]; f.T += dt / f.Life; f.Turn += f.VTurn * dt; flights[i] = f;
            if (f.T >= 1) { flights.RemoveAt(i); Banked?.Invoke(f.Worth); }
        }
    }

    /// <summary>The cargo is ours: let it fly into the shell.</summary>
    public void Take(Cargo c, double worth, bool big)
    {
        if (c.View is not Drop d) return;
        c.View = null; drops.Remove(d);
        if (flights.Count < 70) flights.Add(new Flight { Art = d.Art.Parts[0], From = d.Middle, Bend = new Vector2(Feel.Rnd(-1.6f, 1.6f), Feel.Rnd(1.1f, 2.6f)), Life = Feel.Rnd(.36f, .54f), Turn = d.Turn, VTurn = Feel.Rnd(-500, 500), Size = 1.18f, Worth = worth, Big = big });
        else Banked?.Invoke(worth);
        d.C = null; spare.Push(d);
    }

    /// <summary>Every piece goes to the vehicle nearest to it, one after the other.</summary>
    public void GiveBack(IReadOnlyList<Ride> rides, float within)
    {
        foreach (var d in drops)
        {
            Ride best = null; float near = float.MaxValue; foreach (var r in rides) { if (r.Now != Ride.Doing.Queueing) continue; float far = (r.Middle - d.Middle).sqrMagnitude; if (far < near) { near = far; best = r; } }
            if (best == null) continue; d.Owner = best; d.Back = -Feel.Rnd(.05f, within) / .55f;
        }
    }

    public void Forget(Cargo c) { if (c.View is Drop d) { c.View = null; drops.Remove(d); d.C = null; spare.Push(d); } }
    public void Clear() { foreach (var d in drops) { if (d.C != null) d.C.View = null; d.C = null; spare.Push(d); } drops.Clear(); flights.Clear(); }

    /// <summary>Calls back for every piece within reach of the line from a to b.</summary>
    public void Sweep(Vector2 a, Vector2 b, float reach, List<Drop> found)
    {
        found.Clear(); var ab = b - a; float len = ab.sqrMagnitude;
        foreach (var d in drops)
        {
            if (d.Age < .16f) continue;
            var m = d.Middle; float t = len > 1e-5f ? Mathf.Clamp01(Vector2.Dot(m - a, ab) / len) : 0;
            if ((a + ab * t - m).sqrMagnitude < reach * reach) found.Add(d);
        }
    }

    static readonly Comparison<Drop> farFirst = (a, b) => b.Ground.CompareTo(a.Ground);

    public void Draw(Ink ink, View view, Vector2 shell)
    {
        ink.On(Layer.Loot); drops.Sort(farFirst);
        foreach (var d in drops)
        {
            if (d.X < view.Left - 1 || d.X > view.Right + 1) continue;
            float k = Mathf.Min(1, d.Age / .10f) * (d.Owner != null ? 1 - .55f * Mathf.Clamp01(d.Back) : 1), pop = Mathf.Clamp(d.Pop.X, -.6f, .5f), breathe = d.Landed ? MathF.Sin(time * 3.1f + d.X * 5) * .018f : 0, bob = d.Lane == 3 && d.Landed ? MathF.Sin(time * 2 + d.X * 3) * .035f : 0;
            ink.Shadow(d.X, d.Ground, .34f * (1 - Mathf.Min(.5f, d.Z * .22f)), .065f, .26f);
            bool rare = d.C.Painted || d.C.Sunk; float y = d.Ground + d.Z + .34f + bob;
            if (rare) { var c = d.C.Sunk ? Paint.Lilac : Paint.Yellow; ink.Light(d.X, y, .95f, c, .40f + .18f * MathF.Sin(time * 5 + d.X)); if (Feel.Chance(.03f)) sparks.Add(new Sparks.Mote { Art = sparks.Spark, X = d.X + Feel.Rnd(-.4f, .4f), Y = y + Feel.Rnd(-.2f, .4f), VY = .4f, Size = Feel.Rnd(.35f, .7f), Life = .5f, Color = c, Fx = Fx.Lit, Layer = Layer.Air }); }
            float big = 1 + .10f * MathF.Log(Mathf.Max(1, d.C.Count), 2); var p = Pose.At(d.X, y, k * big * (1 - pop * .30f + breathe), k * big * (1 + pop * .42f + breathe)).Turn(d.Turn + (d.Landed ? MathF.Sin(time * 1.7f + d.X * 4) * 2 : 0));
            ink.Draw(d.Art.Parts[0], p, Paint.White, Fx.Boil | Fx.Soft);
            // A glint runs over the item now and then so that it asks to be picked up.
            float g = Mathf.Repeat(time * .55f + d.X * .37f, 2.4f); if (d.Landed && g < .34f) ink.Draw(sparks.Spark, Pose.At(d.X - .20f + g * .9f, y + .22f - g * .4f, .95f * MathF.Sin(g / .34f * 3.1416f)).Turn(g * 200), Paint.White, Fx.Lit);
            if (d.C.Count > 1) ink.Write("×" + d.C.Count, d.X + .22f, y - .34f, .34f, Paint.Yellow);
        }
        ink.On(Layer.Air);
        foreach (var f in flights)
        {
            float t = Mathf.Clamp01(f.T), e = t * t * (1.6f - .6f * t), u = 1 - e; var mid = (f.From + shell) / 2 + f.Bend; var p = u * u * f.From + 2 * u * e * mid + e * e * shell;
            ink.Draw(f.Art, Pose.At(p.x, p.y, f.Size * Mathf.Lerp(1, .34f, e) * (t < .18f ? 1 + MathF.Sin(t / .18f * 3.1416f) * .22f : 1)).Turn(f.Turn), Paint.White, Fx.Lit, t < .12f ? .7f : 0);
        }
    }
}
