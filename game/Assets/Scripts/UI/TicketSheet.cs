using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>
/// All citations, on a windscreen. Otto has no car, so his tickets are on somebody else's, and that somebody is sitting behind them. The earned
/// ones are yellow, the others are carbon copies that say what they are for. What is new gets slapped on while one looks.
/// </summary>
public sealed class TicketSheet : Sheet
{
    const float LookEvery = .3f, SweepTime = 1.25f;
    /// <summary>Where the save remembers the citations that were on the glass the last time: "c_press1,c_open1".</summary>
    const string Seen = "citations.seen";
    // What the driver answers to a knock on the glass.
    static readonly string[] answers = { "I'm just parked here.", "Wrong car.", "Is this about the snail?" };

    readonly TicketCar car = new(); readonly TicketSlip[] slips = new TicketSlip[Content.Citations.Length]; readonly List<TicketSlip> order = new(); readonly Queue<TicketSlip> fresh = new(); readonly VisualElement[] wipers = new VisualElement[2];
    VisualElement whole, glass, pane, plate, bubble, knock; ScrollView view; LostClerk driver; LostCanvas street, inside, front, body; Label many, worth, what, says;
    int shown, stamps, row, knocks; float age, look, next = .55f, pause, sweep = -1, startled, asideFor; string aside;

