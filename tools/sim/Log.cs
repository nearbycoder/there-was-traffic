using System;
using System.Collections.Generic;

namespace Traffic.Sim;

/// <summary>What happened in one run.</summary>
public sealed class RunLog
{
    public int Number, Patience, Purchases, Levels;                         // Levels: nodes grown on the visit to the Shell before this run
    public double Length, Peak, Earned, Pressed, TollPeak;                  // TollPeak: largest share of pressing in a cycle right after a toll upgrade
    public readonly double[] LaneAt = { 0, -1, -1, -1, -1, -1 };
    public readonly double[] SetAt = { -1, -1, -1, -1, -1, -1 };            // when all five items of a lane could be claimed
    public double Toll1At = -1, Toll2At = -1, ShopEmptyAt = -1, AllClaimedAt = -1;
    public readonly List<double> Gaps = new List<double>();                 // between purchases
    public readonly List<double> CashSteps = new List<double>();            // cash at a shop visit against the visit before
    public readonly List<double> PerVisit = new List<double>();             // purchases per shop visit
    public readonly List<double> Crowds = new List<double>();               // most vehicles waiting in each cycle
    public readonly List<double> Cycles = new List<double>();               // seconds between shop visits
    public readonly List<(double at, double rate)> Income = new List<(double, double)>();
    public readonly double[] LastItemWait = { -1, -1, -1, -1, -1, -1 };     // seconds from the fourth full item of a lane to the fifth
    public readonly double[] LastItemDrops = { -1, -1, -1, -1, -1, -1 };    // drops a full set took, against the least possible

    public readonly Dictionary<string, double> Time = new Dictionary<string, double>();     // seconds by activity
    public double Hands, Vehicles;                                          // presses by hand, vehicles opened
    public double Waiting;                                                  // vehicles in the queues, on average

    public readonly List<double> Curve = new List<double>();                // lettuce earned so far, every 5 seconds
    /// <summary>When this run had earned as much as the whole run before, against the length of that one. The way back to the old frontier.</summary>
    public double Return = double.NaN;

    public double PressShare => Earned > 0 ? Pressed / Earned : 0;

    /// <summary>Seconds in which the income doubled, by a straight line through its logarithm.</summary>
    public double Doubling
    {
        get
        {
            int n = 0;
            double sx = 0, sy = 0, sxx = 0, sxy = 0;
            foreach (var (at, rate) in Income)
            {
                if (rate <= 0) continue;
                double y = Math.Log2(rate);
                n++; sx += at; sy += y; sxx += at * at; sxy += at * y;
            }
            double slope = n < 3 ? 0 : (n * sxy - sx * sy) / (n * sxx - sx * sx);
            return slope > 0 ? 1 / slope : double.NaN;
        }
    }
}

/// <summary>Listens to a game and writes down everything the report needs.</summary>
public sealed class Log
{
    readonly Game game;
    readonly HashSet<string> seen = new HashSet<string>();
    readonly int[] full = new int[Content.LaneCount];
    readonly double[] fourth = new double[Content.LaneCount];
    double lastPurchase, visitAt, visitEarned, visitPressed, visitCash, visitOpened, runPressed, tollUntil;
    int visitPurchases, levels;
    double crowd;

    public readonly List<RunLog> Runs = new List<RunLog>();
    public RunLog Run;
    public readonly Dictionary<string, double> Firsts = new Dictionary<string, double>();
    public readonly Dictionary<string, int> GrownIn = new Dictionary<string, int>();        // node and level: the run in which, or before which, it was bought
    public readonly List<(double at, string what)> News = new List<(double, string)>();     // everything that was new to the player
    public readonly List<string> Diary;                                                     // every event, if wanted
    public double Credits = -1, FlowersOwnedAt = -1, FlowersDoneAt = -1;
    public int VisitsToOwnAll = -1, VisitsToDone = -1, VisitsAtCredits, NodesLeft = -1;
    public double PressesAtCredits;
    public readonly List<string> Missing = new List<string>();              // citations he does not have yet when the credits roll

