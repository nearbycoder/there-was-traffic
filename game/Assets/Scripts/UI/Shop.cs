using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>
/// Roadworks: signs on a post at the right, or hanging from a beam at the bottom of a tall screen. Every sign is one thing to build.
/// </summary>
public sealed class Shop
{
    /// <summary>One sign.</summary>
    sealed class Sign
    {
        public Row Row; public VisualElement Root, Card, Price, Fill, New, Glow; public Label Now, Name, Line, Cost, Key; public readonly List<VisualElement> Pips = new(); public VisualElement PipRow;
        /// <summary>The ring goes round the card.</summary>
        public Stop Stop;
        public bool Can, Leaving; public int Level = -1; public float Age, Left;
    }

    readonly Board board; public readonly VisualElement Root; readonly VisualElement post, head, fold, dot; readonly ScrollView list; readonly Label news;
    readonly List<Sign> signs = new(); bool here; float slow; int jingle;

    Game Game => board.Game;
    bool Folded => board.App.Settings.ShopFolded && !board.Tall;
    /// <summary>How much of the screen the shop takes: left, top, right, bottom, in interface units.</summary>
    public Vector4 Cover => !here ? Vector4.zero : board.Tall ? new Vector4(0, 0, 0, 172) : Folded ? new Vector4(0, 0, 0, 0) : new Vector4(0, 0, board.Low ? 306 : 376, 0);

