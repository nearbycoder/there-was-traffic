using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Traffic;

/// <summary>
/// Everything that is kept between sessions. Written as lines of "name=value", lists by id, so old saves survive new content.
/// Unknown names are kept and written back. Broken values fall back to their defaults: reading never throws.
/// </summary>
public sealed class Save
{
    public const int CurrentVersion = 1;
    const double Most = 1e300;

    public int Version = CurrentVersion;
    public ulong Rng;

    // money
    public double Lettuce, Best, BestThisRun, EarnedEver, EarnedThisRun, FromPressing;
    public double Pocket;                               // what he had on him when he went back, until he sets off
    public int Patience, PatienceThisRun, PatienceEver;

    // runs
    public int Run = 1, GoneBack;
    public bool InShell, Walked, Forgot;                // Forgot: he has patted his shell this run
    public double Seconds, SecondsThisRun;

    // upgrades, by place in the Content lists
    public readonly int[] Rows = new int[Content.Rows.Length];
    public readonly int[] Nodes = new int[Content.Nodes.Length];
    public readonly int[] Flowers = new int[Content.Flowers.Length];        // 0 missing, 1 owned, 2 in full bloom
    public readonly int[] Citations = new int[Content.Citations.Length];    // 1 earned

    // lost & found
    public readonly int[] Counts = new int[Content.ItemCount];              // collected this run
    public readonly int[] Dropped = new int[Content.ItemCount];             // fallen on the road this run, for the unlucky item rule
    public readonly int[] Claimed = new int[Content.ItemCount];             // 1 claimed this run
    public readonly double[] Finds = new double[Content.ItemCount];         // collected ever

    // counters
    public double Presses, Pecks, Greens, Opened, Painted, Collected, Trucks, Claims, Purchases;

    // street life
    public double TruckIn = Balance.FirstTruck, SinkIn = Balance.SinkEvery;
    public int PaintLeft, Visits, DryVisits, LastFlavour = -1;
    public double PistachioLeft;
    public string Offers = "", Queued = "", Loose = "";

    public readonly HashSet<string> Told = new HashSet<string>();           // story keys already told
    public readonly Dictionary<string, string> Extra = new Dictionary<string, string>();   // unknown lines, and room for the app's own settings

    /// <summary>Set by Game: writes the street into the fields above just before saving.</summary>
    internal Action BeforeWriting;

    public string ToText()
    {
        BeforeWriting?.Invoke();
        var t = new StringBuilder(2048);

        Put(t, "version", CurrentVersion);
        Put(t, "rng", Rng.ToString(CultureInfo.InvariantCulture));
        Put(t, "lettuce", Lettuce); Put(t, "best", Best); Put(t, "bestThisRun", BestThisRun);
        Put(t, "earnedEver", EarnedEver); Put(t, "earnedThisRun", EarnedThisRun); Put(t, "fromPressing", FromPressing); Put(t, "pocket", Pocket);
        Put(t, "patience", Patience); Put(t, "patienceThisRun", PatienceThisRun); Put(t, "patienceEver", PatienceEver);
        Put(t, "run", Run); Put(t, "goneBack", GoneBack);
        Put(t, "inShell", InShell ? 1 : 0); Put(t, "walked", Walked ? 1 : 0); Put(t, "forgot", Forgot ? 1 : 0);
        Put(t, "seconds", Seconds); Put(t, "secondsThisRun", SecondsThisRun);

        PutList(t, "rows", Rows, rowId); PutList(t, "nodes", Nodes, nodeId); PutList(t, "flowers", Flowers, flowerId); PutList(t, "citations", Citations, citationId);
        PutList(t, "counts", Counts, itemId); PutList(t, "dropped", Dropped, itemId); PutList(t, "claimed", Claimed, itemId);
        PutFinds(t);

        Put(t, "presses", Presses); Put(t, "pecks", Pecks); Put(t, "greens", Greens); Put(t, "opened", Opened);
        Put(t, "painted", Painted); Put(t, "collected", Collected); Put(t, "trucks", Trucks); Put(t, "claims", Claims); Put(t, "purchases", Purchases);

        Put(t, "truckIn", TruckIn); Put(t, "sinkIn", SinkIn); Put(t, "paintLeft", PaintLeft); Put(t, "pistachioLeft", PistachioLeft);
        Put(t, "visits", Visits); Put(t, "dryVisits", DryVisits); Put(t, "lastFlavour", LastFlavour);
        Put(t, "offers", Offers); Put(t, "queued", Queued); Put(t, "loose", Loose);

        Put(t, "told", string.Join(",", Told));
        foreach (var line in Extra) Put(t, line.Key, Escape(line.Value));
        return t.ToString();
    }