    public Log(Game game, bool diary)
    {
        this.game = game;
        if (diary) Diary = new List<string>();
        StartRun();

        game.Arrived += (v, cause) => { First("vehicle"); if (v.Painted) New("painted"); if (game.Waiting > crowd) crowd = game.Waiting; };
        game.Stacked += (v, n) => { New("stack"); if (game.Waiting > crowd) crowd = game.Waiting; };
        game.Collected += (c, worth) => First("lettuce");
        game.Found += item => New("item " + Content.Items[item].Id);
        game.Appeared += row => { New("row " + row.Def.Id); };
        game.LaneOpened += lane =>
        {
            if (Run.LaneAt[(int)lane] < 0) Run.LaneAt[(int)lane] = game.S.SecondsThisRun;
            First("open " + Content.Lanes[(int)lane].Id);
            New("lane " + Content.Lanes[(int)lane].Id);
        };
        game.Bought += OnBought;
        game.ClaimReady += OnReady;
        game.Claimed += (item, patience) => { First("claim"); New("claim " + Content.Lanes[item / Content.ItemsPerLane].Id); Note($"claimed {Content.Items[item].Name} for {patience}"); CheckClaims(); };
        game.Grown += node => { levels++; GrownIn[node.Def.Id + " " + node.Level] = game.S.Run; New("node " + node.Def.Id + node.Level); Note($"grew {node.Def.Name} {node.Level}, {game.S.Patience} patience left"); };
        game.CitationEarned += id => { New("citation " + id); Note("citation " + id); };
        game.Story += key => New("message " + key);
        game.TruckCame += t => New("truck " + t.Flavour);
        game.TruckCaught += (t, gain) => { New("caught " + t.Flavour); Note($"caught {t.Flavour}: {Num.Short(gain)}"); };
        game.SinkholeOpened += lane => New("sinkhole");
        game.PattedShell += () => { New("patted"); Note($"patted his shell at {game.S.PatienceThisRun} patience"); };
        game.FlowerPicked += OnFlower;
        game.WentBack += () => { EndRun(); Note($"went back with {Run.Patience} patience after {Num.Time(Run.Length)}"); };
        game.SetOffAgain += () => { StartRun(); Note("set off with " + Num.Short(game.S.Lettuce)); };
    }

    public void Note(string text) => Diary?.Add($"{Num.Time(game.Clock),8}  run {game.S.Run,2} {Num.Time(game.S.SecondsThisRun),6}  {Num.Short(game.S.Lettuce),7}  {text}");

    /// <summary>True the first time only.</summary>
    public bool FirstTime(string what) => seen.Add("told " + what);

    public void Spend(string on, double dt)
    {
        Run.Time.TryGetValue(on, out double t);
        Run.Time[on] = t + dt;
        Run.Waiting += game.Waiting * dt;
        while (game.S.SecondsThisRun >= Run.Curve.Count * 5) Run.Curve.Add(game.S.EarnedThisRun);
    }

    void New(string what)
    {
        if (!seen.Add(what)) return;
        News.Add((game.Clock, what));
    }

    void First(string what) { if (!Firsts.ContainsKey(what)) Firsts[what] = game.Clock; }

    void StartRun()
    {
        Run = new RunLog { Number = game.S.Run, Levels = levels, Hands = game.S.Presses, Vehicles = game.S.Opened };
        levels = 0;
        lastPurchase = visitAt = visitEarned = visitCash = crowd = 0;
        visitPurchases = 0;
        runPressed = visitPressed = game.S.FromPressing;
        tollUntil = game.S.Rows[Content.Row("toll1")] > 0 ? 40 : -1;
        Array.Clear(full, 0, full.Length);
    }

    void EndRun()
    {
        Run.Length = game.S.SecondsThisRun;
        Run.Patience = game.S.PatienceThisRun;
        Run.Peak = game.S.BestThisRun;
        Run.Earned = game.S.EarnedThisRun;
        Run.Pressed = game.S.FromPressing - runPressed;
        Run.Hands = game.S.Presses - Run.Hands;
        Run.Vehicles = game.S.Opened - Run.Vehicles;
        Run.Waiting /= Math.Max(Run.Length, 1);
        if (Runs.Count > 0)
        {
            int at = Run.Curve.FindIndex(e => e >= Runs[^1].Earned);
            if (at >= 0) Run.Return = at * 5 / Runs[^1].Length;
        }
        Runs.Add(Run);
    }

    void OnBought(Row row)
    {
        double at = game.S.SecondsThisRun;
        Run.Purchases++;
        visitPurchases++;
        Run.Gaps.Add(at - lastPurchase);
        lastPurchase = at;
        First("upgrade");
        First("buy " + row.Def.Id);
        New("bought " + row.Def.Id);
        Note($"bought {row.Def.Name} {row.Level} for {Num.Short(Balance.RowCosts[row.Index][row.Level - 1])}");
        if (row.Def.Id == "toll1") { Run.Toll1At = at; tollUntil = at + 60; }
        if (row.Def.Id == "toll2") { Run.Toll2At = at; tollUntil = at + 60; }
        if (Run.ShopEmptyAt < 0)
        {
            bool empty = true;
            foreach (var r in game.Rows) if (!r.Finished && r.Def.Id != "walk") empty = false;
            if (empty) Run.ShopEmptyAt = at;
        }
    }

