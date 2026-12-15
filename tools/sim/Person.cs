using System;

namespace Traffic.Sim;

/// <summary>Plays one game the way a person would: takes turns, gets distracted, notices things late, buys sensibly but not perfectly.</summary>
public sealed class Person
{
    enum Doing { Press, Open, Sweep, Shop }

    readonly Style style;
    readonly Game game;
    readonly Street street;
    readonly Rng dice;
    readonly Log log;
    readonly Taste taste;

    Doing doing = Doing.Press;
    double handFree, nextPress, burstEnds, phaseEnds, harvestEnds, waited;  // the hand on the street, and the one on the button
    double readingUntil;
    double nextShop = double.MaxValue, shopEnds;
    int lastRow = -1;
    double truckAt = -1, claimAt = -1, goBackAt = -1, shellEnds = -1, lookingAtShell = -1, askedAt = -1;
    bool richVisit;
    double flowerMood;
    int enough = 12;
    readonly bool[] knowsRow = new bool[Content.Rows.Length];
    readonly double[] laneRate = new double[Content.LaneCount];             // items a second, smoothed
    double lastProgress;

    double Now => game.Clock;

    public Person(Style style, Game game, Street street, Log log, ulong seed)
    {
        this.style = style;
        this.game = game;
        this.street = street;
        this.log = log;
        dice = new Rng(seed);
        taste = new Taste(game, dice, style.Sloppiness);

        handFree = nextPress = dice.Between(1.5, 3.5);                      // looks around first
        burstEnds = handFree + dice.Between(style.BurstLow, style.BurstHigh);
        phaseEnds = 0;

        game.Pressed += p => taste.SawPress(p);
        game.Collected += (c, worth) => laneRate[c.Item / Content.ItemsPerLane] += c.Count / 40.0;
        game.Found += item => Read(style.ReadItem);
        game.LaneOpened += lane => { lastProgress = Now; if (log.FirstTime("lane " + lane)) Read(style.ReadLane); };
        game.ClaimReady += item =>
        {
            if (claimAt >= 0) return;
            bool sprint = game.Stage > 5;                                    // by then claims are what a run is about, and he watches for them
            claimAt = Now + (dice.Chance(sprint ? style.ClaimForgets / 4 : style.ClaimForgets) ? dice.Between(25, 60) : -Math.Log(1 - dice.Unit()) * style.ClaimDelay / (sprint ? 2 : 1) + 1);
        };
        game.TruckCame += truck => truckAt = dice.Chance(style.SeesTruck) ? Now + dice.Between(1, 5) : -1;
        game.Bought += row => lastProgress = Now;
        game.Claimed += (item, patience) => lastProgress = Now;
        game.PattedShell += () => askedAt = Now;
        game.SetOffAgain += () => { lastProgress = Now; goBackAt = claimAt = truckAt = askedAt = -1; };
    }

    void Read(double seconds) => readingUntil = Math.Max(readingUntil, Now) + seconds * dice.Between(.6, 1.4);

    public void Tick(double dt)
    {
        for (int i = 0; i < laneRate.Length; i++) laneRate[i] -= laneRate[i] * dt / 40;
        taste.Tick(dt);

        if (game.CanWalk) return;
        if (game.InShell) { SitInShell(); return; }
        log.Spend(Now < readingUntil ? "read" : doing.ToString().ToLowerInvariant(), dt);
        if (Now < readingUntil) return;

        // The first money: the display says NOW SPEND IT.
        if (nextShop == double.MaxValue && game.Lesson == 5) nextShop = Now + dice.Between(1, 2.5);
        if (goBackAt < 0 && Finished()) goBackAt = Now + dice.Between(3, game.Stage > 5 ? 10 : 20);     // by then going back is routine

        if (style.OwnHand && Now >= lookingAtShell) PressAlong();
        if (Now >= handFree) Act(dt);
    }

    // ---- the button ----

    void PressAlong()
    {
        double rate = style.PressRate * (doing == Doing.Shop ? style.ShopPressing : 1);
        if (rate <= 0) { nextPress = Now; return; }
        while (Now >= nextPress)
        {
            game.Press(PressBy.Hand);
            nextPress = Math.Max(nextPress, Now - .05) + Gap(rate);
        }
    }

