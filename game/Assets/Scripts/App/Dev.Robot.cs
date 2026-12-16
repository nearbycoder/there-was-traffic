#if UNITY_EDITOR || TWT_DEV
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace Traffic;

/// <summary>A robot that plays the whole game through all its screens, from wherever it stands to the end of the credits.</summary>
public sealed partial class Dev
{
    /// <summary>What happened and when, on the game's own clock.</summary>
    public static string Diary = "";
    /// <summary>Takes a picture. Set by whoever can.</summary>
    public static Action<string> Snap;
    Coroutine robot; float started; int pictures; static string stuckOn;

    /// <summary>Sends the robot off. With a controller it has to do everything by hand.</summary>
    public static string Robot(float speed, bool pad = false)
    {
        Play(0, false, false, false); Diary = ""; Time.timeScale = speed; if (Me.robot != null) Me.StopCoroutine(Me.robot); Me.started = Time.time; Me.pictures = 0;
        var g = A.Game; g.LaneOpened += l => Note($"lane {l}"); g.Bought += r => { if (r.Level == 1) Note("bought " + r.Def.Id); }; g.CitationEarned += c => Note("citation " + c); g.Story += k => Note("story " + k);
        g.ClaimReady += i => Note("claim ready " + Content.Items[i].Name); g.TruckCame += t => Note("ice cream truck"); g.FlowerPicked += f => Note($"flower {f.Flower} bloom {f.Bloom}"); g.Grown += n => Note($"grew {n.Def.Id} {n.Level}");
        Me.robot = Me.StartCoroutine(pad ? Me.ByPad() : Me.Whole()); Me.StartCoroutine(Me.Album()); return "ok";
    }

