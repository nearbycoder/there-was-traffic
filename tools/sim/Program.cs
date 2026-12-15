using System;
using System.Globalization;

namespace Traffic.Sim;

/// <summary>
/// report [games] [person]    plays that many games per person and prints medians and worst cases
/// diary person game          tells one of these games from start to credits
/// test [name]                runs the tests of game/Assets/Tests/Core, or those with this in their name
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string Argument(int i) => i < args.Length ? args[i] : null;
        switch (Argument(0) ?? "report")
        {
            case "report":
                Report.Print(int.Parse(Argument(1) ?? "20"), Argument(2));
                return 0;
            case "diary":
                var style = Array.Find(Style.All, s => s.Name.Equals(Argument(1) ?? "Thumb", StringComparison.OrdinalIgnoreCase));
                if (style == null) break;
                foreach (string line in Play.Run(style, int.Parse(Argument(2) ?? "1"), diary: true).Log.Diary) Console.WriteLine(line);
                return 0;
            case "test":
                return Tests.Run(Argument(1)) > 0 ? 1 : 0;
        }
        Console.WriteLine("report [games] [person] | diary person game | test [name]   with person one of " + string.Join(", ", Array.ConvertAll(Style.All, s => s.Name)));
        return 2;
    }
}
