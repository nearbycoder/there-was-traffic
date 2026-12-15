using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Traffic.Tests;

public sealed class StoryTests
{
    /// <summary>The whole story, with the moment that sets off each message. "end" belongs to the closing scene, which the world plays.</summary>
    [Test]
    public void EveryMessageIsToldOnceAtItsMoment()
    {
        var game = Bench.Start();
        var told = new List<string>();
        game.Story += told.Add;
        void Now(params string[] keys) { Assert.AreEqual(keys, told.ToArray()); told.Clear(); }

        game.Tick(Bench.Frame);
        Now("start");
        game.Gift(2);
        game.OpenAll();
        game.Collect(game.Loose[0]);
        Now("lettuce");
        game.CollectAll();
        Now();

        for (int i = 0; i < 6; i++) game.S.Counts[i] = 1;
        foreach (string lane in new[] { "road", "rail", "water", "runway", "stars" })
        {
            game.Unveil("lane_" + lane);
            game.Buy("lane_" + lane);
            Now(lane);
        }

        game.S.Counts[0] = 99;
        game.Claim(0);
        Now("claim");

        for (int back = 1; back <= 12; back++)
        {
            if (!game.CanGoBack) game.Earn(1);
            game.GoBack();
            if (back <= 9) Now("back" + back); else Now();
            game.SetOff();
            game.Tick(Bench.Frame);
            Now();
        }

        foreach (var node in Content.Nodes) if (node.Id != "right") game.S.Nodes[Content.Node(node.Id)] = Balance.NodeCosts[Content.Node(node.Id)].Length;
        game.S.Patience = 100000;
        game.Grow("right");
        Now("walk");
        game.S.Lettuce = 1e30;
        Assert.IsTrue(game.Buy("walk"));
        Now();
        game.FinishWalk();
        Now("after");

        var left = Content.Messages.Keys.Where(k => !game.S.Told.Contains(k)).ToArray();
        Assert.AreEqual(new[] { "end" }, left);
        Assert.IsTrue(game.S.Told.All(Content.Messages.ContainsKey));
    }

    [Test]
    public void TheFirstGoodbyeComesWhenHePatsHisShell()
    {
        var game = Bench.Start();
        var told = new List<string>();
        game.Story += told.Add;
        bool patted = false;
        game.PattedShell += () => { patted = true; Assert.Contains("back1", told); };
        game.Earn(20);
        for (int i = 0; i < 1000 && !patted; i++) game.Tick(1);
        Assert.IsTrue(patted);
        told.Clear();
        game.GoBack();
        Assert.IsEmpty(told);
    }

    [Test]
    public void NothingIsToldAgainAfterLoading()
    {
        var game = Bench.Start();
        game.Gift(1);
        game.OpenAll();
        game.CollectAll();
        game.Tick(1);
        var later = game.Reload();
        later.Story += key => Assert.Fail("told again: " + key);
        later.Gift(1);
        later.OpenAll();
        later.CollectAll();
        later.Tick(1);
    }

    [Test]
    public void ShortEnoughForABubble()
    {
        foreach (var talk in Content.Messages)
        {
            Assert.LessOrEqual(talk.Value.Length, 4, talk.Key);
            foreach (var bubble in talk.Value) Assert.LessOrEqual(bubble.Text.Length, 80, talk.Key);
        }
    }
}
