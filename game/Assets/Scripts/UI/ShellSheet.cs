using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>The Shell: the visit between two runs, where Patience turns into new powers. The drawing lives in ShellStage, the words in ShellCard.</summary>
public sealed class ShellSheet : Sheet
{
    static readonly Color32 gold = Feel.Hex(0xffe08a);

    ShellStage stage; ShellCard card; ShellOtto otto; ShellIris iris; Stop off; VisualElement purse, glass, gear, go, goFace, pocket; Label have, told, next, keeps;
    readonly List<(float at, Action act)> soon = new(); float time, shown, lastBuy = -9, holding = -1, telling, nudge, shimmer = 2.5f; int said, streak, hops, guests, letters;
    string story = ""; bool arriving, leaving, crowning, brief;

    public override bool CanClose => !Game.InShell;
    public override bool Leaving => leaving;
    public override bool Dragged => stage.Dragging;

    /// <summary>How bright a light may be. Less for people who don't like flashes.</summary>
    float Glare => Board.App.Settings.NoFlash ? .35f : .95f;
    /// <summary>From one corner of the screen to the other.</summary>
    float Across => new Vector2(Board.Width, Board.Height).magnitude;
    /// <summary>Stars and confetti grow with the nodes, so that a big screen gets a big party.</summary>
    static float Big(ShellNode n) => Mathf.Clamp(n.Radius / 28, 1, 2);

    public override void Build()
    {
        Root.styleSheets.Add(Resources.Load<StyleSheet>("UI/shell")); Root.AddToClassList("sh-sheet"); Root.Solid();
        stage = new ShellStage(Game.Nodes) { Choose = n => Choose(n, true), Act = Buy, Hopped = Hopped, Passed = Passed };
        card = new ShellCard { Press = on => holding = on && Buy() ? 0 : -1 };
        purse = Ui.Box("sh-purse", glass = Ui.Pic("ic_patience", "sh-purse-glass"), Ui.Box("sh-purse-words", have = Ui.Text("", "h sh-purse-number"), Ui.Text("Patience", "sh-purse-name"))).Frame("fr_pill");
        var after = Ui.Box("sh-go-next", next = Ui.Text("", "sh-go-small"), pocket = Ui.Pic("ic_lettuce", "sh-go-leaf"), keeps = Ui.Text("", "sh-go-small"));
        var leave = Ui.Button("fr_yellow", "sh-go-btn", SetOff, Ui.Text("Set off", "h sh-go-text"), after, Ui.Glyph("pad_y", "glyph-go")); off = (Stop)leave.userData; go = Ui.Box("sh-go", goFace = Ui.Box("sh-go-face", leave));
        // The chosen node has a ring of its own. The button of the controller is the button on the card.
        foreach (var n in stage.Nodes) n.Root.userData = new Stop { At = n.Root, Bare = true, Place = () => stage.Place(n), Look = on => { if (!on) return; if (stage.Chosen != n) Choose(n, true); stage.Follow(); }, Hold = on => card.Push(on) };
        // A controller and the keyboard have a button for the settings, so the ring passes the gear by.
        gear = Hud.Gear(Board).Css("sh-gear"); gear.userData = null;
        Root.With(Ui.Box("sh-back"), stage, otto = new ShellOtto(), told = Ui.Text("", "sh-told"), purse, gear, card.Root, go, iris = new ShellIris());
        // While he is still arriving, any touch only skips the scene.
        Root.RegisterCallback<PointerDownEvent>(e => { if (arriving) { Skip(); e.StopPropagation(); } }, TrickleDown.TrickleDown); Board.Resized += Lay;
    }

    public override void Closed() => Board.Resized -= Lay;

    bool Pad => Board.App.Hands.Grip == Grip.Pad;
    public override VisualElement First => stage.Chosen != null ? stage.Chosen.Root : Pad ? stage.Nodes[0].Root : off.At;
    /// <summary>A controller has a button for setting off. Nobody should leave because he went one node too far.</summary>
    public override void Stops(List<Stop> into) { base.Stops(into); if (Pad) into.Remove(off); }

    /// <summary>Any button skips his arrival. Later Y sets off, and the right stick brings the shell closer.</summary>
    public override bool Steer(Hands hands)
    {
        if (arriving) { if (hands.Ok || hands.Back || hands.Grab || hands.Pad.Began(PadKey.Y)) Skip(); return true; }
        if (leaving) return true; if (hands.Pad.Began(PadKey.Y)) { off.Tap(); return true; }
        // With nothing to buy the card has something to say. It stays until somebody wants to look around.
        if (Pad && stage.Chosen == null && hands.Way == default) return true;
        float look = hands.Pad.Look.y; if (Mathf.Abs(look) > .1f) stage.Lean(look * Time.unscaledDeltaTime * 1.8f); return false;
    }

