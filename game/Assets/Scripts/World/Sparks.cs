using System;
using UnityEngine;

namespace Traffic;

/// <summary>All the small stuff that flies about. A fixed pool: when it is full, new bits are dropped.</summary>
public sealed class Sparks
{
    public struct Mote
    {
        public Part Art; public float X, Y, VX, VY, Gravity, Drag, Turn, VTurn, Size, Grow, Age, Life, FadeIn, Sway; public Color32 Color; public Fx Fx; public Layer Layer;
    }

    const int Max = 900;
    readonly Mote[] motes = new Mote[Max];
    int count;

    public readonly Part[] Puffs, Confettis, Notes;
    public readonly Part Dust, Spark, Star, Ring, Burst, Rays, Streak, Leaf, Petal, Drop, Splat, Heart, Zzz, Flake, Rain, AutumnLeaf, Bubble, Feather, Crumb, Exclaim, Question, Lines;
    public bool Calm;

    static Part One(string name) { var a = Atlas.Get(name); return a.Parts.Length > 0 ? a.Parts[0] : null; }

    public Sparks()
    {
        Puffs = new[] { One("fx_puff_a"), One("fx_puff_b"), One("fx_puff_c") }; Confettis = new[] { One("fx_confetti_a"), One("fx_confetti_b"), One("fx_confetti_c") }; Notes = new[] { One("fx_note_a"), One("fx_note_b") };
        Dust = One("fx_dust"); Spark = One("fx_spark"); Star = One("fx_star"); Ring = One("fx_ring"); Burst = One("fx_burst"); Rays = One("fx_rays"); Streak = One("fx_streak"); Leaf = One("fx_leaf"); Petal = One("fx_petal"); Drop = One("fx_drop");
        Splat = One("fx_splat"); Heart = One("fx_heart"); Zzz = One("fx_zzz"); Flake = One("fx_flake"); Rain = One("fx_rain"); AutumnLeaf = One("fx_leaf_autumn"); Bubble = One("fx_bubble"); Feather = One("fx_feather"); Crumb = One("fx_crumb");
        Exclaim = One("fx_exclaim"); Question = One("fx_question"); Lines = One("fx_lines");
    }

    public int Count => count;
    public int Room => Max - count;
    public void Clear() => count = 0;

    public void Add(in Mote m) { if (m.Art != null && count < Max) motes[count++] = m; }

    public void Step(float dt)
    {
        for (int i = 0; i < count; i++)
        {
            ref var m = ref motes[i];
            m.Age += dt;
            if (m.Age >= m.Life) { motes[i--] = motes[--count]; continue; }
            m.VY -= m.Gravity * dt;
            float k = MathF.Exp(-m.Drag * dt); m.VX *= k; m.VY *= k;
            m.X += (m.VX + (m.Sway != 0 ? MathF.Sin(m.Age * 2.3f + m.Life * 9) * m.Sway : 0)) * dt; m.Y += m.VY * dt; m.Turn += m.VTurn * dt; m.Size += m.Grow * dt;
        }
    }

    public void Draw(Ink ink)
    {
        for (int i = 0; i < count; i++)
        {
            ref var m = ref motes[i];
            float t = m.Age / m.Life, a = t > .6f ? 1 - (t - .6f) / .4f : 1; if (m.FadeIn > 0) a *= Mathf.Clamp01(m.Age / m.FadeIn);
            if (m.Size <= 0) continue;
            ink.On(m.Layer);
            ink.Draw(m.Art, Pose.At(m.X, m.Y, m.Size).Turn(m.Turn), Feel.Fade(m.Color, a), m.Fx);
        }
    }

    // ---- recipes -----------------------------------------------------------------------------

    /// <summary>Cartoon smoke that swells and thins out.</summary>
    public void Puff(float x, float y, int n, float size = 1, float speed = 1, Layer layer = Layer.Air, Color32? color = null)
    {
        for (int i = 0; i < n; i++)
        {
            float a = Feel.Rnd(0, 6.283f), v = Feel.Rnd(.4f, 1.5f) * speed;
            Add(new Mote { Art = Puffs[Feel.Rnd(3)], X = x + MathF.Cos(a) * .08f, Y = y + MathF.Sin(a) * .06f, VX = MathF.Cos(a) * v, VY = MathF.Sin(a) * v * .6f + .35f * speed, Drag = 3.2f, Turn = Feel.Rnd(0, 360), VTurn = Feel.Rnd(-70, 70),
                Size = size * Feel.Rnd(.35f, .6f), Grow = size * .55f, Life = Feel.Rnd(.35f, .7f), Color = color ?? Paint.White, Layer = layer });
        }
    }

    /// <summary>Low dust kicked up from the ground, both ways.</summary>
    public void Skid(float x, float y, int n, float size = 1, float dir = 0)
    {
        for (int i = 0; i < n; i++)
        {
            float s = dir != 0 ? dir : (i & 1) == 0 ? 1 : -1;
            Add(new Mote { Art = Dust ?? Puffs[0], X = x + s * Feel.Rnd(0, .15f), Y = y + Feel.Rnd(0, .05f), VX = s * Feel.Rnd(.5f, 2f), VY = Feel.Rnd(.1f, .7f), Drag = 4, Size = size * Feel.Rnd(.35f, .65f), Grow = size * .7f, Life = Feel.Rnd(.25f, .5f), Color = Feel.Hex(0xfff6e8, 215), Layer = Layer.Loot });
        }
    }

