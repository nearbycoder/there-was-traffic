using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>
/// Small things that fly about over the interface: stars, confetti, petals, and icons on their way to a counter.
/// Positions are in the units of Board.Root. Use From(element) to start at the middle of something.
/// </summary>
public sealed class Glitter : VisualElement
{
    struct Bit
    {
        public Sprite S; public Vector2 P, V, From, To, Bend; public float Turn, Spin, Size, Grow, Age, Life, Drag, Fall, Sway; public Color32 Tint; public bool Flies; public Action Landed;
    }

    const int Most = 400;
    readonly List<Bit> bits = new(); readonly Dictionary<Texture2D, int> pages = new(); bool painted;
    static readonly string[] confetti = { "fx_confetti_a", "fx_confetti_b", "fx_confetti_c" };
    static readonly Color32[] party = { Paint.Pink, Paint.Yellow, Paint.Sky, Paint.Lettuce, Paint.Lilac, Paint.Coral };
    /// <summary>Fewer bits for people who like it calm.</summary>
    public bool Calm;

    public Glitter() { pickingMode = PickingMode.Ignore; style.position = Position.Absolute; style.left = style.top = style.right = style.bottom = 0; generateVisualContent += Draw; }

    /// <summary>The middle of an element, in units of this layer.</summary>
    public Vector2 From(VisualElement e) => this.WorldToLocal(e.worldBound.center);

    /// <summary>Throws pictures in all directions. Speed is in units a second, size is the width of one picture.</summary>
    public void Burst(string icon, Vector2 at, int count, float speed, float size, Color32? tint = null, float life = .7f, float fall = 500, float spread = 360, float aim = 90)
    {
        var s = Atlas.Icon(icon); if (!s) return; if (Calm) count = (count + 1) / 3;
        for (int i = 0; i < count && bits.Count < Most; i++)
        {
            float a = (aim + Feel.Rnd(-spread, spread) / 2) * Mathf.Deg2Rad, v = speed * Feel.Rnd(.45f, 1.1f);
            bits.Add(new Bit { S = s, P = at, V = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * v, Turn = Feel.Rnd(0, 360), Spin = Feel.Rnd(-360, 360), Size = size * Feel.Rnd(.6f, 1.15f), Life = life * Feel.Rnd(.7f, 1.2f), Drag = 2.4f, Fall = fall, Tint = tint ?? Paint.White });
        }
    }

    public void Confetti(Vector2 at, int count, float speed = 620, float aim = 90, float spread = 110)
    {
        if (Calm) count /= 3;
        for (int i = 0; i < count && bits.Count < Most; i++)
        {
            float a = (aim + Feel.Rnd(-spread, spread) / 2) * Mathf.Deg2Rad, v = speed * Feel.Rnd(.35f, 1.1f);
            bits.Add(new Bit { S = Atlas.Icon(confetti[Feel.Rnd(3)]), P = at, V = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * v, Turn = Feel.Rnd(0, 360), Spin = Feel.Rnd(-500, 500), Size = Feel.Rnd(11f, 19f), Life = Feel.Rnd(1.1f, 2f), Drag = 2.6f, Fall = 620, Sway = Feel.Rnd(20f, 60f), Tint = party[Feel.Rnd(party.Length)] });
        }
    }

    /// <summary>One picture that stays where it is and grows or shrinks, for rings and flashes.</summary>
    public void Puff(string icon, Vector2 at, float size, float grow, float life, Color32? tint = null, float spin = 0)
    {
        var s = Atlas.Icon(icon); if (s && bits.Count < Most) bits.Add(new Bit { S = s, P = at, Size = size, Grow = grow, Life = life, Tint = tint ?? Paint.White, Spin = spin });
    }

