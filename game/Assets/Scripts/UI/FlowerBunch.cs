using UnityEngine;
using UnityEngine.UIElements;
using Pointer = UnityEngine.UIElements.PointerType;

namespace Traffic;

/// <summary>Otto's bouquet: room for all fourteen flowers in a traffic cone, and a plate that tells about them. The ones he is missing are paper cut-outs.</summary>
public sealed class FlowerBunch : VisualElement
{
    // From back to front: place in Content.Flowers, and where the head is: -1 to 1 across, 0 to 1 up.
    static readonly (int Flower, float X, float Y)[] places =
    {
        (11, -.80f, .76f), (12, .80f, .76f), (2, -.41f, .95f), (1, .41f, .95f), (9, 0, 1), (3, -.60f, .50f), (10, .60f, .50f),
        (0, -.20f, .62f), (4, .20f, .62f), (5, -.95f, .27f), (13, .95f, .27f), (7, -.46f, .16f), (8, .46f, .16f), (6, 0, .24f)
    };

    readonly FlowerPlant[] plants = new FlowerPlant[places.Length]; readonly Vector2[] heads = new Vector2[places.Length]; readonly Spring[] grown = new Spring[places.Length];
    readonly float[] wait = new float[places.Length]; readonly int[] state = new int[places.Length];
    readonly FlowerBed bed = new(); readonly FlowerCanvas cone, greens; readonly VisualElement touch, words, count; readonly Label title, line, perk, many, blooms;
    Vector2 mouth; Color32 paper; float size, time; int looked = -1, letters = 30; bool held;

    /// <summary>Fewer movements.</summary>
    public bool Calm;
    /// <summary>Tells about the bouquet, or about the flower he is looking at. It has its own place, in front of everything.</summary>
    public readonly VisualElement Plate;

    public FlowerBunch()
    {
        pickingMode = PickingMode.Ignore; this.Css("fl-all"); for (int i = 0; i < plants.Length; i++) bed.Plants.Add(plants[i] = new FlowerPlant(places[i].Flower, 6));
        this.With(bed, greens = new FlowerCanvas(null, FlowerStall.Greens), cone = new FlowerCanvas("fl-standing", FlowerStall.Cone), touch = Ui.Box("fl-canvas").Solid());
        words = Ui.Box("fl-plate-words", title = Ui.Text("", "h fl-plate-name"), line = Ui.Text("", "fl-plate-line"), perk = Ui.Text("", "fl-plate-perk"));
        count = Ui.Box("fl-count", many = Ui.Text("", "h fl-count-many"), blooms = Ui.Text("", "fl-count-blooms")); Plate = Ui.Box("fl-plate", words, count).Frame("fr_card").Solid();
        touch.RegisterCallback<PointerMoveEvent>(e => { if (e.pointerType == Pointer.mouse || held) Look(Near(e.localPosition)); });
        touch.RegisterCallback<PointerDownEvent>(e => { held = true; Look(Near(e.localPosition), true); });
        touch.RegisterCallback<PointerUpEvent>(e => held = false);
        touch.RegisterCallback<PointerLeaveEvent>(e => { held = false; if (e.pointerType == Pointer.mouse) Look(-1); });
    }

    /// <summary>The room for the heads, the places of the cone and the plate, the size of one flower, how many letters fit in a line of the plate, and the colour of the cut-outs.</summary>
    public void Lay(Rect heads, Rect cone, Rect plate, float size, float k, int letters, Color32 paper)
    {
        this.size = size; this.letters = letters; this.paper = paper; mouth = new Vector2(cone.center.x, cone.y + 14 * k); this.cone.Put(cone, k); Plate.Put(plate);
        greens.Put(new Rect(mouth.x - cone.width * .7f, cone.y + 16 * k - cone.width * .62f, cone.width * 1.4f, cone.width * .62f), k);
        for (int i = 0; i < places.Length; i++) this.heads[i] = new Vector2(heads.center.x + places[i].X * heads.width / 2, heads.yMax - places[i].Y * heads.height);
        float r = size * .62f; touch.Put(new Rect(heads.x - r, heads.y - r, heads.width + 2 * r, heads.height + 2 * r)); Tell(); Stand();
    }

    /// <summary>Fills in what he owns. With sprout the flowers grow in one after the other.</summary>
    public void Show(Game game, bool sprout = false)
    {
        int have = 0, full = 0;
        for (int i = 0; i < plants.Length; i++)
        {
            int s = state[i] = game.Flower(places[i].Flower); if (s > 0) have++; if (s > 1) full++; plants[i].Missing = s == 0; plants[i].Bloomed = s > 1; plants[i].Glow = s > 1 ? .55f : 0;
            if (sprout) { grown[i] = new Spring(0); wait[i] = .22f + .035f * i; }
        }
        many.Say($"{have} of {plants.Length}"); blooms.Say(full == 0 ? "none in full bloom" : full == plants.Length ? "all in full bloom" : full + " in full bloom"); Order(); Tell(); Stand();
    }

