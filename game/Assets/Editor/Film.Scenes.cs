using System.Collections;
using Traffic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>The scenes of the trailer. Each prepares the street before its first yield, and is filmed from there on.</summary>
public static partial class Film
{
    /// <summary>No music (it is laid under the finished film), no old news, and the shop only when the scene is about it.</summary>
    static void Quiet(bool shop = false)
    {
        for (int i = 0; i < Content.ItemCount; i++) if (G.S.Finds[i] == 0) G.S.Finds[i] = 1;
        for (int i = 0; i < G.S.Citations.Length; i++) G.S.Citations[i] = 1; foreach (var key in Content.Messages.Keys) G.S.Told.Add(key);
        Music.Volume = 0; A.Settings.ShopFolded = !shop; typeof(Shop).GetMethod("Lay", Any).Invoke(B.Shop, null); B.Shop.Root.style.visibility = shop ? Visibility.Visible : Visibility.Hidden;
        B.Guide.Root.style.visibility = Visibility.Hidden; B.Close(); B.Toasts.Clear(); Gone();
    }
    /// <summary>Whatever the last scene was: he is out on the street again and the picture is open.</summary>
    static void Outside()
    {
        if (G.InShell) G.SetOff(); void Set(string field, object value) => typeof(Show).GetField(field, Any).SetValue(S.Show, value);
        Set("act", System.Enum.ToObject(typeof(Show).GetNestedType("Act", Any), 0)); Set("iris", 99f); Set("irisGoal", 99f); S.Otto.Tucked = S.Otto.Roll = 0; B.Close();
    }
    static void Caption(string name, string line = "", float stay = 2.2f, string frame = "fr_sign", string icon = null) => B.Toasts.Sign(icon, name, line, frame, stay);
    static Vector2 Corner(float x, float y) => new(x * UnityEngine.Screen.width, y * UnityEngine.Screen.height);

    /// <summary>Takes the name of the game away, to let it drop in again.</summary>
    static void Title(float age) { var f = typeof(Hud).GetField("titleAge", Any); f.SetValue(B.Hud, age); var t = (VisualElement)typeof(Hud).GetField("title", Any).GetValue(B.Hud); t.RemoveFromClassList("in"); }

    static T Part<T>(object o, string field) => (T)o.GetType().GetField(field, Any).GetValue(o);
    static void Call(object o, string method, params object[] with) => o.GetType().GetMethod(method, Any, null, System.Array.ConvertAll(with, w => w.GetType()), null).Invoke(o, with);

    /// <summary>A new game. The name is up, a hand comes in and presses.</summary>
    static IEnumerator Opening()
    {
        Music.Volume = 0; B.Guide.Root.style.visibility = Visibility.Hidden; Title(-1.15f); Gone(); yield return null;
        yield return Rest(2.6f); Person(Corner(1.02f, .10f)); yield return Go(Px(S.Button.Dome), .75f); yield return Rest(.25f); yield return Press(3, .30f); yield return Press(9, .14f); yield return Rest(.2f);
    }

    // ---- the trailer, in the order of its scenes. All times are beats ---------------------------

    /// <summary>He stands at the crossing. A hand comes in and presses, first on the beat, then twice as fast.</summary>
    static IEnumerator Late()
    {
        Music.Volume = 0; B.Guide.Root.style.visibility = Visibility.Hidden; Nameless(); Gone(); yield return null;
        yield return Until(2.2f); Person(Corner(1.02f, .10f)); yield return Go(Px(S.Button.Dome), 1.0f); for (float b = 4; b < 8; b++) yield return Hit(b); for (float b = 8; b < 12; b += .5f) yield return Hit(b, .06f); yield return Until(12.5f);
    }
    static void Nameless() => ((VisualElement)typeof(Hud).GetField("title", Any).GetValue(B.Hud)).style.visibility = Visibility.Hidden;