    public void Spray(Part art, float x, float y, int n, float speed, Color32 color, float size = 1, float gravity = 7, float spread = 360, float aim = 90, float life = .7f, Fx fx = Fx.Lit, Layer layer = Layer.Air)
    {
        for (int i = 0; i < n; i++)
        {
            float a = (aim + Feel.Rnd(-.5f, .5f) * spread) * Mathf.Deg2Rad, v = speed * Feel.Rnd(.45f, 1.15f);
            Add(new Mote { Art = art, X = x, Y = y, VX = MathF.Cos(a) * v, VY = MathF.Sin(a) * v, Gravity = gravity, Drag = 1.6f, Turn = Feel.Rnd(0, 360), VTurn = Feel.Rnd(-420, 420), Size = size * Feel.Rnd(.6f, 1.15f), Grow = -size * .25f, Life = life * Feel.Rnd(.6f, 1.2f), Color = color, Fx = fx, Layer = layer });
        }
    }

    static readonly Color32[] party = { Paint.Rose, Paint.Yellow, Paint.Sky, Paint.Lettuce, Paint.Lilac, Paint.Coral };

    public void Confetti(float x, float y, int n, float speed = 6, float size = 1, float aim = 90, float spread = 130)
    {
        for (int i = 0; i < n; i++)
        {
            float a = (aim + Feel.Rnd(-.5f, .5f) * spread) * Mathf.Deg2Rad, v = speed * Feel.Rnd(.35f, 1.2f);
            Add(new Mote { Art = Confettis[Feel.Rnd(3)], X = x, Y = y, VX = MathF.Cos(a) * v, VY = MathF.Sin(a) * v, Gravity = 5.5f, Drag = 1.5f, Turn = Feel.Rnd(0, 360), VTurn = Feel.Rnd(-500, 500), Size = size * Feel.Rnd(.7f, 1.2f), Life = Feel.Rnd(.9f, 1.9f), Color = party[Feel.Rnd(party.Length)], Layer = Layer.Air, Sway = 1.4f });
        }
    }

    /// <summary>A ring that spreads and thins out.</summary>
    public void Wave(float x, float y, float size, Color32 color, float life = .35f, Layer layer = Layer.Air)
    {
        Add(new Mote { Art = Ring, X = x, Y = y, Size = size * .25f, Grow = size / life, Life = life, Color = color, Fx = Fx.Lit, Layer = layer });
    }

    /// <summary>One comic impact star.</summary>
    public void Bang(float x, float y, float size, Layer layer = Layer.Air)
    {
        Add(new Mote { Art = Burst, X = x, Y = y, Turn = Feel.Rnd(0, 360), Size = size * .7f, Grow = size * 2.2f, Life = .16f, Color = Paint.White, Fx = Fx.Lit, Layer = layer });
    }

    public void Splash(float x, float y, int n, float size = 1) => Spray(Drop, x, y, n, 3.2f * size, Paint.White, size, 9, 110, 90, .55f, Fx.None);

    /// <summary>Weather and drifting bits that belong to the season.</summary>
    public void Season(View view, Season season, float groundY, float dt, float amount = 1)
    {
        float w = view.Right - view.Left, rate = season switch { Traffic.Season.Winter => 1.7f, Traffic.Season.Autumn => .42f, Traffic.Season.Spring => .46f, _ => .10f } * amount * w * dt;
        if (Calm) rate *= .4f;
        while (rate > 0 && count < Max - 250)
        {
            if (rate < 1 && !Feel.Chance(rate)) break;
            rate -= 1;
            float x = Feel.Rnd(view.Left - 1, view.Right + 1), y = view.Top + .2f, s = view.Size; bool front = Feel.Chance(season == Traffic.Season.Winter ? .22f : .35f);
            switch (season)
            {
                case Traffic.Season.Winter: Add(new Mote { Art = Flake, X = x, Y = y, VX = .35f, VY = -Feel.Rnd(.8f, 1.7f), VTurn = Feel.Rnd(-60, 60), Size = s * (front ? Feel.Rnd(.30f, .52f) : Feel.Rnd(.28f, .70f)), Life = 11, Color = Feel.Fade(Paint.White, Feel.Rnd(.55f, .95f)), Fx = Fx.Lit, Layer = front ? Layer.Air : Layer.Back, Sway = .5f }); break;
                case Traffic.Season.Autumn: Add(new Mote { Art = AutumnLeaf, X = x, Y = y, VX = .6f, VY = -Feel.Rnd(.6f, 1.1f), VTurn = Feel.Rnd(-160, 160), Size = s * Feel.Rnd(.7f, 1.1f), Life = 12, Color = Feel.Any(Paint.Orange, Paint.Coral, Paint.Yellow), Layer = front ? Layer.Air : Layer.Back, Sway = 1.3f }); break;
                case Traffic.Season.Spring: Add(new Mote { Art = Petal, X = x, Y = y, VX = .7f, VY = -Feel.Rnd(.5f, .9f), VTurn = Feel.Rnd(-120, 120), Size = s * Feel.Rnd(.6f, 1f), Life = 13, Color = Paint.Pink, Layer = front ? Layer.Air : Layer.Back, Sway = 1.1f }); break;
                default: Add(new Mote { Art = Atlas.Glow as Part, X = x, Y = Feel.Rnd(groundY, view.Top), VX = .2f, VY = .1f, Size = s * .10f, Life = 5, FadeIn = 1, Color = Feel.Fade(Paint.Butter, .7f), Fx = Fx.Lit | Fx.Add, Layer = Layer.Air, Sway = .5f }); break;
            }
        }
    }
}
