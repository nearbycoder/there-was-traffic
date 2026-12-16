using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Traffic.Tests;

/// <summary>Words and numbers belong together: every list in Balance fits its list in Content, and both follow the design.</summary>
public sealed class ContentTests
{
    [Test]
    public void EveryRowHasItsLevels()
    {
        var levels = new Dictionary<string, int>
        {
            ["wait1"] = 5, ["wait2"] = 2, ["wait3"] = 1, ["rush1"] = 1, ["rush2"] = 1, ["rush3"] = 1, ["billboard"] = 3, ["toll1"] = 1, ["toll2"] = 1, ["walk"] = 1,
            ["val_bike"] = 7, ["val_road"] = 7, ["val_rail"] = 7, ["val_water"] = 7, ["val_runway"] = 7, ["val_stars"] = 7,
            ["lane_road"] = 5, ["lane_rail"] = 5, ["lane_water"] = 5, ["lane_runway"] = 5, ["lane_stars"] = 5,
        };
        Assert.AreEqual(levels.Count, Content.Rows.Length);
        Assert.AreEqual(levels.Count, Balance.RowCosts.Length);
        foreach (var row in Content.Rows) Assert.AreEqual(levels[row.Id], Balance.RowCosts[Content.Row(row.Id)].Length, row.Id);
    }

    [Test]
    public void EveryNodeHasItsLevels()
    {
        var levels = new Dictionary<string, int>
        {
            ["whorl1"] = 1, ["look"] = 1, ["tail"] = 2, ["lucky"] = 2, ["paint"] = 1, ["paint2"] = 2, ["scenic_road"] = 1, ["scenic_rail"] = 1, ["scenic_water"] = 1,
            ["scenic_runway"] = 1, ["scenic_stars"] = 1, ["pigeon1"] = 1, ["pigeon2"] = 1, ["pigeon3"] = 1, ["pigeon4"] = 1, ["coffee"] = 2, ["reach"] = 3, ["cart"] = 1,
            ["cart2"] = 2, ["wave"] = 2, ["foot"] = 2, ["foot2"] = 1, ["sweep"] = 1, ["mole"] = 2, ["whorl2"] = 1, ["toll"] = 2, ["glove"] = 1, ["idle"] = 1,
            ["carpool"] = 1, ["bender"] = 2, ["sink"] = 1, ["right"] = 1,
        };
        Assert.AreEqual(levels.Count, Content.Nodes.Length);
        Assert.AreEqual(levels.Count, Balance.NodeCosts.Length);
        foreach (var node in Content.Nodes) Assert.AreEqual(levels[node.Id], Balance.NodeCosts[Content.Node(node.Id)].Length, node.Id);
    }

    [Test]
    public void PricesRiseWithinARow()
    {
        foreach (var row in Content.Rows)
        {
            double last = 0;
            foreach (double cost in Balance.RowCosts[Content.Row(row.Id)]) { Assert.Greater(cost, last, row.Id); last = cost; }
        }
        foreach (var node in Content.Nodes)
        {
            int last = 0;
            foreach (int cost in Balance.NodeCosts[Content.Node(node.Id)]) { Assert.Greater(cost, last, node.Id); last = cost; }
        }
    }

    [Test]
    public void EveryLevelIsBetterThanTheOneBefore()
    {
        foreach (var lane in Content.Lanes)
        {
            Assert.That(Balance.Worth[(int)lane.Lane], Is.Ordered.Ascending.And.Unique, lane.Id);
            Assert.That(Balance.Traffic[(int)lane.Lane], Is.Ordered.Ascending.And.Unique, lane.Id);
            Assert.AreEqual(8, Balance.Worth[(int)lane.Lane].Length, lane.Id);
        }
        foreach (var list in new[] { Balance.Lucky, Balance.Stomp, Balance.PeckBeside, Balance.PeckAlone, Balance.Coffee, Balance.Toll, Balance.TollShare, Balance.TollPass, Balance.Tail, Balance.Paint, Balance.Bender, Balance.Reach, Balance.Mole, Balance.Billboard })
            Assert.That(list, Is.Ordered.Ascending.And.Unique);
        Assert.That(Balance.Signal, Is.Ordered.Descending.And.Unique);
        Assert.That(Balance.FlowerDiscount, Is.Ordered.Descending.And.Unique);
    }