    /// <summary>The first lane: it turns green on the second bar, two drivers get a fright, everything is picked up, and it goes on.</summary>
    static IEnumerator First()
    {
        Dev.State(1, 1, 0); Quiet(); G.S.Lettuce = 0; B.Hud.Root.Q(className: "knobs").style.visibility = Visibility.Hidden; Person(Px(S.Button.Dome)); while (G.Signal < G.Now.SignalSize - 9) G.Press(PressBy.Pigeon); yield return null;
        for (float b = 0; b <= 4; b += .5f) yield return Hit(b, .06f); yield return Until(6); yield return Open(1, .30f); yield return Until(7); yield return Open(1, .30f); yield return Until(8.2f); yield return Sweep(.6f, .2f);
        yield return Go(Px(S.Button.Dome), .35f); for (float b = 10; b <= 12; b += .5f) yield return Hit(b, .06f); yield return Until(12.5f);
    }

    /// <summary>Signs from Roadworks, one on every beat.</summary>
    static IEnumerator Shopping()
    {
        Dev.State(2, 1, 12, 4); G.S.Collected = 1; Dev.Reveal(); Quiet(true); G.S.Lettuce = 9000; Person(Corner(.52f, .42f)); Dev.Play(6, true, true, false); yield return null; var signs = Part<System.Collections.IList>(B.Shop, "signs"); float beat = 2;
        for (int i = 0; i < 4; i++, beat += i == 1 ? 2 : 1)
        {
            yield return Until(beat - .85f); if (i >= signs.Count) break; var sign = signs[i]; yield return Go(Px(Part<VisualElement>(sign, "Price")), i == 0 ? .42f : .26f); yield return Until(beat); down = true; Put(); G.S.Lettuce = 9000; Call(B.Shop, "Buy", sign); for (float t = 0; t < .07f; t += Time.deltaTime) yield return null; down = false; Put();
        }
        yield return Until(8.5f);
    }

    /// <summary>A new lane rolls out on the second beat, with its own sign. ahead: how close to green the light is already.</summary>
    static IEnumerator Lane(int lane, int waiting, int loose, int ahead = 0)
    {
        Dev.State(lane, Mathf.Max(1, lane - 1), waiting, loose); G.S.Rows[Content.Row("wait1")] = 5; G.S.Rows[Content.Row("rush1")] = 1; Dev.Reveal(); Quiet(); var row = G.Rows[Content.Row("lane_" + Content.Lanes[lane].Id)]; G.S.Lettuce = row.Cost * 1.37; for (int i = 0; i < ahead; i++) G.Press(PressBy.Pigeon); Dev.Play(5, true, true, false); yield return null;
        yield return Until(.05f); G.Buy(row.Def.Id); if (ahead == 0) { yield return Until(8.5f); yield break; }
        var arrive = typeof(Game).GetMethod("Arrive", Any, null, new[] { typeof(Traffic.Lane), typeof(Side), typeof(Cause) }, null); // The first to come take the new lane, whatever chance had in mind.
        for (int i = 0; i < 5; i++) { yield return Until(3.5f + i * .7f); arrive.Invoke(G, new object[] { (Traffic.Lane)lane, i % 2 == 0 ? Side.Right : Side.Left, Cause.Green }); }
        yield return Until(8.5f);
    }
    static IEnumerator Highway() => Lane(1, 4, 2);
    static IEnumerator Railway() => Lane(2, 8, 3);
    static IEnumerator Waterway() => Lane(3, 10, 4);
    static IEnumerator Runway() => Lane(4, 12, 4);
    static IEnumerator MilkyWay() => Lane(5, 14, 5, 8);

    /// <summary>Six lanes, everything at once. The hand sweeps one lane in half a bar.</summary>
    static IEnumerator Mayhem()
    {
        foreach (var rush in new[] { "rush1", "rush2" }) G.S.Rows[Content.Row(rush)] = 1; Dev.State(6, 8, 46, 10, "look:1,reach:1,carpool:1,paint:1,paint2:1,pigeon1:1,pigeon2:1,pigeon3:1,pigeon4:1,bender:2,tail:2,sweep:1,mole:2,cart:1,coffee:2,wave:2"); Quiet(); Person(Corner(.2f, .5f)); Dev.Play(14, false, false, false); yield return null; float beat = 0;
        for (int k = 0; k < 4; k++) for (int l = 5; l >= 0; l--, beat++) { yield return Until(beat); float y = S.Town.Y(l) + .6f; bool right = (k + l) % 2 == 0; yield return Go(Px(new Vector2(S.View.Right * (right ? .8f : -.8f), y)), Beat * .86f); }
        yield return Until(24.5f);
    }

