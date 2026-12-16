using System.Collections.Generic;
using UnityEngine;

namespace Traffic;

/// <summary>
/// For whoever has no pointer: a glove that moves with the stick, picks up what lies in its way and always knows the nearest vehicle.
/// That one opens at the push of a button, and the glove dives for what falls out of it.
/// </summary>
public sealed class Glove
{
    const float Reach = .66f, Wait = .34f, Again = .25f;   // how far it picks things up; a button that is held opens the second vehicle, and all others

    readonly Street street; readonly Art art, padSign, keySign; readonly List<Drop> found = new();
    Vector2 speed, dive; Spring lean = new(0), squash = new(0), size = new(0); float diving, grab, beat, time, rest = 9, hint, since = 9, jump; int opened; bool placed, wanted, pad, moved = true, onTruck, atCart;

    /// <summary>The player's own speed, 1 being normal.</summary>
    public float Speed = 1;
    public Vector2 At { get; private set; }
    /// <summary>The vehicle that opens next, or null.</summary>
    public Ride Aim { get; private set; }
    /// <summary>It has moved just now, so it is worth a look.</summary>
    public bool Busy => rest < 1.2f;

    public Glove(Street street) { this.street = street; art = Atlas.Get("glove"); padSign = Atlas.Get("pad_x"); keySign = Atlas.Get("key_tab"); }

    View View => street.View; Game Game => street.Game;
    /// <summary>How large it is on the street. A wide street does not make it as small as everything else.</summary>
    public float Scale => .74f * Mathf.Lerp(1, View.Size, .55f);
    /// <summary>It stays in the picture, and does not go further than the kerb on the other side. There is nothing to pick up in front of the café.</summary>
    Vector2 Keep(Vector2 p) { float m = .40f * Scale; return new(Mathf.Clamp(p.x, View.FreeLeft + m, View.FreeRight - m), Mathf.Clamp(p.y, View.FreeBottom + m, Mathf.Max(View.FreeBottom + 2 * m, Mathf.Min(View.FreeTop - 1.6f * m, street.Town.CafeY + .2f)))); }

    /// <summary>One frame in the hands of the player.</summary>
    public void Input(Hands hands, float dt)
    {
        wanted = true; pad = hands.Grip == Grip.Pad; if (!placed) { placed = true; At = new Vector2(1.9f * View.Size, street.Town.Y(0) + .6f); }
        // The pointer of the mouse is a glove as well, and it should look like one and the same. Only the button is no place to begin: the glove would hide its display.
        if (hands.Handed is { } there && !street.Button.Hit(there, .4f * Scale)) { At = Keep(there); speed = Vector2.zero; diving = 0; size = new(1); }
        // Gentle for small movements of the stick, quick for big ones. A wide street is crossed as fast as a narrow one.
        float tilt = hands.Stick.magnitude; if (tilt < .1f) tilt = 0; var way = tilt > 0 ? hands.Stick / tilt : Vector2.zero; var want = way * (Mathf.Pow(tilt, 1.7f) * (4.5f + .62f * (View.FreeRight - View.FreeLeft)) * Speed);
        // A key is either down or not: there it gathers speed, so that a short tap is a small step.
        speed = Vector2.Lerp(want, speed, Mathf.Exp(-(tilt <= 0 ? 28 : pad ? 17 : 6) * dt)); var from = At; if (tilt > 0) diving = 0; else if (speed.magnitude < .05f) speed = Vector2.zero;
        At = diving > 0 ? Vector2.Lerp(dive, At, Mathf.Exp(-26 * dt)) : At + (speed + (tilt > .25f ? Pull(way) : Vector2.zero)) * dt; diving -= dt; At = Keep(At); rest = (At - from).sqrMagnitude > 1e-6f ? 0 : rest + dt;

        // The first thing of all has to be fetched by hand. Otherwise it often falls right into the glove, and nobody finds out that he can move it.
        moved |= tilt > 0; if (moved || Game.S.Collected > 0) Sweep(from, Reach); Look();
        if (Game.Now.HoverOpens && tilt > 0 && street.Rides.At(Game, At, .16f * (float)Game.Now.Reach, View) is { } passed) { Game.Open(passed, OpenBy.Hover); Grab(); }
        since += dt; if (hands.Grab) { beat = -Wait; Open(true); } else if (hands.GrabHeld) { beat += dt; if (beat > 0) { beat -= Again; Open(false); } }
    }

    /// <summary>A stick is not as exact as a finger: what lies nearly in the way draws the glove a little to its side.</summary>
    Vector2 Pull(Vector2 way)
    {
        Drop best = null; float least = 2.1f; foreach (var d in street.Loot.Drops) { if (!d.Landed) continue; var to = d.Middle - At; float far = to.magnitude; if (far < least && far > .2f && Vector2.Dot(to, way) > .62f * far) { least = far; best = d; } }
        if (best == null) return Vector2.zero; var off = best.Middle - At; off -= way * Vector2.Dot(off, way); return Vector2.ClampMagnitude(off * 5, 3.4f);
    }

