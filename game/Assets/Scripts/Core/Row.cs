namespace Traffic;

/// <summary>One line of Roadworks. Read only; buy with Game.Buy.</summary>
public sealed class Row
{
    readonly Game game;

    internal bool Shown;                                // has appeared this run

    public int Index { get; }
    public RowDef Def { get; }
    public int Level => game.S.Rows[Index];
    public int Max => Balance.RowCosts[Index].Length;
    public bool Finished => Level >= Max;
    /// <summary>Price of the next level, 0 when finished.</summary>
    public double Cost => Finished ? 0 : Balance.RowCosts[Index][Level];
    public bool Visible => Shown && !Finished;
    public bool CanBuy => Visible && !game.InShell && !game.Walking && game.S.Lettuce >= Cost;
    /// <summary>Short effect text: what it does at this level, and at the next one.</summary>
    public string Now => Effects.Of(this, game.S, game.Now, false);
    public string Next => Finished ? "" : Effects.Of(this, game.S, game.Now, true);

    internal Row(Game game, int index) { this.game = game; Index = index; Def = Content.Rows[index]; }
}

/// <summary>One node of the Shell. Read only; buy with Game.Grow.</summary>
public sealed class Node
{
    readonly Game game;

    public int Index { get; }                           // also its place on the spiral, 0 in the centre
    public NodeDef Def { get; }
    public int Level => game.S.Nodes[Index];
    public int Max => Balance.NodeCosts[Index].Length;
    public bool Finished => Level >= Max;
    /// <summary>Patience for the next level, 0 when full.</summary>
    public int Cost => Finished ? 0 : Balance.NodeCosts[Index][Level];
    public NodeState State => Finished ? NodeState.Full : Level > 0 ? NodeState.Open : game.Reachable(Index) ? NodeState.Seen : NodeState.Hidden;
    public bool CanGrow => !Finished && State != NodeState.Hidden && game.S.Patience >= Cost;
    public string Now => Effects.Of(this, false);
    public string Next => Finished ? "" : Effects.Of(this, true);

    internal Node(Game game, int index) { this.game = game; Index = index; Def = Content.Nodes[index]; }
}
