using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Traffic.Tests;

public sealed class StreetTests
{
    static int Sum(IEnumerable<Vehicle> vehicles) => vehicles.Sum(v => v.Stack);

    [TestCase(0, 1)]
    [TestCase(1, 2)]
    [TestCase(2, 3)]
    [TestCase(3, 4)]
    public void AGreenLightBringsAsManyAsRushHourSays(int rushes, int vehicles)
    {
        var game = Bench.Start(s => { for (int i = 1; i <= rushes; i++) s.Build("rush" + i); });
        game.Press(30);
        Assert.AreEqual(vehicles, game.Waiting);
    }

    [Test]
    public void TheFirstToComeTakesANewLane()
    {
        for (ulong seed = 1; seed <= 30; seed++)
        {
            var game = Bench.Start(s => { s.OpenLanes(Lane.Water, 3); s.Lettuce = 1e15; }, seed);
            var first = new List<Lane>(); game.Arrived += (v, cause) => first.Add(v.Lane);
            Assert.IsTrue(game.Buy("lane_runway"));
            game.Press(game.Now.SignalSize);
            Assert.AreEqual(Lane.Runway, first[0]);
        }
    }

    [Test]
    public void ANewLaneIsForgottenWithTheRun()
    {
        var game = Bench.Start(s => { s.OpenLanes(Lane.Water, 3); s.Lettuce = 1e15; });
        Assert.IsTrue(game.Buy("lane_runway")); game.NextRun();
        game.Press(game.Now.SignalSize);
        Assert.AreEqual(1, game.Waiting); Assert.AreEqual(Lane.Bike, game.AnyVehicle().Lane);
    }

    [Test]
    public void BothSidesFillEvenly()
    {
        var game = Bench.Start(s => s.OpenLanes(Lane.Stars));
        for (int i = 0; i < 100; i++)
        {
            game.Gift(1);
            for (int lane = 0; lane < Content.LaneCount; lane++)
                Assert.LessOrEqual(Math.Abs(Sum(game.Queue((Lane)lane, Side.Left)) - Sum(game.Queue((Lane)lane, Side.Right))), 1);
        }
    }

    [Test]
    public void LongQueuesStackUpInsteadOfGrowing()
    {
        var game = Bench.Start(s => s.OpenLanes(Lane.Stars));
        int arrived = 0, climbed = 0;
        game.Arrived += (v, cause) => arrived++;
        game.Stacked += (v, n) => { climbed += n; Assert.Greater(v.Stack, 1); };
        game.Gift(200); game.Gift(200); game.Gift(200);

        Assert.AreEqual(600, game.Waiting);
        Assert.AreEqual(600, game.Queues().Sum(q => Sum(q)));
        Assert.AreEqual(600, arrived + climbed);
        foreach (var queue in game.Queues()) Assert.LessOrEqual(queue.Count, Balance.QueueLimit);
        Assert.LessOrEqual(arrived, 144);

        // There is an end to it, too.
        for (int i = 0; i < 100; i++) game.Gift(200);
        foreach (var queue in game.Queues()) foreach (var v in queue) Assert.LessOrEqual(v.Stack, Balance.MaxStack);
    }

    [Test]
    public void LanesAreDrawnByTheirWeight()
    {
        var game = Bench.Start(s => s.OpenLanes(Lane.Stars, 3));
        var count = new double[Content.LaneCount];
        for (int i = 0; i < 300; i++)
        {
            game.Gift(100);
            foreach (var queue in game.Queues()) count[(int)queue[0].Lane] += Sum(queue);
            game.OpenAll();
            game.CollectAll();
        }
        double all = count.Sum(), shares = 0;
        for (int lane = 0; lane < Content.LaneCount; lane++)
        {
            Assert.AreEqual(game.Now.Share((Lane)lane), count[lane] / all, .01, ((Lane)lane).ToString());
            shares += game.Now.Share((Lane)lane);
        }
        Assert.AreEqual(1, shares, 1e-9);
    }

