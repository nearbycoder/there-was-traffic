using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>A hand that shows a newcomer what to do next when nothing has happened for a moment.</summary>
public sealed class Guide
{
    const float Wait = 2.8f;
    readonly Board board; public readonly VisualElement Root;
    float since, shown, beat; double done; int lesson = -2; Vector2 at; bool placed;

    public Guide(Board board) { this.board = board; Root = Ui.Pic("ic_hand", "guide"); Root.Visible(false); }

    Game Game => board.Game;

    public void Step(float dt)
    {
        int now = Game.Lesson; var s = Game.S; double did = s.Presses + s.Opened * 1000.0 + s.Collected * 1e6;
        if (now != lesson || did != done) { if (now != lesson) placed = false; lesson = now; done = did; since = now == 0 ? 1.2f : 0; }
        since += dt; var goal = since > Wait && lesson >= 0 && board.Open == null && !board.Street.Show.Blocking ? Target() : null;
        shown = Mathf.MoveTowards(shown, goal.HasValue ? 1 : 0, dt * (goal.HasValue ? 4 : 8)); Root.Visible(shown > 0); if (shown <= 0) { placed = false; return; }
        if (goal.HasValue) { at = placed ? Vector2.Lerp(goal.Value, at, Mathf.Exp(-10 * dt)) : goal.Value; placed = true; }
        // It taps twice, then waits a little.
        beat += dt; float t = Mathf.Repeat(beat, 1.5f), tap = t < .70f ? MathF.Abs(MathF.Sin(t / .35f * Mathf.PI)) : 0, size = (board.Tall ? 66 : 76) * (1 - .10f * tap), far = 15 * (1 - tap);
        Root.style.width = size; Root.style.height = size * 1.168f; Root.style.opacity = shown; Root.style.left = at.x - size * .46f + far * .5f; Root.style.top = at.y - size * .40f + far;
    }

    /// <summary>What the lesson is about, as a point on the screen.</summary>
    Vector2? Target()
    {
        var street = board.Street;
        switch (lesson)
        {
            case 0: case 1: case 2: return board.ToPanel(street.Button.Dome);
            case 3:
            {
                Ride best = null; for (int l = 0; l < 6; l++) foreach (var r in street.Rides.Waiting(Game, l)) if (r.Parked && (best == null || Mathf.Abs(r.X) < Mathf.Abs(best.X))) best = r;
                return board.ToPanel(best == null ? street.Button.Dome : best.Middle);
            }
            case 4:
            {
                Drop best = null; foreach (var d in street.Loot.Drops) if (d.Landed && (best == null || Mathf.Abs(d.X) < Mathf.Abs(best.X))) best = d;
                // A little beside it, so that the thing itself can be seen.
                return board.ToPanel(best == null ? street.Button.Dome : best.Middle + new Vector2(.16f, -.26f));
            }
            default: { var price = board.Shop.Affordable; if (price == null) return null; var b = price.worldBound; return board.Root.WorldToLocal(new Vector2(b.xMax - b.width * .16f, b.center.y + b.height * .1f)); }
        }
    }
}
