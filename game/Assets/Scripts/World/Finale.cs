using System;
using System.Collections.Generic;
using UnityEngine;

namespace Traffic;

/// <summary>
/// The ending. The street goes quiet, presses walk Otto over the crossing while the drivers watch and the sun comes up, and every
/// lane he reaches joins in with its instrument. And behind the café there turns out to be another street, with another button.
/// </summary>
public sealed class Finale
{
    enum Scene { None, Hush, Walk, Cheer, Table, Talk, Rise, Credits, Leave, Done }

    // When each bar of the music begins, in seconds (art/audio/music.py prints them). Everything here happens by this clock: two bars to
    // reach the crossing, two for every lane, four from the kerb to the table, eight for the two of them, and the last chord.
    static readonly float[] Bars = { .17f, 2.84f, 5.34f, 7.72f, 10.06f, 12.38f, 14.67f, 16.95f, 19.23f, 21.49f, 23.74f, 25.98f, 28.22f, 30.46f, 32.71f, 34.95f, 37.19f, 39.49f, 42.21f, 44.59f, 46.92f, 49.23f, 51.56f, 53.90f, 56.28f, 58.95f, 62.31f, 69.31f };
    const int Crossing = 2, Over = 14, Meeting = 18, Behind = 23, Chord = 26;
    const string Score = "m_finale";

    // How far it is to the kerb, how many seconds he walks for one press, and how many he remembers.
    const float Approach = 2.2f, PerPress = .9f, Remembers = 1.7f;
    const float Small = .82f, Seated = .72f, TableX = 2.98f, TableSize = 1.5f, SeatX = 1.46f, SeatHigh = .52f, ChairOut = .24f;

    readonly Street street; readonly Art table; readonly List<Ride>[] jam = new List<Ride>[6]; readonly Crosswalk blue = new() { Hue = .50f, Stub = true, Layer = Layer.Back };
    readonly List<(Ride ride, float at)> honks = new();
    Scene scene; float t, song, flow, steps, way, beat, quiet, seat, give, hearts, blueIn, trail; int step, line, danced; Vector2 home, eye, eyeTo; float close, closeTo, rate, homeSize, since;
    bool given;

    public Finale(Street street) { this.street = street; table = Atlas.Get("cafe_table"); }

    public bool Running => scene is not (Scene.None or Scene.Done);
    /// <summary>True while presses move him.</summary>
    public bool Walking => scene == Scene.Walk;
    /// <summary>The piece for the ending is on. Not yet in the silence before the first step.</summary>
    public bool Tune => Running && scene != Scene.Hush && song < Bars[^1] - .6f;
    /// <summary>Its last chord has faded: the credits have the tune of the street.</summary>
    public bool Encore => Running && scene == Scene.Credits && !Tune;
    /// <summary>What is being said right now, and who says it. Null when nobody speaks.</summary>
    public Bubble? Says { get; private set; }
    /// <summary>The credits are on. Whoever shows them sets CreditsOver at the end.</summary>
    public bool Rolling => scene == Scene.Credits;
    public bool CreditsOver;

    View View => street.View; Snail Otto => street.Otto; Snail Rhoda => street.Rhoda; Town Town => street.Town;
    float Kerb => Town.CafeY - Town.DoorStep;
    /// <summary>0 to 1: the table has grown to the size the last scene needs.</summary>
    float Set => Mathf.Clamp01((tableSize - 1) / (TableSize - 1));
    float Floor => Kerb + .22f + .16f * Set;
    Vector2 Seat(int side) => new(TableX + side * SeatX, Floor);
    float Whole => Approach + Kerb + .55f;

    void Go(Scene to) { scene = to; t = 0; step = 0; since = song; }
    /// <summary>True once in this scene, as soon as its time has come. Call in the order of the script.</summary>
    bool At(float time) { if (step != cue || t < time) { cue++; return false; } step++; cue++; return true; }
    int cue;
    /// <summary>When a beat of a bar comes, counted from the beginning of this scene.</summary>
    float On(int bar, float beat = 0) { bar += (int)(beat / 4); beat %= 4; return Bars[bar] + (Bars[bar + 1] - Bars[bar]) * beat / 4 - since; }
    /// <summary>How many beats the music has played, four to a bar.</summary>
    float Beats { get { int i = 0; while (i < Bars.Length - 2 && song >= Bars[i + 1]) i++; return 4 * (i + (song - Bars[i]) / (Bars[i + 1] - Bars[i])); } }

