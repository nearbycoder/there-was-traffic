using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>Darkness with two soft round holes in it: one spotlight for the flower, one for Mabel.</summary>
public sealed class FlowerDusk : VisualElement
{
    const int Across = 30, Down = 20; const float Beyond = 220;
    Vector3 first, second;

    public FlowerDusk() { pickingMode = PickingMode.Ignore; this.Css("fl-dusk"); generateVisualContent += Draw; }

    /// <summary>x, y and radius of both lights.</summary>
    public void Light(Vector3 a, Vector3 b) { first = a; second = b; MarkDirtyRepaint(); }

    void Draw(MeshGenerationContext c)
    {
        float w = contentRect.width + 2 * Beyond, h = contentRect.height + 2 * Beyond; if (!(w > 10)) return; var m = c.Allocate((Across + 1) * (Down + 1), Across * Down * 6);
        float Hole(Vector2 p, Vector3 l, float deep) => 1 - deep * Feel.Smooth(1.15f - (p - (Vector2)l).magnitude / l.z);
        for (int y = 0; y <= Down; y++) for (int x = 0; x <= Across; x++)
        {
            var p = new Vector2(x * w / Across - Beyond, y * h / Down - Beyond); FlowerPiece.Corner(m, p, 0, 0, Feel.Hex(0x1d0f36, (byte)(222 * Hole(p, first, .66f) * Hole(p, second, .94f))));
        }
        for (int y = 0; y < Down; y++) for (int x = 0; x < Across; x++) { int a = y * (Across + 1) + x, b = a + Across + 1; FlowerPiece.Three(m, a, a + 1, b + 1); FlowerPiece.Three(m, a, b + 1, b); }
    }
}

/// <summary>The little play around one flower: loves me, loves me not, what came of it, and the way into the bouquet.</summary>
public sealed class FlowerStage : VisualElement
{
    enum Act { Off, Coming, Plucking, Holding, Loves, LovesNot, Telling, Leaving }
    const char firm = '\u00A0'; static readonly char[] gaps = { ' ', '\n' };

    readonly FlowerDusk dusk = new(); readonly FlowerBed bed = new(); readonly VisualElement touch, rays, yes, no, loves, lovesNot, bloom, card, flag; readonly Label title, line, perk, note;
    FlowerPlant plant; FlowerResult result; Act act; bool held, full; int plucked; float t, time, due, since, big, letters, sheet, fromSize; Vector2 middle, from; Spring grow = new(1), shine = new(0);

    /// <summary>For stars and confetti, and how many of its units one unit of this element is.</summary>
    public Glitter Glitter; public float Zoom = 1;
    public bool Calm, NoFlash;
    /// <summary>The last petal is off. True: she loves him.</summary>
    public event Action<bool> Decided;
    /// <summary>Where a flower stands in the bouquet, plain or in full bloom.</summary>
    public Func<int, bool, (Vector2 Head, float Turn, float Size)> Goal;
    /// <summary>The flower has arrived in the bouquet, and the play is over.</summary>
    public event Action<FlowerResult> Arrived;

    public bool On => act != Act.Off;
    /// <summary>Until the answer is known nobody leaves.</summary>
    public bool Busy => act is Act.Coming or Act.Plucking or Act.Holding or Act.Loves or Act.LovesNot;

    public FlowerStage()
    {
        this.Css("fl-all").With(dusk, touch = Ui.Box("fl-touch").Solid(), rays = Ui.Pic("fx_rays", "fl-rays"), bed, yes = Word("loves me", "fl-yes"), no = Word("loves me not", "fl-no"));
        this.With(loves = Ui.Pic("w_loves", "fl-shout"), lovesNot = Ui.Pic("w_lovesnot", "fl-shout"), bloom = Ui.Pic("w_bloom", "fl-shout"));
        Add(card = Ui.Box("fl-told",
            Ui.Box(null, title = Ui.Text("", "h fl-told-name"), line = Ui.Text("", "fl-told-line")),
            Ui.Box("fl-told-good", perk = Ui.Text("", "fl-told-perk"), note = Ui.Text("", "fl-told-note")),
            Ui.Button("fr_yellow", "fl-told-next", Leave, Ui.Text("Into the bouquet", "h btn-text"), Ui.Glyph("pad_a", "glyph-go")),
            flag = Ui.Pic("fr_flag", "fl-told-flag")).Frame("fr_paper").Solid());
        touch.RegisterCallback<PointerDownEvent>(e => { held = true; Hurry(); }); touch.RegisterCallback<PointerUpEvent>(e => held = false);
        touch.RegisterCallback<PointerLeaveEvent>(e => held = false); touch.RegisterCallback<PointerCancelEvent>(e => held = false);
        pickingMode = PickingMode.Ignore; this.Visible(false);
    }

