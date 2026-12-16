using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>The whole interface: how big it is, where it goes on wide and on tall screens, and which sheet is open.</summary>
public sealed class Board
{
    public readonly App App;
    public Game Game => App.Game;
    public Street Street => App.Street;

    readonly UIDocument doc; readonly PanelSettings panel;
    /// <summary>The part of the screen without notches and rounded corners.</summary>
    public readonly VisualElement Root;
    readonly VisualElement shade, dusk, veil;
    public readonly Hud Hud; public readonly Shop Shop; public readonly Toasts Toasts;
    /// <summary>Stars, confetti and flying icons, above everything else.</summary>
    public readonly Glitter Glitter;
    public readonly Curtain Curtain;
    public readonly Guide Guide;
    /// <summary>Goes from button to button when there is no pointer.</summary>
    public readonly Ring Ring;
    /// <summary>The pointer, if somebody uses a mouse.</summary>
    public readonly MouseGlove Mouse;

    /// <summary>In a browser the page tells how much room notches take: left, top, right, bottom, in pixels. And how many of those make an inch, for it may draw fewer than the display has.</summary>
    public static Vector4 Insets; public static float Dots;
    /// <summary>Portrait.</summary>
    public bool Tall { get; private set; }
    /// <summary>A phone on its side, or a window like one: everything is smaller and closer together.</summary>
    public bool Low { get; private set; }
    /// <summary>The round buttons stand beside the crosswalk button, because Otto fills their corner.</summary>
    public bool Near { get; private set; }
    /// <summary>How much room there is on the pavement between the crosswalk button and the signs, in interface units.</summary>
    public float Beside { get; private set; }
    /// <summary>Pixels for one interface unit.</summary>
    public float Scale { get; private set; } = 1;
    /// <summary>Size of Root in interface units.</summary>
    public float Width { get; private set; } = 1600;
    public float Height { get; private set; } = 900;
    /// <summary>What lies between Root and the edges of the screen, in interface units: left, top, right, bottom. Only phones have something there.</summary>
    public Vector4 Edge { get; private set; }
    /// <summary>Raised when the layout switches between wide and tall, or the room changes.</summary>
    public event Action Resized;

    /// <summary>The sheet on show, or null.</summary>
    public Sheet Open { get; private set; }
    /// <summary>The settings can be opened from everywhere. Whatever sheet was open before waits below them, and goes on when they are closed.</summary>
    public Sheet Below { get; private set; }
    Sheet closing; float closed, dotsSeen, sizeSeen, usual, most; bool padded, told, crowded; Vector4 cover; Vector2Int seen; Rect safe; bool first = true;

    public Board(App app)
    {
        App = app; panel = Resources.Load<PanelSettings>("UI/Panel"); panel.scaleMode = PanelScaleMode.ConstantPixelSize;
        var go = new GameObject("Interface"); doc = go.AddComponent<UIDocument>(); doc.panelSettings = panel;
        var all = doc.rootVisualElement; all.styleSheets.Add(Resources.Load<StyleSheet>("UI/street")); all.pickingMode = PickingMode.Ignore; Ui.Prepare(all);
        // The ring knows the way. The toolkit's own idea of arrow keys and controllers would only get in between.
        Deaf<NavigationMoveEvent>(all); Deaf<NavigationSubmitEvent>(all); Deaf<NavigationCancelEvent>(all);
        all.Add(Root = Ui.Box("root")); Fit();
        Root.Add(shade = Ui.Box("shade")); Root.Add(dusk = Ui.Box("shade")); Hud = new Hud(this); Shop = new Shop(this); Toasts = new Toasts(this);
        Root.Add(Shop.Root); Root.Add(Hud.Root); Root.Add(Toasts.Root); Root.Add((Guide = new Guide(this)).Root); Root.Add((Curtain = new Curtain(this)).Root); Root.Add(veil = Ui.Box("veil").Solid()); Root.Add(Ring = new Ring(this)); Root.Add(Glitter = new Glitter()); veil.Visible(false); all.Add(Mouse = new MouseGlove(this));
        if (Game.InShell) Show(new ShellSheet());
        app.Hands.OverUi = Over;
    }

