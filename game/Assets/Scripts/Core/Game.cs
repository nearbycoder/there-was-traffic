using System;
using System.Collections.Generic;

namespace Traffic;

/// <summary>
/// All rules of the game. The world and the interface call the methods, listen to the events and never change a number themselves.
/// Events are raised from inside the call that causes them. Do not call Open from inside Opened.
/// After loading a save the street may already hold vehicles and cargo: look at Queue and Loose once at the start. Cargo that has no View by the
/// first Tick is picked up for him.
/// </summary>
public sealed partial class Game
{
    readonly Rng rng;
    readonly Row[] rows = new Row[Content.Rows.Length];
    readonly Node[] nodes = new Node[Content.Nodes.Length];
    double tokens = Balance.PressBurst, untouched, waveHeld;

    /// <summary>The seed only matters for a new save. A loaded one goes on with its own numbers.</summary>
    public Game(Save save, ulong seed)
    {
        S = save ?? new Save();
        S.BeforeWriting = PackStreet;
        rng = new Rng(S.Rng != 0 ? S.Rng : new Rng(seed).Next() | 1);

        for (int i = 0; i < queues.Length; i++) queues[i] = new List<Vehicle>(Balance.QueueLimit);
        for (int i = 0; i < rows.Length; i++) rows[i] = new Row(this, i);
        for (int i = 0; i < nodes.Length; i++) nodes[i] = new Node(this, i);
        for (int i = 0; i < peck.Length; i++) peck[i] = i / (double)peck.Length;

        cart = new Cart(this);
        Now.PressFactor = S.PistachioLeft > 0 ? 2 : 1;
        Now.Work(S);
        Reveal();
        UnpackStreet();
        UnpackOffers();
    }

    /// <summary>Everything that is saved. S.ToText() always includes the street as it is right now.</summary>
    public Save S { get; }
    public Stats Now { get; } = new Stats();
    /// <summary>Seconds played in this session.</summary>
    public double Clock { get; private set; }
    /// <summary>Lettuce a second, smoothed over the last minute or so.</summary>
    public double Income { get; private set; }

    public bool InShell => S.InShell;
    /// <summary>WALK is bought and he is on his way: the closing scene. The street stands still until FinishWalk.</summary>
    public bool CanWalk => S.Rows[RowAt.Walk] > 0 && !S.Walked;
    public bool Walked => S.Walked;
    internal bool Walking => CanWalk;

    public event Action<PressInfo> Pressed;                 // presses that count, before their vehicles arrive
    public event Action<Vehicle, Cause> Arrived;            // once per vehicle
    public event Action<Vehicle, int> Stacked;              // so many newcomers climbed onto a vehicle that was already waiting
    public event Action<Vehicle, OpenBy, IReadOnlyList<Cargo>> Opened;  // the vehicle has already left its queue. The list is only valid during the call
    public event Action<Cargo, double> Collected;
    public event Action<int> Found;                         // first time ever this item is collected. FindWorth says how much Patience that paid
    public event Action<int> ClaimReady;
    public event Action<int, int> Claimed;                  // item, patience
    public event Action<Row> Bought;
    public event Action<Row> Appeared;                      // a row is on show that was not there before
    public event Action<Lane> LaneOpened;
    public event Action<Node> Grown;
    public event Action<string> CitationEarned;
    public event Action<string> Story;                      // message key, see Content.Messages
    public event Action<Lane> SinkholeOpened;
    public event Action<Vehicle> Swallowed;                 // gone for good; it comes back as a new vehicle with Cause.Sinkhole
    public event Action SinkholeClosed;
    public event Action<IceCream> TruckCame;
    public event Action<IceCream, double> TruckCaught;      // the number: seconds, painted vehicles or lettuce, by flavour
    public event Action TruckLeft;
    public event Action<FlowerResult> FlowerPicked;
    public event Action PattedShell;                        // he has forgotten something: a good moment to go back
    public event Action WentBack;
    public event Action SetOffAgain;

    public void Tick(double dt)
    {
        if (!(dt > 0)) return;
        if (leftovers) PickUpLeftovers();
        dt = Math.Min(dt, Balance.LongestTick);
        while (dt > 0)
        {
            double step = Math.Min(dt, .1);
            Step(step);
            dt -= step;
        }
    }