    public static Save FromText(string text)
    {
        var s = new Save();
        if (string.IsNullOrEmpty(text)) return s;

        foreach (string raw in text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            int cut = line.IndexOf('=');
            if (cut <= 0) continue;
            s.Take(line.Substring(0, cut), line.Substring(cut + 1));
        }
        s.Tidy();
        return s;
    }

    void Take(string name, string value)
    {
        switch (name)
        {
            case "version": Version = Whole(value, CurrentVersion); break;
            case "rng": if (ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out ulong state)) Rng = state; break;
            case "lettuce": Lettuce = Amount(value); break;
            case "best": Best = Amount(value); break;
            case "bestThisRun": BestThisRun = Amount(value); break;
            case "earnedEver": EarnedEver = Amount(value); break;
            case "earnedThisRun": EarnedThisRun = Amount(value); break;
            case "fromPressing": FromPressing = Amount(value); break;
            case "pocket": Pocket = Amount(value); break;
            case "patience": Patience = Whole(value); break;
            case "patienceThisRun": PatienceThisRun = Whole(value); break;
            case "patienceEver": PatienceEver = Whole(value); break;
            case "run": Run = Whole(value, 1); break;
            case "goneBack": GoneBack = Whole(value); break;
            case "inShell": InShell = Whole(value) != 0; break;
            case "walked": Walked = Whole(value) != 0; break;
            case "forgot": Forgot = Whole(value) != 0; break;
            case "seconds": Seconds = Amount(value); break;
            case "secondsThisRun": SecondsThisRun = Amount(value); break;
            case "rows": TakeList(value, Rows, rowFind); break;
            case "nodes": TakeList(value, Nodes, nodeFind); break;
            case "flowers": TakeList(value, Flowers, flowerFind); break;
            case "citations": TakeList(value, Citations, citationFind); break;
            case "counts": TakeList(value, Counts, itemFind); break;
            case "dropped": TakeList(value, Dropped, itemFind); break;
            case "claimed": TakeList(value, Claimed, itemFind); break;
            case "finds": TakeFinds(value); break;
            case "presses": Presses = Amount(value); break;
            case "pecks": Pecks = Amount(value); break;
            case "greens": Greens = Amount(value); break;
            case "opened": Opened = Amount(value); break;
            case "painted": Painted = Amount(value); break;
            case "collected": Collected = Amount(value); break;
            case "trucks": Trucks = Amount(value); break;
            case "claims": Claims = Amount(value); break;
            case "purchases": Purchases = Amount(value); break;
            case "truckIn": TruckIn = Amount(value, Balance.FirstTruck); break;
            case "sinkIn": SinkIn = Amount(value, Balance.SinkEvery); break;
            case "paintLeft": PaintLeft = Whole(value); break;
            case "pistachioLeft": PistachioLeft = Amount(value); break;
            case "visits": Visits = Whole(value); break;
            case "dryVisits": DryVisits = Whole(value); break;
            case "lastFlavour": LastFlavour = Whole(value, -1); break;
            case "offers": Offers = value; break;
            case "queued": Queued = value; break;
            case "loose": Loose = value; break;
            case "told": foreach (string key in value.Split(',')) if (key.Length > 0) Told.Add(key); break;
            default: Extra[name] = Unescape(value); break;
        }
    }

    /// <summary>Puts impossible values back into range. Called after reading.</summary>
    void Tidy()
    {
        Run = Math.Max(1, Run);
        GoneBack = Math.Max(0, GoneBack);
        Patience = Math.Max(0, Patience);
        for (int i = 0; i < Rows.Length; i++) Rows[i] = Math.Clamp(Rows[i], 0, Balance.RowCosts[i].Length);
        for (int i = 0; i < Nodes.Length; i++) Nodes[i] = Math.Clamp(Nodes[i], 0, Balance.NodeCosts[i].Length);
        for (int i = 0; i < Flowers.Length; i++) Flowers[i] = Math.Clamp(Flowers[i], 0, 2);
        for (int i = 0; i < Citations.Length; i++) Citations[i] = Math.Clamp(Citations[i], 0, 1);
        for (int i = 0; i < Content.ItemCount; i++)
        {
            Counts[i] = Math.Max(0, Counts[i]);
            Dropped[i] = Math.Max(Counts[i], Dropped[i]);
            Claimed[i] = Math.Clamp(Claimed[i], 0, 1);
        }
        PistachioLeft = Math.Min(PistachioLeft, Balance.PistachioTime);
        TruckIn = Math.Min(TruckIn, 3600);
        SinkIn = Math.Min(SinkIn, 3600);
        PaintLeft = Math.Clamp(PaintLeft, 0, 10000);
        LastFlavour = Math.Clamp(LastFlavour, -1, 2);
        Version = CurrentVersion;
    }

    // ---- writing ----

    /// <summary>The same number if it is one, 0 if it is not, and never endless.</summary>
    internal static double Clean(double v) => double.IsNaN(v) || v < 0 ? 0 : v > Most ? Most : v;

    static void Put(StringBuilder t, string name, string value) => t.Append(name).Append('=').Append(value).Append('\n');
    static void Put(StringBuilder t, string name, int value) => Put(t, name, value.ToString(CultureInfo.InvariantCulture));
    static void Put(StringBuilder t, string name, double value) => Put(t, name, Clean(value).ToString("R", CultureInfo.InvariantCulture));

    static void PutList(StringBuilder t, string name, int[] values, Func<int, string> id)
    {
        t.Append(name).Append('=');
        bool first = true;
        for (int i = 0; i < values.Length; i++)
        {
            if (values[i] == 0) continue;
            if (!first) t.Append(',');
            t.Append(id(i)).Append(':').Append(values[i].ToString(CultureInfo.InvariantCulture));
            first = false;
        }
        t.Append('\n');
    }

    void PutFinds(StringBuilder t)
    {
        t.Append("finds=");
        bool first = true;
        for (int i = 0; i < Finds.Length; i++)
        {
            if (Finds[i] <= 0) continue;
            if (!first) t.Append(',');
            t.Append(Content.Items[i].Id).Append(':').Append(Clean(Finds[i]).ToString("R", CultureInfo.InvariantCulture));
            first = false;
        }
        t.Append('\n');
    }

    static string Escape(string v) => (v ?? "").Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\r", "\\r");

    // ---- reading ----

    static string Unescape(string v)
    {
        if (v.IndexOf('\\') < 0) return v;
        var t = new StringBuilder(v.Length);
        for (int i = 0; i < v.Length; i++)
        {
            if (v[i] != '\\' || i == v.Length - 1) { t.Append(v[i]); continue; }
            i++;
            t.Append(v[i] == 'n' ? '\n' : v[i] == 'r' ? '\r' : v[i]);
        }
        return t.ToString();
    }

    internal static double Amount(string v, double fallback = 0) =>
        double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && !double.IsNaN(d) ? Clean(d) : fallback;

    internal static int Whole(string v, int fallback = 0) =>
        int.TryParse(v, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int i) ? i : fallback;

    static void TakeList(string value, int[] into, Func<string, int> find)
    {
        foreach (string pair in value.Split(','))
        {
            int cut = pair.LastIndexOf(':');
            if (cut <= 0) continue;
            int i = find(pair.Substring(0, cut));
            if (i >= 0) into[i] = Whole(pair.Substring(cut + 1));
        }
    }

    void TakeFinds(string value)
    {
        foreach (string pair in value.Split(','))
        {
            int cut = pair.LastIndexOf(':');
            if (cut <= 0) continue;
            int i = Content.Item(pair.Substring(0, cut));
            if (i >= 0) Finds[i] = Amount(pair.Substring(cut + 1));
        }
    }

    static readonly Func<int, string> rowId = i => Content.Rows[i].Id, nodeId = i => Content.Nodes[i].Id, flowerId = i => Content.Flowers[i].Id,
        citationId = i => Content.Citations[i].Id, itemId = i => Content.Items[i].Id;
    static readonly Func<string, int> rowFind = Content.Row, nodeFind = Content.Node, flowerFind = Content.Flower, citationFind = Content.Citation, itemFind = Content.Item;
}
