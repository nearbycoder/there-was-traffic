using System;

namespace Traffic.Sim;

/// <summary>What a person would spend lettuce, patience and flowers on.</summary>
public sealed class Taste
{
    readonly Game game;
    readonly Rng dice;
    readonly double sloppiness;
    double steps = 1, presses = 3;              // a second, smoothed

    public Taste(Game game, Rng dice, double sloppiness) { this.game = game; this.dice = dice; this.sloppiness = sloppiness; }

    public void SawPress(PressInfo p) { steps += p.Amount / 60.0; presses += 1 / 60.0; }

    public void Tick(double dt) { steps -= steps * dt / 60; presses -= presses * dt / 60; }

    double IncomeWith(Stats s) => steps * s.VehiclesPerGreen / s.SignalSize * s.MeanWorth + presses * s.TollPerPress;

    /// <summary>A judgement that is right on average.</summary>
    double Blur() => Math.Exp(sloppiness * (dice.Unit() + dice.Unit() + dice.Unit() - 1.5) * 2);

    /// <summary>The upgrade to buy now, or null: nothing affordable, or something better is within reach and worth saving for.</summary>
    public Row ChooseRow()
    {
        var save = game.S;
        double now = IncomeWith(game.Now), income = Math.Max(now, game.Income);
        bool last = game.Row("walk").Visible;
        if (last && game.Row("walk").CanBuy) return game.Row("walk");

        Row best = null;
        double bestScore = double.MaxValue;
        foreach (var row in game.Rows)
        {
            if (!row.Visible || row.Def.Id == "walk") continue;
            save.Rows[row.Index]++;
            double gain = IncomeWith(Stats.From(save)) - now;
            save.Rows[row.Index]--;

            bool lane = row.Def.Id.StartsWith("lane_");
            bool opens = lane && row.Level == 0;
            if (lane) gain = Math.Max(gain, now * (opens ? 1.5 : .15));                 // a new lane is what everybody saves up for
            gain = Math.Max(gain, now * .01) * Blur();

            double wait = Math.Max(0, row.Cost - save.Lettuce) / income;
            if (wait > (opens ? 110 : 70)) continue;
            if (last && row.Cost / gain > (Balance.RowCosts[Content.Row("walk")][0] - save.Lettuce) / income) continue;
            double score = wait + row.Cost / gain;
            if (row.Cost < save.Lettuce * .03) score = 0;                               // small change, no thinking
            if (score < bestScore) { bestScore = score; best = row; }
        }
        if (best == null || best.CanBuy) return best;

        // Saving up for the best one. Something cheap may still go into the basket.
        Row cheap = null;
        foreach (var row in game.Rows)
            if (row.CanBuy && row.Def.Id != "walk" && row.Cost < save.Lettuce * .25 && (cheap == null || row.Cost < cheap.Cost)) cheap = row;
        return cheap;
    }

    /// <summary>Buys one node, mostly by price, a little by appeal. False if none can be had.</summary>
    public bool GrowSome()
    {
        Node best = null;
        double bestScore = double.MaxValue;
        foreach (var node in game.Nodes)
        {
            if (!node.CanGrow) continue;
            double score = node.Cost / Appeal(node.Def.Id) * Math.Exp((dice.Unit() - .5) * 1.2);
            if (score < bestScore) { bestScore = score; best = node; }
        }
        return best != null && game.Grow(best.Def.Id);
    }

    /// <summary>What people pay more for than they need to: plain big numbers, and things that do something by themselves.</summary>
    static double Appeal(string id)
    {
        switch (id)
        {
            case "whorl1": case "whorl2": return 4;
            case "glove": return 3;
            case "look": case "sweep": case "cart": case "pigeon1": case "wave": case "mole": return 1.6;
            default: return 1;
        }
    }

    /// <summary>Counters look for an odd number of petals, best on a flower he does not have. The others just like a new flower.</summary>
    public int ChooseFlower(bool counts)
    {
        var offers = game.Cart.Offers;
        int best = 0;
        double bestScore = -1;
        for (int i = 0; i < offers.Count; i++)
        {
            int have = game.Flower(offers[i].Flower);
            double score = have == 2 ? 0 : have == 0 ? 2 : counts ? .2 : 1;
            if (counts && offers[i].Bloom && have < 2) score += 1.5;
            score += dice.Unit() * .1;
            if (score > bestScore) { bestScore = score; best = i; }
        }
        return best;
    }
}
