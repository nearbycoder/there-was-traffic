using System;
using System.Collections.Generic;
using System.Linq;

namespace Traffic.Sim;

/// <summary>Plays many games per person and prints medians and worst cases. docs/Pacing.md explains the columns.</summary>
public static class Report
{
    const double Early = 3.5 * 60, TooLong = 90, Limit = 110 * 60;

    public static void Print(int games, string only)
    {
        foreach (var style in Style.All)
        {
            if (only != null && !style.Name.Equals(only, StringComparison.OrdinalIgnoreCase)) continue;
            var plays = Play.Many(style, games, everything: true);
            Console.WriteLine($"=== {style.Name}: {style.About} ({games} games)");
            PrintCredits(plays);
            PrintFirstRun(plays);
            PrintRuns(plays);
            PrintTime(plays);
            PrintNodes(plays);
            PrintExtras(plays);
            Console.WriteLine();
        }
    }

    // ---- numbers ----

    static double Quantile(IEnumerable<double> values, double q)
    {
        var v = values.Where(x => !double.IsNaN(x)).OrderBy(x => x).ToArray();
        if (v.Length == 0) return double.NaN;
        double at = (v.Length - 1) * q;
        int i = (int)at;
        return i + 1 < v.Length ? v[i] + (v[i + 1] - v[i]) * (at - i) : v[i];
    }

    static double Median(IEnumerable<double> values) => Quantile(values, .5);

    static string T(double seconds) => double.IsNaN(seconds) || seconds < 0 ? "-" : Num.Time(seconds);
    static string N(double value, string format = "0") => double.IsNaN(value) ? "-" : value.ToString(format);

    /// <summary>Median of the moments in the runs in which it happened at all (otherwise -1). In brackets if those are fewer than half.</summary>
    static string When(RunLog[] runs, Func<RunLog, double> at)
    {
        var times = runs.Select(at).Where(t => t >= 0).ToArray();
        return times.Length * 2 < runs.Length && times.Length > 0 ? $"({T(Median(times))})" : T(Median(times));
    }

    // ---- one line per run ----

    static readonly (string title, int width, Func<RunLog[], string> cell)[] Columns =
    {
        ("run", 3, r => N(r[0].Number)),
        ("n", 4, r => N(r.Length)),
        ("length", 7, r => T(Median(r.Select(x => x.Length)))),
        ("(worst)", 8, r => T(r.Max(x => x.Length))),
        ("patience", 9, r => N(Median(r.Select(x => (double)x.Patience)))),
        ("lettuce", 8, r => Num.Short(Median(r.Select(x => x.Peak)))),
        ("road", 8, r => When(r, x => x.LaneAt[1])),
        ("rail", 8, r => When(r, x => x.LaneAt[2])),
        ("water", 8, r => When(r, x => x.LaneAt[3])),
        ("runway", 8, r => When(r, x => x.LaneAt[4])),
        ("stars", 8, r => When(r, x => x.LaneAt[5])),
        ("toll1", 8, r => When(r, x => x.Toll1At)),
        ("toll2", 8, r => When(r, x => x.Toll2At)),
        ("empty", 8, r => When(r, x => x.ShopEmptyAt)),
        ("claims", 8, r => When(r, x => x.AllClaimedAt)),
        ("double", 7, r => N(Median(r.Select(x => x.Doubling)))),
        ("gap", 4, r => N(Median(r.SelectMany(x => x.Gaps)))),
        ("max", 4, r => N(Median(r.Select(x => x.Gaps.DefaultIfEmpty(0).Max())))),
        ("buys", 5, r => N(Median(r.SelectMany(x => x.PerVisit)))),
        ("cash×", 6, r => N(Median(r.SelectMany(x => x.CashSteps)), "0.0")),
        ("cycle", 6, r => N(Median(r.SelectMany(x => x.Cycles)))),
        ("wait", 5, r => N(Median(r.Select(x => x.Waiting)))),
        ("crowd", 6, r => N(Median(r.SelectMany(x => x.Crowds)))),
        ("press%", 7, r => N(Median(r.Select(x => x.PressShare * 100)), "0.0")),
        ("toll%", 6, r => N(Median(r.Select(x => x.TollPeak > 0 ? x.TollPeak * 100 : double.NaN)))),
        ("last", 5, r => N(r.SelectMany(x => x.LastItemWait).Where(w => w >= 0).DefaultIfEmpty(double.NaN).Max())),
        ("drops", 6, r => N(r.SelectMany(x => x.LastItemDrops).Where(w => w >= 0).DefaultIfEmpty(double.NaN).Average(), "0.00")),
        ("nodes", 6, r => N(Median(r.Select(x => (double)x.Levels)))),
        ("back%", 6, r => N(Median(r.Select(x => x.Return * 100)))),
    };

    static void PrintRuns(Play[] plays)
    {
        Console.WriteLine(string.Concat(Columns.Select(c => c.title.PadLeft(c.width))));
        foreach (var run in plays.SelectMany(p => p.Log.Runs).GroupBy(r => r.Number).OrderBy(g => g.Key))
        {
            var logs = run.ToArray();
            Console.WriteLine(string.Concat(Columns.Select(c => c.cell(logs).PadLeft(c.width))));
        }
    }

    // ---- the rest ----

