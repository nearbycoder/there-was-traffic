using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>A round medallion with the picture of a node on it, and a bead for every level. It is always 100 units wide; whoever uses it scales it.</summary>
sealed class ShellMedal : VisualElement
{
    readonly VisualElement picture = Ui.Box("pic sh-picture"), lane = Ui.Box("pic sh-lane"), second; readonly Label number; readonly List<VisualElement> beads = new();

    public ShellMedal() { pickingMode = PickingMode.Ignore; AddToClassList("sh-medal"); this.Frame("fr_round").With(picture, lane, second = Ui.Box("sh-second", number = Ui.Text("", "h sh-second-text"))); }

    /// <summary>Several nodes share a picture. A sign tells the lane, a number the second pigeon from the first.</summary>
    public void Wear(string id)
    {
        bool scenic = id.StartsWith("scenic_"), again = id[^1] is > '1' and <= '9'; Wear("nd_" + (scenic ? "scenic" : id.TrimEnd('1', '2', '3', '4')), scenic ? "up_" + id[7..] : null, again ? id[^1..] : null);
    }

    public void Wear(string icon, string sign, string count)
    {
        Ui.Show(picture, icon); lane.Visible(sign != null); if (sign != null) Ui.Show(lane, sign); second.Visible(count != null); if (count != null) number.Say(count);
    }

    /// <summary>The beads sit on the rim, around the top. A node with a single level has none.</summary>
    public void Levels(int level, int most)
    {
        if (most < 2) most = 0; while (beads.Count < most) { var b = Ui.Box("sh-bead"); beads.Add(b); Add(b); }
        for (int i = 0; i < beads.Count; i++)
        {
            var b = beads[i]; b.Visible(i < most); b.EnableInClassList("full", i < level);
            float a = (-90 + (i - (most - 1) / 2f) * 25) * Mathf.Deg2Rad; b.style.left = 50 + Mathf.Cos(a) * 47; b.style.top = 49 + Mathf.Sin(a) * 47;
        }
    }

    /// <summary>The bead of this level jumps.</summary>
    public void Bead(int level) { if (level > 0 && level <= beads.Count) Ui.Pop(beads[level - 1], 3); }

    public void Paint(Color coin, Color drawing) { style.unityBackgroundImageTintColor = coin; picture.style.unityBackgroundImageTintColor = lane.style.unityBackgroundImageTintColor = drawing; }
}

/// <summary>One medallion on the spiral: what it shows, and how it moves when something happens to it.</summary>
sealed class ShellNode
{
    static readonly Color asleep = new(.62f, .55f, .76f), dozing = new(.74f, .68f, .85f), butter = Feel.Hex(0xfff0bd);

    public readonly Node Data; public readonly VisualElement Root; public readonly ShellGlow Halo = new(); public readonly ShellMedal Medal = new();
    readonly VisualElement tag; readonly Label price; Spring size = new(0), wide = new(1); float label = 1, flash; bool moved = true;

    public int Index => Data.Index;
    public Vector2 Spot => ShellSpiral.Spot(Index);
    /// <summary>Due: it belongs into the picture. Shown: it has hopped in.</summary>
    public bool Due, Shown;
    /// <summary>A finger is on it.</summary>
    public bool Held;
    /// <summary>In reach, not full, and he has the Patience for it.</summary>
    public bool Can { get; private set; }
    /// <summary>Half its width in interface units.</summary>
    public float Radius { get; private set; } = 50;

    public ShellNode(Node data)
    {
        Data = data; tag = Ui.Box("sh-tag", Ui.Pic("ic_patience", "sh-tag-glass"), price = Ui.Text("", "h sh-tag-text")); Root = Ui.Box("sh-node", Medal, tag); Halo.Visible(false); Root.Visible(false);
        // The lane sign or the number sits on the side where the price of the node above it doesn't hang down.
        Medal.Wear(data.Def.Id); var ahead = ShellSpiral.Ahead(ShellSpiral.Angle(Index)); Medal.EnableInClassList("left", ahead.x * ahead.y < 0);
    }

    /// <summary>Hops onto the spiral, or is there at once.</summary>
    public void Show(bool hop) { if (Shown) return; Shown = moved = true; Root.Visible(true); Halo.Visible(true); size = hop ? new Spring(0) { V = 5 } : new Spring(1); }

    /// <summary>A squash and a spring back.</summary>
    public void Knock(float power) { size.V += 3.4f * power; wide.V -= 4.2f * power; moved = true; }
    /// <summary>A shrug: there is nothing to get here now.</summary>
    public void Refuse() { size.V -= 1.2f; wide.V += 3; moved = true; }
    /// <summary>The running light comes past: a hop, and its halo opens for a moment.</summary>
    public void Flash(float power) { Knock(power); flash = 1; }

    /// <summary>Puts on the clothes for its state.</summary>
    public void Look(int patience)
    {
        bool full = Data.Finished, owned = Data.Level > 0; Can = !full && Data.State != NodeState.Hidden && patience >= Data.Cost; var tone = ShellFloor.Tone(Index, 1);
        Medal.Paint(Can ? Color.white : owned ? Color.Lerp(Color.white, tone, full ? .17f : .30f) : asleep, Can || owned ? Color.white : dozing); Medal.Levels(Data.Level, Data.Max);
        Halo.Paint(Color.Lerp(tone, butter, Can ? .55f : .70f), full ? 1 : 0, Can ? 1 : owned ? .7f : 0);
        tag.Visible(!full); tag.Frame(Can ? "fr_yellow" : "fr_grey"); tag.EnableInClassList("can", Can); price.Say(Data.Cost.ToString()); moved = true;
    }

