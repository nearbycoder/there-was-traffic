using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Traffic.Tests;

public sealed class ClaimTests
{
    static string Pile(int item, int count) => item + " " + count + " 10 0;";

    [TestCase(0)]
    [TestCase(7)]
    [TestCase(13)]
    [TestCase(19)]
    [TestCase(22)]
    [TestCase(29)]
    public void EnoughCopiesMakeAClaim(int item)
    {
        int lane = item / Content.ItemsPerLane, need = Balance.Need[lane];
        var game = Bench.Start(s => { s.Finds[item] = 5; s.Loose = Pile(item, need - 1) + Pile(item, 1) + Pile(item, 4); });
        var ready = new List<int>();
        var claimed = new List<(int, int)>();
        game.ClaimReady += ready.Add;
        game.Claimed += (i, patience) => claimed.Add((i, patience));
        Cargo most = game.Loose[0], one = game.Loose[1], more = game.Loose[2];

        Assert.AreEqual(need, game.Need(item));
        game.Collect(most);
        Assert.IsFalse(game.CanClaim(item));
        Assert.AreEqual(0, game.Claim(item));
        game.Collect(one);
        Assert.IsTrue(game.CanClaim(item));
        Assert.AreEqual(1, game.ClaimsReady);
        game.Collect(more);
        Assert.AreEqual(new[] { item }, ready.ToArray(), "announced once");

        Assert.AreEqual(Balance.ClaimPays[lane], game.Claim(item));
        Assert.AreEqual(0, game.Claim(item), "one claim per run");
        Assert.AreEqual(Balance.ClaimPays[lane], game.S.Patience);
        Assert.AreEqual(Balance.ClaimPays[lane], game.S.PatienceThisRun);
        Assert.IsTrue(game.IsClaimed(item));
        Assert.AreEqual(0, game.ClaimsReady);
        Assert.AreEqual(1, claimed.Count);

        game.NextRun();
        Assert.IsFalse(game.IsClaimed(item), "a new run, a new claim");
        Assert.AreEqual(0, game.Count(item));
    }

    [Test]
    public void TheFirstFindEverPaysOnTheSpot()
    {
        for (int item = 0; item < Content.ItemCount; item++)
        {
            var game = Bench.Start(s => s.Loose = Pile(item, 1) + Pile(item, 1));
            int found = 0;
            game.Found += i => found++;
            game.CollectAll();
            Assert.AreEqual(1, found);
            Assert.AreEqual(game.FindWorth(item), game.S.Patience);
            Assert.AreEqual(Balance.FindPays[item / Content.ItemsPerLane], game.S.Patience);
        }
    }

    [Test]
    public void LavenderSweetensEveryClaim()
    {
        var game = Bench.Start(s => { s.Give("lavender", 2); for (int i = 0; i < Content.ItemCount; i++) s.Counts[i] = 99; });
        Assert.AreEqual(Content.ItemCount, game.ClaimsReady);
        Assert.AreEqual(Balance.ClaimPays.Sum() * 5 + 2 * Content.ItemCount, game.ClaimAll());
        Assert.AreEqual(0, game.ClaimAll());
    }

    [Test]
    public void OneFullRunPaysAboutSixHundredAndForty()
    {
        int sum = Balance.ClaimPays.Sum() * Content.ItemsPerLane;
        Assert.That(sum, Is.InRange(560, 660));
    }

    [Test]
    public void NothingIsClaimedFromNowhere()
    {
        var game = Bench.Start(s => s.Counts[0] = 99);
        Assert.AreEqual(0, game.Claim(-1));
        Assert.AreEqual(0, game.Claim(Content.ItemCount));
        game.GoBack();
        Assert.AreEqual(0, game.Claim(0));
    }
}
