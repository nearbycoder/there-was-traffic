using System;
using System.Collections.Generic;
using System.Text;

namespace Traffic;

public sealed partial class Game
{
    // ---- ice cream truck ----

    /// <summary>Null when none is on the road.</summary>
    public IceCream Truck { get; private set; }

    void StepTruck(double dt)
    {
        if (Truck != null)
        {
            Truck.TimeLeft -= dt;
            if (Truck.TimeLeft > 0) return;
            Truck = null;
            TruckLeft?.Invoke();
            return;
        }
        S.TruckIn -= dt;
        if (S.TruckIn > 0) return;

        int flavour = S.LastFlavour < 0 ? rng.Below(3) : (S.LastFlavour + 1 + rng.Below(2)) % 3;     // never the same twice running
        S.LastFlavour = flavour;
        S.TruckIn = Now.TruckEvery * rng.Between(.8, 1.2);
        Truck = new IceCream { Flavour = (Flavour)flavour, TimeLeft = Balance.TruckStays, Time = Balance.TruckStays };
        TruckCame?.Invoke(Truck);
    }

    public void CatchTruck()
    {
        if (Truck == null || InShell || Walking) return;
        Touch();
        var truck = Truck;
        Truck = null;
        S.Trucks++;
        double gain = 0;
        switch (truck.Flavour)
        {
            case Flavour.Pistachio:
                gain = S.PistachioLeft = Balance.PistachioTime;
                Now.PressFactor = 2;
                break;
            case Flavour.Strawberry:
                gain = Balance.StrawberryVehicles;
                S.PaintLeft += Balance.StrawberryVehicles;
                break;
            case Flavour.Vanilla:
                gain = Math.Round(Math.Max(Income * Balance.VanillaSeconds, Now.MeanWorth * Balance.VanillaLeast));
                double income = Income;
                Earn(gain);
                Income = income;                // a present is not income, or the next scoop would be bigger
                break;
        }
        TruckCaught?.Invoke(truck, gain);
    }

    // ---- flower cart ----

    readonly Cart cart;

    /// <summary>Null until the node is bought.</summary>
    public Cart Cart => S.Nodes[NodeAt.Cart] > 0 ? cart : null;

    /// <summary>0 missing, 1 in the bouquet, 2 in full bloom.</summary>
    public int Flower(int index) => S.Flowers[index];

    /// <summary>Pays Mabel. Her three flowers are in Cart.Offers until one is picked.</summary>
    public bool VisitCart()
    {
        if (Cart == null || !cart.CanVisit) return false;
        Touch();
        S.Lettuce = Save.Clean(S.Lettuce - cart.Price);
        S.Visits++;
        FillOffers();
        PackOffers();
        return true;
    }

    /// <summary>Three different flowers she could still do something for, filled up with ones he has. A missing one is there at least every third time.</summary>
    void FillOffers()
    {
        cart.offers.Clear();
        int missing = 0;
        for (int i = 0; i < S.Flowers.Length; i++) if (S.Flowers[i] == 0) missing++;

        bool anyMissing = false, must = missing > 0 && S.DryVisits >= 2;
        int forced = must ? rng.Below(3) : -1;
        for (int slot = 0; slot < 3; slot++)
        {
            int flower = PickOffer(slot == forced);
            if (S.Flowers[flower] == 0) anyMissing = true;
            cart.offers.Add(new Offer { Flower = flower, Petals = Balance.FewestPetals + rng.Below(Balance.MostPetals - Balance.FewestPetals + 1) });
        }
        S.DryVisits = anyMissing || missing == 0 ? 0 : S.DryVisits + 1;
    }

    int PickOffer(bool missingOnly)
    {
        double total = 0;
        for (int i = 0; i < S.Flowers.Length; i++) total += OfferWeight(i, missingOnly);
        if (total <= 0) return PickOffer(false);
        double at = rng.Unit() * total;
        int last = 0;
        for (int i = 0; i < S.Flowers.Length; i++)
        {
            double weight = OfferWeight(i, missingOnly);
            if (weight <= 0) continue;
            last = i;
            at -= weight;
            if (at < 0) return i;
        }
        return last;
    }

    double OfferWeight(int flower, bool missingOnly)
    {
        for (int i = 0; i < cart.offers.Count; i++) if (cart.offers[i].Flower == flower) return 0;
        return missingOnly && S.Flowers[flower] > 0 ? 0 : Balance.OfferWeight[S.Flowers[flower]];
    }

