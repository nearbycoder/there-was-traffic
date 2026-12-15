using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Traffic;

public sealed partial class Game
{
    const int QueueCount = Content.LaneCount * 2;

    readonly List<Vehicle>[] queues = new List<Vehicle>[QueueCount];
    readonly int[] crowd = new int[QueueCount];             // vehicles in each queue, stacks counted in full
    readonly int[] swallowedFrom = new int[QueueCount];     // places kept free for the ones in the hole
    readonly List<Vehicle> climbed = new List<Vehicle>();
    readonly List<Cargo> loose = new List<Cargo>(256);
    readonly List<Cargo> spill = new List<Cargo>(Content.ItemsPerLane);
    readonly int[] tally = new int[Content.ItemsPerLane];
    int nextId = 1, looseCount, moleAt;
    double mole;
    bool leftovers;                                         // cargo from the save lies on the road
    Lane? justOpened;                                       // the first to come takes the new lane, whatever chance had in mind

    /// <summary>Front of the queue first.</summary>
    public IReadOnlyList<Vehicle> Queue(Lane lane, Side side) => queues[At(lane, side)];
    /// <summary>All vehicles in the queues, stacks counted in full.</summary>
    public int Waiting { get; private set; }
    public IReadOnlyList<Cargo> Loose => loose;

    static int At(Lane lane, Side side) => (int)lane * 2 + (int)side;

    // ---- arriving ----

    /// <summary>Vehicles out of nowhere, e.g. the ones that gathered while the player was away.</summary>
    public void Gift(int vehicles)
    {
        if (InShell || Walking) return;
        for (int i = Math.Min(vehicles, 200); i > 0; i--) Arrive(PickLane(), Cause.Gift);
        ReportStacks();
    }

    Lane PickLane()
    {
        double at = rng.Unit() * Now.TrafficTotal;
        for (int lane = 0; lane < Content.LaneCount; lane++)
        {
            at -= Now.Traffic((Lane)lane);
            if (at < 0) return (Lane)lane;
        }
        return Lane.Bike;
    }

    void Arrive(Lane lane, Cause cause)
    {
        int left = At(lane, Side.Left), right = At(lane, Side.Right);
        int l = crowd[left] + swallowedFrom[left], r = crowd[right] + swallowedFrom[right];
        Arrive(lane, l < r ? Side.Left : r < l ? Side.Right : (Side)rng.Below(2), cause);
    }

    void Arrive(Lane lane, Side side, Cause cause)
    {
        int at = At(lane, side);
        var queue = queues[at];
        bool splashed = S.PaintLeft > 0;
        if (splashed) S.PaintLeft--;

        if (queue.Count + swallowedFrom[at] < Now.QueueLimit)
        {
            var v = NewVehicle(lane, side);
            v.Painted = splashed || rng.Chance(Now.PaintChance);
            queue.Add(v);
            crowd[at]++;
            Waiting++;
            Arrived?.Invoke(v, cause);
            return;
        }

        // No room: climb on the smallest stack, as far in front as possible. If they are all full, drive on.
        var under = SmallestStack(queue);
        if (under == null || under.Stack >= Balance.MaxStack) return;
        under.Stack++;
        under.Painted |= splashed;
        crowd[at]++;
        Waiting++;
        if (under.Added++ == 0) climbed.Add(under);
    }

    Vehicle NewVehicle(Lane lane, Side side) => new Vehicle
    {
        Id = nextId++, Lane = lane, Side = side, Kind = rng.Below(3), Queued = true,
        Driver = lane != Lane.Stars ? rng.Below(Content.Drivers.Length - 2) : rng.Chance(.6) ? Content.Drivers.Length - 1 - rng.Below(2) : rng.Below(Content.Drivers.Length - 2),
    };

    static Vehicle SmallestStack(List<Vehicle> queue)
    {
        Vehicle best = null;
        for (int i = 0; i < queue.Count; i++)
        {
            var v = queue[i];
            if (best == null || (best.Sunk && !v.Sunk) || (best.Sunk == v.Sunk && v.Stack < best.Stack)) best = v;
        }
        return best;
    }

    void ReportStacks()
    {
        for (int i = 0; i < climbed.Count; i++)
        {
            var v = climbed[i];
            int added = v.Added;
            v.Added = 0;
            if (v.Queued) Stacked?.Invoke(v, added);
        }
        climbed.Clear();
    }

    // ---- opening ----

    public bool Open(Vehicle v, OpenBy by)
    {
        if (v == null || v.Opened || !v.Queued || InShell || Walking) return false;
        if (by == OpenBy.Tap || by == OpenBy.Hover) Touch();

        var queue = queues[At(v.Lane, v.Side)];
        int at = queue.IndexOf(v), behind = queue.Count - at - 1;
        Burst(v, by, queue, at);

        // Fender bender: it runs through the queue in both directions until somebody brakes in time.
        while (behind-- > 0 && rng.Chance(Now.BenderChance)) Burst(queue[at], OpenBy.Bender, queue, at);
        while (at > 0 && rng.Chance(Now.BenderChance)) { at--; Burst(queue[at], OpenBy.Bender, queue, at); }
        ReportStacks();
        return true;
    }

