using System;
using System.Linq;
using NUnit.Framework;

namespace Traffic.Tests;

/// <summary>What must hold for every game at every moment.</summary>
static class Sane
{
    public static void Check(Game game)
    {
        var s = game.S;
        foreach (double v in new[] { s.Lettuce, s.Best, s.BestThisRun, s.EarnedEver, s.EarnedThisRun, s.FromPressing, s.Pocket, s.Seconds, s.SecondsThisRun, s.Presses, s.Pecks, s.Greens, s.Opened, s.Painted, s.Collected, s.TruckIn, s.SinkIn, s.PistachioLeft, game.Income, game.Wave, game.Now.MeanWorth, game.Now.TollPerPress, game.Now.Cargo })
            if (!(v >= -1 && v <= 1e300)) Assert.Fail("impossible number " + v);
        if (game.Wave > 1 || game.Signal < 0 || game.Signal >= game.Now.SignalSize) Assert.Fail($"signal {game.Signal}, wave {game.Wave}");

        int waiting = 0;
        for (int lane = 0; lane < Content.LaneCount; lane++)
            for (int side = 0; side < 2; side++)
            {
                var queue = game.Queue((Lane)lane, (Side)side);
                if (queue.Count > Balance.QueueLimit) Assert.Fail("a queue of " + queue.Count);
                for (int i = 0; i < queue.Count; i++)
                {
                    var v = queue[i];
                    waiting += v.Stack;
                    if (v.Opened || v.Stack < 1 || v.Stack > Balance.MaxStack || v.Lane != (Lane)lane || v.Side != (Side)side) Assert.Fail("a strange vehicle");
                }
            }
        if (waiting != game.Waiting) Assert.Fail($"{waiting} vehicles, but {game.Waiting} are counted");
        for (int i = 0; i < game.Loose.Count; i++)
        {
            var c = game.Loose[i];
            if (c.Taken || c.Count < 1 || !(c.Worth >= 0 && c.Worth <= 1e300)) Assert.Fail("strange cargo");
        }
    }
}

public sealed class LongRunTests
{
    [TestCase(1ul)]
    [TestCase(2ul)]
    [TestCase(3ul)]
    public void ARobotReachesTheCafe(ulong seed)
    {
        var game = new Game(new Save(), seed);
        var robot = new Robot(game);
        int steps = 0;
        while (!game.CanWalk && game.Clock < 3 * 3600) { robot.Step(); if (++steps % 10 == 0) Sane.Check(game); }
        Assert.IsTrue(game.CanWalk, "never got there");
        Assert.IsTrue(game.Nodes.All(n => n.State == NodeState.Full), "every node bought by the last run");
        Assert.That(game.S.Run, Is.InRange(8, 13));

        // Free play: two more hours without going back, then a few more runs.
        game.FinishWalk();
        for (int i = 0; i < 72000; i++) { robot.Step(); if (i % 100 == 0) Sane.Check(game); if (i == 40000) game.GoBack(); }
        Assert.Less(game.S.Lettuce, 1e25, "no growth without bound");
    }

    /// <summary>Somebody who only ever holds the button and buys whatever he can afford still gets on.</summary>
    [Test]
    public void NobodyGetsStuck()
    {
        var game = new Game(new Save(), 8);
        double lastProgress = 0, longest = 0;
        game.Bought += r => Progress();
        game.Grown += n => Progress();
        game.Claimed += (i, p) => Progress();
        void Progress() { longest = Math.Max(longest, game.Clock - lastProgress); lastProgress = game.Clock; }

        // One slow hand: three presses a second for ten seconds, then ten seconds on the street, a look at the shop every minute.
        for (int turn = 0; !game.CanWalk && game.Clock < 3.5 * 3600; turn++)
        {
            if (game.InShell) { while (game.Nodes.FirstOrDefault(n => n.CanGrow) is Node node) game.Grow(node.Def.Id); game.SetOff(); }
            game.Press(30, 3);
            for (int i = 0; i < 15 && game.AnyVehicle(i % Content.LaneCount) is Vehicle v; i++) { game.Open(v, game.Now.HoverOpens ? OpenBy.Hover : OpenBy.Tap); game.Wait(.25); }
            for (int i = 0; i < 30 && game.Loose.Count > 0; i++) { game.Collect(game.Loose[0]); game.Wait(.15); }
            game.TidyUp();
            if (turn % 4 != 0) continue;
            game.ClaimAll();
            while (game.Rows.Where(r => r.CanBuy).OrderBy(r => r.Cost).FirstOrDefault() is Row row) game.Buy(row.Def.Id);
            if (game.ShouldGoBack) game.GoBack();
        }
        Assert.IsTrue(game.CanWalk, "never got there");
        Assert.Less(longest, 600, "longest time without anything bought, grown or claimed");
    }