    static string Now => TimeSpan.FromSeconds(Time.time - Me.started).ToString(@"h\:mm\:ss");
    static void Note(string what) => Diary += $"{Now} run {A.Game.S.Run}: {what}\n";
    static void Do(object o, string method, params object[] with) { var m = o.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Array.ConvertAll(with, w => w.GetType()), null); if (m == null) Note($"NO METHOD {o.GetType().Name}.{method}"); else m.Invoke(o, with); }
    static T Get<T>(object o, string field) => (T)o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(o);
    static WaitForSeconds Wait(float s) => new(s);

    IEnumerator Album() { while (robot != null) { Snap?.Invoke($"{pictures++:000}"); yield return Wait(20); } }

    IEnumerator Whole()
    {
        float press = 0, open = 0, pick = 0, shop = 0, claims = 20, flowers = 60, forgot = 0, truck = 0;
        while (true)
        {
            var g = A.Game; var board = A.Board; var show = A.Street.Show; float dt = Time.deltaTime;
            if (show.Finale.Running)
            {
                if (show.Finale.Rolling) { Note("credits"); yield return Wait(25); Snap?.Invoke("credits"); show.Finale.CreditsOver = true; while (show.Finale.Running) yield return null; Note("morning"); yield return Wait(12); Snap?.Invoke("morning"); robot = null; Note("THE END"); yield break; }
                if ((press += dt) > .2f) { press = 0; g.Press(PressBy.Hand); } yield return null; continue;
            }
            if (g.InShell && board.Open is ShellSheet shell) { yield return Shell(shell); forgot = 0; claims = 20; continue; }
            if (show.Blocking) { yield return null; continue; }

            press += dt * (g.Waiting > 60 ? 2 : 6); while (press > 1) { press--; g.Press(PressBy.Hand); }
            open += dt * 5; while (open > 1) { open--; for (int n = 0, l = Feel.Rnd(6); n < 6; n++, l = (l + 1) % 6) { var q = g.Queue((Lane)l, (Side)Feel.Rnd(2)); if (q.Count > 0) { g.Open(q[Feel.Rnd(Mathf.Min(3, q.Count))], Feel.Chance(.5f) ? OpenBy.Tap : OpenBy.Hover); break; } } }
            pick += dt * 10; while (pick > 1) { pick--; if (g.Loose.Count > 0) g.Collect(g.Loose[Feel.Rnd(g.Loose.Count)]); }
            if ((shop += dt) > 1.5f) { shop = 0; Row best = null; bool saving = false; foreach (var r in g.Rows) { if (r.Def.Id == "walk" && r.CanBuy) { best = r; break; } if (r.CanBuy && (best == null || (r.Level == 0) != (best.Level == 0) ? r.Level == 0 || best == null : r.Cost < best.Cost)) best = r; } if (best != null && !saving) g.Buy(best.Def.Id); }
            if (g.Truck != null && (truck += dt) > 1.2f) { truck = 0; g.CatchTruck(); Note("caught the truck"); }
            if ((claims -= dt) < 0 && g.ClaimsReady > 0) { claims = 15; int n = g.ClaimsReady; var lost = new LostSheet(); board.Show(lost); yield return Wait(1.5f); Do(lost, "ClaimAll"); yield return Wait(1 + .35f * n); Snap?.Invoke($"lost{pictures++:000}"); yield return Wait(1); if (g.ClaimsReady > 0) Note("STILL READY " + g.ClaimsReady); board.Close(); yield return Wait(.5f); continue; }
            if ((flowers -= dt) < 0 && g.Cart != null && g.Cart.CanVisit && (g.Cart.FreeVisit || g.Cart.Price < g.S.Lettuce * .25)) { flowers = 70; yield return Mabel(); continue; }
            forgot = g.ShouldGoBack ? forgot + dt : 0;
            if (forgot > 14)
            {
                forgot = 0; Note($"goes back with {Num.Short(g.S.Lettuce)} lettuce, {g.S.Patience} patience"); var back = new BackSheet(); board.Show(back); yield return Wait(1.2f); Do(back, "Leave");
                float t = 0; while (!(board.Open is ShellSheet) && (t += Time.deltaTime) < 20) yield return null; if (t >= 20) Note("STUCK on the way home"); continue;
            }
            yield return null;
        }
    }

    IEnumerator Mabel()
    {
        var g = A.Game; var sheet = new FlowerSheet(); A.Board.Show(sheet); yield return Wait(1.6f); Do(sheet, "Visit"); yield return Wait(2.4f); Snap?.Invoke($"mabel{pictures++:000}"); if (g.Cart.Offers.Count == 0) Note("NO OFFERS"); Do(sheet, "Pick", Feel.Rnd(3));
        float t = 0; while (!sheet.CanClose && (t += Time.deltaTime) < 30 || t < 1) { t += 0; yield return null; if (t < 1) t += Time.deltaTime; } yield return Wait(2.5f); if (t >= 30) Note("STUCK at Mabel's"); if (g.Cart.Offers.Count > 0) Note("FLOWER NOT TAKEN"); A.Board.Close(); yield return Wait(.6f);
    }

    IEnumerator Shell(ShellSheet sheet)
    {
        yield return Wait(4.5f); var g = A.Game; var stage = Get<ShellStage>(sheet, "stage"); int bought = 0; Snap?.Invoke($"shell{pictures++:000}");
        for (int guard = 0; guard < 80; guard++)
        {
            ShellNode best = null; foreach (var n in stage.Nodes) if (n.Data.CanGrow && (best == null || n.Data.Cost < best.Data.Cost)) best = n; if (best == null) break;
            Do(sheet, "Choose", best, false); yield return Wait(.35f); int level = best.Data.Level; Do(sheet, "Buy"); yield return Wait(.9f); if (best.Data.Level == level) { Note("REFUSED " + best.Data.Def.Id); yield return Wait(1); } else bought++;
        }
        yield return Wait(1); Snap?.Invoke($"shell{pictures++:000}"); Note($"leaves the Shell, {bought} grown, {g.S.Patience} patience left"); Do(sheet, "SetOff");
        float t = 0; while ((g.InShell || A.Street.Show.Blocking) && (t += Time.deltaTime) < 25) yield return null; if (t >= 25) Note("STUCK in the Shell");
    }
}
#endif
