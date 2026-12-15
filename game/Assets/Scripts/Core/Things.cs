using System.Collections.Generic;

namespace Traffic;

public enum Lane { Bike, Road, Rail, Water, Runway, Stars }

/// <summary>The left queue faces right, and the other way round.</summary>
public enum Side { Left, Right }

public enum PressBy { Hand, Pigeon }
public enum OpenBy { Tap, Hover, Mole, Bender }
public enum Cause { Green, Tailgater, Sinkhole, Idling, Gift }
public enum Flavour { Pistachio, Strawberry, Vanilla }

/// <summary>
/// Hidden: no neighbour is owned yet, do not draw it.
/// Seen: visible and for sale, nothing of it owned.
/// Open: at least one level owned, more to come.
/// Full: every level owned.
/// </summary>
public enum NodeState { Hidden, Seen, Open, Full }

public sealed class Vehicle
{
    public int Id;
    public Lane Lane;
    public int Kind;                // 0..2, see Content.Vehicles
    public int Driver;              // index into Content.Drivers
    public Side Side;
    public int Stack = 1;           // how many are standing on top of each other, this one included
    public bool Painted, Sunk, Opened;
    public object View;             // belongs to the world

    internal bool Queued;
    internal int Added;             // climbed on since the last Stacked event
}

public sealed class Cargo
{
    public int Id;
    public int Item;                // 0..29, see Content.Items
    public int Count = 1;
    public double Worth;            // for the whole pile
    public bool Painted, Sunk, Taken;
    public object View;             // belongs to the world

    internal int Slot;              // its place in Game.Loose
}

public struct PressInfo
{
    public PressBy By;
    public int Amount;              // signal steps after all bonuses. 0: the press came too fast and did nothing
    public bool Stomp, Lucky, Green;
    public double Toll;
    public int Greens;              // how many green lights this press set off
    public int Pigeon;              // which pigeon it was, 0..3
}

public sealed class IceCream
{
    public Flavour Flavour;
    public double TimeLeft;         // seconds until it has left the screen
    public double Time;             // seconds it needs for the whole crossing
}

/// <summary>One of the three flowers on Mabel's cart. An odd number of petals means full bloom.</summary>
public struct Offer
{
    public int Flower;              // index into Content.Flowers
    public int Petals;
    public bool Bloom => (Petals & 1) == 1;
}

public struct FlowerResult
{
    public int Flower;
    public int Petals;
    public bool Bloom;              // she loves him
    public bool New;                // was not in the bouquet before
    public bool Better;             // was there already and is in full bloom now
}

/// <summary>Mabel's flower cart. Pay with Game.VisitCart, then choose with Game.PickFlower.</summary>
public sealed class Cart
{
    readonly Game game;
    internal readonly List<Offer> offers = new List<Offer>(3);

    internal Cart(Game game) { this.game = game; }

    public int Visits => game.S.Visits;
    public bool FreeVisit => Visits == 0;
    /// <summary>Lettuce for the next visit, 0 for the free one.</summary>
    public double Price => FreeVisit ? 0 : Balance.FlowerPrice(Visits) * game.Now.FlowerPrice;
    /// <summary>The bouquet is complete, all of it in full bloom.</summary>
    public bool SoldOut
    {
        get
        {
            for (int i = 0; i < game.S.Flowers.Length; i++) if (game.S.Flowers[i] < 2) return false;
            return true;
        }
    }
    public bool CanVisit => !game.InShell && !game.Walking && offers.Count == 0 && game.S.Lettuce >= Price && !SoldOut;
    /// <summary>Empty unless a visit is paid and no flower is picked yet.</summary>
    public IReadOnlyList<Offer> Offers => offers;
}