    static void Deaf<T>(VisualElement e) where T : EventBase<T>, new() => e.RegisterCallback<T>(ev => { ev.StopPropagation(); e.panel?.focusController?.IgnoreEvent(ev); }, TrickleDown.TrickleDown);

    bool Over(Vector2 screen)
    {
        if (Open != null) return true;
        var p = RuntimePanelUtils.ScreenToPanel(doc.rootVisualElement.panel, new Vector2(screen.x, Screen.height - screen.y));
        // The veil is only there for a pointer that nobody sees. A finger goes through it.
        veil.pickingMode = PickingMode.Ignore; var hit = doc.rootVisualElement.panel.Pick(p); veil.pickingMode = PickingMode.Position; return hit != null;
    }

    void Fit()
    {
        var now = new Vector2Int(Mathf.Max(64, Screen.width), Mathf.Max(64, Screen.height)); var s = Screen.safeArea; if (Insets != Vector4.zero) s = Rect.MinMaxRect(Insets.x, Insets.w, now.x - Insets.z, now.y - Insets.y); bool web = Application.platform == RuntimePlatform.WebGLPlayer, phone = Application.isMobilePlatform; float dots = Screen.dpi > 20 ? Screen.dpi : 96;
        // Those are the dots of the display. With a lower resolution each point of the picture covers several of them, and a page draws with fewer, too.
        if (web && Dots > 0) dots = Dots; else if (Picture.Desktop && Screen.fullScreen) dots *= now.x / (float)Picture.Wide;
#if UNITY_EDITOR
        dots = Dev.Dots; phone = Dev.Phone;
#endif
        // A window that is dragged to another screen keeps its size but not its dots.
        float size = App.Settings.Size; if (!first && now == seen && s == safe && dots == dotsSeen && size == sizeSeen) return;
        seen = now; safe = s; dotsSeen = dots; sizeSeen = size; first = false; float w = now.x, h = now.y;
        var notch = new Vector4(s.width > 0 ? s.xMin : 0, s.height > 0 ? h - s.yMax : 0, s.width > 0 ? w - s.xMax : 0, s.height > 0 ? s.yMin : 0);
        (Tall, Low, usual, most) = Measure(w, h, notch, dots / (phone && !web ? 160f : 96f), phone);
        Scale = Scaled(size); panel.scale = Scale; Edge = notch / Scale; Width = w / Scale - Edge.x - Edge.z; Height = h / Scale - Edge.y - Edge.w;
        Root.style.left = Edge.x; Root.style.top = Edge.y; Root.style.right = Edge.z; Root.style.bottom = Edge.w;
        Root.EnableInClassList("tall", Tall); Root.EnableInClassList("wide", !Tall); Root.EnableInClassList("low", Low); Root.EnableInClassList("snug", Low && Width < 760 || Tall && Width < 385);
        // The round buttons belong into the corner behind Otto. Where he fills it himself, they go to the other side of the crosswalk button.
        float free = Width - (Low ? 306 : 376), otto = Mathf.Min(Height / (Height > free * 1.05f ? 9.3f : 8.4f), free / 6.8f); crowded = !Tall && free / 2 - 3.67f * otto < (Low ? 122 : 168); Beside = free / 2 - 1.12f * otto - 8;
        Resized?.Invoke();
    }

