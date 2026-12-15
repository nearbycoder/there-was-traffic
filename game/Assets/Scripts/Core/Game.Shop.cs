using System;
using System.Collections.Generic;

namespace Traffic;

public sealed partial class Game
{
    /// <summary>All rows of Roadworks in their order. Draw the ones that are Visible.</summary>
    public IReadOnlyList<Row> Rows => rows;

    public Row Row(string id)
    {
        int i = Content.Row(id);
        return i < 0 ? null : rows[i];
    }

    public bool Buy(string rowId)
    {
        var row = Row(rowId);
        if (row == null || !row.CanBuy) return false;

        Touch();
        S.Lettuce = Save.Clean(S.Lettuce - row.Cost);
        S.Rows[row.Index]++;
        S.Purchases++;
        Now.Work(S);
        Signal = Math.Min(Signal, Now.SignalSize - 1);
        Bought?.Invoke(row);

        if (row.Level == 1 && row.Def.Id.StartsWith("lane_", StringComparison.Ordinal))
        {
            var lane = row.Def.Lane.Value;
            justOpened = lane;
            LaneOpened?.Invoke(lane);
            Tell(Content.Lanes[(int)lane].Id);
            if (lane == Lane.Stars && S.SecondsThisRun <= 120) Cite(CitationAt.Speed);
        }
        Reveal();
        return true;
    }

    int Has(int row) => S.Rows[row];

    /// <summary>When a row becomes relevant. Counted within the run, so every run unfolds again.</summary>
    bool Relevant(int row)
    {
        string id = Content.Rows[row].Id;
        switch (id)
        {
            case "wait1": return S.Collected > 0;
            case "val_bike": return Has(RowAt.Wait1) >= 2;
            case "rush1": return Has(RowAt.Wait1) >= 3;
            case "lane_road": return Has(RowAt.Rush1) >= 1;
            case "val_road": return Has(RowAt.Lanes[1]) >= 1;
            case "billboard": return Has(RowAt.Lanes[1]) >= 1 && Now.KindsFound >= 6;
            case "rush2": return Has(RowAt.Values[1]) >= 2;
            case "lane_rail": return Has(RowAt.Lanes[1]) >= 3;
            case "val_rail": return Has(RowAt.Lanes[2]) >= 1;
            case "wait2": return Has(RowAt.Lanes[2]) >= 1 && Has(RowAt.Wait1) >= 5;
            case "toll1": return Has(RowAt.Values[2]) >= 2;
            case "lane_water": return Has(RowAt.Lanes[2]) >= 3;
            case "val_water": return Has(RowAt.Lanes[3]) >= 1;
            case "rush3": return Has(RowAt.Values[3]) >= 2 && Has(RowAt.Rush2) >= 1;
            case "toll2": return Has(RowAt.Values[3]) >= 3 && Has(RowAt.Toll1) >= 1;
            case "lane_runway": return Has(RowAt.Lanes[3]) >= 3;
            case "val_runway": return Has(RowAt.Lanes[4]) >= 1;
            case "wait3": return Has(RowAt.Lanes[4]) >= 2 && Has(RowAt.Wait2) >= 2;
            case "lane_stars": return Has(RowAt.Lanes[4]) >= 3;
            case "val_stars": return Has(RowAt.Lanes[5]) >= 1;
            case "walk": return S.Nodes[NodeAt.Right] > 0 && !S.Walked;
            default: return false;
        }
    }

    /// <summary>Brings relevant rows on show while there is room. What is on show stays until it is finished.</summary>
    void Reveal()
    {
        int onShow = 0;
        for (int i = 0; i < rows.Length; i++) if (rows[i].Visible) onShow++;
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            if (row.Shown || row.Finished || !Relevant(i)) continue;
            bool always = i == RowAt.Walk || (i != RowAt.Lanes[1] && Array.IndexOf(RowAt.Lanes, i) > 0);
            if (onShow >= Balance.RowsShown && !always) continue;
            row.Shown = true;
            onShow++;
            Appeared?.Invoke(row);
        }
    }

    // ---- lost & found ----

    static int LaneOf(int item) => item / Content.ItemsPerLane;

    /// <summary>Collected this run.</summary>
    public int Count(int item) => S.Counts[item];
    /// <summary>Copies needed for a claim.</summary>
    public int Need(int item) => Balance.Need[LaneOf(item)];
    public bool CanClaim(int item) => S.Claimed[item] == 0 && S.Counts[item] >= Need(item);
    public bool IsClaimed(int item) => S.Claimed[item] > 0;
    /// <summary>Ever collected, in any run.</summary>
    public bool IsFound(int item) => S.Finds[item] > 0;
    public int ClaimWorth(int item) => Balance.ClaimPays[LaneOf(item)] + Now.ClaimExtra;
    /// <summary>Patience for finding the item for the first time ever. Paid on the spot.</summary>
    public int FindWorth(int item) => Balance.FindPays[LaneOf(item)];

    public int ClaimsReady
    {
        get
        {
            int ready = 0;
            for (int i = 0; i < Content.ItemCount; i++) if (CanClaim(i)) ready++;
            return ready;
        }
    }

    /// <summary>Returns the Patience gained, 0 if there was nothing to claim.</summary>
    public int Claim(int item)
    {
        if (InShell || item < 0 || item >= Content.ItemCount || !CanClaim(item)) return 0;
        Touch();
        int patience = ClaimWorth(item);
        S.Claimed[item] = 1;
        S.Claims++;
        GivePatience(patience);
        Claimed?.Invoke(item, patience);
        Tell("claim");
        return patience;
    }

    public int ClaimAll()
    {
        int sum = 0;
        for (int i = 0; i < Content.ItemCount; i++) sum += Claim(i);
        return sum;
    }

    void GivePatience(int patience)
    {
        S.Patience += patience;
        S.PatienceThisRun += patience;
        S.PatienceEver += patience;
    }
}
