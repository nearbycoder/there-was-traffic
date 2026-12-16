using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>A place in the interface where the ring can stop. Everything that can be tapped is one by itself: see Ui.Tap.</summary>
public sealed class Stop
{
    public VisualElement At;
    /// <summary>What the button does here.</summary>
    public Action Tap;
    /// <summary>Instead of Tap, for what goes on while the button is held: it goes down (true) and up again.</summary>
    public Action<bool> Hold;
    /// <summary>The ring has come (true) or gone on.</summary>
    public Action<bool> Look;
    /// <summary>Left (-1) and right (1) change something here instead of leading away. False when there is nothing more on that side.</summary>
    public Func<int, bool> Turn;
    /// <summary>It shows by itself that it is chosen and needs no ring.</summary>
    public bool Bare;
    /// <summary>The symbol at the corner of the ring.</summary>
    public string Sign = "pad_a";
    /// <summary>Where it is on the panel, for things that are not where their element is.</summary>
    public Func<Rect> Place;
    /// <summary>The list it is part of, if that one can slide.</summary>
    public ScrollView List;

    public Rect Area => Place != null ? Place() : At.worldBound;
}

/// <summary>
/// Takes the place of the pointer in the menus, for the controller and the arrow keys: a ring that goes from button to button. It finds its
/// way by where things are on the screen, so nobody has to tell it an order.
/// </summary>
public sealed class Ring : VisualElement
{
    readonly Board board; readonly List<Stop> stops = new(); readonly VisualElement line, sign; string signed;
    Sheet sheet; Stop came, shown; Vector2Int cameBy; Rect last; bool holding, sliding; ScrollView list; float time, alpha, wide, high, seek, thick = 1; int waited;
    Spring x = new(0), y = new(0), w = new(0), h = new(0), shift = new(0), lift = new(0);

    /// <summary>Where the ring is, or null.</summary>
    public Stop On { get; private set; }

    public Ring(Board board) { this.board = board; pickingMode = PickingMode.Ignore; this.Css("ring"); Add(line = Ui.Box("ring-line")); Add(sign = Ui.Box("pic ring-sign")); line.generateVisualContent += Draw; line.usageHints = sign.usageHints = UsageHints.DynamicTransform; this.Visible(false); }

    Hands Hands => board.App.Hands;

    // ---- every frame ----------------------------------------------------------------------------

    public void Step(float dt)
    {
        time += dt; if (board.Open != sheet) { Restart(); sheet = board.Open; list = sheet?.Root.Q<ScrollView>(); }
        if (sheet == null || !Hands.Steers || sheet.Steer(Hands)) Go(null); else Lead(dt);
        Show(sheet == null ? board.Shop.Choice : On is { Bare: false } ? On : null, dt);
    }

    void Lead(float dt)
    {
        // Where there is nothing to go to, it only looks again now and then.
        if (On == null || !Here(On)) { if ((seek -= dt) > 0) return; Begin(); if (On == null && stops.Count == 0) seek = .15f; }
        if (On == null) return; last = On.Area;
        if (holding && !Hands.OkHeld) { holding = false; On.Hold(false); }
        if (Hands.Way != default) Walk(Hands.Way);
        if (Hands.Ok) { Press(); return; }
        // The right stick slides a list. The ring stays in the part of it that can be seen.
        float slide = Hands.Pad.Look.y; if (Mathf.Abs(slide) > .1f && list != null) { var at = list.scrollOffset; list.scrollOffset = new(at.x, Mathf.Clamp(at.y - slide * 1100 * dt, 0, Mathf.Max(0, list.verticalScroller.highValue))); Stay(); sliding = false; }
        if (sliding && On?.List != null) sliding = !Reveal(On.List, On.Area, dt);
    }

    void Press()
    {
        if (Hands.Grip == Grip.Pad) Buzz.Play(Buzz.Kind.Tick); var now = On; if (now.Hold != null) { holding = true; now.Hold(true); return; }
        var e = now.At; e.AddToClassList("down"); e.schedule.Execute(() => e.RemoveFromClassList("down")).StartingIn(110); now.Tap?.Invoke();
    }

    void Walk(Vector2Int way)
    {
        // At the end of a bar the ring only moves on when the direction is pressed once more.
        if (way.x != 0 && On.Turn != null) { if (On.Turn(way.x)) return; if (!Hands.Fresh) { Bump(way); return; } }
        var next = Next(way); if (next == null) { Bump(way); return; } var from = On; Go(next); came = from; cameBy = way; Sound.Play("hover", .34f, Feel.Rnd(.97f, 1.05f), 0, .02f);
    }

