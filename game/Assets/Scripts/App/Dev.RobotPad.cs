#if UNITY_EDITOR || TWT_DEV
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Traffic;

/// <summary>
/// The robot once more, with nothing but a controller in its hands. It may look at the game to decide what it wants, but then it has to get it
/// with buttons and sticks, like everybody else. Whatever it cannot get that way is written down.
/// </summary>
public sealed partial class Dev
{
    readonly Dictionary<PadKey, int> pushed = new(); Vector2 tilt; int claimed;

    // ---- two thumbs -----------------------------------------------------------------------------

    /// <summary>A short push: down for two frames, then up for at least three.</summary>
    void Push(PadKey key, int frames = 2) { if (!pushed.ContainsKey(key)) pushed[key] = frames; }

    /// <summary>What both thumbs do in this frame.</summary>
    void Thumb(PadKey held = PadKey.None)
    {
        foreach (var key in new List<PadKey>(pushed.Keys)) { int left = pushed[key]--; if (left > 0) held |= key; else if (left < -2) pushed.Remove(key); }
        state.leftStick = tilt; Hold(held);
    }

    /// <summary>Waits until something is so, but not for ever.</summary>
    IEnumerator Until(Func<bool> so, float longest, string what, PadKey held = PadKey.None)
    {
        tilt = default; for (float t = 0; !so(); t += Time.deltaTime) { if (t > longest) { if (what != null) Note("STUCK: " + what); yield break; } Thumb(held); yield return null; }
    }

    IEnumerator Rest(float seconds) => Until(() => false, seconds, null);

    IEnumerator Click(PadKey key, int frames = 2) { yield return Until(() => !pushed.ContainsKey(key), 2, null); Push(key, frames); yield return Until(() => !pushed.ContainsKey(key), 5, null); }

    /// <summary>One step in a menu, every other time with the stick.</summary>
    IEnumerator Go(Vector2Int way, bool stick)
    {
        if (!stick) { yield return Click(way.x > 0 ? PadKey.Right : way.x < 0 ? PadKey.Left : way.y > 0 ? PadKey.Up : PadKey.Down); yield break; }
        for (int i = 0; i < 6; i++) { tilt = i < 2 ? way : Vector2.zero; Thumb(); yield return null; }
    }

    /// <summary>Takes the ring from button to button until it is where it should be.</summary>
    IEnumerator To(Stop goal, string name)
    {
        var ring = A.Board.Ring; var all = new List<Stop>(); Stop last = null; Vector2Int came = default;
        for (int steps = 0; ring.On != goal; steps++)
        {
            if (steps > 60) { Note($"LOST on the way to {name}"); yield break; } if (steps == 0) yield return Until(() => { all.Clear(); A.Board.Open.Stops(all); return all.Contains(goal); }, 1.5f, null);
            all.Clear(); A.Board.Open.Stops(all); var way = ring.On == null ? Vector2Int.right : Find(ring.On, goal, all, last, came); if (way == default) { Note($"NO WAY from {Called(ring.On)} to {name}"); yield break; }
            var on = ring.On; yield return Go(way, steps % 2 == 1); if (ring.On == on) yield return Until(() => ring.On != on, .5f, $"{way} does not lead away from {Called(on)}"); if (on != null) (last, came) = (on, way); yield return Rest(.05f);
        }
    }

    static string Called(Stop s) => s == null ? "nowhere" : string.Join(".", s.At.GetClasses());
    static readonly Vector2Int[] ways = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    /// <summary>The first step of the shortest way, or none at all. Straight back always leads to where the ring came from.</summary>
    static Vector2Int Find(Stop from, Stop goal, List<Stop> all, Stop last, Vector2Int came)
    {
        var seen = new HashSet<Stop> { from }; var line = new Queue<(Stop At, Vector2Int First)>();
        foreach (var way in ways) { var next = last != null && way == -came && all.Contains(last) ? last : Ring.Next(from, all, way); if (next != null && seen.Add(next)) line.Enqueue((next, way)); }
        while (line.Count > 0) { var (at, first) = line.Dequeue(); if (at == goal) return first; foreach (var way in ways) { var next = Ring.Next(at, all, way); if (next != null && seen.Add(next)) line.Enqueue((next, first)); } }
        // Not on the screen yet: in its direction.
        if (all.Contains(goal)) return default; var d = goal.Area.center - from.Area.center; return Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new(d.x > 0 ? 1 : -1, 0) : new(0, d.y > 0 ? -1 : 1);
    }