    void Step(double dt)
    {
        Clock += dt;
        S.Seconds += dt;
        tokens = Math.Min(Balance.PressBurst, tokens + Balance.PressesPerSecond * dt);
        Tell("start");
        CheckCitations();
        if (InShell || Walking) return;

        S.SecondsThisRun += dt;
        untouched += dt;
        Income -= Income * dt / IncomeMemory;

        StepWave(dt);
        StepPigeons(dt);
        StepMole(dt);
        StepSinkhole(dt);
        StepTruck(dt);
        CheckForgotten();
    }

    /// <summary>The player did something.</summary>
    void Touch() => untouched = 0;

    const double IncomeMemory = 45;

    void Earn(double lettuce)
    {
        lettuce = Save.Clean(lettuce);
        S.Lettuce = Save.Clean(S.Lettuce + lettuce);
        S.EarnedEver = Save.Clean(S.EarnedEver + lettuce);
        S.EarnedThisRun = Save.Clean(S.EarnedThisRun + lettuce);
        if (S.Lettuce > S.Best) S.Best = S.Lettuce;
        if (S.Lettuce > S.BestThisRun) S.BestThisRun = S.Lettuce;
        Income = Save.Clean(Income + lettuce / IncomeMemory);
    }

    void Tell(string key)
    {
        if (S.Told.Contains(key)) return;
        S.Told.Add(key);
        Story?.Invoke(key);
    }

    /// <summary>Place in Content.Lessons of the line that helps right now, -1 once the first upgrade is bought or nothing is to be said.</summary>
    public int Lesson
    {
        get
        {
            if (S.Run > 1 || S.Purchases > 0) return -1;
            if (S.Presses == 0) return 0;
            if (S.Presses < 4) return 1;
            if (S.Greens == 0) return 2;
            if (S.Opened == 0) return 3;
            if (S.Collected == 0) return 4;
            return S.Lettuce >= rows[0].Cost ? 5 : -1;
        }
    }

    // ---- citations ----

    public bool HasCitation(int index) => S.Citations[index] > 0;

    void Cite(int index)
    {
        if (S.Citations[index] > 0) return;
        S.Citations[index] = 1;
        Now.Work(S);
        CitationEarned?.Invoke(Content.Citations[index].Id);
    }

    void CheckCitations()
    {
        double pressed = S.Presses + S.Pecks;           // the pigeons are his accomplices. By hand alone the last one would take a thumb far too long
        if (pressed >= 100) Cite(CitationAt.Press1);
        if (pressed >= 1000) Cite(CitationAt.Press2);
        if (pressed >= 10000) Cite(CitationAt.Press3);
        if (S.Opened >= 100) Cite(CitationAt.Open1);
        if (S.Opened >= 2000) Cite(CitationAt.Open2);
        if (S.GoneBack >= 1) Cite(CitationAt.Back1);
        if (S.GoneBack >= 5) Cite(CitationAt.Back2);
        if (S.Painted >= 50) Cite(CitationAt.Paint);
        if (S.Trucks >= 10) Cite(CitationAt.Ice);
        if (S.FromPressing >= 1e9) Cite(CitationAt.Toll);
        if (S.Best >= 1e15) Cite(CitationAt.Lettuce);
        if (Now.Pigeons >= 4) Cite(CitationAt.Pigeon);
        if (Waiting >= 40) Cite(CitationAt.Jam);
        if (looseCount >= 30) Cite(CitationAt.Litter);
        if (untouched >= 60) Cite(CitationAt.Idle);
        if (waveHeld >= 20) Cite(CitationAt.Wave);

        if (S.Citations[CitationAt.Book] == 0)
        {
            int kinds = 0;
            for (int i = 0; i < Content.ItemCount; i++) if (S.Finds[i] > 0) kinds++;
            if (kinds == Content.ItemCount) Cite(CitationAt.Book);
        }
        if (S.Citations[CitationAt.Bouquet] == 0 || S.Citations[CitationAt.Bloom] == 0)
        {
            int owned = 0, bloom = 0;
            for (int i = 0; i < S.Flowers.Length; i++) { if (S.Flowers[i] > 0) owned++; if (S.Flowers[i] > 1) bloom++; }
            if (bloom >= 3) Cite(CitationAt.Bloom);
            if (owned == S.Flowers.Length) Cite(CitationAt.Bouquet);
        }
    }

    // ---- the ending ----

    /// <summary>He is across. Free play goes on from here.</summary>
    public void FinishWalk()
    {
        if (!CanWalk) return;
        S.Walked = true;
        Reveal();
        Cite(CitationAt.Walk);
        Tell("after");
    }
}