    public Shop(Board board)
    {
        this.board = board; list = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden, pickingMode = PickingMode.Ignore, touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic, mouseWheelScrollSize = 60 };
        list.AddToClassList("signs"); list.contentContainer.pickingMode = PickingMode.Ignore; list.contentViewport.pickingMode = PickingMode.Ignore; list.contentContainer.AddToClassList("signs-in");
        post = Ui.Box("post").Frame("fr_post"); fold = Ui.Button("fr_yellow", "fold", Fold, Ui.Pic("ic_arrow", "fold-icon"));
        head = Ui.Box("shop-head", Ui.Pic("ic_roadworks", "shop-icon"), Ui.Text("ROADWORKS", "h shop-name"), Ui.Glyph("pad_lb", "glyph-lb"), Ui.Glyph("pad_rb", "glyph-rb")).Frame("fr_sign").Solid();
        fold.Add(dot = Ui.Box("knob-dot fold-dot", news = Ui.Text("", "h knob-number")).Frame("fr_dot")); fold.Add(Ui.Glyph("pad_view", "glyph-fold")); Root = Ui.Box("shop", post, list, head, fold, Ui.Glyph("pad_lb", "glyph-beam glyph-beam-a"), Ui.Glyph("pad_rb", "glyph-beam glyph-beam-b")); Listen(); board.Resized += Lay; Lay();
        foreach (var r in Game.Rows) if (r.Visible) Add(r, false);
        here = signs.Count > 0 || Game.S.Purchases > 0; Root.EnableInClassList("here", here);
    }

    public void Listen() { Game.Appeared += r => Add(r, true); Game.Bought += Bought; Game.WentBack += Clear; }

    void Lay()
    {
        // When the screen has been turned, the signs slide the other way. How far they had been slid means nothing there.
        var mode = board.Tall ? ScrollViewMode.Horizontal : ScrollViewMode.Vertical; if (list.mode != mode) { list.mode = mode; list.scrollOffset = Vector2.zero; } Root.EnableInClassList("folded", Folded);
        // Folded away, a strip of the signs stays to be seen. Beside a notch that strip is further out, and the arrow stays where it is.
        float notch = Folded ? board.Edge.z : 0; Root.style.right = -notch; fold.style.marginLeft = -notch;
        // Below the safe part of the screen there is still some screen: the signs go on there, and the last one can be pulled out of it.
        float under = board.Tall ? 0 : board.Edge.w; list.style.bottom = -under; list.contentContainer.style.marginBottom = under;
        foreach (var s in signs) { Widen(s); Refresh(s, true); }
    }

    /// <summary>
    /// On a tall screen the signs hang side by side. Whatever its width, the last one never fits completely, so that everybody can see
    /// that there are more of them.
    /// </summary>
    void Widen(Sign s)
    {
        float room = board.Width - 10, fit = room / 212, part = fit % 1; s.Root.style.width = !board.Tall ? StyleKeyword.Null : part is > .2f and < .85f ? 204 : room / (Mathf.Round(fit) + .3f) - 8;
    }

    /// <summary>Signs come and go. Whoever had slid the list to the end must not be left looking at an empty place where they used to be.</summary>
    void Hold(float dt)
    {
        foreach (var f in board.App.Hands.All) if (f.Down && f.OnUi) return;
        bool flat = list.mode == ScrollViewMode.Horizontal; Rect all = list.contentContainer.layout, window = list.contentViewport.layout; var at = list.scrollOffset; float most = Mathf.Max(0, flat ? all.width - window.width : all.height - window.height), now = flat ? at.x : at.y;
        if (!(now > most + .5f)) return; now = Mathf.MoveTowards(Mathf.Lerp(now, most, 1 - Mathf.Exp(-9 * dt)), most, 60 * dt); list.scrollOffset = flat ? new(now, 0) : new(0, now);
    }

    void Fold() { board.App.Settings.ShopFolded = !board.App.Settings.ShopFolded; Lay(); }

    void Clear() { foreach (var s in signs) s.Root.RemoveFromHierarchy(); signs.Clear(); chosen = null; picked = false; list.scrollOffset = Vector2.zero; }

    void Add(Row row, bool fresh)
    {
        foreach (var o in signs) if (o.Row == row && !o.Leaving) return;
        var s = new Sign { Row = row }; var d = row.Def;
        s.Card = Ui.Box("sign-card", s.Glow = Ui.Box("sign-glow"), Ui.Pic(Picture(d), "sign-icon"),
            Ui.Box("sign-text", Ui.Box("sign-top", s.Name = Ui.Text(d.Name.Replace(" I", "\u00a0I"), "h sign-name"), s.PipRow = Ui.Box("pips")),
                Ui.Box("sign-mid", Ui.Box("sign-words", s.Now = Ui.Text("", "sign-now"), s.Line = Ui.Text(d.Line, "sign-line")),
                    s.Price = Ui.Box("price", s.Fill = Ui.Box("price-fill"), Ui.Pic("ic_lettuce", "price-icon"), s.Cost = Ui.Text("", "h price-number"))))).Frame("fr_card");
        s.New = Ui.Pic("fr_flag", "sign-new"); s.New.Visible(fresh && Game.S.Purchases > 0); s.Stop = new Stop { At = s.Card };
        s.Root = Ui.Box("sign btn", s.Card, s.New, Ui.Box("sign-key", s.Key = Ui.Text("", "key-name")).Frame("fr_white")).Solid(); Ui.Tap(s.Root, () => Buy(s), null);
        for (int i = 0; i < row.Max && row.Max > 1; i++) { var p = Ui.Box("pip"); s.Pips.Add(p); s.PipRow.Add(p); }
        // Same order as on the council's list, not the order of appearance.
        int at = 0; while (at < signs.Count && signs[at].Row.Index < row.Index) at++;
        signs.Insert(at, s); list.contentContainer.Insert(Mathf.Min(at, list.contentContainer.childCount), s.Root); Widen(s); Refresh(s, true);
        if (!fresh) { s.Root.AddToClassList("in"); return; }
        if (!here) { here = true; Root.AddToClassList("here"); Sound.Play("open_panel", .5f); }
        s.Root.schedule.Execute(() => { s.Root.AddToClassList("in"); if (Game.S.Purchases > 0) Sound.Play("close_panel", .30f, 1.15f, 0, .15f); }).StartingIn(60 + 70 * (signs.Count % 4));
    }

    static string Picture(RowDef d) => d.Id switch
    {
        "billboard" => "up_billboard", "toll1" => "up_toll", "toll2" => "up_plaza", "walk" => "ic_walk",
        _ => d.Id.StartsWith("wait") ? "up_wait" : d.Id.StartsWith("rush") ? "up_rush" : d.Id.StartsWith("lane_") ? "up_" + d.Id[5..] : d.Id,
    };

    void Buy(Sign s)
    {
        if (s.Leaving) return;
        if (!Game.Buy(s.Row.Def.Id)) { Ui.Pop(s.Card, -.25f, Feel.Any(-2.4f, 2.4f)); Sound.Play("nope", .40f, 1, 0, .06f); Ui.Pop(s.Price, .9f, Feel.Any(-3.5f, 3.5f)); }
    }

    void Bought(Row row)
    {
        Sign s = null; foreach (var x in signs) if (x.Row == row && !x.Leaving) s = x; if (s == null) return;
        jingle = (jingle + 1) % 3; Sound.Play("buy_" + (jingle + 1), .6f); Ui.Pop(s.Card, 1.1f, Feel.Any(-1.6f, 1.6f)); s.New.Visible(false); s.Glow.AddToClassList("flash"); s.Glow.schedule.Execute(() => s.Glow.RemoveFromClassList("flash")).StartingIn(60);
        Refresh(s, true); if (s.Level > 0 && s.Level <= s.Pips.Count) Ui.Pop(s.Pips[s.Level - 1], 3);
        if (!row.Visible) { s.Leaving = true; s.Left = 0; s.Root.AddToClassList("done"); }
    }

    void Refresh(Sign s, bool all)
    {
        var r = s.Row; bool can = r.CanBuy;
        if (all || s.Level != r.Level)
        {
            s.Level = r.Level; s.Cost.Say(r.Finished ? "Done" : Num.Short(r.Cost)); for (int i = 0; i < s.Pips.Count; i++) s.Pips[i].EnableInClassList("full", i < r.Level);
            Now(s);
        }
        if (all || can != s.Can) { if (can && !s.Can && s.Age > .5f) { Ui.Pop(s.Price, 1.2f, 2); Sound.Play("tab", .40f, 1.2f, 0, .25f); } s.Can = can; s.Root.EnableInClassList("can", can); s.Price.Frame(can ? "fr_yellow" : "fr_grey"); }
        float part = can || r.Cost <= 0 ? 0 : Mathf.Clamp01((float)(Game.S.Lettuce / r.Cost)); Ui.Fill(s.Fill, part);
    }

    static void Now(Sign s)
    {
        var r = s.Row; string now = r.Now, next = r.Next; bool opening = r.Def.Id.StartsWith("lane_") && r.Level == 0;
        s.Now.Say(r.Def.Id == "walk" ? "To the other side" : opening ? "Opens a new lane" : Ui.Change(now, next));
    }

    public void Step(float dt)
    {
        for (int i = signs.Count - 1; i >= 0; i--) { var s = signs[i]; s.Age += dt; if (s.Leaving && (s.Left += dt) > .55f) { s.Root.RemoveFromHierarchy(); signs.RemoveAt(i); } }
        Root.EnableInClassList("away", board.Street.Show.Blocking); Hold(dt); Keys(); Choose(dt);
        if ((slow -= dt) > 0) return; slow = .1f;
        int can = 0, place = 0; foreach (var s in signs) if (!s.Leaving) { Refresh(s, false); if (s.Can) can++; if (Feel.Chance(.02f)) Now(s); place++; s.Key.Say(place < 10 ? place.ToString() : ""); s.Key.parent.Visible(place < 10 && board.App.Hands.Grip == Grip.Keys); }
        dot.Visible(Folded && can > 0); news.Say(can.ToString()); Root.EnableInClassList("bare", place == 0);
    }

    /// <summary>The number keys buy the signs from the top down.</summary>
    void Keys()
    {
        int key = board.App.Hands.Digit; if (key < 1 || board.Open != null || board.Street.Show.Blocking) return;
        foreach (var s in signs) if (!s.Leaving && --key == 0) { list.ScrollTo(s.Root); Buy(s); return; }
    }

    // ---- with a controller ----------------------------------------------------------------------

    const float Wait = .38f, Again = .115f;
    Sign chosen; bool picked, spent; float held, rest, bought, hopped; int holding, place;

    /// <summary>Where the ring is while the player has a controller and no sheet is open: on the sign that would be bought next.</summary>
    public Stop Choice { get; private set; }
    /// <summary>What the bumpers have chosen, or null.</summary>
    public Row Chosen => chosen is { Leaving: false } ? chosen.Row : null;

    /// <summary>
    /// The shoulder buttons go from sign to sign, Y buys. A sign that has been chosen stays so until it is bought, so that one can save up
    /// for it. Otherwise the ring comes to the first one that can be paid, and only then: it says "you can buy this now".
    /// </summary>
    void Choose(float dt)
    {
        var hands = board.App.Hands; var pad = hands.Pad; Choice = null; bought += dt; hopped += dt; if (hands.Grip != Grip.Pad || board.Open != null || board.Street.Show.Blocking || !here) { holding = 0; spent = true; return; }
        if (pad.Began(PadKey.View) && !board.Tall) Fold();
        int way = (pad.Holds(PadKey.Rb) ? 1 : 0) - (pad.Holds(PadKey.Lb) ? 1 : 0); bool step = way != 0 && way != holding; if (step) rest = Wait; else if (way != 0 && (rest -= dt) <= 0) { rest += Again; step = true; }
        if (step) { if (Folded) Fold(); else Move(way, holding == 0); } holding = way; if (Folded) { if (pad.Began(PadKey.Y)) Fold(); spent = true; return; }
        if (chosen is { Leaving: true }) picked = false;
        if (!picked && chosen is not { Can: true, Leaving: false } && bought > 1) foreach (var s in signs) if (s.Can && !s.Leaving) { chosen = s; hopped = 0; break; }
        if (chosen == null) return;
        if (!chosen.Leaving && (picked || chosen.Can || bought < 1)) { Choice = chosen.Stop; chosen.Stop.Sign = chosen.Can ? "pad_y" : null; place = signs.IndexOf(chosen); Ring.Reveal(list, chosen.Card.worldBound, dt); }
        // Held down it buys level after level, but never another sign.
        if (pad.Began(PadKey.Y)) { spent = hopped < .2f; held = -.45f; if (!spent) Take(); } else if (!pad.Holds(PadKey.Y)) spent = false; else if (!spent && (held += dt) > 0) { held -= .18f; if (chosen.Can && !chosen.Leaving) Take(); else spent = true; }
        void Take() { bool could = chosen.Can; Buy(chosen); if (!could) { picked = true; return; } bought = 0; picked = false; Buzz.Play(Buzz.Kind.Knock); }
    }

    void Move(int way, bool fresh)
    {
        var all = signs.FindAll(s => !s.Leaving); if (all.Count == 0) return; int at = chosen == null ? -1 : all.IndexOf(chosen), to = at >= 0 ? at + way : Mathf.Clamp(way > 0 ? place : place - 1, 0, all.Count - 1);
        // Once round, but not while the button is held.
        if (to < 0 || to >= all.Count) { if (!fresh || all.Count == 2) return; to = (to + all.Count) % all.Count; if (all.Count == 1) Ui.Pop(all[0].Card, .4f, way * 1.2f); }
        chosen = all[to]; picked = true; Sound.Play("hover", .34f, Feel.Rnd(.97f, 1.05f), 0, .02f);
    }

    /// <summary>The price on the first sign that can be paid, or null.</summary>
    public VisualElement Affordable { get { foreach (var s in signs) if (s.Can && !s.Leaving) return s.Price; return null; } }
}
