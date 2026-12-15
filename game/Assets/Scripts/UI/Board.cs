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
    readonly VisualElement shade;
    public readonly Hud Hud; public readonly Shop Shop; public readonly Toasts Toasts;
    /// <summary>Stars, confetti and flying icons, above everything else.</summary>
    public readonly Glitter Glitter;
    public readonly Curtain Curtain;
    public readonly Guide Guide;

    /// <summary>In a browser the page tells how much room notches take: left, top, right, bottom, in pixels.</summary>
    public static Vector4 Insets;
    /// <summary>Portrait.</summary>
    public bool Tall { get; private set; }
    /// <summary>Pixels for one interface unit.</summary>
    public float Scale { get; private set; } = 1;
    /// <summary>Size of Root in interface units.</summary>
    public float Width { get; private set; } = 1600;
    public float Height { get; private set; } = 900;
    /// <summary>Raised when the layout switches between wide and tall, or the room changes.</summary>
    public event Action Resized;

    /// <summary>The sheet on show, or null.</summary>
    public Sheet Open { get; private set; }
    Sheet closing; float closed, dotsSeen; Vector4 cover; Vector2Int seen; Rect safe; bool first = true;

    public Board(App app)
    {
        App = app; panel = Resources.Load<PanelSettings>("UI/Panel"); panel.scaleMode = PanelScaleMode.ConstantPixelSize;
        var go = new GameObject("Interface"); doc = go.AddComponent<UIDocument>(); doc.panelSettings = panel;
        var all = doc.rootVisualElement; all.styleSheets.Add(Resources.Load<StyleSheet>("UI/street")); all.pickingMode = PickingMode.Ignore; Ui.Prepare(all);
        all.Add(Root = Ui.Box("root")); Fit();
        Root.Add(shade = Ui.Box("shade")); Hud = new Hud(this); Shop = new Shop(this); Toasts = new Toasts(this);
        Root.Add(Shop.Root); Root.Add(Hud.Root); Root.Add(Toasts.Root); Root.Add((Guide = new Guide(this)).Root); Root.Add((Curtain = new Curtain(this)).Root); Root.Add(Glitter = new Glitter());
        if (Game.InShell) Show(new ShellSheet());
        app.Hands.OverUi = Over;
    }

    bool Over(Vector2 screen)
    {
        if (Open != null) return true;
        var p = RuntimePanelUtils.ScreenToPanel(doc.rootVisualElement.panel, new Vector2(screen.x, Screen.height - screen.y));
        return doc.rootVisualElement.panel.Pick(p) != null;
    }

    void Fit()
    {
        var now = new Vector2Int(Mathf.Max(64, Screen.width), Mathf.Max(64, Screen.height)); var s = Screen.safeArea; if (Insets != Vector4.zero) s = Rect.MinMaxRect(Insets.x, Insets.w, now.x - Insets.z, now.y - Insets.y); bool web = Application.platform == RuntimePlatform.WebGLPlayer, phone = Application.isMobilePlatform; float dots = Screen.dpi > 20 ? Screen.dpi : 96;
#if UNITY_EDITOR
        dots = Dev.Dots; phone = Dev.Phone;
#endif
        // A window that is dragged to another screen keeps its size but not its dots.
        if (!first && now == seen && s == safe && dots == dotsSeen) return;
        seen = now; safe = s; dotsSeen = dots; first = false; float w = now.x, h = now.y; Tall = h > w * 1.05f;
        // A finger needs the same room on every screen, so there is a smallest size in real inches; big screens get a bigger picture.
        float css = dots / (phone && !web ? 160f : 96f), fit = Tall ? Mathf.Min(w / 430f, h / 820f) : Mathf.Min(h / 900f, w / 1360f), least = css * (phone ? .90f : .70f), most = Tall ? w / 350f : Mathf.Min(h / 350f, w / 660f);
        Scale = Mathf.Max(.25f, Mathf.Min(Mathf.Max(fit, least), most)); panel.scale = Scale;
        float l = s.width > 0 ? s.xMin : 0, r = s.width > 0 ? w - s.xMax : 0, t = s.height > 0 ? h - s.yMax : 0, b = s.height > 0 ? s.yMin : 0;
        Root.style.left = l / Scale; Root.style.right = r / Scale; Root.style.top = t / Scale; Root.style.bottom = b / Scale;
        Width = (w - l - r) / Scale; Height = (h - t - b) / Scale;
        Root.EnableInClassList("tall", Tall); Root.EnableInClassList("wide", !Tall); Root.EnableInClassList("low", !Tall && Height < 620);
        Resized?.Invoke();
    }

    /// <summary>Where a point of the street is on Root, in interface units from its upper left corner.</summary>
    public Vector2 ToPanel(Vector2 street)
    {
        var p = Street.View.ToScreen(street); return new Vector2(p.x / Scale - Root.resolvedStyle.left, (Screen.height - p.y) / Scale - Root.resolvedStyle.top);
    }

    /// <summary>Opens a sheet over the street.</summary>
    public void Show(Sheet sheet)
    {
        if (Open != null) Close(); if (closing == sheet) Finish();
        Open = sheet; sheet.Board = this; if (!sheet.Built) { sheet.Root = Ui.Box("sheet"); sheet.Build(); sheet.Built = true; }
        shade.BringToFront(); Root.Add(sheet.Root); Glitter.BringToFront(); sheet.Refresh(); Street.Listening = false; Sound.Play("open_panel", .55f);
        sheet.Root.RemoveFromClassList("in"); sheet.Root.schedule.Execute(() => { if (Open == sheet) { sheet.Root.AddToClassList("in"); shade.AddToClassList("in"); } }).StartingIn(16);
    }

    public void Close()
    {
        if (Open == null) return; if (closing != null) Finish();
        closing = Open; Open = null; closed = 0; closing.Root.RemoveFromClassList("in"); shade.RemoveFromClassList("in"); Street.Listening = true; Sound.Play("close_panel", .45f); closing.Closed();
    }

    void Finish() { closing.Root.RemoveFromHierarchy(); closing = null; }

    public void Step(float dt)
    {
        Fit(); Ui.Step(dt);
        if (closing != null && (closed += dt) > .26f) Finish();
        if (App.Hands.Back) { if (Open != null) { if (Open.CanClose) Close(); } else Show(new SettingsSheet()); }
        Open?.Step(dt); Hud.Step(dt); Shop.Step(dt); Toasts.Step(dt); Guide.Step(dt); Curtain.Step(dt); Glitter.Calm = App.Settings.Calm; Glitter.Step(dt);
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
    /// <summary>Makes everything, once.</summary>
    public abstract void Build();
    /// <summary>Fills in the current state. Called when it opens and whenever it should look again.</summary>
    public virtual void Refresh() { }
    public virtual void Step(float dt) { }
    public virtual void Closed() { }

    /// <summary>The usual sheet: a paper board with a sign for its title and a round cross to close it. Returns the place for the content.</summary>
    protected VisualElement Paper(string title, string icon, string sign = "fr_sign", string css = null)
    {
        Root.Solid(); Root.RegisterCallback<ClickEvent>(e => { if (e.target == Root && CanClose) Board.Close(); });
        var inside = Ui.Box("paper-in"); var cross = Ui.Button("fr_round", "cross", () => Board.Close(), Ui.Pic("ic_close", "cross-pic"));
        Root.Add(Ui.Box("paper").Css(css).Frame("fr_paper").Solid().With(inside, Ui.Box("paper-title", icon == null ? null : Ui.Pic(icon, "paper-icon"), Ui.Text(title, "h paper-name")).Frame(sign), cross));
        return inside;
    }
}