    /// <summary>Moves the music on by one frame. While he crosses it plays only as long as he walks, and winds down like a record when he stops.</summary>
    void Play(float dt)
    {
        bool go = scene != Scene.Walk || steps > 0; flow = Mathf.MoveTowards(flow, go ? 1 : 0, dt * (go ? 5 : 2)); song += dt * flow; steps = Mathf.Max(0, steps - dt * flow); Music.Wind(Score, flow);
        // The picture follows what can be heard, gently. If the two have lost each other, the music jumps.
        float heard = Music.At(Score); if (heard < 0 || flow < 1) return;
        float off = heard - song; if (Mathf.Abs(off) > 1) Music.Seek(Score, song); else song += Mathf.Clamp(off, -.1f, .1f) * 1.5f * dt;
    }

    /// <summary>Every lane he has reached moves to its instrument.</summary>
    void Dance()
    {
        int now = Mathf.FloorToInt(Beats); if (now == danced || flow < .5f) return; danced = now; if (song >= Bars[Chord]) return;
        for (int l = 0; l <= lane; l++)
        {
            int n = 0; foreach (var r in street.Rides.Waiting(street.Game, l)) { if (Mathf.Abs(r.X) > View.Right + 2) continue; bool heavy = (now + l) % 2 == 0; r.Squash.V += heavy ? 5.5f : 2.6f; r.Tilt.V += (now + n++) % 2 == 0 ? 15 : -15; }
        }
    }

    void See(Vector2 at, float w, float h, float speed) { eyeTo = at; closeTo = View.CloseFor(w, h); rate = speed; }

    public void Begin()
    {
        if (Running) return;
        song = flow = steps = way = seat = give = hearts = blueIn = trail = 0; given = false; CreditsOver = false; Says = null; line = 0; lane = danced = -1; honks.Clear(); rate = 0; Go(Scene.Hush); Music.Load(Score);
        street.GiveBack(); street.Button.Walk = true; street.Button.Green(); street.Ticker.Fixed = "WALK"; street.Words.Clear(); street.Rides.Quiet = true;
        Otto.Gave = false; Rhoda.Got = false; Rhoda.Wears = false; Rhoda.Flip = true; Rhoda.Run = street.Game.S.Run; Sound.Play("green", .8f, .75f); Music.Duck(0);
    }

    /// <summary>One press by the player.</summary>
    public void Press()
    {
        if (scene == Scene.Hush && t > 1.6f) Go(Scene.Walk);
        if (scene != Scene.Walk) return;
        quiet = 0; steps = Mathf.Min(steps + PerPress, Remembers);
        street.Button.Press(1, false, false); street.Button.Display.Show("WALK", 2, null, false, true); Root();
        Sound.Any("press", 4, .40f, .80f + .35f * way / Whole, 0, .05f); Sound.Play("walk_step", .55f, .9f + .3f * way / Whole, 0, .42f);
    }

    /// <summary>With every press somebody in the jam cheers him on.</summary>
    void Root()
    {
        Ride who = null; int n = 0; for (int l = Mathf.Max(0, lane - 1); l <= Mathf.Min(5, lane + 1); l++) foreach (var r in street.Rides.Waiting(street.Game, l)) if (Mathf.Abs(r.X) < View.Right - .6f && Mathf.Abs(r.X) > 1 && Feel.Chance(1f / ++n)) who = r;
        if (who == null) return;
        who.Squash.V += 4.5f; who.Flash = .22f; var at = who.Middle;
        street.Sparks.Add(new Sparks.Mote { Art = Feel.Chance(.25f) ? street.Sparks.Heart : street.Sparks.Notes[Feel.Chance(.5f) ? 0 : 1], X = at.x + Feel.Rnd(-.3f, .3f), Y = who.Y + who.Art.Height + .1f, VX = Feel.Rnd(-.15f, .15f), VY = .9f, Size = Feel.Rnd(.40f, .58f), Life = 1.2f, Color = Paint.White, Fx = Fx.Lit, Layer = Layer.Air, Sway = .5f });
    }

