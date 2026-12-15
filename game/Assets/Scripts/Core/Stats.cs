using System;

namespace Traffic;

/// <summary>Numbers worked out from upgrades, nodes, flowers, citations and buffs. Game keeps them up to date.</summary>
public sealed class Stats
{
    // pressing
    public int SignalSize { get; private set; }
    public int VehiclesPerGreen { get; private set; }
    public double LuckyChance { get; private set; }
    public double StompChance { get; private set; }
    public int StompPower { get; private set; }
    public int WaveMost { get; private set; }               // 1 without Green Wave, then 2, then 3
    public double WaveFade { get; private set; }            // seconds from full to empty
    public int CactusPower { get; private set; }            // 0: no cactus
    public double PressFactor { get; internal set; } = 1;   // 2 while Pistachio lasts
    public double TollPerPress { get; private set; }

    // helpers
    public int Pigeons { get; private set; }
    public double PeckBeside { get; private set; }          // pecks a second of all pigeons together while a hand is pressing
    public double PeckAlone { get; private set; }           // and while nobody is
    public double MoleRate { get; private set; }            // vehicles a second, 0: no mole
    public bool Sweeper { get; private set; }
    public double SweeperSpeed { get; private set; }        // pieces of cargo a second it should manage
    public bool HoverOpens { get; private set; }
    public double Reach { get; private set; }               // 1 normal, up to 2.8

    // traffic
    public double TailChance { get; private set; }
    public double BenderChance { get; private set; }
    public double PaintChance { get; private set; }
    public bool Sinkhole { get; private set; }
    public bool Carpool { get; private set; }
    public int QueueLimit { get; private set; }             // longer queues stack
    public int Idling { get; private set; }                 // vehicles waiting at the start of a run

    // worth
    public double Cargo { get; private set; }               // factor on all cargo: whorls, billboard, flowers, citations
    public double Keep { get; private set; }                // share of the lettuce kept when going back
    public int ClaimExtra { get; private set; }             // more Patience per claim
    public double TruckEvery { get; private set; }          // seconds between ice cream trucks
    public double FlowerPrice { get; private set; }         // factor on Mabel's prices
    public int KindsFound { get; private set; }             // different items collected this run

    readonly double[] traffic = new double[Content.LaneCount];
    readonly double[] worth = new double[Content.LaneCount];
    readonly double[] own = new double[Content.LaneCount];      // factor of the lane's own flower
    internal double TrafficTotal { get; private set; }

    public bool IsOpen(Lane lane) => traffic[(int)lane] > 0;
    public double Traffic(Lane lane) => traffic[(int)lane];
    /// <summary>Part of all traffic, 0..1.</summary>
    public double Share(Lane lane) => traffic[(int)lane] / TrafficTotal;
    /// <summary>Lettuce for one item of this lane, without paint, sinkhole or carpool.</summary>
    public double Worth(Lane lane) => worth[(int)lane];
    /// <summary>The same at another value level.</summary>
    internal double WorthAt(int lane, int level) => Math.Max(1, Math.Round(Balance.Worth[lane][level] * Cargo * own[lane]));
    /// <summary>Lettuce for an average item of the present traffic.</summary>
    public double MeanWorth { get; private set; }

    public static Stats From(Save s)
    {
        var stats = new Stats();
        stats.Work(s);
        return stats;
    }