    /// <summary>He has forgotten something: home, and the Shell grows on every beat.</summary>
    static IEnumerator Home()
    {
        Dev.State(3, 3, 14, 3, "whorl1:1,look:1,pigeon1:1,lucky:1,tail:1,scenic_road:1"); Quiet(); G.S.Forgot = true; G.S.PatienceThisRun = 40; G.S.Patience = 600; yield return null;
        var back = new BackSheet(); back.Board = B; Call(S.Show, "GoHome", (System.Action)(() => { G.GoBack(); G.S.Patience = 600; B.Show(new ShellSheet()); })); while (!(B.Open is ShellSheet)) yield return null;
        Notes = $"shell at beat {Now / Beat:0.00}"; var sheet = (ShellSheet)B.Open; var stage = Part<ShellStage>(sheet, "stage"); float beat = Mathf.Ceil(Now / Beat / 4 + .55f) * 4; yield return Until(beat - 1.2f); Person(Corner(.2f, .2f));
        for (int i = 0; i < 8; i++, beat++)
        {
            ShellNode best = null; foreach (var n in stage.Nodes) if (n.Data.CanGrow && n.Data.Level == 0 && (best == null || n.Data.Cost > best.Data.Cost)) best = n; if (best == null) break;
            Call(sheet, "Choose", best, false); yield return Go(Spot(sheet, stage.On(best)), Beat * .62f); yield return Until(beat); down = true; Put(); Call(sheet, "Buy"); for (float t = 0; t < .07f; t += Time.deltaTime) yield return null; down = false; Put();
        }
        Notes += $", last at beat {beat:0}"; yield return Until(beat + 4);
    }

    /// <summary>Loads the dice: at the next visit Mabel has this flower in the middle pot, with this many petals, and two others he doesn't have yet.</summary>
    static void Deal(string flower, int petals)
    {
        var dice = typeof(Game).GetField("rng", Any); string save = G.S.ToText(); int wanted = Content.Flower(flower);
        for (ulong state = 1; state < 50000; state++)
        {
            var copy = new Game(Save.FromText(save), 1); ((Rng)dice.GetValue(copy)).State = state; if (!copy.VisitCart()) return; var offers = copy.Cart.Offers;
            if (offers[1].Flower == wanted && offers[1].Petals == petals && copy.Flower(offers[0].Flower) == 0 && copy.Flower(offers[2].Flower) == 0) { ((Rng)dice.GetValue(G)).State = state; return; }
        }
        Debug.LogWarning("Mabel never has that");
    }

    /// <summary>Mabel's cart: three flowers, one choice, and then the petals decide.</summary>
    static IEnumerator Mabel()
    {
        Dev.State(3, 3, 10, 0, "look:1,cart:1"); Quiet(); G.S.Lettuce = 1e6; foreach (int f in new[] { 0, 2, 4, 7 }) G.S.Flowers[f] = 1; var sheet = new FlowerSheet(); B.Show(sheet); Person(Corner(.5f, .3f)); for (float t = 0; t < .9f; t += Time.deltaTime) yield return null; Deal("tulip", 9); Call(sheet, "Visit"); yield return Until(2.6f);
        var pot = Part<System.Array>(sheet, "pots").GetValue(1); yield return Go(Px(Part<VisualElement>(pot, "Bucket")), .5f); yield return Until(4); Call(sheet, "Choose", 1); yield return Hit(5); Call(sheet, "Pick", 1); yield return Go(Corner(.62f, .12f), .5f); Gone(); yield return Until(20);
    }

