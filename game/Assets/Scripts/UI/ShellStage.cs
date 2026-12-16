using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>The picture in the middle: the shell with its nodes, the camera that looks at it, and the mouse or fingers that move it.</summary>
sealed class ShellStage : VisualElement
{
    const float Tight = 43.4f, Least = 42;          // the smallest zoom, so that neighbours never touch; the smallest node, for fingers
    const float Dwell = .05f, Hasty = 700;          // the mouse chooses a node after so many seconds on it, unless it is faster than so many units a second
    const float Wait = .42f, Again = .30f;          // a press turns into holding, and holding repeats

    public readonly List<ShellNode> Nodes = new(); public ShellNode Chosen { get; private set; }
    /// <summary>The mouse rests on another node, or somebody taps it.</summary>
    public Action<ShellNode> Choose;
    /// <summary>The chosen node is tapped again, or held. Returns false when there is nothing more to get.</summary>
    public Func<bool> Act;
    /// <summary>A node has hopped onto the spiral. The running light has come past one.</summary>
    public Action<ShellNode> Hopped, Passed;
    /// <summary>The part of the screen that the shell should fill, the closest the camera goes by itself, the smallest scale of a price, and the size of one pixel.</summary>
    public Rect Room = new(0, 0, 800, 800); public float Closest = 200, Label = 1, Pixel = 1;

    readonly VisualElement world = Ui.Box("sh-world"); readonly ShellNight night = new(); readonly ShellFloor floor = new(); readonly ShellWall wall = new();
    readonly ShellRing ring = new(); readonly ShellDust dust = new(); readonly ShellRun run = new(); readonly float[] lamps = new float[ShellSpiral.Count];
    Spring x = new(0), y = new(0), zoom = new(100), grown = new(-8), reach = new(-2); Vector2 aim; float wantZoom = 100, wantGrown = 5, wantReach = -2;
    float drawn = -1, drawnGrown = -99, time, wind = 1, hush, swing; int passed, purse; bool relight;

    public float Zoom => zoom.X;
    /// <summary>It hangs on a finger or on the mouse right now.</summary>
    public bool Dragging => dragging;
    /// <summary>The player has moved the picture. It comes back by itself when something new appears.</summary>
    public bool Free { get; private set; }

    public ShellStage(IReadOnlyList<Node> nodes)
    {
        AddToClassList("sh-stage"); this.Solid(); var halos = Ui.Box("sh-world"); Add(world.With(night, floor, run, halos, wall, dust, ring));
        foreach (var n in nodes) { var e = new ShellNode(n); Nodes.Add(e); halos.Add(e.Halo); world.Add(e.Root); }
        RegisterCallback<PointerDownEvent>(Down); RegisterCallback<PointerMoveEvent>(Move); RegisterCallback<PointerLeaveEvent>(e => over = null);
        RegisterCallback<PointerUpEvent>(e => Up(e.pointerId, true)); RegisterCallback<PointerCancelEvent>(e => Up(e.pointerId, false));
        RegisterCallback<WheelEvent>(e => { Closer(Mathf.Exp(-Mathf.Clamp(e.delta.y, -3, 3) * .07f), e.localMousePosition); e.StopPropagation(); });
    }

    // ---- camera ---------------------------------------------------------------------------------

    /// <summary>Where the camera looks, in node widths from the centre of the spiral.</summary>
    Vector2 Eye { get => new(x.X, y.X); set { x = new(value.x); y = new(value.y); aim = value; } }
    /// <summary>The zoom that shows the whole shell as far as it has grown.</summary>
    float Fit { get { var box = ShellSpiral.Box(wantGrown); return Mathf.Min(Closest, Mathf.Min(Room.width / box.width, Room.height / box.height)); } }
    float Farthest => Mathf.Max(Tight, Fit);

    /// <summary>Looks at the whole shell. Where that would make the nodes too small, at the part that matters now.</summary>
    public void Frame(bool now) { Free = false; wantZoom = Farthest; aim = Keep(Heart(), wantZoom); if (now) { Eye = aim; zoom = new(wantZoom); } }