    static void PrintCredits(Play[] plays)
    {
        var done = plays.Where(p => p.Done).OrderBy(p => p.Log.Credits).ToArray();
        Console.Write($"finished {done.Length} of {plays.Length}");
        if (done.Length == 0) { Console.WriteLine(); return; }
        var credits = done.Select(p => p.Log.Credits).ToArray();
        Console.WriteLine($"   credits after {T(Median(credits))}, fastest {T(credits[0])}, nine of ten below {T(Quantile(credits, .9))}, slowest {T(credits[^1])} (game {done[^1].Seed}), {credits.Count(c => c < Limit)} within 110 minutes");
    }

    static void PrintFirstRun(Play[] plays)
    {
        string First(string title, string what) => $"{title} {T(Median(plays.Select(p => p.Log.Firsts.TryGetValue(what, out double at) ? at : double.NaN)))}";
        Console.WriteLine("first " + string.Join("  ", First("vehicle", "vehicle"), First("lettuce", "lettuce"), First("upgrade", "upgrade"), First("highway", "open road"),
            First("claim", "claim"), First("billboard", "buy billboard"), First("milky way", "open stars")));

        var stretches = plays.Select(p => p.Log.Stretches()).ToArray();
        var early = stretches.SelectMany(s => s).Where(s => s.at < Early && s.gap > 3).Select(s => s.gap).ToArray();     // what comes together counts once
        var lulls = stretches.Select(s => s.MaxBy(x => x.gap)).OrderBy(l => l.gap).ToArray();
        var gaps = lulls.Select(l => l.gap).ToArray();
        Console.WriteLine($"something new in run 1 every {N(Median(early))} s until 3:30, nine of ten within {N(Quantile(early, .9))} s");
        Console.WriteLine($"longest lull in run 1: median {N(Median(gaps))} s, nine of ten below {N(Quantile(gaps, .9))} s, above {TooLong} s in {gaps.Count(g => g > TooLong)} of {plays.Length}, worst {N(gaps[^1])} s (at {T(lulls[^1].at)} after {lulls[^1].before})");
    }

    static void PrintTime(Play[] plays)
    {
        Console.WriteLine("time spent (%) and rates a second:");
        foreach (var run in plays.SelectMany(p => p.Log.Runs).Where(r => r.Length > 30).GroupBy(r => r.Number).Where(g => g.Key <= 8).OrderBy(g => g.Key))
        {
            string Part(string what) => $"{what} {N(Median(run.Select(r => r.Time.TryGetValue(what, out double t) ? t / r.Length * 100 : 0)))}";
            Console.WriteLine($"{run.Key,3}  {Part("press")}  {Part("open")}  {Part("sweep")}  {Part("shop")}  {Part("read")}"
                + $"   presses {N(Median(run.Select(r => r.Hands / r.Length)), "0.00")}  vehicles {N(Median(run.Select(r => r.Vehicles / r.Length)), "0.00")}");
        }
    }

    static void PrintNodes(Play[] plays)
    {
        Console.WriteLine("nodes: run in which half of them have it (first to last)");
        string line = "";
        foreach (var node in Content.Nodes)
            for (int level = 1; level <= Balance.NodeCosts[Content.Node(node.Id)].Length; level++)
            {
                var when = plays.Select(p => p.Log.GrownIn.TryGetValue(node.Id + " " + level, out int run) ? run : 99.0).ToArray();
                line += $"  {node.Id}{(level > 1 ? " " + level : "")} {N(Median(when), "0.#")} ({when.Min()}-{when.Max()})";
                if (line.Length > 170) { Console.WriteLine(line); line = ""; }
            }
        if (line != "") Console.WriteLine(line);
    }

    static void PrintExtras(Play[] plays)
    {
        var done = plays.Where(p => p.Done).ToArray();
        if (done.Length == 0) return;
        double Of(Func<Play, double> what) => Median(done.Select(what));
        Console.WriteLine($"runs {N(Of(p => p.Log.Runs.Count))} (most {done.Max(p => p.Log.Runs.Count)})   nodes left at most {done.Max(p => p.Log.NodesLeft)}   flower visits {N(Of(p => p.Log.VisitsAtCredits))}, "
            + $"all {Content.Flowers.Length} owned after {N(Of(p => p.Log.VisitsToOwnAll < 0 ? double.NaN : p.Log.VisitsToOwnAll))} visits ({done.Count(p => p.Log.VisitsToOwnAll >= 0)} of {done.Length}), "
            + $"all in full bloom after {N(Of(p => p.Log.VisitsToDone < 0 ? double.NaN : p.Log.VisitsToDone))} ({done.Count(p => p.Log.VisitsToDone >= 0)} of {done.Length})");
        Console.WriteLine($"citations at the credits {N(Of(p => Content.Citations.Length - p.Log.Missing.Count))} of {Content.Citations.Length}, missing in % of the games: "
            + string.Join(", ", done.SelectMany(p => p.Log.Missing).GroupBy(id => id).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {N(g.Count() * 100.0 / done.Length)}"))
            + $"   presses by hand {N(Of(p => p.Log.PressesAtCredits))}");
        Console.WriteLine($"everything (all citations, all flowers in full bloom) after the credits: {T(Of(p => p.Extra))}, worst {T(done.Max(p => p.Extra))}");
    }
}
