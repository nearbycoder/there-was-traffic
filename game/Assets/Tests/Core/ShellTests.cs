using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Traffic.Tests;

/// <summary>Going back, and the skill tree.</summary>
public sealed class ShellTests
{
    static readonly string[] AllNodes = Content.Nodes.Select(n => n.Id).ToArray();

    /// <summary>What has to get better with every level of a node.</summary>
    static double Effect(Game game, string node)
    {
        var now = game.Now;
        if (Content.Nodes[Content.Node(node)].Lane is Lane lane) return now.Traffic(lane);
        switch (node)
        {
            case "whorl1": case "whorl2": return now.Cargo;
            case "look": return now.HoverOpens ? 1 : 0;
            case "pigeon1": case "pigeon2": case "pigeon3": case "pigeon4": return now.Pigeons;
            case "coffee": return now.PeckAlone + now.PeckBeside;
            case "lucky": return now.LuckyChance;
            case "tail": return now.TailChance;
            case "reach": return now.Reach;
            case "paint": case "paint2": return now.PaintChance;
            case "idle": return now.Idling;
            case "wave": return now.WaveMost;
            case "cart": return game.Cart == null ? 0 : 1;
            case "cart2": return -now.FlowerPrice;
            case "glove": return now.Keep;
            case "mole": return now.MoleRate;
            case "sweep": return now.SweeperSpeed;
            case "foot": return now.StompChance;
            case "foot2": return now.StompPower;
            case "toll": return now.TollPerPress;
            case "carpool": return now.Carpool ? 1 : 0;
            case "bender": return now.BenderChance;
            case "sink": return now.Sinkhole ? 1 : 0;
            case "right": return game.Row("walk").Visible ? 1 : 0;
            default: throw new ArgumentException("nobody has thought about " + node);
        }
    }

    [TestCaseSource(nameof(AllNodes))]
    public void EveryNodeDoesWhatItSays(string id)
    {
        // In the middle of a run, with everything nearer to the centre in place: growing takes effect at once.
        int index = Content.Node(id), max = Balance.NodeCosts[index].Length;
        var game = Bench.Start(s =>
        {
            for (int i = 0; i < index; i++) s.Nodes[i] = Balance.NodeCosts[i].Length;
            s.OpenLanes(Lane.Stars);
        });
        var node = game.Node(id);
        int events = 0;
        game.Grown += n => { Assert.AreSame(node, n); events++; };
        Assert.AreEqual(NodeState.Seen, node.State);

        for (int level = 1; level <= max; level++)
        {
            int cost = node.Cost;
            double effect = Effect(game, id);
            string now = node.Now, next = node.Next;
            Assert.AreEqual(Balance.NodeCosts[index][level - 1], cost);
            Assert.IsNotEmpty(now);
            Assert.IsNotEmpty(next);
            Assert.AreNotEqual(now, next);

            game.S.Patience = cost - 1;
            Assert.IsFalse(node.CanGrow);
            Assert.IsFalse(game.Grow(id), "a little too impatient");

            game.S.Patience = cost + 3;
            Assert.IsTrue(node.CanGrow);
            Assert.IsTrue(game.Grow(id));
            Assert.AreEqual(3, game.S.Patience);
            Assert.AreEqual(level, node.Level);
            Assert.AreEqual(level, events);
            Assert.Greater(Effect(game, id), effect);
            Assert.AreEqual(next, node.Now, "what was promised is what he got");
            Assert.AreEqual(level < max ? NodeState.Open : NodeState.Full, node.State);
        }

        game.S.Patience = 100000;
        Assert.IsFalse(game.Grow(id));
        Assert.AreEqual(0, node.Cost);
        Assert.AreEqual("", node.Next);
    }

    [Test]
    public void OnlyNeighboursOfOwnedNodesAreInSight()
    {
        var game = Bench.Start(s => s.Patience = 100000);
        Assert.AreEqual("whorl1", game.Nodes.Single(n => n.State != NodeState.Hidden).Def.Id);
        Assert.IsFalse(game.Grow("look"), "still hidden");
        Assert.IsFalse(game.Grow("nonsense"));
        Assert.IsFalse(game.Grow(null));

        var dice = new Rng(11);
        while (game.Nodes.Any(n => n.CanGrow))
        {
            var open = game.Nodes.Where(n => n.CanGrow).ToArray();
            game.Grow(open[dice.Below(open.Length)].Def.Id);
            foreach (var node in game.Nodes)
            {
                bool others = game.Nodes.All(n => n == node || n.Finished);
                bool reachable = node.Def.Id == "right" ? others : node.Def.Parents.Length == 0 || node.Def.Parents.Any(p => game.Node(p).Level > 0);
                Assert.AreEqual(reachable, node.State != NodeState.Hidden, node.Def.Id);
            }
        }
        Assert.IsTrue(game.Nodes.All(n => n.State == NodeState.Full), "every node can be reached");
    }

