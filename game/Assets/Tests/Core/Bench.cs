using System;
using System.Collections.Generic;

namespace Traffic.Tests;

/// <summary>Shortcuts to put a game into a certain state. These tests also run without Unity: see tools/sim.</summary>
static class Bench
{
    public const double Frame = 1 / 60.0;

    /// <summary>A game whose save was changed before it started. Cargo in it counts as drawn, so it stays on the road.</summary>
    public static Game Start(Action<Save> change = null, ulong seed = 1)
    {
        var save = new Save();
        change?.Invoke(save);
        var game = new Game(save, seed);
        foreach (var c in game.Loose) c.View = "drawn";
        return game;
    }

    /// <summary>The same game after closing and opening the app.</summary>
    public static Game Reload(this Game game) => new Game(Save.FromText(game.S.ToText()), 999);

    // ---- setting up a save ----

    public static void Own(this Save s, string node, int level = 1) => s.Nodes[Known(Content.Node(node), node)] = level;
    public static void Build(this Save s, string row, int level = 1) => s.Rows[Known(Content.Row(row), row)] = level;
    public static void Give(this Save s, string flower, int level = 1) => s.Flowers[Known(Content.Flower(flower), flower)] = level;

    static int Known(int index, string id) => index >= 0 ? index : throw new ArgumentException("there is no " + id);

    public static string LaneRow(Lane lane) => "lane_" + Content.Lanes[(int)lane].Id;
    public static string ValueRow(Lane lane) => "val_" + Content.Lanes[(int)lane].Id;

    /// <summary>Opens the Highway, the Railway and so on up to this one.</summary>
    public static void OpenLanes(this Save s, Lane last, int level = 1) { for (int lane = 1; lane <= (int)last; lane++) s.Build(LaneRow((Lane)lane), level); }

    public static void OwnAllNodes(this Save s, bool right = true)
    {
        foreach (var node in Content.Nodes) if (right || node.Id != "right") s.Own(node.Id, Balance.NodeCosts[Content.Node(node.Id)].Length);
    }

    public static void BuildEverything(this Save s)
    {
        foreach (var row in Content.Rows) if (row.Id != "walk") s.Build(row.Id, Balance.RowCosts[Content.Row(row.Id)].Length);
    }

    // ---- playing ----

    public static void Wait(this Game game, double seconds) { for (int i = (int)Math.Ceiling(seconds / Frame - 1e-6); i > 0; i--) game.Tick(Frame); }

    /// <summary>Presses at a steady rate. Time passes after each press.</summary>
    public static void Press(this Game game, int times, double perSecond = 8)
    {
        for (int i = 0; i < times; i++) { game.Press(PressBy.Hand); game.Tick(1 / perSecond); }
    }

    public static IEnumerable<IReadOnlyList<Vehicle>> Queues(this Game game)
    {
        for (int lane = 0; lane < Content.LaneCount; lane++) { yield return game.Queue((Lane)lane, Side.Left); yield return game.Queue((Lane)lane, Side.Right); }
    }

    /// <summary>The first in a queue, looking through the lanes from this one on. Null if nobody waits.</summary>
    public static Vehicle AnyVehicle(this Game game, int from = 0)
    {
        for (int i = 0; i < Content.LaneCount * 2; i++)
        {
            var queue = game.Queue((Lane)((from + i / 2) % Content.LaneCount), (Side)(i % 2));
            if (queue.Count > 0) return queue[0];
        }
        return null;
    }

    /// <summary>Opens whatever waits, tailgaters included. Returns the number of vehicles, stacks counted in full.</summary>
    public static int OpenAll(this Game game, int most = 10000)
    {
        double before = game.S.Opened;
        while (game.S.Opened - before < most && game.AnyVehicle() is Vehicle v && game.Open(v, OpenBy.Tap)) { }
        return (int)(game.S.Opened - before);
    }

    public static double CollectAll(this Game game)
    {
        double sum = 0;
        while (game.Loose.Count > 0) sum += game.Collect(game.Loose[game.Loose.Count - 1]);
        return sum;
    }