    public override void Build()
    {
        Root.Solid().Css("tickets").styleSheets.Add(Resources.Load<StyleSheet>("UI/tickets"));
        view = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic, mouseWheelScrollSize = 60 };
        view.Css("ticket-view").Add(pane = Ui.Box("ticket-pane", knock = Ui.Box("ticket-knock").Solid())); Ui.Tap(knock, Knock, null); knock.userData = null;
        for (int i = 0; i < slips.Length; i++) pane.Add((slips[i] = new TicketSlip(i, Game, Tap)).Root);
        for (int i = 0; i < wipers.Length; i++) { wipers[i] = new LostCanvas("ticket-wiper", car.Wiper).Solid(); Ui.Tap(wipers[i], Sweep, null); wipers[i].userData = null; }
        plate = Ui.Box("ticket-plate", new LostCanvas("ticket-fill", TicketCar.Plate), Ui.Pic("nd_whorl", "ticket-plate-snail"), many = Ui.Text("", "h ticket-plate-many"), Ui.Box("ticket-plate-dot"), worth = Ui.Text("", "h ticket-plate-worth"), what = Ui.Text("", "ticket-plate-what"));
        bubble = Ui.Box("ticket-bubble", Ui.Box("ticket-bubble-back").Frame("fr_her"), says = Ui.Text("", "ticket-bubble-text"));
        glass = Ui.Box("ticket-glass", inside = new LostCanvas("ticket-layer", car.Inside), driver = new LostClerk("dog", "ticket-driver"), front = new LostCanvas("ticket-layer", car.Front), bubble); driver.pickingMode = PickingMode.Ignore;
        Root.Add(street = new LostCanvas("ticket-layer", car.Street)); Root.Add(whole = Ui.Box("ticket-car", glass, view, body = new LostCanvas("ticket-layer", car.Body), wipers[0], wipers[1], Ui.Box("ticket-title", Ui.Pic("ic_citation", "ticket-title-icon"), Ui.Text("Citations", "h ticket-title-name")).Frame("fr_card"), Ui.Box("ticket-plate-place", plate)));
        Root.Add(Cross("ticket-cross"));
    }

    public override VisualElement First => order.Count > 0 ? order[0].Root : null;

    /// <summary>Y is for the wipers.</summary>
    public override bool Steer(Hands hands) { if (hands.Pad.Began(PadKey.Y)) Sweep(); return false; }

    public override void Refresh()
    {
        Board.Resized -= Lay; Board.Resized += Lay; Toasts.Unseen = 0; Game.S.Extra.TryGetValue(Seen, out var seen); var before = new HashSet<string>((seen ?? "").Split(',')); order.Clear(); fresh.Clear(); shown = 0;
        foreach (var s in slips)
        {
            s.Refresh(Game); if (!Game.HasCitation(s.Index)) continue;
            if (before.Contains(Content.Citations[s.Index].Id)) { s.Stick(); shown++; } else fresh.Enqueue(s);
        }
        // New ones first, then the earned ones, then the goals, the nearest first.
        order.AddRange(fresh); foreach (var s in slips) if (s.Stuck) order.Add(s); var goals = new List<TicketSlip>(); foreach (var s in slips) if (!order.Contains(s)) goals.Add(s);
        goals.Sort((a, b) => a.Share != b.Share ? b.Share.CompareTo(a.Share) : a.Index.CompareTo(b.Index)); order.AddRange(goals);
        row = fresh.Count; pause = Mathf.Clamp(1.8f / Mathf.Max(1, row), .07f, .22f); Remember(); Count(); Lay();
    }

    public override void Closed() => Board.Resized -= Lay;

    void Remember() { var ids = new List<string>(); foreach (var s in slips) if (Game.HasCitation(s.Index)) ids.Add(Content.Citations[s.Index].Id); Game.S.Extra[Seen] = string.Join(",", ids); }

    void Count() { many.Say($"{shown} of {slips.Length}"); worth.Say("+" + Num.Percent(shown * Balance.CitationWorth)); }

    // ---- the car ------------------------------------------------------------------------------

    static void Put(VisualElement e, float x, float y, float w, float h) { e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h; }

    /// <summary>Builds the car around the glass, for this size of screen, and puts the tickets on it.</summary>
    void Lay()
    {
        float w = Board.Width, h = Board.Height; bool tall = Board.Tall, low = Board.Low;
        float side = tall ? 13 : low ? 46 : 64, top = tall ? 84 : low ? 58 : 122, foot = tall ? 148 : low ? 54 : 114; var g = new Rect(side, top, w - side * 2, h - top - foot);
        car.Lay(w, h); car.Glass = g; car.Lean = tall ? 5 : low ? 16 : 62; car.Pillar = tall ? 20 : low ? 20 : 34; car.Roof = tall ? 18 : low ? 18 : 36; car.Detail = tall ? .62f : low ? .5f : 1;

        // As many tickets side by side as it takes to give them their own shape, about twice as wide as high.
        float gap = tall ? 4 : 5, room = g.width - car.Lean * 2 - (tall ? 8 : 20), from = (g.width - room) / 2, over = low ? 8 : 12; int Rows(int n) => Mathf.CeilToInt(slips.Length / (float)n); float High(int n) => tall ? 110 : low ? 96 : Mathf.Clamp((g.height - over) / Rows(n), 128, 152);
        int across = tall && room > 328 ? 2 : 1; if (!tall) for (int n = 2; n * (low ? 186 : 262) <= room; n++) if (Off(n) < Off(across)) across = n; float Off(int n) => Mathf.Abs(room / n / High(n) - 2.05f);
        int rows = Rows(across); float step = room / across, high = High(across); Root.EnableInClassList("ticket-big", high > 140);
        // When there are more than fit, the next row has to look out from below, or nobody knows that it is there.
        float seen = (g.height - over) / high, whole = Mathf.Floor(seen); if (seen < rows - .01f) high = (g.height - over) / (whole + Mathf.Clamp(seen - whole, .25f, .75f));
        for (int i = 0; i < order.Count; i++) Put(order[i].Root, from + i % across * step + gap / 2, over + i / across * high + (Feel.Hash(order[i].Index + 3) - .5f) * 5, step - gap, high - gap);
        // Where the tickets end one can see who has to sit behind them.
        float big = tall ? 100 : low ? 74 : 108, up = big * .28f, end = over + rows * high + (tall ? 18 : low ? 12 : 10); bool gone = slips.Length % across != 0 && across > 2; car.Driver = new Rect(g.xMax - car.Lean - big * 1.5f, g.yMax - big - up, big * 1.1f, big);
        float length = Mathf.Max(g.height, gone ? end : end + big + up + 10); Put(view, g.x, g.y, g.width, g.height); pane.style.height = length; Put(driver, car.Driver.x, car.Driver.y, car.Driver.width, car.Driver.height); Put(knock, car.Driver.x - g.x - 24, length - big - up, big * 1.5f, big + up);
        bubble.style.right = w - car.Driver.x - 4; bubble.style.top = car.Driver.y + (tall ? 2 : low ? 4 : 14);

        float thick = tall ? 30 : low ? 24 : 40, arm = g.width * .42f; for (int i = 0; i < wipers.Length; i++) { Put(wipers[i], g.x + g.width * (i == 0 ? .475f : .93f) - arm, g.yMax + 8 * car.Detail - thick / 2, arm, thick); wipers[i].style.transformOrigin = new TransformOrigin(arm - thick / 2, thick / 2); } Turn(0);
        what.Say(low ? "cargo value, for ever" : "cargo value,\nfor ever"); street.Again(); inside.Again(); front.Again(); body.Again();
    }

    void Turn(float angle) { foreach (var x in wipers) x.style.rotate = new Rotate(1.6f + angle); }

    // ---- what happens -------------------------------------------------------------------------

    void Tap(TicketSlip s) { s.Knock(s.Stuck ? .6f : .35f, Feel.Any(-.4f, .4f)); Sound.Play("tab", .45f, s.Stuck ? Feel.Rnd(1.05f, 1.15f) : Feel.Rnd(.85f, .92f), 0, .03f); if (s.Stuck) Board.Glitter.Burst("fx_star", Board.Glitter.From(s.Root), 4, 320, 18); }

    void Aside(string text, float stay) { aside = text; asideFor = stay; startled = .9f; look = 0; }

    void Knock() { Sound.Play("honk_taxi", .35f, 1, 0, .2f); Aside(answers[knocks++ % answers.Length], 2.2f); Ui.Pop(driver, .5f, Feel.Any(-.3f, .3f)); }

    /// <summary>The wipers do their best. The tickets stay.</summary>
    void Sweep() { if (sweep >= 0) return; sweep = 0; Sound.Play("sweep", .4f, .8f); }

    void Slap(TicketSlip s)
    {
        // Torn off the pad with a whistle, once for a whole row.
        var g = Board.Glitter; s.Refresh(Game); if (fresh.Count == row - 1) Sound.Play("citation", .5f);
        s.Slap(() =>
        {
            Ui.Pop(whole, .035f, Feel.Any(-.02f, .02f)); Sound.Play("land_1", .6f, .9f, 0, .03f); Sound.Play("tab", .4f, .8f, 0, .03f); Aside("Another one?", 1.4f); g.Puff("fx_ring", g.From(s.Root), 60, 520, .28f, Feel.Fade(Paint.Butter, .8f));
        }, () =>
        {
            var at = g.From(s.Stamp); LostTune.Stamp(LostTune.Step(stamps++, row)); g.Burst("fx_star", at, 8, 420, 20);
            g.Fly("fx_star", at, g.From(worth), 32, .5f, () => { shown++; Count(); Ui.Pop(plate, .5f); Ui.Pop(worth, .7f); Sound.Play("cash", .25f, 1, 0, .12f); if (shown == slips.Length) { g.Confetti(g.From(plate), 70, 1100); Sound.Play("cheer", .5f); } });
        });
    }

    public override void Step(float dt)
    {
        age += dt; startled -= dt; asideFor -= dt; driver.Awake = startled > 0;
        if (fresh.Count > 0 && (next -= dt) <= 0) { next += pause; Slap(fresh.Dequeue()); if (fresh.Count == 0) next = .85f; } else if (fresh.Count == 0 && next > 0 && (next -= dt) <= 0) Sweep();
        if ((look -= dt) <= 0) { look = LookEvery; Look(); }
        if (sweep < 0) return;

        // Up and back; whatever the blades pass gets a shove.
        if (sweep < SweepTime / 2 && sweep + dt >= SweepTime / 2) Sound.Play("sweep", .4f, .72f);
        float was = Angle(sweep), now = Angle(sweep += dt); if (sweep >= SweepTime) { sweep = -1; now = 0; } Turn(now); bool up = now > was;
        foreach (var x in wipers)
        {
            Vector2 hinge = x.LocalToWorld(new Vector2(x.resolvedStyle.width - x.resolvedStyle.height / 2, x.resolvedStyle.height / 2)); float reach = (x.resolvedStyle.width - 20) * Board.Root.worldTransform.lossyScale.x;
            foreach (var s in slips) { var way = s.Root.worldBound.center - hinge; float at = Mathf.Atan2(-way.y, -way.x) * Mathf.Rad2Deg; if (way.magnitude < reach && (at > was + 3) != (at > now + 3)) s.Knock(.22f, up ? .55f : -.55f); }
        }
    }

    static float Angle(float time) => 82 * Mathf.Sin(Mathf.PI * Feel.Smooth(time / SweepTime));

    /// <summary>Looks again now and then: something can be earned while the sheet is open, by doing nothing for instance.</summary>
    void Look()
    {
        bool more = false;
        foreach (var s in slips)
        {
            s.Refresh(Game); if (s.Stuck || fresh.Contains(s) || !Game.HasCitation(s.Index)) continue;
            if (fresh.Count == 0) row = stamps = 0; fresh.Enqueue(s); row++; more = true;
        }
        if (more) { next = Mathf.Max(next, .1f); Toasts.Unseen = 0; Remember(); }
        string text = asideFor > 0 ? aside : shown == 0 ? "Nice and clean. For now." : shown == slips.Length ? "I can't see a thing." : "None of these are mine."; if (says.text != text) { says.Say(text); Ui.Pop(says, .5f); } bubble.EnableInClassList("ticket-in", age > .5f && view.verticalScroller.value > view.verticalScroller.highValue - 50);
    }
}
