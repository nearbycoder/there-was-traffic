using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>News that comes and goes by itself: luggage tags, citations, signs and text messages. Nothing here stops the player.</summary>
public sealed class Toasts
{
    /// <summary>Citations that have not been looked at.</summary>
    public static int Unseen;

    readonly Board board; public readonly VisualElement Root; readonly VisualElement tags, signs, phone;
    readonly Queue<Action> tagLine = new(), signLine = new(); readonly Queue<(Bubble bubble, bool first)> talk = new();
    float tagBusy, signBusy, talkBusy, quiet, age; VisualElement typing; Bubble typed; bool isTyping;
    Game Game => board.Game;

    public Toasts(Board board)
    {
        this.board = board; Unseen = 0; Root = Ui.Box("toasts", phone = Ui.Box("phone"), tags = Ui.Box("tags"), signs = Ui.Box("banners")); Listen();
        if (board.App.Gathered > 0) Sign("ic_wait", "Welcome back", board.App.Gathered == 1 ? "One vehicle has been waiting for you." : board.App.Gathered + " vehicles have been waiting for you.", "fr_blue", 4.2f);
    }

    public void Listen()
    {
        Game.Found += item => tagLine.Enqueue(() => Tag(item));
        Game.CitationEarned += id => { Unseen++; signLine.Enqueue(() => Ticket(Content.Citations[Content.Citation(id)])); };
        Game.LaneOpened += lane => { var row = Content.Rows[Content.Row("lane_" + Content.Lanes[(int)lane].Id)]; signLine.Enqueue(() => Banner("up_" + Content.Lanes[(int)lane].Id, row.Name, row.Line, "fr_sign", 3.4f)); };
        Game.Story += key => { if (Content.Messages.TryGetValue(key, out var lines) && key != "end") for (int i = 0; i < lines.Length; i++) talk.Enqueue((lines[i], i == 0)); };
        Game.TruckCaught += (truck, gain) => signLine.Enqueue(() => Banner(null, truck.Flavour.ToString(), truck.Flavour switch { Flavour.Pistachio => $"Presses count double for {gain:0} seconds.", Flavour.Strawberry => $"The next {gain:0} vehicles arrive freshly painted.", _ => "A heap of lettuce. Nobody asks why." }, "fr_blue", 2.4f));
    }

    /// <summary>A road sign with news, at the top.</summary>
    public void Sign(string icon, string name, string line, string frame = "fr_sign", float stay = 3) => signLine.Enqueue(() => Banner(icon, name, line, frame, stay));

    /// <summary>The controller has been unplugged, or its battery is empty. It may be back by the time there is room for the news.</summary>
    public void Gone() => signLine.Enqueue(() => { if (!board.App.Hands.Pad.Here) Banner("ic_pad", "Controller", "It is gone. Everything else still works.", "fr_blue", 3); });

    /// <summary>What the buttons of the controller do, for the first few times somebody picks one up.</summary>
    public void Explain()
    {
        var set = board.App.Settings; if (set.Told >= 3) return; set.Told++;
        signLine.Enqueue(() =>
        {
            signBusy = 8.2f; var pairs = Ui.Box("pairs", Ui.Box("pair-row", Pair("press, hold", "pad_a"), Pair("reach", "pad_ls"), Pair("open", "pad_x")), Ui.Box("pair-row", Pair("choose", "pad_lb", "pad_rb"), Pair("buy", "pad_y"), Pair("settings", "pad_menu")));
            var card = Ui.Box("banner-card banner-pad", Ui.Pic("ic_pad", "banner-icon"), Ui.Box("banner-text", Ui.Text("Controller", "h banner-name"), pairs, !Sound.Allowed && (set.MusicOn || set.SoundOn) ? Ui.Text("Browsers stay silent until somebody clicks. Once is enough.", "banner-line") : null)).Frame("fr_blue");
            Enter(Ui.Box("banner", Ui.Box("chain chain-a"), Ui.Box("chain chain-b"), card), signs, 8);
        });
        static VisualElement Pair(string what, params string[] buttons) { var e = Ui.Box("pair"); foreach (var b in buttons) e.Add(Ui.Pic(b, "pair-sign")); e.Add(Ui.Text(what, "pair-what")); return e; }
    }

    /// <summary>Takes everything away, for story scenes.</summary>
    public void Clear() { tagLine.Clear(); signLine.Clear(); talk.Clear(); tags.Clear(); signs.Clear(); phone.Clear(); isTyping = false; typing = null; tagBusy = signBusy = talkBusy = 0; }

    void Enter(VisualElement e, VisualElement into, float stay)
    {
        into.Add(e); e.schedule.Execute(() => e.AddToClassList("in")).StartingIn(20); e.schedule.Execute(() => { e.RemoveFromClassList("in"); e.AddToClassList("out"); }).StartingIn((long)(stay * 1000)); e.schedule.Execute(() => e.RemoveFromHierarchy()).StartingIn((long)(stay * 1000) + 420);
    }

    void Banner(string icon, string name, string line, string frame, float stay)
    {
        signBusy = stay + .25f; var card = Ui.Box("banner-card", icon == null ? null : Ui.Pic(icon, "banner-icon"), Ui.Box("banner-text", Ui.Text(name, "h banner-name"), Ui.Text(line, "banner-line"))).Frame(frame);
        Enter(Ui.Box("banner", Ui.Box("chain chain-a"), Ui.Box("chain chain-b"), card), signs, stay);
    }

