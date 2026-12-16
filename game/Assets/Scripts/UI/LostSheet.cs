using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>
/// The Lost and Found: the pigeonholes behind the counter of a small office, one bay for every lane. Enough of one thing in a run and it can be
/// claimed for Patience. The traffic goes on behind the sheet, so the shelves are looked at again a few times a second.
/// </summary>
public sealed class LostSheet : Sheet
{
    const float LookEvery = .2f, StampEvery = .14f, RollAfter = .45f;
    /// <summary>Where the save remembers the shutters that have gone up: "012".</summary>
    const string Seen = "lost.open";
    // What the clerk answers to the bell.
    static readonly string[] answers = { "I'm right here.", "Still here.", "One ring is plenty." };

    readonly LostBox[] boxes = new LostBox[Content.ItemCount]; readonly LostBay[] bays = new LostBay[Content.LaneCount]; readonly Queue<LostBox> line = new();
    ScrollView view; VisualElement wall, title, purse, glass, plate, offer, bubble; LostCanvas wood, front, counter; LostTag tag; LostClerk clerk; Label patience, found, sum, says;
    LostBox chosen; int owed, row, hopper, rings; float age, look, hop, next, turn, startled, asideFor; string aside;

    // The carpentry, in units of the wall.
    readonly Rect[] at = new Rect[Content.LaneCount]; float beam, lip, post, crown, foot;

    public override void Build()
    {
        Root.Solid().Css("lost").styleSheets.Add(Resources.Load<StyleSheet>("UI/lost")); Game.S.Extra.TryGetValue(Seen, out var seen);
        view = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic, mouseWheelScrollSize = 60 };
        view.Css("lost-view").Add(wall = Ui.Box("lost-wall", wood = new LostCanvas("lost-fill", Cabinet)));
        for (int i = 0; i < bays.Length; i++) wall.Add((bays[i] = new LostBay(i, i == 0 || seen != null && seen.Contains((char)('0' + i)))).Root);
        for (int i = 0; i < boxes.Length; i++) bays[i / Content.ItemsPerLane].Root.Insert(i % Content.ItemsPerLane, (boxes[i] = new LostBox(i, Tap, Choose)).Root);

