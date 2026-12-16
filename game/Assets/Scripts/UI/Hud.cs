using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>A round button with a caption and a red dot for news.</summary>
public sealed class Knob
{
    public readonly VisualElement Root, Face; readonly VisualElement dot; readonly Label number; readonly Stop stop; bool on;
    /// <summary>It is there for the player.</summary>
    public bool On => on;
    /// <summary>side: of the controller's cross, which opens the same thing. With Shift, the arrow key for that side does it, too.</summary>
    public Knob(string icon, string caption, string side, Action tap)
    {
        dot = Ui.Box("knob-dot", number = Ui.Text("", "h knob-number")).Frame("fr_dot"); Face = Ui.Box("knob-face", Ui.Pic(icon, "knob-icon")); var round = Ui.Button("fr_round", "knob-btn", tap, Face, dot, Ui.Glyph("pad_" + side, "glyph-knob"), Ui.KeyGlyph("key_" + side, "glyph-knob")); stop = round.userData as Stop;
        Root = Ui.Box("knob", round, Ui.Text(caption, "h knob-caption")); Root.Visible(false); dot.Visible(false);
    }
    public void Press() { if (on) stop.Tap(); }
    /// <summary>Shows or hides it. It hops in when it is new.</summary>
    public void Set(bool visible, string news)
    {
        if (visible != on) { on = visible; Root.Visible(on); if (on) Ui.Pop(Root, 1.6f, 4); }
        bool hot = !string.IsNullOrEmpty(news); dot.Visible(hot); if (hot && number.text != news) { number.text = news; Ui.Pop(Face, 1.4f, 6); }
    }
}

/// <summary>What is always on the screen: lettuce, patience, the round buttons, the gear and, at the start, the title.</summary>
public sealed class Hud
{
    readonly Board board; public readonly VisualElement Root;
    readonly Label lettuce, pace, patience; readonly VisualElement purse, hour, leaf, glass, title, keys, corner, hint, shift, shiftToo;
    readonly Label hintText; readonly Knob lost, flowers, tickets, shell; readonly VisualElement gear;
    double shown, flying; float slow, nudge, titleAge, sung, beside, forgot; bool titled = true, played, knewPatience, told, near, alone;
    /// <summary>The name of the game is still on the screen.</summary>
    public bool Titled => titled;
    /// <summary>The music for the name of the game is on, and the tune of the street waits for it to end.</summary>
    public bool Overture { get; private set; }

    Game Game => board.Game;

    public Hud(Board board)
    {
        this.board = board;
        purse = Ui.Box("purse", leaf = Ui.Pic("ic_lettuce", "purse-icon"), Ui.Box("purse-text", lettuce = Ui.Text("0", "h purse-number"), pace = Ui.Text("", "purse-pace"))).Frame("fr_pill");
        hour = Ui.Box("purse purse-small", glass = Ui.Pic("ic_patience", "purse-icon"), patience = Ui.Text("0", "h purse-number")).Frame("fr_pill");
        lost = new Knob("ic_book", "Lost & Found", "up", () => board.Show(new LostSheet())); flowers = new Knob("ic_flower", "Flowers", "left", () => board.Show(new FlowerSheet()));
        tickets = new Knob("ic_citation", "Citations", "right", () => board.Show(new TicketSheet())); shell = new Knob("ic_shell", "Go back", "down", () => board.Show(new BackSheet()));
        // With the arrow keys, one sign for all of them says that Shift belongs to it. The way back may stand alone in the corner and has another one there.
        shift = Shift(); shiftToo = Shift(); keys = Ui.Box("knobs", lost.Root, flowers.Root, tickets.Root, shell.Root, shift); gear = Gear(board);
        hint = Ui.Box("hint", Ui.Button("fr_white", "hint-btn", () => board.Show(new BackSheet()), Ui.Pic("otto", "hint-face"), hintText = Ui.Text("", "hint-text"), Ui.Glyph("pad_down", "glyph-hint"))); hint.Visible(false);
        title = Ui.Box("title", Ui.Pic("logo", "title-logo"));
        Root = Ui.Box("hud", Ui.Box("purses", purse, hour), gear, keys, corner = Ui.Box("corner", shiftToo), hint, title); hour.Visible(false); shown = board.Game.S.Lettuce;
        board.Resized += Lay; Lay(); Listen();
    }

    static VisualElement Shift() { var e = Ui.Box("knob-shift", Ui.Text("Shift +", "knob-shift-text")).Frame("fr_white"); e.Visible(false); return e; }

    /// <summary>The round button that opens the settings.</summary>
    public static VisualElement Gear(Board board) => Ui.Button("fr_round", "gear", () => board.Show(new SettingsSheet()), Ui.Pic("ic_gear", "gear-icon"), Ui.Glyph("pad_menu", "glyph-gear"), Ui.KeyGlyph("key_esc", "glyph-gear"));

    /// <summary>The round buttons stand in the corner behind Otto, two by two. Where he needs that himself, they stand in a row beside the crosswalk button: on the pavement, for the lanes belong to the traffic. With little room the way back stays in the corner.</summary>
    void Lay()
    {
        near = board.Near; int many = near && board.Beside < 4 * 56 ? 3 : 4; float cell = Mathf.Min(76, board.Beside / many); alone = many < 4; (alone ? corner : keys).Add(shell.Root);
        foreach (var k in new[] { lost, flowers, tickets, shell }) k.Root.style.width = near && (k != shell || many > 3) ? cell : StyleKeyword.Null;
        Root.EnableInClassList("mid", near && cell < 76 && cell >= 64); Root.EnableInClassList("slim", near && cell < 64); Root.EnableInClassList("thin", near && cell < 49);
    }