    /// <summary>Goes to whatever is nearest in the list when the place it was on has been slid away from under it.</summary>
    void Stay()
    {
        var window = list.contentViewport.worldBound; if (On.List != list || window.Contains(On.Area.center)) return; stops.Clear(); sheet.Stops(stops); Stop best = null; float least = float.MaxValue;
        foreach (var s in stops) if (s.List == list && window.Contains(s.Area.center) && (s.Area.center - On.Area.center).sqrMagnitude is var far && far < least) { least = far; best = s; }
        if (best != null) Go(best);
    }

    /// <summary>There is nothing that way.</summary>
    void Bump(Vector2Int way) { shift.V += way.x * 150; lift.V -= way.y * 150; }

    /// <summary>Back to where the sheet wants it to begin, because it shows something else now.</summary>
    public void Restart() { Go(null); came = null; last = default; seek = 0; }

    /// <summary>Puts the ring somewhere, or takes it away.</summary>
    public void Go(Stop to)
    {
        if (to == On) return; came = null; if (holding) { holding = false; On.Hold(false); } var was = On; On = to; was?.Look?.Invoke(false); sliding = to != null; to?.Look?.Invoke(true);
    }

    // ---- finding the way ----------------------------------------------------------------------------

    /// <summary>Where the sheet wants it to begin. If the thing it was on has gone: to whatever is nearest.</summary>
    void Begin()
    {
        stops.Clear(); sheet.Stops(stops); Stop best = null; came = null; var first = sheet.First?.userData as Stop;
        // What has only just been shown has no place yet: that takes a frame or two.
        if (first != null && last.width <= 0 && !stops.Contains(first) && waited++ < 6) return; waited = 0;
        if (last.width > 0) { float least = float.MaxValue; foreach (var s in stops) { float far = (s.Area.center - last.center).sqrMagnitude; if (far < least) { least = far; best = s; } } }
        else best = first != null && stops.Contains(first) ? first : stops.Count > 0 ? stops[0] : null;
        Go(best);
    }

    Stop Next(Vector2Int way)
    {
        stops.Clear(); sheet.Stops(stops);
        if (way == -cameBy && came != null && stops.Contains(came) && Far(On.Area, came.Area, new Vector2(way.x, -way.y)) < float.MaxValue) return came;
        return Next(On, stops, way);
    }

    /// <summary>Which of these places comes next if one goes this way, up being positive. Null when there is nothing.</summary>
    public static Stop Next(Stop on, List<Stop> stops, Vector2Int way)
    {
        // Inside a list first. From outside, only what can be seen of one.
        Stop best = null; float least = float.MaxValue; var from = on.Area; var to = new Vector2(way.x, -way.y);
        for (int round = on.List != null ? 0 : 1; round < 2 && best == null; round++) foreach (var s in stops)
        {
            if (s == on || (round == 0) != (s.List != null && s.List == on.List)) continue; var area = s.Area; if (round == 1 && s.List != null && !s.List.contentViewport.worldBound.Contains(area.center)) continue;
            float far = Far(from, area, to); if (far < least) { least = far; best = s; }
        }
        return best;
    }

    /// <summary>How far it is from one place to another if one goes this way, or MaxValue if it does not lie there. What lies straight ahead is nearer than what lies to the side.</summary>
    public static float Far(Rect from, Rect to, Vector2 way)
    {
        bool flat = way.x != 0; Vector2 d = to.center - from.center; if (Vector2.Dot(d, way) < 3) return float.MaxValue;
        float ahead = flat ? way.x > 0 ? to.xMin - from.xMax : from.xMin - to.xMax : way.y > 0 ? to.yMin - from.yMax : from.yMin - to.yMax, thin = flat ? Mathf.Min(from.width, to.width) : Mathf.Min(from.height, to.height);
        // They may overlap a little, as crooked things do.
        if (ahead < -.55f * thin) return float.MaxValue;
        float aside = flat ? Mathf.Max(to.yMin - from.yMax, from.yMin - to.yMax) : Mathf.Max(to.xMin - from.xMax, from.xMin - to.xMax), off = Mathf.Abs(flat ? d.y : d.x);
        return Mathf.Max(0, ahead) + Mathf.Max(0, aside) * 2.4f + off * .35f;
    }

    /// <summary>Everything in a sheet where the ring can stop. What has been moved off the screen does not count, unless a list can bring it back.</summary>
    public static void Gather(VisualElement root, List<Stop> into) => Gather(root, into, null, root.worldBound);

    static void Gather(VisualElement root, List<Stop> into, ScrollView list, Rect screen)
    {
        foreach (var e in root.hierarchy.Children())
        {
            if (!There(e)) continue;
            if (e.userData is Stop s) { var area = s.Area; if (area.width > 6 && area.height > 6 && (list != null || screen.Contains(area.center))) { s.List = list; into.Add(s); } }
            Gather(e, into, e as ScrollView ?? list, screen);
        }
    }

