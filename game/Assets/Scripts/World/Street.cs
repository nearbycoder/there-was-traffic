using System;
using System.Collections.Generic;
using UnityEngine;

namespace Traffic;

/// <summary>
/// The street: listens to the rules, moves and draws everything, and turns fingers, keys and the glove into presses, openings and sweeps.
/// </summary>
public sealed class Street
{
    public readonly Game Game;
    public readonly Ink Ink = new();
    public readonly View View = new();
    public readonly Daylight Day = new();
    public readonly Town Town = new();
    public readonly Sparks Sparks = new();
    public readonly Words Words = new();
    public readonly Crosswalk Button = new();
    public readonly Snail Otto = new("otto"), Rhoda = new("rhoda");
    public readonly Rides Rides;
    public readonly Loot Loot;
    public readonly Life Life;
    public readonly Show Show;
    public readonly Ticker Ticker;
    public readonly Glove Glove;

    readonly List<Drop> found = new();
    readonly Action<Drop> keep;
    float time, stop, combo, comboSum, comboAge = 9, idle, sinceArrival, splashes, lastOpen;
    int comboCount; Vector2 comboAt;
    Vector2 pointer; bool hovering;

    /// <summary>Player settings.</summary>
    public bool Calm, NoFlash;
    /// <summary>Raised when the florist is tapped.</summary>
    public Action CartTapped;
    /// <summary>Lettuce that has arrived in the shell, for the counter in the interface.</summary>
    public Action<double> Banked;
    /// <summary>How lively the street is, 0 to 1. Drives the music.</summary>
    public float Energy { get; private set; }
    /// <summary>When false, the street ignores the player (menus, story scenes).</summary>
    public bool Listening = true;
    /// <summary>What the player holds, for hints that name a button.</summary>
    public Grip Grip { get; private set; }
    /// <summary>The mouse is on something that wants to be pressed, not picked up. And: it has picked something up in this frame, or opened something.</summary>
    public bool Presses { get; private set; }
    public bool Took { get; private set; }
    /// <summary>How large the glove is that shows where the mouse is. 0: there is none.</summary>
    public float Palm;

    public Street(Game game)
    {
        Game = game; Rides = new Rides(Town, Sparks); Loot = new Loot(Town, Sparks); Life = new Life(Town, Sparks, Words); Show = new Show(this); Ticker = new Ticker(this); Glove = new Glove(this);
        Rides.Splashed = r => { Sparks.Spray(Sparks.Splat, r.X, r.Y + .3f, 7, 3.4f, Feel.Any(Paint.Pink, Paint.Yellow, Paint.Sky), .16f, 7, 140, 90, .5f); Sound.Play("splat", .5f, Feel.Rnd(.9f, 1.2f), Pan(r.X), .08f); };
        Loot.Landed = (d, first) => { if (first) Sound.Any("land", 3, .22f, Feel.Rnd(.9f, 1.2f), Pan(d.X), .05f); if (first && (d.C.Painted || d.C.Sunk)) Sound.Play("land_shiny", .4f, 1, Pan(d.X), .1f); };
        Loot.Returned = d => { var c = d.C; d.Owner.Squash.V += 3.2f; Sound.Any("pop", 3, .16f, Feel.Rnd(.8f, 1.1f), Pan(d.X), .05f); Loot.Forget(c); kept.Add(c); };
        Show.Finale.Ended += () => { foreach (var c in kept) Game.Collect(c); kept.Clear(); };
        Loot.Banked = w => { Otto.Gulp(.5f); Sound.Play("munch", .13f, Feel.Rnd(.9f, 1.25f), Pan(Otto.X), .13f); Banked?.Invoke(w); };

        game.Pressed += OnPressed; game.Arrived += OnArrived; game.Opened += OnOpened; game.Collected += OnCollected;
        game.LaneOpened += OnLane; game.SinkholeOpened += l => { Life.OpenHole((int)l, View); Sound.Play("sink_open", .9f); View.Shake(.10f); Words.Say("w_bonk", Life.HoleX, Town.Y((int)l) + 1.5f, .9f); };
        game.Swallowed += v => { Rides.Sink(v, Life.HoleX); Sound.Play("pop_1", .4f, .6f, 0, .08f); }; game.SinkholeClosed += () => { Life.CloseHole(); Sound.Play("sink_out", .9f); Sparks.Confetti(Life.HoleX, Town.Y(Mathf.Max(0, Life.HoleLane)) + .5f, 22, 6); };
        game.TruckCame += _ => Sound.Play("icecream", .75f); game.TruckCaught += OnTruck; game.Stacked += OnStacked; game.PattedShell += () => { Otto.Sigh(); Sparks.Add(new Sparks.Mote { Art = Sparks.Question, X = Otto.X + 1.0f * View.Size, Y = Otto.Y + 2.1f * View.Size, VY = .4f, Size = 1.1f * View.Size, Life = 1.6f, Color = Paint.White, Fx = Fx.Lit, Layer = Layer.Words }); };
        Town.Season = SeasonOf(game.S.Run); Otto.Run = game.S.Run;
        for (int i = 0; i < 6; i++) Town.Open[i] = IsOpen(i) ? 1 : 0;
        Rhoda.Wears = false; Rhoda.Got = Otto.Gave = game.Walked; game.Bought += _ => { if (game.CanWalk) Show.Finale.Begin(); };
        // A saved street: everybody is already waiting.
        for (int l = 0; l < 6; l++) for (int s = 0; s < 2; s++) foreach (var v in game.Queue((Lane)l, (Side)s)) Rides.Arrive(game, v, Cause.Idling, View);
        if (game.CanWalk) Show.Finale.Begin(); else if (game.InShell) Show.StartAway();
    }

