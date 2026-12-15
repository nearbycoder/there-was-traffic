namespace Traffic.Sim;

/// <summary>How somebody plays. Rates are per second, spans are seconds.</summary>
public sealed class Style
{
    public string Name, About;

    // pressing
    public double PressRate;
    public bool OwnHand;                        // presses with a hand of its own while the other one opens and sweeps
    public double ShopPressing;                 // part of the rate kept up while in the shop
    public double BurstLow = 4, BurstHigh = 8, Rest = .6;       // presses in bursts with a short rest between them; Rest 0: never rests

    // opening and collecting
    public int Slots;                           // vehicles in sight per side and lane
    public double TapRate = 4, HoverRate = 7, SweepRate;
    public double Switch = .3;                  // moving between the button and the street

    // looking around
    public double ShopLow = 25, ShopHigh = 40, ShopStayLow = 4, ShopStayHigh = 8;
    public double ReadItem = 1.5, ReadRow = 2, ReadLane = 3;
    public double ShellLow = 25, ShellHigh = 45;
    public double ClaimDelay = 8, ClaimForgets = .2;            // seconds until a claim is noticed, and the chance that it takes far longer
    public double SeesTruck = .75;
    public double SpendsEarly = .5;             // chance to look into the Shell in the middle of a run after a claim
    public double CountsPetals = .75;
    public double Sloppiness = .5;              // spread of the errors when judging what to buy

    public static readonly Style Thumb = new Style
    {
        Name = "Thumb", About = "one finger on a phone, 5.5 presses a second in bursts, has to take turns",
        PressRate = 5.5, Slots = 2, SweepRate = 8,
    };

    public static readonly Style Desk = new Style
    {
        Name = "Desk", About = "Space at 7 a second, the mouse opens and sweeps at the same time",
        PressRate = 7, OwnHand = true, ShopPressing = .5, Slots = 5, SweepRate = 12, HoverRate = 8, Rest = .5, BurstLow = 6, BurstHigh = 12,
    };

    public static readonly Style Holder = new Style
    {
        Name = "Holder", About = "one finger on a phone, holds the button (8 a second), has to take turns",
        PressRate = Balance.HoldRate, Rest = 0, Slots = 2, SweepRate = 8,
    };

    public static readonly Style Slow = new Style
    {
        Name = "Slow", About = "one finger on a phone, 3 presses a second, looks at the shop every 60 to 90 seconds",
        PressRate = 3, Slots = 2, SweepRate = 8, ShopLow = 60, ShopHigh = 90,
    };

    public static readonly Style Clumsy = new Style
    {
        Name = "Clumsy", About = "as slow as Slow, with slow hands on top, and notices little",
        PressRate = 3, Rest = .9, Slots = 2, TapRate = 3.2, HoverRate = 5.5, SweepRate = 6.5, Switch = .4,
        ShopLow = 55, ShopHigh = 85, ShopStayLow = 5, ShopStayHigh = 9, ReadItem = 2, ReadRow = 2.5, ReadLane = 4, ShellLow = 35, ShellHigh = 55,
        ClaimDelay = 15, ClaimForgets = .3, SeesTruck = .4, SpendsEarly = .35, CountsPetals = .4, Sloppiness = .9,
    };

    public static readonly Style Clicker = new Style
    {
        Name = "Clicker", About = "like Desk, but a machine presses 40 times a second without a break",
        PressRate = 40, OwnHand = true, ShopPressing = 1, Rest = 0, Slots = 5, SweepRate = 12, HoverRate = 8,
    };

    public static readonly Style[] All = { Thumb, Desk, Holder, Slow, Clumsy, Clicker };
}
