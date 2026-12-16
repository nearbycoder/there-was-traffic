#if UNITY_EDITOR || TWT_DEV
using System.Collections;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]    // for Film, which has to find its way around the sheets

namespace Traffic;

/// <summary>For testing and for taking pictures: sets the game to any state and plays by itself.</summary>
public sealed partial class Dev : MonoBehaviour
{
    /// <summary>Pretend to be this screen: dots per inch, and whether it is a phone.</summary>
    public static float Dots = 96; public static bool Phone;
    public static Dev Me; public float Rate; public bool Opens, Collects, Buys; float beat;
    static App A => App.Me;

    public static string Play(float rate, bool opens, bool collects, bool buys) { if (!Me) Me = new GameObject("Dev").AddComponent<Dev>(); Me.Rate = rate; Me.Opens = opens; Me.Collects = collects; Me.Buys = buys; return "ok"; }

    /// <summary>Opens lanes, sets the run and fills the street.</summary>
    public static string State(int lanes, int run, int vehicles, int loose = 0, string nodes = "")
    {
        var s = A.Game.S; s.Run = run; string[] ids = { "", "lane_road", "lane_rail", "lane_water", "lane_runway", "lane_stars" };
        foreach (var n in nodes.Split(',')) { int i = Content.Node(n.Split(':')[0]); if (i >= 0) s.Nodes[i] = n.Contains(':') ? int.Parse(n.Split(':')[1]) : 1; }
        for (int i = 1; i < 6; i++) s.Rows[Content.Row(ids[i])] = i < lanes ? 3 : 0;
        s.Purchases = 9; s.Presses = Mathf.Max(60, (float)s.Presses); s.Lettuce = System.Math.Max(s.Lettuce, 1e3 * System.Math.Pow(60, lanes)); Work(); A.Street.Town.Season = Street.SeasonOf(run);
        Reveal(); if (vehicles > 0) A.Game.Gift(vehicles);
        for (int i = 0; i < loose; i++) { var q = A.Game.Queue((Lane)(i % lanes), (Side)(i / lanes % 2)); if (q.Count > 0) A.Game.Open(q[0], OpenBy.Hover); }
        return $"lanes {lanes} run {run} waiting {A.Game.Waiting} loose {A.Game.Loose.Count}";
    }

    /// <summary>Lets the game run for so many seconds at this speed, then freezes it for a picture. 0 seconds: runs on.</summary>
    public static string Run(float seconds, float speed = 1) { Play(Me ? Me.Rate : 0, Me && Me.Opens, Me && Me.Collects, Me && Me.Buys); Me.stopIn = seconds; Time.timeScale = speed; return "ok"; }
    float stopIn;
    /// <summary>Called at the start of every frame while a film is being made. See Editor/Film.cs.</summary>
    public static System.Action EachFrame;

    /// <summary>Buys WALK whatever it costs: the ending begins.</summary>
    public static string End() { var s = A.Game.S; s.Nodes[Content.Node("right")] = 1; s.Walked = false; s.Rows[Content.Row("walk")] = 1; Work(); A.Street.Show.Finale.Begin(); return A.Game.CanWalk.ToString(); }

    /// <summary>Puts up the signs that go with the state.</summary>
    public static void Reveal() { Work(); foreach (var m in typeof(Game).GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)) if (m.Name == "Reveal") m.Invoke(A.Game, new object[m.GetParameters().Length]); }
    static void Work() => typeof(Stats).GetMethod("Work", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(A.Game.Now, new object[] { A.Game.S });

    /// <summary>In a test build (scripting symbol TWT_DEV) the web page gives the orders, for example SendMessage('Dev', 'Do', 'state 6 9 12 4 carpool:1').</summary>
    public void Do(string order)
    {
        var w = order.Split(' '); float N(int i, float otherwise = 0) => i < w.Length && float.TryParse(w[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : otherwise; var s = A.Game.S;
        switch (w[0])
        {
            case "state": State((int)N(1), (int)N(2), (int)N(3), (int)N(4), w.Length > 5 ? w[5] : ""); break;
            case "play": Play(N(1), N(2) > 0, N(3) > 0, N(4) > 0); break;
            case "run": Run(N(1), N(2, 1)); break;
            case "end": End(); break;
            case "lettuce": s.Lettuce = N(1); break;
            case "patience": s.Patience = (int)N(1); break;
            case "close": A.Board.Close(); break;
            case "thumbs": Thumbs(order[7..]); break;
            case "report": Debug.Log($"[report] {{\"presses\":{s.Presses},\"opened\":{s.Opened},\"collected\":{s.Collected},\"lettuce\":{s.Lettuce.ToString("R", System.Globalization.CultureInfo.InvariantCulture)},\"bought\":{s.Purchases},\"run\":{s.Run},\"patience\":{s.Patience},\"waiting\":{A.Game.Waiting},\"loose\":{A.Game.Loose.Count},\"signal\":{A.Game.Signal},\"lanes\":{A.Street.LanesOpen},\"sheet\":\"{A.Board.Open?.GetType().Name}\"}}"); break;
            case "show": A.Board.Show(w[1] switch { "shell" => new ShellSheet(), "lost" => new LostSheet(), "flowers" => new FlowerSheet(), "citations" => new TicketSheet(), "back" => new BackSheet(), _ => new SettingsSheet() }); break;
        }
    }
#if TWT_DEV && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Here() => Play(0, false, false, false);
#endif

    void Update()
    {
        EachFrame?.Invoke();
        if (stopIn > 0 && (stopIn -= Time.deltaTime) <= 0) Time.timeScale = 0;
        if (A == null || A.Game == null) return; var g = A.Game;
        beat += Time.deltaTime * Rate; while (beat > 1) { beat -= 1; g.Press(PressBy.Hand); }
        if (Opens && g.Waiting > 6 && Feel.Chance(Time.deltaTime * 5)) for (int l = 0; l < 6; l++) { var q = g.Queue((Lane)l, (Side)Feel.Rnd(2)); if (q.Count > 0) { g.Open(q[Feel.Rnd(Mathf.Min(3, q.Count))], OpenBy.Tap); break; } }
        if (Collects && g.Loose.Count > 5 && Feel.Chance(Time.deltaTime * 8)) g.Collect(g.Loose[Feel.Rnd(g.Loose.Count)]);
        if (Buys) foreach (var r in g.Rows) if (r.CanBuy && r.Def.Id != "walk") { g.Buy(r.Def.Id); break; }
    }
}
#endif