    public static Season SeasonOf(int run) => (Season)Content.Season(run);
    public bool IsOpen(int lane) => Game.Now.IsOpen((Lane)lane);
    public int LanesOpen { get { int n = 0; for (int i = 0; i < 6; i++) if (IsOpen(i)) n++; return Mathf.Max(1, n); } }
    public float Pan(float x) => x / Mathf.Max(1, View.Right - View.Left) * 1.6f;

    // ---- events ------------------------------------------------------------------------------

    void OnPressed(PressInfo p)
    {
        if (p.Amount <= 0) return;
        if (Show.Finale.Running) { Show.Finale.Press(); return; }
        float fill = Game.Now.SignalSize > 0 ? Mathf.Clamp01(Game.Signal / (float)Game.Now.SignalSize) : 0; var top = Button.Dome; float s = View.Size;
        if (p.By == PressBy.Pigeon) { Life.Peck(Button, p.Pigeon); Button.Press(1, false, false); Sound.Play("peck", .30f, Feel.Rnd(.9f, 1.15f), 0, .06f); }
        else
        {
            idle = 0; Button.Press(p.Amount, p.Stomp, p.Lucky); Otto.Nod(); Ticker.Pressed();
            // The pitch climbs with the signal, so you can hear how close the light is.
            Sound.Any("press", 4, .62f, .94f + fill * .42f + Feel.Rnd(-.015f, .015f), 0, .02f); Sound.Play("tick", .30f, .9f + fill * .7f, 0, .05f); release = .075f;
            if (p.Stomp) { Sound.Play("press_stomp", .85f, 1, 0, .05f); View.Shake(.07f); View.Kick(0, -.05f); Words.Say("w_stomp", top.x + Feel.Rnd(-1f, 1f) * s, top.y + 1.5f * s, .78f * s, .6f); Sparks.Skid(0, Button.Y - 1.1f * s, 6, s); }
            else View.Kick(0, -.006f);
            // Numbers fan out to the left and the right in turn, so that they do not pile up.
            fan = (fan + 1) % 6; float a = (fan - 2.5f) / 2.5f * (fan % 2 == 0 ? 1 : -1);
            Words.Number("+" + p.Amount, top.x + a * 1.05f * s, top.y + (1.75f - Mathf.Abs(a) * .55f) * s, (p.Amount > 1 ? .50f : .36f) * s * Mathf.Min(1.7f, 1 + p.Amount * .03f), p.Stomp ? Paint.Coral : p.Lucky ? Paint.Lettuce : Game.WaveLevel >= 3 ? Feel.Hex(0x6ff0ff) : Game.WaveLevel == 2 ? Feel.Hex(0xb6f25a) : Paint.Butter, .46f, 2.6f * s, a * 1.6f * s);
            Sparks.Spray(Sparks.Spark, top.x, top.y + .2f * s, p.Amount > 1 ? 4 : 2, 4.2f * s, Paint.Butter, .55f * s, 2, 360, 90, .35f);
        }
        if (p.Toll > 0) { Banked?.Invoke(p.Toll); if (p.By == PressBy.Hand || Feel.Chance(.3f)) Sparks.Spray(Sparks.Leaf, top.x, top.y + .3f * s, 1, 4 * s, Paint.White, .8f * s, 9, 70, 90, .7f, Fx.None); Sound.Play("tick", .16f, 1.6f, 0, .07f); }
        if (p.Green) Green();
    }