    /// <summary>Dark and without a price, until it is looked at again.</summary>
    public void Sleep() { Can = false; Medal.Paint(asleep, dozing); Halo.Paint(Color.clear, 0, 0); tag.Visible(false); moved = true; }

    /// <summary>Takes its place in the picture. The price never gets smaller than can be read.</summary>
    public void Put(float zoom, float least, float leastLabel)
    {
        Radius = Mathf.Max(least, ShellSpiral.Size(Index) * zoom) / 2; label = Mathf.Max(leastLabel, Radius / 54); moved = true;
        var p = Spot * zoom; Root.style.translate = Halo.style.translate = new Translate(p.x, p.y); tag.style.translate = new Translate(Length.Percent(-50), Radius * .50f);
    }

    public void Step(float dt, float time, bool chosen)
    {
        if (!Shown) return; float want = Held ? .93f : chosen ? 1.10f : 1;
        bool still = flash <= 0 && Mathf.Abs(size.X - want) + Mathf.Abs(wide.X - 1) < .002f && Mathf.Abs(size.V) + Mathf.Abs(wide.V) < .01f; if (still && !moved && !Can) return;
        size.To(want, 3.0f, .34f, dt); wide.To(1, 4.2f, .26f, dt); flash = Mathf.Max(0, flash - dt * 2.8f); moved = false;
        float breath = Can ? .5f + .5f * Mathf.Sin(time * 2.6f - Index * .55f) : 0, there = Mathf.Max(0, size.X), s = Radius / 50 * there, w = Mathf.Clamp(wide.X, .7f, 1.35f), coin = s * (1 + .035f * breath);
        Medal.style.scale = new Scale(new Vector2(coin * (2 - w), coin * w)); tag.style.scale = new Scale(Vector2.one * label * Mathf.Min(1.1f, there));
        Halo.style.scale = new Scale(Vector2.one * s * (1 + .10f * breath + .34f * flash * flash)); Halo.style.opacity = Can ? .72f + .28f * breath : 1;
    }
}

/// <summary>A soft round light with, if wanted, a ring. Drawn once at a width of 100 and then only scaled.</summary>
sealed class ShellGlow : VisualElement
{
    static readonly Color32 gold = Feel.Hex(0xffe29a);
    readonly ShellPen pen = new() { Soft = 1.2f }; Color tint; float ring, light;

    public ShellGlow() { pickingMode = PickingMode.Ignore; AddToClassList("sh-glow"); generateVisualContent += Draw; }

    public void Paint(Color tint, float ring, float light) { if (tint == this.tint && ring == this.ring && light == this.light) return; this.tint = tint; this.ring = ring; this.light = light; MarkDirtyRepaint(); }

    void Draw(MeshGenerationContext c)
    {
        var at = new Vector2(50, 50); int last = -1;
        if (light > 0) for (int i = 0; i <= 48; i++)
        {
            float a = ShellSpiral.Turn * i / 48; var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); int first = 0;
            for (int k = 0; k <= 6; k++) { float far = k / 6f; int d = pen.Dot(at + u * (46 + 62 * far), Feel.Fade(tint, .80f * light * (1 - far) * (1 - far))); if (k == 0) first = d; }
            if (last >= 0) for (int k = 0; k < 6; k++) pen.Quad(last + k, last + k + 1, first + k + 1, first + k);
            last = first;
        }
        if (ring > 0) pen.Ring(at, 51, 57, Feel.Fade(gold, ring)); pen.Hand(c);
    }
}

/// <summary>The inked ring around the chosen node. It springs from one to the next.</summary>
sealed class ShellRing : VisualElement
{
    readonly ShellPen pen = new() { Soft = 1.2f }; Spring x = new(0), y = new(0), r = new(0); bool here;

    public ShellRing() { pickingMode = PickingMode.Ignore; AddToClassList("sh-glow"); generateVisualContent += Draw; }

    void Draw(MeshGenerationContext c) { var at = new Vector2(50, 50); pen.Ring(at, 42, 62, Paint.Ink); pen.Ring(at, 52.6f, 59.4f, Paint.White); pen.Hand(c); }

    /// <summary>Around this node, or nowhere.</summary>
    public void Step(ShellNode on, float zoom, float time, float dt)
    {
        this.Visible(on != null); if (on == null) { here = false; return; }
        // Its place is kept in node widths, so that it stays on the node while the camera moves.
        if (!here) { here = true; x = new(on.Spot.x); y = new(on.Spot.y); r = new(on.Radius * 1.7f); }
        x.To(on.Spot.x, 4.2f, .62f, dt); y.To(on.Spot.y, 4.2f, .62f, dt); r.To(on.Radius * 1.10f, 3.4f, .42f, dt);
        style.translate = new Translate(x.X * zoom, y.X * zoom); style.scale = new Scale(Vector2.one * r.X / 50 * (1 + .012f * Mathf.Sin(time * 3.4f)));
    }
}