        tag = new LostTag(() => { if (chosen != null && chosen.Ready) Claim(chosen); else { tag.Swing(.6f); Sound.Play("tab", .4f, 1, 0, .03f); } }); clerk = new LostClerk("raccoon", "lost-clerk"); var bell = new LostCanvas("lost-bell", Bell).Solid(); Ui.Tap(clerk, () => Ring(clerk), null); clerk.userData = null; Ui.Tap(bell, () => Ring(bell), null);
        bubble = Ui.Box("lost-bubble", says = Ui.Text("", "lost-bubble-text")).Frame("fr_her"); plate = Ui.Box("lost-found", found = Ui.Text("", "h lost-found-text"));
        offer = Ui.Box("lost-offer", Ui.Button("fr_yellow", "lost-all", ClaimAll, Ui.Text("Claim all", "h lost-all-name"), Ui.Box("lost-all-pays", sum = Ui.Text("", "h lost-all-name"), Ui.Pic("ic_patience", "lost-all-glass")), Ui.Glyph("pad_y", "glyph-go")));
        title = Ui.Box("lost-title", Ui.Box("lost-chain lost-chain-a"), Ui.Box("lost-chain lost-chain-b"), Ui.Box("lost-title-card", Ui.Pic("ic_book", "lost-title-icon"), Ui.Text("Lost & Found", "h lost-title-name")).Frame("fr_brown"));
        purse = Ui.Box("lost-purse", glass = Ui.Pic("ic_patience", "lost-purse-glass"), patience = Ui.Text("", "h lost-purse-number")).Frame("fr_pill");
        Root.With(new LostCanvas("lost-room", Wallpaper), view, front = new LostCanvas("lost-front", Front), clerk, bubble, counter = new LostCanvas("lost-desk", Counter), bell, tag.Root, plate, offer, title, purse, Cross("lost-cross"));
    }

    public override VisualElement First => chosen?.Root;

    /// <summary>Y claims everything that can be claimed.</summary>
    public override bool Steer(Hands hands) { if (hands.Pad.Began(PadKey.Y) && (line.Count > 0 || Game.ClaimsReady > 0)) ClaimAll(); return false; }

    public override void Refresh()
    {
        Board.Resized -= Lay; Board.Resized += Lay; Look(); Lay();
        // The tag begins with what can be claimed, or else with what is nearest to it.
        int first = -1; float best = 0; for (int i = 0; i < boxes.Length; i++) { float good = Game.CanClaim(i) ? 4 : !Game.IsFound(i) ? 0 : Game.IsClaimed(i) ? 1 : 2 + Game.Count(i) / (float)Game.Need(i); if (good > best) { best = good; first = i; } }
        if (first >= 0) Choose(boxes[first]); else tag.Show(Game, -1);
    }

    public override void Closed() { Board.Resized -= Lay; while (line.Count > 0) Game.Claim(line.Dequeue().Item); }

    // ---- the room -----------------------------------------------------------------------------

    static void Put(VisualElement e, float x, float y, float w, float h) { e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h; }

    /// <summary>Gives every part of the office its place, for this size of screen.</summary>
    void Lay()
    {
        // On a short screen, a tablet or a small phone, everything is a little tighter.
        float w = Board.Width, h = Board.Height; bool tall = Board.Tall, low = Board.Low, tight = tall ? h < 880 : h < 440; Root.EnableInClassList("lost-tight", tight); Root.EnableInClassList("lost-narrow", tall && w < 420); Root.EnableInClassList("lost-short", !tall && h < 850); Root.EnableInClassList("lost-mute", !tall && h < 786); bool brief = !tall && !low && h < 700; Root.EnableInClassList("lost-brief", brief); Root.EnableInClassList("lost-mini", low && h < 385);
        float top = tall ? 62 : low ? 44 : 84, side = tall ? 0 : low ? 168 : Mathf.Clamp(w * .185f, 236, 310), desk = low ? 0 : tight ? 120 : tall ? 138 : brief ? 72 : 108, edge = tall ? 5 : low ? 6 : 30;
        (post, beam, lip, crown, foot) = low ? (9, 23, 21, 9, 4) : tight ? (9, 24, 23, 10, 54) : tall ? (9, 26, 23, 12, 62) : brief ? (18, 40, 33, 20, 8) : (20, 44, 34, 30, 12); float mid = tall ? 0 : post + 2; int across = tall ? 1 : 2, rows = Content.LaneCount / across;
        float room = h - top - desk, width = w - side - edge * 2, row = Mathf.Max(beam + lip + 48, (room - crown - foot) / rows), bay = (width - post * 2 - mid * (across - 1)) / across, box = bay / Content.ItemsPerLane;
        Root.EnableInClassList("lost-slim", !tall && !low && bay < 340);
        // When the shelves are higher than the room they slide, but the top and the plinth of the cabinet stay.
        float shelves = crown + row * rows; bool slide = shelves + foot > room + 1; float under = slide ? crown / 2 : 0; Put(view, edge, top + under, width, room - under - (slide ? foot : 0));
        wall.style.marginTop = -under; wall.style.height = shelves + (slide ? 2 : foot); Put(front, edge, top, width, room); front.Visible(slide);
        for (int i = 0; i < bays.Length; i++)
        {
            at[i] = new Rect(post + i % across * (bay + mid), crown + i / across * row, bay, row); Put(bays[i].Root, at[i].x, at[i].y, bay, row); Put(bays[i].Shutter, 0, beam, bay, row - beam);
            for (int k = 0; k < Content.ItemsPerLane; k++) Put(boxes[i * Content.ItemsPerLane + k].Root, k * box, beam, box, row - beam);
        }
        wood.Again(); front.Again(); counter.Again(); title.style.left = offer.style.left = tall || low ? StyleKeyword.Null : edge + width / 2; tag.Lay(tall ? w - 12 : 0, tight ? 104 : 120);
        // With little room beside the cabinet the tag is smaller, so that it hides nothing.
        tag.Root.style.scale = tall || low ? StyleKeyword.Null : new Scale(Vector2.one * Mathf.Clamp((side - 130) / 129, .8f, 1));
    }

    void Wallpaper(Painter2D p, Rect r)
    {
        p.fillColor = Feel.Hex(0x2b7a78); p.BeginPath(); p.MoveTo(r.min); p.LineTo(new(r.xMax, r.yMin)); p.LineTo(r.max); p.LineTo(new(r.xMin, r.yMax)); p.Fill();
        for (float x = r.x; x < r.xMax; x += 64) p.Flat(new Rect(x, r.y, 32, r.height), 0, Feel.Hex(0x277270), 1, 0);
        p.Pen(Feel.Hex(0x3b8b86), 2.4f); int n = 0;
        for (float y = r.y + 30; y < r.yMax; y += 74) for (float x = r.x + 16 + n++ % 2 * 32; x < r.xMax; x += 64) { p.BeginPath(); p.Arc(new(x, y), 7, 0, 250); p.Stroke(); p.BeginPath(); p.Arc(new(x + 1, y), 3, 60, 300); p.Stroke(); }
    }

    void Cabinet(Painter2D p, Rect r)
    {
        p.Slab(new Rect(r.x + 4, r.y + crown * .5f, r.width - 8, r.height), 6, LostTimber.Walnut.Shade, LostTimber.Walnut.Shade, 3, 4.6f);
        for (int i = 0; i < at.Length; i++)
        {
            var b = at[i]; p.Board(new Rect(b.x - 2, b.yMax - lip + 2, b.width + 4, lip - 5), LostTimber.Oak, 40 + i, 4, 3, 3); p.Board(new Rect(b.x - 2, b.y + 2, b.width + 4, beam - 5), LostTimber.Walnut, 60 + i, 4, 3, 2.6f);
        }
        float left = r.x + post / 2, right = r.xMax - post / 2; Post(left, 80); Post(right, 81); if (at[1].x > at[0].x) Post((at[0].xMax + at[1].x) / 2, 82);
        Crown(p, r);
        void Post(float x, int seed) => p.Board(new Rect(x - post / 2 + 3, r.y + crown * .6f, post - 6, r.height), LostTimber.Oak, seed, 4, 3, 3);
    }

    void Crown(Painter2D p, Rect r)
    {
        p.Board(new Rect(r.x + 1, r.y + 3, r.width - 2, crown - 6), LostTimber.Pine, 90, 6, 3.4f, 3.4f); if (crown > 20) { p.Knot(new(r.x + r.width * .17f, r.y + crown / 2), 5, LostTimber.Pine); p.Knot(new(r.x + r.width * .86f, r.y + crown / 2), 4, LostTimber.Pine); }
    }

    void Front(Painter2D p, Rect r) { Crown(p, r); p.Board(new Rect(r.x + 3, r.yMax - foot + 4, r.width - 6, foot + 20), LostTimber.Walnut, 95, 5, 4.2f); }

    void Counter(Painter2D p, Rect r)
    {
        // Tongue and groove below a thick pale top.
        float lid = Board.Tall ? 15 : 24, y = r.y + lid + 2; p.fillColor = LostTimber.Walnut.Face; p.BeginPath(); p.MoveTo(new(r.x, y)); p.LineTo(new(r.xMax, y)); p.LineTo(r.max); p.LineTo(new(r.x, r.yMax)); p.Fill();
        int n = 0; for (float x = r.x; x < r.xMax; x += 58) { p.Grain(new Rect(x + 4, y, 50, r.height), LostTimber.Walnut, 200 + n++); p.Pen(LostTimber.Walnut.Shade, 3); p.Line(new(x, y), new(x, r.yMax)); p.Pen(LostTimber.Walnut.Shine, 1.4f); p.Line(new(x + 2.6f, y + 8), new(x + 2.6f, r.yMax)); }
        p.Flat(new Rect(r.x, y, r.width, 10), 0, Feel.Fade(Paint.Ink, .28f), 5, 0); p.Board(new Rect(r.x, r.y + 4, r.width, lid - 4), LostTimber.Pine, 23, 6, 4, 4);
    }

    /// <summary>A brass bell for attention.</summary>
    static void Bell(Painter2D p, Rect r)
    {
        float x = r.center.x, foot = r.yMax - 14, wide = r.width * .37f, high = r.height - 27; Color gold = Feel.Hex(0xffcf3f), shade = Feel.Hex(0xee9517);
        p.Slab(new Rect(r.x + 6, foot - 1, r.width - 12, 10), 5, Feel.Hex(0x5d4a86), Feel.Hex(0x43326b), 31, 3.4f);
        p.Dot(new(x, foot - high - 5), 8.6f, Paint.Ink); Dome(wide + 3.6f, high + 3.6f, 0, Paint.Ink); p.Dot(new(x, foot - high - 5.6f), 5, gold); Dome(wide, high, 0, shade); Dome(wide - 4, high - 1, -4, gold);
        p.Pen(new Color(1, 1, .9f, .9f), 3); p.BeginPath(); p.Arc(new(x - 1, foot - 2), wide * .72f, 198, 244); p.Stroke();
        void Dome(float w, float h, float off, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(new(x - w, foot)); p.BezierCurveTo(new(x - w, foot - h * 1.32f), new(x + off + w, foot - h * 1.32f), new(x + off + w, foot)); p.ClosePath(); p.Fill(); }
    }

    // ---- looking ------------------------------------------------------------------------------

    void Look()
    {
        int kinds = 0, ready = 0, left = 0, worth = 0;
        foreach (var b in bays) if (b.Refresh(Game, age > RollAfter)) { Roll(b); break; }
        for (int i = 0; i < boxes.Length; i++)
        {
            if (boxes[i].Refresh(Game)) { Ui.Pop(boxes[i].Root, .6f); Sound.Play("land_shiny", .4f, 1, 0, .2f); }
            if (Game.IsFound(i)) kinds++; if (Game.CanClaim(i)) { ready++; worth += Game.ClaimWorth(i); } else if (!Game.IsClaimed(i)) left++;
        }
        bool many = ready > (Board.App.Hands.Grip == Grip.Pad ? 0 : 1) || line.Count > 0; found.Say($"{kinds} of {Content.ItemCount} found"); patience.Say((Game.S.Patience - owed).ToString()); if (worth > 0) sum.Say("+" + worth); offer.EnableInClassList("lost-in", many); if (chosen != null) tag.Show(Game, chosen.Item);
        string remark = asideFor > 0 ? aside : kinds == 0 ? "Slow day. Nobody's lost a\u00a0thing." : ready > 0 ? "These are yours. Allegedly." : left == 0 ? "Nothing left to stamp. Lovely." : "I only look after things. Allegedly.";
        if (says.text != remark) { says.Say(remark); Ui.Pop(says, .5f); } bubble.EnableInClassList("lost-in", age > RollAfter && !(Board.Tall && many));
    }

    /// <summary>A lane is new: its shutter goes up, once.</summary>
    void Roll(LostBay b)
    {
        Sound.Play("roll", .5f, 1.6f); string open = ""; foreach (var x in bays) if (!x.Shut) open += x.Lane; Game.S.Extra[Seen] = open;
        for (int i = 0; i < Content.ItemsPerLane; i++) { var thing = boxes[b.Lane * Content.ItemsPerLane + i].Thing; thing.schedule.Execute(() => { Ui.Pop(thing, .8f, Feel.Any(-.4f, .4f), .6f); Sound.Any("pop", 3, .18f, .9f); }).StartingIn(380 + i * 70); }
    }

    void Aside(string text, float stay) { aside = text; asideFor = stay; startled = .9f; look = 0; }

    void Ring(VisualElement what) { Ui.Pop(what, -.5f, Feel.Any(-.3f, .3f)); Sound.Play("honk_tram", .4f, 1.5f, 0, .05f); Aside(answers[rings++ % answers.Length], 2); }

    void Choose(LostBox b) { if (b == chosen) return; chosen?.Choose(false); chosen = b; b.Choose(true); tag.Show(Game, b.Item); }

    // ---- claiming -----------------------------------------------------------------------------

    void Tap(LostBox b)
    {
        bool other = b != chosen; Choose(b); if (b.Ready) { Claim(b); return; }
        Ui.Pop(b.Root, other ? .5f : .3f, Feel.Rnd(-.2f, .2f)); Sound.Play("tab", .5f, Feel.Rnd(.97f, 1.04f), 0, .03f);
    }

    /// <summary>The first tap claims one after the other, a second one the rest at once.</summary>
    void ClaimAll()
    {
        if (line.Count > 0) { var rest = line.ToArray(); line.Clear(); foreach (var b in rest) Claim(b); return; }
        next = 0; foreach (var b in boxes) if (b.Ready) line.Enqueue(b); row = line.Count;
    }

    void Claim(LostBox b)
    {
        int pay = Game.Claim(b.Item); if (pay <= 0) return; owed += pay; Sound.Play("tab", .5f, .9f, 0, .03f);
        // While others are waiting the notes go up. The last one gets the whole chord, and so does one alone.
        int note = line.Count > 0 ? LostTune.Step(row - line.Count - 1, row) : -1; b.Strike(() => Stamped(b, pay, note));
        // Without a pointer the ring goes on to the next one that waits.
        if (line.Count == 0 && Board.App.Hands.Steers) for (int i = 1; i < boxes.Length; i++) if (boxes[(b.Item + i) % boxes.Length] is var next && Game.CanClaim(next.Item)) { Board.Ring.Go(next.Root.userData as Stop); break; }
    }

    /// <summary>The stamp hits: the whole shelf jumps, and the Patience sets off for the counter.</summary>
    void Stamped(LostBox b, int pay, int note)
    {
        b.Refresh(Game); var g = Board.Glitter; var from = g.From(b.Thing); Aside("Next.", 1.3f); if (note < 0) Sound.Play("claim", .6f, 1, 0, .05f); else LostTune.Stamp(note); Sound.Play("patience", .35f, 1, 0, .6f);
        Ui.Pop(b.Root, -.9f, Feel.Any(-.5f, .5f)); foreach (var x in boxes) if (x != b && x.Item / Content.ItemsPerLane == b.Item / Content.ItemsPerLane) Ui.Pop(x.Thing, .16f, Feel.Rnd(-.16f, .16f), .4f);
        g.Puff("fx_ring", from, 40, 420, .28f, Feel.Fade(Paint.Butter, .8f)); g.Burst("fx_star", from, pay >= 10 ? 9 : 5, 420, 22); if (pay >= 10) g.Confetti(from, Mathf.Min(44, 12 + pay));
        int count = Mathf.Clamp(pay, 1, 9), came = 0; g.Stream("ic_patience", from, g.From(glass), count, 34, n => { owed -= pay * (n + 1) / count - pay * n / count; patience.Say((Game.S.Patience - owed).ToString()); Ui.Pop(glass, .9f, Feel.Rnd(-.5f, .5f)); Sound.Play("tick", .5f, 1 + came++ * .06f, 0, .03f); });
    }

    public override void Step(float dt)
    {
        age += dt; if ((look -= dt) <= 0) { look = LookEvery; Look(); }
        if (line.Count > 0 && (next -= dt) <= 0) { next += StampEvery; Claim(line.Dequeue()); }
        startled -= dt; asideFor -= dt; clerk.Awake = startled > 0; turn += dt * 22; foreach (var b in boxes) if (b.Ready) b.Shine(turn);
        if ((hop -= dt) > 0) return; hop = .42f; for (int i = 0; i < boxes.Length; i++) { hopper = (hopper + 1) % boxes.Length; if (boxes[hopper].Ready) { boxes[hopper].Hop(); break; } }
    }
}