    public void Input(Hands hands, float dt)
    {
        bool began = hands.KeyBegan, held = hands.KeyHeld;
        foreach (var f in hands.All) { if (f.Began && !f.OnUi) { began = true; if (f.Touch) Buzz.Play(Buzz.Kind.Tick); } if (f.Down && !f.OnUi) held = true; }
        Holding = held; if (hands.KeyBegan && hands.Grip == Grip.Pad) Buzz.Play(Buzz.Kind.Tick);
        if (began) { beat = -.32f; street.Game.Press(PressBy.Hand); }
        else if (held) { beat += dt; while (beat > 0) { beat -= 1 / 6f; street.Game.Press(PressBy.Hand); } }
    }
    /// <summary>The player is holding the button down: the credits hurry up.</summary>
    public bool Holding { get; private set; }

    // ---- the script --------------------------------------------------------------------------

    public void Step(float dt)
    {
        if (!Running) return;
        if (rate == 0) { eye = eyeTo = View.StageMiddle; close = closeTo = 1; rate = 1.6f; }
        // From the first step to the last chord the scenes run on the clock of the music.
        float was = song; if (scene != Scene.Hush) { Play(dt); Dance(); }
        t += scene is Scene.Cheer or Scene.Table or Scene.Talk or Scene.Rise ? song - was : dt; cue = 0;
        switch (scene)
        {
            case Scene.Hush: Hush(dt); break;
            case Scene.Walk: Walk(dt); break;
            case Scene.Cheer: Cheer(dt); break;
            case Scene.Table: Arrive(dt); break;
            case Scene.Talk: Talk(dt); break;
            case Scene.Rise: Rise(dt); break;
            case Scene.Credits: Roll(dt); break;
            case Scene.Leave: Leave(); break;
        }
        if (!Running) return;
        float k = 1 - MathF.Exp(-rate * dt); eye = Vector2.Lerp(eye, eyeTo, k); close = Mathf.Exp(Mathf.Lerp(Mathf.Log(close), Mathf.Log(closeTo), k));
        View.Focus = eye; View.Close = close; View.FocusWeight = 1;
        street.Button.Hold = scene is Scene.Rise or Scene.Credits or Scene.Leave ? 0 : 1;
        street.Button.Sink = Feel.Ease(street.Button.Sink, scene is Scene.Hush or Scene.Walk ? 0 : 1, 2.4f, dt);
        Town.HideTable = true; tableSize = Feel.Ease(tableSize, TableSize, 1.2f, dt);
        Rhoda.Step(dt); if (blueIn > 0) { blue.Step(dt); }
        for (int i = honks.Count - 1; i >= 0; i--) if (t > honks[i].at) { var r = honks[i].ride; honks.RemoveAt(i); Honk(r, 1); }
        if (hearts > 0 && Feel.Chance(dt * 5)) Heart(Feel.Chance(.5f) ? Otto.Head : Rhoda.Head, .55f);
    }
    float tableSize = 1;

    void Hush(float dt)
    {
        (home, homeSize) = street.Home;
        Place(0); Otto.LookAt = t < .9f ? new Vector2(0, Town.CafeY + 1.5f) : t < 1.7f ? new Vector2(Mathf.Sin(t * 5) * 9, 2) : Town.CafeY * Vector2.up;
        if (t > .25f) See(new Vector2(home.x * .42f, home.y + 1.5f * View.Size), 6.0f * View.Size, 4.9f * View.Size, 1.5f);
        // Everybody turns to look at him, one after the other.
        if (At(.85f)) { street.Rides.Watching = true; for (int l = 0; l < 6; l++) foreach (var r in street.Rides.Waiting(street.Game, l)) { r.Squash.V += Feel.Rnd(1.4f, 3.2f); } Sound.Play("hover", .5f, .6f); }
        if (At(1.05f)) { Otto.Startle(); Sound.Play("tick", .3f, .8f); }
        if (At(2.1f)) Otto.Nod();
        if (t > 3 && Mathf.Repeat(t, 2.4f) < dt) { street.Button.Press(1, false, false); street.Button.Display.Show(Feel.Chance(.5f) ? "PRESS" : "WALK", 2, null, true); }
    }

