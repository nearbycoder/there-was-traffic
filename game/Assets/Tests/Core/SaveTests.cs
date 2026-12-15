using System;
using System.Globalization;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Traffic.Tests;

public sealed class SaveTests
{
    /// <summary>A game in full swing: some runs behind it, vehicles and cargo on the street, flowers on offer.</summary>
    static Game InFullSwing(double minutes = 25, ulong seed = 3)
    {
        var game = new Game(new Save(), seed);
        new Robot(game).Play(minutes * 60);
        if (game.InShell) game.SetOff();
        game.FinishWalk();
        game.Gift(40);
        game.OpenAll(10);
        return game;
    }

    [TestCase(1)]
    [TestCase(8)]
    [TestCase(25)]
    [TestCase(50)]
    public void WhatIsWrittenIsReadAgain(double minutes)
    {
        var game = InFullSwing(minutes);
        string text = game.S.ToText();
        Assert.AreEqual(text, Save.FromText(text).ToText());

        var again = new Game(Save.FromText(text), 12345);
        Assert.AreEqual(text, again.S.ToText(), "a game that has just been loaded saves the same");
        Assert.AreEqual(game.Waiting, again.Waiting);
        Assert.AreEqual(game.Loose.Count, again.Loose.Count);
        Assert.AreEqual(game.Loose.Sum(c => c.Worth), again.Loose.Sum(c => c.Worth));
        Assert.AreEqual(game.S.Lettuce, again.S.Lettuce);
        Assert.AreEqual(game.Now.MeanWorth, again.Now.MeanWorth);
        for (int i = 0; i < game.Rows.Count; i++) Assert.AreEqual(game.Rows[i].Level, again.Rows[i].Level);
        for (int i = 0; i < Content.ItemCount; i++) Assert.AreEqual(game.Count(i), again.Count(i));
    }

    [Test]
    public void EveryFieldSurvives()
    {
        var s = new Save();
        int n = 1;
        foreach (var field in typeof(Save).GetFields())
        {
            if (field.IsLiteral || field.Name == "Version") continue;
            switch (field.GetValue(s))
            {
                case ulong _: field.SetValue(s, 1234567890123456789UL); break;
                case double _: field.SetValue(s, field.Name == "PistachioLeft" ? 7.25 : n + 1 / 3.0); break;
                case int _: field.SetValue(s, field.Name == "LastFlavour" ? 1 : n); break;
                case bool _: field.SetValue(s, true); break;
                case int[] list: for (int i = 0; i < list.Length; i++) list[i] = 1; break;
                case double[] list: for (int i = 0; i < list.Length; i++) list[i] = i + .5; break;
                case string _: field.SetValue(s, "daisy " + n); break;
            }
            n++;
        }
        s.Told.Add("start"); s.Told.Add("back1");
        s.Extra["volume"] = "0.7"; s.Extra["note"] = "two\nlines = \\ fun";

        var t = Save.FromText(s.ToText());
        foreach (var field in typeof(Save).GetFields())
        {
            if (field.IsLiteral) continue;
            Assert.AreEqual(field.GetValue(s), field.GetValue(t), field.Name);
        }
    }

    [Test]
    public void LoadingInTheShellStaysInTheShell()
    {
        var game = Bench.Start(s => { s.Own("glove"); s.Own("cart"); s.Lettuce = 5000; });
        game.Earn(33);
        game.GoBack();
        var again = game.Reload();
        Assert.IsTrue(again.InShell);
        Assert.AreEqual(33, again.S.Patience);
        Assert.AreEqual(500, again.Kept);
        again.SetOff();
        Assert.AreEqual(500, again.S.Lettuce);
        Assert.AreEqual(2, again.S.Run);
    }

    [Test]
    public void FlowersThatWerePaidForAreStillOnTheCart()
    {
        var game = Bench.Start(s => s.Own("cart"));
        game.VisitCart();
        var again = game.Reload();
        Assert.AreEqual(game.Cart.Offers.ToArray(), again.Cart.Offers.ToArray());
        Assert.IsTrue(again.PickFlower(2).New);
    }

    [Test]
    public void VehiclesInTheSinkholeAreNotLost()
    {
        var game = Bench.Start(s => { s.Own("sink"); s.SinkIn = .5; });
        game.Gift(20);
        game.Wait(3);
        Assert.Less(game.Waiting, 20);
        Assert.AreEqual(20, game.Reload().Waiting);
    }

    /// <summary>The road is drawn by the world. What it does not put back must not lie about unseen for ever.</summary>
    [Test]
    public void CargoLeftOnTheRoadIsPickedUpAfterLoading()
    {
        var game = Bench.Start(s => s.OpenLanes(Lane.Road));
        game.Gift(30);
        game.OpenAll();
        double worth = game.Loose.Sum(c => c.Worth);
        int kinds = game.Loose.Select(c => c.Item).Distinct().Count(), found = 0;
        Assert.Greater(worth, 0);

        var again = game.Reload();
        again.Found += item => found++;
        Assert.AreEqual(game.Loose.Count, again.Loose.Count);
        again.Tick(Bench.Frame);
        Assert.AreEqual(0, again.Loose.Count);
        Assert.AreEqual(worth, again.S.Lettuce, 1e-6);
        Assert.AreEqual(kinds, found);

        var drawn = game.Reload();
        foreach (var c in drawn.Loose) c.View = "a picture";
        drawn.Tick(Bench.Frame);
        Assert.AreEqual(game.Loose.Count, drawn.Loose.Count, "what can be seen stays");
        Assert.AreEqual(0, drawn.S.Lettuce);
    }