    /// <summary>
    /// What there is room for on a screen of w times h pixels: whether it is tall or low, how many pixels an interface unit usually gets there, and how many it can get at most.
    /// css: how many of them are one of those units that phones and browsers count in.
    /// </summary>
    public static (bool tall, bool low, float usual, float most) Measure(float w, float h, Vector4 notch, float css, bool phone)
    {
        // A finger needs the same room on every screen, so there is a smallest size in real inches; big screens get a bigger picture.
        bool tall = h > w * 1.05f; float across = w - notch.x - notch.z, up = h - notch.y - notch.w, fit = tall ? Mathf.Min(w / 430, h / 820) : Mathf.Min(h / 900, w / 1360), usual = Mathf.Max(fit, css * (phone ? .90f : .70f));
        // What the player wants never changes the layout itself, or a small tablet would get smaller signs from asking for bigger ones. And nothing gets so big that it no longer fits.
        float small = Mathf.Min(up / 350, across / 720); bool low = !tall && up / Mathf.Min(usual, small) < 620; return (tall, low, usual, tall ? Mathf.Min(across / 350, up / 620) : low ? small : Mathf.Min(up / 620, across / 960));
    }

    /// <summary>Pixels for one interface unit on this screen, for somebody who wants everything this big.</summary>
    public float Scaled(float size) => Mathf.Max(.25f, Mathf.Min(usual * size, most));

    /// <summary>Where a point of the street is on Root, in interface units from its upper left corner.</summary>
    public Vector2 ToPanel(Vector2 street)
    {
        var p = Street.View.ToScreen(street); return new Vector2(p.x / Scale - Root.resolvedStyle.left, (Screen.height - p.y) / Scale - Root.resolvedStyle.top);
    }

    /// <summary>Opens a sheet over the street, or the settings over another sheet.</summary>
    public void Show(Sheet sheet)
    {
        bool over = sheet is SettingsSheet && Open != null; if (!over) while (Open != null) Close(); if (closing == sheet) Finish(); if (over) Below = Open; var dark = over ? dusk : shade;
        Open = sheet; sheet.Board = this; if (!sheet.Built) { sheet.Root = Ui.Box("sheet"); sheet.Build(); sheet.Built = true; }
        dark.BringToFront(); Root.Add(sheet.Root); veil.BringToFront(); Ring.BringToFront(); Glitter.BringToFront(); sheet.Refresh(); Street.Listening = false; App.Hands.Open(); if (App.Hands.Hammering) veil.Visible(true); Sound.Play("open_panel", .55f);
        sheet.Root.RemoveFromClassList("in"); sheet.Root.schedule.Execute(() => { if (Open == sheet || Below == sheet) { sheet.Root.AddToClassList("in"); dark.AddToClassList("in"); } }).StartingIn(16);
    }

    public void Close()
    {
        if (Open == null) return; if (closing != null) Finish();
        closing = Open; Open = Below; Below = null; closed = 0; closing.Root.RemoveFromClassList("in"); (Open == null ? shade : dusk).RemoveFromClassList("in"); Street.Listening = Open == null; App.Hands.Settle(); Sound.Play("close_panel", .45f); closing.Closed();
    }

    void Finish() { closing.Root.RemoveFromHierarchy(); closing = null; }

    /// <summary>The way in and out of the menus without a pointer.</summary>
    void Buttons()
    {
        var hands = App.Hands; bool pad = hands.Grip == Grip.Pad; Root.EnableInClassList("pad", pad); Root.EnableInClassList("steers", hands.Steers);
        if (pad && !told && Open == null) { told = true; Toasts.Explain(); } if (padded && hands.Pad.Lost) Toasts.Gone(); padded = pad;
        // A mouse that nobody holds must not keep something lit up, and whoever is hammering on the button must not hit a menu that has just opened in front of it.
        veil.Visible(hands.Steers && UnityEngine.InputSystem.Mouse.current != null || Open != null && hands.Hammering);
        if (Open == null) { if (hands.Menu) Show(new SettingsSheet()); else if (!Street.Show.Blocking) Hud.Cross(hands.Cross); }
        else if (Open.CanClose && (hands.Back || hands.Menu && Open is SettingsSheet)) Close();
        else if (hands.Menu && !Open.Leaving) Show(new SettingsSheet());
    }