    void Burst(Vehicle v, OpenBy by, List<Vehicle> queue, int at)
    {
        queue.RemoveAt(at);
        v.Queued = false;
        v.Opened = true;
        crowd[At(v.Lane, v.Side)] -= v.Stack;
        Waiting -= v.Stack;
        S.Opened += v.Stack;
        if (v.Painted) S.Painted += v.Stack;

        Spill(v);
        Opened?.Invoke(v, by, spill);
        if (v.Stack >= 5) Cite(CitationAt.Stack);

        if (Now.TailChance > 0)
            for (int i = 0; i < v.Stack; i++)
                if (rng.Chance(Now.TailChance)) Arrive(v.Lane, v.Side, Cause.Tailgater);
    }

    /// <summary>One item for every vehicle of the stack, equal ones in one pile.</summary>
    void Spill(Vehicle v)
    {
        double each = Now.Worth(v.Lane);
        if (v.Painted) each *= Balance.PaintWorth;
        if (v.Sunk) each *= Balance.SinkWorth;
        if (Now.Carpool) each = Math.Round(each * (1 + Math.Min(Balance.CarpoolMost, Balance.CarpoolBonus * (v.Stack - 1))));

        int first = (int)v.Lane * Content.ItemsPerLane;
        Array.Clear(tally, 0, tally.Length);
        for (int i = 0; i < v.Stack; i++)
        {
            int item = PickItem(first);
            S.Dropped[item]++;
            tally[item - first]++;
        }

        spill.Clear();
        for (int i = 0; i < tally.Length; i++)
        {
            if (tally[i] == 0) continue;
            var c = new Cargo { Id = nextId++, Item = first + i, Count = tally[i], Worth = each * tally[i], Painted = v.Painted, Sunk = v.Sunk };
            AddLoose(c);
            spill.Add(c);
        }
    }

    int PickItem(int first)
    {
        int all = 0;
        for (int i = 0; i < Content.ItemsPerLane; i++) all += S.Dropped[first + i];
        double total = 0;
        for (int i = 0; i < Content.ItemsPerLane; i++) total += ItemWeight(first + i, all);
        double at = rng.Unit() * total;
        for (int i = 0; i < Content.ItemsPerLane; i++)
        {
            at -= ItemWeight(first + i, all);
            if (at < 0) return first + i;
        }
        return first + Content.ItemsPerLane - 1;
    }

    /// <summary>1, or more for an item that lags behind the other four of its lane. See Balance.Unlucky.</summary>
    double ItemWeight(int item, int all)
    {
        double others = (all - S.Dropped[item]) / (Content.ItemsPerLane - 1.0);
        double behind = others * (1 - Balance.UnluckySlack) - 1 - S.Dropped[item];
        return behind <= 0 ? 1 : 1 + Balance.Unlucky * behind;
    }

    void StepMole(double dt)
    {
        if (Now.MoleRate <= 0) return;
        mole = Math.Min(2, mole + Now.MoleRate * dt);
        if (mole < 1 || Waiting == 0) return;
        mole -= 1;
        moleAt += 1 + rng.Below(QueueCount);
        for (int i = 0; i < QueueCount; i++)
        {
            var queue = queues[(moleAt + i) % QueueCount];
            if (queue.Count == 0) continue;
            Open(queue[0], OpenBy.Mole);
            return;
        }
    }

    // ---- collecting ----

    /// <summary>Picks up a pile and returns the lettuce gained. Also for the sweeper.</summary>
    public double Collect(Cargo c)
    {
        if (c == null || c.Taken || InShell) return 0;
        TakeLoose(c);

        int item = c.Item, before = S.Counts[item], need = Need(item);
        bool first = S.Finds[item] <= 0;
        S.Counts[item] = (int)Math.Min(int.MaxValue / 2, (long)before + c.Count);
        S.Finds[item] += c.Count;
        S.Collected += c.Count;
        if (before == 0) Now.Work(S);

        Earn(c.Worth);
        Collected?.Invoke(c, c.Worth);
        if (first)
        {
            GivePatience(FindWorth(item));
            Found?.Invoke(item);
        }
        if (before == 0) Reveal();
        if (before < need && S.Counts[item] >= need && S.Claimed[item] == 0) ClaimReady?.Invoke(item);
        Tell("lettuce");
        return c.Worth;
    }