    internal void Work(Save s)
    {
        int waits = s.Rows[RowAt.Wait1] + s.Rows[RowAt.Wait2] + s.Rows[RowAt.Wait3];
        SignalSize = Balance.Signal[Math.Min(waits, Balance.Signal.Length - 1)];
        VehiclesPerGreen = 1 + s.Rows[RowAt.Rush1] + s.Rows[RowAt.Rush2] + s.Rows[RowAt.Rush3];

        LuckyChance = Balance.Lucky[s.Nodes[NodeAt.Lucky]];
        StompChance = Balance.Stomp[s.Nodes[NodeAt.Foot]];
        if (StompChance > 0) StompChance += Balance.RoseStomp * s.Flowers[FlowerAt.Rose];
        StompPower = s.Nodes[NodeAt.Foot2] > 0 ? Balance.HeavyStompPower : Balance.StompPower;
        WaveMost = 1 + s.Nodes[NodeAt.Wave];
        WaveFade = Balance.WaveFade / (1 - Balance.PlasticFade * s.Flowers[FlowerAt.Plastic]);
        CactusPower = Balance.CactusPower * s.Flowers[FlowerAt.Cactus];

        Pigeons = s.Nodes[NodeAt.Pigeon1] + s.Nodes[NodeAt.Pigeon2] + s.Nodes[NodeAt.Pigeon3] + s.Nodes[NodeAt.Pigeon4];
        double eager = Balance.Coffee[s.Nodes[NodeAt.Coffee]] * (1 + Balance.FlytrapPeck * s.Flowers[FlowerAt.Flytrap]);
        PeckBeside = Balance.PeckBeside[Pigeons] * eager;
        PeckAlone = Balance.PeckAlone[Pigeons] * eager;
        MoleRate = Balance.Mole[s.Nodes[NodeAt.Mole]];
        Sweeper = s.Nodes[NodeAt.Sweep] > 0;
        SweeperSpeed = Sweeper ? Balance.Sweeper : 0;
        HoverOpens = s.Nodes[NodeAt.Look] > 0;
        Reach = Balance.Reach[s.Nodes[NodeAt.Reach]];

        TailChance = Balance.Tail[s.Nodes[NodeAt.Tail]];
        if (TailChance > 0) TailChance += Balance.DandelionTail * s.Flowers[FlowerAt.Dandelion];
        BenderChance = Balance.Bender[s.Nodes[NodeAt.Bender]];
        if (BenderChance > 0) BenderChance += Balance.BluebellBender * s.Flowers[FlowerAt.Bluebell];
        PaintChance = Balance.Paint[s.Nodes[NodeAt.Paint] + s.Nodes[NodeAt.Paint2]];
        Sinkhole = s.Nodes[NodeAt.Sink] > 0;
        Carpool = s.Nodes[NodeAt.Carpool] > 0;
        QueueLimit = Carpool ? Balance.CarpoolLimit : Balance.QueueLimit;
        Idling = s.Nodes[NodeAt.Idle] > 0 ? Balance.Idling : 0;

        Keep = s.Nodes[NodeAt.Glove] > 0 ? Balance.Glove + Balance.ForgetMeNotKeep * s.Flowers[FlowerAt.ForgetMeNot] : 0;
        ClaimExtra = Balance.LavenderClaim * s.Flowers[FlowerAt.Lavender];
        TruckEvery = Balance.TruckEvery / (1 + Balance.SunflowerTruck * s.Flowers[FlowerAt.Sunflower]);
        FlowerPrice = Balance.FlowerDiscount[s.Nodes[NodeAt.Cart2]];

        KindsFound = 0;
        for (int i = 0; i < Content.ItemCount; i++) if (s.Counts[i] > 0) KindsFound++;

        double extra = Balance.DaisyCargo * (s.Flowers[FlowerAt.Daisy] + s.Flowers[FlowerAt.Broccoli]);
        for (int i = 0; i < s.Citations.Length; i++) extra += Balance.CitationWorth * s.Citations[i];
        Cargo = (s.Nodes[NodeAt.Whorl1] > 0 ? Balance.FirstWhorl : 1) * (s.Nodes[NodeAt.Whorl2] > 0 ? Balance.SecondWhorl : 1)
            * (1 + Balance.Billboard[s.Rows[RowAt.Billboard]] * KindsFound) * (1 + extra);

        TrafficTotal = 0;
        double sum = 0;
        for (int lane = 0; lane < Content.LaneCount; lane++)
        {
            int open = lane == 0 ? 0 : s.Rows[RowAt.Lanes[lane]];
            traffic[lane] = Balance.Traffic[lane][open];
            if (lane > 0 && open > 0 && s.Nodes[NodeAt.Scenic[lane]] > 0) traffic[lane] += Balance.Scenic[lane];

            int flower = lane == (int)Lane.Road ? FlowerAt.Tulip : lane == (int)Lane.Rail ? FlowerAt.Cauliflower : lane == (int)Lane.Water ? FlowerAt.WaterLily : -1;
            own[lane] = flower < 0 ? 1 : 1 + Balance.LaneFlowerCargo * s.Flowers[flower];
            worth[lane] = WorthAt(lane, s.Rows[RowAt.Values[lane]]);

            TrafficTotal += traffic[lane];
            sum += traffic[lane] * worth[lane];
        }
        MeanWorth = sum / TrafficTotal;

        TollPerPress = TollAt(s.Rows[RowAt.Toll2] > 0 ? 2 : s.Rows[RowAt.Toll1] > 0 ? 1 : 0, s.Nodes[NodeAt.Toll]);
    }

    /// <summary>What a press would pay at this level of toll booth and Toll Pass.</summary>
    internal double TollAt(int toll, int pass) =>
        Math.Round(Math.Max(Balance.Toll[toll] * Balance.TollPass[pass], Balance.TollShare[toll] * Balance.TollPassShare[pass] * MeanWorth));
}