    void Sweep(Vector2 from, float reach)
    {
        street.Loot.Sweep(from, At, reach * (float)Game.Now.Reach, found); bool took = false; foreach (var d in found) if (d.C != null && !d.C.Taken) { Game.Collect(d.C); took = true; }
        if (took) Grab();
    }

    void Look()
    {
        // Mabel stands beside the road. Whoever is busy on it does not want flowers, even if her parasol is in the way.
        bool road = At.y > street.Town.Y(0) - .05f && At.y < street.Town.TopY + .05f; atCart = !road && Game.Cart != null && street.Life.HitCart(At);
        var was = Aim; Aim = street.Rides.Nearest(Game, At, View, Aim); if (atCart) Aim = null;
        // The ice cream truck does not stop for anybody. It is in reach as soon as it can be seen well, unless a vehicle is nearer.
        onTruck = false; if (Game.Truck != null && street.Life.TruckPasses && !atCart) { var to = street.Life.TruckMiddle; onTruck = street.Life.HitTruck(At, 1.1f) || to.x > View.FreeLeft + .6f && to.x < View.FreeRight - .6f && (Aim == null || (to - At).sqrMagnitude < (Aim.Middle - At).sqrMagnitude); }
        if (onTruck) Aim = null;
        if (Aim != null && Aim != was) Aim.Squash.V += .7f;
    }

    /// <summary>Opens what is nearest: the ice cream truck, Mabel's cart or a vehicle. Her cart only with a fresh push, not with a button that is still held.</summary>
    void Open(bool fresh)
    {
        Grab(); squash.V += 5;
        if (onTruck) { Dive(street.Life.TruckMiddle); Game.CatchTruck(); return; }
        if (atCart) { if (fresh) street.CartTapped?.Invoke(); return; }
        if (Aim?.V == null) { Sweep(At, Reach * 1.5f); return; }
        opened++; since = 0; moved = false; Dive(Aim.Middle); var v = Aim.V; Aim = null; Game.Open(v, OpenBy.Tap); Buzz.Play(Buzz.Kind.Tick); Look();
    }

    void Dive(Vector2 to) { dive = to; diving = .16f; speed = Vector2.zero; jump = 1; }
    void Grab() => grab = .15f;

    /// <summary>In every frame, whether somebody uses it or not.</summary>
    public void Step(float dt)
    {
        time += dt; grab -= dt; jump = Feel.Ease(jump, 0, 9, dt); bool here = wanted && !street.Show.Blocking; wanted = false; if (!here) Aim = null;
        size.To(here ? 1 : 0, here ? 2.6f : 4, here ? .42f : 1, dt); lean.To(Mathf.Clamp(-speed.x * 1.5f, -20, 20), 2.6f, .34f, dt); squash.To(0, 4.2f, .30f, dt);
        // The symbol is there until the player knows it, and when he has not opened anything for a while.
        hint = Feel.Ease(hint, here && (atCart || onTruck || Aim != null && (opened < 12 || since > 7)) ? 1 : 0, 10, dt);
    }

    public void Draw(Ink ink)
    {
        if (size.X < .02f) return; ink.On(Layer.Air); float s = Scale * size.X, sq = Mathf.Clamp(squash.X * .12f, -.16f, .16f), bob = Mathf.Sin(time * 2.3f) * .035f * s;
        var symbol = pad ? padSign : keySign;
        if (hint > .02f && symbol.Parts.Length > 0)
        {
            var (x, y) = atCart ? (street.Life.CartMiddle.x, street.Life.CartTop + .25f) : onTruck ? (street.Life.TruckMiddle.x, street.Life.TruckMiddle.y + 1.25f) : Aim != null ? (Aim.Middle.x, Aim.Y + Aim.Art.Height * (1 + .6f * (Mathf.Min(3, Aim.V?.Stack ?? 1) - 1)) + ((Aim.V?.Stack ?? 1) > 1 ? .80f : .42f)) : (last.x, last.y);
            last = new(x, y); ink.Draw(symbol.Parts[0], Pose.At(x, y + Mathf.Abs(Mathf.Sin(time * 4)) * .10f, (pad ? .56f : .74f) * Mathf.Lerp(1, View.Size, .35f) * Mathf.Min(1, hint * 1.1f)), Feel.Fade(Paint.White, hint), Fx.Lit);
        }
        var hand = art[grab > 0 ? "grab" : "open"]; if (hand == null) return;
        ink.Shadow(At.x + .05f * s, At.y - .62f * s, .42f * s, .10f * s, .30f);
        ink.Draw(hand, Pose.At(At.x, At.y + bob + jump * .35f * s, s * (1 + sq), s * (1 - sq)).Turn(lean.X), Paint.White, Fx.Lit);
    }
    Vector2 last;
}