    [Test]
    public void GoingBackEndsTheRunAndKeepsWhatMatters()
    {
        var game = Bench.Start(s => { s.Own("whorl1"); s.Give("rose"); s.Citations[0] = 1; s.Collected = 1; });
        game.Unveil("lane_rail");
        game.Gift(60);
        game.OpenAll(30);
        game.CollectAll();
        game.OpenAll(10);
        game.Earn(8);
        double finds = game.S.Finds.Sum();
        int events = 0;
        game.WentBack += () => { events++; Assert.IsTrue(game.InShell); };

        Assert.IsTrue(game.CanGoBack);
        game.GoBack();
        Assert.AreEqual(1, events);
        Assert.AreEqual(2, game.S.Run);
        Assert.AreEqual(1, game.S.GoneBack);
        Assert.AreEqual(0, game.S.Lettuce);
        Assert.AreEqual(0, game.Waiting);
        Assert.AreEqual(0, game.Queues().Sum(q => q.Count));
        Assert.IsEmpty(game.Loose);
        Assert.IsTrue(game.Rows.All(r => r.Level == 0 && !r.Visible));
        Assert.IsTrue(game.S.Counts.All(c => c == 0));
        Assert.IsTrue(game.S.Claimed.All(c => c == 0));
        Assert.AreEqual(0, game.Signal);
        Assert.IsFalse(game.CanGoBack);

        Assert.AreEqual(8, game.S.Patience);
        Assert.AreEqual(1, game.Node("whorl1").Level);
        Assert.AreEqual(1, game.Flower(Content.Flower("rose")));
        Assert.IsTrue(game.HasCitation(0));
        Assert.AreEqual(finds, game.S.Finds.Sum());
    }

    [Test]
    public void TheStreetStandsStillWhileHeIsInHisShell()
    {
        var game = Bench.Start(s => { s.OwnAllNodes(right: false); s.TruckIn = 3; });
        game.Gift(10);
        var waiting = game.AnyVehicle();
        game.OpenAll(3);
        var cargo = game.Loose[0];
        game.Earn(5);
        game.GoBack();
        Assert.IsFalse(game.Open(waiting, OpenBy.Tap));
        Assert.AreEqual(0, game.Collect(cargo));
        double seconds = game.S.SecondsThisRun;
        game.Wait(10);
        Assert.AreEqual(0, game.Press(PressBy.Hand).Amount);
        Assert.AreEqual(0, game.Waiting);
        Assert.AreEqual(0, game.S.Pecks);
        Assert.AreEqual(seconds, game.S.SecondsThisRun);
        Assert.IsNull(game.Truck);
        game.Gift(5);
        Assert.AreEqual(0, game.Waiting);
        Assert.IsFalse(game.Buy("wait1"));

        int events = 0;
        game.SetOffAgain += () => events++;
        game.SetOff();
        game.SetOff();
        Assert.AreEqual(1, events);
        Assert.IsFalse(game.InShell);
        Assert.AreEqual(0, game.S.SecondsThisRun);
        Assert.AreEqual(0, game.S.PatienceThisRun);
        Assert.AreEqual(5, game.S.Patience);
    }

    [Test]
    public void WithoutPatienceHeStays()
    {
        var game = Bench.Start(s => s.Lettuce = 1e9);
        Assert.IsFalse(game.CanGoBack);
        game.GoBack();
        Assert.IsFalse(game.InShell);
        Assert.AreEqual(1, game.S.Run);
        game.SetOff();
        Assert.AreEqual(1e9, game.S.Lettuce);
    }

    [Test]
    public void ReadyClaimsAreTakenAlong()
    {
        var game = Bench.Start(s => { s.Counts[0] = s.Counts[5] = 50; });
        Assert.IsTrue(game.CanGoBack);
        game.GoBack();
        Assert.AreEqual(Balance.ClaimPays[0] + Balance.ClaimPays[1], game.S.Patience);
    }

    [TestCase(0, 0, 0)]
    [TestCase(1, 0, 100)]
    [TestCase(1, 1, 120)]
    [TestCase(1, 2, 140)]
    [TestCase(0, 2, 0)]
    public void TheGloveCompartmentKeepsLettuce(int glove, int forgetMeNot, double kept)
    {
        var game = Bench.Start(s => { s.Own("glove", glove); s.Give("forget_me_not", forgetMeNot); s.Lettuce = 1000; });
        game.Earn(1);
        Assert.AreEqual(kept, game.Kept, "said before he goes");
        game.GoBack();
        Assert.AreEqual(kept, game.Kept, "and in the shell");
        game.SetOff();
        Assert.AreEqual(kept, game.S.Lettuce);
        Assert.AreEqual(0, game.S.Pocket);
    }

