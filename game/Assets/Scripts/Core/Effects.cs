using System;

namespace Traffic;

/// <summary>The short before and after texts on shop rows and nodes.</summary>
static class Effects
{
    public static string Of(Row row, Save s, Stats now, bool next)
    {
        int level = row.Level + (next ? 1 : 0);
        string id = row.Def.Id;

        if (row.Def.Lane is Lane lane)
        {
            int l = (int)lane;
            if (id[0] == 'v') return Num.Short(now.WorthAt(l, level)) + " each";
            if (level == 0) return "closed";
            if (row.Level == 0) return "open";
            double own = now.Traffic(lane) - Balance.Traffic[l][row.Level] + Balance.Traffic[l][level];
            return Num.Percent(Math.Round(own / (now.TrafficTotal - now.Traffic(lane) + own), 2)) + " of traffic";
        }

        switch (id)
        {
            case "wait1": case "wait2": case "wait3":
                int waits = s.Rows[RowAt.Wait1] + s.Rows[RowAt.Wait2] + s.Rows[RowAt.Wait3] + (next ? 1 : 0);
                return Balance.Signal[Math.Min(waits, Balance.Signal.Length - 1)] + " presses";
            case "rush1": case "rush2": case "rush3":
                int vehicles = now.VehiclesPerGreen + (next ? 1 : 0);
                return vehicles == 1 ? "1 vehicle" : vehicles + " vehicles";
            case "billboard": return "+" + Num.Percent(Balance.Billboard[level]) + " per item";
            case "toll1": case "toll2": return Num.Short(next ? now.TollAt(id == "toll1" ? 1 : 2, s.Nodes[NodeAt.Toll]) : now.TollPerPress) + " a press";
            case "walk": return level == 0 ? "WAIT" : "WALK";
            default: return "";
        }
    }

    public static string Of(Node node, bool next)
    {
        int level = node.Level + (next ? 1 : 0);
        switch (node.Def.Id)
        {
            case "whorl1": return "cargo " + Num.Times(level == 0 ? 1 : Balance.FirstWhorl);
            case "whorl2": return "cargo " + Num.Times(level == 0 ? 1 : Balance.SecondWhorl);
            case "look": return level == 0 ? "one by one" : "in passing";
            case "tail": return Num.Percent(Balance.Tail[level]) + " chance";
            case "lucky": return Num.Percent(Balance.Lucky[level]) + " chance";
            case "paint": return Num.Percent(Balance.Paint[level]) + " splashed";
            case "paint2": return Num.Percent(Balance.Paint[1 + level]) + " splashed";
            case "scenic_road": case "scenic_rail": case "scenic_water": case "scenic_runway": case "scenic_stars":
                return "+" + Num.Short(level == 0 ? 0 : Balance.Scenic[(int)node.Def.Lane.Value]) + " traffic";
            case "pigeon1": case "pigeon2": case "pigeon3": case "pigeon4":
                int pigeons = node.Def.Id[6] - '1' + level;
                return pigeons == 1 ? "1 pigeon" : pigeons + " pigeons";
            case "coffee": return Num.Percent(Balance.Coffee[level]) + " speed";
            case "reach": return Num.Percent(Balance.Reach[level]) + " reach";
            case "cart": return level == 0 ? "no flowers" : "flowers";
            case "cart2": return level == 0 ? "full price" : Num.Percent(1 - Balance.FlowerDiscount[level]) + " off";
            case "wave": return "up to " + Num.Times(1 + level);
            case "foot": return Num.Percent(Balance.Stomp[level]) + " chance";
            case "foot2": return "stomps " + Num.Times(level == 0 ? Balance.StompPower : Balance.HeavyStompPower);
            case "sweep": return level == 0 ? "by hand" : "by itself";
            case "mole": return level == 0 ? "no mole" : Balance.Mole[level].ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " a second";
            case "toll": return level == 0 ? "no booth" : Num.Short(Balance.Toll[1] * Balance.TollPass[level]) + " a press";    // what he starts with
            case "glove": return "keep " + Num.Percent(level * Balance.Glove);
            case "idle": return (level == 0 ? "0" : Balance.Idling.ToString(System.Globalization.CultureInfo.InvariantCulture)) + " waiting";
            case "carpool": return level == 0 ? "side by side" : "stacked";
            case "bender": return Num.Percent(Balance.Bender[level]) + " chance";
            case "sink": return level == 0 ? "no hole" : "cargo " + Num.Times(Balance.SinkWorth);
            case "right": return level == 0 ? "WAIT" : "WALK";
            default: return "";
        }
    }
}
