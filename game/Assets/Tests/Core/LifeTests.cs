using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Traffic.Tests;

/// <summary>The ice cream truck and Mabel's flower cart.</summary>
public sealed class LifeTests
{
    static readonly string[] AllFlowers = Content.Flowers.Select(f => f.Id).ToArray();

    static Game WithTruck(Flavour flavour)
    {
        for (ulong seed = 1; ; seed++)
        {
            var game = Bench.Start(s => s.TruckIn = .1, seed);
            game.Wait(.2);
            if (game.Truck.Flavour == flavour) return game;
        }
    }

    [Test]
    public void TheIceCreamTruckComesNowAndThen()
    {
        var game = Bench.Start();
        var came = new List<(double at, Flavour flavour)>();
        var left = new List<double>();
        game.TruckCame += t => { Assert.AreSame(t, game.Truck); came.Add((game.Clock, t.Flavour)); };
        game.TruckLeft += () => { Assert.IsNull(game.Truck); left.Add(game.Clock); };
        game.Wait(3600);

        Assert.AreEqual(Balance.FirstTruck, came[0].at, .1);
        Assert.That(came.Count, Is.InRange(30, 45));
        Assert.AreEqual(Balance.TruckStays, left[0] - came[0].at, .1);
        for (int i = 1; i < came.Count; i++) Assert.AreNotEqual(came[i - 1].flavour, came[i].flavour, "never the same twice running");
        Assert.AreEqual(3, came.Select(c => c.flavour).Distinct().Count());
    }

    [Test]
    public void ACaughtTruckIsGone()
    {
        var game = WithTruck(Flavour.Strawberry);
        int caught = 0, left = 0;
        game.TruckCaught += (t, gain) => caught++;
        game.TruckLeft += () => left++;
        game.CatchTruck();
        game.CatchTruck();
        game.Wait(20);
        Assert.AreEqual(1, caught);
        Assert.AreEqual(0, left);
        Assert.AreEqual(1, game.S.Trucks);
        Assert.IsNull(game.Truck);
    }

    [Test]
    public void StrawberryPaintsTheNextTwelve()
    {
        var game = WithTruck(Flavour.Strawberry);
        game.CatchTruck();
        var painted = new List<bool>();
        game.Arrived += (v, cause) => painted.Add(v.Painted);
        game.Gift(20);
        Assert.AreEqual(12, painted.TakeWhile(p => p).Count());
        Assert.AreEqual(12, painted.Count(p => p));
    }

    [Test]
    public void VanillaIsNeverNothing()
    {
        var game = WithTruck(Flavour.Vanilla);
        double gain = 0;
        game.TruckCaught += (t, g) => gain = g;
        game.CatchTruck();
        Assert.AreEqual(Balance.VanillaLeast * game.Now.MeanWorth, gain, 1);
        Assert.AreEqual(gain, game.S.Lettuce);
    }

    [Test]
    public void VanillaIsWorthTwentySecondsOfIncome()
    {
        var game = Bench.Start(s => s.TruckIn = 200);
        double gain = -1;
        game.TruckCaught += (t, g) => { if (t.Flavour == Flavour.Vanilla) gain = g; };
        for (int minute = 0; gain < 0 && minute < 60; minute++)
        {
            // 100 lettuce a second
            for (int i = 0; i < 60; i++)
            {
                game.Wait(1);
                var c = Cargo(game, 100);
                game.Collect(c);
                if (game.Truck == null) continue;
                double income = game.Income;
                game.CatchTruck();
                if (gain >= 0) { Assert.AreEqual(100, income, 15); Assert.AreEqual(income * Balance.VanillaSeconds, gain, 1); Assert.AreEqual(income, game.Income, "a present is not income"); break; }
            }
        }
        Assert.Greater(gain, 0);
    }

    static Cargo Cargo(Game game, double worth)
    {
        game.Gift(1);
        game.OpenAll();
        var c = game.Loose[0];
        c.Worth = worth;
        return c;
    }