    /// <summary>The chosen node, or the middle of everything he can afford.</summary>
    Vector2 Heart()
    {
        if (Chosen != null) return Chosen.Spot; Vector2 sum = Vector2.zero; int n = 0; foreach (var e in Nodes) if (e.Can) { sum += e.Spot; n++; }
        return n > 0 ? sum / n : ShellSpiral.Box(wantGrown).center;
    }

    /// <summary>The nearest place for the camera at which no part of the room stays empty.</summary>
    Vector2 Keep(Vector2 at, float zoom)
    {
        var box = ShellSpiral.Box(wantGrown); float w = Mathf.Max(0, box.width - Room.width / zoom) / 2, h = Mathf.Max(0, box.height - Room.height / zoom) / 2;
        return new(Mathf.Clamp(at.x, box.center.x - w, box.center.x + w), Mathf.Clamp(at.y, box.center.y - h, box.center.y + h));
    }

    /// <summary>The place in the shell that is under this point of the screen.</summary>
    Vector2 Under(Vector2 p) => Eye + (p - Room.center) / zoom.X;

    /// <summary>The middle of a node, in the units of the sheet.</summary>
    public Vector2 On(ShellNode n) => Room.center + (n.Spot - Eye) * zoom.X;
    public Vector2 Centre => Room.center - Eye * zoom.X;

    /// <summary>Where a node is on the panel, for the ring that goes from one to the next.</summary>
    public Rect Place(ShellNode n) { var p = On(n); float r = n.Shown ? n.Radius : 0; return this.LocalToWorld(new Rect(p.x - r, p.y - r, r * 2, r * 2)); }
    /// <summary>The camera goes along when somebody walks from node to node.</summary>
    public void Follow() { if (Chosen != null) aim = Keep(Chosen.Spot, wantZoom); }
    /// <summary>The right stick: closer or farther, around the chosen node.</summary>
    public void Lean(float by) { Closer(Mathf.Exp(by), Chosen != null ? On(Chosen) : Room.center); Follow(); }

    /// <summary>The mouse wheel: closer or farther, around the point under the mouse.</summary>
    void Closer(float factor, Vector2 at)
    {
        float next = Mathf.Clamp(wantZoom * factor, Farthest, Mathf.Max(Farthest * 1.7f, 150)); if (factor < 1 && next <= Farthest * 1.01f) { Frame(false); return; }
        Free = true; wantZoom = next; aim = Keep(Under(at) - (at - Room.center) / next, next);
    }

    /// <summary>The whole picture jumps towards the player and back.</summary>
    public void Kick() => zoom.V += zoom.X * .9f;

    // ---- growing --------------------------------------------------------------------------------

    /// <summary>Lets the shell grow just past the last node in sight, and never less than the first turn. New nodes hop in, one after the other.</summary>
    public void Grow()
    {
        int far = 0; bool news = false; foreach (var n in Nodes) if (n.Data.State != NodeState.Hidden) { far = n.Index; news |= !n.Due; n.Due = true; }
        wantGrown = Mathf.Max(5.5f, far + (far == ShellSpiral.Count - 1 ? .72f : .95f)); hush = .12f; if (news || !Free) Frame(false);
    }

    /// <summary>Winds the shell out from its centre while the camera steps back.</summary>
    public void Wind() { wind = 0; grown = new(-8); Frame(true); }
    /// <summary>Everything is there at once.</summary>
    public void Finish() { wind = 1; grown = new(wantGrown); Frame(true); foreach (var n in Nodes) if (n.Due) n.Show(false); }

    /// <summary>Works out again what every node looks like and how much light it gives.</summary>
    public void Shine(int patience, bool now)
    {
        purse = patience; foreach (var n in Nodes) { Light(n); if (now) floor.Lamps[n.Index] = lamps[n.Index]; }
        if (now) reach = new(wantReach); relight = true;
    }