    /// <summary>A picture that flies along a curve and tells when it has arrived.</summary>
    public void Fly(string icon, Vector2 from, Vector2 to, float size, float life = .55f, Action landed = null, float wait = 0)
    {
        var s = Atlas.Icon(icon); if (!s) { landed?.Invoke(); return; }
        bits.Add(new Bit { S = s, P = from, From = from, To = to, Bend = (from + to) / 2 + new Vector2(Feel.Rnd(-90f, 90f), -Feel.Rnd(50f, 150f)), Size = size, Life = life, Age = -wait, Spin = Feel.Rnd(-160, 160), Tint = Paint.White, Flies = true, Landed = landed });
    }

    /// <summary>Several pictures that fly to the same place, one after the other.</summary>
    public void Stream(string icon, Vector2 from, Vector2 to, int count, float size, Action<int> landed = null)
    {
        count = Mathf.Clamp(count, 1, 12); for (int i = 0; i < count; i++) { int n = i; Fly(icon, from + new Vector2(Feel.Rnd(-16f, 16f), Feel.Rnd(-16f, 16f)), to, size, Feel.Rnd(.46f, .62f), landed == null ? null : () => landed(n), i * .055f); }
    }

    public void Step(float dt)
    {
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i]; b.Age += dt;
            if (b.Age >= b.Life) { bits.RemoveAt(i); b.Landed?.Invoke(); continue; }
            b.Turn += b.Spin * dt;
            if (b.Flies) { float t = Mathf.Clamp01(b.Age / b.Life), e = t * t * (1.7f - .7f * t), u = 1 - e; b.P = u * u * b.From + 2 * u * e * b.Bend + e * e * b.To; }
            else { b.V *= Mathf.Exp(-b.Drag * dt); b.V.y += b.Fall * dt; b.P += b.V * dt; if (b.Sway > 0) b.P.x += Mathf.Sin(b.Age * 5 + i) * b.Sway * dt; b.Size += b.Grow * dt; }
            bits[i] = b;
        }
        if (bits.Count > 0 || painted) MarkDirtyRepaint();
    }

    void Draw(MeshGenerationContext c)
    {
        painted = bits.Count > 0; if (!painted) return;
        pages.Clear(); foreach (var b in bits) if (b.Age >= 0) { pages.TryGetValue(b.S.texture, out int n); pages[b.S.texture] = n + 1; }
        foreach (var (page, count) in pages)
        {
            var m = c.Allocate(count * 4, count * 6, page); ushort v = 0;
            foreach (var b in bits)
            {
                if (b.Age < 0 || b.S.texture != page) continue;
                var r = b.S.rect; float tw = page.width, th = page.height, u0 = r.xMin / tw, v0 = r.yMin / th, u1 = r.xMax / tw, v1 = r.yMax / th, t = b.Age / b.Life;
                float size = Mathf.Max(0, b.Size) * (b.Flies ? Mathf.Min(1, b.Age / .08f) * Mathf.Lerp(1.15f, .7f, t) : Mathf.Min(1, b.Age / .05f)), hx = size / 2, hy = hx * r.height / r.width;
                float k = b.Turn * Mathf.Deg2Rad, cs = Mathf.Cos(k), sn = Mathf.Sin(k); var tint = b.Tint; tint.a = (byte)(tint.a * (b.Flies ? 1 : Mathf.Clamp01((1 - t) * 3)));
                void Corner(float x, float y, float a, float d) => m.SetNextVertex(new Vertex { position = new Vector3(b.P.x + x * cs - y * sn, b.P.y + x * sn + y * cs, Vertex.nearZ), tint = tint, uv = new Vector2(a, d) });
                Corner(-hx, -hy, u0, v1); Corner(hx, -hy, u1, v1); Corner(hx, hy, u1, v0); Corner(-hx, hy, u0, v0);
                m.SetNextIndex(v); m.SetNextIndex((ushort)(v + 1)); m.SetNextIndex((ushort)(v + 2)); m.SetNextIndex(v); m.SetNextIndex((ushort)(v + 2)); m.SetNextIndex((ushort)(v + 3)); v += 4;
            }
        }
    }
}