    /// <summary>The flower joins the bouquet for good. An odd number of petals: full bloom.</summary>
    public FlowerResult PickFlower(int offer)
    {
        if (Cart == null || offer < 0 || offer >= cart.offers.Count) return new FlowerResult { Flower = -1 };
        Touch();
        var o = cart.offers[offer];
        int before = S.Flowers[o.Flower];
        S.Flowers[o.Flower] = Math.Max(before, o.Bloom ? 2 : 1);
        cart.offers.Clear();
        PackOffers();
        Now.Work(S);

        var result = new FlowerResult { Flower = o.Flower, Petals = o.Petals, Bloom = o.Bloom, New = before == 0, Better = before == 1 && o.Bloom };
        FlowerPicked?.Invoke(result);
        return result;
    }

    void PackOffers()
    {
        var t = new StringBuilder();
        for (int i = 0; i < cart.offers.Count; i++) t.Append(Content.Flowers[cart.offers[i].Flower].Id).Append(' ').Append(cart.offers[i].Petals).Append(';');
        S.Offers = t.ToString();
    }

    void UnpackOffers()
    {
        foreach (string entry in S.Offers.Split(';'))
        {
            string[] p = entry.Split(' ');
            int flower = p.Length == 2 ? Content.Flower(p[0]) : -1, petals = p.Length == 2 ? Save.Whole(p[1]) : 0;
            if (flower >= 0 && petals > 0 && petals < 100 && cart.offers.Count < 3) cart.offers.Add(new Offer { Flower = flower, Petals = petals });
        }
    }

    // ---- sinkhole ----

    readonly List<Vehicle> swallowed = new List<Vehicle>();
    int sinkLane = -1;
    double sinkLeft, gulp;

    void StepSinkhole(double dt)
    {
        if (sinkLane >= 0)
        {
            sinkLeft -= dt;
            gulp -= dt;
            if (sinkLeft <= 0) { CloseSinkhole(); return; }
            if (gulp > 0) return;
            gulp += Balance.SinkGulp;
            Swallow();
            return;
        }
        if (!Now.Sinkhole) return;
        S.SinkIn -= dt;
        if (S.SinkIn > 0) return;

        int lane = BusyLane();
        if (lane < 0) { S.SinkIn = 1; return; }
        S.SinkIn = Balance.SinkEvery;
        sinkLane = lane;
        sinkLeft = Balance.SinkOpen;
        gulp = Balance.SinkGulp;
        SinkholeOpened?.Invoke((Lane)lane);
    }

    /// <summary>Any lane with somebody in it, by traffic.</summary>
    int BusyLane()
    {
        double total = 0;
        for (int lane = 0; lane < Content.LaneCount; lane++) if (crowd[lane * 2] + crowd[lane * 2 + 1] > 1) total += Now.Traffic((Lane)lane);
        double at = rng.Unit() * total;
        for (int lane = 0; lane < Content.LaneCount; lane++)
        {
            if (crowd[lane * 2] + crowd[lane * 2 + 1] <= 1) continue;
            at -= Now.Traffic((Lane)lane);
            if (at < 0) return lane;
        }
        return -1;
    }

    /// <summary>Takes the last one of the longer queue that has not been down there yet.</summary>
    void Swallow()
    {
        int left = sinkLane * 2, right = left + 1;
        int at = queues[left].Count >= queues[right].Count ? left : right;
        for (int turn = 0; turn < 2; turn++, at = at == left ? right : left)
        {
            var queue = queues[at];
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                var v = queue[i];
                if (v.Sunk) continue;
                queue.RemoveAt(i);
                v.Queued = false;
                crowd[at] -= v.Stack;
                Waiting -= v.Stack;
                swallowedFrom[at]++;
                swallowed.Add(v);
                Swallowed?.Invoke(v);
                return;
            }
        }
    }

    void CloseSinkhole()
    {
        sinkLane = -1;
        SinkholeClosed?.Invoke();
        for (int i = 0; i < swallowed.Count; i++)
        {
            var old = swallowed[i];
            int at = At(old.Lane, old.Side);
            swallowedFrom[at]--;
            var v = new Vehicle { Id = nextId++, Lane = old.Lane, Side = old.Side, Kind = old.Kind, Driver = old.Driver, Stack = old.Stack, Painted = old.Painted, Sunk = true, Queued = true };
            queues[at].Add(v);
            crowd[at] += v.Stack;
            Waiting += v.Stack;
            Arrived?.Invoke(v, Cause.Sinkhole);
        }
        swallowed.Clear();
    }
}
