namespace Traffic.Sim;

/// <summary>
/// What lies between the rules and the hands: vehicles need time to drive up, queues to close ranks, cargo to land,
/// and only the front of a queue is on the screen. Stands in for the world of the real game.
/// </summary>
public sealed class Street
{
    const double DriveUp = 1.0, MoveUp = .2, Land = .7;
    const int Crowded = 70;                     // piles on the road from which equal ones are put together

    readonly Game game;
    readonly int slots;
    double sweeper;

    sealed class Ready { public double At; }

    public Street(Game game, int slots)
    {
        this.game = game;
        this.slots = slots;
        game.Arrived += (v, cause) => v.View = new Ready { At = game.Clock + DriveUp };
        game.Opened += (v, by, cargo) =>
        {
            for (int i = 0; i < cargo.Count; i++) cargo[i].View = new Ready { At = game.Clock + Land };
            var queue = game.Queue(v.Lane, v.Side);
            for (int i = 0; i < queue.Count; i++)
                if (queue[i].View is Ready r && r.At < game.Clock + MoveUp) r.At = game.Clock + MoveUp;
        };
    }

    public void Tick(double dt)
    {
        if (game.Loose.Count > Crowded) PutTogether();
        if (!game.Now.Sweeper) return;
        sweeper = System.Math.Min(1, sweeper + game.Now.SweeperSpeed * dt);
        if (sweeper < 1) return;
        var c = NextCargo();
        if (c == null) return;
        sweeper -= 1;
        game.Collect(c);
    }

    /// <summary>Vehicles in sight that stand still and can be opened.</summary>
    public int InReach()
    {
        int n = 0;
        for (int lane = 0; lane < Content.LaneCount; lane++)
            for (int side = 0; side < 2; side++)
            {
                var queue = game.Queue((Lane)lane, (Side)side);
                for (int i = 0; i < queue.Count && i < slots; i++) if (((Ready)queue[i].View).At <= game.Clock) n++;
            }
        return n;
    }

    /// <summary>Tapping one by one: the newest lanes first, that is where the good things are.</summary>
    public Vehicle BestVehicle()
    {
        for (int lane = Content.LaneCount - 1; lane >= 0; lane--)
            if (ReadyIn(lane) is Vehicle v) return v;
        return null;
    }

    /// <summary>Dragging: the hand runs up and down the crossing and takes what stands in its way.</summary>
    public Vehicle NextVehicle()
    {
        for (int tries = 0; tries < Content.LaneCount * 2; tries++)
        {
            if (ReadyIn(at) is Vehicle v && left-- > 0) return v;
            if (at + way < 0 || at + way >= Content.LaneCount) way = -way; else at += way;
            left = slots * 2;
        }
        return null;
    }

    int at, way = 1, left;

    Vehicle ReadyIn(int lane)
    {
        for (int side = 0; side < 2; side++)
        {
            var queue = game.Queue((Lane)lane, (Side)side);
            for (int i = 0; i < queue.Count && i < slots; i++) if (((Ready)queue[i].View).At <= game.Clock) return queue[i];
        }
        return null;
    }

    public Cargo NextCargo()
    {
        for (int i = 0; i < game.Loose.Count; i++) if (((Ready)game.Loose[i].View).At <= game.Clock) return game.Loose[i];
        return null;
    }

    /// <summary>Piles that have landed, counted up to a limit.</summary>
    public int Landed(int limit)
    {
        int n = 0;
        for (int i = 0; i < game.Loose.Count && n < limit; i++) if (((Ready)game.Loose[i].View).At <= game.Clock) n++;
        return n;
    }

    void PutTogether()
    {
        for (int i = 0; i < game.Loose.Count; i++)
            for (int j = game.Loose.Count - 1; j > i; j--)
                if (game.Loose[i].Item == game.Loose[j].Item) { game.Merge(game.Loose[i], game.Loose[j]); if (game.Loose.Count <= Crowded * 2 / 3) return; }
    }
}
