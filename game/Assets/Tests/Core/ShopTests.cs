using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Traffic.Tests;

public sealed class ShopTests
{
    static readonly string[] AllRows = Content.Rows.Select(r => r.Id).ToArray();

    /// <summary>What has to get better with every level of a row.</summary>
    static double Effect(Game game, string row)
    {
        var now = game.Now;
        if (Content.Rows[Content.Row(row)].Lane is Lane lane) return row.StartsWith("lane_") ? now.Share(lane) : now.Worth(lane);
        switch (row)
        {
            case "wait1": case "wait2": case "wait3": return -now.SignalSize;
            case "rush1": case "rush2": case "rush3": return now.VehiclesPerGreen;
            case "billboard": return now.Cargo;
            case "toll1": case "toll2": return now.TollPerPress;
            case "walk": return game.CanWalk ? 1 : 0;
            default: throw new ArgumentException("nobody has thought about " + row);
        }
    }

    [TestCaseSource(nameof(AllRows))]
    public void EveryPurchaseDoesWhatItSays(string id)
    {
        var game = Bench.Start(s => { s.OwnAllNodes(); s.Own("toll", 0); for (int i = 0; i < 6; i++) s.Counts[i] = 1; s.Collected = 6; });
        var row = game.Unveil(id);
        Assert.IsTrue(row.Visible, "it never shows up");
        int max = row.Max, events = 0;
        game.Bought += r => { if (r == row) events++; };

        for (int level = 1; level <= max; level++)
        {
            double cost = row.Cost, effect = Effect(game, id), purchases = game.S.Purchases;
            string now = row.Now, next = row.Next;
            Assert.AreEqual(Balance.RowCosts[row.Index][level - 1], cost);
            Assert.IsNotEmpty(now);
            Assert.IsNotEmpty(next);
            Assert.AreNotEqual(now, next);

            game.S.Lettuce = Math.BitDecrement(cost);
            Assert.IsFalse(row.CanBuy);
            Assert.IsFalse(game.Buy(id), "a little too poor");

            game.S.Lettuce = cost;
            Assert.IsTrue(row.CanBuy);
            Assert.IsTrue(game.Buy(id));
            Assert.AreEqual(0, game.S.Lettuce);
            Assert.AreEqual(level, row.Level);
            Assert.AreEqual(level, events);
            Assert.AreEqual(purchases + 1, game.S.Purchases);
            Assert.Greater(Effect(game, id), effect);
            if (next != "open") Assert.AreEqual(next, row.Now, "what was promised is what he got");
        }

        Assert.IsTrue(row.Finished);
        Assert.IsFalse(row.Visible);
        Assert.AreEqual(0, row.Cost);
        Assert.AreEqual("", row.Next);
        game.S.Lettuce = 1e30;
        Assert.IsFalse(game.Buy(id));
        Assert.AreEqual(max, row.Level);
    }

    [TestCase("val_bike", Lane.Bike)]
    [TestCase("val_road", Lane.Road)]
    [TestCase("val_stars", Lane.Stars)]
    public void SignsTellTheTruthAboutTheWorthOfCargo(string row, Lane lane)
    {
        string promised = null;
        for (int level = 0; level <= 7; level++)
        {
            var game = Bench.Start(s => { s.Own("whorl1"); s.Give("tulip"); s.Give("daisy", 2); s.OpenLanes(Lane.Stars); s.Build(row, level); });
            double each = 0;
            game.Opened += (v, by, cargo) => { if (v.Lane == lane) each = cargo[0].Worth / cargo[0].Count; };
            while (each == 0) { game.Gift(50); game.OpenAll(); }
            Assert.AreEqual(Num.Short(each) + " each", game.Row(row).Now);
            if (level > 0) Assert.AreEqual(promised, game.Row(row).Now);
            promised = game.Row(row).Next;
        }
    }