    /// <summary>The counter of the Lost and Found: everything that is ready gets its stamp.</summary>
    static IEnumerator Claims()
    {
        Dev.State(4, 5, 10); Quiet(); for (int i = 0; i < Content.ItemCount; i++) { G.S.Finds[i] = i < 18 ? 60 : 0; G.S.Counts[i] = i < 18 ? (i * 7 % 5 < 2 ? 3 + i * 5 % 11 : 40) : 0; G.S.Claimed[i] = 0; } var sheet = new LostSheet(); B.Show(sheet); Person(Corner(.3f, .3f)); yield return null;
        yield return Until(1.1f); yield return Go(Px(Part<VisualElement>(sheet, "offer")), .45f); yield return Hit(2); Call(sheet, "ClaimAll"); yield return Until(9);
    }

    /// <summary>A place on a sheet, in the units of the mouse.</summary>
    static Vector2 Spot(Sheet sheet, Vector2 at) { var w = B.Root.WorldToLocal(sheet.Root.LocalToWorld(at)); var zero = B.ToPanel(S.View.ToWorld(Vector2.zero)); var one = B.ToPanel(S.View.ToWorld(new Vector2(1000, 1000))); return new Vector2((w.x - zero.x) / (one.x - zero.x) * 1000, (w.y - zero.y) / (one.y - zero.y) * 1000); }

    /// <summary>The same street in another season and at another hour. quick: presses a second, so that the light turns green on the third beat.</summary>
    static IEnumerator Season(int lanes, int run, int seed, float quick = 10)
    {
        Random.InitState(seed); Dev.State(lanes, run, 20 + lanes * 7, 4 + lanes, "look:1,reach:1,carpool:1,paint:1,pigeon1:1,pigeon2:1,tail:1"); Quiet(); Person(Corner(.3f, .5f)); Dev.Play(quick, true, false, false); yield return null;
        yield return Open(2, .16f); yield return Sweep(1.2f, .09f); yield return Open(2, .14f); yield return Until(6.5f);
    }
    static IEnumerator Spring() => Season(2, 1, 3);
    static IEnumerator Summer() => Season(3, 2, 5);
    static IEnumerator Autumn() => Season(4, 3, 7);
    static IEnumerator Winter() => Season(5, 4, 9, 9.3f);

    /// <summary>WALK: the jam falls silent, and with every press he is a step further.</summary>
    static IEnumerator Steps()
    {
        Dev.State(6, 9, 46, 12, "look:1"); Quiet(); Person(Px(S.Button.Dome)); yield return null; Dev.End(); yield return Until(3.5f); for (float b = 5; b < 24; b++) { yield return Go(Px(S.Button.Dome), .3f); yield return Hit(b); } yield return Until(24.5f);
    }

    /// <summary>The name of the game drops in, over the street as it looks in the first minute.</summary>
    static IEnumerator Name() { Music.Volume = 0; B.Guide.Root.style.visibility = Visibility.Hidden; B.Hud.Root.style.visibility = Visibility.Visible; Title(-1.15f); Gone(); yield return null; yield return Until(16); }

    /// <summary>The ending, from the silence to the first credits. Notes says when the first step was and when each scene began, on the film's clock.</summary>
    static IEnumerator Ending()
    {
        Dev.State(6, 9, 46, 0, "look:1"); Quiet(); Person(Px(S.Button.Dome)); Notes = ""; yield return null; float t0 = Time.time; var end = S.Show.Finale; var scene = typeof(Finale).GetField("scene", Any); var song = typeof(Finale).GetField("song", Any); object was = null;
        void Note() { var now = scene.GetValue(end); if (Equals(now, was)) return; was = now; Notes += $"{now} at {Time.time - t0:0.00} (music {(float)song.GetValue(end):0.00})\n"; }
        yield return Rest(.5f); Dev.End(); Note(); for (float t = 0; t < 2.6f; t += Time.deltaTime) { Put(); yield return null; }
        yield return Tap(); Note(); while (end.Walking) { yield return Rest(.17f); yield return Tap(); Note(); }
        Gone(); for (float t = 0; t < 41; t += Time.deltaTime) { Note(); yield return null; }
    }
}