    [Test]
    public void EightHoursAloneDoNoHarm()
    {
        var game = Bench.Start(s => { s.OwnAllNodes(right: false); s.BuildEverything(); for (int i = 0; i < s.Flowers.Length; i++) s.Flowers[i] = 2; s.Lettuce = 1e17; });
        for (int second = 0; second < 8 * 3600; second++)
        {
            game.Tick(1);
            game.TidyUp();
            if (second % 60 == 0) Sane.Check(game);
        }
        Assert.LessOrEqual(game.Queues().Sum(q => q.Count), 144);
        Assert.LessOrEqual(game.Loose.Count, 80);
        Assert.Less(game.S.ToText().Length, 20000);
        Assert.AreEqual(8 * 3600, game.Clock, 1);
    }

    [Test]
    public void TheSameSeedAndTheSameHandsMakeTheSameGame()
    {
        string Play(ulong seed) { var game = new Game(new Save(), seed); new Robot(game).Play(20 * 60); return game.S.ToText(); }
        Assert.AreEqual(Play(42), Play(42));
        Assert.AreNotEqual(Play(42), Play(43));
    }

    [Test]
    public void StrangeTimesDoNoHarm()
    {
        var game = Bench.Start(s => { s.OwnAllNodes(right: false); s.BuildEverything(); });
        foreach (double dt in new[] { 0, -1, double.NaN, double.NegativeInfinity }) game.Tick(dt);
        Assert.AreEqual(0, game.Clock);
        game.Tick(double.PositiveInfinity);
        Assert.AreEqual(Balance.LongestTick, game.Clock, 1e-6, "a long sleep counts as a short one");
        Sane.Check(game);
    }

    /// <summary>How fast the screen is drawn must not matter.</summary>
    [Test]
    public void TheSameAtEveryFrameRate()
    {
        double Opened(double frame)
        {
            var game = Bench.Start(s => { s.OwnAllNodes(right: false); s.BuildEverything(); });
            for (int i = (int)(1200 / frame); i > 0; i--) { game.Tick(frame); game.TidyUp(); }
            return game.S.Opened;
        }
        double smooth = Opened(1 / 120.0);
        Assert.AreEqual(1, Opened(1 / 30.0) / smooth, .03);
        Assert.AreEqual(1, Opened(1) / smooth, .03);
    }

    /// <summary>On phones and in the browser every bit of garbage costs a stutter sooner or later: only new vehicles and cargo may cost memory.</summary>
    [Test]
    public void PlayingMakesNoGarbage()
    {
        var game = Bench.Start(s => { s.OwnAllNodes(right: false); s.BuildEverything(); for (int i = 0; i < Content.ItemCount; i++) { s.Counts[i] = 1000; s.Claimed[i] = 1; s.Finds[i] = 1000; } for (int i = 0; i < s.Citations.Length; i++) s.Citations[i] = 1; });
        int made = 0;
        game.Arrived += (v, cause) => made++;
        game.Opened += (v, by, cargo) => made += cargo.Count;
        long used = 0;
        for (int i = 0; i < 60 * 120; i++)
        {
            if (i == 60 * 60) { used = 0; made = 0; }                               // the first minute warms up
            long before = GC.GetAllocatedBytesForCurrentThread();
            game.Tick(Bench.Frame);
            if (i % 8 == 0) game.Press(PressBy.Hand);
            if (i % 10 == 0) for (int lane = 0; lane < Content.LaneCount; lane++) if (game.Queue((Lane)lane, Side.Left).Count > 0) { game.Open(game.Queue((Lane)lane, Side.Left)[0], OpenBy.Hover); break; }
            while (game.Loose.Count > 20) game.Collect(game.Loose[game.Loose.Count - 1]);
            used += GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Assert.Greater(made, 500);
        Assert.LessOrEqual(used / (double)made, 100, "bytes for each vehicle or piece of cargo");
    }
}
