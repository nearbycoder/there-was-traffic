namespace Traffic.Sim;

/// <summary>
/// After the credits, for somebody who wants everything and knows what is missing: the other citations, and every flower in full bloom.
/// Same hands as before, but no more shopping, reading and dawdling.
/// </summary>
public static class Afterwards
{
    const double Frame = 1 / 60.0;

    /// <summary>Seconds until nothing is missing, or the limit.</summary>
    public static double Finish(Style style, Game game, Street street, double limit)
    {
        double start = game.Clock, handFree = game.Clock + 2, pressing = 0;
        var taste = new Taste(game, new Rng(1), 0);
        while (game.Clock - start < limit)
        {
            bool flowers = !game.Cart.SoldOut, citations = false;
            for (int i = 0; i < Content.Citations.Length; i++) citations |= !game.HasCitation(i);
            if (!flowers && !citations) return game.Clock - start;

            game.Tick(Frame);
            street.Tick(Frame);
            if (game.Clock < handFree) continue;

            if (game.Truck != null && Missing(game, "c_ice")) { game.CatchTruck(); handFree = game.Clock + style.Switch + .4; continue; }
            if (flowers && game.Cart.CanVisit)
            {
                game.VisitCart();
                game.PickFlower(taste.ChooseFlower(true));
                handFree = game.Clock + 5.5;
                continue;
            }
            if (Missing(game, "c_idle")) continue;                          // the hard one: do nothing

            bool press = Missing(game, "c_wave") || Missing(game, "c_jam") || Missing(game, "c_press3");
            if (Missing(game, "c_stack") && Stack(game) is Vehicle tower) { game.Open(tower, OpenBy.Tap); handFree = game.Clock + 1 / style.TapRate; continue; }
            if (press || street.InReach() == 0)
            {
                game.Press(PressBy.Hand);
                pressing += 1;
                handFree = game.Clock + 1 / style.PressRate + (pressing % 30 == 0 ? style.Rest : 0);
                continue;
            }
            if (Missing(game, "c_litter") || street.NextCargo() == null) { game.Open(street.BestVehicle(), OpenBy.Tap); handFree = game.Clock + 1 / style.TapRate; continue; }
            game.Collect(street.NextCargo());
            handFree = game.Clock + 1 / style.SweepRate;
        }
        return limit;
    }

    static bool Missing(Game game, string citation) => !game.HasCitation(Content.Citation(citation));

    static Vehicle Stack(Game game)
    {
        for (int lane = 0; lane < Content.LaneCount; lane++)
            for (int side = 0; side < 2; side++)
                foreach (var v in game.Queue((Lane)lane, (Side)side)) if (v.Stack >= 5) return v;
        return null;
    }
}