    // ---- layout ---------------------------------------------------------------------------------

    /// <summary>
    /// Wide screens have Otto at the left, the card at the right and the shell between them; on very wide ones everything stays together in the middle.
    /// Tall screens have him above and the card below. Most phones do with a smaller card; where even that is tight, the story goes away after a while, and the smallest ones have no dry line.
    /// Tablets are broad: there the story stands between the purse and him.
    /// </summary>
    void Lay()
    {
        float w = Board.Width, h = Board.Height; bool tall = Board.Tall, broad = tall && w > 500, low = Board.Low, small = h < (tall ? 880 : 372), tiny = h < (tall ? 720 : 372); brief = tall ? h < 780 && !broad : tiny || low && w < 842;
        Root.EnableInClassList("sh-small", small); Root.EnableInClassList("sh-tiny", tiny); Root.EnableInClassList("sh-broad", broad); told.EnableInClassList("brief", brief); otto.Flip = tall; if (tall || low) purse.Add(gear); else if (gear.parent == purse) Root.Insert(Root.IndexOf(purse) + 1, gear); card.Terse = tiny; card.Narrow = tall && small; stage.Pixel = otto.Pixel = 1 / Board.Scale;
        if (tall) LayTall(w, h, small, tiny, broad); else LayWide(w, h, low);
        stage.Frame(true); Tell(); if (stage.Chosen != null) card.Show(stage.Chosen.Data, Game.S.Patience); else Rest();
    }

    void LayTall(float w, float h, bool small, bool tiny, bool broad)
    {
        foreach (var e in new[] { purse, otto, told, card.Root, go }) e.style.left = e.style.right = StyleKeyword.Null; told.style.bottom = told.style.width = StyleKeyword.Null;
        otto.Fit(brief ? 110 : small ? 128 : 150, brief ? 84 : small ? 98 : 116, Game.S.Run); letters = broad ? 30 : (int)((w - 184) / 6.8f); card.Letters = (int)((w - (tiny ? 112 : small ? 124 : 140)) / 7.1f); card.Title = 40;
        float above = brief ? 52 : small ? 110 : 126, below = tiny ? 222 : small ? 256 : 329;
        stage.Room = new Rect(6, above, w - 12, h - above - below); stage.Closest = 104; stage.Label = .60f;
    }

    void LayWide(float w, float h, bool low)
    {
        // With big letters on a small tablet the card takes most of the room, and he has to be as small as on a phone.
        bool slim = low || w < 1100; float side = Mathf.Max(0, (w - 1760) / 2), left = side + (low ? 10 : 20), column = slim ? Mathf.Clamp(w - 700, 100, 142) : 256, high = otto.Fit(column, low ? 150 : 238, Game.S.Run), line = column + (brief ? 28 : 12);
        purse.style.left = otto.style.left = left; told.style.left = left - 6; told.style.width = line + (brief ? 18 : 0); told.style.bottom = high + (low ? 8 : 24); card.Root.style.right = go.style.right = side + (low ? 10 : 34);
        Root.EnableInClassList("sh-slim", slim && !low); letters = (int)(line / (low ? 5.9f : slim ? 6.9f : 8.3f)); card.Letters = low ? 34 : 36; card.Title = low ? 17 : 40;
        stage.Room = low ? new Rect(column + 14, 5, w - column - 290, h - 22) : slim ? new Rect(column + 26, 14, w - column - 430, h - 28) : new Rect(side + 280, 22, w - 2 * side - 692, h - 44); stage.Closest = slim ? 124 : 205; stage.Label = low ? .56f : slim ? .66f : .92f;
    }

    /// <summary>What he came for. Every sentence has its own line, a long one has two.</summary>
    void Tell() { var lines = story.Replace(". ", ".\n").Split('\n'); for (int i = 0; i < lines.Length; i++) lines[i] = ShellCard.Even(lines[i], letters); told.Say(string.Join("\n", lines)); }

    void Told(bool on) { told.EnableInClassList("in", on); telling = on && brief ? 5 : 0; }

    // ---- arriving -------------------------------------------------------------------------------

