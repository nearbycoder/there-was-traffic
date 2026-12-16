using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>One pigeonhole: a thing, how many of it came in this run, and the stamp once it is claimed.</summary>
public sealed class LostBox
{
    enum Look { None, Unknown, Few, Ready, Claimed }

    public readonly int Item; public readonly VisualElement Root, Thing;
    readonly VisualElement rays, stamp, pill, fill, glass; readonly Label number; Look look; int had = -1, pays = -1; bool held;

    public bool Ready => look == Look.Ready;

    public LostBox(int item, Action<LostBox> tap, Action<LostBox> point)
    {
        Item = item;
        Root = Ui.Box("lost-box", Ui.Box("lost-well").Frame("fr_well"), Ui.Box("lost-inside", Ui.Box("lost-glow", rays = Ui.Pic("fx_rays", "lost-rays")), Ui.Box("lost-floor"), Ui.Box("lost-depth")), Ui.Box("lost-ring"),
            Ui.Box("lost-hold", Ui.Box("lost-shadow"), Thing = Ui.Pic(Content.Items[item].Id, "lost-thing")), Ui.Text("?", "h lost-ask"), stamp = Ui.Pic("stamp_claimed", "lost-stamp"),
            pill = Ui.Box("lost-pill", Ui.Box("lost-pill-well", fill = Ui.Box("lost-pill-fill")), number = Ui.Text("", "h lost-pill-number"), glass = Ui.Pic("ic_patience", "lost-pill-glass"))).Solid();
        Root.AddToClassList("lost-in-" + Content.Lanes[item / Content.ItemsPerLane].Id); Ui.Tap(Root, () => tap(this), null).Look = on => { if (on) point(this); };
        Root.RegisterCallback<PointerEnterEvent>(e => { if (e.pointerType == UnityEngine.UIElements.PointerType.mouse) point(this); });
    }

    /// <summary>Takes over the numbers of the game. Only what is different is touched. True when the thing has just become ready.</summary>
    public bool Refresh(Game game)
    {
        if (held) return false; int has = game.Count(Item), need = game.Need(Item), worth = game.ClaimWorth(Item); var now = game.IsClaimed(Item) ? Look.Claimed : game.CanClaim(Item) ? Look.Ready : game.IsFound(Item) ? Look.Few : Look.Unknown;
        if (now == look && has == had && worth == pays) return false;
        var was = look; bool more = had >= 0 && has > had; look = now; had = has; pays = worth;
        if (was != now)
        {
            Root.EnableInClassList("lost-unknown", now == Look.Unknown); Root.EnableInClassList("lost-ready", now == Look.Ready); Root.EnableInClassList("lost-claimed", now == Look.Claimed);
            Ui.Show(glass, now == Look.Claimed ? "ic_check" : "ic_patience"); stamp.EnableInClassList("lost-in", now == Look.Claimed); ((Stop)Root.userData).Sign = now == Look.Ready ? "pad_a" : null;
        }
        number.Say(now switch { Look.Ready => "+" + worth, Look.Claimed => Num.Short(has), _ => has + "/" + need }); Ui.Fill(fill, has / (float)need);
        if (more && was != Look.None) { Ui.Pop(Thing, .5f, Feel.Rnd(-.2f, .2f)); Ui.Pop(pill, .6f); }
        return now == Look.Ready && was != Look.None;
    }

    /// <summary>The stamp comes down. Until it hits, the box stays as it is.</summary>
    public void Strike(Action hit)
    {
        held = true; stamp.AddToClassList("lost-in"); stamp.AddToClassList("lost-up"); stamp.schedule.Execute(() => stamp.RemoveFromClassList("lost-up")).StartingIn(20); stamp.schedule.Execute(() => { held = false; hit(); }).StartingIn(130);
    }

    public void Choose(bool on) => Root.EnableInClassList("lost-chosen", on);
    public void Shine(float turn) => rays.style.rotate = new Rotate(turn);
    public void Hop() => Ui.Pop(Thing, .55f, Feel.Any(-.5f, .5f), 1);
}

/// <summary>The shelves of one lane: a board with the sign and the rule, five pigeonholes, and a shutter for as long as the road is not there.</summary>
public sealed class LostBay
{
    // What is written on the shutters. The last words stay together, so that none of them ends up alone on a line.
    static readonly string[] notes = { "", "No road yet, so nobody's lost anything\u00a0on\u00a0it.", "Back in five minutes. That was a\u00a0while\u00a0ago.", "Closed. The key's at the bottom\u00a0of\u00a0it.", "Delayed. Please remain seated.", "Enquire upstairs." };

    public readonly int Lane; public readonly VisualElement Root, Shutter; readonly Label rule; readonly VisualElement glass; string said;
    /// <summary>The shutter is down: nothing of this lane has ever turned up and its road is not open.</summary>
    public bool Shut { get; private set; }

