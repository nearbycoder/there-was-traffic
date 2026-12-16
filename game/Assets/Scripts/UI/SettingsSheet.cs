using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>Everything that can be set, on four pages: general, sound, display and controls. What there is to choose depends on the device.</summary>
public sealed class SettingsSheet : Sheet
{
    static readonly float[] parts = { .5f, .75f, 1 }, scales = { .85f, 1, 1.2f, 1.4f };
    static readonly string[] scaleNames = { "Small", "Normal", "Large", "Very large" };
    static readonly float[] pointers = { 0, .75f, 1, 1.35f };
    static readonly string[] pointerNames = { "Arrow", "Small glove", "Glove", "Large glove" };
    const string everywhere = "Lost\u00a0&\u00a0Found, Flowers, Citations, Go\u00a0back";

    /// <summary>The page that was open last.</summary>
    static int now;

    readonly List<VisualElement> tabs = new(), pages = new(), kinds = new(), lists = new(); readonly List<int> rates = new(), steps = new(); List<Vector2Int> sizes = new();
    Settings set; ScrollView window; VisualElement strip, over, sure, keep, buzz, asks, hush; readonly VisualElement[] speeds = new VisualElement[2]; Label records; Action look; int kind = -1, wanted; float wait, asked; bool full; Vector2Int size;