    void Green()
    {
        var top = Button.Dome; float s = View.Size;
        Button.Green(); Otto.Jump(); Otto.Happy = 1; Ticker.Green(); View.Shake(.05f); View.Kick(0, .04f); stop = .035f;
        Sound.Play("green", .85f); Sparks.Wave(top.x, top.y, 3.4f * s, Paint.Green, .42f); Sparks.Wave(top.x, top.y, 2.2f * s, Paint.White, .30f);
        Sparks.Spray(Sparks.Star, top.x, top.y + .3f * s, 9, 6.5f * s, Paint.White, .55f * s, 9, 200, 90, .9f); Sparks.Confetti(top.x, top.y + .5f * s, 12, 6 * s, s);
        if (Game.Now.VehiclesPerGreen >= 3 && Feel.Chance(.5f)) Words.Say("w_rush", 0, Town.Y(1) + .9f, 1.25f, 1.1f);
    }

    void OnArrived(Vehicle v, Cause cause)
    {
        var r = Rides.Arrive(Game, v, cause, View); sinceArrival = 0;
        if (cause == Cause.Sinkhole) { r.X = Life.HoleX; r.S = -r.Dir * r.X; if (r.S < 0) r.S = Rides.Edge + r.Nose; r.Speed = 0; Sparks.Puff(r.X, r.Y + .5f, 3, .8f); }
        if (cause != Cause.Idling) Sound.Play("arrive_" + Names[(int)v.Lane], .34f, Feel.Rnd(.92f, 1.1f), Pan(-r.Dir * 5), .09f);
        if (cause == Cause.Tailgater) Sound.Play("tail", .4f, 1, 0, .15f);
    }

    static readonly string[] Names = { "bike", "road", "rail", "water", "runway", "stars" };

    /// <summary>Newcomers climb onto somebody's roof.</summary>
    void OnStacked(Vehicle v, int added)
    {
        if (v.View is not Ride r) return;
        r.Squash.V += 2.4f; r.Tilt.V += Feel.Rnd(-40, 40); if (r.X > View.Left && r.X < View.Right) { Sparks.Puff(r.X, r.Y + r.Art.Height, 2, .5f); Sound.Play("tail", .22f, Feel.Rnd(.8f, .95f), Pan(r.X), .1f); }
    }

    public static string LaneName(int lane) => Names[lane];
    /// <summary>What a vehicle says when it is opened: the comic word, the sound, and how high it sounds.</summary>
    public static (string word, string sound, float pitch) HonkOf(Ride r) => r.Art.Name switch
    {
        "cargo_bike" => ("w_ding", "honk_bell", 1), "scooter" => ("w_meep", "honk_moped", 1), "bike_trailer" => ("w_ding", "honk_bell", 1.335f), "taxi" => ("w_honk", "honk_taxi", 1), "hatchback" => ("w_beep", "honk_taxi", 1.335f), "van" => ("w_honk", "honk_van", 1),
        "steam_engine" => ("w_choo", "honk_whistle", 1), "tram" => ("w_ding", "honk_tram", 1), "mine_cart" => ("w_bonk", "honk_cart", 1), "tugboat" => ("w_toot", "honk_tug", 1), "swan_boat" => ("w_quack", "honk_swan", 1), "barge" => ("w_splash", "honk_barge", 1),
        "prop_plane" => ("w_vroom", "honk_prop", 1), "jet" => ("w_nyoom", "honk_jet", 1), "blimp" => ("w_whirr", "honk_blimp", 1), "rocket" => ("w_nyoom", "honk_rocket", 1), "ufo" => ("w_boop", "honk_ufo", 1), _ => ("w_boop", "honk_buggy", 1),
    };