    [Test]
    public void TheShopUnfoldsBitByBit()
    {
        var game = Bench.Start();
        Assert.IsFalse(game.Rows.Any(r => r.Visible), "empty until the first lettuce");
        game.Gift(1);
        game.OpenAll();
        game.CollectAll();
        Assert.AreEqual("wait1", game.Rows.Single(r => r.Visible).Def.Id);

        game.S.Lettuce = 1e6;
        game.Buy("wait1");
        Assert.AreEqual(1, game.Rows.Count(r => r.Visible));
        game.Buy("wait1");
        Assert.IsTrue(game.Row("val_bike").Visible);
        game.Buy("wait1");
        Assert.IsTrue(game.Row("rush1").Visible);
        Assert.IsFalse(game.Row("lane_road").Visible);
        game.Buy("rush1");
        Assert.IsTrue(game.Row("lane_road").Visible);
    }

    [Test]
    public void TheShopIsNeverCrowdedAndCanBeBoughtEmpty()
    {
        var game = Bench.Start(s => { s.Own("right"); s.Counts[0] = 1; s.Collected = 1; }, 7);
        var appeared = new List<string>();
        game.Appeared += r => appeared.Add(r.Def.Id);
        double spent = 0, all = Balance.RowCosts.Sum(c => c.Sum());
        game.Bought += r => spent += Balance.RowCosts[r.Index][r.Level - 1];
        var dice = new Rng(3);
        for (int i = 0; i < 500 && game.Rows.Any(r => r.Visible && r.Def.Id != "walk"); i++)
        {
            var shown = game.Rows.Where(r => r.Visible).ToArray();
            Assert.LessOrEqual(shown.Length, Balance.RowsShown + 2, "lanes and WALK may come on top");
            game.S.Lettuce = 1e30;
            game.S.Counts[i % Content.ItemCount] = Math.Max(1, game.S.Counts[i % Content.ItemCount]);
            var pick = shown.Where(r => r.Def.Id != "walk").ToArray();
            game.Buy(pick[dice.Below(pick.Length)].Def.Id);
        }
        Assert.IsTrue(game.Rows.All(r => r.Finished || r.Def.Id == "walk"));
        Assert.AreEqual(appeared.Count, appeared.Distinct().Count());
        Assert.AreEqual(1, spent / (all - Balance.RowCosts[Content.Row("walk")][0]), 1e-9);
    }

    [Test]
    public void NothingCanBeHadWithoutASign()
    {
        var game = Bench.Start(s => s.Lettuce = 1e30);
        foreach (var row in game.Rows) Assert.IsFalse(game.Buy(row.Def.Id), row.Def.Id);
        Assert.IsFalse(game.Buy("nonsense"));
        Assert.IsFalse(game.Buy(null));
        Assert.AreEqual(1e30, game.S.Lettuce);
    }

    [Test]
    public void OpeningALaneIsAnEvent()
    {
        var game = Bench.Start(s => { s.Counts[0] = 1; s.Collected = 1; });
        var opened = new List<Lane>();
        game.LaneOpened += opened.Add;
        game.Unveil("lane_stars");
        game.S.Lettuce = 1e30;
        while (game.Buy("lane_stars")) { }
        Assert.AreEqual(new[] { Lane.Road, Lane.Rail, Lane.Water, Lane.Runway, Lane.Stars }, opened.ToArray(), "once each, not with every level");
    }

    [Test]
    public void ABillboardPaysForEveryDifferentItem()
    {
        var game = Bench.Start(s => { s.Build("billboard", 3); s.Loose = "0 1 10 0;1 1 10 0;1 1 10 0;2 1 10 0;"; });
        Assert.AreEqual(1, game.Now.Cargo);
        game.CollectAll();
        Assert.AreEqual(3, game.Now.KindsFound);
        Assert.AreEqual(1 + 3 * Balance.Billboard[3], game.Now.Cargo, 1e-9);
    }

    [Test]
    public void AShorterWaitNeverLeavesTheSignalOverfull()
    {
        var game = Bench.Start(s => { s.Collected = 1; s.Lettuce = 1e6; });
        game.Press(29);
        game.Buy("wait1");
        Assert.Less(game.Signal, game.Now.SignalSize);
        Assert.IsTrue(game.Press(PressBy.Hand).Green);
    }
}