    double Gap(double rate)
    {
        double gap = dice.Between(.8, 1.2) / rate;
        if (style.Rest <= 0 || Now < burstEnds) return gap;
        burstEnds = Now + dice.Between(style.BurstLow, style.BurstHigh);
        return gap + style.Rest * dice.Between(.5, 1.5);
    }

    // ---- the hand on the street ----

    void Busy(double seconds) => handFree = Math.Max(handFree, Now - .02) + seconds;

    void Go(Doing next)
    {
        doing = next;
        waited = 0;
        if (next == Doing.Open) enough = 8 + (int)(dice.Unit() * 14);        // so much may lie about before he starts to tidy up
        // One finger: with a long queue in front of him nobody goes on pressing for long, just enough to keep the Green Wave up.
        if (next == Doing.Press) phaseEnds = Now + (Jam ? dice.Between(3, 6) : dice.Between(8, 16));
        Busy(style.Switch);
    }

    bool Beginner => game.S.Run == 1 && game.S.Opened < 12;
    bool Jam => game.Waiting > 40;

    void Act(double dt)
    {
        if (doing == Doing.Shop) { Shop(); return; }
        if (truckAt >= 0 && Now >= truckAt)
        {
            truckAt = -1;
            if (game.Truck != null) { game.CatchTruck(); Busy(style.Switch + .4); return; }
        }
        if (claimAt >= 0 && Now >= claimAt)
        {
            claimAt = -1;
            if (game.ClaimsReady > 0) { ClaimEverything(); return; }
        }
        if (goBackAt >= 0 && Now >= goBackAt)
        {
            goBackAt = -1;
            if (Finished()) { game.GoBack(); return; }
        }
        if (game.Row("walk").CanBuy) nextShop = Math.Min(nextShop, Now + dice.Between(.5, 2));
        if (Now >= nextShop) { EnterShop(); return; }

        double reach = game.Now.Reach - 1;
        switch (doing)
        {
            case Doing.Press:
                int ready = street.InReach();
                if (style.OwnHand ? ready > 0 || street.NextCargo() != null : Now >= phaseEnds ? ready > 0 || street.Landed(4) > 3 : ready > 0 && Beginner)
                {
                    harvestEnds = Now + (Jam ? dice.Between(20, 35) : dice.Between(12, 22));
                    Go(ready > 0 ? Doing.Open : Doing.Sweep);
                    return;
                }
                if (style.OwnHand) { Busy(.1); return; }
                game.Press(PressBy.Hand);
                Busy(Gap(style.PressRate));
                return;

            case Doing.Open:
                bool hover = game.Now.HoverOpens;
                var v = hover ? street.NextVehicle() : street.BestVehicle();
                if (v != null && street.Landed(enough) < enough)
                {
                    waited = 0;
                    game.Open(v, hover ? OpenBy.Hover : OpenBy.Tap);
                    Busy((hover ? 1 / (style.HoverRate * (1 + .25 * reach)) : 1 / style.TapRate) * dice.Between(.8, 1.2));
                    return;
                }
                if (v == null && game.Waiting > 0 && waited < .5) { waited += .1; Busy(.1); return; }
                Go(Doing.Sweep);
                return;

            case Doing.Sweep:
                // Helpers keep throwing things on the road, so it is never quite empty. Nobody waits for that.
                var c = street.NextCargo();
                bool more = street.InReach() >= (style.OwnHand ? 1 : 4);
                if (c != null && (street.Landed(4) > 3 || !more || Now >= harvestEnds))
                {
                    waited = 0;
                    game.Collect(c);
                    Busy(1 / (style.SweepRate * (1 + .45 * reach)) * dice.Between(.8, 1.2));
                    return;
                }
                if (c == null && game.Loose.Count > 0 && !more && waited < .7) { waited += .1; Busy(.1); return; }
                Go(Now < harvestEnds && more ? Doing.Open : Doing.Press);
                return;
        }
    }

    void ClaimEverything()
    {
        bool first = log.FirstTime("claim");
        game.ClaimAll();
        Busy(first ? 5 : dice.Between(1.2, 2.5));
        if (game.S.Patience > 0 && dice.Chance(style.SpendsEarly) && taste.GrowSome())
            LookAtShell(log.FirstTime("shell") ? dice.Between(10, 16) : dice.Between(5, 9));
    }

    /// <summary>The Shell can be opened in the middle of a run. It covers the street, so nobody presses or collects.</summary>
    void LookAtShell(double seconds)
    {
        Busy(seconds);
        lookingAtShell = nextPress = burstEnds = handFree;
    }