    void OnOpened(Vehicle v, OpenBy by, IReadOnlyList<Cargo> cargo)
    {
        if (v.View is not Ride r) return;
        idle = 0; lastOpen = time; Ticker.Opened(); Rides.Open(v, r.Place); float p = Pan(r.X);
        var at = Rides.CargoPoint(r); float row = r.Y; bool seen = r.X > View.Left - .5f && r.X < View.Right + .5f;
        for (int i = 0; i < cargo.Count; i++) Loot.Throw(cargo[i], r.Lane, at, row, View, i, cargo.Count, cargo.Count > 3 ? 1.15f : 1);
        if (!seen) return;
        Sparks.Bang(at.x, at.y + .05f, .62f); Sparks.Puff(at.x, at.y, 3, .55f); Sparks.Wave(r.X, r.Y + r.Art.Height * .5f, 1.5f, Paint.White, .24f);
        Sparks.Spray(Sparks.Spark, at.x, at.y, 4, 5, Paint.Butter, .7f, 4, 180, 90, .4f);
        if (v.Painted || v.Sunk) { Sparks.Confetti(at.x, at.y, 14, 5.5f); Sound.Play("land_shiny", .4f, 1.2f, p, .1f); }
        var (word, sound, pitch) = HonkOf(r);
        if (time - honked > .16f || by == OpenBy.Tap) { honked = time; var head = r.Middle; Words.Say(word, Mathf.Clamp(head.x + Feel.Rnd(-.5f, .5f), View.FreeLeft + .9f, View.FreeRight - .9f), r.Y + r.Art.Height + .35f, .62f + .12f * v.Stack, .62f); }
        Sound.Play(sound, .46f, pitch * Feel.Rnd(.985f, 1.015f), p, .07f); Sound.Any("pop", 3, .55f, Feel.Rnd(.94f, 1.12f), p, .03f);
        if (by == OpenBy.Mole) Life.PopUp(r.X, r.Y, r.Lane); if (by == OpenBy.Bender) { Sound.Play("bender", .5f, Feel.Rnd(.9f, 1.1f), p, .08f); Words.Say("w_bonk", r.X - r.Dir * r.Tail, r.Y + .9f, .6f, .5f); Sparks.Bang(r.X - r.Dir * r.Tail, r.Y + .4f, .5f); }
        View.Kick(r.Dir * .012f, .010f); if (by != OpenBy.Hover) stop = Mathf.Max(stop, .018f); Energy = Mathf.Min(1, Energy + .09f);
    }
    readonly List<Cargo> kept = new();
    /// <summary>The jam has fallen silent: everybody takes back what lies on the road, so that the way is clear. It still counts, but only when the ending is over.</summary>
    public void GiveBack() { var all = new List<Ride>(); for (int l = 0; l < 6; l++) all.AddRange(Rides.Waiting(Game, l)); Loot.GiveBack(all, 1.5f); }

    float honked, release; int fan, wave = 1; bool banked, wasGreen;