    /// <summary>Looks for places in the open sheet that the ring cannot get to from where it is, or cannot get back from.</summary>
    public static string Reach()
    {
        var sheet = A.Board.Open; if (sheet == null) return "nothing is open"; var all = new List<Stop>(); sheet.Stops(all); var start = A.Board.Ring.On; if (start == null) return "the ring is nowhere";
        var to = new Dictionary<Stop, List<Stop>>(); var from = new Dictionary<Stop, List<Stop>>(); foreach (var s in all) { to[s] = new(); from[s] = new(); }
        foreach (var s in all) foreach (var way in ways) if (Ring.Next(s, all, way) is { } next) { to[s].Add(next); from[next].Add(s); }
        var there = Spread(to); var back = Spread(from); string lost = ""; foreach (var s in all) if (!there.Contains(s) || !back.Contains(s)) lost += $", {(there.Contains(s) ? "no way back from" : "no way to")} {Called(s)}"; return $"{all.Count} places{lost}";
        HashSet<Stop> Spread(Dictionary<Stop, List<Stop>> along) { var seen = new HashSet<Stop> { start }; var line = new Queue<Stop>(); line.Enqueue(start); while (line.Count > 0) foreach (var next in along.TryGetValue(line.Dequeue(), out var l) ? l : new()) if (seen.Add(next)) line.Enqueue(next); return seen; }
    }

    // ---- the street -----------------------------------------------------------------------------

    /// <summary>Where the glove should go, as a stick that is pushed only as far as necessary.</summary>
    Vector2 Toward(Vector2 goal)
    {
        var street = A.Street; var d = goal - street.Glove.At; float far = d.magnitude, full = (4.5f + .62f * (street.View.FreeRight - street.View.FreeLeft)) * street.Glove.Speed; if (far < .1f) return default;
        return d / far * (.20f + .74f * Mathf.Pow(Mathf.Clamp01(far / (full * Mathf.Max(Time.deltaTime, .02f) * 1.6f)), 1 / 1.7f));
    }

    static Row Best(Game g)
    {
        Row best = null; foreach (var r in g.Rows) { if (!r.CanBuy) continue; if (r.Def.Id == "walk") return r; if (best == null || ((r.Level == 0) != (best.Level == 0) ? r.Level == 0 : r.Cost < best.Cost)) best = r; } return best;
    }

    IEnumerator ByPad()
    {
        float open = 0, shop = 0, claims = 20, flowers = 60, tickets = 200, wander = 0, forgot = 0, chase = 0; int tries = 0, steps = 0, lane = 0, visits = 0, errand = 0; bool missed = false; Row wanted = null; int level = 0; Drop after = null; var left = new HashSet<Drop>();
        A.Game.Claimed += (_, patience) => claimed += patience; Plug();
        while (true)
        {
            var g = A.Game; var board = A.Board; var street = A.Street; var show = street.Show; float dt = Time.deltaTime; tilt = default;
            if (show.Finale.Running) { yield return Ending(); robot = null; yield break; }
            if (g.InShell && board.Open is ShellSheet shell) { yield return ShellByPad(shell); forgot = 0; claims = 20; flowers = Mathf.Max(flowers, 3); wanted = null; continue; }
            if (board.Open != null && !show.Blocking) { Note("UNEXPECTED " + board.Open.GetType().Name); yield return Click(PadKey.B); yield return Rest(1); continue; }
            if (show.Blocking) { Thumb(); yield return null; continue; }

            // The left thumb: whatever lies about, or else a lane where something is waiting.
            Drop near = null; float least = float.MaxValue; foreach (var d in street.Loot.Drops) { if (d.C == null || d.C.Taken || d.Owner != null || !d.Landed || left.Contains(d)) continue; float far = (d.Middle - street.Glove.At).sqrMagnitude; if (far < least) { least = far; near = d; } }
            if ((wander -= dt) < 0) { wander = 5; for (int n = 0; n < 6; n++) { lane = Feel.Rnd(6); if (g.Queue((Lane)lane, Side.Left).Count + g.Queue((Lane)lane, Side.Right).Count > 0) break; } }
            if (near != after) { after = near; chase = 0; } else if (near != null && (chase += dt) > 6) { left.Add(near); Note($"OUT OF REACH: {Content.Items[near.C.Item].Name} at {near.Middle}, glove at {street.Glove.At}, free {street.View.FreeLeft:0.0} to {street.View.FreeRight:0.0}"); }
            bool truck = g.Truck != null && !missed; if (g.Truck == null) missed = false; tilt = Toward(truck ? street.Life.TruckMiddle : near != null ? near.Middle : new Vector2((wander > 2.5f ? -1 : 1) * 2.6f * street.View.Size, street.Town.Y(lane) + .6f));

            // The right thumb: A stays down, the finger at the trigger opens. With many vehicles waiting there is time for X.
            bool press = g.Waiting < 60 || Time.time % 3 < 1; if ((open += dt) > .22f && (street.Glove.Aim != null || truck)) { open = 0; Push(press ? PadKey.Rt : PadKey.X); }

            // The fingers at the bumpers: to the sign that is wanted, and then Y.
            if ((shop -= dt) < 0 && !pushed.ContainsKey(PadKey.Y) && !pushed.ContainsKey(PadKey.Lb) && !pushed.ContainsKey(PadKey.Rb))
            {
                shop = .10f; var best = Best(g); if (best != wanted || best != null && best.Level != level) { wanted = best; level = best?.Level ?? 0; tries = steps = 0; }
                if (best != null)
                {
                    var on = board.Shop.Chosen; if (on == best) { Push(PadKey.Y); shop = .25f; if (++tries == 12) Note($"Y DOES NOT BUY {best.Def.Id}"); }
                    else { Push(on == null || on.Index < best.Index ? PadKey.Rb : PadKey.Lb); if (++steps == 60) Note($"THE BUMPERS DO NOT LEAD TO {best.Def.Id}, only to {on?.Def.Id}"); }
                }
            }

            // Now and then one of the menus.
            if ((claims -= dt) < 0 && g.ClaimsReady > 0) { claims = 15; yield return LostByPad(++visits % 3 == 0); continue; }
            if ((flowers -= dt) < 0 && g.Cart != null && g.Cart.CanVisit && (g.Cart.FreeVisit || g.Cart.Price < g.S.Lettuce * .25)) { flowers = 70; yield return MabelByPad(); continue; }
            if ((tickets -= dt) < 0) { tickets = 400; yield return errand++ % 2 == 0 ? TicketsByPad() : SettingsByPad(); continue; }
            forgot = g.ShouldGoBack ? forgot + dt : 0;
            if (forgot > 14)
            {
                forgot = 0; Note($"goes back with {Num.Short(g.S.Lettuce)} lettuce, {g.S.Patience} patience"); yield return Click(PadKey.Down); yield return Until(() => board.Open is BackSheet, 3, "the cross does not open Go back"); if (board.Open == null) continue;
                yield return Rest(1.2f); yield return Go(Vector2Int.right, errand % 2 == 0); yield return Rest(.2f); yield return Click(PadKey.A); yield return Until(() => A.Board.Open is ShellSheet, 20, "on the way home"); continue;
            }
            Thumb(press ? PadKey.A : PadKey.None); yield return null;
        }
    }

