using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>Sound, music, comfort, records and the way out.</summary>
public sealed class SettingsSheet : Sheet
{
    Label records; VisualElement over, sure, keys; Action look;

    public override void Build()
    {
        var page = Paper("Settings", "ic_gear", "fr_blue", "paper-small"); var set = Board.App.Settings;
        page.Add(Slider("ic_sound_on", "ic_sound_off", "Sound", set.Sound, v => { set.Sound = v; Sound.Volume = v; }, () => Sound.Play("honk_taxi", .5f)));
        page.Add(Slider("ic_music_on", "ic_music_off", "Music", set.Music, v => { set.Music = v; Music.Volume = v; }, null));
        page.Add(Switch("Calm picture", "No shaking and no wobbling lines", () => set.Calm, v => { set.Calm = v; set.Apply(Board.App); }));
        page.Add(Switch("No flashes", "Keeps bright flashes away", () => set.NoFlash, v => { set.NoFlash = v; set.Apply(Board.App); }));
        if (Buzz.Can) page.Add(Switch("Vibration", "Small knocks when something happens", () => set.Buzzes, v => { set.Buzzes = v; set.Apply(Board.App); Buzz.Play(Buzz.Kind.Knock); }));
        if (!Application.isMobilePlatform) page.Add(Switch("Full screen", null, () => Screen.fullScreen, v => Screen.fullScreen = v));
        page.Add(keys = Ui.Box("keys", Key("Space"), Ui.Text("press", "key-what"), Key("1"), Ui.Text("to", "key-what key-to"), Key("9"), Ui.Text("buy a sign", "key-what"), Key("Esc"), Ui.Text("close", "key-what")));
        page.Add(records = Ui.Text("", "records"));
        over = Ui.Button("fr_grey", "wide-btn", () => { over.Visible(false); sure.Visible(true); }, Ui.Pic("ic_trash", "btn-icon"), Ui.Text("Start over", "h btn-text"));
        sure = Ui.Box("sure", Ui.Text("Everything goes: the Shell, the flowers, the citations.", "sure-text"), Ui.Box("sure-row", Ui.Button("fr_white", "half-btn", () => { over.Visible(true); sure.Visible(false); }, Ui.Text("Keep it", "h btn-text")), Ui.Button("fr_red", "half-btn", () => Board.App.StartOver(), Ui.Text("Start over", "h btn-text light"))));
        page.Add(Ui.Box("sure-place", over, sure)); page.Add(Ui.Text($"There Was Traffic {Application.version}", "version"));
    }

    public override void Refresh()
    {
        over.Visible(true); sure.Visible(false); keys.Visible(!Application.isMobilePlatform && !Board.App.Hands.UsedTouch); look?.Invoke(); var s = Game.S;
        records.text = $"<b>{Num.Long(s.Presses)}</b>\u00a0presses\u00a0\u00a0·\u00a0 <b>{Num.Long(s.Opened)}</b>\u00a0vehicles\u00a0\u00a0·\u00a0 <b>{Num.Long(s.Collected)}</b>\u00a0things picked up\nWent back\u00a0<b>{s.GoneBack}</b>\u00a0{(s.GoneBack == 1 ? "time" : "times")}\u00a0\u00a0·\u00a0 late by\u00a0<b>{Num.Time(s.Seconds)}</b>";
    }

    public override void Closed() => Board.App.Write();

    static VisualElement Key(string name) => Ui.Box("key", Ui.Text(name, "key-name")).Frame("fr_white");

