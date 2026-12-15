namespace Traffic;

/// <summary>
/// All numbers of the game. Tuned with tools/sim; docs/Pacing.md says what to watch before changing one.
/// Lists by level start with the value at level 0. Cost lists start with the price of the first level.
/// </summary>
public static class Balance
{
    const double K = 1e3, M = 1e6, B = 1e9, T = 1e12, Qa = 1e15;

    // ---- pressing ----

    /// <summary>Useful presses a second in the long run. Short bursts may go over it, but never above 15 in one second.</summary>
    public const double PressesPerSecond = 12, PressBurst = 3;
    /// <summary>What holding the button should do.</summary>
    public const double HoldRate = 8;

    /// <summary>Presses per green light, by all wait levels bought together.</summary>
    public static readonly int[] Signal = { 30, 27, 25, 23, 22, 21, 20, 19, 18 };

    public static readonly double[] Lucky = { 0, .10, .20 };
    public static readonly double[] Stomp = { 0, .02, .04 };
    public const int StompPower = 4, HeavyStompPower = 8;

    /// <summary>The wave fades slowly: one finger has to leave the button to open and collect, and should find most of it again.</summary>
    public const double WavePerPress = 1 / 30.0, WaveGrace = 2.5, WaveFade = 45;
    /// <summary>Charge from which presses count double, and triple if the second level is owned.</summary>
    public const double WaveTwo = .25, WaveThree = .5;

    public const int CactusEvery = 100, CactusPower = 25;

    /// <summary>
    /// Pecks a second of all pigeons together, by their number: next to a hand on the button, and once it has been left alone for PeckAfter seconds.
    /// The second list keeps one finger on a phone, which has to leave the button to open and collect, close to two hands on a desk.
    /// Tapping still beats leaving it to them, because a hand at work also keeps the Green Wave up.
    /// </summary>
    public static readonly double[] PeckBeside = { 0, 2.2, 3.2, 4.1, 5 }, PeckAlone = { 0, 4.5, 7, 9, 13 };
    public const double PeckAfter = .25;
    public static readonly double[] Coffee = { 1, 1.15, 1.3 };

    /// <summary>What a press pays, by toll level. Never less than TollShare of an average item, so it keeps up later on.</summary>
    public static readonly double[] Toll = { 0, 5 * K, 6 * M };
    public static readonly double[] TollShare = { 0, .05, .12 };
    /// <summary>The Toll Pass makes the fixed part far bigger, which is a flying start, and the share a little.</summary>
    public static readonly double[] TollPass = { 1, 20, 400 }, TollPassShare = { 1, 1.5, 2 };

    // ---- traffic ----

    public static readonly double[][] Traffic =
    {
        new double[] { 100 },
        new double[] { 0, 50, 75, 100, 125, 145 },
        new double[] { 0, 60, 90, 120, 150, 180 },
        new double[] { 0, 75, 110, 150, 190, 230 },
        new double[] { 0, 95, 140, 190, 240, 290 },
        new double[] { 0, 90, 160, 230, 310, 400 },
    };
    public static readonly double[] Scenic = { 0, 25, 30, 40, 50, 60 };

    /// <summary>Queues never get longer than this; newcomers climb on top.</summary>
    public const int QueueLimit = 12, CarpoolLimit = 3, MaxStack = 60;
    /// <summary>Carpool: what every further vehicle of a stack adds to the worth of all its cargo, and where that ends.</summary>
    public const double CarpoolBonus = .08, CarpoolMost = 1;

    public static readonly double[] Tail = { 0, .15, .22 };
    public static readonly double[] Paint = { 0, .12, .20, .30 };
    public const double PaintWorth = 3;
    public static readonly double[] Bender = { 0, .20, .35 };
    public const int Idling = 8;

    /// <summary>Seconds between sinkholes, how long one is open, and between two swallowed vehicles.</summary>
    public const double SinkEvery = 26, SinkOpen = 4, SinkGulp = .5, SinkWorth = 10;

    // ---- helpers ----

    public static readonly double[] Reach = { 1, 1.5, 2.1, 2.8 };
    public static readonly double[] Mole = { 0, 1.5, 3 };      // vehicles opened a second
    public const double Sweeper = 4;  // pieces of cargo collected a second

    // ---- worth ----