    [Test]
    public void ThirtyItemsInSixLanes()
    {
        Assert.AreEqual(Content.ItemCount, Content.Items.Length);
        for (int i = 0; i < Content.ItemCount; i++) Assert.AreEqual((Lane)(i / Content.ItemsPerLane), Content.Items[i].Lane, Content.Items[i].Id);
        Assert.AreEqual(Content.LaneCount, Content.Lanes.Length);
        Assert.AreEqual(Content.LaneCount, Content.Vehicles.Length);
        foreach (var kinds in Content.Vehicles) Assert.AreEqual(3, kinds.Length);
        Assert.AreEqual(12, Content.Drivers.Length);
        Assert.AreEqual(14, Content.Flowers.Length);
        Assert.AreEqual(22, Content.Citations.Length);
    }

    [Test]
    public void IdsAreUniqueAndFindTheirWayBack()
    {
        for (int i = 0; i < Content.Rows.Length; i++) Assert.AreEqual(i, Content.Row(Content.Rows[i].Id));
        for (int i = 0; i < Content.Nodes.Length; i++) Assert.AreEqual(i, Content.Node(Content.Nodes[i].Id));
        for (int i = 0; i < Content.Items.Length; i++) Assert.AreEqual(i, Content.Item(Content.Items[i].Id));
        for (int i = 0; i < Content.Flowers.Length; i++) Assert.AreEqual(i, Content.Flower(Content.Flowers[i].Id));
        for (int i = 0; i < Content.Citations.Length; i++) Assert.AreEqual(i, Content.Citation(Content.Citations[i].Id));
        Assert.AreEqual(-1, Content.Row("nonsense"));
        Assert.AreEqual(-1, Content.Node(null));
    }

    [Test]
    public void NothingIsLeftWithoutWords()
    {
        foreach (var d in Content.Items) Filled(d.Id, d.Name, d.Line);
        foreach (var d in Content.Rows) Filled(d.Id, d.Name, d.What, d.Line);
        foreach (var d in Content.Nodes) Filled(d.Id, d.Name, d.What, d.Line);
        foreach (var d in Content.Flowers) Filled(d.Id, d.Name, d.Line, d.Perk, d.Bloom);
        foreach (var d in Content.Citations) Filled(d.Id, d.Name, d.For);
        foreach (var d in Content.Errands) Filled(d.Id, d.What);
        foreach (var talk in Content.Messages) { Assert.IsNotEmpty(talk.Value, talk.Key); foreach (var bubble in talk.Value) Filled(talk.Key, bubble.Text); }
    }

    static void Filled(string id, params string[] words) { foreach (string word in words) Assert.IsFalse(string.IsNullOrWhiteSpace(word), id + " has no words"); }

    [Test]
    public void TheShellGrowsFromTheCentre()
    {
        Assert.IsEmpty(Content.Nodes[0].Parents);
        Assert.AreEqual("right", Content.Nodes[Content.Nodes.Length - 1].Id);
        for (int i = 1; i < Content.Nodes.Length; i++)
        {
            Assert.IsNotEmpty(Content.Nodes[i].Parents, Content.Nodes[i].Id);
            foreach (string parent in Content.Nodes[i].Parents) Assert.That(Content.Node(parent), Is.InRange(0, i - 1), $"{parent} before {Content.Nodes[i].Id}");
        }
    }

    [Test]
    public void ThePriceOfWalkIsOnTheButtonFromTheFirstMinute()
    {
        double price = Balance.RowCosts[Content.Row("walk")][0];
        Assert.AreEqual(1e17, price);
        Assert.Contains("WALK: " + Num.Long(price) + " LETTUCE", Content.IdleLines);
    }

    [Test]
    public void TheDisplayHasCapitalsOnly()
    {
        foreach (string line in Content.Lessons.Concat(Content.PadLessons).Concat(Content.KeyLessons).Concat(Content.IdleLines).Concat(Content.GreenLines).Concat(Content.NightLines)) Assert.AreEqual(line.ToUpperInvariant(), line);
        // Every way to play gets the same lessons.
        foreach (var lessons in new[] { Content.Lessons, Content.PadLessons, Content.KeyLessons }) Assert.AreEqual(6, lessons.Length);
    }

    [Test]
    public void HeAlwaysHasAReasonToGoBack()
    {
        Assert.AreEqual("bow_tie", Content.ErrandAfter(1).Id);
        Assert.AreEqual("minute", Content.ErrandAfter(9).Id);
        for (int run = -1; run < 100; run++)
        {
            Assert.IsNotNull(Content.ErrandAfter(run));
            Assert.That(Content.Season(run), Is.InRange(0, 3));
            if (run > 9) Assert.AreNotEqual(Content.ErrandAfter(run).Id, Content.ErrandAfter(run + 1).Id);
        }
        Assert.AreEqual("spring", Content.Seasons[Content.Season(1)]);
        Assert.AreEqual("winter", Content.Seasons[Content.Season(4)]);
        Assert.AreEqual("spring", Content.Seasons[Content.Season(5)]);
    }
}