    /// <summary>Gives him Patience earned in this run, so that he can go back.</summary>
    public static void Earn(this Game game, int patience) { game.S.Patience += patience; game.S.PatienceThisRun += patience; game.S.PatienceEver += patience; }

    /// <summary>Goes back and sets off again.</summary>
    public static void NextRun(this Game game)
    {
        if (!game.CanGoBack) game.Earn(1);
        game.GoBack();
        game.SetOff();
    }

    /// <summary>With money without end, buys everything on show again and again until this row is on show.</summary>
    public static Row Unveil(this Game game, string row)
    {
        var wanted = game.Row(row);
        for (int turn = 0; turn < 200 && !wanted.Visible; turn++)
        {
            game.S.Lettuce = 1e30;
            foreach (var other in game.Rows) if (other.Visible && other != wanted && other.Def.Id != "walk") game.Buy(other.Def.Id);
        }
        return wanted;
    }

    /// <summary>What the world does when too much lies on the road: puts equal piles together.</summary>
    public static void TidyUp(this Game game, int most = 70)
    {
        for (int i = 0; i < game.Loose.Count && game.Loose.Count > most; i++)
            for (int j = game.Loose.Count - 1; j > i && game.Loose.Count > most; j--)
                if (game.Loose[i].Item == game.Loose[j].Item) game.Merge(game.Loose[i], game.Loose[j]);
    }
}

/// <summary>Plays the whole game: quick hands, sees everything, buys the cheapest thing first. For tests that need a game far along.</summary>
sealed class Robot
{
    const double Beat = .1;

    public readonly Game Game;
    int beats;

    public Robot(Game game) { Game = game; }

    public void Play(double seconds) { for (double t = 0; t < seconds; t += Beat) Step(); }

    /// <summary>Plays until WALK is bought. Returns the seconds it took, or -1 if it takes longer than that.</summary>
    public double PlayToTheEnd(double most)
    {
        double start = Game.Clock;
        while (Game.Clock - start < most) { Step(); if (Game.CanWalk) return Game.Clock - start; }
        return -1;
    }

    /// <summary>A tenth of a second: one press, one vehicle, up to three pieces of cargo, and every five seconds a look at everything else.</summary>
    public void Step()
    {
        Game.Tick(Beat);
        if (Game.CanWalk) return;
        if (Game.InShell) { while (GrowCheapest()) { } Game.SetOff(); return; }

        Game.Press(PressBy.Hand);
        if (Newest() is Vehicle v) Game.Open(v, OpenBy.Tap);
        for (int i = 0; i < 3 && Game.Loose.Count > 0; i++) Game.Collect(Game.Loose[Game.Loose.Count - 1]);
        Game.TidyUp();
        if (++beats % 50 != 0) return;

        Game.CatchTruck();
        Game.ClaimAll();
        while (BuyCheapest()) { }
        if (Game.Cart != null && Game.Cart.CanVisit && Game.Cart.Price < Game.S.Lettuce * .3) { Game.VisitCart(); Game.PickFlower(beats / 50 % 3); }
        if (Game.ShouldGoBack && Game.S.Nodes[Content.Node("right")] == 0) Game.GoBack();
    }

    Vehicle Newest()
    {
        for (int lane = Content.LaneCount - 1; lane >= 0; lane--)
            for (int side = 0; side < 2; side++)
            {
                var queue = Game.Queue((Lane)lane, (Side)side);
                if (queue.Count > 0) return queue[0];
            }
        return null;
    }

    bool BuyCheapest()
    {
        Row best = null;
        foreach (var row in Game.Rows) if (row.CanBuy && (best == null || row.Cost < best.Cost)) best = row;
        return best != null && Game.Buy(best.Def.Id);
    }

    bool GrowCheapest()
    {
        Node best = null;
        foreach (var node in Game.Nodes) if (node.CanGrow && (best == null || node.Cost < best.Cost)) best = node;
        return best != null && Game.Grow(best.Def.Id);
    }
}
