using System.Globalization;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using UnityEngine;

namespace Traffic.Tests;

/// <summary>What the player can switch, and what there is to choose from.</summary>
public sealed class SettingsTests
{
    static Settings Again(Settings set, Save save) => new(Save.FromText(save.ToText()));

    [Test]
    public void ANewGameStartsWithEverythingOn()
    {
        var set = new Settings(new Save()); Assert.IsTrue(set.MusicOn); Assert.IsTrue(set.SoundOn); Assert.Greater(set.Music, .3f); Assert.Greater(set.Sound, .3f); Assert.IsTrue(set.Buzzes); Assert.IsFalse(set.Calm); Assert.IsFalse(set.NoFlash); Assert.AreEqual(1, set.Size); Assert.AreEqual(1, set.Sharp); Assert.AreEqual(1, set.Part); Assert.AreEqual(1, set.Glove); Assert.AreEqual(1, set.Pointer); Assert.AreEqual(0, set.Rate);
    }

    [Test]
    public void EverythingIsThereAgainNextTime()
    {
        var save = new Save(); var was = Thread.CurrentThread.CurrentCulture; Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var set = new Settings(save) { MusicOn = false, Music = .35f, SoundOn = false, Sound = .6f, Calm = true, NoFlash = true, Buzzes = false, ShopFolded = true, Rate = -1, Sharp = .75f, Size = 1.2f, Part = .834f, Window = new Vector2Int(1600, 900), Glove = 1.4f, Pointer = 0, Told = 2 }; set = Again(set, save);
            Assert.IsFalse(set.MusicOn); Assert.AreEqual(.35f, set.Music, .001f); Assert.IsFalse(set.SoundOn); Assert.AreEqual(.6f, set.Sound, .001f); Assert.IsTrue(set.Calm); Assert.IsTrue(set.NoFlash); Assert.IsFalse(set.Buzzes); Assert.IsTrue(set.ShopFolded); Assert.AreEqual(-1, set.Rate);
            Assert.AreEqual(.75f, set.Sharp, .001f); Assert.AreEqual(1.2f, set.Size, .001f); Assert.AreEqual(.834f, set.Part, .001f); Assert.AreEqual(new Vector2Int(1600, 900), set.Window); Assert.AreEqual(1.4f, set.Glove, .001f); Assert.AreEqual(0, set.Pointer); Assert.AreEqual(2, set.Told);
        }
        finally { Thread.CurrentThread.CurrentCulture = was; }
    }

    [Test]
    public void WhoeverHadTurnedTheSoundDownToNothingFindsItSwitchedOff()
    {
        var save = new Save(); save.Extra["set.sound"] = "0"; var set = new Settings(save); Assert.IsFalse(set.SoundOn); Assert.IsTrue(set.MusicOn); set.Sound = .5f; set.SoundOn = true; Assert.IsTrue(Again(set, save).SoundOn);
    }

    [Test]
    public void APhoneDrawsAsManyPicturesAsItsDisplayCanShowEvenly()
    {
        foreach (var (hertz, pictures) in new[] { (0, 60), (48, 60), (60, 60), (75, 75), (90, 90), (120, 60), (144, 72), (165, 82) }) Assert.AreEqual(pictures, Picture.Even(hertz), hertz + " hertz");
    }

    [Test]
    public void StartingOverKeepsTheSettingsAndNothingElse()
    {
        var save = new Save { Lettuce = 500, Run = 4 }; save.Extra["left"] = "12345"; var set = new Settings(save) { MusicOn = false, Size = 1.4f }; var fresh = new Save(); set.CopyTo(fresh);
        Assert.AreEqual(1, fresh.Run); Assert.AreEqual(0, fresh.Lettuce); Assert.IsFalse(fresh.Extra.ContainsKey("left")); Assert.IsFalse(new Settings(fresh).MusicOn); Assert.AreEqual(1.4f, new Settings(fresh).Size, .001f);
    }

    [Test]
    public void NonsenseInTheSaveDoesNoHarm()
    {
        var save = new Save(); save.Extra["set.size"] = "enormous"; save.Extra["set.sharp"] = "0"; save.Extra["set.glove"] = "900"; save.Extra["set.pointer"] = "-7"; save.Extra["set.music"] = ""; var set = new Settings(save);
        Assert.AreEqual(1, set.Size); Assert.GreaterOrEqual(set.Sharp, .25f); Assert.LessOrEqual(set.Glove, 2); Assert.GreaterOrEqual(set.Pointer, 0); Assert.AreEqual(.7f, set.Music, .001f);
    }

    [Test]
    public void ResolutionsFitOnTheDisplay([Values(true, false)] bool full)
    {
        foreach (var display in new[] { new Vector2Int(1280, 800), new(1920, 1080), new(2560, 1440), new(3840, 2160), new(3440, 1440), new(1080, 1920), new(3456, 2234) })
        {
            var now = full ? display : new Vector2Int(1234, 700); var all = Picture.Sizes(full, display, now); CollectionAssert.Contains(all, now); CollectionAssert.AllItemsAreUnique(all); Assert.Greater(all.Count, 1, $"{display} has nothing to choose"); if (full) Assert.AreEqual(display, all[^1]);
            foreach (var s in all.Where(s => s != now)) { Assert.LessOrEqual(s.x, display.x); Assert.LessOrEqual(s.y, display.y); Assert.GreaterOrEqual(Mathf.Min(s.x, s.y), 540); if (full) Assert.AreEqual(display.x / (float)display.y, s.x / (float)s.y, .01f, "full screen keeps its shape"); }
            for (int i = 1; i < all.Count; i++) Assert.LessOrEqual(all[i - 1].x * all[i - 1].y, all[i].x * all[i].y, "from small to large");
        }
    }

    [Test]
    public void FullScreenFindsItsResolutionAgain()
    {
        foreach (var display in new[] { new Vector2Int(1024, 768), new(1280, 720), new(1920, 1080), new(2560, 1600), new(3440, 1440), new(1080, 1920), new(3456, 2234) })
            foreach (var size in Picture.Sizes(true, display, display)) { var save = new Save(); var set = new Settings(save) { Part = (float)size.x / display.x }; Assert.AreEqual(size, Picture.Part(display, Again(set, save).Part)); }
        // Another display than last time: the same part of that one, or the smallest there is.
        Assert.AreEqual(new Vector2Int(2134, 1334), Picture.Part(new(2560, 1600), 854 / 1024f)); Assert.AreEqual(new Vector2Int(1066, 600), Picture.Part(new(1280, 720), 1 / 3f));
    }

    [Test]
    public void TheFirstWindowSuitsTheDisplay()
    {
        foreach (var free in new[] { new Vector2Int(1024, 667), new(1366, 705), new(1920, 1001), new(3456, 1976), new(3440, 1350), new(1080, 1800) })
        {
            var w = Picture.Suiting(free); Assert.LessOrEqual(w.x, free.x); Assert.LessOrEqual(w.y, free.y); Assert.AreEqual(16 / 9f, w.x / (float)w.y, .02f, $"{w} in {free}"); Assert.AreEqual(0, w.x % 2 + w.y % 2);
            Assert.IsTrue(w.x > free.x * .78f || w.y > free.y * .85f, $"{w} is small for {free}");
        }
    }
}