    /// <summary>Where a flower stands: the middle of its head, its turn and its size.</summary>
    public (Vector2 Head, float Turn, float Size) Place(int flower, bool bloom) { int i = Slot(flower); return (heads[i], Turn(i), size * (bloom ? FlowerPlant.Full : 1)); }

    /// <summary>A flower has just been put in, and the others make room for it.</summary>
    public void Landed(int flower)
    {
        int i = Slot(flower); grown[i].V += 5; Ui.Pop(count, 1.1f); Ui.Pop(cone, .35f);
        for (int j = 0; j < plants.Length; j++) if (j != i) { var d = heads[j] - heads[i]; plants[j].Lean.V += Mathf.Sign(d.x) * 43 * size / Mathf.Max(size, d.magnitude); }
        Look(i);
    }

    public void Forget() => Look(-1);
    /// <summary>The counter has been knocked.</summary>
    public void Hop() => Ui.Pop(cone, .5f, 0, 1.5f);

    static int Slot(int flower) { for (int i = 0; i < places.Length; i++) if (places[i].Flower == flower) return i; return 0; }
    float Turn(int i) => Mathf.Atan2(heads[i].x - mouth.x, mouth.y - heads[i].y + size * .35f) * Mathf.Rad2Deg * .92f;

    int Near(Vector3 at)
    {
        var p = (Vector2)at + new Vector2(touch.resolvedStyle.left, touch.resolvedStyle.top); int best = -1; float least = size * .70f;
        for (int i = plants.Length - 1; i >= 0; i--) { float d = (heads[i] - p).magnitude; if (d < least) { least = d; best = i; } }
        return best;
    }

    void Look(int i, bool tapped = false)
    {
        if (i == looked && !(tapped && i >= 0)) return; bool other = i != looked; looked = i; Order(); if (other) Tell(); if (i < 0) return;
        plants[i].Lean.V += Feel.Rnd(-70f, 70f); grown[i].V += tapped ? 3.4f : 1.6f; Sound.Play(tapped ? "petal_" + (1 + i % 7) : "hover", tapped ? .34f : .2f, Feel.Rnd(.97f, 1.03f), 0, .05f);
    }

    /// <summary>The cut-outs stand behind the flowers he has, and the one he looks at comes to the front.</summary>
    void Order()
    {
        bed.Plants.Clear(); foreach (var p in plants) if (p.Missing) bed.Plants.Add(p); foreach (var p in plants) if (!p.Missing) bed.Plants.Add(p);
        if (looked >= 0) { bed.Plants.Remove(plants[looked]); bed.Plants.Add(plants[looked]); }
    }

    void Tell()
    {
        bool none = looked < 0; int s = none ? 0 : state[looked]; Plate.EnableInClassList("about", !none); Plate.EnableInClassList("missing", !none && s == 0); perk.Visible(!none); Ui.Pop(words, .22f);
        if (none) { title.Say("Otto's bouquet"); line.Say("For Rhoda. Eventually."); return; }
        var f = Content.Flowers[places[looked].Flower]; title.Say(f.Name); line.Say(FlowerSheet.Even(s == 0 ? "Not in the bouquet yet." : f.Line, letters)); perk.Say(FlowerSheet.Even(s == 2 ? f.Bloom : f.Perk, letters * 11 / 12));
    }

    public void Step(float dt)
    {
        time += dt;
        for (int i = 0; i < plants.Length; i++)
        {
            if (wait[i] > 0) { wait[i] -= dt; continue; }
            grown[i].To(i == looked ? 1.16f : 1, 2.6f, .42f, dt); plants[i].Lean.To(Calm ? 0 : Mathf.Sin(time * 1.15f + i * 2.1f) * 2.6f, 1.7f, .22f, dt);
        }
        Stand(); bed.Step(dt);
    }

    /// <summary>Every flower hangs at its place from its head. The stems of those he has run together in the cone.</summary>
    void Stand()
    {
        for (int i = 0; i < plants.Length; i++)
        {
            var p = plants[i]; int s = state[i]; float g = Mathf.Max(0, grown[i].X); p.Alpha = Mathf.Clamp01(g * 2); p.Size = size * g * (s == 2 ? FlowerPlant.Full : s == 0 ? 1.22f : 1); p.Turn = Turn(i);
            p.Paper = i == looked ? Color32.Lerp(paper, Paint.White, .5f) : paper; p.Hang(Vector2.Lerp(mouth, heads[i], Mathf.Clamp01(g)));
            p.Foot = s > 0 ? new Vector2(mouth.x + (heads[i].x - mouth.x) * .16f, mouth.y + size * .12f) : null;
        }
    }
}