    [Test]
    public void ClosedLanesStayEmpty()
    {
        var game = Bench.Start(s => s.OpenLanes(Lane.Rail));
        game.Gift(200);
        for (int lane = 0; lane < Content.LaneCount; lane++)
        {
            Assert.AreEqual(lane <= (int)Lane.Rail, game.Now.IsOpen((Lane)lane));
            Assert.AreEqual(lane <= (int)Lane.Rail, game.Queue((Lane)lane, Side.Left).Count > 0);
        }
    }

    [Test]
    public void AStackYieldsOneItemPerVehicle()
    {
        var game = Bench.Start(s => s.Queued = "0 0 0 0 7 0;0 0 1 1 1 0;");
        var v = game.Queue(Lane.Bike, Side.Left)[0];
        int calls = 0;
        game.Opened += (opened, by, cargo) =>
        {
            calls++;
            Assert.AreSame(v, opened);
            Assert.AreEqual(OpenBy.Tap, by);
            Assert.AreEqual(7, cargo.Sum(c => c.Count));
            Assert.AreEqual(cargo.Count, cargo.Select(c => c.Item).Distinct().Count(), "equal items share a pile");
            foreach (var c in cargo) Assert.AreEqual(c.Count * game.Now.Worth(Lane.Bike), c.Worth);
            Assert.IsFalse(game.Queue(Lane.Bike, Side.Left).Contains(opened), "it has left its queue already");
        };
        Assert.AreEqual(8, game.Waiting);
        Assert.IsTrue(game.Open(v, OpenBy.Tap));
        Assert.IsFalse(game.Open(v, OpenBy.Tap), "only once");
        Assert.IsFalse(game.Open(null, OpenBy.Tap));
        Assert.AreEqual(1, calls);
        Assert.AreEqual(1, game.Waiting);
        Assert.AreEqual(7, game.S.Opened);
        Assert.AreEqual(7, game.Loose.Sum(c => c.Count));
    }

    [TestCase(0, 1)]
    [TestCase(1, 3)]                // painted
    [TestCase(2, 10)]               // was in the sinkhole
    [TestCase(3, 30)]
    public void PaintAndSinkholesMakeCargoWorthMore(int flags, double factor)
    {
        var game = Bench.Start(s => s.Queued = "0 1 0 0 1 " + flags + ";");
        game.OpenAll();
        Assert.AreEqual(game.Now.Worth(Lane.Bike) * factor, game.Loose[0].Worth);
        Assert.AreEqual((flags & 1) != 0, game.Loose[0].Painted);
        Assert.AreEqual((flags & 2) != 0, game.Loose[0].Sunk);
        Assert.AreEqual((flags & 1) != 0 ? 1 : 0, game.S.Painted);
    }

    [Test]
    public void CollectingPaysOnce()
    {
        var game = Bench.Start(s => s.Loose = "3 4 40 0;");
        var c = game.Loose[0];
        double paid = 0;
        int found = -1;
        game.Collected += (cargo, worth) => { Assert.AreSame(c, cargo); paid += worth; };
        game.Found += item => found = item;

        Assert.AreEqual(40, game.Collect(c));
        Assert.AreEqual(0, game.Collect(c));
        Assert.AreEqual(0, game.Collect(null));
        Assert.AreEqual(40, paid);
        Assert.AreEqual(40, game.S.Lettuce);
        Assert.AreEqual(4, game.Count(3));
        Assert.AreEqual(3, found);
        Assert.IsTrue(game.IsFound(3));
        Assert.IsEmpty(game.Loose);
    }