    public override void Refresh()
    {
        var s = Game.S; string what = Content.ErrandAfter(s.Run - 1).What; story = "He went back " + (what.StartsWith("to ") ? "" : "for ") + what + (what.EndsWith(".") ? "" : ".");
        shown = said = s.Patience; have.Say(s.Patience.ToString());
        bool keep = Game.Kept > 0; next.Say($"Run {s.Run}, {Content.Seasons[Content.Season(s.Run)]}"); pocket.Visible(keep); keeps.Visible(keep); keeps.Say(Num.Short(Game.Kept));
        Lay(); stage.Shine(s.Patience, true); stage.Grow(); guests = 0; foreach (var n in stage.Nodes) if (n.Due) guests++;
        arriving = true; hops = 0; stage.Wind(); iris.Open(stage.Centre, Across, .7f);
        After(.45f, () => otto.Come(s.Run, Found)); After(1.15f, () => { Begin(); card.Root.AddToClassList("in"); }); After(1.3f, () => go.AddToClassList("in")); After(1.55f, () => arriving = false);
    }

    void After(float wait, Action act) => soon.Add((time + wait, act));

    void Skip() { while (soon.Count > 0) { var act = soon[0].act; soon.RemoveAt(0); act(); } stage.Finish(); otto.Finish(); iris.Finish(); }

    /// <summary>There it is, the thing he came for.</summary>
    void Found() { Told(true); Sound.Play("pop_2", .45f); Board.Glitter.Burst("fx_star", otto.Face + new Vector2(0, 20), 7, 260, 20, gold, .6f, 300); }

    /// <summary>Chooses for the player: something new rather than another level, and the dearest he can afford.</summary>
    void Begin()
    {
        static int Worth(ShellNode n) => n.Data.Cost + (n.Data.Level == 0 ? 10000 : 0);
        ShellNode best = null; foreach (var n in stage.Nodes) if (n.Can && (best == null || Worth(n) > Worth(best))) best = n;
        if (best != null) Choose(best, false); else Rest();
    }

    void Hopped(ShellNode n)
    {
        hops++; if (arriving) { Note(guests <= 13 ? hops - 1 : (hops - 1) * 12 / guests, .34f); return; }
        Sound.Play("pop_" + (1 + hops % 3), .5f, 1.1f); Board.Glitter.Burst("fx_spark", stage.On(n), 6, 240, 18, gold, .45f, 0);
    }

    /// <summary>The notes of the cargo sounds, going on for another octave.</summary>
    static void Note(int step, float volume) { step = Mathf.Clamp(step, 0, 12); Sound.Play("pick_" + (step < 8 ? step + 1 : step - 4), volume, step < 8 ? 1 : 2, 0, .02f); }

    // ---- choosing and growing ---------------------------------------------------------------------

    void Choose(ShellNode n, bool loud) { stage.Pick(n); card.Show(n.Data, Game.S.Patience); if (loud) Sound.Play("hover", .5f, .8f + .02f * n.Index, 0, .03f); }

    /// <summary>What the card says while nothing is chosen.</summary>
    void Rest()
    {
        stage.Pick(null); bool all = true, any = false; foreach (var n in Game.Nodes) { all &= n.Finished; any |= n.CanGrow; }
        if (all) card.Say("ic_shell", "All grown", "There's nothing left to add. He's ready.");
        else if (any) card.Say("ic_shell", "The Shell", "Roomier than it looks. Pick a spot and grow it.");
        else card.Say("ic_patience", Game.S.Patience > 0 ? "Not enough Patience" : "Out of Patience", "It happens. There's more of it out on the street.");
    }

    /// <summary>One more level of the chosen node. False when that was the last he can get.</summary>
    bool Buy()
    {
        var n = stage.Chosen; if (n == null || arriving || leaving) return false; int cost = n.Data.Cost;
        if (n.Data.Finished) { n.Refuse(); Sound.Play("tick", .3f); return false; }
        if (!Game.Grow(n.Data.Def.Id)) { n.Refuse(); card.Refuse(); Ui.Pop(glass, .8f, Feel.Any(-5f, 5f)); Sound.Play("nope", .4f, 1, 0, .15f); return false; }
        streak = time - lastBuy < 1.3f ? streak + 1 : n.Data.Level - 1; lastBuy = time; int note = Mathf.Clamp(streak, 0, 4) + 1;
        n.Knock(-.5f); card.Show(n.Data, Game.S.Patience); card.Knock(); Ui.Pop(glass, .9f, Feel.Any(-5f, 5f)); Sound.Play("tab", .55f);
        var from = Board.Glitter.From(glass); for (int i = Mathf.Clamp(cost / 5, 1, 6); i >= 0; i--) Board.Glitter.Fly("ic_patience", from, stage.On(n), 34, .30f, null, i * .03f);
        if (n.Index < ShellSpiral.Count - 1) stage.Send(n, .36f, Glare, .35f, () => Grown(n, note)); else { crowning = true; stage.Darken(); After(.45f, () => stage.Send(n, 2.6f, Glare, .8f, () => Crown(n))); }
        return n.Data.CanGrow;
    }