    [Test]
    public void SunflowersCallTheTruck()
    {
        int Trucks(int level)
        {
            var game = Bench.Start(s => s.Give("sunflower", level));
            int n = 0;
            game.TruckCame += t => n++;
            game.Wait(7200);
            return n;
        }
        double plain = Trucks(0);
        Assert.AreEqual(1.2, Trucks(1) / plain, .08);
        Assert.AreEqual(1.4, Trucks(2) / plain, .08);
    }

    // ---- Mabel ----

    [Test]
    public void MabelWaitsForHerNode()
    {
        var game = Bench.Start(s => { s.Patience = 1000; s.Own("whorl1"); s.Own("look"); s.Own("reach"); });
        Assert.IsNull(game.Cart);
        Assert.IsFalse(game.VisitCart());
        Assert.AreEqual(-1, game.PickFlower(0).Flower);
        Assert.IsTrue(game.Grow("cart"));
        Assert.IsTrue(game.Cart.FreeVisit);
        Assert.AreEqual(0, game.Cart.Price);
    }

    [Test]
    public void AVisitGoesPayChoosePluck()
    {
        var game = Bench.Start(s => { s.Own("cart"); s.Lettuce = 1e6; });
        Assert.IsTrue(game.VisitCart());
        Assert.AreEqual(1e6, game.S.Lettuce, "the first visit is free");
        Assert.AreEqual(3, game.Cart.Offers.Count);
        Assert.AreEqual(3, game.Cart.Offers.Select(o => o.Flower).Distinct().Count());
        Assert.IsFalse(game.VisitCart(), "choose first");
        Assert.IsFalse(game.Cart.CanVisit);
        Assert.AreEqual(-1, game.PickFlower(3).Flower);

        var chosen = game.Cart.Offers[1];
        FlowerResult heard = default;
        game.FlowerPicked += r => heard = r;
        var result = game.PickFlower(1);
        Assert.AreEqual(chosen.Flower, result.Flower);
        Assert.AreEqual(chosen.Petals % 2 == 1, result.Bloom);
        Assert.IsTrue(result.New);
        Assert.AreEqual(result.Flower, heard.Flower);
        Assert.AreEqual(result.Bloom ? 2 : 1, game.Flower(result.Flower));
        Assert.IsEmpty(game.Cart.Offers);

        double price = game.Cart.Price;
        Assert.AreEqual(Balance.FlowerFirst, price);
        Assert.IsTrue(game.VisitCart());
        Assert.AreEqual(1e6 - price, game.S.Lettuce);
        game.PickFlower(0);
        Assert.Greater(game.Cart.Price, price);
    }

    [Test]
    public void FlowersGetDearerUpToAPointAndRegularsPayLess()
    {
        double last = 0;
        for (int visits = 1; visits < 200; visits++)
        {
            double price = Balance.FlowerPrice(visits);
            Assert.That(price, Is.GreaterThanOrEqualTo(last).And.LessThanOrEqualTo(Balance.FlowerMost));
            last = price;
        }
        Assert.AreEqual(Balance.FlowerMost, last);

        foreach (int level in new[] { 0, 1, 2 })
        {
            var game = Bench.Start(s => { s.Own("cart"); s.Own("cart2", level); s.Visits = 3; });
            Assert.AreEqual(Balance.FlowerPrice(3) * Balance.FlowerDiscount[level], game.Cart.Price);
        }
    }

    [Test]
    public void AMissingFlowerTurnsUpWithinThreeVisits()
    {
        for (ulong seed = 1; seed <= 300; seed++)
        {
            var game = Bench.Start(s =>
            {
                s.Own("cart");
                for (int i = 0; i < s.Flowers.Length; i++) s.Flowers[i] = 1;
                s.Flowers[(int)(seed % 14)] = 0;
            }, seed);
            int dry = 0;
            while (game.Flower((int)(seed % 14)) == 0)
            {
                game.S.Lettuce = 1e30;
                Assert.IsTrue(game.VisitCart());
                int at = Enumerable.Range(0, 3).FirstOrDefault(i => game.Flower(game.Cart.Offers[i].Flower) == 0, -1);
                game.PickFlower(Math.Max(0, at));
                if (at < 0) dry++;
                Assert.Less(dry, 3);
            }
        }
    }