    /// <summary>Call again when the game has been replaced by a new one.</summary>
    public void Listen()
    {
        // Leaves are in the air for half a second: count them when they land.
        Game.Collected += (c, worth) => flying += worth;
        board.Street.Banked += worth => { flying = Math.Max(0, flying - worth); if (nudge <= 0) { nudge = .07f; Ui.Pop(leaf, .7f, Feel.Rnd(-3f, 3f)); } };
        board.Street.CartTapped += () => board.Show(new FlowerSheet());
        Game.Claimed += (item, pay) => Ui.Pop(glass, 1.6f, 10);
    }

    /// <summary>On the street the cross of the controller opens what the round buttons open, and so does Shift with an arrow key. A thumb that rolls over two sides at once means none of them.</summary>
    public void Cross(PadKey side) => (side switch { PadKey.Up => lost, PadKey.Left => flowers, PadKey.Right => tickets, PadKey.Down => shell, _ => null })?.Press();

    public void Step(float dt)
    {
        var s = Game.S; nudge -= dt; flying *= Math.Exp(-.7 * dt); double target = Math.Max(0, s.Lettuce - flying);
        shown += (target - shown) * (1 - Math.Exp(-(target < shown ? 16 : 11) * dt)); if (Math.Abs(target - shown) < Math.Max(.6, target * 1e-5)) shown = target;
        lettuce.Say(Num.Short(shown));
        // A browser keeps quiet until the first touch. A newcomer hears the overture then; for anybody else it would be late.
        if (!played && Music.Heard && (titled ? titleAge < .5f || s.Presses < 1 : s.Presses < 20 && s.Run < 2)) played = Overture = true;
        if (Overture && (sung += dt) > 5.2f) Overture = false;
        if (titled) Title(dt);
        if (near != board.Near) Lay();
        float x = near ? board.Street.View.OnStage(1.12f * board.Street.View.Size) / board.Scale - board.Root.resolvedStyle.left + 8 : 0; if (Mathf.Abs(x - beside) > .4f) { beside = x; keys.style.left = near ? x : StyleKeyword.Null; }
        Root.EnableInClassList("scene", board.Street.Show.Scene);
        if ((slow -= dt) > 0) return; slow = .15f;

        pace.Say(Game.Income * 60 >= 1 && s.Purchases > 0 ? Num.Short(Game.Income * 60) + " a minute" : "");
        bool hasPatience = s.Patience > 0 || s.PatienceThisRun > 0 || s.Run > 1; if (hasPatience != knewPatience) { knewPatience = hasPatience; hour.Visible(hasPatience); if (hasPatience) Ui.Pop(hour, 1.5f); } patience.Say(s.Patience.ToString());
        bool busy = board.Street.Show.Blocking; int ready = Game.ClaimsReady; bool any = false, pick = false; for (int i = 0; i < 30 && !any; i++) any = Game.IsFound(i); for (int i = 0; i < s.Flowers.Length && !pick; i++) pick = s.Flowers[i] > 0; bool cited = false; for (int i = 0; i < s.Citations.Length && !cited; i++) cited = Game.HasCitation(i);
        lost.Set(any && !busy, ready > 0 ? ready.ToString() : null);
        flowers.Set((Game.Cart != null || pick) && !busy, Game.Cart != null && (Game.Cart.Offers.Count > 0 || Game.Cart.CanVisit && Game.Cart.FreeVisit) ? "!" : null);
        tickets.Set(cited && !busy, Toasts.Unseen > 0 ? Toasts.Unseen.ToString() : null);
        bool should = Game.ShouldGoBack && !busy; shell.Set((Game.CanGoBack || s.Run > 1) && !busy, should ? "!" : null);
        bool arrows = board.App.Hands.Grip == Grip.Keys; shift.Visible(arrows && (lost.On || flowers.On || tickets.On || shell.On && !alone)); shiftToo.Visible(arrows && alone && shell.On);
        // He remembers it now and then, for a few seconds. The round button says it all the time.
        forgot = should ? forgot + .15f : 0; bool tell = should && forgot % 60 < 12 && board.Open == null; if (tell) hintText.Say("He has forgotten " + Forgot(s.Run)); if (tell != told) { told = tell; hint.Visible(tell); corner.Visible(!tell); if (tell) Ui.Pop(hint, 1.2f, 2); }
    }

    static string Forgot(int run) { var what = Content.ErrandAfter(run).What; return what.StartsWith("to ") || what.StartsWith("nothing") || what.StartsWith("a nap") ? "something." : what.Split(new[] { ". ", " (", "," }, StringSplitOptions.None)[0].TrimEnd('.') + "."; }

    void Title(float dt)
    {
        titleAge += dt; bool newcomer = Game.S.Presses < 1;
        // It lands together with the band.
        if (Overture ? Music.At("m_title") > .80f || sung > 1.6f : titleAge > .25f) title.AddToClassList("in");
        if (newcomer ? false : titleAge > (played ? 4.2f : 3) || titleAge > .6f && Time.unscaledTime - board.App.Hands.LastInput < .1f) Gone(); else if (!newcomer && titleAge > 30) Gone();
        void Gone() { titled = false; if (Game.S.Run > 1 || Game.S.Presses > 20) Overture = false; title.RemoveFromClassList("in"); title.AddToClassList("out"); title.schedule.Execute(() => title.RemoveFromHierarchy()).StartingIn(900); }
    }
}