    [Test]
    public void AGloveGrownOnTheSameVisitStillCounts()
    {
        var game = Bench.Start(s => { s.Own("whorl2"); s.Lettuce = 1000; });
        game.Earn(500);
        game.GoBack();
        Assert.AreEqual(0, game.Kept);
        Assert.IsTrue(game.Grow("glove"));
        game.SetOff();
        Assert.AreEqual(100, game.S.Lettuce);
    }

    [Test]
    public void AlreadyIdlingWaitsForHim()
    {
        var game = Bench.Start(s => s.Own("idle"));
        int idling = 0;
        game.Arrived += (v, cause) => { Assert.AreEqual(Cause.Idling, cause); Assert.IsFalse(game.InShell); idling++; };
        game.NextRun();
        Assert.AreEqual(Balance.Idling, idling);
        Assert.AreEqual(Balance.Idling, game.Waiting);
    }

    [Test]
    public void TheTollPassOpensTheBoothAtTheStart()
    {
        var game = Bench.Start(s => s.Own("toll", 2));
        game.NextRun();
        Assert.AreEqual(1, game.Row("toll1").Level);
        Assert.AreEqual(Balance.Toll[1] * Balance.TollPass[2], game.Press(PressBy.Hand).Toll);
    }

    /// <summary>He pats his shell once per run. Quick players are asked sooner, and everybody is asked in the end.</summary>
    [Test]
    public void HePatsHisShellWhenEnoughHasComeTogether()
    {
        double Asked(int patience)
        {
            var game = Bench.Start();
            int pats = 0;
            double at = -1;
            game.PattedShell += () => { pats++; at = game.S.SecondsThisRun; };
            game.Earn(patience);
            for (int i = 0; i < 3600; i++) game.Tick(1);
            Assert.LessOrEqual(pats, 1);
            Assert.AreEqual(pats == 1, game.ShouldGoBack);
            if (pats == 1) { game.NextRun(); Assert.IsFalse(game.ShouldGoBack); }
            return at;
        }
        Assert.AreEqual(-1, Asked(1), "one Patience is allowed, but not worth a reminder");
        double little = Asked(12), usual = Asked(15), much = Asked(30);
        Assert.Greater(little, usual);
        Assert.Greater(usual, much);
        Assert.That(usual, Is.InRange(330, 480));
    }

    [Test]
    public void OnceEverythingIsClaimedThereIsNoReasonToStay()
    {
        var game = Bench.Start(s => { for (int i = 0; i < Content.ItemCount; i++) s.Counts[i] = 99; });
        game.Tick(.1);
        Assert.IsFalse(game.ShouldGoBack);
        game.ClaimAll();
        game.Tick(.1);
        Assert.IsTrue(game.ShouldGoBack);
    }

    [Test]
    public void TheLastNodePutsWalkOnSale()
    {
        var game = Bench.Start(s => { s.OwnAllNodes(right: false); s.Patience = 10000; s.Lettuce = 1e17; });
        Assert.IsFalse(game.Row("walk").Visible);
        Assert.IsFalse(game.Buy("walk"));
        Assert.IsTrue(game.Grow("right"));
        Assert.IsTrue(game.Row("walk").Visible);
        Assert.IsFalse(game.CanWalk);
        Assert.IsTrue(game.Buy("walk"));
        Assert.IsTrue(game.CanWalk);

        // The closing scene: presses are passed on, nothing else moves.
        game.Gift(5);
        double pecks = game.S.Pecks, presses = game.S.Presses;
        int heard = 0;
        game.Pressed += p => { if (game.Walked) return; heard++; Assert.AreEqual(1, p.Amount); Assert.AreEqual(0, p.Greens); };
        game.Press(5, 2);
        Assert.AreEqual(5, heard);
        Assert.AreEqual(0, game.Waiting);
        Assert.AreEqual(pecks, game.S.Pecks);
        Assert.AreEqual(presses, game.S.Presses);
        Assert.IsFalse(game.CanGoBack);

        game.FinishWalk();
        Assert.IsTrue(game.Walked);
        Assert.IsFalse(game.CanWalk);
        Assert.IsFalse(game.Row("walk").Visible);
        game.Press(60);
        Assert.Greater(game.S.Greens, 0, "and free play goes on");
        game.NextRun();
        Assert.IsFalse(game.Row("walk").Visible, "he is across for good");
        Assert.IsTrue(game.Reload().Walked);
    }
}