    static bool There(VisualElement e) { var s = e.resolvedStyle; return s.display != DisplayStyle.None && s.visibility != Visibility.Hidden && s.opacity > .25f && e.enabledSelf; }
    bool Here(Stop s) { for (var e = s.At; e != sheet.Root; e = e.hierarchy.parent) if (e == null || !There(e)) return false; return s.Area.width > 6; }

    /// <summary>Slides a list a little closer to showing this place, with some room around it. True when it does.</summary>
    public static bool Reveal(ScrollView list, Rect place, float dt)
    {
        bool flat = list.mode == ScrollViewMode.Horizontal; var window = list.contentViewport.worldBound; float size = flat ? window.width : window.height, real = flat ? list.contentViewport.layout.width : list.contentViewport.layout.height; if (!(size > 1) || !(real > 1)) return false;
        float room = Mathf.Min(size * .16f, 46), before = flat ? place.xMin - window.xMin : place.yMin - window.yMin, after = flat ? place.xMax - window.xMax : place.yMax - window.yMax, by = before < room ? before - room : after > -room ? Mathf.Min(after + room, before - room) : 0;
        var at = list.scrollOffset; float now = flat ? at.x : at.y, most = Mathf.Max(0, flat ? list.horizontalScroller.highValue : list.verticalScroller.highValue), goal = Mathf.Clamp(now + by * real / size, 0, most); if (Mathf.Abs(goal - now) < .6f) return true;
        now = Mathf.Lerp(goal, now, Mathf.Exp(-15 * dt)); list.scrollOffset = flat ? new(now, at.y) : new(at.x, now); return false;
    }

    // ---- what it looks like -----------------------------------------------------------------------------

    void Show(Stop on, float dt)
    {
        alpha = Mathf.MoveTowards(alpha, on != null ? 1 : 0, dt * (on != null ? 9 : 12)); this.Visible(alpha > 0); if (alpha <= 0) { shown = null; return; }
        style.opacity = alpha; shift.To(0, 4.5f, .3f, dt); lift.To(0, 4.5f, .3f, dt);
        if (on != null)
        {
            var r = board.Root.WorldToLocal(on.Area); if (float.IsNaN(r.x) || float.IsNaN(r.width)) return;
            if (shown == null) { x = new(r.center.x); y = new(r.center.y); w = new(r.width * 1.18f); h = new(r.height * 1.18f); } shown = on;
            x.To(r.center.x, 5, .68f, dt); y.To(r.center.y, 5, .68f, dt); w.To(r.width, 4.6f, .52f, dt); h.To(r.height, 4.6f, .52f, dt);
            string name = Hands.Grip == Grip.Pad ? on.Sign : null; if (name != signed) { signed = name; Ui.Show(sign, name); }
        }
        // On a phone everything stands closer together, so it is thinner there. The symbol at its corner never leaves the screen.
        bool small = board.Tall || board.Low; float edge = small ? 16 : 21, right = Mathf.Min(x.X + shift.X + w.X / 2, board.Width - edge + 5), bottom = Mathf.Min(y.X + lift.X + h.X / 2, board.Height - edge);
        float hop = 1 + .10f * Mathf.Abs(Mathf.Sin(time * 3.4f)) * (on?.Turn != null ? 0 : 1); sign.style.translate = new Translate(right, bottom); sign.style.scale = new Scale(Vector2.one * hop);
        // It is only drawn when its size changes. To move and to breathe it is shifted and stretched, which costs next to nothing.
        thick = small ? .65f : 1; float a = Mathf.Max(8, w.X) / 2 + 4 * thick, b = Mathf.Max(8, h.X) / 2 + 4 * thick, breath = 1.2f * thick * Mathf.Sin(time * 4.2f); if (Mathf.Abs(a - wide) + Mathf.Abs(b - high) > .05f) { wide = a; high = b; line.MarkDirtyRepaint(); }
        line.style.translate = new Translate(x.X + shift.X, y.X + lift.X); line.style.scale = new Scale(new Vector2(1 + breath / wide, 1 + breath / high));
    }

    void Draw(MeshGenerationContext c)
    {
        float corner = Mathf.Min(6 + 14 * thick, Mathf.Min(wide, high));
        var p = c.painter2D; p.lineJoin = LineJoin.Round; Line(Paint.Ink, 10.5f * thick); Line(Feel.Hex(0xffce2e), 5 * thick);
        void Line(Color color, float width)
        {
            p.strokeColor = color; p.lineWidth = width; p.BeginPath(); float l = -wide, r = wide, t = -high, b = high; p.MoveTo(new(l + corner, t));
            p.ArcTo(new(r, t), new(r, b), corner); p.ArcTo(new(r, b), new(l, b), corner); p.ArcTo(new(l, b), new(l, t), corner); p.ArcTo(new(l, t), new(r, t), corner); p.ClosePath(); p.Stroke();
        }
    }
}