    /// <summary>Puts him where he is after so much of the way.</summary>
    void Place(float w)
    {
        if (w < Approach)
        {
            float k = Feel.Smooth(w / Approach); Otto.X = Mathf.Lerp(home.x, 0, k); Otto.Y = Mathf.Lerp(home.y, -.25f, k * k); Otto.Size = Mathf.Lerp(homeSize, Small, k);
        }
        else { Otto.X = MathF.Sin((w - Approach) * 1.9f) * .10f; Otto.Y = -.25f + (w - Approach); Otto.Size = Small; }
        Otto.Roll = 0; Otto.Tucked = 0; Otto.Flip = false;
    }

    /// <summary>How far he is when the music has played for so long: at the edge of a lane whenever that lane joins in.</summary>
    float Reached(float s)
    {
        float Edge(int l) => l < 6 ? Approach + .30f + Town.Pitch * l : Whole;
        if (s < Bars[Crossing]) return Edge(0) * s / Bars[Crossing];
        for (int l = 0; l < 6; l++) { float a = Bars[Crossing + 2 * l], b = Bars[Crossing + 2 * l + 2]; if (s < b) return Mathf.Lerp(Edge(l), Edge(l + 1), (s - a) / (b - a)); }
        return Whole;
    }

    int lane = -1; float looked;
    void Walk(float dt)
    {
        if (step == 0) { step = 1; quiet = 0; }
        if (song > Bars[Over] - .9f) steps = 1;      // the last step over the kerb he takes by himself
        // A snail moves in waves: stretch, pull up, stretch. One to a beat.
        float beats = Beats; way = Mathf.Clamp(Reached(song) + .024f * MathF.Sin(beats * 6.2832f), way, Whole); Place(way); Otto.Creep(beats + .25f, flow); trail = Mathf.Max(trail, Otto.Y);
        quiet += dt; if (quiet > 2.6f) { quiet = .4f; street.Button.Display.Show("PRESS", 2, null, true); street.Button.Nope(); }
        float done = Mathf.Clamp01((way - Approach) / (Whole - Approach)); street.Day.Dawn = Mathf.Max(street.Day.Dawn, Feel.Smooth((done - .10f) / .85f));
        See(new Vector2(Mathf.Lerp(Otto.X * .7f, 0, done), Otto.Y + 1.0f + .25f * done), View.Tall ? 6.4f : 9, 8.0f, 2.2f);
        // He looks both ways. Then he looks again.
        looked += dt * flow; float side = MathF.Sin(looked * 1.15f); Otto.LookAt = MathF.Abs(side) > .35f ? new Vector2(Mathf.Sign(side) * 6, Otto.Y + .6f) : new Vector2(.3f, Town.CafeY + 1.5f);
        int at = Mathf.Clamp(Mathf.FloorToInt((beats - 4 * Crossing) / 8), -1, 5); if (at > lane) { lane = at; Greet(at); }
        if (song >= Bars[Over]) { way = Whole; Otto.Crawl = 0; Go(Scene.Cheer); }
    }

    /// <summary>The drivers on both sides of him say hello, as quietly as their vehicles can.</summary>
    void Greet(int l)
    {
        Ride a = null, b = null; foreach (var r in street.Rides.Waiting(street.Game, l)) { if (r.Dir > 0) { if (a == null || r.S < a.S) a = r; } else if (b == null || r.S < b.S) b = r; }
        int n = 0; foreach (var r in new[] { a, b })
        {
            if (r == null || r.S > 5) continue;
            r.Squash.V += 2.6f; r.Tilt.V += r.Dir * 26; r.Flash = .30f; var (_, sound, pitch) = Street.HonkOf(r); if (n++ == 0) Sound.Play(sound, .20f, .72f * pitch, street.Pan(r.X));
            var at = r.Middle; street.Sparks.Add(new Sparks.Mote { Art = l % 2 == 0 ? street.Sparks.Notes[n % 2] : street.Sparks.Heart, X = at.x, Y = r.Y + r.Art.Height + .15f, VY = .75f, Size = .62f, Life = 1.5f, Color = Paint.White, Fx = Fx.Lit, Layer = Layer.Air, Sway = .5f });
        }
        Sound.Play("node_" + Mathf.Clamp(l + 1, 1, 5), .30f, l == 5 ? 1.12f : 1);
    }

