using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>Slow dust in the lamp light.</summary>
sealed class ShellDust : VisualElement
{
    const int Motes = 34;
    static readonly Color32 warm = Feel.Hex(0xffe6b0), bright = Feel.Hex(0xfff6d2);

    readonly ShellPen pen = new(); readonly Vector3[] mote = new Vector3[Motes]; float time;
    /// <summary>The room the dust floats in, around the middle of the shell.</summary>
    public Vector2 Room;

    public ShellDust()
    {
        pickingMode = PickingMode.Ignore; style.position = Position.Absolute; generateVisualContent += Draw;
        for (int i = 0; i < Motes; i++) mote[i] = new Vector3(Feel.Rnd(-.6f, .6f), Feel.Rnd(0, 1), Feel.Rnd(0, 6.28f));
    }

    public void Step(float dt) { time += dt; MarkDirtyRepaint(); }

    void Draw(MeshGenerationContext c)
    {
        for (int i = 0; i < Motes; i++)
        {
            // Every mote rises slowly, sways, and twinkles in its own time. It fades in and out at both ends of its way.
            var m = mote[i]; float sway = m.z + time * (.05f + .04f * Feel.Hash(i)), up = Mathf.Repeat(m.y - time * .010f * (1 + Feel.Hash(i + 9)), 1), size = 1 + 1.5f * Feel.Hash(i + 50);
            float glow = (.58f + .32f * Mathf.Sin(time * .7f + i)) * Mathf.Min(1, 6 * up * (1 - up));
            var at = new Vector2(m.x * Room.x + Mathf.Sin(sway * 1.7f) * 46, (up - .5f) * 1.2f * Room.y + Mathf.Cos(sway) * 30);
            pen.Disc(at, size * 6, Feel.Fade(warm, glow * .22f), Feel.Fade(warm, 0), false, 12); pen.Disc(at, size * 1.9f, Feel.Fade(bright, glow), Feel.Fade(bright, 0), false, 10);
        }
        pen.Hand(c);
    }
}

/// <summary>The light that runs out from the centre when a node grows: a bright head that fills the corridor, with a long tail.</summary>
sealed class ShellRun : VisualElement
{
    const float Start = -3, Nose = .8f; const int Steps = 36;
    static readonly Color32 warm = Feel.Hex(0xffdf9a), bright = Feel.Hex(0xfffbe6), glow = Feel.Hex(0xff9a5c);

    readonly ShellPen pen = new(); float goal, pace, strength; Action arrived;
    public float Zoom = 100;
    /// <summary>Where the light is now, counted in nodes.</summary>
    public float Head { get; private set; } = Start;
    public bool On { get; private set; }

    public ShellRun() { pickingMode = PickingMode.Ignore; style.position = Position.Absolute; generateVisualContent += Draw; }

    /// <summary>Sends a light to this node. One that is still on its way arrives at once.</summary>
    public void Send(int to, float seconds, float strength, Action landed) { Land(); On = true; Head = Start; goal = to; pace = (to - Start) / seconds; this.strength = strength; arrived = landed; }

    public void Step(float dt) { if (!On) return; Head += pace * dt; if (Head >= goal) { Head = goal; Land(); } MarkDirtyRepaint(); }

    /// <summary>The light is there at once.</summary>
    public void Land() { On = false; var f = arrived; arrived = null; f?.Invoke(); }

    void Draw(MeshGenerationContext c)
    {
        if (!On) return; float tail = Mathf.Clamp(pace * .16f, 3.2f, 11), end = ShellSpiral.Angle(Head); int last = -1;
        pen.Disc(ShellSpiral.Way(end) * ShellSpiral.Middle(end) * Zoom, ShellSpiral.Width(end) * Zoom * 1.25f, Feel.Fade(glow, strength * .8f), Feel.Fade(glow, 0), false, 32);
        for (int i = 0; i <= Steps; i++)
        {
            // It is as wide as the corridor, because the medallions cover the middle. Brightest at the head, long behind it and short ahead.
            float at = Head - tail + (tail + Nose) * i / Steps, t = at < Head ? 1 - (Head - at) / tail : 1 - (at - Head) / Nose; Color32 k = Feel.Fade(Color32.Lerp(warm, bright, t), strength * Feel.Smooth(t)), none = Feel.Fade(k, 0);
            float a = ShellSpiral.Angle(at), inner = ShellSpiral.Wall(a - ShellSpiral.Turn), outer = ShellSpiral.Wall(a); var way = ShellSpiral.Way(a) * Zoom;
            int rib = pen.Dot(way * inner, none); pen.Dot(way * Mathf.Lerp(inner, outer, .16f), k); pen.Dot(way * Mathf.Lerp(inner, outer, .84f), k); pen.Dot(way * outer, none);
            if (last >= 0) for (int q = 0; q < 3; q++) pen.Quad(last + q, last + q + 1, rib + q + 1, rib + q); last = rib;
        }
        pen.Hand(c);
    }
}