    public override void Build()
    {
        set = Board.App.Settings; strip = Ui.Box("set-tabs"); window = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped, mouseWheelScrollSize = 60 }.Css("set-window");
        Paper("Settings", "ic_gear", "fr_blue", "paper-set").Add(Ui.Box("set-body", strip, window));
        Page("ic_gear", "General", General()); Page("ic_sound_on", "Sound", Sounds()); Page("ic_screen", "Display", Display()); Page("ic_pad", "Controls", Controls());
        strip.Add(Ui.Glyph("pad_lb", "glyph-tab glyph-tab-a")); strip.Add(Ui.Glyph("pad_rb", "glyph-tab glyph-tab-b")); Turn(now);
    }

    // ---- the pages --------------------------------------------------------------------------------

    void Page(string icon, string name, VisualElement page)
    {
        int at = pages.Count; var tab = Ui.Button("fr_white", "set-tab", () => Turn(at), Ui.Pic(icon, "set-tab-icon"), Ui.Text(name, "h set-tab-name")); ((Stop)tab.userData).Look = on => { if (on) Turn(at); };
        tabs.Add(tab); strip.Add(tab); pages.Add(page.Css("set-page")); window.Add(page);
    }

    void Turn(int to)
    {
        now = to; asks = null; window.scrollOffset = Vector2.zero; for (int i = 0; i < pages.Count; i++) { pages[i].Visible(i == now); tabs[i].EnableInClassList("on", i == now); tabs[i].Frame(i == now ? "fr_yellow" : "fr_white"); }
    }

    VisualElement General()
    {
        buzz = Switch(null, "Vibration", "Small knocks when something happens", () => set.Buzzes, v => { set.Buzzes = v; set.Apply(Board.App); Buzz.Play(Buzz.Kind.Knock); });
        over = Ui.Button("fr_grey", "wide-btn", () => Sure(true), Ui.Pic("ic_trash", "btn-icon"), Ui.Text("Start over", "h btn-text"));
        sure = Ui.Box("sure", Ui.Text("Everything goes: the Shell, the flowers, the\u00a0citations.", "sure-text"), Ui.Box("sure-row", keep = Ui.Button("fr_white", "half-btn", () => Sure(false), Ui.Text("Keep it", "h btn-text")), Ui.Button("fr_red", "half-btn", () => Board.App.StartOver(), Ui.Text("Start over", "h btn-text light"))));
        return Ui.Box(null, Switch(null, "Calm picture", "No shaking and no wobbling lines", () => set.Calm, v => { set.Calm = v; set.Apply(Board.App); }), Switch(null, "No flashes", "Keeps bright flashes away", () => set.NoFlash, v => { set.NoFlash = v; set.Apply(Board.App); }), buzz,
            records = Ui.Text("", "records"), Ui.Box("sure-place", over, sure), Ui.Text($"There Was Traffic {Application.version}", "version"));
    }

    void Sure(bool ask) { over.Visible(!ask); sure.Visible(ask); asks = ask ? keep : over; Board.Ring.Restart(); }

    VisualElement Sounds() => Ui.Box(null, hush = Ui.Text("Browsers stay silent until somebody clicks or presses a key. Once is enough.", "set-hush"),
        Loud("ic_music", "Music", () => set.MusicOn, v => set.MusicOn = v, () => set.Music, v => set.Music = v, null),
        Loud("ic_sound", "Sound effects", () => set.SoundOn, v => set.SoundOn = v, () => set.Sound, v => set.Sound = v, () => Sound.Play("honk_taxi", .5f)));

    /// <summary>A switch, and below it how loud. Whoever moves the bar wants to hear something.</summary>
    VisualElement Loud(string icon, string name, Func<bool> on, Action<bool> turn, Func<float> get, Action<float> put, Action sample)
    {
        var sign = Ui.Pic(null, "set-icon"); var bar = Slider(null, get, v => { put(v); turn(v > .005f); set.Apply(Board.App); look(); }, sample);
        look += () => { Ui.Show(sign, icon + (on() ? "_on" : "_off")); bar.EnableInClassList("quiet", !on()); };
        return Ui.Box("set-loud", Switch(sign, name, null, on, v => { turn(v); if (v && get() < .05f) put(.5f); set.Apply(Board.App); look(); if (v) sample?.Invoke(); }), bar);
    }

    VisualElement Display()
    {
        var page = Ui.Box(null); bool web = Picture.Web;
        if (Picture.CanFill) page.Add(Switch(null, "Full screen", web ? "A browser allows it only after a click or a key" : null, () => Screen.fullScreen, v => { wait = 0; Picture.Fill(v, set); asked = 1.6f; }));
        if (Picture.Desktop) page.Add(Chooser("Resolution", null, () => sizes.Count, () => wanted, i => Name(sizes[i]), i => { wanted = i; wait = .6f; }));
        else page.Add(Chooser("Resolution", "Fewer points are easier on the battery", () => parts.Length, () => Near(parts, set.Sharp), i => Name(Part(parts[i])), i => { set.Sharp = parts[i]; set.Apply(Board.App); }));
        page.Add(Chooser("Frame rate", null, () => rates.Count, () => Mathf.Max(0, rates.IndexOf(rates.Contains(set.Rate) ? set.Rate : 0)), i => Picture.Name(rates[i]), i => { set.Rate = rates[i]; set.Apply(Board.App); }));
        page.Add(Chooser("Interface", "Signs, texts and buttons", () => steps.Count, Step, i => scaleNames[steps[i]], i => set.Size = scales[steps[i]]));
        // Phones and tablets draw the pointer themselves.
        if (!Hands.Fingers) page.Add(Chooser("Mouse pointer", null, () => pointers.Length, () => Near(pointers, set.Pointer), i => pointerNames[i], i => set.Pointer = pointers[i])); return page;
        int Step() { int want = Near(scales, set.Size), best = 0; for (int i = 0; i < steps.Count; i++) if (steps[i] <= want) best = i; return best; }
    }

    /// <summary>Not every screen has room for every size. One that would look like the one before is left out.</summary>
    void Steps() { steps.Clear(); for (int i = 0; i < scales.Length; i++) if (i == 0 || Board.Scaled(scales[i]) > 1.04f * Board.Scaled(scales[steps[^1]])) steps.Add(i); }

    static string Name(Vector2Int s) => $"{s.x} × {s.y}";
    static Vector2Int Part(float part) => new(Mathf.RoundToInt(Screen.width * part), Mathf.RoundToInt(Screen.height * part));
    static int Near(float[] all, float value) { int best = 0; for (int i = 1; i < all.Length; i++) if (Mathf.Abs(all[i] - value) < Mathf.Abs(all[best] - value)) best = i; return best; }

    VisualElement Controls()
    {
        var row = Ui.Box("kinds"); var page = Ui.Box(null, row);
        Kind("ic_touch", "Touch", Ui.Box("acts acts-big", Act("Tap the button, the vehicles and the signs", "touch_tap"), Act("Hold the button to keep pressing", "touch_hold"), Act("Sweep over the road to pick things up", "touch_sweep")));
        Kind("ic_keys", "Keys & mouse", Ui.Box("acts", Act("Click the button, the vehicles and the signs. Hold to keep pressing", "mouse_click"), Act("Pass over things to pick them up", "mouse_move"), Act("Presses the button, as Enter and the letters do", "Space"), Act("Buy a sign, from the top down", "1", "9"), Act("No mouse? Move a glove, and open the nearest vehicle", "key_arrows", "Tab"), Act(everywhere, "Shift", "key_arrows"), Act("The settings, and out of any menu", "Esc")));
        Kind("ic_pad", "Controller", Ui.Box("pads",
            Ui.Pic("pad_whole", "pads-whole"),
            Ui.Box("pads-side", Act("Press the button.\nHold to keep pressing", "pad_a"), Act("Open the nearest vehicle", "pad_x"), Act("Buy the sign.\nHold for more", "pad_y"), Act("Back", "pad_b")),
            Ui.Box("pads-side", Act("Move the glove.\nIt picks things up", "pad_ls"), Act("Choose a sign", "pad_lb", "pad_rb"), Act(everywhere, "pad_dpad"), Act("Settings", "pad_menu"))));
        page.Add(speeds[0] = Speed("Speed of the arrow keys")); page.Add(speeds[1] = Speed("Speed of the glove")); return page;

        VisualElement Speed(string name) => Slider(name, () => Mathf.Log(set.Glove, 2) / 2 + .5f, v => { set.Glove = Mathf.Pow(2, (v - .5f) * 2); set.Apply(Board.App); look(); }, null);
        void Kind(string icon, string name, VisualElement list)
        {
            int at = kinds.Count; var tab = Ui.Button("fr_white", "kind", () => Pick(at), Ui.Pic(icon, "kind-icon"), Ui.Text(name, "h kind-name")); ((Stop)tab.userData).Look = on => { if (on) Pick(at); };
            kinds.Add(tab); row.Add(tab); lists.Add(list); page.Add(list);
        }
    }

    void Pick(int to)
    {
        kind = to; for (int i = 0; i < kinds.Count; i++) { lists[i].Visible(i == to); kinds[i].EnableInClassList("on", i == to); kinds[i].Frame(i == to ? "fr_yellow" : "fr_white"); } for (int i = 0; i < 2; i++) speeds[i].Visible(to == i + 1);
    }

    // ---- what they are made of ----------------------------------------------------------------------

    static VisualElement Words(string name, string what) => Ui.Box("set-words", Ui.Text(name, "h set-name"), what == null ? null : Ui.Text(what, "set-what"));

    VisualElement Switch(VisualElement icon, string name, string what, Func<bool> get, Action<bool> put)
    {
        bool value = false; var well = Ui.Box("switch", Ui.Box("switch-knob").Frame("fr_dot")); var row = Ui.Box("set set-tap", icon, Words(name, what), well).Solid(); look += () => well.EnableInClassList("on", value = get());
        var stop = Ui.Tap(row, () => Put(!value)); stop.Turn = way => { if (Board.Low || value == way > 0) return false; stop.Tap(); return true; }; return row;
        void Put(bool v) { well.EnableInClassList("on", value = v); put(v); }
    }

    /// <summary>A bar from 0 to 1. done: when it has been let go.</summary>
    VisualElement Slider(string name, Func<float> get, Action<float> put, Action done)
    {
        var fill = Ui.Box("bar-fill"); var grip = Ui.Box("bar-grip").Frame("fr_dot"); var bar = Ui.Box("bar", Ui.Box("bar-track", fill), grip).Solid(); var row = Ui.Box("set", name == null ? null : Ui.Text(name, "h set-name"), bar); bool held = false; look += Look;
        bar.RegisterCallback<PointerDownEvent>(e => { held = true; bar.CapturePointer(e.pointerId); e.StopPropagation(); Put(e.localPosition.x / bar.resolvedStyle.width); });
        bar.RegisterCallback<PointerMoveEvent>(e => { if (held) Put(e.localPosition.x / bar.resolvedStyle.width); });
        bar.RegisterCallback<PointerUpEvent>(e => { if (!held) return; held = false; bar.ReleasePointer(e.pointerId); done?.Invoke(); });
        row.userData = new Stop { At = row, Sign = "pad_dpad", Turn = way => { float was = get(); Put(Mathf.Round(was * 10 + way) / 10); if (Mathf.Abs(get() - was) < .01f) return false; if (done != null) done(); else Sound.Play("tab", .4f, 1 + .3f * get(), 0, .03f); return true; } }; return row;
        void Put(float v) { put(Mathf.Clamp01(v)); Look(); }
        void Look() { float v = Mathf.Clamp01(get()); Ui.Fill(fill, v); grip.style.left = Length.Percent(v * 100); }
    }

    /// <summary>One of several: the arrows go through them. A tap on the line takes the next, but not the button of the controller: that one says "yes" everywhere else, and here the value is right already.</summary>
    VisualElement Chooser(string name, string what, Func<int> count, Func<int> at, Func<int, string> label, Action<int> put)
    {
        var value = Ui.Text("", "h pick-value"); VisualElement less = null, more = null; less = Arrow("pick-less", -1); more = Arrow("pick-more", 1); var row = Ui.Box("set set-tap", Words(name, what), Ui.Box("pick", less, value, more)).Solid(); look += Look;
        Ui.Tap(row, () => { if (count() > 0) { put((at() + 1) % count()); Look(); } }); var stop = new Stop { At = row, Tap = () => { Ui.Pop(value, .5f); Sound.Play("tab", .4f, 1, 0, .03f); } }; row.userData = stop; stop.Sign = "pad_dpad"; stop.Turn = way => { if (!Go(way)) return false; Sound.Play("tab", .5f, 1 + .08f * way, 0, .03f); return true; }; return row;
        VisualElement Arrow(string css, int way) { var e = Ui.Button("fr_white", "pick-arrow " + css, () => Go(way), Ui.Pic("ic_arrow", "pick-icon")); e.userData = null; return e; }
        bool Go(int way) { int to = at() + way; if (to < 0 || to >= count()) return false; put(to); Look(); return true; }
        void Look() { int i = at(); if (i < 0 || i >= count()) return; value.Say(label(i)); less.EnableInClassList("end", i == 0); more.EnableInClassList("end", i == count() - 1); }
    }

    /// <summary>One thing the player can do: the symbols or keys for it, and what happens.</summary>
    static VisualElement Act(string what, params string[] signs)
    {
        var left = Ui.Box("act-signs"); foreach (var s in signs) { if (left.childCount > 0 && !s.Contains('_') && signs[0].Length == 1) left.Add(Ui.Text("to", "act-to")); left.Add(s.Contains('_') ? Ui.Pic(s, "act-sign") : Ui.Box("key", Ui.Text(s, "key-name")).Frame("fr_white")); }
        return Ui.Box("act", left, Ui.Text(what, "act-what"));
    }

    // ---- life ---------------------------------------------------------------------------------------

    public override void Refresh()
    {
        Board.Resized -= Lay; Board.Resized += Lay; Sure(false); asks = null; Watch(); rates.Clear(); rates.AddRange(Picture.Rates()); Pick(Board.App.Hands.Grip switch { Grip.Touch => 0, Grip.Pad => 2, _ => 1 }); Lay();
    }

    void Lay()
    {
        Steps(); look(); var s = Game.S; string dot = "~~·~ ", presses = $"<b>{Num.Long(s.Presses)}</b>~presses{dot}<b>{Num.Long(s.Opened)}</b>~vehicles", things = $"<b>{Num.Long(s.Collected)}</b>~things~picked~up", back = $"Went~back~<b>{s.GoneBack}</b>~{(s.GoneBack == 1 ? "time" : "times")}{dot}late~by~<b>{Num.Time(s.Seconds)}</b>";
        records.text = (presses + (Board.Tall ? "\n" : dot) + things + "\n" + back).Replace('~', '\u00a0');
    }

    void Watch() { full = Screen.fullScreen; size = Picture.Now; if (Picture.Desktop) { sizes = Picture.Sizes(); wanted = sizes.IndexOf(size); } }

    public override void Step(float dt)
    {
        buzz.Visible(Buzz.Can); hush.Visible(!Sound.Allowed && (set.MusicOn || set.SoundOn));
        // Somebody may step through many sizes on the way to the right one.
        if (wait > 0 && (wait -= dt) <= 0) { Picture.Resize(sizes[wanted], set); asked = 1.5f; }
        // The window also changes without us, a moment after it has been asked to, or not at all.
        if (wait <= 0 && (asked > 0 && (asked -= dt) <= 0 || Screen.fullScreen != full || Picture.Now != size)) { Watch(); look(); }
    }

    public override void Closed() { Board.Resized -= Lay; if (wait > 0) { wait = 0; Picture.Resize(sizes[wanted], set); } Board.App.Write(); }

    // ---- without a pointer ----------------------------------------------------------------------------

    public override VisualElement First => asks ?? (now == 3 ? kinds[kind] : FirstIn(pages[now]));
    static VisualElement FirstIn(VisualElement e) { foreach (var c in e.Children()) { if (c.resolvedStyle.display == DisplayStyle.None) continue; if (c.userData is Stop) return c; if (FirstIn(c) is { } deeper) return deeper; } return null; }

    /// <summary>From a page the only way to the tabs is its own one: the others would turn it. Once the ring is up there, it goes to all of them. The same with the three kinds of controls.</summary>
    public override void Stops(List<Stop> into)
    {
        base.Stops(into); var on = Board.Ring.On?.At; bool above = tabs.Contains(on), among = kinds.Contains(on);
        into.RemoveAll(s => !above && tabs.IndexOf(s.At) is var t && t >= 0 && t != now || !among && kinds.IndexOf(s.At) is var k && k >= 0 && k != kind);
    }

    /// <summary>The shoulder buttons turn the pages.</summary>
    public override bool Steer(Hands hands)
    {
        int way = (hands.Pad.Began(PadKey.Rb) ? 1 : 0) - (hands.Pad.Began(PadKey.Lb) ? 1 : 0); if (way == 0) return false;
        Sound.Play("tab", .5f, 1, 0, .03f); Turn((now + way + pages.Count) % pages.Count); Board.Ring.Restart(); return false;
    }
}