    /// <summary>Lettuce for one item, by value level.</summary>
    public static readonly double[][] Worth =
    {
        new double[] { 10, 15, 22, 34, 51, 76, 110, 170 },
        new double[] { 48, 72, 110, 160, 240, 360, 550, 820 },
        new double[] { 900, 1.6 * K, 2.8 * K, 4.8 * K, 8.4 * K, 15 * K, 26 * K, 45 * K },
        new double[] { 30 * K, 57 * K, 110 * K, 210 * K, 390 * K, 740 * K, 1.4 * M, 2.7 * M },
        new double[] { 1.7 * M, 3.6 * M, 7.5 * M, 16 * M, 33 * M, 69 * M, 150 * M, 310 * M },
        new double[] { 1.2 * B, 3.2 * B, 8.7 * B, 24 * B, 64 * B, 170 * B, 460 * B, 1.3 * T },
    };
    public static readonly double[] Billboard = { 0, .06, .12, .25 };
    public const double FirstWhorl = 3, SecondWhorl = 2;
    public const double CitationWorth = .02;

    // ---- prices: one list per row, in the order of Content.Rows ----

    public static readonly double[][] RowCosts =
    {
        /* wait1       */ new double[] { 8, 14, 23, 39, 65 },
        /* rush1       */ new double[] { 55 },
        /* val_bike    */ new double[] { 30, 120, 480, 1.9 * K, 7.7 * K, 31 * K, 120 * K },
        /* lane_road   */ new double[] { 85, 410, 2 * K, 9.4 * K, 45 * K },
        /* val_road    */ new double[] { 450, 1.5 * K, 5.2 * K, 18 * K, 60 * K, 200 * K, 700 * K },
        /* billboard   */ new double[] { 2 * K, 2 * M, 600 * B },
        /* rush2       */ new double[] { 8 * K },
        /* lane_rail   */ new double[] { 70 * K, 290 * K, 1.2 * M, 5.2 * M, 22 * M },
        /* val_rail    */ new double[] { 70 * K, 180 * K, 470 * K, 1.2 * M, 3.2 * M, 8.3 * M, 22 * M },
        /* wait2       */ new double[] { 400 * K, 3.2 * M },
        /* toll1       */ new double[] { 400 * K },
        /* lane_water  */ new double[] { 6 * M, 25 * M, 110 * M, 440 * M, 1.9 * B },
        /* val_water   */ new double[] { 8 * M, 23 * M, 67 * M, 200 * M, 570 * M, 1.6 * B, 4.8 * B },
        /* rush3       */ new double[] { 600 * M },
        /* toll2       */ new double[] { 20 * B },
        /* lane_runway */ new double[] { 1.2 * B, 4.8 * B, 19 * B, 77 * B, 310 * B },
        /* val_runway  */ new double[] { 2 * B, 6.4 * B, 20 * B, 66 * B, 210 * B, 670 * B, 2.1 * T },
        /* wait3       */ new double[] { 100 * B },
        /* lane_stars  */ new double[] { 700 * B, 2.8 * T, 11 * T, 45 * T, 180 * T },
        /* val_stars   */ new double[] { 750 * B, 3.4 * T, 15 * T, 68 * T, 310 * T, 1.4 * Qa, 6.2 * Qa },
        /* walk        */ new double[] { 100 * Qa },
    };

    /// <summary>Rows on show at the same time. Lanes and WALK may go one over it.</summary>
    public const int RowsShown = 6;

    // ---- patience: by lane ----

    /// <summary>Copies of one item for a claim, and the Patience it pays.</summary>
    public static readonly int[] Need = { 10, 10, 18, 26, 32, 35 };
    public static readonly int[] ClaimPays = { 1, 3, 11, 20, 32, 50 };
    /// <summary>For the first find ever. The first two lanes pay nothing, so that Patience makes its entrance with the first claim.</summary>
    public static readonly int[] FindPays = { 0, 0, 2, 5, 9, 12 };

    /// <summary>
    /// Luck decides which items of a lane come first, but not how long the last one takes: an item that has fallen behind the average
    /// of the other four by more than UnluckySlack (a part of that average, plus one) gets likelier by Unlucky for every missing copy.
    /// </summary>
    public const double UnluckySlack = .25, Unlucky = .5;