    void OnCollected(Cargo c, double worth)
    {
        if (c.View is not Drop d) { Banked?.Invoke(worth); return; }
        idle = 0; Ticker.Collected(); var at = d.Middle; bool rare = c.Painted || c.Sunk;
        Loot.Take(c, worth, rare); Sparks.Wave(at.x, at.y, .9f, Paint.White, .20f);
        Sparks.Spray(Sparks.Leaf, at.x, at.y, rare ? 4 : 1, 3.2f, Paint.White, .7f, 8, 160, 90, .55f, Fx.None); if (rare) Sparks.Spray(Sparks.Star, at.x, at.y, 5, 5, Paint.White, .45f, 7, 360, 90, .7f);
        // One growing number follows the sweep instead of a cloud of small ones.
        comboCount = comboAge < .75f ? comboCount + c.Count : c.Count; comboSum = comboAge < .75f ? comboSum + (float)Math.Min(worth, 1e37) : (float)Math.Min(worth, 1e37); comboAge = 0; comboAt = at + new Vector2(0, .75f); combo = 1;
        int note = Mathf.Min(7, (comboCount - 1) / 2); Sound.Play("pick_" + (note + 1), Feel.Rnd(.32f, .52f), 1 + Mathf.Max(0, comboCount - 16) * .006f, Pan(at.x), .028f);
        Energy = Mathf.Min(1, Energy + .03f);
    }

    void OnLane(Lane lane)
    {
        int i = (int)lane; Life.Build(i); Show.LaneOpening(i); Sound.Play("build", .9f); View.Shake(.12f); Town.CafeBounce = 1; Otto.Sigh(); Otto.Startle();
    }

    void OnTruck(IceCream t, double gift)
    {
        Life.Served(t.Flavour); Sound.Play("icecream_catch", .9f); var at = Life.TruckMiddle; Otto.Happy = 1;
        Words.Say(t.Flavour == Flavour.Pistachio ? "w_pistachio" : t.Flavour == Flavour.Strawberry ? "w_strawberry" : "w_vanilla", at.x, at.y + 1.6f, 1.05f, 1.5f);
        if (t.Flavour == Flavour.Vanilla) { Words.Number("+" + Num.Short(gift), at.x, at.y + .9f, .8f, Paint.Lettuce, 1.4f); Sparks.Spray(Sparks.Leaf, at.x, at.y + .5f, 18, 7, Paint.White, 1, 8, 160, 90, 1, Fx.None); Banked?.Invoke(gift); }
    }

    // ---- the player --------------------------------------------------------------------------

    const float Hand = .56f, Slack = .12f;   // how far a finger picks things up; how far beside a vehicle the mouse may be

    void Reach(Finger f, float dt)
    {
        if (f.OnUi && (f.Began || !f.Down || f.Used)) { if (f.Began) f.Used = true; return; }
        if (f.Used && f.Down) return;
        bool near = f.Down || !f.Touch; if (!near && !f.Ended) return;
        // A glove picks up what its fingers touch, however large it is. What the player buys comes on top of that.
        float slack = f.Touch ? .16f : Slack, reach = (f.Touch ? Hand : Mathf.Max(Hand, .9f * Palm)) + Hand * ((float)Game.Now.Reach - 1);
        if (f.Id == 0 || f.Down) { pointer = f.World; hovering = !f.Touch; }

        if (f.Began)
        {
            if (Game.Truck != null && Life.HitTruck(f.World, slack)) { Game.CatchTruck(); f.Used = Took = true; return; }
            if (Game.Cart != null && Life.HitCart(f.World)) { CartTapped?.Invoke(); f.Used = true; return; }
            if (Button.Hit(f.World)) { Press(f); return; }
        }
        // A press on the open road that moves on is a sweep. One that began on the button stays a press, wherever the thumb drifts.
        if (f.Pressing && f.OnRoad && (f.World - f.From).sqrMagnitude > .2f) f.Pressing = false;
        // Sweep up whatever the pointer passes over
        Loot.Sweep(f.Last, f.World, reach, found); bool took = found.Count > 0; Took |= took;
        foreach (var d in found) if (d.C != null && !d.C.Taken) Game.Collect(d.C);
        if (f.Pressing) { if (f.Down) Hold(f, dt); return; }

        if (f.Began || (Game.Now.HoverOpens && (f.Down || !f.Touch) && f.Moved > .0001f))
        {
            var v = Rides.At(Game, f.World, slack * (float)Game.Now.Reach, View);
            if (v != null) { Game.Open(v, f.Began ? OpenBy.Tap : OpenBy.Hover); Took = true; if (f.Touch) Buzz.Play(Buzz.Kind.Tick); return; }
            // An empty bit of road or pavement is as good as the button.
            if (f.Began && !took) Press(f, true);
        }
    }

