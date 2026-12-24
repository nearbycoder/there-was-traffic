using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic.Tests;

/// <summary>How big the interface is on all kinds of screens, and where it lets the street through.</summary>
public sealed class BoardTests
{
    static readonly float[] wishes = { .85f, 1, 1.2f, 1.4f };

    /// <summary>Width and height in pixels, dots per inch, whether it is a phone or a tablet, the notch (left, top, right, bottom), and how it should look.</summary>
    static readonly (string Name, int W, int H, float Dots, bool Phone, Vector4 Notch, string Looks)[] screens =
    {
        ("iPhone SE", 640, 1136, 326, true, default, "tall"), ("iPhone SE on its side", 1136, 640, 326, true, default, "low"),
        ("iPhone 15", 1179, 2556, 460, true, new(0, 177, 0, 102), "tall"), ("iPhone 15 on its side", 2556, 1179, 460, true, new(177, 0, 177, 63), "low"),
        ("small Android", 720, 1280, 294, true, default, "tall"), ("Android", 1080, 2400, 420, true, new(0, 80, 0, 60), "tall"), ("Android on its side", 2400, 1080, 420, true, new(80, 0, 60, 0), "low"),
        ("folded out", 1812, 2176, 374, true, new(0, 90, 0, 0), "tall"), ("folded out on its side", 2176, 1812, 374, true, new(90, 0, 0, 0), "wide"),
        ("iPad", 1640, 2360, 264, true, new(0, 48, 0, 40), "tall"), ("iPad on its side", 2360, 1640, 264, true, new(0, 48, 0, 40), "wide"), ("iPad mini on its side", 2266, 1488, 326, true, new(0, 48, 0, 40), "wide"),
        ("laptop", 1366, 768, 112, false, default, "wide"), ("desktop", 1920, 1080, 96, false, default, "wide"), ("4K", 3840, 2160, 163, false, default, "wide"), ("Retina", 2880, 1800, 220, false, default, "wide"), ("very wide", 3440, 1440, 109, false, default, "wide"), ("Steam Deck", 1280, 800, 215, false, default, "low"),
        ("square window", 900, 900, 96, false, default, "wide"), ("small window", 800, 500, 96, false, default, "wide"), ("flat window", 1200, 420, 96, false, default, "low"), ("column", 500, 1000, 96, false, default, "tall"), ("old monitor", 1024, 768, 96, false, default, "wide"),
    };

    static (string Looks, float Wide, float High, float Scale) Look(in (string Name, int W, int H, float Dots, bool Phone, Vector4 Notch, string Looks) s, float wish)
    {
        var (tall, low, usual, most) = Board.Measure(s.W, s.H, s.Notch, s.Dots / (s.Phone ? 160 : 96), s.Phone); float scale = Mathf.Min(usual * wish, most);
        return (tall ? "tall" : low ? "low" : "wide", (s.W - s.Notch.x - s.Notch.z) / scale, (s.H - s.Notch.y - s.Notch.w) / scale, scale);
    }

    [Test]
    public void EveryScreenLooksAsItShould()
    {
        foreach (var s in screens) Assert.AreEqual(s.Looks, Look(s, 1).Looks, s.Name);
    }

    [Test]
    public void ThereIsAlwaysRoomForEverything()
    {
        foreach (var s in screens) foreach (float wish in wishes)
        {
            var (looks, wide, high, _) = Look(s, wish); var least = looks switch { "tall" => new Vector2(350, 620), "low" => new Vector2(720, 350), _ => new Vector2(960, 620) };
            Assert.GreaterOrEqual(wide, least.x - .01f, $"{s.Name} at {wish}"); Assert.GreaterOrEqual(high, least.y - .01f, $"{s.Name} at {wish}");
        }
    }

    [Test]
    public void WhoeverWantsItBiggerNeverGetsItSmaller()
    {
        foreach (var s in screens) { float before = 0; foreach (float wish in wishes) { float scale = Look(s, wish).Scale; Assert.GreaterOrEqual(scale, before, $"{s.Name} at {wish}"); before = scale; } }
    }

    /// <summary>Somebody pulls at the corner of a window. Nothing may jump, except where the layout changes.</summary>
    [Test]
    public void AWindowThatGrows()
    {
        for (int h = 300; h <= 1500; h += 60) { float before = 0; string was = null; for (int w = 320; w <= 3000; w += 4) { var (looks, _, _, scale) = Look(("", w, h, 96, false, default, ""), 1); if (looks == was) { Assert.GreaterOrEqual(scale, before - .001f, $"{w} x {h}"); Assert.Less(scale, before * 1.03f, $"{w} x {h}"); } before = scale; was = looks; } }
    }

    /// <summary>A click below the last sign is for the street. Whatever else the toolkit puts around a list must not catch it.</summary>
    [Test]
    public void OnlyTheSignsAreInTheWay()
    {
        var list = new ScrollView(ScrollViewMode.Vertical).Hollow(); var solid = new List<VisualElement>();
        void Gather(VisualElement e) { if (e is Scroller) return; if (e.pickingMode == PickingMode.Position) solid.Add(e); for (int i = 0; i < e.hierarchy.childCount; i++) Gather(e.hierarchy[i]); }
        foreach (var mode in new[] { ScrollViewMode.Vertical, ScrollViewMode.Horizontal, ScrollViewMode.Vertical }) { list.mode = mode; solid.Clear(); Gather(list); Assert.AreEqual(1, solid.Count, mode.ToString()); Assert.AreSame(list.contentContainer, solid[0]); }
    }
}