    void Ticket(CitationDef c)
    {
        signBusy = 3.6f; Sound.Play("citation", .7f);
        Enter(Ui.Box("banner", Ui.Box("ticket", Ui.Text("CITATION", "ticket-top"), Ui.Text(c.Name, "h ticket-name"), Ui.Text(Capital(c.For) + ".", "ticket-for"), Ui.Text("+2% cargo value", "h ticket-pays")).Frame("citation")), signs, 3.4f);
    }

    static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    void Tag(int item)
    {
        var d = Content.Items[item]; float stay = tagLine.Count > 1 ? 2.3f : 3.8f; tagBusy = stay + .2f; Sound.Play("found", .6f); int pays = Game.FindWorth(item);
        var stamp = Ui.Pic("stamp_new", "tag-stamp"); var e = Ui.Box("luggage", Ui.Pic(d.Id, "tag-pic"), Ui.Text(d.Name, "h tag-name"), Ui.Text(d.Line, "tag-line"), pays > 0 ? Ui.Box("tag-pays", Ui.Text("+" + pays, "h tag-number"), Ui.Pic("ic_patience", "tag-glass")) : null, stamp).Frame("tag").Solid();
        e.RegisterCallback<PointerDownEvent>(ev => { e.AddToClassList("out"); tagBusy = Mathf.Min(tagBusy, .25f); ev.StopPropagation(); });
        Enter(e, tags, stay); e.schedule.Execute(() => { stamp.AddToClassList("in"); }).StartingIn(430); e.schedule.Execute(() => { Sound.Play("press_stomp", .20f, 1.7f); if (pays > 0) Sound.Play("patience", .35f); Ui.Pop(stamp, -.4f, 1); }).StartingIn(560);
    }

    // ---- the phone ----------------------------------------------------------------------------

    void Talk(float dt)
    {
        if (isTyping)
        {
            talkBusy -= dt; if (talkBusy > 0) return;
            isTyping = false; typing.RemoveFromHierarchy(); typing = null; Say(typed); talkBusy = 1.1f + typed.Text.Length * .030f; return;
        }
        if (talkBusy > 0) { talkBusy -= dt; return; }
        if (talk.Count > 0)
        {
            var (b, first) = talk.Dequeue(); if (first && phone.childCount > 0) foreach (var old in new List<VisualElement>(phone.Children())) Leave(old);
            typed = b; isTyping = true; talkBusy = .55f + Mathf.Min(.9f, b.Text.Length * .016f); typing = Line(b.From, null); phone.Add(typing); typing.schedule.Execute(() => typing?.AddToClassList("in")).StartingIn(20); Sound.Play("type", .3f); quiet = 0; return;
        }
        if (phone.childCount > 0 && (quiet += dt) > (board.Tall && signLine.Count > 0 ? 2.4f : 4.5f)) { foreach (var old in new List<VisualElement>(phone.Children())) Leave(old); quiet = 0; }
    }

    static void Leave(VisualElement e) { if (e.ClassListContains("out")) return; e.AddToClassList("out"); e.schedule.Execute(() => e.RemoveFromHierarchy()).StartingIn(420); }

    VisualElement Line(Who who, string text)
    {
        bool him = who == Who.Otto; var face = Ui.Pic(!him ? "rhoda" : Game.S.Run > 1 ? "otto" : "otto_bare", "face"); VisualElement inside;
        if (text != null) inside = Ui.Text(text, "bubble-text");
        else { inside = Ui.Box("dots"); for (int i = 0; i < 3; i++) { var d = Ui.Box("typing-dot"); inside.Add(d); int at = i; d.schedule.Execute(() => d.EnableInClassList("up", (int)(Time.unscaledTime * 5) % 3 == at)).Every(90); } }
        var bubble = Ui.Box("bubble", inside).Frame(him ? "fr_him" : "fr_her"); return him ? Ui.Box("line him", bubble, face) : Ui.Box("line her", face, bubble);
    }

    void Say(Bubble b)
    {
        var e = Line(b.From, b.Text); e.AddToClassList("in"); phone.Add(e); Ui.Pop(e, .8f); Sound.Play("phone", .45f, b.From == Who.Otto ? 1.14f : 1); quiet = 0;
        while (phone.childCount > 4) phone.RemoveAt(0);
    }

    public void Step(float dt)
    {
        tagBusy -= dt; signBusy -= dt; bool calm = board.Open == null && !board.Street.Show.Blocking && !board.Hud.Titled && age > .4f; age += dt;
        if (calm && tagBusy <= 0 && tagLine.Count > 0) tagLine.Dequeue()();
        // On a tall screen signs and text messages have the same place, so they take turns.
        bool talking = board.Tall && (isTyping || phone.childCount > 0), signing = board.Tall && signBusy > 0;
        if (calm && signBusy <= 0 && signLine.Count > 0 && !talking) signLine.Dequeue()();
        if (calm && !signing || isTyping) Talk(dt);
        // With big letters there is not much street left, and then the signs move over a little and leave the counters free.
        var c = board.Shop.Cover; Root.style.right = c.z; float free = board.Width - c.z; signs.style.left = board.Tall || board.Low ? StyleKeyword.Null : Mathf.Clamp(860 - free, 0, Mathf.Max(0, free - 472));
    }
}