    void Press(Finger f, bool onRoad = false) { f.Pressing = true; f.OnRoad = onRoad; f.From = f.World; f.Beat = -.30f; Game.Press(PressBy.Hand); if (f.Touch) Buzz.Play(Buzz.Kind.Tick); }

    void Hold(Finger f, float dt)
    {
        f.Beat += dt; while (f.Beat > 0) { f.Beat -= 1 / 8f; held = .4f; Game.Press(PressBy.Hand); }
    }

    float keyBeat, held;
    /// <summary>Somebody keeps the button down instead of pressing it again and again.</summary>
    public bool Holding => held > 0;
    public void Input(Hands hands, float dt)
    {
        hovering = Took = false; Presses = true; Grip = hands.Grip;
        if (!Listening) return; if (Show.Finale.Running) { Show.Finale.Input(hands, dt); return; } if (Show.Blocking) return;
        // A mouse that nobody uses is still somewhere. On a laptop with a touch screen it even jumps to every tap.
        foreach (var f in hands.All) if (f.Id == 0 ? hands.Grip == Grip.Mouse : f.Down || f.Ended) { Reach(f, dt); if (f.Began && f.Pressing) hands.Pressed(); }
        if (hands.Steers) { Glove.Input(hands, dt); pointer = Glove.At; hovering = Glove.Busy; }
        if (hands.KeyBegan) { keyBeat = -.30f; Game.Press(PressBy.Hand); if (hands.Grip == Grip.Pad) Buzz.Play(Buzz.Kind.Tick); } else if (hands.KeyHeld) { keyBeat += dt; while (keyBeat > 0) { keyBeat -= 1 / 8f; held = .4f; Game.Press(PressBy.Hand); } }

        Ride over = hands.Steers ? Glove.Aim : null; if (hovering && !hands.Steers) { var v = Rides.At(Game, pointer, Slack * (float)Game.Now.Reach, View); over = v?.View as Ride; }
        for (int l = 0; l < 6; l++) for (int s = 0; s < 2; s++) foreach (var v in Game.Queue((Lane)l, (Side)s)) if (v.View is Ride r) { if (r == over && !r.Hover) { r.Squash.V += .8f; } r.Hover = r == over; }
        Button.Hover = hovering && !hands.Steers && Button.Hit(pointer); var mouse = hands.All[0]; Presses = mouse.Down ? mouse.Pressing && !mouse.OnRoad : Button.Hover || hovering && Game.Cart != null && Life.HitCart(pointer);
    }

    // ---- every frame -------------------------------------------------------------------------