    void Light(ShellNode n) { n.Look(purse); bool owned = n.Data.Level > 0; lamps[n.Index] = !owned ? 0 : n.Data.Finished ? 1 : .80f; if (owned) wantReach = Mathf.Max(wantReach, n.Index); }

    /// <summary>The whole shell goes dark. The next running light wakes it again, node by node.</summary>
    public void Darken() { run.Land(); foreach (var n in Nodes) { n.Sleep(); lamps[n.Index] = 0; } wantReach = -2; Frame(false); }

    /// <summary>A light runs from the centre to this node, and every medallion it passes hops a little.</summary>
    public void Send(ShellNode to, float seconds, float strength, float swing, Action landed) { run.Send(to.Index, seconds, strength, landed); passed = -1; this.swing = swing; }

    public void Pick(ShellNode n) => Chosen = n;

    // ---- every frame ----------------------------------------------------------------------------

    public void Step(float dt)
    {
        time += dt; Hold(dt); if (wind < 1) Unwind(dt); else Glide(dt); Hop(dt); Draw(dt); world.style.translate = new Translate(Centre.x, Centre.y);
        foreach (var n in Nodes) n.Step(dt, time, n == Chosen); ring.Step(Chosen is { Shown: true } ? Chosen : null, zoom.X, time, dt); dust.Room = Room.size; dust.Step(dt); Run(dt);
    }

    void Unwind(float dt)
    {
        wind = Mathf.Min(1, wind + dt / 1.2f); float k = Feel.Smooth(wind), near = Mathf.Max(wantZoom * 1.5f, 130); var to = aim;
        grown = new(Mathf.Lerp(-8, wantGrown, k)); zoom = new(Mathf.Lerp(near, wantZoom, k)); Eye = to * k; aim = to;
    }

    void Glide(float dt) { if (!dragging) { x.To(aim.x, 1, 1, dt); y.To(aim.y, 1, 1, dt); } zoom.To(wantZoom, 1, 1, dt); grown.To(wantGrown, .85f, 1, dt); }

    void Hop(float dt)
    {
        hush -= dt; foreach (var n in Nodes) if (n.Due && !n.Shown && (wind < 1 || hush <= 0) && grown.X >= Mathf.Min(n.Index + .45f, wantGrown - .05f)) { n.Show(true); hush = .12f; Hopped?.Invoke(n); }
    }

    void Run(float dt)
    {
        if (!run.On) return; run.Zoom = zoom.X; run.Step(dt); int now = run.On ? (int)run.Head : -1;
        for (; passed < now; passed++) { var n = Nodes[passed + 1]; if (n.Shown) { Light(n); n.Flash(swing); Passed?.Invoke(n); } }
    }

    /// <summary>The big drawings are made again only while the zoom, the length or a lamp changes.</summary>
    void Draw(float dt)
    {
        reach.To(wantReach, 1.2f, 1, dt); for (int i = 0; i < lamps.Length; i++) if (Mathf.Abs(floor.Lamps[i] - lamps[i]) > .004f) { floor.Lamps[i] = Feel.Ease(floor.Lamps[i], lamps[i], 9, dt); relight = true; }
        bool zoomed = Mathf.Abs(zoom.X - drawn) > drawn * .0004f, grew = Mathf.Abs(grown.X - drawnGrown) > .002f; if (!zoomed && !grew && !relight && Mathf.Abs(reach.X - floor.Reach) < .004f) return;
        floor.Reach = reach.X; Renew(floor); if (zoomed || grew) { Renew(night); Renew(wall); } if (zoomed) foreach (var n in Nodes) n.Put(zoom.X, Least, Label);
        drawn = zoom.X; drawnGrown = grown.X; relight = false;
        void Renew(ShellLayer l) { l.Zoom = zoom.X; l.Grown = grown.X; l.Pixel = Pixel; l.MarkDirtyRepaint(); }
    }

    // ---- hands ----------------------------------------------------------------------------------

    ShellNode under, over; int finger = -1, other = -1; Vector2 start, at, second, speed; float held, rest, apart; bool dragging, repeated, fresh;