    // ---- menus --------------------------------------------------------------------------------------

    IEnumerator Out(string from) { yield return Click(PadKey.B); yield return Until(() => A.Board.Open == null, 3, "B does not lead out of " + from); yield return Rest(.5f); }

    IEnumerator LostByPad(bool oneByOne)
    {
        var g = A.Game; yield return Click(PadKey.Up); yield return Until(() => A.Board.Open is LostSheet, 3, "the cross does not open Lost & Found"); if (A.Board.Open is not LostSheet sheet) yield break;
        yield return Rest(1.4f); int have = g.S.Patience, before = claimed, count = 0;
        if (oneByOne || g.ClaimsReady == 1)
        {
            var boxes = Get<LostBox[]>(sheet, "boxes");
            for (int i = 0; i < boxes.Length; i++)
            {
                if (!g.CanClaim(i)) continue; count++; int item = i; yield return To((Stop)boxes[i].Root.userData, Content.Items[i].Name); yield return Rest(.3f); if (g.IsClaimed(i)) continue;
                yield return Click(PadKey.A); yield return Until(() => g.IsClaimed(item), 2, "A does not claim " + Content.Items[i].Name); yield return Rest(.5f);
            }
        }
        else
        {
            // Others may become ready while these are being claimed.
            var these = new List<int>(); for (int i = 0; i < Content.ItemCount; i++) if (g.CanClaim(i)) these.Add(i); count = these.Count; yield return Click(PadKey.Y); yield return Until(() => these.TrueForAll(g.IsClaimed), 2 + count * .4f, "Y does not claim everything"); yield return Rest(.8f);
        }
        // Things that are found for the first time pay, too, so it may be more by now, but never less.
        Snap?.Invoke($"lost{pictures++:000}"); if (g.S.Patience - have < claimed - before || claimed == before) Note($"WRONG AMOUNT: {count} claims, {claimed - before} for them, {g.S.Patience - have} more than before"); yield return Out("Lost & Found");
    }