    // ---- the shop ----

    void EnterShop()
    {
        doing = Doing.Shop;
        lastRow = -1;
        richVisit = false;
        flowerMood = 1;
        shopEnds = Now + dice.Between(style.ShopStayLow, style.ShopStayHigh);
        double look = style.Switch + .7;
        foreach (var row in game.Rows)
        {
            if (!row.Visible || knowsRow[row.Index]) continue;
            knowsRow[row.Index] = true;
            look += style.ReadRow;
            shopEnds += style.ReadRow;
        }
        log.ShopVisit();
        Busy(look);
    }

    void Shop()
    {
        var row = Now < shopEnds || richVisit ? taste.ChooseRow() : null;
        if (row != null)
        {
            game.Buy(row.Def.Id);
            Busy(row.Index == lastRow ? .12 : dice.Between(.4, .8));        // holding the same sign is quick, finding the next one takes a moment
            lastRow = row.Index;
            richVisit = row.Cost < game.S.Lettuce * .2 && Now < shopEnds + 25;             // nobody walks away from a shop he can buy empty
            return;
        }
        if (game.Cart != null && game.Cart.CanVisit && game.Cart.Price <= game.S.Lettuce * .35 && dice.Chance(flowerMood))
        {
            flowerMood /= 2;                                                // one flower is nice, three in a row are work
            game.VisitCart();
            game.PickFlower(taste.ChooseFlower(dice.Chance(style.CountsPetals)));
            Busy(dice.Between(4, 7));
            return;
        }
        nextShop = Now + dice.Between(style.ShopLow, style.ShopHigh);
        if (game.S.Run == 1 && dice.Chance(.3) && taste.GrowSome()) LookAtShell(dice.Between(6, 10));
        Go(Doing.Press);
    }

    // ---- going back ----

    const double Growing = 40;

    /// <summary>Nothing worth waiting for any more in this run?</summary>
    bool Finished()
    {
        if (!game.CanGoBack || game.S.Nodes[Content.Node("right")] > 0) return false;

        bool open = false;
        double soon = double.MaxValue;
        for (int lane = 0; lane < Content.LaneCount; lane++)
        {
            if (!game.Now.IsOpen((Lane)lane)) continue;
            for (int i = lane * Content.ItemsPerLane; i < (lane + 1) * Content.ItemsPerLane; i++)
            {
                if (game.IsClaimed(i)) continue;
                open = true;
                int left = game.Need(i) - game.Count(i);
                soon = Math.Min(soon, left <= 0 ? 0 : left * (double)Content.ItemsPerLane / Math.Max(laneRate[lane], 1e-6));
            }
        }

        double nextLane = double.MaxValue;
        foreach (var row in game.Rows)
            if (row.Visible && row.Level == 0 && row.Def.Id.StartsWith("lane_")) nextLane = Math.Max(0, row.Cost - game.S.Lettuce) / Math.Max(game.Income, 1e-9);

        // He can see the price coming closer faster and faster, so he trusts his income to double every 40 seconds or so.
        nextLane = Growing * Math.Log2(1 + nextLane * Math.Log(2) / Growing);
        if (nextLane < 40) return false;
        if (game.ShouldGoBack && (soon > 25 || Now - askedAt > 30)) return true;        // a last set that is nearly full is worth a moment

        // Going without being asked: nothing left to claim, or two visits to the shop for nothing. But not with a purse full of money.
        bool idle = Now - lastProgress > Math.Max(110, 2.2 * style.ShopHigh) && soon > 60;
        if ((open || nextLane <= 100) && !idle) return false;
        foreach (var row in game.Rows)
        {
            if (!row.CanBuy) continue;
            nextShop = Math.Min(nextShop, Now + 3);
            return false;
        }
        return true;
    }

    void SitInShell()
    {
        if (shellEnds < 0)
        {
            shellEnds = Now + 7 + dice.Between(style.ShellLow, style.ShellHigh);        // rolling home takes about 7
            return;
        }
        if (Now < shellEnds) return;
        while (taste.GrowSome()) { }
        shellEnds = -1;
        game.SetOff();
        doing = Doing.Press;
        handFree = nextPress = Now + dice.Between(.8, 1.6);
        phaseEnds = Now + dice.Between(6, 10);
        nextShop = Now + (game.S.Lettuce > 0 ? 1.5 : dice.Between(10, 16));
    }
}