    /// <summary>Fat letters in front of their own thick outline. One label cannot do it: the outline would eat into the letters.</summary>
    static VisualElement Word(string text, string css) => Ui.Box("fl-word", Ui.Text(text, "h fl-word-ink"), Ui.Text(text, "h fl-word-face").Css(css));

    /// <summary>
    /// middle and big: the flower's head and its size. words, apart and letters: where he loves me and loves me not take turns, how far apart and how large.
    /// shout: the big answer. told: the card that says what he has got. mabel: the light on her.
    /// </summary>
    public void Lay(Vector2 middle, float big, Vector2 words, float apart, float letters, Rect shout, Rect told, Vector3 mabel)
    {
        this.middle = middle; this.big = big; this.letters = letters; sheet = told.width; dusk.Light(new Vector3(middle.x, middle.y + big * .3f, big * 3.1f), mabel); loves.Put(shout); lovesNot.Put(shout); bloom.Put(shout); card.Put(told);
        float r = big * 5.6f; rays.Put(new Rect(middle.x - r / 2, middle.y - r / 2, r, r)); yes.Put(new Rect(words.x - apart - 250, words.y - 60, 500, 120)); no.Put(new Rect(words.x + apart - 250, words.y - 60, 500, 120));
        if (act == Act.Telling) schedule.Execute(Write).StartingIn(60); // Turned while the card shows: its lines are broken anew as soon as the new letters are in place.
    }

    /// <summary>Takes over the flower that he has picked. before: what Game.Flower said until now.</summary>
    public void Begin(FlowerPlant picked, FlowerResult result, int before)
    {
        this.result = result; full = before == 2; plant = new FlowerPlant(picked.Flower, result.Petals) { At = picked.At, Size = picked.Size, Lean = picked.Lean, Tall = picked.Tall }; from = plant.Middle; fromSize = picked.Size;
        bed.Plants.Clear(); bed.Plants.Add(plant); plucked = 0; grow = new Spring(1); shine = new Spring(0); rays.style.opacity = 0; Quiet(); this.Visible(true); dusk.AddToClassList("in"); Go(Act.Coming);
    }

    void Go(Act next) { act = next; t = 0; }
    void Quiet() { foreach (var e in new[] { yes, no, loves, lovesNot, bloom, card }) e.RemoveFromClassList("in"); }

    // ---- plucking -------------------------------------------------------------------------------

    /// <summary>The same with a button: down for a tap, and held for a finger that stays.</summary>
    public void Steer(bool down, bool holds) { held = holds; if (down) Hurry(); }

    /// <summary>A tap: the next petal at once, or on with the play.</summary>
    public void Hurry()
    {
        switch (act)
        {
            case Act.Coming: if (t > .35f) t = Mathf.Max(t, 1); break;
            case Act.Plucking: if (since > .07f) Pluck(); break;
            case Act.Loves: if (t > 1.1f) Tell(); break;
            case Act.LovesNot: if (t > .8f) Tell(); break;
            case Act.Telling: if (t > 1.6f) Leave(); break;
        }
    }

    void Pluck()
    {
        bool loved = plucked % 2 == 0; bed.Drop(plant.Pluck()); plucked++; since = 0; int left = plant.Left;
        due = left switch { 0 => 0, 1 => .78f, 2 => .56f, 3 => .42f, _ => Mathf.Max(.11f, .34f * Mathf.Pow(.86f, plucked)) };
        Note(plucked - 1 - Mathf.Max(0, (result.Petals - 5) / 2), left == 0 ? 1 : .8f); Burst("fx_petal", plant.Middle, 2, 130, 16, .6f, 240);
        var (now, then) = loved ? (yes, no) : (no, yes); then.RemoveFromClassList("in"); now.AddToClassList("in"); now.style.fontSize = letters * (left < 3 ? 1.36f - .12f * left : 1);
        Ui.Pop(now, 1.5f, loved ? -.5f : .5f, 1.5f); if (left == 0) Go(Act.Holding);
    }

    /// <summary>The notes climb a scale of five, however many petals there are.</summary>
    static void Note(int step, float volume)
    {
        int octave = Mathf.FloorToInt(step / 5f), note = step - octave * 5; if (octave > 0 && note < 2) { note += 5; octave--; }
        Sound.Play("petal_" + (note + 1), volume, Mathf.Pow(2, octave), 0, 0);
    }