    public void Step(float dt)
    {
        time += dt; idle += dt; sinceArrival += dt; held -= dt;
        // Hit-stop: the world holds its breath for a few hundredths of a second. The rules do not notice.
        if (stop > 0 && !Calm) { stop -= dt; dt *= .12f; }
        View.Calm = Calm; Sparks.Calm = Calm; Ink.BoilSize = Calm ? 0 : 1; Ink.FlashSize = NoFlash ? .22f : 1; Button.Steady = NoFlash;

        Show.Step(dt); Town.Step(dt); View.Step(Town.TopY, dt); Day.Step(Show.Lanes(LanesOpen), dt);
        Button.Filled = Game.Signal; Button.Needed = Game.Now.SignalSize; Button.Level = Game.WaveLevel; Button.Charge = (float)Game.Wave; Button.Place(View); Button.Step(dt); Ticker.Step(dt);
        Rides.Night = Loot.Night = Life.Night = Day.Night; Rides.PuddleSize = Game.Now.PaintChance > 0 ? .56f + .10f * (Game.Node("paint2")?.Level ?? 0) : 0; Rides.PuddleLeft = Mathf.Max(2.2f, -View.FreeLeft - .8f); Rides.PuddleRight = Mathf.Max(2.2f, View.FreeRight - .8f);
        Rides.Step(Game, View, dt); Loot.Step(View, dt); Life.Coffee = (Game.Node("coffee")?.Level ?? 0) > 0; View.Pair = Together; Life.Step(Game, View, Button, dt);
        var swept = Show.Finale.Running ? null : Life.Sweep(Game, View, Loot, dt); if (swept?.C != null && !swept.C.Taken) { Game.Collect(swept.C); Sound.Play("sweep", .22f, Feel.Rnd(.9f, 1.2f), 0, .2f); }
        Crowd(); Glove.Step(dt);
        Sparks.Season(View, Town.Season, 0, dt); Sparks.Step(dt); Words.Step(dt);

        if (!Show.OwnsOtto)
        {
            var (at, size) = Home; Otto.Size = size; Otto.X = at.x; Otto.Y = at.y; Otto.Roll = 0;
        }
        if (Together)
        {
            // They wait together now: on the other side of the button, or behind him where there is no room for that.
            Rhoda.Size = Otto.Size * .96f; Rhoda.Flip = !View.Tall; if (View.Tall) { Rhoda.X = Otto.X + .12f * Otto.Size; Rhoda.Y = Otto.Y + 1.42f * Otto.Size; } else { Rhoda.X = Mathf.Min(2.85f * View.Size, View.FreeRight - 1.2f * Rhoda.Size); Rhoda.Y = Otto.Y; }
            Rhoda.LookAt = MathF.Sin(time * .4f) > -.2f ? Otto.Head : new Vector2(0, Town.CafeY + 1.2f); Rhoda.Run = Otto.Run; if (Otto.Happy > .9f && Rhoda.Happy <= 0) { Rhoda.Happy = 1; Rhoda.Jump(.8f); } Rhoda.Step(dt);
        }
        Otto.Run = Game.S.Run; if (!Show.Finale.Running) Otto.LookAt = hovering || time - lastOpen < 2 ? pointer : new Vector2(0, Town.CafeY + 1.2f); Otto.Bored = idle > 14 && !Show.Finale.Running; Otto.Step(dt);
        comboAge += dt; combo = Feel.Ease(combo, 0, 12, dt); Energy = Feel.Ease(Energy, 0, .11f, dt); Listen(dt);
    }

    /// <summary>Sounds that belong to a change of state rather than to an event.</summary>
    void Listen(float dt)
    {
        if (release > 0 && (release -= dt) <= 0) Sound.Play("press_up", .22f, Feel.Rnd(.94f, 1.08f), 0, .05f);
        if (Game.WaveLevel != wave) { Sound.Play(Game.WaveLevel > wave ? "wave_up" : "wave_lost", Game.WaveLevel > wave ? .5f : .22f, Game.WaveLevel >= 3 ? 1.16f : 1, 0, .3f); wave = Game.WaveLevel; }
        if (wasGreen && !Button.IsGreen) Sound.Play("red", .20f); wasGreen = Button.IsGreen;
        // A good sweep is rung up once it is over.
        if (comboAge < .75f) banked = false; else if (!banked) { banked = true; if (comboCount >= 6) Sound.Play("cash", .42f, Mathf.Min(1.2f, .94f + comboCount * .006f), Pan(Otto.X)); }
        bool away = Show.Away; float night = Day.Night, space = Town.Open[5]; int waiting = Mathf.Min(60, Game.Waiting);
        Sound.Loop("amb_day", away ? 0 : .9f * (1 - night)); Sound.Loop("amb_night", away ? 0 : .9f * night * (1 - .6f * space)); Sound.Loop("amb_space", away ? 0 : .8f * space * night); Sound.Loop("engine", away || Rides.Quiet ? 0 : waiting / 60f * .8f);
    }

    /// <summary>Otto's place beside the button and his size there. Never off the picture: on a narrow screen he stands a little closer and is smaller.</summary>
    public (Vector2 at, float size) Home
    {
        get { bool laden = Otto.Wears && Otto.Run >= 6; float size = View.Size * (View.Tall ? laden ? .77f : .84f : 1); return (new Vector2(Mathf.Max((laden ? -2.84f : -3.05f) * View.Size, View.FreeLeft + Otto.Back * size), View.FreeBottom + (View.Tall ? .74f : .60f) * View.Size), size); }
    }