    /// <param name="seen">false when the shutter was still down the last time somebody looked</param>
    public LostBay(int lane, bool seen)
    {
        Lane = lane; Shut = !seen; var d = Content.Lanes[lane];
        Root = Ui.Box("lost-bay", Shutter = Ui.Box("lost-shutter", Ui.Box("lost-roll", new LostCanvas("lost-fill", Slats), lane == 0 ? null : Ui.Box("lost-note", Ui.Text(notes[lane], "lost-note-text")).Frame("fr_card"))),
            Ui.Pic("up_" + d.Id, "lost-sign"), Ui.Box("lost-plate", Ui.Text(d.Name, "h lost-plate-name")), Ui.Box("lost-rule", rule = Ui.Text("", "lost-rule-text"), glass = Ui.Pic("ic_patience", "lost-rule-glass")));
        Root.EnableInClassList("lost-shut", Shut);
    }

    /// <param name="roll">The shutter may go up now, if there is a reason to.</param>
    /// <returns>True when it does.</returns>
    public bool Refresh(Game game, bool roll)
    {
        int first = Lane * Content.ItemsPerLane; bool open = game.Now.IsOpen((Lane)Lane), known = open; for (int i = 0; i < Content.ItemsPerLane && !known; i++) known = game.IsFound(first + i);
        bool up = Shut && known; if (up && !roll) return false;
        if (up) { Root.AddToClassList("lost-rolling"); Root.schedule.Execute(() => Root.RemoveFromClassList("lost-rolling")).StartingIn(900); }
        string says = open ? $"{game.Need(first)} of a kind pay {game.ClaimWorth(first)}" : known ? "Not open yet" : ""; if (says != said) { said = says; rule.Say(says); glass.Visible(open); }
        Shut = !known; Root.EnableInClassList("lost-shut", Shut); Root.EnableInClassList("lost-rest", known && !open); return up;
    }

    void Slats(Painter2D p, Rect r)
    {
        p.Flat(r, 5, Paint.Ink, Lane); float y = r.y + 3, step = Mathf.Max(9, r.height / 11); Color face = Feel.Hex(0xa3a9c6), shade = Feel.Hex(0x7d7fa6), shine = Feel.Hex(0xcdd3ea);
        for (int i = 0; y < r.yMax - step * 1.4f; i++, y += step) { var s = new Rect(r.x + 4, y, r.width - 8, step - 2); p.Flat(s, 2.5f, shade, Lane * 20 + i, .8f); p.Flat(new Rect(s.x, s.y, s.width, s.height * .62f), 2.5f, face, Lane * 20 + i, .8f); p.Pen(shine, 1.6f); p.Line(new(s.x + 6, s.y + 2.4f), new(s.x + s.width * (.18f + .5f * Feel.Hash(Lane * 9 + i)), s.y + 2.4f)); }
        // The bar at the bottom with its handle, and a web in the corner that proves the point.
        var bar = new Rect(r.x + 4, y, r.width - 8, r.yMax - y - 4); p.Flat(bar, 3, Feel.Hex(0x5d5f86), Lane + 3); p.Flat(new Rect(r.center.x - 26, bar.y + bar.height * .28f, 52, Mathf.Max(4, bar.height * .34f)), 3, Feel.Hex(0xffcf5a), Lane + 5, .5f);
        float w = Mathf.Min(58, r.height * .5f); var at = new Vector2(r.xMax - 4, r.yMin + 4); p.Pen(new Color(1, 1, 1, .42f), 1.5f);
        for (int i = 0; i < 4; i++) p.Line(at, at + Spoke(i, 1.06f));
        for (int k = 1; k < 4; k++) { p.BeginPath(); p.MoveTo(at + Spoke(0, k * .3f)); for (int i = 1; i < 4; i++) p.QuadraticCurveTo(at + (Spoke(i - 1, k * .3f) + Spoke(i, k * .3f)) * .44f, at + Spoke(i, k * .3f)); p.Stroke(); }
        Vector2 Spoke(int i, float far) { float a = (92 + i * 29) * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (w * far); }
    }
}

/// <summary>The luggage tag that tells about the chosen thing. When that can be claimed, a tap on the tag does it.</summary>
public sealed class LostTag
{
    public readonly VisualElement Root; readonly VisualElement back, body, pic, fill, bar, sign, foot; readonly Label lane, name, line, count, ever; int item = -2, had = -1; bool found, done;