    [Test]
    public void PilesCanBePutTogether()
    {
        var game = Bench.Start(s => s.Loose = "2 1 10 0;2 3 90 1;4 1 10 0;");
        Cargo a = game.Loose[0], b = game.Loose[1], other = game.Loose[2];
        game.Merge(a, other);
        game.Merge(a, a);
        Assert.AreEqual(3, game.Loose.Count, "only equal items fit together");

        game.Merge(a, b);
        Assert.AreEqual(2, game.Loose.Count);
        Assert.AreEqual(4, a.Count);
        Assert.AreEqual(100, a.Worth);
        Assert.IsTrue(a.Painted);
        Assert.IsTrue(b.Taken);
        Assert.AreEqual(0, game.Collect(b), "it is part of the other pile now");
        Assert.AreEqual(110, game.CollectAll());
        Assert.AreEqual(4, game.Count(2));
    }

    [Test]
    public void TailgatersComeAsOftenAsTheSignSays()
    {
        var game = Bench.Start(s => { s.Own("tail", 2); s.OpenLanes(Lane.Road); });
        int followers = 0;
        game.Arrived += (v, cause) => { if (cause == Cause.Tailgater) followers++; };
        for (int i = 0; i < 100; i++) { game.Gift(40); game.OpenAll(); game.CollectAll(); }
        Assert.AreEqual(game.Now.TailChance, followers / game.S.Opened, .02);
    }

    [Test]
    public void AFenderBenderOpensNeighboursInTheSameQueue()
    {
        var game = Bench.Start(s => s.Own("bender", 2));
        var opened = new List<Vehicle>();
        int bumped = 0;
        game.Opened += (v, by, cargo) => { opened.Add(v); if (by == OpenBy.Bender) bumped++; };
        for (int i = 0; i < 400; i++)
        {
            game.Gift(24);
            opened.Clear();
            var queue = game.Queue(Lane.Bike, (Side)(i % 2)).ToArray();
            int at = i % queue.Length;
            game.Open(queue[at], OpenBy.Tap);
            Assert.AreSame(queue[at], opened[0]);
            var places = opened.Select(v => Array.IndexOf(queue, v)).OrderBy(p => p).ToArray();
            for (int p = 0; p < places.Length; p++) Assert.AreEqual(places[0] + p, places[p], "a row of neighbours");
            game.OpenAll();
            game.CollectAll();
        }
        Assert.Greater(bumped, 1000);
    }

    [TestCase(1)]
    [TestCase(2)]
    public void TheMoleOpensVehiclesFromBelow(int level)
    {
        var game = Bench.Start(s => { s.Own("mole", level); s.OpenLanes(Lane.Water); });
        int opened = 0;
        game.Opened += (v, by, cargo) => { opened++; Assert.AreEqual(OpenBy.Mole, by); };
        game.Gift(200);
        game.Wait(20);
        Assert.AreEqual(Balance.Mole[level] * 20, opened, 2);
    }

    [Test]
    public void CarpoolersShareARoofAndGetABonus()
    {
        var game = Bench.Start(s => s.Own("carpool"));
        game.Gift(10);
        Assert.AreEqual(10, game.Waiting);
        foreach (var side in new[] { Side.Left, Side.Right }) Assert.LessOrEqual(game.Queue(Lane.Bike, side).Count, Balance.CarpoolLimit);

        var tower = Bench.Start(s => { s.Own("carpool"); s.Queued = "0 0 0 0 5 0;"; });
        tower.OpenAll();
        double plain = tower.Now.Worth(Lane.Bike) * 5;
        Assert.AreEqual(plain * (1 + 4 * Balance.CarpoolBonus), tower.Loose.Sum(c => c.Worth), 3);
    }

