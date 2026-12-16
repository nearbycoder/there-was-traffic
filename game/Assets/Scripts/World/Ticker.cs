using UnityEngine;

namespace Traffic;

/// <summary>Decides what the button says: first lessons, then progress while you press, and opinions when you do not.</summary>
public sealed class Ticker
{
    readonly Street street; readonly Dots dots;
    int last = -1, presses, opened, collected; float quiet, hold, since; string shown;

    /// <summary>A line that stays until it is cleared, for story moments.</summary>
    public string Fixed;

    public Ticker(Street street) { this.street = street; dots = street.Button.Display; dots.Show("WAIT"); }

    Game Game => street.Game;

    public void Pressed() { presses++; quiet = 0; if (hold <= 0) Count(); }
    public void Opened() => opened++;
    public void Collected() => collected++;
    public void Green() { quiet = 0; hold = 1.5f; dots.Color = Paint.Green; Say(Pick(Content.GreenLines), 1.6f); }

    void Count() { int left = Game.Now.SignalSize - Game.Signal; if (left > 0) { dots.Color = Paint.Amber; var lesson = Lesson(); if (lesson != null) Say(lesson, 4, true); else { shown = null; dots.Show($"{Game.Signal}/{Game.Now.SignalSize}", 1.4f, null, false, true); } } }

    void Say(string line, float stay, bool quick = false) { if (quick && shown == line) return; shown = line; dots.Show(line, stay); }

    string Pick(System.Collections.Generic.IReadOnlyList<string> of) { int i = Feel.Rnd(of.Count); if (i == last) i = (i + 1) % of.Count; last = i; return of[i]; }

    /// <summary>The first minute teaches itself, one short line at a time.</summary>
    string Lesson()
    {
        int i = Game.Lesson; if (i == 3 && Game.Waiting == 0 || i == 4 && Game.Loose.Count == 0) i = 1;   // after a reload the road is empty again
        if (i == 2 && Game.S.Presses >= 10 && !street.Holding) return Content.HoldLines[street.Grip switch { Grip.Pad => 1, Grip.Keys => 2, _ => 0 }];
        return i < 0 ? null : (street.Grip switch { Grip.Pad => Content.PadLessons, Grip.Keys => Content.KeyLessons, _ => Content.Lessons })[i];
    }

    public void Step(float dt)
    {
        quiet += dt; since += dt; if (hold > 0) { hold -= dt; return; }
        if (Fixed != null) { if (shown != Fixed || dots.Done) { dots.Color = Paint.Green; Say(Fixed, 3); } return; }
        var lesson = Lesson();
        if (lesson != null) { if (shown != lesson || dots.Done) { dots.Color = Paint.Amber; shown = lesson; dots.Show(lesson, 4, null, street.Game.S.Presses == 0); } return; }
        if (!dots.Done || quiet < 1.6f) return;
        dots.Color = Paint.Amber;
        bool night = street.Day.Night > .9f && Feel.Chance(.25f); Say(since > 9 ? Pick(night ? Content.NightLines : Content.IdleLines) : "WAIT", 4); if (since > 9) since = 0;
    }
}