    public void Step(float dt)
    {
        Fit(); Ui.Step(dt); bool near = crowded && (Street.View.Tall || !Street.Together); if (near != Near) { Near = near; Root.EnableInClassList("near", near); } Street.View.Near = near;
        if (closing != null && (closed += dt) > .26f) Finish();
        Buttons(); Ring.Step(dt); Open?.Step(dt); Hud.Step(dt); Shop.Step(dt); Toasts.Step(dt); Guide.Step(dt); Curtain.Step(dt); Glitter.Calm = App.Settings.Calm; Glitter.Step(dt); Mouse.Step(dt);
        // The street slides over when the shop comes in.
        var want = Curtain.Cover ?? Shop.Cover; cover = first ? want : Vector4.Lerp(want, cover, Mathf.Exp(-9 * dt)); float l = (Root.resolvedStyle.left) * Scale, r = Root.resolvedStyle.right * Scale, b = Root.resolvedStyle.bottom * Scale;
        var v = Street.View; v.CoverRight = cover.z > .5f ? cover.z * Scale + (float.IsNaN(r) ? 0 : r) : 0; v.CoverTop = cover.y > .5f ? cover.y * Scale : 0; v.CoverBottom = cover.w > .5f ? cover.w * Scale + (float.IsNaN(b) ? 0 : b) : 0;
    }
}

/// <summary>Something that opens over the street and is closed again.</summary>
public abstract class Sheet
{
    public Board Board; public VisualElement Root; public bool Built;
    protected Game Game => Board.Game;
    /// <summary>False while the player has to choose.</summary>
    public virtual bool CanClose => true;
    /// <summary>It is on its way out by itself, and nothing should open in front of it.</summary>
    public virtual bool Leaving => false;
    /// <summary>The mouse has got hold of the picture in it and moves it around.</summary>
    public virtual bool Dragged => false;
    /// <summary>Makes everything, once.</summary>
    public abstract void Build();
    /// <summary>Fills in the current state. Called when it opens and whenever it should look again.</summary>
    public virtual void Refresh() { }
    public virtual void Step(float dt) { }
    public virtual void Closed() { }

    /// <summary>Where the ring begins. Null: at the first thing there is.</summary>
    public virtual VisualElement First => null;
    /// <summary>Everything the ring can go to right now.</summary>
    public virtual void Stops(List<Stop> into) => Ring.Gather(Root, into);
    /// <summary>Called before the ring does anything with the controller or the arrow keys. True: the sheet looks after them itself at the moment, and there is no ring.</summary>
    public virtual bool Steer(Hands hands) => false;

    /// <summary>The round cross that closes a sheet. The ring passes it by, because there is a button for that.</summary>
    protected VisualElement Cross(string css = "cross", string pic = "cross-pic", Action leave = null) { var e = Ui.Button("fr_round", css, leave ?? (() => Board.Close()), Ui.Pic("ic_close", pic), Ui.Glyph("pad_b", "glyph-cross"), Ui.KeyGlyph("key_esc", "glyph-cross")); e.userData = null; return e; }

    /// <summary>The usual sheet: a paper board with a sign for its title and a round cross to close it. Returns the place for the content.</summary>
    protected VisualElement Paper(string title, string icon, string sign = "fr_sign", string css = null)
    {
        Root.Solid(); Root.RegisterCallback<ClickEvent>(e => { if (e.target == Root && CanClose) Board.Close(); });
        var inside = Ui.Box("paper-in");
        Root.Add(Ui.Box("paper").Css(css).Frame("fr_paper").Solid().With(inside, Ui.Box("paper-title", icon == null ? null : Ui.Pic(icon, "paper-icon"), Ui.Text(title, "h paper-name")).Frame(sign), Cross()));
        return inside;
    }
}