    // ---- the answer -------------------------------------------------------------------------------

    void Answer()
    {
        var p = plant.Middle; Quiet(); held = false; Decided?.Invoke(result.Bloom); bed.Blow(p, big * (result.Bloom ? 9 : 5));
        if (!result.Bloom) { lovesNot.AddToClassList("in"); plant.Tall.V -= 1.5f; Sound.Play("lovesnot", .9f); Burst("fx_puff_a", p, 5, big * 1.2f, big * .4f, .6f, -60); Go(Act.LovesNot); return; }
        loves.AddToClassList("in"); plant.Bloomed = true; plant.Tall = new Spring(.5f) { V = 9 }; grow = new Spring(.6f) { V = 8 }; Sound.Play("loves", .95f); Sound.Play("bloom", .7f);
        Glitter.Puff("fx_ring", p * Zoom, big * .8f * Zoom, big * 7 * Zoom, .42f); if (!NoFlash) Glitter.Puff("fx_burst", p * Zoom, big * 2.4f * Zoom, big * 2.6f * Zoom, .22f, Paint.Butter);
        Burst("fx_heart", p, 16, big * 4.6f, big * .30f, 1.15f, 170); Burst("fx_petal", p, 20, big * 5.4f, big * .16f, 1.1f, 300); Burst("fx_star", p, 9, big * 5, big * .22f, .9f, 200);
        Glitter.Confetti(p * Zoom, 54, big * 5.6f * Zoom, 90, 200); Go(Act.Loves);
    }

    void Burst(string icon, Vector2 at, int count, float speed, float size, float life, float fall) => Glitter.Burst(icon, at * Zoom, count, speed * Zoom, size * Zoom, life: life, fall: fall * Zoom);

    /// <summary>Full bloom comes as a second surprise.</summary>
    void Bloom() { if (bloom.ClassListContains("in")) return; loves.RemoveFromClassList("in"); bloom.AddToClassList("in"); Sound.Play("land_shiny", .6f); }

    /// <summary>The card: what he has got, what it does, and whether that is any news.</summary>
    void Tell()
    {
        if (result.Bloom) Bloom(); flag.Visible(result.New); Write();
        card.AddToClassList("in"); Sound.Play(result.New || result.Better ? "found" : "pop_2", .6f); Go(Act.Telling);
    }

    void Write()
    {
        var f = Content.Flowers[result.Flower]; float room = sheet * .88f, inner = sheet * .83f;
        title.Say(f.Name); line.Say(Fit(line, f.Line, room)); note.Say(Fit(note, News(), inner));
        perk.Say(result.Better ? Grey(Fit(perk, Doubled(f.Perk, f.Bloom), inner)) : Fit(perk, result.Bloom || full ? f.Bloom : f.Perk, inner));
    }

    string News() =>
        result.Better ? "In full bloom now. Twice as good." :
        result.New ? result.Bloom ? "In full bloom. Twice as good as usual." : "A nice one to have." :
        !full ? "He has this one already. Now it has a friend." :
        result.Bloom ? "His was in full bloom already. Now it has a friend." : "His is in full bloom already. That one stays.";

