using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Traffic.Tests;

public sealed class CitationTests
{
    static readonly string[] All = Content.Citations.Select(c => c.Id).ToArray();

    /// <summary>The save just before the offence, and the offence itself.</summary>
    static (Action<Save> before, Action<Game> offence) Case(string id)
    {
        Action<Game> press = g => g.Press(1), open = g => g.Open(g.AnyVehicle(), OpenBy.Tap), goBack = g => { g.Earn(1); g.GoBack(); };
        const string bike = "0 0 0 0 1 0;";
        switch (id)
        {
            case "c_press1": return (s => s.Presses = 99, press);
            case "c_press2": return (s => s.Presses = 999, press);
            case "c_press3": return (s => { s.Presses = 4000; s.Pecks = 5999; }, press);
            case "c_open1": return (s => { s.Opened = 99; s.Queued = bike; }, open);
            case "c_open2": return (s => { s.Opened = 1999; s.Queued = bike; }, open);
            case "c_back1": return (s => { }, goBack);
            case "c_back2": return (s => s.GoneBack = 4, goBack);
            case "c_book": return (s => { for (int i = 0; i < 29; i++) s.Finds[i] = 1; s.Loose = "29 1 100 0;"; }, g => g.CollectAll());
            case "c_litter": return (s => { s.Loose = "0 29 290 0;"; s.Queued = bike; }, open);
            case "c_jam": return (s => s.Queued = "0 0 0 0 39 0;", g => g.Gift(1));
            case "c_wave": return (s => s.Own("wave"), g => g.Press(30 + 22 * 8));
            case "c_paint": return (s => { s.Painted = 49; s.Queued = "0 0 0 0 1 1;"; }, open);
            case "c_idle": return (s => { }, g => g.Wait(60.1));
            case "c_pigeon": return (s => { s.Own("coffee"); for (int i = 1; i < 4; i++) s.Own("pigeon" + i); s.Patience = 1000; }, g => g.Grow("pigeon4"));
            case "c_ice": return (s => { s.Trucks = 9; s.TruckIn = .1; }, g => { g.Wait(.2); g.CatchTruck(); });
            case "c_bloom": return (s => { s.Own("cart"); s.Give("daisy", 2); s.Give("rose", 2); s.Offers = "tulip 7;daisy 6;rose 6;"; }, g => g.PickFlower(0));
            case "c_bouquet": return (s => { s.Own("cart"); for (int i = 1; i < 14; i++) s.Flowers[i] = 1; s.Offers = "tulip 7;daisy 6;rose 6;"; }, g => g.PickFlower(1));
            case "c_toll": return (s => { s.Build("toll1"); s.FromPressing = 1e9 - 1; }, press);
            case "c_speed": return (s => { s.OpenLanes(Lane.Runway, 3); s.Build("wait1", 5); s.Lettuce = 1e15 - 1; s.SecondsThisRun = 100; }, g => { while (!g.Buy("lane_stars")) g.Buy(g.Rows.First(r => r.CanBuy).Def.Id); });
            case "c_stack": return (s => s.Queued = "0 0 0 0 5 0;", open);
            case "c_lettuce": return (s => { s.Lettuce = 1e15 - 1; s.Loose = "0 1 10 0;"; }, g => g.CollectAll());
            case "c_walk": return (s => { s.Own("right"); s.Build("walk"); }, g => g.FinishWalk());
            default: throw new ArgumentException("nobody has thought about " + id);
        }
    }

    [TestCaseSource(nameof(All))]
    public void EveryCitationCanBeEarnedOnce(string id)
    {
        int index = Content.Citation(id);
        var (before, offence) = Case(id);
        var game = Bench.Start(before);
        var earned = new List<string>();
        game.CitationEarned += earned.Add;

        game.Tick(Bench.Frame);
        Assert.IsFalse(game.HasCitation(index), "too early");
        double cargo = game.Now.Cargo;
        int sofar = earned.Count;

        offence(game);
        game.Tick(Bench.Frame);
        Assert.IsTrue(game.HasCitation(index));
        Assert.AreEqual(1, earned.Count(e => e == id));
        if (id != "c_bloom" && id != "c_bouquet") Assert.AreEqual(cargo + Balance.CitationWorth * (earned.Count - sofar), game.Now.Cargo, 1e-9, "each is worth 2%");

        game.Wait(1);
        Assert.AreEqual(1, earned.Count(e => e == id), "nobody is fined twice");
        Assert.IsTrue(game.Reload().HasCitation(index));
    }

    [Test]
    public void SpeedingTakesLessThanTwoMinutes()
    {
        var (before, offence) = Case("c_speed");
        var game = Bench.Start(s => { before(s); s.SecondsThisRun = 121; });
        offence(game);
        game.Tick(Bench.Frame);
        Assert.IsFalse(game.HasCitation(Content.Citation("c_speed")));
    }

    [Test]
    public void IdlingMeansTouchingNothing()
    {
        var game = Bench.Start();
        game.Wait(59);
        game.Press(PressBy.Hand);
        game.Wait(59);
        Assert.IsFalse(game.HasCitation(Content.Citation("c_idle")));
        game.Wait(1.1);
        Assert.IsTrue(game.HasCitation(Content.Citation("c_idle")));
    }

    [Test]
    public void AllTogetherAreWorthFortyFourPercent()
    {
        var game = Bench.Start(s => { for (int i = 0; i < s.Citations.Length; i++) s.Citations[i] = 1; });
        Assert.AreEqual(1.44, game.Now.Cargo, 1e-9);
    }
}