    static VisualElement Slider(string on, string off, string name, float value, Action<float> set, Action done)
    {
        var icon = Ui.Pic(value > .01f ? on : off, "set-icon"); var fill = Ui.Box("bar-fill"); var grip = Ui.Box("bar-grip").Frame("fr_dot"); var bar = Ui.Box("bar", Ui.Box("bar-track", fill), grip).Solid();
        void Put(float v) { value = Mathf.Clamp01(v); Ui.Fill(fill, value); grip.style.left = Length.Percent(value * 100); Ui.Show(icon, value > .01f ? on : off); }
        Put(value); bool held = false;
        bar.RegisterCallback<PointerDownEvent>(e => { held = true; bar.CapturePointer(e.pointerId); Put(e.localPosition.x / bar.resolvedStyle.width); set(value); });
        bar.RegisterCallback<PointerMoveEvent>(e => { if (held) { Put(e.localPosition.x / bar.resolvedStyle.width); set(value); } });
        bar.RegisterCallback<PointerUpEvent>(e => { if (!held) return; held = false; bar.ReleasePointer(e.pointerId); done?.Invoke(); });
        return Ui.Box("set", icon, Ui.Text(name, "h set-name"), bar);
    }

    VisualElement Switch(string name, string what, Func<bool> get, Action<bool> set)
    {
        bool value = false;
        var knob = Ui.Box("switch-knob").Frame("fr_dot"); var well = Ui.Box("switch", knob); var row = Ui.Box("set set-tap", Ui.Box("set-words", Ui.Text(name, "h set-name"), what == null ? null : Ui.Text(what, "set-what")), well).Solid();
        look += () => well.EnableInClassList("on", value = get()); Ui.Tap(row, () => { value = !value; well.EnableInClassList("on", value); set(value); }); return row;
    }
}

/// <summary>Otto has forgotten something: end this run and visit the Shell.</summary>
public sealed class BackSheet : Sheet
{
    Label what, gets, keeps; VisualElement go, otto;

    public override void Build()
    {
        var page = Paper("Go back for it", "ic_home", "fr_brown", "paper-small");
        page.Add(Ui.Box("back-top", otto = Ui.Pic("otto", "back-otto"), Ui.Box("back-says", what = Ui.Text("", "back-what")).Frame("fr_her")));
        page.Add(Ui.Box("back-list", Line("ic_patience", gets = Ui.Text("", "back-line")), Line("ic_roadworks", Ui.Text("The street rolls up behind him. All lanes and roadworks start again.", "back-line")), Line("ic_lettuce", keeps = Ui.Text("", "back-line")), Line("ic_heart", Ui.Text("The Shell, flowers, citations and everything you have found stay.", "back-line"))));
        page.Add(Ui.Box("sure-row", Ui.Button("fr_white", "half-btn", () => Board.Close(), Ui.Text("Not yet", "h btn-text")), go = Ui.Button("fr_yellow", "half-btn", Leave, Ui.Text("Go back", "h btn-text"))));
    }

    static VisualElement Line(string icon, Label text) => Ui.Box("back-row", Ui.Pic(icon, "back-icon"), text);

    /// <summary>"for the cake." or "to check the door."</summary>
    static string Errand(string what) => (what.StartsWith("to ") ? "" : "for ") + what + (what[^1] is '.' or '!' or '?' ? "" : ".");

    public override void Refresh()
    {
        Ui.Show(otto, Game.S.Run > 1 ? "otto" : "otto_bare");
        int more = 0; for (int i = 0; i < Content.ItemCount; i++) if (Game.CanClaim(i)) more += Game.ClaimWorth(i); int have = Game.S.Patience + more;
        what.text = Game.CanGoBack ? "He has forgotten something. He is going back " + Errand(Content.ErrandAfter(Game.S.Run).What) : "He has everything he needs. For now. Find something in the Lost & Found first.";
        gets.text = have == 1 ? "<b>1 Patience</b> to spend in the Shell." : $"<b>{have} Patience</b> to spend in the Shell." + (more > 0 ? $" {more} of it from claims that are ready." : "");
        keeps.text = Game.Now.Keep > 0 ? $"He keeps {Num.Percent(Game.Now.Keep)} of the lettuce: {Num.Short(Game.Kept)}." : "The lettuce stays behind.";
        go.SetEnabled(Game.CanGoBack); go.Frame(Game.CanGoBack ? "fr_yellow" : "fr_grey");
    }

    void Leave()
    {
        if (!Game.CanGoBack) return; Board.Close(); Board.Toasts.Clear();
        Board.Street.Show.GoHome(() => { Game.GoBack(); Board.App.Write(); Board.Show(new ShellSheet()); });
    }
}