    IEnumerator MabelByPad()
    {
        var g = A.Game; yield return Click(PadKey.Left); yield return Until(() => A.Board.Open is FlowerSheet, 3, "the cross does not open the flowers"); if (A.Board.Open is not FlowerSheet sheet) yield break;
        yield return Rest(1.6f); if (g.Cart == null) { Note("Mabel has just left"); yield return Out("the flowers"); yield break; } if (g.Cart.Offers.Count == 0) { yield return Click(PadKey.A); yield return Until(() => g.Cart.Offers.Count > 0, 3, "A does not pay for the visit"); }
        yield return Rest(2.2f); Snap?.Invoke($"mabel{pictures++:000}"); int which = Feel.Rnd(3); if (which != 1) yield return Go(which == 0 ? Vector2Int.left : Vector2Int.right, Feel.Chance(.5f)); yield return Rest(.4f);
        int offer = g.Cart.Offers[which].Flower, had = g.Flower(offer); yield return Click(PadKey.A); yield return Until(() => g.Cart.Offers.Count == 0, 3, "A does not pick a flower"); if (had == 0 && g.Flower(offer) == 0) Note($"WRONG FLOWER, {Content.Flowers[offer].Name} was wanted");
        for (float t = 0, tap = 0; !sheet.CanClose || t < 1; t += Time.deltaTime) { if (t > 40) { Note("STUCK at Mabel's"); break; } if ((tap += Time.deltaTime) > .3f) { tap = 0; Push(PadKey.A); } Thumb(); yield return null; }
        yield return Rest(1.5f); yield return Out("the flowers");
    }

    IEnumerator TicketsByPad()
    {
        yield return Click(PadKey.Right); yield return Until(() => A.Board.Open is TicketSheet, 3, "the cross does not open the citations"); if (A.Board.Open == null) yield break; yield return Rest(1);
        for (int i = 0; i < 8; i++) { yield return Go(i % 3 == 1 ? Vector2Int.right : Vector2Int.down, i % 2 == 0); yield return Rest(.2f); } Snap?.Invoke($"tickets{pictures++:000}"); if (A.Board.Ring.On == null) Note("NO RING on the citations"); yield return Out("the citations");
    }

    IEnumerator SettingsByPad()
    {
        yield return Click(PadKey.Menu); yield return Until(() => A.Board.Open is SettingsSheet, 3, "Menu does not open the settings"); if (A.Board.Open == null) yield break; yield return Rest(.8f);
        for (int i = 0; i < 4; i++) { yield return Click(PadKey.Rb); yield return Rest(.4f); yield return Go(Vector2Int.down, i % 2 == 0); yield return Rest(.2f); if (A.Board.Ring.On == null) Note("NO RING in the settings"); } yield return Out("the settings");
    }

    // ---- the Shell and the ending ---------------------------------------------------------------------

    IEnumerator ShellByPad(ShellSheet sheet)
    {
        // Every other time he does not wait for the arrival.
        var g = A.Game; if (g.S.Run % 2 == 0) { yield return Rest(.8f); yield return Click(PadKey.A); yield return Rest(1); } else yield return Rest(4.5f); var stage = Get<ShellStage>(sheet, "stage"); int grown = 0; Snap?.Invoke($"shell{pictures++:000}");
        for (int guard = 0; guard < 80; guard++)
        {
            ShellNode best = null; foreach (var n in stage.Nodes) if (n.Data.CanGrow && (best == null || n.Data.Cost < best.Data.Cost)) best = n; if (best == null) break; int level = best.Data.Level;
            yield return To((Stop)best.Root.userData, best.Data.Def.Id); yield return Rest(.2f); yield return Click(PadKey.A, 6); yield return Until(() => best.Data.Level > level, 2, "A does not grow " + best.Data.Def.Id); if (best.Data.Level > level) grown++; yield return Rest(.5f);
        }
        yield return Rest(1); Snap?.Invoke($"shell{pictures++:000}"); Note($"leaves the Shell, {grown} grown, {g.S.Patience} patience left"); yield return Click(PadKey.Y); yield return Until(() => !g.InShell && !A.Street.Show.Blocking, 25, "in the Shell");
    }

    IEnumerator Ending()
    {
        var end = A.Street.Show.Finale; Note("the ending begins"); yield return Until(() => end.Rolling || !end.Running, 240, "before the credits", PadKey.A); Note("credits"); yield return Rest(4); Snap?.Invoke("credits");
        for (float t = 0; end.Running && t < 300; t += 4) { yield return Until(() => !end.Running, 3, null, PadKey.A); yield return Rest(.4f); yield return Click(PadKey.A); yield return Rest(.5f); } if (end.Running) Note("STUCK in the credits");
        Note("morning"); yield return Rest(10); Snap?.Invoke("morning");
        // The game goes on.
        var g = A.Game; double had = g.S.Opened; for (float t = 0; t < 20; t += Time.deltaTime) { tilt = Toward(new Vector2(2.6f * A.Street.View.Size * Mathf.Sign(Mathf.Sin(t)), A.Street.Town.Y((int)t % 6) + .6f)); if (A.Street.Glove.Aim != null) Push(PadKey.X); Thumb(PadKey.A); yield return null; }
        if (g.S.Opened <= had) Note("NOTHING OPENS after the ending"); yield return SettingsByPad(); yield return TicketsByPad(); yield return Rest(1); Note("THE END");
    }
}
#endif
