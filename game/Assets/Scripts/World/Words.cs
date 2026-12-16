using System;
using UnityEngine;

namespace Traffic;

/// <summary>Comic words and numbers that pop up in the street.</summary>
public sealed class Words
{
    sealed class Shout { public Part Art; public string Text; public float X, Y, VX, VY, Size, Turn, Age, Life; public Color32 Color; }

    readonly Shout[] pool = new Shout[40];
    int next;
    public Words() { for (int i = 0; i < pool.Length; i++) pool[i] = new Shout { Age = 9, Life = 1 }; }

    Shout New() { for (int i = 0; i < pool.Length; i++) { next = (next + 1) % pool.Length; if (pool[next].Age >= pool[next].Life) break; } return pool[next]; }

    /// <summary>A drawn word such as w_honk.</summary>
    public void Say(string word, float x, float y, float size = 1, float life = .75f)
    {
        var art = Atlas.Get(word); if (art.Parts.Length == 0) return;
        var s = New(); s.Art = art.Parts[0]; s.Text = null; s.X = x; s.Y = y; s.VX = Feel.Rnd(-.2f, .2f); s.VY = .55f; s.Size = size; s.Turn = Feel.Rnd(-11, 11); s.Age = 0; s.Life = life; s.Color = Paint.White;
    }

    /// <summary>A number or short text in the inked digits.</summary>
    public void Number(string text, float x, float y, float size, Color32 color, float life = .8f, float rise = 1.1f, float side = 0)
    {
        var s = New(); s.Art = null; s.Text = text; s.X = x; s.Y = y; s.VX = side + Feel.Rnd(-.2f, .2f); s.VY = rise; s.Size = size; s.Turn = Feel.Rnd(-6, 6); s.Age = 0; s.Life = life; s.Color = color;
    }

    public void Step(float dt)
    {
        foreach (var s in pool) { if (s.Age >= s.Life) continue; s.Age += dt; float k = MathF.Exp(-2.4f * dt); s.VX *= k; s.VY *= k; s.X += s.VX * dt; s.Y += s.VY * dt; }
    }

    /// <summary>left and right: where the street is free. What pops up at the edge stays readable.</summary>
    public void Draw(Ink ink, float left, float right)
    {
        ink.On(Layer.Words);
        foreach (var s in pool)
        {
            if (s.Age >= s.Life) continue;
            float t = s.Age / s.Life, pop = s.Age < .16f ? Feel.BackOut(s.Age / .16f) : 1, end = t > .75f ? 1 - Feel.In((t - .75f) / .25f) : 1, size = s.Size * pop * (.55f + .45f * end), half = (s.Art != null ? s.Art.W : Ink.Wide(s.Text)) * s.Size * .5f + .12f, x = s.X;
            if (x > left && x < right && half * 2 < right - left) x = Mathf.Clamp(x, left + half, right - half);
            if (s.Art != null) ink.Draw(s.Art, Pose.At(x, s.Y, size).Turn(s.Turn + MathF.Sin(s.Age * 40) * 4 * (1 - Mathf.Min(1, s.Age * 4))), Feel.Fade(s.Color, end), Fx.Lit);
            else ink.Write(s.Text, x, s.Y, size, Feel.Fade(s.Color, end), .5f, s.Turn);
        }
    }

    public void Clear() { foreach (var s in pool) s.Age = s.Life; }
}