    /// <summary>Cargo that lay on the road when the game was saved. If nobody has put it back (it has no View), nobody could ever see it or pick it up.</summary>
    void PickUpLeftovers()
    {
        leftovers = false;
        for (int i = loose.Count - 1; i >= 0; i--) if (loose[i].View == null) Collect(loose[i]);
    }

    /// <summary>Puts one pile onto another of the same item. The world does this when the road gets crowded.</summary>
    public void Merge(Cargo into, Cargo from)
    {
        if (into == null || from == null || into == from || into.Taken || from.Taken || into.Item != from.Item) return;
        TakeLoose(from);
        into.Count += from.Count;
        into.Worth += from.Worth;
        into.Painted |= from.Painted;
        into.Sunk |= from.Sunk;
        looseCount += from.Count;
    }

    void AddLoose(Cargo c)
    {
        c.Slot = loose.Count;
        loose.Add(c);
        looseCount += c.Count;
    }

    void TakeLoose(Cargo c)
    {
        c.Taken = true;
        int last = loose.Count - 1;
        loose[c.Slot] = loose[last];
        loose[c.Slot].Slot = c.Slot;
        loose.RemoveAt(last);
        looseCount -= c.Count;
    }

    void ClearStreet()
    {
        for (int i = 0; i < QueueCount; i++)
        {
            for (int v = 0; v < queues[i].Count; v++) queues[i][v].Queued = false;
            queues[i].Clear();
            crowd[i] = swallowedFrom[i] = 0;
        }
        for (int i = 0; i < loose.Count; i++) loose[i].Taken = true;
        loose.Clear();
        swallowed.Clear();
        sinkLane = -1;
        justOpened = null;
        looseCount = Waiting = 0;
        Signal = 0;
        Wave = 0;
        mole = 0;
    }

    // ---- the street in the save: "lane side kind driver stack flags" and "item count worth flags" ----

    void PackStreet()
    {
        S.Rng = rng.State;
        var t = new StringBuilder();
        for (int i = 0; i < QueueCount; i++)
            for (int v = 0; v < queues[i].Count; v++) Pack(t, queues[i][v], queues[i][v].Sunk);
        for (int i = 0; i < swallowed.Count; i++) Pack(t, swallowed[i], true);
        S.Queued = t.ToString();

        t.Clear();
        for (int i = 0; i < loose.Count; i++)
        {
            var c = loose[i];
            t.Append(c.Item).Append(' ').Append(c.Count).Append(' ').Append(Save.Clean(c.Worth).ToString("R", CultureInfo.InvariantCulture))
                .Append(' ').Append((c.Painted ? 1 : 0) + (c.Sunk ? 2 : 0)).Append(';');
        }
        S.Loose = t.ToString();
    }

    static void Pack(StringBuilder t, Vehicle v, bool sunk) => t.Append((int)v.Lane).Append(' ').Append((int)v.Side).Append(' ').Append(v.Kind)
        .Append(' ').Append(v.Driver).Append(' ').Append(v.Stack).Append(' ').Append((v.Painted ? 1 : 0) + (sunk ? 2 : 0)).Append(';');

    void UnpackStreet()
    {
        if (InShell) return;
        foreach (string entry in S.Queued.Split(';'))
        {
            string[] p = entry.Split(' ');
            if (p.Length != 6) continue;
            int lane = Save.Whole(p[0], -1), side = Save.Whole(p[1], -1), flags = Save.Whole(p[5]);
            if (lane < 0 || lane >= Content.LaneCount || side < 0 || side > 1 || !Now.IsOpen((Lane)lane)) continue;
            int at = lane * 2 + side;
            if (queues[at].Count >= Balance.QueueLimit) continue;
            var v = new Vehicle
            {
                Id = nextId++, Lane = (Lane)lane, Side = (Side)side, Queued = true, Kind = Math.Clamp(Save.Whole(p[2]), 0, 2),
                Driver = Math.Clamp(Save.Whole(p[3]), 0, Content.Drivers.Length - 1), Stack = Math.Clamp(Save.Whole(p[4], 1), 1, Balance.MaxStack),
                Painted = (flags & 1) != 0, Sunk = (flags & 2) != 0,
            };
            queues[at].Add(v);
            crowd[at] += v.Stack;
            Waiting += v.Stack;
        }
        foreach (string entry in S.Loose.Split(';'))
        {
            string[] p = entry.Split(' ');
            if (p.Length != 4) continue;
            int item = Save.Whole(p[0], -1), count = Save.Whole(p[1]), flags = Save.Whole(p[3]);
            if (item < 0 || item >= Content.ItemCount || count <= 0) continue;
            AddLoose(new Cargo { Id = nextId++, Item = item, Count = count, Worth = Save.Amount(p[2]), Painted = (flags & 1) != 0, Sunk = (flags & 2) != 0 });
        }
        leftovers = loose.Count > 0;
    }
}
