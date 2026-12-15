using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Traffic.Tests;

public sealed class PressTests
{
    [Test]
    public void ThirtyPressesMakeTheFirstGreenLight()
    {
        var game = Bench.Start();
        var arrived = new List<Vehicle>();
        game.Arrived += (v, cause) => { arrived.Add(v); Assert.AreEqual(Cause.Green, cause); };

        game.Press(29);
        Assert.AreEqual(29, game.Signal);
        Assert.IsEmpty(arrived);

        var last = game.Press(PressBy.Hand);
        Assert.IsTrue(last.Green);
        Assert.AreEqual(1, last.Greens);
        Assert.AreEqual(1, last.Amount);
        Assert.AreEqual(0, game.Signal);
        Assert.AreEqual(1, arrived.Count);
        Assert.AreEqual(Lane.Bike, arrived[0].Lane);
        Assert.AreSame(arrived[0], game.Queue(Lane.Bike, arrived[0].Side)[0]);
    }

    [TestCase(5.5)]
    [TestCase(8)]
    [TestCase(12)]
    public void HonestPressesAllCount(double perSecond)
    {
        var game = Bench.Start();
        game.Press(200, perSecond);
        Assert.AreEqual(200, game.S.Presses);
    }

    [Test]
    public void AMachineIsNoBetterThanAQuickHand()
    {
        var game = Bench.Start();
        int events = 0, useless = 0;
        game.Pressed += p => events++;
        var times = new List<double>();
        for (int i = 0; i < 100 * 60; i++)                                          // a hundred a second for a minute
        {
            if (game.Press(PressBy.Hand).Amount > 0) times.Add(game.Clock); else useless++;
            game.Tick(.01);
        }
        Assert.That(times.Count, Is.InRange(12 * 60 - 1, 12 * 60 + 3));
        Assert.AreEqual(times.Count, game.S.Presses);
        Assert.AreEqual(times.Count, events, "presses that do nothing must not be announced");
        Assert.AreEqual(6000 - times.Count, useless);
        for (int i = 15; i < times.Count; i++) Assert.Greater(times[i] - times[i - 15], .999, "more than 15 in one second");
    }

    [Test]
    public void GoodMannersCountTwice()
    {
        var game = Bench.Start(s => s.Own("lucky", 2));
        int lucky = 0;
        game.Pressed += p => { Assert.AreEqual(p.Lucky ? 2 : 1, p.Amount); if (p.Lucky) lucky++; };
        game.Press(4000);
        Assert.AreEqual(Balance.Lucky[2], lucky / 4000.0, .02);
    }

    [TestCase(0, Balance.StompPower)]
    [TestCase(1, Balance.HeavyStompPower)]
    public void StompsCountMoreAndOnlyHandsCanDoThem(int heavier, int power)
    {
        var game = Bench.Start(s => { s.Own("foot", 2); s.Own("foot2", heavier); s.Own("pigeon1"); });
        int stomps = 0;
        game.Pressed += p =>
        {
            Assert.AreEqual(p.Stomp ? power : 1, p.Amount);
            if (!p.Stomp) return;
            stomps++;
            Assert.AreEqual(PressBy.Hand, p.By);
        };
        game.Press(8000);
        Assert.AreEqual(Balance.Stomp[2], stomps / 8000.0, .01);
    }

    [Test]
    public void TheGreenWaveBuildsUpStaysAWhileAndFades()
    {
        var game = Bench.Start(s => s.Own("wave", 2));
        Assert.AreEqual(1, game.WaveLevel);
        game.Press(60);
        Assert.AreEqual(1, game.Wave, 1e-9);
        Assert.AreEqual(3, game.WaveLevel);
        Assert.AreEqual(3, game.Press(PressBy.Hand).Amount);

        game.Wait(Balance.WaveGrace - .2);
        Assert.AreEqual(1, game.Wave, 1e-9, "a short break costs nothing");
        game.Wait(Balance.WaveFade / 2);
        Assert.AreEqual(.5, game.Wave, .02);
        game.Wait(Balance.WaveFade / 2 + 1);
        Assert.AreEqual(0, game.Wave);
        Assert.AreEqual(1, game.WaveLevel);
    }

    [TestCase(0, 1)]
    [TestCase(1, 2)]
    [TestCase(2, 3)]
    public void TheGreenWaveGoesAsHighAsItsNode(int level, int most)
    {
        var game = Bench.Start(s => s.Own("wave", level));
        game.Press(60);
        Assert.AreEqual(most, game.WaveLevel);
        Assert.AreEqual(most, game.Press(PressBy.Hand).Amount);
    }