    void Honk(Ride r, float size)
    {
        var (word, sound, pitch) = Street.HonkOf(r); var p = r.Middle; r.Squash.V += 4.5f; r.Tilt.V += Feel.Rnd(-70, 70); r.Flash = .5f; Sound.Play(sound, .42f, pitch * Feel.Rnd(.9f, 1.15f), street.Pan(r.X), .05f);
        street.Words.Say(word, p.x + Feel.Rnd(-.3f, .3f), r.Y + r.Art.Height + Feel.Rnd(.2f, .5f), .62f * size, 1.0f); if (Feel.Chance(.6f)) street.Sparks.Confetti(p.x, r.Y + r.Art.Height * .7f, 7, 5, .8f);
    }

    void Cheer(float dt)
    {
        Otto.LookAt = new Vector2(MathF.Sin(t * 3) * 4, 0);
        if (At(0))
        {
            // He is over. The whole jam lets go at once.
            honks.Clear(); for (int l = 0; l < 6; l++) { int n = 0; foreach (var r in street.Rides.Waiting(street.Game, l)) if (Mathf.Abs(r.X) < 7.5f && n++ < 5) honks.Add((r, .10f + (5 - l) * .09f + Feel.Rnd(0, .75f))); }
            Sound.Play("cheer", .95f); View.Shake(.07f); Otto.Jump(1.1f); Otto.Happy = 1.4f; Town.CafeBounce = 1; street.Sparks.Wave(0, Otto.Y + .5f, 2.3f, Feel.Fade(Paint.White, .7f), .45f);
            for (int s = -1; s <= 1; s += 2) street.Sparks.Confetti(s * 3.2f, Kerb - 1, 34, 9, 1.1f, 90 - s * -18, 60);
        }
        See(new Vector2(0, Kerb - .6f), View.Tall ? 8.4f : 13, 8.4f, 2.6f);
        if (At(.95f)) { Otto.Jump(.9f); Otto.Happy = 1.4f; street.Sparks.Confetti(0, Otto.Y + 1, 26, 7); }
        if (At(1.7f)) { Otto.Jump(.6f); }
        if (At(2.7f)) Otto.Nod();
        if (At(3.3f)) Go(Scene.Table);
    }

    void Arrive(float dt)
    {
        // They reach their chairs one beat into the bar that holds its breath, and look up with the strings.
        float sit = On(Meeting - 1, 1), look = On(Meeting); var from = new Vector2(0, Kerb + .30f); float k = Feel.Smooth(t / sit); bool there = t >= sit;
        if (t < dt * 1.5f) Rhoda.X = TableX + 9;
        if (!there)
        {
            var p = Vector2.Lerp(from, Seat(-1), k); Otto.X = p.x; Otto.Y = p.y; Otto.Size = Mathf.Lerp(Small, Seated, k); Otto.Crawl = 1.3f; Otto.LookAt = new Vector2(TableX, Kerb + 1);
            p = Vector2.Lerp(new Vector2(TableX + (View.Tall ? 5.5f : 7.5f), Kerb + .26f), Seat(1), k); Rhoda.X = p.x; Rhoda.Y = p.y; Rhoda.Size = Seated; Rhoda.Crawl = 1.3f; Rhoda.LookAt = new Vector2(TableX, Kerb + 1);
        }
        Town.Lamps = Mathf.MoveTowards(Town.Lamps, 1, dt * .7f);
        See(new Vector2(TableX, Kerb + 1.55f), View.Tall ? 6.0f : 8.8f, 5.0f, 1.7f);
        // They hop onto their chairs at the same moment, and only then look up.
        if (At(sit)) { Otto.Crawl = Rhoda.Crawl = 0; Otto.Jump(.8f); Rhoda.Jump(.8f); Sound.Play("pop_1", .5f); }
        if (there) { seat = Mathf.Min(1, seat + dt * 4); Sit(); Otto.LookAt = Rhoda.LookAt = new Vector2(TableX, Kerb + .3f); }
        if (t > look) Eyes();
        if (At(look)) { Otto.Startle(); Rhoda.Startle(); Sound.Play("tick", .3f, 1.2f); }
        if (At(look + .9f)) { Go(Scene.Talk); line = 0; }
    }