    /// <summary>After the ending the two of them stand at the kerb.</summary>
    public bool Together => Game.Walked && !Show.Finale.Running && !Show.OwnsOtto;

    /// <summary>Too much cargo on the road: equal pieces that lie close together become one pile.</summary>
    void Crowd()
    {
        var all = Loot.Drops; if (all.Count < 70) return;
        for (int i = 0; i < all.Count; i++)
            for (int j = i + 1; j < all.Count; j++)
            {
                var a = all[i]; var b = all[j]; if (!a.Landed || !b.Landed || a.C.Item != b.C.Item || a.Lane != b.Lane || a.C.Painted != b.C.Painted || a.C.Sunk != b.C.Sunk) continue;
                Game.Merge(a.C, b.C); a.Pop.V += 6; Loot.Forget(b.C); return;
            }
    }

    public void Draw()
    {
        var v = View; Ink.Left = v.Left; Ink.Right = v.Right; Ink.Bottom = v.Bottom; Ink.Top = v.Top; float night = Day.Night; ref readonly var mood = ref Day.Now;
        Ink.Begin();
        Town.DrawBack(Ink, v, mood); if (v.Across) Life.DrawCart(Ink, true); Town.DrawGround(Ink, v, mood);
        var watch = Otto.Head;
        for (int l = 5; l >= 0; l--)
        {
            if (Town.Open[l] < .05f) continue;
            Life.DrawHole(Ink, l); Rides.Draw(Ink, Game, v, l, watch); Life.DrawMoles(Ink, l); Life.DrawSweeper(Ink, l); if (l == 0) Life.DrawTruck(Ink);
            for (int s = 0; s < 2; s++) { int n = Rides.Beyond(Game, l, s, v, out float y); if (n > 0 && !Show.Finale.Running) Life.DrawSign(Ink, s == 0 ? v.FreeLeft + .46f : v.FreeRight - .46f, y, n, s == 1); }
        }
        Life.DrawCrew(Ink, v); Loot.Draw(Ink, v, Otto.ShellTop);
        Show.Finale.DrawBehind(Ink); Ink.On(Layer.Front); if (Together && v.Tall) Rhoda.Draw(Ink, night);
        // On a narrow screen he stands so close that his flowers are in front of the button.
        bool near = v.Tall && !Show.OwnsOtto; if (!Show.HideOtto && !near) Otto.Draw(Ink, night); Show.Finale.DrawFront(Ink); Ink.On(Layer.Front); if (Together && !v.Tall) Rhoda.Draw(Ink, night); if (!v.Across) Life.DrawCart(Ink, false); Button.Draw(Ink, night); Life.DrawPigeons(Ink, Button); if (near) Otto.Draw(Ink, night);
        Sparks.Draw(Ink); Glove.Draw(Ink); Words.Draw(Ink, View.FreeLeft, View.FreeRight); Combo();
        Show.Draw(Ink);
        Ink.End(mood.Far, mood.Near, time);
    }

    void Combo()
    {
        if (comboAge > 1.05f || comboCount <= 0) return;
        float fade = comboAge > .75f ? 1 - (comboAge - .75f) / .3f : 1, s = (.50f + Mathf.Min(.45f, comboCount * .014f)) * (1 + combo * .22f) * Mathf.Lerp(1, View.Size, .5f);
        string sum = "+" + Num.Short(comboSum); float wide = Ink.Wide(sum) * s, room = View.FreeRight - View.FreeLeft - .3f; if (wide > room) { s *= room / wide; wide = room; }
        Ink.On(Layer.Words); float x = Mathf.Clamp(comboAt.x, View.FreeLeft + .15f + wide / 2, View.FreeRight - .15f - wide / 2), y = comboAt.y + (1 - fade) * .5f;
        Ink.Write(sum, x, y, s, Feel.Fade(Paint.Lettuce, fade)); if (comboCount >= 5) Ink.Write("×" + comboCount, x, y + s * .95f, s * .55f, Feel.Fade(Paint.Butter, fade));
    }
}