    /// <summary>The player looks at the shop: one turn of the loop is over.</summary>
    public void ShopVisit()
    {
        double at = game.S.SecondsThisRun, span = at - visitAt, earned = game.S.EarnedThisRun - visitEarned, pressed = game.S.FromPressing - visitPressed;
        Note($"-- looks at the shop: {Num.Short(earned / Math.Max(span, 1))} a second, {(game.S.Opened - visitOpened) / Math.Max(span, 1):0.0} vehicles a second, {game.Waiting} waiting, {game.Loose.Count} on the road");
        visitOpened = game.S.Opened;
        if (span > 5)
        {
            Run.Cycles.Add(span);
            Run.Income.Add((visitAt + span / 2, earned / span));
            Run.Crowds.Add(crowd);
            if (visitCash > 0 && game.S.Lettuce > 0) Run.CashSteps.Add(game.S.Lettuce / visitCash);
            Run.PerVisit.Add(visitPurchases);
            if (visitAt <= tollUntil && earned > 0) Run.TollPeak = Math.Max(Run.TollPeak, pressed / earned);
        }
        visitAt = at;
        visitEarned = game.S.EarnedThisRun;
        visitPressed = game.S.FromPressing;
        visitCash = game.S.Lettuce;
        visitPurchases = 0;
        crowd = game.Waiting;
    }

    void OnReady(int item)
    {
        int lane = item / Content.ItemsPerLane;
        full[lane]++;
        New("ready " + lane);
        if (full[lane] == Content.ItemsPerLane - 1) fourth[lane] = game.S.SecondsThisRun;
        if (full[lane] != Content.ItemsPerLane) return;
        Run.SetAt[lane] = game.S.SecondsThisRun;
        Run.LastItemWait[lane] = game.S.SecondsThisRun - fourth[lane];
        int drops = 0;
        for (int i = 0; i < Content.ItemsPerLane; i++) drops += game.Count(lane * Content.ItemsPerLane + i);
        Run.LastItemDrops[lane] = drops / (double)(Content.ItemsPerLane * Balance.Need[lane]);
        Note($"{Content.Lanes[lane].Name} set complete");
    }

    void CheckClaims()
    {
        for (int i = 0; i < Content.ItemCount; i++) if (!game.IsClaimed(i)) return;
        if (Run.AllClaimedAt < 0) Run.AllClaimedAt = game.S.SecondsThisRun;
    }

    void OnFlower(FlowerResult flower)
    {
        New("flower " + flower.Flower);
        Note($"picked {Content.Flowers[flower.Flower].Name}, {flower.Petals} petals" + (flower.New ? ", new" : flower.Better ? ", now in full bloom" : ""));
        int owned = 0, bloom = 0;
        for (int i = 0; i < Content.Flowers.Length; i++) { if (game.Flower(i) > 0) owned++; if (game.Flower(i) > 1) bloom++; }
        if (owned == Content.Flowers.Length && VisitsToOwnAll < 0) { VisitsToOwnAll = game.S.Visits; FlowersOwnedAt = game.Clock; }
        if (bloom == Content.Flowers.Length && VisitsToDone < 0) { VisitsToDone = game.S.Visits; FlowersDoneAt = game.Clock; }
    }

    /// <summary>WALK is bought. The crossing itself takes about 45 seconds.</summary>
    public void Finish(double crossing)
    {
        EndRun();
        Credits = game.Clock + crossing;
        VisitsAtCredits = game.S.Visits;
        NodesLeft = 0;
        foreach (var node in game.Nodes) NodesLeft += node.Max - node.Level;
        PressesAtCredits = game.S.Presses;
        foreach (var citation in Content.Citations)
            if (citation.Id != "c_walk" && !game.HasCitation(Content.Citation(citation.Id))) Missing.Add(citation.Id);
    }

    /// <summary>The first run, cut wherever something was new: how long each stretch took, when it began and after what.</summary>
    public List<(double gap, double at, string before)> Stretches()
    {
        var all = new List<(double, double, string)>();
        double last = 0, end = Runs.Count > 0 ? Runs[0].Length : game.Clock;
        string before = "start";
        foreach (var (at, what) in News)
        {
            if (at >= end) break;
            all.Add((at - last, last, before));
            last = at;
            before = what;
        }
        all.Add((end - last, last, before));
        return all;
    }
}