    /// <summary>Somebody who counts petals has the whole bouquet after about 17 visits, and all of it in full bloom after about 25.</summary>
    [Test]
    public void TheBouquetIsCompleteAfterAboutTwentyFiveVisits()
    {
        var owned = new List<int>();
        var done = new List<int>();
        for (ulong seed = 1; seed <= 200; seed++)
        {
            var game = Bench.Start(s => s.Own("cart"), seed);
            int all = -1;
            while (!game.Cart.SoldOut)
            {
                game.S.Lettuce = 1e30;
                Assert.IsTrue(game.VisitCart());
                int best = 0, most = -1;
                for (int i = 0; i < 3; i++)
                {
                    int have = game.Flower(game.Cart.Offers[i].Flower), gain = game.Cart.Offers[i].Bloom && have < 2 ? 3 - have : have == 0 ? 1 : 0;
                    if (gain > most) { most = gain; best = i; }
                }
                game.PickFlower(best);
                if (all < 0 && game.S.Flowers.All(f => f > 0)) all = game.S.Visits;
                Assert.Less(game.S.Visits, 80);
            }
            owned.Add(all);
            done.Add(game.S.Visits);
            game.S.Lettuce = 1e30;
            Assert.IsFalse(game.Cart.CanVisit, "nothing left to sell");
            Assert.IsFalse(game.VisitCart());
        }
        owned.Sort();
        done.Sort();
        string numbers = $"owned {owned[100]} (worst {owned[199]}), in full bloom {done[100]} (worst {done[199]})";
        Assert.That(owned[100], Is.InRange(14, 21), numbers);
        Assert.That(done[100], Is.InRange(18, 28), numbers);
        Assert.LessOrEqual(done[199], 45, numbers);
    }

    /// <summary>The number each flower promises, read from its own label.</summary>
    [TestCaseSource(nameof(AllFlowers))]
    public void EveryFlowerKeepsItsPromise(string id)
    {
        var def = Content.Flowers[Content.Flower(id)];
        double none = Perk(id, 0);
        Assert.AreEqual(Promise(def.Perk), Perk(id, 1) - none, 1e-9, def.Perk);
        Assert.AreEqual(Promise(def.Bloom), Perk(id, 2) - none, 1e-9, def.Bloom);
        Assert.AreEqual(2, Promise(def.Bloom) / Promise(def.Perk), 1e-9, "full bloom doubles it");
    }

    static double Promise(string label)
    {
        string number = new string(label.Substring(label.IndexOfAny("+×0123456789".ToCharArray())).SkipWhile(c => !char.IsDigit(c)).TakeWhile(char.IsDigit).ToArray());
        if (label.StartsWith("Every 100th")) return double.Parse(label.Substring(label.IndexOf('×') + 1));
        return label.Contains("%") ? double.Parse(number) / 100 : double.Parse(number);
    }

    /// <summary>In the unit of the label: a share, or a plain number.</summary>
    static double Perk(string id, int level)
    {
        var now = Stats.From(Save(id, level));
        var without = Stats.From(Save(id, 0));
        switch (id)
        {
            case "daisy": case "broccoli": return now.Cargo;
            case "tulip": return now.Worth(Lane.Road) / without.Worth(Lane.Road);
            case "cauliflower": return now.Worth(Lane.Rail) / without.Worth(Lane.Rail);
            case "water_lily": return now.Worth(Lane.Water) / without.Worth(Lane.Water);
            case "sunflower": return without.TruckEvery / now.TruckEvery;
            case "rose": return now.StompChance;
            case "forget_me_not": return now.Keep;
            case "dandelion": return now.TailChance;
            case "cactus": return now.CactusPower;
            case "flytrap": return now.PeckAlone / without.PeckAlone;
            case "plastic": return 1 - without.WaveFade / now.WaveFade;
            case "lavender": return now.ClaimExtra;
            case "bluebell": return now.BenderChance;
            default: throw new ArgumentException("nobody has thought about " + id);
        }
    }

    static Save Save(string flower, int level)
    {
        var s = new Save();
        foreach (string node in new[] { "foot", "glove", "tail", "bender", "pigeon1", "wave" }) s.Own(node);
        s.OpenLanes(Lane.Stars);
        s.Build("val_road", 7);
        s.Build("val_bike", 7);
        s.Give(flower, level);
        return s;
    }
}