    /// <summary>The light has reached the node.</summary>
    void Grown(ShellNode n, int note)
    {
        var at = stage.On(n); float big = Big(n); stage.Shine(Game.S.Patience, false); n.Medal.Bead(n.Data.Level); n.Knock(1.1f); otto.Swell(); Sound.Play("node_" + note, .6f, 1, 0, .05f); After(.24f, stage.Grow);
        Board.Glitter.Puff("fx_ring", at, n.Radius * 2, n.Radius * 9, .36f, gold); Board.Glitter.Burst("fx_star", at, 11, 430 * big, 24 * big, gold, .7f, 420 * big); Board.Glitter.Burst("fx_spark", at, 7, 520 * big, 22 * big, null, .5f, 0);
    }

    /// <summary>For the last node the light goes through the whole shell, with a note and a spark for every turn of the way.</summary>
    void Passed(ShellNode n) { if (!crowning) return; Note(n.Index * 12 / (ShellSpiral.Count - 1), .42f); Board.Glitter.Burst("fx_spark", stage.On(n), 3, 260 * Big(n), 20 * Big(n), gold, .5f, 0); }

    /// <summary>Right of Way: the light has arrived, and it stays.</summary>
    void Crown(ShellNode n)
    {
        float big = Big(n); crowning = false; shimmer = 5; Grown(n, 5); if (!Board.App.Settings.Calm) stage.Kick(); Sound.Play("bloom", .8f); Sound.Play("cheer", .7f); story = "He's ready."; Tell(); Told(true);
        for (int i = 1; i <= 3; i++) After(i * .42f, () => otto.Hop(1.1f)); foreach (var other in stage.Nodes) { other.Knock(.7f); Board.Glitter.Burst("fx_star", stage.On(other), 2, 300 * big, 22 * big, gold, .9f, 300 * big); }
        int some = (int)(40 * big); Board.Glitter.Confetti(stage.On(n), some, 900 * big); Board.Glitter.Confetti(new Vector2(0, Board.Height), some, 1300 * big, 60, 50); Board.Glitter.Confetti(new Vector2(Board.Width, Board.Height), some, 1300 * big, 120, 50);
    }

    // ---- leaving --------------------------------------------------------------------------------

    void SetOff()
    {
        // Somebody who taps fast on "Grow" may slip onto this button.
        if (leaving || time - lastBuy < .4f) return; leaving = true; holding = -1; Told(false); otto.Hop(1.1f);
        iris.Close(otto.Face, Across, .62f, () => { Game.SetOff(); Board.App.Write(); Board.Close(); Board.Street.Show.Return(); });
    }

    // ---- every frame ----------------------------------------------------------------------------

    public override void Step(float dt)
    {
        time += dt; for (int i = 0; i < soon.Count; i++) if (soon[i].at <= time) { var act = soon[i].act; soon.RemoveAt(i--); act(); }
        if (holding >= 0 && (holding += dt) > .45f) holding = Buy() ? holding - .30f : -1;
        shown = Mathf.Abs(shown - Game.S.Patience) < .6f ? Game.S.Patience : Feel.Ease(shown, Game.S.Patience, 9, dt); int now = Mathf.RoundToInt(shown); if (now != said) have.Say((said = now).ToString());
        if (stage.Free || telling > 0 && (telling -= dt) <= 0) Told(false);
        stage.Step(dt); otto.Eyes = stage.Chosen != null ? stage.On(stage.Chosen) : stage.Centre; otto.Step(dt); iris.Step(dt); Nudge(dt);
    }

    /// <summary>With nothing left to buy, the way out asks for a little attention. Once everything is grown, a light passes through the shell from time to time.</summary>
    void Nudge(float dt)
    {
        if (arriving || leaving || crowning) return; var last = stage.Nodes[^1]; if (last.Data.Finished && (shimmer -= dt) < 0) { shimmer = 6; stage.Send(last, 3.4f, Glare * .85f, .30f, null); }
        if ((nudge -= dt) > 0) return; nudge = 2.2f; foreach (var n in stage.Nodes) if (n.Can) return; Ui.Pop(goFace, .55f, Feel.Any(-.8f, .8f));
    }
}