    ShellNode At(Vector2 p)
    {
        ShellNode best = null; float near = 1; foreach (var n in Nodes) if (n.Shown) { float far = (On(n) - p).magnitude / (Mathf.Max(n.Radius, 22) * 1.12f); if (far < near) { near = far; best = n; } }
        return best;
    }

    void Down(PointerDownEvent e)
    {
        Vector2 p = e.localPosition; this.CapturePointer(e.pointerId);
        // The same finger twice: its release got lost somewhere outside.
        if (finger < 0 || finger == e.pointerId) { Let(); finger = e.pointerId; other = -1; start = at = p; held = 0; speed = Vector2.zero; dragging = repeated = false; under = At(p); if (under != null) under.Held = true; }
        else if (other < 0) { other = e.pointerId; second = p; apart = Mathf.Max(20, (second - at).magnitude); Let(); dragging = true; }
    }

    void Move(PointerMoveEvent e)
    {
        Vector2 p = e.localPosition; if (e.pointerId != finger && e.pointerId != other) { if (finger < 0 && e.pointerType == UnityEngine.UIElements.PointerType.mouse) Roam(p); return; }
        bool two = other >= 0; var before = two ? (at + second) / 2 : at;
        if (e.pointerId == other) second = p; else { if (!two) speed = Vector2.Lerp(speed, (p - at) / Mathf.Max(.004f, Time.deltaTime), .4f); at = p; }
        if (!dragging) { if ((p - start).magnitude < 10) return; dragging = true; Let(); }
        var now = two ? (at + second) / 2 : at; Pull(now - before); if (two) { float wide = Mathf.Max(20, (second - at).magnitude); Pinch(wide / apart, now); apart = wide; }
    }

    /// <summary>The mouse chooses by resting on a node for a moment, so that it can cross others on its way to the card.</summary>
    void Roam(Vector2 p) { var n = At(p); if (n != over || (p - at).magnitude > Hasty * Time.deltaTime) rest = 0; over = n; at = p; fresh = true; }

    void Up(int id, bool here)
    {
        if (id != finger && id != other) return; this.ReleasePointer(id);
        if (id == other) { other = -1; return; }
        if (other >= 0) { finger = other; at = second; other = -1; return; }
        var n = under; Let(); finger = -1; if (dragging) { dragging = false; Throw(); } else if (here && n != null && !repeated) Tap(n);
    }

    /// <summary>The first tap shows a node, the next one grows it. False when there is nothing more to do with it.</summary>
    bool Tap(ShellNode n) { if (n == Chosen) return Act != null && Act(); Choose?.Invoke(n); return false; }

    void Let() { if (under != null) under.Held = false; under = null; }

    void Hold(float dt)
    {
        if (finger < 0 && fresh && over != null && over != Chosen && (rest += dt) > Dwell) { fresh = false; if (wind >= 1) Choose?.Invoke(over); }
        if (under != null && (held += dt) > Wait) { held -= Again; repeated = true; if (!Tap(under)) Let(); }
    }

    /// <summary>Past the edge the picture follows only reluctantly.</summary>
    void Pull(Vector2 by) { by /= zoom.X; var want = Eye - by; float slack = (want - Keep(want, zoom.X)).magnitude * zoom.X; Eye -= by * (slack > 1 ? Mathf.Clamp01(1 - slack / 120) * .55f : 1); }

    void Pinch(float factor, Vector2 around)
    {
        float next = Mathf.Clamp(zoom.X * factor, Farthest * .85f, Mathf.Max(Farthest * 1.8f, 160)); var pin = Under(around); zoom = new(next); wantZoom = next; Eye = pin - (around - Room.center) / next;
    }

    /// <summary>After letting go: rolls on for a moment, then comes to rest where there is something to see.</summary>
    void Throw()
    {
        wantZoom = Mathf.Max(Farthest, wantZoom); Free = wantZoom > Farthest * 1.02f || Tight > Fit; aim = Keep(Eye - speed * .16f / zoom.X, wantZoom); x.V = -speed.x / zoom.X; y.V = -speed.y / zoom.X;
    }
}