    /// <summary>
    /// When Otto pats his shell. How far somebody is shows in the Patience of all runs before this one (StageFrom), because slow players take more runs
    /// for the same way. What he has gathered in this run against Enough, plus twice the time against Usual, has to make 3: a quick player is asked a little
    /// sooner with more Patience, a slow one later with less, but never with less than LeastEnough. Whoever goes back with too little has a long way ahead.
    /// It is only a hint; going back is allowed from 1 Patience.
    /// </summary>
    public static readonly int[] StageFrom = { 0, 10, 40, 100, 260, 560, 1100 };
    public static readonly int[] Enough = { 15, 40, 80, 200, 370, 650, 600 };
    public static readonly double[] Usual = { 400, 440, 440, 540, 540, 500, 100 };
    public const double LeastEnough = .75, MostEnough = 1.2;

    // ---- the Shell: one list per node, in the order of Content.Nodes ----

    public static readonly int[][] NodeCosts =
    {
        /* whorl1        */ new[] { 1 },
        /* look          */ new[] { 3 },
        /* pigeon1       */ new[] { 2 },
        /* lucky         */ new[] { 3, 16 },
        /* tail          */ new[] { 3, 10 },
        /* scenic_road   */ new[] { 4 },
        /* reach         */ new[] { 6, 28, 130 },
        /* paint         */ new[] { 8 },
        /* idle          */ new[] { 5 },
        /* wave          */ new[] { 14, 110 },
        /* cart          */ new[] { 15 },
        /* whorl2        */ new[] { 45 },
        /* glove         */ new[] { 130 },
        /* pigeon2       */ new[] { 14 },
        /* scenic_rail   */ new[] { 16 },
        /* paint2        */ new[] { 24, 75 },
        /* mole          */ new[] { 35, 70 },
        /* coffee        */ new[] { 30, 65 },
        /* cart2         */ new[] { 25, 60 },
        /* sweep         */ new[] { 45 },
        /* scenic_water  */ new[] { 28 },
        /* foot          */ new[] { 50, 110 },
        /* pigeon3       */ new[] { 50 },
        /* scenic_runway */ new[] { 60 },
        /* toll          */ new[] { 90, 140 },
        /* carpool       */ new[] { 75 },
        /* bender        */ new[] { 80, 150 },
        /* scenic_stars  */ new[] { 90 },
        /* foot2         */ new[] { 160 },
        /* pigeon4       */ new[] { 75 },
        /* sink          */ new[] { 300 },
        /* right         */ new[] { 850 },
    };

    public const double Glove = .10;

    // ---- street life ----

    public const double FirstTruck = 160, TruckEvery = 85, TruckStays = 14;
    public const double PistachioTime = 10, VanillaSeconds = 20;
    /// <summary>Vanilla is never worth less than this many average items, so it is welcome early in a run as well.</summary>
    public const double VanillaLeast = 3;
    public const int StrawberryVehicles = 12;

    /// <summary>The first visit is free. After that each is dearer than the last, up to a ceiling.</summary>
    public const double FlowerFirst = 40 * K, FlowerGrowth = 4, FlowerMost = 100 * T;
    public static readonly double[] FlowerDiscount = { 1, .75, .5 };
    public const int FewestPetals = 5, MostPetals = 12;
    /// <summary>How readily a flower turns up on the cart: missing, owned, in full bloom.</summary>
    public static readonly double[] OfferWeight = { 1, 1, .25 };

    /// <summary>What visit number n + 1 costs after n visits, before Mabel's discount: two digits, so it fits on her sign.</summary>
    public static double FlowerPrice(int visits)
    {
        double price = System.Math.Min(FlowerMost, FlowerFirst * System.Math.Pow(FlowerGrowth, visits - 1));
        double unit = System.Math.Pow(10, System.Math.Floor(System.Math.Log10(price)) - 1);
        return System.Math.Round(price / unit) * unit;
    }

    // flowers: plain, full bloom
    public const double DaisyCargo = .10, LaneFlowerCargo = .15, SunflowerTruck = .20, RoseStomp = .02, ForgetMeNotKeep = .02,
        DandelionTail = .03, FlytrapPeck = .10, PlasticFade = .15, BluebellBender = .02;
    public const int LavenderClaim = 1;

    /// <summary>The longest stretch one Tick takes in, e.g. after the app was asleep.</summary>
    public const double LongestTick = 5;
}