    [Test]
    public void PistachioCountsDoubleForTenSeconds()
    {
        var game = Bench.Start(s => s.PistachioLeft = Balance.PistachioTime);
        Assert.AreEqual(2, game.Press(PressBy.Hand).Amount);
        game.Wait(Balance.PistachioTime + .1);
        Assert.AreEqual(1, game.Press(PressBy.Hand).Amount);
        Assert.AreEqual(1, game.Now.PressFactor);
    }

    [Test]
    public void TheCactusMakesEveryHundredthPressCount()
    {
        var game = Bench.Start(s => s.Give("cactus", 2));
        int pricks = 0;
        game.Pressed += p => { if (p.Amount != 1) { pricks++; Assert.AreEqual(50, p.Amount); Assert.AreEqual(1, p.Greens); } };
        game.Press(1000);
        Assert.AreEqual(10, pricks);
    }

    [Test]
    public void ABigPressCanSetOffSeveralGreenLights()
    {
        var game = Bench.Start(s => { s.Give("cactus", 2); s.PistachioLeft = 9; s.Presses = 99; s.Build("rush1"); });
        var info = game.Press(PressBy.Hand);
        Assert.AreEqual(100, info.Amount);
        Assert.AreEqual(3, info.Greens);
        Assert.AreEqual(10, game.Signal);
        Assert.AreEqual(3, game.S.Greens);
        Assert.AreEqual(6, game.Waiting);
    }

    [Test]
    public void EveryPressPaysTheToll()
    {
        var game = Bench.Start(s => s.Build("toll1"));
        Assert.AreEqual(Balance.Toll[1], game.Press(PressBy.Hand).Toll);
        Assert.AreEqual(Balance.Toll[1], game.S.Lettuce);
        Assert.AreEqual(Balance.Toll[1], game.S.FromPressing);

        // Later on it grows with the worth of the cargo, so it never becomes small change.
        var late = Bench.Start(s => { s.BuildEverything(); s.OwnAllNodes(); });
        Assert.GreaterOrEqual(late.Now.TollPerPress, Math.Floor(Balance.TollShare[2] * late.Now.MeanWorth));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void PigeonsPeckFasterWhenNobodyElseDoes(int pigeons)
    {
        var game = Bench.Start(s => { for (int i = 1; i <= pigeons; i++) s.Own("pigeon" + i); });
        var seen = new HashSet<int>();
        game.Pressed += p => { if (p.By == PressBy.Pigeon) seen.Add(p.Pigeon); };
        Assert.AreEqual(pigeons, game.Now.Pigeons);

        game.Wait(60);
        Assert.AreEqual(Balance.PeckAlone[pigeons] * 60, game.S.Pecks, 5);
        Assert.AreEqual(0, game.S.Presses, "pigeons are not hands");
        Assert.AreEqual(pigeons, seen.Count);

        double before = game.S.Pecks;
        game.Press(480);
        Assert.AreEqual(Balance.PeckBeside[pigeons] * 60, game.S.Pecks - before, 5);
    }

    /// <summary>The pigeons work faster on their own, but a hand on the button must still be worth it: it keeps the Green Wave up for all of them.</summary>
    [TestCase(1, 0)]
    [TestCase(2, 1)]
    [TestCase(3, 1)]
    [TestCase(4, 2)]
    public void LendingThePigeonsAHandIsWorthIt(int pigeons, int wave)
    {
        double Greens(double presses)
        {
            var game = Bench.Start(s => { for (int i = 1; i <= pigeons; i++) s.Own("pigeon" + i); s.Own("wave", wave); });
            if (presses > 0) game.Press((int)(180 * presses), presses); else game.Wait(180);
            return game.S.Greens;
        }
        Assert.Greater(Greens(5.5), Greens(0) * 1.5);
    }

    [Test]
    public void ThePressesTheDisplayTeaches()
    {
        var game = Bench.Start();
        Assert.AreEqual(0, game.Lesson);
        game.Press(1);
        Assert.AreEqual(1, game.Lesson);
        game.Press(3);
        Assert.AreEqual(2, game.Lesson);
        game.Press(26);
        Assert.AreEqual(3, game.Lesson);
        game.OpenAll();
        Assert.AreEqual(4, game.Lesson);
        game.CollectAll();
        Assert.AreEqual(5, game.Lesson, "one vehicle pays for the first upgrade");
        Assert.IsTrue(game.Buy("wait1"));
        Assert.AreEqual(-1, game.Lesson);
    }
}