    public LostTag(Action tap)
    {
        Root = Ui.Box("lost-tag", body = Ui.Box("lost-tag-body", back = Ui.Pic("tag", "lost-tag-back"), pic = Ui.Box("pic lost-tag-pic", Ui.Text("?", "h lost-tag-ask")), Ui.Box("lost-tag-words", name = Ui.Text("", "h lost-tag-name"), line = Ui.Text("", "lost-tag-line"),
            foot = Ui.Box("lost-tag-foot", sign = Ui.Box("pic lost-tag-sign"), Ui.Box("lost-tag-where", lane = Ui.Text("", "h lost-tag-lane"), ever = Ui.Text("", "lost-tag-ever")),
                bar = Ui.Box("lost-tag-bar", Ui.Box("lost-pill-well", fill = Ui.Box("lost-pill-fill")), count = Ui.Text("", "h lost-tag-count"), Ui.Pic("ic_patience", "lost-tag-glass"))))).Solid());
        // Without a pointer the thing itself does the same.
        Ui.Tap(body, tap, null); body.userData = null;
    }

    /// <summary>Shows a thing, or with -1 what to do when there is none.</summary>
    public void Show(Game game, int thing)
    {
        bool other = thing != item; foot.Visible(thing >= 0);
        if (thing < 0) { item = thing; Ui.Show(pic, "ic_book"); name.Say("Nothing yet"); line.Say("Open a vehicle and pick up what falls out. It ends up here."); return; }
        int has = game.Count(thing), need = game.Need(thing); bool known = game.IsFound(thing), claimed = game.IsClaimed(thing), ready = game.CanClaim(thing); if (!other && has == had && known == found && claimed == done) return;
        item = thing; had = has; found = known; done = claimed; var d = Content.Items[thing]; var l = Content.Lanes[(int)d.Lane];
        Ui.Show(pic, d.Id); pic.EnableInClassList("lost-tag-dark", !known); name.Say(known ? d.Name : "Not handed in yet"); line.Say(known ? d.Line : "It'll turn up. Things do.");
        Ui.Show(sign, "up_" + l.Id); lane.Say(l.Name); ever.Say(known ? Num.Short(game.S.Finds[thing]) + " in all" : "None so far");
        Ui.Fill(fill, has / (float)need); count.Say(ready ? "Claim +" + game.ClaimWorth(thing) : claimed ? "Claimed" : $"{Num.Short(has)} of {need}"); Root.EnableInClassList("lost-tag-ready", ready);
        if (other) { Ui.Pop(pic, .7f, Feel.Any(-.3f, .3f)); Swing(.22f); }
    }

    public void Swing(float turn) => Ui.Pop(body, .12f, Feel.Any(-turn, turn));

    /// <summary>Upright the tag lies on the counter, so its picture is turned on its side: this long and this wide. Length 0: it hangs.</summary>
    public void Lay(float length, float width)
    {
        var s = back.style; bool lies = length > 0; s.width = lies ? width : StyleKeyword.Null; s.height = lies ? length : StyleKeyword.Null; s.marginLeft = lies ? -width / 2 : StyleKeyword.Null; s.marginTop = lies ? -length / 2 : StyleKeyword.Null;
    }
}

/// <summary>What the rubber stamp sounds like when there is more than one thing to stamp: every knock has a note, and the notes go up.</summary>
public static class LostTune
{
    /// <param name="step">0 to 12, up the scale of the music, a little over two octaves</param>
    public static void Stamp(int step) { step = Mathf.Clamp(step, 0, 12); Sound.Play("press_stomp", .2f, 1.7f, 0, .03f); Sound.Play("pick_" + (step < 8 ? step + 1 : step - 4), .5f, step < 8 ? 1 : 2, 0, .02f); }

    /// <summary>The step for one of many. A long row goes up more slowly and gets just as far.</summary>
    public static int Step(int index, int count) => index * 12 / Mathf.Max(12, count - 1);
}

/// <summary>An animal from the street, behind a counter or a wheel. Bored, unless it is awake.</summary>
public sealed class LostClerk : VisualElement
{
    readonly Art art; bool awake;
    public LostClerk(string animal, string css) { art = Atlas.Get(animal); this.Css(css); generateVisualContent += Draw; }
    public bool Awake { get => awake; set { if (awake != value) { awake = value; MarkDirtyRepaint(); } } }

    void Draw(MeshGenerationContext c)
    {
        var s = art[awake ? "wow" : "idle"]; var r = contentRect; if (s == null || r.height < 1) return;
        // It looks to the left.
        float k = r.height / .84f, x = r.center.x + s.Left * -k, y = r.yMax - s.Top * k - .12f * k; var m = c.Allocate(4, 6, Atlas.Pages[s.Page]);
        void Corner(float a, float b, float u, float v) => m.SetNextVertex(new Vertex { position = new Vector3(a, b, Vertex.nearZ), tint = Paint.White, uv = new Vector2(u, v) });
        float w = s.W * k, h = s.H * k; Corner(x - w, y, s.U1, s.V1); Corner(x, y, s.U0, s.V1); Corner(x, y + h, s.U0, s.V0); Corner(x - w, y + h, s.U1, s.V0);
        m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2); m.SetNextIndex(0); m.SetNextIndex(2); m.SetNextIndex(3);
    }
}
