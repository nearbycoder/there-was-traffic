using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>
/// Short ways to make the pieces of the interface. How they look lives in Resources/UI/street.uss; the hand-inked cards, signs and
/// buttons are pictures from art/src/frames.py that stretch without their edges changing.
/// Nothing catches the pointer unless it is a button or is told to with Solid().
/// </summary>
public static class Ui
{
    static FontDefinition head, body;

    public static void Prepare(VisualElement root)
    {
        head = Font("Fonts/Lilita"); body = Font("Fonts/Overpass"); root.style.unityFontDefinition = body;
        jellies.Clear();
    }

    static FontDefinition Font(string path)
    {
        // Wide margins around every letter in the atlas leave room for thick outlines.
        var f = FontAsset.CreateFontAsset(Resources.Load<UnityEngine.Font>(path), 72, 11, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        f.hideFlags = HideFlags.DontSave; f.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?'\"()+-×%/&→·…–’“”"); return FontDefinition.FromSDFFont(f);
    }

    // ---- pieces -------------------------------------------------------------------------------

    public static T Css<T>(this T e, string css) where T : VisualElement { if (css != null) foreach (var c in css.Split(' ', StringSplitOptions.RemoveEmptyEntries)) e.AddToClassList(c); return e; }

    /// <summary>An invisible container. css: class names separated by spaces.</summary>
    public static VisualElement Box(string css = null, params VisualElement[] inside) => new VisualElement { pickingMode = PickingMode.Ignore }.Css(css).With(inside);

    public static T With<T>(this T e, params VisualElement[] inside) where T : VisualElement { foreach (var c in inside) if (c != null) e.Add(c); return e; }

    /// <summary>A line of text. The class "h" gives it the fat headline letters.</summary>
    public static Label Text(string text, string css = null)
    {
        var l = new Label(text) { pickingMode = PickingMode.Ignore }.Css(css);
        if (l.ClassListContains("h")) l.style.unityFontDefinition = head;
        return l;
    }

    /// <summary>A picture by name, fitted into its box.</summary>
    public static VisualElement Pic(string icon, string css = null) { var e = Box("pic").Css(css); Show(e, icon); return e; }

    public static void Show(VisualElement e, string icon)
    {
        if (icon == null) { e.style.backgroundImage = StyleKeyword.None; return; }
        var s = Atlas.Icon(icon); if (s) e.style.backgroundImage = new StyleBackground(s);
    }

    /// <summary>Puts a hand-inked frame behind an element: fr_card, fr_sign, fr_yellow...</summary>
    public static T Frame<T>(this T e, string frame) where T : VisualElement { Show(e, frame); return e; }

    /// <summary>Makes an element catch the pointer, so that the street behind it does not get it.</summary>
    public static T Solid<T>(this T e) where T : VisualElement { e.pickingMode = PickingMode.Position; return e; }

    /// <summary>
    /// Lets the pointer through a list wherever nothing is in it. The toolkit puts boxes of its own around what is in a list, and nobody sees them.
    /// </summary>
    public static ScrollView Hollow(this ScrollView list) { for (var e = list.contentViewport; e != null; e = e == list ? null : e.hierarchy.parent) e.pickingMode = PickingMode.Ignore; return list; }

    /// <summary>Something to press.</summary>
    public static VisualElement Button(string frame, string css, Action tap, params VisualElement[] inside)
    {
        var e = Box("btn").Css(css).With(inside).Solid(); if (frame != null) e.Frame(frame);
        Tap(e, tap); return e;
    }

    /// <summary>Does something when it is tapped, and when the ring is on it and the button of the controller is pressed.</summary>
    public static Stop Tap(VisualElement e, Action tap, string sound = "tab")
    {
        void Do() { if (sound != null) Sound.Play(sound, .5f, Feel.Rnd(.97f, 1.04f), 0, .03f); tap?.Invoke(); }
        e.AddManipulator(new Clickable(Do)); var stop = new Stop { At = e, Tap = Do }; e.userData = stop;
        e.RegisterCallback<PointerEnterEvent>(ev => { if (ev.pointerType == UnityEngine.UIElements.PointerType.mouse) Sound.Play("hover", .16f, Feel.Rnd(.95f, 1.08f), 0, .04f); }); return stop;
    }

    /// <summary>The symbol of a controller's button, on the thing it belongs to. Only there while somebody uses a controller.</summary>
    public static VisualElement Glyph(string name, string css) => Pic(name, "glyph").Css(css);
    /// <summary>The same for a key, while somebody plays without a mouse.</summary>
    public static VisualElement KeyGlyph(string name, string css) => Pic(name, "key-glyph").Css(css);

    /// <summary>How far a bar is filled, 0 to 1. The filling has round ends of its own: browsers cannot clip it with the round corners of the bar.</summary>
    public static void Fill(VisualElement fill, float part) { part = Mathf.Clamp01(part); fill.style.width = Length.Percent(part * 100); fill.Visible(part > .01f); }

    public static void Visible(this VisualElement e, bool on) { var want = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.resolvedStyle.display != want || e.style.display != want) e.style.display = want; }

    /// <summary>Sets a text only when it has changed: laying out text is the expensive part of an interface.</summary>
    public static void Say(this Label l, string text) { if (l.text != text) l.text = text; }

    /// <summary>An effect before and after: "24 each" and "48 each" become "24 → 48 each", with the new part in green.</summary>
    public static string Change(string now, string next)
    {
        if (string.IsNullOrEmpty(next)) return now ?? ""; if (string.IsNullOrEmpty(now)) return next;
        // What both end with is said only once.
        var a = now.Split(' '); var b = next.Split(' '); int same = 0; while (same < a.Length - 1 && same < b.Length - 1 && a[a.Length - 1 - same] == b[b.Length - 1 - same]) same++;
        string was = string.Join(" ", a, 0, a.Length - same); return $"{was} <color=#12855f>→ {next}</color>";
    }

    // ---- jelly: a short springy knock ----------------------------------------------------------

    sealed class Jelly { public VisualElement E; public Spring Scale = new(1), Turn = new(0), Lift = new(0); }
    static readonly List<Jelly> jellies = new();

    /// <summary>Gives an element a springy knock. Do not use on elements whose class scales them on hover; use a child.</summary>
    public static void Pop(VisualElement e, float power = 1, float turn = 0, float lift = 0)
    {
        if (e == null) return; Jelly j = null; foreach (var x in jellies) if (x.E == e) j = x;
        if (j == null) jellies.Add(j = new Jelly { E = e });
        j.Scale.V += 3.4f * power; j.Turn.V += turn * 20; j.Lift.V -= lift * 20;
    }

    public static void Step(float dt)
    {
        for (int i = jellies.Count - 1; i >= 0; i--)
        {
            var j = jellies[i]; j.Scale.To(1, 3.6f, .30f, dt); j.Turn.To(0, 3.2f, .24f, dt); j.Lift.To(0, 3.4f, .34f, dt);
            bool done = Mathf.Abs(j.Scale.X - 1) < .002f && Mathf.Abs(j.Scale.V) < .02f && Mathf.Abs(j.Turn.X) < .05f && Mathf.Abs(j.Turn.V) < .5f && Mathf.Abs(j.Lift.X) < .05f;
            float s = done ? 1 : Mathf.Clamp(j.Scale.X, .6f, 1.5f);
            j.E.style.scale = new Scale(new Vector2(s, s)); j.E.style.rotate = new Rotate(done ? 0 : j.Turn.X); j.E.style.translate = new Translate(0, done ? 0 : j.Lift.X);
            if (done) jellies.RemoveAt(i);
        }
    }
}