    [Test]
    public void TheSinkholeSwallowsAndGivesBack()
    {
        var game = Bench.Start(s => { s.Own("sink"); s.SinkIn = 5; });
        var swallowed = new List<Vehicle>();
        var back = new List<Vehicle>();
        bool open = false;
        game.SinkholeOpened += lane => { open = true; Assert.AreEqual(Lane.Bike, lane); };
        game.SinkholeClosed += () => open = false;
        game.Swallowed += v => { Assert.IsTrue(open); swallowed.Add(v); };
        game.Arrived += (v, cause) => { if (cause == Cause.Sinkhole) back.Add(v); };
        game.Gift(20);

        game.Wait(4.9);
        Assert.IsFalse(open);
        game.Wait(Balance.SinkOpen);
        Assert.IsTrue(open);
        Assert.IsNotEmpty(swallowed);
        Assert.AreEqual(20 - Sum(swallowed), game.Waiting);
        Assert.IsFalse(game.Open(swallowed[0], OpenBy.Tap), "it is out of reach");

        game.Wait(.5);
        Assert.IsFalse(open);
        Assert.AreEqual(swallowed.Count, back.Count);
        Assert.AreEqual(20, game.Waiting);
        foreach (var v in back) { Assert.IsTrue(v.Sunk); Assert.IsFalse(swallowed.Contains(v)); }

        game.Open(back[0], OpenBy.Tap);
        Assert.AreEqual(game.Now.Worth(Lane.Bike) * Balance.SinkWorth, game.Loose[0].Worth);
    }

    [Test]
    public void NobodyIsLostInTheSinkhole()
    {
        var game = Bench.Start(s => { s.Own("sink"); s.OpenLanes(Lane.Stars); });
        int holes = 0;
        game.SinkholeOpened += lane => holes++;
        game.Gift(90);
        for (int i = 0; i < 600; i++) { game.Wait(.5); game.Gift(1); }
        game.Wait(Balance.SinkOpen + .1);
        while (game.Queues().Sum(q => Sum(q)) < 690) game.Wait(.5);
        Assert.AreEqual(690, game.Waiting);
        Assert.AreEqual(300 / Balance.SinkEvery, holes, 2);
    }

    /// <summary>Whatever the dice say, the last item of a set does not keep him waiting for ever.</summary>
    [TestCase(Lane.Bike)]
    [TestCase(Lane.Water)]
    [TestCase(Lane.Stars)]
    public void AnItemThatLagsBehindGetsLikelier(Lane lane)
    {
        int first = (int)lane * Content.ItemsPerLane, need = Balance.Need[(int)lane];
        double worst = 0, sum = 0;
        for (ulong seed = 1; seed <= 200; seed++)
        {
            var game = Bench.Start(s => s.OpenLanes(lane), seed);
            int opened = 0;
            while (true)
            {
                game.Gift(1);
                var v = game.AnyVehicle();
                bool ours = v.Lane == lane;
                game.Open(v, OpenBy.Tap);
                game.CollectAll();
                if (!ours) continue;
                opened++;
                if (Enumerable.Range(first, Content.ItemsPerLane).All(game.CanClaim)) break;
            }
            double ratio = opened / (double)(need * Content.ItemsPerLane);
            worst = Math.Max(worst, ratio);
            sum += ratio / 200;
        }
        Assert.Less(sum, 1.4, "on average");
        Assert.Less(worst, 2, "at worst");
    }

    [Test]
    public void AGiftHasItsLimits()
    {
        var game = Bench.Start();
        game.Gift(0);
        game.Gift(-5);
        Assert.AreEqual(0, game.Waiting);
        game.Gift(int.MaxValue);
        Assert.AreEqual(200, game.Waiting);
    }

    [Test]
    public void DriversFitTheirLane()
    {
        var game = Bench.Start(s => s.OpenLanes(Lane.Stars, 3));
        bool alien = false;
        game.Arrived += (v, cause) =>
        {
            Assert.That(v.Driver, Is.InRange(0, Content.Drivers.Length - 1));
            Assert.That(v.Kind, Is.InRange(0, 2));
            if (v.Driver < Content.Drivers.Length - 2) return;
            alien = true;
            Assert.AreEqual(Lane.Stars, v.Lane, "aliens stay in the Milky Way");
        };
        for (int i = 0; i < 50; i++) { game.Gift(50); game.OpenAll(); game.CollectAll(); }
        Assert.IsTrue(alien);
    }
}
