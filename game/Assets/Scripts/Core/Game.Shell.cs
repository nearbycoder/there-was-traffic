using System;
using System.Collections.Generic;

namespace Traffic;

public sealed partial class Game
{
    /// <summary>All nodes, from the centre of the spiral to its mouth. Draw the ones that are not Hidden.</summary>
    public IReadOnlyList<Node> Nodes => nodes;

    public Node Node(string id)
    {
        int i = Content.Node(id);
        return i < 0 ? null : nodes[i];
    }

    /// <summary>At least 1 Patience gained this run.</summary>
    public bool CanGoBack => !InShell && !Walking && (S.PatienceThisRun > 0 || ClaimsReady > 0);

    /// <summary>He has patted his shell: enough came together in this run for a good visit. Only a hint.</summary>
    public bool ShouldGoBack => S.Forgot && CanGoBack;

    /// <summary>Lettuce he will have in his pocket when he sets off again.</summary>
    public double Kept => Math.Floor((InShell ? S.Pocket : S.Lettuce) * Now.Keep);

    /// <summary>How far he is, 0 to 6, by the Patience of all runs before this one: slow players take more runs for the same way.</summary>
    internal int Stage
    {
        get
        {
            int stage = Balance.StageFrom.Length - 1;
            while (stage > 0 && S.PatienceEver - S.PatienceThisRun < Balance.StageFrom[stage]) stage--;
            return stage;
        }
    }

    void CheckForgotten()
    {
        if (S.Forgot || S.PatienceThisRun == 0) return;
        int stage = Stage;
        double gathered = S.PatienceThisRun / (double)Balance.Enough[stage];
        bool enough = gathered >= Balance.LeastEnough && Math.Min(gathered, Balance.MostEnough) + 2 * S.SecondsThisRun / Balance.Usual[stage] >= 3;
        if (!enough && !AllClaimed()) return;
        S.Forgot = true;
        Tell("back1");
        PattedShell?.Invoke();
    }

    bool AllClaimed()
    {
        for (int i = 0; i < Content.ItemCount; i++) if (S.Claimed[i] == 0) return false;
        return true;
    }

    /// <summary>Ends the run. Claims that are ready are claimed on the way out.</summary>
    public void GoBack()
    {
        if (!CanGoBack) return;
        ClaimAll();
        Touch();
        S.GoneBack++;
        S.Run++;
        S.InShell = true;
        S.Pocket = S.Lettuce;
        S.Lettuce = 0;
        S.PistachioLeft = 0;
        S.PaintLeft = 0;
        Income = 0;
        ClearStreet();
        if (Truck != null) { Truck = null; S.TruckIn = Balance.TruckEvery * .5; }
        for (int i = 0; i < S.Rows.Length; i++) { S.Rows[i] = 0; rows[i].Shown = false; }
        Array.Clear(S.Counts, 0, S.Counts.Length);
        Array.Clear(S.Dropped, 0, S.Dropped.Length);
        Array.Clear(S.Claimed, 0, S.Claimed.Length);
        Now.PressFactor = 1;
        Now.Work(S);
        WentBack?.Invoke();
        if (S.GoneBack <= 9) Tell("back" + S.GoneBack.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>Starts the next run.</summary>
    public void SetOff()
    {
        if (!InShell) return;
        Touch();
        S.Lettuce = Kept;
        S.Pocket = 0;
        S.InShell = false;
        S.Forgot = false;
        S.SecondsThisRun = S.EarnedThisRun = 0;
        S.BestThisRun = S.Lettuce;
        S.PatienceThisRun = 0;
        if (S.Nodes[NodeAt.Toll] > 0) S.Rows[RowAt.Toll1] = 1;
        Now.Work(S);
        Reveal();
        SetOffAgain?.Invoke();
        for (int i = 0; i < Now.Idling; i++) Arrive(Lane.Bike, Cause.Idling);
        ReportStacks();
    }

    /// <summary>The root is always in sight, everything else as soon as a neighbour nearer to the centre is owned. The last node waits for all others.</summary>
    internal bool Reachable(int node)
    {
        if (node == NodeAt.Right)
        {
            for (int i = 0; i < nodes.Length; i++) if (i != node && !nodes[i].Finished) return false;
            return true;
        }
        var parents = Content.Nodes[node].Parents;
        if (parents.Length == 0) return true;
        for (int i = 0; i < parents.Length; i++) if (S.Nodes[Content.Node(parents[i])] > 0) return true;
        return false;
    }

    /// <summary>Allowed at any time, takes effect at once.</summary>
    public bool Grow(string nodeId)
    {
        var node = Node(nodeId);
        if (node == null || !node.CanGrow) return false;
        Touch();
        S.Patience -= node.Cost;
        S.Nodes[node.Index]++;
        if (node.Index == NodeAt.Toll && !InShell && S.Rows[RowAt.Toll1] == 0) S.Rows[RowAt.Toll1] = 1;
        Now.Work(S);
        Grown?.Invoke(node);
        if (!InShell) Reveal();
        if (node.Index == NodeAt.Right) Tell("walk");
        return true;
    }
}