    void Sit() { var a = Seat(-1); var b = Seat(1); float up = SeatHigh * Feel.BackOut(seat); Otto.X = a.x; Otto.Y = a.y + up; Rhoda.X = b.x; Rhoda.Y = b.y + up; }
    void Eyes() { Otto.LookAt = Rhoda.Head; Rhoda.LookAt = Otto.Head; }

    void Talk(float dt)
    {
        Eyes(); Town.Lamps = 1; var lines = Content.Messages["end"]; float lean = Says == null ? 0 : (Says.Value.From == Who.Otto ? -1 : 1) * (View.Tall ? .75f : .35f); See(new Vector2(TableX + lean, Kerb + 1.65f), View.Tall ? 5.6f : 8.0f, 4.7f, 1.0f);
        float at = .2f; int now = -1;
        for (int i = 0; i < lines.Length; i++) { float stay = 1.9f + lines[i].Text.Length * .060f; if (t >= at && t < at + stay) now = i; at += stay + .35f; }
        if (now >= 0) { if (now != line - 1) { line = now + 1; Says = lines[now]; (lines[now].From == Who.Otto ? Otto : Rhoda).Nod(); } } else Says = null;
        float after = t - at; if (after < 0) return;
        // No words for the rest.
        if (after > .15f) { Otto.Happy = Mathf.Max(Otto.Happy, .9f); if (after > 1.2f) Rhoda.Happy = Mathf.Max(Rhoda.Happy, 1); }
        if (after > .35f && !given && street.Game.S.Run >= 3) { if (give == 0) { Otto.Gave = true; Sound.Play("petal_3", .5f); } give = Mathf.Min(1, give + dt * 1.15f); if (give >= 1) { given = true; Rhoda.Got = true; Rhoda.Jump(.5f); Sound.Play("bloom", .55f); for (int i = 0; i < 7; i++) Heart(Rhoda.Head, .7f); } }
        if (after > 1.4f) hearts = 1;
        if (after > 2.6f && t > On(Behind)) Go(Scene.Rise);
    }

    void Heart(Vector2 at, float size) => street.Sparks.Add(new Sparks.Mote { Art = street.Sparks.Heart, X = at.x + Feel.Rnd(-.35f, .35f), Y = at.y + .25f, VX = Feel.Rnd(-.3f, .3f), VY = Feel.Rnd(.5f, 1f), Size = size * Feel.Rnd(.6f, 1.1f), Life = Feel.Rnd(1.1f, 1.8f), Color = Paint.White, Fx = Fx.Lit, Layer = Layer.Air, Sway = .5f });