    [Test]
    public void ABonusGoesOnAfterLoading()
    {
        var game = Bench.Start(s => { s.PistachioLeft = 6; s.PaintLeft = 3; }).Reload();
        Assert.AreEqual(2, game.Now.PressFactor);
        Assert.AreEqual(2, game.Press(PressBy.Hand).Amount);
        game.Wait(6.1);
        Assert.AreEqual(1, game.Now.PressFactor);
        Assert.AreEqual(1, game.Press(PressBy.Hand).Amount);
        game.Gift(5);
        Assert.AreEqual(3, game.Queues().Sum(q => q.Count(v => v.Painted)));
    }

    [Test]
    public void OldAndStrangeSavesAreWelcome()
    {
        Assert.AreEqual(1, Save.FromText(null).Run);
        Assert.AreEqual(1, Save.FromText("").Run);
        Assert.AreEqual(1, Save.FromText("\0\n===\nrun\n=5\nrows=wait1\nrows=:::,,x:y").Run);

        var s = Save.FromText("lettuce=12.5\r\nrows=wait1:3,nonsense:4,val_bike:99,lane_road:-2\nfuture=something=new\nnodes=whorl1:1");
        Assert.AreEqual(12.5, s.Lettuce);
        Assert.AreEqual(3, s.Rows[Content.Row("wait1")]);
        Assert.AreEqual(7, s.Rows[Content.Row("val_bike")], "never more than there is");
        Assert.AreEqual(0, s.Rows[Content.Row("lane_road")]);
        Assert.AreEqual("something=new", s.Extra["future"]);
        StringAssert.Contains("future=something=new\n", s.ToText(), "what it does not know it keeps");
        Assert.AreEqual(Balance.FirstTruck, s.TruckIn, "what is missing has its usual value");
    }

    [Test]
    public void ImpossibleNumbersBecomePossible()
    {
        var s = Save.FromText("lettuce=NaN\nbest=Infinity\npocket=-5\npatience=-3\nrun=0\npistachioLeft=1e9\ntruckIn=1e99\npaintLeft=-7\nlastFlavour=88\nearnedEver=1e400\nfinds=baguette:NaN\ncounts=baguette:-4");
        Assert.AreEqual(0, s.Lettuce);
        Assert.AreEqual(0, s.Pocket);
        Assert.AreEqual(0, s.Patience);
        Assert.AreEqual(1, s.Run);
        Assert.LessOrEqual(s.PistachioLeft, Balance.PistachioTime);
        Assert.LessOrEqual(s.TruckIn, 3600);
        Assert.AreEqual(0, s.PaintLeft);
        Assert.AreEqual(2, s.LastFlavour);
        Assert.AreEqual(0, s.Finds[0]);
        Assert.AreEqual(0, s.Counts[0]);
        Assert.IsFalse(double.IsInfinity(s.Best) || double.IsInfinity(s.EarnedEver));
        Sane.Check(new Game(s, 1));
    }

    [Test]
    public void SavesReadTheSameInEveryCountry()
    {
        var game = InFullSwing(6);
        string text = game.S.ToText();
        var before = CultureInfo.CurrentCulture;
        var odd = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        odd.NumberFormat.NumberDecimalSeparator = ",";
        odd.NumberFormat.NumberGroupSeparator = ".";
        odd.NumberFormat.NegativeSign = "~";
        try
        {
            CultureInfo.CurrentCulture = odd;
            Assert.AreEqual(text, game.S.ToText());
            Assert.AreEqual(text, new Game(Save.FromText(text), 1).S.ToText());
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    /// <summary>Whatever happens to the text, the game starts and runs.</summary>
    [Test]
    public void DamagedSavesNeverThrow()
    {
        string text = InFullSwing(30).S.ToText();
        var dice = new Rng(99);
        const string junk = "=:;, \n\\-.eN0987x\0é";
        for (int i = 0; i < 300; i++)
        {
            var t = new StringBuilder(text);
            for (int hits = 1 + dice.Below(40); hits > 0; hits--)
            {
                int at = dice.Below(t.Length);
                switch (dice.Below(3))
                {
                    case 0: t[at] = junk[dice.Below(junk.Length)]; break;
                    case 1: t.Remove(at, Math.Min(dice.Below(30), t.Length - at)); break;
                    case 2: t.Insert(at, junk[dice.Below(junk.Length)].ToString()); break;
                }
            }
            var game = new Game(Save.FromText(t.ToString()), 5);
            new Robot(game).Play(3);
            game.Wait(.2);
            Sane.Check(game);
        }
    }

    [Test]
    public void ASaveIsSmall()
    {
        Assert.Less(InFullSwing(60).S.ToText().Length, 20000);
    }
}