    /// <summary>The text in as many lines of about the same length as this label needs for this width.</summary>
    static string Fit(Label l, string text, float width) =>
        FlowerSheet.Even(text, (int)(text.Length * width / Mathf.Max(1, l.MeasureTextSize(text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x)));

    /// <summary>"All cargo +10%" and "All cargo +20%" become "All cargo +10% → +20%". Firm spaces hold these three together when the text is broken into lines.</summary>
    static string Doubled(string now, string then)
    {
        var a = now.Split(' '); var b = then.Split(' '); int i = 0; while (i < b.Length - 1 && i < a.Length - 1 && a[i] == b[i]) i++;
        b[i] = $"{a[i]}{firm}→{firm}{b[i]}"; return string.Join(" ", b);
    }

    /// <summary>Greys out what the flower did until now: the word before the first firm space.</summary>
    static string Grey(string text)
    {
        int end = text.IndexOf(firm), from = text.LastIndexOfAny(gaps, end) + 1; return text.Insert(end, "</color>").Insert(from, "<color=#9a8bb5>");
    }

    void Leave()
    {
        if (act != Act.Telling) return; Quiet(); dusk.RemoveFromClassList("in"); rays.style.opacity = 0;
        from = plant.Middle; fromSize = plant.Size; plant.Mend(1); Sound.Play("sweep", .5f, 1.1f); Go(Act.Leaving);
    }

    /// <summary>Clears the stage at once.</summary>
    public void Stop() { act = Act.Off; held = false; Quiet(); bed.Plants.Clear(); dusk.RemoveFromClassList("in"); this.Visible(false); }

    // ---- every frame ------------------------------------------------------------------------------

    public void Step(float dt)
    {
        if (act == Act.Off) return; t += dt; time += dt; since += dt; if (act == Act.Leaving) { Fly(dt); bed.Step(dt); return; }
        float size = big, shake = 0, come = 1; bool droops = false; int left = plant.Left;
        switch (act)
        {
            case Act.Coming: come = Feel.BackOut(t / .62f); if (t > 1.05f) { due = 0; Go(Act.Plucking); } break;
            case Act.Plucking: if (left < 4) { size *= 1.2f - .05f * left; shake = 3.3f - 1.1f * left; } due -= dt * (held && since > .12f ? 3.4f : 1); if (due <= 0) Pluck(); break;
            case Act.Holding: size *= 1.2f; shake = 2.6f; if (t > .5f) Answer(); break;
            case Act.Loves: if (t > .85f) Bloom(); if (t > 1.55f) Tell(); break;
            case Act.LovesNot: droops = t < .8f; if (t > .85f) plant.Mend(dt * 7); if (t > 1.6f) Tell(); break;
            case Act.Telling: if (!plant.Bloomed) plant.Mend(dt * 7); break;
        }
        Move(dt, size, shake * (Calm ? .3f : 1), droops, come); bed.Step(dt);
    }

    /// <summary>The flower sways in the spotlight, trembles when it matters, and lets its head hang when the answer is no.</summary>
    void Move(float dt, float size, float shake, bool droops, float come)
    {
        if (droops) plant.Lean.To(46, 1.1f, .5f, dt); else plant.Lean.To(Mathf.Sin(time * 1.7f) * (Calm ? 1 : 3), 2.1f, .26f, dt);
        plant.Tall.To(1, 2.9f, .28f, dt); plant.Head.To(1, 3.2f, .3f, dt); grow.To(1, 2.4f, .34f, dt); plant.Size = Mathf.LerpUnclamped(fromSize, size * (plant.Bloomed ? FlowerPlant.Full : 1), come) * grow.X;

        // Its foot is placed as if it stood upright, so that leaning moves the head and not the stem.
        float lean = plant.Lean.X; plant.Lean.X = 0; plant.Hang(Vector2.LerpUnclamped(from, middle, come) - new Vector2(0, Mathf.Sin(Mathf.Clamp01(come) * Mathf.PI) * big * .35f)); plant.Lean.X = lean;
        plant.At += new Vector2(Mathf.Sin(time * 47), Mathf.Cos(time * 39)) * shake;

        shine.To(plant.Bloomed ? 1 : 0, 1.6f, .9f, dt); rays.style.opacity = Mathf.Clamp01(shine.X) * .30f; if (!plant.Bloomed) return;
        plant.Glow = .62f + .12f * Mathf.Sin(time * 3); if (!Calm) rays.style.rotate = new Rotate(time * 14);
    }

    /// <summary>In a bow through the air to its place in the bouquet.</summary>
    void Fly(float dt)
    {
        float u = Mathf.Clamp01(t / .72f), e = Feel.Smooth(u); var goal = Goal(result.Flower, result.Bloom || full);
        var bend = (from + goal.Head) / 2 - new Vector2(0, big * 1.6f); var p = Vector2.Lerp(Vector2.Lerp(from, bend, e), Vector2.Lerp(bend, goal.Head, e), e);
        plant.Size = Mathf.Lerp(fromSize, goal.Size, e); plant.Turn = Mathf.Lerp(0, goal.Turn, e) + Mathf.Sin(u * Mathf.PI) * 24; plant.Lean.X = 0; plant.Hang(p);
        if (Feel.Chance(dt * 32)) Burst(result.Bloom ? "fx_star" : "fx_petal", p, 1, 60, big * .13f, .5f, 120); if (u >= 1) Land(goal.Head, goal.Size);
    }

    void Land(Vector2 at, float size)
    {
        var done = result; Stop(); Glitter.Puff("fx_ring", at * Zoom, size * .6f * Zoom, size * 5 * Zoom, .34f); Burst(done.Bloom ? "fx_heart" : "fx_petal", at, 9, size * 4, size * .30f, .8f, 300);
        Sound.Play(done.Bloom ? "land_shiny" : "land_2", .7f); Arrived?.Invoke(done);
    }
}