    // Behind the café: six more lanes, in the order she has had to cross them.
    readonly Spring[] hers = new Spring[6]; Spring yard, herSide;
    void Rise(float dt)
    {
        // One of her lanes on every beat, her button on the first beat of the last line, and both streets in the picture for the last chord.
        Eyes(); float last = On(Behind, 7), stomp = On(Behind + 2), wide = On(Behind + 2, 2);
        if (At(0))
        {
            for (int i = 0; i < 6; i++) hers[i] = new Spring(0); yard = herSide = new Spring(0); Jam(); street.Rides.Extend(street.Game, 32); Town.OnHers = DrawHers; blue.Display.Show("WAIT", 60); blue.Needed = 24; blue.Filled = 0;
        }
        yard.To(t > .55f ? 1 : 0, 1.5f, .7f, dt); Town.YardOut = Mathf.Max(0, yard.X);
        for (int i = 0; i < 6; i++)
        {
            if (At(On(Behind, 1 + i))) { Sound.Play("build", .34f, .9f + i * .07f, 0, .05f); Sound.Play("arrive_" + Street.LaneName(5 - i), .30f, 1, i % 2 == 0 ? -.4f : .4f); View.Shake(.03f); Town.CafeBounce = .7f; }
            hers[i].To(t > On(Behind, 1 + i) ? 1 : 0, 1.5f, .50f, dt); Town.Hers[i] = Mathf.Max(0, hers[i].X);
        }
        herSide.To(t > last ? 1 : 0, 1.5f, .55f, dt); Town.HerOut = Mathf.Max(0, herSide.X);
        if (At(stomp)) { blueIn = .01f; Sound.Play("pop_2", .8f); Sound.Play("press_stomp", .6f); View.Shake(.06f); blue.Press(1, true, false); }
        if (blueIn > 0) blueIn = Mathf.Min(1, blueIn + dt * 2.6f);
        // Up over the roof with the lanes, stop at her button, then back until both streets fit.
        float top = Town.HersY(6);
        if (t < .35f) See(new Vector2(TableX * .6f, Kerb + 2.2f), View.Tall ? 6.5f : 11, 6.4f, 1.2f);
        else if (t < last) See(new Vector2(0, top + .9f), View.Tall ? 8 : 15, 9.5f, 2.0f);
        else if (t < wide) See(new Vector2(0, top + 2.1f), View.Tall ? 6.4f : 10.5f, 6.6f, 2.1f);
        else { float low = View.FreeBottom * .96f, high = top + Town.HerPavement + 3.6f; See(new Vector2(0, (low + high) / 2), View.Tall ? 15 : 24, high - low, 1.35f); }
        if (At(stomp + .95f)) { blue.Display.Show("WAIT", 60); blue.Press(1, false, false); Sound.Play("press_2", .35f); }
        if (At(On(Chord) + 2)) { hearts = 0; CreditsOver = false; Go(Scene.Credits); }
    }

    void Jam()
    {
        int n = 100;
        for (int l = 0; l < 6; l++)
        {
            jam[l] ??= new List<Ride>(); jam[l].Clear();
            for (int s = -1; s <= 1; s += 2) for (float at = Rides.Edge; at < 32; n++) { var r = street.Rides.Extra(l, -s, n); r.X = s * (at + r.Nose); at += r.Nose + r.Tail + Rides.Gap; jam[l].Add(r); }
        }
    }

    void DrawHers(Ink ink, int kind, float y)
    {
        if (kind == 6)
        {
            if (blueIn <= 0) return; float k = Feel.BackOut(blueIn); blue.Size = 1.22f * k; blue.X = 0; blue.Y = y + .42f + 1.62f * blue.Size; blue.Draw(ink, street.Day.Night); ink.On(Layer.Back); return;
        }
        Slime(ink, y, y + Town.Pitch, 1);
        foreach (var r in jam[kind]) if (r.Dir < 0) { r.Y = y + Rides.FarRow; street.Rides.DrawExtra(ink, r, View); }
        foreach (var r in jam[kind]) if (r.Dir > 0) { r.Y = y + Rides.NearRow; street.Rides.DrawExtra(ink, r, View); }
    }

    /// <summary>What a snail leaves behind.</summary>
    void Slime(Ink ink, float from, float to, float strength)
    {
        for (float y = Mathf.Ceil(from / .19f) * .19f; y < to; y += .19f)
        {
            int i = Mathf.RoundToInt(y / .19f); float x = MathF.Sin((y + .25f) * 1.9f) * .10f + (Feel.Hash(i) - .5f) * .16f, w = .17f + .10f * Feel.Hash(i + 99), glint = Mathf.Max(0, MathF.Sin(t * 1.3f - i * .37f) - .72f) * 2.2f;
            ink.Draw(Atlas.Disc, Pose.At(x, y, w, .055f), Feel.Fade(Feel.Hex(0xe9fff6), (.40f + glint) * strength)); ink.Draw(Atlas.Disc, Pose.At(x - w * .3f, y + .014f, w * .34f, .016f), Feel.Fade(Paint.White, .75f * strength));
        }
    }

    void Roll(float dt)
    {
        Eyes(); if (Feel.Chance(dt * .5f)) Heart(Otto.Head, .5f); street.Sparks.Calm = street.Calm;
        float low = View.FreeBottom * .96f, high = Town.HersY(6) + Town.HerPavement + 3.6f; See(new Vector2(0, (low + high) / 2), View.Tall ? 15 : 24, high - low, .95f);
        if (CreditsOver) { Go(Scene.Leave); street.Show.Shut(new Vector2(TableX, Kerb + 1.1f), 16); Sound.Play("goback", .5f, 1.1f); }
    }

    void Leave()
    {
        Eyes(); if (!street.Show.Dark) return;
        // Back at the kerb, the two of them. It is morning.
        scene = Scene.Done; Says = null; hearts = blueIn = 0; tableSize = 1; seat = 0; trail = 0; Town.HideTable = false; Town.YardOut = Town.HerOut = Town.Lamps = 0; for (int i = 0; i < 6; i++) Town.Hers[i] = 0; Town.OnHers = null;
        street.Rides.ClearExtras(); foreach (var l in jam) l?.Clear(); street.Rides.Watching = street.Rides.Quiet = false; street.Button.Walk = false; street.Button.Hold = street.Button.Sink = 0; street.Ticker.Fixed = null; Otto.Gave = true; Rhoda.Got = true; Otto.Crawl = Rhoda.Crawl = 0;
        View.Close = 1; View.FocusWeight = 0; View.Snap(); street.Words.Clear(); street.Sparks.Clear();
        street.Game.FinishWalk(); foreach (var c in new List<Cargo>(street.Game.Loose)) if (c.View == null) street.Game.Collect(c);
        Ended?.Invoke(); street.Show.Open(new Vector2(0, View.FreeBottom + 1.4f * View.Size), 13);
    }
    /// <summary>Raised while the screen is dark, when everything is back at the kerb.</summary>
    public Action Ended;

    // ---- drawing -----------------------------------------------------------------------------

    /// <summary>What belongs behind Otto: his trail, the chairs, and Rhoda.</summary>
    public void DrawBehind(Ink ink)
    {
        if (!Running) return; float night = street.Day.Night;
        if (way > 0) { ink.On(Layer.Loot); Slime(ink, -.25f, Mathf.Min(trail, Kerb + .30f), 1); }
        ink.On(Layer.Front); var look = Look.Plain(night); look.Fx = Fx.None; var at = Pose.At(TableX, Floor, tableSize); ink.Shadow(TableX, Floor, (1.15f + ChairOut * Set) * tableSize, .10f * tableSize, .20f);
        foreach (var p in table.Parts) if (p.Name.StartsWith("chair")) Drawing.Part(ink, p, at.Move(Mathf.Sign(p.At.x) * ChairOut * Set, 0), look);
        if (scene is Scene.Table or Scene.Talk or Scene.Rise or Scene.Credits or Scene.Leave) Rhoda.Draw(ink, night);
    }

    /// <summary>What belongs in front of him: the table, and the flowers on their way.</summary>
    public void DrawFront(Ink ink)
    {
        if (!Running) return;
        ink.On(Layer.Front); var look = Look.Plain(street.Day.Night); look.Fx = Fx.None; var at = Pose.At(TableX, Floor, tableSize); bool flowers = street.Game.S.Run >= 3 && scene is not (Scene.Hush or Scene.Walk or Scene.Cheer);
        foreach (var p in table.Parts) if (!p.Name.StartsWith("chair") && !(flowers && p.Name == "vase")) Drawing.Part(ink, p, p.Name == "candle" && flowers ? at.Move(.18f, 0) : at, look); Drawing.Lights(ink, table, at, Mathf.Max(.35f, street.Day.Night));
        if (give > 0 && !given)
        {
            float k = Feel.Smooth(give); var a = Otto.Hand; var b = Rhoda.Hand; var p = Vector2.Lerp(a, b, k); p.y += MathF.Sin(k * 3.1416f) * .95f; Snail.DrawFlowers(ink, street.Game.S.Run, Pose.At(p.x, p.y, Mathf.Lerp(Seated, -Seated, k) < 0 ? -Seated : Seated, Seated).Turn(MathF.Sin(k * 3.1416f) * -24));
        }
    }
}
